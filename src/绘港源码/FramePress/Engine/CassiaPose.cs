using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal V Codex,OpenCenter,Butterfly;
    internal double Volume,CoverAngle,Opening,Page,Glint,Fly,ReturnPress;

    // 书、手和胸针共用一条动作时间线，切换事项时由同一持书姿势衔接。
    internal void BindBook()
    {
        BookPose();
        if(Clip.Prop is "desk" or "screen" or "memo" or "scroll" or "ledger" or "list" or "pages" or "folders" or "board" or "pad")FollowTask();
        if(Doll.Iris!=null)IrisPose();
        if(!Doll.Bind.Blinks)Close=Wink=Squint=0;
    }

    // 头和视线跟随一段动作的重心，不跟随每个按键或笔划的瞬时位移。
    void FollowTask()
    {
        double enter=Gate(.013,.137,.864,.987);
        if(enter<=0)return;
        var chin=Mouth;
        var center=Head*6;
        var sight=Look*6;
        double tilt=Angle*6,yaw=Yaw*6,air=Air*6;
        for(int j=-3;j<=3;j++)
        {
            if(j==0)continue;
            double weight=7-2*Abs(j);
            var sample=new Act(Doll,Clip,Pose.At(Clip,Doll.Bind.Plan,PhaseOf(U+(double)j/Clip.Length)));
            sample.BookPose();
            center+=sample.Head*weight;sight+=sample.Look*weight;
            tilt+=sample.Angle*weight;yaw+=sample.Yaw*weight;air+=sample.Air*weight;
        }
        Head=Head.To(center/24,enter);
        Angle+=(tilt/24-Angle)*enter;
        Yaw+=(yaw/24-Yaw)*enter;
        Air+=(air/24-Air)*enter;
        Look=Look.To(sight/24,enter*.63);
        if(Clip.Prop=="screen")R+=(Mouth-chin)*Part;
    }

    void BookPose()
    {
        double br=Sin(Phase-.43),wave=Sin(Phase*2+.68);
        double ease=Gate(.004,.149,.856,.998);
        double rise=.8*br;
        double idleY=.88*Sin(Phase-.15);
        double nod=Pulse(.641,.156);
        Codex=new V(-29.5-.7*Side,16.35+rise);
        CoverAngle=-14+1.1*br;
        Volume=1;
        Glint=Pulse(.61,.095);
        var bookHand=Codex+new V(-.84,8.9).Spin(CoverAngle*PI/180);
        var freeHand=new V(41.4+.81*wave,62.0+1.13*br);
        var homeHead=new V(-1.65+.8*br,idleY);
        double homeTilt=-4.65+1.05*br;
        var currentPose=Clip.Prop;
        double busy=Gate(.08,.185,.812,.966);
        Root=Root*ease;
        Head=homeHead.To(Head,ease);
        Angle=homeTilt+(Angle-homeTilt)*ease;
        Air=Air*ease+Sin(Phase-.48)*1.22;
        Curl=Curl*ease+.8*Sin(Phase+.33);
        Yaw*=ease;
        Close=Clamp(Close,0,1);
        Look*=ease;
        switch(currentPose)
        {
            case "none":
                double glance=Gate(.14,.31,.42,.62);
                Head=homeHead+new V(-1.4*glance+1.9*nod,2.05*glance-1.2*nod);
                Angle=homeTilt-2.5*glance+3.9*nod;
                Look=new V(-.67*glance+.24*Pulse(.68,.12),.94*glance);
                Close=Max(Pulse(.495,.044),.07*glance);
                Smile=.32+.52*Pulse(.68,.18);
                Volume=1;
                Codex+=new V(1.8*glance,-2.3*glance);
                CoverAngle-=3.6*glance;
                R=freeHand+new V(2.1*Sin(Phase-.62),-1.45*glance);
                HandR=Palm.Rest;
                break;
            case "look":
                Codex+=new V(.37*Yaw,-1.17*Round);
                R=freeHand.To(new V(29+.3*Yaw,41+4*Beat),.66*busy);
                HandR=Palm.Rest;
                break;
            case "voice":
                double answer=Gate(.055,.259,.728,.953),pulse=1.1*Sin(Phase*2.0-.24);
                R=freeHand.To(new V(53+9*Sin(Phase-.6),10-7*pulse-3*Speak),answer);
                HandR=answer>.4?Palm.Open:Palm.Rest;
                WristR=(34+8*pulse)*answer;
                Codex+=new V(Yaw*.41,-1.8*answer+1.2*Speak);
                CoverAngle+=.48*Angle*answer;
                Smile+=.27*answer;
                break;
            case "greeting":
                double hello=Gate(.055,.228,.737,.969);
                double bend=Pulse(.74,.206);
                double fan=Sin(Phase*2.5-.2);
                R=freeHand.To(new V(62+8*fan,-6-5*Cos(Phase*2.5-.2)+15*bend),hello);
                HandR=hello>.31?Palm.Open:Palm.Rest;
                WristR=(12+24*fan)*hello;
                Head=homeHead+new V(-1.2*hello+3.8*Side,9*bend-2.8*hello);
                Angle=homeTilt+hello*(5-6*Side)+4*bend;
                Look=new V(.34*hello,-.18*hello);
                Close=Max(Pulse(.235,.041),Gate(.648,.72,.794,.851));
                Smile=.25+.74*hello; Speak=.43*Pulse(.32,.118);
                Blush=.65*hello; Squint=.85*Close;
                Root=new V(1.8*Side,5*bend-1*hello);
                Dip=5*bend;
                Codex+=new V(3.6*hello,-3*hello+2.5*bend);
                CoverAngle+=5.5*hello;
                break;
            case "goodbye":
                double bye=Gate(.07,.24,.74,.956);
                R=freeHand.To(new V(59+11*Sin(Phase*3),-2.5+4*Beat),bye);
                WristR=bye*(19+27*Sin(3*Phase));HandR=bye>.4?Palm.Open:Palm.Rest;
                Codex+=new V(2.6*bye,-2.6*bye);
                break;
            case "hearts":
                R=freeHand.To(Codex+new V(16,11),busy);
                HandR=busy>.4?Palm.Cup:Palm.Rest;
                Codex+=new V(2*Side,1.6*Round);CoverAngle+=4*Side;
                break;
            case "tracks":
            case "birds":
            case "run":
            case "trip":
                double pace=Sin(Phase*(currentPose=="trip"?3:Clip.Beats));
                Codex+=new V(pace*2.2,-1.2*pace*pace);
                CoverAngle+=4*pace;
                if(currentPose is "tracks" or "run")
                {
                    R=freeHand+new V(11*pace,2-9*pace*pace);
                    HandR=Palm.Rest;
                }
                if(currentPose=="birds")R=freeHand.To(R,Gate(0,.208,.793,1));
                if(currentPose is "tracks" or "run")R=freeHand.To(R,Gate(0,.10,.90,1));
                break;
            case "bed":
                double doze=Gate(.034,.28,.79,.982),sleepBeat=Sin(2*Phase);
                Root-=new V(0,5.8*doze);
                Dip-=5.8*doze;
                Head-=new V(2,2.7)*doze;
                Angle-=2.2*doze;
                Air+=(-1.3-Air)*.8*doze;
                Codex=Codex.To(new V(.4+.48*sleepBeat,16.4+1.2*sleepBeat),doze);
                CoverAngle=CoverAngle*(1-doze)+(6+sleepBeat*.8)*doze;
                R=freeHand.To(Codex+new V(10.96,10.36),doze);
                HandR=doze>.26?Palm.Cup:Palm.Rest;
                WristR=doze*64;
                break;
            case "pages":
                ReadingPose(freeHand);
                break;
            case "desk":
            case "screen":
                DeskPose(bookHand,freeHand);
                break;
            default:
                Volume=1-Gate(.005,.112,.888,.994);
                Codex=Codex.To(new V(-32,36),1-Volume);
                L=L.To(Codex+new V(1.4,8.9),Volume);
                R=R.To(freeHand,1-ease);
                break;
        }
        if(Volume>.999 && currentPose!="pages")L=Codex+new V(-.84,8.9).Spin(CoverAngle*PI/180);
        if(Volume>.64 && Opening<.02){HandL=Palm.Hold;WristL=0;}
        WrapPetal(freeHand);
        StageCraft(freeHand);
        switch(currentPose)
        {
            case "ledger":case "memo":case "scroll": WritingPose();break;
            case "pad":case "list":case "folders":case "board": InstrumentPose();break;
        }
        double entry=Gate(0,.091,.909,1);
        FootL*=entry;FootR*=entry;
        if(currentPose is "shuttle" or "ledger" or "memo" or "scroll" or "butterfly")
        {
            Head=homeHead.To(Head,entry);
            Angle=homeTilt+(Angle-homeTilt)*entry;
        }
        if(currentPose is not ("none" or "tracks" or "run" or "birds"))
            R=freeHand.To(R,Gate(0,.046,.954,1));
        if(currentPose!="none")R+=new V(2.1*Sin(Phase-.62)*(1-entry),0);
        WristR*=entry;
        if(entry<.14)HandR=Palm.Rest;
        Air=Clamp(Air,-9.4,9.4);
        Angle=Clamp(Angle,-17.3,17.3);
        Head=new V(Clamp(Head.X,-13,13),Clamp(Head.Y,-10,14));
        Root=new V(Clamp(Root.X,-43,43),Max(Root.Y,-26-Head.Y*.42));
        if(currentPose!="pages"&&Volume<1&&Volume>.02)
        {
            var hold=Codex+new V(-.84,8.9).Spin(CoverAngle*PI/180);
            L=L.To(hold,Ease(.41,.96,Volume));
        }
        if(Close<.03)Close=0;
        Close=Clamp(Close,0,1);
    }

    // 纸蝶从书签处掠过，悬停片刻落在抬起的食指上。
    void WrapPetal(V hand)
    {
        if(Clip.Id!="a093")return;
        double reach=Gate(.11,.39,.76,.943);
        Volume=1;CoverAngle=-14+2*Side;
        Codex=new V(-29.5+1.4*Side,16.35-2.8*Round);
        L=Codex+new V(-.84,8.9).Spin(CoverAngle*PI/180);
        R=hand.To(new V(74,-4.9+2.1*Sin(Phase*2)),reach);
        HandR=reach>.37?Palm.Point:Palm.Rest;
        WristR=10*reach;
        HandL=Palm.Hold;
        var start=Codex+new V(9,-19);
        var end=R+new V(4,-15.4);
        double f1=Range(.022,.202),f2=Range(.187,.546),f3=Range(.712,.991);
        var basePoint=start.To(new V(-92,-44),f1)-new V(15*Sin(f1*PI),-13*Sin(f1*PI));
        var c1=new V(-97,-152);
        var c2=new V(91,-161);
        var p=basePoint.To(c1,f2);var q=c1.To(c2,f2);var next=c2.To(end,f2);
        Butterfly=p.To(q,f2).To(q.To(next,f2),f2);
        Butterfly=Butterfly.To(new V(122,-86),f3)+new V(7*Sin(PI*f3*2),-7*Sin(PI*f3));
        Fly=Gate(.027,.096,.886,.991);
        Glint=0;
        Head=new V(-1.65+7.4*Fly*Clamp(Butterfly.X/90,-1,1),(-2.3+Min(0,Butterfly.Y+58)*.065)*Fly);
        Angle=-4.6+9*reach;
        Look=(Butterfly-new V(0,-39)).Normal*Fly;
        Close=Pulse(.632,.049);
        Smile=reach*.9;Blush=reach*.46;
    }
}
