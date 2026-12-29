using System.Numerics;

namespace PetNest.Harbor;

// 自由局复用故事棋盘的操作和提示，但单独出题、计分，不改变信件或每日挑战。
internal sealed partial class Round
{
    public bool Free {get;}
    public int Target {get;private set;}
    public int Marks {get;private set;}
    public int InBag {get;private set;}
    public int Chain {get;private set;}
    public int Longest {get;private set;}
    public int Gap {get;private set;}=-1;
    public bool Tag(int i)=>(Marks & 1<<i)!=0;
    public int Nearby(int i)=>Water(i);
    public int Volume=>Ticket.Id=="tower"?UsedFuel:Moves;
    public int Stars=>!Won?0:UsedHelp?1:Volume<=Target?3:2;
    public string Aim=>Ticket.Id switch
    {
        "tower"=>$"省油目标　{Target} 格",
        "library"=>$"翻牌目标　{Target} 次",
        "sound"=>"一遍弹对",
        _=>$"目标　{Target} 步"
    };
    public string Rules=>Ticket.Id switch
    {
        "green" when Marks!=0=>"标「干」的盆要保持干燥，其余长出绿叶。点一盆会切换它和上下左右相邻花盆的干湿状态。",
        "library" when Marks!=0=>"按借书单配书签，每对各有一张图和一张名称。",
        "kitchen" when Marks!=0=>"先装第一袋，再用剩下的配第二袋。麦穗标的是全麦包。再点可放回。",
        "tower"=>SeaRules,
        _=>Ticket.Place.Rule
    };
    public string Keyprint=>$"{Columns}:{string.Join(',',initial)}:{initialMask}:{Goal}:{Marks}:{InBag}:"+
        $"{secondBag.Grams}:{secondBag.Wheat}:{string.Join(',',requests)}:{string.Join(',',Melody)}:{string.Join(',',lights)}:{shoals}:{pools}";

    int TargetSteps()
    {
        if(Ticket.Id=="ferry")
        {
            int turns=0;
            for(int j=0;j<Tiles.Length;j++)
                for(int piece=Tiles[j];piece!=solution[j];piece=Rotate(piece))turns++;
            return turns;
        }
        return Ticket.Id switch
        {
            "green"=>BitOperations.PopCount((uint)GardenSolution()),
            "library"=>Tiles.Length+Tiles.Length/2,
            "sound"=>Melody.Length,
            "kitchen"=>count+secondCount,
            "tower"=>BestFuel,
            _=>count
        };
    }

    // 随机生成从车站到码头的简单路径。先检查终点和剩余格，保证换题后仍然可解。
    int[] LayTrack()
    {
        int end=Tiles.Length-1;
        int min=Columns==3?7:Columns==4?11:17;
        int goal=min+2*random.Next((Tiles.Length-min)/2+1);
        int[] path=new int[goal];path[0]=0;
        bool Visit(int current,int depth,int taken)
        {
            if(current==end)return depth==goal;
            if(goal-depth<(Columns-1-current%Columns)+(Columns-1-current/Columns))return false;
            var choices=Adjacent(current).Where(c=>(taken&(1<<c))==0 && (c==end)==(depth+1==goal)).ToArray();
            random.Shuffle(choices);
            foreach(int next in choices)
            {
                path[depth]=next;
                if(Visit(next,depth+1,taken|(1<<next)))return true;
            }
            return false;
        }
        if(!Visit(0,1,1))throw new InvalidOperationException("无法排出连续铁轨。");
        return path;
    }

    void Distribute()
    {
        if(!Free || Ticket.Chapter==0)return;
        if(Ticket.Id=="library")
        {
            for(int i=0;i<Tiles.Length/2;i++)
            {
                int at=random.Next(2)==0?Array.IndexOf(Tiles,i):Array.LastIndexOf(Tiles,i);
                Marks|=1<<at;
            }
        }
        if(Ticket.Id=="green")
        {
            int[] corners=Enumerable.Range(0,Tiles.Length).ToArray();
            random.Shuffle(corners);
            foreach(int i in corners.Take(Ticket.Chapter==1?2:5))Marks|=1<<i;
        }
        if(Ticket.Id=="kitchen")
        {
            int[] order=Enumerable.Range(0,Tiles.Length).ToArray();
            random.Shuffle(order);
            foreach(int i in order.Take(Tiles.Length/2))Marks|=1<<i;
            InBag=Ticket.Chapter;
        }
    }

}

internal sealed record FreeScore(int Finished=0,int Gold=0,int Best=0)
{
    public bool Valid=>Finished is >=0 and <=1000000 && Gold>=0 && Gold<=Finished && Best>=0 && Best<=Gold;
    internal FreeScore Add(bool gold,int chain)=>new(Math.Min(1000000,Finished+1),Math.Min(1000000,Gold+(gold?1:0)),Math.Max(Best,Math.Min(1000000,chain)));
}

internal sealed class FreeSet
{
    public static readonly string[] Grades=["轻松","进阶","挑战"];
    public int Grade {get;private set;}
    public int Chain {get;private set;}
    public int Number {get;private set;}
    public bool Scored {get;private set;}
    readonly Queue<string> used=new();
    public Round Board {get;private set;}=null!;

    readonly Random draw;
    public FreeSet(string id,int grade=0,Random? source=null)
    {
        draw=source??Random.Shared;
        Grade=grade;
        Board=Shuffle(id);
    }

    Round Shuffle(string id)
    {
        var template=new Ticket(id,Grade);
        Round next;
        string stamp;
        int tries=0;
        do
        {
            int salt=draw.Next();
            next=new Round(template,salt,true);
            stamp=next.Keyprint;
        }
        while(used.Contains(stamp) && ++tries<16);
        used.Enqueue(stamp);
        while(used.Count>20)used.Dequeue();
        Scored=false;
        Number++;
        return next;
    }
    public void Deal(int grade)
    {
        if(!Board.Won || grade!=Grade)Chain=0;
        Grade=grade;
        Board=Shuffle(Board.Ticket.Id);
    }
    public FreeScore Score(FreeScore prior)
    {
        if(Scored || !Board.Won)return prior;
        Scored=true;
        Chain=Board.Stars==3?Chain+1:0;
        return prior.Add(Chain>0,Chain);
    }
}
