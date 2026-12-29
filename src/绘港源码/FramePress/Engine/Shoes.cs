using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Cast
{
    internal readonly record struct Shoe(int X,int Width,int Split,int Top,int Bottom,int Side);
    internal readonly List<Shoe> Shoes=new();

    // 只在裙摆或裤脚下方找连续分开的两个鞋尖。没有透明间隙就不切。
    void Separate()
    {
        var b=Bind.Picture.Bounds;
        var pixels=Bind.Picture.Surface;
        (int x,int r)[] Runs(int y)
        {
            var groups=new List<(int,int)>();
            for(int x=b.Left;x<b.Right;x++)
            {
                if((uint)pixels[y*N+x]>>24<96)continue;
                int l=x;
                while(x<b.Right && (uint)pixels[y*N+x]>>24>=96)x++;
                if(x-l>=4)groups.Add((l,x-1));
            }
            return groups.ToArray();
        }
        int last=b.Bottom-Max(5,(int)(5*Scale));
        var baseRuns=Runs(last);
        if(baseRuns.Length!=2)return;
        int split=(baseRuns[0].r+baseRuns[1].x)/2,top=last;
        if(Abs(split-Center.X)>b.Width*.18 || baseRuns[1].r-baseRuns[0].x>b.Width*.67)return;
        for(int y=last-1;y>b.Bottom-26*Scale;y--)
        {
            var ranges=Runs(y);
            if(ranges.Length!=2 || ranges[0].r>split || ranges[1].x<=split)break;
            top=y;
        }
        if(last-top<4 || top<=b.Bottom-25*Scale)return;
        for(int side=0;side<2;side++)
        {
            var run=baseRuns[side];
            int width=run.r-run.x+1;
            if(width<8*Scale || width>35*Scale)return;
        }
        for(int side=0;side<2;side++)
        {
            var run=baseRuns[side];
            Shoes.Add(new((run.r+run.x)/2,run.r-run.x+1,split,top,b.Bottom,side==0?-1:1));
        }
        for(int y=top;y<b.Bottom;y++)
        for(int x=b.Left;x<b.Right;x++)Back[y*N+x]=0;
    }
}

internal sealed partial class Rig
{
    // 鞋尖放在衣摆后面，以脚踝为轴转动；相邻两脚的图案不会互相拉长。
    void Shoes(Act a)
    {
        foreach(var shoe in a.Doll.Shoes)
        {
            V toe=shoe.Side<0?a.FootL:a.FootR;
            double size=a.Doll.Scale;
            var delta=toe+new V(a.Root.X,a.Root.Y-a.Dip);
            if(a.Clip.Motion=="walk")delta+=new V(0,-a.Root.Y*.6);
            double radians=Clamp((toe.Y*.029-toe.X*shoe.Side*.018)*shoe.Side,-.71,.71);
            var (sn,cs)=SinCos(radians);
            var axis=new V(shoe.X,shoe.Top+2)+delta*size;
            int margin=shoe.Width+10;
            int low=Max(0,(int)axis.Y-margin),high=Min(N-1,(int)axis.Y+margin);
            for(int y=low;y<=high;y++)
            for(int x=Max(0,(int)axis.X-margin);x<=Min(N-1,(int)axis.X+margin);x++)
            {
                int k=y*N+x;
                uint cover=(uint)colors[k];
                if(cover>>24==255)continue;
                double dx=x-axis.X,dy=y-axis.Y;
                double sx=shoe.X+dx*cs+dy*sn,sy=shoe.Top+2+dy*cs-dx*sn;
                if((sx-shoe.Split)*shoe.Side<=0 || Abs(sx-shoe.X)>shoe.Width*.5+5.2 || sy<shoe.Top-8*size || sy>shoe.Bottom+.8)continue;
                double alpha=Cast.Ease(shoe.Top-8*size,shoe.Top-5*size,sy);
                uint under=(uint)Sample(image.Surface,sx,Max(shoe.Top+1,sy));
                colors[k]=(int)(cover+Blend(0,under,(uint)(alpha*(255-(cover>>24)))));
            }
        }
    }
}
