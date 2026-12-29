using System.IO;
using System.Windows;
using System.Windows.Controls;
using PetNest.Infrastructure;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    public static string ConfiguredAssets(string? saved) =>
        StockRole.Find(saved) is { } role ? role.Resolve() :
        !string.IsNullOrWhiteSpace(saved) && Path.IsPathFullyQualified(saved) ? saved : "";

    static bool HasLook(Window host) => (bool)host.GetType().GetProperty("HasAvatar", Instance)!.GetValue(host)!;

    static LocalPack CurrentPack(Window host)
    {
        var avatar = Sunrise.Read<Window>(host, "avatar");
        var animation = avatar.GetType().GetProperty("Animator")!.GetValue(avatar)!;
        return (LocalPack)animation.GetType().GetProperty("Pack")!.GetValue(animation)!;
    }

    static string PackSummary(LocalPack pack)
    {
        const string usage = "只读原目录，移动后需重新选择。";
        if (pack.Menu.Count > 0) return usage + $"「外观与动作」中有 {pack.Menu.Count} 个点播动作。";
        return usage + (PetNest.Tides.AnimationLayout.MenuFile(pack.Root) == null ?
            "未提供点播菜单，不影响待机播放。" : "未读到点播动作，请检查 file/action-menu.json 的内容。");
    }

    static bool MissingLook(Window host)
    {
        var key = Sunrise.Option<string?>(host, "SkinKey");
        return !Sunrise.Read<bool>(host, "demo") && !HasLook(host) && (key == null ? !string.IsNullOrWhiteSpace(Sunrise.Option<string?>(host, "Assets")) : key != "builtin");
    }

    // 日常页只展示正在使用的形象及其实际动作。目录与版本库仅在资源管理页出现。
    static void DailyAppearance(Window host, StackPanel list, Button path)
    {
        if (TopRow(list, path) is not { } start || Sunrise.Read<TextBlock?>(host, "diagnostics") is not { } meter) return;
        int index = list.Children.IndexOf(start), end = list.Children.IndexOf(meter);
        if (end <= index) return;
        list.Children.RemoveRange(index, end - index);
        string look = ((TextBlock)host.FindName("SkinLabel")).Text;
        bool active = HasLook(host);
        var pack = CurrentPack(host);
        bool single = pack.Skin is { FrameCount: <= 1 };
        if (!active || single || pack.Menu.Count <= 1)
            Detach(FindAction(list, "动作变化 · 开") ?? FindAction(list, "动作变化 · 关"));
        if ((single || active && pack.Menu.Count == 0) && TopRow(list, Labeled(list, "动作点播")) is { } clips)
        {
            int from = list.Children.IndexOf(clips);
            list.Children.RemoveRange(from, list.Children.Count - from);
        }
        string detail = MissingLook(host) && StockRole.Find(Sunrise.Option<string?>(host,"Assets"))!=null ?
            "内置动画不完整。请在「形象与动画」重新选择角色。" :
            MissingLook(host) ? "原外观不可用，已切回点点。请检查动画包目录。" :
            single ? "静态立绘。可用原画制作动作。" :
            active && pack.Menu.Count > 0 ? $"下方可点播 {pack.Menu.Count} 个动作。" :
            active ? "当前外观没有可点播的动作。" : "在「形象与动画」中切换角色或制作动画。";
        var manage=ResourceButton(host,list,"形象与动画","look.manage",()=>ShowResource(host,ResourcePart.Look));
        var current = Paper(Entry("boat", "当前外观  ·  " + look, detail,manage), 15);
        Name(current, "当前外观", "look.current");
        list.Children.Insert(index, current);
    }

    // 切回内置角色不会遗忘用户登记过的动画包。再次使用时才检查文件，移除记录不删除文件。
    static void SavedAnimation(Window host, StackPanel list)
    {
        string Saved()
        {
            var selected=Sunrise.Option<string?>(host,"Assets");
            if(StockRole.Find(selected)!=null)return Closet(host).Book.PreviousPack is { } previous &&
                Path.IsPathFullyQualified(previous)?previous:"";
            return Sunrise.Option<string?>(host,"SkinKey")==null?"":ConfiguredAssets(selected);
        }
        string saved=Saved();
        if(saved.Length==0)return;
        var feedback = Text("", 12, "Amber", true, 6);
        feedback.Visibility = Visibility.Collapsed;
        var apply = ResourceButton(host, list, "使用此包", "look.resume", () =>
        {
            if (Sunrise.Read<bool>(host, "skinBusy") || saved != Saved()) return;
            try { UseAnimation(host, CheckAnimation(saved)); }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                feedback.Visibility = Visibility.Visible;
                feedback.Text = (ex is InvalidDataException ? ex.Message : "原目录不可用，请重新选择动画包。") + " 当前形象未更改。";
                Reveal(host, feedback, false);
            }
        });
        var forget = ResourceButton(host, list, "移除记录", "look.forget", () =>
        {
            if (saved != Saved()) return;
            if(StockRole.Find(Sunrise.Option<string?>(host,"Assets"))!=null)
            {
                var cabinet=Closet(host);
                cabinet.Save(cabinet.Book with {PreviousPack=null});
                RenderSettings(host);
                return;
            }
            var prefs = Sunrise.Read<object>(host, "prefs");
            var property = prefs.GetType().GetProperty("Assets")!;
            property.SetValue(prefs, null);
            try { Sunrise.Read<Action>(host, "persist")(); }
            catch { property.SetValue(prefs, saved); throw; }
            RenderSettings(host);
        });
        forget.ToolTip = "仅移除目录记录，不删除文件。";
        var folder=Text(Path.GetFileName(Path.TrimEndingDirectorySeparator(saved)),13);
        if(string.IsNullOrWhiteSpace(folder.Text))folder.Text=saved;
        folder.TextWrapping=TextWrapping.NoWrap;
        folder.TextTrimming=TextTrimming.CharacterEllipsis;
        folder.ToolTip=saved;
        Name(folder,"已保存的动画目录","look.saved");
        var savedRow=IconRow(null,Stack(Text("已保存的动画包",14,"Ink",true),folder),Flow(apply,forget));
        list.Children.Add(Paper(Stack(savedRow,feedback),15));
    }

    static void LookSetup(Window host, StackPanel list, bool demo)
    {
        if (FindAction(list, "动画包目录") is not { } path ||
            TopRow(list, Labeled(list, "自有立绘")) is not { } header ||
            Sunrise.Read<TextBlock?>(host, "diagnostics") is not { } meter)
            throw new InvalidOperationException("找不到外观管理入口。");
        var library = list.Children.OfType<FrameworkElement>().SkipWhile(e => e != header)
            .Skip(1).TakeWhile(e => e != meter).ToArray();
        var png = Detach(FindAction(list, demo ? "预览 PNG" : "导入 PNG"));
        var manifest = Detach(FindAction(list, demo ? "预览清单" : "安装清单"));
        var reset = Detach(FindAction(list, "内置点点"));
        Detach(path);
        list.Children.Clear();
        string look = ((TextBlock)host.FindName("SkinLabel")).Text;
        bool active = HasLook(host), missing = MissingLook(host);
        if (reset != null) ButtonText(reset, "换回点点", "look.builtin");
        string detail = missing && StockRole.Find(Sunrise.Option<string?>(host,"Assets")) is { } lost ?
            lost.Name+"的动画不完整。重新选择角色可在本机补齐。" :
            missing ? "原外观不可用，当前显示内置点点。请重新加载或改用内置形象。" :
            !active ? "内置形象，不需要额外文件。" :
            StockRole.Find(Sunrise.Option<string?>(host,"Assets")) is { } role && Sunrise.Option<string?>(host,"SkinKey")==null ?
                $"内置角色 · {role.Trade} · {CurrentPack(host).Menu.Count} 个动作" :
            CurrentPack(host) is { Skin: null } pack ? PackSummary(pack) :
            "已从当前档案的外观库加载。";
        var current = Paper(Entry("boat", "当前外观  ·  " + look, detail, active || missing ? reset : null), 15);
        Name(current, "当前外观", "look.current");
        list.Children.Add(current);
        if (Sunrise.Read<bool>(host, "skinBusy"))
        {
            foreach (var child in library) list.Children.Add(child);
            return;
        }
        CompanionCards(host,list);
        if (!demo) SavedAnimation(host, list);
        if (png == null || manifest == null) throw new InvalidOperationException("外观素材入口不可用。");
        var make=ResourceButton(host,list,"制作动画","look.make",()=>ShowResource(host,ResourcePart.Maker));
        Primary(make);
        list.Children.Add(Paper(Entry("star","从立绘制作动画","日常 18 段，完整 106 段。可用独立视觉模型，也可导出提示词。",make),15));
        list.Children.Add(Section(demo ? "预览素材" : "导入素材"));
        var formats = new StackPanel();
        void Format(string title, string text, Button button, string name, string id, string label = "",
            params (string Key, string Value)[] rows)
        {
            ButtonText(button, name, id);
            button.Style = Chrome.Get("HarborButton");
            button.FontSize = 13;
            button.ClearValue(Control.BackgroundProperty);
            button.ClearValue(Control.ForegroundProperty);
            button.MinHeight = 32;
            button.Margin = new Thickness();
            if (formats.Children.Count > 0) formats.Children.Add(Rule(12));
            formats.Children.Add(InputGuide(host, list, id, title, text, button, label, rows));
        }
        Format("单张立绘", "透明背景的正方形 PNG，边长 16–2048 像素，最多 4 MiB。" +
            (demo ? "退出体验档后还原。" : ""),
            png, demo ? "预览 PNG…" : "导入并使用 PNG…", "look.png");
        Format("外观清单", "选清单文件（如 appearance.json），配套的 PNG 留在原位。",
            manifest, demo ? "预览清单…" : "导入并使用清单…", "look.manifest", "清单示例",
            ("appearance.json   +   idle/000.png", "先解压整个外观包。清单中的路径从它所在的文件夹算起，不能只复制 JSON。"),
            ("待机绑定示例：idle → rest", "待机片段必须循环。帧图须与画布同尺寸、背景透明。从 0 编号，每帧 20–10000 毫秒。"),
            ("清单和图片大小", "JSON 最多 1,500,000 字节。每张 PNG 最多 4 MiB，所有图片合计最多 96 MiB。"),
            ("author/appearance.example.json", "自制外观可参考程序目录下的这份模板。模板不含图片，需换成自己的帧路径。"));
        var feedback = Text("", 13, "Amber", true, 9);
        feedback.Visibility = Visibility.Collapsed;
        Name(feedback, "动画包检查结果", "look.result");
        var select = ResourceButton(host, list, "选择文件夹…", "look.folder", () => PickAnimation(host, list, feedback));
        Format("动画包", "选解压后含 animations 或 pet 的文件夹。帧图为 384 × 384 的 PNG。",
            select, "选择文件夹…", "look.folder", "目录示例",
            ("animations/a057/frame_0_100.png", "选择 animations 的上一级。a057 是待机动作，至少要有一张 384 × 384 的 PNG，每张不超过 4 MiB。"),
            ("frame_0_100.png  →  frame_1_100.png", "第一个数字从 0 连续编号，第二个是显示毫秒数（10–9999）。每个动作最多 500 帧。"),
            ("pet/角色名/animations/a057/", "也支持这种结构。选包含 pet 的那一层；若有多个角色，选要使用的角色文件夹。"),
            ("file/action-menu.json（可选）", "点播动作的编号（如 a016）要和 animations 里的文件夹同名。只播放待机可省略菜单。JSON 示例见程序目录下的 13-looks.md。"));
        formats.Children.Add(feedback);
        list.Children.Add(Paper(formats, 17));
        list.Children.Add(Text(demo ? "体验档只预览，不安装素材。退出后恢复原样。" :
            "PNG 和清单外观会复制到当前档案。动画包只读原目录，加载后请不要移动。", 12, bottom: 11));
        foreach (var child in library.Skip(1)) list.Children.Add(child);
    }
}
