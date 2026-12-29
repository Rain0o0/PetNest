using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Harbor;
using PetNest.Providers;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static string SetupVoiceFixture(string root)
    {
        Directory.CreateDirectory(Path.Combine(root, "CosyVoice"));
        var models = Directory.CreateDirectory(Path.Combine(root, "models", "FeiyuVoice-CosyVoice3"));
        File.WriteAllText(Path.Combine(models.FullName, "manifest.json"),
            """{"base_model_dir":"base","inference":{"prompt_prefix":""},"styles":{"cute":{"llm_checkpoint":"model.bin","reference_audio":"sample.wav","reference_text":"测试"},"gentle":{"llm_checkpoint":"model.bin","reference_audio":"sample.wav","reference_text":"测试"}}}""");
        Directory.CreateDirectory(Path.Combine(models.FullName, "base"));
        File.WriteAllBytes(Path.Combine(models.FullName, "model.bin"), [1]);
        File.WriteAllBytes(Path.Combine(models.FullName, "sample.wav"), [1]);
        var bin = Directory.CreateDirectory(Path.Combine(root, ".venv", "Scripts"));
        File.WriteAllBytes(Path.Combine(bin.FullName, "python.exe"), [1]);
        return root;
    }

    internal static void ResourceEnvironment(string path)
    {
        var root = Path.GetFullPath(path);
        Environment.SetEnvironmentVariable("PETNEST_WHALE_DIR", Directory.CreateDirectory(Path.Combine(root, "unregistered-art")).FullName);
        Environment.SetEnvironmentVariable("PETNEST_FEIYU_DIR", SetupVoiceFixture(Path.Combine(root, "unregistered-voice")));
    }

    Button ExternalTab() => Find<WrapPanel>("SubPages").Children.OfType<Button>().Single(b => Caption(b) == "外部资源");

    void External()
    {
        FinishLayout();
        var tab = ExternalTab();
        Require(VisibleIn(tab, shell) && HitAt(tab, shell), "external tab clipped or unreachable");
        RealClick(tab);
        LogTransition("设置", "标签 · 外部资源", 9, "resources.look");
        Require(TitleNow == "外部资源" && Has("resources.voice") && Has("resources.model") && Has("resources.addons"), "missing resource hub");
    }

    void ConnectLocal(string name = "ui-test-local")
    {
        if (nav.SelectedIndex is < 6 or > 9) Go(7);
        External(); Hit("resources.model");
        if (!Has("connection.submit") || prefs.Chat.Provider != Backend.Ollama) Hit("connection.type.Ollama");
        Box("connection.model").Text = name;
        Hit("connection.submit");
        Require(prefs.Chat.Provider == Backend.Ollama && prefs.Chat.Model == name, "could not apply model: " + Status);
        Hit("connection.preferences");
        Require(Has("model.manage") && Has("reply.save") && Has("role.save"), "missing configured model form");
    }

    internal void ResourceCompare()
    {
        Require(prefs.SkinKey == null && prefs.Assets == null, "baseline must have no configuration");
        Console.WriteLine($"START externalAnimationPath={avatar.Animator.Pack.Root.Length > 0} baselineVoice={prefs.Voice.Mode}");
        foreach (int n in new[] { 5, 6, 7, 8, 9 })
        {
            Go(n); SetOffset(0);
            var captions = Surface.Concat(All<Button>(Find<Panel>("Composer")).Where(Available)).Select(Caption).ToList();
            Inventory("对照-" + n);
            Picture("daily-" + n);
            string[] external = ["动画包目录", "选择文件夹…", "导入清单…", "导入 PNG…", "本地 · 可爱", "本地 · 温柔", "浏览文件夹…", "选择大肥鱼目录", "自动查找", "预览 PNG", "预览清单", "内置点点", "外观说明", "切换模型",
                "本机 Ollama", "DeepSeek 官方", "OpenAI 兼容", "管理扩展", "调整上限", "肥鱼声库", "肥鱼 · 可爱", "肥鱼 · 温柔", "手动截屏 · 关", "按需看屏 · 关"];
            var shown = captions.Where(external.Contains).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToArray();
            Console.WriteLine($"DAILY {n} {TitleNow} direct={shown.Length} [{string.Join('|', shown)}]");
        }
        Go(0); Press("活动设置"); Press("只看建议");
        Console.WriteLine("ACTIVITY requiresLocalProvider=" + Surface.Any(b => Caption(b).StartsWith("让本地模型")));
        Go(7); Settle();
        bool hub = Find<WrapPanel>("SubPages").Children.OfType<Button>().Any(b => Caption(b) == "外部资源");
        if (hub)
        {
            Click(ExternalTab()); Settle();
            Picture("external");
            Hit("resources.model");
        }
        var before = prefs.Chat.Provider;
        Press("本机 Ollama");
        Console.WriteLine($"MODEL hub={hub} browse={before}->{prefs.Chat.Provider} edit={Has("connection.submit")}");
        CheckHidden();
    }

    internal void ResourceChecks()
    {
        Require(prefs.SkinKey == null && prefs.Assets == null && avatar.Animator.Pack.Root == "" && !avatar.Animator.Pack.Ready, "unregistered artwork loaded");
        Go(8); Settle();
        Require(!Has("library.cute") && !Has("library.choose") && !Has("gpu.expand") && Has("speech.system") &&
            !Content.Contains("肥鱼"), "unregistered voice or GPU controls");
        Go(6); Settle();
        Require(!HasCaption("自动查找") && !Content.Contains("肥鱼") && !Content.Contains("PNG") && !HasCaption("动作变化 · 开") && Has("look.reset"), "unregistered art controls");
        Go(5); Settle();
        Require(!All<Button>(Find<Panel>("Composer")).Any(b => Caption(b) == "切换模型"), "model switch on offline chat");
        Go(0); Press("活动设置"); Press("只看建议");
        Require(!Surface.Any(b => Caption(b).StartsWith("让本地模型")), "unavailable chooser");
        Go(7); Settle();
        Require(!Has("reply.save") && !Has("model.manage") && !HasCaption("本机 Ollama") && !Content.Contains("OpenAI") &&
            !Has("model.screen") && Has("model.access") && Has("model.add"), "unconfigured model actions");
        var before = prefs.Chat;
        External();
        var old = Button("resources.voice");
        Hit("resources.model");
        Click(old);
        Require(TitleNow == "聊天模型" && !Has("connection.submit") && prefs.Chat == before, "browsing applied connection");
        Hit("connection.type.Ollama");
        var stale = Button("connection.submit");
        Require(Box("connection.model").Text == "", "default model listed as installed");
        Hit("connection.submit");
        Require(prefs.Chat == before && Content.Contains("模型 ID"), "blank model");
        Box("connection.model").Text = "kept-draft";
        Hit("connection.type.Compatible");
        Box("connection.address").Text = "http://example.invalid:10100";
        Box("connection.model").Text = "dry-run";
        Hit("connection.submit");
        Require(prefs.Chat == before && ReadLabel("connection.result").Text.Contains("HTTPS"), "unsafe endpoint");
        Box("connection.address").Text = "https://example.invalid/v1";
        Hit("connection.submit");
        Require(prefs.Chat == before && ReadLabel("connection.result").Text.Contains("密钥"), "missing key");
        All<PasswordBox>(body).Single().Password = Guid.NewGuid().ToString("N");
        Hit("connection.type.DeepSeek");
        Require(All<PasswordBox>(body).Single().SecurePassword.Length == 0 && prefs.Chat == before, "draft key crossed services");
        Hit("connection.type.Ollama");
        Click(stale);
        Require(prefs.Chat == before && Box("connection.model").Text == "kept-draft", "stale or lost draft");
        Subtab(7, "model.access");
        Require(!Has("connection.submit") && prefs.Chat == before, "cancel applied draft");
        ConnectLocal();
        Require(Settings.Read(Path.Combine(folder, "isolated-settings.json")).Chat == prefs.Chat && Has("role.save") && Has("reply.save"), "profile readback");
        Go(0); Settle();
        Require(Surface.Any(b => Caption(b).StartsWith("让本地模型")), "enabled local control");
        Go(8); Settle();
        Require(Has("gpu.expand") && !Has("library.cute"), "VRAM trigger");
        Go(7); Hit("model.manage"); Hit("connection.disconnect");
        Require(prefs.Chat.Provider == Backend.Offline && !prefs.Chat.Screen, "offline restore");
        Hit("connection.type.DeepSeek");
        string token = Guid.NewGuid().ToString("N");
        All<PasswordBox>(body).Single().Password = token;
        Hit("connection.submit");
        var gateway = GetPrivate<ModelGateway>("gateway");
        Require(prefs.Chat.Provider == Backend.DeepSeek && gateway.HasCloudKey && !prefs.Chat.CloudFacts && !prefs.Chat.CloudMemory &&
            !File.ReadAllText(Path.Combine(folder, "isolated-settings.json")).Contains(token), "session-only cloud registration");
        Press("清除密钥");
        Require(!gateway.HasCloudKey && prefs.Chat.Provider == Backend.DeepSeek, "cloud key removal");
        Hit("connection.disconnect");
        Require(prefs.Chat.Provider == Backend.Offline && !gateway.HasCloudKey, "disconnect kept cloud key");
        Go(8); Settle();
        Require(!Has("gpu.expand"), "VRAM still visible offline");
        CheckHidden();
        Console.WriteLine("PASS explicit setup: unregistered animation/voice ignored; no daily pickers; model drafts cancel/switch/save/disable; fresh permission scope; session secret absent on disk; GPU and activity conditional");
    }

    internal void ResourceProfile()
    {
        Go(9); Settle();
        Require(!HasCaption("管理扩展"), "duplicate management in storage");
        External();
        ReadPage("外部资源", true);
        Picture("hub-compact", 690, 540);
        Picture("hub-narrow", 520, 360);
        Settle();
        Hit("resources.look");
        ReadPage("形象与动画", true);
        Require(Has("look.png") && Has("look.manifest") && Has("look.folder") && !HasCaption("自动查找") && !Has("look.builtin"), "bad art actions");
        Subtab(6, "look.current");
        Require(!Has("look.folder") && !Has("look.png"), "setup leaked into daily appearance");
        External(); Hit("resources.voice");
        ReadPage("朗读声库", true);
        Subtab(8, "speech.enabled");
        Require(!Has("library.choose"), "setup leaked into voice");
        External(); Hit("resources.model");
        ReadPage("模型服务", true);
        foreach (var type in new[] { Backend.Ollama, Backend.DeepSeek, Backend.Compatible })
        {
            Hit("connection.type." + type); Settle();
            ReadPage("配置-" + type, true);
            if (type == Backend.Compatible)
            {
                SetOffset(double.MaxValue, 690, 540);
                Picture("compatible-narrow", 690, 540);
                Settle();
            }
            Require(prefs.Chat.Provider == Backend.Offline, "provider switched before save");
        }
        Hit("resources.back"); Hit("resources.addons");
        Require(Has("resources.back") && !HasCaption("返回存档"), "addons back route");
        if (Directory.Exists(Path.Combine(AppContext.BaseDirectory, "extensions")))
        {
            Require(!Content.Contains("没有可用的扩展") && prefs.Extensions.Count == 0, "built-in content absent or preauthorized");
            Console.WriteLine("ADDONS bundled manifests scanned; no authorization, install or execution");
        }
        ReadPage("扩展权限", true);
        Require(!Has("extension.import"), "import prompt alongside built-in cards");
        if (!GetPrivate<bool>("demo"))
        {
            Hit("extension.expand"); Settle();
            Require(Has("extension.import") && Content.Contains("JSON 清单") && prefs.Extensions.Count == 0, "opening import wrote permissions");
            ReadPage("扩展安装", true);
            Hit("extension.expand");
            Require(!Has("extension.import"), "extension action did not collapse");
            Hit("extension.expand"); Hit("resources.back"); Hit("resources.addons");
            Require(!Has("extension.import") && Has("extension.expand"), "extension setup leaked across sessions");
        }
        else Require(!Has("extension.expand"), "demo offered persistent install");
        Hit("resources.back");
        Require(TitleNow == "外部资源" && !GetPrivate<bool>("showPackages"), "extension state leak");
        Subtab(9, "诊断快照");
        Require(!Has("resources.back") && !Has("resources.model"), "resource tab did not close");
        External(); Hit("resources.voice");
        HarborPanel.OpenFromShortcut(panel, 6);
        Settle(); Require(TitleNow == "外观与动作" && !Has("library.choose"), "external shortcut");
        CheckHidden();
        SaveStats();
    }
}
