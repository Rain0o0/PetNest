using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cel
{
    void Coin(V p,double size)
    {
        Place(p,t*32,size,()=>{
            Dot(default,9,9,gold,1.35);
            Dot(default,6,6,cream,1,rust);
            Star(default,5,rust);
        });
    }

    void Wallet()
    {
        if(key=="empty")
        {
            foreach(var hand in new[]{l,r})
                Place(hand+new V(0,8),16*beat,z,()=>Polygon(milk,1.4,new(-8,-3),new(6,-4),new(9,8),new(0,13),new(-9,6)));
            return;
        }
        if(key=="coins")
        {
            Coin(l+new V(0,-11),z);
            Coin(l+new V(-9,-8),z*.68);return;
        }
        if(key=="count")
        {
            for(int i=0;i<4-up;i++)
                Place(l+new V(-1,-7+2*i),i*8-9,z,()=>{
                    Box(default,29,15,2,leaf,1.25);
                    Dot(default,5,5,cream,.88);
                });
            Place(r+new V(0,-6),q*22-13,z,()=>{
                Box(default,29,15,1.2,leaf,1.4);
                Dot(default,5,5,cream,.94);
            });return;
        }
        Place(at,0,z,()=>{
            if(key=="jar")
            {
                Dot(new(0,0),25,19,Hex(0xffc4b6),1.6);
                Dot(new(16,5),9,6,rose,1.3);
                Dot(new(8,-3),2.1,2.8,shade);
                Dot(new(14,5),1.2,2,tea);Dot(new(18,5),1.2,2,tea);
                Line(new(-9,-14),new(4,-14),tea,2.64);
            }
            else
            {
                Box(default,43,31,10,red,1.64);
                Box(new(0,-13),38,6,2.5,tea,1.22);
                Dot(new(-3,-15),4,4,gold,1.22);Dot(new(4,-15),4,4,gold,1.22);
                Flower(new(1,3),.7,milk);
            }
        });
        if(key=="jar")Coin(r.To(at+new V(0,-14),q),z*(1-q));
        else Coin(r+new V(0,-6),q*z);
    }

    void Souvenir()
    {
        switch(key)
        {
            case "thread":
                Line(r+new V(-2,-16),r+new V(2,14),edge,2.65);
                Line(r+new V(-2,-16),r+new V(2,14),milk,1.32);
                Curve(l,l+new V(9,26-10*up),r+new V(-8,-3),r+new V(2,-13),red,2.34);break;
            case "fabric":
                var dir=(r-l).Normal;V tail=l+dir*17;
                Line(l,r,edge,21);Line(l,r,red,18);
                for(int i=0;i<6;i++)
                {
                    var pt=l.To(r,.18+i*.127);
                    Line(pt-dir.Perp*8,pt+dir.Perp*8,cream,3.23);
                }
                Curve(tail,tail+new V(0,24),tail+new V(21,22),tail+new V(9,41),red,14);
                break;
            case "gift":
                Place(at,0,z,()=>{
                    Box(default,54,33,4,red,1.6);
                    Box(default,9,33,1,cream,1);
                    Star(new(-14,-1),6,gold);Star(new(14,-3),4,cream);
                    Heart(new(0,-25*up),11*up,gold);
                });
                Place(r+new V(-21,-1),16*up,z,()=>{
                    Box(default,60,11,3,red,1.68);
                    for(int n=-1;n<=1;n+=2)Dot(new(n*7,-9),8,5,gold,1.3);
                    Box(new(0,-2),10,14,2,cream,1.04);
                });break;
            case "sprout":
                Place(at,0,z,()=>{
                    Polygon(tea,1.68,new(-14,-4),new(14,-4),new(10,16),new(-10,16));
                    Box(new(0,-3),31,7,3,rust,1.5);
                    Line(new(0,-5),new(0,-6-22*q),leaf,2.8);
                    Dot(new(6,-10-10*q),6*q,3*q,leaf,1);
                    Flower(new(0,-5-24*q),q*1.29,rose);
                });break;
            case "pumpkin":
                Place(at,0,z,()=>{
                    for(int n=-1;n<=1;n++)Dot(new(n*14,0),17,22,gold,1.6,tea);
                    for(int n=-1;n<=1;n+=2)Polygon(tea,0,new(n*17,-6),new(n*5,-3),new(n*10,-12));
                    Curve(new(-16,3),new(-10,13),new(9,13),new(16,3),tea,3.2);
                    Line(new(0,-20),new(3,-26),leaf,6);
                });break;
            case "envelope":
                Place(at,11*beat,z,()=>{
                    Box(default,33,44,3,red,1.66);
                    Polygon(Hex(0xb33e3b),1.2,new(-16,-20),new(0,-4),new(16,-20));
                    Coin(new(0,0),.8);
                });break;
        }
    }

    void Fly()
    {
        if(key=="kite")
        {
            Curve(r,r+new V(42,8),at+new V(-5,70),at,Alpha(milk,z),1.39);
            Place(at,22+13*beat,z,()=>{
                Polygon(cream,1.44,new(0,-18),new(21,0),new(0,28),new(-21,0));
                Polygon(red,.91,new(0,-18),new(21,0),new(0,0));
                Polygon(blue,.91,new(0,0),new(0,28),new(-21,0));
                Curve(new(0,28),new(0,37),new(12,41),new(5+14*beat,50),gold,2.3);
            });return;
        }
        Place(at,9*beat,z,()=>{
            switch(key)
            {
                case "dove":
                    Polygon(milk,1.28,new(-27,-1),new(17,-13),new(24,-9),new(-9,17));
                    Polygon(sky,1.26,new(-20,-14),new(12,-4),new(-7,11));
                    Line(new(-7,11),new(24,-9),blue,.9);break;
                case "boat":
                    Polygon(cream,1.41,new(-28,0),new(28,0),new(14,12),new(-15,12));
                    Dot(default,7,12,gold,1.19);
                    Dot(new(1,-1),3.5,6,white);break;
                case "lantern":
                    Polygon(red,1.54,new(-19,-19),new(18,-19),new(12,18),new(-12,18));
                    Box(new(0,18),28,5,2,gold,1.25);
                    Dot(new(0,2),8,11,Alpha(gold,.82));Dot(new(0,5),3,7,cream);
                    Line(new(-15,-13),new(15,-13),cream,1.2);break;
            }
        });
    }

    void Embellish()
    {
        switch(key)
        {
            case "butterfly":
                Place(at,20*beat,z,()=>{
                    double d=1-.63*Abs(Sin(5*t));
                    foreach(int s in new[]{-1,1})
                    {
                        Dot(new(7*d*s,-5),8*d,9,sky,1.22);
                        Dot(new(6*d*s,5),6*d,6,blue,1.15);
                    }
                    Line(new(0,-5),new(0,6),edge,2.36);
                });break;
            case "moon":
                Place(at,-16,z,()=>{
                    using var p=new GraphicsPath();
                    p.AddBezier(6,-23,-31,-21,-28,30,9,20);
                    p.AddBezier(9,20,-8,13,-12,-9,6,-23);Paint(p,cream,1.5,rust);
                    Star(new(11,-1),6,gold);Star(new(19,-17),4,sky);
                });break;
            case "sweat":case "mirror":
                var drop=key=="sweat";
                if(drop)
                {
                    Place(new V(69,-85+23*Act.PhaseOf(2*u)),11,z*Act.Bump(Act.PhaseOf(2*u)),()=>{
                        using var curve=new GraphicsPath();
                        curve.AddBezier(0,-10,-18,14,16,15,0,-10);
                        Paint(curve,sky,1.44,blue);Dot(new(-2,2),2,2,white);
                    });
                }
                else Heart(new(89,-69-21*q),8*z,rose);
                break;
            case "question":
                Place(new(73,-99-8*beat),13,z,()=>{
                    Curve(new(-8,-5),new(-7,-18),new(12,-14),new(9,-4),sky,5.4);
                    Curve(new(9,-4),new(7,1),new(0,0),new(0,5),sky,5.4);
                    Dot(new(0,13),3.2,3.2,sky);
                });break;
            case "notes":case "flute":Notes(new(-97,-22),z);break;
            case "balls":
                for(int j=0;j<3;j++)
                {
                    double time=Act.PhaseOf(2*q+j/3d);
                    double f=time<.5?2*time:2-2*time;
                    var start=time<.5?l:r;
                    var end=time<.5?r:l;
                    double arc=Act.Bump(f);
                    var point=start.To(end,.5-.5*Cos(PI*f))+new V(0,-10-(time<.5?158:12)*arc);
                    if(time<.5)point+=new V(-24*Sin(Tau*f),0);
                    Dot(point,9*z,9*z,j==0?red:j==1?sky:gold,1.35);
                    Dot(point+new V(-3,-3),2.4*z,1.95*z,white);
                }
                break;
            case "bubbles":
                for(int i=0;i<4;i++)
                {
                    double h=Act.PhaseOf(1.59*u+i*.25);
                    var p=new V(46+64*h,-20-98*h+7*beat);
                    double r0=(7+i*2)*Act.Bump(h)*z;
                    Dot(p,r0,r0,Alpha(sky,.38),1.18,white);
                    Dot(p-new V(.28*r0,.44*r0),r0*.23,r0*.12,white);
                }
                break;
            case "falling":Star(at,z*16,gold,8*beat);Star(at,8*z,cream);break;
            case "shuttle":
                Place(at,35*beat,z,()=>{
                    for(int i=-1;i<=1;i++)Line(default,new(i*7,-18),i==0?red:sky,4.25);
                    Dot(default,6,5,gold,1.22);
                });break;
            case "ripple":case "wave":case "splash":
                foreach(int side in new[]{-1,1})
                {
                    double f=key=="splash"?Act.PhaseOf(2*u+side*.25):a.Range(.572,.91);
                    V pivot=key=="splash"?(side<0?l:r):new V(24*side,92-a.Dip);
                    for(int i=0;i<5;i++)
                    {
                        var v=pivot+new V(side*(14+i*12)*f,-(25+9*i)*Act.Bump(f));
                        Dot(v,2.53*Act.Bump(f),4.86*Act.Bump(f),sky,1,blue);
                    }
                    if(key=="wave")
                        Curve(new V(side*32,83),new V(86*side,96),new V(133*side,32+27*beat),new V(98*side,49+14*beat),Alpha(sky,z),9);
                }
                break;
            case "orbit":
            {
                V Path(double f)=>new(98*Cos(f*Tau),46+22*Sin(f*Tau)-12*q);
                for(int j=24;j>0;j--)
                {
                    double f=up-j*.014;
                    if(f<0 || Sin(Tau*f)<0)continue;
                    Line(Path(f),Path(f+.015),Alpha(cream,q*(25-j)/25),2.79);
                }
                if(Sin(up*Tau)>0)Star(Path(up),7*q,gold,170*up);break;
            }
            case "ribbon":
            {
                int side=1;
                var startPoint=r;
                V stop=new V(side*(111+16*Sin(2*t)),-56+63*Cos(2*t));
                Curve(startPoint,new V(side*(78+30*Sin(2*t+.8)),106),new V(side*136,-99),stop,Alpha(gold,z),3.41);
                Star(stop,8*z,cream);break;
            }
            case "fireworks":
                for(int i=0;i<2;i++)
                {
                    var h=a.Range(.18+i*.32,.50+i*.32);
                    var start=new V(94-187*i,-101-13*i);
                    if(h<.01 || h>.99)continue;
                    V Radius(int k,double radius)=>start+Rot(new V(30*radius,0),i*18+k*30)+new V(0,20*h*h);
                    for(int k=0;k<12;k++)
                    {
                        Color hue=k%2==0?gold:i==0?red:sky;
                        Line(Radius(k,h*h),Radius(k,h),Alpha(hue,Act.Bump(h)),2.1);
                        Dot(Radius(k,h),1.7,1.7,Alpha(white,Act.Bump(h)));
                    }
                    Star(start,8*Act.Bump(h),cream,20*t);
                }
                break;
            case "petals":case "star":case "beat":
                Sparkle();break;
            case "pad":case "bang":case "alarm":case "dawn":case "rays":
                var fade=key is "rays" or "dawn"?z:q;
                foreach(int side in new[]{-1,1})
                for(int j=-1;j<=1;j++)
                {
                    var src=new V(78*side,-74);
                    var angle=Rot(new V(side,0),side*(j*24-39));
                    Line(src+angle*17,src+angle*(18+fade*(j==0?18:13)),Alpha(gold,fade),3);
                }
                break;
        }
    }
}
