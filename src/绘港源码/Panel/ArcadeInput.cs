using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace PetNest.Harbor;

// 只在当前棋盘内接管左键拖动。无系统拖放、剪贴板或全局按键钩子；放到空白区、失焦或换页都撤销。
internal sealed class GameSurface : Grid
{
    readonly Button[] cells;
    readonly Func<int,int,bool> accepts;
    readonly Action<int,int> move;
    readonly LiftInk ink;
    readonly string[]? stacks;
    readonly Landing[]? cargo;
    int from=-1,to=-1;
    Point first;
    bool dragging;
    public bool Dragging=>dragging;
    public int Target=>to;

    public GameSurface(UniformGrid tiles,Func<int,int,bool> legal,Action<int,int> drop,string[]? piles=null,Landing[]? boxes=null)
    {
        cells=tiles.Children.OfType<Button>().ToArray();
        stacks=piles;
        cargo=boxes;
        accepts=legal;
        move=drop;
        Children.Add(tiles);
        ink=new LiftInk(this){IsHitTestVisible=false};
        Children.Add(ink);
        ClipToBounds=true;
        Unloaded+=(_,_)=>Cancel();
        Focusable=false;
    }

    Rect Bounds(int k)=>new(cells[k].TranslatePoint(new Point(),this),cells[k].RenderSize);
    int At(Point p)=>Array.FindIndex(cells,b=>b.IsEnabled && new Rect(b.TranslatePoint(new Point(),this),b.RenderSize).Contains(p));
    internal Point Center(int k)
    {
        var r=Bounds(k);
        return new Point(r.X+r.Width/2,r.Y+r.Height/2);
    }

    internal bool Begin(Point p)
    {
        if(from>=0) Cancel();
        from=At(p);
        if(from<0) return false;
        first=p;
        return true;
    }

    internal void Drift(Point p)
    {
        if(from<0) return;
        if(!dragging)
        {
            if(Math.Abs(p.X-first.X)<SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(p.Y-first.Y)<SystemParameters.MinimumVerticalDragDistance) return;
            if(stacks!=null && stacks[from].Length==0) {Cancel();return;}
            dragging=true;
            if(cargo!=null) cargo[from].Carry(true);
            else cells[from].Opacity=0.48;
        }
        to=At(p);
        ink.Here=p;
        ink.InvalidateVisual();
    }

    internal void Release(Point p)
    {
        if(from<0) return;
        Drift(p);
        if(from<0) return;
        int a=from,b=At(p);
        bool lifted=dragging;
        Cancel();
        if(lifted)
        {
            if(a!=b && b>=0 && accepts(a,b)) move(a,b);
        }
        else if(a==b && cells[a].IsEnabled)
            cells[a].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    internal void Cancel()
    {
        if(from>=0 && dragging)
        {
            if(cargo!=null) cargo[from].Carry(false);
            else cells[from].ClearValue(OpacityProperty);
        }
        from=to=-1;
        dragging=false;
        if(IsMouseCaptured) ReleaseMouseCapture();
        ink.InvalidateVisual();
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if(e.Handled || Keyboard.Modifiers!=ModifierKeys.None || !Begin(e.GetPosition(this))) return;
        cells[from].Focus();
        if(!CaptureMouse()) { Cancel();return; }
        e.Handled=true;
    }

    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if(from<0) return;
        if(e.LeftButton!=MouseButtonState.Pressed) {Cancel();return;}
        Drift(e.GetPosition(this));
        e.Handled=true;
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if(from<0) return;
        e.Handled=true;
        Release(e.GetPosition(this));
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if(!IsMouseCaptured && from>=0) Cancel();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if(e.Key==Key.Escape && from>=0) {Cancel();e.Handled=true;}
        base.OnPreviewKeyDown(e);
    }

