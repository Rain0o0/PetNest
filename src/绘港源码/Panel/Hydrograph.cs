using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed partial class Drawing
{
    public void Sailing(Round game,int i)
    {
        bool traced=game.VisitOrder(i)>0;
        if(game.Tiles[i]!=0) { Symbol("rock"); return; }
        if(i==game.Boat) { Symbol("boat"); return; }
        if(i==game.Goal)
        {
            Under(2,1,0.88,()=>Symbol("tower"));
            if(game.NextLight==i) Dot(38,8,5,"#FFE574",Navy);
            return;
        }
        if(game.Buoy(i) && !game.Marked(i))
        {
            Under(-3,9,0.78,()=>Symbol("buoy"));
            bool active=i==game.NextLight;
            Dot(33,13,11,active?"#FFDF6C":Cream,Navy,1.5);
            Caption(33,12,game.Light(i).ToString(),13,Navy);
            if(active) Path("M6,8 L13,8 9,15 Z",Orange,Navy,1.1);
            return;
        }
        if(game.Sand(i))
        {
            Oval(24,28,20,13,game.Flood?"#F5DF9F":"#EFBE73",Brown,1.4);
            for(int j=0;j<3;j++) Dot(12+4*j,31+j%2*3,1.4,Brown);
            if(game.Flood) Path("M3,25 Q12,18 21,25 T43,24 L44,37 Q26,44 4,35 Z","#D572CACC","#246A78");
            else
            {
                Line(12,7,35,30,"#9F402F",3.4);
                Line(35,7,12,30,"#9F402F",3.4);
            }
        }
        else if(game.Rapid(i))
        {
            Path("M4,20 C8,2 40,2 43,19 C48,45 6,45 8,25 C10,10 36,10 35,23 C34,34 18,34 18,25 Q18,19 25,21",null,"#265576",3.1);
            Path("M2,12 L3,23 L13,20",null,"#265576",3);
            Dot(35,34,10,"#9A432E",Cream,1.5);
            Caption(35,33,"3",12,Cream);
        }
        else Symbol("water");
        if(traced)
        {
            if(game.Buoy(i)) Under(13,10,0.5,()=>Symbol("check"));
            else Dot(24,39,3.5,Navy,Cream,1.2);
        }
    }
}

internal sealed record PilotChart(string Name,string Advice,int Tier,int Salt);

public sealed partial class HarborPanel
{
    internal static readonly PilotChart[] Charts=
    [
        new("送灯船","先收 1 号灯，再收 2 号灯，最后驶入右上角的灯塔。",0,971),
        new("礁间折返","已经走过的水路可以再走，每走一格都耗油。",0,1103),
        new("狭门","可以从后面的灯上经过，回来时再收。",0,1429),
        new("岸边余量","收齐浮灯后，还要留够回塔的油。",0,1663),
        new("浅滩初涨","黄沙上有蓝色水纹时能进，打叉时就得等潮。",1,2549),
        new("等一拍","点船可以原地等一轮。多走一个来回换不了潮。",1,2939),
        new("三道浅滩","在浅滩上退潮，船仍能驶出。",1,3313),
        new("错峰过湾","把等潮那一步留在分岔口，看看另一边能不能走。",1,3853),
        new("漩涡口","标 3 的漩涡进一次扣三格油。绕两步和穿过去一样贵。",2,4159),
        new("近路的代价","两盏灯隔礁相望。比较从哪边进，才能给最后一段省油。",2,4217),
        new("外港逆流","每次进漩涡都得重新付油。先想好离开的方向。",2,4817),
        new("压舱石","最后一程。把潮水和余油一起算进去。",2,5279)
    ];

    readonly Dictionary<int,Round> training=[];
    int chart;
    internal static Round Trial(int i) => new(new Ticket("tower",Charts[i].Tier),Charts[i].Salt);
    int PassedCharts => book.Tides.Helm.Count;
    int Medals=>book.Tides.Helm.Values.Sum();

    void PilotDesk()
    {
        list.Children.Clear();
        title.Text="白灯塔航图";
        hint.Text=$"完成 {PassedCharts} / {Charts.Length}　·　海星 {Medals} / {Charts.Length*3}　·　不看提示、用最少的油可得三星";
        chart=Math.Clamp(chart,0,Math.Min(PassedCharts,Charts.Length-1));
        var level=Charts[chart];
        if(!training.TryGetValue(chart,out var r)) training[chart]=r=Trial(chart);
        var dock=Cmd("回游艺室",()=>{freeTable="";Refresh();},id:"pilot.back");
        var top=new Pair(Text($"{chart+1:00}　{level.Name}",18,"Ink",true),Flow(Cmd("随机航图",()=>Join("tower"),id:"pilot.free"),dock)){Margin=new Thickness(0,0,0,10)};
        Add(top);
        var choices=new WrapPanel();
        for(int i=0;i<Charts.Length;i++)
        {
            int number=i;
            string stars=new('★',book.Tides.Helm.GetValueOrDefault(i));
            var pick=Filter((i+1).ToString("00"),i==chart,()=>{chart=number;Refresh();},"pilot.chart."+number);
            pick.ToolTip=i>PassedCharts?"请先完成上一关":Charts[i].Name+" "+stars;
            pick.IsEnabled=i<=PassedCharts;
            choices.Children.Add(pick);
        }
        Add(Band(choices,"十二张航图"));
        if(r.Won)
        {
            int stars=book.Tides.Helm.GetValueOrDefault(chart);
            var stamp=new string('★',stars)+new string('☆',3-stars);
            var scenic=new Coastline("islet",true){Height=144,Margin=new Thickness(0,0,0,12)};
            var next=chart+1<Charts.Length?Cmd("下一张航图",()=>{chart++;Refresh();},true,"pilot.next"):
                Cmd("回到白灯塔",()=>Begin(book.Next("tower")),true,"pilot.tower");
            Add(Paper(Stack(scenic,Text("安全靠岸　"+stamp,19,"Ink",true),
                Text($"本次 {r.Moves} 步，用油 {r.UsedFuel} 格。最省油的走法需要 {r.BestFuel} 格。",14,"Hint",false,5,9),
                Flow(next,Cmd("再航一次",()=>{r.Reset();Refresh();},id:"pilot.again")))));
            return;
        }
        Puzzle(r.Ticket,r,false,level.Advice,()=>
        {
            book.SaveCourse(chart,r);
            Refresh();
        });
    }
}
