using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Harbor;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    sealed class Scripted : IModelGateway
    {
        public bool HasCloudKey => false;
        public readonly Queue<Completion> Replies = new();
        public readonly List<CompletionRequest> Calls = [];
        public Task<string[]> LocalModels(CancellationToken token) => Task.FromResult(Array.Empty<string>());
        public Task<ModelFeatures> Inspect(ChatOptions options,CancellationToken token) => Task.FromResult(Caps);
        public Task<Completion> Complete(CompletionRequest request,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Calls.Add(request);
            return Task.FromResult(Replies.Dequeue());
        }
        public void Say(string line,string reason="stop") => Replies.Enqueue(new Completion(line,reason,[]));
        public void Query(int count)
        {
            var calls=Enumerable.Range(1,count).Select(i=>new ToolUse($"call{i}","find","{\"topic\":\"job\"}")).ToArray();
            Replies.Enqueue(new Completion("","tool_calls",calls,JsonSerializer.SerializeToElement(new{role="assistant",tool_calls=calls})));
        }
    }

    internal void SunUi()
    {
        Go(5);
        var field = Find<Panel>("Composer");
        var draft = All<TextBox>(field).First();
        Hit("chat.ask.food");
        Require(draft.Text.Contains("家常饭") && !Button("chat.ask.garden").IsEnabled, "suggestions must not send or replace a draft");
        draft.Text = "";
        var session = GetPrivate<DialogSession>("session");
        var offline = session.SendAsync("家常饭能补多少饱腹？",prefs.Chat).GetAwaiter().GetResult();
        Require(offline.Reply?.Body.Contains("只补到 35")==true,"offline policy: "+offline.Error+" "+offline.Reply?.Body);
        pet.Care(22);
        pet.Tend("meal");
        pet.Care(1);
        var blocked = session.SendAsync("为什么还没自动吃饭？",prefs.Chat).GetAwaiter().GetResult();
        Require(blocked.Reply?.Body.Contains("120 分钟")==true,"offline cooldown: "+blocked.Reply?.Body);
        string? denied = session.SendAsync("为什么还没自动吃饭？",prefs.Chat with {Reading=ReadMode.Deny}).GetAwaiter().GetResult().Reply?.Body;
        Require(denied!=null && !denied.Contains("120 分钟"),"offline read gate");
        Refresh();
        Picture("local");
        prefs.Chat=LocalChat;
        Refresh();
        Require(!session.Busy,"unexpected model request");
        var chooseImage = All<Button>(field).Single(b => Caption(b) == "选图");
        string hint = System.Windows.Automation.AutomationProperties.GetHelpText(chooseImage);
        Require(hint.Contains("20 MiB") && hint.Contains("4000 万像素") && hint.Contains("JPG") && hint.Contains("BMP"), "picture format help");
        Tap("guide.open");
        var card = All<Border>(shell).Single(b => Id(b) == "guide.card");
        Require(System.Windows.Automation.AutomationProperties.GetName(card).Contains("20 MiB"), "photo guide missing");
        Tap("guide.close");
        Console.WriteLine("PHOTO inline + guide: 20 MiB, 4000 万像素; no picker or model request");
        draft=All<TextBox>(field).First();
        draft.Text="输入框里的草稿";
        Tap("chat.context");
        Tap("chat.history");
        Require(Conversation.Isolated(session) && draft.Text=="输入框里的草稿","detached UI / draft");
        Tap("chat.clear");
        Require(Conversation.Isolated(session) && Content.Contains("本机摘要已清除"),"clear reset mode");
        Tap("chat.history");
        Require(!Conversation.Isolated(session),"restore UI");
        Tap("chat.context");
        draft.Text="";
        string[] logs = ["选取未开花的健壮枝条。","下端靠近节位，保留一到两片叶子。","容器底部需留排水孔。",
            "放在明亮散射光下，避免午后暴晒。","观察新叶和茎的硬度，不要频繁拔出检查。","介质微湿，避免长期积水。",
            "看到根系后逐步延长通风时间。","移到稍大的盆里，避免压实根系。","叶片坚挺后再增加光照。",
            "换盆后暂不施浓肥。","记录浇水量与叶片变化。","保留对照，观察根系恢复情况。"];
        var history = logs.Select((line,i)=>Sample(i,prefs.Chat.Route) with {Question=$"扦插记录 {i+1}：注意什么？",Body=line}).ToList();
        Conversation.Build(prefs.Chat,Caps,"扦插","",history,null,false,"","","",session,false);
        Conversation.Build(prefs.Chat,Caps,"关于扦插，为什么换盆后不宜立刻晒太阳？","",history,null,false,"","","",session,false);
        var sources = new List<string> {"同模型近期对话"};
        Conversation.Describe(sources,session);
        sources.Add("0.3 秒");
        var row=Sample(99,prefs.Chat.Route) with { Question="关于扦插，为什么换盆后不宜立刻晒太阳？",Body="换盆时根系可能受损，吸水能力会暂时下降。先放在有明亮散射光、通风的位置，等叶片恢复挺立再逐步增加光照。",
            At=pet.Now.ToUnixTimeMilliseconds(),Source=string.Join(" / ",sources) };
        save.CommitTurn(row);
        Refresh();
        Picture("chat");
        Hit("chat.details.s099");
        Require(Content.Contains("复用 7 条本地摘要"),"trace missing");
        Tap("chat.context");
        Picture("context");
        Hit("chat.preview");
        Require(Content.Contains("扦插记录") && Content.Contains("观察新叶"),"missing preview");
        Require(Caption(Button("chat.preview"))=="收起摘要","preview state label");
        Picture("summary");
        Hit("chat.preview");
        foreach(var size in new[]{(916,694),(720,530),(530,480),(455,455),(360,440)})
            InspectSize("context",size.Item1,size.Item2,false);
        Theme();
        Hit("chat.details.s099");
        Tap("chat.context");
        Picture("night");
        Picture("narrow",530,505);
        foreach(var size in new[]{(916,694),(720,530),(530,480),(455,455),(360,440)})
            InspectSize("context.dark",size.Item1,size.Item2,false);
        if (ShellButton("chat.clear").ActualWidth<1 || All<Border>(body).Single(b=>Id(b)=="chat.panel").Visibility!=Visibility.Visible)
            Tap("chat.context");
        Tap("chat.clear");
        Require(Conversation.Preview(session,prefs.Chat).Count==0 && !Has("chat.preview") && save.Turns(prefs.Chat.Route).Count==1,"cache or turn leaked on clear");
        Require(layoutProblems.Count==0,string.Join("; ",layoutProblems.Take(6)));
        Console.WriteLine("chat: prefill only, blocked draft overwrite, pantry cooldown, unauthorized read blocked, detach/clear/restore, trace, 2 themes × 5 sizes");
        Go(0);
        Require(Sunrise.Hungry(pet),"expected hungry");
        Picture("home-dark");
        Hit("home.room");
        Picture("room-dark");
        CheckHidden();
    }

    internal void SunChat()
    {
        Go(5);
        var o=LocalChat;
        var gateway=new Scripted();
        var session=new DialogSession(pet,gateway) {ActivityContext=()=>"\n本轮可选安排：示例班次。"};
        DialogResult Send(string line, ChatOptions? opts=null,bool allow=false,bool auto=false) =>
            session.SendAsync(line,opts??o,approveRead:allow,automatic:auto).GetAwaiter().GetResult();
        string Payload() => string.Join('\n',gateway.Calls[^1].Messages.Select(p=>p.Text));
        for(int i=1;i<=40;i++) save.CommitTurn(Sample(i,o.Route));
        save.CommitTurn(Sample(41,o.Route) with { Automatic=true,Body="不应进入对话的主动任务" });
        save.CommitTurn(Sample(42,o.Route+"-B") with { Body="其他模型内容" });
        gateway.Say("<analysis>草稿不可见</analysis>{\"reply\":\"先观察叶片。\",\"action\":\"meal\"}");
        var r=Send("关于换盆，你还记得什么？");
        Console.WriteLine($"model calls={gateway.Calls.Count} first={r.Reply?.Body} error={r.Error} source={r.Reply?.Source}");
        Require(r.Reply?.Body=="先观察叶片。" && r.Reply.Source.Contains("摘要") && session.Proposal?.Intent.Action=="meal","clean/intent");
        Require(Conversation.Preview(session,o).Count==7 && Conversation.Preview(session,o with {Reading=ReadMode.Ask}).Count==0,"preview read gate");
        Require(gateway.Calls.Count==1 && Payload().Contains("饱腹75/100") && Payload().Contains("家常饭") &&
            Payload().Contains("示例班次") && !Payload().Contains("其他模型内容") && !Payload().Contains("不应进入对话") && !Payload().Contains("草稿不可见"),"local source");
        var first=Conversation.Last(session)!;
        Require(first is {Recent:4,Abstracts:>0 and <=7,Reused:0,Hops:1} && first.Input<=first.Limit,"raw & extract limits: "+first);
        pet.Care(22);
        gateway.Say("新叶没有发黄。");
        var updated=Send("育苗状况有变化吗？");
        var second=Conversation.Last(session)!;
        Require(updated.Reply!=null && second.Reused>0 && second.Hops==1 && gateway.Calls.Count==2 &&
            Payload().Contains("饱腹31/100") && !Payload().Contains("饱腹75/100"),"stale state or extra completion: "+second);
        Console.WriteLine($"summary: {first}; next: {second}; state=75→31; two prompts, two completions");
        var row=save.Turns(o.Route,40,true).Last(t=>t.Id=="s038");
        save.Revise(row,"修改后的问题","更新后的记录。");
        gateway.Say("适合放在窗边。");
        Require(Send("换盆后的光照呢？").Reply!=null && !Payload().Contains("第38次换盆"),"edit invalidation");
        Conversation.Separate(session,true);
        gateway.Say("这一轮不带旧对话。");
        var separate=Send("试一下单轮。");
        Require(separate.Reply!=null && gateway.Calls[^1].Messages.Count==2 && !Payload().Contains("旧对话摘录") &&
            !Payload().Contains("适合放在窗边") && Payload().Contains("饱腹31/100"),"detached context");
        Conversation.Separate(session,false);
        foreach(var permission in new[]{ReadMode.Ask,ReadMode.Deny})
        {
            gateway.Say("{\"reply\":\"未读取本地生活资料。\",\"action\":\"work\"}");
            var denied=Send("这次能用哪些信息？"+permission,o with {Reading=permission});
            Require(denied.Reply!=null && gateway.Calls[^1].Messages.Count==2 && !gateway.Calls[^1].Tools &&
                !Payload().Contains("饱腹31") && !Payload().Contains("示例班次") && session.Proposal?.Intent.Action=="","consent: "+permission+" "+denied.Error);
        }
        gateway.Say("允许后才看到了。");
        Require(Send("这次可以读取。",o with {Reading=ReadMode.Ask},true).Reply!=null && Payload().Contains("饱腹31"),"one-time allow");
        Console.WriteLine("revision, detached context, Ask off/on, Deny, route and proactive isolation OK");
        gateway.Query(1);
        gateway.Say("暂无工作记录。");
        var tools=Send("找一下最近的记录。");
        Require(tools.Reply!=null && gateway.Calls[^1].Messages[^1].Role=="tool" && gateway.Calls[^1].Messages[^2].ToolEnvelope!=null &&
            tools.Reply.Source.Contains("共请求 2 次"),"tool envelope "+tools.Error+" "+tools.Reply?.Source);
        gateway.Query(4);
        Require(Send("查询多次的结果。").Error!.Contains("三次"),"tool count limit");
        gateway.Say("<analysis>中间思路");
        gateway.Say("<think>中间文字</think>这次是正文。");
        var retry=Send("关于叶片还有别的观察吗？");
        Require(retry.Reply?.Body=="这次是正文。" && retry.Reply.Source.Contains("重试一次") && !gateway.Calls[^1].Tools,"one retry: "+retry.Error);
        int before=gateway.Calls.Count;
        gateway.Say("","length");gateway.Say("","length");
        var failed=Send("这条消息请保留。");
        Require(failed.Reply==null && save.Draft(o.Route)=="这条消息请保留。" && gateway.Calls.Count==before+2 && !session.Busy,"bounded retry draft");
        before=gateway.Calls.Count;
        string longQuestion=new('字',2400);
        var large=Send(longQuestion,o with {Window=2048});
        Require(large.Reply==null && large.Error!.Contains("预算") && gateway.Calls.Count==before && save.Draft(o.Route)==longQuestion,"oversize guard: "+large.Error);
        Require(Send("未授权的云端",o with {Provider=Backend.Compatible}).Reply==null && gateway.Calls.Count==before,"cloud gate");
        gateway.Say("[安静]");
        var quiet=Send("尝试搭话",auto:true);
        Require(quiet.Reply==null && quiet.Error!.Contains("安静") && Conversation.Last(session) is {Recent:<=1} && Payload().Contains("主动搭话"),"quiet prompt");
        Console.WriteLine("tool round-trip, 4-call refusal, hidden reasoning, single retry, length draft, no cloud dispatch, quiet return OK");
        var deniedCloud=DialogText.Compose(o with {Provider=Backend.Compatible},Caps,"问题","本地时间 秘密状态",[],null,false,"秘密依据","秘密偏好");
        Require(!deniedCloud.Any(t=>t.Text.Contains("秘密")),"unauthorized prompt");
        var image=new Attachment([1,2,3,4],"相片",false,true);
        var photo=DialogText.Compose(o,Caps,"看这张图","",new[]{Sample(71,o.Route) with{Photo=true}},image,false,"","");
        Require(photo.Count(x=>x.Photo!=null)==1 && photo[^1].Text.Contains("历史图片") && photo[^1].Text.EndsWith("看这张图"),"photo handling");
        var cacheKey=new object();
        var samples=Enumerable.Range(1,40).Select(i=>Sample(i,o.Route)).ToList();
        var annotated=samples.Select((t,i)=>i==0?t with {Question="旧照片的花叫什么？",Body="花是香雪兰",Photo=true}:t).ToList();
        var folded=Conversation.Build(o,Caps,"香雪兰","",annotated,null,false,"","","",cacheKey,false);
        Require(folded.All(p=>p.Photo==null) && folded.Any(p=>p.Text.Contains("香雪兰") && p.Text.Contains("旧图未附")) && Conversation.Last(cacheKey)!.Summarized==36,"photo summary");
        var cloudPhoto=o with {Provider=Backend.Compatible,CloudImages=false};
        folded=Conversation.Build(cloudPhoto,Caps,"之前","",annotated.Select(t=>t with {Route=cloudPhoto.Route}).ToList(),null,false,"","","",cacheKey,false);
        Require(!folded.Any(p=>p.Text.Contains("香雪兰") || p.Text.Contains("旧图未附")),"photo opt out");
        var initial=Conversation.Build(o,Caps,"育苗","",samples,null,false,"","","",cacheKey,false);
        var next=Conversation.Build(o,Caps,"育苗","",samples,null,false,"","","",cacheKey,false);
        Require(initial.SequenceEqual(next) && Conversation.Last(cacheKey)!.Reused>0,"stable prefix cache");
        samples.RemoveAll(t=>t.Id=="s036");
        next=Conversation.Build(o,Caps,"育苗","",samples,null,false,"","","",cacheKey,false);
        Require(!next.Any(p=>p.Text.Contains("第36次")),"forgotten cache");
        Conversation.Build(o with {Local="alternate"},Caps,"切换","",samples,null,false,"","","",cacheKey,false);
        Require(Conversation.Last(cacheKey) is {Recent:0,Abstracts:0,Reused:0},"route change");
        Conversation.Clear(session);
        Require(Conversation.Last(session)==null && gateway.Replies.Count==0 && !session.Busy,"flush");
        Console.WriteLine($"mock requests={gateway.Calls.Count}, model network=0, photo only current, cache hit/purge/route change OK");
        CheckHidden();
    }
}
