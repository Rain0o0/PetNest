using static System.Math;
using System.Drawing;

namespace PetNest.Frames;

internal sealed partial class Cast
{
    internal sealed record Textile(V Joint,double Radius,bool Bare,int[] Print,Color Cloth,Color Rim,Color Hand)
    {
        internal const int Rows=46,Columns=22;
        internal int ColorAt(double length,double offset)
        {
            double x=Clamp(offset*.5+.5,0,1)*(Columns-1),y=Clamp(length,0,1)*(Rows-1);
            int i=Min((int)x,Columns-2),j=Min((int)y,Rows-2);
            int k=j*Columns+i;
            uint t=(uint)((x-i)*256);
            return (int)Rig.Blend(Rig.Blend((uint)Print[k],(uint)Print[k+1],t),
                Rig.Blend((uint)Print[k+Columns],(uint)Print[k+Columns+1],t),(uint)((y-j)*256));
        }
    }
    internal readonly Textile? Port,Starboard;
    internal Textile? Arm(int side)=>side<0?Port:Starboard;
    readonly record struct Cut(int Y,double Seam,double Outside,double Limit);
    static Color Solid(int rgb)=>Color.FromArgb(unchecked((int)0xff000000)|rgb);
    static int Middle(List<int> colors,double fraction,int other)
    {
        if(colors.Count==0)return other;
        colors.Sort((a,b)=>Light(a)-Light(b));
        return colors[(int)((colors.Count-1)*fraction)];
    }

