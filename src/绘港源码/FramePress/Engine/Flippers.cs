using System.Drawing;
using static System.Math;

namespace PetNest.Frames;

// 大块纯色的翼、前爪和机械臂单独取轮廓；只有同一高度、相似配色的两个独立区域才参与。
internal sealed partial class Cast
{
    internal readonly bool Paddles;
    internal readonly double Shoulder,Radius;
    internal readonly Color Outline;
    internal string Kind=>Swim?"摆尾":Paddles?"前肢联动":"双手联动";
    sealed record Segment(Rectangle Box,int Fill,int Count,IReadOnlyList<int> Indices)
    {
        internal double X=>Box.Left+Box.Width*.5;
        internal double Y=>Box.Top+Box.Height*.5;
    }
    static Cast? Paired(Skeleton sk,V[]? hint)
    {
        var b=sk.Picture.Bounds;
        int[] pixels=sk.Picture.Surface;
        var pick=new bool[pixels.Length];
        var queue=new int[pixels.Length];
        var zones=new List<Segment>();
        for(int y=b.Top;y<b.Bottom;y++)
        for(int x=b.X;x<b.Right;x++)
        {
            int i=y*N+x,c=pixels[i];
            var color=Color.FromArgb(c);
            if(color.A>238 && color.GetSaturation()>.32 && Light(c)>94 && Light(c)<219)pick[i]=true;
        }
        for(int root=0;root<pick.Length;root++)
        {
            if(!pick[root])continue;
            int x0=root%N,x1=x0,y0=root/N,y1=y0;
            int count=1,r=0,g=0,blue=0;
            queue[0]=root;pick[root]=false;
            for(int n=0;n<count;n++)
            {
                int current=queue[n],c=pixels[current],x=current%N,y=current/N;
                x0=Min(x0,x);y0=Min(y0,y);x1=Max(x1,x);y1=Max(y1,y);
                r+=c>>16&255;g+=c>>8&255;blue+=c&255;
                void Add(int k)
                {
                    if(!pick[k] || Difference(c,pixels[k])>78)return;
                    pick[k]=false;queue[count++]=k;
                }
                if(x>b.X)Add(current-1);
                if(x+1<b.Right)Add(current+1);
                if(y>b.Top)Add(current-N);
                if(y+1<b.Bottom)Add(current+N);
            }
            Rectangle rect=Rectangle.FromLTRB(x0,y0,x1+1,y1+1);
            if(y0<sk.Eyes.Max(e=>e.B)+5 || y1>b.Bottom-b.Height*.10 || rect.Height<b.Height*.115 ||
                rect.Height>b.Height*.34 || rect.Width<7 || rect.Width>b.Width*.24 ||
                count<Max(140,rect.Width*rect.Height*.39) || rect.Width>rect.Height*1.12)continue;
            var tint=Color.FromArgb(r/count,g/count,blue/count);
            zones.Add(new(rect,tint.ToArgb(),count,queue.Take(count).ToArray()));
        }
        double best=0;
        (Segment,Segment)? pair=null;
        foreach(var a in zones)
        foreach(var z in zones)
        {
            double distance=z.X-a.X;
            if(distance<b.Width*.46 || Abs(sk.Cx-(a.X+z.X)*.5)>distance*.127 || Abs(a.Y-z.Y)>b.Height*.078 ||
                Abs(a.Box.Height-z.Box.Height)>b.Height*.088 || Difference(a.Fill,z.Fill)>83)continue;
            if(a.X>b.Left+b.Width*.25 || z.X<b.Right-b.Width*.335)continue;
            if(hint!=null && (Abs(a.X-hint[0].X)+Abs(z.X-hint[1].X)>b.Width*.39 ||
                 Abs(a.Y-hint[0].Y)+Abs(z.Y-hint[1].Y)>b.Height*.305))continue;
            var score=Min(a.Count,z.Count)/(1+Difference(a.Fill,z.Fill)*.014+Abs(a.Y-z.Y)*.08);
            if(score<=best)continue;
            best=score;pair=(a,z);
        }
        if(pair is not { } two)return null;
        var result=new Cast(sk,two.Item1,two.Item2);
        return result.Lips.Y< -15 && result.Lips.Y> -88 && result.Height>65?result:null;
    }

