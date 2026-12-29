using System.Drawing;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cel
{
    void Sparkle()
    {
        for(int i=0;i<14;i++)
        {
            double m=a.Range(.208+.012*(i%5),.885+.005*(i%4));
            double side=i%2==0?-1:1,dx=52+26*Sin(i*2.68);
            V p=new(side*(60+dx*m),-1-100*Act.Bump(m)-35*m+(i%5)*16);
            if(Abs(p.X)<89 && p.Y<0)continue;
            var f=Min(z,4*Act.Bump(m));
            if(f<.06)continue;
            var hue=i%3==0?gold:i%3==1?red:sky;
            if(i%3!=0)Star(p,7*f,hue,210*m+i*.6);
            else Place(p,410*m+24*i,f,()=>Box(default,5.6,10.7,2,hue,.78));
        }
    }
    void Notes(V origin,double strength)
    {
        for(int i=0;i<3;i++)
        {
            double h=Act.PhaseOf(u*1.8+.33*i);
            var p=origin+new V(17*Cos(h*4+i),-58*h);
            double v=Act.Bump(h)*strength;
            Place(p,-17+22*Cos(h*3),v,()=>{
                var col=i==0?gold:i==1?sky:rose;
                Line(default,new(0,-14),edge,4.2);
                Line(default,new(0,-14),col,2.42);
                Curve(new(0,-14),new(4,-12),new(5,-11),new(5,-8),col,2.36);
                Dot(new(-3,1),5,3.8,col,1.21);
            });
        }
    }
    void Signals()
    {
        switch(key)
        {
            case "hearts":
                for(int i=0;i<3;i++)
                {
                    double h=Act.PhaseOf(u+.36*i);
                    Heart(new((i%2==0?-1:1)*(97+12*Sin(t)),-60-86*h),10*Act.Bump(h)*z,red);
                }
                break;
            case "bed":
                for(int i=0;i<3;i++)
                {
                    double h=Act.PhaseOf(1.75*u+i*.33);
                    var p=new V(90+35*h,-41-56*h);
                    Place(p,9+10*Sin(t),z*Act.Bump(h)*(.75+h*.46),()=>{
                        foreach(var w in new[]{5,2.8})
                        {
                            var col=w>4?blue:white;
                            Line(new(-5,-5),new(5,-5),col,w);
                            Line(new(5,-5),new(-5,5),col,w);
                            Line(new(-5,5),new(5,5),col,w);
                        }
                    });
                }
                break;
            case "greeting":case "goodbye":
                if(key=="greeting" && doll.Bind.Plan.Manner is { } manner)
                {
                    if(manner=="bow")
                    {
                        foreach(int side in new[]{-1,1})Star(new V(side*56,-36-10*up),5*z,gold);
                    }
                    else if(manner=="lilt")Notes(new V(-80,-29),z);
                    else Star(r+new V(21,-13),7*z,gold,16*u);
                    break;
                }
                int sign=key=="greeting"?1:-1;
                V hand=sign>0?r:l;
                if(z<.48)break;
                Place(hand+new V(30*sign,-13),0,z*(.78+.21*Sin(4*t)),()=>{
                    for(int i=-1;i<=1;i++)
                    {
                        var v=Rot(new V(1,0),28*i-20);
                        Line(new V(v.X*sign,v.Y)*3,new V(v.X*sign,v.Y)*(i==0?15:11),Alpha(cream,.87),3.2);
                    }
                });
                break;
            case "think":
                for(int i=0;i<3;i++)
                    Dot(new(-103+8*i,-72-i*12),2.4*z,2.4*z,milk,1,blue);
                break;
            case "violin":Notes(new(-99,-13),z);break;
            case "tracks":case "trip":case "run":case "birds":
                for(int j=0;j<3;j++)
                {
                    double f=Act.PhaseOf(u*3+j*.33);
                    Dot(new(-55-53*f,90-6*f-a.Root.Y),5*Act.Bump(f),2*Act.Bump(f),Alpha(white,.77));
                }
                if(key=="birds")
                {
                    for(int i=0;i<2;i++)
                    {
                        var p=new V(-105+11*Sin(t+i),-42-34*i+9*beat);
                        Dot(p,10,7,i==0?gold:sky,1.45);
                        Dot(p+new V(4,-1),1.34,1.54,edge);
                        Line(p+new V(-4,1),p+new V(-11,beat*8),cream,6);
                        Polygon(rust,.8,p+new V(9,1),p+new V(12,0),p+new V(9,-1));
                    }
                }
                break;
        }
    }
}
