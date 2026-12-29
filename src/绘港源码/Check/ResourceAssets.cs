using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Application;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 生成最小可读帧和一条动作菜单，不读取或改动真实档案、外观库和音频设备。
    static string ExampleArt(string root)
    {
        var file = Directory.CreateDirectory(Path.Combine(root, "file"));
        var frames = Directory.CreateDirectory(Path.Combine(root, "pet", "deepseek_whale", "animations", "a057"));
        File.WriteAllText(Path.Combine(file.FullName, "action-menu.json"),
            """{"categories":[{"name":"离屏预览","actions":[{"id":"a057","name":"待机样例"},{"id":"a016","name":"互动样例"}]}]}""");
        byte[] pixels = new byte[384 * 384 * 4];
        for (int i = 48; i < 336; i++)
            for (int j = 48; j < 336; j++) pixels[(i * 384 + j) * 4 + 3] = 220;
        var bitmap = BitmapSource.Create(384, 384, 96, 96, PixelFormats.Bgra32, null, pixels, 384 * 4);
        var extra = Directory.CreateDirectory(Path.Combine(root, "pet", "deepseek_whale", "animations", "a016"));
        foreach (var task in new[] { frames, extra })
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(task.FullName, "frame_0_100.png"));
            encoder.Save(stream);
        }
        return root;
    }

    internal void ResourceAssets()
    {
        string art = ExampleArt(Path.Combine(folder, "已配置动画"));
        string settings = Path.Combine(folder, "legacy-art.json");
        var legacy = new Settings { Assets = art, Top = false };
        legacy.Save(settings);
        var restored = new PetWindow(pet, Settings.Read(settings), folder);
        var pack = restored.Animator.Pack;
        Require(pack.Root == art && pack.Ready && pack.Menu.Count == 2, "saved animation path unusable");
        CheckHidden();
        restored.Close();
        var chosen = new PetWindow(pet, new Settings { Assets = art, SkinKey = "builtin", Top = false }, folder);
        Require(!chosen.Animator.Pack.Ready && chosen.Animator.Pack.Root == "", "builtin preference bypassed");
        chosen.Close();
        prefs.Assets = art;
        prefs.SkinKey = null;
        avatar.Animator.Replace(pack);
        Go(6); Settle();
        Require(Content.Contains("动作点播") && Content.Contains("待机样例") && HasCaption("动作变化 · 开") && !Has("look.folder") && !Has("look.png"), "configured motion not available");
        Picture("motions");
        External(); Hit("resources.look");
        Require(Has("look.builtin") && Has("look.folder") && HasCaption("查看已安装版本"), "no restore or installed gallery");
        Picture("registered-art"); Hit("look.builtin");
        Require(prefs.SkinKey == "builtin" && Settings.Read(Path.Combine(folder, "settings.json")).SkinKey == "builtin" &&
            !avatar.Animator.Pack.Ready && File.Exists(Path.Combine(art, "file", "action-menu.json")), "restore overwritten files");
        Require(Has("look.resume") && Has("look.forget"), "saved directory lost after changing to built-in");
        Picture("saved-animation");
        Hit("look.resume");
        Require(avatar.Animator.Pack.Ready && prefs.Assets == art && prefs.SkinKey == null && Has("look.builtin"), "reopening explicitly stored path");
        Hit("look.builtin");
        Hit("look.forget");
        Require(!Has("look.resume") && prefs.Assets == null && Settings.Read(Path.Combine(folder, "isolated-settings.json")).Assets == null &&
            File.Exists(Path.Combine(art, "file", "action-menu.json")), "forget must not delete files");
        Subtab(6);
        Require(!Content.Contains("动作点播") && !Has("look.folder") && !HasCaption("动作变化 · 开"), "ghost animations");
        prefs.SkinKey = null;
        prefs.Assets = Path.Combine(folder, "已移走");
        Refresh(); Settle();
        Require(Content.Contains("原外观不可用") && !Has("look.folder"), "missing art recovery");
        External(); Hit("resources.look"); Hit("look.builtin");
        Hit("look.resume"); Require(!avatar.Animator.Pack.Ready && Content.Contains("当前形象未更改"), "missing cached folder activated");
        Hit("look.forget"); Subtab(6);
        Require(!Content.Contains("原外观不可用"), "fallback notice stuck");
        var voice = SetupVoiceFixture(Path.Combine(folder, "演示声库"));
        prefs.Voice = prefs.Voice with { Root = voice, Mode = SpeechMode.Feiyu, Timing = SpeechTiming.TextFirst };
        prefs.Chat = prefs.Chat with { Provider = Backend.DeepSeek };
        Go(8); Settle();
        Require(!HasCaption("选择目录") && Has("library.gentle") && Has("gpu.expand"), "registered voice actions");
        Hit("gpu.expand"); Settle();
        CheckForm("vram", "设置显存上限", 1);
        double local = prefs.Initiative.LocalGiB;
        Box("vram.cloud").Text = "8";
        Hit("vram.submit");
        Require(prefs.Initiative.LocalGiB == local && prefs.Initiative.CloudGiB == 8, "changed wrong GPU limit");
        prefs.Voice = prefs.Voice with { Timing = SpeechTiming.OnRequest };
        Refresh(); Settle();
        Require(!Has("gpu.expand") && Has("library.cute"), "on-demand VRAM prompt");
        prefs.Voice = prefs.Voice with { Mode = SpeechMode.Off, Root = "" };
        prefs.Chat = prefs.Chat with { Provider = Backend.Offline };
        CheckHidden();
        Console.WriteLine("PASS artwork: per-profile path retained; 2 sample motions only while configured; cached folder reused and forgotten without deletion; explicit builtin persisted; missing and restored; cloud voice budget separate; on-demand suppressed; no audio/video playback");
    }
}
