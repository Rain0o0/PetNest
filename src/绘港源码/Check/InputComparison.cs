using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using PetNest.Harbor;
using PetNest.Infrastructure;
using Forms = System.Windows.Forms;
using Gdi = System.Drawing;

namespace Harbor.Check;

internal sealed partial class Screen
{
    sealed class OffscreenTray : Forms.ContextMenuStrip
    {
        public void Prepare() => OnOpening(new CancelEventArgs());
    }

    static string[] TrayLabels(bool modern) => [!modern ? "打开面板 · 泊岸 0.28.0" : "打开面板", "开启鼠标穿透", "找回桌宠并关闭穿透",
            "隐藏桌宠", "语音与主动", "调整外观和大小", "存档与诊断", "重启 PetNest…", "退出 PetNest"];

    // 在没有通知图标、系统弹窗和桌面激活的情况下，用相同菜单项走旧版与新版的真实绘制器。
    void TrayProof()
    {
        using var tray = new OffscreenTray();
        Chrome.Tray(tray);
        var setup = typeof(Chrome).GetMethod("ReadyTray", BindingFlags.Public | BindingFlags.Static);
        string[] labels = TrayLabels(setup != null);
        var actions = new List<Forms.ToolStripItem>();
        var clicks = new List<string>();
        foreach (var label in labels)
        {
            if (actions.Count == 6) tray.Items.Add(new Forms.ToolStripSeparator());
            actions.Add(tray.Items.Add(label, null, (_, _) => clicks.Add(label)));
        }
        bool hidden = false, through = false;
        tray.Opening += (_, _) =>
        {
            actions[1].Text = through ? "关闭鼠标穿透" : "开启鼠标穿透";
            actions[3].Text = hidden ? "显示桌宠" : "隐藏桌宠";
        };
        setup?.Invoke(null, [tray]);
        void Render(string file, int selected)
        {
            tray.Prepare();
            tray.PerformLayout();
            tray.Size = tray.GetPreferredSize(Gdi.Size.Empty);
            tray.PerformLayout();
            actions[selected].Select();
            Require(!tray.Visible && tray.Items.Count is 10 or 12 or 14 && tray.Width > 40 && tray.Height > 120, "hidden tray layout");
            using var image = new Gdi.Bitmap(tray.Width, tray.Height);
            tray.DrawToBitmap(image, new Gdi.Rectangle(0, 0, tray.Width, tray.Height));
            image.Save(Path.Combine(folder, file + ".png"), Gdi.Imaging.ImageFormat.Png);
            var rects = actions.Select(a => a.Bounds).ToArray();
            Console.WriteLine($"TRAY area={tray.ClientSize} preferred={tray.GetPreferredSize(Gdi.Size.Empty)} dpi={tray.DeviceDpi} min={tray.MinimumSize} first={rects[0]} centers={actions.Count(a => tray.GetItemAt(a.Bounds.Left + a.Width/2, a.Bounds.Top + a.Height/2) == a)}");
            Require(rects.All(r => r.Left >= 0 && r.Top >= 0 && (setup == null || r.Right <= tray.Width) && r.Bottom <= tray.Height && r.Height >= 18) &&
                actions.All(a => tray.GetItemAt(a.Bounds.Left + a.Width/2, a.Bounds.Top + a.Height/2) == a), "tray hit geometry: " + string.Join(' ',rects.Select(r=>r.ToString())));
            Console.WriteLine($"TRAY {file} painter={tray.Renderer.GetType().Name} rows={actions.Count} lines={tray.Items.OfType<Forms.ToolStripSeparator>().Count()} size={tray.Width}x{tray.Height} through={actions[1].Text} visibility={actions[3].Text} selected={actions[selected].Selected} visible={tray.Visible}");
        }
        Render("tray-light", 4);
        hidden = through = true;
        Theme();
        Render("tray-dark", 8);
        Theme();
        hidden = through = false;
        Render("tray-return", 4);
        Require(File.ReadAllBytes(Path.Combine(folder, "tray-light.png")).SequenceEqual(File.ReadAllBytes(Path.Combine(folder, "tray-return.png"))), "tray repaint drift");
        foreach (var item in actions) item.PerformClick();
        Require(clicks.SequenceEqual(labels) && !tray.Visible, "original tray callbacks");
        Console.WriteLine("TRAY events=9/9 original items retained; no live NotifyIcon, no OS commands");
    }

    internal void InputCompare()
    {
        Go(9); Settle();
        bool backup = Content.Contains(".petlife");
        Console.WriteLine($"INPUT defaults species={prefs.Chat.Persona.Contains("小鲸鱼")}");
        var caption = panel.GetType().GetMethod("ProfileLabel",BindingFlags.NonPublic | BindingFlags.Static)!;
        try { Console.WriteLine("INPUT short-profile=" + caption.Invoke(null,["小鱼"])); }
        catch (TargetInvocationException ex) when (ex.InnerException is ArgumentOutOfRangeException)
        { Console.WriteLine("INPUT short-profile=ArgumentOutOfRangeException"); }
        External(); Hit("resources.look"); Settle();
        Console.WriteLine($"INPUT art testName={Content.Contains("大肥鱼")} example={Has("look.folder.format")} manifest={Has("look.manifest.format")} pngLimit={Content.Contains("4 MiB")}");
        Picture("art");
        Hit("resources.back"); Hit("resources.voice"); Settle();
        Console.WriteLine($"INPUT voice testName={Content.Contains("肥鱼声库")} example={Has("library.format")}");
        Picture("voice");
        Hit("resources.back"); Hit("resources.addons"); Hit("extension.expand"); Settle();
        Console.WriteLine($"INPUT addon example={Has("extension.format")} cards={Content.Contains(".petcards")} backup={backup}");
        Picture("addon");
        Hit("resources.back"); Hit("resources.model"); Hit("connection.type.Compatible"); Settle();
        Console.WriteLine($"INPUT model endpointExample={Content.Contains("https://api.example.com/v1")} offline={prefs.Chat.Provider}");
        Picture("model");

        string art = ExampleArt(Path.Combine(folder, "legacy"));
        var legacy = new LocalPack(art);
        var custom = ExampleArt(Path.Combine(folder, "custom"));
        Directory.Move(Path.Combine(custom, "pet", "deepseek_whale"), Path.Combine(custom, "pet", "任意名称"));
        var named = new LocalPack(custom);
        bool usable = named.Ready;
        string flat = Directory.CreateDirectory(Path.Combine(folder, "simple")).FullName;
        Directory.Move(Path.Combine(custom, "pet", "任意名称", "animations"), Path.Combine(flat, "animations"));
        var plain = new LocalPack(flat);
        Console.WriteLine($"INPUT packs legacy={legacy.Ready} label={legacy.Label} arbitrary={usable} flat={plain.Ready} menuOptional={plain.Menu.Count == 0}");
        TrayProof();
        CheckHidden();
    }
}
