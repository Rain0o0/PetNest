using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cel
{
    void Dumpling(V p,Color color,double sz)
    {
        Place(p,-8,sz,()=>{
            using var path=new GraphicsPath();
            path.AddBezier(-9,2,-8,-8,6,-10,9,2);
            path.AddBezier(9,2,5,6,-6,6,-9,2);
            Paint(path,color,1.46);
            for(int i=-1;i<=1;i++)
                Line(new(i*4,-5+Abs(i)),new(i*4+1,-2+Abs(i)),Mix(color,tea,.41),.9);
        });
    }

    void Food()
    {
        if(key is "dumpling" or "crab" or "leaf" or "rice" or "melon")
        {
            Assemble();return;
        }
        if(key is "fruit" or "ice" or "toast" or "green" or "chrys" or "cake" or "cookie")
        {
            Snack();return;
        }
        V food=a.Tip;
        double dir=a.Turn;
        if(key is "chips" or "letters")
        {
            Place(at,4,z,()=>{
                Polygon(key=="chips"?gold:leaf,1.6,new(-24,-15),new(-19,-22),new(16,-19),new(21,-13),new(18,15),new(-18,16));
                Box(new(0,2),27,14,5,cream,1.17);
                Star(new(0,2),6,red);
                Line(new(-19,-16),new(17,-14),tea,3);
            });
        }
        else Dish();
        Place(a.Tool,0,z,()=>{
            V end=food-a.Tool,axis=end.Normal;
            if(key is "porridge" or "riceballs")
            {
                Line(-10*axis,end,edge,4.3);Line(-10*axis,end,white,2.4);
                Dot(end,7.6,2.3,sky,1.2);
            }
            else if(key is not ("chips" or "letters"))
            {
                for(int k=0;k<2;k++)
                {
                    var handle=new V(11*dir,-4+k*6);
                    Line(handle,end+new V(0,k*2),edge,3.31);
                    Line(handle,end+new V(0,k*2),k==0?rust:gold,1.5);
                }
            }
            double n=Ease(.21,.36,u)*(1-q);
            if(key is "lunch" or "noodles")
            {
                if(n>.01)
                {
                    int count=key=="noodles"?5:3;
                    for(int j=0;j<count;j++)
                    {
                        double wobble=Sin(t*3+j)*3;
                        V start=end+new V(j*2-2,1),target=start.To(at-a.Tool-new V(j-3,8),n);
                        V h=new(wobble,8*n);
                        Curve(start,start+h,target-new V(2-wobble,11*n),target,Hex(0xa36436),2.74);
                        Curve(start,start+h,target-new V(2-wobble,11*n),target,cream,1.68);
                    }
                }
            }
            else if(n>.01)
            {
                if(key=="chips")Place(end,30,n,()=>Dot(default,7,3,gold,1));
                else if(key=="letters")Box(end,11*n,10*n,2,sky,1);
                else if(key=="porridge")Dot(end+new V(0,-1),5*n,2*n,cream,1);
                else if(key=="riceballs")Dot(end+new V(0,-2),5*n,5*n,milk,1.1);
                else Dumpling(end+new V(0,-1),key=="pot"?red:cream,.72*n);
            }
        });
        if(a.SideA>.05)
        {
            double h=a.SideA;
            foreach(var s in new[]{-1,1})
                Curve(a.Mouth+new V(s*14,-1),a.Mouth+new V(s*(16+2*h),1),a.Mouth+new V(s*(16+2*h),4),a.Mouth+new V(s*14,4),Alpha(rose,h),1.52);
        }
    }

    void Dish()
    {
        Place(at,0,z,()=>{
            bool hot=key=="pot",porridge=key is "porridge" or "riceballs";
            var pot=hot?red:key switch{"lunch"=>Hex(0x76473a),"noodles"=>blue,"porridge"=>milk,"dinner"=>Hex(0x2d6866),_=>cream};
            Box(new(0,17),28,6,2,tea,1.28);
            if(hot)
            {
                for(int i=-1;i<=1;i+=2)Box(new(31*i,2),10,7,3,shade,1.2);
            }
            using var bowl=new GraphicsPath();
            bowl.AddBezier(-31,-6,-29,22,28,28,31,-6);
            bowl.CloseFigure();Paint(bowl,pot,1.9);
            Dot(new(0,-6),31,9.7,Mix(pot,cream,.51),1.57);
            Dot(new(0,-6),27,6.6,hot?Hex(0xdc5431):porridge?Hex(0xf1d3ac):Hex(0xd88c42),1,tea);
            if(porridge)
            {
                for(int j=0;j<5;j++)
                    Dot(new(-17+8*j,-5-2*Cos(j*1.6)),4,3,j==2?red:milk,1,rust);
            }
            else
            {
                for(int j=0;j<4;j++)Curve(new(-18,-7+j),new(-12+j*7,-16+j),new(1,-1+j),new(14,-9+j),cream,1.6);
                Dot(new(-11,-7),6.7,4.4,milk,1,rust);
                Dot(new(-11,-7),3.6,2.3,gold,.8,rust);
                for(int i=0;i<5;i++)Dot(new(7+i*3,-4-4*Sin(i)),2,1.4,leaf,.53,tea);
            }
            Curve(new(-25,2),new(-14,9),new(14,9),new(25,2),Alpha(cream,.8),1.36);
            for(int i=-1;i<=1;i++)Star(new(10*i,10-2*Abs(i)),2.4,cream);
            Steam(new(-17,-15),2);
        });
    }
    void Steam(V from,int count)
    {
        for(int k=0;k<count;k++)
        {
            double h=Act.PhaseOf(2*u+.44*k);
            var src=from+new V(11*k,-15*h);
            Curve(src,src+new V(-6,-4),src+new V(7,-7),src+new V(1,-13),Alpha(white,.86*Act.Bump(h)),1.75);
        }
    }

    void Snack()
    {
        bool fruit=key=="fruit";
        Place(a.Tool,0,z,()=>{
            V p=a.Tip-a.Tool;
            if(fruit || key=="ice")
            {
                Line(new(4*a.Turn,6),p,tea,4.8);
                Line(new(4*a.Turn,6),p,cream,2.68);
            }
            if(key=="cake" && u>.486 && u<.746)
            {
                var stretch=a.Gate(.486,.538,.697,.746);
                var aim=a.Mouth-a.Tool;
                Curve(p,p+new V(1,5),aim+new V(0,7),aim,Alpha(cream,stretch),3.71);
            }
            Place(p,a.Turn*14,1,()=>{
                if(a.Turn<0)g.ScaleTransform(-1,1);
                switch(key)
                {
                    case "fruit":
                        for(int j=0;j<3;j++)
                        {
                            double radius=j==0?6*(1-q):6;
                            V point=new(a.Turn*(j*9+4),j*5+1);
                            if(radius>.1)
                            {
                                Dot(point,radius,radius,Hex(0xc53832),1.3);
                                Dot(point+new V(-1.7,-2),radius*.29,radius*.19,cream);
                            }
                        }
                        break;
                    case "ice":
                        Place(new(8,8),-45,1,()=>{
                            Box(default,14,21-4*q,5,Hex(0xf6acbb),1.3);
                            Line(new(-3,-5),new(-3,3),white,1.56);
                            Dot(new(4,7+Act.PhaseOf(2*u)*22),1.8,2.8,Alpha(rose,Act.Bump(Act.PhaseOf(2*u))));
                        });break;
                    case "toast":
                        Box(new(8,10),21,19-4*q,6,Hex(0xe6964f),1.56);
                        Box(new(8,10),16,15-3*q,3,cream);
                        Dot(new(7,11),5,4,gold,.76,rust);break;
                    case "cookie":
                        Dot(new(7,7),11,10,gold,1.56);
                        for(int i=0;i<5;i++)Dot(new(7+6*Cos(2*i),7+6*Sin(2*i)),1.78,1.78,tea);
                        break;
                    case "cake":
                        Box(new(7,8),16,15,4,cream,1.5);
                        for(int x=1;x<=9;x+=4)Line(new(x,12),new(x+4,3),rust,1.4);
                        break;
                    case "chrys":
                        for(int j=0;j<6;j++)Dot(new(8+7*Sin(j*PI/3),7+7*Cos(j*PI/3)),4.3,4,cream,1,rust);
                        Dot(new(8,7),4.5,4.5,gold,1,rust);break;
                    default:
                        Dot(new(6,7),10,10,leaf,1.6);
                        Dot(new(3,3),3,1.74,cream);break;
                }
            });
        });
        if(q>.4)Star(a.Mouth+new V(-a.Turn*24,1),5*a.SideA,cream);
    }
    void Assemble()
    {
        Place(at,0,z,()=>{
            Dot(new(0,3),46,11,shade,1.85);
            Dot(default,46,11,cream,1.5);
            switch(key)
            {
                case "crab":
                    for(int side=-1;side<=1;side+=2)
                    {
                        for(int j=0;j<3;j++)
                            Line(new(12*side,-9+j*6),new(23*side,-13+j*8),red,3.38);
                        var claw=new V(side*(20+9*a.Turn+20*up),-13-9*up+6*q*(1-up));
                        Dot(claw,8,5,red,1.55);
                        Line(claw+new V(side*3,-3),claw+new V(side*7,-6),rust,1.8);
                    }
                    Dot(new(0,-5),16,11,red,1.52);
                    for(int side=-1;side<=1;side+=2)Dot(new(side*6,-10),1.5,2.13,tea);
                    break;
                case "rice":
                    Dot(new(0,-4-5*up),24,8+5*up,white,1.23);
                    for(int i=0;i<11;i++)Dot(new(-16+3*i,-4-5*up-3*Sin(i)),1.5,1,cream);
                    Box(new(0,0),52,15,7,blue,1.35);
                    Line(new(-11,0),new(11,0),sky,2);
                    break;
                case "leaf":
                    foreach(int side in new[]{-1,1})
                    {
                        var d=side<0?q:up;
                        Polygon(leaf,1.45,new(0,1),new(side*(10+17*d),-20+9*d),new(side*(17+23*d),-5),new(16*side,6));
                        Line(new(side*6,0),new(side*(14+14*d),-13+10*d),cream,1);
                    }
                    Polygon(cream,1.6,new(-13,1),new(13,1),new(0,-4-16*up));
                    Dot(new(1,-8*up),3*up,3*up,rust);
                    break;
                case "melon":
                    foreach(int side in new[]{-1,1})
                    {
                        Place(new(side*(1+9*q),0),6*q*side,1,()=>{
                            g.ScaleTransform(side,1);
                            using var p=new GraphicsPath();
                            p.AddBezier(0,-21,19,-23,28,-15,28,-1);
                            p.AddLine(28,-1,0,-1);
                            p.CloseFigure();
                            Paint(p,red,1.4);
                            Line(new(1,0),new(27,0),leaf,4);
                            Line(new(2,-3),new(26,-3),cream,1.9);
                            for(int i=0;i<3;i++)Dot(new(5+i*6,-11+3*Sin(i*4)),1.1,1.7,tea);
                        });
                    }
                    break;
                default:
                    foreach(int j in new[]{-1,1})Dumpling(new(j*28,-6),cream,1);
                    Dot(new(0,-5),16-4*q,4+3*q,white,1.11);
                    Dot(new(0,-6),8*(1-q),3*(1-q),rust);
                    Dumpling(new(0,-5+2*up),milk,1.47*q);
                    break;
            }
        });
        if(key=="rice")
        {
            V spoon=a.Tip;
            Line(r,spoon,Alpha(tea,z),5.4);
            Line(r,spoon,Alpha(cream,z),2.88);
            Place(spoon,a.Turn,z,()=>{
                Dot(default,11,4,milk,1.6);
                Dot(new(0,-3),9*(1-q),5*(1-q),white,1.08);
            });
            for(int i=0;i<7;i++)
            {
                var f=Ease(.43+i*.022,.777+i*.02,u);
                var p=spoon.To(at-new V(0,10),f)+new V(6*Sin(i),0);
                if(f>.1 && f<1)Dot(p,2,2.9,white,.96,tea);
            }
        }
        else if(key=="melon")
        {
            Place(r,0,z,()=>{
                Box(new(-19,2),24,10,2,sky,1.3);
                Line(new(-28,5),new(-10,5),milk,1.33);
                Line(new(-7,0),new(5,0),tea,4.4);
            });
        }
    }
}
