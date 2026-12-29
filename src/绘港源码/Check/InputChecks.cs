using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void InputChecks()
    {
        RuntimeHelpers.PrepareMethod(typeof(App).GetMethod("BuildTray", Private)!.MethodHandle);
        foreach (string method in new[] { "Import", "ImportCards", "SelectTrustedProgram", "InstallAddon", "SelectSkin" })
            RuntimeHelpers.PrepareMethod(typeof(Studio).GetMethod(method, Private)!.MethodHandle);
        Console.WriteLine("JIT: native App.BuildTray, Studio.Import/ImportCards/SelectTrustedProgram/InstallAddon/SelectSkin, no dialogs opened");

        TraySizes();
        int scans = 0, presses = 0;
        bool Visible(string text) => All<TextBlock>(body).Any(t => VisibleIn(t,body) && t.Text.Contains(text));
        void Inspect(string scene)
        {
            foreach (var (w, h) in new[] { (1080,810), (916,694), (690,540), (520,360), (415,310), (360,218) })
            {
                Settle(w,h);
                InspectSize(scene, w, h, false);
                foreach (var t in All<TextBlock>(body).Where(t=>VisibleIn(t, body) && t.TemplatedParent == null))
                {
                    var r = BoundsOf(t);
                    if (r.Width > 1 && (r.Left < -2 || r.Right > body.ActualWidth + 2))
                        layoutProblems.Add($"{scene} {w}x{h}: text {t.Text[..Math.Min(24,t.Text.Length)]} {r.Left}..{r.Right} outside {body.ActualWidth}");
                }
                scans++;
            }
            Settle();
        }
        void TapFormat(string id, bool show)
        {
            Settle();
            var b = Button(id + ".format");
            SetOffset(BoundsOf(b).Top - 64);
            Require(InView(b) && HitAt(b, shell), "format link is obscured: " + id);
            RealClick(b);
            Settle();
            var examples = All<Border>(body).Where(t => Id(t).EndsWith(".samples") && VisibleIn(t,body)).ToArray();
            Require(examples.Length == (show?1:0) && (!show || Id(examples[0]) == id + ".samples"), "format state " + id);
            Require(AutomationProperties.GetItemStatus(b) == (show ? "已展开" : "已收起") && b.Focusable, "format accessibility " + id);
            presses++;
            if (!show) return;
            Inspect(id);
            SetOffset(BoundsOf(b).Top - 20);
            Picture(id);
            Settle(520,360);
            SetOffset(BoundsOf(b).Top - 14,520,360);
            Picture(id+"-narrow",520,360);
            Settle();
        }

        var legacy = new Settings { Chat = new ChatOptions { Persona = "小鲸鱼，嘴上有点倔却心软。说话自然、简短，能开玩笑，不预设亲密关系。", Avoid = "使用昵称" } };
        string savedRole = Path.Combine(folder,"legacy-role.json");
        legacy.Save(savedRole);
        var read = Settings.Read(savedRole);
        Require(!read.Chat.Persona.Contains("鲸") && read.Chat.Persona == prefs.Chat.Persona && read.Chat.Avoid == legacy.Chat.Avoid, "old default was not migrated");
        legacy.Chat = legacy.Chat with { Persona = "小鲸鱼，按我指定的时间提醒。" };
        legacy.Save(savedRole);
        Require(Settings.Read(savedRole).Chat.Persona == legacy.Chat.Persona, "custom role overwritten");
        Console.WriteLine("PERSONA default neutral, old exact default migrated, custom text including legacy species retained");
        Go(9); Settle();
        Require(Visible(".petlife") && Visible("64 MiB") && Visible("诊断报告"), "backup format / diagnostics");
        Picture("backup");
        External(); Hit("resources.look"); Settle();
        Require(!Content.Contains("肥鱼") && Visible("384 × 384") && Visible("4 MiB") && !Visible("frame_0_100.png"), "art field summary");
        TapFormat("look.manifest",true);
        Require(Visible("idle/000.png") && Visible("清单") && !Visible("a057"), "manifest helper");
        TapFormat("look.folder",true);
        Require(Visible("frame_0_100.png") && Visible("file/action-menu.json") && !Visible("idle/000.png"), "animation example");
        Theme(); Settle();
        Require(Visible("frame_1_100.png") && Button("look.folder.format").Content as string == "收起", "disclosure was lost on theme change");
        Theme(); Settle();
        TapFormat("look.folder",false);
        Require(!Visible("frame_1_100.png") && prefs.Assets == null, "animation selection side effect");
        Hit("resources.back"); Hit("resources.voice");
        var saved = prefs.Voice;
        var sample = Path.Combine(folder, "临时", "不是安装目录");
        Box("library.path").Text = sample;
        TapFormat("library",true);
        Require(Visible("python.exe") && Visible("FeiyuVoice-CosyVoice3") && !Visible("肥鱼声库"), "voice tree");
        TapFormat("library",false);
        Require(Box("library.path").Text == sample && prefs.Voice == saved, "example changed voice draft");
        string voice = SetupVoiceFixture(Path.Combine(folder, "dry-voice"));
        Box("library.path").Text = Path.Combine(voice,"models"); Hit("library.submit");
        Require(ReadLabel("library.result").Text.Contains("返回") && prefs.Voice == saved, "partial path");
        string manifest = Path.Combine(voice,"models","FeiyuVoice-CosyVoice3","manifest.json");
        Box("library.path").Text = voice;
        File.WriteAllText(manifest,"{}"); Hit("library.submit");
        Require(ReadLabel("library.result").Text.Contains("styles") && prefs.Voice == saved, "empty voice manifest");
        File.WriteAllText(manifest,"{"); Hit("library.submit");
        Require(ReadLabel("library.result").Text.Contains("JSON") && prefs.Voice == saved, "damaged voice json");
        SetupVoiceFixture(voice);
        File.WriteAllText(manifest,File.ReadAllText(manifest).Replace("\"gentle\":","\"unavailable\":"));
        Hit("library.submit"); Settle();
        Require(Visible("可用声线：可爱") && !Visible("可用声线：可爱、温柔"), "available voices not shown");
        Hit("library.usage"); Settle();
        Require(Has("library.cute") && !Has("library.gentle") && prefs.Voice.Mode == SpeechMode.Off, "voice options not filtered");
        Picture("one-voice");
        External(); Hit("resources.model");
        Require(Visible("不导入模型文件"), "missing model source explanation");
        Hit("connection.type.Ollama"); Box("connection.model").Text = @"C:\test\model.gguf";
        Hit("connection.submit");
        Require(prefs.Chat.Provider == Backend.Offline && ReadLabel("connection.result").Text.Contains("文件路径"), "local filepath accepted");
        Hit("connection.type.Compatible"); Settle();
        Require(Visible("https://api.example.com/v1") && Visible("/chat/completions"), "endpoint example");
        Box("connection.address").Text="https://example.invalid/v1";
        Box("connection.model").Text="https://example.invalid/wrong";
        Hit("connection.submit");
        Require(prefs.Chat.Provider == Backend.Offline && ReadLabel("connection.result").Text.Contains("网址"), "URL accepted as ID");
        Hit("resources.back"); Hit("resources.addons"); Hit("extension.expand"); Settle();
        Require(Visible(".petcards") && Visible("PetNestAddon.exe"), "extensions and progress mixed");
        TapFormat("extension",true);
        Require(Visible("24 KiB") && Visible("8192") && prefs.Extensions.Count == 0, "extension detail granted permissions");
        TapFormat("extension",false);
        Hit("resources.back"); Hit("resources.look"); Settle();
        Require(!Visible("frame_0_100.png"), "stale example after navigation");

        File.WriteAllLines(Path.Combine(folder,"input-issues.txt"),layoutProblems);
        File.WriteAllLines(Path.Combine(folder,"input-controls.tsv"),visualStats);
        Require(layoutProblems.Count == 0,string.Join('\n',layoutProblems.Take(12)));
        Console.WriteLine($"FORMAT dark={prefs.DarkMode} disclosures=4 clicks={presses} layouts={scans} measured={measuredControls} hits={geometryHits} issues={layoutProblems.Count}; drafts, model guards, 1/2 voice filtered");
        FileFixtures();
        CheckHidden();
    }

    void FileFixtures()
    {
        var art = ExampleArt(Path.Combine(folder, "任意动画包"));
        string pets = Path.Combine(art,"pet"), role = Path.Combine(pets,"自制角色");
        Directory.Move(Path.Combine(pets,"deepseek_whale"),role);
        int blocked = 0;
        void Reject(Action action, string message)
        {
            try { action(); }
            catch (InvalidDataException e) when (e.Message.Contains(message)) { ++blocked; return; }
            throw new InvalidOperationException("expected: "+message);
        }
        var approved = HarborPanel.CheckAnimation(art);
        Require(approved.Label == "动画包" && approved.Menu.Count == 2 && approved.Read("a016") != null, "arbitrary pack");
        string animations = Path.Combine(role,"animations");
        string idle = Path.Combine(animations,"a057");
        string first = Path.Combine(idle,"frame_0_100.png");
        string second = Path.Combine(idle,"frame_1_100.png");
        var extra = Directory.CreateDirectory(Path.Combine(pets,"其他角色","animations","a057"));
        Reject(()=>HarborPanel.CheckAnimation(art),"多个角色");
        Require(HarborPanel.CheckAnimation(role).Ready, "choose a specific role");
        extra.Delete();
        Reject(()=>HarborPanel.CheckAnimation(animations),"上一级");
        Reject(()=>HarborPanel.CheckAnimation(idle),"两级");
        File.Copy(first,Path.Combine(idle,"frame_2_100.png"));
        Reject(()=>HarborPanel.CheckAnimation(art),"连续命名");
        File.WriteAllText(second,"not PNG");
        Reject(()=>HarborPanel.CheckAnimation(art),"384");
        File.Copy(first,second,true);
        Require(HarborPanel.CheckAnimation(art).Read("a057")!.Length == 300, "3 frames at 100 ms");
        string archive = Path.Combine(folder,"test.zip");
        File.WriteAllBytes(archive,[0]);
        Reject(()=>HarborPanel.CheckAnimation(archive),"解压");
        Require(prefs.Assets == null && !avatar.Animator.Pack.Ready, "invalid animation altered profile");
        HarborPanel.UseAnimation(panel,HarborPanel.CheckAnimation(art)); Settle();
        Require(prefs.Assets == art && Settings.Read(Path.Combine(folder,"settings.json")).Assets == art &&
            avatar.Animator.Pack.Label == "动画包" && !Content.Contains("大肥鱼"),"new animation not persisted");
        Hit("look.builtin");
        File.WriteAllText(second,"damaged after registration");
        Require(!new LocalPack(art).Ready, "startup accepted a bad second frame");
        Hit("look.resume"); Settle();
        Require(!avatar.Animator.Pack.Ready && Content.Contains("frame_1_100.png") && Content.Contains("当前形象未更改") &&
            Settings.Read(Path.Combine(folder,"settings.json")).SkinKey == "builtin", "reused impaired pack");
        File.Copy(first,second,true);
        string savedMenu = Path.Combine(art,"file","action-menu.json");
        string menuCopy = File.ReadAllText(savedMenu);
        File.WriteAllText(savedMenu,menuCopy,new UTF8Encoding(true));
        Hit("look.resume"); Settle();
        Require(avatar.Animator.Pack.Menu.Count==2 && avatar.Animator.Pack.Ready && File.Exists(first),"reselect checked profile");
        Hit("look.builtin"); Hit("look.forget");
        HarborPanel.UseAnimation(panel,HarborPanel.CheckAnimation(role)); Settle();
        Require(Content.Contains("未提供点播菜单") && avatar.Animator.Pack.Ready, "idle-only package unclear");
        Subtab(6); Settle();
        Require(!Content.Contains("动作点播") && !HasCaption("动作变化 · 开"), "empty motion section");
        External(); Hit("resources.look"); Hit("look.builtin"); Hit("look.forget");
        Console.WriteLine("ANIMATION second-frame recheck=startup/resume; BOM menu=2; idle-only=ok no empty controls");

        string appearance = Path.Combine(folder,"appearance.json");
        var data = File.ReadAllBytes(first);
        string local = Path.Combine(folder,"idle.png");
        File.WriteAllBytes(local,data);
        File.WriteAllText(appearance,"""{"schemaVersion":1,"id":"sample.art","name":"样例","version":"1.0.0","renderer":"png","canvas":[384,384],"anchor":[0.5,0.94],"license":"test","clips":[{"id":"rest","name":"待机","kind":"static","loop":true,"frames":[{"index":0,"path":"idle.png","ms":100}]}],"bindings":[{"cue":"idle","body":"rest"}]}""", new UTF8Encoding(true));
        string addon = Path.Combine(folder,"cards.json");
        File.WriteAllText(addon,"""{"apiRange":1,"entry":"flashcards"}""",new UTF8Encoding(true));
        string menu = Path.Combine(art,"file","action-menu.json");
        string voice = Path.Combine(folder,"dry-voice","models","FeiyuVoice-CosyVoice3","manifest.json");
        Reject(()=>HarborPanel.CheckInput(appearance,"InstallAddon"),"外观清单");
        Reject(()=>HarborPanel.CheckArtwork(addon,false),"扩展清单");
        Reject(()=>HarborPanel.CheckInput(addon,"InstallAddon"),"packageHash");
        Reject(()=>HarborPanel.CheckArtwork(menu,false),"动作菜单");
        Reject(()=>HarborPanel.CheckInput(voice,"InstallAddon"),"声库清单");
        Reject(()=>HarborPanel.CheckInput("file.petcards","Import"),"练习进度");
        Reject(()=>HarborPanel.CheckInput("file.petlife","ImportCards"),"生活备份");
        Reject(()=>HarborPanel.CheckInput("file.exe","SelectTrustedProgram"),"PetNestAddon.exe");
        Reject(()=>HarborPanel.CheckInput(archive,"Import"),"完整解压");
        Reject(()=>HarborPanel.CheckArtwork(addon,true),"单张立绘");
        Require(HarborPanel.CheckInput("save.PETLIFE","Import") == "save.PETLIFE" &&
            HarborPanel.CheckInput("save.petcards","ImportCards") == "save.petcards" &&
            HarborPanel.CheckInput("PetNestAddon.exe","SelectTrustedProgram") == "PetNestAddon.exe","correct file filter rejected");
        var shelf = new SkinShelf(Path.Combine(folder,"import-check"),pet.Book);
        var manifestSkin = shelf.Import(HarborPanel.CheckArtwork(appearance,false),SkinInspector.Verify,false);
        var still = shelf.Import(HarborPanel.CheckArtwork(local,true),SkinInspector.Verify,false,default,SkinInspector.SizeOf(local));
        Require(manifestSkin.Ready && still.Ready && data.SequenceEqual(File.ReadAllBytes(first)), "import sample");
        Console.WriteLine($"FILES wrong-inputs={blocked} rejected; PNG/manifest imported, custom role/menu loaded and restored, invalid sequence/directory untouched, original data preserved");
    }
}
