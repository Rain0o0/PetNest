using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace PetNest.Harbor;

internal sealed class ReelWater: FrameworkElement
{
    readonly Angler game;
    readonly DispatcherTimer frames=new(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(20)};
    readonly Stopwatch watch=new();
    readonly Action finish;
    bool keys,pointer,reported;
    Window? host;
    DrawingGroup? scenery;
    int light;
    public Angler Game => game;
    public bool Running=>frames.IsEnabled;
    internal Action<string>? ButtonChanged;
    internal string ActionName=>game.Phase switch {ReelPhase.Ready=>"下竿",ReelPhase.Playing=>"暂停",_=>"继续"};
    ReelPhase lastAction;
    void SyncAction()
    {
        if(lastAction==game.Phase || game.Finished) return;
        lastAction=game.Phase;
        ButtonChanged?.Invoke(ActionName);
    }
    internal void Toggle()
    {
        if(game.Phase==ReelPhase.Playing) {Pause();return;}
        if(game.Finished || !IsVisible || host?.IsActive!=true) return;
        BringIntoView();
        if(!Focus()) return;
        game.Cast();
        Hold();
    }
    public ReelWater(Angler model,int hour,Action onFinish)
    {
        game=model;finish=onFinish;light=hour;
        Focusable=true;Cursor=Cursors.Hand;Height=266;
        frames.Tick+=Play;
        Loaded+=(_,_)=>{
            host=Window.GetWindow(this);
            if(host!=null) host.Deactivated+=Away;
        };
        Unloaded+=(_,_)=>{
            Pause();
            if(host!=null) host.Deactivated-=Away;
            host=null;
        };
        IsVisibleChanged+=(_,_)=>{if(!IsVisible) Pause();};
    }
    internal void Sun(int hour)
    {
        if(hour==light) return;
        light=hour;scenery=null;InvalidateVisual();
    }
    void Away(object? sender,EventArgs args)=>Pause();
    public void Pause()
    {
        keys=pointer=false;
        if(IsMouseCaptured) ReleaseMouseCapture();
        frames.Stop();watch.Reset();game.Pause();SyncAction();InvalidateVisual();
    }

