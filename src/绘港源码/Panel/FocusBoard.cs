using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using PetNest.Domain;
using PetNest.Contracts;
using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record Aim(string Key,string Text,string? Task,long? Due,string? Outcome=null);
    sealed class FocusPage
    {
        public string? Path;
        public bool Damaged;
        public Dictionary<string,Aim> Notes=[];
        public string Draft="";
        public ToDo? Linked;
        public bool Choosing;
        public TextBlock? SharedTime;
        public string? Match;

        public void Put(Aim entry)
        {
            if(Damaged) throw new ChatIssue("无法读取专注记录，请检查档案里的 focus-log.json。");
            var next=new Dictionary<string,Aim>(Notes){[entry.Key]=entry};
            if(Path!=null) AtomicBytes(Path,JsonSerializer.SerializeToUtf8Bytes(next,chatFile));
            Notes=next;
        }
    }
    static readonly ConditionalWeakTable<Window,FocusPage> focusPages=new();
    static FocusPage OpenFocus(Window host)
    {
        var page=new FocusPage();
        if(Sunrise.Read<bool>(host,"demo")) return page;
        page.Path=Path.Combine(Sunrise.Read<string>(host,"profile"),"focus-log.json");
        if(File.Exists(page.Path)) try
        {
            var values=JsonSerializer.Deserialize<Dictionary<string,Aim>>(File.ReadAllBytes(page.Path),chatFile);
            if(values==null || values.Any(x=>x.Value?.Text==null || x.Value.Key!=x.Key)) throw new InvalidDataException();
            page.Notes=values;
        }
        catch(Exception e) when(e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
        {
            page.Damaged=true;
        }
        return page;
    }

    public static void SharedClock(Window host)
    {
        if(!focusPages.TryGetValue(host,out var page) || page.SharedTime==null ||
            Sunrise.Read<Companion>(host,"pet").Current is not {Plan.Kind:"focus"} active || active.Key!=page.Match) return;
        page.SharedTime.Text=(active.Paused?"一起专注 · 已暂停   ":"一起专注   ")+Rules.Clock(active.Plan.Duration-active.Elapsed);
    }

    // 目标随这一轮计时保存，完成待办是单独的操作，不从计时长短推断任务结果。
    static void FocusBoard(Window host,StackPanel list,Companion pet)
    {
        var page=focusPages.GetValue(host,OpenFocus);
        var timer=pet.FocusTimer;
        var shared=pet.Current is {Plan.Kind:"focus"} activity?activity:null;
        var first=FindAction(list,timer==null?"个人专注 · 25 分钟":"停止计时");
        if(first==null || TopRow(list,first) is not {} original) return;
        int at=list.Children.IndexOf(original);
        list.Children.Remove(original);
        if(list.Children.Count>at && list.Children[at] is TextBlock) list.Children.RemoveAt(at);
        var group=Stack();
        var card=Paper(group,15);
        Name(card,"专注计时","focus.card");
        list.Children.Insert(at,card);
        page.SharedTime=null;
        page.Match=null;
        var tasks=pet.Tasks().Where(x=>!x.Done).OrderBy(x=>x.When).ToList();
        if(page.Linked!=null && !tasks.Any(x=>x.Id==page.Linked.Id && x.When==page.Linked.When)) page.Linked=null;
        void Draw()=>StudioCall(host,"Render",true);
        Button Action(string label,string key,Action execute,bool primary=false)
        {
            var b=ResourceButton(host,list,label,"focus."+key,execute);
            b.Margin=new Thickness(0,0,7,4);
            if(primary) Primary(b);else Secondary(b);
            return b;
        }
        void Start(bool together)
        {
            if(pet.FocusTimer!=null || pet.Current?.Plan.Kind=="focus") return;
            if(page.Damaged && (page.Draft.Trim().Length!=0 || page.Linked!=null))
                throw new ChatIssue("无法读取专注记录。清空目标可单独计时。");
            if(together) pet.Start(pet.Book.Focus);else pet.StartFocus();
            string? id=together?pet.Current?.Key:pet.FocusTimer?.Id;
            if(id==null) return;
            if(page.Draft.Trim().Length!=0 || page.Linked!=null)
                page.Put(new(id,page.Draft.Trim(),page.Linked?.Id,page.Linked?.When));
            page.Draft="";
            page.Linked=null;
            page.Choosing=false;
            Draw();
        }
        void Running(string key,string hint)
        {
            if(page.Notes.TryGetValue(key,out var note))
                group.Children.Add(Text(note.Text,15,"Ink",true,2,6));
            group.Children.Add(Text(hint,12,"Hint",false,0,8));
        }
        if(timer!=null)
        {
            Running(timer.Id,timer.Break?"休息结束时会提醒你。":"个人专注中，桌宠照常活动。");
            group.Children.Add(original);
        }
        if(shared!=null)
        {
            if(timer!=null) group.Children.Add(Rule(8));
            page.Match=shared.Key;
            page.SharedTime=Text("",21,"Mint",true);
            SharedClock(host);
            Running(shared.Key,"一起专注中，暂不安排其他活动。");
            var toggle=Action(shared.Paused?"继续计时":"暂停计时","toggle",()=>
            {
                if(pet.Current?.Key!=shared.Key) return;
                if(shared.Paused) pet.Resume();else pet.Pause();
                Draw();
            });
            var end=Action("停止计时","stop",()=>
            {
                if(pet.Current?.Key!=shared.Key) return;
                if(!shared.Paused) pet.Pause();
                pet.Stop(shared.Key);
                Draw();
            });
            group.Children.Add(new Pair(page.SharedTime,Flow(toggle,end),211));
        }
        if(timer!=null || shared!=null) return;
        var (together,individual)=pet.Dialog is PetNest.Infrastructure.Store store ? store.FocusReport(pet.Now) : (0L,0L);
        var stats=new List<string>();
        if(individual>0) stats.Add("个人 "+individual*25+" 分钟");
        if(together>0) stats.Add("一起 "+together/60+" 分钟");
        group.Children.Add(new Pair(Text("专注计时",15,"Ink",true),Text(stats.Count>0?"今天　"+string.Join(" · ",stats):"",12,"Mint",true),160));
        string explain=pet.Modules.Life?"专注时暂停主动搭话。选「个人专注」，桌宠照常活动；选「一起专注」，它会空出这段时间陪你。":
            "计时结束时提醒你休息。";
        group.Children.Add(Text(explain,13,"Hint",false,5,10));
        var input=ModelField("专注目标（选填）","focus.goal",page.Draft,100);
        Chrome.SetWatermark(input,"这轮的目标，例如校完第三节的图表（选填）");
        input.TextChanged+=(_,_)=>
        {
            if(!list.IsAncestorOf(input)) return;
            page.Draft=input.Text;
            if(page.Linked?.Name!=page.Draft) page.Linked=null;
        };
        FrameworkElement field=input;
        if(tasks.Count>0)
        {
            var select=Action(page.Choosing?"收起待办":"从待办选择","pick",()=>{page.Choosing=!page.Choosing;Draw();});
            select.Margin=new Thickness();
            field=new Pair(input,select,184,9);
        }
        group.Children.Add(field);
        if(page.Choosing && tasks.Count>0)
        {
            var picks=Flow();
            int n=0;
            foreach(var task in tasks)
            {
                var choose=Action(task.Name.Length>15?task.Name[..(char.IsHighSurrogate(task.Name[13])?13:14)]+"…":task.Name,"link."+n++,()=>
                {
                    page.Linked=task;page.Draft=task.Name;page.Choosing=false;Draw();
                });
                choose.ToolTip=task.Name+" · "+DateTimeOffset.FromUnixTimeMilliseconds(task.When).ToLocalTime().ToString("MM/dd HH:mm");
                picks.Children.Add(choose);
            }
            picks.Margin=new Thickness(0,8,0,0);
            group.Children.Add(tasks.Count>8?new ScrollViewer{Content=picks,MaxHeight=149,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}:picks);
        }
        var bar=Flow(Action("个人专注 · 25 分钟","solo",()=>Start(false),true));
        if(pet.Modules.Life)
        {
            var join=Action("一起专注 · 25 分钟","join",()=>Start(true));
            join.IsEnabled=pet.Current==null && pet.Trip==null && pet.Game==null;
            join.ToolTip=join.IsEnabled?"完成后亲密度 +2，达到当日上限后只计时。":"桌宠忙完当前活动后就能一起专注。";
            ToolTipService.SetShowOnDisabled(join,true);
            bar.Children.Add(join);
        }
        bar.Children.Add(Action("休息 · 5 分钟","break",()=>{if(pet.FocusTimer==null){pet.StartFocus(true);Draw();}}));
        bar.Margin=new Thickness(0,10,0,0);
        group.Children.Add(bar);
        if(page.Damaged) group.Children.Add(Text("无法读取 focus-log.json。留空目标仍可计时。",12,"Amber"));
        var previous=pet.Dialog.FindFacts("personal",3).Where(x=>x.Subject!="break").Concat(pet.Dialog.FindFacts("focus",3))
            .OrderByDescending(x=>x.Time).FirstOrDefault();
        if(previous==null || !page.Notes.TryGetValue(previous.Key,out var past) || past.Text.Length==0) return;
        group.Children.Add(Rule(9));
        var linked=tasks.FirstOrDefault(t=>t.Id==past.Task && t.When==past.Due);
        var review=Flow();
        if(past.Outcome==null && (past.Task==null || linked!=null))
        {
            review.Children.Add(Action(linked==null?"做完了":linked.Weekly?"完成本次":"完成待办","done",()=>
            {
                if(linked!=null) pet.ChangeTask(linked,"done");
                page.Put(past with {Outcome="已完成"});
                Draw();
            }));
        }
        if(past.Outcome==null)
        {
            var again=Action("再做一轮","again",()=>
            {
                page.Draft=past.Text;page.Linked=linked;Start(false);
            });
            void Ready()=>again.Visibility=string.IsNullOrWhiteSpace(input.Text)||input.Text==past.Text?Visibility.Visible:Visibility.Collapsed;
            input.TextChanged+=(_,_)=>Ready();
            Ready();
            review.Children.Add(again);
        }
        group.Children.Add(new Pair(Stack(Text("上次 · "+(past.Outcome??DateTimeOffset.FromUnixTimeMilliseconds(previous.Time).ToLocalTime().ToString("MM/dd HH:mm")),12),
            Text(past.Text,14,"Ink",true)),review,185));
    }
}
