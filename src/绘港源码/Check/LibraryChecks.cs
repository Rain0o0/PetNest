using System.IO;
using System.Reflection;
using PetNest.Desktop;
using PetNest.Harbor;

namespace Harbor.Check;
internal sealed partial class Screen
{
    internal void LibraryChecks()
    {
        string path = Path.Combine(folder, "isolated-settings.json");
        string pack = Path.Combine(folder, "本地测试声库");
        var old = Environment.GetEnvironmentVariable("PETNEST_FEIYU_DIR");
        try
        {
            Environment.SetEnvironmentVariable("PETNEST_FEIYU_DIR", pack);
            Go(8); Settle();
            var before = prefs.Voice;
            Require(!Has("library.cute") && !Has("library.choose") && HasCaption("Windows 语音") &&
                !Content.Contains("肥鱼") && !Content.Contains("缺少"), "prompt on default audio");
            External(); Hit("resources.voice");
            CheckForm("library", "添加声库", 1);
            Require(Has("library.choose") && Content.Contains("外观包不能用作声库") && prefs.Voice == before, "guide changed voice");
            var stale = Button("library.submit");
            Box("library.path").Text = "models";
            Hit("library.submit");
            Require(ReadLabel("library.result").Text.Contains("完整") && prefs.Voice == before, "relative path");
            Directory.CreateDirectory(Path.Combine(pack, "CosyVoice"));
            string models = Directory.CreateDirectory(Path.Combine(pack, "models", "FeiyuVoice-CosyVoice3")).FullName;
            File.WriteAllText(Path.Combine(models,"manifest.json"), "{}");
            var bin = Path.Combine(pack, ".venv", "Scripts", "python.exe");
            if (File.Exists(bin)) File.Delete(bin);
            Box("library.path").Text = pack;
            Hit("library.submit");
            string reason = ReadLabel("library.result").Text;
            Require(reason.Contains("Python") && !reason.Contains("CosyVoice") && !VoiceOptions.CanLoad(pack) && prefs.Voice == before, "incomplete directory");
            Picture("library-missing");
            SetupVoiceFixture(pack);
            Theme();
            Require(Box("library.path").Text == pack && prefs.Voice == before, "draft");
            Subtab(8, "speech.enabled"); Require(!Has("library.cute"), "environment activated");
            External(); Hit("resources.voice");
            Require(Box("library.path").Text == "", "cancel saved directory");
            Box("library.path").Text = pack;
            Hit("library.submit");
            var saved = Settings.Read(path).Voice;
            Require(saved.Root == pack && saved.Mode == before.Mode && prefs.Voice == saved && saved.Speed == before.Speed && Has("library.remove"), "registration unexpectedly enabled library");
            Picture("library-registered"); Hit("library.usage");
            Require(Has("library.cute") && Has("library.gentle") && !Has("library.choose") && !HasCaption("选择目录"), "registered voice");
            Click(stale); Require(prefs.Voice == saved && TitleNow == "语音与主动", "stale commit");
            Hit("speech.system");
            Require(prefs.Voice.Mode == SpeechMode.Windows && prefs.Voice.Root == pack, "system mode");
            Hit("speech.enabled");
            Require(prefs.Voice.Mode == SpeechMode.Off && prefs.Voice.Root == pack, "disable lost library");
            var migrated = new Settings { Voice = saved with { Mode = SpeechMode.Feiyu, Style = "gentle", Speed = 105 } };
            var migration = Path.Combine(folder,"legacy-settings.json");
            migrated.Save(migration);
            Require(Settings.Read(migration).Voice == migrated.Voice, "valid old registration not preserved");
            File.Delete(bin);
            var invalid = Settings.Read(migration).Voice;
            Require(invalid.Mode == SpeechMode.Off && invalid.Root == pack && invalid.Speed == 105, "unavailable registration");
            Refresh(); Settle();
            Require(!Has("library.cute") && Content.Contains("原声库不可用"), "stale voice exposed");
            var fallback = SetupVoiceFixture(Path.Combine(folder, "unregistered-other"));
            Environment.SetEnvironmentVariable("PETNEST_FEIYU_DIR", fallback);
            Require(VoiceOptions.CanLoad(fallback), "fixture");
            try
            {
                panel.GetType().GetMethod("SetVoice", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(panel, [migrated.Voice]);
                throw new InvalidOperationException("missing library accepted");
            }
            catch (TargetInvocationException e) when (e.GetBaseException().Message.Contains("外部资源")) {}
            Require(prefs.Voice == saved, "silent replacement");
            External(); Hit("resources.voice");
            Hit("library.remove");
            Require(Settings.Read(path).Voice.Root == "" && Directory.Exists(pack) && Directory.Exists(fallback), "removal changed user files");
            Subtab(8, "speech.enabled");
            Require(!Has("library.cute") && !Has("library.gentle") && !Content.Contains("不可用"), "removed library reappeared");
            CheckHidden();
            Console.WriteLine("PASS voice: blank/invalid/partial, draft/cancel, explicit install→2 voices, system/off, valid legacy retained, missing disabled, no auto replacement or picker, removal preserves files. audio=False");
        }
        finally { Environment.SetEnvironmentVariable("PETNEST_FEIYU_DIR",old); }
    }
}