    Cast(Skeleton sk,Segment left,Segment right)
    {
        var bounds=sk.Picture.Bounds;
        Bind=sk;Back=(int[])sk.Picture.Surface.Clone();
        Paddles=true;
        double span=right.X-left.X;
        Scale=Clamp(.66*bounds.Height/274+.34*span/124,.73,1.12);
        Center=new((left.X+right.X)*.5,(left.Box.Y+right.Box.Y)*.5+10*Scale);
        Height=(bounds.Bottom-Center.Y)/Scale;
        Shoulder=Clamp((span*.5-.27*left.Box.Width)/Scale,32,66);
        Radius=Clamp((left.Box.Width+right.Box.Width)*.22/Scale,6.5,19);
        Left=Local(new(left.X-Radius*.23,left.Box.Bottom-Radius*.57));
        Right=Local(new(right.X+Radius*.23,right.Box.Bottom-Radius*.57));
        Sleeve=Color.FromArgb((int)Rig.Blend((uint)left.Fill,(uint)right.Fill,128));
        var samples=new List<Color>();
        foreach(var mark in new[]{left,right})
        foreach(int index in mark.Indices)
        {
            foreach(int k in new[]{index+1,index-1,index+N,index-N})
            {
                if(k<0 || k>=Back.Length)continue;
                int color=Back[k];
                if((uint)color>>24>249 && Light(color)<85)samples.Add(Color.FromArgb(color));
            }
        }
        Outline=samples.Count==0?Color.FromArgb(25,53,80):samples.OrderBy(c=>Light(c.ToArgb())).ElementAt(samples.Count/3);
        Skin=Color.FromArgb(sk.Eyes[0].Skin);Cuff=Color.White;Speak=false;
        double ey=sk.Eyes.Average(e=>e.Y),dx=sk.Eyes[1].X-sk.Eyes[0].X;
        Lips=Local(new(sk.Cx,Max(ey+.19*dx,sk.Eyes.Max(x=>x.B)+6)));
        ClearArm(left,-1);ClearArm(right,1);
    }

    void ClearArm(Segment limb,int sign)
    {
        var b=limb.Box;
        bool wide=Radius>11;
        int line=wide?7:6;
        var pixels=Bind.Picture.Surface;
        var rows=limb.Indices.GroupBy(index=>index/N).ToDictionary(row=>row.Key,row=>(a:row.Min()%N,b:row.Max()%N));
        int outer=Clamp(sign>0?b.Right+line:b.Left-line,0,N-1);
        double distance=Abs(limb.X-Center.X);
        int sampleY=Min(N-1,b.Bottom+7);
        double end=distance;
        if(wide)
        {
            for(int dx=-9;dx<=16;dx++)
            {
                int spot=Clamp((int)(limb.X+dx*sign),0,N-1),pixel=pixels[sampleY*N+spot];
                if((uint)pixel>>24>180 && Difference(pixel,Outline.ToArgb())<72)end=Abs(spot-Center.X)+1;
            }
        }
        for(int y=b.Top-line;y<b.Bottom+line;y++)
        {
            var edges=rows[Clamp(y,b.Top,b.Bottom-1)];
            double h=Clamp((double)(y-b.Top)/b.Height,0,1);
            if(!wide)
            {
                double half=distance-b.Width*.53;
                int limit=Clamp((int)Round(Center.X+sign*half),0,N-1);
                for(int x=limit;sign*(outer-x)>=0;x+=sign)
                    Back[y*N+x]=0;
                continue;
            }
            double edge=distance*.914+(end-distance*.914)*h+4.1*Sin(h*PI);
            int x0=Clamp((int)Round(Center.X+sign*edge),0,N-1);
            int inner=Clamp(sign==1?edges.a-4:edges.b+4,0,N-1);
            bool tail=h>.33 && Enumerable.Range(0,6).Any(offset=>{
                int c=AtPoint(new(outer+sign*3,y-offset));
                return (uint)c>>24>185 && (Difference(c,Sleeve.ToArgb())<126 || Light(c)<90);
            });
            uint tailInk=0;
            if(tail)
            {
                int previous=AtPoint(new(outer+sign*3,y-3));
                tailInk=(uint)((uint)previous>>24<176?Outline.ToArgb():Sleeve.ToArgb());
            }
            for(int x=Clamp(sign<0?Max(inner,x0):Min(inner,x0),0,N-1);sign*(outer-x)>=0;x+=sign)
            {
                double d=(x-Center.X)*sign;
                double gap=edge-d;
                int idx=y*N+x;
                var rim=(uint)Outline.ToArgb();
                if(gap<.8)Back[idx]=(int)Rig.Blend(tailInk,rim,(uint)(Ease(-.62,.8,gap)*256));
                else if(gap<4.1)Back[idx]=(int)Rig.Blend(rim,(uint)Sleeve.ToArgb(),(uint)(256*Ease(3.1,4.1,gap)));
                else if(h>.1)Back[idx]=Sleeve.ToArgb();
            }
        }
    }
}
