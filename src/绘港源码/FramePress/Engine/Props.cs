using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using static System.Math;

namespace PetNest.Frames;

// 道具与原画共用动作时钟，近景放在脚边或画面两侧，让出表情区域。
internal sealed partial class Props
{
    readonly Graphics g;
    readonly Color ink=Color.FromArgb(38,56,74),paper=Color.FromArgb(255,250,227),
        amber=Color.FromArgb(255,191,75),red=Color.FromArgb(245,113,99),mint=Color.FromArgb(132,224,190),
        blue=Color.FromArgb(107,179,236),lilac=Color.FromArgb(186,153,221),cream=Color.FromArgb(247,219,165),
        green=Color.FromArgb(63,153,108),accent;
    readonly Pose body;
    readonly Clip clip;
    readonly double u,t,s,c,b,k,d,floor,face,palm,center;
    readonly double gripX,gripY;
    readonly double span,voiceY,voiceX,clearance;
    readonly int side;
    internal Props(Graphics canvas,Skeleton skeleton,Clip a,Pose pose,double mask)
    {
        var frame=skeleton.Picture.Bounds;
        var m=skeleton.Plan;
        g=canvas;clip=a;body=pose;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        int rgb=int.Parse(m.Accent.AsSpan(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
        accent=Color.FromArgb(rgb>>16,rgb>>8&255,rgb&255);
        if(accent.GetBrightness()>.84f || accent.GetBrightness()<.14f)accent=Color.FromArgb(46,137,143);
        u=pose.U;t=Tau*u;s=Sin(t);c=Cos(t);b=Sin(t*a.Beats);k=Cos(t*a.Beats);
        d=(1-c)*.5;
        face=frame.Top+frame.Height*m.Head![1];
        (voiceX,voiceY)=skeleton.Lips(pose);
        clearance=mask;
        double gap=clip.Prop switch
        {
            "screen" or "list" or "folders"=>114,"pages" or "flute" or "memo" or "violin"=>98,
            "desk" or "board" or "knock" or "ledger" or "cloth" or "scroll" or "cube" or "thread"=>82,
            "run" or "trip" or "tracks"=>0,"bed"=>50,"heart" or "drums"=>97,"coins"=>86,
            _=>clip.Group=="饭桌"?121:68
        };
        floor=Clamp(mask+gap,frame.Bottom,332);
        palm=m.Hands is {Length:>0}?Clamp(frame.Top+frame.Height*m.Hands.Average(a=>a[1]+(clip.Prop=="desk"?Min(.068,a[3]):a[3])),floor-77,floor-32):floor-52;
        center=m.Hands is {Length:2}?Clamp(frame.Left+frame.Width*m.Hands.Average(a=>a[0]),162,219):192;
        span=m.Hands is {Length:2}?Clamp(Abs(m.Hands[1][0]-m.Hands[0][0])*frame.Width*.5,26,69):49;
        if(m.Hands is {Length:>0} && clip.Prop is "memo" or "ledger" or "scroll")
        {
            var grip=m.Hands.MaxBy(v=>v[0])!;
            side=grip[0]<.5?-1:1;
            gripX=Clamp(frame.Left+frame.Width*grip[0]-center,-96,96);
            gripY=Clamp(frame.Top+frame.Height*(grip[1]+.57*grip[3]),Max(mask+12,palm-43),Max(mask+12,palm+4));
        }
    }
    static float F(double x)=>(float)x;
    static PointF Pt(double x,double y)=>new(F(x),F(y));
    static Color Fade(Color color,double f)=>Color.FromArgb((int)Clamp(255*f,0,255),color);
    Color Hue(int i)=>Abs(i%6) switch{0=>red,1=>amber,2=>mint,3=>blue,4=>lilac,_=>accent};
    void At(double x,double y,double rotation,double size,Action draw)
    {
        if(size<=.02)return;
        var state=g.Save();
        g.TranslateTransform(F(x),F(y));g.RotateTransform(F(rotation));g.ScaleTransform(F(size),F(size));
        draw();g.Restore(state);
    }
    Pen Stroke(Color color,double weight)=>new(color,F(weight)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
    void Line(double x,double y,double xx,double yy,Color color,double thickness=3)
    {
        using var p=Stroke(color,thickness);g.DrawLine(p,Pt(x,y),Pt(xx,yy));
    }
    void Oval(double x,double y,double w,double h,Color color,double border=2.8)
    {
        if(w<.01 || h<.01)return;
        using var brush=new SolidBrush(color);
        var bounds=new RectangleF(F(x-w),F(y-h),F(w*2),F(h*2));g.FillEllipse(brush,bounds);
        if(border>0){using var p=Stroke(ink,border);g.DrawEllipse(p,bounds);}
    }
    void Dot(double x,double y,double r,Color color,double border=2.5)=>Oval(x,y,r,r,color,border);
    void Box(double x,double y,double width,double height,double radius,Color color,double border=2.8)
    {
        float w=F(width),h=F(height),l=F(x),a=F(y),z=F(Min(Min(w,h),radius*2));
        using var path=new GraphicsPath();
        path.AddArc(l,a,z,z,180,90);path.AddArc(l+w-z,a,z,z,270,90);
        path.AddArc(l+w-z,a+h-z,z,z,0,90);path.AddArc(l,a+h-z,z,z,90,90);path.CloseFigure();
        using var brush=new SolidBrush(color);g.FillPath(brush,path);
        if(border>0){using var p=Stroke(ink,border);g.DrawPath(p,path);}
    }
    void Poly(Color color,params double[] coords)
    {
        var pts=new PointF[coords.Length/2];
        for(int j=0;j<pts.Length;j++)pts[j]=Pt(coords[2*j],coords[2*j+1]);
        using var brush=new SolidBrush(color);g.FillPolygon(brush,pts);
        using var p=Stroke(ink,2.6);g.DrawPolygon(p,pts);
    }
    void Arc(double x,double y,double w,double h,double start,double angle,Color color,double weight=3)
    {
        using var p=Stroke(color,weight);
        g.DrawArc(p,F(x-w),F(y-h),F(2*w),F(2*h),F(start),F(angle));
    }
    void Star(double x,double y,double r,Color color)
    {
        if(r<2)return;
        Poly(color,x-r,y,x-r*.25,y-r*.27,x,y-r,x+r*.25,y-r*.27,x+r,y,x+r*.25,y+r*.27,x,y+r,x-r*.25,y+r*.27);
    }
    void Heart(double x,double y,double r,Color color)
    {
        if(r<2)return;
        At(x,y,0,r/12,()=>
        {
            using var path=new GraphicsPath();
            path.AddBezier(0,10,-24,-6,-7,-19,0,-8);
            path.AddBezier(0,-8,7,-19,24,-6,0,10);
            using var fill=new SolidBrush(color);g.FillPath(fill,path);
            using var pen=Stroke(ink,2.1);g.DrawPath(pen,path);
        });
    }
    void Note(double x,double y,double size,Color color)
    {
        At(x,y,10*s,size,()=>{
            Line(0,0,0,-21,ink,3.5);Line(0,-21,8,-16,ink,4);Oval(-4,0,7,5,color,2);
        });
    }
    void Rays(double x,double y,double angle,double size,Color col)
    {
        At(x,y,angle,size,()=>{
            for(int i=-1;i<=1;i++)Line(6*i,-10,13*i,-21+3*Abs(i),col,4);
        });
    }
    void Pencil(double x,double y,double angle,Color color,double length)
    {
        At(x,y,angle,1,()=>{
            Box(-4,-length+2,8,length-8,2,color,2);Box(-4,-length,8,7,2,red,2);Poly(paper,-4,-7,4,-7,0,1);
        });
    }
    void Bench(Action draw)
    {
        double height=clip.Prop switch{"desk"=>Min(floor-9,palm+33),"knock" or "cloth"=>palm+22,"pages" or "screen" or "folders" or "list"=>floor-8,_=>palm+34};
        At(center,height,0,1,()=>{
            double h=Max(19,floor-height+15);
            Box(-98,10,13,h,5,accent);Box(85,10,13,h,5,accent);
            if(h>29){Box(-90,8,180,h-9,3,cream);Line(-80,h-8,79,h-8,amber,2);}
            Box(-110,0,220,16,6,cream);Line(-103,6,102,6,paper,2);
            draw();
        });
    }
    void DrawDesk()
    {
        switch(clip.Prop)
        {
            case "desk":
                int Key(int sign)=>(int)Clamp(Round((79+body.X+sign*(span-body.Reach*6))/14.5),0,10);
                Box(-91,-30,169,31,6,accent);
                for(int j=0;j<2;j++)
                for(int i=0;i<11;i++)
                {
                    bool press=j==0 && ((i==Key(-1) && b<-.32) || (i==Key(1) && b>.32));
                    Box(-85+14.5*i,-25+12*j+(press?2:0),11,press?6:9,2,press?amber:paper,1.4);
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    double h=Max(0,b*sign);
                    if(h<=.28)continue;
                    double x=-79.5+14.5*Key(sign);
                    Line(x+sign*6,-33,x+sign*(6+4*h),-33-4*h,amber,2.4);
                    Line(x+sign*10,-31,x+sign*(10+4*h),-31-h,amber,2.1);
                }
                Box(83,-37,27,37,6,paper);Arc(110,-22,9,9,-90,180,ink);
                Line(91,-14,102,-14,accent,5);Arc(97,-51+4*s,4,9,60,170,blue,2);
                break;
            case "screen":
                Box(-68,-84,136,85,9,ink);Box(-62,-78,124,64,5,accent);
                for(int i=0;i<5;i++)
                {
                    int x=-49+Abs(i-2)*5;int y=-69+11*i;
                    Line(x,y,x+15,y,i%2==0?mint:amber,4);
                    Line(x+24,y,x+32+((i*11+18)%29),y,paper,3);
                }
                Line(-17,-24,-17+47*d,-24,amber,4);
                Box(-80,-8,160,13,6,blue);Line(-14,-3,14,-3,paper,3);
                Dot(53,-68,3,k>0?mint:red,0);break;
            case "memo":case "ledger":case "scroll":
                bool redPaper=clip.Prop=="scroll";
                double offset=side==0?0:Clamp(gripX-side*39,-40,40);
                Box(offset-56,-39,112,40,4,redPaper?red:paper);
                Line(offset-40,-29,offset+26,-29,redPaper?amber:accent,3);
                Line(offset-40,-20,offset-14,-20,ink,2);
                if(clip.Prop=="ledger")Coin(offset>0?-76:76,-15,1);
                double tip=offset-26+51*d,level=-10+2*b;
                Line(offset-40,-10,tip,-10,ink,2.5);
                double dx=gripX+body.X-side*body.Reach*10-tip;
                double dy=level+palm+34-gripY-body.Y-(side<0?body.Left:body.Right);
                double angle=side==0?28+6*b:Clamp(Atan2(dx,Max(14,dy))*180/PI,-66,66);
                Pencil(tip,level,angle,redPaper?ink:amber,side==0?43:76);break;
            case "pages":
                for(int i=-1;i<=1;i+=2)
                {
                    Box(i<0?-78:0,-58,78,56,7,cream);
                    Box(i<0?-75:0,-64,75,56,6,paper);
                    for(int j=0;j<4;j++)Line(12*i,-51+10*j,(55+5*(j%2))*i,-51+10*j,accent,3);
                }
                double swing=68*Cos(t);
                if(Abs(swing)>5)Poly(paper,0,-62,swing,-65-12*Abs(s),swing,-14-12*Abs(s),0,-9);
                Box(-48,-10,10,19,2,red,1.5);break;
            case "folders":case "list":
                for(int i=0;i<3;i++)Box(-70,-12-11*i,74,13,3,Hue(i+1));
                Box(16,-46,55,46,4,accent);Line(28,-28,54,-28,paper,4);
                At(4+36*b,-57-9*(1-k),14*b,1,()=>{
                    Box(-24,-20,48,36,4,paper);Line(-15,-10,12,-10,blue);Line(-15,0,1,0,blue);
                    Line(4,4,9,9,green);Line(9,9,17,-3,green);
                });break;
            case "board":
                Box(-73,-45,146,46,4,cream);
                for(int i=-3;i<=3;i++)Line(20*i,-40,20*i,-7,ink,1.3);
                for(int j=0;j<3;j++)Line(-65,-37+14*j,65,-37+14*j,ink,1.3);
                foreach(int i in new[]{-2,0,2}){Dot(20*i,-23,7,ink);Dot(20*i-20,-37,7,paper);}
                Dot(20,-7-32*(1-d),7,paper);break;
            case "cloth":
                Line(-68,-3,60,-3,mint,4);Box(47*b-26,-16,52,15,6,blue);
                Star(-49,-34,10*d,amber);Star(48,-22,11*(1-d),mint);break;
            case "knock":
                Dot(27,-10,9,amber);Rays(27,-18,0,.3+.7*(k+1)*.5,amber);break;
        }
    }
}
