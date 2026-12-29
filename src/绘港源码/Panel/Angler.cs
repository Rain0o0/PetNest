using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

internal enum ReelPhase { Ready, Playing, Paused, Slipped, Snapped, Caught }

internal sealed record Shoal(string Habit,double Rate,double Wave,double Dart,double Band,int Limit);

internal sealed class Angler
{
    internal static readonly Shoal[] Fishes=
    [
        new("贴近水面，转身很慢。",1.05,0.20,0.025,0.181,28),
        new("游得不快，偶尔往下探。",1.25,0.24,0.055,0.165,28),
        new("喜欢突然回头，轻点几次追它。",1.46,0.23,0.080,0.160,27),
        new("沿着海草一上一下，别跟得太紧。",1.15,0.30,0.062,0.148,29),
        new("走一个大弯，再走两个小弯。",1.58,0.24,0.105,0.143,28),
        new("下潜慢，回到水面很快。",1.69,0.28,0.080,0.141,26),
        new("先冲刺再滑行，提前松手。",1.83,0.30,0.085,0.136,30),
        new("总在深水打转，偶尔猛地上浮。",1.87,0.23,0.115,0.130,30),
        new("每过几秒会换一次节奏。",2.09,0.27,0.115,0.124,30)
    ];
    public int Id {get;}
    public Shoal Habit=>Fishes[Id];
    public Catch Species=>PierRod.Species[Id];
    public ReelPhase Phase {get;private set;}
    public bool Down {get;private set;}
    public double Net {get;private set;}=0.5;
    public double Fish {get;private set;}=0.5;
    public double Time {get;private set;}
    public double Wear {get;private set;}
    public double Progress {get;private set;}
    internal const double Strain=0.72;
    internal bool Taut=>Wear>=Strain;
    public double Tracked {get;private set;}
    public double Centering {get;private set;}
    public int Poise {get;private set;}
    public bool Steady=>Math.Abs(Net-Fish)<Habit.Band*.62 && !Taut;
    public bool Glow=>Time<flash;
    double flash;
    readonly double sweep;
    readonly double flow;
    public bool InZone=>Math.Abs(Net-Fish)<=Habit.Band;
    public bool Finished=>Phase is ReelPhase.Caught or ReelPhase.Snapped or ReelPhase.Slipped;
    public int ScoreMs=>Math.Max(1,(int)Math.Round(1000*Time));
    public double Speed {get;private set;}
    readonly double pattern;
    readonly double direction;
    double left;

    public Angler(int id, int seed)
    {
        if((uint)id>=Fishes.Length) throw new ArgumentOutOfRangeException(nameof(id));
        Id=id;
        var random=new Random(seed);
        pattern=0.94+random.NextDouble()*0.12;
        direction=random.Next(2)==1?1:-1;
        sweep=random.NextDouble()*Math.PI*2;
        flow=(.024+.004*id)*(.5+random.NextDouble()*.5);
    }

    public void Hold(bool pressed)
    {
        if(Finished) return;
        if(pressed && Phase is ReelPhase.Ready or ReelPhase.Paused) Phase=ReelPhase.Playing;
        Down=pressed;
    }
    public void Cast()
    {
        if(Phase is not (ReelPhase.Ready or ReelPhase.Paused)) return;
        Phase=ReelPhase.Playing;
        Down=false;
    }
    public void Pause()
    {
        if(Phase==ReelPhase.Playing) Phase=ReelPhase.Paused;
        Down=false;
    }
    double Swim(double time)
    {
        var h=Habit;
        double rise=Math.Min(1,time/2);
        double t=time*h.Rate*pattern+rise*.17*Math.Sin(time*1.1+sweep);
        double drift=flow*rise*Math.Sin(time*.84+sweep*2);
        double lunge=Id switch
        {
            1=>Math.Pow(Math.Sin(t),6),
            2=>Math.Sin(3.4*t),3=>Math.Sin(2*t),
            5=>-Math.Sin(2*t),
            6=>Math.Sin(3*t+0.3*Math.Sin(t*4)),
            7=>-Math.Pow(Math.Sin(1.33*t),6),
            8=>Math.Sin(2*t-1.75*Math.Sin(t*0.7)),
            _=>Math.Sin(2.5*t)
        };
        double bias=Id switch {0=>-0.095,7=>0.06,_=>0};
        return Math.Clamp(0.5+drift+bias*Math.Min(time,1)+direction*h.Wave*Math.Sin(t)+h.Dart*lunge,0.055,0.945);
    }

