using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    // 提箱、荡秋千和抛接均用握点反推道具位置，毽子在靴尖处改变飞行方向。
    void StageCraft(V relaxed)
    {
        string prop=Clip.Prop;
        double enter=Gate(.012,.165,.847,.994);
        if(prop=="trip")
        {
            var engage=Gate(0,.152,.868,1);
            Size=engage;
            R=relaxed.To(R+new V(6,8),engage);
            WristR=10*Side*engage;
            if(engage<.28)HandR=Palm.Rest;
        }
        if(prop=="seat")
        {
            Size=enter;
            double swing=Sin(Phase*2-.2);
            L=L.To(new V(-76,7-3*Side),enter);
            R=R.To(new V(76,7+3*Side),enter);
            WristL=68*enter;WristR=-68*enter;
            if(enter>.12)HandL=HandR=Palm.Hold;
            Look=new V(.79*swing,.48*Cos(Phase*2))*enter;
            FootL=FootR=default;
            Root=new V(22*swing,(6-19*swing*swing))*enter;
            Head+=new V(1.1*swing,-1.7*enter);
        }
        if(prop=="horse")
        {
            double rock=Sin(Phase*2-.35);
            Turn=6.6*rock;
            Item=new V(0,98-3*Cos(Phase*4));
            L=L.To(Item+new V(-43.8,-56.94).Spin(Turn*PI/180),enter);
            R=R.To(Item+new V(49.64,-56.94).Spin(Turn*PI/180),enter);
            if(enter>.16)HandL=HandR=Palm.Hold;
        }
        if(prop=="shuttle")
        {
            double kick=Pulse(.298,.104),catching=Pulse(.782,.127);
            double drop=Range(.146,.298),up=Range(.298,.548),down=Range(.548,.782);
            var launch=new V(62,13);
            double hop=Pulse(.289,.089);
            Root=new V(-5*kick,1.15*Side-7*hop);
            Dip=4*Pulse(.208,.046)+3.6*Pulse(.373,.078);
            FootL=new V(-3*kick,0);
            FootR=new V(11*kick,-9.1*kick);
            var impact=new V(21.1,164.2);
            var top=new V(106,-72);
            var hand=launch+new V(7*catching,-4-9*catching);
            L=L.To(new V(-57,17+6.5*Sin(Phase*2)),enter);
            R=R.To(hand+new V(12*drop*(1-down),10*drop*(1-down)),enter);
            if(enter>.2){HandL=Palm.Open;HandR=Palm.Cup;}
            Item=(launch-new V(0,11)).To(impact,drop*drop)+new V(12*Sin(PI*drop),0);
            Item=Item.To(top,1-(1-up)*(1-up))+new V(27*Sin(PI*up),0);
            Item=Item.To(hand-new V(0,9),down*down);
            Turn=8+34*Sin(Phase*2)-21*up;
            Look=(Item-new V(0,-31)).Normal*enter;
            Angle=-3+5.6*Side+6*hop;
            Head=new V(2.4*enter,5.1*kick-4*up*(1-down));
            Close=Pulse(.33,.044);
            Smile=.56*enter+.4*catching;
            Speak=.72*Pulse(.536,.086);
            Size=Gate(.062,.117,.868,.957);
        }
    }
}

internal sealed partial class Cel
{
    static readonly Color Pine=Hex(0x315d51),Mint=Hex(0x93b5a2),Forest=Hex(0x163d39);

