using System.IO;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Act
{
    // 各片段有起势、落点和收势。重复动作使用同一局部时钟，拿取与放开在不同节拍。
    void Extra()
    {
        string p=Clip.Prop;
        double w=In,s=Side,b=Beat,c=BeatX;
        double hit=Pulse(.41,.13),late=Pulse(.685,.156);
        double lift=Gate(.195,.38,.623,.845);
        double hold=Gate(.115,.29,.75,.918);
        double turn=Range(.326,.698);
        Size=Gate(.025,.173,.848,.986);
        Blink(.821,.043);
        switch(p)
        {
            case "list":
                double mark=Gate(.35,.55,.69,.78);
                Item=new(-8,23);
                Pair(new(-33,24),new(17-9*mark,11+18*turn+3*b),Palm.Hold,Palm.Hold);
                Tool=R+new V(-7,3);Tip=R+new V(14,-15);
                Bend((-12+22*turn)*w,4*w,(-4+9*turn)*w);
                Look=new V(.72*Sin(Phase*2)*w,.7*w);Part=turn;Smile=.54*late;break;
            case "sweat":case "question":
                bool hard=p=="sweat";
                double f=Gate(.175,.38,.68,.882);
                Bend((hard?-8:9)*w,(hard?7:-4)*w,(hard?-9:12)*w);
                var finger=hard?new V(51,-18+5*Sin(Phase*4)):Mouth+new V(5,15);
                Pair(new(-7,21),finger,Palm.Hold,hard?Palm.Fist:Palm.Point,f);
                WristR=hard?22:-32;
                Look=new V(hard?-.8*w:.87*w,hard?.6*w:-.75*w);
                Mood(hard?-.44*w:0,.35*hit,.38*late);Close=Max(Close,hard?.34*f:0);break;
            case "tree":
                double hangL=Gate(.052,.236,.546,.785),hangR=Gate(.236,.475,.692,.948);
                double followTree=hangR-hangL;
                Sit(-6*Max(hangL,hangR));Bend(9*followTree,-4*hold,8*followTree);
                double spread=Doll.Paddles?15:3;
                L=L.To(new V(-61-spread,-34-4*c),hangL);
                R=R.To(new V(58+spread,-36+5*c),hangR);
                HandL=HandR=Palm.Hold;WristL=-34*hangL;WristR=32*hangR;
                Look=new V(followTree,-w);Mood(.81*w,.18*late,.41*hold);
                Part=Range(.25,.69);Step=Range(.538,.819);break;
            case "rays":case "dawn":
                bool morning=p=="dawn";
                double rise=Gate(morning?.29:.082,.427,.652,.922);
                double lean=Sin(Phase-.5)*rise;
                Sit((morning?13:4)*Pulse(.16,.157)-7*rise);
                Bend(7*lean,-7*rise,8*lean);
                Pair(new(-54+9*lean,-39+9*s),new(59+9*lean,-41-7*s),
                    Palm.Open,Palm.Fist,rise);
                L=L.To(new V(-26,-3),morning?Pulse(.18,.129):0);
                WristL=-24*rise;WristR=25*rise;
                Mood(.7*rise,.54*hit,.56*rise);
                Close=Gate(.119,.26,.57,.757);Squint=Close;
                Look=new V(.6*s*rise,-rise);Part=rise;break;
            case "yawn":
                Bend(-6*w,-8*lift,8*w);
                Pair(new(-27,34),Mouth+new V(9,8),Palm.Rest,Palm.Cup);
                Close=Gate(.104,.223,.638,.773);Mood(.09,lift,.46*lift);break;
            case "orbit":Pirouette();break;
            case "star":case "beat":case "drums":case "ribbon":
                bool drums=p=="drums";
                double sway=p=="beat"?Sin(Phase*2):b;
                Sit(4*BeatX*BeatX*w);
                Root+=new V(9*sway,-7*sway*sway);
                Yaw=10*sway;Bend(-6*sway,-5*Abs(sway),8*sway);
                Curl=11*sway;Air=-9*c;StepFeet(9*sway,7*c);
                if(drums)
                {
                    Pair(new(-29,3+b*19),new(29,3-b*19),Palm.Hold,Palm.Hold);
                    Item=new(0,46);Part=b;
                }
                else
                {
                    var sign=p=="beat"?-1:1;
                    Pair(new(-57+8*c,-4+29*sway*sign),new(58+8*c,-4-29*sway*sign),
                        p=="beat"?Palm.Point:Palm.Open,p=="ribbon"?Palm.Hold:Palm.Open);
                    WristL=-23+21*b;WristR=23+21*b;
                }
                Mood(.87*w,.52*lift,.53*lift);Close=Max(Close,lift);Squint=Close;
                Part=sway;break;
            case "alarm":case "bang":case "pad":
                bool game=p=="pad";
                double shock=Pulse(.447,.14),recover=Gate(.492,.659,.811,.963);
                Sit((p=="alarm"?12:5)*Gate(.012,.18,.273,.4)+8*recover);
                Root+=new V(4*Sin(Phase*7)*recover,-18*shock);
                Bend(-9*shock,8*recover,8*shock-5*recover);
                if(game)
                {
                    Item=new(0,27-24*shock+12*recover);
                    Pair(Item+new V(-25,b*3),Item+new V(25,-b*3),Palm.Hold,Palm.Hold);
                }
                else
                {
                    Pair(new(-31-27*shock,25-42*shock),new(34+27*shock,25-47*shock),Palm.Open,Palm.Open);
                    WristL=-30*shock;WristR=30*shock;
                }
                if(p=="alarm")
                {
                    var rest=Gate(.014,.163,.241,.364);
                    var ring=Gate(.504,.655,.76,.919);
                    L=L.To(new V(-9,17),rest);R=R.To(new V(9,18),rest);
                    R=R.To(new V(61,43+4*c),ring);
                    L=L.To(Mouth+new V(-19,10+4*b),ring);
                    if(rest>.2 || ring>.2){HandL=Palm.Fist;HandR=rest>.2?Palm.Cup:Palm.Press;}
                    Bend(8*ring,5*rest,-14*rest+9*ring);
                }
                Mood(-recover*.62,.91*shock,.47*recover);Look=new V(.9*shock,-.75*shock);
                Close=Max(Close,p=="alarm"?Gate(.01,.155,.253,.385):.54*recover);
                Part=shock;Step=recover;break;
            case "mirror":
                Bend(-9*lift,7*hold,-7*hold);
                Pair(Mouth+new V(-32,11+3*s),Mouth+new V(32,11-3*s),Palm.Cup,Palm.Cup,hold);
                Look=new V(-w,.4*w);Mood(.52*w,.15*hit,hold);
                Close=Max(Close,lift);Squint=Close;break;
            case "heart":
                double hug=Gate(.216,.436,.63,.871);
                Bend(4*s*w,4*hug,10*s*w);
                Pair(new(-56+41*hug,13+9*hug),new(56-41*hug,11+9*hug),Palm.Cup,Palm.Cup);
                Item=new(0,22);Part=hug;
                Mood(.96*w,.44*hit,.8*w);Close=hug;Squint=Close;break;
            case "notes":case "flute":case "bubbles":case "brush":case "balloon":
                Breathe();break;
            case "knock":case "car":case "top":case "board":case "cloth":case "snowman":
                Tabletop();break;
            case "seat":case "ghost":case "horse":
                double rocking=Sin(Phase*2-.2);
                Sit(9*w);Root+=new V(17*rocking,-16*rocking*rocking);
                StepFeet(4*c,8*b);Bend(-8*rocking,-3*w,-8*rocking);Air=-8*rocking;
                if(p=="seat")Pair(new(-52,1-4*s),new(52,1+4*s),Palm.Hold,Palm.Hold);
                if(p=="horse")Pair(new(-33,22+6*b),new(27,16+6*b),Palm.Hold,Palm.Hold);
                if(p=="ghost")Pair(new(-50,2+17*b),new(50,2-17*b),Palm.Press,Palm.Press);
                Turn=rocking*9;Item=new(0,60+5*b);Mood(.8*w,.47*w,.43*w);break;
            case "fan":case "cards":case "splash":
                bool flip=p=="cards",splash=p=="splash";
                V anchor=new(44+10*b,17-9*c);
                if(flip)anchor=new(37,21-26*hit);
                if(splash)anchor=new(43,22+26*b);
                Pair(new(-32,26+(splash?-26*b:0)),anchor,splash?Palm.Open:Palm.Hold,splash?Palm.Open:Palm.Hold);
                Turn=flip?16*s:b*31+29;Part=turn;
                Bend(-7*lift,3*b*w,-6*w);Air=-9*b;
                Mood(.75*w,.37*late,.33*w);Close=Max(Close,splash?late:0);Squint=Close;break;
            case "kite":case "dove":case "lantern":case "boat":
                Send();break;
            case "balls":
                double toss=Sin(6*PI*Span);
                Pair(new(-54+9*c,14-15*toss),new(54+9*c,14+15*toss),Palm.Cup,Palm.Cup);
                Look=new V(.9*c*w,-.8*w);Bend(5*c,-4*w,3*toss);
                Smile=.66*w;Part=Span;break;
            case "fireworks":
                double flare=Pulse(.329,.121)+Pulse(.645,.135);
                double recoil=Pulse(.381,.119)+Pulse(.68,.14);
                Sit(7*recoil);
                Bend(-8*b*w,-7*w+6*recoil,6*c*w);
                Look=new V(-.9*b,-w);
                Pair(new(-46-15*flare,9-25*flare),new(46+15*flare,9-25*flare),Palm.Open,Palm.Open,w);
                WristL=-28*flare;WristR=28*flare;
                Mood(.71*w,.73*flare,.66*recoil);
                Close=.8*recoil;Squint=Close;break;
            case "daisies":
                double pick=Gate(.13,.26,.34,.54);
                double sniff=Gate(.35,.56,.73,.92);
                Sit(17*pick);
                Bend(9*pick+6*sniff,5*pick+3*sniff,9*pick-10*sniff);
                Pair(new(-35,23-12*pick),new V(52,47).To(Mouth+new V(10,18),sniff),Palm.Rest,Palm.Hold);
                Look=new V(.78*w,pick+.52*sniff);
                Item=R+new V(7,-11);
                Step=Gate(.251,.347,.78,.929);Turn=12*s;
                Close=.93*sniff;Squint=Close;Mood(.86*sniff,0,.64*sniff);break;
            case "moon":case "butterfly":
                double follow=Sin(Phase*1.06-.7)*w;
                bool chase=p=="butterfly";
                Bend(10*follow,-8*w,8*follow);
                Pair(chase?new(-32,28):new(-9,16),chase?new(60,-8+18*s):new(9,16),Palm.Fist,chase?Palm.Point:Palm.Fist);
                Item=chase?R+new V(31+12*c,-44+20*b):new V(95,-115);
                Look=new V(chase?w:follow,-w);Mood(.54*w,.41*late,.31*w);break;
            case "empty":case "coins":case "purse":case "count":case "jar":
                Cash();break;
            case "sprout":case "gift":case "envelope":case "keys":case "fabric":case "thread":case "pumpkin":
                Take();break;
            case "wave":case "ripple":Surf(p=="wave");break;
            case "falling":case "shuttle":
                double hop=Gate(.21,.395,.493,.698);
                double land=Pulse(.73,.11);
                Sit(11*(land+Pulse(.172,.095)));
                Root+=new V(3*b,-25*hop);Bend(5*s,6*land,-7*hop);
                if(p=="shuttle")
                {
                    FootR=new(16*hop,-7*hop);FootL=new(-5*hop,0);
                    Item=new(48+9*s,87-88*Act.Bump(turn)-12*hop);
                    Pair(new(-54,19+7*b),new(54,-3-10*b),Palm.Fist,Palm.Open);
                }
                else
                {
                    Pair(new(-50-8*hop,22-44*hop),new(50+8*hop,14-52*hop),Palm.Open,Palm.Open);
                    Item=R+new V(19,-13-87*(1-Range(.094,.43)));
                    StepFeet(6*s,5*b);
                }
                Part=hop;Step=land;Mood(.77*w,.64*hop,.5*w);
                Close=Max(Close,land);Squint=Close;break;
            case "leaves":
                double collect=Gate(.07,.242,.33,.552);
                var throwUp=Gate(.322,.526,.616,.851);
                Sit(18*collect);Root+=new V(0,-8*throwUp);
                Bend(5*s*w,6*collect-6*throwUp,-8*throwUp+6*collect);
                Pair(new(-36+17*collect-24*throwUp,27+18*collect-52*throwUp),new(36-17*collect+24*throwUp,27+18*collect-57*throwUp),
                    throwUp>.5?Palm.Open:Palm.Cup,throwUp>.5?Palm.Open:Palm.Cup);
                WristL=-29*throwUp;WristR=29*throwUp;
                Look=new V(.6*b,w-1.86*throwUp);
                Close=Pulse(.59,.162);Squint=Close;
                Part=Range(.431,.891);Step=Gate(.258,.341,.789,.905);
                Mood(.75*w,.52*throwUp,.38*w);break;
            case "pebbles":
                Sit(19*hold);Bend(8*s*hold,6*hold,-4*s);
                Pair(new(-27-11*s,43),new(34-14*late,43-29*late),Palm.Press,Palm.Hold);
                Look=new V(.6*b,w);Part=late;Mood(.32*w);break;
            case "petals":case "bell":
                double bow=p=="bell"?lift:hold;
                Sit(10*bow);Bend(-6*bow,11*bow,4*s*bow);
                Pair(new(-7,27),new(7,27),Palm.Hold,Palm.Hold);
                Close=bow;Mood(.55*bow,0,.44*bow);Item=(R+L)*.5;break;
            default:throw new InvalidDataException("未编排的动作："+Clip.Id);
        }
    }

    void Breathe()
    {
        string p=Clip.Prop;
        double e=Gate(.175,.312,.646,.828);
        double f=Gate(.09,.27,.737,.938);
        double s=Sin(Phase*2);
        var tune=p=="notes" || p=="flute";
        Bend(4*s*In,(tune?-3:2)*f,(tune?6*s:-3)*In);
        var origin=Mouth;
        switch(p)
        {
            case "notes":
                Pair(new(-9,18),new(55,3-22*s),Palm.Cup,Palm.Point);
                Mood(.78*In,(.4+.33*Beat)*e,.48*e);Close=e;Squint=.68*e;break;
            case "flute":
                Pair(origin+new V(1,10),origin+new V(44,15+2*Beat),Palm.Hold,Palm.Hold,f);
                Tool=origin;Tip=origin+new V(66,15);Close=e;Smile=.22;break;
            case "bubbles":
                Pair(new(-32,26),origin+new V(14+26*(1-e),19),Palm.Hold,Palm.Hold,f);
                Item=R+new V(-3,-17);Mood(.52*f,.35*e,.37*f);
                Look=new V(e,-.47*e);break;
            case "balloon":
                Pair(origin+new V(-8,9),origin+new V(12,12),Palm.Hold,Palm.Hold,f);
                Item=R;Mood(0,.42*e,.83*e);Look=new V(.8*e,.52*e);break;
            case "brush":
                Pair(new(-38,32),origin+new V(32+9*Beat,9+2*BeatX),Palm.Cup,Palm.Hold,f);
                Tool=R+new V(-32,-6);Look=new V(.4*Beat,.6*e);
                Mood(.62*f,.32*e,.26*f);Close=Max(Close,e*.27);break;
        }
        Part=e;Step=f;
    }

    void Tabletop()
    {
        string p=Clip.Prop;
        double motion=Gate(.13,.34,.69,.88);
        double press=(.5-.5*BeatX)*In;
        double strike=Pulse(.56,.165);
        Sit(6*motion);
        Item=new V(0,55-Dip);
        switch(p)
        {
            case "knock":
                Pair(new(-31,36),new(28,14+26*press),Palm.Press,Palm.Fist);
                Part=press;break;
            case "car":
                Item+=new V(36*Sin(Phase),0);
                Pair(new(-38,34),Item+new V(7,-23),Palm.Fist,Palm.Press);
                Part=Side;break;
            case "board":
                Pair(new(-36,31),new V(43,18).To(Item+new V(-5,-12),strike),Palm.Fist,Palm.Press);
                Part=Range(.516,.601);break;
            case "cloth":
                Pair(new(-38,41),new(9+33*Beat,39+5*BeatX),Palm.Press,Palm.Press);
                Tool=R+new V(0,6);Speak=(.25+.24*sine())*In;break;
            case "top":
                Pair(new(-31,33),new(9+42*Range(.32,.56),17-24*strike),Palm.Fist,Palm.Hold);
                Part=Range(.32,.56);break;
            case "snowman":
                Item=new(19*Side,51);
                Pair(Item+new V(-24,-9-8*Beat),Item+new V(24,-9+8*Beat),Palm.Open,Palm.Open);
                Turn=100*Side;Part=Round;break;
        }
        Look=new V(.69*Beat*In,.84*In);
        Bend(7*Beat*In,4*In+2*press,3*Side*In);
        Smile=.53*motion;
        double sine()=>Sin(Phase*5);
    }

    void Send()
    {
        double reach=Gate(.083,.352,.65,.904);
        double release=Range(.365,.789);
        Part=release;Step=reach;
        if(Clip.Prop=="kite")
        {
            double pull=Sin(3*Phase+.74);
            Sit(3*reach*(1+pull));Bend(6*Side*reach,-4*reach,-6*reach+3*pull);
            Pair(new(-9-7*pull,20+7*pull),new(46-12*pull,-10+17*pull),Palm.Hold,Palm.Hold,reach);
            WristR=-24*reach;WristL=18*reach;
            Item=new V(103+14*Side,-84+19*Sin(Phase-.5)+7*pull);
            StepFeet(11*reach,6*reach*Side);
            Look=new V(reach,-reach);Mood(.7*reach,.42*Pulse(.69,.09));
        }
        else if(Clip.Prop=="dove")
        {
            double cast=Gate(.297,.47,.603,.816);
            Bend(-7*reach+16*cast,-6*release*reach,7*reach-13*cast);
            Pair(new(-20-17*cast,21-3*cast),new(8+57*cast,9-18*cast),Palm.Cup,cast>.69?Palm.Open:Palm.Hold,reach);
            WristR=44*cast;Item=(R+new V(0,-8)).To(new(109,-111),release);
            Item+=new V(16*Bump(release),24*Bump(release));
            FootL=new(-7*cast,-6*cast);
            Look=new V(reach,-reach*release);Mood(.8*reach,.36*cast,.21*cast);
        }
        else if(Clip.Prop=="lantern")
        {
            double raise=Gate(.153,.416,.581,.839);
            double side=19+25*release;
            Sit(-5*raise);Bend(4*raise,-5*raise,4*Side);
            Pair(new(-side,36-31*raise),new(side,36-31*raise),Palm.Cup,Palm.Cup,reach);
            Item=new V(0,32-39*raise).To(new(94,-108),release)+new V(49*Bump(release),54*Bump(release));
            Look=new V(release*reach,-raise);Mood(.59*reach,.31*raise,.51*raise);
        }
        else
        {
            Sit(15*reach);Bend(8*reach,7*reach,7*reach);
            Pair(new V(-15+11*release,49),new V(23+22*release,52),Palm.Cup,Palm.Open,reach);
            Item=new V(22+73*release,59+5*Beat);
            Look=new V(In,In);Mood(.62*In,.29*reach,.38*In);
        }
    }

    void Pirouette()
    {
        var beat=Range(.139,.812);
        var sweep=Sin(Tau*beat);
        var cross=Bump(beat);
        var tuck=Gate(.245,.472,.557,.761);
        var land=Pulse(.786,.123);
        Sit(7*Pulse(.118,.092)+9*land);
        Root+=new V(13*sweep,-13*cross);
        Yaw=12*sweep;Curl=11*Sin(Tau*beat-.36)*In;Air=-7*sweep;
        Bend(6*sweep,-5*cross,11*sweep-6*land);
        Look=new V(-sweep,.7*land);
        FootL=new(8*tuck,-14*tuck);
        FootR=new(-6*tuck,0);
        Pair(new(-61+48*tuck,4-25*sweep+12*tuck),new(61-49*tuck,4+25*sweep+12*tuck),
            tuck>.66?Palm.Cup:Palm.Open,tuck>.66?Palm.Cup:Palm.Open);
        WristL=-36+32*sweep;WristR=36+32*sweep;
        Step=beat;Part=cross;Close=tuck;Squint=tuck;
        Mood(.91*In,.49*cross,.44*cross);
    }

    void Surf(bool wave)
    {
        double surf=Sin(Phase*2+.23),hop=Gate(.195,.352,.458,.601);
        double splash=Pulse(.61,.168);
        double balance=wave?Side:surf;
        Sit((wave?6:12)*splash+6*Pulse(.146,.092));
        Root+=new V((wave?11:3)*balance,(wave?-9:-21)*hop);
        StepFeet(10*balance,11*balance);
        if(!wave)FootR+=new V(12*hop,-8*hop);
        Bend(7*balance,6*splash,-9*balance);
        Look=new V(.68*Side,(wave?.47:1)*In);
        if(wave)Pair(new(-59,-5+19*Side),new(59,-5-19*Side),Palm.Open,Palm.Open);
        else Pair(new(-33-20*hop,21-25*hop),new(34+17*hop,24-32*hop),Palm.Fist,Palm.Fist);
        WristL=-28*In;WristR=28*In;
        Part=hop;Step=splash;
        Close=wave?.72*splash:splash;Squint=Close;
        Mood(.67*In,.59*hop,.36*splash);
    }

    void Cash()
    {
        string p=Clip.Prop;
        double count=PhaseOf(Span*2.999),lift=Act.Bump(count);
        double f=Gate(.14,.29,.721,.94);
        double done=Range(.43,.56);
        Item=new(-14,25);
        switch(p)
        {
            case "empty":
                Pair(new(-54,15),new(53,15),Palm.Cup,Palm.Cup);
                Bend(-5*In,8*In,-8*In);WristL=-37*In;WristR=37*In;
                Close=f;Mood(-.66*In,.21*In);return;
            case "purse":
                Pair(new(-32,25),new(-5+34*lift,19-27*lift),Palm.Hold,Palm.Hold);
                Part=lift;break;
            case "coins":
                Pair(new(-18,15),Mouth+new V(17,15),Palm.Cup,Palm.Point);
                Item=L;Part=f;break;
            case "count":
                Pair(new(-31,26),new(-11+44*lift*lift,24-15*lift),Palm.Cup,Palm.Hold);
                Part=lift;Step=Floor(Span*2.999);break;
            case "jar":
                Item=new(0,34);
                Pair(new(-23,27),new(24-20*f,19-25*f),Palm.Cup,Palm.Hold);
                Part=done;break;
        }
        Bend(5*Beat*In,5*f,3*Side);
        Look=new V(.68*Beat*In,.78*In);
        Mood(p=="coins"?-.47*f:.64*f,0,.34*f);
    }

    void Take()
    {
        double open=Range(.318,.574),show=Gate(.22,.46,.694,.876);
        Part=open;Step=show;
        Item=new V(0,28-7*show);
        switch(Clip.Prop)
        {
            case "gift":
                Pair(new(-25,25),new(25+8*open,11-27*show),Palm.Hold,Palm.Hold);break;
            case "sprout":
                Pair(new(-14,25),new(14,25),Palm.Cup,Palm.Cup);break;
            case "keys":
                Pair(new(-27,28),new(39+10*Beat,18-27*show),Palm.Fist,Palm.Hold);
                Item=R;Turn=38*Beat;break;
            case "envelope":
                Pair(new(-15,22),new(17,18-10*show),Palm.Cup,Palm.Hold);break;
            case "fabric":
                Pair(new(-47-7*show,14+12*Beat),new(47+7*show,14-12*Beat),Palm.Cup,Palm.Cup);break;
            case "thread":
                Pair(new(-14-20*show,18),new(15+26*show,17+5*Beat),Palm.Hold,Palm.Hold);break;
            case "pumpkin":
                Pair(new(-33,27),new(33,24),Palm.Cup,Palm.Cup);
                Item+=new V(0,6*Beat);break;
        }
        Look=new V(.42*Side*In,.62*In);Bend(3*Beat*In,(4-7*show)*In,4*Side);
        Mood(.73*In,.53*show,.49*In);
    }
}
