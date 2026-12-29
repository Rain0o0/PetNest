using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Providers;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    sealed class InMemoryHttp : HttpMessageHandler
    {
        public readonly List<JsonElement> Bodies=[];
        public readonly Queue<object> Results=[];
        public int Inspections;
        public bool RefuseRemote;
        public HttpStatusCode Code=HttpStatusCode.OK;
        public JsonElement Last => Bodies[^1];
        public string LastText => string.Join("\n",Last.GetProperty("messages").EnumerateArray().Select(m=>m.GetProperty("content").ToString()));
        public void Local(string content) => Results.Enqueue(new {message=new {role="assistant",content},done_reason="stop"});
        public void Cloud(string content) => Results.Enqueue(new {choices=new[]{new{message=new{role="assistant",content},finish_reason="stop"}}});
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var path=request.RequestUri!;
            var payload=request.Content!.ReadAsStringAsync(ct).GetAwaiter().GetResult();
            using var json=JsonDocument.Parse(payload);
            object response;
            if(path.AbsolutePath=="/api/show")
            {
                Inspections++;
                response=new {capabilities=new[]{"completion","tools","vision","thinking"},remote_host=RefuseRemote?"not-local":"",
                    model_info=new Dictionary<string,int>{{"mock.context_length",4096}}};
            }
            else
            {
                Bodies.Add(json.RootElement.Clone());
                response = Code==HttpStatusCode.OK ? Results.Dequeue() : new {error="mock"};
            }
            return Task.FromResult(new HttpResponseMessage(Code){Content=new StringContent(JsonSerializer.Serialize(response),Encoding.UTF8,"application/json")});
        }
    }

    internal void SunWire()
    {
        var http=new InMemoryHttp();
        using var provider=new ModelGateway(http);
        var client=new DialogSession(pet,provider);
        var local=LocalChat;
        DialogResult Ask(string question,ChatOptions o,Attachment? image=null) => client.SendAsync(question,o,image).GetAwaiter().GetResult();
        save.Remember("偏好","示例摘录蓝色");
        http.Local("{\"reply\":\"<analysis>中间记录</analysis>第一条正文。\",\"emotion\":\"happy\"}");
        var first=Ask("从哪里入手？",local);
        Require(first.Reply?.Body=="第一条正文。" && client.Proposal?.Intent.Emotion=="happy","decoded local response "+first.Error+" "+first.Reply?.Body);
        Require(http.Inspections==1 && http.Bodies.Count==1 && http.Last.GetProperty("options").GetProperty("num_ctx").GetInt32()==4096 &&
            http.Last.GetProperty("tools").GetArrayLength()==3 && http.LastText.Contains("示例摘录蓝色") && save.UsedCalls(client.Month)==0,"local request contract");
        string stable=http.Last.GetProperty("messages")[0].GetProperty("content").GetString()!;
        pet.Care(22);
        http.Local("第二条正文。");
        Require(Ask("现在呢？",local).Reply!=null && http.LastText.Contains("饱腹31/100") && !http.LastText.Contains("饱腹75/100") &&
            http.Last.GetProperty("messages")[0].GetProperty("content").GetString()==stable,"static prefix changed with live state");
        http.RefuseRemote=true;
        int count=http.Bodies.Count;
        var rejected=Ask("请检查能力。",local);
        Require(rejected.Reply==null && http.Bodies.Count==count && rejected.Error!.Contains("远程模型"),"cached past local-only check");
        http.RefuseRemote=false;
        http.Local("这一次没有附加工具。");
        Require(Ask("短问题",local with {Window=2048,MaxReply=768}).Reply!=null && !http.Last.TryGetProperty("tools",out _) &&
            http.LastText.Contains("饱腹31"),"small context fallback");
        Console.WriteLine("Ollama: capacity 8192→4096, tools=3, stable prefix, status 75→31, remote-model recheck blocked, narrow window drops tools");

        provider.SetCloudKey(Guid.NewGuid().ToString("N"));
        var deep=local with {Provider=Backend.DeepSeek,CloudFacts=true,CloudMemory=false,Think=true,MonthlyCalls=8};
        http.Results.Enqueue(new {choices=new[]{new{message=new {role="assistant",content="",reasoning_content="tool preparation",
            tool_calls=new[]{new{id="j-1",type="function",function=new{name="find",arguments="{\"topic\":\"job\"}"}}}},finish_reason="tool_calls"}}});
        http.Cloud("没有可展示的工作记录。");
        var answer=Ask("帮我看看最近的记录。",deep);
        Require(answer.Reply!=null && answer.Reply.Source.Contains("共请求 2 次") && save.UsedCalls(client.Month)==2,"cloud tool count "+answer.Error);
        var messages=http.Last.GetProperty("messages");
        int end=messages.GetArrayLength()-1;
        Require(messages[end].GetProperty("tool_call_id").GetString()=="j-1" && messages[end-1].GetProperty("reasoning_content").GetString()=="tool preparation" &&
            http.Last.GetProperty("thinking").GetProperty("type").GetString()=="enabled" && !http.LastText.Contains("示例摘录蓝色"),"tool round trip and memory permissions");
        http.Cloud("新的话题只看文字。");
        Require(Ask("换个话题。",deep with {CloudFacts=false}).Reply!=null && !http.LastText.Contains("饱腹31") &&
            !http.LastText.Contains("没有可展示") && !http.LastText.Contains("tool preparation") && !http.Last.TryGetProperty("tools",out _),"revoked facts reintroduced");
        var photo=new Attachment([101,102,103,104],"模拟选图",false,false);
        count=http.Bodies.Count;
        Require(Ask("仅测拒绝。",deep,photo).Reply==null && http.Bodies.Count==count && save.UsedCalls(client.Month)==3,"unauthorized image");
        Require(Ask("配额限制。",deep with {MonthlyCalls=3}).Reply==null && http.Bodies.Count==count && save.UsedCalls(client.Month)==3,"quota");
        Console.WriteLine("DeepSeek: 2-hop tool ids preserved, reasoning confined to tool round, permissions revoked, image blocked, simulated 3-call quota held");

        var compat=local with {Provider=Backend.Compatible,CustomModel="local-fixture",Endpoint="https://fixture.invalid/v1",CustomVision=true,
            CloudImages=true,CloudMemory=true,CustomTools=false};
        provider.SetCloudKey(Guid.NewGuid().ToString("N"),compat.Endpoint);
        http.Cloud("图片示例一。");
        var attachment=Ask("这是哪张图？",compat,photo);
        Require(attachment.Reply?.Photo==true && http.Last.GetProperty("model").GetString()=="local-fixture" &&
            http.Last.GetProperty("max_tokens").GetInt32()==compat.MaxReply && http.LastText.Contains("image_url") &&
            !http.Last.TryGetProperty("tools",out _),"compatible picture "+attachment.Error);
        http.Cloud("只保留文字。");
        Require(Ask("下一句。",compat).Reply!=null && !http.LastText.Contains("image_url") && http.LastText.Contains("历史附图未重发。"),"previous image resent");
        http.Code=HttpStatusCode.TooManyRequests;
        var failed=Ask("频率限制下的草稿",compat);
        Require(failed.Error?.Contains("频繁")==true && save.Draft(compat.Route)=="频率限制下的草稿" && !client.Busy && save.UsedCalls(client.Month)==6,"rate limit draft");
        Require(http.Results.Count==0 && http.Bodies.Count==9,"unexpected requests");
        Console.WriteLine($"Compatible: manual photo only once, 429 draft kept, simulated cloud calls={save.UsedCalls(client.Month)}; serialized bodies={http.Bodies.Count}; no external transport");
        CheckHidden();
    }

    internal void SunBudget()
    {
        var o=LocalChat;
        var rows=Enumerable.Range(1,40).Select(i=>Sample(i,o.Route)).ToList();
        int total=0,rejected=0,peak=0;
        foreach(int window in new[]{2048,4096,8192,32768})
        foreach(int cap in new[]{2048,4096,32768})
        foreach(int length in new[]{12,120,600,1500,8000})
        foreach(bool image in new[]{false,true})
        foreach(bool auto in new[]{false,true})
        foreach(bool allow in new[]{false,true})
        {
            var opt=o with {Window=window,Reading=allow?ReadMode.Allow:ReadMode.Deny};
            var features=Caps with {Context=cap};
            string text=new string('问',length-2)+"内容";
            var photo=image?new Attachment([5,6,7,8],"示例",false,true):null;
            var key=new object();
            bool tools=Conversation.AllowTools(allow,opt,features,text,photo);
            total++;
            try
            {
                var p=Conversation.Build(opt,features,text,"本地时间 内部样本",rows,photo,tools,"生活数据样本","记忆样本","",key,auto);
                var use=Conversation.Last(key)!;
                Require(p[0].Role=="system" && p[^1].Role=="user" && p[^1].Text.EndsWith(text) && use.Input<=use.Limit &&
                    use.Limit==Math.Min(window,cap)-512-200-(tools?460:0) && use.Recent<=(auto?1:4) && use.Abstracts<=7,"budget or loss");
                Require(p.Count(m=>m.Photo!=null)==(image?1:0),"photo count");
                if (!allow) Require(p.Count==2 && !p.Any(m=>m.Text.Contains("样本") || m.Text.Contains("次换盆")),"deny leak");
                peak=Math.Max(use.Input,peak);
            }
            catch(ChatIssue ex)
            {
                Require(Conversation.Last(key)==null && ex.Message.Contains("预算") && DialogText.Estimate(text)+(image?1024:0)+320 > Math.Min(window,cap)-512-200-(tools?460:0),"premature refusal "+ex.Message);
                rejected++;
            }
        }
        Require(total==480 && rejected>0 && rejected<total,"matrix incomplete");
        Console.WriteLine($"prompt matrix={total}; accepted={total-rejected}; oversize safely rejected={rejected}; peak estimate={peak}");
        var session=new object();
        var chat=o with {Window=4096};
        var packed=Conversation.Build(chat,Caps,"请保留我的原话","实时状态",rows,null,true,"","","",session,false);
        var use0=Conversation.Last(session)!;
        var ticket=new ToolUse("call-1","find","{\"topic\":\"job\"}");
        packed.Add(new ChatPiece("assistant","",null,null,JsonSerializer.SerializeToElement(new{role="assistant",tool_calls=new[]{ticket}})));
        packed.Add(new ChatPiece("tool",new string('x',(use0.Limit-use0.Input+260)*2),null,ticket));
        Conversation.TrimTools(packed,chat,Caps,true,session);
        var use1=Conversation.Last(session)!;
        Require(use1.Recent<use0.Recent && use1.Input<=use1.Limit && packed[^3].Text.EndsWith("请保留我的原话") &&
            packed[^2].ToolEnvelope.HasValue && packed[^1].ResultOf==ticket,"trimming tool pair");
        packed[^1]=packed[^1] with {Text=packed[^1].Text+new string('x',2*(use1.Limit-use1.Input+use1.Recent*250+60))};
        Conversation.TrimTools(packed,chat,Caps,true,session);
        var use2=Conversation.Last(session)!;
        Console.WriteLine($"tool pressure: {use0}; {use1}; {use2}");
        Require(use2.Recent==0 && use2.Abstracts==1 && use2.Summarized==40 && use2.Removed==0 && use2.Input<=use2.Limit && packed[^3].Text.EndsWith("请保留我的原话") &&
            packed[^2].ToolEnvelope.HasValue && packed[^1].ResultOf==ticket ,"compact history keeps all turns within remaining tool budget");
        Console.WriteLine($"tool growth: raw {use0.Recent}→{use1.Recent}→0, summaries {use0.Abstracts}→{use2.Abstracts} covering {use2.Summarized} turns, original question and call/result pair preserved");
        CheckHidden();
    }
}
