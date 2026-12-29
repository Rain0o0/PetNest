using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static string LibraryRoot(object voice) => (string?)voice.GetType().GetProperty("Root")!.GetValue(voice) ?? "";
    static bool IsLibraryVoice(object voice) => voice.GetType().GetProperty("Mode")!.GetValue(voice)?.ToString() == "Feiyu";
    static bool HasLibrary(string path) => !string.IsNullOrWhiteSpace(path) && InspectLibrary(path).Valid;

    // 添加与启用分开。更换正在朗读的目录时必须重新选择声线，不能沿用对旧目录的授权。
    static object RegisterLibrary(object original, string root)
    {
        var type = original.GetType();
        var next = type.GetMethod("<Clone>$")!.Invoke(original, null)!;
        var mode = type.GetProperty("Mode")!;
        if (IsLibraryVoice(original) && (root.Length == 0 || root != LibraryRoot(original)))
            mode.SetValue(next, Enum.Parse(mode.PropertyType, "Off"));
        type.GetProperty("Root")!.SetValue(next, root);
        return next;
    }

    public static void RestoreResources(object prefs)
    {
        var chat = prefs.GetType().GetProperty("Chat")!;
        if (chat.GetValue(prefs) is ChatOptions { Persona: "小鲸鱼，嘴上有点倔却心软。说话自然、简短，能开玩笑，不预设亲密关系。" } original)
            chat.SetValue(prefs, original with { Persona = new ChatOptions().Persona });
        var property = prefs.GetType().GetProperty("Voice")!;
        var voice = property.GetValue(prefs)!;
        if (IsLibraryVoice(voice) && !InspectLibrary(LibraryRoot(voice)).Supports((string?)voice.GetType().GetProperty("Style")!.GetValue(voice)))
        {
            var mode = voice.GetType().GetProperty("Mode")!;
            mode.SetValue(voice, Enum.Parse(mode.PropertyType, "Off"));
        }
    }

    static void VoiceSource(Window host, StackPanel list)
    {
        var voice = Sunrise.Option<object>(host, "Voice");
        if (Labeled(list, "朗读动作") is { } title && TopRow(list,title) is { } motionRow)
        {
            title.Text="说话动画";
            var setting=voice.GetType().GetProperty("SkipStageDirections")!;
            bool skip=(bool)setting.GetValue(voice)!;
            var toggle=ResourceButton(host,list,skip?"跳过旁白 · 开":"跳过旁白 · 关","speech.stage",()=>
            {
                var next=voice.GetType().GetMethod("<Clone>$")!.Invoke(voice,null)!;
                setting.SetValue(next,!skip);
                host.GetType().GetMethod("SetVoice",Instance)!.Invoke(host,[next]);
            });
            if(skip) Primary(toggle);
            string hint=skip ? "双星号里的动作和内心独白在聊天里用浅色括号显示。例如「（点头）好」，只读「好」。" :
                "同时朗读双星号里的动作和内心独白。例如「（点头）好」，会读「点头好」。";
            var card=Paper(Entry(null,"朗读范围",hint,toggle));
            list.Children.Insert(list.Children.IndexOf(motionRow),card);
        }
        string path = LibraryRoot(voice);
        var scan = InspectLibrary(path);
        bool valid = scan.Valid;
        if (FindAction(list, "关闭") is { } disable) ButtonText(disable, "不朗读", "speech.off");
        if (FindAction(list, "Windows 语音") is { } system) Name(system, "Windows 语音", "speech.system");
        foreach (var (label, id) in new[] { ("本地 · 可爱", "library.cute"), ("本地 · 温柔", "library.gentle") })
            if (FindAction(list, label) is { } option)
            {
                if (scan.Supports(id["library.".Length..])) Name(option, label, id);
                else Detach(option);
            }
        if (FindAction(list, "选择目录") is { } choose)
        {
            var row = TopRow(list, choose);
            Detach(choose);
            if (row != null && Labeled(row, path) is { } line)
                line.Text = valid ? "声库和目录可在「外部资源」中管理。" : "原声库不可用。请检查「外部资源」中的目录。";
            if (!valid)
            {
                Detach(FindAction(list, "预热"));
                Detach(FindAction(list, "提前预热 · 开") ?? FindAction(list, "提前预热 · 关"));
            }
        }
        if (!valid && path.Length > 0 && FindAction(list, "Windows 语音") is { Parent: WrapPanel modes } && modes.Parent == list)
        {
            var tip = Text("原声库不可用，可在「外部资源 → 朗读声库」中更换或移除。", 12, "Amber", false, 3, 9);
            Name(tip, tip.Text, "library.missing");
            list.Children.Insert(list.Children.IndexOf(modes) + 1, tip);
        }
    }

    static void VoiceSetup(Window host, StackPanel list, ResourceView view)
    {
        list.Children.Clear();
        object voice = Sunrise.Option<object>(host, "Voice");
        string old = LibraryRoot(voice);
        var state = InspectLibrary(old);
        bool saved = old.Length > 0, exists = state.Valid;
        string status = !saved ? "未添加" : !exists ? "目录不可用" : IsLibraryVoice(voice) ? "使用中" : "已添加";
        var guide = InputGuide(host, list, "library", "本地声库  ·  " + status,
            "选同时含 .venv、CosyVoice 和 models 的安装目录。外观包不能用作声库。",
            null, "目录示例",
            (".venv/Scripts/python.exe", "使用声库自带的 Python 环境，不是系统安装的 Python。"),
            ("CosyVoice/", "这里应有声库附带的运行代码。不要只选这个文件夹，也不要选单个音频文件。"),
            ("models/FeiyuVoice-CosyVoice3/manifest.json", "清单中需列出基础模型、声线权重、参考音频路径和参考文本。文件齐全的声线才会显示。"));
        guide.Margin = new Thickness(0, 0, 0, 12);
        var path = ModelField("声库目录", "library.path", view.Folder ?? old, 1024);
        var message = Text(view.Status, 13, "Mint", true, 10);
        Name(message, "声库配置结果", "library.result");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(message, System.Windows.Automation.AutomationLiveSetting.Polite);
        void Report(string text, bool error)
        {
            message.Text = text;
            message.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            message.SetResourceReference(TextBlock.ForegroundProperty, error ? "Amber" : "Mint");
            if (error && list.IsAncestorOf(message)) Reveal(host, message, false);
        }
        Report(saved && !exists ? state.Error + " 可重新选择目录，或移除配置。" : view.Status, saved && !exists);
        path.TextChanged += (_, _) =>
        {
            if (!list.IsAncestorOf(path)) return;
            view.Folder = path.Text;
            view.Status = "";
            Report("", false);
        };
        var browse = ResourceButton(host, list, "浏览文件夹…", "library.choose", () =>
        {
            var dialog = new OpenFolderDialog { Title = "选择包含 .venv、CosyVoice 和 models 的声库目录" };
            if (dialog.ShowDialog(host) == true && list.IsAncestorOf(path)) path.Text = dialog.FolderName;
        });
        void Save(bool remove)
        {
            if (Sunrise.Read<PetNest.Application.DialogSession>(host, "session").Busy)
            {
                Report("对话仍在进行，结束后再修改声库。", true);
                return;
            }
            var value = remove ? "" : path.Text.Trim().Trim('"');
            if (!remove)
            {
                var check = InspectLibrary(value);
                if (!check.Valid) { Report(check.Error + " 原设置未改动。", true); return; }
                if (value == old) { Report("当前已使用这个目录。", false); return; }
            }
            view.Status = remove ? "已移除配置，未删除声库文件。" : "已添加。请到「语音与主动」选择声线，首次使用时再确认运行。";
            view.Folder = null;
            QueueTarget(host, "library.result");
            host.GetType().GetMethod("SetVoice", Instance)!.Invoke(host, [RegisterLibrary(voice, value)]);
        }
        var apply = ResourceButton(host, list, saved ? "保存更改" : "添加声库", "library.submit", () => Save(false));
        Primary(apply);
        CommitOnEnter(path, apply);
        var actions = Flow(apply);
        if (saved) Append(actions, ResourceButton(host, list, "移除声库配置", "library.remove", () => Save(true)));
        var controls = Stack(guide, Text("安装目录", 12, bottom: 4), new Pair(path, browse, 190, 9),
            Text("添加时只检查目录。启用声线并确认后，才会运行声库自带的 Python。", 12, top: 10, bottom: 14),
            actions, message);
        if (saved && exists)
        {
            var link = ResourceButton(host, list, "前往语音与主动", "library.usage", () => OpenTab(host, 8));
            controls.Children.Add(Rule(14));
            string available = state.Cute && state.Gentle ? "可爱、温柔" : state.Cute ? "可爱" : "温柔";
            controls.Children.Add(new Pair(Text("可用声线：" + available, 13, "Ink", true), link, 150));
        }
        var card = Paper(controls, 17);
        Name(card, "朗读声库配置", "form.library");
        list.Children.Add(card);
    }

}
