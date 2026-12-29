using static System.Math;

namespace PetNest.Frames;

// 在原画坐标里缓存眼睑遮罩；一整个动作共用同一组边缘、皮肤取色和睫毛色。
internal sealed partial class EyeTrace
{
    internal readonly record struct Spot(int Index,double Y,double Seam,double Amount,double Width,uint Skin,uint Ink,double Shape=0);
    internal Spot[] Mask(Eye eye,int direction)
    {
        if(eye.W>=11 && eye.H>=12 && bounds.Height>=176 && bounds.Width<bounds.Height && SkinPixel(eye.Skin))
        {
            var painted=PaintedLid(eye,direction);
            if(painted.Length>0)return painted;
        }
        var spots=new List<Spot>();
        int w=eye.W,h=eye.H;
        int edge=Max(2,(int)Round(.42*w));
        int y0=Max(bounds.Top,eye.T-Max(1,h/8)),y1=Min(bounds.Bottom-1,eye.B+Max(2,h/6));
        int high=Min(bounds.Bottom-1,eye.B+Max(1,h/8));
        int from=Max(bounds.X,eye.L-w/2),to=Min(bounds.Right,eye.R+w/2+1);
        var palette=Enumerable.Range(from,to-from).Where(j=>L(j,high)>165).OrderBy(j=>L(j,high)).ToArray();
        if(palette.Length<w*.58)return [];
        int baseX=palette[(int)(palette.Length*.82)];
        uint skin=(uint)px[high*N+baseX],ink=(uint)eye.Dark;
        if(skin>>24<245 || ink>>24<245)return [];
        bool lash=false;
        for(int j=eye.T;j<=eye.T+h/3;j++)
        {
            int dark=0;
            for(int i=eye.L-w/5;i<=eye.R+w/5;i++)if(L(i,j)<65)dark++;
            if(dark>w*1.06)lash=true;
        }
        for(int x=Max(bounds.Left,eye.L-edge);x<=Min(bounds.Right-1,eye.R+edge);x++)
        {
            double rx=(x-eye.X)/w;
            double u=rx/(lash?.73:.5);
            double line=.6-.157*u*u;
            double width=Clamp((1-Abs(u))*w*.29+.3,0,1);
            uint upper=(uint)px[Max(bounds.Top,eye.T-2)*N+x];
            double shadow=upper>>24>=245?Clamp((166-L(x,Max(bounds.Top,eye.T-2)))/75d,0,1):0;
            for(int y=y0;y<=y1;y++)
            {
                int i=y*N+x;
                if((uint)px[i]>>24<245)continue;
                double v=(y-eye.T+.5)/h;
                double amount;
                uint fill=skin;
                if(lash)
                {
                    double side=.6+.26*Clamp((.57-v)*3,0,1);
                    double top=-.1+.208*u*u;
                    double bottom=1.11-.2*u*u;
                    amount=Clamp((side-Abs(rx))*w*.46+.55,0,1)*Clamp((v-top)*h*.42+.34,0,1)*Clamp((bottom-v)*h*.37+.5,0,1);
                    double fringe=Clamp((.28-v)*3.6+Abs(rx)*.45,0,1);
                    double tone=shadow*fringe+(1-shadow)*.12*Clamp(1-v,0,1);
                    if(upper>>24>=245)fill=Rig.Blend(skin,upper,(uint)(tone*256));
                    double blush=Clamp((v-.73)*3.6,0,1);
                    fill=Rig.Blend(fill,(uint)eye.Skin,(uint)(blush*170));
                }
                else
                {
                    double dist=Pow(Abs(rx/.60),2.5)+Pow(Abs((v-.5)/.60),2.5);
                    amount=Clamp((1.43-dist)*2.5,0,1);
                }
                if(amount>0)spots.Add(new(i,v,line,amount,width,fill,ink));
            }
        }
        return spots.ToArray();
    }
    internal static void Close(Spot[] mask,Eye eye,double f,int[] layer,double joy=0)
    {
        double feather=1.15/eye.H;
        double weight=Clamp(f*4,0,1);
        foreach(var s in mask)
        {
            double arc=s.Seam+joy*(1.037-2*s.Seam);
            double y=.08+(arc-.08)*f+.25*s.Shape*(1-f);
            double lower=1.02+(arc-1.02)*f-.21*s.Shape*(1-f);
            double lid=Clamp((Max(y-s.Y,s.Y-lower)/feather)+.5,0,1);
            double stroke=Clamp((Max(.99,eye.H*.067)*(.5+s.Width*.5)/eye.H-Abs(s.Y-y))/feather+.5,0,1)*s.Width;
            double rim=Clamp((.72/eye.H-Abs(s.Y-lower))/feather+.5,0,1)*s.Width*.52*(1-f);
            if(s.Shape>0)stroke=Max(stroke,rim);
            uint p=(uint)layer[s.Index];
            p=Rig.Blend(p,s.Skin,(uint)(s.Amount*lid*weight*256));
            layer[s.Index]=(int)Rig.Blend(p,s.Ink,(uint)(s.Amount*stroke*weight*244));
        }
    }
}
