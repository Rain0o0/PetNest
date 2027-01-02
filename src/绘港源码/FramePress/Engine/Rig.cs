using System.Drawing;
using System.Runtime.CompilerServices;
using static System.Math;

namespace PetNest.Frames;

// 先在同一张原图上绑定可见部位，再用反向网格取样；不对上一帧反复变形。
internal sealed partial class Rig
{
    const int N=Portrait.Side;
    const int Pitch=3;
    const int Grid=N/Pitch+1;
    readonly Portrait image;
    readonly Map map;
    readonly Dot[] lattice=new Dot[Grid*Grid];
    readonly int[] colors=new int[N*N];
    readonly Skeleton binding;
    Clip? lastClip;
    double eyeLine;
    int[]? layer;
    internal readonly record struct Dot(double X,double Y);
    readonly record struct Anchor(double X,double Y,double W,double H)
    {
        internal double Weight(double x,double y)
        {
            if(W==0)return 0;
            double dx=Max(0,Abs(x-X)-W*.6),dy=Max(0,Abs(y-Y)-H*.6);
            double d=dx*dx+dy*dy,r=Radius;
            if(d>=r*r)return 0;
            double u=1-Sqrt(d)/r;
            return u*u*(3-2*u);
        }
        internal double Radius=>Clamp((W+H)*.98,22,67);
        internal double Cap(double value)=>Clamp(value,-Radius*.33,Radius*.33);
    }
    readonly Anchor tail,left,right,footA,footB;
    internal Rig(Skeleton setup)
    {
        binding=setup;image=setup.Picture;map=setup.Plan;
        var img=image;
        var b=img.Bounds;
        Anchor A(double[]? v)=>v==null?default:new(b.Left+b.Width*v[0],b.Top+b.Height*v[1],
            Max(2,b.Width*v[2]),Max(2,b.Height*v[3]));
        (Anchor,Anchor) Pair(double[][]? z)
        {
            if(z==null || z.Length==0)return default;
            if(z.Length==1)return z[0][0]<.5?(A(z[0]),default):(default,A(z[0]));
            return z[0][0]<z[1][0]?(A(z[0]),A(z[1])):(A(z[1]),A(z[0]));
        }
        tail=A(map.Tail);
        (left,right)=Pair(map.Hands);(footA,footB)=Pair(map.Feet);
    }

    int[] Blink(double amount)
    {
        if(amount<.025 || binding.Masks.Length!=2)return image.Surface;
        layer??=new int[N*N];
        Array.Copy(image.Surface,layer,layer.Length);
        for(int i=0;i<2;i++)
            EyeTrace.Close(binding.Masks[i],binding.Eyes[i],Clamp(amount*1.05,0,1),layer);
        return layer;
    }

