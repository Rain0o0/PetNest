using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly ConditionalWeakTable<Window, HashSet<string>> disclosures = new();

    static Button Disclosure(Window host, StackPanel list, string key, string closed, string expanded, out bool visible)
    {
        var options = disclosures.GetOrCreateValue(host);
        bool open = visible = options.Contains(key);
        string target = key + ".expand";
        Button? button = null;
        button = ChatButton(open ? expanded : closed, target, () =>
        {
            if (button == null || !list.IsAncestorOf(button)) return;
            if (open) options.Remove(key); else options.Add(key);
            QueueTarget(host, open ? target : key switch
            {
                "speech" => "voice.submit",
                "input" => "免按住",
                "gpu" => "vram.submit",
                "keys" => "form.shortcuts",
                _ => target
            });
            host.GetType().GetMethod("Render", Instance)!.Invoke(host, [true]);
        });
        button.Margin = new Thickness();
        button.HorizontalAlignment = HorizontalAlignment.Right;
        AutomationProperties.SetItemStatus(button, open ? "已展开" : "已收起");
        return button;
    }

    static TextBlock? Labeled(UIElement scope, string text) =>
        Parts<TextBlock>(scope).FirstOrDefault(t => t.Text.StartsWith(text, StringComparison.Ordinal));

    static void FoldRows(Window host, StackPanel list, string key, string title, string copy, string action, string undo,
        FrameworkElement? first, FrameworkElement? last, bool replaceFirst = false)
    {
        if (TopRow(list, first) is not { } start || TopRow(list, last) is not { } end) return;
        int index = list.Children.IndexOf(start), count = list.Children.IndexOf(end) - index + 1;
        if (count < 1) return;
        var more = Disclosure(host, list, key, action, undo, out bool shown);
        bool pending = list.Children.OfType<FrameworkElement>().Skip(index).Take(count)
            .Any(piece => Parts<TextBox>(piece).Any(f => AutomationProperties.GetItemStatus(f) == "未保存"));
        if (!shown) list.Children.RemoveRange(index, count);
        else if (replaceFirst) list.Children.Remove(start);
        var text = Stack(Text(title, 14, "Ink", true),
            Text(!shown && pending ? "有尚未应用的更改" : copy, 12, !shown && pending ? "Amber" : "Hint", false, 3));
        var header = Paper(new Pair(text, more, 170), 13);
        Name(header, title, "disclosure." + key);
        list.Children.Insert(index, header);
    }

    static void VoicePreferences(Window host, StackPanel list)
    {
        VoiceSource(host, list);
        if (FindAction(list, "体验档 · 仅内存") is { Parent: Panel actions } demo)
            actions.Children.Remove(demo);
        if (FindAction(list, "清理") is { } clear) ButtonText(clear, "清空语音缓存", "speech.clear");
        if ((FindAction(list, "仅内存") ?? FindAction(list, "落盘 · 开")) is { } disk)
        {
            bool keep = disk.Content as string == "落盘 · 开";
            ButtonText(disk, keep ? "保存到本机 · 开" : "保存到本机 · 关", "speech.cache");
            disk.ToolTip = "关闭后改用内存，确认后会清除已保存的语音。";
        }
        if (Labeled(list, "当前不生成语音") is { } off)
        {
            if (FindAction(list, "关闭") is { } disable) ButtonText(disable, "不朗读", "speech.off");
            FoldRows(host, list, "speech", "朗读已关闭", "可调整语速、音量和重播方式。",
                "朗读设置", "收起朗读设置", off, FindAction(list, "按需朗读"), true);
        }
        SpeechHeader(host,list);
        if ((FindAction(list, "启用入口") ?? FindAction(list, "关闭入口")) is { } mic)
        {
            bool enabled = mic.Content as string == "关闭入口";
            ButtonText(mic, enabled ? "关闭听写" : "启用听写", "input.enable");
            if (Labeled(list, "麦克风入口") is { } device) device.Text = enabled ? "听写已启用" : "听写已关闭";
            if (Labeled(list, "按 F8 开始听写") is { } note)
                note.Text = enabled ? "按 F8 开始或结束，Esc 取消。识别结果放进聊天草稿。" : "启用后可用 F8 把语音转成聊天草稿。";
            if (!enabled && (FindAction(list, "保存听写参数") ?? FindAction(list, "免按住")) is { } last)
                FoldRows(host, list, "input", "说话与停顿", "按住说话，或停顿后自动结束。",
                    "听写设置", "收起听写设置", Labeled(list, "听写方式"), last);
        }
        if (FindAction(list, "模拟决策") is { } check)
        {
            ButtonText(check, "检查触发条件", "voice.check");
            check.ToolTip = "只检查本次能否搭话，不截屏，也不请求模型回复。";
        }
        if (FindAction(list, "设置显存上限") is { } limits)
            FoldRows(host, list, "gpu", "显存上限", "显存占用超过上限时暂停主动搭话，不影响手动聊天。",
                "调整上限", "收起上限设置", limits, limits);
        ContactHeader(host,list);
    }

    sealed class OnlyRenderError : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is string line && line.Length != 0 && !line.Contains("像素缓存") ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    static void AppearancePreferences(Window host, StackPanel list)
    {
        if (FindAction(list, "动画包目录") is not { } path) return;
        DailyAppearance(host, list, path);
        foreach (var gauge in Parts<Slider>(list))
        {
            string name = AutomationProperties.GetName(gauge);
            if (name is not ("桌宠大小" or "透明度")) continue;
            Name(gauge, name, name == "桌宠大小" ? "look.size" : "look.transparency");
            gauge.ToolTip = name == "桌宠大小" ? "96–480 个逻辑像素。方向键微调。" : "0% 为不透明，数值越高，桌宠越淡。";
            if (!SystemParameters.HighContrast) gauge.Style = Chrome.Get("SailGauge");
        }
        if (FindAction(list, "恢复默认") is { } reset)
        {
            ButtonText(reset, "重置大小和透明度", "look.reset");
            reset.ToolTip = "恢复到 236 像素、透明度 0%，不改变外观或鼠标操作。";
        }
        if (Sunrise.Read<TextBlock?>(host, "diagnostics") is { } info)
            info.SetBinding(UIElement.VisibilityProperty, new Binding("Text") { Source = info, Converter = new OnlyRenderError() });
    }

    static void MaintenancePreferences(Window host, StackPanel list)
    {
        if (Labeled(list, "只读取可信备份") is { } restore)
            restore.Text = "选择 .petlife 文件（最多 64 MiB），校验后可切换到新档案。";
        if (FindAction(list, "版本中心") is not { } editions) return;
        ((TextBlock)host.FindName("PageHint")).Text = "恢复备份会新建档案，原存档不变。";
        if (Labeled(list, "仅导出生活进度") is { } summary && Labeled(list, "保留养成") is { } scope)
        {
            bool notes = Sunrise.Read<bool>(host, "includeNotes");
            summary.Text = notes ? "生活进度和已确认的偏好" : "生活进度";
            scope.Text = "备份含养成、账本、旅行、小镇和自定义课题，不含聊天、私人待办和设置。\n"+
                (WithBooks(host)?"附上明信片、旅行护照、研习和游戏纪录。":"不附手册，明信片、护照、研习和游戏纪录留在原档案。");
        }
        if (Labeled(list, "本机状态与观察条件") is { } diagnostics) diagnostics.Text = "预览诊断信息";
        if (Labeled(list, "先预览再选择是否另存") is { } privacy) privacy.Text = "诊断报告记录版本、功能开关和运行情况。恢复存档请用 .petlife 备份。";
        if (Labeled(list, "不截图、不生成") is { } inspectCopy) inspectCopy.Text = "查看屏幕、语音和模型的可用状态。";
        if (Parts<TextBlock>(list).FirstOrDefault(t => t.Text == "已使用" && t.Parent is DockPanel) is { } active) active.Text = "当前档案";
        if (FindAction(list, "重置面板") is { } center) ButtonText(center, "面板移回主屏", "storage.center");
        if ((FindAction(list, "未发草稿保存 · 开") ?? FindAction(list, "未发草稿保存 · 关")) is { } drafts)
            ButtonText(drafts, drafts.Content as string == "未发草稿保存 · 开" ? "保存聊天草稿 · 开" : "保存聊天草稿 · 关", "storage.draft");
        if (Labeled(list, "开启后，下次启动仍可接着写") is { } copy)
        {
            copy.Margin = new Thickness(0, 0, 0, 11);
        }
        if (TopRow(list, FindAction(list, "打开工坊")) is { } manage) list.Children.Remove(manage);
        if (FindAction(list, "检查") is { } inspect) ButtonText(inspect, "运行检查", "storage.inspect");
        if (Labeled(list, "当前加载  /") is { } version && TopRow(list, version) is { } line &&
            Labeled(line, "磁盘版本  /") is { } installed && installed.Text.EndsWith("版本一致", StringComparison.Ordinal) &&
            TopRow(list, editions) is { } editionRow && FindAction(list, "重启程序") is { Parent: DockPanel origin } restart &&
            TopRow(list, restart) is Border { Child: DockPanel main } device && main == origin &&
            Labeled(main, "PetNest  ·") is { Parent: StackPanel title } label && editions.Parent is Panel editionActions)
        {
            editionActions.Children.Remove(editions);
            main.Children.Remove(restart);
            main.Children.Remove(title);
            label.Text = version.Text.Replace("当前加载  /  ", "PetNest  ·  ");
            label.ToolTip = "当前运行版本与磁盘一致。切换版本不会移动生活档案。";
            editions.ToolTip = "查看本机版本或安装其他版本。生活档案单独保存。";
            device.Child = new Pair(title, Flow(editions, restart), 192, 8);
            list.Children.Remove(editionRow);
            list.Children.Remove(line);
        }
        if (Labeled(list, "面板快捷键") is not { } heading || TopRow(list, heading) is not { } header ||
            Labeled(list, "Ctrl+1 今天") is not { } dump) return;
        int index = list.Children.IndexOf(header);
        list.Children.Remove(header);
        list.Children.Remove(dump);
        var open = Disclosure(host, list, "keys", "查看快捷键", "收起快捷键", out bool expanded);
        var keyboard = Stack(new Pair(Text("面板快捷键", 14, "Ink", true), open, 145));
        if (expanded)
        {
            var all = new WrapPanel();
            foreach (var (key, text) in new[]
            {
                ("Ctrl+1", "今天"), ("Ctrl+2", "聊天"), ("Ctrl+3", "外观"), ("Ctrl+4", "专注与日程"),
                ("Ctrl+5", "诊断"), ("Ctrl+M", "停止朗读"), ("F1", "本页指南"), ("F6", "切换导航与正文"),
                ("F8", "开始或结束听写"), ("Esc", "收起指南或取消听写")
            })
            {
                var shortcut = Text(key, 13, "Mint", true);
                shortcut.Width = 72;
                var row = new DockPanel { Width = 240, Margin = new Thickness(0, 3, 4, 3) };
                row.Children.Add(shortcut);
                row.Children.Add(Text(text, 13, "Ink"));
                all.Children.Add(row);
            }
            keyboard.Children.Add(Rule(10));
            keyboard.Children.Add(all);
        }
        var shortcuts = Paper(keyboard, 13);
        Name(shortcuts, "面板快捷键", "form.shortcuts");
        list.Children.Insert(index, shortcuts);
    }
}
