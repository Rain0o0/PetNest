using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace PetNest.Harbor;

internal sealed class Locator : Adorner
{
    readonly AdornerLayer layer;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };

    Locator(FrameworkElement target, AdornerLayer root) : base(target)
    {
        layer = root;
        Focusable = false;
        IsHitTestVisible = false;
        IsEnabled = false;
        timer.Tick += (_, _) => Remove();
        target.Unloaded += OnLeave;
    }

    internal static Locator? Attach(FrameworkElement target)
    {
        var root = AdornerLayer.GetAdornerLayer(target);
        if (root == null) return null;
        var marker = new Locator(target, root);
        root.Add(marker);
        marker.timer.Start();
        return marker;
    }

    void OnLeave(object sender, RoutedEventArgs e) => Remove();

    internal void Remove()
    {
        if (!timer.IsEnabled) return;
        timer.Stop();
        ((FrameworkElement)AdornedElement).Unloaded -= OnLeave;
        layer.Remove(this);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var element = (FrameworkElement)AdornedElement;
        double w = element.ActualWidth, h = element.ActualHeight;
        if (w <= 4 || h <= 4) return;
        var color = element.TryFindResource("Amber") as Brush ?? Brushes.DarkOrange;
        var panel = element.TryFindResource("Paper") as Brush ?? Brushes.White;
        var bounds = new Rect(1, 1, w - 2, h - 2);
        dc.DrawRoundedRectangle(null, new Pen(panel, 4), bounds, 7, 7);
        dc.DrawRoundedRectangle(null, new Pen(color, 2), bounds, 7, 7);
    }
}
