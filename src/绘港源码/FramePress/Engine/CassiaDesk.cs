using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal double Carriage,Feed,MachineOpen;
    internal V LeverTip=>new(52+Carriage,-25.3+8.4*ReturnPress);

    // 键盘在角色面前，机盖或纸辊在更靠近观众的一侧。回车时左手与拨杆共享落点。
    void DeskPose(V held,V relaxed)
    {
        bool code=Clip.Prop=="screen";
        double show=Gate(.042,.197,.828,.975);
        double shift=Gate(.018,.206,.819,.995);
        double engage=Gate(.117,.24,.768,.898);
        Size=show;
        Turn=code?-1.2:-.6;
        MachineOpen=Gate(.115,.252,.769,.914);
        ReturnPress=code?0:Pulse(.771,.063);
        double travel=Range(.144,.72);
        double release=Range(.723,.791);
        Carriage=9.1-20.4*travel+20.4*release;
        Feed=travel*.75+.25*release;
        Item=new V(code?-1:0,(code?66:62)-Dip+9.6*(1-show));
        V onDesk(V p)=>Item+p.Spin(Turn*PI/180);
        V press(int side,double force)
        {
            double track=Sin(Phase*1.52+side*1.62);
            double lifted=1-force;
            double yy=(code?-23.4:-18.8)-lifted*6.7+1.7*Sin(Phase*5+side*PI/2);
            return onDesk(new V(side*27.4+5.82*track+3.7*Side,yy));
        }
        L=held.To(press(-1,SideA),shift);
        R=relaxed.To(press(1,SideB),shift);
        if(code)
        {
            R=R.To(Mouth+new V(11.3,13.6),Part);
            Look=Look.To(new V(.44*Sin(Phase*1.61),.85),engage*(1-Part)*.53);
        }
        else R=R.To(onDesk(LeverTip),ReturnPress);
        HandL=shift>.49?Palm.Press:Palm.Hold;
        HandR=shift<.33?Palm.Rest:Part>.62&&code?Palm.Point:ReturnPress>.36?Palm.Hold:Palm.Press;
        Volume=1-Gate(0,.116,.892,.997);
        Codex=Codex.To(new V(-34.2,43.26),1-Volume);
        L=L.To(Codex+new V(1.4,8.9),Volume);
    }
}

internal sealed partial class Cel
{
    static readonly Color Graphite=Hex(0x212931),TealCase=Hex(0x254748),RimLight=Hex(0x88a89a),Gloss=Hex(0x9ee4d4);

    void UseMachine()
    {
        bool screen=key=="screen";
        if(z>.018)Place(at,a.Turn,z,()=>{
            double ww=screen?112:125;
            Dot(new(0,17.3),ww*.45,6.8,Alpha(Binding,.23));
            Box(new(0,15),ww-3,8.77,2.42,Hex(0x633828),1.38,Binding);
            Box(new(0,12.4),ww,6.13,1.61,Hex(0xae6038),1.11,Umber);
            Line(new(-ww*.46,11),new(ww*.46,11),Brass,.91);
            Line(new(-ww*.45,16.9),new(ww*.45,16.9),OldGold,.62);
            foreach(int d in new[]{-1,1})Dot(new(d*(ww*.5-6),16.96),1.01,1,Brass);
            Polygon(Graphite,.8,new(-38,-21),new(38,-21),new(49,10),new(-49,10));
            for(int i=-5;i<=5;i++)
            {
                var p=new V(i*6.7,-19.6);
                Box(p,5.56,2.4,.61,Hex(0x495658),.47,Ash);
                Line(p+new V(-1.9,-.76),p+new V(1.92,-.76),RimLight,.42);
            }
        });
        LongSleeve(-1,a.Volume>.1?1:0);LongSleeve(1,0);
        if(a.Volume>.012)Leather();
        if(a.Volume>.1)LongSleeve(-1,2);
        Glove(-1);Glove(1);
        if(z<.018)return;
        Place(at,a.Turn,z,()=>{
            if(screen)NotebookBack();
            else RearCarriage();
        });
        if(screen)
        {
            double power=a.MachineOpen*(.72+.14*Sin(5*t)+.1*a.SideB);
            foreach(int sign in new[]{-1,1})
            {
                var dot=a.Face(new(sign*15.9,-33.7));
                if(a.Close<.5)Dot(dot,1.48,.75,Alpha(Gloss,.39*power*(1-a.Close)));
            }
        }
    }

