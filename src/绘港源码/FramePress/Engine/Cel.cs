using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

// 一个动作分为背层、袖子、手持物和手指；通过腕部坐标对齐，而非在人物前景贴固定图标。
internal sealed partial class Cel
{
    readonly Graphics g;
    readonly Act a;
    readonly Cast doll;
    readonly Color edge,cloth,lit,shade,milk,skin,rose,blue,sky,leaf,cream;
    readonly Color gold=Hex(0xf5bd70),rust=Hex(0xa55d46),tea=Hex(0x743e32),red=Hex(0xef786a),white=Hex(0xfffdf9);
    readonly V l,r,at;
    readonly double u,q,up,z,t,beat;
    readonly string key;
    internal Cel(Graphics canvas,Act action)
    {
        g=canvas;a=action;doll=a.Doll;
        l=a.L;r=a.R;at=a.Item;key=a.Clip.Prop;
        u=a.U;t=a.Phase;z=a.Size;beat=a.Beat;q=a.Part;up=a.Step;
        cloth=doll.Sleeve;
        edge=doll.Paddles?doll.Outline:Mix(cloth,Hex(0x100e24),.71);
        shade=Mix(cloth,edge,.48);
        lit=Mix(cloth,Hex(0xbad5ff),.22);
        milk=doll.Cuff;skin=Mix(doll.Skin,Hex(0xffefe1),.32);
        rose=Mix(skin,Hex(0xd77c70),.44);
        int tint=Convert.ToInt32(doll.Bind.Plan.Accent[1..],16);
        blue=Mix(Hex(0x7897c2),Hex(tint),.34);
        sky=Mix(blue,Hex(0xc7f6ff),.73);
        leaf=Hex(0x63a793);cream=Hex(0xffe8b9);
    }
    static Color Hex(int rgb)=>Color.FromArgb(unchecked((int)0xff000000)|rgb);
    static Color Alpha(Color c,double f)=>Color.FromArgb((int)Clamp(f*255,0,255),c);
    static Color Mix(Color x,Color y,double f)=>Color.FromArgb((int)Rig.Blend((uint)x.ToArgb(),(uint)y.ToArgb(),(uint)(Clamp(f,0,1)*256)));
    static PointF P(V v)=>new((float)v.X,(float)v.Y);
    static V Rot(V v,double d)=>v.Spin(d*PI/180);
    void Place(V p,double angle,double scale,Action draw)
    {
        if(!(scale>.016))return;
        var old=g.Save();
        g.TranslateTransform((float)p.X,(float)p.Y);
        if(angle!=0)g.RotateTransform((float)angle);
        g.ScaleTransform((float)scale,(float)scale);
        draw();g.Restore(old);
    }
    static Pen Pen(Color c,double width)=>new(c,(float)width){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
    void Paint(GraphicsPath shape,Color color,double w=0,Color? outline=null)
    {
        if(color.A!=0)
        {
            using var fill=new SolidBrush(color);
            g.FillPath(fill,shape);
        }
        if(w<=0)return;
        using var pen=Pen(outline??edge,w);
        g.DrawPath(pen,shape);
    }
    void Dot(V p,double rx,double ry,Color color,double border=0,Color? line=null)
    {
        if(!(rx>=.14 && ry>=.14))return;
        if(border>0 && Min(rx,ry)<border*.7)
        {
            color=line??edge;
            rx+=border*.5;ry+=border*.5;border=0;
        }
        using var path=new GraphicsPath();
        path.AddEllipse((float)(p.X-rx),(float)(p.Y-ry),(float)(2*rx),(float)(2*ry));
        Paint(path,color,border,line);
    }
    void Curve(V p,V b,V c,V d,Color color,double w)
    {
        using var pen=Pen(color,w);g.DrawBezier(pen,P(p),P(b),P(c),P(d));
    }
    void Line(V from,V to,Color color,double w=1.4)
    {
        using var pen=Pen(color,w);g.DrawLine(pen,P(from),P(to));
    }
    void Box(V p,double w,double h,double radius,Color color,double border=0,Color? stroke=null)
    {
        using var path=new GraphicsPath();
        float x=(float)(p.X-w*.5),y=(float)(p.Y-h*.5),xx=x+(float)w,yy=y+(float)h;
        float d=(float)Max(.02,Min(Min(w,h),radius*2));
        path.AddArc(x,y,d,d,180,90);path.AddArc(xx-d,y,d,d,270,90);
        path.AddArc(xx-d,yy-d,d,d,0,90);path.AddArc(x,yy-d,d,d,90,90);
        path.CloseFigure();Paint(path,color,border,stroke);
    }
    void Polygon(Color c,double w,params V[] pts)
    {
        using var p=new GraphicsPath();
        p.AddPolygon(pts.Select(P).ToArray());Paint(p,c,w);
    }
    void Star(V p,double size,Color c,double turn=0)
    {
        Place(p,turn,size,()=>{
            Polygon(c,0,new(0,-1),new(.27,-.24),new(.89,0),new(.25,.24),new(0,1),new(-.25,.24),new(-.9,0),new(-.25,-.24));
        });
    }
    void Heart(V pos,double radius,Color c)
    {
        Place(pos,0,radius,()=>{
            using var p=new GraphicsPath();
            p.AddBezier(0,-.32f,-.55f,-1.38f,-1.83f,-.15f,0,.85f);
            p.AddBezier(0,.85f,1.83f,-.15f,.55f,-1.38f,0,-.32f);
            Paint(p,c,.1,Alpha(edge,.43));
        });
    }

    internal void Render(bool solo)
    {
        Face();
        if(!solo)Backdrop();
        if(!doll.Swim){Arm(-1);Arm(1);}
        if(!solo)Carry();
        if(!doll.Swim){Hand(-1);Hand(1);}
        if(!solo)Front();
    }

    void Face()
    {
        if(doll.Bind.Eyes.Length!=2)return;
        if(a.Blush>.01 && !doll.Paddles && !doll.Swim)
        {
            foreach(var eye in doll.Bind.Eyes)
            {
                var center=a.Face(doll.Local(new V(eye.X,eye.B+5.4)));
                Place(center,a.Angle,1,()=>{
                    for(int k=3;k>=0;k--)Dot(default,7+k*1.45,2.1+k*.65,Alpha(red,.106*a.Blush));
                    for(int k=-1;k<=1;k++)Line(new V(k*3-1,1),new V(k*3+.5,-1.4),Alpha(rust,.51*a.Blush),.88);
                });
            }
        }
    }

    // 两段式手臂的肘部始终沿身外侧弯折。袖口角度取自肘到腕的方向。
    void Arm(int side)
    {
        V from=a.Shoulder(side),palm=side<0?l:r;
        double d=(palm-from).Length;
        var ax=(palm-from)/Max(d,14);
        var outside=new V(.77*side,.89).Normal;
        double bend=Clamp(Sqrt(Max(0,29*29-d*d*.25)),9,24);
        double direct=Max(0,ax.X*outside.X+ax.Y*outside.Y);
        V elbow=from.To(palm,.48)+(outside-ax*(direct*.84))*(bend*.96);
        V tangent=(palm-elbow).Normal;
        if(doll.Paddles)
        {
            Fin(from,elbow,palm,side);
            return;
        }
        if(doll.Arm(side) is { } sleeve)
            Weave(sleeve,from,elbow,palm-tangent*(sleeve.Bare?2.8:5.6),side);
    }

    void Fin(V from,V elbow,V tip,int side)
    {
        double w=doll.Radius;
        var delta=(tip-from).Length;
        V ctrl=elbow.To((tip+from)*.5,.36);
        if(w<10)
        {
            Curve(from,ctrl,ctrl,tip,edge,w*2+5);
            Curve(from,ctrl,ctrl,tip,cloth,w*2);
            Curve(from+new V(-2,0),ctrl,ctrl,tip+new V(-2,-2),Alpha(white,.28),w*.48);
            return;
        }
        if(delta<30)tip=tip.To(from+new V(side*22,-24),Ease(30,6,delta));
        var normal=(tip-from).Normal.Perp;
        w*=Clamp((tip-from).Length/44,.62,1);
        ctrl=(tip+from)*.5+new V(side*3.8,3);
        using var fin=new GraphicsPath();
        var axis=(tip-from).Normal;
        var a0=from+normal*w*.69;
        var a1=from-normal*w*.69;
        var b0=tip+normal*w*.46;
        var b1=tip-normal*w*.46;
        fin.AddBezier(P(a0),P(ctrl+normal*w*1.61),P(ctrl+normal*w*1.18),P(b0));
        fin.AddBezier(P(b0),P(tip+axis*w*.53+normal*w*.39),P(tip+axis*w*.53-normal*w*.39),P(b1));
        fin.AddBezier(P(b1),P(ctrl-normal*w*1.18),P(ctrl-normal*w*1.61),P(a1));
        fin.AddBezier(P(a1),P(from-axis*w*.89-normal*w*.54),P(from-axis*w*.89+normal*w*.54),P(a0));
        var bounds=fin.GetBounds();
        using var fill=new LinearGradientBrush(bounds,Mix(cloth,white,.19),Mix(cloth,edge,.22),72f);
        g.FillPath(fill,fin);
        Paint(fin,Color.Transparent,3.3);
        var offset=normal*(-side*w*.57);
        Curve(from+offset,ctrl+offset,ctrl+offset,tip.To(ctrl,.51)+offset*.69,Alpha(white,.52),2.76);
    }

    void Hand(int side)
    {
        bool left=side<0;
        V pt=left?l:r;
        if(doll.Paddles)
        {
            if(z>.07 && key is "violin" or "flute" or "brush" or "pages" or "gift" or "cube" or "balloon" or "lunch" or "thread")
            {
                var away=(pt-a.Shoulder(side)).Normal;
                Dot(pt-away*2,doll.Radius*.47,doll.Radius*.51,cloth,1.6,edge);
            }
            return;
        }
        var type=left?a.HandL:a.HandR;
        double tilt=left?a.WristL:a.WristR;
        var fabric=doll.Arm(side);
        var skin=fabric==null?this.skin:fabric.Bare?Mix(fabric.Hand,fabric.Cloth,.56):Mix(fabric.Hand,Hex(0xffead4),.15);
        var rose=Mix(skin,Hex(0xaa473b),.37);
        var seam=Mix(rose,tea,.32);
        var line=Mix(fabric?.Rim??edge,tea,.22);
        Place(pt,tilt,fabric?.Bare==true?.81:.93,()=>{
            g.ScaleTransform(side,1);
            if(type==Palm.Open)
            {
                V[] tip=[new(-11,-4),new(-6,-12),new(.3,-15),new(6.2,-12.5),new(10.2,-7)];
                for(int k=0;k<tip.Length;k++)
                {
                    var p=tip[k];V root=new(-5.4+2.8*k,0);
                    Line(root,p,line,7);
                }
                Dot(new(0,1),8,7,skin,1.45,line);
                for(int k=0;k<tip.Length;k++)Line(new(-5.4+2.8*k,0),tip[k],skin,4.2);
                Curve(new(-6,-2),new(-2,-2),new(1,1),new(-1,3),rose,1);
                Curve(new(1,-3),new(2,-4),new(3,-4),new(5,-4),rose,.8);
            }
            else
            {
                bool pressing=type==Palm.Press,upward=type==Palm.Point || type==Palm.Peace;
                double w=type==Palm.Hold?7.4:type==Palm.Rest?6.6:7.8;
                if(upward)
                {
                    Line(new(-1,0),new(-2,-13),line,7.4);
                    Line(new(-1,0),new(-2,-13),skin,4.7);
                    if(type==Palm.Peace)
                    {
                        Line(new(1,0),new(6,-12),line,7.2);
                        Line(new(1,0),new(6,-12),skin,4.6);
                    }
                }
                Dot(new(.1,1.1),w,6.5,rose,1.5,line);
                Dot(new(0,-.2),w-.51,5.9,skin);
                if(pressing)
                {
                    Line(new(-4,3),new(-5,8),line,6.4);
                    Line(new(-4,2),new(-5,8),skin,4.15);
                    Curve(new(-7,0),new(-6,-5),new(1,-6),new(4,-4),Alpha(white,.78),1.18);
                    for(int j=0;j<2;j++)Curve(new(j*3-1,-1),new(j*3+.8,1),new(j*3+.7,3),new(j*3,5),seam,.83);
                }
                else
                {
                    double angle=type==Palm.Hold?14:type==Palm.Cup?48:3;
                    Place(new(-2,-1),angle,1,()=>{
                        for(int i=0;i<2;i++)
                        {
                            var x=2.6+i*2.85;
                            Curve(new(x-3,.4),new(x+.2,-.5),new(x+.2,3.4),new(x-1.6,6.3),seam,.98);
                        }
                        Curve(new(-4,-2),new(-5,1),new(-2,3),new(0,1),rose,2.31);
                        Line(new(-4,-1.6),new(-.8,.4),skin,2.68);
                    });
                    if(upward)Line(new(-1,1),new(-2,-8),skin,3.9);
                }
            }
        });
    }
}
