using System.Drawing;
using static System.Math;

namespace PetNest.Frames;

internal readonly record struct V(double X,double Y)
{
    internal double Length=>Sqrt(X*X+Y*Y);
    internal V Normal=>Length>.001?this/Length:new(0,1);
    internal V Perp=>new(-Y,X);
    internal V Spin(double radians)
    {
        var (s,c)=SinCos(radians);
        return new(c*X-s*Y,s*X+c*Y);
    }
    internal V To(V b,double f)=>this+(b-this)*f;
    public static V operator +(V a,V b)=>new(a.X+b.X,a.Y+b.Y);
    public static V operator -(V a,V b)=>new(a.X-b.X,a.Y-b.Y);
    public static V operator *(V a,double k)=>new(a.X*k,a.Y*k);
    public static V operator *(double k,V a)=>a*k;
    public static V operator /(V a,double k)=>a*(1/k);
}

// 用原画上成对的小色块校正手掌，不把一对模型坐标当成已有的手。
internal sealed partial class Cast
{
    const int N=Portrait.Side;
    internal readonly Skeleton Bind;
    internal readonly int[] Back;
    internal readonly V Center,Lips,Left,Right;
    internal readonly double Scale,Height;
    internal readonly Color Sleeve,Skin,Cuff;
    internal readonly bool Speak;
    internal readonly record struct Patch(V Point,int Width,int Height,int Count,int Rgb);
    static int Light(int c)=>((c>>16&255)+2*(c>>8&255)+(c&255))/4;
    static int Difference(int x,int y)=>Abs((x>>16&255)-(y>>16&255))+Abs((x>>8&255)-(y>>8&255))+Abs((x&255)-(y&255));
    public static double Ease(double a,double b,double v)
    {
        var x=Clamp((v-a)/(b-a),0,1);
        return x*x*(3-2*x);
    }
    internal V At(V v)=>Center+v*Scale;
    internal V Local(V v)=>(v-Center)/Scale;
    internal static Cast? Find(Skeleton sk)
    {
        var b=sk.Picture.Bounds;
        if(sk.Plan.Stage=="soft")return null;
        if(sk.Picture.Layers!=null||sk.Picture.Ink!=null)
        {
            if(sk.Plan.Hands is not {Length:2} hands || Abs(hands[0][0]-hands[1][0])<.23)return null;
            return sk.Picture.Layers is { } layers?new Cast(sk,layers.Value):new Cast(sk,true);
        }
        if(sk.Eyes.Length!=2)return Guided(sk);
        if(b.Width>b.Height*1.82 && b.Height>=56 && sk.Plan.Hands is not {Length:2})
        {
            int side=sk.Plan.Tail is { } tip?Sign(tip[0]-.5):Sign(b.X+b.Width*.5-sk.Cx);
            if(side!=0 && Abs(sk.Cx-(b.X+.5*b.Width))<34 && sk.Eyes[1].X-sk.Eyes[0].X<91)return new Cast(sk,side);
        }
        if(b.Height<176 || b.Width<95 || b.Height<b.Width*.87)return null;
        var p=sk.Picture.Surface;
        var e=sk.Eyes;
        double eyes=e[1].X-e[0].X,ey=(e[0].Y+e[1].Y)*.5;
        if(eyes<23 || eyes>100 || ey<b.Top+b.Height*.21 || ey>b.Top+b.Height*.58)return null;
        int skin=e[0].Skin;
        var hint=sk.Plan.Hands is {Length:2} h?h.Select(x=>new V(b.Left+x[0]*b.Width,b.Top+x[1]*b.Height)).OrderBy(v=>v.X).ToArray():null;
        if(sk.Plan.Stage=="hands" && hint is {Length:2})
        {
            Patch Mark(V center)=>new(center,12,12,96,skin);
            if(hint[1].X-hint[0].X>=b.Width*.23 && hint.All(v=>v.Y>ey+eyes*.75 && v.Y<b.Bottom-21 &&
                (uint)p[(int)v.Y*N+(int)v.X]>>24>175) && Abs(hint[0].Y-hint[1].Y)<b.Height*.10 &&
                Abs(.5*(hint[0].X+hint[1].X)-sk.Cx)<b.Width*.18)
            {
                var custom=new Cast(sk,Mark(hint[0]),Mark(hint[1]));
                if(custom.Lips.Y is > -54 and < -9 && custom.Height>65)return custom;
            }
            return null;
        }
        var best=0d;
        Patch left=default,right=default;
        foreach(int level in new[]{(int)Clamp(Light(skin)*.72,118,183),(int)Clamp(Light(skin)*.83,127,206),135})
        {
            var marks=Spots(p,b,level,skin,ey+eyes*.79);
            foreach(var a in marks)
            foreach(var z in marks)
            {
                double d=z.Point.X-a.Point.X;
                if(d<Max(eyes*.95,b.Width*.235) || d>Min(eyes*3.3,b.Width*.84))continue;
                double dy=Abs(z.Point.Y-a.Point.Y);
                if(dy>Min(d*.24,19) || Abs((z.Point.X+a.Point.X)*.5-sk.Cx)>d*.28)continue;
                if(a.Point.X>=sk.Cx-eyes*.55 || z.Point.X<=sk.Cx+eyes*.55)continue;
                if(hint!=null && Max((hint[0]-a.Point).Length,(hint[1]-z.Point).Length)>b.Height*.077)continue;
                double expected=ey+(b.Bottom-ey)*.56;
                double h0=Abs(a.Point.Y-expected)+Abs(z.Point.Y-expected);
                double err=hint==null?0:Min(70,(hint[0]-a.Point).Length+(hint[1]-z.Point).Length);
                double score=4.4-dy*.075-h0*.024-Abs(d/eyes-1.96)*.58-err*.017
                    -Abs(Log((double)a.Count/z.Count))*.38-Difference(a.Rgb,z.Rgb)/155d;
                if(score<=Max(best,1.12))continue;
                best=score;left=a;right=z;
            }
        }
        if(best==0)return Paired(sk,hint);
        Patch Refine(Patch patch,int n)
        {
            if(hint==null)return patch;
            V pt=hint[n];
            if((pt-patch.Point).Length>13 || Math.Abs(pt.Y-patch.Point.Y)<3 ||
                !b.Contains((int)pt.X,(int)pt.Y) || (uint)p[(int)pt.Y*N+(int)pt.X]>>24<218)return patch;
            return patch with {Point=patch.Point.To(pt,.69)};
        }
        var cast=new Cast(sk,Refine(left,0),Refine(right,1));
        if(cast.Scale<.51 || cast.Height<74 || cast.Height>143 || cast.Lips.Y>2 || cast.Lips.Y< -50)return null;
        return cast;
    }

