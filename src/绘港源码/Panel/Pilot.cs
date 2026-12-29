using System.Numerics;

namespace PetNest.Harbor;

internal readonly record struct CrossingPlan(int Fuel,int First,int Waits,int Rapids);

internal sealed partial class Round
{
    int[] lights=[];
    int pools,shoals;
    int spent;
    public int Tank {get;private set;}
    public int BestFuel {get;private set;}
    public int RemainingFuel=>Tank-spent;
    public int UsedFuel=>spent;
    public bool Tides=>shoals!=0;
    public bool Flood=>Moves%2==0;
    public int NextLight=>Count<lights.Length?lights[Count]:Goal;
    public bool Sand(int cell)=>(shoals & (1<<cell))!=0;
    public bool Rapid(int cell)=>(pools & (1<<cell))!=0;
    public int Light(int cell)=>Array.IndexOf(lights,cell)+1;
    public int VisitOrder(int cell)=>history.LastIndexOf(cell)+1;
    public bool Marooned=>Ticket.Id=="tower" && !Won && RemainingFuel==0;
    public bool CanFinish => Ticket.Id!="tower" || Won || Search(Boat,Count,Moves%2).Fuel<=RemainingFuel;
    public string SeaRules => Ticket.Chapter switch
    {
        0=>"按编号收灯，再进右上角的灯塔。点相邻水格走一步，消耗 1 格油。",
        1=>"按编号收灯，再回灯塔。浅滩只在涨潮时能进。每一步换潮，点船可以原地等一轮。",
        _=>"按编号收灯再回塔。每步换潮，涨潮才能进浅滩。漩涡耗 3 格油，绕路有时更省。"
    };
    public string CourseStatus=> (Count==count?"浮灯已齐，回塔":$"收灯 {Count}/{count} · 找 {Count+1} 号")
        +$"　余油 {RemainingFuel}/{Tank}"+(Tides?Flood?"　涨潮":"　退潮":"");

    int Cost(int from,int target)=>target!=from && Rapid(target)?3:1;
    bool FreeWater(int from,int target,int tide)
        => target==from ? Tides : Tiles[target]==0 && (!Sand(target) || tide==0);
    bool CanSail(int cell) => (cell==Boat || Adjacent(Boat).Contains(cell)) && FreeWater(Boat,cell,Moves%2)
        && Cost(Boat,cell)<=RemainingFuel;
    void Sail(int target)
    {
        spent+=Cost(Boat,target);
        if(target==NextLight && target!=Goal) Mask|=1<<target;
        Boat=target;
        Won=target==Goal && Mask==buoyMask;
    }

    // 位置、已收浮灯数和潮相都是状态。按耗油量而非步数求最短路径，等潮也耗一格油。
    internal CrossingPlan Search(int start,int found,int tide)
    {
        int code(int site,int n,int phase)=>(site*5+n)*2+phase;
        int[] distance=new int[10*Tiles.Length];
        Array.Fill(distance,int.MaxValue);
        var queue=new PriorityQueue<(int At,int Collected,int Tide,int First,int Delays,int Pools),(int Cost,int Sequence)>();
        int seq=0;
        distance[code(start,found,tide)]=0;
        queue.Enqueue((start,found,tide,-1,0,0),(0,seq++));
        while(queue.TryDequeue(out var p,out var priority))
        {
            if(priority.Cost>distance[code(p.At,p.Collected,p.Tide)]) continue;
            if(p.At==Goal && p.Collected==count)
                return new(priority.Cost,p.First,p.Delays,p.Pools);
            void Offer(int target)
            {
                if(!FreeWater(p.At,target,p.Tide)) return;
                int oil=priority.Cost+Cost(p.At,target);
                int n=p.Collected+(p.Collected<count && lights[p.Collected]==target?1:0);
                int next=p.Tide^1;
                int hash=code(target,n,next);
                if(oil>=distance[hash]) return;
                distance[hash]=oil;
                queue.Enqueue((target,n,next,p.First<0?target:p.First,p.Delays+(target==p.At?1:0),
                    p.Pools+(target!=p.At && Rapid(target)?1:0)),(oil,seq++));
            }
            foreach(int cell in Adjacent(p.At)) Offer(cell);
            if(Tides) Offer(p.At);
        }
        return new(int.MaxValue,-1,0,0);
    }

    void MakeSea()
    {
        Boat=Tiles.Length-Columns;
        Goal=Columns-1;
        int level=Ticket.Chapter;
        count=level+2;
        int[] cells=Enumerable.Range(0,Tiles.Length).Where(i=>i!=Boat && i!=Goal).ToArray();
        for(int pass=0;pass<=64;pass++)
        {
            random.Shuffle(cells);
            Array.Clear(Tiles);
            int next=count;
            lights=cells.Take(count).ToArray();
            buoyMask=shoals=pools=0;
            foreach(int b in lights) buoyMask|=1<<b;
            int rocks=pass==64?0:3+level;
            for(int j=0;j<rocks;j++) Tiles[cells[next++]]=1;
            if(level>0) for(int j=0;j<3;j++) shoals|=1<<cells[next++];
            if(level==2) for(int j=0;j<3;j++) pools|=1<<cells[next++];
            var path=Search(Boat,0,0);
            if(path.Fuel==int.MaxValue) continue;
            if(pass<58 && (path.Fuel<8+4*level || path.Fuel>15+8*level || level>0 && path.Waits==0)) continue;
            BestFuel=path.Fuel;
            Tank=BestFuel+(level switch {0=>4,1=>3,_=>1});
            return;
        }
        throw new InvalidOperationException("没有可用航道。");
    }

    Suggestion TideHint()
    {
        var path=Search(Boat,Count,Moves%2);
        if(path.Fuel>RemainingFuel) return new(-1,$"还需 {path.Fuel} 格油。退回上一个岔路，或重开这一张图。");
        string move=path.First==Boat?"点小船等一轮潮":$"驶向第 {path.First/Columns+1} 行、第 {path.First%Columns+1} 列";
        return new(path.First,$"{move}。这条航线还需 {path.Fuel} 格油。");
    }

    public string Forecast(int cell)
    {
        if(cell==Boat) return Tides?"小船 · 点这里等一轮，耗 1 格油":"小船";
        if(cell==Goal) return Count==count?"白灯塔 · 可以靠岸":"白灯塔 · 先按编号收齐浮灯";
        if(Tiles[cell]!=0) return "礁石，不能通过";
        if(Buoy(cell)) return $"{Light(cell)} 号浮灯 · "+(Marked(cell)?"已收":cell==NextLight?"下一盏":"可以经过，先取前面的灯");
        if(Sand(cell)) return Flood?"浅滩 · 现在能进":"浅滩 · 等涨潮才能进";
        if(Rapid(cell)) return "漩涡 · 进格耗 3 格油";
        return "海面 · 耗 1 格油";
    }
}
