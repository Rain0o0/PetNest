using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace PetNest.Harbor;

public static partial class Chrome
{
    static ResourceDictionary? styles;
    internal static ResourceDictionary Styles => styles ??= new ResourceDictionary { Source = new Uri("/PetNest.Harbor;component/Tide.xaml", UriKind.Relative) };
    internal static Style Get(string name) => (Style)Styles[name];
    static bool Dark;
    public static readonly DependencyProperty WatermarkProperty=DependencyProperty.RegisterAttached(
        "Watermark",typeof(string),typeof(Chrome),new FrameworkPropertyMetadata(""));
    public static void SetWatermark(DependencyObject field,string value)=>field.SetValue(WatermarkProperty,value);
    public static string GetWatermark(DependencyObject field)=>(string)field.GetValue(WatermarkProperty);

    public static void Palette(bool dark)
    {
        Dark = dark;
        var resources = System.Windows.Application.Current.Resources;
        resources["TideName"] = Drawing.B(dark ? "#91D6FF" : "#135F88");
        resources["ButtonSurface"]=Drawing.B(dark ? "#233A40" : "#F2F8F6");
        resources["ButtonLine"]=Drawing.B(dark ? "#4C6C70" : "#B9D4CD");
        resources["NameSurface"]=Drawing.B(dark ? "#183537" : "#225053");
        resources["NameBorder"]=Drawing.B(dark ? "#486364" : "#497372");
        resources["ChatYou"]=Drawing.B(dark ? "#164D48" : "#D8F2E8");
        resources["ChatStroke"]=Drawing.B(dark ? "#337066" : "#A5D8C8");
        resources["ChatPaper"]=Drawing.B(dark ? "#1B2D34" : "#FFFFFF");
        resources["TideEdge"] = Drawing.B(dark ? "#5A747B" : "#A9C1BC");
        resources["IsleEdge"] = Drawing.B(dark ? "#749497" : "#738C89");
        if (SystemParameters.HighContrast) return;
        resources[typeof(ToolTip)] = Get("TipStyle");
        resources[typeof(ComboBox)] = Get("TideCombo");
        resources[typeof(TextBox)] = Get("TideInput");
    }

    internal static void Tabs(Window host)
    {
        if (SystemParameters.HighContrast) return;
        var pages = (WrapPanel)host.FindName("SubPages");
        pages.SizeChanged -= FitSettingsTabs;
        FitSettingsTabs(pages, null);
        pages.SizeChanged += FitSettingsTabs;
        foreach (Button tab in pages.Children.OfType<Button>())
        {
            bool current = AutomationProperties.GetItemStatus(tab) == "当前页面";
            tab.Style = Get("ShoreTab");
            tab.ClearValue(Control.ForegroundProperty);
            tab.Tag = current ? "here" : null;
            tab.Margin = new Thickness(0, 2, 4, 0);
            tab.MinHeight = 35;
        }
    }

    static void FitSettingsTabs(object sender, SizeChangedEventArgs? _)
    {
        var row = (WrapPanel)sender;
        foreach (var tab in row.Children.OfType<Button>())
        {
            bool compact = row.ActualWidth is > 0 and < 550;
            tab.Padding = new Thickness(compact ? 6 : 11, 6, compact ? 6 : 11, 6);
            tab.FontSize = compact ? 13 : 14;
        }
    }

    public static ContextMenu Flyout(ContextMenu menu)
    {
        if (SystemParameters.HighContrast) return menu;
        menu.Style = Get("Flyout");
        menu.Resources[typeof(MenuItem)] = Get("FlyoutItem");
        menu.Resources[typeof(Separator)] = Get("FlyoutLine");
        menu.Resources[typeof(ScrollBar)] = Get("ReadingScroll");
        return menu;
    }

    public static TextBox EditBox(TextBox field)
    {
        if (SystemParameters.HighContrast || field.ContextMenu != null || field.SpellCheck.IsEnabled) return field;
        var menu = Flyout(new ContextMenu());
        void Item(string title, RoutedUICommand command, string gesture)
        {
            menu.Items.Add(new MenuItem
            {
                Header = title, InputGestureText = gesture, Style = Get("FlyoutItem"),
                Command = command, CommandTarget = field
            });
        }
        Item("撤销", ApplicationCommands.Undo, "Ctrl+Z");
        Item("重做", ApplicationCommands.Redo, "Ctrl+Y");
        menu.Items.Add(new Separator { Style = Get("FlyoutLine") });
        Item("剪切", ApplicationCommands.Cut, "Ctrl+X");
        Item("复制", ApplicationCommands.Copy, "Ctrl+C");
        Item("粘贴", ApplicationCommands.Paste, "Ctrl+V");
        menu.Items.Add(new Separator { Style = Get("FlyoutLine") });
        Item("全选", ApplicationCommands.SelectAll, "Ctrl+A");
        field.ContextMenu = menu;
        return field;
    }

