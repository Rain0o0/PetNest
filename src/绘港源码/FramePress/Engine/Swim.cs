using System.Drawing;
using static System.Math;
using static PetNest.Frames.Cast;

namespace PetNest.Frames;

internal sealed partial class Cast
{
    internal readonly bool Swim;
    internal readonly int Rear;

    // 横长体型用尾部传递发力，保留原来的鱼身，不在脸旁补出人手。
    Cast(Skeleton sk,int side)
    {
        Bind=sk;Back=sk.Picture.Surface;Swim=true;Rear=side;
        var b=sk.Picture.Bounds;
        Scale=Clamp(b.Width/280d,.72,1.03);
        double y=sk.Eyes.Average(e=>e.Y);
        Center=new(sk.Cx,y+38*Scale);
        double x=sk.Cx,row=y+(sk.Eyes[1].X-sk.Eyes[0].X)*.175;
        if(sk.Plan.Mouth is { } hint)
        {
            var guess=new V(b.X+b.Width*hint[0],b.Y+b.Height*hint[1]);
            if(Abs(guess.X-x)<22 && Abs(guess.Y-row)<8){x=guess.X;row=guess.Y;}
        }
        Lips=Local(new V(x,Max(row,sk.Eyes.Max(e=>e.B)+4)));
        Sleeve=Color.FromArgb(42,84,115);Cuff=Color.White;Skin=Color.FromArgb(sk.Eyes[0].Skin);
        Left=new(-57,26);Right=new(57,26);Height=90;Shoulder=46;
    }
}

internal sealed partial class Act
{
    internal double WaterPhase,Wave;
    internal V Fluke;
    void Swimmer()
    {
        double contact=Max(SideA,SideB);
        double sway=Clip.Motion switch
        {
            "walk"=>11,"wave" or "dance" or "spin"=>14*In,"nap"=>1.25,"eat"=>3,
            "jump" or "leap"=>11,"type"=>6,"rest"=>2.8,"carry"=>10,_=>5
        };
        double count=Clip.Motion switch
        {
            "wave"=>3,"walk"=>Clip.Beats,"type"=>5,"nap" or "rest"=>1,_=>2
        };
        var motion=Doll.Bind.Plan.Tune(Clip);
        WaterPhase=Phase*count-motion.Delay*Tau;
        Wave=(3.5+sway)*(.74+motion.Swing*.26);
        Fluke=new V(2.3*Sin(WaterPhase-.86),Wave*Sin(WaterPhase-.48));
        if(Clip.Motion=="type")Fluke+=new V(0,5*contact);
    }
}

internal sealed partial class Rig
{
    Dot SwimPoint(V v,Act action,double c,double s)
    {
        var fish=action.Doll;
        var local=v-action.Head;
        var x=local.X*c+local.Y*s;
        var y=local.Y*c-local.X*s;
        double fin=x*fish.Rear;
        double strength=Ease(43,140,fin);
        double ripple=action.Wave*Sin(action.WaterPhase+(fin-145)*.048);
        y-=ripple*strength;
        x-=action.Fluke.X*strength;
        y+=1.35*Sin(action.Phase-.5)*Ease(41,82,-fin);
        var source=fish.At(new V(x,y));
        return new(source.X,source.Y);
    }
}
