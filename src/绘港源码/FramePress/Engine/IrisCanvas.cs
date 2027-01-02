using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Rig
{
    enum SilkPart { Head,Hair,Tail,Skirt,Leg,Drape,Marine,Fluke }

    // 只在眉眼之间做眼睑动画。刘海、脸颊、鼻子和嘴的位置不随眨眼缩放。
    static uint IrisEyes(IrisTile tex,double x,double y,Act a)
    {
        if(y>=969&&y<1009&&x>578&&x<682)
        {
            double mouth=Ease(970,980,y)*(1-Ease(998,1007,y))*(1-Ease(35,50,Abs(x-630)));
            return Lerp(tex.At(x,y),tex.At(x,965+(y-976)*.22),mouth);
        }
        double d=Abs(x-629);
        if(y<730||y>940||d<49||d>326)return tex.At(x,y);
        double moveX=13.1*Clamp(a.Look.X,-1.05,1.05),moveY=9.7*Clamp(a.Look.Y,-1,1);
        double mx=1-Ease(48,91,Abs(d-147));
        double my=1-Ease(31,70,Abs(y-858));
        double bx=x-moveX*mx*my,by=y-moveY*mx*my;
        uint open=tex.At(bx,by);
        double blink=Max(a.Close,x>629?a.Wink:0);
        if(blink<.011)return open;
        double top=744+1.13*Max(0,124-d)+.51*Max(0,d-200);
        double low=929-.18*Max(0,115-d)-.61*Max(0,d-206);
        double w=Ease(57,87,d)*(1-Ease(267,312,d))*Ease(top-2,top+6,y)*(1-Ease(low-2,low+7,y));
        if(w<.001)return open;
        double cheek=Ease(127,286,d);
        uint skin=Lerp(0xffffe5df,0xffffbaac,.58*cheek+.16*Ease(851,929,y));
        double happiness=Max(a.Squint,x>629?a.Wink:0);
        double arc=Cos(.0167*(d-162));
        double lid=865+14.3*arc-(33*arc+3)*happiness;
        double gap=1-blink;
        double sy=lid+(y-lid)/Max(.018,gap);
        double visible=Ease(top-1,top+6,sy)*(1-Ease(low-6,low,sy))*Ease(.054,.27,gap);
        uint c=skin;
        if(visible>.003)
        {
            double m=mx*(1-Ease(31,70,Abs(sy-858)));
            c=Lerp(skin,tex.At(x-moveX*m,sy-moveY*m),visible);
        }
        double line=(1-Ease(5.2,9.5,Abs(y-lid)))*Ease(.52,.93,blink)*Ease(80,110,d)*(1-Ease(223,251,d));
        double lash=(1-Ease(3.8,7.3,Abs(y-lid+.38*(d-226))))*Ease(216,228,d)*(1-Ease(245,257,d))*Ease(.69,.94,blink);
        c=Lerp(c,0xff47192e,Max(line,lash));
        return Lerp(open,c,w*Ease(0,.135,blink));
    }

    // 各层都从原图反向取样；上半身只作刚性运动，发梢、袖摆和耳尖在各自轴上轻摆。
    void IrisLayer(Act a,IrisTile piece,SilkPart part,V anchor,V location,double scaleX,double scaleY,double angle,int side=0,double opacity=1)
    {
        int mix=(int)Round(Clamp(opacity,0,1)*256);
        if(mix==0)return;
        var pivot=a.World(location);
        var (s,c)=SinCos(angle*PI/180);
        var region=piece.Region;
        double x0=(region.Left-anchor.X)*scaleX,y0=(region.Top-anchor.Y)*scaleY;
        double x1=(region.Right-anchor.X)*scaleX,y1=(region.Bottom-anchor.Y)*scaleY;
        double hw=Abs((x1-x0)*c)*.5+Abs((y1-y0)*s)*.5;
        double hh=Abs((x1-x0)*s)*.5+Abs((y1-y0)*c)*.5;
        double px=(x0+x1)*.5*c-(y0+y1)*.5*s+pivot.X;
        double py=(x0+x1)*.5*s+(y0+y1)*.5*c+pivot.Y;
        double extra=part switch{SilkPart.Marine=>16,SilkPart.Fluke=>17,SilkPart.Head=>11,SilkPart.Hair=>13,SilkPart.Skirt=>6,SilkPart.Tail=>14,SilkPart.Drape=>8,_=>3};
        int left=Max(0,(int)Floor((px-hw-extra)*Z)),right=Min(Hi,(int)Ceiling((px+hw+extra)*Z));
        int top=Max(0,(int)Floor((py-hh-extra)*Z)),bottom=Min(Hi,(int)Ceiling((py+hh+extra)*Z));
        double du=c/(Z*scaleX),dv=-s/(Z*scaleY);
        double t=a.Phase;
        double wind=.27*a.Air-.113*a.Head.X+1.34*Sin(t-.78);
        double flick=12*Sin(t*2-.7)-1.47*a.Angle;
        for(int j=top;j<bottom;j++)
        {
            double dx=(left+.5)/Z-pivot.X,dy=(j+.5)/Z-pivot.Y;
            double x=anchor.X+(dx*c+dy*s)/scaleX,y=anchor.Y+(dy*c-dx*s)/scaleY;
            int dst=j*Hi+left;
            double stream=0,flutter=0;
            if(part==SilkPart.Hair)
            {
                double strength=Ease(216,996,y);
                stream=(wind*1.17+1.72*Sin(t*2-.0056*y))*(strength/scaleX);
                flutter=8.8*strength;
            }
            if(part==SilkPart.Drape)stream=Ease(93,1090,y)*(1.04*wind+2.46*Sin(t*2-y*.0034+side*.52))/scaleX;
            if(part==SilkPart.Skirt)stream=Ease(331,767,y)*(.33*a.Curl+.42*wind+.88*Sin(t+.006*y))/scaleX;
            for(int i=left;i<right;i++,x+=du,y+=dv,dst++)
            {
                double u=x,v=y;
                switch(part)
                {
                    case SilkPart.Marine:
                        MarineTufts(x,y,t,flick,a,ref u,ref v);
                        break;
                    case SilkPart.Fluke:
                        double reach=Ease(184,725,x);
                        double hinge=reach*(.041*Sin(2*t-.81)+.096*a.TailSwing);
                        double tip=(1-Ease(1199,1447,y))*reach;
                        u+=(y-1254)*hinge+21*tip*Sin(t*2-.47);
                        v-=(x-655)*hinge+reach*(24*Sin(t*1.0-(x-344)*.004)+17*a.TailSwing);
                        break;
                    case SilkPart.Head:
                        if(y<557)
                        {
                            double sign=x<629?-1:1,xx=x-629;
                            double extent=Ease(142,337,Abs(xx))*(1-Ease(202,507,y));
                            double fold=(sign<0?a.EarLeft:a.EarRight)*extent;
                            u+=sign*(y-478)*fold;
                            v-=sign*(xx-sign*338)*fold;
                            u-=flick*(1-Ease(33,261,y))*(1-Ease(154,240,Abs(xx)));
                        }
                        else if(y>1002)u-=Ease(1002,1223,y)*(.7*flick+6.0*Sin(t+.013*x));
                        break;
                    case SilkPart.Hair:
                        u-=stream;
                        v-=flutter*Sin(t+.007*x);
                        break;
                    case SilkPart.Tail:
                        double h=Clamp((941-x)/882,0,1);
                        v-=h*(48*Sin(t*2-4.15*h)+24*a.TailSwing+112*h*h*h-59*Sin(h*PI));
                        u+=h*h*(29*Cos(t-.3)+26*Sin(t*2-2*h));
                        break;
                    case SilkPart.Skirt:
                        u-=stream;
                        v-=Ease(416,741,y)*(4.87*Sin(.0093*x+t)+(.96*a.Curl+.54*wind)*(x-512)*.0074);
                        break;
                    case SilkPart.Drape:u-=stream;break;
                }
                uint p=part==SilkPart.Head&&v>730&&v<1011?IrisEyes(piece,u,v,a):part==SilkPart.Marine&&v>680&&v<952?MarineEyes(piece,u,v,a):piece.At(u,v);
                if(p==0)continue;
                if(mix<256)p=Blend(0,p,(uint)mix);
                uint alpha=p>>24;
                int previous=composite![dst];
                composite[dst]=alpha==255||previous==0?(int)p:(int)(p+Blend((uint)previous,0,alpha+(alpha>>7)));
            }
        }
    }

    void IrisFoot(Act a,int side)
    {
        var sheet=a.Doll.Iris!;
        bool left=side<0;
        V toe=left?a.FootL:a.FootR;
        double lifted=left?0:a.BentKnee;
        double x=side*12.8+.34*a.Curl+.35*toe.X-(left?1.7:7.3)*a.BentKnee;
        double rise=Min(0,toe.Y)*.82-17.1*lifted;
        double angle=-side*2.61-toe.X*.19-22.2*lifted+.23*a.Curl;
        double legY=105.6+rise-.80*a.Dip;
        if(a.Clip.Prop is "tracks" or "run" or "trip" or "birds")
        {
            double stride=a.Phase*(a.Clip.Prop=="trip"?3:a.Clip.Beats);
            double enter=a.Gate(0,.093,.904,1);
            double pick=Max(0,-side*Cos(stride+.32))*enter;
            double jog=a.Clip.Prop=="run"?1:.64;
            angle+=side*(4.38*Sin(stride)*enter+14.67*jog*pick);
            legY=105.6-.8*a.Dip-Min(0,a.Root.Y)*.55-20*jog*pick;
            x+=side*(1.26*Sin(stride)*enter+1.3*pick);
        }
        if(a.Clip.Prop is "ribbon" or "orbit")
        {
            double beat=Sin(a.Phase*2-.4)*a.In;
            double tap=Max(0,side*beat);
            legY-=10.6*tap;
            x+=7.12*beat-side*5.3*tap;
            angle+=8.35*beat+side*12.8*tap;
        }
        if(a.Clip.Prop=="horse")
        {
            x-=3.72*a.In;
            legY-=5.48*a.In;
            angle+=(a.Turn*.91-6.5)*a.In;
        }
        IrisLayer(a,left?sheet.LegL:sheet.LegR,SilkPart.Leg,new V(left?336:684,1050),new V(x,legY),.15,.149,angle);
    }

    void IrisRibbon(Act a,int d,double front=1)
    {
        var (_,_,_,hem)=a.IrisArm(d);
        double along=Clamp((Abs(hem.X)-18)/29,0,1);
        double raise=1-Ease(7,44,hem.Y);
        double floaty=Sin(a.Phase-.76+d*.71);
        double swing=13.4+4.09*floaty+1.21*a.Air*d+raise*(3.8-7.6*along);
        double shift=.62+.38*along;
        double gather=a.Clip.Prop is "desk" or "screen" or "memo" or "ledger" or "scroll" or "board"?1-.17*a.Gate(0,.19,.82,1):1;
        double fall=(.73+.27*shift)*gather;
        IrisLayer(a,a.Doll.Iris!.Silk,SilkPart.Drape,new(395,94),hem,-d*(.104+.009*raise),(.09+.018*raise)*fall,-d*(swing+5.6*(1-along)),d,front);
    }

    // 先落后发和尾巴；招手时袖口展开，做事时袖摆自然收在裙侧。
    internal Bitmap IrisHi(Act a,bool solo)
    {
        var sheet=a.Doll.Iris!;
        composite??=new int[Hi*Hi];
        Array.Clear(composite);
        if(sheet.Ocean)MarineLayers(a);
        else
        {
            double floatY=-.65*a.Dip;
            double tailTurn=-26.3+8.35*a.TailSwing+2.48*Cos(a.Phase-.75);
            if(a.Clip.Prop=="bed")tailTurn-=6.7*a.In;
            IrisLayer(a,sheet.Hair,SilkPart.Hair,new(512,492),new V(a.Head.X*.76,6+a.Head.Y*.69),.197,.168,.38*a.Angle);
            IrisLayer(a,sheet.Tail,SilkPart.Tail,new(934,1271),new V(31,74+floatY),.124,.155,tailTurn);
            IrisFoot(a,-1);IrisFoot(a,1);
            bool swept=a.Clip.Prop is "none" or "look" or "greeting" or "butterfly" or "goodbye" or "wind" or "seat" or "confetti" or "orbit" or "ribbon";
            double front=swept?1:1-a.Gate(0,.143,.867,1);
            if(front<.999){IrisRibbon(a,-1);IrisRibbon(a,1);}
            IrisLayer(a,sheet.Skirt,SilkPart.Skirt,new(512,76),a.Bodice,.149,.148*a.BodiceHeight,a.BodiceTilt);
            if(front>.001){IrisRibbon(a,-1,front);IrisRibbon(a,1,front);}
            IrisLayer(a,sheet.Head,SilkPart.Head,new(629,1110),a.Head,.119,.119,a.Angle);
        }
        var hi=Portrait.BitmapOf(Hi,Hi);
        Portrait.Write(hi,composite);
        using var g=Graphics.FromImage(hi);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.CompositingQuality=CompositingQuality.HighQuality;
        var pivot=a.World(default);
        g.TranslateTransform((float)pivot.X*Z,(float)pivot.Y*Z);
        g.ScaleTransform(Z,Z);
        var cel=new Cel(g,a);
        cel.ComposeBook(solo);
        if(!solo){if(sheet.Ocean)cel.SeaLight();else cel.SkyLight();}
        return hi;
    }

    Bitmap IrisFrame(Act a,bool solo)
    {
        using var hi=IrisHi(a,solo);
        var result=Portrait.BitmapOf(N,N);
        using var g=Graphics.FromImage(result);
        g.CompositingMode=CompositingMode.SourceCopy;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(hi,new Rectangle(0,0,N,N),new Rectangle(0,0,Hi,Hi),GraphicsUnit.Pixel);
        return result;
    }
}
