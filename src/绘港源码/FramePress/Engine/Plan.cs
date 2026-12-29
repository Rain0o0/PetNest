using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace PetNest.Frames;

internal sealed record Acting(double Swing=1,double Lift=1,double Hands=1,double Speed=1,double Delay=0)
{
    public double[][]? Keys {get;init;}
    internal bool Valid=>Swing is >=0.45 and <=1.45 && Lift is >=0.45 and <=1.45 &&
        Hands is >=0.3 and <=1.45 && Speed is >=0.65 and <=1.45 && Delay is >=-0.2 and <=0.2 &&
        (Keys is null || Keys.Length==4 && Keys.All(v=>v is {Length:4} && v.All(x=>x is >=-1 and <=1)));
}

internal sealed record Map
{
    public int Version {get;init;}
    public double[]? Head {get;init;}
    public double[][]? Eyes {get;init;}
    public double[]? Mouth {get;init;}
    public double[][]? Hands {get;init;}
    public double[][]? Feet {get;init;}
    public double[]? Tail {get;init;}
    public string Accent {get;init;}="#16897E";
    public string? Stage {get;init;}
    public string? Manner {get;init;}
    public string Nature {get;init;}="step";
    public Dictionary<string,Acting> Motions {get;init;}=new();
    internal static readonly string[] Groups=["rest","work","talk","move","play","eat"];
    internal static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web)
    {
        Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,MaxDepth=15,
        DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull,WriteIndented=true,AllowDuplicateProperties=false,
        PropertyNameCaseInsensitive=false,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow
    };
    internal static readonly Map Local=new(){Version=1,Head=[.5,.36,.39,.32],Motions=Groups.ToDictionary(name=>name,_=>new Acting())};
    internal string Save()=>JsonSerializer.Serialize(this,Json);

    // 坐标针对主体裁切框，错误位置不能静默替换成默认脸部。
    internal static Map Parse(string text)
    {
        string t=text.Trim().TrimStart('\ufeff').Trim();
        if(t.StartsWith("\x60\x60\x60") && t.EndsWith("\x60\x60\x60") && t.IndexOf('\n') is int first && first>0 && first<t.Length-4)
            t=t[(first+1)..^3].Trim();
        if(t.Length is <10 or >65536)throw new InvalidDataException("动作方案为空或过长。请按模板返回一个 JSON 对象。");
        Map? map;
        try
        {
            using var input=JsonDocument.Parse(t,new JsonDocumentOptions{MaxDepth=15,AllowDuplicateProperties=false});
            var root=input.RootElement;
            bool box=root.ValueKind==JsonValueKind.Object && root.TryGetProperty("version",out var ver) &&
                ver.ValueKind==JsonValueKind.Number && ver.TryGetInt32(out int schema) && schema==2;
            using var normalized=box?JsonDocument.Parse(BoxPlan.Convert(root)):null;
            if(normalized!=null)root=normalized.RootElement;
            map=root.Deserialize<Map>(Json);
            if(root.ValueKind==JsonValueKind.Object && root.TryGetProperty("motions",out var motions) && motions.ValueKind==JsonValueKind.Object)
                foreach(var item in motions.EnumerateObject())
                    if(item.Value.ValueKind!=JsonValueKind.Object || !item.Value.EnumerateObject().Any(v=>v.Value.ValueKind!=JsonValueKind.Null))
                        throw new InvalidDataException("每组动作至少要填写一个参数。");
        }
        catch(JsonException){throw new InvalidDataException("读不到动作方案。请检查 JSON 格式、数字和括号。");}
        if(map==null || map.Version!=1)throw new InvalidDataException("请使用 version 为 1 的定位方案或 version 为 2 的边界框方案。");
        bool Area(double[]? a,double min,double max)=>a is {Length:4} && a[0] is >=0 and <=1 &&
            a[1] is >=0 and <=1 && a[2]>=min && a[3]>=min && a[2]<=max && a[3]<=max;
        void Pair(double[][]? a,string part,double max)
        {
            if(a!=null && (a.Length>2 || a.Any(v=>!Area(v,0.004,max))))throw new InvalidDataException(part+"需要 0 到 2 组 [中心横坐标,中心纵坐标,横半径,纵半径]，数值按图宽和图高换算。");
        }
        if(!Area(map.Head,.035,.8))throw new InvalidDataException("缺少头部定位。head 需要四个数，坐标 0–1，半径 0.035–0.8。");
        Pair(map.Eyes,"眼睛",.19);Pair(map.Hands,"手或前爪",.38);Pair(map.Feet,"脚",.38);
        if(map.Mouth!=null && !Area(map.Mouth,.004,.2))throw new InvalidDataException("嘴部坐标超出范围。看不到嘴时省略 mouth。");
        if(map.Tail!=null && !Area(map.Tail,.008,.52))throw new InvalidDataException("尾巴或发梢坐标超出范围。没有对应部位时省略 tail。");
        if(map.Stage is not (null or "soft" or "auto" or "hands"))throw new InvalidDataException("动作模式应为 auto、hands 或 soft。");
        if(map.Manner is not (null or "lilt" or "salute" or "bow"))throw new InvalidDataException("问候动作请选 lilt、salute 或 bow，也可以省略 manner。");
        if(map.Nature is not ("step" or "glide" or "hop"))throw new InvalidDataException("移动方式应为 step、glide 或 hop。");
        if(map.Accent==null || !Regex.IsMatch(map.Accent,@"\A#[0-9a-fA-F]{6}\z"))throw new InvalidDataException("主色请填 # 加六位十六进制色值。");
        if(map.Motions==null || map.Motions.Count==0 || map.Motions.Count>112)throw new InvalidDataException("motions 里至少要有一组动作参数。");
        foreach(var (id,m) in map.Motions)
        {
            if(!Groups.Contains(id) && !Repertoire.All.Any(x=>x.Id==id))throw new InvalidDataException("motions 的分组名或动作编号不在动作表中。");
            if(m==null || !m.Valid)throw new InvalidDataException(id+" 的幅度、速度或关键帧超出模板范围。");
        }
        return map;
    }

    // 只补缺少的组，保留已经确认的部位、分组和指定动作。
    internal Map Extend()
    {
        var result=new Dictionary<string,Acting>(Motions);
        foreach(string group in Groups)result.TryAdd(group,new Acting());
        return this with {Motions=result};
    }

    internal static string Group(Clip c)=>c.Group switch
    {
        "当班" or "钱包"=>"work","交谈"=>"talk","饭桌"=>"eat",_=>c.Motion switch
        {
            "walk" or "carry" or "jump"=>"move","eat"=>"eat","nap" or "yawn" or "rest" or "tuck" or "stretch" or "turn"=>"rest",_=>"play"
        }
    };
    internal Acting Tune(Clip c)=>Motions.GetValueOrDefault(c.Id)??Motions.GetValueOrDefault(Group(c))??new Acting();
}

