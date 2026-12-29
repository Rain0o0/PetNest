using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

internal sealed record SprintResult(string Key,string Game,int Millis,int Errors,int Rate,int OnTime,string Detail,bool Plus=false);

internal sealed class Cadence(string id,int mode)
{
    public string Key=>id;
    public int Mode=>mode;
    public static readonly int[] Rates=[100,120,150];
    public int Tempo=>Rates[Mode];
    public int Interval=>60000/Tempo;
    public int Window=>Interval/5;
    readonly bool[] onBeat=new bool[8];
    public int Score=>onBeat.Count(mark=>mark);
    long? last;
    long start;
    public long Since=>last.HasValue?(long)Stopwatch.GetElapsedTime(start).TotalMilliseconds:-1;
    public string Notice {get;private set;}="先敲第一拍。白点进黄框时，敲下一拍。";
    public void Break()
    {
        last=null;
        Notice="接着敲。下一拍重新定速。";
    }

    // 跟随玩家按下的第一拍。只在通关后保存节拍成绩，错音仅清空当前一轮的判定。
    public void Strike(int step,long elapsed,bool right)
    {
        if(!right)
        {
            int begin=step/4*4;
            Array.Clear(onBeat,begin,4);
            last=null;
            Notice="敲错了，从这轮第一拍再来。";
            return;
        }
        if(step==0 || !last.HasValue) Notice="跟着白点，在黄框里敲下一拍。";
        else
        {
            long diff=elapsed-last.Value-Interval;
            onBeat[step]=Math.Abs(diff)<=Window;
            Notice=onBeat[step]?"合拍":diff<0?"快了，稍等一下。":"慢了，下次早点敲。";
        }
        last=elapsed;
        start=Stopwatch.GetTimestamp();
    }
}

internal sealed class BeatLane : FrameworkElement
{
    readonly Cadence roll;
    readonly DispatcherTimer tick=new(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(22)};
    public bool Running=>tick.IsEnabled;
    public BeatLane(Cadence game)
    {
        roll=game;
        IsVisibleChanged+=(_,_)=>Schedule();
        Loaded+=(_,_)=>Schedule();
        Unloaded+=(_,_)=>tick.Stop();
        tick.Tick+=(_,_)=>{
            InvalidateVisual();
            if(!IsVisible || roll.Since<0 || roll.Since>=roll.Interval*2) tick.Stop();
        };
    }

    void Schedule()
    {
        if(!IsLoaded || !IsVisible || roll.Since<0 || roll.Since>=roll.Interval*2) tick.Stop();
        else tick.Start();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<64) return;
        var d=new Drawing(dc);
        double width=ActualWidth, usable=width-40;
        double center=width/2, y=ActualHeight/2;
        d.Box(0,0,width,ActualHeight,"#123F4B",10);
        d.Box(20,y-2,usable,4,"#7DB7B3",2);
        for(int i=1;i<20;i++)
            d.Line(20+i*usable/20,y-4,20+i*usable/20,y+4,"#AAE1D1",1);
        double radius=usable*roll.Window/(2*roll.Interval);
        d.Box(center-radius,5,radius*2,ActualHeight-10,"#6DF8D16D",6,"#FFDC8C",2);
        d.Line(center,6,center,ActualHeight-6,"#F9D889",2);
        double phase=Math.Clamp(roll.Since/(double)roll.Interval/2,0,1);
        double x=20+usable*phase;
        d.Dot(x,y,12,"#50F7FFF7");
        d.Dot(x,y,8,"#FCFFEE",Drawing.Navy,1.4);
    }
}

