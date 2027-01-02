using System.Drawing;
using System.IO;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using static System.Math;
using static PetNest.Frames.Cast;
namespace PetNest.Frames;

// 这副骨架只适用于随稿保存的角色层。发饰和裙摆的定位均在原始画布上。
internal sealed partial class Cast
{
    internal readonly bool IsCassia;
    internal Cast(Skeleton sk,bool cassia)
    {
        Bind=sk; IsCassia=cassia; Back=sk.Picture.Surface;
        Center=new V(192,152); Scale=1; Height=187;
        Lips=new V(0,-20.4); Left=new V(-37,56); Right=new V(37,56);
        Skin=Color.FromArgb(255,231,215); Cuff=Color.FromArgb(255,239,218);
        Sleeve=Color.FromArgb(234,191,155); Outline=Color.FromArgb(85,41,28);
        Speak=true; Shoulder=24; Radius=8;
    }
}

internal sealed partial class Rig
{
    const int W=1024,H=1536,Z=2,Hi=N*Z;
    const double SourceX=512, SourceY=504, FaceScale=4.31;
    int[]? composite;
    internal static int[] ReadInk(byte[] data)
    {
        if(Convert.ToHexString(SHA256.HashData(data))!="3BF97E987F287232DF3E18CD6C0500CD7D820D199229621D49508ABA676C5B89")
            throw new InvalidDataException("角色图层与动作版本不符。");
        using var stream=new MemoryStream(data,false);
        using var bmp=new Bitmap(stream);
        if(bmp.Width!=W||bmp.Height!=H)throw new InvalidDataException("角色图尺寸不符。");
        using var stage=Portrait.BitmapOf(W,H);
        using(var g=Graphics.FromImage(stage)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(bmp,0,0);}
        var plate=Portrait.Read(stage);
        for(int i=0;i<plate.Length;i++)
        {
            uint p=(uint)plate[i],alpha=p>>24;
            if(alpha<5)plate[i]=0;
            else if(alpha>246)plate[i]=(int)(0xff000000 |
                ((p>>16&255)*255/alpha)<<16 | ((p>>8&255)*255/alpha)<<8 | ((p&255)*255/alpha));
        }
        return plate;
    }

