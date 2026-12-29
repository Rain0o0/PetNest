using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Rig
{
    // 颈部以上保持刚性。腰、衣摆和两只脚各有独立权重，转头不带动脚底。
    internal Dot Articulate(double wx,double wy,Act a,double c,double s)
    {
        var doll=a.Doll;
        var v=doll.Local(new V(wx,wy))-a.Root;
        if(doll.Swim)return SwimPoint(v,a,c,s);
        var face=v-a.Head;
        double y=v.Y,x=v.X;
        double xx=face.X*c+face.Y*s,yy=face.Y*c-face.X*s;
        double fly=Ease(44,92,Abs(xx))*Ease(-90,67,yy);
        double faceMix=1-Ease(-22,42,yy+.11*Abs(xx));
        double root=Ease(-12,doll.Height-a.Dip-10,y);
        double hem=Ease(14,68,y)*(1-Ease(doll.Height-26,doll.Height,y));
        double sideways=Ease(28,76,Abs(x));
        double tilt=sideways*Ease(-52,72,y);
        double cloth=hem*(a.Curl*.47+a.Air*.31);
        double dx=a.Yaw*(1-root)+cloth+tilt*a.Air;
        double leg=doll.Shoes.Count>0?0:Ease(doll.Height-44-a.Dip,doll.Height-2-a.Dip,y)*(1-Ease(40,74,Abs(x)));
        var toe=a.FootL.To(a.FootR,Ease(-24,24,x));
        double lean=Clamp(x/23,-1,1)*a.Dip*.19*hem;
        double bx=x-dx-toe.X*leg-lean;
        double by=y+root*a.Dip-toe.Y*leg+a.Curl*.23*sideways*hem;
        var uv=doll.At(new V(bx,by).To(new(xx-a.Air*fly*.73,yy),faceMix));
        return new(uv.X,uv.Y);
    }

    int[] Expression(Act a)
    {
        var src=a.Doll.Back;
        if(binding.Masks.Length!=2 && !a.Doll.Speak)return src;
        layer??=new int[N*N];
        Array.Copy(src,layer,src.Length);
        a.Doll.Lip?.Voice(a,layer);
        for(int j=0;j<binding.Masks.Length;j++)
        {
            var eye=binding.Eyes[j];
            double dx=Clamp(a.Look.X,-1,1)*Min(2.4,eye.W*.125);
            double dy=Clamp(a.Look.Y,-1,1)*Min(1.75,eye.H*.085);
            if(Abs(dx)+Abs(dy)>.022)
            {
                for(int y=eye.T;y<=eye.B;y++)
                for(int x=eye.L-2;x<=eye.R+2;x++)
                {
                    double m=Ease(.66,.27,Abs((x-eye.X)/eye.W))*Ease(.53,.32,Abs((y-eye.Y)/eye.H));
                    if(m>.001)layer[y*N+x]=Sample(src,x-m*dx,y-m*dy);
                }
            }
            var blink=a.Squint>.01?Ease(.24,.75,a.Close):Clamp(a.Close*1.05,0,1);
            if(blink>.022)EyeTrace.Close(binding.Masks[j],eye,blink,layer,a.Squint);
        }
        return layer;
    }

    Bitmap ActFrame(Act a,bool solo)
    {
        var (s,c)=SinCos(a.Angle*PI/180);
        for(int y=0;y<Grid;y++)
        for(int x=0;x<Grid;x++)lattice[y*Grid+x]=Articulate(x*Pitch,y*Pitch,a,c,s);
        Raster(Expression(a));
        Shoes(a);
        var output=Portrait.BitmapOf(N,N);
        try
        {
            Portrait.Write(output,colors);
            using var cel=Portrait.BitmapOf(2*N,2*N);
            using(var g=Graphics.FromImage(cel))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var center=a.World(default);
                g.TranslateTransform((float)center.X*2,(float)center.Y*2);
                g.ScaleTransform((float)a.Doll.Scale*2,(float)a.Doll.Scale*2);
                new Cel(g,a).Render(solo);
            }
            using var canvas=Graphics.FromImage(output);
            canvas.PixelOffsetMode=PixelOffsetMode.Half;
            canvas.InterpolationMode=InterpolationMode.HighQualityBicubic;
            canvas.DrawImage(cel,new Rectangle(0,0,N,N),new Rectangle(0,0,2*N,2*N),GraphicsUnit.Pixel);
            return output;
        }
        catch{output.Dispose();throw;}
    }
}
