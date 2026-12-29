using System.Drawing;
using System.IO;
using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Props
{
    void DrawSky()
    {
        switch(clip.Prop)
        {
            case "notes":case "bubbles":case "hearts":case "think":
                for(int i=0;i<3;i++)
                {
                    double v=(u+i/3d)%1,w=Sin(v*PI),x=310+22*Sin(v*Tau)+i*5,y=Min(face+24,226)-118*v;
                    if(clip.Prop=="notes")Note(x,y,w,accent);
                    if(clip.Prop=="hearts")Heart(x,y,w*14,red);
                    if(clip.Prop=="think" && w>.2)Dot(x,y,11*w,paper,1.6);
                    if(clip.Prop=="bubbles" && w>.16)
                    {
                        Dot(x,y,18*w,Fade(mint,.45),1.5);Dot(x-6*w,y-7*w,4*w,paper,0);
                    }
                }
                break;
            case "confetti":case "petals":case "leaves":case "falling":
                for(int i=0;i<12;i++)
                {
                    double v=(u+(i*7%12)/12d)%1,w=Sin(PI*v);
                    double x=31+(i*59)%313+10*Sin(v*Tau+i),y=30+v*264;
                    if(clip.Prop=="falling"){Star(x,y,11*w,amber);continue;}
                    At(x,y,v*360+i*27,w,()=>{
                        if(clip.Prop=="confetti")Box(-4,-8,8,16,2,Hue(i),1.6);
                        else if(clip.Prop=="leaves"){Oval(0,0,7,13,i%2==0?amber:red);Line(0,1,0,16,ink,2);}
                        else Oval(0,0,6,10,i%2==0?red:paper,1.5);
                    });
                }
                break;
            case "moon":
                Dot(65,61,30,amber);Dot(56,48,8,cream,0);Dot(74,66,6,cream,0);
                Star(99,33,9+3*s,paper);Star(32,95,7+3*c,amber);break;
            case "dawn":
                for(int i=0;i<8;i++)Line(62+26*Sin(i*PI/4),72-26*d+26*Cos(i*PI/4),62+33*Sin(i*PI/4),72-26*d+33*Cos(i*PI/4),amber,4);
                Dot(62,72-26*d,21,amber);Box(24,79,76,11,5,paper);break;
            case "fireworks":
                for(int i=0;i<3;i++)
                {
                    double v=(u+(double)i/3)%1,r=8+v*38;
                    double x=i==0?55:i==1?317:217,y=i==0?99:62;
                    for(int j=0;j<10;j++)
                    {
                        double a=Tau*j/10;
                        Dot(x+r*Sin(a),y+r*Cos(a)+9*v,4*Sin(PI*v),Hue(i+j),0);
                    }
                }
                break;
            case "bird":case "birds":case "butterfly":case "dove":
                int count=clip.Prop=="birds"?3:1;
                for(int i=0;i<count;i++)
                {
                    double turn=t+i*2.1;
                    At(192+141*Sin(turn),69+26*Cos(turn),22*Cos(turn),1,()=>{
                        double flap=5+4*Cos(turn*4);
                        Oval(-10,-4,11,flap,clip.Prop=="butterfly"?lilac:paper);
                        Oval(10,-4,11,flap,clip.Prop=="butterfly"?red:paper);
                        Oval(0,0,4,8,clip.Prop=="butterfly"?ink:blue,1.8);
                    });
                }
                break;
            case "lantern":
                At(61+12*s,123-80*d,-8*s,1,()=>{
                    Box(-20,-24,40,44,12,red);
                    Line(-17,-16,17,-16,amber);Line(-17,12,17,12,amber);
                    Box(-12,16,24,9,4,amber);Line(1,25,1,43,red,5);
                });break;
            case "kite":
                Line(269,221,325+10*s,64+19*c,ink,1.7);
                At(325+10*s,64+19*c,15*s,1,()=>{
                    Poly(amber,-23,-4,0,-29,22,-4,0,31);
                    Poly(red,0,-29,22,-4,0,31);Line(-23,-4,22,-4,ink);
                    Line(0,31,-10*s,58,red,3);
                });break;
            case "balloon":
                Line(286,234,324+12*s,113-33*d,ink,2);
                Oval(324+12*s,113-33*d,20+11*d,24+13*d,red);
                Oval(315+12*s,102-33*d,4,7,paper,0);break;
            case "question":
                At(317,78,12*s,1,()=>{Arc(0,0,15,14,180,265,amber,7);Line(0,14,0,21,amber,7);Dot(0,34,4.2,amber);});break;
            case "bang":
                At(310,79,14,1+.24*b,()=>{Box(-5,-26,10,35,4,red);Dot(0,21,6,red);});Rays(85,62,-35,.6+.25*k,amber);break;
            case "look":
                for(int sign=-1;sign<=1;sign+=2)Rays(192+sign*127,101,sign*62,.46+sign*.5*s,amber);break;
            case "rays":case "greeting":case "goodbye":
                Rays(311,94,51,.9+.23*b,amber);
                if(clip.Prop!="goodbye")Rays(69,94,-51,.9+.23*k,clip.Prop=="rays"?amber:mint);
                if(clip.Prop!="rays")Star(335,141+8*k,9+2*b,clip.Prop=="goodbye"?red:mint);break;
            case "voice":
                Arc(288,voiceY,25,19,-40+5*s,78,accent,4);
                Arc(288,voiceY,36+3*b,28,-44,86,amber,4);
                Arc(288,voiceY,48+4*b,36,-30,65,accent,3);break;
            case "wind":
                for(int i=0;i<5;i++)
                {
                    double x=i%2==0?48+i*4:340-i*5,y=60+((u+i*.2)%1)*210;
                    Line(x,y,x-3*s,y+28,Fade(blue,Sin(PI*((u+i*.2)%1))),4);
                }
                break;
            case "alarm":
                At(306,101,15*b,.92,()=>{
                    Dot(-21,-24,12,red);Dot(21,-24,12,red);Dot(0,0,28,paper);
                    Line(0,0,0,-18,ink);Line(0,0,15,5,red);Dot(0,0,3,ink);
                });break;
            case "yawn":
                for(int i=0;i<3;i++)At(288+i*26+4*s,119-29*i+5*Cos(t+i),13*s,.6+.16*i,()=>{
                    Line(-9,-10,9,-10,accent,4);Line(9,-10,-9,10,accent,4);Line(-9,10,9,10,accent,4);
                });break;
            case "sweat":
                At(300,102+32*d,12,1,()=>{Poly(blue,0,-16,9,1,4,10,-4,10,-9,1);Dot(3,2,2.4,paper,0);});break;
            case "star":
                Star(65,132+15*s,18+3*c,amber);Star(323,110-15*s,13-3*c,mint);break;
            default:throw new InvalidDataException("没有对应的道具："+clip.Prop);
        }
    }

    void Travel()
    {
        double y=Min(332,floor);
        for(int i=0;i<3;i++)
        {
            double v=(u+i/3d)%1;
            Oval(235-160*v,y+9,13*Sin(PI*v),4*Sin(PI*v),Fade(blue,.55),0);
        }
        switch(clip.Prop)
        {
            case "run":
                Line(32,y-47,62+8*b,y-47,mint,5);Line(25,y-36,50+6*b,y-36,blue,4);break;
            case "trip":
                At(292+7*s,y-18-3*Abs(b),-4+4*b,1,()=>{
                    Box(-12,-48,24,20,5,ink);Box(-34,-36,68,48,8,cream);
                    Box(-20,-36,8,47,2,accent,1);Box(12,-36,8,47,2,accent,1);
                    Dot(-20,16,5,ink);Dot(20,16,5,ink);Star(0,-11,9,amber);
                });break;
        }
    }

    void Toy()
    {
        At(192+body.X,Min(326,floor),0,1,()=>{
            switch(clip.Prop)
            {
                case "cube":
                    At(0,-27,-10+22*b,1,()=>{
                        Box(-32,-32,64,64,8,ink);
                        for(int j=0;j<3;j++)
                        for(int i=0;i<3;i++)Box(-29+i*20+(j==0?6*b:0),-29+j*20,18,18,3,Hue(i+j*2),1);
                    });break;
                case "pad":
                    Box(-50,-37,100,42,17,blue);Line(-35,-17,-14,-17,ink,6);Line(-25,-28,-25,-6,ink,6);
                    Dot(23,-10,6,b>.35?amber:red);Dot(35,-23,5,mint);break;
                case "car":
                    At(81*s,1,0,.9,()=>{
                        Box(-19,-32,38,24,8,mint);Box(-42,-19,84,25,9,red);
                        for(int i=-1;i<=1;i+=2){Dot(24*i,7,10,ink);Dot(24*i+3*b,7+3*k,3.5,paper);}
                    });break;
                case "top":
                    At(67*s,-6-5*k,9*b,1,()=>{
                        Poly(amber,-27,-17,0,7,27,-17);Oval(0,-18,28,9,red);
                        Line(0,-18,0,-32,ink,4);Line(-13*b,-16,-24*b,-6,accent,3);
                        Arc(1,-7,38,10,u*360*3,155,blue,3);
                    });break;
                case "cards":
                    for(int i=-1;i<=1;i++)At(i*(27+4*b),-25-11*d,i*(16+8*k),.88,()=>{
                        Box(-21,-26,42,58,4,paper);
                        if(i!=0)Heart(0,1,10,red);else Star(0,0,14,amber);
                    });break;
                case "violin":
                    At(4,-53,14,1,()=>{
                        Box(-111,-8,115,14,6,cream);
                        Oval(-16,0,23,21,amber);Oval(17,0,30,25,amber);
                        Line(-109,-2,32,-2,ink,2);Line(-109,3,32,3,ink,2);
                        double x=11*b,y=-9*b;
                        Line(-38+x,43+y,60+x,-37+y,ink,6);
                        Line(-38+x,43+y,60+x,-37+y,paper,2);
                        Line(57+x,-35+y,65+x,-41+y,accent,7);
                    });Note(107,-99-16*d,1,accent);break;
                case "flute":
                    At(10,-61-3*b,8+2*b,1,()=>{
                        Box(-74,-6,148,12,5,amber);for(int j=-3;j<=3;j++)Dot(j*16,0,2.5,b>.3 && j==1?red:ink,0);
                    });Note(87,-74-13*d,.83,mint);break;
                case "drums":
                    Box(-51,-43,102,54,10,red);Oval(0,-45,52,12,paper);
                    for(int j=-2;j<=2;j++)Dot(j*19,-18,4,amber,1);
                    for(int i=-1;i<=1;i+=2)
                    {Line(68*i,-85,22*i,-60+13*b*i,ink,5);Dot(22*i,-60+13*b*i,7,amber);}
                    break;
                case "cloth":case "knock":break;
                case "splash":case "ripple":case "wave":case "boat":
                    for(int i=0;i<3;i++)Arc(0,8,94+26*i+10*s,9+3*i,10+i*27,145,blue,3.5);
                    if(clip.Prop=="boat")At(92*s,-7+6*c,-8*s,1,()=>{
                        Poly(cream,-31,-7,32,-7,15,8,-15,8);Line(0,-32,0,-6,ink);
                        Poly(red,0,-31,22,-10,0,-10);
                    });
                    else for(int i=-1;i<=1;i+=2)for(int j=0;j<4;j++)
                    {
                        double v=(u*clip.Beats+j*.25)%1;
                        Dot(i*(65+70*v),-Sin(v*PI)*(clip.Prop=="wave"?69:31)-5,Sin(v*PI)*7,blue,1);
                    }
                    break;
            }
        });
    }
}