    // 先让衣领沿着颈部转动，再按原画坐标分配头身比例，避免抬头时拉长胸针。
    static Dot Silk(double x,double y,Act a,double c,double s)
    {
        double fx=x-a.Head.X,fy=y-a.Head.Y;
        double hx=fx*c+fy*s,hy=fy*c-fx*s;
        double ax=Abs(x),side=2*Ease(-12,12,x)-1;
        double air=Clamp(.71*a.Air+1.25*Sin(a.Phase-.67),-11,11);
        double drag=1.9*Sin(a.Phase+.33*side-y*.022)+air-.20*a.Head.X-.11*a.Angle;
        double turn=Ease(39,66,Abs(hx))*Ease(-85,6,hy);
        double headX=hx-turn*drag*.4-.09*a.Yaw*Ease(18,50,Abs(hx));
        double headY=hy+turn*Sin(a.Phase-.4)*.57;
        if(hy<=-16)return new(SourceX+headX*FaceScale,SourceY+headY*FaceScale);

        double outer=Ease(11,74,ax);
        double settle=Ease(-16,78+25*outer,hy);
        double px=headX+(x-headX)*settle;
        double py=headY+(y-headY)*settle;
        double dip=Clamp(a.Dip,-12,35);
        double v=py+Ease(6,173-dip,py)*dip;
        double body=Ease(-13,35+26*outer,v);
        double breeze=settle*outer*(1-Ease(55,102,v));
        double b=a.Curl*.72+.7*Sin(a.Phase-1.87);
        double hem=Ease(36,96,v)*(1-Ease(121,163,v));
        double skirt=hem*(b*(.63+.41*outer)+air*.36+Sin(v*.046-a.Phase)*1.3);
        double torso=a.Yaw*.74*settle*(1-Ease(0,124,v));
        double chain=(1-Ease(3,18,Abs(px-4)))*Ease(34,52,v)*(1-Ease(70,80,v));
        double foot=Ease(132,163,v)*(1-Ease(23,48,ax));
        double strut=Ease(-14,14,x);
        double left=Clamp(a.FootL.X*.54,-3.44,1.14),right=Clamp(a.FootR.X*.54,-1.14,3.44);
        double tx=left+(right-left)*strut;
        double ty=Max(-6.1,a.FootL.Y*.68)*(1-strut)+Max(-6.1,a.FootR.Y*.68)*strut;
        double bx=px-torso-skirt-(drag+side*Sin(a.Phase-.35)*1.15)*breeze-tx*foot;
        double by=v-ty*foot+hem*outer*(b*.43*side+.63*Sin(.10*x+a.Phase))-.76*breeze*Cos(a.Phase+x*.02);
        bx-=(Sin(a.Phase*2-.64)*.66+.11*air)*chain;
        bx-=side*.32*Sin(a.Phase)*settle*(1-Ease(30,95,v));
        return new(SourceX+bx*(FaceScale+(5.30-FaceScale)*body),SourceY+by*(FaceScale+(5.36-FaceScale)*body));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Pick(int[] px,double x,double y)
    {
        if(x<0||y<0||x>=W-1||y>=H-1)return 0;
        int ix=(int)x,iy=(int)y,i=iy*W+ix;
        uint u=(uint)((x-ix)*256),v=(uint)((y-iy)*256);
        return Blend(Blend((uint)px[i],(uint)px[i+1],u),Blend((uint)px[i+W],(uint)px[i+W+1],u),v);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Lerp(uint a,uint b,double w)=>Blend(a,b,(uint)Clamp((int)(w*256),0,256));

    // 只在两条眼睑之间移动视线。眉毛、鼻梁和外侧发束不参与眨眼变形。
    static uint PortraitDetail(int[] data,double sx,double sy,Act a)
    {
        if(sy>406 && sy<427 && sx>491 && sx<534)
        {
            double k=Ease(408,412,sy)*(1-Ease(420,425,sy))*(1-Ease(15,20,Abs(sx-512)));
            return Lerp(Pick(data,sx,sy),Pick(data,sx,405+(sy-408)*.16),k);
        }
        if(sy<294||sy>391)return Pick(data,sx,sy);
        double d=Abs(sx-512),rx=d-74;
        if(d<31||d>144)return Pick(data,sx,sy);
        double wink=a.Close;
        double lookX=Clamp(a.Look.X,-1.2,1.2),lookY=Clamp(a.Look.Y,-1.2,1.2);
        double maskX=1-Ease(16,34,Abs(d-68));
        double maskY=1-Ease(19,34,Abs(sy-349));
        double rawX=sx-5.8*lookX*maskX*maskY;
        double rawY=sy-4*lookY*maskX*maskY;
        uint original=Pick(data,rawX,rawY);
        if(wink<.002)return original;
        double upper=300+Max(0,Abs(rx-4)-12)*.44+Max(0,42-d)*1.43+Max(0,d-118)*.31;
        double lower=385-.022*Pow(Max(0,Abs(rx)-12),2)-Max(0,d-109)*.18;
        double w=Ease(32,39,d)*(1-Ease(129,141,d))*Ease(upper-5,upper+3,sy)*(1-Ease(lower-2,lower+4,sy));
        if(w<=.0005)return original;
        double edge=Ease(84,137,d);
        uint tint=Lerp(0xffffe3d2,0xfffbb499,.47*edge+.15*Ease(327,384,sy));
        tint=Lerp(tint,0xffc57456,.22*Ease(326,342,sy)*(1-Ease(342,362,sy)));
        double h=353+.082*rx+5.5*Cos(.061*(rx-4))-13.5*a.Squint*(1-Ease(5,46,Abs(rx)));
        double open=Max(.007,1-wink);
        double pos=h+(sy-h)/open;
        double visible=Ease(upper-3,upper+3,pos)*(1-Ease(lower-3,lower+3,pos))*Ease(.04,.25,open);
        uint inner=tint;
        if(visible>.002)inner=Lerp(tint,Pick(data,rawX,pos-4*lookY*maskX*(1-Ease(19,34,Abs(pos-349)))),visible);
        double lid=Ease(.38,.93,wink)*(1-Ease(2.35,4.35,Abs(sy-h)))*Ease(35,53,d)*(1-Ease(115,134,d));
        inner=Lerp(inner,0xff55271f,lid);
        return Lerp(original,inner,w*Ease(0,.115,wink));
    }

    void SilkMesh(Act a,int[] buffer)
    {
        var raw=a.Doll.Bind.Picture.Ink!.Value;
        var (s,c)=SinCos(a.Angle*PI/180);
        var pivot=a.World(default);
        for(int j=0;j<Grid;j++)
        for(int i=0;i<Grid;i++)
            lattice[j*Grid+i]=Silk((i*Pitch-pivot.X)/a.Doll.Scale,(j*Pitch-pivot.Y)/a.Doll.Scale,a,c,s);
        Array.Clear(buffer);
        for(int y=0;y<Hi;y++)
        {
            int row=y/(Z*Pitch);
            double fy=(y%(Z*Pitch)+.5)/(Z*Pitch);
            int left=Grid*row;
            var v=lattice[left];var o=lattice[left+Grid];
            double lx=v.X+(o.X-v.X)*fy,ly=v.Y+(o.Y-v.Y)*fy;
            for(int i=0;i<Grid-1;i++)
            {
                v=lattice[++left];o=lattice[left+Grid];
                double rx=v.X+(o.X-v.X)*fy,ry=v.Y+(o.Y-v.Y)*fy;
                if(!((rx<0&&lx<0)||(ry<0&&ly<0)||(rx>=W&&lx>=W)||(ry>=H&&ly>=H)))
                {
                    double dx=(rx-lx)/(Z*Pitch),dy=(ry-ly)/(Z*Pitch);
                    int dst=y*Hi+i*Z*Pitch;
                    for(int k=0;k<Z*Pitch;k++)
                    {
                        double x0=lx+dx*(k+.5),y0=ly+dy*(k+.5);
                        uint col=(y0>=294&&y0<=427&&x0>=368&&x0<=656)?PortraitDetail(raw,x0,y0,a):Pick(raw,x0,y0);
                        buffer[dst+k]=(int)col;
                    }
                }
                lx=rx;ly=ry;
            }
        }
    }

    Bitmap CassiaFrame(Act a,bool solo)
    {
        a.BindBook();
        if(a.Doll.Iris!=null)return IrisFrame(a,solo);
        composite??=new int[Hi*Hi];
        SilkMesh(a,composite);
        using var hi=Portrait.BitmapOf(Hi,Hi);
        Portrait.Write(hi,composite);
        using(var g=Graphics.FromImage(hi))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.CompositingQuality=CompositingQuality.HighQuality;
            var pivot=a.World(default);
            g.TranslateTransform((float)pivot.X*Z,(float)pivot.Y*Z);
            g.ScaleTransform((float)a.Doll.Scale*Z,(float)a.Doll.Scale*Z);
            new Cel(g,a).ComposeBook(solo);
        }
        var output=Portrait.BitmapOf(N,N);
        try
        {
            using var canvas=Graphics.FromImage(output);
            canvas.CompositingMode=CompositingMode.SourceCopy;
            canvas.PixelOffsetMode=PixelOffsetMode.Half;
            canvas.InterpolationMode=InterpolationMode.HighQualityBicubic;
            canvas.DrawImage(hi,new Rectangle(0,0,N,N),new Rectangle(0,0,Hi,Hi),GraphicsUnit.Pixel);
            return output;
        }
        catch{output.Dispose();throw;}
    }
}