    void SuitcaseGold()
    {
        Place(r,a.Turn,.94*z,()=>{
            Color hide=Hex(0x703521);
            Box(new(0,8),22,16,5,hide,1.4,Binding);
            Box(new(0,9),15,10,2.5,Hex(0xf9ce91),.95,Umber);
            Line(new(-8,2.22),new(8,2.22),OldGold,1.47);
            Box(new(.16,29.39),55,36.21,5.23,Hex(0x763a2c),1.39,Ash);
            Box(new(0,27.69),54.2,32.5,4.76,Hex(0xb8623a),1.03,Umber);
            Box(new(0,28.2),50.4,28.53,2.23,Hex(0x974827),.68,Brass);
            Line(new(-25,19.4),new(25,19.4),Umber,1.33);
            for(int d=-1;d<2;d+=2)
            {
                Box(new(15.6*d,28.05),5.51,34.32,1.13,Coffee,.94,Binding);
                Box(new(15.6*d,20.77),7.19,5.71,.73,OldGold,.65,Umber);
                Box(new(15.6*d,20.55),4.32,3.29,.46,Coffee,.45,Glow);
                Line(new(15.6*d,18.97),new(15.6*d,20.62),Glow,.88);
                for(int j=0;j<3;j++)Dot(new(15.6*d,29+3.4*j),.59,.59,Brass);
                for(int h=0;h<2;h++)
                {
                    var p=new V(23.68*d,h==0?15.07:40.51);
                    Box(p,6.02,5.7,1.22,OldGold,.8,Umber);
                    Dot(p,1,1,Glow,.56,Umber);
                }
            }
            Place(new(-3.41,31),-12,1,()=>{
                Box(default,19,13,.4,Vellum,.63,Cord);
                Box(new(0,.16),16,10,.11,Mint,.44,Copper);
                Dot(new(3.95,-2.13),1.67,1.63,Glow);
                Polygon(Pine,0,new(-8,4.82),new(-2.41,-2.43),new(4,4.82));
                Polygon(Forest,0,new(-1.83,4.81),new(4.08,-.12),new(8,4.81));
            });
            Place(new(7,29.2),8+5*Sin(t*3),1,()=>{
                Line(new(-1,-18),new(1,-4),Brass,.97);
                Box(default,11,14,2,TypeWhite,.76,Cord);
                SunSeal(default,8.9,10);
                Dot(new(0,-5),.93,.93,Tan);
            });
        });
    }

    void Bundle(V center,bool chosen)
    {
        var baseColor=chosen?Pine:Hex(0xbe7846);
        var pale=chosen?Mint:Glow;
        Place(center,0,1,()=>{
            Box(new(-11,-14.2),21.8,6.41,1.8,baseColor,1.04,Binding);
            Line(new(-18,-15.05),new(-6.1,-15.05),pale,1.06);
            Box(default,45.3,28.62,2.41,baseColor,1.14,Binding);
            Box(new(0,-2.07),42,20.83,1.34,Vellum,1.06,Umber);
            for(int i=0;i<3;i++)Line(new(-20,-10.3+1.81*i),new(20,-10.81+1.73*i),DarkPaper,.61);
            Box(new(0,2.9),45.5,22.6,1.84,baseColor,1.16,Binding);
            Box(new(0,2.7),41.75,19.2,1.06,Color.Transparent,.78,pale);
            Box(new(-3,1.73),21.6,8.66,.38,TypeWhite,.65,Binding);
            Line(new(-11.12,.01),new(5.82,.01),Tan,.72);
            Line(new(-11.04,3.41),new(-2.3,3.41),Cord,.72);
            Line(new(13.74,-13.69),new(13.74,13.6),Glow,1.41);
            Dot(new(13.74,5.19),4.63,4.54,Wine,.8,Umber);
            SunSeal(new(13.74,5.19),6.2,4);
        });
    }

    void BundleShelf()
    {
        Place(new(0,51),0,z,()=>{
            Box(new(0,25.7),124,5.62,1.62,Coffee,1.31,Ash);
            Line(new(-59.76,24.18),new(59.82,24.18),Brass,.87);
            Bundle(new(-34,10),true);Bundle(new(-34,6),false);
            Bundle(new(35,8),false);
            if(q<=.01)Bundle(new(up<.5?-34:35,2),true);
        });
    }

