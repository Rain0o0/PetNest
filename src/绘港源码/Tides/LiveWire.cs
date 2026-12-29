using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PetNest.Contracts;

namespace PetNest.Tides;

// 由手动发送这一条异步调用链订阅；本地能力探测、自动搭话和其他窗口互不串流。
public static class LiveWire
{
    public const int ResponseLimit=4*1024*1024;
    static readonly AsyncLocal<Action<string>?> listener=new();
    public static bool Enabled=>listener.Value!=null;
    sealed class Subscription(Action<string>? previous):IDisposable
    {
        public void Dispose()=>listener.Value=previous;
    }

    public static IDisposable Listen(Action<string> show)
    {
        var scope=new Subscription(listener.Value);
        listener.Value=show;
        return scope;
    }

    public static async Task<HttpResponseMessage> Transport(HttpMessageInvoker sender,HttpRequestMessage request,CancellationToken token)
    {
        var show=listener.Value;
        bool cloud=request.RequestUri?.Scheme=="https";
        if(show==null || sender is not HttpClient client || request.Method!=HttpMethod.Post ||
            (!cloud && request.RequestUri?.AbsolutePath!="/api/chat"))
            return await sender.SendAsync(request,token).ConfigureAwait(false);
        show("");
        var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
        if(!response.IsSuccessStatusCode) return response;
        try
        {
            var source=response.Content;
            if(source.Headers.ContentLength>ResponseLimit) throw new ChatIssue("模型回复太长，请分段提问。");
            await using var stream=await source.ReadAsStreamAsync(token).ConfigureAwait(false);
            var body=await Read(stream,cloud,show,token).ConfigureAwait(false);
            source.Dispose();
            response.Content=new ByteArrayContent(body);
            response.Content.Headers.ContentType=new MediaTypeHeaderValue("application/json");
            return response;
        }
        catch(Exception e)
        {
            response.Dispose();
            if(e is IOException or InvalidOperationException or DecoderFallbackException or FormatException)
                throw new ChatIssue("回复传输中断，原消息已保留。");
            throw;
        }
    }

    // 只取首选回答。推理只随工具信封回传到原服务，绝不进入预览、手记或语音。
    sealed class Packet(bool cloud,Action<string> show)
    {
        sealed class Tool
        {
            public string Id="",Name="";
            public StringBuilder Args=new();
        }
        readonly SortedDictionary<int,Tool> calls=[];
        readonly StringBuilder content=new(),reasoning=new();
        string end="",previous="";
        long paint;

        public bool Finished {get;private set;}
        public bool Seen {get;private set;}
        public bool Terminal {get;private set;}
        public byte[]? Whole {get;private set;}
        static string Get(JsonElement node,string name)=>
            node.TryGetProperty(name,out var v) && v.ValueKind==JsonValueKind.String ? v.GetString()??"" : "";
        static bool Yes(JsonElement node,string name)=>node.TryGetProperty(name,out var v) && v.ValueKind==JsonValueKind.True;

        static string Content(JsonElement node)
        {
            if(!node.TryGetProperty("content",out var value))return "";
            if(value.ValueKind==JsonValueKind.String)return value.GetString()??"";
            if(value.ValueKind!=JsonValueKind.Array)return "";
            var text=new StringBuilder();
            foreach(var part in value.EnumerateArray())
            {
                if(part.ValueKind==JsonValueKind.Object && Get(part,"type") is "text" or "output_text")
                    text.Append(Get(part,"text"));
            }
            return text.ToString();
        }

        void WholePacket(string json,JsonElement message,JsonElement choice=default)
        {
            var data=JsonNode.Parse(json)!;
            if(cloud)data["choices"]=new JsonArray(JsonNode.Parse(choice.GetRawText()));
            if(message.ValueKind==JsonValueKind.Object && message.TryGetProperty("content",out var value) && value.ValueKind==JsonValueKind.Array)
            {
                var chosen=cloud?data["choices"]![0]!:data;
                chosen["message"]!["content"]=Content(message);
            }
            Whole=JsonSerializer.SerializeToUtf8Bytes(data);
            Terminal=Finished=true;
        }

        void Tools(JsonElement tools)
        {
            int order=0;
            foreach(var x in tools.EnumerateArray())
            {
                if(!x.TryGetProperty("function",out var f)) throw new ChatIssue("工具请求缺少参数。");
                int index=x.TryGetProperty("index",out var id) ? id.GetInt32() : cloud ? order : calls.Count;
                order++;
                if(index is <0 or >=3) throw new ChatIssue("本轮读取次数超过三次上限。");
                if(!calls.TryGetValue(index,out var t)) calls[index]=t=new();
                string part=Get(x,"id");
                if(part!=t.Id) t.Id+=part;
                string name=Get(f,"name");
                if(name!=t.Name) t.Name+=name;
                if(f.TryGetProperty("arguments",out var a) && a.ValueKind!=JsonValueKind.Null)
                    t.Args.Append(a.ValueKind==JsonValueKind.String?a.GetString():a.GetRawText());
                if(t.Id.Length>1024 || t.Name.Length>256 || t.Args.Length>65536) throw new ChatIssue("工具参数过长。");
            }
        }

