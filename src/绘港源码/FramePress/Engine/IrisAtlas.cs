using System.Drawing;
using System.IO;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using static System.Math;
namespace PetNest.Frames;

// 以画师交付的图集为坐标系；同一份原稿供各动作并行采样，绝不拿上一帧做底图。
internal sealed class IrisTile
{
    readonly int[] pixels;
    readonly int w,h;
    readonly double rx,ry;
    readonly Bitmap? stamp;
    internal readonly Rectangle Region;
    internal IrisTile(Bitmap atlas,Rectangle area,double ratio,bool brush=false)
    {
        Region=area;
        w=(int)Round(area.Width*ratio);h=(int)Round(area.Height*ratio);
        rx=(double)w/area.Width;ry=(double)h/area.Height;
        var bmp=Portrait.BitmapOf(w,h);
        using(var g=Graphics.FromImage(bmp))
        {
            g.CompositingMode=CompositingMode.SourceCopy;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(atlas,new Rectangle(0,0,w,h),area,GraphicsUnit.Pixel);
        }
        pixels=Portrait.Read(bmp);
        for(int i=0;i<pixels.Length;i++)
        {
            uint p=(uint)pixels[i],a=p>>24;
            if(a<12)pixels[i]=0;
            else if(a>=242)
                pixels[i]=(int)(0xff000000|Min(255u,(p>>16&255)*255/a)<<16|Min(255u,(p>>8&255)*255/a)<<8|Min(255u,(p&255)*255/a));
        }
        if(brush){Portrait.Write(bmp,pixels);stamp=bmp;}else bmp.Dispose();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal uint At(double x,double y)
    {
        double u=(x-Region.X)*rx-.5,v=(y-Region.Y)*ry-.5;
        if(u<0||v<0||u>=w-1||v>=h-1)return 0;
        int i=(int)u,j=(int)v,n=i+j*w;
        uint a=(uint)pixels[n],b=(uint)pixels[n+1],c=(uint)pixels[n+w],d=(uint)pixels[n+w+1];
        if((a|b|c|d)==0)return 0;
        uint du=(uint)((u-i)*256),dv=(uint)((v-j)*256);
        return Rig.Blend(Rig.Blend(a,b,du),Rig.Blend(c,d,du),dv);
    }

    internal void Paint(Graphics g,double ax,double ay,double width,double height)
    {
        lock(stamp!)g.DrawImage(stamp,new RectangleF((float)((Region.X-ax)*width/Region.Width),(float)((Region.Y-ay)*height/Region.Height),(float)width,(float)height));
    }
}

// 每张立绘独自持有惰性加载的图层。预览或生成另一位角色时，不切换进程级状态。
internal sealed partial class Portrait
{
    internal Lazy<IrisAtlas>? Layers {get;private set;}
    internal Lazy<int[]>? Ink {get;private set;}

    internal static Portrait Stock(byte[] data,string key,Func<string,byte[]> part)
    {
        var art=Decode(data);
        switch((key,Convert.ToHexString(SHA256.HashData(data))))
        {
            case ("tide","741C239364C55FA39AA4144976FC16D5C7FE9F1EAF286D0FA4497B64CB732571"):
                art.Layers=new(()=>new IrisAtlas(part,true));break;
            case ("pear","CDB039B2B3FFA8717275F43F0BF5A1AEF4A4DEA2C8A1B8164E7735B05EBC1CEE"):
                art.Layers=new(()=>new IrisAtlas(part,false));break;
            case ("cape","E125B0AAA1A97BD4F7C357FAED588DDDC1058CE3C92B47C7F091EA6C4E11A0D8"):
                art.Ink=new(()=>Rig.ReadInk(part("ink")));break;
            default:throw new InvalidDataException("角色立绘与动作版本不符。");
        }
        return art;
    }
}

internal sealed class IrisAtlas
{
    internal readonly IrisTile Head,Hair,Tail,Skirt,LegL,LegR,Silk,Fist,Point,Peace,Wave;
    internal readonly IrisTile? Cuff;
    internal readonly bool Ocean;

