using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Cel
{
    static readonly Color IrisInk=Hex(0x281448),IrisGold=Hex(0xfbc76c),IrisSky=Hex(0x81edff),IrisLilac=Hex(0xab87fb);
    static readonly Color IrisPearl=Hex(0xfff5ff),IrisSkin=Hex(0xffe4d8),IrisEdge=Hex(0x8e4349);
    static readonly int[] Gems=[0xffd981,0xffa9f8,0x9956fb,0x5a8cf2,0x7af7fc,0x9a91ff,0xffe5aa,0xfff5ca];

    // 八个切面沿四个方向折光，书封和机盖也用同一枚星章。
    void PrismAt(V center,double radius,double rotation=0,double phase=0,bool glow=false)
    {
        if(radius<.22)return;
        Place(center,rotation,radius/10,()=>{
            if(glow)for(int i=0;i<6;i++)Dot(default,12.8+1.5*i,12.8+1.5*i,Alpha(i<3?IrisSky:IrisLilac,.038));
            var corners=new V[8];
            for(int i=0;i<8;i++)corners[i]=Rot(new V(0,i%2==0?9.65:3.76),i*45);
            using var path=new GraphicsPath();path.AddPolygon(corners.Select(P).ToArray());
            Paint(path,IrisGold,2.23,IrisInk);Paint(path,white,1.18,IrisGold);
            for(int i=0;i<8;i++)
            {
                var tint=Mix(Hex(Gems[i]),white,.13+.12*Sin(phase+i*.772));
                Polygon(tint,0,corners[i],corners[(i+1)%8],default);
                if(i%2==0)Line(default,corners[i],Alpha(white,.93),.56);
            }
            Dot(default,1.2,1.2,white);
        });
    }

    internal void SkyLight()
    {
        void Spark(V center,double size,double power)
        {
            if(power<.02)return;
            Place(center,0,power,()=>{
                PrismAt(default,size,6.8*Sin(t*2+center.X),t*3,true);
                for(int j=0;j<3;j++)
                {
                    double w=.5+.5*Cos(3*t+j*2.1+center.Y);
                    var pos=Rot(new V(0,1.42*size+w*4),t*18+120*j);
                    Star(pos,1.15+1.19*w,j==1?IrisGold:white,t*15);
                }
            });
        }
        Spark(a.Spark,10.51,a.Prism);
        Spark(new V(-90+3.68*a.Side,-35+3.9*Sin(2*t)),10.72,a.PrismPair);
        Spark(new V(92+2.07*a.Side,-48+2.3*Cos(3*t)),9.68,a.PrismPair);
        if(a.Shine>.01)
        {
            var gem=a.Face(new V(42.74,-63.48));
            Star(gem,5.34*a.Shine,white,14*Sin(t));
            Star(gem+new V(5.7,3.2),1.8*a.Shine,IrisGold,31);
        }
    }

    void IrisVoice()
    {
        double smile=Clamp(a.Smile,-1,1),voice=Clamp(a.Speak,0,1);
        Place(a.Mouth,a.Angle,1,()=>{
            double w=3.65+.87*smile+.51*voice+(doll.Ocean?.84*voice:0);
            double y=1.19+1.28*smile,open=(doll.Ocean?7.49:6.51)*voice;
            var line=Hex(0x8f2635);
            if(open<.7)
            {
                Curve(new(-w,-.39),new(-w*.56,y),new(w*.59,y),new(w,-.39),line,.87);
                if(smile>.58)Line(new(w,-.33),new(w+.25,-.79),line,.62);
            }
            else
            {
                using var p=new GraphicsPath();
                p.AddBezier(P(new(-w,-open*.37)),P(new(-.41*w,-open*.47+y*.21)),P(new(.4*w,-open*.51+y*.21)),P(new(w,-open*.37)));
                p.AddBezier(P(new(w,-open*.37)),P(new(w*.77,open*.82+y)),P(new(-w*.79,open*.82+y)),P(new(-w,-open*.37)));
                Paint(p,Hex(0xab3648),.78,line);
                var old=g.Save();g.SetClip(p);
                Dot(new(0,.8*open+1.28),w,open*.65+.33,Hex(0xff908a));
                if(open>2.3&&!doll.Ocean)
                {
                    Line(new(-w*.93,-open*.38),new(.88*w,-open*.38),IrisPearl,1.27);
                    Polygon(white,0,new(-w*.71,-open*.35+.21),new(-w*.34,-open*.34+.28),new(-w*.57,-open*.32+1.62));
                }
                g.Restore(old);
            }
        });
        if(a.Blush>.03)foreach(int side in new[]{-1,1})
        {
            var p=a.Face(new V(21.2*side,-19.2));
            for(int j=0;j<4;j++)Dot(p,8.74-j*1.06,3.81-j*.59,Alpha(Hex(0xff7390),.094*a.Blush));
        }
    }

    // 两段袖筒分开蒙皮，外层绸缎在另一层随动，手腕翻转时衣领不变形。
    void IrisSleeve(int d,int part)
    {
        if(doll.Ocean){MarineSleeve(d,part);return;}
        var (cap,joint,wrist,_)=a.IrisArm(d);
        var palm=d<0?l:r;
        if(part!=2)
        {
            var link=joint-cap;
            Place(cap,Atan2(link.Y,link.X)*180/PI-90,1,()=>{
                double h=Max(4,link.Length);
                using var body=new GraphicsPath();
                body.AddBezier(P(new(-7.45,-.64)),P(new(-8.32,.36*h)),P(new(-5.92,.75*h)),P(new(-6.89,h+1)));
                body.AddBezier(P(new(-6.89,h+1)),P(new(-5.61,h+8)),P(new(6.82,h+7.85)),P(new(6.91,h)));
                body.AddLine(P(new(6.91,h)),P(new(7.28,-.7)));
                body.CloseFigure();
                TintSilk(body,new(-7,0),new(6,-1),Hex(0x30205d),Hex(0x6753b9),Hex(0x271849),.95,IrisInk);
                double bend=Min(10.1,.67*h+1.1);
                using var puff=new GraphicsPath();
                puff.AddBezier(P(new(-8.03,bend-.84)),P(new(-13.21,-5.03)),P(new(-3.27,-9.26)),P(new(1.56,-6.41)));
                puff.AddBezier(P(new(1.56,-6.41)),P(new(10.33,-6.38)),P(new(11.82,bend*.21)),P(new(7.41,bend+.71)));
                puff.AddBezier(P(new(7.41,bend+.71)),P(new(3,bend+4.44)),P(new(-3,bend+4.08)),P(new(-8.03,bend-.84)));
                TintSilk(puff,new(-10,0),new(9,1),Hex(0xd4b9e8),IrisPearl,Hex(0xd9c7f4),.87,Hex(0x633f89));
                Curve(new(-6.6,bend-1.3),new(-7.44,bend-3.3),new(-4.8,-3),new(-1.73,-4.38),white,1.37);
                Curve(new(6.4,bend-.25),new(4.38,bend-1.42),new(3.83,bend-2.73),new(3.27,bend-4.14),Hex(0xba98d7),.89);
                for(int j=-2;j<=2;j++)Dot(new V(j*3.82,bend+.63-.35*j*j),2.68,2.05,IrisPearl,.55,Hex(0xaf89ca));
                Curve(new(-8.64,bend+.55),new(-3.4,bend+3.46),new(4.78,bend+3.2),new(8.57,bend+.84),IrisGold,1.1);
            });
        }
        if(part==1)return;
        V arm=wrist-joint;
        double theta=Atan2(arm.Y,arm.X)*180/PI-90;
        Place(joint,theta,1,()=>{
            double h=Max(3.4,arm.Length);
            using var sleeve=new GraphicsPath();
            sleeve.AddBezier(P(new(-7.2,.24)),P(new(-7.52,-8.6)),P(new(6.83,-9.17)),P(new(7.1,-.08)));
            sleeve.AddBezier(P(new(7.1,-.08)),P(new(7.31,h*.32)),P(new(10.5,h*.74)),P(new(9.19,h+2.54)));
            sleeve.AddBezier(P(new(9.19,h+2.54)),P(new(4,h+5.34)),P(new(-3.49,h+5.24)),P(new(-9.19,h+2.24)));
            sleeve.AddBezier(P(new(-9.19,h+2.24)),P(new(-10.16,h*.78)),P(new(-7,h*.45)),P(new(-7.2,.24)));
            TintSilk(sleeve,new(-9,0),new(9,0),Hex(0x25174f),Hex(0x6145b7),Hex(0x321b68),.98,IrisInk);
            Curve(new(-5.88,.1),new(-4.5,h*.26),new(-8.75,h*.79),new(-7.04,h+.72),IrisGold,.84);
            Curve(new(5.85,h*.34),new(4.22,.49*h),new(7.28,h*.65),new(5.97,h-1.81),Alpha(IrisLilac,.68),1.16);
            if(h>9)Star(new(1.36,h*.41),Min(3.4,h*.23),IrisGold,12*d);
            Curve(new(-9.16,h-.98),new(-4,h+1.33),new(4.52,h+1.34),new(9.21,h-1.14),IrisGold,1.21);
            for(int k=-3;k<=3;k++)Dot(new(k*2.57,h+1.73-.19*k*k),2.14,2.47,IrisPearl,.59,Hex(0xbba3d6));
        });
        Line(wrist,palm,IrisEdge,6.76);
        Line(wrist,palm,IrisSkin,5.42);
    }

    bool IrisGesture(int d)
    {
        if(doll.Ocean)return MarineGesture(d);
        var sheet=doll.Iris!;
        var hand=d<0?l:r;
        var mode=d<0?a.HandL:a.HandR;
        var angle=d<0?a.WristL:a.WristR;
        if(mode is not (Palm.Open or Palm.Point or Palm.Peace or Palm.Fist))return false;
        double scale=key=="greeting"?1.04:.94;
        Place(hand,angle,scale,()=>{
            g.ScaleTransform(-d,1);
            switch(mode)
            {
                case Palm.Point:sheet.Point.Paint(g,734,907,15.62,24.34);break;
                case Palm.Peace:sheet.Peace.Paint(g,1075,389,17.63,26.96);break;
                case Palm.Fist:sheet.Fist.Paint(g,1077,894,16.11,18.16);break;
                default:sheet.Wave.Paint(g,745,390,22.42,22.85);break;
            }
        });
        return true;
    }

    void StarVolume()
    {
        Box(new(16.19,-.81),32.31,44.65,1.26,Hex(0x38255c),1.29,IrisInk);
        Box(new(16.44,-.87),29.95,42.78,1.01,Hex(0x4b3185),.82,IrisGold);
        Box(new(16.91,-.72),25.08,37.95,.77,Hex(0x292455),.59,IrisGold);
        Line(new(3.23,-21.51),new(3.23,19.68),IrisInk,1.25);
        for(int j=0;j<4;j++)
        {
            int h=j%2==0?-1:1,v=j>1?1:-1;
            var corner=new V(16.82+h*10.25,-.85+v*16.93);
            Line(corner,corner+new V(-5.18*h,0),IrisGold,.86);
            Line(corner,corner+new V(0,-5.18*v),IrisGold,.86);
            Star(corner+new V(-2.16*h,-2.18*v),1.83,IrisGold,0);
        }
        Dot(new(16.7,-1.21),9.83,9.83,Hex(0x403576),.65,IrisGold);
        PrismAt(new V(16.7,-1.21),7.23,-9.1,t);
        for(int j=-1;j<=1;j++)Star(new(16.7+3.17*j,11.53),j==0?1.67:.82,IrisGold,0);
    }
}
