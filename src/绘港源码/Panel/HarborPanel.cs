using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly ConditionalWeakTable<Window, HarborPanel> live = new();
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    readonly Window host;
    readonly bool previewMode;
    readonly Companion pet;
    readonly Notebook book;
    readonly ListBox nav;
    readonly StackPanel list;
    readonly TextBlock title, hint, tip;
    readonly Action<bool> repaint;
    readonly Func<Plan, string, Button> start;
    readonly Func<Plan, string> fieldNote;
    readonly Style buttonStyle;
    readonly Style mapStyle;
    int generation;
    bool fallback;
    int page = -1;
    string? focus;
    int Day => pet.Community.Day;

    HarborPanel(Window host, Companion pet, bool demo, string profile)
    {
        this.host = host;
        previewMode = demo;
        this.pet = pet;
        host.Title = "PetNest · Beta 0.4.0" + (demo ? " · 体验档" : "");
        book = notebooks.GetValue(host,_=>new Notebook(profile,demo));
        ClockEvents();
        host.PreviewKeyDown+=PlayingKeys;
        host.IsVisibleChanged+=(_,_)=>{if(!host.IsVisible)haltTune?.Invoke();};
        host.Closed+=(_,_)=>{haltTune?.Invoke();piano.Dispose();};
        layoutPath = demo ? null : System.IO.Path.Combine(profile, "home-layout.json");
        LoadLayout();
        T Named<T>(string id) => (T)host.FindName(id);
        nav = Named<ListBox>("Nav");
        list = Named<StackPanel>("ContentList");
        title = Named<TextBlock>("PageTitle");
        hint = Named<TextBlock>("PageHint");
        tip = Named<TextBlock>("Tip");
        var styles = new ResourceDictionary { Source = new Uri("/PetNest.Harbor;component/Style.xaml", UriKind.Relative) };
        buttonStyle = (Style)styles["HarborButton"];
        mapStyle = (Style)styles["MapButton"];
        if (!SystemParameters.HighContrast)
            Named<ScrollViewer>("Viewer").Resources[typeof(ScrollBar)] = styles["ReadingScroll"];
        var type = host.GetType();
        repaint = type.GetMethod("Render", Instance)!.CreateDelegate<Action<bool>>(host);
        start = type.GetMethod("StartButton", Instance)!.CreateDelegate<Func<Plan, string, Button>>(host);
        fieldNote = type.GetMethod("FieldNote", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<Plan, string>>();
        if (Get<string>("area") == "neighbours" && Get<string?>("inspected") == null) Set("area", "walk");
    }

    public static void Compose(Window host, Companion pet, bool demo, string profile, bool moduleSettings)
    {
        int selected = ((ListBox)host.FindName("Nav")).SelectedIndex;
        if (!demo && host.FindName("Edition") is TextBlock edition) edition.Text = "Beta 0.4.0";
        var header = (DockPanel)((Border)host.FindName("Wallet")).Parent;
        if (header.Children.OfType<StackPanel>().FirstOrDefault(b => AutomationProperties.GetAutomationId(b) == "chat.pet.tools") is { } oldTools)
            header.Children.Remove(oldTools);
        ResourceTab(host, selected, moduleSettings);
        Chrome.Tabs(host);
        if (!pet.Modules.Life || moduleSettings || selected is not (0 or 1 or 2 or 3 or 4 or 12 or 13 or 14 or 15))
        {
            if (live.TryGetValue(host, out var cached)) { cached.haltTune?.Invoke();cached.haltTune=null; cached.stockTimers.Clear(); cached.page = -1; cached.playKey=null; cached.editing = null; cached.generation++; }
            if (selected == 5 && !moduleSettings)
            {
                try { FormatChat(host, pet); }
                catch (Exception ex)
                {
                    var note = (TextBlock)host.FindName("Tip");
                    note.Text = "绘港暂时没能打开聊天增强：" + ex.GetBaseException().Message;
                    note.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
                }
            }
            Guide.Attach(host, pet, selected, moduleSettings, null);
            BindDestinations(host, selected, moduleSettings);
            return;
        }
        try
        {
            var panel = live.GetValue(host, w => new HarborPanel(w, pet, demo, profile));
            if (!panel.fallback) panel.Show(selected);
            Guide.Attach(host, pet, selected, false, panel.fallback ? null : panel);
            BindDestinations(host, selected, false);
        }
        catch (Exception ex)
        {
            if (live.TryGetValue(host, out var failed) && !failed.fallback)
            {
                failed.fallback = true;
                failed.generation++;
                failed.repaint(false);
            }
            var line = (TextBlock)host.FindName("Tip");
            line.Text = "绘港暂时没能打开：" + ex.GetBaseException().Message;
            line.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
        }
    }

    void Show(int selected)
    {
        generation++;
        stockTimers.Clear();
        if (selected != page)
        {
            if (selected != 1 && selected != 2) exercise = null;
            if (selected != 1) seminar = null;
            if (selected != 4) journalView = "";
            if (selected != 0) { patReply = null; editing = null; }
            if (selected != 3) { roomReply = null; shopping = null; shelfTab = ""; }
            if (selected != 13) { recipe = null; checkOffer = null; craftQuery=""; craftKind="all"; if(selected!=3 || !shoppingPlan || shopping!=planning)planning=null; }
            if (selected != 12)
            {
                bench=marginPick=-1;
                destination = null;
                itinerary = null;
                chooseRoutes = false;
                if (Get<string>("journeyTab") is "scraps" or "requests" or "circuit") Set("journeyTab", "plan");
            }
        }
        page = selected;
        relayLight=null;
        playKey=null;
        haltTune?.Invoke();haltTune=null;
        switch (selected)
        {
            case 0: Home(); break;
            case 1: Classroom(); break;
            case 2: Work(); break;
            case 3: Storefront(); break;
            case 4: Diary(); break;
            case 12: Travel(); break;
            case 13: Workshop(); break;
            case 14: Town(); break;
            case 15: Games(); break;
        }
        SunPosition(true);
        if (book.Warning is { } warning) list.Children.Insert(0, Text(warning, 13, "Amber", false, 0, 8));
        foreach (var label in Parts<TextBlock>(list).Append(hint).Append(tip))
            Highlight(label, pet.State.Satiety < 35);
        if (focus != null)
        {
            QueueTarget(host, focus);
            focus = null;
        }
    }

    T Get<T>(string field) => (T)host.GetType().GetField(field, Instance)!.GetValue(host)!;
    void Set(string field, object? value) => host.GetType().GetField(field, Instance)!.SetValue(host, value);

    void Refresh(bool keep = false, string? target = null)
    {
        focus = target;
        repaint(keep);
    }

    void Go(int target, string? field = null, string? selection = null)
    {
        if (!pet.Modules.Life || target == 12 && !pet.Modules.TripsEnabled || (target == 10 || target == 11) && !pet.Modules.MoneyEnabled)
        {
            Notify("这项玩法已暂停。可以在「今天」的玩法设置里恢复。", true);
            return;
        }
        if (target == 1 && field == null && Get<string>("skill") == "subject") Set("skill", "code");
        if (target == 2 && page != 2 && exercise == null && workFilter is "locked" or "done") workFilter = "open";
        if (target == 3 && field == "shop" && page != 3) shelfTab = "";
        if (field != null) Set(field, selection);
        if (target == 14 && field == "area") Set("inspected", null);
        if (target == nav.SelectedIndex) Refresh(); else nav.SelectedIndex = target;
    }

    void Notify(string message, bool warning = false)
    {
        tip.Text = message;
        tip.SetResourceReference(TextBlock.ForegroundProperty, warning ? "Amber" : "Mint");
    }

    static IEnumerable<T> Parts<T>(UIElement root) where T : UIElement
    {
        if (root is T same) yield return same;
        IEnumerable<UIElement> children = root switch
        {
            Panel p => p.Children.Cast<UIElement>(),
            Decorator { Child: not null } d => [d.Child],
            ContentControl { Content: UIElement c } => [c],
            _ => []
        };
        foreach (var child in children)
            foreach (var part in Parts<T>(child)) yield return part;
    }

    static void Name(DependencyObject element, string name, string id)
    {
        AutomationProperties.SetName(element, name);
        AutomationProperties.SetAutomationId(element, id);
    }

    Button Cmd(string caption, Action action, bool primary = false, string? id = null)
    {
        int now = generation;
        var b = new Button { Content = caption, Style = buttonStyle };
        if (primary) Primary(b);
        Name(b, caption, id ?? caption);
        b.Click += (_, _) =>
        {
            if (now != generation || !b.IsEnabled || !pet.Modules.Life) return;
            try { action(); }
            catch (Exception ex) { Notify(ex.GetBaseException().Message, true); }
        };
        return b;
    }

    static void Primary(Button b)
    {
        b.SetResourceReference(Control.BackgroundProperty, "ActionFill");
        b.SetResourceReference(Control.BorderBrushProperty, "ActionFill");
        b.Foreground = Brushes.White;
    }

    static void Secondary(Button b)
    {
        b.SetResourceReference(Control.BackgroundProperty, "ButtonSurface");
        b.SetResourceReference(Control.BorderBrushProperty, "ButtonLine");
        b.SetResourceReference(Control.ForegroundProperty, "Ink");
        b.BorderThickness=new Thickness(1);
    }

    static void ShapeActions(Window host,StackPanel list,Panel composer)
    {
        foreach(var b in Parts<Button>(list).Concat(Parts<Button>(composer)))
        {
            if(b.ReadLocalValue(FrameworkElement.StyleProperty)!=DependencyProperty.UnsetValue || b.Content is not string) continue;
            if(b.Background is not SolidColorBrush fill || host.TryFindResource("Frost") is not SolidColorBrush secondary || fill.Color!=secondary.Color) continue;
            b.Style=Chrome.Get("HarborButton");
            Secondary(b);
        }
        foreach(var key in new[]{"ClearConversation","CancelRun","ReturnPet"})
            if(host.FindName(key) is Button b)
            {
                b.Style=Chrome.Get("HarborButton");
                b.MinHeight=29;
                b.Padding=new Thickness(9,4,9,4);
                Secondary(b);
            }
    }

    Button Filter(string label, bool active, Action handler, string id)
    {
        var b = Cmd(label, handler, active, id);
        b.Margin = new Thickness(0, 0, 5, 6);
        b.Padding = new Thickness(11, 5, 11, 5);
        b.MinHeight = 29;
        if (!active)
        {
            Secondary(b);
            b.FontWeight = FontWeights.Normal;
        }
        AutomationProperties.SetItemStatus(b, active ? "已选中" : "");
        return b;
    }

    static TextBlock Text(string value, double size = 13, string color = "Hint", bool bold = false, double top = 0, double bottom = 0)
    {
        var t = new TextBlock
        {
            Text = value, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, bottom),
            VerticalAlignment = VerticalAlignment.Center, LineHeight = Math.Ceiling(size * 1.52)
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, color);
        return t;
    }

    static StackPanel Stack(params UIElement[] content)
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        foreach (var item in content) stack.Children.Add(item);
        return stack;
    }

    static WrapPanel Flow(params FrameworkElement[] controls)
    {
        var p = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, -6, -5) };
        foreach (var b in controls) Append(p, b);
        return p;
    }

    static void Append(WrapPanel row, FrameworkElement item)
    {
        item.Margin = new Thickness(0, 0, 6, 5);
        row.Children.Add(item);
    }

    static Border Paper(UIElement child, double padding = 16, string color = "Paper")
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(13), Padding = new Thickness(padding, padding * 0.81, padding, padding * 0.81),
            Child = child, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 10)
        };
        b.SetResourceReference(Border.BackgroundProperty, color);
        b.SetResourceReference(Border.BorderBrushProperty, "Line");
        return b;
    }

    static TextBlock Section(string heading) => Text(heading, 15, "Ink", true, 6, 8);

    static FrameworkElement IconRow(string? icon, FrameworkElement body, FrameworkElement? right = null, double min = 195)
    {
        FrameworkElement content = body;
        if (icon != null)
        {
            var dock = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            var art = new Motif(icon, 39) { Width = 39, Height = 39, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
            dock.Children.Add(art);
            dock.Children.Add(body);
            content = dock;
        }
        return right == null ? content : new Pair(content, right, min);
    }

    static FrameworkElement Entry(string? icon, string head, string sub, FrameworkElement? right = null)
        => IconRow(icon, Stack(Text(head, 15, "Ink", true), Text(sub, 13, "Hint", false, 3)), right);

    void Add(UIElement e) => list.Children.Add(e);
}

