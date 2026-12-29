using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Harbor;
using PetNest.Providers;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static ChatOptions CloudFixture=>LocalChat with{Provider=Backend.Compatible,CustomModel="studio-test",CustomVision=true,
        Endpoint="https://fixture.invalid/v1/chat/completions",CloudImages=true,CloudFacts=true,CloudMemory=true,Screen=true,ChatLife=true,Think=false};
    const string Backticks="\u0060\u0060\u0060";
    const string Structured="**摊开图纸**先看窗台上这两盆。\n## 周末的浇水记录\n| 花盆 | 相对湿度 | 位置 |\n| --- | --- | --- |\n| 薄荷 | 48% | 南窗 |\n| 迷迭香 | 72% | 书桌 |\n- [x] 称重\n- [ ] 复测\n> 读数来自同一只仪表。\n"+Backticks+"csharp\nvar total = 24;\n"+Backticks+"\n明天再比一次。";
    Button ChatToggle()=>All<Button>(Find<Panel>("Composer")).Single(b=>Id(b)=="chat.speech");

    internal void ChimeCheck()
    {
        Require(panel.Icon is BitmapSource {PixelWidth:64} && avatar.Icon is BitmapSource {PixelWidth:64},"native icon");
        prefs.Chat=CloudFixture;
        Go(5); Settle();
        Require(prefs.Voice.Mode==SpeechMode.Off,"initial voice");
        Click(ChatToggle());
        Require(prefs.Voice.Mode==SpeechMode.Windows,"chat on: "+Status);
        var cfg=prefs.Voice;
        Go(8);Settle();Hit("speech.enabled");
        Require(prefs.Voice.Mode==SpeechMode.Off,"settings off");
        Go(5);Settle();Click(ChatToggle());
        Require(prefs.Voice==cfg,"did not restore prior voice");
        Click(ChatToggle());
        Go(8); Hit("input.enable");Require(GetPrivate<bool>("enableMic"),"dictation toggle");
        panel.SessionLock(true);panel.SessionLock(false);
        Require(GetPrivate<bool>("enableMic"),"lock lost mic");
        Hit("voice.proactive");
        Require(prefs.Initiative.Enabled && !Buttons.Any(x=>x.Content?.ToString()?.Contains("主动云请求")==true),"cloud gate");
        Hit("contact.expand");
        Settle();
        Box("initiative.recent").Text="3";
        Hit("initiative.save");
        Require(Content.Contains("5–1440") && HarborPanel.GetContact(panel).Recent==20,"invalid range persisted");
        Hit("initiative.active");
        Box("initiative.recent").Text="60";
        Hit("initiative.save");
        Require(Content.Contains("5–59") && !HarborPanel.GetContact(panel).OnlyRecent,"no possible recent interval");
        Hit("initiative.active");
        Box("initiative.recent").Text="12";Box("initiative.idle").Text="77";
        Box("initiative.start").Text="22";Box("initiative.end").Text="6";
        Hit("initiative.working");
        SetOffset(BoundsOf(Button("initiative.save")).Top-486);
        Require(!Content.Contains("云端模型配本地声库") && !Content.Contains("本地模型 / 云端配"),"orphaned GPU help text");
        Picture("contact",1040,850);
        Hit("initiative.save");
        Require(HarborPanel.GetContact(panel) is {Recent:12,Idle:77,DuringWork:true} && prefs.Initiative is {QuietStart:22,QuietEnd:6},"timing save: "+Status);
        var recent=clock.Now;
        var work=HarborPanel.GetContact(panel);
        var at=HarborPanel.ContactTime(recent,prefs.Initiative with{LastHuman=recent},work,0);
        var slower=HarborPanel.ContactTime(recent,prefs.Initiative with{LastHuman=recent},work,2);
        var idle=HarborPanel.ContactTime(recent,prefs.Initiative with{LastHuman=recent.AddHours(-3)},work,0);
        Require(at.Next==recent.AddMinutes(12) && slower.Next==recent.AddMinutes(24) && idle.Next==recent.AddMinutes(77),"time calculations");
        var night=new DateTimeOffset(2026,12,23,21,55,0,TimeSpan.FromHours(8));
        Require(HarborPanel.ContactTime(night,prefs.Initiative with{LastHuman=night},work,0).Next==night.AddHours(8).AddMinutes(5),"quiet crossing");
        Go(7);Settle();
        Hit("model.screen");
        Require(!prefs.Chat.Screen,"screen not disabled");
        Hit("model.screen");
        Require(prefs.Chat.Screen,"duplicate confirmation for screen");
        HarborPanel.SavePlanner(panel,true);
        Require(!GetPrivate<bool>("askLocal") && HarborPanel.GetContact(panel).LocalPlanner,"planner used for a cloud model");
        var key=Guid.NewGuid().ToString("N");
        HarborPanel.StoreKey(panel,prefs.Chat,key);
        Require(GetPrivate<ModelGateway>("gateway").HasCloudKey,"credential not active");
        string current=HarborPanel.Origin(prefs.Chat);
        string file=HarborPanel.KeyPath(panel,current)!;
        Require(File.Exists(file) && HarborPanel.ReadKey(panel,current)==key &&
            !Encoding.UTF8.GetString(File.ReadAllBytes(file)).Contains(key),"credential persistence");
        Require(HarborPanel.ReadKey(panel,"https://different.invalid/v1/chat/completions")=="","credential crossed endpoints");
        var session=GetPrivate<DialogSession>("session");
        HarborPanel.SaveShelf(GetPrivate<PictureShelf>("gallery"),true,panel);
        Go(5);Settle();
        Require(Has("chat.history") || All<Button>(Find<Panel>("Composer")).Any(x=>Id(x)=="chat.context"),"context controls");
        var context=All<Button>(Find<Panel>("Composer")).First(b=>Id(b)=="chat.context");
        Click(context);
        var history=All<Button>(shell).First(b=>Id(b)=="chat.history");
        Click(history);
        Require(Conversation.Isolated(session),"history isolation");
        var local=Settings.Read(Path.Combine(folder,"isolated-settings.json"));
        var peer=new PetWindow(pet,local,folder);
        var next=new Studio(pet,peer,local,false,()=>{},folder);
        try
        {
            Require(HarborPanel.GetContact(next)==HarborPanel.GetContact(panel) && Sunrise.Read<bool>(next,"enableMic") &&
                Conversation.Isolated(Sunrise.Read<DialogSession>(next,"session")) && Sunrise.Read<PictureShelf>(next,"gallery").Multiple,"control restore");
            Require(Sunrise.Read<ModelGateway>(next,"gateway").HasCloudKey && local.Initiative.Enabled,"cold start key or talk");
            Require(!File.ReadAllText(Path.Combine(folder,"isolated-settings.json")).Contains(key),"plaintext key");
            HarborPanel.StoreKey(next,local.Chat,"");
            Require(!File.Exists(file) && !Sunrise.Read<ModelGateway>(next,"gateway").HasCloudKey,"clear key");
        }
        finally {next.Exit();peer.Close();}
        Console.WriteLine($"PASS chat+settings off/on/restore; microphone entry, history toggle, image shelf, cadence and encrypted key reopened. Scope=Windows account + profile + endpoint; delete=yes; 12/24/77 min, quiet 22-06; icon=2x64 dark={prefs.DarkMode}");
        CheckHidden();
    }

    static string Edge(string text,string? finish=null,string? reasoning=null)
    {
        var root=new{choices=new[]{new{index=0,delta=new{content=text,reasoning_content=reasoning},finish_reason=finish}}};
        return "data: "+JsonSerializer.Serialize(root)+"\r\n\r\n";
    }
    static string Segment(string text)=>JsonSerializer.Serialize(new{message=new{role="assistant",content=text},done=false})+"\n";
    static string ToolFrame(int index,string id,string name,string args,string? stop=null)
    {
        var call=new{index,id,type="function",function=new{name,arguments=args}};
        return "data: "+JsonSerializer.Serialize(new{choices=new[]{new{delta=new{tool_calls=new[]{call}},finish_reason=stop}}})+"\n\n";
    }
    sealed class ByteSlice(string text):MemoryStream(Encoding.UTF8.GetBytes(text))
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken token=default)=>base.ReadAsync(buffer[..Math.Min(3,buffer.Length)],token);
    }
    internal void ChimeProtocol()
    {
        var content=JsonSerializer.Serialize(new{reply=Structured,emotion="happy",memory="测试控制内容"});
        var safe=new List<string>();
        JsonElement Feed(string data,bool cloud=true)
        {
            var result=LiveWire.Read(new ByteSlice(data),cloud,safe.Add,default).GetAwaiter().GetResult();
            return JsonDocument.Parse(result).RootElement.Clone();
        }
        var stream=": heartbeat\n\n"+Edge("",reasoning:"不应显示")+Edge(content[..29])+Edge(content[29..],"stop")+"data: [DONE]\n";
        var whole=Feed(stream);
        Require(whole.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()==content &&
            safe.Count>0 && !safe.Any(s=>s.Contains("不应显示") || s.Contains("控制内容")||s.Contains("reply")||s.Contains("emotion")),"bad wire preview");
        for(int len=1;len<=content.Length;len++)
        {
            string partial=ReplyText.Preview(content[..len]);
            Require(partial.Length==0 || Structured.StartsWith(partial,StringComparison.Ordinal),"partial json leak @"+len+" "+partial);
        }
        var emoji="{\"reply\":\"蓝\\ud83d\\udc33色\\n好\",\"emotion\":\"happy\"}";
        for(int len=1;len<=emoji.Length;len++) Require("蓝🐳色\n好".StartsWith(ReplyText.Preview(emoji[..len])),"split emoji");
        var local=Feed(Segment("<think>内部")+Segment("思考</think>你好")+Segment("，海风。")+"{\"done\":true,\"done_reason\":\"stop\"}",false);
        Require(DialogText.Clean(local.GetProperty("message").GetProperty("content").GetString()!)=="你好，海风。" &&
            !safe.Any(x=>x.Contains("内部")),"streamed thought");
        var json=Feed("{\n \"choices\":[{\"message\":{\"content\":\"直接回复\"},\"finish_reason\":\"stop\"}]\n}");
        Require(json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()=="直接回复","json fallback");
        var tool=Feed(Edge("",reasoning:"hidden")+ToolFrame(0,"t1","read_","{\"ki")+ToolFrame(0,"","state","nd\":\"now\"}","tool_calls")+"data: [DONE]\n");
        var envelope=tool.GetProperty("choices")[0].GetProperty("message");
        var function=envelope.GetProperty("tool_calls")[0].GetProperty("function");
        Require(envelope.GetProperty("reasoning_content").GetString()=="hidden" && !safe.Any(x=>x.Contains("hidden")) &&
            function.GetProperty("arguments").GetString()=="{\"kind\":\"now\"}" && function.GetProperty("name").GetString()=="read_state","tool concatenation");
        bool stopped=false;
        try {Feed(Edge("中断时只显示，不存档"));} catch(ChatIssue){stopped=true;}
        Require(stopped,"unsealed stream committed");
        foreach(bool skip in new[]{true,false})
        {
            string spoken=SpeechText.PrepareWithOptions(Structured,skip);
            Require(spoken.Contains("明天再比一次") && spoken.Contains("两盆") && !spoken.Contains("窗 |") && !spoken.Contains("仪表") &&
                !spoken.Contains("复测") && !spoken.Contains("48") && !spoken.Contains("记录") && !spoken.Contains("total") &&
                spoken.Contains("摊开图纸")!=skip,"spoken markup "+spoken);
        }
        Require(SpeechText.PrepareWithOptions("## 参数\n- 转速\n> 外部引用\n"+Backticks+"c\nprint()\n"+Backticks,false)=="","no dialogue");
        const string extras="留着最后一句。\n品种 | 数量\n:--- | --:\n紫苏\\|薄荷 | 45.5％\n>不要念\n- 检查温度\n  保持通风\n~~~sql\nselect 1\n~~~\n下次再试。";
        var parts=ReplyText.Parts(extras);
        Require(parts.Select(p=>p.Kind).SequenceEqual(["text","table","quote","item","code","text"]) &&
            ReplyText.Cells(@"紫苏\|薄荷 | 45.5％").SequenceEqual(["紫苏|薄荷","45.5％"]),"GFM layout");
        Require(ReplyText.JustDialogue(extras)=="留着最后一句。\n下次再试。","spoken field material");
        var wide=Feed("\ufeff: test\rdata: {\"choices\":[\rdata: {\"delta\":{\"content\":[{\"type\":\"reasoning\",\"text\":\"思路\"},{\"type\":\"text\",\"text\":\"午安\"}]},\"finish_reason\":\"stop\"}]}\r\rdata: [DONE]\r\r");
        Require(wide.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()=="午安" && !safe.Any(s=>s.Contains("思路")),"multi-line SSE / CR");
        var blocks=Feed("{\"choices\":[{\"index\":1,\"message\":{\"content\":\"旁支\"}},{\"index\":0,\"message\":{\"content\":[{\"type\":\"reasoning\",\"text\":\"草稿\"},{\"type\":\"output_text\",\"text\":\"正文\"}]},\"finish_reason\":\"stop\"}]}");
        Require(blocks.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()=="正文","block content");
        foreach(string prefix in new[]{"[安","assist","<think reason=\"note\">思路","<tool_call>测试","<analysis>测试</analysis>"})Require(ReplyText.Preview(prefix)=="","preview protocol");
        Require(ReplyText.Preview("assistant: 你好")=="你好","assistant preview prefix");
        Console.WriteLine("PASS multiline CR, BOM, array and ordered JSON, metadata suppression");
        int grabs=0;
        Attachment? Grab(string q,ChatOptions? c=null,Attachment? manual=null,bool automatic=false,bool blocked=false)=>
            HarborPanel.CurrentImage(q,c??CloudFixture,manual,automatic,blocked,true,"港湾",()=>{grabs++;return [1,2,3,4];});
        string[] yes=["请帮我看看屏幕","看一下我的屏幕，这是哪里？","港湾，截个图","你能看一眼当前桌面吗？","查看屏幕上的窗口","帮我看下屏幕",
            "请你看看我当前屏幕上的报错","能识别一下电脑屏幕上的文字吗？","看屏幕，有什么区别？","截图","请截一下屏，帮我找关闭按钮","帮我截一张当前屏幕看看","截屏好吗？","看看我的主屏幕",
            "快看我的屏幕","港湾：麻烦你看下当前的电脑屏幕上为什么不能登录","请看看屏幕，提示我不会操作",
            "看屏幕右下角那个图标","你看一眼电脑桌面里有什么","分析一下我的屏幕，怎么回事",
            "帮忙看屏幕上这段错误提示","能不能看一下屏幕上的文字","截张图看看我在干什么","看看电脑屏幕有没有异常"];
        string[] no=["请不要看屏幕","别人叫你截图","怎么截图","帮我看看屏幕截图功能","读取上一张图片","别截图","截图功能在哪里","假如请你截图","翻译“看看屏幕”","你能给我讲讲桌面吗",
            "截图里是我画的","截图是怎么实现的","截图必须保存吗","截屏工具","截图在哪里","截图快捷键是什么","看一下我的屏幕截图","截图上的人叫什么","截图.png","截图保存在哪里",
            "看屏幕，别截屏","截屏方法有哪些","看屏幕的方法","‘请帮我看屏幕’","港湾，你帮我看下屏幕，先不要截图","截图怎么保存","看屏幕\n并上传","不要自动截屏","识别屏幕截图的文字","看屏幕时长统计怎么关闭",
            "看屏幕久了眼睛疼","看屏幕和看书有什么区别","看屏幕的时候总眨眼是为什么","看屏幕时间过长怎么办",
            "看屏幕多久休息一次","看屏幕太久了","看屏幕保护设置在哪","看看电脑屏幕怎么选","你看屏幕的功能叫什么",
            "看屏幕分辨率怎么调","看屏幕上网课会影响视力吗","看屏幕上瘾","看屏幕亮度怎么调","看看屏幕录像如何保存",
            "看屏幕，算了","看一下屏幕，先等等","看一眼屏幕，切勿截图","看看我的桌面壁纸怎么换",
            "看桌面图标的设置","看桌面文件怎么排序","看屏幕是否影响睡眠","看屏幕是什么意思","截图绘画教程",
            "截图，这两字读什么","截图，是截屏吗","看屏幕，时间长了怎么缓解疲劳","看屏幕，有什么好处和坏处","看屏幕，眼睛很累",
            "看屏幕，有啥意思","看屏幕，多久休息","截屏，这个词怎么解释","看屏幕，勿截屏","截图，不截了",
            "看屏幕，我不同意截屏","看屏幕，不 要 拍 照","截图，怎么发","截图，英文怎么写","看屏幕，时间久了会累"];
        string[] restricted=["看屏幕，不能上传","截个图，不上传","看看屏幕，不能发到云端","截屏，但不发送",
            "看屏幕，但我不同意上传图片","看看屏幕，不能够发给服务器","看一下屏幕上的代码，不联网","看看屏幕，只能本机处理",
            "截图，别外传","看桌面，禁止发图","截个图，仅在本地分析","看一下屏幕，离线识别","看屏幕，只留在本机",
            "帮我看下屏幕，不要把图片发给模型","截屏，local only","截屏，no upload","看屏幕，不 发 到 云 端","看看屏幕，不要把图传出去"];
        foreach(var q in yes) Require(Grab(q)?.Screen==true,q);
        foreach(var q in no) Require(Grab(q)==null,q);
        foreach(var q in restricted)
        {
            try { Grab(q);throw new InvalidOperationException("local-only message escaped: "+q); }
            catch(ChatIssue error) {Require(error.Message.Contains("只在本机"),"wrong screen restriction: "+q);}
        }
        var photo=new Attachment([1,2,3],"manual");
        Require(Grab("截图",manual:photo)==photo && Grab("截图",automatic:true)==null,"manual precedence");
        foreach(var c in new[]{CloudFixture with{Screen=false},CloudFixture with{CloudImages=false},CloudFixture with{CustomVision=false},CloudFixture})
        {
            bool denied=false;
            try {Grab("帮我看看屏幕",c,blocked:c==CloudFixture);}catch(ChatIssue){denied=true;}
            Require(denied,"unexpected capture");
        }
        Require(grabs==yes.Length,"screen leak");
        Require(Grab("看屏幕，只允许本机分析",LocalChat with {Screen=true})?.Screen==true &&
            Grab("看屏幕，不要截图也不要上传",LocalChat with {Screen=true})==null && grabs==yes.Length+1,"local request scope");
        Console.WriteLine($"PASS streaming SSE, NDJSON, UTF-8 (3 bytes/read), regular JSON, delta tools, truncated stream, partial reply frames={content.Length}, emoji. Speech: prose only, aside option x2. On-demand screen: {yes.Length} yes / {no.Length+6+restricted.Length} bypass or denied; local-only={restricted.Length}; mock capture; no network.");
    }

    sealed class PauseAfter(string first,string last):Stream
    {
        public TaskCompletionSource Resume=new(TaskCreationOptions.RunContinuationsAsynchronously);
        readonly MemoryStream a=new(Encoding.UTF8.GetBytes(first));
        readonly MemoryStream b=new(Encoding.UTF8.GetBytes(last));
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken token=default)
        {
            if(a.Position<a.Length) return a.Read(buffer.Span);
            await Resume.Task.WaitAsync(token).ConfigureAwait(false);
            return b.Read(buffer.Span);
        }
        public override bool CanRead=>true;
        public override bool CanSeek=>false;
        public override bool CanWrite=>false;
        public override long Length=>throw new NotSupportedException();
        public override long Position {get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush(){}
        public override int Read(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long length)=>throw new NotSupportedException();
    }

    sealed class PushHttp:HttpMessageHandler
    {
        public readonly Queue<Stream> Pending=[];
        public readonly List<JsonElement> Sent=[];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            if(request.RequestUri!.AbsolutePath=="/api/show")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content=new StringContent(
                    """{"capabilities":["completion","vision","tools"],"model_info":{"mock.context_length":8192}}""") });
            using var body=JsonDocument.Parse(request.Content!.ReadAsByteArrayAsync(token).GetAwaiter().GetResult());
            Sent.Add(body.RootElement.Clone());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StreamContent(Pending.Dequeue())});
        }
    }

    internal static int LiveNetwork(string path,bool dark)
    {
        _=PreviewApplication();
        using var fixture=new Screen(path,dark:dark,demo:false);
        fixture.CheckWire();
        return 0;
    }

    void CheckWire()
    {
        var dispatcher=Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        void Until(Func<bool> completed,string detail)
        {
            var deadline=DateTime.UtcNow.AddSeconds(6);
            do
            {
                dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                if(completed()) return;
                Thread.Sleep(5);
            }while(DateTime.UtcNow<deadline);
            throw new InvalidOperationException("timeout: "+detail+" / "+Status+" / "+Content[..Math.Min(290,Content.Length)]);
        }
        var http=new PushHttp();
        var old=GetPrivate<ModelGateway>("gateway");
        var provider=new ModelGateway(http);
        Field("gateway",provider);
        var session=new DialogSession(pet,provider);
        Field("session",session);
        old.Dispose();
        prefs.Chat=CloudFixture;
        provider.SetCloudKey(Guid.NewGuid().ToString("N"),prefs.Chat.Endpoint);
        Go(5);
        Settle(1030,810);
        var jpeg=new JpegBitmapEncoder();
        jpeg.Frames.Add(BitmapFrame.Create((BitmapSource)panel.Icon));
        using var image=new MemoryStream();
        jpeg.Save(image);
        var pic=new Attachment(image.ToArray(),"合成测试图",false,false,clock.Now);
        pic=pic with {Obtained=DateTimeOffset.Now};
        var shelf=GetPrivate<PictureShelf>("gallery");
        shelf.Prepare(prefs.Chat.Route,pic,DateTimeOffset.Now);
        Refresh();
        var source=JsonSerializer.Serialize(new {reply=Structured,emotion="happy",action=""});
        string first=source[..source.IndexOf("\\n",StringComparison.Ordinal)];
        var slow=new PauseAfter(Edge("",reasoning:"内部思考")+Edge(first),Edge(source[first.Length..],"stop")+"data: [DONE]\r\n");
        http.Pending.Enqueue(slow);
        Task Submit(string text)=>(Task)typeof(Studio).GetMethod("Submit",Private)!.Invoke(panel,[text])!;
        var waiting=Submit("看这张图，周末该怎么记录？");
        string Display()
        {
            Settle(1040,900);
            return string.Join(" ",All<TextBlock>(body).Select(t=>t.Text+" "+AutomationProperties.GetName(t)+" "+string.Concat(t.Inlines.OfType<System.Windows.Documents.Run>().Select(run=>run.Text))));
        }
        Until(()=>Display().Contains("两盆")||waiting.IsCompleted,"stream arrival");
        Require(!waiting.IsCompleted && session.Busy && save.Turns(prefs.Chat.Route).Count==0 &&
            !Content.Contains("内部思考") && !Content.Contains("reply"),"preview was committed or envelope flashed");
        Require(!Status.Contains("正在等"),"stale waiting notice during streaming");
        Picture("streaming",1040,864);
        slow.Resume.SetResult();
        Until(()=>waiting.IsCompleted,"stream end");
        waiting.GetAwaiter().GetResult();
        Settle(1040,882);
        var turns=save.Turns(prefs.Chat.Route);
        Require(turns.Count==1 && turns[0].Photo && turns[0].Body==Structured && shelf.Pending==null,"image final commit: "+Status);
        Require(http.Sent.Count==1 && http.Sent[0].GetProperty("stream").GetBoolean(),"request was not streamed");
        var messages=http.Sent[0].GetProperty("messages");
        Require(messages.GetArrayLength()==2 && messages[0].GetProperty("role").GetString()=="system" &&
            messages[0].GetProperty("content").GetString()!.Contains("Markdown") && messages[1].GetProperty("role").GetString()=="user" &&
            messages[1].ToString().Contains("image_url"),"wire roles");
        Picture("rendered",1040,930);
        Require(Display().Contains("72%") && Display().Contains("仪表") && Has("chat.copy.code") && !Content.Contains("| ---"),"markdown rendering");
        Picture("compact",816,755);
        var pending=new PauseAfter(Edge("未完的下一条"),Edge("不要发布","stop")+"data: [DONE]\n");
        http.Pending.Enqueue(pending);
        var next=Submit("第二条");
        Until(()=>Display().Contains("未完的下一条")||next.IsCompleted,"second response");
        Require(!http.Sent[1].GetProperty("messages").ToString().Contains("image_url"),"older image resent");
        typeof(Studio).GetMethod("StopDialog",Private)!.Invoke(panel,null);
        pending.Resume.TrySetResult();
        Until(()=>next.IsCompleted,"cancel");
        Require(save.Turns(prefs.Chat.Route).Count==1 && !session.Busy,"cancel commit");
        prefs.Chat=LocalChat;
        Refresh();
        var ollama=new PauseAfter(Segment("潮"),Segment("声入港。")+"{\"done\":true,\"done_reason\":\"stop\"}\n");
        http.Pending.Enqueue(ollama);
        var local=Submit("说四个字。");
        Until(()=>Display().Contains("潮")||local.IsCompleted,"local response");
        Require(!local.IsCompleted && session.Busy,"local streamed");
        ollama.Resume.SetResult();
        Until(()=>local.IsCompleted,"local end");
        Require(save.Turns(prefs.Chat.Route).Single().Body=="潮声入港。" && http.Sent[2].GetProperty("stream").GetBoolean(),"local chat");
        const string scenario="请帮我看一下我现在的屏幕，界面上显示了什么？";
        prefs.Chat=CloudFixture with { Provider=Backend.DeepSeek, Cloud="deepseek-flash", Window=5000, Think=false, Persona="模拟港口的图书管理员" };
        provider.SetCloudKey(Guid.NewGuid().ToString("N"));
        Refresh();
        int captures=0;
        var requested=HarborPanel.CurrentImage(scenario,prefs.Chat,null,false,false,provider.HasCloudKey,"港湾",()=>{captures++;return image.ToArray();});
        http.Pending.Enqueue(new ByteSlice(Edge("",reasoning:"跳过推理")+Edge("主屏里画的是一枚徽章。","stop")+"data: [DONE]\n"));
        using(var listener=LiveWire.Listen(_=>{}))
        {
            var read=session.SendAsync(scenario,prefs.Chat,requested);
            Until(()=>read.IsCompleted,"flash image");
            var outcome=read.GetAwaiter().GetResult();
            Require(captures==1 && outcome.Reply is {Photo:true,Body:"主屏里画的是一枚徽章。"},"flash image request "+outcome.Error);
        }
        var spec=http.Sent[3];
        var msgs=spec.GetProperty("messages");
        var info=msgs[0].GetProperty("content").GetString()!;
        var last=msgs[msgs.GetArrayLength()-1];
        Require(spec.GetProperty("model").GetString()=="deepseek-flash" && spec.GetProperty("stream").GetBoolean() &&
            spec.GetProperty("thinking").GetProperty("type").GetString()=="disabled" && !info.Contains(scenario) &&
            info.Contains(prefs.Chat.Persona) && info.Contains("Markdown") && msgs[0].GetProperty("role").GetString()=="system" &&
            last.GetProperty("role").GetString()=="user" && last.GetProperty("content")[0].GetProperty("text").GetString()!.Contains(scenario) &&
            last.GetProperty("content")[1].GetProperty("image_url").GetProperty("url").GetString()=="data:image/jpeg;base64,"+Convert.ToBase64String(image.ToArray()),"flash message split or image payload");
        http.Pending.Enqueue(new ByteSlice(Edge("继续说图标。","stop")+"data: [DONE]\n"));
        var follow=Submit("接着聊几句吧。");
        Until(()=>follow.IsCompleted,"flash follow up");
        follow.GetAwaiter().GetResult();
        Require(http.Sent.Count==5 && !http.Sent[4].GetProperty("messages").ToString().Contains("image_url") && save.Turns(prefs.Chat.Route).Count==2,"requested screen sent twice");
        prefs.Chat=prefs.Chat with{Screen=false};
        Refresh();
        const string refused="帮我看看屏幕，只在本地分析。";
        var restricted=Submit(refused);
        Until(()=>restricted.IsCompleted,"local-only request");
        restricted.GetAwaiter().GetResult();
        Require(http.Sent.Count==5 && save.Turns(prefs.Chat.Route).Count==2 && GetPrivate<string>("draft")==refused &&
            Status.Contains("只在本机"),"local-only request unexpectedly sent or lost: "+Status);
        Console.WriteLine("PASS explicit local-only request on cloud: no HTTP call; no capture; no turn; draft restored.");
        CheckHidden();
        Console.WriteLine("PASS DeepSeek Flash payload: stream, thinking disabled, persona under system, one synthetic JPEG under user, follow-up no image.");
        Console.WriteLine($"PASS active Studio.Submit, private desktop + HWND=0, image=one click, user+system, real SSE & NDJSON parsing before final, cancel=no write, attachment once, chart+code; synthetic HTTP only, dark={prefs.DarkMode}");
    }

    // 覆盖手动检查不修改状态、事件去重、三次未回应和重新开口；不向真实模型发送请求。
    internal void CheckInvites()
    {
        prefs.Chat=CloudFixture;
        Go(8);Settle();
        Hit("voice.proactive");
        Require(prefs.Initiative.Enabled,"enable");
        string Reason()=>HarborPanel.ContactReason(panel,pet,false)??HarborPanel.ContactQuestion(panel);
        void Report(Studio target,bool manual) => typeof(Studio).GetMethod("ScheduleNext",Private)!.Invoke(target,[manual]);
        void Configure(string key)
        {
            Go(8);
            if(!Has("initiative.save")) Hit("contact.expand");
            Hit("initiative."+key);Hit("initiative.save");
        }
        Require(Reason().Contains("小镇近况"),"idle");
        Configure("active");
        Require(Reason().Contains("没有对话"),"only recent");
        Report(panel,true);
        Require(Reason().Contains("上次的话题"),"chat follow up");
        Configure("active");Configure("chat");
        Require(Reason().Contains("还没有"),"event-only");
        prefs.Chat=prefs.Chat with {Reading=ReadMode.Ask};
        Require(Reason().Contains("需要允许"),"ask gate");
        prefs.Chat=CloudFixture;
        Full(20);
        Require(Reason().Contains("饿了"),"hunger");
        PierScene("UPDATE pet SET satiety=77 WHERE id=1");
        Require(Reason().Contains("心情偏低"),"mood");
        Full(94);
        pet.Start(pet.Book.Jobs["runner"]);
        Require(Reason().Contains("打工时不打扰"),"at work");
        pet.Pause();pet.Stop(pet.Current!.Key);
        Require(Reason().Contains("还没有"),"early stop treated as finish");
        pet.Start(pet.Book.Courses["code.1"]);Finish();
        Require(HarborPanel.ContactReason(panel,pet,true)==null && !HarborPanel.ContactQuestion(panel).StartsWith("刚结束"),"simulate changed state");
        Require(Reason().StartsWith("刚结束的活动"),"missed event "+Reason());
        Report(panel,false);
        Require(Reason().Contains("还没有"),"same completion twice");
        Report(panel,false);
        var schedule=GetPrivate<Initiative>("schedule");
        Require(schedule.Ignored==2,"ignored x2");
        Report(panel,false);
        Require(!GetPrivate<DispatcherTimer>("candidate").IsEnabled && HarborPanel.GetContact(panel).Misses==3,"3 unanswered");
        var local=Settings.Read(Path.Combine(folder,"isolated-settings.json"));
        var peer=new PetWindow(pet,local,folder);
        var next=new Studio(pet,peer,local,false,()=>{},folder);
        try
        {
            Require(Sunrise.Read<Initiative>(next,"schedule").Ignored==3 &&
                !Sunrise.Read<DispatcherTimer>(next,"candidate").IsEnabled,"reopened despite silence");
            Report(next,true);
            Require(Sunrise.Read<Initiative>(next,"schedule").Ignored==0 && Sunrise.Read<DispatcherTimer>(next,"candidate").IsEnabled &&
                HarborPanel.GetContact(next).Misses==0,"did not resume after reply");
            Require(HarborPanel.ContactReason(next,pet,false)?.Contains("还没有")==true,"re-open event duplication");
        }
        finally{next.Exit();peer.Close();}
        Console.WriteLine("PASS invitations: idle, follow-up, event only, reading gate, hunger/mood, busy, cancel, simulation, receipt dedup; 3 unanswered -> pause after restart -> reply resumes.");
    }
}
