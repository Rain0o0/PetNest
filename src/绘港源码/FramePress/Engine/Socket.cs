using static System.Math;

namespace PetNest.Frames;

internal sealed partial class EyeTrace
{
    static bool SkinPixel(int c)
    {
        int r=c>>16&255,g=c>>8&255,b=c&255;
        return (uint)c>>24>=242 && r>=190 && b>=109 && g>=124 && r-g>=6 && g-b is >1 and <65 && r-b<=122;
    }

    // 瞳孔的高光有时会把深色横截面截成两段。用相邻行恢复虹膜宽度，沿下缘继续查到皮肤。
    internal Eye[] Sockets(Eye[] eyes)
    {
        if(eyes.Length!=2 || bounds.Height<170 || bounds.Width>bounds.Height*1.02 ||
            eyes.Any(e=>e.W<11 || e.H<12 || e.H>39 || e.W>36))return eyes;
        Eye FitOne(Eye e,int side)
        {
            int l=e.L,r=e.R;
            if(e.H>e.W*1.33)
            {
                var rows=new List<(int L,int R)>();
                for(int y=(int)e.Y-1;y<=e.B-2;y++)
                {
                    int seed=Clamp((int)e.X-side*e.W/3,1,N-2);
                    if(L(seed,y)>156)continue;
                    int a=seed,z=seed;
                    while(a>bounds.Left && L(a-1,y)<162)a--;
                    while(z<bounds.Right-1 && L(z+1,y)<162)z++;
                    int width=z-a+1;
                    if(width>e.W*1.08 && width<Min(e.H*1.09,e.W*1.84) &&
                        Abs(e.X-(a+z)*.5)<e.W*.68)rows.Add((a,z));
                }
                if(rows.Count>=3)
                {
                    int m=rows.Count/2;
                    l=rows.Select(x=>x.L).Order().ElementAt(m);
                    r=rows.Select(x=>x.R).Order().ElementAt(m);
                }
            }
            int x=(l+r)/2,w=r-l+1;
            int bottom=e.B;
            var skin=new List<int>();
            for(int y=e.B+1;y<=Min(e.B+9,bounds.Bottom-2);y++)
            {
                int n=0;
                for(int j=x-w/3;j<=x+w/3;j++)if(SkinPixel(px[y*N+j]))n++;
                if(n<w*.38)continue;
                bottom=y-1;
                for(int j=x-w/3;j<=x+w/3;j++)
                for(int k=y;k<=y+1;k++)
                    if(SkinPixel(px[k*N+j]))skin.Add(px[k*N+j]);
                break;
            }
            if(skin.Count<w*.55 || !Spark(l,r,e.T,bottom))return e;
            int tone=skin.OrderBy(v=>v>>8&255).ElementAt(skin.Count*3/4);
            return e with {L=l,R=r,B=bottom,Skin=tone};
        }
        var left=FitOne(eyes[0],-1);
        var right=FitOne(eyes[1],1);
        if(Fit(left.H,right.H)<.74 || Fit(left.W,right.W)<.75 || right.X-left.X<1.80*Max(left.W,right.W) ||
            Abs(left.Y-right.Y)>Max(left.H,right.H)*.21)return eyes;
        return [left,right];
    }

    // 闭眼时取色自眼角和眼下，不把金色虹膜、睫毛或头发当作肤色。
    Spot[] PaintedLid(Eye e,int side)
    {
        var cheek=new List<int>();
        int w=e.W,h=e.H;
        int from=Max(bounds.X,e.L-w*2/3),to=Min(bounds.Right-1,e.R+w*2/3);
        for(int y=e.B+1;y<=Min(e.B+4,bounds.Bottom-1);y++)
        for(int x=e.L;x<=e.R;x++)
            if(SkinPixel(px[y*N+x]))cheek.Add(px[y*N+x]);
        if(cheek.Count<w)return [];
        int at=cheek.OrderBy(c=>c>>8&255).ElementAt(cheek.Count*3/4);
        int bridge=(int)Round(e.X-side*w*.66);
        var middle=new List<int>();
        for(int y=(int)e.Y;y<=e.B+2;y++)
        for(int x=Max(bounds.Left,bridge-3);x<=Min(bounds.Right-1,bridge+3);x++)
            if(SkinPixel(px[y*N+x]))middle.Add(px[y*N+x]);
        int high=middle.Count>w/2?middle.OrderBy(c=>c>>8&255).ElementAt(middle.Count*2/3):at;
        var mask=new List<Spot>();
        for(int x=from;x<=to;x++)
        {
            double u=(x-e.X)*side/w;
            double ell=(u-.115)/.696;
            double bend=.59-.148*ell*ell;
            double width=Clamp((1-Abs(ell))*5+.2,0,1);
            double top=-.044+.30*Pow(Max(0,Abs(u-.13)-.10),2);
            int hair=px[Max(bounds.Top,e.T-4)*N+x];
            double bottom=1.10-.20*Pow(Abs(u-.04),2);
            for(int y=Max(bounds.Top,e.T-3);y<=Min(bounds.Bottom-1,e.B+3);y++)
            {
                double v=(y-e.T+.5)/h;
                int i=y*N+x;
                if((uint)px[i]>>24<239)continue;
                double outer=1.005-.42*Pow((v-.424)/.636,2);
                double inner=.65-.19*Pow((v-.40)/.65,2);
                double amount=Clamp((outer-u)*w*.77+.6,0,1)*Clamp((u+inner)*w*.79+.53,0,1)
                    *Clamp((v-top)*h*.58+.35,0,1)*Clamp((bottom-v)*h*.69+.53,0,1);
                if(amount<=0)continue;
                if(v<.34 && (uint)hair>>24>239 && !SkinPixel(hair))
                {
                    int pixel=px[i];
                    int delta=Abs((pixel>>16&255)-(hair>>16&255))+Abs((pixel&255)-(hair&255))+Abs((pixel>>8&255)-(hair>>8&255));
                    double hairline=Cast.Ease(118,25,delta)*Cast.Ease(.34,.03,v)*Cast.Ease(.24,.55,Abs(u));
                    if(L(x,y)>115 || (hair>>8&255)>60)amount*=1-hairline;
                }
                uint fill=Rig.Blend((uint)high,(uint)at,(uint)(Cast.Ease(.18,1.14,v+.16*u)*236));
                var shade=Cast.Ease(.41,-.17,v)*.19;
                fill=Rig.Blend(fill,0xffbd6f59,(uint)(shade*256));
                mask.Add(new(i,v,bend,amount,width,fill,(uint)e.Dark,Clamp(ell*ell,.0001,1)));
            }
        }
        return mask.ToArray();
    }
}
