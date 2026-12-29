using System.Data.Common;
using System.IO;
using System.Reflection;
using System.Text.Json;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    const string EchoLine="**点头**早上好。";
    const string ControlTail="{\"emotion\":\"happy\",\"action\":\"rest\"}";
    static string Request(Scripted gateway)=>string.Join('\n',gateway.Calls[^1].Messages.Select(p=>p.Text));
    static PropertyInfo? Option=>typeof(VoiceOptions).GetProperty("SkipStageDirections");
    static bool Skip(VoiceOptions options)=>(bool)Option!.GetValue(options)!;

    // 同一脚本可在更新前、更新后及回滚的发布副本上运行，不使用本机聊天记录。
    internal void EchoCompare()
    {
        var o=LocalChat;
        string mixed=EchoLine+" "+ControlTail;
        Console.WriteLine($"clean={DialogText.Clean(mixed)} | speech={SpeechText.Prepare(mixed)} | option={Option?.GetValue(new VoiceOptions())?.ToString()??"missing"}");
        save.CommitTurn(Sample(1,o.Route) with {Question="远帆的代号是红叶舟",Body=mixed});
        Console.WriteLine("legacy="+save.Turns(o.Route).Single().Body);
        prefs.Chat=o;
        Go(5); Settle();
        Picture("comparison");
        Go(8); Settle(); Hit("speech.expand"); Settle();
        SetOffset(BoundsOf(Button("voice.submit")).Top-40);
        Picture("speech");
        Go(5);
        for(int i=2;i<=96;i++) save.CommitTurn(Sample(i,o.Route));
        var gateway=new Scripted();
        var dialog=new DialogSession(pet,gateway);
        gateway.Say("今天海上有风。");
        var answer=dialog.SendAsync("远帆的代号是什么？",o).GetAwaiter().GetResult();
        Require(answer.Reply!=null && gateway.Calls.Count==1,"compare request: "+answer.Error);
        Console.WriteLine($"history=96 | oldest_recalled={Request(gateway).Contains("红叶舟")} | stage_prompt={gateway.Calls[0].Messages[0].Text.Contains("**")} | calls={gateway.Calls.Count}");
        save.Remember("兴趣","最初学帆船");
        save.Remember("兴趣","每周学摄影");
        Go(7); Settle(); SetOffset(BoundsOf(Button("model.add")).Top-60);
        Picture("threads");
        int included=0;
        while(true)
        {
            int n=save.Turns(o.Route,80,true,included).Count;
            included+=n;
            if(n<80) break;
        }
        Console.WriteLine($"same_topic={save.Notes().Count} | old_saved={save.Notes().Any(n=>n.Value=="最初学帆船")} | included={included}");
        for(int i=0;i<35;i++)
        {
            try {save.Remember("新主题"+i,"独立记录");}
            catch(ChatIssue){break;}
        }
        Console.WriteLine($"all_notes={save.Notes().Count} | endpoint=scripted | SQLite=:memory:");
        CheckHidden();
    }

    internal void EchoProtocol()
    {
        var o=LocalChat;
        int cases=0;
        void Clean(string raw,string expected)
        {
            string result=DialogText.Clean(raw);
            Require(result==expected,"clean case "+cases+": "+result);
            cases++;
        }
        const string ticks="\u0060\u0060\u0060";
        Clean(EchoLine+" "+ControlTail,EchoLine);
        Clean("你好！\n"+ticks+"json\n"+ControlTail+"\n"+ticks,"你好！");
        Clean("你好！ "+ControlTail+ControlTail,"你好！");
        Clean("**抬头**你好。 {\"action\":\"work\"}","**抬头**你好。");
        Clean("你好！ {\"emotion\": \"happy\", \"action\": \"re","你好！");
        Clean("答复 {\"tool_calls\":[{\"name\":\"test\"}]}","答复");
        Clean(ControlTail,"");
        Clean(ControlTail+"\n早上好。","早上好。");
        Clean("早上好。 **"+ControlTail+"**","早上好。");
        Clean("早上好。\njson\n"+ControlTail,"早上好。");
        Clean("你好！\n"+ticks+"json\n{\"action\":\"rest\"}\n"+ticks,"你好！");
        Clean(ticks+"json\n"+ControlTail+"\n"+ticks,ticks+"json\n"+ControlTail+"\n"+ticks);
        Clean("你好<analysis>草稿</analysis>呀","你好呀");
        Clean("<think>隐藏</think>{\"reply\":\"**想了一下**在这里。\",\"action\":\"meal\"}","**想了一下**在这里。");
        Clean("这是示例："+ControlTail,"这是示例："+ControlTail);
        Clean("例如：\n"+ticks+"json\n"+ControlTail+"\n"+ticks,"例如：\n"+ticks+"json\n"+ControlTail+"\n"+ticks);
        Clean("结果 {\"温度\":10,\"action\":\"turn\"}","结果 {\"温度\":10,\"action\":\"turn\"}");
        Clean("表达式：{x+y}","表达式：{x+y}");
        Clean("**发呆**","**发呆**");
        Clean("早上好。<tool_call>{\"name\":\"read\"}</tool_call>","早上好。");
        Clean("私有内容</reasoning>这里是正文。","这里是正文。");
        Clean("<think type=\"x\">隐藏</think>下午好。","下午好。");
        Clean("{\"reply\":\"晚安。\",\"action\":\"work\"} {\"emotion\":\"happy\"}","晚安。");
        string Speech(string text,bool exclude=true)=>(string)typeof(SpeechText).GetMethod("PrepareWithOptions")!.Invoke(null,[text,exclude])!;
        Require(SpeechText.Prepare(EchoLine)=="早上好。" && Speech(EchoLine,false)=="点头早上好。","default and optional speech");
        Require(Speech("*抬头* 开门吧。 *眨眼*")=="开门吧。" && Speech("**看书**\n好。\n**合上书**")=="好。","legacy and mixed speech");
        Require(Speech("**前半句\n后半句**")=="","stage only");
        Require(Speech("前面**沉思**后面").Replace(" ","")=="前面后面" && Speech("**未闭合 后续对白").Contains("后续对白"),"marker boundaries");
        Require(Speech("2*3*4 是多少").Contains("234") && Speech("12 * 34 * 56").Contains("34"),"arithmetic");
        Require(Speech("**点头**早上好。 "+ControlTail,false)=="点头早上好。","metadata spoken with filter off");
        Require(ReplyText.ForSpeech("2**3**4 和 3*4*5",true)=="2**3**4 和 3*4*5" && ReplyText.ForSpeech(ticks+"**示例**"+ticks,true)=="","operator and code");
        var gateway=new Scripted();
        var dialog=new DialogSession(pet,gateway);
        DialogResult Send(string q,ChatOptions opt,bool automatic=false)=>dialog.SendAsync(q,opt,automatic:automatic).GetAwaiter().GetResult();
        gateway.Say(EchoLine+" "+ControlTail);
        var first=Send("天气怎么样？",o);
        Require(first.Reply?.Body==EchoLine && string.IsNullOrEmpty(dialog.Proposal?.Intent.Action) && save.Notes().Count==0,"mixed content interpreted");
        gateway.Say("{\"reply\":\"**看向窗外**先休息吧。\",\"action\":\"rest\",\"emotion\":\"happy\"}");
        var second=Send("给我个建议",o);
        Require(second.Reply?.Body=="**看向窗外**先休息吧。" && dialog.Proposal?.Intent.Action=="rest","valid envelope");
        Require(!Request(gateway).Contains(ControlTail),"tail leaked into next turn");
        gateway.Say(ControlTail);
        gateway.Say("这次可以了。");
        Require(Send("再试一次",o with { ChatLife=false }).Reply?.Body=="这次可以了。" && gateway.Calls.Count==4,"metadata-only bounded retry");
        gateway.Say("海风变小了。");
        Require(Send("试试主动搭话",o,true).Reply?.Body=="海风变小了。","automatic");
        Require(gateway.Calls.All(x=>x.Messages[0].Text.Contains("**") && x.Messages[0].Text.Contains("内心独白")),"missing default marker");
        Console.WriteLine($"protocol={cases} speech=8 prompts={gateway.Calls.Count} mixed/strict/disabled/retry/automatic ok; no real network");
        CheckHidden();
    }

    internal void EchoHistory()
    {
        var o=LocalChat with {Window=5000,MaxReply=2000};
        var gateway=new Scripted();
        var dialog=new DialogSession(pet,gateway);
        int expected=0;
        string Ask(string q,ChatOptions? options=null)
        {
            gateway.Say("收到第"+ ++expected+"次提问。");
            var response=dialog.SendAsync(q,options??o).GetAwaiter().GetResult();
            Require(response.Reply!=null && gateway.Calls.Count==expected,"request count or truncated: "+response.Error);
            var used=Conversation.Last(dialog)!;
            Require(used.Input<=used.Limit,"history budget");
            return Request(gateway);
        }
        for(int i=1;i<=161;i++)
        {
            string q=i switch {1=>"青铜风铃是姑姑送的。",72=>new string('序',280)+"云杉站的口令是向日葵。",_=>"观测日志第"+i+"天"};
            string a=i==1?EchoLine+" "+ControlTail:"平均风速记录为"+i+"米。";
            save.CommitTurn(Sample(i,o.Route) with {Question=q,Body=a});
        }
        Require(save.Turns(o.Route,500).Count==80 && save.Turns(o.Route,int.MaxValue,true).Count==161,"UI and recall limits");
        Require(save.Turns(o.Route,int.MaxValue,true)[0].Body==EchoLine,"legacy display");
        var start=Ask("青铜风铃是谁送的？");
        Require(start.Contains("姑姑") && !start.Contains(ControlTail),"early original lost");
        var use=Conversation.Last(dialog)!;
        Require(use.Summarized==157 && use.Abstracts is >0 and <=7 && use.Recent==4 && use.Removed==0,"summary coverage "+use);
        Require(Ask("云杉站的口令是什么？").Contains("向日葵"),"long-tail sentence");
        Require(Conversation.Last(dialog)!.Reused>0,"extract reuse");
        Conversation.Clear(dialog);
        Require(Ask("青铜风铃是谁送的？").Contains("姑姑") && Conversation.Last(dialog)!.Reused==0,"rebuild");
        Conversation.Separate(dialog,true);
        Require(!Ask("青铜风铃的来历").Contains("姑姑"),"isolation");
        Conversation.Separate(dialog,false);
        Require(!Ask("云杉站的口令？",o with {Reading=ReadMode.Deny}).Contains("向日葵"),"read denied");
        Require(!Ask("青铜风铃的来历？",o with {Local="other"}).Contains("姑姑"),"route");
        int before=save.Turns(o.Route,int.MaxValue,true).Count;
        save.Remember("称呼","小林");
        save.Remember("user.display_name","林老师");
        save.Remember("饮食","第一次约好每周煮芋圆");
        for(int i=1;i<=85;i++) save.Remember("饮食",i==36?"山荞麦配黄豆粉":"第"+i+"次记录，晚饭后喝茶");
        save.Remember("饮食","第85次记录，晚饭后喝茶");
        for(int i=0;i<45;i++) save.Remember("爱好"+i,"约好看第"+i+"号灯塔");
        Require(save.Notes().Count==133 && save.Turns(o.Route,int.MaxValue,true).Count==before,"notes overwritten or isolated");
        string theme=Ask("饮食上最早的芋圆约定是什么？");
        Require(theme.Contains("每周煮芋圆") && theme.Contains("第85次") && !theme.Contains("小林"),"memory topic synopsis: "+gateway.Calls[^1].Messages[0].Text);
        Require(Ask("山荞麦怎么搭配？").Contains("黄豆粉"),"middle value hit");
        Require(Ask("爱好0是什么？").Contains("第0号灯塔"),"topic outside recent list");
        Require(Ask("现在怎么称呼我？").Contains("林老师"),"latest alias");
        string denied=Ask("记得哪些饮食约定？",o with {Reading=ReadMode.Deny});
        Require(!denied.Contains("芋圆") && !denied.Contains("晚饭后") && !denied.Contains("林老师"),"memory denied");
        Console.WriteLine($"timeline=161 summarized={use.Summarized} sections={use.Abstracts} raw={use.Recent} input={use.Input}/{use.Limit}; notes={save.Notes().Count} topics={MemoryLedger.Heads(save.Notes()).Count}; modelCalls={expected}; earliest, middle, newest, deny, separate, switch, rebuild OK");
        var other=Sample(414,o.Route) with {Source="偏好：爱好12",Body="无关的灯塔历史。"};
        save.CommitTurn(other);
        var original=save.Notes().Single(n=>n.Value.Contains("山荞麦"));
        HarborPanel.SaveNote(save,"饮食","用荞麦粉做薄饼",null,original);
        Require(save.Notes().Count==133 && !save.Notes().Contains(original) && !Ask("山荞麦怎么搭配？").Contains("黄豆粉"),"stale correction");
        bool stale=false;
        try { HarborPanel.SaveNote(save,"饮食","意外覆盖",null,original); } catch(ChatIssue){stale=true;}
        Require(stale,"stale editor");
        var db=(DbConnection)typeof(Store).GetField("db",Private)!.GetValue(save)!;
        MemoryLedger.Change(db,save.Notes().First(n=>n.Key=="饮食"),null);
        Require(save.Notes().Count==132 && save.Notes().First(n=>n.Key=="饮食").Value.Contains("第84次"),"promote after explicit removal");
        foreach(bool include in new[]{true,false})
        {
            byte[] backup=save.ExportLife(include);
            string file=Path.Combine(folder,$"restore-{include}-{Guid.NewGuid():N}.db");
            Store.ImportLife(backup,file,Handbook.Load());
            using var restored=new Store(file);
            Require(restored.Notes().Count==(include?132:0) && (!include || restored.Notes().Select(x=>(x.Key,x.Value,x.Revision)).ToHashSet().SetEquals(save.Notes().Select(x=>(x.Key,x.Value,x.Revision)))),"backup history inclusion "+include);
        }
        save.Revoke("饮食");
        Require(save.Notes().Count==47 && !Ask("芋圆最早的约定？").Contains("每周煮芋圆"),"forgotten note returned");
        Require(save.Turns(o.Route,int.MaxValue,true).Any(t=>t.Id==other.Id),"unrelated recall history was lost");
        var source=Sample(420,o.Route);
        save.CommitTurn(source);
        save.Remember("称呼","林同学",source);
        save.ForgetTurn(source);
        Require(save.Notes().First(x=>MemoryLedger.Topic(x.Key)=="称呼").Value=="林老师","source cleanup damaged family");
        save.Revoke("称呼");
        Require(save.Notes().Count==45 && !save.Notes().Any(x=>MemoryLedger.Topic(x.Key)=="称呼"),"alias revoke");
        save.ClearDialog(o.Route);
        Require(save.Turns(o.Route,int.MaxValue,true).Count==0 && save.Notes().Count==45 && !Ask("青铜风铃的来历？").Contains("姑姑"),"clear dialog or stale summary");
        Console.WriteLine("edit=single; stale edit rejected; delete=single/promote; export+restore=132/0; forget=topic; source removal, name aliases and explicit dialog clear OK");
        CheckHidden();
    }

    internal void Echo()
    {
        foreach(string method in new[]{"NoteEditor","Connections","Replay","UpdateReadCommand","Review","Remove","Wipe"})
            System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(typeof(Studio).GetMethod(method,Private)!.MethodHandle);
        Require(Skip(new VoiceOptions()) && Skip(JsonSerializer.Deserialize<VoiceOptions>("{}")!),"old options default");
        Go(8); Settle(); Hit("speech.expand"); Settle();
        Require(Caption(Button("speech.stage"))=="跳过旁白 · 开","stage default UI");
        void Frame(string id,string file)
        {
            SetOffset(BoundsOf(Button(id)).Top-155);
            Picture(file);
            foreach(var size in new[]{(916,694),(720,530),(530,480),(455,455),(360,440)})
                InspectSize(file,size.Item1,size.Item2,false);
            Settle();
        }
        Frame("speech.stage","voice");
        Settings Saved()=>Settings.Read(Path.Combine(folder,"isolated-settings.json"));
        var active=prefs.Voice;
        Hit("speech.stage");
        Require(!Skip(prefs.Voice) && !Skip(Saved().Voice) && !Skip(prefs.Voice with {Speed=105}) && prefs.Voice!=active,"voice toggle persist and copy");
        var cfg=prefs.Voice;
        Hit("speech.stage");
        Require(Skip(prefs.Voice) && Skip(Saved().Voice),"voice restore");
        string id="8a023b913ba647a4a22b553fe3bc7f43";
        var row=Sample(1,LocalChat.Route) with {Id=id,Body=EchoLine};
        using(var audio=new VoiceService(cfg,null))
        {
            var type=typeof(VoiceService);
            var field=type.GetField("pending",Private)!;
            bool Ready()=>(bool)type.GetMethod("PlayableTurn")!.Invoke(audio,[row])!;
            void Cache() { field.SetValue(audio,(id,new byte[54])); audio.Publish(row,false); }
            Cache();
            Require(Ready() && audio.Playable(id),"normal cache");
            audio.Configure(prefs.Voice);
            Require(!Ready(),"stage bleed");
            Cache();
            Require(Ready() && audio.Playable(ReplyText.Variant(id)),"dialogue cache");
            audio.Configure(cfg);
            Require(Ready(),"normal variant not reusable");
            type.GetMethod("ForgetBoth")!.Invoke(audio,[id]);
            Require(!Ready() && !audio.Playable(ReplyText.Variant(id)),"variant retained after removal");
        }
        Console.WriteLine("voice: old setting=true; off/on persisted; with-copy preserved; old/stage caches isolated; both removed; no sound");
        prefs.Chat=LocalChat;
        save.Remember("称呼","阿岚");
        for(int i=0;i<8;i++) save.Remember("计划"+i,"晚饭后沿河散步。");
        string[] entries=["四月开始在窗台育苗。","第一盆种了绿薄荷。","花盆已换成陶盆。","周三记录新叶。","窗边加了遮阳帘。","周末带回了两盆迷迭香。","喜欢用薄荷泡水。","今天收了第一茬薄荷。"];
        foreach(string item in entries) save.Remember("园艺",item);
        Go(7);Settle();
        Require(Has("memory.0.show") && Has("memory.0.add") && Has("memory.more") && Content.Contains("10 个主题 · 17 条记录"),"topic headers: "+string.Join(" ",Buttons.TakeLast(15).Select(Id)));
        Frame("memory.0.show","topics");
        Hit("memory.0.show");
        Require(Has("memory.0.edit.0") && Has("memory.0.remove.0") && Has("memory.0.more"),"first page missing");
        Frame("memory.0.edit.0","originals");
        Hit("memory.0.more");
        Require(Has("memory.0.edit.7") && Content.Contains(entries[0]) && Has("memory.0.forget"),"older original");
        Hit("memory.0.show"); Hit("memory.more");
        Require(!Has("memory.0.edit.7") && Has("memory.9.edit.0") && !Has("memory.more"),"collapse or topic paging");
        var shown=Sample(303,prefs.Chat.Route) with {Question="今天窗台上的薄荷怎么样？",Body="**望向窗台**新叶已经冒出来了。**想起上次的约定**周三一起量量它长高了多少吧。 "+ControlTail};
        save.CommitTurn(shown);
        Go(5); Settle();
        var answer=All<System.Windows.Controls.TextBlock>(body).Single(x=>Id(x)=="chat.answer.s303");
        string visible=string.Concat(answer.Inlines.OfType<System.Windows.Documents.Run>().Select(r=>r.Text));
        Require(visible.Contains("（望向窗台）") && visible.Contains("（想起上次的约定）") && !visible.Contains("emotion") && !visible.Contains("**") && visible==ElementName(answer),"stage display: "+visible);
        Require(save.Turns(prefs.Chat.Route).Single().Body.StartsWith("**望向窗台**"),"display mutated the original");
        Picture("dialogue");
        foreach(var size in new[]{(916,694),(720,530),(530,480),(455,455),(360,440)})
            InspectSize("dialogue",size.Item1,size.Item2,false);
        Require(layoutProblems.Count==0,"layout: "+string.Join(" / ",layoutProblems.Take(4)));
        Console.WriteLine($"UI: dark={prefs.DarkMode} topics=10 records=17; paging, collapse, expand, original controls; 4 frames x 5 sizes; layoutIssues=0");
        CheckHidden();
    }

    internal void EchoVoice()
    {
        string worker=Path.Combine(AppContext.BaseDirectory,"workers","feiyu","voice.py");
        Require(File.Exists(worker) && File.ReadAllText(worker).StartsWith("# PetNest echo loopback"),"refuse real voice runtime");
        var cfg=new VoiceOptions {Root=folder,Mode=SpeechMode.Feiyu,Style="cute",Keep=false};
        using var voice=new VoiceService(cfg,null);
        var type=typeof(VoiceService);
        const BindingFlags hidden=BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
        TimeSpan Limit(TimeSpan t,bool cold)=>(TimeSpan)type.GetMethod("VoiceWaitLimit",hidden)!.Invoke(null,[t,cold])!;
        Require(Limit(SpeechTicket.PlayWindow,true).TotalSeconds==120 && Limit(SpeechTicket.CacheWindow,true).TotalSeconds==120 &&
            Limit(SpeechTicket.PlayWindow,false).TotalSeconds==15 && Limit(SpeechTicket.CacheWindow,false).TotalSeconds==60,"cold limit regression");
        var turn=Sample(300,LocalChat.Route) with {Id=Guid.NewGuid().ToString("N"),Body=EchoLine+" "+ControlTail};
        var timer=System.Diagnostics.Stopwatch.StartNew();
        string status=voice.Prepare(turn,CancellationToken.None).GetAwaiter().GetResult();
        Require(timer.Elapsed.TotalSeconds>=16.5 && timer.Elapsed.TotalSeconds<120,"cold test delay absent");
        Require(status.StartsWith("合成 "),"voice synthesis failed "+status);
        voice.Publish(turn,false);
        Require(voice.Playable(ReplyText.Variant(turn.Id)) && !voice.Playable(turn.Id),"cold output cache");
        Option!.SetValue(cfg,false);
        voice.Configure(cfg);
        string second=((Task<string>)type.GetMethod("PrepareAfterText",hidden)!.Invoke(voice,[turn,CancellationToken.None])!).GetAwaiter().GetResult();
        Require(second.StartsWith("合成 "),"off "+second);
        voice.Publish(turn,false);
        Option!.SetValue(cfg,true);
        voice.Configure(cfg);
        var stage=turn with {Id=Guid.NewGuid().ToString("N"), Body="**低头看书**"};
        string skipped=voice.Prepare(stage,CancellationToken.None).GetAwaiter().GetResult();
        Require(skipped=="无朗读正文","stage-only delivery "+skipped);
        var lines=File.ReadAllLines(Path.Combine(folder,"received.txt"));
        Require(lines.SequenceEqual(new[]{"早上好。","点头早上好。"}),"voice request mismatch");
        Console.WriteLine("speech worker read: enabled="+lines[0]+" disabled="+lines[1]+" stage-only=0; cold=120/120 warm=15/60; 17s simulated cold load succeeded; playback=off");
        CheckHidden();
    }
}
