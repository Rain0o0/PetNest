using System.Drawing;
using static System.Math;

namespace PetNest.Frames;

// 先找有明亮两侧和高光的暗色瞳孔，再用上下边缘、间距和成对关系排除发饰和衣纹。
internal sealed partial class EyeTrace
{
    const int N=Portrait.Side;
    readonly byte[] light=new byte[N*N];
    readonly Rectangle bounds;
    readonly int[] px;
    internal sealed record Eye(int L,int R,int T,int B,double Score,int Skin,int Dark)
    {
        internal double X=>(L+R)*.5;
        internal double Y=>(T+B)*.5;
        internal int W=>R-L+1;
        internal int H=>B-T+1;
        internal double[] Area(Rectangle b)=>[(X+.5-b.X)/b.Width,(Y+.5-b.Y)/b.Height,W*.5/b.Width,H*.5/b.Height];
    }
    internal EyeTrace(Portrait portrait)
    {
        bounds=portrait.Bounds;px=portrait.Surface;
        for(int i=0;i<px.Length;i++)
        {
            int p=px[i];
            if((uint)p>>24>=240)light[i]=(byte)(((p>>16&255)+2*(p>>8&255)+(p&255))/4);
        }
    }
    int L(int x,int y)=>light[y*N+x];
    static double Fit(double a,double b)=>Min(a,b)/Max(a,b);

    // 只接受虹膜内的独立反光，不把紧邻白底的轮廓当作眼睛。
    bool Spark(int left,int right,int top,int bottom)
    {
        int w=right-left+1,h=bottom-top+1;
        for(int y=top+h/7;y<=bottom-h/6;y++)
        for(int x=left+w/6;x<=right-w/6;x++)
        {
            int bright=L(x,y);
            if(bright<159)continue;
            int limit=Min(122,bright-67);
            bool Side(int dx,int dy,int reach)
            {
                for(int j=1;j<=reach;j++)
                {
                    int i=x+dx*j,k=y+dy*j;
                    if(i<left || i>right || k<top || k>bottom)break;
                    if(L(i,k)<limit)return true;
                }
                return false;
            }
            if(Side(1,0,w/2) && Side(-1,0,w/2) && Side(0,-1,h/2) && Side(0,1,h/2))return true;
        }
        return false;
    }
    Eye? Measure(int lo,int hi,int y)
    {
        int w=hi-lo+1,x=(lo+hi)/2,r=Max(1,w/4);
        int Mid(int row)
        {
            int sum=0;
            for(int k=x-r;k<=x+r;k++)sum+=L(k,row);
            return sum/(2*r+1);
        }
        bool Bright(int row,int target)
        {
            if(Mid(row)<target)return false;
            int n=0;
            for(int j=lo;j<=hi;j++)if(L(j,row)>target-16)n++;
            return n>=w*.53;
        }
        int up=y,down=y;
        while(up>bounds.Top+1 && y-up<1.6*w && !Bright(up,152))up--;
        while(down<bounds.Bottom-2 && down-y<1.6*w && !Bright(down,182))down++;
        int h=down-up-1;
        if(h<6 || h<w*.65 || h>w*2.12 || !Bright(up,152) || !Bright(down,182) ||
            y<up+.24*h || y>down-.22*h)return null;
        int above=0,below=0,low=255,ink=0,dark=0;
        for(int i=up+1;i<down;i++)
        for(int j=lo;j<=hi;j++)
        {
            int l=L(j,i);
            if((uint)px[i*N+j]>>24<240)return null;
            if(l<low){ink=px[i*N+j];low=l;}
            if(l<112)dark++;
        }
        if(low>84 || dark*4<w*h || !Spark(lo,hi,up+1,down-1))return null;
        int skinRow=Min(bounds.Bottom-1,down+Max(1,h/9));
        double sum=0;
        for(int j=lo;j<=hi;j++)
        {
            if(L(j,Max(bounds.Top,up-h/9))>157)above++;
            if(L(j,skinRow)>162)below++;
            sum+=L(j,y);
        }
        if(above<w*.3 || below<w*.70 || sum/w>116)return null;
        int skin=px[skinRow*N+x];
        if(L(x,skinRow)<170)return null;
        double score=(above+below)/(2d*w)+(1-Abs(2*y-down-up)/(double)h)*.40+
            (1-sum/w/180)+Min(.6,dark/(double)(w*h));
        return new(lo,hi,up+1,down-1,score,skin,ink);
    }

