using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly ConditionalWeakTable<Window, Guide> guides = new();
    internal static bool GuideKey(Window host, Key key, ModifierKeys modifiers, bool repeat) =>
        guides.TryGetValue(host, out var attached) && attached.HandleKey(key, modifiers, repeat);
    sealed record Step(string Line, string Target = "");
    sealed record Detail(string Key, string Label, string Body);
    sealed record Sheet(string Purpose, Step[] Steps);

    sealed partial class Guide
    {
        readonly Window host;
        readonly DockPanel area;
        readonly StackPanel list;
        readonly Panel composer;
        readonly Button toggle;
        readonly Dictionary<string, Button> links = new();
        readonly List<FrameworkElement> controls = [];
        Border? note;
        internal bool VisibleGuide=>note!=null;
        ScrollViewer? reading;
        Locator? pointer;
        Sheet? sheet;
        string? shown;
        int revision;
        string scope = "";

        internal static void Attach(Window host, Companion pet, int page, bool settings, HarborPanel? panel)
        {
            try { guides.GetValue(host, h => new Guide(h)).Update(pet, page, settings, panel); }
            catch (Exception error)
            {
                if (guides.TryGetValue(host, out var old)) old.Hide(false);
                ((TextBlock)host.FindName("Tip")).Text = "使用指南暂时无法显示：" + error.GetBaseException().Message;
            }
        }

        Guide(Window window)
        {
            host = window;
            var viewer = (ScrollViewer)host.FindName("Viewer");
            if (!SystemParameters.HighContrast) viewer.Resources[typeof(ScrollBar)] = Chrome.Get("ReadingScroll");
            area = (DockPanel)viewer.Parent;
            list = (StackPanel)host.FindName("ContentList");
            composer = (Panel)host.FindName("Composer");
            var bar = (DockPanel)((Border)host.FindName("Wallet")).Parent;
            toggle = GuideButton("使用指南", "guide.open", _ => Toggle());
            toggle.ToolTip = "F1 查看本页用法，Esc 收起。定位只移动焦点，不会执行操作。";
            AutomationProperties.SetAcceleratorKey(toggle, "F1");
            toggle.Margin = new Thickness(7, 0, 0, 0);
            DockPanel.SetDock(toggle, Dock.Right);
            bar.Children.Insert(0, toggle);
            host.PreviewKeyDown += OnKey;
            area.SizeChanged += (_, _) => Resize();
        }

        static Button GuideButton(string caption, string id, Action<Button> action)
        {
            var b = new Button { Content = caption, Style = Chrome.Get("HarborButton"), MinHeight = 29, Padding = new Thickness(9, 4, 9, 4) };
            Name(b, caption, id);
            b.Click += (_, _) => action(b);
            return b;
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (toggle.IsVisible && e.Key is Key.Escape or Key.F1 && GuideKey(host, e.Key, Keyboard.Modifiers, e.IsRepeat)) e.Handled = true;
        }

        internal bool HandleKey(Key key, ModifierKeys modifiers, bool repeat)
        {
            if (sheet == null || modifiers != ModifierKeys.None) return false;
            if (key == Key.Escape && note != null) Hide(true);
            else if (key == Key.F1)
            {
                if (!repeat) Toggle();
            }
            else return false;
            return true;
        }

        void Toggle()
        {
            if (shown == "") Hide(true);
            else if (sheet != null) Show(null, true);
        }

        internal void RefreshTargets()
        {
            if (shown == "" && sheet != null) Show(null, false);
        }

        void Hide(bool focus)
        {
            var origin = shown != null && links.TryGetValue(shown, out var b) ? b : toggle;
            pointer?.Remove();
            pointer = null;
            if (origin != toggle)
            {
                origin.ClearValue(Control.BackgroundProperty);
                AutomationProperties.SetItemStatus(origin, "");
            }
            if (note != null) area.Children.Remove(note);
            shown = null;
            note = null;
            reading = null;
            toggle.Content = "使用指南";
            AutomationProperties.SetName(toggle, "使用指南，按 F1 查看本页用法");
            if (focus && host.IsActive) origin.Focus();
        }

        void Resize()
        {
            if (reading != null) reading.MaxHeight = Math.Clamp(area.ActualHeight * .47 - 20, 70, 215);
        }

        static string Id(FrameworkElement b) => AutomationProperties.GetAutomationId(b);
        T Field<T>(string name) => (T)host.GetType().GetField(name, Instance)!.GetValue(host)!;
        bool Has(string prefix) => controls.Any(x => Id(x).StartsWith(prefix, StringComparison.Ordinal));

        bool OnPage(FrameworkElement element)
        {
            for (FrameworkElement? view = element; view != null && view != list && view != composer && Id(view) != "chat.pet.tools"; view = view.Parent as FrameworkElement)
                if (view.Visibility != Visibility.Visible) return false;
            return true;
        }

        FrameworkElement? Find(string selectors, bool enabled = true)
        {
            if (selectors.Length == 0) return null;
            foreach (string s in selectors.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                if (s == "$input") return Parts<TextBox>(composer).FirstOrDefault(x => x.IsEnabled && OnPage(x));
                if (s == "$pause") return host.FindName("PauseRun") is Button { IsEnabled: true, Visibility: Visibility.Visible } pause ? pause : null;
                if (s == "$field") return Parts<TextBox>(list).FirstOrDefault(x => x.IsEnabled && OnPage(x));
                if (s == "$arena") return Parts<UniformGrid>(list).FirstOrDefault(x => Id(x).StartsWith("arena.", StringComparison.Ordinal));
                if (s[0] == '@')
                {
                    var label = Parts<TextBlock>(list).FirstOrDefault(t => t.Text.StartsWith(s[1..], StringComparison.Ordinal) && OnPage(t));
                    if (label != null) return label;
                    continue;
                }
                var target = controls.FirstOrDefault(x => (!enabled || x.IsEnabled) && OnPage(x) && (!enabled || x.IsHitTestVisible && x.Focusable) &&
                    (s[0] == '#' ? Id(x).StartsWith(s[1..], StringComparison.Ordinal) :
                        x is Button b && (b.Content as string ?? AutomationProperties.GetName(b)).StartsWith(s, StringComparison.Ordinal)));
                if (target != null) return target;
            }
            return null;
        }

        void Locate(FrameworkElement target)
        {
            Hide(false);
            int snapshot = revision;
            Reveal(host, target, true, true, () =>
            {
                if (snapshot == revision && shown == null && !SystemParameters.HighContrast) pointer = Locator.Attach(target);
            });
        }

        static Border Mark(string value, bool filled)
        {
            var text = new TextBlock
            {
                Text = filled ? value : "!", FontSize = 12, FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            text.SetResourceReference(TextBlock.ForegroundProperty, filled ? "White" : "Mint");
            var circle = new Border
            {
                Width = filled ? 20 : 16, Height = filled ? 20 : 16, CornerRadius = new CornerRadius(10),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(filled ? 0 : 1), Child = text
            };
            circle.SetResourceReference(Border.BorderBrushProperty, "Mint");
            if (filled) circle.SetResourceReference(Border.BackgroundProperty, "ActionFill");
            return circle;
        }

        void Show(Detail? detail, bool focus)
        {
            if (sheet == null) return;
            Hide(false);
            shown = detail?.Key ?? "";
            var stack = new StackPanel();
            string heading = detail?.Label ?? sheet.Purpose;
            var close = GuideButton("×", "guide.close", _ => Hide(true));
            close.FontSize = 17;
            close.MinWidth = 30;
            AutomationProperties.SetName(close, "收起说明（Esc）");
            AutomationProperties.SetAcceleratorKey(close, "Esc");
            Secondary(close);
            close.MinHeight = 26;
            close.Padding = new Thickness(5, 0, 5, 1);
            close.ToolTip = "收起说明（Esc）";
            var title = new DockPanel();
            DockPanel.SetDock(close, Dock.Right);
            title.Children.Add(close);
            var art = detail == null ? (FrameworkElement)new Motif("library", 24) { Width = 24, Height = 24 } : Mark("！", false);
            art.Margin = new Thickness(0, 0, 10, 0);
            title.Children.Add(art);
            title.Children.Add(Text(heading, 14, "Ink", true));
            stack.Children.Add(title);
            if (detail == null)
            {
                toggle.Content = "收起指南";
                AutomationProperties.SetName(toggle, "收起本页指南");
                int index = 0;
                var targets = new HashSet<FrameworkElement>();
                foreach (var step in sheet.Steps)
                {
                    var line = new DockPanel { Margin = new Thickness(1, 4, 0, 0) };
                    var mark = Mark((index + 1).ToString(), true);
                    mark.Margin = new Thickness(1, 2, 12, 2);
                    line.Children.Add(mark);
                    if (Find(step.Target) is { } target && targets.Add(target))
                    {
                        var locate = GuideButton("定位", "guide.find." + index, b => Locate((FrameworkElement)b.CommandTarget));
                        locate.CommandTarget = target;
                        locate.Padding = new Thickness(8, 2, 8, 2);
                        locate.MinHeight = 26;
                        locate.SetResourceReference(Control.BackgroundProperty, "Paper");
                        locate.Margin = new Thickness(8, 0, 0, 0);
                        AutomationProperties.SetName(locate, "定位到第 " + (index + 1) + " 步：" + step.Line);
                        locate.ToolTip = "只定位，不执行操作";
                        DockPanel.SetDock(locate, Dock.Right);
                        line.Children.Add(locate);
                    }
                    var copy = Text(step.Line, 13, "Ink");
                    Name(copy, step.Line, "guide.step." + index++);
                    line.Children.Add(copy);
                    stack.Children.Add(line);
                }
            }
            else
            {
                if (links.TryGetValue(detail.Key, out var button))
                {
                    button.SetResourceReference(Control.BackgroundProperty, "Frost");
                    AutomationProperties.SetItemStatus(button, "正在显示说明");
                }
                var body = Text(detail.Body, 13, "Ink", false, 5, 2);
                Name(body, detail.Body, "guide.detail");
                stack.Children.Add(body);
            }
            reading = new ScrollViewer { Content = stack, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, PanningMode = PanningMode.VerticalOnly };
            if (!SystemParameters.HighContrast) reading.Resources[typeof(ScrollBar)] = Chrome.Get("ReadingScroll");
            Resize();
            note = Paper(reading, 12, "Frost");
            note.SetResourceReference(Border.BorderBrushProperty, "TideEdge");
            Name(note, heading.TrimEnd('。') + "。" + (detail?.Body ?? string.Join(" ", sheet.Steps.Select(x => x.Line))), "guide.card");
            AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);
            DockPanel.SetDock(note, Dock.Top);
            area.Children.Insert(0, note);
            if (focus && host.IsActive) close.Focus();
        }

        Button Link(Detail detail)
        {
            int now = revision;
            var b = InfoButton(detail.Label, detail.Body, "note." + detail.Key);
            b.Click += (_, _) =>
            {
                if (now != revision) return;
                if (shown == detail.Key) Hide(true); else Show(detail, true);
            };
            links.Add(detail.Key, b);
            return b;
        }

        void Update(Companion pet, int page, bool settings, HarborPanel? panel)
        {
            revision++;
            var previous = shown;
            Hide(false);
            links.Clear();
            controls.Clear();
            if (page == 16)
            {
                FormatAgenda(host,list,pet);
            }
            if (!ComposeResources(host, list)) RelatedControls(host, list, page, settings);
            if (!settings && page is 10 or 11 && pet.Modules.MoneyEnabled) FinancePage(pet, page);
            if (page == 11 && !settings && pet.Modules.MoneyEnabled && Field<string>("marketTab") == "quotes")
                Quotes(pet.Town);
            AttachPreview(pet, page);
            ChoiceRows(list);
            ShapeActions(host,list,composer);
            TrackLiveControls(list,page);
            foreach (Panel root in new[] { list, composer })
                controls.AddRange(Parts<FrameworkElement>(root).Where(e => e is Button or TextBox or ComboBox or Slider or CheckBox));
            if (page == 5 && ((Border)host.FindName("Wallet")).Parent is DockPanel header &&
                header.Children.OfType<StackPanel>().FirstOrDefault(e => Id(e) == "chat.pet.tools") is { } tools)
                controls.AddRange(tools.Children.OfType<Button>());
            foreach (var box in Parts<Viewbox>(list))
                if (box.Child != null) controls.AddRange(Parts<Button>(box.Child));
            sheet = Adapt(Manual(page, settings, pet, panel), page, pet, settings);
            string key = page + ":" + sheet.Purpose;
            if (scope != key) previous = null;
            scope = key;
            var notes = Annotate(page, pet);
            if (previous == "") Show(null, false);
            else if (previous != null && notes.FirstOrDefault(n => n.Key == previous) is { } detail) Show(detail, false);
        }
    }
}