public sealed partial class HarborPanel
{
    Cadence? beats;
    SprintResult? lastSprint;
    string? missedRun;
    string? correction;
    int preferredRate;
    void Conductor(UniformGrid grid,Board game)
    {
        if(pet.Current is not {Paused:false} run) return;
        var owner=(Border)grid.Parent;
        if(game.Kind=="beats")
        {
            if(beats==null || beats.Key!=run.Key) beats=new Cadence(run.Key,preferredRate);
            var rhythm=beats;
            var labels=new[]{"咚","哒","嗒","叮"};
            var notes=new UniformGrid {Columns=4,Margin=new Thickness(-3,0,-3,0)};
            for(int i=0;i<4;i++)
            {
                bool next=i==game.Progress%4;
                bool done=i<game.Progress%4;
                var word=Text(Plus && game.Progress>=4 && !done?"？":(done?"✓  ":"")+labels[game.Path[i]],16,next?"White":"Ink",true,5,5);
                word.TextAlignment=TextAlignment.Center;
                var box=new Border{CornerRadius=new CornerRadius(6),Child=word,Margin=new Thickness(3,0,3,0)};
                box.SetResourceReference(Border.BackgroundProperty,next?"ActionFill":done?"Frost":"CanvasFill");
                notes.Children.Add(box);
            }
            FrameworkElement pace;
            if(game.Progress==0)
            {
                var taps=new WrapPanel();
                taps.Children.Add(Text("拍/分  ",12));
                for(int k=0;k<Cadence.Rates.Length;k++)
                {
                    int value=k;
                    var change=Filter(Cadence.Rates[k].ToString(),k==preferredRate,()=>
                    {
                        preferredRate=value;
                        beats=new Cadence(run.Key,preferredRate);
                        Refresh(true);
                    },"drum.rate."+k);
                    change.ToolTip=$"每分钟 {Cadence.Rates[k]} 拍";
                    taps.Children.Add(change);
                }
                pace=taps;
            }
            else pace=Text($"第 {game.Progress/4+1} 轮  ·  {rhythm.Tempo} 拍/分  ·  合拍 {rhythm.Score}/7",13,"Ink",true);
            var beatRow=new Pair(notes,pace,151,10){MinHeight=37};
            owner.Padding=new Thickness(10,8,10,8);
            var meter=new BeatLane(rhythm){Height=32,Margin=new Thickness(0,5,0,3)};
            Name(meter,"节拍判定区。白点进入黄框时敲下一拍。","drum.lane");
            var status=Text(rhythm.Notice,13,"Hint");
            Name(status,rhythm.Notice,"drum.notice");
            int before=list.Children.IndexOf(owner)-1;
            if(before>=0 && Parts<TextBlock>(list.Children[before]).Any(t=>t.Text.StartsWith("四拍")))
                list.Children.RemoveAt(before);
            list.Children.Insert(list.Children.IndexOf(owner),Paper(Stack(beatRow,meter,new Pair(status,KeySwitch())),11));
        }
        int stamp=generation;
        if(game.Kind=="puzzle")
        {
            owner.Child=null;
            var surface=new GameSurface(grid,(a,b)=>a!=b,(a,b)=>
            {
                if(stamp!=generation || pet.Current?.Key!=run.Key || pet.Current.Paused || pet.Game!=game) return;
                if(game.Selected>=0 && game.Selected!=a) pet.Tap(game.Selected);
                if(pet.Game?.Selected==-1 && pet.Current?.Key==run.Key) pet.Tap(a);
                if(pet.Game?.Selected==a && pet.Current?.Key==run.Key) TimedPress(b);
                else Refresh(true);
            });
            Name(surface,"拖动或依次点击两块拼图，交换位置。","puzzle.drag");
            owner.Child=surface;
        }
        else if(game.Kind=="sky" && game.Progress>0)
        {
            owner.Child=null;
            var overlay=new Grid();
            overlay.Children.Add(grid);
            overlay.Children.Add(new StarLine(Parts<ArcadeArt>(grid).ToArray(),Parts<TextBlock>(grid).ToArray(),game.Path.Take(game.Progress).Select(value=>Array.IndexOf(game.Tiles,value)).ToArray()){IsHitTestVisible=false});
            owner.Child=overlay;
        }
        BoardKeys(grid,TimedPress);
    }

    void TimedPress(int slot)
    {
        pet.Pulse();
        if(pet.Game is not { } board || pet.Current is not {Paused:false} before || (uint)slot>=board.Tiles.Length) return;
        if(board.Kind is "shelf" or "sky" && board.Path.Take(board.Progress).Contains(board.Tiles[slot])) return;
        var projected=Arcade.Tap(board,slot);
        missedRun=before.Key;
        correction=projected.Slips==board.Slips?null:board.Kind switch
        {
            "shelf"=>Plus?$"排错了，重排 {(char)('A'+projected.Progress/3)} 架。":$"放错了，从 A{projected.Progress+1:00} 接着排。",
            "sky"=>"连错了。看一遍航线，再从起点出发。",
            "palette"=>$"选错了，重新配第 {projected.Progress/3+1} 组。",
            _=>null
        };
        if(board.Kind=="beats")Ping(6+board.Tiles[slot]);
        if(board.Kind=="beats" && beats?.Key==before.Key) beats.Strike(board.Progress,before.Elapsed,projected.Progress>board.Progress);
        pet.Tap(slot);
        if(projected.Won && pet.Game==null && pet.Last("play") is { } receipt && receipt.Key==before.Key)
        {
            using var check=LifeDb(pet).CreateCommand();
            check.CommandText="SELECT count(*) FROM activities WHERE id=$id AND kind='play' AND status='completed'";
            Value(check,"$id",before.Key);
            if(Convert.ToInt64(check.ExecuteScalar())==1)
            {
                bool musical=board.Kind=="beats" && beats?.Key==before.Key;
                lastSprint=new SprintResult(before.Key,board.Kind,Math.Clamp((int)before.Elapsed,1,60000),board.Slips,
                    musical?beats!.Tempo:0,musical?beats!.Score:0,receipt.Detail,Plus);
                book.RecordSprint(lastSprint);
            }
        }
        if(page==15) Refresh(pet.Game!=null);
    }

    bool ResultCard(UIElement original)
    {
        if(lastSprint is not { } result || pet.Last("play") is not { } receipt || receipt.Key!=result.Key ||
            !Parts<TextBlock>(original).Any(t=>t.Text==receipt.Title)) return false;
        var icon=new ArcadeArt(result.Game){Width=90,Height=60,Margin=new Thickness(0,0,14,0)};
        var line=new DockPanel();
        line.Children.Add(icon);
        var rhythm=result.Plus?book.Tides.Encore:book.Tides.Rhythm;
        var times=result.Plus?book.Tides.Overtime:book.Tides.Races;
        string detail=result.Game=="beats"?
            $"每分钟 {result.Rate} 拍　合拍 {result.OnTime}/7　最好 {rhythm.GetValueOrDefault(result.Rate)}/7":
            $"用时 {result.Millis/1000.0:0.00} 秒　最好 {times[result.Game]/1000.0:0.00} 秒";
        string slips=result.Game=="puzzle"?"":$"　失误 {result.Errors}";
        line.Children.Add(Stack(Text((result.Plus?"进阶　":"")+receipt.Title,15,"Ink",true),Text(detail+slips,13,"Mint",true,3),Text(result.Detail,13,"Hint",false,3)));
        var again=Cmd("再来一局",()=>
        {
            if(pet.Current!=null)return;
            book.SetFestival(result.Plus);
            pet.Play(result.Game);
        },true,"timed.retry");
        again.IsEnabled=pet.Current==null;
        list.Children.Insert(0,Paper(new Pair(line,again,298)));
        return true;
    }
}
