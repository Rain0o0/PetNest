using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Act
{
    // 不同问候的预备、停顿和收势。打字和翻书只改变视线、点头与节拍，双手仍跟随道具。
    void Manner(string style)
    {
        if(Clip.Prop=="greeting")
        {
            double step=Gate(.04,.24,.72,.957),settle=Pulse(.812,.106);
            Size=step;
            switch(style)
            {
                case "lilt":
                    double beat=Sin(3*Phase+.49);
                    Bend((-6+3*beat)*step,2*settle-3*step,(-9+beat*3)*step);
                    Root+=new V(-3*step,-1.7*beat*step);
                    Pair(new(-16,8+2*beat),new(56+12*beat,-21-5*Abs(beat)),Palm.Hold,Palm.Open,step);
                    WristR=(16+32*beat)*step;WristL=step*25;
                    Close=Gate(.22,.30,.50,.61);Squint=Close;
                    Mood(step,.76*Gate(.19,.28,.56,.68),step*.76);
                    break;
                case "salute":
                    double salute=Gate(.11,.247,.505,.67);
                    double sweep=Pulse(.684,.163);
                    var hand=new V(47+17*sweep,-9-11*sweep).To(new V(44,Doll.Lips.Y-14),salute);
                    Pair(new(-42,24),hand,Palm.Fist,salute>.48?Palm.Peace:Palm.Open,step);
                    WristR=step*32-73*salute+31*sweep;
                    Bend(3.2*salute-6*sweep,-3*step+2*settle,5*salute-6*sweep);
                    StepFeet(4*step,-6*sweep);
                    Mood(.81*step,.73*Pulse(.352,.19),.28*sweep);
                    Blink(.53,.06);
                    break;
                case "bow":
                    double bow=Gate(.207,.412,.542,.784);
                    Sit(6*bow);
                    Bend(2*step,8.8*bow-2*settle,-4*step+2*settle);
                    Pair(new(-6,16+6*bow),new(5,13+6*bow),Palm.Fist,Palm.Hold,step);
                    WristL=64*step;WristR=-65*step;
                    Close=Gate(.201,.32,.62,.73);
                    Mood(.52*step,.62*Pulse(.14,.087)+.48*Pulse(.801,.075),.41*step);
                    break;
            }
            return;
        }
        switch(Clip.Prop)
        {
            case "none":
                if(style=="lilt")
                {
                    Bend(1.7*Side,-1.9*Round,1.09*Side);
                    L+=new V(-2.6*Round,1.7*Side);R+=new V(2.8*Round,-1.9*Side);
                }
                else if(style=="salute")
                {
                    double tilt=Gate(.18,.36,.52,.74);
                    Bend(4*tilt,-2*tilt,2*tilt);Look=new V(tilt,-.31*tilt);
                    L+=new V(-1.6*Round,2*Side);
                }
                else Bend(-1.9*Round,1.1*Round,-2.6*Round);
                break;
            case "pages":case "desk":case "screen":
                if(style=="lilt")Bend(1.6*In*Side,-1.6*In*Beat,1.6*In*Side);
                else if(style=="salute")Bend(2.3*BeatX*In,1.7*In*Beat,2*In*BeatX);
                else {Bend(-1.8*In,2*In,-2.6*In);Look+=new V(-.37*In,.23*In);}
                break;
            case "voice":
                if(style=="bow")
                {
                    double hold=Gate(.31,.51,.73,.92);
                    L=L.To(new V(-15,10),hold);HandL=hold>.55?Palm.Hold:HandL;
                    Bend(0,1.2*hold,-3.7*hold);
                }
                if(style=="salute")Bend(1.9*In,1.7*In*Beat,2*In*Beat);
                if(style=="lilt")Bend(-3*Round,0,-3*In);
                break;
        }
    }
}
