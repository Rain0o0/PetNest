using PetNest.Harbor;
namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void TideCourse()
    {
        int length=0, waits=0, whirl=0, cheap=0, randomWins=0;
        var dice=new Random(7331);
        string last="";
        for(int n=0;n<12;n++)
        {
            var g=HarborPanel.Trial(n);
            var q=g.Search(g.Boat,0,0);
            Require(q.Fuel==g.BestFuel && q.Fuel<=g.Tank && q.Fuel>=8 && q.First>=0 && g.Legal(q.First),"solution "+n);
            string code=string.Join(',',g.Tiles)+":"+g.NextLight;
            Require(code!=last,"duplicate chart");
            last=code;
            waits+=q.Waits;whirl+=q.Rapids;cheap+=q.Fuel;
            Require(g.Tides==(n>=4) && (n<8 || Enumerable.Range(0,g.Tiles.Length).Any(g.Rapid)),"feature");
            if(g.Tides)
            {
                int first=g.Boat;
                Require(g.Move(first) && g.Boat==first && !g.Flood && g.RemainingFuel==g.Tank-1,"wait");
                g.Undo();
                Require(g.UsedFuel==0 && g.Flood && !g.UsedHelp,"undo tide");
            }
            for(int run=0;run<120;run++)
            {
                g.Reset();
                while(!g.Won && g.RemainingFuel>0)
                {
                    var choices=Enumerable.Range(0,g.Tiles.Length).Where(g.Legal).ToArray();
                    Require(choices.Length>0,"no motion or wait");
                    int move=choices[dice.Next(choices.Length)];
                    int lamp=g.NextLight, before=g.Count;
                    int cost=move!=g.Boat && g.Rapid(move)?3:1;
                    int left=g.RemainingFuel;
                    bool flood=g.Flood;
                    Require(g.Move(move) && left-g.RemainingFuel==cost && g.Flood!=flood,"fuel");
                    Require(g.Count==before+(move==lamp && move!=g.Goal?1:0),"wrong light");
                }
                if(g.Won) randomWins++;
                else
                {
                    Require(g.Marooned && g.Hint().Cell<0,"out of fuel");
                    while(!g.CanFinish && g.Steps.Count>0) g.Undo();
                    Require(g.CanFinish && g.UsedHelp,"return to last fork");
                }
            }
        }
        Require(waits>=6 && randomWins<15,"easy maps");
        Go(15);Hit("arcade.pilot");
        for(int n=0;n<12;n++)
        {
            var parallel=HarborPanel.Trial(n);
            if(n is 0 or 4 or 8)
            {
                Picture("chart"+n,940,728);
                if(n==8) {Theme();Picture("dark",900,720);Picture("compact",692,555);Theme();}
            }
            if(n==4)
            {
                while(Button("pilot.wait").IsEnabled) Hit("pilot.wait");
                Require(Content.Contains("不够回塔"),"depleted feedback");
                Hit("reset");
                Hit("help");
                Hit("reset");
            }
            while(!parallel.Won)
            {
                int move=parallel.Hint().Cell;
                Require(parallel.Move(move),"hint");
                Hit("tile."+move);
                length++;
            }
            Require(Content.Contains("安全靠岸") && Content.Contains("★★★"),"no clear");
            if(n<11) Hit("pilot.next");
        }
        Picture("unlocked");
        Hit("pilot.again");
        Hit("pilot.chart.0");
        Hit("pilot.back");
        Require(HarborPanel.Ledger(panel).Tides.Helm.Values.Sum()==36,"medals");
        Console.WriteLine($"cleared 12 maps steps={length} fuel={cheap}, waits={waits}, fast route vortex={whirl}; random success={randomWins}/1440; undo and replay ok");
    }
}