        public void Feed(string json)
        {
            if(json=="[DONE]") {Terminal=true;Finished=true;return;}
            using var data=JsonDocument.Parse(json);
            var root=data.RootElement;
            if(root.ValueKind!=JsonValueKind.Object || root.TryGetProperty("error",out _)) throw new ChatIssue("模型服务未返回有效结果。");
            JsonElement node;
            if(cloud)
            {
                if(!root.TryGetProperty("choices",out var choices) || choices.ValueKind!=JsonValueKind.Array || choices.GetArrayLength()==0) return;
                var choice=choices.EnumerateArray().FirstOrDefault(x=>x.ValueKind==JsonValueKind.Object && (!x.TryGetProperty("index",out var index) || index.ValueKind==JsonValueKind.Number && index.TryGetInt32(out int n) && n==0));
                if(choice.ValueKind!=JsonValueKind.Object)return;
                var finish=Get(choice,"finish_reason");
                if(finish!="") {end=finish;Finished=true;}
                if(!choice.TryGetProperty("delta",out node))
                {
                    if(choice.TryGetProperty("message",out var reply) && !Seen)WholePacket(json,reply,choice);
                    return;
                }
            }
            else
            {
                if(Yes(root,"done")) {end=Get(root,"done_reason");Finished=true;Terminal=true;}
                if(!root.TryGetProperty("message",out node)) return;
                if(!root.TryGetProperty("done",out _) && !Seen) {WholePacket(json,node);return;}
            }
            if(node.ValueKind!=JsonValueKind.Object) return;
            Seen=true;
            if(node.TryGetProperty("tool_calls",out var tools) && tools.ValueKind==JsonValueKind.Array) Tools(tools);
            if(cloud) reasoning.Append(Get(node,"reasoning_content"));
            string delta=Content(node);
            if(delta.Length==0) return;
            content.Append(delta);
            if(content.Length>262144) throw new ChatIssue("模型回复太长，请分段提问。");
            if(paint==0 || Stopwatch.GetElapsedTime(paint).TotalMilliseconds>=38) Draw();
        }

        void Draw()
        {
            if(calls.Count>0 || content.Length==0) return;
            paint=Stopwatch.GetTimestamp();
            var safe=ReplyText.Preview(content.ToString());
            if(safe.Length>0 && previous!=safe)
            {
                previous=safe;
                show(safe);
            }
        }

        public byte[] Result()
        {
            if(Whole!=null) return Whole;
            if(!Seen || !Finished) throw new ChatIssue("回复传输中断，原消息已保留。");
            Draw();
            var message=new JsonObject {["role"]="assistant",["content"]=content.ToString()};
            if(calls.Count>0)
            {
                var tools=new JsonArray();
                foreach(var t in calls.Values)
                {
                    if(string.IsNullOrEmpty(t.Name) || t.Args.Length==0) throw new ChatIssue("工具参数不完整。");
                    var args=t.Args.ToString();
                    var f=new JsonObject{["name"]=t.Name,["arguments"]=cloud ? JsonValue.Create(args) : JsonNode.Parse(args)};
                    tools.Add(new JsonObject{["id"]=t.Id,["type"]="function",["function"]=f});
                }
                message["tool_calls"]=tools;
                if(reasoning.Length!=0) message["reasoning_content"]=reasoning.ToString();
            }
            var final=cloud?new JsonObject{["choices"]=new JsonArray(new JsonObject{["message"]=message,["finish_reason"]=end})}:
                new JsonObject{["message"]=message,["done"]=true,["done_reason"]=end};
            return JsonSerializer.SerializeToUtf8Bytes(final);
        }
    }

    public static async Task<byte[]> Read(Stream stream,bool cloud,Action<string> show,CancellationToken token)
    {
        var packet=new Packet(cloud,show);
        using var reader=new StreamReader(stream,new UTF8Encoding(false,true),false,4096,true);
        var chunk=new char[4096];
        var line=new StringBuilder();
        var multiline=new StringBuilder();
        int count=0;
        bool eventData=false,cr=false;
        void CompleteLine()
        {
            if(multiline.Length==0)return;
            try {packet.Feed(multiline.ToString());}
            catch(JsonException){throw new ChatIssue("回复数据不完整，问题已保留。");}
            multiline.Clear();
            eventData=false;
        }
        void Accept()
        {
            string raw=line.ToString().Trim().TrimStart('\ufeff');
            line.Clear();
            if(raw.Length==0)
            {
                if(eventData)CompleteLine();
                return;
            }
            if(raw.StartsWith(':') || raw.StartsWith("event:") || raw.StartsWith("id:") || raw.StartsWith("retry:")) return;
            bool sse=raw.StartsWith("data:",StringComparison.Ordinal);
            if(sse)raw=raw[5..].Trim();
            if(raw.Length==0)return;
            if(multiline.Length>0)
            {
                if(eventData!=sse)throw new ChatIssue("回复格式中途改变，问题已保留。");
                multiline.Append('\n').Append(raw);
                return;
            }
            try { packet.Feed(raw); }
            catch(JsonException) when((sse || !packet.Seen) && raw.StartsWith('{'))
            {
                eventData=sse;
                multiline.Append(raw);
            }
            catch(JsonException){throw new ChatIssue("没有读到完整的模型回复，问题已保留。");}
        }
        while(!packet.Terminal)
        {
            int n=await reader.ReadAsync(chunk.AsMemory(),token).ConfigureAwait(false);
            if(n==0) break;
            count+=Encoding.UTF8.GetByteCount(chunk,0,n);
            if(count>ResponseLimit) throw new ChatIssue("模型回复太长，请分段提问。");
            for(int k=0;k<n && !packet.Terminal;k++)
            {
                var ch=chunk[k];
                if(ch=='\r' || ch=='\n' && !cr) Accept();
                else if(ch!='\n') line.Append(ch);
                cr=ch=='\r';
            }
        }
        if(line.Length>0) Accept();
        CompleteLine();
        token.ThrowIfCancellationRequested();
        return packet.Result();
    }
}
