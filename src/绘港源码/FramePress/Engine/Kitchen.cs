using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Act
{
    // 手、食物和餐具共用取食轨迹。热食先吹凉，面条从碗里提起，零食由指尖捏取。
    void Meal()
    {
        string food=Clip.Prop;
        var hold=Gate(.053,.192,.818,.963);
        Size=Gate(.021,.152,.846,.985);
        if(food is "dumpling" or "rice" or "crab" or "leaf" or "melon")
        {
            Prepare(food,hold);
            return;
        }
        bool snack=food is "fruit" or "ice" or "toast" or "green" or "chrys" or "cake" or "cookie";
        bool fingers=food is "chips" or "letters";
        bool cool=food is "pot" or "porridge";
        bool longPull=food is "cake" or "noodles";
        int sign=food is "cake" or "green" or "cookie" or "riceballs" or "dinner" or "chips"?-1:1;
        double taste=food switch
        {
            "porridge"=>.581,"pot"=>.544,"riceballs"=>.48,"noodles"=>.501,"chips"=>.411,
            "ice"=>.394,"toast"=>.45,"cookie"=>.43,"cake"=>.455,"chrys"=>.574,_=>.474
        };
        double scoop=snack?0:Gate(.141,.235,.269,.36);
        double lift=Gate(.24,taste,taste+.047,longPull?.785:taste+.234);
        double bite=Gate(taste-.067,taste,taste+.052,taste+.122);
        double chew=Pulse(taste+.134,.061)+.79*Pulse(taste+.248,.062);
        double enjoy=Gate(taste+.055,taste+.139,.808,.93);
        double pull=longPull?Gate(taste+.043,taste+.147,.697,.82):0;
        double warm=cool?Gate(.292,.369,.42,taste-.024):0;
        double aside=Gate(.592,.697,.79,.924);
        double lean=food=="porridge"?9:food=="riceballs"?-8:food=="fruit"?-6:0;
        double gulp=food=="noodles"?6*pull:0;
        Sit(3*hold+3*scoop+gulp*.43);
        Bend(sign*(3*lift+5*scoop-5*pull)+lean*hold,6*scoop+3*lift+3*chew-4*enjoy-8*pull,
            sign*(-4*hold+7*lift+5*enjoy)-lean*hold);
        Look+=new V(sign*(.26*scoop+.34*lift),.85*hold-.49*bite);
        double startled=food=="cookie"?Gate(.563,.641,.772,.899):0;
        double burn=food=="pot"?Pulse(.709,.128):0;
        double melt=food=="ice"?Gate(.539,.673,.769,.895):0;
        double toss=food=="chips"?Pulse(.346,.101):0;
        Bend(7*melt-9*startled,-8*burn-4*toss,10*startled-8*melt-8*burn);
        Root+=new V(-7*startled,-13*startled-9*burn);
        Look+=new V(.97*startled-.5*melt,.61*melt-.99*startled-.76*toss);
        Item=new V(-sign*12,35-9*lift+2*chew);
        if(food=="noodles")Item+=new V(-9*hold,13*pull);
        if(food=="riceballs")Item+=new V(13*lift,-7*lift);
        if(cool)Item+=new V(-11*sign*warm,8*warm);
        if(fingers)Item+=new V(-sign*7*aside,12*aside);
        V support=Item+new V(-sign*(fingers?18:26),3);
        var lip=Mouth+new V(2*sign,2);
        var start=Item+new V(13*sign,-17+10*scoop);
        if(snack)start=new V(28*sign,13);
        if(food=="dinner")start+=new V(-13*Sin(3*Phase)*scoop,4*scoop);
        var spot=start.To(lip,lift)+new V(sign*9*Bump(lift),-5*Bump(lift));
        if(cool)spot=spot.To(lip+new V(14*sign,10),warm);
        if(food=="noodles")spot+=new V(21*Bump(lift),-12*Bump(lift));
        if(food=="letters")spot+=new V(14*Bump(lift),(Doll.Swim?2:-7)*Bump(lift));
        if(food=="chips")spot+=new V(-10*toss,-1*toss);
        if(food=="cake")spot+=new V(-13*pull,7*pull);
        if(food=="cookie")spot=spot.To(new V(-39,26),startled);
        var grip=spot+new V(sign*(22+9*lift),snack?18:3+6*lift);
        if(fingers)grip=spot+new V(sign*12,8);
        if(snack)
        {
            support=new V(-25*sign,27-7*lift);
            grip=spot+new V(sign*18,18);
            switch(food)
            {
                case "fruit":
                    support=spot+new V(10,32);grip+=new V(6,-2);
                    WristR=12*Beat*hold;
                    break;
                case "ice":
                    support=support.To(spot+new V(2,31),melt);
                    grip+=new V(4,-5*lift);
                    break;
                case "toast":
                    support=spot+new V(-9,16);grip=spot+new V(23,15);
                    WristL=-16*lift;WristR=21*lift;
                    break;
                case "green":
                    support=spot+new V(7,12);
                    grip=spot+new V(-16,11);
                    break;
                case "cake":
                    support=support.To(Mouth+new V(13,12),pull);
                    break;
                case "chrys":
                    support=new(-28,19+7*Side);grip=spot+new V(17,11);
                    break;
                case "cookie":
                    support=support.To(Mouth+new V(10,8),startled);
                    break;
            }
        }
        var off=fingers?Palm.Hold:Palm.Cup;
        var on=fingers?Palm.Fist:Palm.Hold;
        Pair(sign>0?support:grip,sign>0?grip:support,sign>0?off:on,sign>0?on:off,hold);
        Tool=sign>0?R:L;
        Tip=Tool+(spot-grip);
        Turn=sign;Step=lift;Part=Range(taste+.015,taste+.084);
        SideA=chew;SideB=bite;
        Close=Gate(taste+.035,taste+.113,taste+.205,taste+.278)*(1-startled);
        Squint=Close;
        Mood(.76*enjoy+.18*bite-.85*burn-.98*startled,
            .84*bite+.18*chew+.33*warm+.62*burn+.48*startled,.76*enjoy+.18*chew+.2*burn);
        Blink(.185,.032);
    }

    // 备餐中的合拢、拉开与放下分别驱动食物形状，不把餐具固定在舞台中央。
    void Prepare(string food,double hold)
    {
        double lean=Gate(.091,.293,.656,.855);
        double open=Range(.369,.638);
        double release=Gate(.612,.705,.837,.917);
        Item=new(0,48);
        Sit(5*lean);
        Bend(0,6*lean-5*release,-4*lean+6*release);
        Look=new V(.4*Side,.87*hold);
        Mood(.68*release,.19*release,.31*release);
        Blink(.785);Part=open;
        switch(food)
        {
            case "rice":
                double scoop=Range(.176,.51);
                double tap=Pulse(.598,.069)+.7*Pulse(.73,.065);
                Item=new(-18,43);
                var spoon=new V(33,27).To(new(-11,16),scoop)+new V(0,-13*Bump(scoop)+5*tap);
                Pair(Item+new V(-22,0),spoon+new V(26,-8),Palm.Cup,Palm.Hold,hold);
                Tip=R+new V(-26,8);Turn=23*tap;Part=Range(.538,.681);Step=Range(.63,.82);
                Look=new V((1-1.53*scoop)*hold,.72*hold);
                Bend(9*(1-2*scoop)*hold,2*tap,4*Side);
                break;
            case "crab":
                double tug=Pulse(.34,.079)+.67*Pulse(.455,.072);
                double split=Range(.486,.58);
                double ease=split-Range(.643,.836);
                Pair(new(-21-9*tug-20*ease,34-8*ease),new(21+9*tug+20*ease,34-9*ease),Palm.Hold,Palm.Hold,hold);
                Bend(-5*tug,3*tug-9*ease,9*ease);
                Part=split;Step=ease;Turn=tug;
                Close=Max(Close,tug);Speak=.69*ease;break;
            case "leaf":
                double peel=Range(.239,.462),second=Range(.427,.722);
                Pair(new(-11-30*peel,33-14*Bump(peel)),new(11+30*second,33-14*Bump(second)),Palm.Hold,Palm.Hold,hold);
                Look=new V((second-peel)*.84,.85*hold);
                Bend(8*(second-peel),2*Bump(peel),6*(second-peel));
                WristL=-26*peel*hold;WristR=26*second*hold;Part=peel;Step=second;
                break;
            case "melon":
                double down=Gate(.241,.468,.529,.67);
                double spread=Range(.533,.81);
                var slice=new V(19,7+27*down);
                Pair(new(-26-6*spread,37),slice,Palm.Hold,Palm.Hold,hold);
                Tip=R+new V(-21,1);Part=spread;Step=down;
                Bend(5*down,4*down,-6*down);
                WristR=-13*down;break;
            default:
                double press=Pow(Sin(PI*3*Span),2);
                double fold=Range(.188,.737);
                double x=13-5*press,y=27+7*press;
                Pair(new(-x+9*(fold-.5),y),new(x+9*(fold-.5),y),Palm.Press,Palm.Press,hold);
                Part=fold;Step=press;
                Bend(9*(fold-.5)*hold,3*press,4*press);
                break;
        }
    }
}
