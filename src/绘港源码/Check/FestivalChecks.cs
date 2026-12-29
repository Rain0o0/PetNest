using PetNest.Harbor;
using PetNest.Domain;
using System.Windows.Controls;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void MoreRaces(bool dark)
    {
        Go(12);Hit("route.park");Hit("ticket.go");Press("快进至到家");Refresh();Go(15);
        if(dark)Theme();
        var audio=new List<int>();
        var data=Detail<Notebook>("book").Tides;
        KeyTone.Listen=(i,_)=>audio.Add(i);
        try
        {
            for(int n=0;n<1000;n++)
            {
                var labels=Arcade.Open("shelf",n.ToString(),"");
                string[] shelf=Enumerable.Range(0,9).Select(i=>Festival.Shelf(labels,i)).ToArray();
                Require(shelf.Distinct().Count()==9 && shelf.SequenceEqual(shelf.Order()),"unsorted papers");
                var flags=Arcade.Open("palette",n.ToString(),"");
                while(!flags.Won)
                {
                    int answer=flags.Path[flags.Progress];
                    Require(flags.Tiles.Single(i=>Festival.Sign(flags,i)==Festival.Sign(flags,answer))==answer,"ambiguous flag");
                    flags=Arcade.Tap(flags,Array.IndexOf(flags.Tiles,answer));
                }
            }
            Hit("races.plus");
            Require(data.Festival && Has("races.classic"),"switch");
            foreach(var kind in Arcade.Games.Keys)
            {
                Hit("timed."+kind);Refresh();
                Require(pet.Game?.Kind==kind,"start "+kind);
                Picture(kind,914,726);
                if(kind=="shelf" || kind=="palette")Picture(kind+"-small",692,550);
                Require(!Buttons.Any(b=>b.Content as string is "暂停游戏" or "跳过这一局"),"duplicate actions");
                if(kind=="palette")
                {
                    var original=pet.Game!;
                    Click(Find<Button>("PauseRun"));Refresh();
                    Require(pet.Current?.Paused==true,"pause");
                    Picture("hold");
                    Click(Find<Button>("PauseRun"));Refresh();
                    Require(pet.Current?.Paused==false && Festival.Order(pet.Game!)==Festival.Order(original),"changed flag");
                }
                if(kind=="beats")Hit("drum.rate.1");
                if(kind=="puzzle")Require(All<ScenicKey>(body).Any(),"no reference");
                int step=0;
                while(pet.Game is {} state)
                {
                    if(kind=="sky" && state.Progress==1)
                    {
                        Require(Has("time.peek") && !Content.Contains(Festival.Route(state,state.Progress)),"revealed sky");
                        Hit("time.peek");Require(!Button("time.peek").IsEnabled,"peek");
                    }
                    if(kind=="shelf")Require(Content.Contains(Festival.Shelf(state,state.Progress)),"wrong book");
                    if(kind=="palette")Require(Content.Contains(Festival.Order(state)),"wrong flag");
                    if(kind=="beats" && state.Progress==4)
                    {
                        Require(Content.Contains("？"),"second round visible");
                        Picture("encore");
                    }
                    int slot=kind=="puzzle"?state.Selected>=0?Array.IndexOf(state.Tiles,state.Selected):
                        Enumerable.Range(0,9).First(j=>state.Tiles[j]!=j):Array.IndexOf(state.Tiles,state.Path[state.Progress]);
                    clock.Skip(TimeSpan.FromMilliseconds(500));
                    Hit("time."+slot);
                    Require(++step<24,"did not finish");
                }
                Refresh();
                Require(data.Overtime[kind]==step*500 && data.Races.Count==0,"advanced record "+kind);
                Require(Has("timed.retry"),"cannot replay");
                Picture("won-"+kind,915,682);
            }
            Require(data.Valid() && data.Encore.GetValueOrDefault(120)==7 && audio.Count==8 && audio.All(x=>x>=6),"percussion");
            Hit("races.classic");
            Require(!data.Festival && data.Races.Count==0 && data.Overtime.Count==5,"merged records");
            Hit("timed.retry");Refresh();
            Require(data.Festival && pet.Game?.Kind=="sky","retry lost advanced state");
            Click(Find<Button>("CancelRun"));Refresh();
            Require(pet.Game==null && !Has("timed.retry"),"end run");
            Console.WriteLine("PASS 5 advanced games, 1000 unique-order and unambiguous symbol tests, sound sink, help, pause/resume, fast retry, independent records.");
        }
        finally{KeyTone.Listen=null;}
    }
}
