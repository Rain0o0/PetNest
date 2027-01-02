using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal double EarLeft,EarRight,Prism,PrismPair,BentKnee,TailSwing,Shine,Wink;
    internal V Spark;
    internal V Bodice=>new(.5*Head.X+.17*Yaw,.49*Head.Y+.48*Sin(Phase-.47));
    internal double BodiceTilt=>Angle*.22+Curl*.13;
    internal double BodiceHeight=>1-.0021*Max(0,Dip);
    internal V Seam(int d)=>Bodice+new V(d*22.4,13.8*BodiceHeight).Spin(BodiceTilt*PI/180);

    // 两只猫耳和尾尖各有惯性，摆动幅度由动作控制，与衣料和头部的采样分离。
    internal void IrisPose()
    {
        var action=Clip.Prop;
        double t=Phase,curve=Sin(t-.48),entry=Gate(0,.136,.854,1);
        double soft=Gate(.013,.132,.871,.992);
        double awake=action=="bed"?1-Gate(.05,.25,.8,.97):1;
        double sleepy=1-awake;
        var calmL=new V(-38.45-1.14*Sin(t-.6),53.44+.9*curve);
        var calmR=new V(38.45+.94*Sin(t+.73),53.44+.92*curve);
        double shake=.87*Sin(2*t-.33);
        EarLeft=.018*shake+.047*Pulse(.343,.101)-.18*sleepy;
        EarRight=.014*Sin(2*t+.42)+.068*Pulse(.637,.078)-.20*sleepy;
        TailSwing=awake*(.84*Side+.23*Sin(2*t-.72))+.19*sleepy*Sin(t*2);
        Glint=0;
        if(action!="pages")Volume=0;
        L=calmL.To(L,entry);R=calmR.To(R,Gate(0,.101,.89,1));
        if(entry<.20){HandL=Palm.Rest;HandR=Palm.Rest;}
        switch(action)
        {
            case "none":
                double invite=Gate(.028,.26,.703,.954);
                double arc=Pulse(.506,.312),see=Gate(.097,.31,.572,.835);
                L=calmL.To(new V(-25+1.31*Side,35+1.65*shake),invite*.66);
                R=calmR.To(new V(62.6+3.1*Side,20.66-4.7*arc+1.2*curve),invite);
                HandR=invite>.38?Palm.Cup:Palm.Rest;
                WristR=-82*invite;
                Prism=Gate(.145,.234,.689,.834);
                Spark=R+new V(2-4*Side,-14.8-16*arc-1.8*Sin(3*t));
                Head=new V(-1.8+5.61*see+.89*curve,-.44+.92*Side-1.3*arc);
                Angle=-4.9+9.5*see+1.23*Sin(t-.3);
                Look=new(.88*see,.44*see-.69*arc);
                Close=Pulse(.748,.039);
                Smile=.42+.45*arc;Speak=.19*Pulse(.53,.104);
                EarRight+=.23*Pulse(.41,.074)-.12*Pulse(.486,.064);
                EarLeft+=.094*Pulse(.44,.091);
                Shine=Pulse(.51,.17);
                break;
            case "greeting":
                double hello=Gate(.018,.21,.73,.958);
                double cheer=Gate(.197,.372,.563,.803);
                double fan=Sin(t*3-.5),bounce=Pulse(.291,.206)+.38*Pulse(.63,.192);
                Head=new V(-1.97-1.6*hello+2.8*Side,-.31+1.53*curve+1.7*cheer);
                Angle=-5.1-6.89*cheer+2.34*Side;
                Look=new(.28*hello,-.15*hello);
                Close=Max(Pulse(.787,.046),.05*hello);Wink=Gate(.508,.558,.589,.638);
                Smile=.38+.57*hello;Speak=.74*hello+.26*bounce;
                Root=new V(3.4*Side*hello,-4.71*bounce+.71*hello);
                Dip=0;
                L=calmL.To(new V(-34.91+2*Side,.92+2.22*curve),hello);
                R=calmR.To(new V(62.4+6.04*fan,-4.93-5.74*Cos(t*3)+3.7*Side),hello);
                HandL=hello>.39?Palm.Peace:Palm.Rest;HandR=hello>.32?Palm.Open:Palm.Rest;
                WristL=12*hello;WristR=(33+27.5*fan)*hello;
                BentKnee=Gate(.073,.281,.656,.891);
                PrismPair=Gate(.128,.296,.674,.868);
                Shine=cheer;Blush=.46*hello;
                EarLeft+=.26*Pulse(.418,.09)-.18*Pulse(.504,.08);
                EarRight+=.18*Pulse(.553,.095);
                TailSwing+=.46*hello;
                break;
            case "butterfly":
                double hover=Gate(.106,.394,.741,.962);
                L=calmL.To(new V(-22.5+1.2*Side,26.5-1.79*Side),Gate(.025,.221,.767,.986));
                HandL=hover>.22?Palm.Cup:Palm.Rest;
                R=calmR.To(new V(71.53,-6.46+2.13*Sin(2*t)),hover);
                HandR=hover>.37?Palm.Point:Palm.Rest;WristR=hover*9.53;
                Butterfly+=new V(0,12.76*Gate(.156,.27,.43,.537));
                Butterfly=Butterfly.To(R+new V(3.01,-14.86),Gate(.483,.552,.711,.762));
                Shine=Gate(.478,.563,.74,.82);
                EarRight+=.23*Pulse(.553,.096);
                EarLeft+=.12*Pulse(.28,.08);
                TailSwing+=.43*Sin(3*t)*hover;
                break;
            case "look":
                L=calmL+new V(5*In,3.6*Beat*In);HandL=Palm.Rest;
                EarLeft+=-.14*Look.X;EarRight+=.17*Look.X;break;
            case "voice":
                L=calmL.To(new V(-17-2.84*Side,21.8+3.6*Beat),.76*In);
                HandL=In>.43?Palm.Cup:Palm.Rest;
                WristL=22*In;EarRight+=.043*Beat*In;
                break;
            case "goodbye":
                L=calmL.To(new V(-24,33),.71*In);HandL=Palm.Rest;
                WristR+=16*In;TailSwing+=.44*In;break;
            case "hearts":
                L=calmL.To(new V(-16.25,8.57+2.7*curve),In);
                R=calmR.To(new V(16.25,8.57-2.7*curve),In);
                HandL=HandR=In>.26?Palm.Fist:Palm.Rest;
                EarLeft-=.32*In;EarRight-=.34*In;TailSwing+=.48*In;
                break;
            case "bed":
                L=calmL.To(new V(4.3,17+1.52*Sin(2*t)),sleepy);
                R=calmR.To(new V(17.92,12.31+1.51*Sin(2*t)),sleepy);
                HandL=HandR=sleepy>.25?Palm.Fist:Palm.Rest;
                WristL=sleepy*45;WristR=-61*sleepy;
                break;
            case "run":case "tracks":case "trip":case "birds":
                double stride=t*(action=="trip"?3:Clip.Beats);
                double pace=Sin(stride),kick=Cos(stride+.32),dash=action=="run"?1:.48;
                L=calmL.To(new V(-38+dash*(11.2*pace-5.3),43-dash*(20.86+15.3*kick)),soft);
                HandL=action=="run"&&soft>.32?Palm.Fist:Palm.Rest;
                WristL=-23*dash*soft;
                if(action!="trip")
                {
                    R=calmR.To(new V(38+dash*(11.2*pace+5.3),43-dash*(20.86-15.3*kick)),soft);
                    HandR=action=="run"&&soft>.32?Palm.Fist:Palm.Rest;
                    WristR=23*dash*soft;
                }
                EarRight+=.064*pace*In;EarLeft-=.061*pace*In;
                TailSwing+=.45*pace*In;
                break;
            case "pages":
                Volume=Gate(.002,.098,.905,.998);
                var cover=OpenCenter;
                OpenCenter=calmL.To(cover,Volume);
                Codex=OpenCenter;
                L=OpenCenter+(L-cover)*Volume;
                break;
            case "desk":case "screen":
                EarRight+=.09*Pulse(.515,.09);EarLeft+=.07*Pulse(.642,.058);break;
            case "wind":
                EarLeft-=.19*In;EarRight-=.24*In;
                TailSwing+=.76*Sin(t*2)*In;break;
            case "bang":
                EarLeft+=.21*In;EarRight+=.23*In;TailSwing+=.43*In;break;
        }
        if(Doll.Ocean)MarinePose(calmL,calmR);
        double join=Gate(0,.072,.928,1);
        double wave=Sin(t-.43);
        Root=new V(Root.X,Max(Root.Y,-18.4-Head.Y*.78))*join;
        Head=new V(-1.65+.8*wave,.88*Sin(t-.15)).To(Head,join);
        Angle=(-4.65+1.05*wave)*(1-join)+Angle*join;
        L=calmL.To(L,join);R=calmR.To(R,join);
        WristL*=join;WristR*=join;
        if(join<.095)HandL=HandR=Palm.Rest;
        Dip*=join;Speak*=join;Look*=join;
        Smile=.36*(1-join)+Smile*join;
        Close=Clamp(Close,0,1)*join;
        Blush*=join;Yaw*=join;
        EarLeft*=join;EarRight*=join;
        TailSwing=TailSwing*join+.23*Sin(2*t-.72)*(1-join);
        FootL*=join;FootR*=join;
    }

    // 肩、肘、袖口和手心只求解一次；袖穗与前臂始终取同一吊点。
    internal (V Shoulder,V Elbow,V Wrist,V Hem) IrisArm(int d)
    {
        var hand=d<0?L:R;
        var cap=Seam(d);
        double reach=(hand-cap).Length;
        double fold=1-Ease(8,55,reach);
        var p=cap.To(hand,.47)+new V(d*(5.5+9.3*fold),7.35+9.42*fold+Max(0,cap.Y-hand.Y)*.195);
        p+=new V(d*6.7*(1-Ease(-13,12,hand.X*d)),0);
        if(Clip.Prop=="pages")p=p.To(OpenCenter+new V(d*41,14.8).Spin(CoverAngle*PI/180),Ease(.27,.96,Opening));
        if(Clip.Prop is "screen" or "desk")
        {
            bool screen=Clip.Prop=="screen";
            double think=screen&&d==1?Part:0,press=d<0?SideA:SideB;
            double spread=screen?48.8:45.6;
            p=p.To(new V(Item.X+d*(spread+press*2.21),Item.Y-20.6+3.2*press+1.73*Sin(Phase*2.6+d)),Size*(1-think)*.96);
        }
        p+=new V(d*4.8,-.69)*(1-Ease(-8,18,hand.Y));
        if(Clip.Id=="a093"&&d==1)p=p.To(new V(59.8,20.57),Ease(42,71,R.X));
        var axis=(hand-p).Normal;
        var wrist=hand-axis*Min(6.23,(hand-p).Length*.45);
        var hem=p.To(wrist,.61);
        return (cap,p,wrist,hem);
    }
}
