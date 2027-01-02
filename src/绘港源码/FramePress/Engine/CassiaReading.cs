using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal double LiftLeaf;
    internal bool UnderLip=>U>=.316&&U<.688;
    internal double HingeX=>-15.6*(1-Opening);
    internal double SpreadWidth=>32.4+2.4*Opening;
    internal double FarWing=>Ease(.29,.985,Opening);
    internal V PaperCorner=>new(-32*Cos(PI*Page)+.6,-22.1-14.4*Sin(PI*Page));

    // 从读者右手侧揭起书页，指尖绕过封面外缘，翻到对页后再扶回书角。
    void ReadingPose(V relaxed)
    {
        Opening=Gate(.039,.24,.798,.982);
        Page=Range(.363,.636);
        LiftLeaf=Gate(.322,.387,.525,.665);
        double arc=Sin(PI*Page);
        var spread=new V(.6+1.77*Side,34.3+1.23*Beat+.81*arc);
        OpenCenter=Codex.To(spread,Opening);
        CoverAngle=CoverAngle*(1-Opening)+(1.9*Side+arc)*Opening;
        V Paper(V p)=>OpenCenter+p.Spin(CoverAngle*PI/180);
        var corner=new V(HingeX+14.76*(1-Ease(0,.43,Opening))-FarWing*32.3,8.9+2.61*Opening);
        var exit=corner.To(new V(-41.8,3.9),Gate(.26,.325,.676,.745));
        var top=new V(-41.8,-11.5);
        var pinch=new V(Min(-1.8,PaperCorner.X+2.97),-17.9-7.5*arc);
        var guide=exit.To(top,Gate(.306,.36,.62,.692)).To(pinch,LiftLeaf);
        L=Paper(guide);
        R=relaxed.To(Paper(new V(HingeX+SpreadWidth-2.23,10.4-.78*arc)),Ease(.025,.86,Opening));
        HandL=UnderLip?Palm.Hold:Palm.Cup;
        HandR=Opening>.29?Palm.Hold:Palm.Rest;
        WristL=21*Opening+47*LiftLeaf;
        WristR=-37*Opening;
        Head+=new V(1.2*arc,2.21*Opening-.91*arc);
        Look=new V(Opening*(.67-.99*Range(.21,.345)+1.22*Page-1.08*Range(.62,.778)),.84*Opening-.66*arc);
        Smile+=.21*Opening;Glint=Pulse(.756,.085);
        if(Opening<.001)HandL=Palm.Hold;
    }
}

internal sealed partial class Cel
{
    // 观察方向固定在书脊一侧，封面遮住掌心，露出书口、卷起的纸边和托书的手指。
    void ReadTowardOwner()
    {
        double f=a.Opening;
        bool reaching=a.UnderLip;
        LongSleeve(-1,reaching?0:1);
        LongSleeve(1,1);
        if(reaching)Glove(-1);
        if(f<.001)Leather();
        else Place(a.OpenCenter,a.CoverAngle,doll.Iris!=null?a.Volume:1,()=>{
            var sway=Sin(t-.53)*3.76+a.Air*.21+f*3.36;
            double spine=a.HingeX;
            Place(new(spine,0),0,1,()=>{
                V b=new(6.1-5*f,19.69);
                Curve(b,b+new V(1,4.33),b+new V(sway,8.6),b+new V(sway*.6,12.42),Binding,2.86);
                Curve(b,b+new V(1,4.33),b+new V(sway,8.6),b+new V(sway*.6,12.42),Copper,1.64);
                Dot(b+new V(sway*.6,12.57),1.46,1.54,Brass,.6,Umber);
                if(a.FarWing>.025)BookBoard(-1);
                BookBoard(1);
                if(f>.1)SpineRibs(f);
            });
        });
        if(!reaching)LongSleeve(-1,2);
        LongSleeve(1,2);
        if(!reaching)Glove(-1);
        Glove(1);
    }

