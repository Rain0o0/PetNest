using System.Data.Common;
using System.Windows;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Tides;

namespace PetNest.Harbor;

internal sealed record DayPay(int Day,long Base,long Premium,int Minutes,int Jobs,int Bought,long Start,long TodayFish,int Goal,long Available,long Deposit)
{
    public long TakeHome => Math.Max(0,Base-Deposit);
    public long Left => Math.Max(0,100L*Goal-TakeHome);
}

internal static class Rations
{
    public const int MealCap=11;
    const string Parcel="riceball";
    internal static int Price(Companion pet)=>(int)pet.Book.Stock[Parcel].Price;
    public static DayPay Pay(Companion pet,DailyOptions? o=null,int? completedDay=null)
    {
        var now=pet.Now;
        var town=pet.Town;
        int day=completedDay??Exchange.Day(now,town.Offset);
        long start=Exchange.At(day,0,town.Offset).ToUnixTimeMilliseconds();
        long end=Exchange.At(day+1,0,town.Offset).ToUnixTimeMilliseconds();
        DbCommand Query(string sql)
        {
            var c=HarborPanel.LifeDb(pet).CreateCommand();
            c.CommandText=sql;
            HarborPanel.Value(c,"$a",start); HarborPanel.Value(c,"$b",end);
            return c;
        }
        int jobs=0,minutes=0,bought=0;
        long premium=0,wages=0,fish=0,net=0,deposit=0;
        using(var c=Query("SELECT j.subject,a.active_s,j.delta,SUM(CASE WHEN f.src='wallet' AND f.dst='bank' THEN f.amount ELSE 0 END) "+
            "FROM journal j JOIN activities a ON a.id=j.id LEFT JOIN transfers f ON f.event_id=j.id "+
            "WHERE j.time>=$a AND j.time<$b AND j.category='job' GROUP BY j.time,a.rowid ORDER BY j.time,a.rowid"))
        using(var r=c.ExecuteReader())
            while(r.Read())
            {
                if(!pet.Book.Jobs.TryGetValue(r.GetString(0),out var p)) continue;
                int active=Math.Clamp(r.GetInt32(1)/60,0,p.Minutes);
                int paid=active+Math.Clamp(180-minutes,0,active);
                long income=Math.Min(r.GetInt64(2),100L*p.Pay*paid/(2*p.Minutes));
                wages+=income; premium+=r.GetInt64(2)-income; minutes+=active;
                deposit+=r.GetInt64(3);
                if(active==p.Minutes) jobs++;
            }
        using(var c=Query("SELECT COALESCE(sum(CASE WHEN category='buy' AND id LIKE 'canteen.%' THEN 1 ELSE 0 END),0),"+
            "COALESCE(sum(CASE WHEN category='catch' THEN delta ELSE 0 END),0) FROM journal WHERE time>=$a AND time<$b"))
        using(var r=c.ExecuteReader()) if(r.Read()) { bought=r.GetInt32(0);fish=r.GetInt64(1); }
        using(var c=Query("SELECT COALESCE(sum(CASE WHEN t.dst='wallet' THEN t.amount WHEN t.src='wallet' THEN -t.amount ELSE 0 END),0) "+
            "FROM journal j JOIN transfers t ON t.event_id=j.id WHERE j.time>=$a AND j.time<$b")) net=Convert.ToInt64(c.ExecuteScalar());
        using var prior=Query("SELECT COALESCE(sum(delta),0) FROM journal WHERE category='catch' AND time<$a AND time<$b");
        long opening=pet.State.Minor-net-Convert.ToInt64(prior.ExecuteScalar());
        bool overnight=o!=null && o.StopHour is >=20 and <=23 && o.StartHour is >=6 and <=10;
        int usual=overnight?72:80;
        int allowance=opening switch { >=40000=>36, >=24000=>60, >=16000=>usual-8, _=>usual };
        int reserve=bought;
        if(o!=null && o.AutoCare && bought>0 && pet.CareItem("satiety")==null)
        {
            int until=Math.Min(Closing(o,now),(int)((end-now.ToUnixTimeMilliseconds())/60000));
            if(until is >0 and <=140 && Closing(o,now)<=(o.StopHour-o.StartHour+24)%24*60)
            {
                int need=MealLevel(o)-pet.State.Satiety+(until+6)/7+3;
                reserve+=Math.Max(0,(need+21)/22);
            }
        }
        int goal=Math.Max(Math.Min(104,reserve*Price(pet)+4),allowance);
        return new DayPay(day,wages,premium,minutes,jobs,bought,opening,fish,goal,opening+net-fish,deposit);
    }