    internal Dot Project(double x,double y,Pose t,double cos,double sin)
    {
        double axis=image.Bounds.Bottom;
        double ox=x-N*.5-t.X,oy=y-axis-t.Y;
        double rx=ox*cos+oy*sin,ry=oy*cos-ox*sin;
        double scale=Min(1,image.Bounds.Height/190d),across=Min(1,image.Bounds.Width/165d);
        double squash=t.Squash*.58;
        var shift=binding.Shift(t);
        double fx=N*.5+rx-shift.X,fy=axis+ry-shift.Y;
        double weight=binding.Face(fx,fy);
        if(weight==1)return new(fx,fy);
        x=N*.5+rx/(1+squash*.52);
        y=axis+ry/(1-squash);
        if(y<image.Bounds.Top-48 || x<image.Bounds.X-48 || x>image.Bounds.Right+48)return new(x,y);
        double wt=tail.Weight(x,y);
        double wl=left.Weight(x,y),wr=right.Weight(x,y);
        double fl=footA.Weight(x,y),fr=footB.Weight(x,y);
        double hand=t.Reach*8;
        double step=Clamp(t.Step*.66,-Min(footA.Radius,footB.Radius)*.2,Min(footA.Radius,footB.Radius)*.2);
        double dx=wt*tail.Cap(t.Tail)+wl*left.Cap(hand)-wr*right.Cap(hand)+(fl-fr)*step;
        double dy=wt*tail.Cap(t.Tail*.4)+wl*left.Cap(t.Left)+wr*right.Cap(t.Right)-fl*Max(step,0)-fr*Max(-step,0);
        double overlap=Max(1,wt+wl+wr+fl+fr);
        x-=dx*across/overlap;y-=dy*scale/overlap;
        return new(x+(fx-x)*weight,y+(fy-y)*weight);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Blend(uint a,uint b,uint f)
    {
        const uint rb=0xff00ff;
        uint g=256-f;
        uint x=((a&rb)*g+(b&rb)*f)>>8;
        uint y=((a>>8&rb)*g+(b>>8&rb)*f);
        return (x&rb)|(y&0xff00ff00);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static int Sample(int[] data,double x,double y)
    {
        if(x<0 || y<0 || x>=N-1 || y>=N-1)return 0;
        int ix=(int)x,iy=(int)y,p=iy*N+ix;
        uint a=(uint)data[p],b=(uint)data[p+1],c=(uint)data[p+N],d=(uint)data[p+N+1];
        if((a|b|c|d)==0)return 0;
        uint fx=(uint)((x-ix)*256),fy=(uint)((y-iy)*256);
        return (int)Blend(Blend(a,b,fx),Blend(c,d,fx),fy);
    }
    void Raster(int[] source)
    {
        for(int y=0;y<N;y++)
        {
            int p=y/Pitch*Grid;
            double f=(y%Pitch)/(double)Pitch;
            var a=lattice[p];var b=lattice[p+Grid];
            double sx=a.X+f*(b.X-a.X),sy=a.Y+f*(b.Y-a.Y);
            for(int x=0;x<N;x+=Pitch)
            {
                a=lattice[++p];b=lattice[p+Grid];
                double ex=a.X+f*(b.X-a.X),ey=a.Y+f*(b.Y-a.Y);
                double dx=(ex-sx)/Pitch,dy=(ey-sy)/Pitch;
                for(int i=0;i<Pitch;i++)colors[y*N+x+i]=Sample(source,sx+i*dx,sy+i*dy);
                sx=ex;sy=ey;
            }
        }
    }

    internal Bitmap Frame(Clip clip,int index,bool characterOnly=false)
    {
        Pose t=Pose.At(clip,map,(double)index/clip.Length);
        if(binding.Actor is {IsCassia:true} muse)return CassiaFrame(new Act(muse,clip,t),characterOnly);
        if(binding.Actor is { } cast)return ActFrame(new Act(cast,clip,t),characterOnly);
        double cos=Cos(t.Tilt),sin=Sin(t.Tilt);
        for(int y=0;y<Grid;y++)
        for(int x=0;x<Grid;x++)lattice[y*Grid+x]=Project(x*Pitch,y*Pitch,t,cos,sin);
        int[] source=Blink(t.Close);
        Raster(source);
        var bitmap=Portrait.BitmapOf(N,N);
        try
        {
            if(characterOnly){Portrait.Write(bitmap,colors);return bitmap;}
            if(lastClip!=clip){eyeLine=binding.EyeLine(clip);lastClip=clip;}
            bool behind=clip.Prop is "confetti" or "leaves" or "petals" or "falling" or "fireworks";
            if(!behind)Portrait.Write(bitmap,colors);
            using var g=Graphics.FromImage(bitmap);
            var scene=new Props(g,binding,clip,t,eyeLine);
            scene.Draw();
            if(behind)
            {
                using var foreground=Portrait.BitmapOf(N,N);
                Portrait.Write(foreground,colors);
                g.DrawImageUnscaled(foreground,0,0);
            }
            return bitmap;
        }
        catch{bitmap.Dispose();throw;}
    }
}