internal sealed class ActionRows : Panel
{
    double[] columns = [];
    double[] rows = [];

    protected override Size MeasureOverride(Size available)
    {
        if (Children.Count == 0) return default;
        foreach (UIElement item in Children) item.Measure(available);
        for (int n = Children.Count; n >= 1; n = n == Children.Count ? (n + 1) / 2 : n - 1)
        {
            columns = new double[n];
            rows = new double[(Children.Count + n - 1) / n];
            for (int i = 0; i < Children.Count; i++)
            {
                var size = Children[i].DesiredSize;
                columns[i % n] = Math.Max(columns[i % n], size.Width);
                rows[i / n] = Math.Max(rows[i / n], size.Height);
            }
            if (n == 1 || columns.Sum() <= available.Width) break;
        }
        return new Size(columns.Sum(), rows.Sum());
    }

    protected override Size ArrangeOverride(Size size)
    {
        double y = 0;
        double extra = rows.Length > 1 ? Math.Max(0, (size.Width - columns.Sum()) / columns.Length) : 0;
        for (int row = 0; row < rows.Length; row++)
        {
            double x = 0;
            for (int col = 0; col < columns.Length; col++)
            {
                int index = row * columns.Length + col;
                if (index >= Children.Count) break;
                double width = columns[col] + extra;
                Children[index].Arrange(new Rect(x, y, width, rows[row]));
                x += width;
            }
            y += rows[row];
        }
        return size;
    }
}