    // 屏幕朝向角色，观众一侧只有深色金属后盖、铰链和一盏电源灯。
    void NotebookBack()
    {
        double tilt=a.MachineOpen;
        double baseY=8.7;
        var gleam=Sin(t*1.2)*tilt;
        var baseCol=Hex(0x121d24);
        Box(new(0,10.34),96.8,5.65,1.73,baseCol,1.14,Binding);
        Box(new(0,9.4),96.5,2.74,1.21,Hex(0x455553),.6,BlackIron);
        Line(new(-46.4,8.62),new(46.5,8.62),RimLight,.67);
        double y=-9.2-21.68*tilt;
        double skew=4.1-2.72*tilt;
        using var cover=new GraphicsPath();
        cover.AddLine(P(new(-45.11,baseY)),P(new(-46.9+skew,y+3.52)));
        cover.AddBezier(P(new(-46.9+skew,y+3.52)),P(new(-47.14+skew,y+1.77)),P(new(-46.05+skew,y)),P(new(-43.85+skew,y)));
        cover.AddLine(P(new(-43.85+skew,y)),P(new(43.38-skew,y)));
        cover.AddBezier(P(new(43.38-skew,y)),P(new(46.52-skew,y)),P(new(47.26-skew,y+1.48)),P(new(46.97-skew,y+3.85)));
        cover.AddLine(P(new(46.97-skew,y+3.85)),P(new(45.18,baseY)));
        cover.CloseFigure();
        if(doll.Ocean)TintSilk(cover,new(-45,y-6),new(32,baseY+12),Hex(0x859cbd),Hex(0x365075),OceanNight,1.58,baseCol);
        else if(doll.Iris!=null)TintSilk(cover,new(-45,y-6),new(32,baseY+12),Hex(0x7862a7),Hex(0x403661),Hex(0x222141),1.58,baseCol);
        else TintSilk(cover,new(-45,y-6),new(32,baseY+12),Hex(0x476264),Hex(0x27474a),Hex(0x172933),1.58,baseCol);
        var saved=g.Save();g.SetClip(cover);
        Polygon(Alpha(Hex(0xc1d8c5),.049),0,new(-49,y),new(-13+4*gleam,y),new(-38+8*gleam,baseY),new(-49,baseY));
        Polygon(Alpha(Hex(0xe2f5d7),.032),0,new(33+7*gleam,y),new(45,y),new(45,baseY),new(3+7*gleam,baseY));
        g.Restore(saved);
        Line(new(-42+skew,y+1.15),new(42-skew,y+1.15),RimLight,.74);
        Line(new(-45.71+skew,y+4.7),new(-43.88,5.79),Hex(0x62827d),.73);
        Line(new(45.72-skew,y+4.89),new(44.05,5.77),Hex(0x0c1c23),.94);
        double hh=baseY-y;
        Place(new(0,(y+baseY)/2-.72),0,1,()=>{
            g.ScaleTransform(1,(float)(hh/40));
            Dot(default,10.02,10.02,Alpha(BlackIron,.18),.55,Alpha(OldGold,.72));
            SunSeal(default,14.55,.85);
            Dot(new(-.88,-1.23),1.15,.89,Alpha(Glow,.63+.24*gleam));
        });
        Line(new(-42.91,baseY-.16),new(42.74,baseY-.16),Graphite,1.12);
        for(int d=-1;d<2;d+=2)
        {
            var v=new V(d*31.5,baseY);
            Box(v,17.43,3.16,1.08,Hex(0x405256),.9,baseCol);
            Line(v+new V(-7,-.56),v+new V(7,-.56),DarkPaper,.75);
            for(int i=0;i<2;i++)Line(v+new V(-5.91+11.85*i,-1),v+new V(-5.91+11.85*i,1.11),Binding,.75);
        }
        Box(new(0,9.47),28.22,2.29,1.08,baseCol);
        for(int i=-4;i<5;i++)Line(new(i*2.6,9.48),new(i*2.6+1.17,9.48),Hex(0x445356),.63);
        if(tilt>.16)
        {
            var light=new V(40.92,10.62);
            double intensity=tilt*(.73+.23*Cos(t*4));
            Dot(light,3.92,2.33,Alpha(Gloss,.13*intensity));
            Line(light-new V(.84,0),light+new V(.84,0),Alpha(Gloss,intensity),1.37);
        }
    }

