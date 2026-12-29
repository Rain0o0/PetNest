using System.IO;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void SunEvents()
    {
        Go(0);
        var care = Enabled with {AutoWork=false,AutoStudy=false};
        Day(care);
        Require(panel.NextDayCheck == pet.Now.AddMinutes(5),"ordinary timetable");
        pet.Care(20);
        Require(pet.State.Satiety==35 && panel.NextDayCheck == pet.Now.AddMinutes(5),"exactly 35");
        pet.Care(1);
        Require(pet.State.Satiety==33 && panel.NextDayCheck == pet.Now.AddSeconds(5),"automatic threshold transition");
        prefs.Initiative = new InitiativeOptions {Enabled=true, Quiet=false};
        Require(Sunrise.Topic("锁屏",false,panel,pet)=="锁屏" && Sunrise.Topic(null,true,panel,pet)==null,"simulation guard");
        pet.StartFocus();
        var notices = new List<string>();
        string? Inspect() => Sunrise.CheckMeal(panel,pet,Clear,notices.Add);
        Require(Inspect()?.Contains("专注")==true && notices.Count==0 && pet.State.Satiety==33,"focus protection");
        pet.StopFocus();
        var course = pet.Book.Courses["garden.1"];
        pet.Start(course);
        pet.Enqueue(pet.Book.Jobs["nursery"]);
        Require(Inspect()?.Contains("活动")==true && notices.Count==0,"active protection");
        pet.Pause();
        pet.Stop(pet.Current!.Key);
        Require(Inspect()?.Contains("队列")==true && pet.State.Satiety==33 && pet.State.Minor==0,"queue / interrupted lesson charged");
        pet.BeginQueued();
        Finish();
        Require(pet.State.Satiety==32 && pet.State.Minor==800,"queued settlement");
        pet.Changed += msg=> {if(!string.IsNullOrEmpty(msg)) notices.Add(msg);};
        var result = Inspect();
        Require(pet.State.Satiety==35 && notices.Count>=2 && notices[^2].Contains("家常饭") && notices[^1].Contains("没吃的") &&
            notices[^1].Contains("苹果"),"native speech masked reminder: "+string.Join("/",notices)+" "+result);
        pet.Care(1);
        int count=notices.Count;
        Require(Inspect()?.Contains("可再吃")==true && notices.Count==count,"repeat reminder");
        pet.Pay(pet.Basket("fruit",1));
        Require(panel.NextDayCheck <= pet.Now.AddSeconds(5),"stock change detection");
        Require(Inspect()?.Contains("苹果")==true && pet.Free("fruit")==0 && pet.State.Minor==300 && pet.State.Satiety==45,"restock in cooldown");
        Console.WriteLine("35→33 rescheduled; focus, lesson and queue defer; interrupted course free; native meal notice precedes single local warning; restocked apple used during cooldown");

        using var choice = new Screen(Path.Combine(folder,"choice"));
        choice.Go(0);
        choice.Salary();
        foreach(string id in new[]{"fruit","riceball","bento"}) choice.pet.Pay(choice.pet.Basket(id,1));
        choice.Day(care);
        choice.pet.Care(22);
        var snack = choice.pet.CareItem("satiety");
        Require(snack?.Id=="fruit","smallest sufficient: "+snack?.Id);
        Sunrise.Tick(choice.panel,choice.pet,Clear);
        Require(choice.pet.State.Satiety==43 && choice.pet.Free("bento")==1 && choice.pet.Free("riceball")==1,"saved packed food");
        choice.pet.Care(21);
        var emergency=choice.pet.CareItem("satiety");
        Require(emergency?.Id=="bento","largest portion: "+emergency?.Id);
        Sunrise.Tick(choice.panel,choice.pet,Clear);
        Require(choice.pet.Free("bento")==0 && choice.pet.Free("riceball")==1,"large food consumed once");
        Console.WriteLine($"three portions, satiety 31: {snack?.Name} → 43; satiety 1: {emergency?.Name} → {choice.pet.State.Satiety}");
        using var safe = new Screen(Path.Combine(folder,"flags"));
        safe.Go(0);
        safe.Day(care);
        safe.pet.Care(21);
        safe.prefs.Initiative = new InitiativeOptions {Enabled=true, Quiet=true, QuietStart=12, QuietEnd=17};
        var quiet = new List<string>();
        Sunrise.CheckMeal(safe.panel,safe.pet,Clear,quiet.Add);
        Require(quiet.Count==0,"quiet feedback");
        safe.pet.Care(1);
        safe.prefs.Initiative = new InitiativeOptions {Enabled=true, Quiet=false};
        Sunrise.CheckMeal(safe.panel,safe.pet,Clear,quiet.Add);
        Require(quiet.Count==1 && quiet[0].Contains("要等到"),"empty cooldown signal");
        safe.pet.ChangeModules(new PlayOptions { Life=false });
        Require(Sunrise.Tick(safe.panel,safe.pet,Clear)==null && !Sunrise.Hungry(safe.pet) && safe.pet.State.Satiety==33,"life disabled");
        Console.WriteLine("initiative off/quiet/simulated/privacy/ignored guards; cooldown notice has time; pure companion does not feed");
        CheckHidden();
    }
}