    void GardenSeat()
    {
        if(z<.035)return;
        double deck=a.Doll.Ocean?175.6-.8*a.Dip:a.Doll.Iris!=null?175.7-.8*a.Dip:187-a.Dip;
        double show=Ease(.11,.93,z);
        for(int d=-1;d<=1;d+=2)
        {
            var p=d<0?l:r;var bottom=new V(d*87*show,deck+3.37*(1-show));
            var ring=new V(98*d-a.Root.X,-119-a.Root.Y);
            var brass=Alpha(OldGold,show);
            var under=Alpha(Binding,show);
            foreach(var w in new[]{3.92,2.27,.82})
            {
                var col=w>3?under:w>1.5?brass:Alpha(Glow,show);
                Line(bottom,p,col,w);
                Line(p,ring,col,w);
            }
            Place(ring,0,show,()=>{
                Dot(default,5.34,5.5,Color.Transparent,3.25,Umber);
                Dot(default,5.2,5.23,Color.Transparent,1.71,Brass);
                for(int i=0;i<4;i++)
                {
                    var side=i%2==0?1:-1;
                    var v=new V(side*5.6+.17*a.Root.X,10+4.73*i);
                    Place(v,-.55*a.Turn+side*41,1,()=>{
                        Dot(default,2.51,5.41,Pine,.71,Forest);
                        Line(new(0,-3),new(0,4),Mint,.73);
                    });
                }
                SunSeal(new(0,16),13.61,0);
            });
            Place(bottom,0,show,()=>{
                Dot(new(0,-4),3.81,4.36,Copper,1,Umber);
                Line(new(-3.21,-5.64),new(3.38,-5.64),Glow,.77);
                Line(new(-3.21,-3.16),new(3.38,-3.16),Glow,.77);
            });
        }
        Place(new(0,deck+3.37),0,show,()=>{
            Box(default,191,9.32,2.31,Coffee,1.41,Binding);
            Box(new(0,-2.1),190,4.82,1.36,Hex(0xc57443),.85,Umber);
            Line(new(-90,-2.97),new(90,-2.97),Glow,.98);
            for(int j=-3;j<4;j++)Star(new(j*23,2.05),1.52,Brass);
        });
    }

    void Carousel()
    {
        Place(at,a.Turn,z*1.46,()=>{
            var chestnut=Hex(0x9b4724);
            Curve(new(-73,29),new(-47,64),new(51,64),new(78,27),Binding,10.72);
            Curve(new(-73,29),new(-47,64),new(51,64),new(78,27),Copper,8.44);
            Curve(new(-73,28),new(-47,63),new(51,63),new(78,26),Glow,2.33);
            for(int d=-1;d<=1;d+=2)
            {
                Line(new(27*d,3),new(47*d,45),Binding,10.1);
                Line(new(27*d,3),new(47*d,45),chestnut,7.91);
                Line(new(27*d-2,3),new(47*d-2,45),OldGold,1.61);
                Dot(new(47*d,45),5.35,4.38,Binding,1.2,Brass);
            }
            Curve(new(-33,-5),new(-57,-32),new(-60,-8),new(-77,7),Umber,12.35);
            Curve(new(-33,-5),new(-57,-31),new(-60,-7),new(-77,6),Copper,9.97);
            Curve(new(-33,-6),new(-57,-36),new(-60,-8),new(-77,5),Brass,1.69);
            using var outline=new GraphicsPath();
            outline.AddBezier(-43,-11,-18,-19,12,-5,19,-19);
            outline.AddBezier(19,-19,25,-41,21,-58,47,-62);
            outline.AddBezier(47,-62,65,-63,78,-45,78,-39);
            outline.AddBezier(78,-39,74,-29,67,-35,53,-37);
            outline.AddBezier(53,-37,46,-33,58,14,39,17);
            outline.AddBezier(39,17,2,23,-38,17,-43,11);
            outline.AddBezier(-43,11,-50,8,-50,-5,-43,-11);
            outline.CloseFigure();
            TintSilk(outline,new(2,-36),new(1,19),DarkPaper,TypeWhite,Hex(0xe5a25f),1.48,Binding);
            for(int i=0;i<6;i++)
            {
                var c=new V(20+.79*i*i,-18-i*8.17);
                Dot(c,6.58,5.52,chestnut,1,Umber);
                Curve(c+new V(-5,0),c+new V(-1,-3),c+new V(2,1),c+new V(2,-2),OldGold,.91);
            }
            Polygon(Tan,1,new(43,-59),new(42,-74),new(53,-62));
            Dot(new(54,-51),2.13,2.74,Ash);Dot(new(53.5,-52.01),.8,.8,white);
            Dot(new(72,-41),1.65,1.43,Copper);
            Line(new(65,-57),new(58,-36),Pine,4.06);
            Line(new(65,-57),new(58,-36),Brass,1.23);
            Curve(new(57,-39),new(9,-12),new(-1,-4),new(-30,-39),Umber,3.22);
            Curve(new(57,-39),new(9,-12),new(-1,-4),new(-30,-39),Brass,1.32);
            Box(new(-3,-1.4),44,23.7,5.86,Pine,1.07,Ash);
            Box(new(-3,-3.13),40,21.6,4.64,Forest,.81,Glow);
            SunSeal(new(-3,-1.98),15.38,0);
            Line(new(16,-37),new(48,-37),Cord,5.63);
            Line(new(16,-38),new(48,-38),Glow,1.35);
            Dot(new(15,-37),4,4,Copper,1,Umber);
            Dot(new(48,-37),4,4,Copper,1,Umber);
        });
    }

