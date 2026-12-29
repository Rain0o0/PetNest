using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record PendingField(string Original, string Pending);
    static readonly ConditionalWeakTable<Window, Dictionary<string, PendingField>> unsaved = new();

    static void ButtonText(Button button, string caption, string key)
    {
        button.Content = caption;
        Name(button, caption, key);
    }

    static Button? FindAction(UIElement scope, string caption) =>
        Parts<Button>(scope).FirstOrDefault(b => b.Content as string == caption);

    static FrameworkElement? TopRow(StackPanel list, FrameworkElement? element)
    {
        while (element != null && element.Parent != list) element = element.Parent as FrameworkElement;
        return element;
    }

    // 复用原控件与提交逻辑，只让同一组输入、说明和按钮共享边界。
    static Border? Frame(StackPanel list, string key, string title, FrameworkElement? first, FrameworkElement? last, bool flatten = false)
    {
        if (TopRow(list, first) is not { } start || TopRow(list, last) is not { } end) return null;
        int index = list.Children.IndexOf(start), count = list.Children.IndexOf(end) - index + 1;
        if (index < 0 || count < 1) return null;
        var stack = Stack();
        for (int i = 0; i < count; i++)
        {
            var child = (FrameworkElement)list.Children[index];
            list.Children.RemoveAt(index);
            if (flatten && child is Border { Child: FrameworkElement inner } card)
            {
                card.Child = null;
                child = inner;
            }
            if (i != 0 && flatten && (key is "gestures" or "dictation") && child is not WrapPanel && child.Visibility == Visibility.Visible)
                stack.Children.Add(Rule(key == "gestures" ? 7 : 10));
            if (i == 0 && child is DockPanel && key != "gestures") child.Margin = new Thickness(0, 0, 0, 8);
            if (child is WrapPanel && i == count - 1) child.Margin = new Thickness(0, i == 0 ? 0 : 6, 0, 0);
            stack.Children.Add(child);
        }
        var result = Paper(stack, 14);
        Name(result, title, "form." + key);
        list.Children.Insert(index, result);
        return result;
    }

    static void CommitOnEnter(TextBox field, Button save)
    {
        field.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat || !save.IsEnabled) return;
            e.Handled = true;
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, save));
        };
    }

    // 仅缓存当前窗口显式配置的数字输入；不收集凭证、聊天输入或交易草稿。
    static void TrackFields(Window host, Button save, params TextBox[] fields)
    {
        var local = unsaved.GetOrCreateValue(host);
        var values = fields.Select(x => x.Text).ToArray();
        void Sync()
        {
            bool pending = false;
            for (int i = 0; i < fields.Length; ++i)
            {
                string key = AutomationProperties.GetAutomationId(fields[i]);
                bool edited = values[i] != fields[i].Text;
                if (edited) local[key] = new(values[i], fields[i].Text);
                else local.Remove(key);
                AutomationProperties.SetItemStatus(fields[i], edited ? "未保存" : "");
                pending |= edited;
            }
            if (pending) Primary(save);
            AutomationProperties.SetItemStatus(save, pending ? "未保存" : "");
        }
        foreach (var field in fields)
        {
            string id = AutomationProperties.GetAutomationId(field);
            if (local.TryGetValue(id, out var entry) && entry.Original == field.Text) field.Text = entry.Pending;
            CommitOnEnter(field, save);
        }
        foreach (var field in fields) field.TextChanged += (_, _) => Sync();
        Sync();
    }

    static void FieldRow(WrapPanel row, string key, string[] labels, string caption, string? note = null)
    {
        var inputs = row.Children.OfType<TextBox>().ToArray();
        var actions = row.Children.OfType<Button>().ToArray();
        if (labels.Length != inputs.Length || actions.Length == 0) return;
        var controls = new InputGrid(100, labels.Length);
        row.Children.Clear();
        for (int i = 0; i < inputs.Length; ++i)
        {
            var input = inputs[i];
            input.Margin = new Thickness();
            input.Width = double.NaN;
            Name(input, labels[i], key + ".field." + i);
            controls.Children.Add(FieldLabel(labels[i], input));
        }
        ButtonText(actions[0], caption, key + ".submit");
        if (key is "market" or "order")
            foreach (var action in actions) action.MinWidth = 86;
        var buttons = Flow(actions);
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        var group = new Pair(controls, buttons, Math.Min(3, inputs.Length) * 112, 12);
        buttons.VerticalAlignment = VerticalAlignment.Bottom;
        var stack = Stack(group);
        if (note != null) stack.Children.Add(Text(note, 12, top: 8));
        row.Children.Add(stack);
        row.Orientation = Orientation.Vertical;
        row.Margin = new Thickness();
    }

    static void ActivityDescriptions(Window host, StackPanel list)
    {
        foreach (var info in Parts<Button>(list).Where(b => b.Content as string == "工作详情").ToArray())
        {
            if (info.Tag is not Border { Child: TextBlock text } note || note.Parent != list ||
                TopRow(list, info) is not Border { Child: FrameworkElement original } card) continue;
            string? title = Parts<TextBlock>(card).Select(t => t.Text).FirstOrDefault(t => t is "一起专注" or "打个盹");
            if (title == null) continue;
            var (key, caption, start) = title == "一起专注" ? ("home.focus", "专注说明", "开始专注") : ("home.rest", "小憩说明", "打个盹");
            if (FindAction(card, "开始") is { } begin) ButtonText(begin, start, key + ".start");
            note.Child = card.Child = null;
            list.Children.Remove(note);
            text.Margin = new Thickness(0, 9, 0, 0);
            card.Child = Stack(original, text);
            Name(card, title, key + ".card");
            Name(text, text.Text, key + ".detail");
            void Label()
            {
                bool open = text.Visibility == Visibility.Visible;
                ButtonText(info, open ? "收起说明" : caption, key + ".info");
                AutomationProperties.SetItemStatus(info, open ? "已展开" : "已收起");
                if (open) Reveal(host, card, false);
            }
            Label();
            info.Click += (_, _) => Label();
        }
    }

    static void RelatedControls(Window host, StackPanel list, int page, bool settings)
    {
        if (settings || list.Children.Count == 0) return;
        Button? ActionOf(string text) => FindAction(list, text);
        TextBlock? LabelOf(string start) => Parts<TextBlock>(list).FirstOrDefault(t => t.Text.StartsWith(start, StringComparison.Ordinal));
        FrameworkElement? Shift(FrameworkElement? child, int delta)
        {
            if (TopRow(list, child) is not { } row) return null;
            int at = list.Children.IndexOf(row) + delta;
            return at < 0 || at >= list.Children.Count ? null : list.Children[at] as FrameworkElement;
        }

        switch (page)
        {
            case 0:
                if (Sunrise.Option<PetNest.Contracts.ChatOptions>(host, "Chat") is not
                    { Provider: PetNest.Contracts.Backend.Ollama, Reading: PetNest.Contracts.ReadMode.Allow })
                    Detach(ActionOf("让本地模型挑活动 · 关") ?? ActionOf("让本地模型挑活动 · 开"));
                if (ActionOf("收起安排") is { } toggle && TopRow(list, toggle) is { } strip &&
                    TopRow(list, ActionOf("去学堂")) is { } first && list.Children.IndexOf(first) > list.Children.IndexOf(strip))
                {
                    var items = list.Children.OfType<FrameworkElement>().Skip(list.Children.IndexOf(first)).ToArray();
                    list.Children.RemoveRange(list.Children.IndexOf(first), items.Length);
                    int at = list.Children.IndexOf(strip) + 1;
                    foreach (var part in items) list.Children.Insert(at++, part);
                    ActivityDescriptions(host, list);
                }
                if (ActionOf("应用时段") is { Parent: WrapPanel schedule } apply)
                {
                    FieldRow(schedule, "schedule", ["开始时间", "结束时间", "保留精力"], "应用时段");
                    TrackFields(host, apply, Parts<TextBox>(schedule).ToArray());
                    var copy = Shift(schedule, 1) as TextBlock;
                    if (copy != null)
                    {
                        copy.Text = "时段填 0–23，精力填 0–95。修改时段会取消已指定的下一项活动。";
                        copy.Margin = new Thickness(0, 8, 0, 0);
                    }
                    if (Frame(list, "schedule", "活动设置与时段", ActionOf("收起设置"), copy ?? (FrameworkElement)schedule, true) is { Child: StackPanel group })
                    {
                        var switches = group.Children.OfType<WrapPanel>().TakeWhile(row => row != schedule).ToArray();
                        if (switches.Length == 2)
                        {
                            var row = switches[0];
                            foreach (var option in switches[1].Children.Cast<UIElement>().ToArray())
                            {
                                switches[1].Children.Remove(option);
                                row.Children.Add(option);
                            }
                            group.Children.Remove(switches[1]);
                            row.Margin = new Thickness(0, 2, 0, 0);
                        }
                        group.Children.Insert(group.Children.IndexOf(schedule), Rule(8));
                    }
                    if (Shift(ActionOf("看看建议"), 1) is TextBlock reason)
                        reason.Margin = new Thickness(0, 0, 0, 12);
                }
                else if (ActionOf("只看建议") is { } suggest)
                    Frame(list, "activity", "活动设置", ActionOf("收起设置"), suggest, true);
                break;
            case 1:
                if (Frame(list, "subject", "自定义课题", LabelOf("自定义课题  /"), ActionOf("登记课题")) is { } subject)
                {
                    foreach (var line in Parts<DockPanel>(subject))
                    {
                        if (line.Children.OfType<TextBox>().FirstOrDefault() is not { } field ||
                            line.Children.OfType<TextBlock>().FirstOrDefault() is not { } title) continue;
                        Name(field, title.Text, "subject." + title.Text);
                        AutomationProperties.SetLabeledBy(field, title);
                    }
                    ButtonText(FindAction(subject, "登记课题")!, "登记课题", "subject.submit");
                }
                break;
            case 3:
                if (ActionOf("保存方案") is { } save)
                {
                    var plan = Frame(list, "room", "房间方案", LabelOf("保存当前布置"), save, true);
                    if (plan != null && Parts<TextBox>(plan).FirstOrDefault() is { } field) Name(field, "方案名称", "room.plan.name");
                }
                if (ActionOf("放纸船") is { } boat)
                {
                    var letter = Frame(list, "boat", "纸船便笺", LabelOf("寄给未来的自己"), boat, true);
                    if (letter != null && Parts<TextBox>(letter).FirstOrDefault() is { } field) Name(field, "纸船便笺", "boat.text");
                }
                break;
            case 6:
                AppearancePreferences(host, list);
                if (ActionOf("保存手势") is { } gestures)
                {
                    var card = Frame(list, "gestures", "鼠标操作", list.Children[0] as FrameworkElement, gestures, true);
                    if (card != null && Parts<TextBox>(card).FirstOrDefault() is { } hold)
                    {
                        ButtonText(gestures, "保存手势", "gesture.submit");
                        CommitOnEnter(hold, gestures);
                    }
                }
                break;
            case 7:
                ModelLinks(host, list);
                break;
            case 8:
                SoundControls(host, list);
                VoicePreferences(host, list);
                break;
            case 9:
                MaintenancePreferences(host, list);
                if (ActionOf("返回存档") is { } back)
                {
                    string source = Sunrise.Read<bool>(host, "showPackages") ? "管理扩展" : "诊断快照";
                    back.Click += (_, _) =>
                    {
                        if (back.Parent != null && list.IsAncestorOf(back)) return;
                        if (ActionOf(source) is { } entry) Reveal(host, entry, true);
                    };
                }
                if (ActionOf("保存备份") is { Parent: Panel actions } backup &&
                    (ActionOf("包含已确认偏好") ?? ActionOf("不含偏好")) is { } include)
                {
                    list.Children.Remove(include);
                    actions.Children.Remove(backup);
                    var copy = TopRow(list, actions);
                    if (copy == null) break;
                    bool enabled = Sunrise.Read<bool>(host, "includeNotes");
                    ButtonText(include, enabled ? "包含长期偏好 · 开" : "包含长期偏好 · 关", "backup.notes");
                    include.ToolTip = "开启后，已确认的偏好会随生活档案一起导出。";
                    AutomationProperties.SetItemStatus(include, enabled ? "已选中" : "未选中");
                    ButtonText(backup, "保存备份", "backup.submit");
                    var line = Flow(BookSwitch(host,list), include, backup);
                    line.Margin = new Thickness(0, 10, 0, -5);
                    list.Children.Insert(list.Children.IndexOf(copy) + 1, line);
                    if (Frame(list, "backup", "备份生活档案", LabelOf("备份生活档案"), line, true) is { } archive)
                        archive.Margin = new Thickness(0, 10, 0, 10);
                }
                break;
            case 10:
                if (ActionOf("保存") is { Parent: WrapPanel goal })
                {
                    FieldRow(goal, "goal", ["名称", "目标金额", "工资 %"], "保存目标罐");
                    Frame(list, "goal", "目标罐", LabelOf("预留仍是活期"), goal);
                }
                if (ActionOf("存入目标罐") is { Parent: WrapPanel extra })
                {
                    FieldRow(extra, "earmark", ["从活期追加"], "存入目标罐");
                    Frame(list, "earmark", "追加预留", extra, extra);
                }
                if (ActionOf("设置月预算") is { Parent: WrapPanel budget })
                {
                    FieldRow(budget, "budget", ["每月预算（贝壳）"], "设置月预算");
                    Frame(list, "budget", "月预算", budget, Shift(budget, 1) as TextBlock ?? (FrameworkElement)budget);
                }
                if (ActionOf("记下提醒") is { Parent: WrapPanel renewal })
                {
                    FieldRow(renewal, "renew", ["每月几号（1–28）", "预计花费（贝壳）"], "记下提醒");
                    Frame(list, "renew", "每月提醒", LabelOf("提醒事项"), Shift(renewal, 1) as TextBlock ?? (FrameworkElement)renewal);
                }
                if (ActionOf("存入活期") is { Parent: WrapPanel cash })
                {
                    FieldRow(cash, "cash", ["金额（贝壳）"], "存入活期");
                    Frame(list, "cash", "活期转账", cash, cash);
                }
                if (ActionOf("3 天 · 0.6%") is { Parent: WrapPanel deposit })
                {
                    FieldRow(deposit, "deposit", ["定存本金（贝壳）"], "3 天 · 0.6%");
                    Frame(list, "deposit", "定期存款", LabelOf("从钱包认购"), deposit);
                }
                break;
            case 11:
                if (ActionOf("现价买入") is { Parent: WrapPanel market } && ActionOf("挂买单") is { Parent: WrapPanel order })
                {
                    FieldRow(market, "market", ["股数（现价、限价共用）"], "现价买入");
                    FieldRow(order, "order", ["限价（贝壳 / 股）"], "挂买单");
                    Frame(list, "trade", "证券交易", market, order);
                }
                break;
            case 16:
                if (Frame(list, "agenda", "新增提醒", LabelOf("新增提醒"),
                    Parts<FrameworkElement>(list).FirstOrDefault(x => AutomationProperties.GetAutomationId(x) == "agenda.preview") ?? ActionOf("记下待办")) is { } agenda)
                    agenda.Margin = new Thickness(0, 8, 0, 10);
                break;
        }
    }
}