    // 纸背朝外，纸张进给和横向移位延续到整个字车；回车杆随手压下再弹起。
    void RearCarriage()
    {
        double press=Max(a.SideA,a.SideB);
        var steel=Hex(0x2c3131);var dark=Hex(0x191b20);
        Box(new(0,8.7),106,7.85,2.03,Ash,1.1,BlackIron);
        Box(new(0,6.23),102.47,6.8,1.73,steel,1,BlackIron);
        foreach(int d in new[]{-1,1})
        {
            Box(new(d*42,10.7),11,3.23,.94,BlackIron);
            Dot(new(d*34.4,-15),11.13,5.34,BlackIron,1.1,Cord);
            Dot(new(d*34.4,-15.62),9.6,3.82,Hex(0x555045),.75,OldGold);
            Dot(new(d*34.4,-16),3.21,1.66,OldGold,.9,Binding);
        }
        Place(new(a.Carriage,0),0,1,()=>{
            double paper=-30.84-15.17*a.Feed-.83*press;
            double curl=4.62+2.15*a.ReturnPress;
            using var leaf=new GraphicsPath();
            leaf.AddLine(P(new(-30,-14)),P(new(-30.5,paper+1.66)));
            leaf.AddBezier(P(new(-30.5,paper+1.66)),P(new(-24,paper-curl*.36)),P(new(26,paper+curl*.32)),P(new(30.32,paper)));
            leaf.AddLine(P(new(30.32,paper)),P(new(30,-14)));
            leaf.CloseFigure();
            TintSilk(leaf,new(0,paper-1),new(0,-13),TypeWhite,Sunlit,Hex(0xdfb888),1,Binding);
            Curve(new(-29.2,paper+2.26),new(-16,paper+.14),new(13,paper+1.39),new(29,paper+1.05),Hex(0xfff9e7),.87);
            for(int d=-1;d<2;d+=2)
            {
                Line(new(28*d,paper+1.5),new(27.66*d,-14),Alpha(Tan,.24),.78);
                Line(new(27*d,paper+1.8),new(26.91*d,-15),Alpha(Sunlit,.67),.57);
            }
            Box(new(0,-15.84),98.33,8.2,2.61,steel,1.34,BlackIron);
            Line(new(-47,-18.69),new(47,-18.69),Hex(0x706453),.92);
            Line(new(-34.31,-13.9),new(34.31,-13.9),OldGold,1.16);
            for(int d=-1;d<2;d+=2)
            {
                Box(new(49.95*d,-15.74),6.45,11.02,1.51,BlackIron,.93,Binding);
                Box(new(50.35*d,-15.82),3.79,9.71,1.42,OldGold,.66,Ash);
                Line(new(49.86*d,-19.65),new(49.86*d,-12.14),Glow,.77);
                Box(new(25.32*d,-19.8),4.7,6.2,1.44,steel,.97,Ash);
                Line(new(24.1*d,-22),new(26.33*d,-22),OldGold,1.07);
            }
        });
        var lever=a.LeverTip;
        Line(new(33.64+a.Carriage,-13),lever,Binding,4.43);
        Line(new(33.64+a.Carriage,-13),lever,OldGold,2.66);
        Box(lever,10.43,5.26,1.37,Coffee,1.27,Ash);
        Line(lever+new V(-3.26,-1.49),lever+new V(3.14,-1.49),Brass,.83);
        using var face=new GraphicsPath();
        face.AddBezier(-49,6,-49,-14,-42,-12,-32,-12);
        face.AddLine(-32,-12,32,-12);
        face.AddBezier(32,-12,42,-12,49,-14,49,6);
        face.AddLine(49,6,-49,6);face.CloseFigure();
        TintSilk(face,new(-49,-12.44),new(47,6),Hex(0x544033),Hex(0x2d2727),Hex(0x554337),1.19,BlackIron);
        Line(new(-41,-10.62),new(41,-10.62),OldGold,.8);
        Line(new(-45.2,4.87),new(45.2,4.87),OldGold,.76);
        foreach(int d in new[]{-1,1})
        {
            for(int i=0;i<10;i++)
            {
                double x=d*(12+i*2.98);
                Line(new(x,-6.67),new(x+1.12*d,1.21),BlackIron,1.23);
                Line(new(x+.67,-6.4),new(x+.92+1.05*d,1.04),Alpha(Brass,.24),.44);
            }
            Dot(new(42*d,-4.1),1.51,1.51,OldGold,.85,Ash);
        }
        Dot(new(0,-2.96),8.91,8.91,Binding,1.07,OldGold);
        SunSeal(new(0,-2.96),12.14,1.62);
        if(a.ReturnPress>.26)
        {
            Place(lever,-26,.92*a.ReturnPress,()=>{
                Line(new(-3.1,-2.46),new(2.6,-2.18),LineArt,5.26);
                Line(new(-3.1,-2.46),new(2.6,-2.18),Peach,3.99);
                Line(new(-1.17,-.67),new(-.38,-2.94),Lace,.71);
            });
        }
    }
}