    // 两条互补的弧线共用抛出和接住的位置，最高处留出画布上沿。
    void Jewels()
    {
        for(int i=0;i<3;i++)
        {
            double k=Act.PhaseOf(2*q+i/3d);
            bool high=k<.5;
            double f=high?2*k:2*k-1;
            var start=high?l:r;var end=high?r:l;
            double arc=Sin(PI*f);
            double x=high?-30*Sin(Tau*f):0;
            var center=start.To(end,.5-.5*Cos(PI*f))+new V(x,-11-(high?140:7.43)*arc);
            center=new V(center.X,Max(center.Y,-137-a.Root.Y));
            Color tone=i==0?Copper:i==1?Pine:Hex(0xe2a756);
            Place(center,520*f,z,()=>{
                Dot(new(0,0),9.21,9.21,Mix(tone,Binding,.34),1.07,Binding);
                Dot(new(-.77,-.78),7.93,7.93,tone);
                Dot(new(-2.16,-2.21),4.49,4.78,Mix(tone,Vellum,.25));
                Curve(new(-6.81,5.1),new(-1.41,6.59),new(7.56,-2),new(6.86,-5.68),Glow,1.46);
                Dot(new(-3.99,-4.18),1.94,1.66,white);
                Star(new(2.31,1.1),2.38,Glow);
            });
        }
    }

    void Feather()
    {
        Place(at,a.Turn,z,()=>{
            for(int i=-1;i<=1;i++)Place(new(0,0),i*25,1,()=>{
                Dot(new(0,-12),3.37,9.29,i==0?Copper:Pine,.9,Umber);
                Line(new(0,-1),new(0,-18),Glow,.78);
                for(int j=0;j<3;j++)
                {
                    double y=-7-j*3.37;
                    Line(new(0,y),new(2.58,y-3),TypeWhite,.66);
                    Line(new(0,y),new(-2.58,y-3),TypeWhite,.66);
                }
            });
            Dot(default,5.9,3.72,OldGold,.96,Umber);
            Box(new(0,-3.09),9.84,4.05,1.91,Binding,.91,Tan);
            Line(new(-3.11,-3.1),new(3.12,-3.1),Glow,.91);
        });
        double flash=a.Pulse(.298,.06);
        if(flash>.06)for(int i=-1;i<2;i++)Star(new V(26+i*14,165-i*i*7),flash*4.2,Brass,30*i);
    }
}
