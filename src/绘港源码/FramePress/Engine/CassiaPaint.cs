using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Cel
{
    static readonly Color Umber=Hex(0x50271e),Vellum=Hex(0xfff2e3),Tan=Hex(0xb96632),Lace=Hex(0xe3ab8a),Ash=Hex(0x33201b),Brass=Hex(0xf6b661),Glow=Hex(0xffdd91);
    static readonly Color LineArt=Hex(0x713d2e),Peach=Hex(0xffe8d8),Sunlit=Hex(0xfffcf1),Copper=Hex(0xba5b33),Cord=Hex(0x87452c);

    internal void ComposeBook(bool solo)
    {
        if(doll.Iris!=null)IrisVoice();else FaceBook();
        switch(solo?"":key)
        {
            case "pages": ReadTowardOwner();break;
            case "desk":case "screen": UseMachine();break;
            case "ledger":case "memo":case "scroll": WriteTowardOwner();break;
            case "pad":case "list":case "board": UseInstrument();break;
            default: DressAction(solo);break;
        }
        var glimmer=a.Glint*(key is "greeting" or "pages" or "none" or "hearts"?.97:.13);
        if(glimmer>.05)Place(a.Face(new(37.1,-77.3)),a.Angle,glimmer,()=>{
            Dot(default,5.4,5.4,Alpha(Glow,.28));
            Star(default,5.1,Sunlit,11);
            Dot(default,1.2,1.2,white);
        });
    }

    void DressAction(bool solo)
    {
        bool silk=a.Clip.Id=="a093";
        if(!solo&&!silk)
        {
            if(key=="seat")GardenSeat();
            else if(key=="horse")Carousel();
            else if(key=="trip")SuitcaseGold();
            else if(key=="folders")BundleShelf();
            else if(key is not ("balls" or "shuttle" or "pages"))Backdrop();
        }
        bool leftAbove=!solo&&a.Volume>.1;
        bool rightAbove=!solo&&(key is "pages" or "bed" or "hearts");
        LongSleeve(-1,leftAbove?1:0);
        LongSleeve(1,rightAbove?1:0);
        if(!solo)
        {
            if(key=="folders"){if(q>.01)MoveBundle();}
            else if(!silk&&key is not ("pages" or "seat" or "horse" or "shuttle" or "balls" or "trip"))Carry();
            if(a.Volume>.012)Leather();
        }
        if(leftAbove)LongSleeve(-1,2);
        if(rightAbove)LongSleeve(1,2);
        Glove(-1);
        Glove(1);
        if(!solo)
        {
            if(silk)PaperFlight();
            else if(key=="balls")Jewels();
            else if(key=="shuttle")Feather();
            else if(key is not ("pages" or "seat" or "horse" or "folders"))Front();
        }
    }

    void FaceBook()
    {
        double smile=Clamp(a.Smile,-1,1),voice=Clamp(a.Speak,0,1);
        Place(a.Mouth,a.Angle,1,()=>{
            double x=3.15+smile*.65-voice*.25,y=.55+1.23*smile,gap=6.2*voice;
            if(gap>.45)
            {
                using var mouth=new GraphicsPath();
                mouth.AddBezier(P(new(-x,-gap*.28)),P(new(-x*.55,-gap*.5+y)),P(new(x*.65,-gap*.5+y)),P(new(x,-gap*.28)));
                mouth.AddBezier(P(new(x,-gap*.28)),P(new(x*.74,gap*.94+y)),P(new(-x*.74,gap*.94+y)),P(new(-x,-gap*.28)));
                Paint(mouth,Hex(0xa23f37),.71,Umber);
                var hold=g.Save();g.SetClip(mouth);
                Dot(new(.18,gap*.75+.9),x*.87,gap*.45,Hex(0xff9380));
                if(gap>2.6)Line(new(-x*.54,-gap*.21),new(x*.62,-gap*.21),Vellum,.94);
                g.Restore(hold);
            }
            else Curve(new(-x,-.55),new(-1.03,y),new(1.1,y),new(x,-.55),Hex(0x8a412e),.89);
            Dot(new(.2,Max(1.6,y*.83+.52)+gap*.7),1.42,.34,Alpha(Sunlit,.84));
        });
        if(a.Blush>.06)foreach(int s in new[]{-1,1})
        {
            var spot=a.Face(new(s*21.1,-26.3));
            for(int i=0;i<5;i++)Dot(spot,9-i*1.1,4.4-i*.57,Alpha(Hex(0xfc6442),a.Blush*.079));
            for(int i=-1;i<=1;i++)Line(spot+new V(i*2-.38,1),spot+new V(i*2+.46,-.83),Alpha(Copper,.39*a.Blush),.51);
        }
    }

    // 宽袖从肩部原来的蕾丝下接出，肘部的褶皱随手臂弯曲而改变。
    void LongSleeve(int d,int part)
    {
        if(doll.Iris!=null){IrisSleeve(d,part);return;}
        var hand=d<0?l:r;
        var cap=new V(24.25*d+.34*a.Yaw+.54*a.Head.X-.15*a.Angle,17.75+.23*d*a.Angle+.47*a.Head.Y-.06*a.Dip);
        double reach=(hand-cap).Length,fold=1-Ease(4,55,reach);
        var joint=cap.To(hand,.49)+new V(d*(5.1+10.2*fold),8.4+10.5*fold+Max(0,cap.Y-hand.Y)*.19);
        joint+=new V(d*7.1*(1-Ease(-12,12,hand.X*d)),0);
        if(d==-1&&a.Volume>.24&&a.Opening<1)
        {
            var reachBook=Ease(.24,.88,a.Volume)*(1-a.Opening);
            joint=joint.To(hand+new V(-14.64,13.1),reachBook);
        }
        if(key=="pages")joint=joint.To(a.OpenCenter+Rot(new V(d*40,14.48),a.CoverAngle),Ease(.27,.96,a.Opening));
        if(key is "screen" or "desk")
        {
            double think=key=="screen"&&d==1?a.Part:0;
            double pressure=d<0?a.SideA:a.SideB;
            double width=key=="screen"?48.8:45.7;
            joint=joint.To(new V(at.X+d*(width+pressure*2.21),at.Y-20.6+3.2*pressure+1.73*Sin(t*2.6+d)),z*(1-think)*.97);
        }
        joint+=new V(d*5.5,-1)*(1-Ease(-5,19,hand.Y));
        if(a.Clip.Id=="a093"&&d==1)joint=joint.To(new V(60.1,19.1),Ease(45.5,71.5,r.X));
        var axis=(hand-joint).Normal;
        var wrist=hand-axis*5.95;
        var strip=(joint-cap).Normal;
        double a1=Atan2(strip.Y,strip.X)*180/PI-90;
        if(part!=2)Place(cap,a1,1,()=>{
            double h=Max((joint-cap).Length,3.3);
            using var clothShape=new GraphicsPath();
            clothShape.AddBezier(P(new(-8.1,-1.8)),P(new(-10.7,h*.4)),P(new(-5.82,h*.85)),P(new(-7,h+2)));
            clothShape.AddBezier(P(new(-7,h+2)),P(new(-5.5,h+9)),P(new(5,h+8)),P(new(7.2,h+2)));
            clothShape.AddBezier(P(new(7.2,h+2)),P(new(6.72,h*.78)),P(new(10.4,h*.31)),P(new(8.7,-1.8)));
            clothShape.AddBezier(P(new(8.7,-1.8)),P(new(3,-4.2)),P(new(-4.9,-4)),P(new(-8.1,-1.8)));
            clothShape.CloseFigure();
            TintSilk(clothShape,new(-9,0),new(9,0),Hex(0xdfaa8c),Vellum,Hex(0xeac2aa),.9,LineArt);
            SleeveLace(h);
            Curve(new(-7,2.5),new(-4,4.4),new(4,5.2),new(7,1.8),Lace,1.2);
            Curve(new(-6,h*.63),new(-2,h*.5),new(4,h*.83),new(5,h*.72),Alpha(Tan,.27),.72);
            for(int i=0;i<6;i++)
            {
                double x=i*2.75-7.1,arc=2.45-.027*x*x;
                Dot(new(x,arc),1.95,1.75,Vellum,.4,Hex(0xba7757));
                Dot(new(x,arc+.27),.6,.53,Lace);
            }
            Curve(new(-8.3,-1.85),new(-5,2.92),new(6.1,1.52),new(8.3,-1.85),Copper,.84);
            Curve(new(-8.1,-2.43),new(-4,1.53),new(6,.22),new(8.2,-2.43),Glow,.69);
        });
        if(part==1)return;
        double a2=Atan2(axis.Y,axis.X)*180/PI-90;
        Place(joint,a2,1,()=>{
            double h=Max((wrist-joint).Length,3.1);
            using var sleeve=new GraphicsPath();
            sleeve.AddBezier(P(new(-6.84,.7)),P(new(-6.95,-8.25)),P(new(5.9,-8.07)),P(new(7.15,-.62)));
            sleeve.AddBezier(P(new(7.15,-.62)),P(new(9.57,h*.17)),P(new(6.81,h*.84)),P(new(6.72,h+1.7)));
            sleeve.AddBezier(P(new(6.72,h+1.7)),P(new(3,h+4)),P(new(-4.9,h+3.6)),P(new(-6.8,h+1.4)));
            sleeve.AddBezier(P(new(-6.8,h+1.4)),P(new(-6.11,h*.63)),P(new(-9.5,h*.28)),P(new(-6.84,.7)));
            sleeve.CloseFigure();
            TintSilk(sleeve,new(-9,1),new(8,-1),Hex(0xd9a28c),Sunlit,Hex(0xefceb6),.9,LineArt);
            Curve(new(-6.1,-.1),new(-1.5,2.65),new(-3.2,.09+h*.34),new(.1,h*.56),Alpha(Copper,.32),.87);
            Curve(new(6,1.3),new(2.5,h*.22),new(3.4,h*.38),new(3.7,h*.72),Alpha(Tan,.36),.59);
            Curve(new(3.1,h*.58),new(2.2,h*.47),new(1,h*.37),new(2,h*.2),white,.9);
            if(h>9.9)Sprig(new(1.3,h-4.54),Math.Clamp((h-4)/12,.52,1.13),1);
            Curve(new(-6.9,h-4.4),new(-2.3,h-2.4),new(1.7,h-2.8),new(6.7,h-4.4),Tan,1.2);
            Curve(new(-6.5,h-4.81),new(-2.3,h-3.19),new(1.7,h-3.24),new(6.3,h-4.86),Brass,.66);
            for(int i=-3;i<4;i++)
            {
                double x=i*2.26,arc=.015*x*x;
                Dot(new(x,h+.46-arc),1.7,2.89,Vellum,.6,Hex(0x985e47));
                Line(new(x,h-.4-arc),new(x+.35,h+1.06-arc),Lace,.53);
                Dot(new(x,h+1.5-arc),.61,.52,Sunlit);
            }
            Curve(new(-7.35,h-2.46),new(-2,h-.49),new(2.49,h-.21),new(7.35,h-2.46),Cord,1.22);
            Curve(new(-7.35,h-2.71),new(-2,h-1.42),new(2.93,h-.96),new(7.06,h-2.71),Glow,.49);
            Dot(new(-d*3.75,h-2.1),1.91,1.92,Copper,.45,Umber);
            Dot(new(-d*3.75,h-2.29),1.13,1.22,Brass);Dot(new(-d*3.95,h-2.77),.65,.46,white);
        });
        var end=hand-axis*1.04;
        Line(wrist+axis*2.4,end,LineArt,7.5);
        Line(wrist+axis*2.1,end,Peach,6.5);
    }

    // 袖子的金线绣叶与裙脚使用同一组赭色。
    void Sprig(V p,double scale,double d)
    {
        Place(p,-6*d,scale,()=>{
            Curve(new(-.39,0),new(.42,-1.69),new(-.76,-4.56),new(.18,-7.17),Tan,.43);
            for(int i=0;i<4;i++)
            {
                double side=i%2==0?1:-1,y=-1.56-i*1.09;
                var v=new V(1.71*side,y-1.43);
                Line(new(0,y),v,Tan,.58);
                Line(v-new V(.43*side,-.46),v,OldGold,1.04);
                Dot(v-new V(.14,.15),.34,.35,Glow);
            }
            Dot(new(.18,-7.49),.69,.86,OldGold);
        });
    }

    void SleeveLace(double h)
    {
        using var cap=new GraphicsPath();
        cap.AddBezier(-8.68f,.24f,-11.2f,-6.91f,-4.03f,-11.61f,1.79f,-10.91f);
        cap.AddBezier(1.79f,-10.91f,8.6f,-10.53f,10.26f,-4.54f,8.67f,.24f);
        cap.AddBezier(8.67f,.24f,5.53f,3.34f,-6.41f,3.16f,-8.68f,.24f);
        cap.CloseFigure();
        TintSilk(cap,new(-9,0),new(10,0),Hex(0xdba78b),Sunlit,Hex(0xf5dac4),.61,Hex(0xae6754));
        Curve(new(-5,-9),new(-7,-6),new(-5.9,-3.72),new(-6.9,-.53),Lace,.58);
        Curve(new(-2.62,-9.61),new(-3.6,-7.73),new(-3.6,-5.5),new(-3.1,-1.61),Lace,.54);
        Curve(new(5.76,-8.33),new(4.03,-6.73),new(4,-3.12),new(6.7,-1.72),Lace,.77);
        Sprig(new(.03,-.14),1.02,1);
        Sprig(new(-4,-1.1),.63,1);
        Sprig(new(4.45,-.92),.62,-1);
        Curve(new(-7.14,h*.62),new(-4.1,h*.51),new(-5.68,h*.84),new(.09,h*.83),Lace,.71);
        Curve(new(7.16,h*.59),new(5,h*.54),new(2.34,h*.85),new(2.71,h*.85),Lace,.68);
        if(h>13)Sprig(new(-.43,h*.73),Math.Clamp(h/29,.58,1.01),1);
    }

    void TintSilk(GraphicsPath path,V left,V right,Color start,Color mid,Color last,double border,Color outline)
    {
        using var brush=new LinearGradientBrush(P(left),P(right),start,last){WrapMode=WrapMode.TileFlipXY};
        brush.InterpolationColors=new ColorBlend(3){Colors=[start,mid,last],Positions=[0,.48f,1]};
        g.FillPath(brush,path);
        if(border>0){using var pen=Pen(outline,border);g.DrawPath(pen,path);}
    }

    // 持书、翻页、挥手和落键分别有独立的指节走向。
    void Glove(int d)
    {
        if(doll.Iris!=null&&IrisGesture(d))return;
        bool left=d<0;
        var p=left?l:r;
        double angle=left?a.WristL:a.WristR;
        var kind=left?a.HandL:a.HandR;
        if(left&&a.Volume>.56&&a.Opening<.23)
        {
            Place(p,a.CoverAngle-13,1.06,()=>{
                var drops=new[]{new V(3.3,-5.2),new V(7.3,-2.1),new V(7.3,.58),new V(5.96,3.04)};
                var origins=new[]{new V(-3,-2),new V(-2,-.31),new V(-2,1.28),new V(-1.5,2.6)};
                for(int j=0;j<4;j++)Line(origins[j],drops[j],LineArt,3.47);
                Dot(new(-2,.84),5.11,4.74,Peach,.85,LineArt);
                for(int j=3;j>=0;j--)
                {
                    Line(origins[j],drops[j],j==3?Hex(0xf7caae):Peach,2.52);
                    if(j>0)Line(drops[j]+new V(-2.84,1.32),drops[j]+new V(.17,1.16),Alpha(Copper,.66),.46);
                }
                Curve(new(-5,-1.17),new(-3,-4),new(-1,-3.43),new(-.31,-4.96),Lace,.72);
                Dot(new(.39,-1.3),3.3,.87,Alpha(white,.42));
            });return;
        }
        if(kind is Palm.Open or Palm.Point or Palm.Peace)
        {
            Place(p,angle,.91,()=>{
                g.ScaleTransform(d,1);
                bool open=kind==Palm.Open;
                V[] tips=open?[new(-9,-2.2),new(-5.3,-10.4),new(-.2,-12.52),new(4.4,-10.6),new(7.9,-7.1)]:
                    [new(-4,-1.7),new(a.Clip.Id=="a093"?1.2:-2,-12.4),kind==Palm.Peace?new(5.9,-11.4):new(-.2,-2.9),new(2.7,-2.38),new(4.7,-1.35)];
                V origin(int i)=>new(-4.08+2.28*i,.9);
                for(int i=0;i<5;i++)Line(origin(i),tips[i],LineArt,4.34);
                Dot(new(.53,.25),5.6,5.99,Peach,1,LineArt);
                for(int i=0;i<5;i++)Line(origin(i),tips[i],Peach,3.18);
                if(!open)
                {
                    for(int i=2;i<5;i++)Curve(tips[i]+new V(-1,0),tips[i]+new V(-.46,2),origin(i),origin(i)+new V(.22,.4),Lace,.62);
                    Line(new(-4,0),new(-1.42,-1.63),Lace,3.94);
                    Line(new(-4,0),new(-1.42,-1.77),Peach,3.03);
                }
                else Curve(new(-5.2,-.8),new(-1.73,-.91),new(-.26,1.17),new(-1,2.65),Lace,.8);
                Dot(new(.7,-1.8),2.7,.83,Alpha(white,.5));
            });return;
        }
        if(kind==Palm.Rest||kind==Palm.Press||kind==Palm.Hold||kind==Palm.Cup||kind==Palm.Fist)
        {
            bool press=kind==Palm.Press,rest=kind==Palm.Rest;
            if(rest)angle=angle-d*17;
            if(press&&key=="pages")angle=111;
            if(press&&key is "desk" or "screen")angle=9*d;
            Place(p,angle,.94,()=>{
                g.ScaleTransform(d,1);
                Dot(new(.32,-.52),5.1,4.81,Hex(0xedb396),.96,LineArt);
                Dot(new(.32,-1.1),4.75,4.24,Peach);
                double dy=press?7.36:rest?6.9:3.12;
                var tip=new[]{new V(-4.6,dy),new V(-.61,rest?7.5:3.68),new V(2.28,rest?6.21:3.04),new V(4.46,rest?4.34:2.36)};
                V joint(int i)=>new(-3.31+i*2.37,-.15);
                for(int i=0;i<4;i++)Line(joint(i),tip[i],LineArt,4.39-i*.19);
                for(int i=3;i>=0;i--)
                {
                    Line(joint(i),tip[i],Peach,3.36-i*.17);
                    if(i>0)Line(joint(i)+new V(-.97,1.85),tip[i]+new V(-1.36,.3),Alpha(Copper,.55),.65);
                }
                if(!rest)
                {
                    Line(new(-5.14,-.38),new(-2.09,2.04),LineArt,4.43);
                    Line(new(-4.92,-.8),new(-2.24,1.82),Peach,3.76);
                }
                Dot(new(.8,-2.53),2.69,.82,Alpha(white,.57));
            });return;
        }
        Hand(d);
    }
}
