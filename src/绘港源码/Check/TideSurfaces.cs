using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Harbor;
using Forms = System.Windows.Forms;
using DockPanel = System.Windows.Controls.DockPanel;

namespace Harbor.Check;

internal sealed partial class Screen
{
    void Capture(FrameworkElement view, string name, int w, int h)
    {
        view.Measure(new Size(w, h));
        view.Arrange(new Rect(0, 0, w, h));
        view.UpdateLayout();
        var frame = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        frame.Render(view);
        var file = new PngBitmapEncoder();
        file.Frames.Add(BitmapFrame.Create(frame));
        using var target = File.Create(Path.Combine(folder, name + ".png"));
        file.Save(target);
        CheckHidden();
    }

    void Flyouts(string key, bool dark)
    {
        var menu = avatar.ContextMenu!;
        Require(menu != null && !menu.IsOpen && menu.Style == Chrome.Get("Flyout"), "pet menu");
        var groups = menu!.Items.OfType<MenuItem>().Where(x => x.HasItems).ToList();
        var town = groups.Single(x => x.Header as string == "逛小镇");
        var help = groups.Single(x => Id(x) == "pet.help");
        Require(groups.Count == 3 && town.Items.Count == 3 && groups.Where(x => x != help).Sum(g => g.Items.Count)
            + menu.Items.OfType<MenuItem>().Count() - 3 == 15, "menu count");
        Require(help.Items.Count == 3 && help.Items.OfType<MenuItem>().Any(m => (m.Header as string)?.StartsWith("桌边聊天")==true) && help.Items.OfType<MenuItem>().All(m => !m.IsEnabled && m.Command == null), "read only menu");
        var bg = new Grid();
        bg.SetResourceReference(Panel.BackgroundProperty, "CanvasFill");
        void Place(FrameworkElement obj, double x, double y, double w)
        {
            obj.Width = w;
            obj.HorizontalAlignment = HorizontalAlignment.Left;
            obj.VerticalAlignment = VerticalAlignment.Top;
            obj.Margin = new Thickness(x, y, 0, 0);
            bg.Children.Add(obj);
        }
        var block = new StackPanel();
        foreach (var item in menu.Items)
            block.Children.Add(item is MenuItem m ? Clone(m) : new Separator { Style = Chrome.Get("FlyoutLine") });
        static MenuItem Clone(MenuItem item)
        {
            var clone = new MenuItem { Header = item.Header, Style = item.Style, InputGestureText = item.InputGestureText };
            clone.IsEnabled = item.IsEnabled;
            clone.MaxWidth = item.MaxWidth;
            foreach (MenuItem nested in item.Items) clone.Items.Add(Clone(nested));
            return clone;
        }
        Place(new Border { Style = Chrome.Get("FlyoutShell"), Child = block }, 14, 14, 201);
        var submenu = new StackPanel();
        foreach (MenuItem child in town.Items) submenu.Children.Add(Clone(child));
        Place(new Border { Style = Chrome.Get("FlyoutShell"), Child = submenu }, 219, 170, 186);
        var dropdown = new ComboBox
        {
            ItemsSource = new[] { new { Name = "打开面板" }, new { Name = "打开小铺" } },
            DisplayMemberPath = "Name", SelectedIndex = 0, Padding = new Thickness(11, 8, 7, 8)
        };
        Place(dropdown, 220, 15, 184);
        var choices = new StackPanel();
        foreach (var option in new[] { "打开面板", "打开小铺" })
            choices.Children.Add(new ComboBoxItem { Content = option, Style = Chrome.Get("TideChoice"), IsSelected = option == "打开面板" });
        Place(new Border { Style = Chrome.Get("FlyoutShell"), Child = choices }, 220, 56, 184);
        bool? pressed = null;
        var modal = Chrome.Dialog("确认交付", "把花房的两份香草交给禾？\n\n交付后，背包里还剩一份。", true, answer => pressed = answer, 205);
        Place(modal, 415, 14, 365);
        var info = Chrome.Dialog("给远行留一份午饭", "饱腹低于 35 时，到「今天」吃家常饭，背包里的便当就能留给旅行。", false, _ => {}, 170);
        Place(info, 415, 262, 365);
        var text = Chrome.EditBox(new TextBox { Text = "今日的收获" });
        var commands = text.ContextMenu.Items.OfType<MenuItem>().ToArray();
        Require(!text.ContextMenu.IsOpen && commands.Length == 6 && commands.All(x => x.CommandTarget == text) &&
            commands.Last().Command == System.Windows.Input.ApplicationCommands.SelectAll, "edit menu");
        System.Windows.Input.ApplicationCommands.SelectAll.Execute(null, text);
        Require(text.SelectedText == text.Text, "edit command");
        var edit = new StackPanel();
        foreach (var item in text.ContextMenu.Items)
            edit.Children.Add(item is MenuItem m ? Clone(m) : new Separator { Style = Chrome.Get("FlyoutLine") });
        Place(new Border { Style = Chrome.Get("FlyoutShell"), Child = edit }, 795, 14, 186);
        Capture(bg, "menus-" + key, 996, 514);
        var notes = new StackPanel();
        foreach (MenuItem child in help.Items) notes.Children.Add(Clone(child));
        Capture(new Border { Style = Chrome.Get("FlyoutShell"), Child = notes }, "pet-help-" + key, 282, 268);
        var emphatic = All<TextBlock>(modal).SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Run>());
        Require(emphatic.Any(t => t.Text == "禾" && t.FontWeight == FontWeights.Bold), "resident in confirmation");
        var quote = new TextBlock { Text = "砚读到一行：「禾饿了，去找小麦。」" };
        HarborPanel.Highlight(quote, true);
        Require(quote.Inlines.OfType<System.Windows.Documents.Run>().Count(x => x.FontWeight == FontWeights.Bold) == 4 &&
            quote.Text == "砚读到一行：「禾饿了，去找小麦。」", "nested dialog emphasis");
        Require(dropdown.Style == Chrome.Get("TideCombo") && dropdown.Template.FindName("PART_Popup", dropdown) is Popup { IsOpen: false },
            "unskinned dropdown");
        Require(All<Popup>(bg).All(x => !x.IsOpen), "floating popup opened");
        var buttons = All<Button>(modal).ToList();
        Require(buttons[0].IsCancel && buttons[0].IsDefault && !buttons[1].IsDefault, "unsafe default");
        Require(buttons.Count == 2 && buttons.All(b => Id(b) != "dialog.help"), "extra help on plain confirmation");
        Click(buttons[0]);
        Require(pressed == false, "cancel");
        Click(buttons[1]);
        Require(pressed == true, "commit");
        Require(Chrome.Ask(panel, "confirm", "test", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) == MessageBoxResult.Cancel,
            "owner hidden");
        var gallery = Chrome.Flyout(new ContextMenu());
        var fields = new StackPanel { Margin = new Thickness(20) };
        var theme = new TextBlock { Text = "主题", FontSize = 14, Margin = new Thickness(0, 0, 0, 6) };
        theme.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        fields.Children.Add(theme);
        fields.Children.Add(Chrome.EditBox(new TextBox { Text = "约定 · 看海", Padding = new Thickness(11, 8, 11, 8), Margin = new Thickness(0, 0, 0, 12) }));
        fields.Children.Add(Chrome.EditBox(new TextBox { Text = "下雨天就去栈桥听钟声。", Padding = new Thickness(11, 8, 11, 8), TextWrapping = TextWrapping.Wrap }));
        var save = new Button { Content = "确认保存", Style = Chrome.Get("HarborButton") };
        bool saved = false, cancelled = false;
        save.Click += (_, _) => saved = true;
        fields.Children.Add(save);
        var editor = Chrome.Editor(fields, "确认长期记忆", 235, () => cancelled = true);
        Capture(editor, "editor-" + key, 420, 350);
        var explain = All<Button>(editor).Single(b => Id(b) == "dialog.help");
        Click(explain);
        Capture(editor, "editor-info-" + key, 420, 355);
        Require(!saved && !cancelled && All<TextBox>(editor).First().Text == "约定 · 看海", "explanation changed form");
        Click(explain);
        Click(All<Button>(editor).Single(b => b.IsCancel));
        Require(cancelled && !saved && !save.IsDefault, "cancel editor");
        Click(save);
        Require(saved, "editor lost original submit handler");
        gallery.Items.Add(new MenuItem { Header = "粘贴图片" });
        Require(!gallery.IsOpen && gallery.Resources[typeof(MenuItem)] == Chrome.Get("FlyoutItem"), "gallery menu style");
        using var tray = new Forms.ContextMenuStrip();
        tray.Items.Add("找回桌宠并关闭穿透");
        Chrome.RefreshTray(tray);
        Require(!tray.Visible && (tray.Items[0].ForeColor.R > tray.BackColor.R) == dark && !tray.ShowImageMargin, "tray palette");
        int opened = 0;
        foreach (string caption in new[] { "确认长期记忆", "编辑本轮上下文", "确认交付", "确认贝壳交易",
            "本轮读取授权", "授权当前版本", "删除方案", "确认交易 · 60 秒内有效", "删除这轮消息",
            "删除这一份本机快照？", "清理语音", "移除提醒" })
        {
            bool? committed = null;
            var blockHelp = Chrome.Dialog(caption, "核对本次设置", true, result => committed = result, 215);
            blockHelp.Measure(new Size(340, 295)); blockHelp.Arrange(new Rect(0, 0, 340, 295)); blockHelp.UpdateLayout();
            var button = All<Button>(blockHelp).SingleOrDefault(x => Id(x) == "dialog.help");
            if (caption is "确认交付" or "删除这一份本机快照？" or "清理语音" or "删除方案" or "移除提醒" or "确认交易 · 60 秒内有效")
            {
                Require(button == null, "redundant note: " + caption);
                continue;
            }
            if (button == null || button.Parent is not DockPanel { Children.Count: 2 } || button.Content != null) throw new Exception(caption);
            var description = All<TextBlock>(blockHelp).Single(t => Id(t) == "dialog.detail");
            Require(!button.IsDefault && !button.IsCancel && description.Visibility == Visibility.Collapsed, "unsafe dialog help " + caption);
            Click(button);
            blockHelp.Measure(new Size(340, 295)); blockHelp.Arrange(new Rect(0, 0, 340, 295)); blockHelp.UpdateLayout();
            Require(description.Visibility == Visibility.Visible && description.ActualHeight is > 15 and < 196, "unreadable " + caption);
            Click(button);
            Require(description.Visibility == Visibility.Collapsed && committed == null, "help close " + caption);
            opened++;
        }
        Console.WriteLine($"menu {key}: 15 commands, 2 action submenus, 3 read-only notes, {opened} inline help panels, 6 plain dialogs, gallery/dropdown, tray {tray.ForeColor.Name}/{tray.BackColor.Name}, modal default cancel OK");
    }

    internal void Surfaces()
    {
        Go(0);
        Picture("today");
        foreach (var id in new[] { "home.rod", "home.trip", "home.lab" })
            Require(Has(id) && AutomationProperties.GetName(Button(id)).Length > 3, "new entry " + id);
        Flyouts("light", false);
        var sprite = (Image)avatar.FindName("Sprite");
        var fish = new DrawingGroup();
        using (var dc = fish.Open())
        {
            var pen = new Pen(Brushes.DarkSlateGray, 3);
            dc.DrawGeometry(Brushes.Orange, pen, Geometry.Parse("M34,24 L5,5 L10,30 L5,53 Z"));
            dc.DrawEllipse(Brushes.Gold, pen, new Point(68, 28), 44, 26);
            dc.DrawEllipse(Brushes.FloralWhite, pen, new Point(88, 23), 10, 10);
            dc.DrawEllipse(Brushes.DarkSlateGray, null, new Point(91, 23), 5, 5);
            dc.DrawGeometry(Brushes.Orange, pen, Geometry.Parse("M64,31 Q40,29 40,46 Q62,49 64,31"));
        }
        sprite.Source = new DrawingImage(fish);
        Picture("fish-today");
        Require(PetFrame.Read(All<Scene>(body).Single()) == sprite.Source, "home sprite");
        Hit("home.room");
        Theme();
        Picture("fish-room-dark");
        Require(PetFrame.Read(All<InteriorMap>(body).Single()) == sprite.Source, "room sprite");
        sprite.Source = null;
        Arrange(916, 694);
        Require(PetFrame.Read(All<InteriorMap>(body).Single()) == null, "stale skin");
        Flyouts("night", true);
        int total = 0;
        Go(16);
        Arrange(916, 694);
        Require(All<TextBox>(body).Any(t => t.ContextMenu is { IsOpen: false } x && x.Items.Count == 8), "native input hook");
        Go(0);
        Tap("guide.open");
        Tap("guide.find.0");
        Require(!All<Border>(shell).Any(x => Id(x) == "guide.card") && nav.SelectedIndex == 0, "guide locate triggered action");
        foreach (int index in Enumerable.Range(0, 17))
        {
            Go(index);
            Tap("guide.open");
            Require(All<Border>(shell).Count(x => Id(x) == "guide.card") == 1, "guide " + index);
            if (index == 14) Picture("town-guide-night");
            if (index == 1) Picture("class-guide-small", 520, 360);
            if (index == 16) Picture("focus-guide");
            int steps = All<TextBlock>(shell).Count(t => Id(t).StartsWith("guide.step."));
            Require(steps is 2 or 3, "missing step " + index);
            total += steps;
            Tap("guide.close");
            Require(!All<Border>(shell).Any(x => Id(x) == "guide.card"), "guide not closed");
        }
        Require(pet.State.Minor == 0 && pet.Trip == null && pet.Current == null, "tutorial action leaked");
        Go(14);
        var tab = Find<WrapPanel>("SubPages").Children.OfType<Button>().Single(x => x.Tag as string == "here");
        Require(tab.Content as string == "港湾镇", "secondary tab");
        var name = All<TextBlock>(body).SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Run>()).FirstOrDefault(r =>
            r.Text is "小麦" or "岬" or "禾" or "漪" or "秋弦" or "砚");
        if (name == null)
        {
            Go(0);
            Arrange(916, 694);
            name = All<TextBlock>(body).SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Run>()).First(r => r.Text == "小麦");
        }
        var brush = ((SolidColorBrush)name.Foreground).Color;
        Theme();
        Require(brush.R > 100 && ((SolidColorBrush)name.Foreground).Color.R < 100, "name stale on theme switch");
        Console.WriteLine($"guides=17 pages/{total} steps, costs=0; sprite home+room swap+clear live; theme switch updates name, tab and menu");
        var art = new UniformGrid { Columns = 3, Rows = 4 };
        foreach (string id in PetNest.Tides.Voyage.Coasts.Keys)
            art.Children.Add(new Coastline(id) { Margin = new Thickness(5) });
        Capture(art, "coasts", 822, 642);
        CheckHidden();
    }
}
