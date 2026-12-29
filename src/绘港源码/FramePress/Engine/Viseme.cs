using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Cast
{
    internal readonly LipLine? Lip;
    internal sealed record LipLine(int X,int Y,int Half,int Top,int Bottom,uint Ink)
    {
        // 在原图坐标内给嘴型开合留出空间，再与脸一起旋转。闭口帧直接使用原稿。
        internal void Voice(Act pose,int[] layer)
        {
            double strength=Clamp(pose.Speak,0,1);
            if(strength<.04)return;
            double width=Clamp(Half*.83,3.4,6.6),height=1.1+strength*3.9;
            uint line=Rig.Blend(Ink,0xff7a332f,158);
            for(int i=X-Half-2;i<=X+Half+2;i++)
            {
                uint up=(uint)layer[Top*N+i],down=(uint)layer[Bottom*N+i];
                double u=(i-X)/width;
                for(int j=Top+1;j<Bottom;j++)
                {
                    int k=j*N+i;
                    uint face=Rig.Blend(up,down,(uint)((j-Top)*256/(Bottom-Top)));
                    double dy=j-Y+(.8-u*u)*pose.Smile;
                    double v=dy/height,r=Sqrt(u*u+v*v);
                    var c=Rig.Blend(0xffa84246,0xfff39691,(uint)(Ease(.13,.59,v)*236));
                    if(v<-.36 && pose.Smile>.17)c=Rig.Blend(c,0xffffefe5,(uint)(Ease(.36,.65,-v)*194));
                    c=Rig.Blend(c,line,(uint)(Ease(.61,.99,r)*256));
                    uint next=Rig.Blend(face,c,(uint)(Ease(1.14,.83,r)*256));
                    layer[k]=(int)Rig.Blend((uint)layer[k],next,(uint)(Ease(.04,.28,strength)*256));
                }
            }
        }
    }

    static LipLine? TraceSmile(Skeleton sk)
    {
        if(sk.Eyes.Length!=2)return null;
        var b=sk.Picture.Bounds;
        int[] pixels=sk.Picture.Surface;
        double gap=sk.Eyes[1].X-sk.Eyes[0].X;
        int center=(int)Round(sk.Cx),start=(int)Round(sk.Eyes.Average(e=>e.Y)+gap*.43);
        int range=(int)Clamp(gap*.24,8,14),dy=(int)Clamp(gap*.13,5,9);
        int top=Max(sk.Eyes.Max(e=>e.B)+2,start-dy),bottom=start+dy;
        if(!b.Contains(center-range-5,top-8) || !b.Contains(center+range+5,bottom+8))return null;
        int l=N,r=-1,t=N,d=-1,ink=0,weight=0;
        for(int y=top;y<=bottom;y++)
        for(int x=center-range;x<=center+range;x++)
        {
            int index=y*N+x,col=pixels[index];
            if((uint)col>>24<237)return null;
            int baseLevel=Max(Light(pixels[index-4*N]),Light(pixels[index+4*N]));
            if(baseLevel-Light(col)<24)continue;
            if(weight==0 || Light(col)<Light(ink))ink=col;
            l=Min(l,x);r=Max(r,x);t=Min(t,y);d=Max(d,y);weight++;
        }
        if(weight<5 || r-l<4 || r-l>19 || d-t>7 || Abs((l+r)*.5-center)>gap*.12)return null;
        int cx=(l+r)/2,cy=(t+d)/2,w=Max((r-l+2)/2,5);
        if(cy-5<=sk.Eyes.Max(e=>e.B))return null;
        int hi=cy-6,lo=cy+6;
        for(int x=cx-w-2;x<=cx+w+2;x++)
        {
            int a=pixels[hi*N+x],z=pixels[lo*N+x];
            if((uint)a>>24<245 || (uint)z>>24<245 || Difference(a,z)>90 || Min(Light(a),Light(z))<161)return null;
        }
        return new(cx,cy,w,hi,lo,(uint)ink);
    }
}
