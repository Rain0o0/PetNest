using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PetNest.Contracts;
using PetNest.Providers;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    enum ResourcePart { None, Index, Look, Model, Voice, Addons, Presets, Maker }

    sealed class ResourceView
    {
        internal ResourcePart Part;
        internal CancellationTokenSource? LoadingRole;
        internal Backend? DraftProvider;
        internal Dictionary<Backend, (string Model, string Endpoint)> Drafts = [];
        internal string? Folder;
        internal bool ImportOpen;
        internal bool RestorePreset;
        internal string? DraftTitle, DraftNick, DraftNote;
        internal string? EditPreset, CheckingPreset, RemovePreset;
        internal string? ExpandedFormat;
        internal Action? CollapseFormat;
        internal string Status = "";
        internal int Owner => Part switch { ResourcePart.Look or ResourcePart.Maker => 6, ResourcePart.Model => 7, ResourcePart.Voice => 8, _ => 9 };
    }

    static readonly ConditionalWeakTable<Window, ResourceView> resources = new();
    static ResourcePart CurrentResource(Window host) => resources.TryGetValue(host, out var view) ? view.Part : ResourcePart.None;
    static void RenderSettings(Window host) => host.GetType().GetMethod("Render", Instance)!.Invoke(host, [false]);

    static void LeaveResources(Window host)
    {
        if (!resources.TryGetValue(host, out var view)) return;
        if (view.Part==ResourcePart.Maker && studios.TryGetValue(host,out var maker))maker.Leave();
        view.LoadingRole?.Cancel();
        if (view.Part == ResourcePart.Look && Sunrise.Read<bool>(host, "skinBusy"))
            Sunrise.Read<CancellationTokenSource?>(host, "loadingSkin")?.Cancel();
        if (view.Part == ResourcePart.Addons && Sunrise.Read<bool>(host, "showPackages"))
            host.GetType().GetMethod("ClosePackages", Instance)!.Invoke(host, null);
        resources.Remove(host);
    }

    // 保留原页面作为操作宿主，让安装进度、取消、锁屏与档案切换沿用原生命周期。
    static void ShowResource(Window host, ResourcePart part)
    {
        var nav = (ListBox)host.FindName("Nav");
        LeaveResources(host);
        var view = resources.GetOrCreateValue(host);
        view.Part = part;
        if (view.Owner == 6) host.GetType().GetField("editGestures", Instance)!.SetValue(host, false);
        if (view.Owner == 9) host.GetType().GetField("support", Instance)!.SetValue(host, null);
        if (part == ResourcePart.Addons)
        {
            try { host.GetType().GetMethod("OpenPackages", Instance)!.Invoke(host, null); }
            catch
            {
                view.Part = ResourcePart.Index;
                throw;
            }
        }
        else if (nav.SelectedIndex == view.Owner) RenderSettings(host);
        else nav.SelectedIndex = view.Owner;
    }

    static void ResourceTab(Window host, int selected, bool moduleSettings)
    {
        if (resources.TryGetValue(host, out var view))
        {
            if (view.Owner != selected || moduleSettings) LeaveResources(host);
            else if (view.Part == ResourcePart.Addons && !Sunrise.Read<bool>(host, "showPackages"))
                view.Part = ResourcePart.Index;
        }
        if (selected is < 6 or > 9 || moduleSettings) return;
        var tabs = (WrapPanel)host.FindName("SubPages");
        if (tabs.Children.Count == 0) return;
        bool active = CurrentResource(host) != ResourcePart.None;
        if (active)
            foreach (var tab in tabs.Children.OfType<Button>())
            {
                AutomationProperties.SetItemStatus(tab, "");
                tab.SetResourceReference(Control.ForegroundProperty, "Ink");
                tab.SetResourceReference(Control.BorderBrushProperty,"ButtonLine");
            }
        var open = new Button
        {
            Content = "外部资源", ToolTip = "管理另行准备的形象、动画、声库、模型与扩展",
            Style = (Style)host.FindResource("PageTab"), Margin = new Thickness(0, 0, 5, 0)
        };
        Name(open, "外部资源", "resources.tab");
        AutomationProperties.SetItemStatus(open, active ? "当前页面" : "");
        open.SetResourceReference(Control.ForegroundProperty, active ? "Mint" : "Ink");
        if (active) open.SetResourceReference(Control.BorderBrushProperty, "Mint");
        else open.SetResourceReference(Control.BorderBrushProperty,"ButtonLine");
        open.Click += (_, _) =>
        {
            if (open.Parent == tabs) ShowResource(host, ResourcePart.Index);
        };
        tabs.Children.Add(open);
    }

    static Button ResourceButton(Window host, StackPanel list, string label, string id, Action action)
    {
        Button button = null!;
        button = ChatButton(label, id, () =>
        {
            if (!list.IsAncestorOf(button)) return;
            try { action(); }
            catch (Exception ex)
            {
                host.GetType().GetMethod("Notice", Instance)!.Invoke(host, [ex.GetBaseException().Message, true]);
            }
        });
        button.Margin = new Thickness();
        button.MinHeight = 32;
        button.FontSize = 13;
        return button;
    }

    static Button? Detach(Button? button)
    {
        if (button?.Parent is Panel parent) parent.Children.Remove(button);
        return button;
    }

    static bool ComposeResources(Window host, StackPanel list)
    {
        if (!resources.TryGetValue(host, out var view)) return false;
        bool demo = Sunrise.Read<bool>(host, "demo");
        view.CollapseFormat = null;
        var title = (TextBlock)host.FindName("PageTitle");
        var hint = (TextBlock)host.FindName("PageHint");
        (title.Text, hint.Text) = view.Part switch
        {
            ResourcePart.Presets => ("搭配预设", "整套切换形象、声线和聊天模型，保留手记与养成进度。"),
            ResourcePart.Model => ("聊天模型", "选择服务并保存连接，下次对话使用新模型。"),
            ResourcePart.Voice => ("朗读声库", "使用 Windows 语音不需要另装声库。"),
            ResourcePart.Look => ("形象与动画", "选择内置角色，导入动画包，或用立绘制作动作。"),
            ResourcePart.Maker => ("制作动画", WorkshopFor(host).ShowModel?"动画模型与聊天模型分别配置。":"先试做一个动作，核对表情和手势，再生成整包。"),
            ResourcePart.Addons => ("内容与扩展", "扩展按版本授权，安装后可单独启用。"),
            _ => ("外部资源", demo ? "体验档退出后不保存配置。" :
                "按当前档案配置。不添加资源也能使用内置功能。")
        };
        switch (view.Part)
        {
            case ResourcePart.Index:
                ResourceIndex(host, list);
                return true;
            case ResourcePart.Presets:
                PresetSetup(host,list,view);
                break;
            case ResourcePart.Maker:
                WorkshopFor(host).View(list);
                return true;
            case ResourcePart.Look:
                LookSetup(host, list, demo);
                break;
            case ResourcePart.Model:
                ModelSetup(host, list, view);
                break;
            case ResourcePart.Voice:
                VoiceSetup(host, list, view);
                break;
            case ResourcePart.Addons:
                ExtensionSetup(host, list, view);
                if (FindAction(list, "返回存档") is { } close) ButtonText(close, "返回外部资源", "resources.back");
                return true;
        }
        var back = ResourceButton(host, list, "返回外部资源", "resources.back", () => ShowResource(host, ResourcePart.Index));
        back.Margin = new Thickness(0, 0, 0, 12);
        back.HorizontalAlignment = HorizontalAlignment.Left;
        list.Children.Insert(0, back);
        return true;
    }

    static void ExtensionSetup(Window host, StackPanel list, ResourceView view)
    {
        if (FindAction(list, "安装或更新") is not { Parent: Panel row } install ||
            TopRow(list, install) is not { } origin) return;
        int index = row.Children.IndexOf(install);
        row.Children.Remove(install);
        var toggle = ResourceButton(host, list, view.ImportOpen ? "收起安装说明" : "添加外部扩展", "extension.expand", () =>
        {
            view.ImportOpen = !view.ImportOpen;
            QueueTarget(host, view.ImportOpen ? "form.extension" : "extension.expand");
            RenderSettings(host);
        });
        AutomationProperties.SetItemStatus(toggle, view.ImportOpen ? "已展开" : "已收起");
        toggle.Margin = new Thickness(0, 0, 6, 5);
        row.Children.Insert(index, toggle);
        if (!view.ImportOpen) return;
        ButtonText(install, "导入扩展清单…", "extension.import");
        var details = Paper(InputGuide(host, list, "extension", "安装或更新外部扩展",
            "选作者提供的 JSON 清单（.json）。不要选压缩包、外观清单或程序。", install, "文件说明",
            ("内容扩展 · 例如 cards.json", "选扩展目录里的 JSON 清单，内含编号、版本、权限、内容和校验值。上限 24 KiB、8192 个字符。"),
            ("程序扩展 · JSON 清单 + PetNestAddon.exe", "安装时只选清单。授权后，每次运行再选同一版本配套的程序，核对来源后确认。"),
            ("练习进度 · .petcards", "恢复卡片位置用下方「合并进度」，不是安装扩展。生活备份则在「存档与诊断」恢复。")), 15);
        Name(details, "外部扩展安装", "form.extension");
        list.Children.Insert(list.Children.IndexOf(origin) + 1, details);
    }

    static void ResourceIndex(Window host, StackPanel list)
    {
        list.Children.Clear();
        var model = Sunrise.Option<ChatOptions>(host, "Chat");
        var voice = Sunrise.Option<object>(host, "Voice");
        string folder = LibraryRoot(voice);
        bool added = folder.Length != 0;
        bool valid = added && HasLibrary(folder);
        bool speaks = IsLibraryVoice(voice);
        bool usesModel = model.Provider != Backend.Offline;
        bool keyMissing = usesModel && model.IsCloud && !Sunrise.Read<ModelGateway>(host, "gateway").HasCloudKey;
        string look = ((TextBlock)host.FindName("SkinLabel")).Text;
        bool dressed = HasLook(host), missing = MissingLook(host);
        void Item(ResourcePart part, string icon, string name, string detail, string action)
        {
            var open = ResourceButton(host, list, action, "resources." + part.ToString().ToLowerInvariant(), () => ShowResource(host, part));
            AutomationProperties.SetName(open, action + " · " + name);
            var card=Paper(Entry(icon,name,detail,open),11);
            card.Margin=new Thickness(0,0,0,6);
            list.Children.Add(card);
        }
        Item(ResourcePart.Presets, "star", "搭配预设", PresetSummary(host), "管理预设");
        Item(ResourcePart.Look, "boat", "形象与动画", missing ? "原外观不可用，当前显示内置点点。" :
            dressed ? "当前使用：" + look : "换个内置角色，导入动画包，或用立绘制作动作。", "管理外观");
        Item(ResourcePart.Voice, "sound", "朗读声库", !added ? "未添加，仍可用 Windows 语音。" :
            !valid ? "原声库不可用，请检查目录。" : speaks ? "已启用本地声库。" : "已添加。可在「语音与主动」中选用。", "管理声库");
        Item(ResourcePart.Model, "mail", "聊天模型", usesModel ? "已配置：" + model.Model + (keyMissing ? " · 未填密钥" : "") :
            "本地手记 · 可查课程、物品和收支", "管理连接");
        Item(ResourcePart.Addons, "library", "内容与扩展", "查看内置内容包，管理已安装的扩展和运行权限。", "管理扩展");
    }
}
