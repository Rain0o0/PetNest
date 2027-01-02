using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

internal sealed partial class Act
{
    internal double InkWeight,SheetSpin,ShowSpring;
    internal int StrokeCount=>Clip.Prop=="scroll"?SpringInk.Length:3;
    internal V[] InkStroke(int i)
    {
        if(Clip.Prop=="scroll")return SpringInk[i];
        if(Clip.Prop=="ledger")return TickMark(i);
        var marks=new V[36];
        for(int k=0;k<marks.Length;k++)
        {
            double w=Sin(2.41*k+i*.78);
            marks[k]=new V(-24.74+k*1.31,-11+10.13*i+2.73*w+1.26*Cos(.65*k+i*.62));
        }
        return marks;
    }

    // 笔尖、字迹和手共用同一纸面投影。写字时页首离人更远，展示春联时才把纸转向外侧。
    internal V OnSheet(V p)
    {
        var rotated=p.Spin((1-SheetSpin)*PI);
        double shrink=1/(1-.0038*rotated.Y*(1-ShowSpring));
        double depth=(Clip.Prop=="scroll"?.555:.444)*(1-ShowSpring)+.96*ShowSpring;
        var plane=new V(rotated.X*shrink,rotated.Y*shrink*depth);
        return Item+plane.Spin(Turn*PI/180)*Size;
    }

    internal void WritingPose()
    {
        bool scroll=Clip.Prop=="scroll",ledger=Clip.Prop=="ledger";
        double flip=scroll?Range(.636,.824):0;
        double raise=scroll?Gate(.793,.858,.913,.976):0;
        ShowSpring=raise;SheetSpin=flip;
        Size=scroll?Gate(.043,.133,.929,.997):Gate(.033,.142,.838,.981);
        double reach=scroll?Gate(.053,.136,.912,.987):Gate(.04,.174,.804,.94);
        double work=scroll?Gate(.072,.131,.609,.68):Gate(.067,.176,.797,.926);
        InkWeight=scroll?Gate(.086,.139,.597,.676):Gate(.077,.167,.804,.886);
        double n=RangeLinear(scroll?.132:.183,scroll?.593:.783)*StrokeCount;
        int idx=Min(StrokeCount-1,(int)n);
        var line=InkStroke(idx);
        double part=Min(1,n-idx);
        double contact=scroll?.81:ledger?.61:.73;
        double ink=Ease(0,contact,part)*(line.Length-1);
        int k=Min(line.Length-2,(int)ink);
        double lift=Ease(contact,1,part);
        var pos=line[k].To(line[k+1],ink-k);
        var next=idx+1<StrokeCount?InkStroke(idx+1)[0]:line[^1]+new V(-8,1);
        pos=pos.To(next,lift);
        Part=ink;Step=idx;
        Item=new V(-.92*Side,56.4-Dip-28*raise);
        Turn=(ledger?-3.14:scroll?0:-4.72)+.89*Side;
        var contactPoint=OnSheet(pos)-new V(0,5.3*Bump(lift)+2.73*lift*(idx==StrokeCount-1?1:0));
        var shaft=scroll?new V(13.61+2.82*Beat,-35.24):new V(24.67+3.03*Beat,-27.9);
        double lean=(scroll?.42:.52)*Tanh((Item.X-contactPoint.X-(ledger?7.4:0))*(scroll?.066:.039));
        shaft=shaft.Spin(lean*work);
        var palm=contactPoint+shaft*.407;
        var away=new V(47.14,13.77);
        var palmRight=away.To(palm,work);
        var support=OnSheet(new(scroll?30.19:38.14,4.58+5.56*Side));
        if(scroll)
        {
            V Handle(int side)
            {
                var toward=new V(side,side*.42*Sin(PI*flip)).Spin((SheetSpin-1)*PI);
                var scale=Min(34.6/Max(.01,Abs(toward.X)),22.6/Max(.01,Abs(toward.Y)));
                return OnSheet(toward*scale)-new V(0,2.31*(1-raise));
            }
            support=support.To(Handle(-1),Range(.576,.65));
            palmRight=palmRight.To(Handle(1),Range(.606,.679));
        }
        else support+=new V(-1,1.37*Sin(Phase*2));
        L=L.To(support,reach);
        R=R.To(palmRight,reach);
        Tip=R-shaft*.407;Tool=R+shaft*.593;
        if(reach>.42)
        {
            HandL=scroll?Palm.Cup:Palm.Press;HandR=Palm.Hold;
            WristR=scroll?-15+5*Beat:-7;
            WristL=scroll?32:9;
        }
        double track=(contactPoint.X-Item.X)*work;
        Look=new V(Clamp(track/23,-1,1),.95*work+.4*raise);
        Head=new V(-1.71+.21*track+1.35*Side,5.22*work-.38+1.33*Beat);
        Angle=-4.3+track*.08+1.68*Side;
        if(scroll){Smile=.25+.54*raise;Close=Pulse(.664,.05)+.08*work;}
    }

