using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Cast
{
    readonly record struct FaceGuide(double Center,double Line,double Gap,int Tint);

    // 掌心和眼皮分别验收。定位过的手可以驱动关节，但不授权改动没辨清的五官。
    static Cast? Guided(Skeleton sk)
    {
        var b=sk.Picture.Bounds;
        if(b.Height<176 || b.Width<95 || b.Height<b.Width*.87 || sk.Plan.Hands is not {Length:2} marks)return null;
        bool manual=sk.Plan.Stage=="hands";
        V Point(double[] box)=>new(b.Left+box[0]*b.Width,b.Top+box[1]*b.Height);
        var wrists=marks.Select(Point).OrderBy(v=>v.X).ToArray();
        V left=wrists[0],right=wrists[1],middle=(left+right)*.5;
        double span=right.X-left.X;
        if(span<b.Width*.27 || span>b.Width*.89 || Abs(left.Y-right.Y)>b.Height*.096 ||
            Abs(middle.X-b.Left-b.Width*.5)>b.Width*.16 || middle.Y<b.Top+b.Height*.56 ||
            middle.Y>b.Bottom-b.Height*.155)return null;
        var face=sk.Plan.Eyes?.Select(Point).OrderBy(v=>v.X).ToArray();
        double gap,cy,cx;
        if(face is {Length:2})
        {
            gap=face[1].X-face[0].X;
            cy=(face[0].Y+face[1].Y)*.5;
            cx=(face[0].X+face[1].X)*.5;
            if(gap<23 || gap>Min(b.Width*.57,99) || gap>span*.88 || cy<b.Top+.19*b.Height ||
                cy>b.Top+.54*b.Height || Abs(face[1].Y-face[0].Y)>gap*.26 || Abs(cx-middle.X)>.27*span)return null;
        }
        else
        {
            if(!manual)return null;
            gap=Clamp(span*.47,25,76);cx=sk.Cx;
            cy=Clamp(sk.Cy,middle.Y-b.Height*.39,middle.Y-b.Height*.27);
        }
        if(middle.Y-cy<b.Height*.205 || middle.Y-cy>b.Height*.46)return null;
        var pixels=sk.Picture.Surface;
        Patch? Locate(V v)
        {
            int x=(int)Round(v.X),y=(int)Round(v.Y);
            var colors=new List<int>();
            for(int j=y-4;j<=y+4;j++)
            for(int i=x-4;i<=x+4;i++)
            {
                if(!b.Contains(i,j))continue;
                int c=pixels[j*N+i];
                if((uint)c>>24>=225)colors.Add(c);
            }
            if(colors.Count<35 || !b.Contains(x,y) || (uint)pixels[y*N+x]>>24<135)return null;
            int tone=colors.OrderBy(Light).ElementAt(colors.Count*2/3);
            return new(v,12,12,colors.Count,tone);
        }
        if(Locate(left) is not { } a || Locate(right) is not { } z)return null;
        if(!manual && (Difference(a.Rgb,z.Rgb)>170 || Min(Light(a.Rgb),Light(z.Rgb))<56 ||
            !Warm(a.Rgb) || !Warm(z.Rgb)))return null;
        static bool Warm(int c)=>(c>>16&255)>(c&255)+8 && (c>>16&255)>=(c>>8&255);
        int skin=(int)Rig.Blend((uint)a.Rgb,(uint)z.Rgb,128);
        var actor=new Cast(sk,a,z,new(cx,cy,gap,skin));
        return actor.Lips.Y is >-61 and <-5 && actor.Height is >64 and <151?actor:null;
    }
}
