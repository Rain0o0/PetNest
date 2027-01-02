using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Buffers.Binary;

namespace PetNest.Frames;

internal sealed partial class Portrait
{
    internal const int Side=384;
    internal readonly byte[] Reference;
    internal readonly int[] Surface;
    internal readonly Rectangle Bounds;
    internal readonly bool Removed;
    internal readonly double Magnification;
    internal readonly string Id;
    internal Portrait(byte[] reference,int[] pixels,Rectangle bounds,bool removed,double magnification=1)
    {
        Reference=reference;Surface=pixels;Bounds=bounds;Removed=removed;Magnification=magnification;
        Id=Convert.ToHexString(SHA256.HashData(reference));
    }

    internal static Bitmap BitmapOf(int width,int height)
    {
        var canvas=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
        canvas.SetResolution(96,96);
        return canvas;
    }
    internal static int[] Read(Bitmap bitmap)
    {
        int[] data=new int[bitmap.Width*bitmap.Height];
        var b=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
        try {Marshal.Copy(b.Scan0,data,0,data.Length);}
        finally {bitmap.UnlockBits(b);}
        return data;
    }
    internal static void Write(Bitmap bitmap,int[] data)
    {
        if(data.Length!=bitmap.Width*bitmap.Height)throw new ArgumentException("画布尺寸不符。");
        var b=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try {Marshal.Copy(data,0,b.Scan0,data.Length);}
        finally {bitmap.UnlockBits(b);}
    }

    static void Paint(Bitmap target,Image source,Rectangle dest,Rectangle from)
    {
        using var gfx=Graphics.FromImage(target);
        gfx.CompositingMode=CompositingMode.SourceCopy;
        gfx.CompositingQuality=CompositingQuality.HighQuality;
        gfx.InterpolationMode=InterpolationMode.HighQualityBicubic;
        gfx.PixelOffsetMode=PixelOffsetMode.Half;
        using var options=new ImageAttributes();
        options.SetWrapMode(WrapMode.TileFlipXY);
        gfx.DrawImage(source,dest,from.X,from.Y,from.Width,from.Height,GraphicsUnit.Pixel,options);
    }
    internal static byte[] Png(Image image)
    {
        using MemoryStream ms=new();
        image.Save(ms,ImageFormat.Png);
        return ms.ToArray();
    }

