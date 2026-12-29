using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using PetNest.Frames;
using AuthoringMap=PetNest.Frames.Map;

namespace PetNest.Harbor;

internal sealed record FrameModel(string Endpoint="",string Name="",string Token="")
{
    internal bool Configured=>Endpoint.Length>0 && Name.Length>0;

    internal static string Route(string input)
    {
        string url=input.Trim().TrimEnd('/');
        if(!Uri.TryCreate(url,UriKind.Absolute,out var uri) || uri.Scheme is not ("http" or "https") ||
            uri.Host.Length==0 || uri.UserInfo.Length>0 || uri.Query.Length>0 || uri.Fragment.Length>0 ||
            url.Any(char.IsControl) || url.Contains('\\') || url.Length>600)
            throw new InvalidDataException("请填视觉服务的地址，如 https://example.org/v1。");
        if(uri.Scheme=="http" && !uri.IsLoopback && !LocalNetwork(uri.Host))
            throw new InvalidDataException("公网服务请用 HTTPS 地址。本机服务可填 http://127.0.0.1:端口/v1。");
        if(uri.AbsolutePath=="/")url+="/v1";
        if(!url.EndsWith("/chat/completions",StringComparison.OrdinalIgnoreCase))url+="/chat/completions";
        return new Uri(url).AbsoluteUri;
    }
    static bool LocalNetwork(string host)
    {
        if(!IPAddress.TryParse(host,out var address))return false;
        var bytes=address.GetAddressBytes();
        return bytes.Length==4 && (bytes[0]==10 || bytes[0]==172 && bytes[1] is >=16 and <=31 || bytes[0]==192 && bytes[1]==168);
    }
    static byte[] Purpose(string endpoint)=>Encoding.UTF8.GetBytes("PetNest/FramePress/v1\n"+endpoint);
    internal static FrameModel Create(FrameModel last,string address,string name,string secret,bool forget)
    {
        string url=Route(address);name=name.Trim();secret=secret.Trim();
        if(name.Length is <1 or >180 || name.Any(char.IsControl))throw new InvalidDataException("请填写视觉模型 ID。");
        if(secret.Length>1024 || secret.Any(c=>c is <'!' or >'~'))throw new InvalidDataException("请检查密钥是否包含空格或换行。");
        if(secret.Length==0 || forget)return new(url,name,!forget && last.Endpoint==url?last.Token:"");
        var data=Encoding.UTF8.GetBytes(secret);
        try{return new(url,name,Convert.ToBase64String(ProtectedData.Protect(data,Purpose(url),DataProtectionScope.CurrentUser)));}
        finally{CryptographicOperations.ZeroMemory(data);}
    }
    string Key()
    {
        if(Token.Length==0)return "";
        try
        {
            byte[] plain=ProtectedData.Unprotect(Convert.FromBase64String(Token),Purpose(Endpoint),DataProtectionScope.CurrentUser);
            try{return Encoding.UTF8.GetString(plain);}
            finally{CryptographicOperations.ZeroMemory(plain);}
        }
        catch(Exception e) when(e is CryptographicException or FormatException)
        {throw new InvalidDataException("读不到动画模型密钥，请重新填写。");}
    }

