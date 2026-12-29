using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cel
{
    void Backdrop()
    {
        if(z<=.005)return;
        switch(key)
        {
            case "desk":case "screen":Board();break;
            case "ledger":case "memo":case "scroll":Writing();break;
            case "folders":Files();break;
            case "confetti":Sparkle();break;
            case "trip":Suitcase();break;
            case "violin":case "pages":case "cube":case "none":break;
            default:if(!a.Clip.Meal)Ground();break;
        }
    }

    void Carry()
    {
        if(z<=.005)return;
        switch(key)
        {
            case "violin":Violin();break;
            case "cube":Puzzle();break;
            case "pages":Book();break;
            case "ledger":case "memo":case "scroll":Quill();break;
            case "folders":
                if(q>.01)Place(at,a.Turn,1,()=>Folder(default,sky));break;
            default:if(a.Clip.Meal)Food();else Goods();break;
        }
    }

    void Front()
    {
        if(z<=.005)return;
        switch(key)
        {
            case "bed":case "greeting":case "goodbye":case "hearts":case "violin":
            case "think":case "tracks":case "birds":case "run":case "trip":Signals();break;
            case "desk":case "screen":case "pages":case "folders":case "memo":case "scroll":
            case "ledger":case "voice":case "cube":case "none":case "look":break;
            default:if(!a.Clip.Meal)Embellish();break;
        }
    }

    void Board()
    {
        if(key=="screen")
        {
            double code=Ease(.15,.26,u)*(1-Ease(.8,.906,u));
            Place(new V(102,3+5*a.Side),5,code,()=>{
                Box(default,58,48,6,Alpha(Hex(0x2b3858),.9),1.6,sky);
                for(int i=0;i<3;i++)Dot(new(-21+6*i,-18),1.6,1.6,i==0?red:i==1?gold:leaf);
                for(int j=0;j<5;j++)
                {
                    double w=(j%2==0?20:29)*Ease(.14+j*.084,.24+j*.084,u);
                    var start=new V(-19+(j%3)*4,j*6-8);
                    Line(start,start+new V(w,0),j==2 && u<.61?red:j%2==1?sky:cream,2);
                }
                if(u>.62)
                {
                    Line(new(12,12),new(16,16),leaf,3);Line(new(16,16),new(23,7),leaf,3);
                }
            });
        }
        var p=at+new V(0,(1-z)*13);
        Place(p,a.Turn,z,()=>{
            Dot(new(0,10),60,6,Alpha(edge,.29));
            Box(new(0,6),115,19,5,shade,1.8);
            Box(new(0,5),114,17,5,blue,1.3);
            Box(new(0,1),116,21,5,sky,1.5);
            Box(new(0,0),110,17,3,Mix(blue,cloth,.48));
            var x1=Rot(l-p,-a.Turn).X+4;
            var x2=Rot(r-p,-a.Turn).X-4;
            for(int row=0;row<3;row++)
            for(int j=0;j<12;j++)
            {
                double x=(j-5.5)*8.92+(row==1?.8:0);
                double y=row*5.5-6;
                double hit=row!=1?0:Abs(x-x1)<4.55?a.SideA:Abs(x-x2)<4.55?a.SideB:0;
                double dy=1.75*hit;
                var top=new V(x,y+dy);
                var baseColor=j==0 && row==0?red:j is 0 or 11?sky:row==2 && j is 4 or 5 or 6 or 7?cream:milk;
                Color cap=Mix(baseColor,gold,hit);
                Box(top+new V(0,1),7.65,4.5,1.16,Mix(blue,cream,.41));
                Box(top,7.65,3.91,1.14,cap);
                if(j%5!=0)Line(top+new V(-1,.15),top+new V(1,.15),Alpha(blue,.51),.86);
                if(hit>.4)Dot(top,7,6,Alpha(gold,.38*hit));
            }
            Line(new(-47,11),new(36,11),sky,1.1);
            for(int j=0;j<3;j++)Dot(new(41+j*4,11),1.24,1,j==0?gold:j==1?leaf:milk);
        });
        if(doll.Swim)
        {
            foreach(var (where,hit) in new[]{(l,a.SideA),(r,a.SideB)})
            {
                var point=where+new V(0,6);
                Dot(point,(7+3*hit)*z,5*z,Alpha(sky,.74),1,blue);
                Dot(point+new V(1,-2),1.7*z,1.7*z,white);
            }
        }
        double found=a.Gate(.778,.844,.889,.971);
        if(found>.02)
        {
            var dot=new V(67,-93-7*found);
            Place(dot,10,found,()=>{
                Dot(default,11,11,leaf,1.4);
                Line(new(-5,0),new(-1,4),white,2.2);
                Line(new(-1,4),new(6,-4),white,2.2);
            });
        }
    }

    void Writing()
    {
        if(key!="memo")
        {
            bool fancy=key=="scroll";
            Place(at,0,z,()=>{
                if(fancy)
                {
                    Box(default,70,43,3,Hex(0xb43e38),1.59);
                    foreach(int sign in new[]{-1,1})
                    {
                        Box(new(35*sign,0),8,50,3,tea,1.24);
                        Box(new(35*sign,0),6,42,1,red,.9);
                        Line(new(34*sign,-17),new(34*sign,17),gold,1.3);
                        Flower(new(24*sign,14*sign),.43,gold);
                    }
                }
                else
                {
                    Box(new(0,3),84,39,3,blue,1.5);
                    Box(default,84,36,3,milk,1.3);
                    Line(new(-6,-17),new(-6,16),sky,1.18);
                    for(int j=0;j<3;j++)
                    {
                        Line(new(-37,9*j-5),new(38,9*j-5),sky,1.1);
                        Coin(new(-29,9*j-10),.44);
                        Line(new(-22,9*j-10),new(-15+2*j,9*j-10),shade,1.23);
                        Line(new(21,9*j-10),new(33,9*j-10),blue,1.76);
                    }
                }
                for(int i=0;i<=up;i++)
                {
                    var line=fancy?Act.SpringInk[i]:Act.TickMark(i);
                    for(int j=0;j<line.Length-1;j++)
                    {
                        double take=i<up?1:Clamp(q-j,0,1);
                        if(take>.002)Line(line[j],line[j].To(line[j+1],take),fancy?cream:leaf,fancy?2.5:2.24);
                    }
                }
            });
            return;
        }
        Place(at,0,z,()=>{
            Box(new(1,3),93,31,4,shade,1);
            Box(default,91,30,3,white,1.48);
            for(int j=0;j<3;j++)Line(new(-32,j*6-4),new(32,j*6-4),sky,.96);
            for(int j=0;j<5;j++)Line(new(-40,j*6-13),new(-47,j*6-13),blue,2);
            for(int j=0;j<3;j++)
            {
                double amount=up>j?1:up<j?0:q;
                for(int i=0;i<22*amount;i++)
                {
                    double y=-6+5*j+1.7*Sin(1.6*i+j);
                    if(i%8!=7)Line(new(-17+i*1.62,y),new(-16+i*1.62,y+Sin(i*1.26)),cloth,1.41);
                }
            }
        });
    }
    void Quill()
    {
        Place(r,0,z,()=>{
            var p=a.Tip-r;var cap=a.Tool-r;var v=(cap-p).Normal;
            Line(p,cap,edge,5.5);
            Line(p+v*4,cap,key=="scroll"?Hex(0x783c2b):gold,3.5);
            Line(cap-v*6,cap-v,red,4.4);
            Line(p+v*2,p+v*5,milk,2.6);
            if(key=="scroll")Line(p+v*5,p+v*8,edge,5);
        });
    }

    void Book()
    {
        Place(at,a.Turn,z,()=>{
            for(int side=-1;side<=1;side+=2)
            {
                var save=g.Save();g.ScaleTransform(side,1);
                Polygon(blue,1.8,new(0,-20),new(43,-24),new(47,-20),new(43,24),new(4,28),new(-1,25));
                Polygon(cream,1.1,new(0,-18),new(43,-20),new(41,21),new(0,25));
                using var page=new GraphicsPath();
                page.AddBezier(0,-17,14,-27,30,-19,43,-22);
                page.AddLine(43,-22,40,18);page.AddBezier(40,18,28,22,11,15,0,23);
                page.CloseFigure();Paint(page,white,1.15,tea);
                for(int j=0;j<5;j++)
                {
                    int y=6*j-9;
                    Curve(new(6,y),new(16,y-4),new(24,y),new(j%2==0?34:29,y-3),j==0?blue:Mix(blue,cream,.34),j==0?2:1.3);
                }
                if(side>0)Polygon(red,.6,new(6,20),new(11,19),new(11,31),new(8,28),new(6,32));
                g.Restore(save);
            }
            if(q>0 && q<1)
            {
                double h=Sin(PI*q);
                float x=(float)(40*Cos(PI*q));
                float dy=(float)(-h*18);
                using var p=new GraphicsPath();
                p.AddBezier(0,-17,x*.22f,-21+dy,x*.61f,-28+dy,x,-21+dy);
                p.AddLine(x,-21+dy,x*.96f,17+dy);
                p.AddBezier(x*.96f,17+dy,x*.62f,13+dy,x*.18f,17+dy,0,23);
                p.CloseFigure();Paint(p,Mix(white,cream,.32),1.19,tea);
                for(int k=0;k<4;k++)
                    Curve(new(0,6*k-10),new(x*.23,-14+dy+6*k),new(x*.52,-13+dy+6*k),new(x*.84,-11+dy+6*k),Alpha(blue,.7),1.1);
            }
            Line(new(0,-16),new(0,22),Mix(tea,cream,.4),1.7);
        });
    }

    void Folder(V at,Color front)
    {
        Place(at,0,1,()=>{
            Box(default,45,29,2.4,front,1.5);
            Box(new(-12,-15),19,5,1.5,front,1.22);
            Line(new(-18,-10),new(17,-10),white,3);
            Box(new(0,2),45,22,2.1,front,1.28);
            Box(new(0,1),22,7,1.1,milk,.61);
            Line(new(-7,1),new(7,1),blue,1.25);
        });
    }
    void Files()
    {
        Place(new(0,51),0,z,()=>{
            for(int i=0;i<2;i++)Folder(new(-34,10-4*i),i==1?cream:sky);
            Folder(new(35,8),cream);
            if(q<=.01)Folder(new(up<.5?-34:35,2),sky);
        });
    }

    void Violin()
    {
        Place(at,a.Turn,z,()=>{
            Line(new(2,0),new(79,0),edge,10);Line(new(5,0),new(78,0),rust,7.4);
            using var shape=new GraphicsPath();
            shape.AddBezier(-9,-20,-36,-24,-39,22,-10,20);
            shape.AddBezier(-10,20,0,19,-6,8,8,12);
            shape.AddBezier(8,12,28,28,38,-11,19,-16);
            shape.AddBezier(19,-16,10,-18,4,-5,-3,-16);
            shape.CloseFigure();
            Paint(shape,Hex(0x9f5034),2);
            Dot(new(-15,-2),14,17,Hex(0xc67142));
            Dot(new(15,-2),10,11,Hex(0xc57140));
            Curve(new(-27,-5),new(-24,-15),new(-20,-17),new(-12,-17),Hex(0xffbb74),1.7);
            Dot(new(-24,9),8,7,tea,1.1);
            Box(new(38,0),54,8,2,shade,1.2);
            Box(new(-16,0),16,8,3,tea,1.2);
            for(int i=-1;i<=1;i++)Line(new(-17,2*i),new(72,1.2*i),cream,.69);
            Line(new(-3,-6),new(-3,6),cream,2.3);
            for(int j=-1;j<=1;j+=2)
            {
                var p=new V(3,7*j);
                Curve(p+new V(-6,j),p+new V(-3,-4*j),p+new V(3,3*j),p+new V(7,-j),tea,1.6);
                for(int k=0;k<2;k++)Dot(new(66+k*7,5*j),2.3,3,shade,1);
            }
            Dot(new(80,0),6,6,tea,1.5);
            Dot(new(81,-.6),2.4,2.4,rust);
        });
        Place(l,0,z,()=>{
            V p=a.Tool-l,end=a.Tip-l,side=(end-p).Normal.Perp*3.6;
            Line(p,end,edge,4.3);Line(p,end,tea,2.5);
            Line(p+side,end+side,edge,2.9);
            Line(p+side,end+side,cream,1.7);
            Line(end,end+side,tea,2.9);
            Dot(p,3,3,tea,1);
        });
    }

    void Puzzle()
    {
        Place(at,a.Turn,z,()=>{
            Box(default,44,44,4,shade,1.5);
            Color[] colors=[red,gold,leaf,blue,cream,sky];
            for(int y=-1;y<=1;y++)
            for(int x=-1;x<=1;x++)
            {
                int w=y== -1 && q>.48?1:0;
                int idx=(int)up%3;
                var p=new V(x*13+(y== -1?5*Sin(q*PI):0),y*13-(y== -1?3*Sin(q*PI):0));
                Box(p,11,11,1.7,colors[(x+4*y+12+idx*2+w)%6],.82);
                Line(p+new V(-3,-3),p+new V(3,-3),Alpha(white,.36),1.1);
            }
        });
    }
    void Suitcase()
    {
        Place(r,a.Turn,.93,()=>{
            Box(new(0,6),21,15,4,tea,1.9);
            Box(new(0,8),13,11,2,shade);
            Box(new(0,28),54,36,7,rust,2);
            Box(new(0,26),53,31,6,Hex(0xc88554),1.2);
            foreach(int side in new[]{-1,1})
            {
                Box(new(16*side,27),6,34,2,tea,1.22);
                Box(new(16*side,25),7,6,1,gold,1.12);
            }
            Place(new(2,24),-11,1,()=>{
                Box(default,20,13,2,milk,1);
                Star(default,5,blue);
            });
        });
    }
}