    static byte[] SourceData(string path)
    {
        using var file=File.OpenRead(path);
        if(file.Length is < 24 or >16777216)throw new InvalidDataException("请选择 16 MiB 以内的 PNG 或 JPEG 图片。");
        var bytes=new byte[file.Length];file.ReadExactly(bytes);
        int w=0,h=0;
        if(BinaryPrimitives.ReadUInt64BigEndian(bytes)==0x89504e470d0a1a0a && bytes.AsSpan(12,4).SequenceEqual("IHDR"u8))
        {
            w=BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16));
            h=BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20));
        }
        else if(bytes[0]==255 && bytes[1]==216)
        {
            int i=2;
            while(i<bytes.Length-9 && bytes[i++]==255)
            {
                while(i<bytes.Length-9 && bytes[i]==255)i++;
                int marker=bytes[i++];
                if(marker is 0xd9 or 0xda)break;
                int len=BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(i));
                if(len<2 || len>bytes.Length-i)break;
                if(marker is 0xc0 or 0xc1 or 0xc2)
                {
                    h=BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(i+3));
                    w=BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(i+5));break;
                }
                i+=len;
            }
        }
        if(w==0 || h==0)throw new InvalidDataException("文件不是可读取的 PNG 或 JPEG。");
        if(w is <32 or >8192 || h is <32 or >8192 || (long)w*h>25000000)
            throw new InvalidDataException("每边需 32–8192 像素，总像素不超过 2500 万。");
        return bytes;
    }

    // 只抠与画面边缘相连的底色，不把眼白、衣纹或图案中的同色像素一起清掉。
    static bool Cut(int[] p,int w,int h)
    {
        int Difference(int a,int b)=>Math.Max(Math.Abs((a&255)-(b&255)),Math.Max(Math.Abs((a>>8&255)-(b>>8&255)),Math.Abs((a>>16&255)-(b>>16&255))));
        var corners=new[]{p[0],p[w-1],p[^w],p[^1]};
        if(corners.Count(c=>(uint)c>>24<64)>=2 || p.Count(c=>(uint)c>>24<16)>p.Length/25)return false;
        int bg=corners.MaxBy(q=>corners.Count(c=>Difference(q,c)<18));
        if(corners.Count(c=>Difference(bg,c)<18)<3)throw new InvalidDataException("背景颜色不一致。请先去掉背景，导出透明 PNG。");
        var q=new Queue<int>();
        var seen=new bool[p.Length];
        void Seed(int i)
        {
            if(seen[i])return;
            seen[i]=true;
            int delta=Difference(p[i],bg);
            if(delta>42)return;
            if(delta<=20){p[i]=0;q.Enqueue(i);return;}
            int a=(delta-20)*255/22;
            int Ch(int offset)=>Math.Clamp((p[i]>>offset&255)-(bg>>offset&255)*(255-a)/255,0,a);
            p[i]=a<<24|Ch(16)<<16|Ch(8)<<8|Ch(0);
        }
        for(int x=0;x<w;x++){Seed(x);Seed((h-1)*w+x);}
        for(int y=0;y<h;y++){Seed(y*w);Seed(y*w+w-1);}
        while(q.TryDequeue(out int i))
        {
            if(i%w!=0)Seed(i-1);if(i%w!=w-1)Seed(i+1);
            if(i>=w)Seed(i-w);if(i<p.Length-w)Seed(i+w);
        }
        if(p.Count(c=>c==0)<p.Length/16)throw new InvalidDataException("主体和背景分不开。请改用透明底的单人立绘。");
        return true;
    }

    internal static Portrait Load(string path)=>Decode(SourceData(path));

    internal static Portrait Decode(byte[] bytes)
    {
        using var ms=new MemoryStream(bytes,false);
        try
        {
            using var img=Image.FromStream(ms,false,true);
            if(img.PropertyIdList.Contains(0x112) && img.GetPropertyItem(0x112)?.Value is {Length:>=2} orientation)
            {
                var flip=orientation[0] switch
                {
                    2=>RotateFlipType.RotateNoneFlipX,3=>RotateFlipType.Rotate180FlipNone,4=>RotateFlipType.Rotate180FlipX,
                    5=>RotateFlipType.Rotate90FlipX,6=>RotateFlipType.Rotate90FlipNone,7=>RotateFlipType.Rotate270FlipX,
                    8=>RotateFlipType.Rotate270FlipNone,_=>RotateFlipType.RotateNoneFlipNone
                };
                if(flip!=RotateFlipType.RotateNoneFlipNone)img.RotateFlip(flip);
            }
            double f=Math.Min(1,1024d/Math.Max(img.Width,img.Height));
            int w=(int)Math.Round(img.Width*f),h=(int)Math.Round(img.Height*f);
            using var sheet=BitmapOf(w,h);
            Paint(sheet,img,new Rectangle(0,0,w,h),new Rectangle(0,0,img.Width,img.Height));
            var pixels=Read(sheet);bool removed=Cut(pixels,w,h);
            if(removed)Write(sheet,pixels);
            int minX=w,minY=h,maxX=-1,maxY=-1,count=0;
            for(int i=0;i<pixels.Length;i++)if(((uint)pixels[i]>>24)>35)
            {
                int x=i%w,y=i/w;count++;
                minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);
            }
            int width=maxX-minX+1,height=maxY-minY+1;
            if(count<220 || width<16 || height<16 || count<width*height*.028)
                throw new InvalidDataException("没找到清楚的角色轮廓。请裁掉空白，保留完整的角色。");
            if(Math.Max(width,height)>8*Math.Min(width,height))
                throw new InvalidDataException("角色轮廓过细。请检查画面边缘是否有未去掉的底色或杂点。");
            var crop=new Rectangle(minX,minY,width,height);
            double s=Math.Min(1,640d/Math.Max(width,height));
            using var preview=BitmapOf((int)Math.Round(width*s),(int)Math.Round(height*s));
            Paint(preview,sheet,new Rectangle(0,0,preview.Width,preview.Height),crop);
            double fit=Math.Min(268d/width,274d/height);
            int wide=(int)Math.Round(width*fit),high=(int)Math.Round(height*fit);
            var bounds=new Rectangle((Side-wide)/2,Math.Min(332,202+high/2)-high,wide,high);
            using var stage=BitmapOf(Side,Side);
            Paint(stage,sheet,bounds,crop);
            return new Portrait(Png(preview),Read(stage),bounds,removed,fit);
        }
        catch(Exception e) when(e is ArgumentException or OutOfMemoryException or ExternalException)
        {throw new InvalidDataException("图片解码失败。请用单张 PNG 或 JPEG 重新导出。");}
    }
}