    // 固定步进避免不同刷新率改变判定。系统卡顿、最小化或切页不应替玩家输掉一局。
    public void Tick(double seconds)
    {
        if(Phase!=ReelPhase.Playing || seconds<=0 || !double.IsFinite(seconds)) return;
        if(seconds>0.35) {Pause();return;}
        const double step=1.0/120;
        left+=seconds;
        while(left+1e-10>=step && Phase==ReelPhase.Playing)
        {
            left-=step;Time+=step;
            Fish=Swim(Time);
            Speed=Math.Clamp(Speed+((Down?-3.8:3.25)-Speed*2.7)*step,-0.94,0.86);
            Net+=step*Speed;
            double limit=Habit.Band*0.65;
            if(Net<limit || Net>1-limit)
            {
                Net=Math.Clamp(Net,limit,1-limit);
                Speed*=-0.18;
            }
            Wear=Math.Max(0,Wear+(Down?0.41:-0.83)*step);
            if(InZone) Tracked+=step;
            if(Poise<3)
            {
                Centering=Steady?Centering+step:Math.Max(0,Centering-2.4*step);
                if(Centering>=1)
                {
                    Centering=0;
                    Poise++;
                    Progress+=.04;
                    flash=Time+.64;
                }
            }
            double offset = Math.Abs(Net - Fish) / Habit.Band;
            double rate = InZone ? (.157 - .007 * Id) * (1 - .6 * offset * offset)
                : -(.19 - .018 * Id) * Math.Min(1, offset - .4);
            Progress = Math.Clamp(Progress + rate * step, 0, 1);
            Phase=Wear>=1 ? ReelPhase.Snapped : Progress>=1 ? ReelPhase.Caught :
                Time>=Habit.Limit ? ReelPhase.Slipped : ReelPhase.Playing;
            if(Finished) Down=false;
        }
    }
    public string Direction=>Phase switch
    {
        ReelPhase.Ready=>"按住水面或空格下竿",
        ReelPhase.Paused=>"已暂停 · 按住继续",
        ReelPhase.Snapped=>"线断了",
        ReelPhase.Caught=>"鱼已入网",
        ReelPhase.Slipped=>"鱼游远了",
        _ when Taut=>Down?"线太紧，快松手":"正在卸力",
        _ when Glow=>"稳网 +4%",
        _ when InZone=>"鱼在网内",
        _ when Fish<Net=>"按住上提",
        _=>"松手下沉"
    };
}

internal sealed class CatchSlip
{
    public int Fish {get;}
    public string Key {get;}="catch."+Guid.NewGuid().ToString("N");
    public bool Done {get;private set;}
    public long Paid {get;private set;}
    public const int Daily=300;
    public int Rate=>100+Fish/3*50;
    public string Name=>PierRod.Species[Fish].Name;
    CatchSlip(int id)=>Fish=id;
    public static CatchSlip Landed(PierRod rod)=>rod.Line.Status==LineState.Landed
        ? new(rod.Index) : throw new InvalidOperationException("还没钓到鱼。");
    public static CatchSlip Landed(Angler game)=>game.Phase==ReelPhase.Caught
        ? new(game.Id) : throw new InvalidOperationException("还没钓到鱼。");
    public void Release()=>Done=true;
    public long Offer(Companion pet)=>Done ? 0 : Math.Clamp(Daily-Rations.Pay(pet).TodayFish,0,Rate);

    // 与生活收支共用一笔结算。交易中复查当天余额和钓获编号，换页、重绘和连点都不能重复出售。
    public long Sell(Companion pet)
    {
        if(!pet.Modules.Life || Done) return 0;
        var now=pet.Now;
        var town=pet.Town;
        int day=Exchange.Day(now,town.Offset);
        if(town.Backlog!=0 || town.Day!=day) throw new InvalidOperationException("小镇还在结算，请稍后再试。");
        long from=Exchange.At(day,0,town.Offset).ToUnixTimeMilliseconds();
        long to=Exchange.At(day+1,0,town.Offset).ToUnixTimeMilliseconds();
        var store=pet.Dialog;
        const System.Reflection.BindingFlags binding=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var type=store.GetType();
        var query=type.GetMethod("Number",binding)!.CreateDelegate<Func<string,object?[],long>>(store);
        var post=type.GetMethod("Post",binding)!.CreateDelegate<Func<Receipt,string,string?,bool,Receipt>>(store);
        var atomic=type.GetMethod("Atomic",binding)!.MakeGenericMethod(typeof(long)).CreateDelegate<Func<Func<long>,long>>(store);
        long amount=atomic(()=>
        {
            if(query("SELECT COUNT(*) FROM journal WHERE id=$0",[Key])!=0) return 0;
            long earned=query("SELECT COALESCE(sum(delta),0) FROM journal WHERE category='catch' AND time>=$0 AND time<$1",[from,to]);
            long price=Math.Clamp(Daily-earned,0,Rate);
            if(price==0) return 0;
            var receipt=new Receipt(Key,"catch",PierRod.Key(Fish),"鱼市 · "+Name,
                $"送去一尾{Name}，收了 {Rules.Money(price)} 贝壳。",price,now.ToUnixTimeMilliseconds());
            return post(receipt,"catch.sold",null,true).Delta;
        });
        if(amount<=0) return 0;
        Paid=amount;Done=true;
        typeof(Companion).GetMethod("Refresh",binding)!.CreateDelegate<Action<string,bool>>(pet)("",false);
        return amount;
    }
}
