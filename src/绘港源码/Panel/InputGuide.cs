using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    // 先说明要选哪一层，再按需展开细节。只改变本段可见性，不刷新表单、提交草稿或打开选择器。
    static FrameworkElement InputGuide(Window host, StackPanel list, string id, string title, string summary,
        Button? action, string label, params (string Key, string Value)[] rows)
    {
        var view = resources.GetOrCreateValue(host);
        var block = new StackPanel();
        var heading = new WrapPanel();
        var headingText = Text(title, 15, "Ink", true);
        headingText.Margin = new Thickness(0, 0, 6, 0);
        heading.Children.Add(headingText);
        if (action != null) AutomationProperties.SetHelpText(action, summary);
        var about = Stack(heading, Text(summary, 13, "Hint", top: 3));
        block.Children.Add(IconRow(null, about, action, 201));
        if (rows.Length == 0) return block;

        var samples = new StackPanel();
        foreach (var (key, value) in rows)
        {
            if (samples.Children.Count != 0) samples.Children.Add(Rule(9));
            var example = Text(key, 13, "Ink", true);
            if (key.Contains('/') || key.Contains('_'))
                example.FontFamily = new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");
            samples.Children.Add(example);
            samples.Children.Add(Text(value, 12.5, "Hint", top: 3));
        }
        var details = Paper(samples, 13, "CanvasFill");
        details.CornerRadius = new CornerRadius(8);
        details.Margin = new Thickness(0, 9, 0, 1);
        Name(details, title + " · " + label, id + ".samples");
        block.Children.Add(details);
        bool open = view.ExpandedFormat == id;
        var toggle = new Button { Content = label, MinHeight = 26 };
        Name(toggle, label, id + ".format");
        if (!SystemParameters.HighContrast)
        {
            toggle.Style = Chrome.Get("FormatLink");
            toggle.FontSize = 12;
            toggle.MinHeight = 26;
        }
        toggle.VerticalAlignment = VerticalAlignment.Center;
        void Set(bool expanded)
        {
            open = expanded;
            if (open)
            {
                view.CollapseFormat?.Invoke();
                view.ExpandedFormat = id;
                view.CollapseFormat = () => Set(false);
            }
            else if (view.ExpandedFormat == id)
            {
                view.ExpandedFormat = null;
                view.CollapseFormat = null;
            }
            details.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            toggle.Tag = expanded ? "open" : "closed";
            toggle.Content = expanded ? "收起" : label;
            AutomationProperties.SetName(toggle, (expanded ? "收起" : "查看") + title + "的" + label);
            AutomationProperties.SetItemStatus(toggle, expanded ? "已展开" : "已收起");
        }
        toggle.Click += (_, _) =>
        {
            if (!list.IsAncestorOf(toggle)) return;
            Set(!open);
            Reveal(host, block, false);
        };
        heading.Children.Add(toggle);
        Set(open);
        return block;
    }
}
