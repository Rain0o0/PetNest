using PetNest.Application;
using PetNest.Contracts;
using PetNest.Harbor;
using PetNest.Domain;
using PetNest.Infrastructure;
using System.IO;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void CircuitPersistence()
    {
        string path=Path.Combine(folder,"walk.sqlite3");
        var watch=new Clock();
        var scene=new OpenBook(18,true,0);
        string key;
        using(var store=new Store(path))
        {
            var p=new Companion(pet.Book,store,watch);
            TrekLog.Start(p,scene);
            watch.Skip(TimeSpan.FromMinutes(6));
            HarborPanel.SaveActivity(p,store);
            key=p.Current!.Key;
        }
        watch.Skip(TimeSpan.FromDays(1));
        using(var store=new Store(path))
        {
            var p=HarborPanel.OpenCompanion(pet.Book,store,watch,null);
            Require(p.Current is {Paused:false,Elapsed:360000} && p.Current.Key==key,"resume without offline earnings");
            p.Pause(); p.Stop(key);
            Require(p.Current==null && TrekLog.Read(p).Active==null,"cancel first");
            for(int i=0;i<5;i++)
            {
                var item=i==0 ? scene : TrekLog.Read(p).Active!;
                Require(item.Index==18 && item.Alt && item.Part==i,"restart");
                TrekLog.Start(p,item);
                if(i==1)
                {
                    string id=p.Current!.Key;
                    p.Pause(); p.Stop(id);
                    Require(TrekLog.Read(p).Active==item,"cancel middle");
                    TrekLog.Start(p,item);
                }
                watch.Skip(TimeSpan.FromMilliseconds(item.Next.Duration)); p.Pulse();
                Require(TrekLog.Block(p,item)!=null && p.Current==null,"duplicate");
            }
            var log=TrekLog.Read(p);
            Require(log.Finished.Count==1 && log.Active==null && log.Count(0)==1 && log.Fresh()==0 && log.When(18)>0,"album");
            TrekLog.Start(p,log.Next()!);
            watch.Skip(TimeSpan.FromMinutes(10));p.Pause();
            HarborPanel.SaveActivity(p,store);
        }
        var target=Path.Combine(folder,"transfer.sqlite3");
        using(var store=new Store(path))
        {
            var p=HarborPanel.OpenCompanion(pet.Book,store,watch,null);
            Require(p.Current is {Paused:true,Elapsed:600000} && TrekLog.Read(p).Finished.Count==1,"kept pause");
            Store.ImportLife(store.ExportLife(false),target,pet.Book);
        }
        using(var store=new Store(target))
        {
            var p=HarborPanel.OpenCompanion(pet.Book,store,watch,null);
            Require(p.Current is {Paused:true,Elapsed:600000} && TrekLog.Read(p).Find(18) is {Alt:true,Part:5},"migration");
            p.Resume(); watch.Skip(TimeSpan.FromMinutes(120));p.Pulse();
            Require(TrekLog.Read(p).Active is {Index:0,Part:1},"continues on restored copy");
            Console.WriteLine($"resume=6 min, paused=10 min, duplicate=blocked, cancelled=2; exported={store.CheckIntegrity()}");
        }
        var a=new Notebook(folder,false);
        Require(!a.Tides.Provision && !a.Tides.Circuit,"implicit permission");
        a.Manage(true,true);
        var b=new Notebook(folder,false);
        Require(b.Tides.Provision && b.Tides.Circuit,"forgot permissions");
        b.Manage(false,false);
        Require(new Notebook(folder,false).Tides is {Provision:false,Circuit:false},"not revoked");
        CheckHidden();
    }

    internal void LivingWage()
    {
        var options=Enabled with {StartHour=4,StopHour=3};
        var pages=new TidePages{Provision=true,Circuit=true};
        foreach(var g in new[]{new DayGuard(true,false,false,false,false),new DayGuard(false,true,false,false,false),
            new DayGuard(false,false,true,false,false),new DayGuard(false,false,false,true,false),new DayGuard(false,false,false,false,true)})
            Require(Rations.Act(pet,options,g,pages)==null && pet.Current==null,"busy work");
        Require(Rations.Act(pet,options with{ResumeAt=pet.Now.AddHours(1)},Clear,pages)==null,"deferred");
        Require(Rations.Act(pet,options,Clear,pages,true)==null,"overrode once");
        Require(Rations.Act(pet,options with{Enabled=false},Clear,pages)==null,"off");
        clock.Skip(TimeSpan.FromHours(12)+TimeSpan.FromMinutes(28));
        pet.AdvanceTown();
        int n=0;
        void Simulate(string name, int days,DailyOptions o,TidePages prefs,int share=0)
        {
            var sim=new Clock();
            sim.Skip(TimeSpan.FromMinutes(748));
            using var box=new Store(":memory:",()=>"survey-test-"+ ++n);
            var model=new Companion(pet.Book,box,sim);
            if(share>0) model.ConfirmFunds(model.PreviewFunds(new FinanceOrder("goal",250000,"",share,true,"出门车票")));
            var initial=Rations.Pay(model);
            long cash=model.State.Minor;
            Require(cash==0 && initial.Base==0 && initial.Bought==0 && model.Now.Hour==4,"initial conditions");
            int sat=model.State.Satiety, energy=100, mood=100;
            long ordinary=0,outgoing=0,extra=0,deposit=0;
            var start=model.Now;
            model.Observe(true);
            using var f=new StreamWriter(Path.Combine(folder,name+".csv"));
            f.WriteLine("day,base,premium,workMinutes,jobs,rice,cost,surplus,wallet,visits,satiety,energy,mood");
            for(int d=0;d<days;d++)
            {
                DayPay? pay=null;
                for(int i=0;i<1440;i++)
                {
                    model.Pulse();
                    model.Observe(true);
                    if(i%60==0) model.AdvanceTown();
                    sat=Math.Min(sat,model.State.Satiety);
                    energy=Math.Min(energy,model.State.Energy);
                    mood=Math.Min(mood,model.State.Mood);
                    if(model.Current==null && (i%5==0 || i==0))
                    {
                        string? notice=Rations.Act(model,o,Clear,prefs);
                        if(model.State.Satiety<35 && Companion.Limits(o,Clear,sim.Now)==null && notice==null)
                            throw new InvalidDataException($"unfed d={d},m={i},state={model.State.Satiety}/{model.State.Minor},pay={Rations.Pay(model)}");
                    }
                    if(i==1439) pay=Rations.Pay(model,o);
                    sim.Skip(TimeSpan.FromMinutes(1));
                }
                var daily=pay!;
                var cost=900L*daily.Bought;
                var stock=model.State;
                ordinary+=daily.Base;outgoing+=cost;extra+=daily.Premium;deposit+=daily.Deposit;
                f.WriteLine($"{d+1},{daily.Base},{daily.Premium},{daily.Minutes},{daily.Jobs},{daily.Bought},{cost},{daily.Base-cost},{stock.Minor},{TrekLog.Read(model).Finished.Count},{stock.Satiety},{stock.Energy},{stock.Mood}");
                Require(daily.Jobs>0 && daily.Minutes<=(share==0?145:300) && daily.TakeHome>=daily.Goal*100 && daily.Premium>=0,"work "+daily);
                Require(daily.Bought<=Rations.MealCap && stock.Minor==ordinary+extra-outgoing-deposit,"ledger "+daily);
                Require(daily.TakeHome>cost,"base can't cover food "+daily);
                Require(model.Last("garden","meal")==null,"free dinner");
            }
            Require(sat>=22 && mood>=55 && energy>=o.Floor && ordinary>outgoing+deposit && (share==0 || deposit>0),"stats");
            Require(!prefs.Circuit || TrekLog.Read(model).Finished.Count>days,"no progress");
            Console.WriteLine($"{name}: days={days} base={ordinary/100m}, bonus={extra/100m}, meals={outgoing/100m}, savings={deposit/100m}, surplus={(ordinary-outgoing-deposit)/100m}, min S/M/E={sat}/{mood}/{energy}, books={TrekLog.Read(model).Finished.Count} fallback=0");
        }
        for(int diff=16;diff<=20;diff++)
        {
            var partialClock=new Clock();
            using var empty=new Store(":memory:");
            var paused=new Companion(pet.Book,empty,partialClock);
            paused.Care(diff);
            int start=paused.State.Satiety;
            Require(start is >=35 and <45 && paused.State.Minor==0,"low stock trial");
            Rations.Act(paused,options,Clear,pages);
            var first=paused.Current?.Plan;
            Require(first is {Kind:"job",Pay:>=9},"first shift must cover a meal");
            partialClock.Skip(TimeSpan.FromMinutes(first!.Minutes)); paused.Pulse();
            Rations.Act(paused,options,Clear,pages);
            Require(paused.State.Satiety>start && Rations.Pay(paused).Bought==1 && paused.Last("garden","meal")==null,"first refill");
        }
        Console.WriteLine("5 low-stock starts, satiety 35..43, first shift covered dinner");
        Simulate("day",14,options,pages);
        Simulate("regular",46,new DailyOptions{Enabled=true,AutoWork=true,AutoCare=true,AutoStudy=true},pages);
        Simulate("savings",21,new DailyOptions{Enabled=true,AutoWork=true,AutoCare=true,AutoStudy=true},pages,50);
        Simulate("simple",7,options with{AutoStudy=false},new TidePages{Provision=true});
        Go(0);
        Day(options);
        HarborPanel.Ledger(panel).Manage(true,true);
        Require(Sunrise.Tick(panel,pet,Clear)!=null && pet.Current?.Plan.Kind=="job","real sunrise");
        Advance(pet.Current!.Plan.Minutes);
        pet.Care(22);
        long before=pet.State.Minor;
        Require(Rations.WillBuy(panel,pet) && Sunrise.DayContext(panel,pet).Contains("9 贝壳") && !Sunrise.DayContext(panel,pet).Contains("家常饭"),"wrong pantry prediction");
        Require(Sunrise.Tick(panel,pet,Clear)!=null && pet.State.Minor==before-900 && pet.State.Satiety>=45,"auto purchase");
        Console.WriteLine($"wake={before}->{pet.State.Minor} satiety={pet.State.Satiety}");
        CheckHidden();
    }
}
