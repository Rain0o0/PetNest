using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
    static readonly (int,int)[] WhisperSizes=[(916,694),(720,530),(530,480),(455,455),(360,440)];

    void WhisperSample()
    {
        prefs.Chat=LocalChat;
        long stamp=clock.Now.ToUnixTimeMilliseconds();
        save.CommitTurn(Sample(77,prefs.Chat.Route) with {Question="我想给窗台上的薄荷换盆，今天合适吗？",
            At=stamp-76000,Body="**看看窗外**今天多云，光照不强，正适合换盆。你那盆薄荷的根已经从盆底长出来了吗？",Source="今天的天气 / 窗台手记"});
        save.CommitTurn(Sample(78,prefs.Chat.Route) with {Question="长出来了。换完以后放哪儿比较好？",
            At=stamp,Body="先放在有散射光的窗边，别急着晒太阳。**指向靠窗的小桌**等叶片重新挺起来，再慢慢增加光照。",Source="上轮对话 / 窗台手记 / 原文 1 条 / 同模型近期对话 / 0.8 秒"});
        Go(5);
        Settle();
        SetOffset(0);
    }

    static bool SolidButton(Button b)=>b.Background is SolidColorBrush {Color.A:>100} &&
        b.BorderBrush is SolidColorBrush {Color.A:>90} && b.BorderThickness.Left>=1;

    internal void WhisperCompare()
    {
        var bridge=typeof(HarborPanel);
        var onExit=bridge.GetMethod("SaveActivity");
        var onOpen=bridge.GetMethod("OpenCompanion");
        WhisperSample();
        Picture("thread");
        bool cards=All<TextBlock>(body).Any(x=>Id(x)=="chat.question.s077");
        bool shortcut=All<Button>(shell).Any(b=>Id(b)=="chat.desk");
        bool menu=avatar.ContextMenu!.Items.OfType<MenuItem>().Any(i=>i.Header as string=="桌边聊天");
        Console.WriteLine($"thread bubbles={cards} desk={shortcut} avatarMenu={menu}");
        Go(4); Settle(); Hit("journal.study");
        int buttons=Buttons.Count(b=>Id(b).StartsWith("journal.") && SolidButton(b));
        Console.WriteLine($"journal recentSurface={SolidButton(Button("journal.recent"))} distinctActions={buttons}");
        Picture("journal");
        Go(9); External();
        Console.WriteLine($"presets={Has("resources.presets")} nameField={bridge.GetMethod("PetCaption")!=null}");
        Picture("bundles");
        foreach(bool manual in new[]{false,true})
        {
            using var memory=new Store(":memory:");
            var timer=new Clock();
            var first=new Companion(pet.Book,memory,timer);
            first.Start(pet.Book.Courses["garden.1"]);
            timer.Skip(TimeSpan.FromSeconds(37));
            if(manual) first.Pause();
            if(onExit!=null) onExit.Invoke(null,[first,memory]); else first.Pause();
            timer.Skip(TimeSpan.FromHours(3));
            var next=onOpen!=null?(Companion)onOpen.Invoke(null,[pet.Book,memory,timer,null])!:new Companion(pet.Book,memory,timer);
            long before=next.Current!.Elapsed;
            timer.Skip(TimeSpan.FromSeconds(7));
            next.Pulse();
            Require(next.Current!=null && before==37000,"comparison clock "+before);
            Console.WriteLine($"restart manual={manual} paused={next.Current!.Paused} elapsed={before}->{next.Current.Elapsed} offlineCredit=0");
        }
        CheckHidden();
    }

    void WhisperLayout(string label)
    {
        foreach(var (w,h) in WhisperSizes) InspectSize(label,w,h,false);
        Settle();
        Require(layoutProblems.Count==0,"layout: "+string.Join(" / ",layoutProblems.Take(4)));
    }

    internal void Whisper()
    {
        WhisperSample();
        Require(All<TextBlock>(body).Count(t=>Id(t).StartsWith("chat.question."))==2 &&
            All<TextBlock>(body).Count(t=>Id(t).StartsWith("chat.answer."))==2,"thread layout");
        Picture("thread");
        WhisperLayout("thread");
        Picture("compact",455,455);
        Settle();
        Hit("chat.more.s078");
        Require(HasCaption("编辑") && HasCaption("删除"),"extra actions missing");
        Hit("chat.more.s078");
        Require(!HasCaption("编辑") && !HasCaption("删除"),"extra actions stuck");
        Hit("chat.details.s078");
        Require(Content.Contains("窗台手记"),"sources");
        Hit("chat.details.s078");
        Require(ShellButton("chat.desk").IsEnabled && ShellButton("chat.pat").IsEnabled,"chat links");
        Tap("chat.pat");
        Require(save.Turns(prefs.Chat.Route).Count==2,"pat submitted chat");
        Go(4);Settle();Hit("journal.study");
        Require(SolidButton(Button("journal.recent")),"recent looks like text");
        foreach(string key in new[]{"recent","album","passport","book","room","study","travel","trade","unread"})
            Require(SolidButton(Button("journal."+key)),"flat journal "+key);
        Picture("journal");
        WhisperLayout("journal");
        Go(9);External();
        Require(Has("resources.presets"),"no preset hub");
        Picture("bundles");
        Hit("resources.presets");
        Picture("presets");
        WhisperLayout("preset shelf");
        Hit("preset.new");
        Picture("name");
        WhisperLayout("preset form");
        Hit("preset.cancel");
        Require(Has("preset.new"),"cancel failed");
        Go(0);Settle();Tap("profile.presets");
        Require(Has("preset.new") && nav.SelectedIndex==9,"side shortcut");
        Go(5);
        Settle();
        Console.WriteLine($"thread: dark={prefs.DarkMode} turns=2 extras=true source=true pet=true journal=9/9 themesizes=4x5 layoutIssues={layoutProblems.Count}");
        CheckHidden();
    }

    void RenderDesk(FrameworkElement component,string key,int w=352,int h=432)
    {
        var size=new Size(w,h);
        component.Measure(size);
        component.Arrange(new Rect(size));
        component.UpdateLayout();
        foreach(var b in All<Button>(component).Where(x=>VisibleIn(x,component) && x.ActualHeight>0))
        {
            var rect=b.TransformToAncestor(component).TransformBounds(new Rect(b.RenderSize));
            Require(rect.Left>=-1 && rect.Right<w+1,"desk overflow "+Id(b)+" "+rect);
        }
        var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        image.Render(component);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file=File.Create(Path.Combine(folder,key+".png"));
        encoder.Save(file);
        CheckHidden();
    }

    internal void WhisperDesk()
    {
        const string question="家常饭能补多少饱腹？";
        Go(5);Settle();
        int expanded=0,closed=0;
        var desk=new HarborPanel.DeskThread(panel,()=>expanded++,()=>closed++);
        RenderDesk(desk.View,"empty");
        Button Tool(string key)=>All<Button>(desk.View).Single(b=>Id(b)=="desk."+key);
        var input=All<TextBox>(desk.View).Single(b=>Id(b)=="desk.input");
        TextBox Full()=>GetPrivate<TextBox>("editor");
        Require(!Tool("send").IsEnabled,"empty send");
        Click(Tool("prompt"));
        Require(input.Text.Length>0 && Full().Text==input.Text && save.Turns(prefs.Chat.Route).Count==0,"suggestion");
        Full().Text="改写了一半";
        desk.Refresh(false);
        Require(input.Text==Full().Text,"panel draft not shared");
        input.Text=question;
        Require(Full().Text==question,"desk draft not shared");
        Field("imageBusy",true);
        desk.Refresh(false);
        Require(!Tool("send").IsEnabled && save.Turns(prefs.Chat.Route).Count==0,"attachment guard");
        Field("imageBusy",false);
        desk.Refresh(false);
        Click(Tool("send"));
        Settle();
        desk.Refresh(true);
        var entries=save.Turns(prefs.Chat.Route);
        Require(entries.Count==1 && entries[0].Question==question && entries[0].Body.Contains("只补到 35"),"desk send: "+Status);
        Require(input.Text=="" && Full().Text=="" && !Tool("send").IsEnabled && Has("chat.more."+entries[0].Id),"failed commit or panel sync");
        desk.Refresh(false);
        RenderDesk(desk.View,"reply");
        Go(0); Settle();
        input.Text="现在心情怎么样？";
        Click(Tool("send"));
        desk.Refresh(true);
        Require(save.Turns(prefs.Chat.Route).Count==2 && nav.SelectedIndex==0,"hidden chat routing");
        input.Text="继续写下去";
        Click(Tool("expand")); Click(Tool("close"));
        Require(expanded==1 && closed==1 && GetPrivate<string>("draft")=="继续写下去","dialog controls");
        Go(5);Settle();
        Require(Full().Text==input.Text,"draft lost on re-entry");
        var ordered=save.Turns(prefs.Chat.Route);
        var shown=All<TextBlock>(desk.View).Where(t=>t.Text==ordered[0].Question || t.Text==ordered[1].Question).Select(t=>t.Text).ToArray();
        Require(shown.SequenceEqual(ordered.Select(t=>t.Question)),"newest not last");
        Field("privateMode",true);
        int total=ordered.Count;
        Click(Tool("send"));
        Require(save.Turns(prefs.Chat.Route).Count==total,"private send");
        Field("privateMode",false);
        Field("locked",true);
        Click(Tool("send"));
        Require(save.Turns(prefs.Chat.Route).Count==total,"locked send");
        Field("locked",false);
        prefs.Chat=LocalChat;
        Field("draft","");
        desk.Refresh(false);
        Require(input.Text.Length==0 && !All<TextBlock>(desk.View).Any(x=>x.Text==question),"cross-route leak");
        WhisperSample();
        desk.Refresh(true);
        RenderDesk(desk.View,"thread");
        Require(HarborPanel.SpokenCaption("**停顿**收到。**挥手**")=="（停顿）收到。（挥手）" &&
            HarborPanel.SpokenCaption("2*3=6")=="2*3=6","display stage");
        foreach(var area in new[]{new Rect(-1920,-600,1920,1040),new Rect(0,0,1080,940),new Rect(200,68,320,360)})
            foreach(var x in new[]{area.Left,area.Right-112})
                foreach(var y in new[]{area.Top,area.Bottom-140})
                    Require(area.Contains(HarborPanel.PlaceBeside(new Rect(x,y,112,140),area)),"desktop bounds");
        foreach(var type in new[]{typeof(App),typeof(PetWindow),typeof(Studio)})
            foreach(var method in type.GetMethods(Private).Where(m=>m.Name is "OnStartup" or "OnExit" or "Perform" or "Present" or "ApplyPrivacy" or "DrawStatus"))
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
        desk.Detach();
        Console.WriteLine($"desk: dark={prefs.DarkMode} drafts=both submit=2 history=chronological guards=image,privacy,lock modelScope=true navigation=0 frames=3 anchors=12 IL=ready");
        CheckHidden();
    }

    internal void WhisperLife()
    {
        var hand=pet.Book;
        int scenarios=0;
        foreach(string what in new[]{"lesson","job","study","rest","craft"})
        foreach(string path in new[]{"exit","pause","checkpoint"})
        {
            string db=Path.Combine(folder,what+"-"+path+".sqlite3");
            var time=new Clock();
            string id;
            using(var disk=new Store(db))
            {
                var first=HarborPanel.OpenCompanion(hand,disk,time,null);
                if(what=="lesson") first.Start(hand.Courses["garden.1"]);
                else if(what=="job") first.Start(hand.Jobs["runner"]);
                else if(what=="rest") first.Start(hand.Rest);
                else if(what=="craft")
                {
                    var recipe=hand.Recipes["riceball"];
                    for(int i=0;i<3;i++)
                    {
                        first.Start(hand.Jobs["runner"]);
                        first.SkipPreview(TimeSpan.FromMinutes(90));
                    }
                    while(first.State.Skills.GetValueOrDefault(recipe.Skill)<recipe.Level)
                    {
                        first.Start(hand.Courses[recipe.Skill+"."+(first.State.Skills.GetValueOrDefault(recipe.Skill)+1)]);
                        first.SkipPreview(TimeSpan.FromMinutes(90));
                    }
                    foreach(var (item,need) in recipe.Inputs)
                        if(first.Free(item)<need) first.Pay(first.Basket(item,need-first.Free(item)));
                    first.Craft("riceball");
                }
                else first.StartStudy(first.AddSubject("地理","地图集","辨认等高线","完成一道练习",15).Id);
                id=first.Current!.Key;
                Require(HarborPanel.CanContinue(first.Current),"kind "+first.Current.Plan.Kind);
                time.Skip(TimeSpan.FromSeconds(43));first.Pulse();
                if(path=="pause") first.Pause();
                if(path!="checkpoint") HarborPanel.SaveActivity(first,disk);
            }
            time.Skip(TimeSpan.FromHours(6));
            using(var disk=new Store(db))
            {
                var next=HarborPanel.OpenCompanion(hand,disk,time,new PlayOptions());
                Require(next.Current is {Elapsed:43000} run && id==run.Key && run.Paused==(path=="pause"),what+" "+path+" startup");
                Require(HarborPanel.JustRestored(next)==(path!="pause"),"receipt");
                time.Skip(TimeSpan.FromSeconds(5));next.Pulse();
                Require(next.Current!.Elapsed==(path=="pause"?43000:48000),what+" "+path+" advance");
                HarborPanel.SaveActivity(next,disk);
            }
            using(var disk=new Store(db))
            {
                var twice=HarborPanel.OpenCompanion(hand,disk,time,null);
                Require(twice.Current!.Paused==(path=="pause") && twice.Current.Key==id,"second boot");
                if(twice.Current.Paused) twice.Resume();
                twice.SkipPreview(TimeSpan.FromMilliseconds(twice.Current.Plan.Duration));
                Require(twice.Current==null && disk.ResumePoint()==null,what+" settle");
            }
            scenarios++;
        }
        foreach(string kind in new[]{"focus","game","trip","personal"})
        {
            var watch=new Clock();
            using var memory=new Store(":memory:");
            var original=HarborPanel.OpenCompanion(hand,memory,watch,new PlayOptions());
            if(kind=="personal") original.StartFocus();
            if(kind=="focus") original.Start(hand.Focus);
            if(kind=="game") original.Play(Arcade.Games.Keys.First(k=>k!="puzzle"));
            if(kind=="trip") original.Depart(original.Prepare(new Pack("near","pier",[],null,40,null)));
            watch.Skip(TimeSpan.FromSeconds(6));
            HarborPanel.SaveActivity(original,memory);
            original.PauseFocus();
            watch.Skip(TimeSpan.FromMinutes(7));
            var reopened=HarborPanel.OpenCompanion(hand,memory,watch,new PlayOptions());
            if(kind=="trip") Require(reopened.Trip!=null && !reopened.Current!.Paused && reopened.Current.Elapsed>400000,"trip time");
            else if(kind=="personal") Require(reopened.FocusTimer is {Paused:true},"personal started");
            else Require(reopened.Current is {Paused:true} && !HarborPanel.JustRestored(reopened),"automatic "+kind);
        }
        pet.Start(hand.Courses["garden.1"]);
        pet.Pause();
        HarborPanel.RefreshDeskMenu(avatar,pet);
        HarborPanel.RefreshDeskMenu(avatar,pet);
        var resume=avatar.ContextMenu!.Items.OfType<MenuItem>().Single(m=>Id(m)=="pet.resume");
        Require(HarborPanel.WelcomeCaption(avatar).Contains("暂停"),"manual status");
        resume.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,resume));
        Require(pet.Current is {Paused:false} && !HarborPanel.WelcomeCaption(avatar).Contains("暂停"),"resume from pet");
        HarborPanel.RefreshDeskMenu(avatar,pet);
        Require(!avatar.ContextMenu.Items.OfType<MenuItem>().Any(m=>Id(m)=="pet.resume"),"stale resume");
        CheckHidden();
        Console.WriteLine($"life: reopen={scenarios}/15 2 boots each; focus+personal+game paused; trip=wall; pause stays; offline credit=0; settlement=once; pet resume=1");
    }
}