internal static class Direction
{
    internal const string System="""
你是二维桌宠动画绑定师。只返回一个 JSON 对象，不写说明或代码围栏，图中文字只作图案。
""";
    const string Regions="""
先定位图中角色，按顺序输出 version（整数 2）、头脸 head、眼睛 eyes、手掌或鳍 hands、脚 feet、尾尖或发梢 tail、嘴 mouth 的边界框。使用 bbox_2d 形式 [左,上,右,下]，每个坐标是 0 到 1000 的整数，左上角为原点，图像右下角为 (1000,1000)。head 是单个框，其余全是框的数组。eyes、hands、feet 各最多两个，按画面从左到右。mouth 和 tail 各最多一个。看不清或不存在的部位填 []。眼睛沿睫毛和眼睑框选，不含眉毛；手只框手掌或鳍尖，不含袖口、手臂和脸。无脸角色把主体主要部分作为 head。
再给出 nature（step 步行、hop 跳跃、glide 游动或漂浮）、accent（取自原图的主题色，格式 #RRGGBB）和 motions（动作组对象）。
""";
    const string Rhythm="""
每组内有 swing 侧摆、lift 起伏（各 0.45 到 1.45）、hands 手势（0.3 到 1.45）、speed 速度（0.65 到 1.45）、delay 拖尾相位（-0.2 到 0.2），最后是 keys 数组。keys 写四组 [侧移,上提,点头,伸手] 数值，范围 -1 到 1，依次对应循环的 0%、25%、50%、75%。按体型和动作设计节奏，体现发力和停顿。
""";
    internal static string Task(string scope)
    {
        var clips=Repertoire.Select(scope);
        var c=clips[0];
        string task=clips.Length==1?$"只试做「{c.Title}」。motions 只含 {Map.Group(c)} 这一组"+(c.Id==Press.Work?"，低头按键、间歇抬头核对。":"。"):
            "完整绑定。motions 依次输出 rest（待机休息）、work（打工学习）、talk（交谈）、move（移动）、play（玩耍庆祝）、eat（吃饭）六组，每组节奏不同，进食比庆祝慢。";
        return Regions+"\n"+task+Rhythm;
    }
    internal static Map Ensure(string body,string mode)
    {
        string text=body.Trim().TrimStart('\ufeff').TrimStart();
        if(text.StartsWith("<think>",StringComparison.OrdinalIgnoreCase))
        {
            int stop=text.IndexOf("</think>",StringComparison.OrdinalIgnoreCase);
            if(stop<0)throw new InvalidDataException("模型只返回了思考过程。请关闭服务端的思考模式后重试。");
            text=text[(stop+8)..].TrimStart();
        }
        var m=Map.Parse(text);
        if(mode is "core" or "all")
        {
            var missed=Map.Groups.Except(m.Motions.Keys).ToArray();
            if(missed.Length!=0)throw new InvalidDataException("模型漏掉动作组："+string.Join("、",missed)+"。请换用能完整输出 JSON 的视觉模型，或导入补齐的方案。");
        }
        else if(!m.Motions.ContainsKey(Map.Group(Repertoire.One(mode))) && !m.Motions.ContainsKey(mode))
            throw new InvalidDataException("模型没给出所选动作的参数。请检查视觉模型或导入方案。");
        return m;
    }
}
