using System.Drawing;
using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Props
{
    void Coin(double x,double y,double size)
    {
        At(x,y,0,size,()=>{
            Dot(0,0,13,amber);Dot(0,0,9,cream,1.3);
            Poly(amber,0,-5,4,0,0,5,-4,0);
        });
    }
    void Wallet()
    {
        At(245,floor-9,5*s,1,()=>{
            switch(clip.Prop)
            {
                case "empty":case "purse":
                    At(0,-13,clip.Prop=="empty"?168:0,1,()=>{
                        Box(-31,-24,62,46,12,accent);Arc(0,-12,32,15,195,150,amber,5);
                        Dot(-6,-28,5,amber);Dot(6,-28,5,amber);
                        if(clip.Prop=="purse")Coin(0,-38-18*d,1);
                    });
                    if(clip.Prop=="empty")Rays(0,0,180,.65+.3*s,blue);break;
                case "coins":case "count":
                    int num=clip.Prop=="coins"?2:6;
                    for(int i=0;i<num;i++)Coin(-29+i%3*24,-13-i/3*20,1);
                    Coin(6+41*b,-44-(1-k)*10,.93);break;
                case "jar":
                    Box(-32,-55,64,64,14,blue);
                    for(int i=0;i<6;i++)Coin(-17+i%3*17,-7-i/3*19,.76);
                    Box(-28,-63,56,11,4,accent);Coin(0,-65-15*(1+k),.87);
                    Star(40,-55,10+3*s,paper);break;
            }
        });
    }
    void Flower(double x,double y,double size,Color col)
    {
        At(x,y,24*s,size,()=>{
            for(int i=0;i<5;i++)Dot(11*Sin(Tau*i/5),11*Cos(Tau*i/5),8,col,1.7);
            Dot(0,0,6,amber,1.8);
        });
    }
    void Bowl(Color fill)
    {
        Oval(0,0,43,9,paper);
        Poly(accent,-45,-28,45,-28,30,0,-30,0);
        Oval(0,-28,46,10,fill);
        Arc(1,-21,21,12,15,150,mint,3);
    }
    void Supper()
    {
        double lift=(1-k)*.5;
        double room=clip.Prop switch{"fruit"=>139,"leaf" or "ice"=>127,_=>118};
        double size=Clamp((floor-clearance-5)/room,.45,1);
        At(200,floor-4,0,size,()=>{
            switch(clip.Prop)
            {
                case "ice": case "fruit":case "melon":case "cookie":case "leaf":case "toast":
                    At(32+7*b,-19-23*lift,-12+13*b,1,()=>{
                        switch(clip.Prop)
                        {
                            case "ice":
                                Box(-4,-28,8,44,3,cream);Box(-16,-62,32,48,13,red);
                                Box(-7,-53,6,25,3,paper,0);Dot(11,-13+17*d,3+2*s,red,1);break;
                            case "fruit":
                                Line(-1,7,0,-86,ink,4);
                                for(int i=0;i<3;i++){Dot(0,-21-23*i,13,red);Dot(-4,-26-23*i,3,paper,0);}break;
                            case "melon":
                                Poly(red,-36,2,3,-50,35,2);Line(-34,1,32,1,green,8);
                                for(int i=-1;i<=1;i++)Oval(i*13,-12-8*(1-Abs(i)),1.7,3,ink,0);break;
                            case "cookie":
                                Dot(0,-25,26,cream);for(int i=0;i<5;i++)Dot(15*Cos(Tau*i/5),-25+15*Sin(Tau*i/5),3.4,ink,0);
                                Rays(26,-54,23,.9*body.Voice,red);break;
                            case "leaf":
                                Poly(green,-33,-8,-6,-53,29,-5,1,6);Line(-22,-24,16,-17,amber,5);Line(-1,2,1,-40,amber);break;
                            case "toast":
                                Box(-29,-47,58,49,9,cream);Box(-34,-58,68,25,12,cream);
                                Box(-22,-43,44,35,7,paper,0);Box(-11,-33,20,14,3,amber);break;
                        }
                    });return;
                case "chips":
                    Poly(red,-31,1,-38,-49,32,-49,29,1);
                    Line(-29,-7,28,-7,amber,5);Star(-1,-27,14,amber);
                    Oval(12*b,-57-24*lift,14,8,amber);return;
                case "pot":
                    Bowl(red);Box(-58,-30,12,11,3,ink);Box(45,-30,12,11,3,ink);
                    for(int i=-2;i<3;i++)Dot(i*14,-31+3*Sin(t+i),6,i%2==0?cream:green);
                    for(int i=-1;i<=1;i++)Arc(13*i,-63+3*Cos(t+i),5,15,-100,158,blue,3);
                    Line(27,-35,54,-85+8*b,ink);Line(33,-35,62,-83+8*b,ink);return;
                case "crab":
                    Oval(0,0,54,10,paper);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Line(20*j,-21,47*j,-38-7*lift,ink,5);
                        Dot(46*j,-39-7*lift,12,red);
                        for(int i=0;i<3;i++)Line(15*j,-7-i*6,37*j,-6-i*5,red,4);
                    }
                    Oval(0,-18,28,18,red);Dot(-10,-25,3,ink);Dot(10,-25,3,ink);return;
            }
            Bowl(clip.Prop is "dinner" or "porridge"?cream:paper);
            switch(clip.Prop)
            {
                case "noodles":
                    for(int i=0;i<6;i++)Line(-10+i*5,-29,-17+i*5+9*b,-52-31*lift,amber,3.6);
                    Line(-20+9*b,-52-31*lift,53+9*b,-57-31*lift,ink,4);
                    Line(-20+9*b,-57-31*lift,53+9*b,-65-31*lift,ink,3);return;
                case "cake":case "chrys":
                    Box(-24,-55,49,27,6,clip.Prop=="cake"?cream:amber);
                    if(clip.Prop=="chrys")Flower(2,-42,.54,paper);else Line(-16,-43,17,-43,red,4);
                    break;
                case "riceballs":case "green":
                    for(int i=-1;i<2;i++)Dot(i*19,-33+2*b,11,clip.Prop=="green"?green:paper);break;
                case "dumpling":
                    for(int i=-1;i<2;i++){Oval(i*23,-33,13,9,cream);Arc(i*23,-37,9,6,-174,168,ink,2);}
                    break;
                case "letters":
                    for(int i=-1;i<2;i++)At(i*21,-34,i*15+4*s,1,()=>{
                        Box(-10,-12,21,22,4,Hue(i+2));Line(-4,-3,4,-3,paper);Line(-4,3,0,3,paper);
                    });break;
                case "lunch":case "dinner":
                    Oval(0,-35,27,10,paper);Dot(3,-39,9,clip.Prop=="lunch"?amber:red);
                    Oval(-25,-35,10,5,green);break;
                case "rice":
                    Oval(0,-33,32,14,paper);for(int i=-2;i<3;i++)Dot(i*10,-42,5,paper,0);break;
                case "porridge":
                    for(int i=0;i<7;i++)Dot((i-3)*10,-29+2*Sin(t+i),3,i%2==0?red:amber,1);break;
            }
            At(25+12*b,-39-31*lift,-21+10*b,1,()=>{
                Line(5,-2,40,-19,ink,5);Oval(0,0,12,6,blue);Oval(-2,-5,8,4,paper,1.5);
            });
        });
    }
    void Parcel(double x,double y,bool open)
    {
        At(x,y,5*s,1,()=>{
            Box(-30,-33,60,41,7,red);Box(-4,-32,8,40,2,amber,0);
            At(0,-35-(open?24*d:0),open?12*s:0,1,()=>{
                Oval(-10,-12,10,6,amber);Oval(10,-12,10,6,amber);
                Box(-34,-7,68,14,4,amber);
            });
        });
    }
}
