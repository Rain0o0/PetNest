using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Rig
{
    // 眼睑蒙版绕过刘海末端；眨眼以及视线只在眼窝中变化。
    static uint MarineEyes(IrisTile tex,double x,double y,Act a)
    {
        double d=Abs(x-631);
        if(y>892&&y<950&&d<57)
        {
            double alpha=Ease(896,910,y)*(1-Ease(932,947,y))*(1-Ease(39,56,d));
            return Lerp(tex.At(x,y),tex.At(x,896+(y-901)*.27),alpha);
        }
        if(y<683||y>878||d<48||d>306)return tex.At(x,y);
        double mx=1-Ease(44,82,Abs(d-140));
        double dx=13.21*Clamp(a.Look.X,-1,1)*mx,dy=8.94*Clamp(a.Look.Y,-1,1)*mx;
        double motion=1-Ease(35,64,Abs(y-789));
        uint open=tex.At(x-dx*motion,y-dy*motion);
        double shut=Max(a.Close,x>631?a.Wink:0);
        if(shut<.008)return open;
        double top=695+.807*Max(0,129-d)+.84*Max(0,d-197);
        double bottom=853-.32*Max(0,97-d)-.43*Max(0,d-193);
        double mask=Ease(56,81,d)*(1-Ease(246,280,d))*Ease(top-4,top+6,y)*(1-Ease(bottom+1,bottom+10,y));
        if(mask<.001)return open;
        double soft=Max(a.Squint,x>631?a.Wink:0);
        double arc=Cos(.0178*(d-153));
        double lid=794+(19.83-38.5*soft)*arc+6.13*shut;
        double gap=1-shut;
        double sy=lid+(y-lid)/Max(.018,gap);
        double visible=Ease(top-3,top+6,sy)*(1-Ease(bottom-5,bottom+2,sy))*Ease(.047,.253,gap);
        uint c=Lerp(0xffffe9e3,0xffffbaad,.247*Ease(784,853,y)+.24*Ease(149,275,d));
        if(visible>.001)
        {
            double z=1-Ease(35,64,Abs(sy-789));
            c=Lerp(c,tex.At(x-dx*z,sy-dy*z),visible);
        }
        double line=(1-Ease(5,9.4,Abs(y-lid)))*Ease(.54,.928,shut)*Ease(72,99,d)*(1-Ease(217,242,d));
        double lash=(1-Ease(2.5,6.7,Abs(y-lid+.52*(d-217))))*Ease(.67,.94,shut)*Ease(207,224,d)*(1-Ease(239,251,d));
        c=Lerp(c,0xff2b1b32,Max(line,lash));
        return Lerp(open,c,mask*Ease(0,.109,shut));
    }

    // 鳍从发侧根部摆动；头顶翘发、鬓角和头带使用不同活动范围。
    static void MarineTufts(double x,double y,double t,double flick,Act a,ref double u,ref double v)
    {
        double dist=Abs(x-631);
        if(y<298)u-=flick*3.39*(1-Ease(75,284,y))*(1-Ease(236,536,x));
        else if(y>620&&dist>335&&y<1012)
        {
            double side=x<631?-1:1;
            double tilt=(side<0?a.EarLeft:a.EarRight)*Ease(335,464,dist)*Ease(621,751,y);
            u-=side*(y-805)*tilt;
            v+=(dist-341)*tilt;
        }
        else if(y>995)
        {
            double lag=Ease(1000,1232,y);
            u-=lag*(.63*flick+8.24*Sin(t+x*.005));
            v+=lag*5.17*Sin(t*2+x*.005);
        }
    }

    // 每侧以膝为轴抬脚，裙摆自然覆盖大腿；晃动时鞋面保持原有长宽比。
    void MarineFoot(Act a,int d)
    {
        var sheet=a.Doll.Iris!;
        V toe=d<0?a.FootL:a.FootR;
        double x=d*12.87+.25*a.Curl+.36*toe.X;
        double y=114.5-.8*a.Dip+Min(0,toe.Y)*.82;
        double angle=d*1.55-toe.X*.20+.19*a.Curl;
        if(a.Clip.Prop is "tracks" or "run" or "trip" or "birds")
        {
            double stride=a.Phase*(a.Clip.Prop=="trip"?3:a.Clip.Beats);
            double enter=a.Gate(0,.093,.904,1);
            double pick=Max(0,-d*Cos(stride+.32))*enter;
            double jog=a.Clip.Prop=="run"?1:.64;
            angle-=d*(5.78*Sin(stride)*enter+15.67*jog*pick);
            y=114.5-.8*a.Dip-Min(0,a.Root.Y)*.55-18*jog*pick;
            x+=d*(1.13*Sin(stride)*enter+1.9*pick);
        }
        if(a.Clip.Prop is "orbit" or "ribbon" or "wind")
        {
            double beat=Sin(a.Phase*2-.4)*a.In;
            double tap=Max(0,d*beat);
            angle-=d*11.5*tap+beat*4.8;x+=4.2*beat;y-=12.44*tap;
        }
        if(a.Clip.Prop=="horse"){x-=2.19*a.In;y-=4.01*a.In;angle+=(a.Turn*.91-6.5)*a.In;}
        IrisLayer(a,d<0?sheet.LegL:sheet.LegR,SilkPart.Leg,new V(d<0?319:701,1138),new V(x,y),.154,.154,angle);
    }

    void MarineLayers(Act a)
    {
        var sheet=a.Doll.Iris!;
        double lift=9.42+.28*a.Angle+7.53*a.TailSwing;
        IrisLayer(a,sheet.Hair,SilkPart.Hair,new(512,435),new V(a.Head.X*.78,1.2+a.Head.Y*.71),.181,.17,.52*a.Angle);
        IrisLayer(a,sheet.Tail,SilkPart.Fluke,new(168,1399),new V(5.71,87-.65*a.Dip),.149,.159,lift);
        MarineFoot(a,-1);MarineFoot(a,1);
        IrisLayer(a,sheet.Skirt,SilkPart.Skirt,new(512,52),a.Bodice,.137,.127*a.BodiceHeight,a.BodiceTilt);
        IrisLayer(a,sheet.Head,SilkPart.Marine,new(631,1027),a.Head,.127,.127,a.Angle);
    }
}