    sealed class LiftInk(GameSurface parent) : FrameworkElement
    {
        internal Point Here;
        protected override void OnRender(DrawingContext dc)
        {
            if(!parent.dragging) return;
            int a=parent.from,b=parent.to;
            var d=new Drawing(dc);
            if(b>=0 && a!=b)
            {
                var r=parent.Bounds(b);
                bool ok=parent.accepts(a,b);
                d.Box(r.X+1.5,r.Y+1.5,Math.Max(0,r.Width-3),Math.Max(0,r.Height-3),ok?"#3329C6A1":"#44DE7148",9,ok?"#089875":"#D25731",3);
            }
            if(parent.stacks!=null)
            {
                d.Line(Here.X,0,Here.X,Here.Y,Drawing.Navy,2.4);
                d.Box(Here.X-8,Here.Y-25,16,10,Drawing.Orange,3,Drawing.Navy);
                d.Under(Here.X,Here.Y,0.93,()=>d.Crate(parent.stacks[a][^1]-'A'));
            }
            else
            {
                double w=Math.Min(164,parent.cells[a].ActualWidth);
                var rect=new Rect(Here.X-w*.5,Here.Y-27,w,54);
                dc.DrawRoundedRectangle(Drawing.B(Drawing.Cream),new Pen(Drawing.B("#F6B75F"),3),rect,8,8);
                if(parent.cells[a].Content is Visual goods) dc.DrawRectangle(new VisualBrush(goods),null,rect);
            }
        }
    }
}

internal sealed class StarLine(ArcadeArt[] stars,TextBlock[] letters,int[] path) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        var d=new Drawing(dc);
        if(stars.Length!=9 || path.Any(x=>x<0 || x>=stars.Length)) return;
        Point Center(int i)=>stars[i].TranslatePoint(new Point(stars[i].ActualWidth/2,stars[i].ActualHeight/2),this);
        Geometry clip=new RectangleGeometry(new Rect(RenderSize));
        foreach(var t in letters)
        {
            var rect=new Rect(t.TranslatePoint(new Point(),this),t.RenderSize);
            rect.Inflate(2,1);
            clip=new CombinedGeometry(GeometryCombineMode.Exclude,clip,new RectangleGeometry(rect,4,4));
        }
        for(int i=0;i<9;i++)
            if(!path.Contains(i)) clip=new CombinedGeometry(GeometryCombineMode.Exclude,clip,new EllipseGeometry(Center(i),19,19));
        dc.PushClip(clip);
        for(int i=1;i<path.Length;i++)
        {
            var a=Center(path[i-1]);var b=Center(path[i]);
            d.Line(a.X,a.Y,b.X,b.Y,"#85215A75",5);
            d.Line(a.X,a.Y,b.X,b.Y,"#FFF0B5",2);
        }
        dc.Pop();
        for(int i=0;i<path.Length;i++)
        {
            var p=Center(path[i]);
            d.Dot(p.X,p.Y,12,i==path.Length-1?"#F4AD51":"#FFF0B5",Drawing.Navy,1.8);
            d.Caption(p.X,p.Y,(i+1).ToString(),12,Drawing.Navy);
        }
    }
}

public sealed partial class HarborPanel
{
    Func<Key,bool>? playKey;
    internal static int Slot(Key key)=>key switch
    {
        >=Key.D1 and <=Key.D9=>key-Key.D1,
        >=Key.NumPad1 and <=Key.NumPad9=>key-Key.NumPad1,
        _=>-1
    };

    void PlayingKeys(object? sender,KeyEventArgs e)
    {
        if(e.Handled || e.IsRepeat || playKey==null || page is not (14 or 15) || !host.IsActive ||
            nav.SelectedIndex!=page || Keyboard.Modifiers!=ModifierKeys.None || Mouse.Captured is GameSurface ||
            Keyboard.FocusedElement is TextBoxBase or PasswordBox or ComboBox ||
            guides.TryGetValue(host,out var guide) && guide.VisibleGuide) return;
        e.Handled=playKey(e.Key);
    }

    void BoardKeys(UniformGrid board,Action<int> choose)
    {
        playKey=key=>
        {
            int i=Slot(key);
            if(i<0 || i>=board.Children.Count || !board.IsVisible) return false;
            if(board.Children[i].IsEnabled) choose(i);
            return true;
        };
    }
}
