using PetNest.Harbor;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Infrastructure;
using PetNest.Domain;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void WholeSeason()
    {
        var watch=new Clock();
        watch.Skip(TimeSpan.FromMinutes(748));
        int count=0;
        using var db=new Store(":memory:",()=>"season-"+ ++count);
        var p=new Companion(pet.Book,db,watch);
        var options=new DailyOptions{Enabled=true,AutoStudy=true,AutoCare=true,AutoWork=true};
        var pages=new TidePages{Provision=true,Circuit=true};
        long ordinary=0,meals=0,extra=0,active=0;
        int minSat=100,minMood=100,minEnergy=100,deficits=0,minWork=int.MaxValue,maxWork=0,days=0;
        var timer=Stopwatch.StartNew();
        var log=TrekLog.Read(p);
        var first=watch.Now;
        using var csv=new StreamWriter(Path.Combine(folder,"连续巡访.csv"),false,new UTF8Encoding(true));
        csv.WriteLine("运营日,底薪贝壳,加成贝壳,打工分钟,补餐份数,饭钱,底薪结余,钱包,归档册数,最低饱腹,最低精力,最低心情");
        p.Observe(true);
        while(log.Finished.Count<Trek.Total && days<2050)
        {
            var end=first.AddDays(days+1);
            int low=100,energy=100,mood=100;
            while(watch.Now<end)
            {
                var t=watch.Now;
                if(p.Current==null && t.Hour is >=8 and <22)
                {
                    p.AdvanceTown();
                    Rations.Act(p,options,Clear,pages);
                    p.Observe(true);
                }
                long seconds=(long)(end-watch.Now).TotalSeconds;
                var run=p.Current;
                if(run!=null) seconds=Math.Min(seconds,(run.Plan.Duration-run.Elapsed)/1000);
                else if(t.Hour is >=8 and <22) seconds=Math.Min(seconds,300);
                else if(t.Hour is >=4 and <8) seconds=Math.Min(seconds,(8-t.Hour)*3600-t.Minute*60-t.Second);
                if(seconds<=0) throw new InvalidOperationException("time did not advance "+t);
                if(p.Current?.Plan.Kind=="survey") active+=seconds;
                watch.Skip(TimeSpan.FromSeconds(seconds));
                p.Observe(true);
                p.Pulse();
                p.Observe(true);
                low=Math.Min(low,p.State.Satiety); energy=Math.Min(energy,p.State.Energy); mood=Math.Min(mood,p.State.Mood);
                if(run?.Plan.Kind=="survey" && p.Current==null)
                {
                    log=TrekLog.Read(p);
                    if(log.Finished.Count==Trek.Total) break;
                }
                if(watch.Now>=end.AddMinutes(-1)) break;
                if(p.Current==null && watch.Now.Hour is >=8 and <22) watch.Skip(TimeSpan.FromSeconds(5));
            }
            days++;
            var day=Exchange.Day(watch.Now.AddSeconds(-1),p.Town.Offset);
            var pay=Rations.Pay(p,options,day);
            ordinary+=pay.Base; extra+=pay.Premium; meals+=900L*pay.Bought;
            minSat=Math.Min(minSat,low); minMood=Math.Min(minMood,mood);minEnergy=Math.Min(minEnergy,energy);
            minWork=Math.Min(minWork,pay.Minutes);maxWork=Math.Max(maxWork,pay.Minutes);
            if(pay.Base<=900L*pay.Bought || pay.Minutes==0) deficits++;
            csv.WriteLine($"{days},{pay.Base/100m},{pay.Premium/100m},{pay.Minutes},{pay.Bought},{pay.Bought*9},{pay.Base/100m-pay.Bought*9},{p.State.Minor/100m},{log.Finished.Count},{low},{energy},{mood}");
            if(days==1 || days%40==0 || log.Finished.Count==Trek.Total)
            {
                csv.Flush();
                Console.WriteLine($"day={days} books={log.Finished.Count} activeHours={active/3600} cash={p.State.Minor/100m} deficitDays={deficits} min={minSat}/{minMood}/{minEnergy} t={timer.Elapsed.TotalSeconds:0.0}s");
            }
            if(watch.Now<end && log.Finished.Count<Trek.Total) watch.Skip(end-watch.Now);
            Require(p.Last("garden","meal")==null && p.State.Minor==ordinary+extra-meals, $"ledger day {days}: {pay}");
        }
        Require(active>=36000000 && log.Finished.Count==Trek.Total,"short");
        Console.WriteLine($"salary={ordinary/100m} bonus={extra/100m} food={meals/100m} active={active/60}min work={minWork}..{maxWork}min mealReserve={(ordinary-meals)/100m} fallback=0");
        foreach(var owner in Enumerable.Range(0,6))
        {
            var distinct=log.Finished.Where(x=>x.Index%6==owner && x.Sheet.Differs(Trek.Solve(x.Index,!x.Alt))).ToList();
            Require(distinct.Count>100 && !distinct.Zip(distinct.Skip(1)).Any(x=>x.First.Alt==x.Second.Alt),"stuck policy "+owner);
            Console.WriteLine($"{Trek.Desks[owner].Name} distinct results {distinct.Count}, A={distinct.Count(x=>!x.Alt)} B={distinct.Count(x=>x.Alt)}");
        }
        var archive=db.ExportLife(false);
        var output=Path.Combine(folder,"from-campaign.sqlite3");
        Store.ImportLife(archive,output,p.Book);
        using var read=new Store(output);
        var back=new Companion(p.Book,read,watch);
        Require(TrekLog.Read(back).Finished.SequenceEqual(log.Finished) && p.State.Minor==back.State.Minor,"transfer");
        Console.WriteLine($"archive={archive.Length} {read.CheckIntegrity()}, min={minSat}/{minMood}/{minEnergy}, deficitDays={deficits}");
        Require(minSat>=35 && minMood>=50 && minEnergy>=options.Floor && deficits==0,"failed regular week");
    }
}
