using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using PetNest.Frames;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 走本机环回端口，而不是替换传输层，检查无密钥视觉模型实际收到的图片和单段请求。
    static async Task VisualEndpoint(Portrait photo)
    {
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var ct=limit.Token;
        using var port=new TcpListener(IPAddress.Loopback,0);
        port.Start(1);
        var server=(IPEndPoint)port.LocalEndpoint;
        var model=FrameModel.Create(new(),"http://127.0.0.1:"+server.Port,"local-illustrator","",false);
        var query=model.Ask(photo,"a053",ct);
        using var connection=await port.AcceptTcpClientAsync(ct);
        using var stream=connection.GetStream();
        using var lines=new StreamReader(stream,Encoding.Latin1,false,4096,true);
        Require(await lines.ReadLineAsync(ct)=="POST /v1/chat/completions HTTP/1.1","vision HTTP path");
        int length=0;
        while(await lines.ReadLineAsync(ct) is string header && header.Length>0)
        {
            Require(!header.StartsWith("Authorization:",StringComparison.OrdinalIgnoreCase),"unexpected model key");
            if(header.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))length=int.Parse(header[15..]);
        }
        Require(length is >100 and <2000000,"vision post length");
        var wire=new char[length];
        Require(await lines.ReadBlockAsync(wire,ct)==length,"short body");
        using var payload=JsonDocument.Parse(Encoding.Latin1.GetBytes(wire));
        var root=payload.RootElement;
        var body=root.GetProperty("messages")[1].GetProperty("content");
        Require(body[1].GetProperty("image_url").GetProperty("url").GetString()=="data:image/png;base64,"+Convert.ToBase64String(photo.Reference) &&
            body[0].GetProperty("text").GetString()==Direction.Task("a053") && root.GetProperty("max_tokens").GetInt32()==16384 &&
            root.GetProperty("model").GetString()==model.Name && !root.GetProperty("stream").GetBoolean(),"vision outbound");
        var plan=Direction.Ensure(SampleRig,"a053");
        var sample=plan with {Motions=new(){{"work",plan.Motions["work"]}}};
        var answer=JsonSerializer.SerializeToUtf8Bytes(new{choices=new[]{new{finish_reason="stop",message=new{role="assistant",
            content=new[]{new{type="text",text=sample.Save()}}}}}});
        await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: "+answer.Length+"\r\n\r\n"),ct);
        await stream.WriteAsync(answer,ct);
        var received=await query;
        Require(sample.Save()==received.Save() && !port.Pending(),"vision response");
        Console.WriteLine("PASS loopback: one request, cropped PNG matches, no key, no session, 16384 token limit, parsed text parts");
    }
}