    // 先从脖子以下的横截面找躯干中线，左右袖各自保留原画的配色、袖章和明暗。
    (Textile,Textile) Cutting(double eyeY,Patch left,Patch right)
    {
        var b=Bind.Picture.Bounds;
        var src=Bind.Picture.Surface;
        int mid=(int)Round(Center.X);
        double handY=(left.Point.Y+right.Point.Y)*.5,span=right.Point.X-left.Point.X;
        int start=(int)Round(handY-Clamp((handY-eyeY)*.54,39*Scale,60*Scale));
        var axis=new List<int>();
        for(int y=start-2;y<=start+7;y++)
        {
            int l=mid,r=mid;
            while(l>b.Left && (uint)src[y*N+l]>>24>162)l--;
            while(r+1<b.Right && (uint)src[y*N+r]>>24>162)r++;
            if(r-l>span*.27 && r-l<span*.94)axis.Add((l+r)/2);
        }
        double chest=axis.Count<3?Center.X:Clamp(axis.Order().ElementAt(axis.Count/2),Center.X-span*.096,Center.X+span*.096);
        return (Fit(-1,left),Fit(1,right));

        Textile Fit(int side,Patch marker)
        {
            var palm=marker.Point;
            double outHand=side*(palm.X-chest);
            int leftMargin=(int)(side<0?chest-b.Left:b.Right-1-chest);
            int end=Min(b.Bottom-1,(int)Ceiling(palm.Y+Clamp(Max(marker.Width,marker.Height)*.72+5.4,13,20)));
            int origin=Clamp(start,b.Top+1,end-15);
            int At(double x,int y)=>src[Clamp(y,0,N-1)*N+Clamp((int)Round(chest+side*x),0,N-1)];
            bool Ink(double x,int y)=>((uint)At(x,y)>>24)>=92;
            int empty=0;
            for(int j=0;j<15;j++)
            {
                int y=(int)(palm.Y-13+j);
                if(!Ink(outHand+16,y) && !Ink(outHand+22,y))empty++;
            }
            bool outside=empty>=9;
            if(!outside)end=Min(end,(int)Ceiling(palm.Y+12));
            var hand=new List<int>();
            for(int j=-4;j<=4;j++)
            for(int k=-4;k<=4;k++)
            {
                int px=At(outHand+j,(int)palm.Y+k);
                if((uint)px>>24>235)hand.Add(px);
            }
            int skin=Middle(hand,.65,Skin.ToArgb());
            int cloth=Sleeve.ToArgb();
            bool bare=Difference(skin,cloth)<113 && (skin>>16&255)>(skin&255)+19;
            var lines=Trace();
            var samples=new List<int>();
            var ink=new List<int>();
            int[] texture=new int[Textile.Rows*Textile.Columns];
            for(int j=0;j<Textile.Rows;j++)
            {
                double u=j/(Textile.Rows-1d);
                int row=(int)Clamp(Round(4+u*(palm.Y-origin-12)),0,lines.Length-1);
                var slice=lines[row];
                double seam=slice.Seam,limit=Max(seam+5,slice.Outside);
                double center=.5*(seam+limit),half=(limit-seam)*.5;
                for(int k=0;k<Textile.Columns;k++)
                {
                    double v=2*k/(Textile.Columns-1d)-1;
                    int pixel=At(center+v*Max(1,half-1.6),slice.Y);
                    bool good=(uint)pixel>>24>219;
                    if(good && Abs(v)<.68 && u<.89)samples.Add(pixel);
                    texture[j*Textile.Columns+k]=good?Solid(pixel).ToArgb():0;
                }
                for(int k=-2;k<=1;k++)
                {
                    int edge=At(limit+k,slice.Y);
                    if((uint)edge>>24>204)ink.Add(edge);
                }
            }
            cloth=Middle(samples,.56,cloth);
            if(bare && Difference(cloth,skin)>140)bare=false;
            var trim=Solid(Middle(ink,.10,cloth));
            var tone=Solid(cloth);
            var rim=Solid((int)Rig.Blend((uint)trim.ToArgb(),0xff181427,Light(trim.ToArgb())>122?144u:80u));
            int emptyColor=tone.ToArgb();
            for(int i=0;i<texture.Length;i++)if(texture[i]==0)texture[i]=emptyColor;
            int armLength=Max(2,(int)(palm.Y-origin));
            double width=lines.Skip(armLength/3).Take(armLength/2).Average(z=>z.Outside-z.Seam);
            double radius=bare?Clamp(width/Scale*.48,4.4,6.6):Clamp(width/Scale*.47,7.2,outside?12:9.3);
            var attachment=lines[Min(10,lines.Length-1)];
            double offset=Clamp(attachment.Seam+radius*.46,span*.17,span*.322);
            var pivot=Local(new V(chest+side*offset,origin+8));
            Heal(lines);
            return new(pivot,radius,bare,texture,tone,rim,Solid(skin));

            // 每一行只在袖缝附近找边界，连续路径比单个像素的颜色更可靠。
            Cut[] Trace()
            {
                int count=end-origin+1;
                double shoulder=Clamp(span*(bare?.145:.194),13,27);
                double lower=Clamp(outHand-(bare?10:13)*Scale,span*.208,span*.417);
                var bottom=new List<int>();
                for(int y=end-1;y<=end+4;y++)
                {
                    int w=(int)Round(.16*span);
                    while(w<leftMargin && Ink(w,y))w++;
                    if(w>=span*.21 && w<Min(outHand+6,span*.585))bottom.Add(w);
                }
                double hip=bottom.Count<3?lower:bottom.Order().ElementAt(bottom.Count/2);
                int low=(int)Max(5,shoulder-8),high=Max(low+6,Min(leftMargin,(int)Max(outHand+6,hip+4)));
                int width=high-low+1;
                var prev=new int[count,width];
                var cost=new double[width];
                var next=new double[width];
                var extent=new double[count];
                for(int i=0;i<count;i++)
                {
                    int y=origin+i;
                    double u=Clamp(i/(palm.Y-origin),0,1);
                    double d=shoulder+(lower-shoulder)*Pow(u,1.29);
                    d+=(hip-lower)*Ease(palm.Y-10,end-1,y);
                    double path=shoulder+6+u*(outHand-shoulder-6);
                    int outer=Min(leftMargin,(int)Round(path+(bare?7:13)*Scale+2));
                    int far=Min(leftMargin,(int)Ceiling(Max(outer+5,outHand+16)));
                    if(outside)
                    {
                        outer=far;
                        while(outer>low && !Ink(outer,y))outer--;
                    }
                    else
                    {
                        double target=path+7.3*Scale;
                        double best=double.NegativeInfinity;
                        int exterior=At(target+6,y);
                        for(int e=(int)Max(target-7,d+4);e<=Min(target+4,leftMargin);e++)
                        {
                            int a=At(e-2,y),z=At(e+2,y);
                            double score=Difference(a,z)*.49-Difference(z,exterior)*.39-7.5*Abs(e-target);
                            if(score>best){best=score;outer=e;}
                        }
                    }
                    for(int x=low;x<=high;x++)
                    {
                        double penalty=Pow((x-d)/(3.8*Scale+1.4),2);
                        int c=At(x,y),a=At(x-2,y),z=At(x+2,y);
                        if(!Ink(x-2,y))penalty+=4;
                        if(bare && Bind.Picture.Removed && Light(a)>218)penalty+=6;
                        if(x>=outer && y<palm.Y-5)penalty+=2;
                        if(Ink(x,y))
                        {
                            double edge=Max(0,Light(a)+Light(z)-2*Light(c));
                            penalty-=Min(2.15,edge/82d+Difference(a,z)/297d);
                        }
                        else if(y>palm.Y-3 && Ink(x-1,y))penalty-=2;
                        int k=x-low,best=k;
                        double smallest=cost[k];
                        for(int t=Max(0,k-2);t<=Min(width-1,k+2);t++)
                        {
                            double trial=cost[t]+Abs(k-t)*.29+(Abs(k-t)>1?1.38:0);
                            if(trial>=smallest)continue;
                            best=t;smallest=trial;
                        }
                        next[k]=smallest+penalty;prev[i,k]=best;
                    }
                    (cost,next)=(next,cost);
                    extent[i]=outer;
                }
                var cut=new Cut[count];
                int choice=Array.IndexOf(cost,cost.Min());
                for(int j=count-1;j>=0;j--)
                {
                    int y=origin+j;
                    double seam=choice+low;
                    if(outside && y>origin+11)
                    {
                        for(int x=low;x<seam;x++)
                        {
                            if(Ink(x,y) || Ink(x+1,y))continue;
                            seam=x;break;
                        }
                    }
                    if(outside && bare && Bind.Picture.Removed)
                    {
                        for(int x=low;x<seam;x++)
                        {
                            if(Light(At(x,y))<201 || Light(At(x+1,y))<216)continue;
                            seam=Max(low,x-1.6);break;
                        }
                    }
                    double edge=Max(extent[j],seam+2);
                    double limit=outside?Min(leftMargin,outHand+21):Max(edge+2,Max(seam+9,shoulder+8+Clamp((double)j/(palm.Y-origin),0,1)*(outHand-shoulder-8)+11));
                    cut[j]=new(y,seam,edge,limit);
                    choice=prev[j,choice];
                }
                if(outside)
                {
                    int previous=-1;
                    for(int j=10;j<count-1;j++)
                    {
                        int y=cut[j].Y;
                        int split=low;
                        while(split<outHand && (uint)At(split,y)>>24>137)split++;
                        if(split>=outHand-3 || !Enumerable.Range(split+1,Max(1,(int)(outHand+5-split))).Any(x=>Ink(x,y)))continue;
                        cut[j]=cut[j] with {Seam=Min(cut[j].Seam,split-.63)};
                        if(previous>=0 && j-previous<=15)
                        {
                            for(int k=previous+1;k<j;k++)
                            {
                                double cap=cut[previous].Seam+(cut[j].Seam-cut[previous].Seam)*(k-previous)/(j-previous);
                                cut[k]=cut[k] with {Seam=Min(cut[k].Seam,cap)};
                            }
                        }
                        previous=j;
                    }
                }
                for(int pass=0;pass<(bare?4:2);pass++)
                for(int j=1;j<count-1;j++)
                    cut[j]=cut[j] with {Seam=(cut[j-1].Seam+cut[j].Seam*2+cut[j+1].Seam)*.25};
                return cut;
            }

            void Heal(Cut[] rows)
            {
                foreach(var line in rows)
                {
                    int y=line.Y;
                    double mix=Ease(origin-2,origin+8,y)*Ease(end+1,end-3,y);
                    double limit=line.Limit;
                    uint fill=0;
                    if(!outside)
                    {
                        var buffer=new List<int>();
                        for(int n=-4;n<=4;n++)
                        for(int j=0;j<5;j++)
                        {
                            int px=At(limit+j,y+n);
                            if((uint)px>>24>215)buffer.Add(px);
                        }
                        fill=(uint)Middle(buffer,.47,At(limit+1,y));
                    }
                    for(int x=(int)line.Seam-1;x<=limit;x++)
                    {
                        int ix=(int)Round(chest+side*x);
                        if(ix<0 || ix>=N)continue;
                        int k=y*N+ix;
                        double distance=x-line.Seam;
                        if(distance< -1.1)continue;
                        uint a=(uint)src[k];
                        uint back=fill;
                        if(!outside && distance>2.2)
                        {
                            var reflected=(uint)At(limit+1+(limit-x)*.45,y);
                            if(reflected>>24>=235 && Difference((int)reflected,(int)fill)<79)
                                back=Rig.Blend(fill,reflected,94);
                        }
                        double fade=outside?1:Ease(limit+1,limit-3,x);
                        double edge=Ease(-1.15,.03,distance);
                        uint patch=Rig.Blend((uint)rim.ToArgb(),back,(uint)(Ease(-.1,1.35,distance)*256));
                        if(a>>24<90 && outside)patch=0;
                        Back[k]=(int)Rig.Blend(a,patch,(uint)(mix*edge*fade*256));
                    }
                }
            }
        }
    }
}