    double RangeLinear(double lo,double hi)=>Clamp01((U-lo)/(hi-lo));
}

internal sealed partial class Cel
{
    // 桌面在袖子下，笔在手心下，笔帽、笔杆和笔锋使用同一条轴。
    void WriteTowardOwner()
    {
        bool raised=key=="scroll"&&u>.801&&u<.956;
        if(z>.021)
        {
            double visibility=key=="scroll"?a.Gate(.03,.13,.77,.868):z;
            if(key=="scroll")
            {
                Place(new(0,57-a.Dip),0,1,()=>{
                    g.ScaleTransform(1,(float)(1.15+.69*Sin(a.SheetSpin*PI)));
                    DeskShelf(default,visibility);
                });
            }
            else DeskShelf(new(0,57-a.Dip),visibility);
            if(key=="scroll"){if(!raised)SpringPaper();}
            else NotebookPaper(key=="ledger");
        }
        LongSleeve(-1,a.Volume>.1?1:0);LongSleeve(1,0);
        if(a.Volume>.012)Leather();
        if(a.Volume>.1)LongSleeve(-1,2);
        if(raised)SpringPaper();
        if(a.InkWeight>.02)FinePen(a.InkWeight,key=="scroll");
        Glove(-1);Glove(1);
    }

    void DeskShelf(V center,double weight)
    {
        Place(center,0,weight,()=>{
            Box(new(0,13.64),112.76,8.38,1.63,Coffee,1.06,Binding);
            Polygon(Hex(0x985136),1.22,new(-46.21,-14.17),new(46.21,-14.17),new(56.83,11.03),new(-56.83,11.03));
            Box(new(0,11.66),114.26,3.69,1.33,Tan,.92,Umber);
            Line(new(-55,11.34),new(55,11.34),Brass,.93);
            Line(new(-51,16.24),new(51,16.24),OldGold,.61);
            for(int d=-1;d<2;d+=2)Dot(new(51.21*d,14.72),1.1,1.08,Brass);
        });
    }

    void SheetQuad(double halfX,double halfY,double y,Color color,Color border,double weight=1)
    {
        var v=new V(0,y*z);
        using var path=new GraphicsPath();
        path.AddPolygon(new[]{P(a.OnSheet(new(-halfX,-halfY))+v),P(a.OnSheet(new(halfX,-halfY))+v),P(a.OnSheet(new(halfX,halfY))+v),P(a.OnSheet(new(-halfX,halfY))+v)});
        Paint(path,color,weight*z,border);
    }

    void SheetLine(V p,V end,Color color,double weight=.78)
    {
        Line(a.OnSheet(p),a.OnSheet(end),color,weight*z);
    }

