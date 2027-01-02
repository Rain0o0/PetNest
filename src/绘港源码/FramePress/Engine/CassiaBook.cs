using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Cel
{
    static readonly Color Binding=Hex(0x391e1a),Wine=Hex(0x812f20),Coffee=Hex(0x53261e),DarkPaper=Hex(0xd99c68);
    static readonly Color BlackIron=Hex(0x25202a),OldGold=Hex(0xd48c44),TypeWhite=Hex(0xffedc7);

    // 压金书封的太阳纹复用发饰的轮廓。
    void SunSeal(V center,double diameter,double lift)
    {
        if(doll.Ocean){WhaleMark(center,lift,diameter/19);return;}
        if(doll.Iris!=null){PrismAt(center,diameter*.53,lift,t);return;}
        Place(center,0,diameter/16,()=>{
            for(int i=0;i<16;i++)
            {
                double angle=i*22.5;
                var tip=Rot(new(0,-(i%2==0?8.79:7.19)),angle+lift);
                var lft=Rot(new(-.87,-3.71),angle+lift);
                var rgt=Rot(new(.87,-3.71),angle+lift);
                Polygon(i%2==0?Brass:OldGold,0,lft,tip,rgt);
                Line((lft+rgt)*.5,tip*.9,Tan,.4);
            }
            Dot(default,4.52,4.52,Wine,.83,Brass);
            Dot(default,3.2,3.2,OldGold,.56,Glow);
            Dot(new(.5,.57),2.11,2.31,Hex(0xb55129));
            Dot(new(-.91,-1.19),1.26,.99,Glow);
            Dot(new(-1.16,-1.5),.63,.59,Sunlit);
        });
    }

    void FrontCover()
    {
        if(doll.Ocean){MarineVolume(true);return;}
        if(doll.Iris!=null){StarVolume();return;}
        Box(new(16.14,-.88),32.4,44.8,1.72,Coffee,1.46,Binding);
        Box(new(16.11,-.76),30.6,43,1.21,Hex(0x603025),.63,DarkPaper);
        Box(new(16.67,-.56),26.86,38.42,.43,Hex(0x46231d),.72,OldGold);
        Box(new(16.77,-.47),24.78,36.52,.48,Hex(0x54271e),.45,Wine);
        Line(new(2.5,-20.9),new(2.5,20.37),Umber,1.13);
        Line(new(1.72,-20.91),new(1.72,19.87),Tan,.85);
        for(int i=0;i<2;i++)foreach(int d in new[]{-1,1})
        {
            var p=new V(i==0?3.1:29.9,d*19-.5);
            Place(p,0,1,()=>{
                g.ScaleTransform(i==0?1:-1,-d);
                Polygon(OldGold,0,new(-.58,-.27),new(6.7,-.04),new(3.12,1.45),new(1.71,3.22),new(-.14,6.94));
                Dot(new(.78,.78),.68,.68,Glow);
                Curve(new(.31,6.2),new(2.17,2.12),new(5.96,3.2),new(4.7,5.61),OldGold,.55);
                Curve(new(.87,8.8),new(2.68,5.1),new(5.83,8),new(6.26,3.86),Tan,.47);
                Dot(new(7.1,1.39),.67,.67,Brass);
                Star(new(8.23,3.3),1.17,DarkPaper,21);
            });
            Line(new(.27,d*(10.9+6*i)),new(3.1,d*(10.9+6*i)),Brass,1.04);
        }
        Dot(new(16.86,-1.8),9.87,11.18,Alpha(Wine,.38),.39,Tan);
        SunSeal(new(16.86,-2.27),16.42,0);
        Line(new(12.4,-14.54),new(21.37,-14.54),Tan,.61);
        Star(new(16.89,-14.54),1.16,Brass);
    }

    void Leather()
    {
        var point=a.Codex;
        Place(point,a.CoverAngle,a.Volume,()=>{
            double h=-15.6,w=32.2;
            var bottom=new V(h+6.1,19.69);
            double pull=Sin(t-.53)*3.76+a.Air*.21;
            Curve(bottom,bottom+new V(1,4.33),bottom+new V(pull,8.6),bottom+new V(pull*.6,12.42),Binding,2.86);
            Curve(bottom,bottom+new V(1,4.33),bottom+new V(pull,8.6),bottom+new V(pull*.6,12.42),Copper,1.64);
            Dot(bottom+new V(pull*.6,12.57),1.46,1.54,Brass,.6,Umber);
            Place(new(h,0),0,1,()=>{
                Box(new(w*.5+.66,-1.44),w+2.2,45.64,1.53,Wine,1.53,Binding);
                Box(new(w*.5+.38,-1.38),w+.42,43.88,1.11,Hex(0xffebc4),.72,Tan);
                for(int k=0;k<2;k++)Line(new(w-.3-.85*k,-21.34),new(w-.3-.85*k,18.8),DarkPaper,.39);
                Dot(new(1.01,20.51),1.89,1.36,Binding);
                FrontCover();
            });
        });
    }

    // 折纸蝶先沿书脊飞出，转动翅面时只改变投影宽度。
    void PaperFlight()
    {
        double f=a.Fly;
        if(f<.008)return;
        double beat=.5+.5*Cos(t*7.8+.52),land=a.Gate(.45,.571,.689,.752);
        if(doll.Iris!=null)beat=beat*(1-land)+(.762+.226*Cos(t*3.3-.41))*land;
        var dot=a.Butterfly;
        for(int j=0;j<5;j++)
        {
            double h=a.U*7+j*.2;h-=Floor(h);
            double w=Sin(h*PI)*f*(1-.57*land);
            var q=dot+new V(15*Cos(j*2.65+t)*h,16*h+4*Sin(t*5+j));
            Star(q,2.28*w,Alpha(doll.Iris==null?Glow:j%2==0?IrisSky:IrisGold,.83*w),j*8);
        }
        Place(dot,19*Sin(t*2)-11,f*(1.37-.35*land),()=>{
            double width=.42+.58*beat;
            for(int d=-1;d<2;d+=2)
            {
                var old=g.Save();g.ScaleTransform((float)(d*width),1);
                using var w=new GraphicsPath();
                w.AddBezier(0,1,1,-5,12,-14,13,-10);
                w.AddBezier(13,-10,14,-3,10,0,6,1);
                w.AddBezier(6,1,11,3,8,8,5,8);
                w.AddBezier(5,8,2,8,2,5,0,3);
                w.CloseFigure();
                TintSilk(w,new(0,0),new(14,0),doll.Iris!=null?IrisLilac:Copper,doll.Iris!=null?IrisSky:Glow,Vellum,1.14,doll.Iris!=null?IrisInk:Umber);
                Curve(new(1.29,.57),new(4.74,-6.57),new(14.68,-13.48),new(12.21,-7.57),Glow,1.07);
                Curve(new(4.1,6.94),new(5.21,7.74),new(9.81,6.64),new(6.44,2.11),Hex(0x3a8a7b),1.91);
                Line(new(.76,2),new(11.72,-9.11),doll.Iris==null?Copper:IrisGold,.63);
                Line(new(.76,1.38),new(7.42,-.12),Coffee,.63);
                Line(new(.97,1.37),new(6.22,6.37),Copper,.71);
                Dot(new(10.6,-6.39),1.92,1.84,Hex(0x1d695e),.5,white);Dot(new(10.3,-6.83),.91,.84,Vellum);
                Dot(new(5.37,4.31),1.1,1.08,Vellum);
                g.Restore(old);
            }
            Line(new(0,-2.6),new(0,4.67),Binding,1.88);
            Line(new(.16,-1.85),new(.17,3.16),Brass,.73);
            Curve(new(0,-2.23),new(-.48,-4.42),new(-2.43,-4.12),new(-2.43,-6.24),Ash,.63);
            Curve(new(0,-2.23),new(.48,-4.42),new(2.43,-4.12),new(2.43,-6.24),Ash,.63);
        });
    }
}