    static List<Patch> Spots(int[] p,Rectangle b,int threshold,int skin,double below)
    {
        int minY=Max((int)below,b.Top+(int)(b.Height*.54)),maxY=b.Bottom-(int)(b.Height*.09);
        bool Near(int i)
        {
            int t=p[i],v=Light(t);
            if((uint)t>>24<246 || v<threshold)return false;
            var red=(t>>16&255)-(t&255);
            return Abs(red-((skin>>16&255)-(skin&255)))<67 && Abs((t>>8&255)-v)<22;
        }
        var seen=new bool[p.Length];
        var marks=new List<Patch>();
        var queue=new int[p.Length];
        foreach(int y in Enumerable.Range(Max(b.Top,minY),Max(0,maxY-minY)))
        for(int x=b.Left;x<b.Right;x++)
        {
            int root=y*N+x;
            if(seen[root] || !Near(root))continue;
            queue[0]=root;seen[root]=true;
            int size=1,l=x,r=x,t=y,bot=y,sx=0,sy=0,bright=0;
            for(int j=0;j<size;j++)
            {
                int f=queue[j],u=f%N,v=f/N;
                l=Min(l,u);r=Max(r,u);t=Min(t,v);bot=Max(bot,v);sx+=u;sy+=v;
                if(Light(p[f])>Light(bright))bright=p[f];
                void More(int k)
                {
                    if(seen[k] || !Near(k))return;
                    seen[k]=true;queue[size++]=k;
                }
                if(u>b.X)More(f-1);
                if(u+1<b.Right)More(f+1);
                if(v>b.Y)More(f-N);
                if(v+1<b.Bottom)More(f+N);
            }
            int w=r-l+1,h=bot-t+1;
            if(t<minY || bot>=maxY || size<Max(9,b.Height*b.Height*.00025) || size>b.Height*b.Height*.0048 ||
                w<4 || h<4 || w>b.Height*.104 || h>b.Height*.09 || size<w*h*.28 || w>h*2.5 || h>w*2.2)continue;
            marks.Add(new(new((double)sx/size,(double)sy/size),w,h,size,bright));
        }
        return marks.Count>50?[]:marks;
    }