    void NotebookPaper(bool ledger)
    {
        double w=ledger?42:40;
        SheetQuad(w+1.61,24.22,3.45,ledger?Pine:Coffee,Binding,1.31);
        SheetQuad(w+.64,23.16,2.18,DarkPaper,Cord,.89);
        SheetQuad(w+.38,22.92,1.02,TypeWhite,DarkPaper,.67);
        SheetQuad(w,22.31,0,Sunlit,Cord,1.13);
        SheetLine(new(-37.7,-16.86),new(37.81,-16.86),DarkPaper,.85);
        if(ledger)
        {
            foreach(double x in new[]{-7.28,18.41})SheetLine(new(x,-17),new(x,17.3),Mint,.89);
            for(int i=0;i<3;i++)
            {
                var y=9*i-9.92;
                SheetLine(new(-37.12,y+4.62),new(37.33,y+4.62),Mint,.89);
                var mark=a.OnSheet(new(-30.83,y));
                Dot(mark,3.13*z,1.53*z,Brass,.66*z,Cord);
                Dot(mark-new V(.63*z,.13*z),1.42*z,.72*z,TypeWhite);
                SheetLine(new(-24.94,y),new(-15.55+i*2.02,y),Tan,1.36);
                SheetLine(new(21.24,y),new(32.12-i*2.24,y),Pine,1.09);
            }
            SheetLine(new(-36,16.8),new(36,16.8),OldGold,.84);
        }
        else
        {
            SheetLine(new(-30.87,-18),new(-30.87,17),Lace,.84);
            for(int i=0;i<3;i++)SheetLine(new(-32.56,-6.45+i*10.27),new(34.21,-6.45+i*10.27),Mint,.66);
            for(int i=-2;i<=2;i++)
            {
                var edge=a.OnSheet(new(-40.41,i*8.22));
                var hole=a.OnSheet(new(-35.14,i*8.22));
                Dot(hole,1.31*z,.81*z,Binding);
                Curve(edge+new V(2.4*z,1.2*z),edge+new V(3*z,-3.21*z),hole-new V(0,3.18*z),hole,Umber,1.86*z);
                Curve(edge+new V(2.4*z,.91*z),edge+new V(3*z,-3.64*z),hole-new V(0,3.4*z),hole,Brass,.85*z);
            }
        }
        InkPath(ledger?Pine:Hex(0x6a4733),ledger?2.21:1.06);
    }

    void InkPath(Color shade,double pen)
    {
        for(int i=0;i<=up&&i<a.StrokeCount;i++)
        {
            V[] marks=a.InkStroke(i);
            for(int k=0;k<marks.Length-1;k++)
            {
                if(key=="memo"&&k%10 is 7 or 8)continue;
                double weight=i<up?1:Clamp(q-k,0,1);
                if(weight>.01)SheetLine(marks[k],marks[k].To(marks[k+1],weight),shade,pen);
            }
        }
    }

    void SpringPaper()
    {
        SheetQuad(34.57,23.58,1.64,Wine,Binding);
        SheetQuad(34.57,23.58,0,Hex(0xb73824),Umber,1.1);
        SheetQuad(31.44,21.06,0,Color.Transparent,Brass,.81);
        for(int side=-1;side<2;side+=2)
        {
            var p=a.OnSheet(new(34.56*side,-25.28));
            var end=a.OnSheet(new(34.56*side,25.28));
            Line(p,end,Binding,6.43*z);
            Line(p,end,Hex(0x72251b),4.61*z);
            SheetLine(new(33.48*side,-22.32),new(33.48*side,22.32),OldGold,1.34);
            Dot(p,2.41*z,1.69*z,Glow,.72*z,Umber);
            Dot(end,2.41*z,1.69*z,OldGold,.72*z,Umber);
            foreach(int s in new[]{-1,1})
            {
                SheetLine(new(23.64*side,18.22*s),new(28.31*side,18.22*s),Glow,.76);
                SheetLine(new(28.31*side,18.22*s),new(28.31*side,11.49*s),Glow,.76);
                Star(a.OnSheet(new(25.56*side,14.14*s)),1.9*z,Brass,90*a.SheetSpin);
            }
        }
        InkPath(Hex(0xffe8ab),1.35+1.36*a.ShowSpring);
    }

    void FinePen(double amount,bool brush)
    {
        var v=(a.Tool-a.Tip).Normal;
        var nib=r.To(a.Tip,amount);
        var cap=r.To(a.Tool,amount);
        Line(nib,cap,Binding,4.31*amount);
        Line(nib+v*3.1*amount,cap,brush?Coffee:Pine,3.18*amount);
        Line(nib+v*3.88*amount,nib+v*8.2*amount,Brass,3.34*amount);
        Line(cap-v*4.13*amount,cap-v*2.25*amount,OldGold,3.24*amount);
        Line(nib-v*.15,nib+v*4.14*amount,brush?Ash:OldGold,1.81*amount);
        if(brush)Dot(cap,2.22*amount,2.28*amount,Copper,.87*amount,Umber);
        else
        {
            Line(cap-v*1.62*amount,cap,Glow,2.65*amount);
            Line(cap-v*9.42*amount+v.Perp*1.69*amount,cap-v*2.21*amount+v.Perp*1.73*amount,Brass,.74*amount);
        }
    }
}
