using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal double Spout,TideRise,SwimArc;
    internal V Swell;
    internal bool ShowPalm=>Doll.Ocean&&(Clip.Prop is "none" or "greeting");

    // 两片耳鳍和尾鳍分拍，手、视线和掌心的小鲸鱼共用起落点。
    void MarinePose(V restL,V restR)
    {
        double t=Phase,roll=Sin(t-.64);
        double sleep=Clip.Prop=="bed"?Gate(.067,.286,.81,.965):0;
        double flick=Pulse(.61,.117)-.58*Pulse(.742,.11);
        EarLeft=.037*Sin(t-.58)+.107*flick-.135*sleep;
        EarRight=.047*Sin(t+.35)+.109*Pulse(.428,.102)-.107*sleep;
        TailSwing=(1-.77*sleep)*(.59*roll+.29*Sin(2*t-.41));
        BentKnee=0;Prism=0;PrismPair=0;Shine=0;Wink=0;
        switch(Clip.Prop)
        {
            case "greeting":
                double wave=Gate(.011,.226,.733,.966);
                double present=Gate(.022,.284,.70,.927);
                double tilt=Gate(.108,.316,.54,.826);
                double bow=Pulse(.79,.14),sway=Sin(t*3.3-1.81);
                double rise=Pulse(.288,.226)+.47*Pulse(.584,.208);
                L=restL.To(new V(-67.5+1.58*Side,35.2-6*rise+4*bow+1.16*Sin(2*t)),present);
                R=restR.To(new V(57.2+5.16*sway,-1.54-5.72*Cos(3*t)+3.56*Side+4.33*bow),wave);
                HandL=present>.24?Palm.Cup:Palm.Rest;
                HandR=wave>.28?Palm.Open:Palm.Rest;
                WristL=-6.72*present;
                WristR=(20.5+25.4*sway)*wave;
                Angle=-4.92-6.16*tilt+1.73*Side+6.01*bow;
                Head=new V(-1.86-2.14*tilt+1.56*Side,-.58+1.3*Sin(t-.3)+5.64*bow);
                Look=new(.26*wave,-.11*wave+.51*bow);
                Close=Max(.04*wave,Gate(.725,.777,.8,.853));
                Wink=.98*Gate(.513,.555,.581,.634);
                Smile=.32+.53*wave;Speak=wave*(.61+.27*rise-.31*bow);
                Root=new V(1.94*Side*wave,-3.17*rise+1.85*bow);
                Dip=bow*4.15;Blush=.47*wave;Squint=bow*.57;
                EarLeft+=.146*Pulse(.288,.116);
                EarRight+=.163*Pulse(.53,.12);
                TailSwing+=.59*Sin(t*2-.18)*wave-.31*bow;
                Spout=Gate(.144,.273,.683,.845);
                break;
            case "none":
                double reach=Gate(.011,.222,.732,.951);
                double glide=Gate(.129,.293,.685,.872);
                double lift=Pulse(.476,.283);
                double chase=Pulse(.535,.169);
                L=restL.To(new V(-66.8+2.1*Side,18.72-6.6*lift+1.32*Sin(t*2)),reach);
                HandL=reach>.24?Palm.Cup:Palm.Rest;
                R=restR.To(new V(15.5-2.1*roll,26.88-3.44*lift),.87*reach);
                HandR=reach>.31?Palm.Fist:Palm.Rest;
                WristR=-38*reach;WristL=4.13*glide;
                SwimArc=Gate(.177,.314,.646,.793);
                Swell=L+new V(-12.3-12.41*lift+3.3*roll,-15.62-26.9*lift-2.4*Sin(3*t));
                TideRise=Pulse(.535,.198);
                Angle=-4.91-4.66*glide+2.41*lift+.93*Sin(t+.04);
                Head=new V(-1.83+.67*roll-4.83*glide,.22+1.35*roll+3.33*glide-5.28*lift);
                Look=new V(-.96*glide,.61*glide-.49*lift);
                Close=Pulse(.762,.051);
                Smile=.38+.43*glide;Speak=.39*chase;
                EarLeft+=.117*chase;TailSwing+=.4*Sin(3*t)*glide;
                break;
            case "wind":
                EarLeft-=.16*In;EarRight-=.15*In;TailSwing+=.78*In*Sin(t*2);break;
            case "bed":
                EarLeft-=.035*Sin(2*t);EarRight-=.035*Sin(t*2-.46);break;
            case "hearts":
                EarLeft-=.17*In;EarRight-=.18*In;TailSwing+=.41*Sin(2*t)*In;break;
            case "run":case "tracks":case "trip":case "birds":
                TailSwing+=.49*Sin(t*Clip.Beats)*In;break;
            case "butterfly":
                EarRight+=.19*Pulse(.592,.142);
                TailSwing+=.41*Sin(3*t)*In;
                break;
            case "voice":case "pages":case "desk":case "screen":
                EarRight+=.09*Pulse(.535,.091);TailSwing*=.71;break;
            case "splash":case "bang":case "confetti":
                Spout=Gate(.125,.286,.69,.81);TailSwing+=.4*Sin(2*t)*In;break;
        }
    }
}
