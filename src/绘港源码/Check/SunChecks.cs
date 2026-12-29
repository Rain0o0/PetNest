using System.IO;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Harbor;
using PetNest.Domain;
using PetNest.Infrastructure;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static ChatOptions LocalChat => new() { Provider=Backend.Ollama, Window=8192 };
    static ModelFeatures Caps => new(true,true,true,true,8192);
    static Turn Sample(int i,string route) => new($"s{i:000}",route,$"第{i}次的育苗记录是怎样的？",
        $"第{i}次换盆时，把幼苗移到了散射光下。"+new string('苗',126),"示例","",1700000000000+i,false,false);

    void Day(DailyOptions daily) => typeof(Studio).GetMethod("SetDay",Private)!.Invoke(panel,[daily]);

    internal void SunCompare()
    {
        Go(0);
        Picture("sun-home");
        Go(5);
        Picture("sun-chat");
        Go(0);
        pet.Care(22);
        Day(Enabled);
        Console.WriteLine($"care before={pet.State.Satiety} stock={pet.Free("fruit")} wallet={pet.State.Minor} check_seconds={(panel.NextDayCheck!.Value-pet.Now).TotalSeconds}");
        Picture("sun-hungry");
        var first = pet.OptionsForDay(prefs.Daily,Clear).Choices[0];
        pet.ChooseActivity(first.Key,prefs.Daily,Clear,false);
        Console.WriteLine($"care choice={first.Key} after={pet.State.Satiety} wallet={pet.State.Minor}");
        pet.Care(16);
        int before = pet.State.Satiety;
        bool refused = false;
        try { pet.Tend("meal"); } catch (InvalidOperationException) { refused=true; }
        Console.WriteLine($"meal second_before={before} refused={refused} after={pet.State.Satiety}");
        var o = LocalChat;
        var prompt = DialogText.Compose(o,Caps,"下次育苗要注意什么？","本地时间 2026-12-19 15:32",
            Enumerable.Range(1,16).Select(i=>Sample(i,o.Route)).ToList(),null,false,"","");
        Console.WriteLine($"chat history=16 raw={prompt.Count(p=>p.Role=="assistant")} summary={prompt.Any(p=>p.Text.Contains("旧对话摘录"))} estimate={prompt.Sum(p=>DialogText.Estimate(p.Text))}");
        CheckHidden();
    }

    internal void SunFood()
    {
        Go(0);
        pet.Care(22);
        Require(Sunrise.Tick(panel,pet,Clear) == null,"care without consent");
        Day(Enabled with { AutoCare=false });
        Require(panel.NextDayCheck == pet.Now.AddMinutes(5) && Sunrise.Tick(panel,pet,Clear) == null,"suggestion-only");
        Day(Enabled with {Enabled=false});
        Press("活动设置");
        Hit("care.only");
        Require(prefs.Daily.Enabled && prefs.Daily.AutoCare && !prefs.Daily.AutoStudy && !prefs.Daily.AutoWork,"care only toggle");
        Press("收起设置");
        Require(panel.NextDayCheck == pet.Now.AddSeconds(5),"quick check");
        clock.Skip(TimeSpan.FromSeconds(4));
        panel.WakePlanning();
        Require(pet.State.Satiety==31 && panel.NextDayCheck>pet.Now,"early automation");
        clock.Skip(TimeSpan.FromSeconds(1));
        panel.WakePlanning();
        Require(pet.State.Satiety==31 && panel.NextDayCheck>pet.Now && Sunrise.Guard(panel).Hidden,"hidden guard");
        Refresh();
        Picture("hungry");
        foreach(var g in new[]{new DayGuard(true,false,false,false,false),new DayGuard(false,true,false,false,false),
            new DayGuard(false,false,true,false,false),new DayGuard(false,false,false,true,false),new DayGuard(false,false,false,false,true)})
            Require(Sunrise.Tick(panel,pet,g)?.Contains("等待") == true && pet.State.Satiety==31,"guard bypass");
        Day(Enabled with { ResumeAt=pet.Now.AddMinutes(10) });
        Require(Sunrise.Tick(panel,pet,Clear)?.Contains("暂缓") == true && pet.State.Satiety==31,"pause lost");
        Day(Enabled with {StartHour=18,StopHour=20});
        Require(Sunrise.Tick(panel,pet,Clear)!=null && pet.State.Satiety==31,"outside permitted time");
        Day(Enabled);
        Require(panel.NextDayCheck == pet.Now.AddSeconds(5),"settings retry");
        Require(Sunrise.Shortage(pet,false,0,false)==null && Sunrise.Shortage(pet,true,3,false)==null &&
            Sunrise.Shortage(pet,true,0,true)==null,"silent opt-out");
        var line=Sunrise.Shortage(pet,true,0,false);
        Require(line?.Contains("没吃的") == true && Sunrise.Shortage(pet,true,0,false)==null,"single local reminder");
        var message=Sunrise.Tick(panel,pet,Clear);
        Require(message?.Contains("31 → 35")==true && pet.State.Satiety==35 && pet.State.Minor==0 && pet.Last("garden","meal")!.Detail.Contains("35"),"first meal: "+message);
        Require(Sunrise.CheckMeal(panel,pet,Clear,_=>throw new Exception("unexpected food alert"))==null,"boundary meal");
        Day(Enabled with{AutoWork=false});
        Require(Sunrise.Tick(panel,pet,Clear)==null && pet.Current==null,"boundary care should not start work");
        Console.WriteLine($"quick=5s hidden/private/lock/busy/quiet/pause/hours protected; {message}; reminder={line}");
        pet.Care(1);
        Refresh();
        Picture("cooldown");
        Require(!Button("meal.home").IsEnabled && Has("home.food"),"cooldown button");
        Hit("home.shift");
        Require(nav.SelectedIndex == 2 && pet.Current==null && Has("jobs.open") && Has("job.sort.time"),"look at shifts without starting");
        Go(0);
        Hit("home.food");
        Require(nav.SelectedIndex == 3 && GetPrivate<string>("shop")=="food" && Content.Contains("苹果") && !Content.Contains("小台灯"),"shop shortcut");
        Go(0);
        Refused(()=>pet.Tend("meal"),"duplicate");
        clock.Skip(TimeSpan.FromSeconds(7199));
        Require(Sunrise.Wait(pet)==1 && !pet.OptionsForDay(Enabled,Clear).Choices.Any(w=>w.Key=="use:pantry"),"119:59");
        Refused(()=>pet.Tend("meal"),"last second");
        clock.Skip(TimeSpan.FromSeconds(1));
        Require(Sunrise.Wait(pet)==0 && Sunrise.Shortage(pet,true,0,false)==null,"120:00; reminder must still be quiet");
        pet.Tend("meal");
        pet.Care(1);
        clock.Skip(TimeSpan.FromMinutes(120));
        Require(Sunrise.Shortage(pet,true,0,false)!=null && Sunrise.Shortage(pet,true,0,false)==null,"reminder at 4h");
        Console.WriteLine("pantry 119:59 denied; 120:00 accepted; reminder 0h on, 2h off, 4h on");
        using var stock = new Screen(Path.Combine(folder,"stock"));
        stock.Go(0);
        stock.pet.Start(stock.pet.Book.Jobs["runner"]);
        stock.Finish();
        stock.pet.Pay(stock.pet.Basket("fruit",1));
        long wallet = stock.pet.State.Minor;
        stock.pet.Care(22);
        var till = Sunrise.Remember(stock.pet.Now.AddMinutes(20),stock.pet);
        stock.Day(Enabled with { ResumeAt=till });
        int sat = stock.pet.State.Satiety;
        Require(Sunrise.Shortage(stock.pet,true,0,false)==null,"false shortage");
        var fed = Sunrise.Tick(stock.panel,stock.pet,Clear);
        Require(stock.pet.State.Minor==wallet && stock.pet.Free("fruit")==0 && stock.pet.State.Satiety==sat+stock.pet.Book.Stock["fruit"].Use.Delta &&
            stock.pet.Last("garden","meal")==null && stock.prefs.Daily.ResumeAt==till,"eat available food: "+fed);
        Console.WriteLine($"work cooldown preserved, {fed}, wallet={wallet} unchanged");
        CheckHidden();
    }

    internal void SunBalance()
    {
        Go(0);
        var job=pet.Book.Jobs["runner"];
        int initial=pet.State.Satiety;
        pet.Start(job);
        Finish();
        Require(pet.State.Satiety==initial-PetNest.Tides.Living.Cost(job) && pet.Last("job",job.Id)!.Delta==job.Pay*100,"base settlement");
        pet.Pay(pet.Basket("fruit",1));
        pet.Use("fruit");
        int s=pet.State.Satiety;
        Require(s>=80 && PetNest.Tides.Living.Condition(job,pet.State)==1 && PetNest.Tides.Living.Condition(job,pet.State with {Mood=70})==2 &&
            PetNest.Tides.Living.Condition(job,pet.State with {Satiety=79,Mood=100})==0,"nutrition thresholds");
        pet.Start(job);
        Finish();
        Require(pet.Last("job",job.Id)!.Delta==(job.Pay+1)*100 && pet.State.Satiety==s-PetNest.Tides.Living.Cost(job),"nutrition settlement");
        var course=pet.Book.Courses["garden.1"];
        int old=pet.State.Satiety;
        pet.Start(course);
        Finish();
        Require(pet.State.Satiety==old-PetNest.Tides.Living.Cost(course) && PetNest.Tides.Living.Bonus(course,pet.State)==0,"study settlement");
        Console.WriteLine($"runner {job.Pay} → {job.Pay+1}, satiety {initial} → {initial-PetNest.Tides.Living.Cost(job)} → {s} → {old}; lesson cost {PetNest.Tides.Living.Cost(course)}");
        var profiles=pet.Book.Jobs.Values.Concat(pet.Book.Courses.Values).ToArray();
        foreach(var plan in profiles)
        {
            int cost=PetNest.Tides.Living.Cost(plan);
            Require(cost is >=1 and <=3 && cost==Math.Min(3,(int)Math.Ceiling(plan.Minutes/15.0)),"profile "+plan.Id);
        }
        using var idle = new Screen(Path.Combine(folder,"idle"));
        idle.Go(0);
        idle.Day(Enabled with {AutoStudy=false,AutoWork=false,StartHour=12,StopHour=0});
        idle.pet.Care(22);
        int times=0,min=100,max=0;
        for(int i=0;i<32;i++)
        {
            if(i>0){ idle.clock.Skip(TimeSpan.FromMinutes(15)); idle.pet.Care(1); }
            int before=idle.pet.State.Satiety;
            min=Math.Min(before,min);
            Sunrise.Tick(idle.panel,idle.pet,Clear);
            int after=idle.pet.State.Satiety;
            if(after>before) times++;
            max=Math.Max(after,max);
        }
        Console.WriteLine($"plans={profiles.Length} idle=8h slots=32 free={times} range={min}..{max} wallet={idle.pet.State.Minor}");
        Require(times==4 && min==19 && max==35 && idle.pet.State.Minor==0 && idle.pet.Current==null,"idle balance");
        var db = Path.Combine(folder,"kitchen-"+Guid.NewGuid().ToString("N")+".sqlite3");
        var realClock = new Clock();
        using (var first = new Store(db))
        {
            var resident = new Companion(Handbook.Load(),first,realClock);
            resident.Care(22);
            resident.Tend("meal");
            resident.Care(1);
            Require(resident.State.Satiety==33 && Sunrise.Wait(resident)==120,"persist receipt");
        }
        realClock.Skip(TimeSpan.FromSeconds(7199));
        using (var second = new Store(db))
        {
            var resident = new Companion(Handbook.Load(),second,realClock);
            Require(resident.State.Satiety==33 && Sunrise.Wait(resident)==1,"receipt after reopen");
            Refused(()=>resident.Tend("meal"),"reopen cooldown bypass");
            realClock.Skip(TimeSpan.FromSeconds(1));
            resident.Tend("meal");
            Require(resident.State.Satiety==35 && resident.State.Minor==0,"reopen eligibility");
        }
        Console.WriteLine("SQLite close/reopen: 119:59 blocked → 120:00 allowed; no wallet mutation");
        CheckHidden();
    }
}
