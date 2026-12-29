using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Reflection;

namespace Harbor.Check;

internal sealed partial class Screen
{
    int measuredControls, geometryHits, guideLandings, guidedVisual;
    readonly List<string> visualStats = [];

    void Settle(int width = 916, int height = 694)
    {
        Arrange(width, height);
        typeof(PetNest.Harbor.HarborPanel).GetMethod("ApplyLanding", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, [panel]);
        Arrange(width, height);
    }

    static bool VisibleIn(FrameworkElement item, FrameworkElement root)
    {
        for (DependencyObject? node = item; node != root; node = VisualTreeHelper.GetParent(node))
        {
            if (node == null || node is UIElement { Visibility: not Visibility.Visible } or UIElement { Opacity: 0 }) return false;
        }
        return true;
    }

    bool InView(FrameworkElement control)
    {
        if (!VisibleIn(control, shell) || control.ActualHeight <= 1 || control.ActualWidth <= 1) return false;
        if (!body.IsAncestorOf(control)) return true;
        var rect = BoundsOf(control);
        double top = Viewport.VerticalOffset, bottom = top + Viewport.ViewportHeight;
        return rect.Top < bottom && rect.Bottom > top &&
            (Math.Min(bottom, rect.Bottom) - Math.Max(top, rect.Top)) >= Math.Min(rect.Height, Viewport.ViewportHeight - 20) - 3;
    }

    static bool HitAt(FrameworkElement item, FrameworkElement root)
    {
        var center = item.TransformToAncestor(root).Transform(new Point(item.ActualWidth * .5, item.ActualHeight * .5));
        DependencyObject? hit = null;
        VisualTreeHelper.HitTest(root, node => node is UIElement { IsHitTestVisible: false } or UIElement { Visibility: not Visibility.Visible }
                ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue,
            result => { hit = result.VisualHit; return HitTestResultBehavior.Stop; }, new PointHitTestParameters(center));
        return hit != null && (hit == item || item.IsAncestorOf(hit));
    }

    void HitGeometry(string label, int width, int height)
    {
        var rows = new List<FrameworkElement> { body, Find<WrapPanel>("SubPages"), Find<Panel>("Composer") };
        int all = 0, enabled = 0, missed = 0;
        foreach (var root in rows)
        {
            if (!VisibleIn(root, shell)) continue;
            foreach (var item in All<FrameworkElement>(root).Where(x => x is System.Windows.Controls.Button or TextBox or CheckBox or ComboBox or DatePicker or Slider or PasswordBox))
            {
                if (!VisibleIn(item, root) || item.TemplatedParent != null || item.ActualWidth <= 1 || item.ActualHeight <= 1) continue;
                all++;
                var name = Id(item).Length > 0 ? Id(item) : item is Button b ? Caption(b) : ElementName(item);
                var bounds = item.TransformToAncestor(root).TransformBounds(new Rect(item.RenderSize));
                if (bounds.Left < -2 || bounds.Right > root.ActualWidth + 2)
                    layoutProblems.Add($"{label} {width}×{height} overflow {item.GetType().Name} {name} {bounds.Left:F0}..{bounds.Right:F0} / {root.ActualWidth:F0}");
                if (!item.IsEnabled || !item.IsHitTestVisible) continue;
                enabled++;
                if (!HitAt(item, root))
                {
                    ++missed;
                    layoutProblems.Add($"{label} {width}×{height} overlapped {item.GetType().Name} {name}");
                }
            }
        }
        measuredControls += all;
        geometryHits += enabled - missed;
        visualStats.Add($"{label}\t{nav.SelectedIndex}\t{width}×{height}\t{prefs.DarkMode}\t{all}\t{enabled}\t{missed}");
    }

    void Landing(string scene, string id, FrameworkElement target)
    {
        Settle();
        guideLandings++;
        bool ok = InView(target);
        if (ok) guidedVisual++;
        else layoutProblems.Add($"{scene} {id} landing {Id(target)} not in view offset={Viewport.VerticalOffset:F0} height={Viewport.ViewportHeight:F0}");
    }

    void GeometryReport()
    {
        string heading = "状态\t页号\t尺寸\t深色\t控件总量\t可点\t中心遮挡";
        File.WriteAllLines(Path.Combine(folder, "control-audit.tsv"), visualStats.Prepend(heading), new UTF8Encoding(true));
        Console.WriteLine($"SURFACE scenes={visualStats.Count} controls={measuredControls} centers={geometryHits} landings={guidedVisual}/{guideLandings}");
        Require(guideLandings > 0 && measuredControls >= 100 && geometryHits >= 100, "visual coverage");
    }
}
