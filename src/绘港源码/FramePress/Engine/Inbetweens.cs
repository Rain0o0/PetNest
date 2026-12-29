using System.IO;
using static System.Math;

namespace PetNest.Frames;

// 根节点、头部、手足和末端各自带有节拍。循环段不输出重复的第 0 帧。
internal readonly record struct Pose(double X,double Y,double Tilt,double Squash,double FaceX,double FaceY,
    double Left,double Right,double Step,double Tail,double Close,double Voice,double Reach,double Side,double Beat,double U)
{
    static double Loop(double x)=>x-Floor(x);
    static double Pulse(double x,double center,double radius)
    {
        double t=Abs(Loop(x-center+.5)-.5);
        return t>=radius?0:.5+.5*Cos(PI*t/radius);
    }
    static double Offset(double[][]? keys,double x,int channel)
    {
        if(keys==null)return 0;
        int i=(int)(4*Loop(x));double u=4*Loop(x)-i;
        double A(int k)=>keys[(i+k+4)%4][channel];
        double b=A(0),c=A(1),a=A(-1),d=A(2);
        return Clamp(b+.5*u*(c-a+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a))),-1,1);
    }
    internal static Pose At(Clip c,Map map,double u)
    {
        var act=map.Tune(c);
        double slow=Tau*u,beat=c.Beats*slow,sw=Sin(slow),mid=(1-Cos(slow))*.5,p=Sin(beat),q=Cos(beat),rise=(1-q)*.5;
        double on=Pulse(u,.52,.35),kick=Pulse(u,.25,.2),release=Pulse(u,.73,.21),shock=Pulse(u,.29,.105);
        double x=0,y=-2*mid,tilt=0,squash=.008*sw,hx=0,hy=-2*mid,l=0,r=0,step=0,reach=0,voice=0;
        double blink=Pulse(u,.72,.073);
        double tail=Sin(slow-Tau*act.Delay)*6;
        switch(c.Motion)
        {
            case "type":
                tilt=1.8*sw;hy=2+4*rise+2*sw;hx=5*sw;y=2*rise;
                l=3-7*p;r=3+7*p;reach=.65+.22*rise;blink=Pulse(u,.88,.06);break;
            case "write":
                tilt=-2+2*sw;hy=3+4*mid;hx=12*sw;l=6;r=7+3*p;reach=p*.55+.32;break;
            case "read":
                tilt=1.8*sw;hy=8*mid;hx=9*sw;r=-11*release;l=4*on;reach=release;break;
            case "file":
                x=5*p;hx=7*p;hy=5*rise;tilt=3*p;l=-8*rise;r=7*p;reach=q;break;
            case "walk":
                step=12*p;tilt=3*p;x=4*sw;l=7*p;r=-7*p;
                y=-8*p*p;hy=2*Sin(beat*2-.6);tail=10*Sin(beat-.6-Tau*act.Delay);break;
            case "carry":
                y=4-5*sw;tilt=7*sw;x=10*sw;squash=-.04;step=5*p;hy=-5;
                l=-9+6*p;r=-9-6*p;tail=-11*sw;break;
            case "rest":
                x=1.5*sw;y=-3*mid;squash=.012*sw;hy=-2*mid;tilt=sw;break;
            case "turn":
                hx=13*sw;tilt=3*sw;x=6*sw;hy=-4*on;reach=sw;break;
            case "tuck":
                squash=.07*on;y=4*on;hy=9*on;blink=Min(1,1.7*on);tilt=4*sw;l=-6*mid;r=l;break;
            case "speak":
                voice=.15+.85*rise;hy=3*rise-3*mid;tilt=2*sw;hx=3*sw;r=-7*on;reach=sw*.4;break;
            case "bow":
                tilt=-3+2*sw;hx=-5;hy=4*rise;reach=p;r=10*p;l=-5;tail=-7*sw;break;
            case "eat":
                tilt=2*sw;hy=8*rise;hx=3*sw;voice=Max(0,p);r=-15*rise;l=-4*rise;reach=.8*rise;break;
            case "nap":
                blink=1;squash=.08+.018*sw;tilt=-4+sw;y=3*sw;hy=12+3*sw;hx=-6;tail=sw*2;break;
            case "tap":
                hy=6*rise;hx=4*sw;tilt=3*sw;r=11*rise-5;l=4*p;reach=.6*rise;break;
            case "wave":
                tilt=-3*sw;r=-10-6*rise;reach=-.7*p;l=3*p;hy=-4*mid;break;
            case "jump":case "leap":
                double up=c.Motion=="jump"?rise*rise:on;
                y=6*kick-26*up;squash=.07*kick-.045*up+.045*release;tilt=3*sw;
                l=-14*up;r=l;hy=5*kick-3*up;step=5*p;tail=10*p;reach=-up*.5;break;
            case "sigh":
                y=4*mid;hy=13*mid;tilt=-4*on;blink=on;squash=.04*on;l=r=5*mid;break;
            case "stretch":
                squash=-.05*on;y=-7*on;hy=-5*on;tilt=3*sw;l=r=-18*on;blink=on;break;
            case "yawn":
                voice=on;tilt=3*mid;blink=Min(1,1.5*on);hy=-10*on;r=-10*on;reach=on;break;
            case "dance":
                tilt=6*p;y=-9*rise;x=9*sw;hy=-3*rise;l=10*p;r=-10*p;step=9*q;tail=-11*sw;break;
            case "startle":
                y=-22*shock+6*kick;squash=-.08*shock+.055*kick;hx=3*Sin(6*slow)*release;
                hy=-10*shock;blink=Pulse(u,.46,.085);l=r=-14*shock;voice=shock;break;
            case "blush":
                tilt=5*mid;hx=5*sw;hy=7*mid;l=r=-12*on;blink=release;reach=mid;break;
            case "hug":
                tilt=3*sw;hy=7*mid;blink=Min(1,on*1.4);reach=1.1*on;l=r=-10*mid;break;
            case "hum":
                tilt=3*p;hy=-3*rise;voice=.65*rise;r=-5*mid;tail=8*sw;break;
            case "spin":
                x=10*sw;tilt=6*sw;squash=.04*p;l=9*sw;r=-9*sw;step=6*p;hx=9*p;break;
            case "swing":
                x=17*sw;tilt=-5*sw;y=-13*sw*sw;hy=4*p;l=r=-9*mid;step=4*p;break;
            case "fly":
                hx=9*sw;hy=-6*mid;tilt=4*sw;r=-17*on;reach=.7*sw;break;
            case "juggle":
                l=12*p;r=12*Sin(beat+PI);hy=4*rise;hx=5*sw;tilt=3*sw;reach=-mid*.6;break;
            case "gaze":
                tilt=-2+3*sw;hx=4*sw-6;hy=-9*mid;tail=7*sw;break;
            case "bloom":
                hy=6*kick-7*on;tilt=3*sw;r=-13*on;l=-9*on;reach=mid;break;
            case "squat":
                squash=.12*mid;y=4*mid;hy=8*mid;blink=on;reach=.5*mid;break;
            case "bowdown":
                squash=.06*mid;hy=16*mid;tilt=-2*sw;blink=on;l=r=5*mid;break;
            case "wipe":
                r=5*rise;hx=8*p;x=7*p;tilt=4*p;hy=4*rise;reach=p;voice=rise;break;
            default:throw new InvalidDataException("动作缺少关键帧。");
        }
        if(map.Nature=="glide")
        {
            y+=-6*mid;step=0;tail+=5*Cos(slow-Tau*act.Delay);
            if(c.Motion=="walk"){y=-10*mid;tilt=4*sw;}
        }
        if(map.Nature=="hop" && c.Motion=="walk"){y=-16*rise;step=0;squash=.055*q;}
        var keys=act.Keys;
        x+=Offset(keys,u,0)*4;y-=Offset(keys,u,1)*5;hy+=Offset(keys,u,2)*5;reach+=Offset(keys,u,3)*.45;
        double S(double v,double a,double limit)=>Clamp(v*a,-limit,limit);
        return new(S(x,act.Swing,18),S(y,act.Lift,28),S(tilt,act.Swing,7)*PI/180,
            S(squash,act.Lift,.13),S(hx,act.Swing,14),S(hy,act.Lift,17),
            S(l,act.Hands,19),S(r,act.Hands,19),S(step,act.Lift,14),S(tail,act.Swing,15),
            blink,voice,S(reach,act.Hands,1.3),sw,p,u);
    }
}
