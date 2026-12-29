using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cel
{
    // 沿肩、肘、腕的弧长重新采样袖面。前臂压住上臂时只覆盖相交的那一部分。
    void Weave(Textile sleeve,V start,V elbow,V end,int side)
    {
        const int count=12,zoom=2;
        Span<V> points=stackalloc V[count+1];
        Span<double> distance=stackalloc double[count+1];
        double minX=start.X,minY=start.Y,maxX=minX,maxY=minY;
        points[0]=start;
        distance[0]=0;
        var b=start.To(elbow,.90);
        var c=end.To(elbow,.94);
        for(int k=1;k<=count;k++)
        {
            double pct=k/(double)count,inv=1-pct;
            V p=start*(inv*inv*inv)+b*(3*pct*inv*inv)+c*(3*inv*pct*pct)+end*(pct*pct*pct);
            minX=Min(p.X,minX);maxX=Max(p.X,maxX);minY=Min(p.Y,minY);maxY=Max(p.Y,maxY);
            points[k]=p;distance[k]=distance[k-1]+(p-points[k-1]).Length;
        }
        double total=Max(1,distance[count]),radius=sleeve.Radius;
        int padding=(int)Ceiling(radius*1.26+2);
        int x0=(int)Floor(minX)-padding,y0=(int)Floor(minY)-padding;
        int w=((int)Ceiling(maxX)-x0+padding)*zoom,h=((int)Ceiling(maxY)-y0+padding)*zoom;
        int[] rgba=new int[w*h];
        var depths=new float[rgba.Length];
        uint ink=(uint)sleeve.Rim.ToArgb(),cloth=(uint)sleeve.Cloth.ToArgb();
        for(int j=0;j<count;j++)
        {
            var from=points[j];
            var to=points[j+1];
            double len=distance[j+1]-distance[j];
            if(len<.01)continue;
            var along=(to-from)/len;
            var normal=along.Perp*(-side);
            int left=Max(0,(int)((Min(from.X,to.X)-x0-padding)*zoom));
            int right=Min(w,(int)((Max(from.X,to.X)-x0+padding)*zoom)+1);
            int top=Max(0,(int)((Min(from.Y,to.Y)-y0-padding)*zoom));
            int bottom=Min(h,(int)((Max(from.Y,to.Y)-y0+padding)*zoom)+1);
            for(int y=top;y<bottom;y++)
            {
                double dy=y0+(y+.5)/zoom-from.Y;
                for(int x=left;x<right;x++)
                {
                    double dx=x0+(x+.5)/zoom-from.X;
                    double at=Clamp(dx*along.X+dy*along.Y,0,len);
                    double u=(distance[j]+at)/total;
                    double vx=dx-at*along.X,vy=dy-at*along.Y;
                    double r=radius*(sleeve.Bare?1.03-.22*u:.90+.12*Sin(PI*u)+.075*Ease(.47,.91,u));
                    double d2=vx*vx+vy*vy;
                    if(d2>(r+1)*(r+1))continue;
                    int index=y*w+x;
                    double gap=r-Sqrt(d2);
                    double near=gap+1.1+u*.23;
                    if(near<=depths[index])continue;
                    depths[index]=(float)near;
                    double v=Clamp((dx*normal.X+dy*normal.Y)/r,-1,1);
                    uint fill=(uint)sleeve.ColorAt(u,v);
                    double sideLight=Ease(.13,.91,v)*(1-Ease(.87,1,v));
                    double soften=sleeve.Bare?.71:.13+.39*Ease(.68,1,Abs(v))+.12*Ease(.14,0,u);
                    fill=Rig.Blend(fill,cloth,(uint)(soften*256));
                    fill=Rig.Blend(fill,0xfffff5ee,(uint)(sideLight*35));
                    fill=Rig.Blend(fill,ink,(uint)(Ease(.05,-.99,v)*44));
                    double line=Ease(1.34,.37,gap)*(.31+.69*Ease(.018,.12,u));
                    fill=Rig.Blend(fill,ink,(uint)(line*240));
                    rgba[index]=(int)Rig.Blend(0,fill,(uint)(Ease(-.44,.34,gap)*256));
                }
            }
        }
        using var bitmap=Portrait.BitmapOf(w,h);
        Portrait.Write(bitmap,rgba);
        var state=g.Save();
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        g.DrawImage(bitmap,new RectangleF(x0,y0,w/(float)zoom,h/(float)zoom),new RectangleF(0,0,w,h),GraphicsUnit.Pixel);
        g.Restore(state);
        if(sleeve.Bare)return;
        V d=(end-elbow).Normal;
        var cuff=Mix(sleeve.Cloth,Hex(sleeve.ColorAt(.96,0)&0xffffff),.68);
        Place(end-d*1.25,Atan2(d.Y,d.X)*180/PI-90,radius/10,()=>{
            Box(default,19,6.2,2.55,cuff,1.19,sleeve.Rim);
            Curve(new(-8,.4),new(-4,2),new(4,2),new(8,.4),Mix(cuff,white,.39),.84);
            Curve(new(-8.2,-2.6),new(-4.6,-1.3),new(4.5,-1.3),new(8.2,-2.6),Mix(cuff,sleeve.Rim,.53),.83);
        });
    }
}