    internal List<Eye> Candidates()
    {
        var list=new List<Eye>();
        int min=Max(6,bounds.Width/38),max=Min(58,(int)(bounds.Width*.29));
        for(int y=bounds.Y+bounds.Height/12;y<bounds.Top+bounds.Height*.72;y++)
        foreach(int threshold in new[]{122,148})
        {
            for(int x=bounds.Left+2;x<bounds.Right-2;x++)
            {
                if(L(x,y)>threshold)continue;
                int a=x;
                while(x<bounds.Right-2 && L(x,y)<=threshold)x++;
                int w=x-a;
                if(w<min || w>max || a-bounds.Left<w/6+1 || bounds.Right-x<w/6+1)continue;
                if(L(a-1-w/7,y)<166 || L(x+w/7,y)<166)continue;
                if(Measure(a,x-1,y) is { } eye)list.Add(eye);
                if(list.Count>1280)return [];
            }
        }
        var kept=new List<Eye>();
        foreach(var e in list.OrderByDescending(a=>a.Score))
            if(!kept.Any(k=>Abs(k.X-e.X)<Max(k.W,e.W)*.6 && Abs(k.Y-e.Y)<Max(k.H,e.H)*.6))kept.Add(e);
        return kept.OrderBy(e=>e.X).ToList();
    }

    internal Eye[] Locate(Map map)
    {
        var all=Candidates();
        double best=0,runner=0;
        Eye[] result=[];
        if(all.Count>32)return [];
        var hints=map.Eyes?.OrderBy(r=>r[0]).ToArray();
        double Bias(Eye e,double[] hint)=>Abs((e.X-bounds.Left)/bounds.Width-hint[0])+Abs((e.Y-bounds.Top)/bounds.Height-hint[1]);
        foreach(var left in all)
        foreach(var right in all)
        {
            double dx=right.X-left.X,dy=Abs(left.Y-right.Y),w=.5*(left.W+right.W),h=.5*(left.H+right.H);
            if(dx<Max(1.82*w,.095*bounds.Width) || dx>Min(8*w,.62*bounds.Width) ||
                dy>Min(.36*h,.13*dx) || Fit(left.W,right.W)<.7 || Fit(left.H,right.H)<.7)continue;
            double center=((left.X+right.X)*.5-bounds.X)/bounds.Width,row=((left.Y+right.Y)*.5-bounds.Y)/bounds.Height;
            if(Abs(center-.5)>.29 || row>.65 || Max(left.H,right.H)>.375*bounds.Height)continue;
            var head=map.Head!;
            if(Abs(center-head[0])>Max(.2,head[2]) || Abs(row-head[1])>Max(.24,head[3]*1.25))continue;
            double hint=hints is {Length:2}?Bias(left,hints[0])+Bias(right,hints[1]):0;
            if(hint>.67)continue;
            int bridge=0;
            int cheek=(left.B+right.B)/2;
            int gap=right.L-left.R;
            for(int x=left.R+1;x<right.L;x++)
                if(L(x,cheek)>143 && (uint)px[cheek*N+x]>>24>=248)bridge++;
            if(bridge<gap*.35)continue;
            double score=left.Score+right.Score+Fit(left.W,right.W)+Fit(left.H,right.H)-dy/h-hint-Abs(center-head[0])-Abs(row-head[1]);
            if(score>best){runner=best;best=score;result=[left,right];}
            else runner=Max(runner,score);
        }
        if(best-runner>.19)return result;
        return best==0?MatchPartner(all,map):[];
    }
}
