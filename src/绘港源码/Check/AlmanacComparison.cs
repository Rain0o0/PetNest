using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using PetNest.Harbor;
using PetNest.Desktop;
using PetNest.Application;
using PetNest.Infrastructure;
using PetNest.Domain;
using Ticket=PetNest.Harbor.Ticket;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void AlmanacPair()
    {
        Go(0); Hit("home.map"); Hit("map.ferry");
        for(int chapter=0;chapter<3;chapter++)
        {
            var round=new Round(new Ticket("ferry",chapter));
            while(!round.Won)
            {
                var step=round.Hint();
                Require(round.Move(step.Cell),"track");
                Hit("tile."+step.Cell);
            }
            if(chapter!=2) Hit("next");
        }
        bool reverse=Has("post.flip");
        Picture("card",958,728);
        Hit("pin"); Hit("see.home");
        var view=All<Scene>(body).First();
        int hour=(int)typeof(Scene).GetField("<hour>P",Private)!.GetValue(view)!;
        Picture("window",962,777);
        Console.WriteLine($"after 3 railway puzzles + pin: local={clock.Now:HH:mm} window={hour}:00 flip={reverse}");
        Press("活动设置"); Press("交给桌宠");
        bool food=Has("rations.buy"),auto=Has("rations.walk");
        Picture("rhythm",1000,862);
        Go(12); Arrange(916,694);
        bool route=Has("circuit.open");
        Picture("coast",960,804);
        Go(15); Arrange(916,694);
        bool pilot=Has("arcade.pilot");
        Picture("arcade",916,750);
        Hit("arcade.rod");
        bool live=Has("reel.zone.0");
        Require(Has("rod.depth.0"),"existing turn mode");
        Picture("rod",916,804);
        Console.WriteLine($"idle: auto-meal={food} continuous={auto} survey={route}; games: navigation={pilot} live rod={live} turn rod=True");
    }

    internal static int LiveHours(string folder)
    {
        var preview=PreviewApplication();
        var settings=new Settings { Top=false, SkinKey="builtin", GuideDone=true, Daily=new(){Enabled=true,AutoStudy=true,AutoCare=true,AutoWork=true}};
        int count=0;
        using var saved=new Store(":memory:",()=>"real-host-"+ ++count);
        var clock=new Clock();
        clock.Skip(TimeSpan.FromMinutes(748));
        var model=new Companion(Handbook.Load(),saved,clock);
        var owner=new PetWindow(model,settings,null){ShowInTaskbar=false,ShowActivated=false};
        preview.MainWindow=owner;
        void Set(string key,object value)=>typeof(App).GetField(key,Private)!.SetValue(preview,value);
        Set("demo",true);Set("avatar",owner);Set("pet",model);Set("prefs",settings);Set("profile",folder);Set("store",saved);
        var host=new Studio(model,owner,settings,true,()=>{},folder) {ShowInTaskbar=false};
        Set("studio",host);
        static void Drain()=>Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        try
        {
            HarborPanel.Ledger(host).Manage(true,true);
            Require(Sunrise.Guard(host).Hidden,"should start hidden");
            owner.Show();Drain();
            Require(!Sunrise.Guard(host).Hidden,"avatar not visible");
            var first=clock.Now;
            model.Observe(true);
            int wake=0,sat=100,mood=100,energy=100;
            for(int day=0;day<5;day++)
            {
                DateTimeOffset end=first.AddDays(day+1);
                while(clock.Now<end)
                {
                    var next=host.NextDayCheck!.Value;
                    var before=model.Current;
                    if(before!=null)
                    {
                        var until=clock.Now.AddMilliseconds(before.Plan.Duration-before.Elapsed);
                        if(until<next) next=until;
                    }
                    if(next>end) next=end;
                    Require(next>clock.Now,"no tick "+clock.Now);
                    clock.Skip(next-clock.Now);
                    model.Observe(true);model.Pulse();model.Observe(true);
                    if(clock.Now.Minute<6) model.AdvanceTown();
                    sat=Math.Min(sat,model.State.Satiety);
                    mood=Math.Min(mood,model.State.Mood);
                    energy=Math.Min(energy,model.State.Energy);
                    if(host.NextDayCheck<=clock.Now)
                    {
                        host.WakePlanning();
                        if(++wake%12==0) Drain();
                        Require(host.NextDayCheck>clock.Now,"no next check");
                    }
                }
                var pay=Rations.Pay(model,settings.Daily,Exchange.Day(clock.Now.AddSeconds(-1),model.Town.Offset));
                var log=TrekLog.Read(model);
                Console.WriteLine($"WPF day={day+1} jobs={pay.Jobs} work={pay.Minutes}min salary={pay.Base/100m} cost={pay.Bought*9} books={log.Finished.Count} min={sat}/{mood}/{energy}");
                Require(pay.Jobs>0 && pay.Base>pay.Bought*900 && log.Finished.Count>=2*(day+1) && pay.Bought>0,"real scheduler "+pay+" "+((TextBlock)host.FindName("Tip")).Text);
                Require(model.Last("garden","meal")==null && sat>=30 && mood>=50 && energy>=settings.Daily.Floor,"unexpected fallback");
            }
            Console.WriteLine($"PASS WakePlanning real host, {wake} scheduled checks, 5/5 operating days, zero free meals");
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
