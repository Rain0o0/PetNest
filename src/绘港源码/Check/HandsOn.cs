using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void HandsOn()
    {
        Go(15);Hit("arcade.cargo");
        GameSurface Lift()
        {
            Arrange(925,724);
            return All<GameSurface>(body).Single();
        }
        void Drag(int a,int b,string? capture=null)
        {
            var surface=Lift();
            Require(surface.Begin(surface.Center(a)),"pickup");
            var p=surface.Center(b);
            surface.Drift(p);
            Require(surface.Dragging && surface.Target==b,"motion");
            if(capture!=null) Picture(capture,925,724);
            surface.Release(p);
            Require(!surface.Dragging && surface.Target==-1,"capture survived");
        }
        var box=Lift();
        Require(box.Begin(box.Center(3)),"test drag");
        box.Drift(box.Center(2)); box.Cancel();
        Require(!box.Dragging && !Button("cargo.undo").IsEnabled,"undo differs on cancel");
        Drag(3,0,"full-pier");
        Require(!Button("cargo.undo").IsEnabled,"moved to full stack");
        Drag(3,2,"cargo-drag");Require(Button("cargo.undo").IsEnabled,"move did nothing");
        Hit("cargo.undo");
        Drag(3,2);Drag(3,1);
        Require(Has("cargo.next"),"finish in 2");
        Hit("arcade.back");
        Go(12);Hit("route.park");Hit("ticket.go");Advance(4*60);Refresh();Require(pet.Trip==null && pet.Album().Count==1,"trip");
        Go(15);
        int swaps=0;
        Hit("timed.puzzle");Refresh();
        var g=pet.Game!;
        int a=Enumerable.Range(0,9).First(k=>g.Tiles[k]!=(k+2)%9 || g.Tiles[(k+2)%9]!=k);
        int other=(a+1)%9;
        Hit("time."+other);
        int[] before=pet.Game!.Tiles.ToArray();
        clock.Skip(TimeSpan.FromMilliseconds(550));
        Drag(a,(a+2)%9,"photo-drag");swaps++;
        (before[a],before[(a+2)%9])=(before[(a+2)%9],before[a]);
        Require(pet.Game!.Tiles.SequenceEqual(before) && pet.Game!.Selected==-1,"stale selection");
        while(pet.Game is { } p)
        {
            int n=Enumerable.Range(0,9).First(i=>p.Tiles[i]!=i);
            clock.Skip(TimeSpan.FromMilliseconds(550));
            Drag(n,Array.IndexOf(p.Tiles,n));
            Require(++swaps<=12,"drag loop");
        }
        Refresh();
        Require(Has("timed.retry"),"missing retry");
        Picture("time-slip",930,752);
        var memory=HarborPanel.Ledger(panel);
        Require(memory.Tides.Races["puzzle"]==swaps*550,"bad time");
        Hit("timed.retry");Refresh();
        Require(pet.Game?.Kind=="puzzle","retry lost track");
        Click(Find<System.Windows.Controls.Button>("CancelRun"));Refresh();
        Require(!Has("timed.retry") && memory.Tides.Races["puzzle"]==swaps*550,"skipped result counted");
        foreach(var trial in new[]{"palette","sky","shelf"})
        {
            Hit("timed."+trial);Refresh();
            while(pet.Game is { } h)
            {
                clock.Skip(TimeSpan.FromMilliseconds(675));
                Hit("time."+Array.IndexOf(h.Tiles,h.Path[h.Progress]));
                if(h.Progress==3 && trial=="sky") Picture("stars",925,720);
            }
            Refresh();
            Require(Has("timed.retry"),trial);
        }
        foreach(int level in Enumerable.Range(0,3))
        {
            Hit("timed.beats");Refresh();
            Hit("drum.rate."+level);
            int scale=60000/Cadence.Rates[level];
            var initial=pet.Game!;
            Hit("time."+Array.FindIndex(initial.Tiles,x=>x!=initial.Path[0]));
            Require(pet.Game!.Slips==1 && pet.Game.Progress==0,"slip");
            for(int i=0;i<8;i++)
            {
                clock.Skip(TimeSpan.FromMilliseconds(scale));
                var now=pet.Game!;
                Hit("time."+Array.IndexOf(now.Tiles,now.Path[now.Progress]));
                if(i==3 && level==1)
                {
                    Require(Content.Contains("合拍 3/7"),"meter");
                    Picture("beat",938,754);
                    Picture("beat-small",695,560);
                }
            }
            Refresh();
            Require(memory.Tides.Rhythm[Cadence.Rates[level]]==7 && Content.Contains("合拍 7/7"),"rhythm record");
            if(level==2) Picture("cadence",926,761);
        }
        var read=new Notebook(folder,false);
        Require(read.Tides.Races.Count==5 && read.Tides.Rhythm.Count==3 && read.Tides.Rhythm.Values.All(n=>n==7) && read.Warning==null,"restored times");
        foreach(int rate in Enumerable.Range(0,3))
        {
            var r=new Cadence("tempo",rate);
            r.Strike(0,0,true);
            r.Strike(1,r.Interval-r.Window,true);
            r.Strike(2,r.Interval*2,true);
            r.Strike(3,r.Interval*3+r.Window+1,true);
            Require(r.Score==2,"inclusive limits");
            r.Strike(3,r.Interval*4,false);
            Require(r.Score==0,"reset");
            r.Strike(0,6000,true);
            r.Break();
            r.Strike(1,6000+r.Interval,true);
            Require(r.Score==0,"crossed pause");
        }
        Require(pet.Stickers().Count==5,"stickers");
        Console.WriteLine($"PASS drag: cancel/full/land/undo/finish; {swaps} photo drags. 5 timed bests, 3 tempos 7/7, 5 stickers, replay+skip, signed scores reopened.");
        CheckHidden();
    }

    internal static int NativeKeys(string folder)
    {
        var app=PreviewApplication();
        var settings=new Settings{Top=false,SkinKey="builtin",GuideDone=true};
        using var data=new Store(":memory:");
        var clock=new Clock();
        var pet=new Companion(Handbook.Load(),data,clock);
        var owner=new PetWindow(pet,settings,null){ShowInTaskbar=false,ShowActivated=false};
        app.MainWindow=owner;
        void Set(string key,object value)=>typeof(App).GetField(key,Private)!.SetValue(app,value);
        Set("demo",true);Set("avatar",owner);Set("pet",pet);Set("prefs",settings);Set("profile",folder);Set("store",data);
        var host=new Studio(pet,owner,settings,true,()=>{},folder){ShowInTaskbar=false};
        InputMethod.SetIsInputMethodEnabled(host,false);
        Set("studio",host);
        var list=(StackPanel)host.FindName("ContentList");
        static void Drain()=>Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        void Hit(string key)
        {
            var b=All<Button>(list).Single(b=>Id(b)==key);
            b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Drain();
        }
        void Press(Key key,bool handle=true)
        {
            var ev=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(host),Environment.TickCount,key)
                { RoutedEvent=Keyboard.PreviewKeyDownEvent };
            host.RaiseEvent(ev);
            Drain();
            Require(ev.Handled==handle,"key "+key+" should be "+handle);
        }
        try
        {
            owner.Show();host.Show();host.Activate();Drain();
            HarborPanel.Navigate(host,15);Drain();
            Hit("arcade.cargo");
            Press(Key.D4);Press(Key.D3);Press(Key.NumPad4);Press(Key.D2);
            Require(All<Button>(list).Any(b=>Id(b)=="cargo.next"),"cargo key");
            Hit("arcade.back");
            Hit("arcade.pilot");
            int steps=0;
            for(int i=0;i<6;i++)
            {
                var control=HarborPanel.Trial(i);
                if(i>=4){Press(Key.E);Press(Key.Z);}
                while(!control.Won)
                {
                    int move=control.Hint().Cell;
                    int delta=move-control.Boat;
                    var key=delta==0?Key.E:delta==-1?Key.A:delta==1?Key.D:delta<0?Key.W:Key.S;
                    Press(key);
                    control.Move(move);
                    Require(++steps<130,"cannot finish");
                }
                Require(All<Button>(list).Any(b=>Id(b)=="pilot.next"),"keyboard navigation");
                if(i<5) Hit("pilot.next");
            }
            CaptureClient(host,Path.Combine(folder,"keys.png"));
            Hit("pilot.back");Press(Key.W,false);
            Hit("timed.beats");
            BeatLane? end=null;
            for(int i=0;i<8;i++)
            {
                var current=pet.Game!;
                clock.Skip(TimeSpan.FromMilliseconds(600));
                int slot=Array.IndexOf(current.Tiles,current.Path[current.Progress]);
                Press(Key.D1+slot);
                if(i==2)
                {
                    end=All<BeatLane>(list).Single();
                    Require(end.Running,"beat clock");
                    CaptureClient(host,Path.Combine(folder,"pulse.png"));
                }
            }
            Require(end!=null && !end.Running && pet.Game==null && HarborPanel.Ledger(host).Tides.Rhythm[100]==7,"beat timer survived");
            HarborPanel.Navigate(host,5);Drain();Press(Key.D1,false);Press(Key.A,false);
            Console.WriteLine($"PASS routed keys: cargo 1–4, pilot 6 charts/{steps} moves WASD+E+Z, beat 7/7 and timer released, chat unaffected");
        }
        finally
        {
            host.Exit();owner.Close();Drain();
            Require(new WindowInteropHelper(host).Handle==IntPtr.Zero && new WindowInteropHelper(owner).Handle==IntPtr.Zero,"window survived");
            app.Shutdown();
        }
        return 0;
    }
}