    public static bool WillBuy(Window host,Companion pet)
    {
        if(!Sunrise.Ready(Sunrise.Daily(host)) || !HarborPanel.Ledger(host).Tides.Provision ||
            pet.CareItem("satiety")!=null || pet.Town.Backlog!=0 || Exchange.Day(pet.Now,pet.Town.Offset)!=pet.Town.Day) return false;
        return Refill(pet,Pay(pet));
    }

    public static bool Refill(Companion pet,DayPay pay) =>
        pay.Bought<MealCap && pet.State.Minor>=pet.Book.Stock[Parcel].Price*100L && pet.CareItem("satiety")==null;

    static int Closing(DailyOptions o,DateTimeOffset now) => (o.StopHour*60-(now.Hour*60+now.Minute)+1440)%1440;
    static int MealLevel(DailyOptions o)
    {
        int gap=(o.StartHour-o.StopHour+24)%24;
        return gap>=6?Math.Clamp(46+3*gap,58,78):45;
    }

    static string? Feed(Companion pet,DayPay pay)
    {
        var food=pet.CareItem("satiety");
        if(food==null && !Refill(pet,pay)) return null;
        int before=pet.State.Satiety;
        string message;
        if(food==null)
        {
            food=pet.Book.Stock[Parcel];
            pet.Buy(food.Id,FormattableString.Invariant($"canteen.{pay.Day}.{pay.Bought+1}"));
            message=$"补了一份{food.Name}，花了 {food.Price} 贝壳";
        }
        else message="吃了背包里的"+food.Name;
        pet.Use(food.Id);
        return $"{message} · 饱腹 {before} → {pet.State.Satiety}";
    }

    static Plan Shift(Companion pet,DayPay pay,DailyOptions daily)
    {
        string prior=pet.Last("job")?.Subject??"";
        bool night=pet.Now.Hour is <6 or >=19;
        var state=pet.State;
        int remain=Closing(daily,pet.Now);
        int room=(int)Math.Min(60,Math.Max(15,state.Satiety-Living.Dinner)*3);
        var pool=pet.Book.Jobs.Values.Where(j=>(!night || PierWork.Late(j.Id)) &&
            state.Skills.GetValueOrDefault(j.Skill)>=j.Level && daily.Floor+j.Energy<=100 &&
            j.Minutes<=room && (remain<=15 || remain>=j.Minutes)).ToArray();
        if(pool.Length==0) return pet.Book.Jobs[night?"dataprep":"swatch"];
        long missing=100L*pet.Book.Stock[Parcel].Price-pet.State.Minor;
        if(missing>0 && pet.State.Satiety<45 && pet.CareItem("satiety")==null)
        {
            var quick=pool.Where(p=>p.Pay*100L>=missing).ToArray();
            if(quick.Length>0) pool=quick;
        }
        int offset=(int)((pay.Day*13L+pay.Jobs*7L)%pool.Length);
        return pool.Select((job,i)=>(job,i)).OrderBy(t=>t.job.Pay*100L>pay.Left)
            .ThenBy(t=>t.job.Pay*100L>pay.Left?t.job.Pay:0)
            .ThenBy(t=>t.job.Id==prior).ThenBy(t=>t.job.Energy+daily.Floor>state.Energy)
            .ThenBy(t=>pay.Minutes>=100 && t.job.Minutes*4>t.job.Pay*5)
            .ThenBy(t=>(t.i+offset)%pool.Length).First().job;
    }