    // 动画模型只有本次去底后的素材和定位要求。没有聊天记录、角色设置、工具或重试请求。
    internal async Task<AuthoringMap> Ask(Portrait image,string mode,CancellationToken cancel,HttpMessageHandler? test=null)
    {
        if(!Configured || Route(Endpoint)!=Endpoint)throw new InvalidDataException("请先配置能看图的模型。");
        using var http=test==null?new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=!new Uri(Endpoint).IsLoopback}):new HttpClient(test,false);
        http.Timeout=Timeout.InfiniteTimeSpan;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromMinutes(6));
        string command=Direction.Task(mode);
        object[] parts=[new{type="text",text=command},
            new{type="image_url",image_url=new{url="data:image/png;base64,"+Convert.ToBase64String(image.Reference)}}];
        object[] messages=[new{role="system",content=Direction.System},new{role="user",content=parts}];
        var uri=new Uri(Endpoint);
        const int limit=16384;
        bool native=uri.IsLoopback && uri.Port==11434 && uri.AbsolutePath=="/v1/chat/completions" &&
            Name.StartsWith("qwen3-vl",StringComparison.OrdinalIgnoreCase);
        var body=new Dictionary<string,object>{{"model",Name},{"messages",messages},{"stream",false}};
        if(native)
        {
            body["messages"]=new object[]{messages[0],new{role="user",content=command,images=new[]{Convert.ToBase64String(image.Reference)}},
                new{role="assistant",content="<think>\n\n</think>\n\n"}};
            body["think"]=false;
            body["format"]=BoxPlan.Schema(mode);
            body["options"]=new{num_predict=limit,temperature=0};
        }
        else
        {
            body["max_tokens"]=limit;
            if(uri.Host=="api.deepseek.com")body["thinking"]=new{type="disabled"};
        }
        using var request=new HttpRequestMessage(HttpMethod.Post,native?new Uri(uri,"/api/chat"):uri);
        string key=Key();
        if(key.Length>0)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        request.Content=new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(body));
        request.Content.Headers.ContentType=new MediaTypeHeaderValue("application/json");
        try
        {
            using var reply=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false);
            if(!reply.IsSuccessStatusCode)throw new InvalidDataException((int)reply.StatusCode switch
            {
                401 or 403=>"视觉服务未授权。请检查动画模型的密钥和访问权限。",
                404=>"找不到视觉接口。请核对服务地址和模型 ID。",
                400 or 415 or 422=>"模型未接受图片。请选用支持 Chat Completions 图片输入的视觉模型。",
                413=>"视觉服务不接受这张图的大小。请缩小立绘再试。",
                429=>"视觉服务已限流或额度用尽。可稍后再试，或导入已有方案。",
                >=300 and <400=>"服务地址发生跳转。请填写最终的 Chat Completions 地址。",
                _=>$"视觉服务返回 {(int)reply.StatusCode}。请检查连接后重试。"
            });
            using var stream=await reply.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            using var ms=new MemoryStream();
            var buffer=new byte[8192];int len;
            while((len=await stream.ReadAsync(buffer,timeout.Token).ConfigureAwait(false))>0)
            {
                if(ms.Length+len>1024*1024)throw new InvalidDataException("视觉服务返回内容过长。只需返回 JSON 动作方案。");
                ms.Write(buffer.AsSpan(0,len));
            }
            using var doc=JsonDocument.Parse(ms.ToArray());
            var choice=native?doc.RootElement:doc.RootElement.GetProperty("choices")[0];
            bool capped=choice.TryGetProperty(native?"done_reason":"finish_reason",out var reason) && reason.ValueKind==JsonValueKind.String && reason.GetString() is "length" or "max_tokens";
            var message=choice.GetProperty("message");
            message.TryGetProperty("content",out var value);
            string? result=value.ValueKind switch
            {
                JsonValueKind.String=>value.GetString(),
                JsonValueKind.Array=>string.Concat(value.EnumerateArray().Where(t=>t.TryGetProperty("type",out var k)&&k.GetString()=="text").Select(x=>x.GetProperty("text").GetString())),
                _=>null
            };
            if(capped)
            {
                bool thinking=new[]{"thinking","reasoning","reasoning_content"}.Any(k=>message.TryGetProperty(k,out var field) && field.ValueKind==JsonValueKind.String && !string.IsNullOrWhiteSpace(field.GetString()));
                if(string.IsNullOrWhiteSpace(result) && thinking)
                    throw new InvalidDataException("思考已耗尽输出额度，没收到动作方案。请在模型服务中关闭思考或调高输出上限。");
                throw new InvalidDataException("动作方案达到输出上限，服务提前结束了回复。请检查服务端的输出限制。");
            }
            if(string.IsNullOrWhiteSpace(result))throw new InvalidDataException("模型没有返回动作方案。请检查图片输入和输出格式。");
            return Direction.Ensure(result,mode);
        }
        catch(OperationCanceledException) when(!cancel.IsCancellationRequested){throw new InvalidDataException("视觉服务六分钟内未返回方案。可换个模型或导入方案。");}
        catch(HttpRequestException){throw new InvalidDataException("连不上视觉服务。请检查服务地址和运行状态。");}
        catch(Exception e) when(e is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
        {throw new InvalidDataException("没有读到模型的消息。请确认服务支持 Chat Completions。");}
    }
}

public sealed partial class HarborPanel
{
    static string? DirectorFile(Window host)=>Sunrise.Read<bool>(host,"demo")?null:
        Path.Combine(Sunrise.Read<string>(host,"profile"),"frame-press.json");
    internal static FrameModel LoadDirector(Window host)
    {
        string? path=DirectorFile(host);
        if(path==null || !File.Exists(path))return new();
        try
        {
            if(new FileInfo(path).Length<=16384 &&
               JsonSerializer.Deserialize<FrameModel>(File.ReadAllBytes(path)) is {Name.Length:>0 and <=180,Endpoint.Length:>0,Token.Length:<=4096} item &&
               FrameModel.Route(item.Endpoint)==item.Endpoint)return item;
        }
        catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException or JsonException){}
        throw new InvalidDataException("动画模型设置无法读取。请重新配置，或用本地模板试做。");
    }
    internal static void SaveDirector(Window host,FrameModel value)
    {
        if(DirectorFile(host) is not string file)return;
        if(!value.Configured){if(File.Exists(file))File.Delete(file);}
        else AtomicBytes(file,JsonSerializer.SerializeToUtf8Bytes(value));
    }
}
