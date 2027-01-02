using static System.Math;

namespace PetNest.Frames;

// 立绘只分析一次。动作只读同一份绑定和眼睑图层，找不到可靠的双眼时保持原画。
internal sealed class Skeleton
{
    internal readonly Portrait Picture;
    internal readonly Map Plan;
    internal readonly Cast? Actor;
    internal bool Blinks=>Plan.Eyes is not {Length:0 or 1} && (Masks.Length==2 || Actor?.IsCassia==true);
    internal readonly EyeTrace.Eye[] Eyes;
    internal readonly EyeTrace.Spot[][] Masks;
    internal readonly double Cx,Cy,Width,Height,Softness;
    internal Skeleton(Portrait p,Map plan)
    {
        Picture=p;
        var b=p.Bounds;
        var h=plan.Head!;
        var trace=new EyeTrace(p);
        Eyes=trace.Sockets(trace.Locate(plan));
        Masks=Eyes.Length==2 && plan.Eyes is not {Length:0 or 1}?Eyes.Select((eye,n)=>trace.Mask(eye,2*n-1)).ToArray():[];
        if(Masks.Any(x=>x.Length==0))Masks=[];
        Plan=Masks.Length==2?plan with {Eyes=Eyes.Select(e=>e.Area(b)).ToArray()}:plan;
        if(Eyes.Length==2)
        {
            double dx=Eyes[1].X-Eyes[0].X;
            double w=Eyes.Max(e=>e.W),height=Eyes.Max(e=>e.H);
            Cx=(Eyes[1].X+Eyes[0].X)*.5;
            Cy=Eyes.Average(e=>e.Y)-.28*height;
            Width=Max(b.Width*.24,dx*.55+w*1.5);
            Height=Max(Max(b.Height*.16,dx*.56),height*1.66);
        }
        else
        {
            Cx=b.X+b.Width*Clamp(h[0],.38,.62);
            Cy=b.Y+b.Height*Clamp(h[1],.27,.46);
            Width=b.Width*Max(.31+Abs((Cx-b.X)/b.Width-.5),Min(.52,h[2]));
            Height=b.Height*Max(.235+Abs((Cy-b.Y)/b.Height-.37),Min(.47,h[3]));
        }
        Softness=Clamp(Min(b.Width,b.Height)*.25,32,69);
        Actor=Cast.Find(this);
    }

    internal (double X,double Y) Shift(Pose t)
    {
        var frame=Picture.Bounds;
        return (t.FaceX*Min(1,frame.Width/165d)*.82,(frame.Bottom-Cy)*t.Squash*.58+(t.FaceY*.7+t.Voice*1.65)*Min(1,frame.Height/190d));
    }

    internal (double X,double Y) Locate(double x,double y,Pose t)
    {
        var (dx,dy)=Shift(t);
        double pivot=Picture.Bounds.Bottom,axis=Portrait.Side*.5;
        double vx=x-axis+dx,vy=y-pivot+dy,c=Cos(t.Tilt),s=Sin(t.Tilt);
        return (axis+t.X+vx*c-vy*s,pivot+t.Y+vx*s+vy*c);
    }

    // 同一段动作中使用固定净空，桌面与器具不随每次点头上下跳。
    internal double EyeLine(Clip clip)
    {
        var b=Picture.Bounds;
        double low=Eyes.Length==2?Eyes.Max(e=>e.B)+2:b.Top+b.Height*Clamp(Plan.Head![1]+Plan.Head[3]*.46,.36,.62);
        double width=Eyes.Length==2?(Eyes[1].R-Eyes[0].L)*.5:b.Width*.18;
        double bottom=low;
        for(int i=0;i<clip.Length;i++)
        {
            var t=Pose.At(clip,Plan,i/(double)clip.Length);
            bottom=Max(bottom,Locate(Cx+CopySign(width,t.Tilt),low,t).Y);
        }
        return Clamp(bottom,0,321);
    }

    internal (double X,double Y) Lips(Pose t)
    {
        var b=Picture.Bounds;
        double y=Eyes.Length==2?Eyes.Max(e=>e.B)+Max(6,(Eyes[1].X-Eyes[0].X)*.19):Cy+Height*.67;
        double x=Cx;
        if(Plan.Mouth is { } hint)
        {
            x=Clamp(b.X+hint[0]*b.Width,x-Width*.31,x+Width*.31);
            y=Clamp(b.Y+hint[1]*b.Height,y-Height*.18,y+Height*.28);
        }
        return Locate(x,y,t);
    }

    // 面部内圈随同一根骨骼平移和转动；向外过渡到衣物、发梢和四肢的局部动作。
    internal double Face(double x,double y)
    {
        double dx=Max(0,Abs(x-Cx)-Width),dy=Max(0,Abs(y-Cy)-Height);
        double d=dx*dx+dy*dy;
        if(d==0)return 1;
        if(d>=Softness*Softness)return 0;
        double v=1-Sqrt(d)/Softness;
        return v*v*(3-2*v);
    }
}
