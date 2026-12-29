using System.Text;
using System.Text.Json;
using Mono.Cecil;

namespace Harbor.Link;

internal static partial class Program
{
    /// <summary>只改目录中唯一匹配的文字。活动定义随内容升级换版本，不覆盖已保存的进行中快照。</summary>
    static void StoryText(string from,string to)
    {
        using var assembly=AssemblyDefinition.ReadAssembly(from);
        var resources=assembly.MainModule.Resources;
        var utf8=new UTF8Encoding(false,true);
        void Update(string name,params (string Original,string Revised)[] changes)
        {
            var file=resources.OfType<EmbeddedResource>().Single(r=>r.Name==name);
            var data=utf8.GetString(file.GetResourceData());
            foreach(var (original,revised) in changes)
            {
                string key=JsonSerializer.Serialize(original,Json);
                int start=data.IndexOf(key,StringComparison.Ordinal);
                if(start<0 || start!=data.LastIndexOf(key,StringComparison.Ordinal))
                    throw new InvalidDataException(name+" 中的原文已变更："+original);
                data=data.Replace(key,JsonSerializer.Serialize(revised,Json),StringComparison.Ordinal);
            }
            using var validated=JsonDocument.Parse(data);
            resources[resources.IndexOf(file)]=new EmbeddedResource(name,file.Attributes,utf8.GetBytes(data));
        }

        Update("neighbours.json",
            ("完成一班书店编目","完成一班图书编目"),
            ("寄出一封本地致谢信（不联网）","给捡回书签的读者寄封感谢信"),
            ("授权展出蓝玻璃片（物品不消耗）","同意展出蓝玻璃片（不消耗）"),
            ("在店里免费试尝一勺柑橘果酱","在面包房免费尝一勺柑橘果酱"));
        Update("catalog.json",
            ("0.2.0",Edition.Split('-')[0]),
            ("录一份虚拟练习记号","在乐谱上标出每句的用弓长度"),
            ("虚构差额与原因","账面差额和原因"));
        Save(assembly,to);
    }
}
