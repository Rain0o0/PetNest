using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal enum Palm { Rest, Press, Hold, Open, Point, Fist, Peace, Cup }

// 表演以衣领为原点。手和接触物共用同一个目标点，脸与肩各有独立轨道。
internal sealed partial class Act
{
    internal readonly Cast Doll;
    internal readonly Clip Clip;
    internal readonly double U,Phase,Beat,BeatX,In,Span,Spring,Side,Round,Power;
    internal V Root,Head,Look,L,R,Item,Tip,Tool,FootL,FootR;
    internal double Angle,Yaw,Dip,Curl,Air,Close,Smile,Speak,Blush,Squint;
    internal double WristL,WristR,Size,Turn,Step,Part,SideA,SideB;
    internal Palm HandL,HandR;

    internal V Mouth=>Face(Doll.Lips);
    internal V Shoulder(int d)
    {
        if(Doll.Arm(d) is not { } arm)
            return new V(d*Doll.Shoulder+Yaw*.36+Head.X*.31,Angle*d*.57+Curl*.12+Head.Y*.51-.5);
        var p=arm.Joint;
        double blend=1-Ease(-22,42,p.Y+.11*Abs(p.X));
        return (p+new V(Yaw*.80,Curl*.12)).To(Face(p),blend);
    }
    internal V Face(V v)=>Head+v.Spin(Angle*PI/180);
    internal V World(V v)=>Doll.At(Root+v);
    internal V LeftGrip=>L;
    internal V RightGrip=>R;
    internal static double Clamp01(double n)=>Clamp(n,0,1);
    internal static double PhaseOf(double n)=>n-Floor(n);
    internal double Range(double a,double b)=>Ease(a,b,U);
    internal double Gate(double a,double b,double c,double d)=>Range(a,b)*(1-Range(c,d));
    internal double Pulse(double at,double width)
    {
        double x=PhaseOf(U-at+.5)-.5;
        return Abs(x)>width?0:(1+Cos(PI*x/width))*.5;
    }
    internal static double Bump(double u)=>Sin(PI*Clamp01(u));
    internal void Blink(double at,double width=.042)=>Close=Max(Close,Pulse(at,width));
    internal void Pair(V left,V right,Palm first=Palm.Rest,Palm second=Palm.Rest,double? weight=null)
    {
        double w=weight??In;
        L=L.To(left,w);R=R.To(right,w);
        if(w>.18){HandL=first;HandR=second;}
    }
    internal void Bend(double x,double y,double angle)
    {
        Head+=new V(x,y);Angle+=angle;
    }
    internal void Mood(double grin,double voice=0,double cheeks=0)
    {
        Smile=grin;Speak=voice;Blush=cheeks;
    }
    internal void Sit(double n)
    {
        Dip+=n;Root+=new V(0,n);
    }
    internal void StepFeet(double kick,double lift)
    {
        FootL=new V(-kick,Min(0,-lift));
        FootR=new V(kick,Min(0,lift));
    }
    internal Act(Cast actor,Clip clip,Pose t)
    {
        Doll=actor;Clip=clip;U=t.U;Phase=Tau*U;Side=Sin(Phase);Round=.5-.5*Cos(Phase);
        Span=Clamp01((U-.18)/.63);
        In=Gate(.045,.205,.81,.968);
        Spring=Bump(Range(.02,.19))-Bump(Range(.8,.96));
        var m=actor.Bind.Plan.Tune(clip);
        Power=Clamp(.62+.38*m.Hands,.76,1.18);
        Beat=Sin(Phase*clip.Beats);BeatX=Cos(Phase*clip.Beats);
        double sway=Sin(Phase-.35);
        Root=new V(.12*t.X,.095*t.Y);
        Head=new V(.12*t.FaceX,.14*t.FaceY-1.9*Round);
        Angle=t.Tilt*12;
        Curl=1.7*sway;
        Air=t.Tail*.4+1.35*Cos(Phase+.42);
        L=actor.Left+new V(-1.4*Round,-1.3*Round);
        R=actor.Right+new V(1.3*Round,-1.4*Round);
        Size=In;
        var manner=actor.Paddles || actor.Swim?null:actor.Bind.Plan.Manner;
        switch(clip.Prop)
        {
            case "none":
                Size=0;Bend(1.5*Side,-Round,1.5*Side);
                Look=new V(.78*Pulse(.38,.16)-.48*Pulse(.72,.12),-.25*Round);
                L+=new V(-.8*Side,1.6*sway);R+=new V(.7*Side,1.8*sway);
                Smile=.38*Round;Blink(.72,.051);break;
            case "look":
                double gaze=Gate(.08,.21,.37,.54)-Gate(.45,.59,.76,.93);
                double pivot=Gate(.115,.285,.37,.57)-Gate(.50,.65,.78,.96);
                Look=new V(gaze,.32*sin2());Bend(13*pivot,-4*Abs(pivot),6*pivot);
                Yaw=8*pivot;
                Root+=new V(3*pivot,0);
                Pair(new(-34+gaze*11,35),new(32+gaze*9,32),Palm.Fist,Palm.Rest);
                Blink(.47,.05);Smile=.38*Pulse(.82,.13);break;
            case "wind":
                double swing=Sin(Phase*2-.23);
                Root+=new V(6*Side,-3-3*Round);Bend(-6*swing,0,-3*Side);
                Curl=-4;Yaw=11*Side;Air=-8*Side;
                L=new(-52-5*swing,44+6*Side);R=new(52-5*swing,44-6*Side);
                HandL=HandR=Palm.Open;StepFeet(11*swing,10*Side);
                Look=new V(-Side,.82);Mood(-.14,.46+.19*Beat,.1);Blink(.18,.05);break;
            case "hearts":
                Sit(9*In);Bend(8*Side*In,7*In,10*sin2()*In);
                Pair(new(-21,6-9*Round),new(20,5-9*Round),Palm.Fist,Palm.Fist);
                Close=Gate(.10,.2,.72,.86);Squint=Close;
                Mood(.95*In,.35*Pulse(.52,.16),In);break;
            case "tracks":case "trip":case "run":case "birds":Walk();break;
            case "voice":case "think":SpeakLine();break;
            case "desk":case "screen":Type();break;
            case "memo":case "ledger":case "scroll":Write();break;
            case "pages":Read();break;
            case "violin":Play();break;
            case "folders":Sort();break;
            case "bed":Nap();break;
            case "cube":Cube();break;
            case "greeting" when manner!=null:break;
            case "greeting":case "goodbye":Greet();break;
            case "confetti":Cheer();break;
            default:
                if(clip.Meal)Meal();
                else Extra();
                break;
        }
        if(manner!=null)Manner(manner);
        if(!Doll.IsCassia && Doll.Bind.Masks.Length==0)Close=0;
        else Close=Doll.Paddles||Doll.Swim?Ease(.3,.88,Close):Clamp01(Close);
        if(Doll.Swim)Swimmer();
        double gain=Clamp(.84+.16*m.Swing,.89,1.07);
        Angle=Clamp(Angle*gain,-21,21);
        Air=Clamp(Air-(Head.X*.24+Angle*.25)*Power,-14,14);
        Yaw=Clamp(Yaw+Head.X*.34,-13,13);
        double sin2()=>Sin(Phase*2);
    }