internal sealed class Pair : Panel
{
    readonly double minimum;
    readonly bool reverse, scaleRight;
    readonly double gap;
    bool stacked;
    public Pair(FrameworkElement left, FrameworkElement right, double minimum = 205, double gap = 14, bool rightFirst = false, bool scaleRight = false)
    {
        this.minimum = minimum;
        this.gap = gap;
        reverse = rightFirst;
        this.scaleRight = scaleRight;
        Children.Add(left);
        Children.Add(right);
    }
    protected override Size MeasureOverride(Size available)
    {
        var a = Children[0];
        var b = Children[1];
        var limit = scaleRight ? Math.Min(available.Width, Math.Max(188, available.Width - minimum - gap - 1)) : available.Width;
        b.Measure(new Size(limit, double.PositiveInfinity));
        stacked = available.Width - b.DesiredSize.Width - gap < minimum;
        a.Measure(new Size(stacked ? available.Width : Math.Max(1, available.Width - b.DesiredSize.Width - gap), double.PositiveInfinity));
        return stacked ? new Size(Math.Max(a.DesiredSize.Width, b.DesiredSize.Width), a.DesiredSize.Height + b.DesiredSize.Height + 9)
            : new Size(a.DesiredSize.Width + b.DesiredSize.Width + gap, Math.Max(a.DesiredSize.Height, b.DesiredSize.Height));
    }
    protected override Size ArrangeOverride(Size size)
    {
        var a = Children[0];
        var b = Children[1];
        if (stacked)
        {
            a.Arrange(new Rect(0, reverse ? b.DesiredSize.Height + 9 : 0, size.Width, a.DesiredSize.Height));
            b.Arrange(new Rect(0, reverse ? 0 : a.DesiredSize.Height + 9, size.Width, b.DesiredSize.Height));
        }
        else
        {
            double w = Math.Max(0, size.Width - b.DesiredSize.Width);
            a.Arrange(new Rect(0, 0, Math.Max(0, w - gap), size.Height));
            b.Arrange(new Rect(w, 0, b.DesiredSize.Width, size.Height));
        }
        return size;
    }
}