    void BookBoard(int side)
    {
        double f=a.Opening;
        double extent=side>0?1:a.FarWing;
        double width=a.SpreadWidth*extent;
        double keystone=-5.2*f*extent;
        double scale=1-.19*f;
        double rise=1.68*f;
        var old=g.Save();
        if(side<0)g.ScaleTransform(-1,1);
        double flip=Sin(PI*a.Page),height=7.4*f+1.31*f*(side>0?a.Page:1-a.Page);
        double seam=-23.25*scale+rise;
        double outer=seam+keystone;
        if(side>0)
        {
            double w=32.2;
            using var skew=new Matrix((float)(width/32.4),(float)(keystone/32.4),0,(float)scale,0,(float)rise);
            var state=g.Save();g.MultiplyTransform(skew);
            Box(new(w*.5+.66,-1.44),w+2.2,45.64,1.53,Wine,1.53,Binding);
            Box(new(w*.5+.38,-1.38),w+.42,43.88,1.11,Hex(0xffebc4),.72,Tan);
            for(int k=0;k<2;k++)Line(new(w-.3-.85*k,-21.34),new(w-.3-.85*k,18.8),DarkPaper,.39);
            Dot(new(1.01,20.51),1.89,1.36,Binding);
            g.Restore(state);
        }
        if(f>.016)
        {
            using var block=new GraphicsPath();
            var b=new V(0,seam+2);
            var corner=new V(width,outer-height*.74);
            var last=new V(width+1.24*f,outer+33);
            block.AddBezier(P(b),P(new(width*.18,seam-height*.96)),P(new(width*.68,outer-height*1.2)),P(corner));
            block.AddLine(P(corner),P(last));
            block.AddLine(P(last),P(new(width*.83,outer+37)));
            block.AddLine(P(new(width*.83,outer+37)),P(new(0,seam+7)));
            block.CloseFigure();
            TintSilk(block,new(0,seam),new(width+.37,outer),DarkPaper,Sunlit,TypeWhite,.86,Cord);
            for(int j=0;j<3;j++)
            {
                double off=height*(.18+.24*j);
                Curve(new(.1,seam+1.6),new(width*.29,seam-off*.97),new(width*.67,outer-off*1.34),new(width-.1,outer-.69*off),j==2?Vellum:DarkPaper,.54);
            }
            Curve(new(1,seam-1.43*f),new(width*.23,seam-height),new(width*.7,outer-height*1.28),new(width,outer-height*.77),Vellum,1.15);
            if(side>0&&flip>.002)RaisedSheet(flip);
        }
        using var map=new Matrix((float)(width/32.4),(float)(keystone/32.4),0,(float)scale,0,(float)rise);
        g.MultiplyTransform(map);
        if(side>0)FrontCover();else BackLeather();
        g.Restore(old);
    }

    void RaisedSheet(double bend)
    {
        var corner=a.PaperCorner;
        double x=corner.X,y=corner.Y-4;
        double curl=Sin(PI*a.Page+.31)*bend;
        var hinge=new V(.25,-15.3);
        var nose=new V(x,y);
        var lip=new V(x+9.26*bend,y+4.07*bend);
        using var sheet=new GraphicsPath();
        sheet.AddBezier(P(hinge),P(new(-5+1.2*x*.21,-26-7.15*curl)),P(new(x-6.7*bend,y-4.35*bend)),P(nose));
        sheet.AddBezier(P(nose),P(new(x+3.1*bend,y+3.8*bend)),P(new(x+5.61*bend,y+.76*bend)),P(lip));
        sheet.AddBezier(P(lip),P(new(x*.78+6.52*bend,y+4.79)),P(new(7*bend,-22.4)),P(hinge));
        sheet.CloseFigure();
        TintSilk(sheet,new(x-7,-31),new(x+7,-29),Hex(0xe5b484),Vellum,Sunlit,.75,Hex(0xa96036));
        Curve(nose,new(x-3.41*bend,y-1.72*bend),new(x*.66,-33.12),hinge,Sunlit,.82);
        Curve(lip,new(x+3.4*bend,y+3.93*bend),new(x+.25*bend,y+2.01),nose,DarkPaper,.54);
        if(a.LiftLeaf>.019&&a.Page<.51)
        {
            var pick=new V(x+.42,y+2.67);
            Place(pick,28+17*bend,a.LiftLeaf*(1-Ease(.26,.5,a.Page)),()=>{
                Dot(new(-1.91,.78),1.91,2.75,Peach,.7,LineArt);
                Dot(new(.95,.28),1.87,2.54,Peach,.71,LineArt);
                Line(new(.7,.32),new(1.21,-.55),white,.51);
            });
        }
    }