    void Walk()
    {
        bool fast=Clip.Prop=="run",travel=Clip.Prop=="trip";
        double w=Phase*(travel?3:Clip.Beats),p=Sin(w),q=Cos(w),rise=p*p;
        double reach=fast?26:17;
        Root+=new V(3*p,(fast?-12:-6)*rise);
        Bend((fast?9:3)*p,-2*Cos(2*w-.3),3*p);
        StepFeet((fast?12:8)*p,(fast?12:8)*q);
        Yaw=-6*p;Air=8*Cos(w+.3);Curl=5*Sin(w-.4);
        L=new(-42+reach*p,34-reach*.55*rise-8*p);R=new(42+reach*p,34-reach*.55*rise+8*p);
        HandL=HandR=Palm.Fist;
        if(travel)
        {
            double sw=Sin(w-.53);
            R=new(53+7*sw,30+4*p);
            HandR=Palm.Hold;
            Item=R;Turn=sw*10;Size=1;
            Look=new V(.62,.13*Beat);
        }
        Smile=.55+.24*Side;Blink(.7,.055);
        if(Clip.Prop=="birds")
        {
            var call=Gate(.1,.31,.66,.88);
            Bend(7*call,-6*call,6*call);
            Look=new V(call,-.9*call);
            R=R.To(new(52+6*Side,-6+8*q),call);
            L=L.To(new(-34,19+6*p),call*.71);
            if(call>.28)HandR=Palm.Point;
            WristR=27*call;Speak=(Pulse(.39,.081)+Pulse(.57,.06))*.66;
        }
    }