    internal IrisAtlas(Func<string,byte[]> part,bool ocean)
    {
        Ocean=ocean;
        MemoryStream Sheet(string name,string digest)
        {
            var data=part(name);
            if(Convert.ToHexString(SHA256.HashData(data))!=digest)
                throw new InvalidDataException("角色图层与动作版本不符："+name);
            return new MemoryStream(data,false);
        }
        using var a=Sheet("head",ocean?"C711ABB48C229AD266447A19BF035F6CA060614D75C66B1EDA82CBF25F8EAD1A":"FFAE1A866212B9F4F831F86C1FE3982A7CD857D48C5A00CA7EEA64F27D58E245");
        using var b=Sheet("hair",ocean?"8BF63707AEBA59343CB635DB8D449AD6E4273E41DCF6FD271E6E8C7740329524":"D127A82949227927D328E7348C9C595C3471432270867E60D96E098ACF43AC56");
        using var c=Sheet("dress",ocean?"538E100A7443A0AE00EEFA003BFC6F1D8F6E5D65248B2508892FD2A56FE864FF":"AD2C138FEAF986E40388CFA9A12E36CF3996185ADC0F4D9EEC647589B8B76800");
        using var d=Sheet("arms",ocean?"DF9F65B0FA46BE5D0F877A6B5539BF89D6C9AEE74808A23320A22CD19C73C1E3":"D6401654D2CDD582CDA4A1DD5BE7B5D1CF8E06D0DD8CEFBADC038203ACAE536B");
        using var face=new Bitmap(a);
        using var rear=new Bitmap(b);
        using var clothes=new Bitmap(c);
        using var arms=new Bitmap(d);
        if(ocean)
        {
            Head=new(face,new(0,0,1254,1254),.372);
            Hair=new(rear,new(0,0,1024,865),.452);
            Tail=new(rear,new(80,873,854,663),.39);
            Skirt=new(clothes,new(0,0,1024,1024),.376);
            LegL=new(clothes,new(209,1026,224,510),.42);
            LegR=new(clothes,new(601,1026,203,510),.42);
            Silk=new(arms,new(80,11,355,465),.32,true);
            Cuff=new(arms,new(631,6,271,500),.31,true);
            Wave=new(arms,new(1057,30,430,458),.28,true);
            Point=new(arms,new(139,532,268,485),.31,true);
            Fist=new(arms,new(604,610,320,370),.29,true);
            Peace=new(arms,new(1047,611,460,332),.29,true);
            return;
        }
        Head=new(face,new(0,0,1254,1254),.356);
        Hair=new(rear,new(0,0,1024,1140),.44);
        Tail=new(rear,new(0,1160,1024,376),.39);
        Skirt=new(clothes,new(80,0,864,810),.42);
        LegL=new(clothes,new(174,817,280,719),.45);
        LegR=new(clothes,new(566,817,286,719),.45);
        Silk=new(arms,new(65,0,481,1254),.26);
        Wave=new(arms,new(580,190,315,321),.33,true);
        Peace=new(arms,new(973,190,210,321),.34,true);
        Point=new(arms,new(634,719,199,310),.32,true);
        Fist=new(arms,new(967,776,220,248),.30,true);
    }
}

internal sealed partial class Cast
{
    internal readonly IrisAtlas? Iris;
    internal bool Ocean=>Iris?.Ocean==true;
    internal Cast(Skeleton sk,IrisAtlas atlas):this(sk,true)
    {
        Iris=atlas;
        if(atlas.Ocean)
        {
            Center=new V(187,154);
            Lips=new V(.24,-13.6);
            Left=new V(-42,49);Right=new V(42,49);
            Skin=Color.FromArgb(255,225,217);Cuff=Color.FromArgb(252,247,255);
            Sleeve=Color.FromArgb(47,48,92);Outline=Color.FromArgb(23,21,56);
            return;
        }
        Center=new V(192,156);
        Lips=new V(.18,-14.32);
        Left=new V(-39,53);Right=new V(39,53);
        Skin=Color.FromArgb(255,225,214);Cuff=Color.FromArgb(248,238,255);
        Sleeve=Color.FromArgb(91,60,173);Outline=Color.FromArgb(41,24,73);
    }
}
