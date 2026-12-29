using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed class Movement
    {
        internal bool Attached;
        internal int Counter;
        internal Action? Pending;
        internal int Page = -1;
        internal string? Next;
        internal bool Activities, Schedule, HasTimeFields, Subject, ShortShifts, Quotes, Ticket;
    }

    static readonly ConditionalWeakTable<Window, Movement> routes = new();

    // 面板内的按钮只切页，不走从托盘唤出窗口、置前和重排桌面的位置逻辑。
    public static void Navigate(Window host, int page)
    {
        var nav = (ListBox)host.FindName("Nav");
        if (page < 0 || page >= nav.Items.Count) return;
        LeaveResources(host);
        if (!(bool)host.GetType().GetMethod("CanVisit", Instance)!.Invoke(host, [page])!)
        {
            host.GetType().GetField("moduleSettings", Instance)!.SetValue(host, true);
            page = 0;
        }
        if (page == 1 && Sunrise.Read<string>(host, "skill") == "subject")
            host.GetType().GetField("skill", Instance)!.SetValue(host, "code");
        if (page == 12 && nav.SelectedIndex is 0 or 3 or 15)
            host.GetType().GetField("journeyTab", Instance)!.SetValue(host, "plan");
        if (page == 11 && nav.SelectedIndex == 10)
        {
            host.GetType().GetField("marketTab", Instance)!.SetValue(host, "quotes");
            QueueTarget(host, "quote.");
        }
        if (live.TryGetValue(host, out var active))
        {
            if (page == 1) { active.exercise = null; active.seminar = null; }
            if (page == 2) { active.exercise = null; active.workFilter = "open"; }
            if (page == 3) { active.shelfTab = ""; active.shopping = null; }
            if (page == 4) { active.journalView = ""; active.openCard = null; }
            if (page == 13 && nav.SelectedIndex == 14 && active.Get<string>("area") == "dream" && active.Get<string>("workTab") == "make")
            {
                active.planning = null;
                active.recipe = "bento";
                QueueTarget(host, "workshop.recipe.bento");
            }
            if (page == 15) { active.daily = null; active.freeTable = ""; }
        }
        if (page == nav.SelectedIndex) host.GetType().GetMethod("Render", Instance)!.Invoke(host, [false]);
        else nav.SelectedIndex = page;
    }

    public static void PrepareEntry(Window host, int page)
    {
        LeaveResources(host);
        void Change(string field, object? value) => host.GetType().GetField(field, Instance)!.SetValue(host, value);
        live.TryGetValue(host, out var panel);
        switch (page)
        {
            case 0:
                Change("moduleSettings", false);
                break;
            case 1:
                if (panel != null) { panel.exercise = null; panel.seminar = null; }
                if (Sunrise.Read<string>(host, "skill") == "subject") Change("skill", "code");
                break;
            case 2:
                if (panel != null) { panel.exercise = null; panel.workFilter = "open"; }
                break;
            case 3:
                Change("shop", "全部");
                if (panel != null) { panel.shopping = null; panel.shelfTab = ""; }
                break;
            case 6: Change("editGestures", false); break;
            case 9:
                if (Sunrise.Read<object?>(host, "support") != null) Change("support", null);
                break;
            case 12:
                Change("journeyTab", "plan");
                if (panel != null) panel.itinerary = null;
                break;
            case 14:
                Change("area", "neighbours");
                Change("inspected", null);
                if (panel != null) panel.visiting = null;
                break;
            case 15:
                if (panel != null) { panel.daily = null; panel.freeTable = ""; }
                break;
        }
    }

    public static void Catalogue(Window host, int page)
    {
        host.GetType().GetField("shop", Instance)!.SetValue(host, "全部");
        Navigate(host, page);
    }

    static void QueueTarget(Window host, string key) => routes.GetOrCreateValue(host).Next = key;

    // 只有当前渲染批次仍在使用的目标才可滚动。等待 WPF 布局和原有的滚动复位完成。
    static void Reveal(Window host, FrameworkElement target, bool focus, bool top = false, Action? ready = null)
    {
        var move = routes.GetOrCreateValue(host);
        int stamp = ++move.Counter;
        var viewer = (ScrollViewer)host.FindName("Viewer");
        var list = (StackPanel)host.FindName("ContentList");
        move.Pending = () =>
        {
            if (stamp != move.Counter || target.Visibility != Visibility.Visible) return;
            viewer.UpdateLayout();
            if (stamp != move.Counter) return;
            if (list.IsAncestorOf(target) && target.ActualHeight > 0 && viewer.ViewportHeight > 0)
            {
                double height = viewer.ViewportHeight;
                var anchor = target;
                for (FrameworkElement? parent = target; parent != null && parent != list; parent = parent.Parent as FrameworkElement)
                    if (AutomationProperties.GetAutomationId(parent).StartsWith("form.") && parent.ActualHeight <= height - 12)
                    { anchor = parent; break; }
                double y = anchor.TransformToAncestor(list).Transform(new Point()).Y;
                double bottom = y + anchor.ActualHeight;
                double start = viewer.VerticalOffset;
                if (top || y < start || bottom > start + height - 6)
                {
                    double next = top || anchor.ActualHeight > height - 16 ? y - 8 :
                        AutomationProperties.GetAutomationId(anchor) == "room.choices" && y >= start ? bottom - height + 10 :
                        y - Math.Min(72, (height - anchor.ActualHeight) / 2);
                    viewer.ScrollToVerticalOffset(Math.Clamp(next, 0, viewer.ScrollableHeight));
                    viewer.UpdateLayout();
                }
            }
            if (stamp != move.Counter || !host.IsActive || !target.IsVisible) return;
            if (focus && target.Focusable && target.IsEnabled) target.Focus();
            ready?.Invoke();
        };
        if (host.IsVisible)
            host.Dispatcher.BeginInvoke(move.Page == 5 ? DispatcherPriority.Input : DispatcherPriority.Loaded, new Action(() =>
            {
                if (move.Counter == stamp) ApplyLanding(host);
            }));
    }

    internal static void ApplyLanding(Window host)
    {
        var move = routes.GetOrCreateValue(host);
        var pending = move.Pending;
        move.Pending = null;
        pending?.Invoke();
    }

    static void BindDestinations(Window host, int selected, bool moduleSettings)
    {
        var move = routes.GetOrCreateValue(host);
        move.Counter++;
        move.Pending = null;
        bool entered = move.Page != selected;
        move.Page = selected;
        var list = (StackPanel)host.FindName("ContentList");
        var nav = (ListBox)host.FindName("Nav");
        var rail = (ListBox)host.FindName("Rail");
        bool planning = selected == 0 && !moduleSettings && Sunrise.Read<bool>(host, "planningPage");
        bool more = selected == 0 && !moduleSettings && Sunrise.Read<bool>(host, "moreActivities");
        bool timeFields = planning && Sunrise.Daily(host).Enabled;
        var request = move.Next;
        move.Next = null;

        bool quotes = selected == 11 && !moduleSettings && Sunrise.Read<string>(host,"marketTab") == "quotes";
        if (quotes && !entered && !move.Quotes) request ??= "quote.";
        move.Quotes = quotes;
        bool ticket = selected==11 && !moduleSettings && Sunrise.Read<string>(host,"marketTab")=="ticket";
        if (ticket && !move.Ticket && FindAction(list,"挂买单") is { } price)
            Reveal(host,price,false);
        move.Ticket=ticket;
        bool subject = selected == 1 && !moduleSettings && Sunrise.Read<string>(host, "skill") == "subject";
        if (subject && !move.Subject) request ??= "form.subject";
        move.Subject = subject;
        if (selected == 5 && entered && request == null && FindAction(list, "资料权限") is { } entry)
            Reveal(host, entry, false, true);
        if (selected == 0 && !entered && !moduleSettings)
        {
            if (more != move.Activities)
                request = more ? "去学堂" : "更多安排";
            else if (planning != move.Schedule)
                request = planning ? "收起设置" : "活动设置";
            else if (planning && timeFields != move.HasTimeFields)
                request = timeFields ? "收起设置" : "只看建议";
        }
        move.Activities = more;
        move.Schedule = planning;
        move.HasTimeFields = timeFields;
        if (request != null)
        {
            var destination = Parts<FrameworkElement>(list).FirstOrDefault(e =>
                AutomationProperties.GetAutomationId(e) == request ||
                request == "quote." && AutomationProperties.GetAutomationId(e).StartsWith("quote.",StringComparison.Ordinal) ||
                e is Button b && b.Content as string == request);
            if (destination != null) Reveal(host, destination, true, request.StartsWith("form.", StringComparison.Ordinal));
        }

        var pages = (WrapPanel)host.FindName("SubPages");
        foreach (var tab in pages.Children.OfType<Button>())
        {
            if (AutomationProperties.GetItemStatus(tab) != "当前页面") continue;
            tab.ToolTip = "返回「" + tab.Content + "」首页";
        }
        if (move.Attached) return;
        move.Attached = true;
        ListBoxItem? pressed = null;
        rail.PreviewMouseLeftButtonDown += (_, e) =>
        {
            pressed = ItemsControl.ContainerFromElement(rail, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (pressed != rail.SelectedItem) pressed = null;
        };
        rail.PreviewMouseLeftButtonUp += (_, e) =>
        {
            var item = pressed;
            pressed = null;
            if (item != null && item == rail.SelectedItem && item == ItemsControl.ContainerFromElement(rail, e.OriginalSource as DependencyObject))
            {
                e.Handled = true;
                OpenTab(host, nav.SelectedIndex);
            }
        };
    }

    public static void OpenFromShortcut(Window host, int page)
    {
        OpenTab(host, page);
        if (page == 9 && FindAction((StackPanel)host.FindName("ContentList"), "诊断快照") is { } diagnostics)
            Reveal(host, diagnostics, true);
    }

    public static void OpenTab(Window host, int page)
    {
        void SetValue(string field, object? value) => host.GetType().GetField(field, Instance)!.SetValue(host, value);
        live.TryGetValue(host, out var panel);
        bool same = ((ListBox)host.FindName("Nav")).SelectedIndex == page;
        if (CurrentResource(host) == ResourcePart.None && same && (page is 7 or 8 or 16 || page == 6 && !Sunrise.Read<bool>(host, "editGestures") ||
            page == 9 && !Sunrise.Read<bool>(host, "showPackages") && Sunrise.Read<object?>(host, "support") == null))
        {
            ((ScrollViewer)host.FindName("Viewer")).ScrollToTop();
            return;
        }
        switch (page)
        {
            case 0: SetValue("moduleSettings", false); SetValue("planningPage", false); SetValue("moreActivities", false); break;
            case 1: if (Sunrise.Read<string>(host, "skill") == "subject") SetValue("skill", "code"); break;
            case 3: SetValue("shop", "全部"); break;
            case 4: SetValue("journalTab", "recent"); Sunrise.Read<Stack<long>>(host, "journalHistory").Clear(); break;
            case 5 when same:
                var viewer = (ScrollViewer)host.FindName("Viewer");
                if (FindAction((StackPanel)host.FindName("ContentList"), "资料权限") == null) viewer.ScrollToEnd();
                else viewer.ScrollToHome();
                return;
            case 6:
                if (Sunrise.Read<bool>(host, "editGestures")) SetValue("editGestures", false);
                break;
            case 9: host.GetType().GetMethod("ClosePackages", Instance)!.Invoke(host, null); break;
            case 10: SetValue("bankTab", "cash"); break;
            case 11: SetValue("marketTab", "quotes"); break;
            case 12:
                if (panel != null) { panel.itinerary = null; panel.destination = null; }
                SetValue("journeyTab", "plan");
                break;
            case 13:
                if (panel != null) { panel.planning = null; panel.recipe = null; panel.checkOffer = null; }
                SetValue("workTab", "make"); break;
            case 14:
                if (panel != null) panel.visiting = null;
                SetValue("area", "walk"); SetValue("inspected", null); break;
        }
        Navigate(host, page);
    }
}