    void SpeakLine()
    {
        bool wonder=Clip.Prop=="think";
        double ask=Gate(.05,.23,.45,.64),reply=Gate(.42,.59,.76,.965);
        double voice=Pulse(.155,.071)+.7*Pulse(.265,.073)+Pulse(.385,.075)
            +.76*Pulse(.57,.075)+.9*Pulse(.705,.088)+.65*Pulse(.806,.065);
        Bend(-5*ask+6*reply,3.6*voice-4*ask,-7*ask+6*reply);
        Look=new V(-.7*ask+.62*reply,-.65*ask);
        if(wonder)
        {
            Pair(Mouth+new V(-8,12),new(1,24),Palm.Point,Palm.Hold);
            Mood(-.38*In,.44*voice,.05);Step=In;
        }
        else
        {
            L=L.To(new V(-58+5*Side,-9-5*voice),ask);
            R=R.To(new V(56+6*Side,1-14*voice),reply);
            HandL=ask>.3?Palm.Point:Palm.Rest;HandR=reply>.28?Palm.Open:Palm.Rest;
            WristL=-12*ask;WristR=27*reply;
            Mood(.52*In,.84*voice,.22*reply);
        }
        Blink(.48,.045);
    }

    void Greet()
    {
        bool bye=Clip.Prop=="goodbye";
        double hand=Gate(.06,.228,.74,.968);
        double wave=Sin(Phase*(bye?3:3.5)-.41);
        double p=bye?-1:1;
        double dip=Pulse(.103,.08)+Pulse(.861,.088);
        Sit(4*dip-3*hand);
        Bend(-p*(6-2*wave)*hand,4*dip-2*hand,p*(-8-1.8*wave)*hand);
        var up=new V(p*(57+wave*14),-22+wave*5-7*hand+Abs(wave)*7);
        var other=new V(-p*(35-9*Round),26-11*hand);
        Pair(bye?up:other,bye?other:up,bye?Palm.Open:Palm.Fist,bye?Palm.Fist:Palm.Open,hand);
        if(bye)WristL=(-23-31*wave)*hand;else WristR=(18+31*wave)*hand;
        Close=Gate(.24,.34,.54,.69);Squint=Close;
        Mood(hand,.83*Gate(.19,.29,.59,.72),hand*.75);
    }

    void Cheer()
    {
        double crouch=Pulse(.18,.151)+.8*Pulse(.735,.13);
        double up=Gate(.22,.418,.477,.72);
        double hands=Gate(.21,.35,.58,.762);
        Size=Gate(.25,.36,.7,.96);
        Sit(15*crouch);Root+=new V(3*Side*up,-31*up);
        Bend(4*Side*up,5*crouch-6*up,7*Side*hands);
        double x=22+40*hands,y=19-55*hands;
        Pair(new(-x,y-5*Side),new(x,y+5*Side),hands>.38?Palm.Open:Palm.Fist,hands>.38?Palm.Open:Palm.Fist,Gate(.03,.16,.82,.96));
        WristL=-24*hands;WristR=24*hands;
        Close=Gate(.275,.36,.615,.736);Squint=Close;
        Mood(In,hands,In*.82);
        FootL=new(-7*up,-5*up);FootR=new(8*up,-7*up);
        Air=12*Sin(Phase*2)*up;Curl=-10*up;
    }

    void Nap()
    {
        double sleep=Gate(.034,.28,.79,.982),breath=Sin(Phase*2);
        Sit(19*sleep);
        Bend((10+breath)*sleep,(10+2*breath)*sleep,(17+breath)*sleep);
        Close=Gate(.08,.217,.84,.956);
        Mood(sleep*.36,.13*sleep*(.5+.5*breath),.5*sleep);
        Pair(new(-10,21+2*breath),new(7,18+2*breath),Palm.Cup,Palm.Rest,sleep);
        Air-=3*sleep;Curl=4*sleep;Size=sleep;
    }
}
