using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Cel
{
    static readonly Color OceanNight=Hex(0x171e49),OceanBlue=Hex(0x395a8f),OceanFoam=Hex(0xd8f9ff),OceanAqua=Hex(0x72c6fc);

    // 灯笼袖的肩、肘分别锚定。手势反转时，肘上方的轮廓与白色领边不跟着翻转。
    void MarineSleeve(int d,int layer)
    {
        var atlas=doll.Iris!;
        var (cap,joint,wrist,_)=a.IrisArm(d);
        var up=joint-cap;var down=wrist-joint;
        if(layer!=2)
        {
            Place(cap,Atan2(up.Y,up.X)*180/PI-90,1,()=>{
                double h=Max(11,up.Length);
                g.ScaleTransform(d,1);
                atlas.Silk.Paint(g,260,127,24.39,(h+4.46)*1.443);
            });
        }
        if(layer==1)return;
        Dot(joint,6.63,6.43,Hex(0x272853),.61,OceanNight);
        Place(joint,Atan2(down.Y,down.X)*180/PI-90,1,()=>{
            double h=Max(5.3,down.Length);
            g.ScaleTransform(-d,1);
            atlas.Cuff!.Paint(g,769,97,23.45,(h+4.09)*1.405);
            Curve(new(-6.9,h-.88),new(-4.61,h-2.41),new(4.32,h-2.38),new(6.98,h-.98),IrisGold,.74);
            for(int p=-3;p<4;p++)Dot(new(p*2.38,h+3.57-.17*p*p),1.97,2.01,IrisPearl,.55,Hex(0x9386a4));
            Curve(new(-7.2,h+1.1),new(-5.9,h+4),new(5.9,h+4.6),new(7.4,h+.69),Alpha(white,.49),.7);
        });
    }

    bool MarineGesture(int d)
    {
        var sheet=doll.Iris!;
        var hand=d<0?a.L:a.R;
        var mode=d<0?a.HandL:a.HandR;
        var turn=d<0?a.WristL:a.WristR;
        bool cupped=d<0&&a.ShowPalm&&mode==Palm.Cup;
        if(!cupped&&mode is not (Palm.Open or Palm.Point or Palm.Fist or Palm.Peace))return false;
        var (_,_,wrist,_)=a.IrisArm(d);
        Line(wrist,hand,Hex(0x763f4b),6.61);
        Line(wrist,hand,Hex(0xffdbca),5.44);
        Place(hand,turn,key=="greeting"?1.02:.94,()=>{
            g.ScaleTransform(d,1);
            if(cupped)sheet.Peace.Paint(g,1217,797,25.61,18.43);
            else if(mode==Palm.Point)sheet.Point.Paint(g,259,868,13.48,24.58);
            else if(mode==Palm.Fist)sheet.Fist.Paint(g,757,812,15.13,17.55);
            else sheet.Wave.Paint(g,1260,309,22.67,24.12);
        });
        return true;
    }

    // 围裙的鲸鱼图案也用作书封、电脑背板与待机动作中的小鲸。
    void WhaleMark(V at,double degrees,double scale,bool live=false)
    {
        if(scale<.04)return;
        Place(at,degrees,scale,()=>{
            using var p=new GraphicsPath();
            p.AddBezier(-9,1,-9,-5,-3,-7,1,-3);
            p.AddBezier(1,-3,4,0,5,0,6,-2);
            p.AddBezier(6,-2,4,-2,3,-3,3,-6);
            p.AddBezier(3,-6,5,-6,6,-5,7,-4);
            p.AddBezier(7,-4,8,-6,9,-7,11,-7);
            p.AddBezier(11,-7,11,-4,10,-3,8,-2);
            p.AddBezier(8,-2,7,6,0,7,-5,5);
            p.AddBezier(-5,5,-7,4,-9,3,-9,1);
            p.CloseFigure();
            TintSilk(p,new(-3,-5),new(1,5),live?OceanAqua:OceanFoam,live?Hex(0x327ed0):OceanAqua,OceanBlue,.72,live?OceanFoam:OceanNight);
            var old=g.Save();g.SetClip(p);
            Dot(new(-3.08,5.23),7.28,3.48,white);
            g.Restore(old);
            Dot(new(-5,.19),.86,.98,OceanNight);Dot(new(-5.2,-.12),.28,.3,white);
            Curve(new(-7.1,1.92),new(-5.9,2.47),new(-5.1,2.61),new(-4.43,2.23),OceanNight,.47);
            Curve(new(1.16,.8),new(1.1,3.3),new(3.1,4.5),new(4.42,3.52),OceanBlue,1.82);
            double open=live?a.TideRise:1;
            if(open>.08)
            {
                foreach(int dir in new[]{-1,1})
                {
                    double x=-3+dir*(1.27+open*1.19);
                    Curve(new(-3,-5.45),new(-3,-5.7-2.93*open),new(x,-5.71-3.22*open),new(x,-5.3-1.67*open),OceanAqua,.97*open);
                    Dot(new(x,-5.41-1.81*open),.97*open,1.08*open,OceanFoam);
                }
            }
        });
    }

    void MarineVolume(bool front)
    {
        Box(new(16.15,-.86),32.72,44.66,1.32,OceanNight,1.18,OceanNight);
        Box(new(16.33,-.88),29.4,41.75,1.26,Hex(0x214571),.72,IrisGold);
        Box(new(16.72,-.79),25.72,37.82,1.25,Hex(0x213456),.58,IrisGold);
        for(int j=-1;j<=1;j++)
        {
            double y=10.9+2.31*j;
            Curve(new(6.71,y),new(13,y-4.2),new(17,y+3.76),new(26.62,y-1),j==1?IrisGold:OceanAqua,.61);
        }
        if(front)WhaleMark(new(16.4,-3.25),-6,1.01);
        else
        {
            Dot(new(16.39,-4.2),8.6,8.6,OceanBlue,.78,IrisGold);
            for(int i=0;i<8;i++){var v=Rot(new V(0,-7.05),i*45);Line(new(16.39,-4.2),new V(16.39,-4.2)+v,OceanFoam,i%2==0?.84:.38);}
            Star(new(16.39,-4.2),5.7,IrisGold,-9.23);
        }
    }

    void Pearl(V pos,double size,double opacity)
    {
        if(size<.47||opacity<.035)return;
        Dot(pos,size,size,Alpha(OceanAqua,.23*opacity),.84,Alpha(OceanFoam,.91*opacity));
        Dot(pos+new V(-size*.31,-size*.42),size*.21,size*.17,Alpha(white,opacity));
        Curve(pos+new V(.67*size,.25*size),pos+new V(.43*size,.65*size),pos+new V(.21*size,.76*size),pos+new V(-.07*size,.71*size),Alpha(OceanAqua,opacity),.88);
    }

    internal void SeaLight()
    {
        if(a.SwimArc>.02)
        {
            WhaleMark(a.Swell,-9+14*Sin(t*2-.68),1.37*a.SwimArc,true);
            for(int i=0;i<4;i++)
            {
                double phase=Act.PhaseOf(a.U*2+.25*i);
                Pearl(a.Swell+new V(18.2+7.11*Sin(t*2+i),10.8-30*phase),1.82+.71*i,Sin(phase*PI)*a.SwimArc);
            }
        }
        if(a.Spout>.01)
        {
            for(int k=0;k<7;k++)
            {
                int d=k%2==0?1:-1;
                double phase=Act.PhaseOf(a.U*1.26+k*.309);
                double opacity=Sin(phase*PI)*a.Spout;
                Pearl(new V((93+8*Sin(t*2+k))*d,32-118*phase),(.5+.5*opacity)*(2.92+k%3*1.77),opacity);
            }
            var gem=a.Face(new V(43.4,-53.87));
            Star(gem,3.97*a.Spout*Max(0,Cos(t*2-.2)),white,9);
        }
    }
}