    public static string? Act(Companion pet,DailyOptions settings,DayGuard guard,TidePages pages,
        bool directed=false)
    {
        var o=settings.Normalize();
        if(!o.Enabled || !pet.Modules.Life || pet.Current!=null || pet.Trip!=null || pet.FocusTimer!=null || pet.Queue.Count>0) return null;
        bool pantry=pages.Provision && o.AutoCare;
        bool survey=pages.Circuit && o.AutoStudy && pet.Modules.TripsEnabled && TrekLog.Read(pet).Finished.Count<Trek.Total;
        if(!pantry && !survey && !o.AutoWork) return null;
        if(Companion.Limits(Sunrise.ForMeal(pet,o),guard,pet.Now)!=null) return null;
        var town=pet.Town;
        if(town.Backlog!=0 || Exchange.Day(pet.Now,town.Offset)!=town.Day) return null;
        var w=pet.State;
        DayPay pay=Pay(pet,o);
        int closing=Closing(o,pet.Now);
        int supper=closing<=85 ? MealLevel(o) : 45;
        if(pantry && w.Satiety<supper && Feed(pet,pay) is { } eat) return eat;
        if(w.Satiety<Living.Hungry || directed || Companion.Limits(o,guard,pet.Now)!=null) return null;
        if(o.AutoCare && w.Mood<50 && pet.CareItem("mood") is { } toy)
        {
            pet.Use(toy.Id);
            return $"{PierMarket.Verb(toy)}{toy.Name} · 心情 {w.Mood} → {pet.State.Mood}";
        }

        Plan? plan=null;
        OpenBook? trip=null;
        if(o.AutoWork && pay.Left>0)
        {
            bool due=pay.TakeHome<2400 || pay.Available<2700 || !survey || TrekLog.Read(pet).Active?.Part is 1 or 3;
            if(due || closing<=120) plan=Shift(pet,pay,o);
        }
        if(plan==null && survey)
        {
            var log=TrekLog.Read(pet);
            trip=log.Next();
            if(trip!=null) plan=trip.Next;
        }
        if(plan==null && o.AutoWork && pay.Left>0) plan=Shift(pet,pay,o);
        if(plan==null && !o.AutoWork) return null;
        if(plan==null && o.AutoStudy)
        {
            var suggestions=pet.OptionsForDay(o,guard);
            plan=suggestions.Choices.FirstOrDefault(c=>c.Plan?.Kind=="lesson")?.Plan;
        }
        if(plan==null)
        {
            if(w.Energy<60 && o.AutoCare) plan=pet.Book.Rest;
            else return "今天的日用钱已备好，暂不开新班";
        }
        if(plan.Kind!="rest" && w.Energy<o.Floor+plan.Energy)
        {
            if(!o.AutoCare || w.Energy==100 || o.Floor+plan.Energy>100) return $"保留 {o.Floor} 点精力，暂不开始{plan.Label}";
            trip=null;
            plan=pet.Book.Rest;
        }
        if(trip!=null) TrekLog.Start(pet,trip);
        else pet.Start(plan);
        return plan.Kind=="job" ? $"{plan.Label} · {plan.Minutes} 分钟，底薪 {plan.Pay} 贝壳" :
            trip!=null ? $"{trip.Sheet.Owner.Name}的巡访 · 第 {trip.Part+1}/5 站 · {plan.Label}" : plan.Label;
    }

    internal static string? Tick(Window host,Companion pet,DayGuard guard)
    {
        var daily=Sunrise.Daily(host);
        if(!daily.Enabled || !pet.Modules.Life || pet.Current!=null || pet.Trip!=null) return null;
        var pages=HarborPanel.Ledger(host).Tides;
        bool directed=pages.Circuit && daily.AutoStudy && pet.Modules.TripsEnabled && TrekLog.Read(pet).Finished.Count<Trek.Total || pages.Provision && daily.AutoCare;
        bool reserved=Sunrise.Read<Plan?>(host,"once")!=null || !directed && Sunrise.Read<bool>(host,"askLocal");
        return Act(pet,daily,guard,pages,reserved);
    }
}
