using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Act
{
    // 两手轮换时先抬腕再换键。键程和指尖由同一条按压曲线驱动。
    void Type()
    {
        bool code=Clip.Prop=="screen";
        double setup=Gate(.012,.17,.856,.996);
        double engage=Gate(.104,.229,.788,.928);
        double hesitate=code?Gate(.368,.447,.568,.63):Pulse(.571,.057);
        double resolve=Gate(.765,.834,.902,.976);
        double phase=Clamp01((U-.17)/.636);
        double tempo=phase*5+.096*Sin(phase*Tau*2)-.03*Sin(phase*Tau*3);
        double pressure(double q)
        {
            double m=PhaseOf(q);
            return Ease(.075,.30,m)*(1-Ease(.37,.59,m));
        }
        double go=engage*(1-hesitate);
        SideA=go*pressure(tempo);
        SideB=go*pressure(tempo+.5);
        double hit=Max(SideA,SideB);
        double sway=Sin(phase*Tau*1.6-.23);
        Size=setup;
        Sit(6*engage-2*resolve);
        Bend((-6+5*sway)*engage+8*hesitate,4*engage+3*hit-7*hesitate-5*resolve,
            -3.2*engage+1.9*sway*engage+6*hesitate-3*resolve);
        Look=new V(.74*sway*engage,.94*engage-1.82*hesitate-.38*resolve);
        double top=50-Dip;
        Item=new V(-4,top);Turn=-3;
        V TypeAt(int sign,double press,double beat)
        {
            double z=Cos(beat*Tau);
            double dx=9*Sin(Tau*.5*beat+1.08)+4*sway;
            return Item+new V(sign*22+dx,-16-(1-press)*(6+4*z)*Power+9*press).Spin(Turn*PI/180);
        }
        double startL=Gate(.055,.196,.833,.958),startR=Gate(.097,.22,.812,.954);
        L=L.To(TypeAt(-1,SideA,tempo)+new V(0,-8*Spring),startL);
        R=R.To(TypeAt(1,SideB,tempo+.5)+new V(0,-8*Spring),startR);
        if(code)
        {
            R=R.To(Mouth+new V(10,14),hesitate);
            Turn=-2;Part=hesitate;
        }
        HandL=startL>.32?Palm.Press:Palm.Rest;
        HandR=hesitate>.53 && code?Palm.Point:startR>.32?Palm.Press:Palm.Rest;
        WristL=9*SideA;WristR=-9*SideB;
        Mood(.7*resolve-.14*engage,.24*hesitate,.28*resolve);
        Close=engage*.136;
        Blink(.875,.039);Close=Max(Close,.61*Pulse(.148,.027));
    }

    internal static readonly V[][] SpringInk=[
        [new(-10,-13),new(10,-13)],[new(-8,-9),new(8,-9)],[new(-13,-5),new(13,-5)],
        [new(1,-17),new(-1,-7),new(-6,0),new(-15,6)],[new(3,-5),new(8,1),new(15,5)],
        [new(-6,2),new(-6,14)],[new(-6,2),new(6,2),new(6,14)],[new(-6,7),new(6,7)],[new(-6,13),new(6,13)]
    ];
    internal static V[] TickMark(int row)=>[new(1,9*row-9),new(5,9*row-6),new(15,9*row-13)];

    // 墨迹和笔尖共用笔画路径；换笔时先将笔锋抬离纸面。
    void Brush(bool scroll)
    {
        int count=scroll?SpringInk.Length:3;
        V[] Stroke(int index)=>scroll?SpringInk[index]:TickMark(index);
        var phase=Clamp01((U-.176)/.612)*(count-.0001);
        var index=(int)phase;
        double h=PhaseOf(phase);
        double show=Gate(.011,.119,.86,.98);
        double take=Gate(.036,.166,.796,.945);
        Size=show;Step=index;
        V[] line=Stroke(index);
        Part=Ease(0,scroll?.73:.56,h)*(line.Length-1);
        int k=Min(line.Length-2,(int)Part);
        double lift=Ease(scroll?.73:.56,.997,h);
        var pos=line[k].To(line[k+1],Part-k);
        V next=index<count-1?Stroke(index+1)[0]:line[^1]+new V(8,-5);
        pos=pos.To(next,lift)+new V(0,-6*Bump(lift));
        var tap=scroll?0:Pulse(.25,.056)+Pulse(.458,.056)+Pulse(.666,.056);
        Sit(4*take+1.9*tap);
        Bend((pos.X*.38-(scroll?4:7))*take,6*take+3*tap,(-5+pos.Y*.4)*take);
        Look=new V((pos.X/16-.16)*take,.89*take);
        Item=new V(0,48-Dip);
        var tip=Item+pos;
        var cap=tip+(scroll?new V(12+4*Beat,-38):new V(24,-28));
        var grip=tip.To(cap,.49);
        V support=scroll?new(-33,26-7*Side):new(-22+4*Beat,27+9*index+7*tap);
        Pair(support,grip,scroll?Palm.Cup:Palm.Press,Palm.Hold,take);
        Tool=R+(cap-grip);Tip=R+(tip-grip);
        WristR=scroll?-23+9*Beat:-5;WristL=-14*Side*take;
        Mood(.6*Pulse(.826,.106));Close=.16*take;Blink(.833);
    }

    void Write()
    {
        if(Clip.Prop!="memo"){Brush(Clip.Prop=="scroll");return;}
        double phase=Span*2.999,line=Floor(phase),h=PhaseOf(phase),stroke=Sin(Phase*12);
        double back=line<2?Ease(.694,1,h):0;
        double ink=Ease(0,.682,h),x=ink*(1-back);
        double lift=1-Ease(0,.1,h)+Ease(.64,.79,h)*(1-Ease(.92,1,h));
        double reach=Gate(.093,.19,.815,.937);
        Size=Gate(.025,.174,.859,.98);
        Sit(4*reach);
        Bend(7*(x-.58)*reach,5*reach+1.4*Beat,(-7+2*Side)*reach);
        Look=new V((2*x-1)*reach,.81*reach);
        Item=new V(0,52-Dip);
        Tip=Item+new V(-17+35*x,-6+5*(line+back)+stroke*2-lift*9);
        V cap=Tip+new V(23+4*Beat,-28);
        var grip=Tip.To(cap,.43);
        Pair(Item+new V(-36,-7+3*line),grip,Palm.Press,Palm.Hold,reach);
        Tool=R+(cap-grip);Tip=R+(Tip-grip);
        Part=ink;Step=line;
        Close=.18*reach;Blink(.829);
    }

    void Read()
    {
        double turn=Range(.39,.672);
        double page=Gate(.27,.407,.66,.77);
        double x=Range(.16,.39)-Range(.436,.568)+Range(.595,.822);
        double read=Gate(.04,.22,.82,.98);
        Size=Gate(.02,.198,.858,.99);
        Turn=3.3*Side;
        Sit(5*read);
        Bend(6*(x-.55)*read-8*page,7*read-5*page,(5*Side-4)*read);
        Look=new V((1.7*x-.86)*read-.29*page,.86*read);
        Item=new V(-1+3*Side,34+6*(1-read)+2*Beat);
        V corner=Item+new V(40-80*turn,-10-14*Bump(turn));
        Pair(Item+new V(-42,-2), (Item+new V(43,1)).To(corner,page),Palm.Hold,Palm.Press,read);
        Part=turn;
        Mood(.44*Pulse(.77,.09));Blink(.51,.041);Close=Max(.17*read,Close);
    }

    void Play()
    {
        double show=Gate(.02,.193,.841,.984);
        double play=Gate(.09,.247,.78,.943);
        double arc=Sin(Phase*3.8-.6+.63*Side);
        double vibrato=Sin(11*Phase);
        Size=show;
        Bend(7*play,4*play+2*arc*play,(7+3*arc)*play);
        double degrees=(12-7*Side-3*arc)*play;
        Turn=degrees;double a=degrees*PI/180;
        Item=new V(14,10+28*(1-play)+arc*2);
        var wood=Item+new V(50,3+1.2*vibrato).Spin(a);
        var bridge=Item+new V(2,0).Spin(a);
        var bow=new V(-.72+.14*arc,.81).Spin(a).Normal;
        V grip=bridge+bow*(40+18*arc)+new V(-5,-4);
        V guide=(bridge-grip).Normal;
        Pair(grip,wood,Palm.Hold,Palm.Cup,play);
        Tip=L+guide*81;Tool=L-guide*9;
        Close=Gate(.16,.28,.676,.825);
        Look=new V(play*.8,.63*play);
        Mood(.64*play,.14*Pulse(.78,.1),play*.44);Step=vibrato;
    }

    void Sort()
    {
        double transfer=Range(.21,.62);
        var reach=Gate(.054,.193,.677,.899);
        var verify=Gate(.305,.393,.44,.519);
        double lift=Bump(transfer);
        var scan=Gate(.235,.325,.46,.59);
        Item=new V(-34+69*transfer,53-32*lift-7*verify);
        Part=Gate(.128,.202,.62,.693);
        Step=Range(.573,.662);
        Turn=8*Sin(Tau*transfer)-9*verify;
        Size=Gate(.014,.121,.851,.986);
        double facing=Gate(.14,.245,.262,.372)*-1+Gate(.47,.618,.691,.899);
        Bend(10*facing,6*reach-7*scan,7*facing-5*verify);
        Look=new V(facing,.84*reach);
        var left=Item+new V(-23,3).Spin(Turn*PI/180);
        var right=Item+new V(23,2).Spin(Turn*PI/180);
        var tap=Pulse(.709,.047)+.8*Pulse(.795,.046);
        Pair(left.To(new(-15,6),verify),right,Palm.Hold,Palm.Hold,reach);
        if(verify>.48)HandL=Palm.Point;
        R=R.To(new V(43,24+12*tap),Gate(.639,.718,.808,.929));
        if(U>.685 && U<.887)HandR=Palm.Press;
        WristL=-22*verify;Blink(.531);Smile=.56*Pulse(.835,.12);
    }

    void Cube()
    {
        double q=3*Span;
        double x=PhaseOf(q),pivot=Ease(.19,.79,x);
        Size=Gate(.03,.2,.824,.985);
        Item=new V(-2+4*Side,21-4*Bump(pivot));
        Step=Floor(q);Part=pivot;Turn=9*Side;
        Pair(Item+new V(-22,6-3*Beat),Item+new V(22-18*pivot,6-29*Bump(pivot)-5*pivot),Palm.Hold,Palm.Press);
        Bend(4*Beat*In,5*In,(7*Side-2)*In);Look=new V(.61*Beat*In,.88*In);
        Blink(.766);Smile=.5*Pulse(.77,.135);
    }
}
