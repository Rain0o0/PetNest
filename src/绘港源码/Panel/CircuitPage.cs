using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    bool libraryView, choosingCrew;
    bool? policy;
    int crew=-1, examining=-1, showing=-1, indexPage, libraryCrew=-1;

    void Circuits(bool album=false)
    {
        bench=marginPick=foldAt=-1; foldIndex=false; showing=-1; examining=-1; libraryView=album; libraryCrew=replyNumber=-1; indexPage=0; crew=-1; choosingCrew=false; policy=null;
        Go(12,"journeyTab","circuit");
    }

    void DaySetup()
    {
        Set("planningPage",true);
        focus="rations.setup";
        Go(0);
    }

    void SurveyMenu()
    {
        list.Children.Clear();
        title.Text="巡访册";
        var log=TrekLog.Read(pet);
        var current=TrekLog.Running(pet) ?? log.Active;
        bool archive=showing>=0 || libraryView;
        if(foldAt>=0 && showing<0 && libraryView) {FoldReader(log);return;}
        bool all=log.Finished.Count==Trek.Total;
        if(crew>=0 && log.Count(crew)==Trek.Groups) { crew=-1;policy=null; }
        var top=Flow(Cmd("返回旅行",()=>Go(12,"journeyTab","plan"),id:"circuit.back"),
            Filter(all?"六位来信":current!=null?"接着走":"下一册",!archive,()=>Circuits(),"circuit.next"),
            Filter($"归档  {log.Finished.Count}",archive,()=>Circuits(true),"circuit.library"));
        var daily=Sunrise.Daily(host);
        string caption=book.Tides.Circuit && daily.Enabled && daily.AutoStudy?"连续巡访 · 开":"连续巡访 · 关";
        var setup=Cmd(caption,ToggleCircuit,id:"circuit.manage");
        setup.ToolTip=book.Tides.Circuit?"停止自动接单，当前这站会继续。":"开启后从下一站接着走。活动时段、照料和打工可在「今天 → 活动设置」调整。";
        if(all)
        {
            setup=Cmd("读海岸折页",()=>{libraryCrew=-1;OpenFold(Trek.Folios.Length-1);},id:"circuit.complete");
        }
        Add(new Pair(top,setup,278){Margin=new Thickness(0,0,0,12)});
        hint.Text=$"六位委托人　·　每册五站　·　已完成 {log.Finished.Count:N0} / {Trek.Total:N0} 册";
        if(libraryView && showing<0) { SurveyLibrary(log); return; }
        var job=archive?log.Find(showing):current??log.Next(policy,crew);
        if(job==null)
        {
            JourneyEnd(log);
            return;
        }
        var sheet=job.Sheet;
        var owner=sheet.Owner;
        int pos=Math.Clamp(examining<0 ? job.Part : examining,0,4);
        if(AtDesk(sheet,pos)) return;
        int done=archive ? 5 : job.Part;
        bool started=current!=null || archive;
        if(!started && choosingCrew)
        {
            var who=new WrapPanel();
            foreach(var (author,desk) in Trek.Desks.Select((a,n)=>(a,n)))
            {
                var pick=Filter($"{author.Name}  {log.Count(desk)}/{Trek.Groups}",desk==sheet.Desk,()=>
                {
                    crew=desk; choosingCrew=false; policy=null; examining=-1; Refresh();
                },"circuit.crew."+desk);
                pick.IsEnabled=log.Fresh(desk)>=0;
                who.Children.Add(pick);
            }
            Add(Band(who,"选择委托人"));
        }
        var heading=Stack(Text($"{owner.Name}    /    {sheet.Code}",17,"Ink",true),
            Text(archive?sheet.Result:owner.Task,13,"Hint",false,4,4));
        FrameworkElement open=archive ? Cmd("返回目录",()=>{showing=-1;examining=-1;Refresh();},id:"circuit.catalog") :
            !started ? Cmd(choosingCrew?"收起名单":"换委托人",()=>{choosingCrew=!choosingCrew;Refresh();},id:"circuit.choose") :
            Text($"完成 {done} / 5 站",13,"Mint",true);
        var block=Stack(IconRow(owner.Key,heading,open,260));
        block.Children.Add(Text(sheet.Volume.Title+"  ·  "+(archive?sheet.Volume.Close:sheet.Volume.Brief),13,"Ink",false,3,5));
        if(!started)
        {
            var toggle=new WrapPanel();
            var other=Trek.Solve(job.Index,!job.Alt);
            if(sheet.Differs(other))
            {
                toggle.Children.Add(Filter(owner.First,!job.Alt,()=>{policy=false;examining=-1;Refresh();},"circuit.first"));
                toggle.Children.Add(Filter(owner.Other,job.Alt,()=>{policy=true;examining=-1;Refresh();},"circuit.other"));
            }
            else toggle.Children.Add(Text($"{owner.First} · 兼顾{owner.Other}",13,"Mint",true));
            block.Children.Add(new Pair(toggle,Text("全程 "+Trek.Span(sheet.Minutes),13,"Mint",true),235){Margin=new Thickness(0,6,0,5)});
        }
        else block.Children.Add(Text($"{sheet.Policy}　·　全程 {Trek.Span(sheet.Minutes)}",13,"Mint",true,4,7));

        var map=new CoastChart(sheet,pos,done,pet.Now.Hour);
        for(int i=0;i<5;i++)
        {
            int station=i;
            var place=Trek.Sites[sheet.Legs[i].Site];
            string name=$"第 {i+1} 站　{place.Name}"+(i<done?"　已完成":"");
            var b=Cmd((i+1).ToString(),()=>{examining=station;Refresh(true);},i==pos,"circuit.stop."+i);
            b.Style=buttonStyle;
            b.BorderBrush=Drawing.B("#FFFDF1");
            b.HorizontalAlignment=HorizontalAlignment.Center;
            b.ToolTip=name; b.Padding=new Thickness(0);
            b.MinWidth=b.MinHeight=0; b.Width=b.Height=31;
            b.Background=Drawing.B(i==pos?"#A2462E":i<done?"#166853":"#234653");
            b.Foreground=Brushes.White;
            Name(b,name,"circuit.stop."+i);
            map.Children.Add(b);
        }
        block.Children.Add(map);
        var stage=sheet.Legs[pos];
        var point=Trek.Sites[stage.Site];
        string from=pos>0?Trek.Link(sheet.Legs[pos-1].Site,stage.Site).Name:"港湾镇";
        var note=Text("",12,"Hint",false,2,6);
        relayLight=()=>{
            map.SetHour(pet.Now.Hour);
            note.Text=archive?(pos==0?"从港湾镇出发":"途经"+from):Outside(point,pet.Now.Hour);
        };
        block.Children.Add(new Pair(Text($"{pos+1}  {point.Name}",15,"Ink",true),Text($"{stage.Minutes} 分钟　精力 −{sheet.Work(pos)}",12,"Mint",true))
            {Margin=new Thickness(0,10,0,0)});
        block.Children.Add(note);
        var task=Trek.WorkAt(sheet,pos);
        int checkedCount=book.Tides.Signed(sheet.Index);
        var assist=Cmd(checkedCount==5?"联签 · 五站齐全":$"帮忙核对 {checkedCount}/5",()=>
        {
            bench=sheet.Index;examining=pos;marginPick=-1;Refresh();
        },id:"circuit.help");
        assist.ToolTip=task.Topic+"。也可以让桌宠独自完成。";
        block.Children.Add(Text(pos<done ? stage.Record : stage.Clue,14,"Ink"));
        if(pos<done) block.Children.Add(Text(task.Outcome,13,"Hint",false,4));
        if(!archive)
        {
            var route=job.Next;
            bool running=TrekLog.Running(pet)!=null;
            string? blocked=TrekLog.Block(pet,job);
            var go=running? Cmd("查看进度",()=>Go(0),true,"circuit.running") :
                Cmd(done==0?"开始第一站":$"前往第 {done+1} 站",()=>{examining=-1;policy=null;TrekLog.Start(pet,job);},true,"circuit.start");
            if(!running && blocked!=null)
            {
                go.IsEnabled=false;
                go.ToolTip=blocked;
            }
            string prompt=running ? (pet.Current!.Paused ? "在「今天」继续计时" : "进行中") : blocked??"接下来";
            string next=$"{prompt} · {Trek.Sites[sheet.Legs[done].Site].Short}　{route.Minutes} 分钟";
            block.Children.Add(Rule(10));
            block.Children.Add(new Pair(Text(next,13,blocked!=null && !running?"Amber":"Ink",true),Flow(assist,go),225));
        }
        else
        {
            block.Children.Add(Rule(10));
            string when=DateTimeOffset.FromUnixTimeMilliseconds(log.When(job.Index)).ToLocalTime().ToString("yyyy.MM.dd");
            string landscape=point.Id;
            bool pinned=book.Tides.Landscape==landscape;
            block.Children.Add(new Pair(Text("联络单 · "+task.Topic,14,"Ink",true),assist));
            block.Children.Add(Rule(10));
            block.Children.Add(Postmark(pet.Book.Routes[point.Id],$"{point.Name} · {when}","这册走过的五个地点都能用作窗景。",
                Cmd(pinned?"收回窗景":"用作窗景",()=>{book.Tides.Stamped.Add(landscape);book.Window(pinned?null:landscape);Refresh(true);},!pinned,"circuit.pin")));
        }
        Add(Paper(block));
        Add(Paper(Stack(
            Text(pos==0?"从港湾镇出发":"途经"+from,14,"Ink",true,0,4),
            Text(pos==0 && !archive?"在港湾镇接单，照图上的顺序收齐五处记录。":sheet.Way(pos),13,"Hint"),
            Rule(10),
            Text(archive?"交付记录":"沿途安排",15,"Ink",true,0,6),
            Text(string.Join("  →  ",sheet.Legs.Select(s=>Trek.Sites[s.Site].Short)),13,"Mint",true,0,8),
            Text(archive?string.Join("\n",sheet.Proof):"点图上的站号查看现场。每站单独结算，暂停保留进度。开启连续巡访后，桌宠会在空闲时接下一站。",13,"Hint"))));
    }

    void ToggleCircuit()
    {
        var daily=Sunrise.Daily(host);
        if(!daily.Enabled || !daily.AutoStudy) { DaySetup(); return; }
        book.Manage(circuit:!book.Tides.Circuit);
        Refresh(true);
        Notify(book.Tides.Circuit?"已开启连续巡访，空闲时从下一站出发。":"已停止接新站，正在做的事不受影响。");
    }

    void SurveyLibrary(TrekLog log)
    {
        if(log.Finished.Count==0)
        {
            Add(Paper(Entry("mail","还没有完成的巡访册","走完同一册的五站，解锁第一张海岸折页。",Cmd("打开巡访册",()=>Circuits(),true,"circuit.return"))));
            return;
        }
        if(libraryCrew>=0 && log.Count(libraryCrew)==0) libraryCrew=-1;
        var authors=new WrapPanel();
        foreach(int n in Enumerable.Range(-1,7))
        {
            if(n>=0 && log.Count(n)==0) continue;
            string name=n<0?"全部":Trek.Desks[n].Name+" "+log.Count(n);
            authors.Children.Add(Filter(name,libraryCrew==n,()=>CrewMail(n),"album.desk."+n));
        }
        Add(Band(authors,"巡访归档"));
        if(libraryCrew<0) FoldPreview(log);
        else LetterAt(log);
        var stack=log.Finished.Reverse().Where(p=>libraryCrew<0 || p.Index%6==libraryCrew).ToArray();
        indexPage=Math.Clamp(indexPage,0,Math.Max(0,(stack.Length-1)/8));
        foreach(var item in stack.Skip(indexPage*8).Take(8))
        {
            var s=item.Sheet;
            string mark=book.Tides.Signed(item.Index)==5?"　·  联签":"";
            Add(Paper(Entry(s.Owner.Key,s.Code+"　"+s.Volume.Title+mark,s.Title+"\n"+s.Result,
                Cmd("翻看",()=>{showing=item.Index;examining=-1;Refresh();},id:"circuit.book."+item.Index))));
        }
        if(stack.Length<=8) return;
        var prev=Cmd("上一页",()=>{indexPage--;Refresh();},id:"circuit.prev");
        var next=Cmd("下一页",()=>{indexPage++;Refresh();},id:"circuit.more");
        prev.IsEnabled=indexPage>0; next.IsEnabled=(indexPage+1)*8<stack.Length;
        int limit=(stack.Length+7)/8;
        var input=Chrome.EditBox(new TextBox { Width=58,MaxLength=4,Text=(indexPage+1).ToString(),VerticalContentAlignment=VerticalAlignment.Center });
        Name(input,"页码","circuit.number");
        void Jump()
        {
            if(!int.TryParse(input.Text,out int number) || number<1 || number>limit)
            {
                Notify($"请填 1 到 {limit} 之间的页码。",true);
                input.Focus();input.SelectAll();return;
            }
            indexPage=number-1;
            Refresh();
        }
        input.PreviewKeyDown+=(_,e)=>{ if(e.Key==System.Windows.Input.Key.Enter) { e.Handled=true;Jump(); } };
        var jump=Cmd("跳转",Jump,id:"circuit.jump");
        if(limit<=6) Add(Flow(prev,Text($"{indexPage+1} / {limit}"),next));
        else
        {
            var paging=Flow(prev,next,input,Text($"/ {limit} 页"),jump);
            paging.Margin=new Thickness(0,0,0,6);
            list.Children.Insert(3,paging);
        }
    }
}
