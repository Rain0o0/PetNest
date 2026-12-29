using System.Drawing;
using static System.Math;

namespace PetNest.Frames;

internal sealed partial class Props
{
    internal void Draw()
    {
        switch(clip.Prop)
        {
            case "none":return;
            case "desk":case "screen":case "pages":case "list":case "folders":case "memo":case "scroll":
            case "board":case "ledger":case "cloth":case "knock":Bench(DrawDesk);return;
            case "ice":case "fruit":case "melon":case "cookie":case "leaf":case "toast":case "chips":
            case "pot":case "crab":case "noodles":case "cake":case "chrys":case "riceballs":case "green":
            case "dumpling":case "letters":case "lunch":case "dinner":case "rice":case "porridge":Supper();return;
            case "empty":case "purse":case "coins":case "count":case "jar":Wallet();return;
            case "run":case "tracks":case "trip":Travel();return;
            case "cube":case "pad":case "flute":case "violin":case "drums":case "car":case "top":case "cards":
            case "splash":case "ripple":case "wave":case "boat":Toy();return;
            case "bed":
                At(192,Min(floor,326),0,1,()=>{
                    Box(-104,-38,208,57,23,blue);
                    for(int i=-3;i<=3;i++)Star(26*i,-11+5*Sin(t+i),8,paper);
                    Line(-85,-30,85,-30,mint,4);
                });
                At(300,77+6*s,12,.8,()=>{Line(-10,-10,10,-10,accent,5);Line(10,-10,-10,10,accent,5);Line(-10,10,10,10,accent,5);});
                break;
            case "mirror":
                At(285,floor-73-12*d,15+9*b,1,()=>{
                    Box(-5,-6,10,50,5,amber);Oval(0,-18,30,35,amber);
                    Oval(0,-18,24,29,blue);Line(-12,-13,9,-35,paper,4);
                    Star(24,-34,11+4*c,paper);
                });break;
            case "heart":
                Heart(192+body.X,floor-43+4*s,28+11*d,red);Heart(102,145-20*d,10+4*s,amber);break;
            case "seat":
                for(int i=-1;i<=1;i+=2)Line(192+130*i,32,192+130*i+body.X,330+body.Y,accent,4);
                Box(52+body.X,325+body.Y,280,18,7,cream);break;
            case "fan":
                At(282,floor-59,22+22*b,1,()=>{
                    Box(-5,-9,10,59,5,cream);Dot(0,-29,37,mint);
                    for(int i=-1;i<=1;i++)Line(0,0,18*i,-43,green,2);
                    Flower(8,-34,.64,paper);
                });break;
            case "balls":case "pumpkin":
                for(int i=0;i<3;i++)
                {
                    double a=t+i*Tau/3;
                    double x=192+147*Sin(a),y=158-112*Cos(a);
                    if(clip.Prop=="balls")Dot(x,y,15,Hue(i));else At(x,y,12*c,1,()=>{
                        Line(0,0,-3,-21,green,6);
                        Oval(-7,0,12,13,amber);Oval(7,0,12,13,amber);
                        Dot(-7,-2,2,ink);Dot(7,-2,2,ink);Arc(0,3,7,4,12,156,ink,2);
                    });
                }
                break;
            case "ribbon":case "orbit":
                Arc(192,floor-58,144,55,360*u,128,accent,6);
                for(int i=0;i<4;i++)
                {
                    double a=t-i*.25;
                    Star(192+144*Cos(a),floor-58+55*Sin(a),13-i*2,Hue(i));
                }
                if(clip.Prop=="ribbon")Arc(192,floor-58,138,48,360*u+180,104,red,4);break;
            case "sprout":case "daisies":
                At(278,floor,0,1,()=>{
                    Poly(red,-27,-30,27,-30,18,3,-18,3);
                    Box(-30,-35,60,10,4,cream);
                    for(int j=-1;j<=1;j++)
                    {
                        double x=24*j+4*s,y=-53-35*d+(j==0?-16:0);
                        Line(0,-34,x,y,green,4);Flower(x,y,clip.Prop=="sprout"?.3+.6*d:.85,clip.Prop=="sprout"?mint:amber);
                    }
                });break;
            case "pebbles":
                for(int j=-1;j<=1;j+=2)for(int i=0;i<3;i++)Oval(192+j*(101+i*15),floor-8-18*Abs(s+i*.13),8-i,6,cream,1.7);
                break;
            case "beat":
                for(int i=-1;i<=1;i++)Note(192+i*108,floor+5-15*Sin(t*4+i),1,Hue(i+1));
                break;
            case "snowman":
                At(78+10*s,floor-7,6*s,.91,()=>{
                    Dot(0,-18,33,paper);Dot(0,-64,26,paper);Dot(-8,-67,3,ink);Dot(7,-67,3,ink);
                    Poly(amber,0,-63,22,-58,1,-57);
                    Box(-27,-46,52,10,4,red);
                });break;
            case "gift":Parcel(245,floor-15,true);break;
            case "envelope":
                At(271,floor-54-10*s,12*c,1,()=>{
                    Box(-28,-44,56,80,4,red);Poly(red,-26,-42,26,-42,0,-17);Coin(0,-15,.88);Star(28,-44,10+4*s,amber);
                });break;
            case "fabric":
                for(int i=0;i<3;i++)At(142+i*50,floor-25-10*Cos(t+i),5*s,1,()=>{
                    Box(-20,-27,40,55,6,Hue(i+1));Line(-13,12,13,12,paper,5);Line(-13,19,13,19,paper,2);
                });break;
            case "keys":
                At(298,222+11*s,26*b,1,()=>{
                    Line(0,0,0,56,ink,11);Line(0,0,0,55,amber,6);Line(0,43,15,43,ink,7);
                    Dot(0,0,16,amber);Dot(0,0,8,paper);
                });break;
            case "brush":
                double scale=Clamp((voiceY-clearance+6)/16,.56,1);
                At(voiceX+scale*(17+9*b),Max(clearance+28*scale+2,voiceY+14*scale),6,scale,()=>{
                    Box(-34,0,100,9,4,accent);Box(-34,-12,35,12,3,paper);
                    for(int i=0;i<5;i++)Dot(-32+7*i,-11-7*Sin(t+i),6,mint,1);
                });break;
            case "bell":
                At(79,137+12*d,10*s,1,()=>{
                    Dot(0,23,9,red);Box(-18,-22,36,44,16,amber);
                    Box(-24,11,48,10,5,amber);Rays(0,-19,0,1-d,red);
                });break;
            case "thread":
                At(192,floor-39,7*s,1,()=>{
                    Box(-64,-27,38,52,8,lilac);Line(-35,3,46+9*s,2,red,2);
                    Line(50+9*s,-6,50+9*s,31,ink,4);Oval(50+9*s,-9,5,11,paper,2);
                });break;
            case "ghost":
                At(316+13*c,143+34*b,-8*s,1,()=>{
                    Box(-24,-29,48,48,20,paper);
                    for(int i=-1;i<=1;i++)Dot(15*i,17,8,paper,0);
                    Oval(-8,-6,3,6,ink,0);Oval(8,-6,3,6,ink,0);
                });break;
            case "tree":
                At(301,floor,3*s,1,()=>{
                    Box(-10,-34,20,42,4,cream);Poly(green,-49,-18,0,-111,49,-18);
                    for(int i=0;i<5;i++)Dot((i%2==0?1:-1)*(7+i*4),-83+i*13,6,(i%2==0)==(s>0)?red:amber,1.6);
                    Star(0,-114,14+3*c,amber);
                });break;
            case "shuttle":
                At(283+13*b,floor-18-99*(1-k),-18*b,1,()=>{
                    for(int i=-1;i<=1;i++)Oval(7*i,-12+3*Abs(i),5,13,Hue(i+2),1.6);
                    Box(-10,0,20,9,4,red);
                });break;
            case "horse":
                At(192+body.X,floor-19+body.Y,6*b,1,()=>{
                    Arc(0,-11,117,50,20,140,ink,14);Arc(0,-11,117,50,20,140,cream,8);
                    Line(-61,-8,-61,30,ink,7);Line(61,-8,61,30,ink,7);
                    Box(-82,-31,163,37,13,cream);Box(50,-78,31,67,10,cream);Box(47,-84,55,37,13,cream);Dot(69,-73,4,ink);
                });break;
            default:DrawSky();break;
        }
    }
}
