using static System.Math;

namespace PetNest.Frames;

internal sealed partial class EyeTrace
{
    // 刘海或侧光只挡住一边的眼睑时，以另一只完整眼睛为模板。相似度之外仍需瞳孔高光、下缘和面颊。
    Eye[] MatchPartner(List<Eye> source,Map map)
    {
        if(bounds.Width<94 || bounds.Height<176 || bounds.Width>bounds.Height*1.08)return [];
        double center=bounds.X+bounds.Width*.5;
        var hints=map.Eyes?.OrderBy(h=>h[0]).ToArray();
        double best=0;
        Eye[] pair=[];
        foreach(var e in source)
        {
            if(e.Y<bounds.Top+.205*bounds.Height || e.Y>bounds.Top+.52*bounds.Height ||
                e.W<10 || e.W>bounds.Width*.19 || e.H<11 || e.H>bounds.Height*.15)continue;
            int sign=Sign(center-e.X);
            if(sign==0)continue;
            double expected=2*center-e.X;
            double range=Min(.078*bounds.Width,e.W*.81);
            if(hints is {Length:2})
            {
                var first=hints[sign>0?0:1];
                var second=hints[sign>0?1:0];
                if(Abs(first[0]*bounds.Width+bounds.Left-e.X)>e.W*.64 || Abs(first[1]*bounds.Height+bounds.Top-e.Y)>e.H*.47)continue;
                expected=second[0]*bounds.Width+bounds.Left;
                range=Min(range,e.W*.61);
            }
            for(int x=(int)(expected-range);x<=expected+range;x++)
            for(int y=(int)(e.Y-e.H*.235);y<=e.Y+e.H*.235;y++)
            {
                double dx=Abs(x-e.X);
                if(dx<Max(.16*bounds.Width,e.W*1.92) || dx>Min(.47*bounds.Width,e.W*4.7))continue;
                int l=x-e.W/2,r=l+e.W-1,t=y-e.H/2,b=t+e.H-1;
                if(l<bounds.Left+5 || r>=bounds.Right-4 || t<bounds.Top+2 || b>=bounds.Bottom-4)continue;
                int dark=0,high=0,low=255,ink=0,plain=0,mirror=0,skin=0;
                for(int j=0;j<e.H;j++)
                for(int k=0;k<e.W;k++)
                {
                    int lum=L(k+l,j+t);
                    plain+=Abs(lum-L(e.L+k,e.T+j));
                    mirror+=Abs(lum-L(e.R-k,e.T+j));
                    if(lum<107)dark++;
                    if(lum<low){low=lum;ink=px[(j+t)*N+k+l];}
                }
                if(dark<e.W*e.H*.245 || low>87 || !Spark(l,r,t,b))continue;
                for(int k=l;k<=r;k++)
                {
                    int cheek=px[(b+3)*N+k];
                    if((uint)cheek>>24<241 || L(k,b+3)<154)continue;
                    if(k==x)skin=cheek;
                    high++;
                }
                if(high<e.W*.65 || skin==0)continue;
                double diff=Min(plain,mirror)/(double)(e.W*e.H);
                double score=52-diff-.83*Abs(expected-x)-1.3*Abs(e.Y-y);
                if(score<=best)continue;
                best=score;
                var other=new Eye(l,r,t,b,e.Score,skin,ink);
                pair=sign>0?[e,other]:[other,e];
            }
        }
        return pair;
    }
}