    Cast(Skeleton sk,Patch l,Patch r,FaceGuide? guide=null)
    {
        Bind=sk;Shoulder=25;Radius=10;
        Back=(int[])sk.Picture.Surface.Clone();
        var b=sk.Picture.Bounds;
        double eyes=guide?.Gap??(sk.Eyes[1].X-sk.Eyes[0].X);
        double eyeY=guide?.Line??sk.Eyes.Average(e=>e.Y);
        var mid=(l.Point+r.Point)*.5;
        Scale=Clamp((mid.Y-eyeY)/82*.46+(r.Point.X-l.Point.X)/94*.29+b.Height/274d*.25,.48,1.09);
        Center=mid-new V(0,39*Scale);
        Height=(b.Bottom-Center.Y)/Scale;
        Left=Local(l.Point);Right=Local(r.Point);
        Skin=Color.FromArgb(guide?.Tint??sk.Eyes[0].Skin);
        var chin=new V(guide?.Center??sk.Cx,eyeY+eyes*.395);
        Lip=guide==null?TraceSmile(sk):null;
        Speak=Lip!=null;
        Lips=Local(Lip==null?chin:new V(Lip.X,Lip.Y));
        var cloth=new List<int>();
        foreach(var hand in new[]{Left,Right})
        {
            var upper=new V(Sign(hand.X)*25,0);
            for(int j=0;j<9;j++)
            for(int k=-3;k<=3;k++)
            {
                int t=AtPoint(At(hand.To(upper,.35+j*.04)+new V(k,0)));
                if((uint)t>>24>225)cloth.Add(t);
            }
        }
        Sleeve=cloth.Count>0?Color.FromArgb(cloth.OrderBy(Light).ElementAt(cloth.Count/2)):Color.FromArgb(56,69,106);
        Cuff=Color.FromArgb((int)Rig.Blend((uint)Skin.ToArgb(),0xfff3f1ff,128));
        var cut=Cutting(eyeY,l,r);
        Port=cut.Item1;Starboard=cut.Item2;
        Separate();
        if(sk.Picture.Magnification>1.13)Detail();
    }

    // 小立绘放大后略微恢复衣纹和发束的对比度，不改透明边缘或五官位置。
    void Detail()
    {
        int[] src=(int[])Back.Clone();
        double strength=.74*Ease(1.13,1.65,Bind.Picture.Magnification);
        int limit=N*N-2*N-2;
        for(int i=N*2+2;i<limit;i++)
        {
            var c=src[i];
            if((uint)c>>24<255)continue;
            int a=src[i+2],b=src[i-2],d=src[i-2*N],e=src[i+2*N];
            if((uint)(a&b&d&e)>>24<255)continue;
            double gradient=Light(c)-(Light(a)+Light(b)+Light(d)+Light(e))*.25;
            int adjust=(int)Round(Clamp(gradient*strength,-16,16));
            if(adjust==0)continue;
            int Tone(int shift)=>Clamp(((c>>shift)&255)+adjust,0,255);
            Back[i]=unchecked((int)0xff000000)|(Tone(16)<<16)|(Tone(8)<<8)|Tone(0);
        }
    }

    int AtPoint(V v)=>Bind.Picture.Surface[Clamp((int)Round(v.Y),0,N-1)*N+Clamp((int)Round(v.X),0,N-1)];


}
