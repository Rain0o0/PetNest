using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    // 主动搭话以实际时间为准。最近交流与长时间未交谈使用不同间隔，安静时段顺延。
    internal static (DateTimeOffset Next,DateTimeOffset Wake) ContactTime(DateTimeOffset now,InitiativeOptions config,
        ContactPrefs settings,int ignored)
    {
        bool recent=Initiative.Recent(now,config.LastHuman);
        var next=now.AddMinutes((recent?settings.Recent:settings.Idle)*(ignored>=2?2:1));
        if(config.IsQuiet(next))
        {
            var end=next.Date.AddHours(config.QuietEnd);
            if(end<=next.DateTime) end=end.AddDays(1);
            next=new DateTimeOffset(end,next.Offset);
        }
        var wake=next;
        if(recent && config.LastHuman is {} last && last.AddHours(1)<next && settings.Idle!=settings.Recent)
            wake=last.AddHours(1);
        return (next,wake);
    }

    public static void NextContact(Window host,DateTimeOffset now,bool? manual)
    {
        var state=Contact(host);
        var config=Sunrise.Option<InitiativeOptions>(host,"Initiative");
        var schedule=Sunrise.Read<Initiative>(host,"schedule");
        if(manual==false && state.PendingReceipt!=null)
        {
            state.LastReceipt=state.PendingReceipt;
            state.PendingReceipt=null;
        }
        if(manual==true) state.PendingReceipt=null;
        if(manual!=null && (state.Options.Misses!=schedule.Ignored || state.Options.LastActivity!=state.LastReceipt))
        {
            try
            {
                RememberContact(host,state.Options with {Misses=Math.Min(3,schedule.Ignored),LastActivity=state.LastReceipt});
                state.DecisionNotSaved=false;
            }
            catch(ChatIssue){state.DecisionNotSaved=true;}
        }
        var t=ContactTime(now,config,state.Options,schedule.Ignored);
        typeof(Initiative).GetProperty("Next")!.SetValue(schedule,t.Next);
        typeof(Initiative).GetProperty("Wake")!.SetValue(schedule,t.Wake);
    }

    internal static bool CareAllowed(Window host)
    {
        var settings=GetContact(host);
        return settings.Care && (!settings.OnlyRecent || Initiative.Recent(DateTimeOffset.Now,Sunrise.Option<InitiativeOptions>(host,"Initiative").LastHuman));
    }

    static string? ConversationWindow(Window host,Companion pet,ContactPrefs cfg,out bool recent)
    {
        recent=Initiative.Recent(DateTimeOffset.Now,Sunrise.Option<InitiativeOptions>(host,"Initiative").LastHuman);
        if(cfg.OnlyRecent && !recent) return "最近一小时没有对话";
        if(!cfg.DuringWork && pet.Current is {Paused:false,Plan.Kind:"job" or "lesson"}) return "学习或打工时不打扰";
        return null;
    }

    // 在模型调用、截屏和实际送达前再次检查。等待期间已失效的话题不再发出，也不累计未回应。
    public static string? DeliveryGuard(string? blocked,Window host,bool final)
    {
        if(blocked!=null) return blocked;
        var pet=Sunrise.Read<Companion>(host,"pet");
        return final ? ContactReason(host,pet,true,true) : ConversationWindow(host,pet,GetContact(host),out _);
    }

    internal static string? ContactReason(Window host,Companion pet,bool simulate,bool arriving=false)
    {
        var state=Contact(host);
        var cfg=state.Options;
        if(ConversationWindow(host,pet,cfg,out var recent) is {} gate) return gate;
        var o=Sunrise.Option<ChatOptions>(host,"Chat");
        var details=o.CanRead && o.Reading!=ReadMode.Ask;
        var finish=cfg.Finish && details ? pet.Recent().FirstOrDefault(r=>(r.Category is "job" or "lesson" or "trip" or "craft" or "survey") &&
            (r.Title.StartsWith("完成",StringComparison.Ordinal) || r.Title.StartsWith("归来",StringComparison.Ordinal)) && r.Time>pet.Now.AddHours(-3).ToUnixTimeMilliseconds() && r.Time<=pet.Now.ToUnixTimeMilliseconds()) : null;
        if(finish?.Key==state.LastReceipt) finish=null;
        string? reason=null;
        if(cfg.Care && details && Sunrise.Hungry(pet)) reason="留意吃饭";
        else if(finish!=null) reason="活动结束";
        else if(cfg.Care && details && pet.Modules.Life && pet.State.Mood<35) reason="心情低落";
        else if(cfg.Chat) reason=recent?"接着上次的话题":"日常闲聊";
        if(reason==null && !details && (cfg.Care || cfg.Finish)) return "事件搭话需要允许读取生活记录";
        if(reason==null) return "还没有符合条件的新情况";
        if(arriving && (state.Reason!=reason || reason=="活动结束" && state.PendingReceipt!=finish?.Key))
            return "刚才的情况有变化，这次不打扰";
        if(!simulate)
        {
            state.Reason=reason;
            state.PendingReceipt=reason=="活动结束"?finish?.Key:null;
            state.Current=reason=="活动结束"?finish?.Title:null;
        }
        return null;
    }

    public static string ContactQuestion(Window host)
    {
        var state=Contact(host);
        var o=Sunrise.Option<ChatOptions>(host,"Chat");
        string cue=state.Reason switch
        {
            "留意吃饭"=>"饿了。根据手头食物聊聊下一顿，不要假装已经吃过。",
            "心情低落"=>"今天心情偏低。挑一件想做的小事，不要求对方安慰你。",
            "活动结束" when o.CanRead && o.Reading==ReadMode.Allow=>"刚结束的活动（资料）："+System.Text.Json.JsonSerializer.Serialize(state.Current,chatFile)+"。讲一个具体发现。",
            "接着上次的话题"=>"如果上次的话题有值得接着说的地方，可以从那里接一句。",
            _=>"从小镇近况或眼前正在做的事里选一个细节，像平常一样开口。"
        };
        return cue+"别重复上次的问候。不合时宜就回复[安静]。";
    }

    static void ContactHeader(Window host,StackPanel list)
    {
        var options=Sunrise.Option<InitiativeOptions>(host,"Initiative");
        var model=Sunrise.Option<ChatOptions>(host,"Chat");
        var state=Contact(host);
        var cfg=state.Options;
        var schedule=Sunrise.Read<Initiative>(host,"schedule");
        bool running=Sunrise.Read<DispatcherTimer>(host,"candidate").IsEnabled;
        var toggle=FindAction(list,options.Enabled?"暂停主动搭话":"启用主动搭话");
        if(toggle==null || TopRow(list,toggle) is not {} old) return;
        var toolbar=Flow(Detach(toggle)!);
        if(Detach(FindAction(list,"检查触发条件")) is {} check) toolbar.Children.Add(check);
        if((FindAction(list,"隐私 · 开")??FindAction(list,"隐私 · 关")) is {} privacy)
        {
            privacy.ToolTip="暂停主动搭话、看图、听写和自动朗读。";
            toolbar.Children.Add(Detach(privacy)!);
        }
        string headline=!options.Enabled?"主动搭话已关闭":
            schedule.Ignored>=3?"连续三次没回应，等你开口":
            !running?"搭话已暂停":
            cfg.OnlyRecent && !schedule.Frequent?"等你下次开口":
            schedule.Wake<schedule.Next?$"重新检查　{schedule.Wake:MM/dd HH:mm}":$"下次检查　{schedule.Next:MM/dd HH:mm}";
        string via=model.IsCloud?model.Model+" · 使用本月请求额度":model.Provider==Backend.Offline?"本地手记":model.Model;
        var content=Stack(Entry(null,headline,via,toolbar));
        if(state.DecisionNotSaved) content.Children.Add(Text("本次搭话记录未保存，请检查档案目录。",12,"Amber"));
        var last=Sunrise.Read<string>(host,"lastDecision");
        if(!string.IsNullOrWhiteSpace(last) && !last.StartsWith("尚无决策"))
        {
            var line=Text(last,12,"Hint",false,7,0);
            Name(line,"上次检查："+last,"initiative.reason");
            content.Children.Add(line);
        }
        int at=list.Children.IndexOf(old);
        list.Children.Remove(old);
        list.Children.Insert(at++,Paper(content,14));
        var edit=Disclosure(host,list,"contact","调整","收起",out bool open);
        var slots=Stack();
        string silence=options.Quiet?$"{options.QuietStart:00}:00–{options.QuietEnd:00}:00 安静":"全天";
        string period=cfg.OnlyRecent?"其余时间暂停":$"之后每 {cfg.Idle} 分钟一次";
        string[] topics=[..new[]{cfg.Chat?"闲聊":null,cfg.Finish?"活动结束":null,cfg.Care?"照料":null}.OfType<string>()];
        var label=Stack(Text("搭话频率",14,"Ink",true));
        if(!open)
        {
            label.Children.Add(Text($"聊天后一小时内，每 {cfg.Recent} 分钟检查一次。"+period+"。",12,"Hint",false,3));
            label.Children.Add(Text(string.Join("、",topics)+"　·　"+silence,12,"Hint",false,3));
        }
        var summary=new Pair(label,edit,176);
        Name(summary,"搭话频率","initiative.interval");
        slots.Children.Add(summary);
        if(open)
        {
            slots.Children.Add(Rule(10));
            IntervalEditor(host,list,slots,options,cfg);
        }
        list.Children.Insert(at,Paper(slots,14));
        if((FindAction(list,"夜间安静 · 开")??FindAction(list,"夜间安静 · 关")) is {} oldQuiet) Detach(oldQuiet);
        if((FindAction(list,"主动观察 · 开")??FindAction(list,"主动观察 · 关")) is {} observe)
        {
            observe.ToolTip="只供本机模型使用。主动搭话前提示 4 秒，再截取主屏。";
            ButtonText(observe,((string)observe.Content).EndsWith("开")?"主动截屏 · 开":"主动截屏 · 关","initiative.capture");
        }
    }

    static void IntervalEditor(Window host,StackPanel list,StackPanel content,InitiativeOptions options,ContactPrefs value)
    {
        TextBox Field(string caption,string id,int number,int length=4)
        {
            var box=ModelField(caption,"initiative."+id,number.ToString(),length);
            box.Width=100;
            return box;
        }
        var recent=Field("聊天后一小时内（分钟）","recent",value.Recent);
        var idle=Field("平时（分钟）","idle",value.Idle);
        var start=Field("安静开始（时）","start",options.QuietStart,2);
        var end=Field("安静结束（时）","end",options.QuietEnd,2);
        var pending=value;
        bool quiet=options.Quiet;
        var hours=Flow(FieldLabel("从（时）",start),FieldLabel("到（时）",end));
        var topics=new WrapPanel();
        var time=new WrapPanel();
        void Sync()
        {
            idle.IsEnabled=!pending.OnlyRecent;
            hours.Visibility=quiet?Visibility.Visible:Visibility.Collapsed;
        }
        void Option(WrapPanel row,string id,string label,bool active,Action<bool> change)
        {
            Button? chip=null;
            void Paint()
            {
                ButtonText(chip!,label+(active?" · 开":" · 关"),"initiative."+id);
                if(active) Primary(chip!); else Secondary(chip!);
            }
            chip=ChatButton("","",()=>
            {
                active=!active;
                change(active);
                Paint(); Sync();
            });
            Paint();
            row.Children.Add(chip);
        }
        Option(topics,"chat","闲聊",pending.Chat,b=>pending=pending with {Chat=b});
        Option(topics,"finish","活动结束",pending.Finish,b=>pending=pending with {Finish=b});
        Option(topics,"care","照料提醒",pending.Care,b=>pending=pending with {Care=b});
        Option(time,"active","仅续聊一小时",pending.OnlyRecent,b=>pending=pending with {OnlyRecent=b});
        Option(time,"working","上课或打工时也聊",pending.DuringWork,b=>pending=pending with {DuringWork=b});
        Option(time,"quiet","安静时段",quiet,b=>quiet=b);
        Sync();
        var error=Text("",12,"Amber",false,3);
        error.Visibility=Visibility.Collapsed;
        foreach(var field in new[]{recent,idle,start,end}) field.TextChanged+=(_,_)=>error.Visibility=Visibility.Collapsed;
        var submit=ResourceButton(host,list,"保存搭话设置","initiative.save",()=>
        {
            void Invalid(string issue,TextBox? box=null)
            {
                error.Text=issue;
                error.Visibility=Visibility.Visible;
                if(box!=null) {box.Focus();box.SelectAll();}
            }
            if(!pending.Chat && !pending.Care && !pending.Finish) {Invalid("请选择至少一种搭话内容。");return;}
            if(!int.TryParse(recent.Text,out int a)||a is <5 or >1440) {Invalid("间隔范围是 5–1440 分钟。",recent);return;}
            if(pending.OnlyRecent && a>=60) {Invalid("仅续聊一小时时，间隔须在 5–59 分钟内。",recent);return;}
            int b=value.Idle;
            if(!pending.OnlyRecent && (!int.TryParse(idle.Text,out b)||b is <5 or >1440)) {Invalid("间隔范围是 5–1440 分钟。",idle);return;}
            int from=options.QuietStart,to=options.QuietEnd;
            if(quiet && (!int.TryParse(start.Text,out from)||from is <0 or >23)) {Invalid("开始时间请填 0–23 的整点。",start);return;}
            if(quiet && (!int.TryParse(end.Text,out to)||to is <0 or >23||from==to)) {Invalid("结束时间请填 0–23 的整点，不能与开始时间相同。",end);return;}
            var current=GetContact(host);
            var prior=Sunrise.Option<InitiativeOptions>(host,"Initiative");
            var setting=Sunrise.Read<object>(host,"prefs");
            var property=setting.GetType().GetProperty("Initiative")!;
            RememberContact(host,current with {Recent=a,Idle=b,Chat=pending.Chat,Finish=pending.Finish,Care=pending.Care,
                DuringWork=pending.DuringWork,OnlyRecent=pending.OnlyRecent});
            try
            {
                property.SetValue(setting,prior with {Quiet=quiet,QuietStart=from,QuietEnd=to});
                Sunrise.Read<Action>(host,"persist")();
            }
            catch
            {
                property.SetValue(setting,prior);
                RememberContact(host,current);
                throw;
            }
            StudioCall(host,"ScheduleNext",[null]);
            disclosures.GetOrCreateValue(host).Remove("contact");
            StudioCall(host,"Render",true);
            StudioCall(host,"Notice","搭话设置已保存",false);
        });
        Primary(submit);
        var fields=Flow(FieldLabel("聊天后一小时内（分钟）",recent),FieldLabel("平时（分钟）",idle));
        foreach(FrameworkElement child in fields.Children) child.Margin=new Thickness(0,0,18,8);
        foreach(FrameworkElement child in hours.Children) child.Margin=new Thickness(0,0,18,8);
        foreach(var box in new[]{recent,idle,start,end}) CommitOnEnter(box,submit);
        content.Children.Add(fields);
        content.Children.Add(Text("搭话内容",13,"Ink",true,6));
        content.Children.Add(topics);
        content.Children.Add(Text("时机",13,"Ink",true,6,8));
        content.Children.Add(time);
        content.Children.Add(hours);
        content.Children.Add(error);
        content.Children.Add(new Pair(Text("输入、听写、专注或玩游戏时不打扰。连续两次没回应，间隔加倍；三次后暂停。",12,"Hint",false,4),submit,188));
    }
}