    public static ContextMenu PetMenu(ContextMenu menu)
    {
        if (SystemParameters.HighContrast) return menu;
        Flyout(menu);
        var items = menu.Items.OfType<MenuItem>().ToDictionary(m => (string)m.Header);
        menu.Items.Clear();
        void Group(string name, params string[] keys)
        {
            var group = new MenuItem { Header = name, Style = Get("FlyoutItem") };
            foreach (string key in keys)
            {
                if (!items.Remove(key, out var item)) continue;
                item.Style = Get("FlyoutItem");
                group.Items.Add(item);
            }
            if (group.Items.Count != 0) menu.Items.Add(group);
        }
        void Move(string key, string? caption = null)
        {
            if (!items.Remove(key, out var item)) return;
            item.Style = Get("FlyoutItem");
            if (caption != null) item.Header = caption;
            menu.Items.Add(item);
        }
        void Break() => menu.Items.Add(new Separator { Style = Get("FlyoutLine") });
        Move("港湾镇 · 打开面板", "打开 PetNest");
        Move("聊天","桌边聊天");
        Move("停止本轮朗读");
        Break();
        Group("养成", "学习", "打工", "小铺与背包");
        Group("逛小镇", "居民与纪念册", "旅行与来信", "游艺室");
        Move("专注与日程");
        Break();
        Move("大小、透明度与外观", "调整外观和大小");
        Move("鼠标穿透开启", "开启鼠标穿透");
        Move("暂时隐藏 · 托盘找回", "暂时隐藏 · 托盘找回");
        menu.Items.Add(MenuHelp());
        Break();
        Move("重启 PetNest…");
        Move("退出 PetNest");
        foreach (var item in items.Values) menu.Items.Add(item);
        return menu;
    }

