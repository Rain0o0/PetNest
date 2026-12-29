using System.IO;
using System.Text.Json;
using PetNest.Frames;
using RigMap=PetNest.Frames.Map;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 把定位故意推向头饰，验证实际眨眼只能出现在眼睛周围；缺眼或无有效像素时不绘制。
    static void VerifyFace(Portrait picture,RigMap rig)
    {
        var bad=rig with {Eyes=[[.25,.21,.11,.09],[.64,.21,.09,.09]],Hands=[[.29,.38,.27,.31],[.63,.35,.25,.24]],
            Mouth=[.46,.24,.15,.13],Tail=[.42,.26,.28,.33]};
        var b=picture.Bounds;
        var sk=new Skeleton(picture,bad);
        Require(sk.Masks.Length==2 && sk.Plan.Eyes!.All(e=>Math.Abs(e[1]-.374)<.025),"did not recover real eye pair");
        Require(sk.Plan.Save()==new Skeleton(picture,sk.Plan).Plan.Save(),"repeated calibration drift");
        Require(sk.Masks.SelectMany(m=>m).All(s=>(s.Index/Portrait.Side-b.Top)/(double)b.Height is >.27 and <.48),"mask crossed into headwear");
        var blank=new Portrait([],Enumerable.Repeat(unchecked((int)0xff345678),picture.Surface.Length).ToArray(),b,false);
        Require(new Skeleton(blank,bad).Masks.Length==0 && new Skeleton(picture,bad with{Eyes=[]}).Masks.Length==0,"painted unverified eyelids");
        var single=(int[])picture.Surface.Clone();
        for(int y=0;y<Portrait.Side;y++)Array.Clear(single,y*Portrait.Side+Portrait.Side/2,Portrait.Side/2);
        Require(new Skeleton(new Portrait([],single,b,false),bad).Masks.Length==0,"one eye produced a pair");
        var puppet=new Rig(sk);
        int count=0;
        foreach(var clip in Repertoire.All)
        for(int n=0;n<clip.Length;n++)
        {
            var pose=Pose.At(clip,sk.Plan,n/(double)clip.Length);
            foreach(var eye in sk.Eyes)
            {
                var (x,y)=sk.Locate(eye.X,eye.Y,pose);
                var from=puppet.Project(x,y,pose,Math.Cos(pose.Tilt),Math.Sin(pose.Tilt));
                var across=puppet.Project(x+2,y,pose,Math.Cos(pose.Tilt),Math.Sin(pose.Tilt));
                double dx=across.X-from.X,dy=across.Y-from.Y;
                Require(Math.Abs(from.X-eye.X)<1e-8 && Math.Abs(from.Y-eye.Y)<1e-8 &&
                    Math.Abs(dx*dx+dy*dy-4)<1e-8,"non-rigid eyes "+clip.Key);
            }
            count++;
        }
        Console.WriteLine($"PASS face: two displaced hints, no single/blank/disabled marks, rigid eyes through {count} poses");
    }

    // 对照肩部而不是画布，避免只移动整张立绘也通过动作回归。
    static void VerifyActing(Portrait picture,RigMap plan)
    {
        var sk=new Skeleton(picture,plan);
        Require(sk.Actor is {Paddles:true,Swim:false},"finch: human sleeves");
        Require(new Skeleton(picture,plan with {Stage="soft"}).Actor==null,"soft ignored");
        var actor=sk.Actor!;
        Act[] Trace(Clip c,int n)=>Enumerable.Range(0,n).Select(i=>new Act(actor,c,Pose.At(c,sk.Plan,i/(double)n))).ToArray();
        var work=Repertoire.One("a053");
        var typing=Trace(work,work.Length);
        double Lift(int side)
        {
            var heights=typing.Select(a=>((side<0?a.L:a.R)-a.Shoulder(side)).Y).ToArray();
            return heights.Max()-heights.Min();
        }
        var hits=typing.Select(a=>a.SideA>.7?-1:a.SideB>.7?1:0).Where(x=>x!=0).ToArray();
        Require(Lift(-1)>12 && Lift(1)>12 && hits.Zip(hits.Skip(1)).Count(p=>p.First!=p.Second)>=5,"keys without alternating reaches");
        var painter=new Rig(sk);
        using var keys=painter.Frame(work,37);
        using var hands=painter.Frame(work,37,true);
        using var start=painter.Frame(work,0,true);
        var motion=Portrait.Read(hands);
        Require(!motion.SequenceEqual(Portrait.Read(keys)) && !motion.SequenceEqual(Portrait.Read(start)),"actor-only playback");
        var lunch=Trace(Repertoire.One("a028"),72);
        Require(lunch.Any(a=>a.Speak>.55 && (a.Tip-a.Mouth).Length<6),"food missed mouth");
        var play=Trace(Repertoire.One("a050"),72);
        Require(play.Where(a=>a.In>.9).All(a=>Math.Abs((a.Tool-a.L).Length-9)<.01),"bow slipped");
        var poses=Repertoire.All.Select(c=>Trace(c,32)).ToList();
        int pairs=0;
        for(int i=0;i<poses.Count;i++)
        for(int j=0;j<i;j++)
        {
            bool different=poses[i].Zip(poses[j]).Any(pair=>{
                var a=pair.First;var b=pair.Second;
                var l=(a.L-a.Shoulder(-1))-(b.L-b.Shoulder(-1));
                var r=(a.R-a.Shoulder(1))-(b.R-b.Shoulder(1));
                return Math.Max(l.Length,r.Length)>4 || (a.Head-b.Head).Length>4 || Math.Abs(a.Angle-b.Angle)>4;
            });
            Require(different,"duplicate choreography: "+Repertoire.All[i].Id+" and "+Repertoire.All[j].Id);
            pairs++;
        }
        Console.WriteLine($"PASS acting: {pairs} pose pairs without props, alternation, wrist travel, food, bow, soft, actor-only playback");
    }

    // 外部提示词和本地模型共用的边界框协议，写盘仍为旧版定位格式。
    static void VerifyBoxes()
    {
        string msg="""
{"version":2,"head":[100,100,850,660],"eyes":[[225,316,320,436],[550,316,644,436]],"feet":[],"hands":[[30,620,120,775]],"mouth":[330,415,470,445],"tail":[],"motions":{"work":{"hands":1.08,"keys":[[0,0,0,0],[1.08,0,0,0],[0,0,0,0],[0,0,0,0]]}}}
""";
        var got=Direction.Ensure(msg,"a053");
        Require(got.Version==1 && got.Head!.SequenceEqual(new[]{.475,.38,.375,.28}) && got.Eyes!.Length==2 &&
            got.Hands!.Length==1 && got.Mouth![0]==.4 && got.Tail==null && got.Motions["work"].Keys![1][0]==1,"box plan");
        Require(RigMap.Parse(got.Save()).Save()==got.Save(),"v2 normalization");
        using var schema=JsonDocument.Parse(JsonSerializer.Serialize(BoxPlan.Schema("a053")));
        var groups=schema.RootElement.GetProperty("properties").GetProperty("motions").GetProperty("required");
        Require(groups.GetArrayLength()==1 && groups[0].GetString()=="work","single task schema");
        foreach(var bad in new[]{"[990,1,80,700]","[null,1,80,700]","[]","[0,0,1001,200]","[0,0,0.6,0.3]"})
        {
            try{RigMap.Parse(msg.Replace("[100,100,850,660]",bad));throw new Exception("bad head accepted");}
            catch(InvalidDataException){}
        }
        Console.WriteLine("PASS boxes: version 2 to 1, round trip, one action only, reversed and invalid regions rejected");
    }
}
