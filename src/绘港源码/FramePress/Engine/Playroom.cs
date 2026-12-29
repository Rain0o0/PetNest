using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cel
{
    void Ground()
    {
        switch(key)
        {
            case "seat":
                foreach(int s in new[]{-1,1})
                {
                    V grip=s<0?l:r;
                    Line(grip,new(58*s,72),tea,4.7);
                    Line(grip,new(58*s,72),gold,2.54);
                    V high=new V(116*s-a.Root.X,-139);
                    Curve(grip,grip+new V(32*s,-35),high+new V(0,56),high,tea,4);
                    Curve(grip,grip+new V(32*s,-35),high+new V(0,56),high,cream,2);
                }
                Box(new(0,73),131,12,4,rust,1.91);
                Line(new(-61,70),new(62,70),cream,2);
                break;
            case "knock":case "board":case "cloth":case "top":
                Place(at,0,z,()=>{
                    Box(new(0,6),113,14,4,tea,1.6);
                    Box(default,117,17,4,Hex(0xdb9864),1.4);
                    Line(new(-51,5),new(51,5),cream,1.2);
                    if(key=="board")
                    {
                        Box(default,82,32,2,gold,1.3);
                        for(int i=-4;i<=4;i++)Line(new(i*9,-13),new(i*9,13),rust,.84);
                        for(int i=-2;i<=2;i++)Line(new(-36,i*5.6),new(36,i*5.6),rust,.84);
                        for(int i=-3;i<=3;i++)Dot(new(i*9,i%2*6),3.65,2.49,i%2==1?milk:cloth,.82);
                        if(q>.1)Dot(new(-9,-6),4*q,3*q,milk,.87);
                    }
                    if(key=="top")
                    {
                        Place(new(12*beat*q,-11),11*beat,1,()=>{
                            Polygon(blue,1.4,new(-12,-5),new(12,-5),new(0,10));
                            Dot(new(0,-6),13,4.5,red,1.22);
                            Line(new(0,-11),new(0,-5),gold,3.4);
                            Curve(new(-18,3),new(-9,9),new(17,6),new(20,0),Alpha(sky,q),1.5);
                        });
                    }
                });
                break;
            case "tree":
                Place(default,0,z,()=>{
                    for(int s=-1;s<=1;s+=2)
                    {
                        var pt=s<0?l:r;
                        var tip=new V(118*s,-96);
                        Curve(pt,pt+new V(56*s,22),tip+new V(0,53),tip,shade,2.3);
                        for(int k=1;k<=4;k++)
                        {
                            double d=k*.2;
                            V v=pt*Pow(1-d,3)+(pt+new V(56*s,22))*(3*d*(1-d)*(1-d))+(tip+new V(0,53))*(3*d*d*(1-d))+tip*(d*d*d);
                            Dot(v,4,6,k%2==0?gold:red,1);
                            if(a.Part>.3)Dot(v,9,10,Alpha(cream,(.22+.1*Sin(PhaseColor(k)))*a.Part));
                        }
                    }
                });
                break;
            case "daisies":case "leaves":case "pebbles":
                for(int i=0;i<9;i++)
                {
                    double vx=i%2==0?1:-1;
                    Place(new(vx*(50+7*i),81+7*Sin(i*1.2)),22*i,z,()=>{
                        if(key=="leaves")
                        {
                            Dot(default,8,4.6,i%2==0?red:gold,.89);
                            Line(new(-8,0),new(5,0),tea,.95);
                        }
                        else if(key=="pebbles")Dot(default,7,4,i%3==0?sky:milk,1.1);
                        else Flower(default,.73,cream);
                    });
                }
                break;
        }
    }

    double PhaseColor(int n)=>t*3+n*1.81;

    void Goods()
    {
        switch(key)
        {
            case "list":
                Place(at,-3,z,()=>{
                    Box(default,50,48,4,tea,1.5);
                    Box(default,44,42,2,milk);
                    Box(new(0,-22),24,6,2,blue,1.2);
                    for(int i=0;i<3;i++)
                    {
                        int y=i*11-10;
                        Box(new(-13,y),6,6,1,white,1);
                        Line(new(-6,y),new(13,y),blue,1.4);
                        if(q>i*.33)Line(new(-14,y+1),new(-10,y-3),leaf,2.4);
                    }
                });
                Quill();break;
            case "flute":
                Place(a.Tool,0,z,()=>{
                    V v=a.Tip-a.Tool;
                    Line(default,v,edge,9);Line(default,v,gold,6.2);
                    for(int j=1;j<=8;j++)Dot(v*(j*.1),1.42,1.4,tea);
                    Dot(v,3,5,cream,1);
                });
                break;
            case "bubbles":
                Place(l,0,z,()=>{
                    Box(new(1,6),18,22,4,sky,1.6);
                    Box(new(1,-5),15,4,2,blue,1);
                });
                Line(r,at+new V(0,7),cream,3.6);
                Dot(at,7*z,7*z,Alpha(sky,.43),1.44,blue);break;
            case "balloon":
                Place(r,0,z,()=>{
                    double f=a.Range(.2,.69);
                    var end=new V(53+35*f,-6-19*f);
                    Curve(default,new(14,-11),new(29,2),end+new V(0,26*f),red,2.65);
                    Dot(end,4+20*f,6+25*f,Alpha(red,.93),1.53);
                    Dot(end+new V(-10*f,-13*f),3*f,6*f,Alpha(white,.81));
                });
                break;
            case "brush":
                Place(r,0,z,()=>{
                    var v=a.Tool-r;
                    Line(v,new(8,2),edge,5.7);Line(v,new(8,2),sky,3.68);
                    Box(v,12,6,1.1,milk,1.2);
                    for(int i=-2;i<=2;i++)Dot(v+new V(i*3,-3+1.5*Sin(t*3+i)),2.5,2.4,white,.63,blue);
                });
                Place(l,0,z,()=>Box(new(0,2),23,23,4,blue,1.62));
                break;
            case "heart":
                Heart(at,24*z+6*q,red);
                Dot(at+new V(-9,-10),4*z,2*z,Alpha(milk,.8));break;
            case "drums":
                Place(at,6*beat,z,()=>{
                    Box(default,65,26,7,red,1.78);
                    for(int i=-2;i<=2;i++)Dot(new(i*12,5),2,2,gold,.77);
                    Dot(new(0,-10),33,9,cream,1.7);
                    Place(new V(0,1-3*Abs(beat)),5*beat,1,()=>{
                        Box(new(0,11+5*Abs(beat)),33,10,4,tea,1.35);
                        Box(new(0,12+6*Abs(beat)),29,4,2,red,1);
                        Dot(new(0,1),23,13,red,1.68);
                        foreach(int side in new[]{-1,1})
                        {
                            Dot(new(20*side,-6),6,5,gold,1.49);
                            Dot(new(11*side,-3),9,8,cream,1.44);
                            Dot(new(11*side+2*beat,-2),5.4,5.4,edge);
                            Dot(new(10*side+2*beat,-4),2,2,white);
                            Curve(new(3*side,-9),new(9*side,-14),new(17*side,-13),new(21*side,-9),milk,3.43);
                            Dot(new(12*side,7),10,4.3,milk,1.17);
                            Dot(new(4*side,2),5,4,rust,1.29);
                            for(int j=0;j<3;j++)Line(new V((14+j*3)*side,11),new V((15+j*4)*side+beat*3,18+4*Sin(t*3+j)),cream,2.83);
                        }
                        Dot(new(0,-10),5,5,gold,1.3);
                        Dot(new(0,-10),2,2,red);
                    });
                });
                foreach(V grip in new[]{l,r})
                {
                    var p=grip+new V(-Sign(grip.X)*11,19);
                    Line(grip,p,tea,3.5);Dot(p,4.2,4.2,gold,1.13);
                }
                break;
            case "pad":
                Place(at,7*beat,z,()=>{
                    Box(default,54,25,9,blue,1.86);
                    Line(new(-13,-5),new(-13,5),shade,4);
                    Line(new(-18,0),new(-8,0),shade,4);
                    Dot(new(12,2),3,3,red,1);Dot(new(17,-4),3,3,cream,1);
                });
                break;
            case "alarm":
                Place(new V(71,50),14*Sin(t*8)*q,z,()=>{
                    Dot(default,21,21,red,1.7);
                    Dot(default,15,15,white,1.14);
                    Line(default,new(-3,-9),tea,2.3);Line(default,new(7,0),tea,2.2);
                    foreach(int i in new[]{-1,1})Dot(new(14*i,-17),8,5,gold,1.44);
                });break;
            case "snowman":
                Place(at,a.Turn,z,()=>{
                    Dot(default,19+6*q,19+6*q,white,1.6,blue);
                    Dot(new(6,-8),5,3,sky);Dot(new(-11,6),4,3,sky);
                });break;
            case "car":
                Place(at,0,z,()=>{
                    Box(new(0,-12),31,15,7,sky,1.42);
                    Box(default,51,17,6,red,1.6);
                    for(int i=-1;i<=1;i+=2)
                    {
                        var axle=new V(15*i,8);
                        Dot(axle,7,7,shade,1.4);
                        Line(axle,axle+Rot(new V(5,0),q*215),milk,2.3);
                    }
                });
                break;
            case "cloth":
                Place(a.Tool,a.BeatX*12,z,()=>{
                    Box(default,39,15,4,leaf,1.3);
                    Line(new(-16,4),new(15,4),cream,1.6);
                });
                break;
            case "keys":
                Place(at,a.Turn,z,()=>{
                    Dot(new(0,5),6,6,Color.Transparent,2.2,gold);
                    foreach(int n in new[]{-1,1})
                    {
                        var v=new V(6*n,24);
                        Line(new V(0,9),v,gold,4.1);Line(v,v+new V(5,0),gold,3.1);
                        Dot(new(2*n,10),4,4,cream,1.32);
                    }
                });break;
            case "seat":break;
            case "horse":
                Place(at,a.Turn,z,()=>{
                    Curve(new(-62,17),new(-33,43),new(32,43),new(62,17),tea,7.81);
                    Box(default,88,29,11,rust,1.9);
                    Curve(new(34,0),new(56,-26),new(38,-51),new(57,-44),tea,32);
                    Dot(new(53,-41),20,13,Hex(0xcd935a),1.6);
                    Dot(new(48,-43),2.5,3.1,edge);
                    Polygon(rust,1.5,new(32,-49),new(32,-65),new(43,-53));
                    Line(new(26,-29),new(54,-29),gold,4.2);
                    Line(new(-31,15),new(-33,28),rust,8);
                    Line(new(31,15),new(32,28),rust,8);
                });break;
            case "ghost":
                Place(new(0,43),-a.Turn,z,()=>{
                    using var path=new GraphicsPath();
                    path.AddBezier(-53,20,-43,-63,42,-61,52,18);
                    for(int i=0;i<5;i++)path.AddBezier(52-21*i,18,41-21*i,35,41-21*i,5,31-21*i,18);
                    Paint(path,Alpha(milk,.89),1.6);
                    Dot(new(-12,-14),4,6,cloth);Dot(new(12,-14),4,6,cloth);
                    Dot(new(0,-5),4,5,cloth);
                });break;
            case "fan":
                Place(r,a.Turn,z,()=>{
                    Line(default,new(0,-37),tea,4.2);
                    Dot(new(0,-30),22,23,milk,1.67);
                    Flower(new(0,-30),1.26,red);
                    Curve(new(-17,-28),new(-14,-11),new(15,-14),new(16,-27),gold,1.8);
                });break;
            case "cards":
                Place(r+new V(0,-11),a.Turn,z,()=>{
                    float scale=(float)Max(.078,Abs(Cos(q*PI)));
                    g.ScaleTransform(scale,1);
                    Box(default,24,36,3,q<.5?blue:milk,1.5);
                    if(q>.5)Heart(default,7,red);else Star(default,9,cream);
                });break;
            case "coins":case "empty":case "count":case "purse":case "jar":Wallet();break;
            case "gift":case "sprout":case "fabric":case "thread":case "pumpkin":case "envelope":Souvenir();break;
            case "bell":
                Place(at,8*beat,z,()=>{
                    Box(new(0,9),6,23,1,red,1.2);Dot(new(0,13),9,9,gold,1.4);
                    Line(new(-7,16),new(7,16),tea,1.45);
                });break;
            case "pebbles":
                Place(r+new V(1,-8),33*beat,z,()=>Dot(default,9,4,sky,1));break;
            case "daisies":
                if(up>.01)
                {
                    Line(r,at,Alpha(leaf,up),2.2);
                    Flower(at,up,gold);
                }
                break;
            case "leaves":
                for(int i=0;i<6;i++)
                {
                    int s=i%2==0?-1:1;
                    var p=(s>0?r:l).To(new V(s*(81+9*i),72),q);
                    p+=new V(s*28*Act.Bump(q),-72*Act.Bump(q)-5);
                    Place(p,470*q+i*53,up,()=>{
                        Dot(default,8,4.5,i%3==0?red:gold,.98);
                        Line(new(-6,0),new(6,0),tea,1);
                    });
                }
                break;
            case "kite":case "boat":case "dove":case "lantern":Fly();break;
        }
    }
    void Flower(V point,double radius,Color col)
    {
        Place(point,10*beat,radius,()=>{
            for(int k=0;k<6;k++)Dot(Rot(new V(5.2,0),60*k),3.65,3.66,col,1.1,tea);
            Dot(default,3.3,3.3,gold,1.1);
        });
    }
}
