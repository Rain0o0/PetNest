using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using static System.Math;

namespace PetNest.Frames;

// 视觉模型标物体的四条边。导入后只保留原来以中心和半径表示的 v1 文件，旧播放器和旧方案无需迁移。
internal static class BoxPlan
{
    internal static string Convert(JsonElement source)
    {
        JsonObject body=JsonNode.Parse(source.GetRawText(),documentOptions:new JsonDocumentOptions{MaxDepth=15})!.AsObject();
        body["version"]=1;
        foreach(string key in new[]{"head","eyes","hands","feet","tail","mouth"})
        {
            bool pair=key is "eyes" or "hands" or "feet";
            if(body[key] is not JsonArray a)
            {
                if(body[key]!=null)throw new InvalidDataException($"{key} 需要用方括号标出四条边。");
                continue;
            }
            bool flat=a.Count==4 && a.All(x=>x is JsonValue);
            if(!flat && (a.Count>(pair?2:1) || a.Any(x=>x is not JsonArray)))
                throw new InvalidDataException($"{key} 的定位框数量不对。");
            var raw=flat?new[]{a}:a.Cast<JsonArray>();
            var boxes=new List<double[]>();
            foreach(var row in raw)
            {
                if(row.Count!=4)throw new InvalidDataException($"{key} 需要 [左,上,右,下] 四条边。");
                var v=row.Select(n=>n is JsonValue value && value.TryGetValue<double>(out var z)?z:double.NaN).ToArray();
                if(!v.All(n=>n is >=0 and <=1000) || v[2]<=v[0] || v[3]<=v[1])
                {
                    if(key!="head" && v.All(n=>n==0))continue;
                    throw new InvalidDataException($"{key} 的边界框不正确。请用 0 到 1000 表示左、上、右、下。");
                }
                if(key!="head" && (v[2]-v[0]<8 || v[3]-v[1]<8 || key=="tail" && Min(v[2]-v[0],v[3]-v[1])<16))
                    continue;
                boxes.Add([(v[0]+v[2])/2000,(v[1]+v[3])/2000,(v[2]-v[0])/2000,(v[3]-v[1])/2000]);
            }
            if(pair)body[key]=JsonSerializer.SerializeToNode(boxes);
            else if(boxes.Count==1)body[key]=JsonSerializer.SerializeToNode(boxes[0]);
            else body.Remove(key);
        }
        if(body["motions"] is JsonArray {Count:1} parts && parts[0] is JsonObject group)
            body["motions"]=group.DeepClone();
        if(body["motions"] is JsonObject motions)
            foreach(var (_,value) in motions)
                if(value is JsonObject act)
                {
                    void Bound(string name,double min,double max)
                    {
                        if(act[name] is JsonValue n && n.TryGetValue<double>(out double f) && double.IsFinite(f))
                            act[name]=Clamp(f,min,max);
                    }
                    Bound("swing",.45,1.45);Bound("lift",.45,1.45);Bound("hands",.3,1.45);
                    Bound("speed",.65,1.45);Bound("delay",-.2,.2);
                    if(act["keys"] is JsonArray frames)
                        foreach(var keys in frames.OfType<JsonArray>())
                            for(int i=0;i<keys.Count;i++)
                                if(keys[i] is JsonValue n && n.TryGetValue<double>(out double f) && double.IsFinite(f))keys[i]=Clamp(f,-1,1);
                }
        return body.ToJsonString();
    }

    // 本机视觉接口约束数组长度和动作组名，避免小模型把单个框、多个框和动作参数混在一起。
    internal static object Schema(string mode)
    {
        object ArrayOf(object items,int min=4,int max=4)=>new{type="array",items,minItems=min,maxItems=max};
        object Shape(Dictionary<string,object> properties)=>new{type="object",properties,required=properties.Keys.ToArray(),additionalProperties=false};
        object box=ArrayOf(new{type="integer"}),pair=ArrayOf(box,0,2),single=ArrayOf(box,0,1);
        object n=new{type="number"};
        object acting=Shape(new(){{"swing",n},{"lift",n},{"hands",n},{"speed",n},{"delay",n},{"keys",ArrayOf(ArrayOf(n))}});
        string[] groups=mode is "all" or "core"?Map.Groups:[Map.Group(Repertoire.One(mode))];
        return Shape(new(){
            {"version",new{type="integer",@const=2}},{"head",box},{"eyes",pair},{"hands",pair},{"feet",pair},
            {"tail",single},{"mouth",single},{"nature",new{type="string",@enum=new[]{"step","hop","glide"}}},
            {"accent",new{type="string"}},{"motions",Shape(groups.ToDictionary(key=>key,_=>acting))}
        });
    }
}
