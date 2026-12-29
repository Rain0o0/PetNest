using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.Json;

namespace Harbor.Link;

internal static partial class Program
{
    sealed record HostPhrase(string Type,string Method,string Before,string After);
    static readonly Lazy<Dictionary<string,HostPhrase[]>> typeset=new(()=>
    {
        using var stream=typeof(Program).Assembly.GetManifestResourceStream("FolioWords.json")!;
        return JsonSerializer.Deserialize<Dictionary<string,HostPhrase[]>>(stream)!;
    });

    // 旧宿主的显示文本按类型、方法和完整字面值匹配，不对用户内容和存档做查找替换。
    static void EditPrintedText(ModuleDefinition module)
    {
        if(!typeset.Value.TryGetValue(Path.GetFileNameWithoutExtension(module.Name),out var rows))return;
        var expected=rows.ToDictionary(row=>(row.Type,row.Method,row.Before));
        var seen=new HashSet<HostPhrase>();
        foreach(var type in module.GetTypes())
        foreach(var method in type.Methods)
        {
            if(!method.HasBody)continue;
            foreach(var op in method.Body.Instructions)
            {
                if(op.OpCode!=OpCodes.Ldstr || !expected.TryGetValue((type.FullName,method.Name,(string)op.Operand),out var edit))continue;
                op.Operand=edit.After;
                seen.Add(edit);
            }
        }
        if(seen.Count!=expected.Count)throw new InvalidDataException("宿主文字未命中："+string.Join("、",rows.Except(seen).Take(5).Select(x=>x.Method+"/"+x.Before)));
    }
}
