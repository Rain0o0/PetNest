using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal double Examine,GripTurn;
    internal V StonePosition=>new(-8.62,-2.19);
    internal void InstrumentPose()
    {
        switch(Clip.Prop)
        {
            case "list":
                double show=Gate(.092,.184,.801,.944);
                double work=RangeLinear(.218,.73)*2.998;
                double step=work-Floor(work);
                double motion=Ease(.081,.49,step)*(work<2?1-Ease(.58,.986,step):1);
                double bob=Sin(PI*motion);
                Item=new(-6.8,26+1.72*Side);
                Turn=-9.21+4.98*Side;
                double scan=Floor(work)+Ease(.69,.99,step);
                V F(V p)=>Item+p.Spin(Turn*PI/180);
                L=L.To(F(new(-22,7)),show);
                var wrist=F(new(26.3-10.7*motion,-9.8+9.06*Min(2,scan)+2.1*bob));
                var wait=new V(41.4+.8*Side,61.8+1.13*Sin(Phase-.43));
                R=wait.To(wrist,Gate(.032,.205,.776,.972));
                HandR=show>.25?Palm.Hold:Palm.Rest;
                HandL=show>.4?Palm.Cup:HandL;
                WristR=-7*show;
                WristL=49*show;
                Tool=R+new V(12.4+1.96*Beat,-19.2);
                Tip=R+new V(-10.05,6.33);
                InkWeight=show;
                Look=new V(.77-.58*motion,.56+.17*scan)*show;
                break;
            case "pad":
                GripTurn=Gate(.1,.19,.817,.947);
                Turn=6.7*Beat;
                L=L.To(Item+new V(-25,4.1).Spin(Turn*PI/180),GripTurn);
                R=R.To(Item+new V(25,3.2).Spin(Turn*PI/180),GripTurn);
                WristL=31*GripTurn;WristR=-31*GripTurn;
                break;
            case "folders":
                Examine=Gate(.236,.361,.463,.55);
                Item+=new V(1.13*Examine,4.84*Examine);
                var page=Item+new V(-13.18,-20.57).Spin(Turn*PI/180);
                L=L.To(page,Examine);
                R+=new V(1.13,4.84)*Examine;
                if(Examine>.21)HandL=Palm.Hold;
                break;
            case "board":
                double strike=Pulse(.56,.183);
                R=R.To(Item+StonePosition-new V(-3.3,9.6),strike);
                L=L.To(Item+new V(-46,-9),Gate(.125,.264,.763,.933));
                Look=Look.To(new V(-.27,.91),Gate(.18,.39,.711,.89));
                Part=Range(.56,.58);
                break;
        }
    }
}

internal sealed partial class Cel
{
    // 只把给观看者展示的道具画到最前；握把、夹板和纸面按实际深度遮住使用者的手指。
    void UseInstrument()
    {
        bool board=key=="board",list=key=="list";
        if(board)GameTable();
        bool frontL=a.Volume>.1||list||key=="pad";
        LongSleeve(-1,frontL?1:0);LongSleeve(1,0);
        if(list)
        {
            FinePen(a.InkWeight,false);Glove(1);
            Place(at,a.Turn,z,InspectionBack);
        }
        else if(!board)Place(at,a.Turn,z,GamepadBack);
        if(a.Volume>.012)Leather();
        if(frontL)LongSleeve(-1,2);
        if(key=="pad"&&a.GripTurn>.69)
        {
            ControllerGrip(-1);ControllerGrip(1);
        }
        else
        {
            Glove(-1);
            if(!list)Glove(1);
        }
        if(key=="pad")Front();
    }

    void MoveBundle()
    {
        Place(at,a.Turn,1,()=>{
            double f=a.Examine;
            if(f>.002)
            {
                Box(new(.3,-2.1-9*f),43,26,1.89,TypeWhite,.96,Cord);
                Line(new(-16,-12-9*f),new(14,-12-9*f),Lace,.75);
                Box(new(11.38,-14.8-9*f),12.6,5.13,.79,Pine,.88,Umber);
                Line(new(6.68,-15.32-9*f),new(15.89,-15.32-9*f),Brass,.71);
            }
            Bundle(default,true);
        });
    }

    void InspectionBack()
    {
        Box(new(-1.56,-1.98),48.63,46.78,2.14,TypeWhite,.95,Binding);
        Box(new(-.95,-1.1),49.7,47.13,2.51,DarkPaper,.77,Tan);
        Box(default,50.3,47.8,2.89,Coffee,1.43,Binding);
        Box(default,47.65,45.42,2.13,Hex(0x965231),.72,OldGold);
        Box(default,43.83,41.78,1.33,Hex(0x753c26),.62,Hex(0xbf7a45));
        for(int d=-1;d<=1;d+=2)
        {
            Dot(new(20*d,19.1),1.29,1.29,OldGold,.72,Coffee);
            Dot(new(20*d,-19.1),1.29,1.29,OldGold,.72,Coffee);
            Line(new(5.1*d,-23),new(5.1*d,-25.9),Brass,1.28);
            Box(new(24.28*d,12),2.08,7.6,.8,DarkPaper,.57,Coffee);
        }
        Box(new(0,-24.36),26.38,6.7,1.11,BlackIron,1.04,Binding);
        Box(new(0,-20.85),21.74,8.06,1.27,OldGold,.94,Binding);
        Line(new(-8.93,-23.6),new(8.7,-23.6),Glow,.79);
        Line(new(-9.11,-17.93),new(8.75,-17.93),Tan,.87);
        Dot(new(-7,-20.71),1.5,1.5,Coffee,.48,Glow);
        Dot(new(7,-20.71),1.5,1.5,Coffee,.48,Glow);
        Dot(new(0,-24.67),3.87,3.46,OldGold,.76,Umber);
        Dot(new(0,-24.89),1.82,1.71,BlackIron);
        foreach(int d in new[]{-1,1})
        {
            Line(new(0,13),new(6.5*d,8.21),Alpha(DarkPaper,.65),.67);
            Line(new(0,3),new(6.5*d,8.21),Alpha(DarkPaper,.65),.67);
        }
        Star(new(0,8.1),2.84,OldGold);
        for(int i=-1;i<=1;i+=2)
        {
            Curve(new(10*i,12),new(15*i,8),new(12*i,4),new(15*i,2),Alpha(OldGold,.58),.64);
            Line(new(16*i,14.1),new(16*i,8.2),Alpha(DarkPaper,.35),.67);
        }
    }