    void Hold()
    {
        if(game.Finished || !IsVisible || host?.IsActive!=true) return;
        game.Hold(pointer || keys);
        SyncAction();
        if(game.Phase==ReelPhase.Playing && !frames.IsEnabled){watch.Restart();frames.Start();}
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        pointer=CaptureMouse();
        Hold();
        e.Handled=true;
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        pointer=false;
        if(IsMouseCaptured) ReleaseMouseCapture();
        Hold();
        e.Handled=true;
    }
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if(pointer) Pause();
    }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if(e.Key==Key.Escape){Pause();e.Handled=true;}
        if(e.Key!=Key.Space) return;
        e.Handled=true;
        if(!e.IsRepeat){keys=true;Hold();}
    }
    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        if(e.Key==Key.Space){keys=false;Hold();e.Handled=true;}
    }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if(!pointer) Pause();
    }

    void Play(object? sender,EventArgs args)
    {
        if(!IsVisible || host?.IsActive!=true || !IsKeyboardFocusWithin && !IsMouseCaptured || !IntersectsView())
        {
            Pause();
            return;
        }
        double delta=watch.Elapsed.TotalSeconds;
        watch.Restart();
        Frame(delta);
    }
    bool IntersectsView()
    {
        for(var n=VisualTreeHelper.GetParent(this);n!=null;n=VisualTreeHelper.GetParent(n))
            if(n is ScrollContentPresenter view)
            {
                var area=TransformToAncestor(view).TransformBounds(new Rect(RenderSize));
                return Rect.Intersect(area,new Rect(view.RenderSize)).Height>=area.Height*0.55;
            }
        return true;
    }

    internal void Frame(double seconds)
    {
        game.Tick(seconds);
        SyncAction();
        if(game.Phase!=ReelPhase.Playing) Pause();
        InvalidateVisual();
        if(!game.Finished || reported) return;
        reported=true;
        finish();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        scenery=null;
    }

    void Backdrop(DrawingContext dc)
    {
        var d=new Drawing(dc);
        bool night=PetNest.Tides.Daylight.Night(light);
        int zone=game.Id/3;
        double w=ActualWidth,h=ActualHeight;
        string sky=night?"#224461":zone switch{0=>"#78D1CB",1=>"#4BBBAF",_=>"#4D8AB1"};
        string floor=zone switch{0=>"#11546D",1=>"#154C56",_=>"#182B4B"};
        dc.DrawRectangle(Drawing.Fade(sky,floor),null,new Rect(RenderSize));
        for(double x=-30;x<w+100;x+=133)
        {
            d.Under(x,-5,1,()=>d.Path("M0,0 L58,0 -50,278 -136,278 Z",night?"#0C84B1FA":"#16FFF5BF"));
            d.Oval(x,h+6,92,22+Math.Abs(x%25),zone==0?"#C99869":"#1D4052",Drawing.Navy);
        }
        for(int i=0;i<15;i++)
        {
            double x=i*93%(int)Math.Max(1,w);
            d.Line(x,5+i%4*3,x+21,5+i%4*3,"#779FEDE6",1.6);
        }
        for(double x=0;x<w+28;x+=49)
        {
            double scale=0.6+Math.Abs(Math.Sin(x))*0.64;
            if(zone==1 || x<=50 || x>w-65)
            {
                d.Under(x,h+3,scale,()=>{
                    d.Path("M-4,0 Q-15,-25 -4,-66 Q11,-19 2,-11 Q8,-51 24,-48 Q8,-30 12,1 Z",zone==2?"#8E83B9":"#63BC88","#215F61");
                    d.Path("M-4,0 Q-9,-31 -32,-33 Q-18,-16 -18,0 Z",zone==2?"#E593A4":"#85BF75","#215F61");
                });
            }
            d.Oval(x,h,32,10*scale,zone==0?"#EDC889":"#193B4B",Drawing.Navy);
        }
        d.Under(w-56,30,.76,()=>d.Symbol("buoy"));
        d.Box(0,0,w,38,"#AB0B3345");
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<124 || h<120) return;
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize),12,12));
        if(scenery==null)
        {
            scenery=new DrawingGroup();
            using(var layer=scenery.Open()) Backdrop(layer);
            scenery.Freeze();
        }
        dc.DrawDrawing(scenery);
        var d=new Drawing(dc);
        double scale=h-112;
        double y(double height)=>64+height*scale;
        double fishX=w*(0.76-0.49*game.Progress)+Math.Sin(game.Time*3)*9;
        double netY=y(game.Net),gap=game.Habit.Band*scale;
        double fishY=y(game.Fish);
        for(int i=0;i<12;i++)
        {
            double x=(147*i+79+8*Math.Sin(i+game.Time))%(w-4);
            double top=h-8-((i*73+game.Time*(13+i%7))%(h-49));
            d.Dot(Math.Abs(x),top,2.1+i%3,"#249DE5D5","#56ECFFFB",1);
        }
        string ribbon=game.InZone?"#4582EFAF":"#36FFFFFF";
        string line=game.Glow?"#FFE292":game.InZone?"#C2FFB2":"#B0FAFBFC";
        d.Box(9,netY-gap,w-18,2*gap,ribbon,9,line,2);
        for(int j=0;j<4;j++)
        {
            double cx=16+j*6;
            d.Line(cx,netY-gap+3,cx+17,netY+gap-3,line,1);
            d.Line(cx+17,netY-gap+3,cx,netY+gap-3,line,1);
        }
        d.Line(w-37,60,fishX+24,fishY,game.Taut?"#FFFFA1":"#AFFFE6BD",game.Down?2.4:1.4);
        if(game.Phase==ReelPhase.Playing)
        {
            d.Line(42,netY,w-24,netY,"#6DFFF3C3",1.1);
            for(int i=0;i<3;i++)
            {
                double x=w-26-i*15;
                d.Dot(x,netY,5.1,i<game.Poise?"#FFC863":"#335764","#FBF4CE",1.2);
                if(i==game.Poise && game.Centering>0)d.Dot(x,netY,5*Math.Min(1,game.Centering),"#FFDD85");
            }
        }
        d.Under(fishX,fishY,0.91,()=>d.Fish(game.Id));
        d.Dot(fishX+26,fishY+1,2.5,"#FFF1C4",Drawing.Navy,0.7);
        double meter=Math.Clamp(w*0.28,36,Math.Max(36,w-292));
        bool wide=w>=250;
        d.Caption(31,18,"收线",13,"#EDFFFE");
        if(wide)
        {
            d.Box(57,15,meter,8,"#476D78",4);
            if(game.Progress>0) d.Box(57,15,Math.Max(3,meter*game.Progress),8,"#9CF2CA",4);
        }
        var status=wide?meter+89:84;
        d.Caption(status,18,$"{Math.Floor(game.Progress*100)}%",13,"#F2FFFA");
        if(w-status>=207 && game.Phase==ReelPhase.Playing)
            d.Caption((w-62+status)/2,18,game.Direction,13,game.Taut?"#FFDD81":"#FFFFFF");
        if(w>186) d.Caption(w-36,18,$"{Math.Max(0,(int)Math.Ceiling(game.Habit.Limit-game.Time))} 秒",13,Drawing.Cream);
        double slack=w-120;
        string color=game.Taut?"#FF987E":"#FFD579";
        d.Box(0,h-34,w,34,"#E30C3343");
        d.Caption(31,h-18,"拉力",13,"#FFF8E6");
        d.Box(57,h-21,slack,8,"#476D78",4);
        if(game.Wear>0) d.Box(57,h-21,Math.Max(3,slack*Math.Min(1,game.Wear)),8,color,4);
        double mark=57+slack*Angler.Strain;
        d.Line(mark,h-24,mark,h-10,"#FFDE96",1.6);
        string tension=game.Taut && game.Down?"松手":$"{Math.Floor(Math.Min(1,game.Wear)*100)}%";
        d.Caption(w-31,h-18,tension,13,color);
        if(game.Phase!=ReelPhase.Playing)
        {
            double width=Math.Min(230,w-16);
            d.Box((w-width)/2,55,width,32,"#E9173F51",16,"#92FFFFE8");
            d.Caption(w/2,70,game.Direction,14,Drawing.Cream);
        }
        if(IsKeyboardFocusWithin) dc.DrawRoundedRectangle(null,new Pen(Drawing.B("#FFE297"),2),new Rect(1,1,w-2,h-2),11,11);
        dc.Pop();
    }
}
