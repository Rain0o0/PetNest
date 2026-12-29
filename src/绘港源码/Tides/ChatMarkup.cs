using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PetNest.Tides;

public sealed record ReplyPart(string Kind,string Body);

public static partial class ReplyText
{
    const string Fence="\u0060\u0060\u0060";
    [GeneratedRegex(@"(?<!\\)\|",RegexOptions.CultureInvariant,100)]
    private static partial Regex ColumnBreak();

    public static string[] Cells(string line)
    {
        var text=line.Trim();
        if(text.StartsWith('|')) text=text[1..];
        if(text.EndsWith('|') && !text.EndsWith(@"\|")) text=text[..^1];
        return ColumnBreak().Split(text).Select(x=>x.Trim().Replace(@"\|","|")).ToArray();
    }

    static bool TableStart(string[] lines,int k)
    {
        string start=lines[k].TrimStart();
        if(!start.Contains('|')) return false;
        if(start.StartsWith('|') && start.Count(x=>x=='|')>=2) return true;
        if(k+1>=lines.Length || !lines[k+1].Contains('|')) return false;
        var rule=Cells(lines[k+1]);
        return rule.Length>1 && Cells(start).Length==rule.Length &&
            rule.All(cell=>cell.Trim(':') is {Length:>=2} run && run.All(c=>c=='-'));
    }
    [GeneratedRegex(@"^(#{1,6}[ \t]+|[-+*][ \t]+|\d{1,3}[.)] |> ?)",RegexOptions.CultureInvariant,100)]
    private static partial Regex Decorator();
    [GeneratedRegex(@"(\x60[^\x60\n]*\x60|!?\[[^\]\n]{0,300}\]\([^\)\n]{1,1024}\))",RegexOptions.CultureInvariant,100)]
    public static partial Regex InlineFormat();

    // Markdown 只解释结构，链接不导航，图片不加载，HTML 不执行。
    public static IReadOnlyList<ReplyPart> Parts(string source)
    {
        string[] lines=source.ReplaceLineEndings("\n").Split('\n');
        var result=new List<ReplyPart>();
        bool code=false;
        string marker=Fence;
        var block=new StringBuilder();
        void Flush(string kind)
        {
            if(block.Length>0 && block.ToString().TrimEnd() is {Length:>0} value) result.Add(new(kind,value));
            block.Clear();
        }
        for(int k=0;k<lines.Length;k++)
        {
            string input=lines[k];
            string trimmed=input.TrimStart();
            if(!code && trimmed.StartsWith("~~~")) marker="~~~";
            if(trimmed.StartsWith(marker))
            {
                if(!code && trimmed.Length>=6 && trimmed.EndsWith(marker))
                {
                    Flush("text");
                    result.Add(new("code",trimmed[3..^3].Trim()));
                    marker=Fence;
                    continue;
                }
                Flush(code?"code":"text");
                code=!code;
                if(!code) marker=Fence;
                continue;
            }
            if(code){block.Append(input).Append('\n');continue;}
            if(TableStart(lines,k))
            {
                Flush("text");
                block.AppendLine(trimmed);
                bool framed=trimmed.StartsWith('|');
                while(k+1<lines.Length && (framed ? lines[k+1].TrimStart().StartsWith('|') : ColumnBreak().IsMatch(lines[k+1])))
                    block.AppendLine(lines[++k].Trim());
                Flush("table");
                continue;
            }
            var match=Decorator().Match(trimmed);
            if(match.Success)
            {
                Flush("text");
                string kind=match.Value[0] switch {'#'=>"title",'>'=>"quote",>='0' and <='9'=>"ordered",_=>"item"};
                string value=kind=="ordered"?trimmed:trimmed[match.Length..].Trim();
                while(k+1<lines.Length && lines[k+1].StartsWith("  ") && lines[k+1].Trim().Length>0 &&
                    !Decorator().IsMatch(lines[k+1].TrimStart()) && !TableStart(lines,k+1) &&
                    !lines[k+1].TrimStart().StartsWith(Fence) && !lines[k+1].TrimStart().StartsWith("~~~"))
                    value+="\n"+lines[++k].Trim();
                result.Add(new(kind,value));
            }
            else if(trimmed is "---" or "___" or "***")
            {
                Flush("text");result.Add(new("rule",""));
            }
            else block.Append(input).Append('\n');
        }
        Flush(code?"code":"text");
        return result;
    }

    public static string JustDialogue(string source)
    {
        var parts=Parts(source);
        if(parts.Count==1 && parts[0].Kind=="text" && !InlineFormat().IsMatch(source)) return source;
        return string.Join('\n',parts.Where(x=>x.Kind=="text").Select(x=>InlineFormat().Replace(x.Body,"").Trim()).Where(x=>x.Length>0));
    }

    // 仅解析顶层 reply 的已到达部分。转义、代理对、内部字段都不能跨帧闪到气泡里。
    static string PartialReply(string json)
    {
        var data=Encoding.UTF8.GetBytes(json);
        var parser=new Utf8JsonReader(data,false,default);
        try
        {
            while(parser.Read())
            {
                if(parser.TokenType!=JsonTokenType.PropertyName || parser.CurrentDepth!=1 || !parser.ValueTextEquals("reply")) continue;
                int i=(int)parser.BytesConsumed;
                while(i<data.Length && data[i] is 9 or 10 or 13 or 32) i++;
                if(i==data.Length || data[i]!='"') return "";
                int pos=++i;
                while(i<data.Length)
                {
                    if(data[i]=='"') break;
                    if(data[i]=='\\')
                    {
                        if(i+1==data.Length) break;
                        int length=data[i+1]=='u'?6:2;
                        if(i+length>data.Length) break;
                        i+=length;
                    }
                    else i++;
                }
                if(i>pos+5 && data[i-6]=='\\' && data[i-5]=='u' && data[i-4] is (byte)'d' or (byte)'D' &&
                    data[i-3] is >=(byte)'8' and <=(byte)'9' or (byte)'A' or (byte)'B' or (byte)'a' or (byte)'b') i-=6;
                return JsonSerializer.Deserialize<string>("\""+Encoding.UTF8.GetString(data,pos,i-pos)+"\"")??"";
            }
        }
        catch(JsonException) {}
        return "";
    }

    public static string Preview(string source)
    {
        string raw=WithoutTags(source.TrimStart());
        if(raw.StartsWith(Fence))
        {
            var marked=raw[3..].TrimStart();
            if(marked.StartsWith("json",StringComparison.OrdinalIgnoreCase)) marked=marked[4..].TrimStart();
            if(marked.StartsWith('{')) raw=marked;
            else if(!raw.Contains('\n') && !raw.EndsWith(Fence)) return "";
        }
        if(raw.StartsWith('{')) raw=WithoutTags(PartialReply(raw));
        int guard=raw.IndexOfAny(['<','{']);
        if(guard>=0) raw=raw[..guard];
        if(raw.Length==0 || raw.StartsWith("[安静]") || "[安静]".StartsWith(raw,StringComparison.Ordinal)) return "";
        if("assistant:".StartsWith(raw,StringComparison.OrdinalIgnoreCase))return "";
        if(raw.StartsWith("assistant:",StringComparison.OrdinalIgnoreCase))raw=raw[10..].TrimStart();
        if(raw.Length==0)return "";
        if(char.IsHighSurrogate(raw[^1])) raw=raw[..^1];
        return raw.TrimEnd();
    }
}
