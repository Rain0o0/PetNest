using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using PetNest.Harbor;
using PetNest.Desktop;
using PetNest.Application;
using PetNest.Infrastructure;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static bool Track(Angler game)=>game.Net+game.Speed*0.16>game.Fish && game.Wear<0.78;
    static Angler Land(int fish,int n=123)
    {
        var game=new Angler(fish,n);
        game.Hold(true);
        while(!game.Finished)
        {
            game.Hold(Track(game));
            game.Tick(1.0/30);
        }
        return game;
    }
    internal void RodSweep()
    {
        int catches=0,breaks=0;
        var scores=new List<int>();
        for(int i=0;i<9;i++)
        {
            for(int seed=0;seed<40;seed++)
            {
                var game=Land(i,seed);
                if(game.Phase==ReelPhase.Caught) { catches++; scores.Add(game.ScoreMs); }
                var held=new Angler(i,seed);
                held.Hold(true);
                for(int k=0;k<36;k++) held.Tick(0.1);
                if(held.Phase==ReelPhase.Snapped) breaks++;
                var drop=new Angler(i,seed);drop.Hold(true);drop.Hold(false);
                for(int k=0;k<140;k++) drop.Tick(0.25);
                Require(drop.Phase==ReelPhase.Slipped,"auto catch");
            }
        }
        Require(catches==360 && breaks==360,"controls: "+catches+" / "+breaks);
        var timing=new Angler(8,3);timing.Hold(true);timing.Tick(0.25);
        var pos=timing.Net;
        timing.Pause();timing.Tick(.25);
        timing.Hold(true);timing.Tick(4);
        Require(timing.Phase==ReelPhase.Paused && timing.Net==pos,"time drift");
        Console.WriteLine($"live water: tracked={catches}/360, stuck={breaks}/360, no input=360 misses; min/max={scores.Min()}..{scores.Max()}ms");
        var before=Rations.Pay(pet,Enabled);
        var slip=CatchSlip.Landed(Land(7));
        long one=slip.Sell(pet);
        Require(one==200 && slip.Sell(pet)==0 && pet.State.Minor==200,"double trade");
        var spare=CatchSlip.Landed(Land(4));
        Require(spare.Offer(pet)==100 && spare.Sell(pet)==100 && pet.State.Minor==300,"partial");
        var blocked=CatchSlip.Landed(Land(0));
        Require(blocked.Offer(pet)==0 && blocked.Sell(pet)==0,"cap");
        var after=Rations.Pay(pet,Enabled);
        Require(after.Available==before.Available && after.TodayFish==300 && pet.Browse("travel").Rows.Count(r=>r.Category=="catch")==2,"player income pacing or missing tickets");
        Require(after.TodayFish==300 && after with{TodayFish=0}==before && pet.State.Satiety==75 && pet.State.Energy==80,"work statistics");
        var copy=Path.Combine(folder,"tackle.sqlite3");
        Store.ImportLife(save.ExportLife(false),copy,pet.Book);
        using(var store=new Store(copy))
        {
            var reload=new Companion(pet.Book,store,clock);
            Require(reload.State.Minor==300 && blocked.Sell(reload)==0,"cap lost on restore");
        }
        clock.Skip(TimeSpan.FromMinutes(747));
        pet.AdvanceTown();
        Require(pet.Now.Hour==3 && blocked.Offer(pet)==0,"early reset");
        clock.Skip(TimeSpan.FromMinutes(1));pet.AdvanceTown();
        Require(blocked.Sell(pet)==100 && slip.Sell(pet)==0 && pet.State.Minor==400,"day change");
        Require(Rations.Pay(pet,Enabled).Start==before.Start,"starting cash changed");
        var free=CatchSlip.Landed(Land(5));free.Release();
        Require(free.Sell(pet)==0 && pet.State.Minor==400,"release");
        Console.WriteLine($"daily limit=3, 04:00 rollover, repeat=0, release=0, jobs={after.Base} budget={after.Goal}; {save.CheckIntegrity()}");
    }
    internal void AngleUI()
    {
        Go(15);Hit("arcade.rod");
        Picture("pool");
        Hit("reel.zone.0");
        Picture("start");
        ReelWater Area()=>All<ReelWater>(body).Single();
        var area=Area();
        Require(!area.Running && Button("reel.pause").Content?.ToString()=="下竿","unexpected timer");
        var g=area.Game;
        g.Hold(true);
        Require(g.Progress==0 && g.Wear==0,"fresh HUD");
        for(int k=0;k<46;k++) area.Frame(.04);
        Require(g.Taut && g.Wear<1 && g.Direction.Contains("松手"),"warning before break");
        Picture("strain",702,600);
        g.Hold(false);
        area.Frame(.07);
        Require(!g.Taut,"still under strain");
        g.Hold(true);
        for(int k=0;k<32;k++) area.Frame(.04);
        Require(Has("reel.retry") && !Has("fish.trade") && Content.Contains("断了"),"snap");
        Hit("reel.retry");
        area=Area();g=area.Game;g.Hold(true);
        for(int k=0;k<60;k++){g.Hold(Track(g));area.Frame(.0333);}
        Picture("tug",932,744);
        Hit("reel.pause");
        Require(g.Phase==ReelPhase.Paused && Button("reel.pause").Content?.ToString()=="继续","pause");
        Go(12);Go(15);Arrange(800,620);
        area=Area();
        Require(area.Game==g && !area.Running,"lost draft");
        g.Hold(true);
        for(int k=0;k<1100 && !g.Finished;k++){g.Hold(Track(g));area.Frame(1d/30);}
        Require(g.Phase==ReelPhase.Caught && Has("fish.trade"),"land");
        Picture("offer");
        var payout=Button("fish.trade");Click(payout);Click(payout);
        Require(pet.State.Minor==100 && !Has("fish.trade") && Content.Contains("换得"),"paid "+Status);
        Picture("paid");
        Hit("reel.pin");Require(Has("room.unpin-fish"),"no print");
        Go(15);Hit("reel.leave");Hit("rod.depth.0");
        foreach(int move in CastPath(PierRod.Species[0])) Hit("rod.pull."+move);
        Hit("fish.trade");
        Require(pet.State.Minor==200,"turn payout");
        Hit("rod.again");Hit("reel.zone.2");
        Theme();Picture("deep",710,582);
        area=Area();g=area.Game;g.Hold(true);
        for(int k=0;k<1100 && !g.Finished;k++){g.Hold(Track(g));area.Frame(1d/30);}
        Require(g.Phase==ReelPhase.Caught,"deep");
        Hit("fish.release"); Require(pet.State.Minor==200 && !Has("fish.trade"),"release");
        Console.WriteLine("zero-start HUD, strain warning + relief, real-time and turn fishing, lost click, cap, retry, dark, pause, release and window pin ok");
    }

    internal static int NativeReel(string folder)
    {
        var preview=PreviewApplication();
        var settings=new Settings { Top=false, SkinKey="builtin", GuideDone=true };
        using var saved=new Store(":memory:");
        var clock=new Clock();
        var model=new Companion(Handbook.Load(),saved,clock);
        var owner=new PetWindow(model,settings,null){ShowInTaskbar=false,ShowActivated=false};
        preview.MainWindow=owner;
        void Set(string key,object value)=>typeof(App).GetField(key,Private)!.SetValue(preview,value);
        Set("demo",true);Set("avatar",owner);Set("pet",model);Set("prefs",settings);Set("profile",folder);Set("store",saved);
        var host=new Studio(model,owner,settings,true,()=>{},folder) {ShowInTaskbar=false};
        InputMethod.SetIsInputMethodEnabled(host,false);Set("studio",host);
        var list=(StackPanel)host.FindName("ContentList");
        static void Drain()=>Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        static void Spin(int ms)
        {
            var f=new DispatcherFrame();
            var t=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(ms)};
            t.Tick+=(_,_)=>{t.Stop();f.Continue=false;};
            t.Start();Dispatcher.PushFrame(f);
        }
        void Choose(string id)
        {
            All<Button>(list).Single(b=>Id(b)==id).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Drain();
        }
        try
        {
            owner.Show();host.Show();host.Activate();Drain();
            HarborPanel.Navigate(host,15);Drain();Choose("arcade.rod");Choose("reel.zone.0");
            var water=All<ReelWater>(list).Single();
            water.BringIntoView();water.Focus();Drain();
            void Keying(bool down)
            {
                var e=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(water),Environment.TickCount,Key.Space)
                {RoutedEvent=down?Keyboard.PreviewKeyDownEvent:Keyboard.PreviewKeyUpEvent};
                water.RaiseEvent(e);Require(e.Handled,"space routed");
            }
            Keying(true);Spin(265);
            Require(water.Running && water.Game.Time>0 && water.Game.Net<0.5,$"start active={host.IsActive} focus={water.IsKeyboardFocusWithin} {water.Game.Phase} {water.Game.Time}");
            Keying(false);Spin(60);
            string Action()=>All<Button>(list).Single(b=>Id(b)=="reel.pause").Content?.ToString()??"";
            Require(Action()=="暂停","play caption");
            Choose("reel.pause");
            var holdTime=water.Game.Time;
            Spin(90);
            Require(Action()=="继续" && !water.Running && holdTime==water.Game.Time,"pause caption or drift");
            Choose("reel.pause");Spin(150);
            Require(Action()=="暂停" && water.Running && water.Game.Time>holdTime && !water.Game.Down,"resume drift");
            Console.WriteLine("pause and resume: captions, held time and unpressed line verified");
            CaptureClient(host,Path.Combine(folder,"native-fishing.png"));
            HarborPanel.Navigate(host,14);Drain();
            double elapsed=water.Game.Time;Spin(140);
            Require(!water.Running && elapsed==water.Game.Time && water.Game.Phase==ReelPhase.Paused,"kept playing");
            Console.WriteLine("native Space down/up, actual timer, leave page paused and released; active ms="+(int)(elapsed*1000));
        }
        finally
        {
            host.Exit();owner.Close();Drain();
            Require(new WindowInteropHelper(host).Handle==IntPtr.Zero && new WindowInteropHelper(owner).Handle==IntPtr.Zero,"window survived");
            preview.Shutdown();
        }
        return 0;
    }
}