    void GamepadBack()
    {
        for(int d=-1;d<=1;d+=2)
        {
            Box(new(d*17.4,-11.16),15.76,8.8,3.03,Graphite,1.02,Binding);
            Box(new(d*18.3,-13.24),11.78,4.62,1.71,Hex(0x455d5a),.89,BlackIron);
            Line(new(d*14.25,-14.51),new(d*21.87,-14.51),RimLight,.71);
        }
        using var shell=new GraphicsPath();
        shell.AddBezier(-32,11,-33,-.3f,-30,-16,-16,-13.7f);
        shell.AddBezier(-16,-13.7f,-8,-12.1f,8,-12.1f,16,-13.7f);
        shell.AddBezier(16,-13.7f,30,-16,33,-.3f,32,11);
        shell.AddBezier(32,11,32,24,22,21,15,9);
        shell.AddBezier(15,9,10,5.5f,-10,5.5f,-15,9);
        shell.AddBezier(-15,9,-22,21,-32,24,-32,11);
        shell.CloseFigure();
        TintSilk(shell,new(-31,-10),new(32,10),TealCase,Hex(0x50706a),Graphite,1.4,BlackIron);
        Box(new(0,-2.25),22.57,10.07,1.81,Hex(0x253d41),.91,BlackIron);
        Line(new(-8.8,-6.13),new(8.68,-6.13),RimLight,.58);
        Line(new(-3.7,.83),new(3.7,.83),BlackIron,1.27);
        Box(new(0,-11.09),9.78,2.13,.75,BlackIron,.72,Graphite);
        double lit=.31+.63*Sin(PI*Clamp(a.In,0,1));
        Line(new(-2.64,-11.22),new(2.64,-11.22),Alpha(Glow,lit),1.02);
        for(int d=-1;d<=1;d+=2)
        {
            Dot(new(d*14.01,-8.44),1.13,1.14,BlackIron,.43,RimLight);
            Curve(new(d*14.42,8.66),new(d*19.8,2.7),new(d*13.14,-6.7),new(d*23,-12.42),Graphite,1.07);
            for(int j=0;j<4;j++)Line(new(d*20.61,j*3.34+.47),new(d*23.61,j*3.34-1.74),Graphite,.61);
        }
    }

    void ControllerGrip(int d)
    {
        V grip=d<0?l:r;
        Place(grip,a.Turn+d*11,1,()=>{
            g.ScaleTransform(d,1);
            Dot(new(.88,1.7),5.98,5.73,Peach,.86,LineArt);
            for(int i=2;i>=0;i--)
            {
                double b=i*2.65-2.43;
                var tip=new V(-5.18+i*.54+.27*Sin(3*t+d),b+1.38);
                var knuckle=new V(3.41,b-.68);
                var curl=knuckle+new V(-4.02,-1.28);
                var fold=tip+new V(1.23,-1.55);
                Curve(tip,fold,curl,knuckle,LineArt,4.24-i*.13);
                Curve(tip,fold,curl,knuckle,Peach,3.08-i*.13);
                Curve(tip+new V(.05,.78),tip+new V(1,.49),tip+new V(2,.02),tip+new V(3.33,-.19),Lace,.57);
            }
        });
    }

    void GameTable()
    {
        DeskShelf(at,z);
        Place(at,0,z,()=>{
            V grid(double i,double j)=>new(8.62*i*(1+.047*j),j*5.51-2.19);
            foreach(double y in new[]{3.3,0})
            {
                V p(double x,double row)=>grid(x,row)+new V(0,y);
                using var shape=new GraphicsPath();
                shape.AddPolygon(new[]{P(p(-4.44,-2.53)),P(p(4.44,-2.53)),P(p(4.44,2.53)),P(p(-4.44,2.53))});
                Paint(shape,y==0?Hex(0xf5be71):Tan,1.14,Umber);
            }
            for(int x=-4;x<=4;x++)Line(grid(x,-2),grid(x,2),Cord,.63);
            for(int y=-2;y<=2;y++)Line(grid(-4,y),grid(4,y),Cord,.63);
            void stone(int x,int y,bool light)
            {
                var spot=grid(x,y);
                Dot(spot+new V(0,1.17),3.61,2.48,Cord);
                Dot(spot,3.45,2.23,light?Sunlit:Graphite,.76,Binding);
                Dot(spot-new V(.81,.61),1.19,.64,light?white:RimLight);
            }
            stone(-2,-1,false);stone(1,-1,false);stone(-2,0,true);stone(0,0,false);
            stone(1,0,true);stone(2,1,false);stone(0,1,true);
            if(q>.52)stone(-1,0,true);
        });
        if(q<=.52&&a.In>.6)
        {
            var mark=r+new V(-3.43,9.79);
            Dot(mark,3.63,2.51,Sunlit,.84,Binding);
            Dot(mark+new V(.64,-.61),1.37,.63,white);
        }
    }
}