    void SpineRibs(double f)
    {
        double w=5.22*f;
        Box(new(.67,1.76),w,37.92,1.46,Wine,.72,Binding);
        Line(new(1.87,-15.48),new(1.87,19.17),Alpha(OldGold,.72*f),.56);
        for(int i=-1;i<2;i+=2)
        {
            Line(new(.65-w*.5,1.51+16*i),new(.65+w*.5,1.51+16*i),OldGold,1.21*f);
            Line(new(.65-w*.5,1.51+10*i),new(.65+w*.5,1.51+10*i),Glow,.71*f);
        }
        Star(new(.6,1),1.66*f,Brass);
    }

    void BackLeather()
    {
        if(doll.Ocean){MarineVolume(false);return;}
        if(doll.Iris!=null)
        {
            Box(new(16.14,-.88),32.4,44.8,1.42,Hex(0x352460),1.32,IrisInk);
            Box(new(16.41,-.87),29.95,42.74,1.18,Hex(0x403576),.82,IrisGold);
            Box(new(16.72,-.75),25.08,37.95,.6,Hex(0x292455),.6,IrisGold);
            for(int j=0;j<6;j++){var p=Rot(new V(0,8.5),j*60);Line(new(16.7,-1.2),new V(16.7,-1.2)+p,IrisGold,.53);Star(new V(16.7,-1.2)+p,1.56,IrisGold,0);}
            PrismAt(new(16.7,-1.2),4.78);
            return;
        }
        Box(new(16.17,-.9),32.45,44.76,1.75,Coffee,1.53,Binding);
        Box(new(16.08,-.75),30.65,43.07,1.31,Hex(0x5c2b21),.57,DarkPaper);
        Box(new(16.91,-.58),26.81,38.6,.71,Hex(0x41201c),.73,OldGold);
        Box(new(16.92,-.57),24.66,36.43,.62,Hex(0x53251c),.54,Wine);
        for(int d=-1;d<=1;d+=2)
        {
            Place(new(29.6,18.44*d),0,1,()=>{
                g.ScaleTransform(-1,-d);
                Polygon(OldGold,0,new(-.61,-.39),new(6.41,-.03),new(3.18,1.43),new(1.7,3.02),new(-.17,6.82));
                Dot(new(.86,.82),.81,.73,Glow);
                Curve(new(.61,6),new(2.15,2.29),new(5.86,3.3),new(5,5.69),OldGold,.61);
                Star(new(7.1,3.62),1.11,Brass,22);
            });
            Line(new(6.47,-.54+d*15.33),new(14.25,-.54+d*15.33),Tan,.8);
            Star(new(17,-.54+d*15.33),1.18,Brass);
        }
        var lozenge=new V(16.58,-.76);
        Place(lozenge,0,1,()=>{
            var c=Alpha(OldGold,.78);
            foreach(int d in new[]{-1,1})
            {
                Line(new(0,-7.01),new(d*5.45,0),c,.7);
                Line(new(0,7.01),new(d*5.45,0),c,.7);
                Dot(new(d*8.32,0),.84,.79,OldGold);
                Star(new(0,d*9.12),1.18,Brass);
            }
            Star(default,3.41,OldGold);
            Dot(default,.81,.8,Glow);
        });
    }
}
