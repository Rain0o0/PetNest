using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PetNest.Contracts;

namespace PetNest.Tides;

// 正文之外的字段不是指令入口。只有原有 reply 信封有资格交给 ReplyIntent 做白名单解析。
public static partial class ReplyText
{
    [GeneratedRegex("""\{\s*"(?:emotion|action|category|memory|tool_calls?|function_call|reasoning_content)"\s*:""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 100)]
    private static partial Regex Mark();
    [GeneratedRegex("""</?(?:analysis|reasoning|reasoning_content|think|thinking|tool_call|function_call)(?:[ \t][^<>\n]{0,200})?>""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 100)]
    private static partial Regex ReasonTag();

    static bool Control(string data)
    {
        try
        {
            using var doc = JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = 8, AllowTrailingCommas = true });
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            foreach (var item in doc.RootElement.EnumerateObject())
                if (item.Name.ToLowerInvariant() is not ("emotion" or "action" or "category" or "memory" or "tool_call" or "tool_calls" or "function_call" or "reasoning_content"))
                    return false;
            return true;
        }
        catch (JsonException)
        {
            return !data.Contains('}') && (data.Contains("\"emotion\"", StringComparison.OrdinalIgnoreCase) ||
                data.Contains("\"tool_call", StringComparison.OrdinalIgnoreCase) || data.Contains("\"action\"", StringComparison.OrdinalIgnoreCase));
        }
    }

    static string WithoutTags(string text)
    {
        if (!text.Contains('<')) return text;
        int start = 0, depth = 0;
        StringBuilder? clean = null;
        foreach (Match marker in ReasonTag().Matches(text))
        {
            if (marker.Value[1] != '/')
            {
                if (depth++ == 0) (clean ??= new()).Append(text, start, marker.Index - start);
            }
            else if (depth > 0)
            {
                if(--depth==0) start=marker.Index+marker.Length;
            }
            else if(clean==null && marker.Index!=0)
            {
                clean=new();
                start=marker.Index+marker.Length;
            }
        }
        if (clean == null) return text;
        if (depth == 0) clean.Append(text, start, text.Length - start);
        return clean.ToString().Trim();
    }

    // 部分服务会在完整信封后再追加一个状态对象。只取已经闭合的正文，不执行混排的动作。
    static string UnwrapExtra(string source)
    {
        try
        {
            var data=Encoding.UTF8.GetBytes(source);
            var reader=new Utf8JsonReader(data);
            using var json=JsonDocument.ParseValue(ref reader);
            if(!json.RootElement.TryGetProperty("reply",out var reply) || reply.ValueKind!=JsonValueKind.String)return source;
            int used=(int)reader.BytesConsumed;
            if(used==data.Length)return source;
            var rest=Encoding.UTF8.GetString(data.AsSpan(used)).Trim();
            if(!Mark().IsMatch(rest) || !Control(rest))return source;
            return JsonSerializer.Serialize(new{reply=reply.GetString()});
        }
        catch(JsonException){return source;}
    }

    public static string Plain(string original)
    {
        string text = original.Trim();
        if (text.Length == 0) return "";
        const string ticks = "\u0060\u0060\u0060";
        if (text.StartsWith('{') && text.Contains("\"reply\""))
            return UnwrapExtra(text);
        if (text.StartsWith(ticks) && text.EndsWith(ticks) && text.Contains("\"reply\""))return text;
        text = WithoutTags(text);
        if (!text.Contains('{')) return text;
        if(text.StartsWith('{') && Mark().Match(text) is { Success:true,Index:0 })
        {
            int cut=text.IndexOf('}');
            if(cut>0 && cut+1<text.Length && Control(text[..(cut+1)])) text=text[(cut+1)..].TrimStart();
        }
        for (int n=0; n<8; n++)
        {
            bool found = false;
            foreach (Match match in Mark().Matches(text).Cast<Match>().TakeLast(12).Reverse())
            {
                string before = text[..match.Index].TrimEnd();
                string data = text[match.Index..];
                if (data.EndsWith(ticks))
                {
                    int pos = before.LastIndexOf(ticks, StringComparison.Ordinal);
                    if (pos < 0 || before[(pos+3)..].Trim().ToLowerInvariant() is not ("" or "json")) continue;
                    before = before[..pos].TrimEnd();
                    data = data[..^3].TrimEnd();
                    if (before.Length==0) continue;
                }
                if (before.EndsWith("**") && data.EndsWith("**"))
                {
                    before=before[..^2].TrimEnd();
                    data=data[..^2].TrimEnd();
                }
                if (before.EndsWith("\njson",StringComparison.OrdinalIgnoreCase)) before=before[..^5].TrimEnd();
                if (before.EndsWith('：') || before.EndsWith(':') || before.EndsWith('\u0060') ||
                    before.EndsWith("示例") || before.EndsWith("例如") || before.EndsWith("如下")) continue;
                if (!Control(data)) continue;
                text = before;
                found = true;
                break;
            }
            if (!found) break;
        }
        return text;
    }

    public static Turn History(Turn t)
    {
        if (t.Source == "手工编辑") return t;
        string body = Plain(t.Body);
        return body == t.Body ? t : t with { Body = body };
    }

    // 显示和朗读共用边界。兼容旧版 *动作*，不把未闭合标记、代码和算式当成旁白。
    public static IEnumerable<(int Start,int Length,int Width)> StageRanges(string text)
    {
        if(!text.Contains('*')) yield break;
        int code=0;
        for(int i=0;i<text.Length;i++)
        {
            if(i>0 && text[i-1]=='\\') continue;
            if(text[i]=='\u0060')
            {
                int n=1;
                while(i+n<text.Length && text[i+n]=='\u0060') n++;
                if(code==0) code=n;
                else if(code==n) code=0;
                i+=n-1;
                continue;
            }
            if(code!=0 || text[i]!='*') continue;
            int width=i+1<text.Length && text[i+1]=='*'?2:1;
            if(i+width>=text.Length) break;
            if(i>0 && char.IsAsciiLetterOrDigit(text[i-1]) && (width==1 || char.IsAsciiDigit(text[i+width])))
            {
                i+=width-1;
                continue;
            }
            if(width==1 && (char.IsWhiteSpace(text[i+1]) || char.IsDigit(text[i+1]))) continue;
            int end=i+width;
            while(true)
            {
                end=text.IndexOf(width==2?"**":"*",end,StringComparison.Ordinal);
                if(end<0 || text[end-1]!='\\') break;
                end+=width;
            }
            if(end<i+width+1) { i+=width-1; continue; }
            string stage=text[(i+width)..end];
            if(string.IsNullOrWhiteSpace(stage) || stage.Contains('\u0060') ||
                width==1 && (end+1<text.Length && text[end+1]=='*' || stage.Contains('\n') || stage.Length>120 ||
                    !stage.Any(c=>c is >= '\u3400' and <= '\u9fff'))) continue;
            yield return (i,end+width-i,width);
            i=end+width-1;
        }
    }

    public static string ForSpeech(string text,bool skip)
    {
        text=JustDialogue(text);
        if(!skip || !text.Contains('*')) return text;
        var output=new StringBuilder(text.Length);
        int start=0;
        foreach(var (index,length,_) in StageRanges(text))
        {
            output.Append(text,start,index-start);
            if(output.Length>0 && !char.IsWhiteSpace(output[^1])) output.Append(' ');
            start=index+length;
        }
        return start==0?text:output.Append(text,start,text.Length-start).ToString().Trim();
    }

    public static string Variant(string id) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("PetNest/voice/dialogue/" + id)),0,16).ToLowerInvariant();

    public static string CacheId(Turn turn,bool skip) =>
        JustDialogue(turn.Body)!=turn.Body ? Variant(turn.Id + "/rich/" + skip) :
        skip && ForSpeech(turn.Body,true)!=turn.Body ? Variant(turn.Id) : turn.Id;

    public static Turn AudioTurn(Turn turn,bool skip)
    {
        string id=CacheId(turn,skip);
        return id==turn.Id ? turn : turn with { Id=id };
    }
}