    internal static FrameworkElement Editor(StackPanel form, string title, double available, Action cancel)
    {
        var shell = new DockPanel { LastChildFill = true };
        var heading = new TextBlock
        {
            Text = title, FontWeight = FontWeights.SemiBold, FontSize = 18, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(21, 20, 21, 0)
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var caption = LabeledTitle(heading, title, form);
        DockPanel.SetDock(caption, Dock.Top);
        shell.Children.Add(caption);
        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 8, 20, 18) };
        var close = new Button { Content = "取消", IsCancel = true, Style = Get("HarborButton"), MinWidth = 78, Margin = new Thickness(0, 0, 8, 0) };
        close.Click += (_, _) => cancel();
        row.Children.Add(close);
        var submit = form.Children.OfType<Button>().Last();
        form.Children.Remove(submit);
        submit.Style = Get("HarborButton");
        submit.SetResourceReference(Control.BackgroundProperty, "ActionFill");
        submit.Foreground = Brushes.White;
        submit.IsDefault = false;
        submit.MinWidth = 94;
        submit.Margin = new Thickness();
        row.Children.Add(submit);
        DockPanel.SetDock(row, Dock.Bottom);
        shell.Children.Add(row);
        var content = new ScrollViewer { Content = form, MaxHeight = available, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, CanContentScroll = false };
        content.Resources[typeof(ScrollBar)] = Get("ReadingScroll");
        shell.Children.Add(content);
        var frame = new Border { Child = shell, BorderThickness = new Thickness(1) };
        frame.SetResourceReference(Border.BackgroundProperty, "Paper");
        frame.SetResourceReference(Border.BorderBrushProperty, "TideEdge");
        return frame;
    }

    public static bool? EditDialog(Window window)
    {
        if (!SystemParameters.HighContrast && window.Content is StackPanel panel && panel.Children.OfType<Button>().Any())
        {
            var room = SystemParameters.WorkArea;
            window.Content = null;
            window.WindowStyle = WindowStyle.None;
            window.ShowInTaskbar = false;
            window.Width = Math.Max(280, Math.Min(window.Width, room.Width - 32));
            window.MaxHeight = Math.Max(220, room.Height - 24);
            window.Content = Editor(panel, window.Title, Math.Max(100, room.Height - 156), () => window.DialogResult = false);
            window.PreviewKeyDown += (_, e) =>
            {
                if (e.Key != Key.Escape) return;
                e.Handled = true;
                window.DialogResult = false;
            };
            window.MouseLeftButtonDown += (_, e) =>
            {
                if (e.GetPosition(window).Y <= 48 && e.LeftButton == MouseButtonState.Pressed) window.DragMove();
            };
        }
        return window.ShowDialog();
    }

    static string Verb(string title)
    {
        if (title.Contains("购买") || title.Contains("买入")) return "确认购买";
        if (title.Contains("交付")) return "交付";
        if (title.Contains("提前结束")) return "结束活动";
        if (title.Contains("删除")) return "确认删除";
        if (title == "移除每月提醒") return "移除提醒";
        if (title.Contains("清空")) return "确认清空";
        if (title.Contains("重启")) return "重启";
        if (title.Contains("出发")) return "确认出发";
        if (title.Contains("交易")) return "确认交易";
        if (title.Contains("加入活动队列")) return "加入队列";
        if (title is "本轮读取授权" or "授权当前版本" or "单次授权") return "授权";
        return "确认";
    }

    internal static Border Dialog(string title, string prompt, bool question, Action<bool> result, double max)
    {
        var page = new DockPanel { LastChildFill = true };
        var heading = new TextBlock
        {
            Text = title, FontWeight = FontWeights.SemiBold, FontSize = 18, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        var copy = new StackPanel();
        var caption = question ? LabeledTitle(heading, title, copy) : heading;
        DockPanel.SetDock(caption, Dock.Top);
        page.Children.Add(caption);
        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var cancel = new Button { Content = "取消", IsCancel = true, IsDefault = true, Style = Get("HarborButton"), MinWidth = 78, Margin = new Thickness(0, 0, 8, 0) };
        cancel.Click += (_, _) => result(false);
        if (question) buttons.Children.Add(cancel);
        var yes = new Button
        {
            Content = question ? Verb(title) : "知道了", MinWidth = 88, Foreground = Brushes.White, Style = Get("HarborButton"),
            IsDefault = !question, IsCancel = !question
        };
        yes.SetResourceReference(Control.BackgroundProperty, "ActionFill");
        yes.Click += (_, _) => result(true);
        buttons.Children.Add(yes);
        DockPanel.SetDock(buttons, Dock.Bottom);
        page.Children.Add(buttons);
        var message = new TextBlock { Text = prompt, TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 24, Padding = new Thickness(0, 0, 10, 0) };
        message.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        HarborPanel.Highlight(message, true);
        copy.Children.Add(message);
        var scroll = new ScrollViewer
        {
            Content = copy, MaxHeight = max, CanContentScroll = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        scroll.Resources[typeof(ScrollBar)] = Get("ReadingScroll");
        page.Children.Add(scroll);
        var frame = new Border
        {
            BorderThickness = new Thickness(1), Padding = new Thickness(23, 21, 23, 20), Child = page
        };
        System.Windows.Documents.TextElement.SetFontFamily(frame, new FontFamily("Microsoft YaHei UI"));
        frame.SetResourceReference(Border.BackgroundProperty, "Paper");
        frame.SetResourceReference(Border.BorderBrushProperty, "TideEdge");
        FocusManager.SetFocusedElement(frame, question ? cancel : yes);
        return frame;
    }

    static MessageBoxResult Open(Window owner, string prompt, string title, bool question)
    {
        if (!owner.IsVisible) return MessageBoxResult.Cancel;
        if (SystemParameters.HighContrast)
            return question ? MessageBox.Show(owner, prompt, title, MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel)
                : MessageBox.Show(owner, prompt, title);
        var room = SystemParameters.WorkArea;
        var popup = new Window
        {
            Owner = owner, Title = title, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, SizeToContent = SizeToContent.Height,
            Width = Math.Max(260, Math.Min(456, room.Width - 36)), MaxHeight = Math.Max(220, room.Height - 24),
            UseLayoutRounding = true
        };
        popup.SetResourceReference(Control.BackgroundProperty, "Paper");
        var content = Dialog(title, prompt, question, value => { if (popup.IsVisible) popup.DialogResult = value; },
            Math.Max(116, Math.Min(450, room.Height - 208)));
        popup.Content = content;
        popup.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            popup.DialogResult = false;
        };
        popup.ContentRendered += (_, _) => Keyboard.Focus(FocusManager.GetFocusedElement(content));
        content.MouseLeftButtonDown += (_, e) =>
        {
            if (e.GetPosition(content).Y < 57 && e.LeftButton == MouseButtonState.Pressed) popup.DragMove();
        };
        return popup.ShowDialog() == true ? MessageBoxResult.OK : MessageBoxResult.Cancel;
    }

    public static MessageBoxResult Info(Window owner, string text, string title) => Open(owner, text, title, false);

    public static MessageBoxResult Ask(Window owner, string text, string title, MessageBoxButton buttons, MessageBoxImage image, MessageBoxResult initial)
        => buttons == MessageBoxButton.OKCancel && initial == MessageBoxResult.Cancel ? Open(owner, text, title, true) :
            MessageBox.Show(owner, text, title, buttons, image, initial);
}
