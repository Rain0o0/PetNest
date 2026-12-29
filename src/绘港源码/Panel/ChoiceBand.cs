using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static void ChoiceRows(StackPanel list)
    {
        foreach (var row in list.Children.OfType<WrapPanel>().ToArray())
        {
            var options = row.Children.OfType<Button>().ToArray();
            if (row.Children.Count != options.Length || options.Length < 3 ||
                !options.Any(b => AutomationProperties.GetItemStatus(b) == "已选中") ||
                !options.Any(b => b.Background is SolidColorBrush { Color.A: 0 })) continue;
            int at = list.Children.IndexOf(row);
            list.Children.RemoveAt(at);
            list.Children.Insert(at, Band(row, "切换分类"));
        }
        foreach (var b in Parts<Button>(list))
        {
            if (b.Content is not string || b.Background is not SolidColorBrush { Color.A: 0 } ||
                b.Parent is not WrapPanel set || !set.Children.OfType<Button>().Any(x => AutomationProperties.GetItemStatus(x) == "已选中")) continue;
            b.Style = Chrome.Get("HarborButton");
            Secondary(b);
            b.FontWeight = FontWeights.Normal;
            b.MinHeight = Math.Max(29, b.MinHeight);
        }
    }

    static Border Band(Panel source, string label)
    {
        var row = new ChoiceBand();
        var items = source.Children.OfType<Button>().ToArray();
        source.Children.Clear();
        foreach (var item in items)
        {
            bool selected = AutomationProperties.GetItemStatus(item) == "已选中";
            item.Style = Chrome.Get("HarborButton");
            item.HorizontalAlignment = HorizontalAlignment.Stretch;
            item.HorizontalContentAlignment = HorizontalAlignment.Center;
            item.Margin = new Thickness(1);
            item.Padding = new Thickness(8, 4, 8, 4);
            item.FontSize = 13;
            item.MinHeight = 29;
            item.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
            if (selected) Primary(item);
            else
            {
                Secondary(item);
                item.SetResourceReference(Control.BorderBrushProperty, "ButtonSurface");
            }
            row.Children.Add(item);
        }
        var frame = new Border { Child = row, Padding = new Thickness(2), CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 10) };
        frame.SetResourceReference(Border.BackgroundProperty, "ButtonSurface");
        frame.SetResourceReference(Border.BorderBrushProperty, "ButtonLine");
        AutomationProperties.SetName(frame, label);
        return frame;
    }
}

// 同一组选择项按内容宽度均衡分行，短行不留空位。
internal sealed class ChoiceBand : Panel
{
    readonly List<(int offset, int count, double width, double height)> lines = [];

    protected override Size MeasureOverride(Size available)
    {
        lines.Clear();
        int n = Children.Count;
        if (n == 0) return default;
        foreach (UIElement child in Children) child.Measure(new Size(available.Width, double.PositiveInfinity));
        int groups = 1;
        while (true)
        {
            lines.Clear();
            for (int at = 0, left = groups; left > 0; left--)
            {
                int amount = (n - at + left - 1) / left;
                double w = 0, h = 0;
                for (int k = at; k < at + amount; k++)
                {
                    var size = Children[k].DesiredSize;
                    w += size.Width;
                    h = Math.Max(h, size.Height);
                }
                lines.Add((at, amount, w, h));
                at += amount;
            }
            if (groups == n || lines.All(l => l.width <= available.Width)) break;
            groups++;
        }
        return new Size(lines.Max(l => l.width), lines.Sum(l => l.height));
    }

    protected override Size ArrangeOverride(Size final)
    {
        double y = 0;
        foreach (var (offset, count, width, height) in lines)
        {
            double extra = (final.Width - width) / count;
            double x = 0;
            for (int k = offset; k < offset + count; k++)
            {
                double next = k + 1 == offset + count ? final.Width : x + Children[k].DesiredSize.Width + extra;
                Children[k].Arrange(new Rect(Math.Round(x), y, Math.Max(0, Math.Round(next) - Math.Round(x)), height));
                x = next;
            }
            y += height;
        }
        return final;
    }
}
