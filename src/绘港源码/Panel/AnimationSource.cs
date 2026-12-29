using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using PetNest.Infrastructure;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    // 对照实际帧缓存的 384 像素要求检查整个待机序列，并试解码首帧。失败不触碰当前形象和档案。
    internal static LocalPack CheckAnimation(string root)
    {
        string frames = AnimationLayout.Resolve(root, out var problem);
        if (frames.Length == 0) throw new InvalidDataException(problem);
        var pack = new LocalPack(root);
        var idle = pack.Read("a057");
        if (idle == null)
        {
            string? file = AnimationLayout.InvalidIdleFrame(frames);
            if (file != null)
                throw new InvalidDataException($"a057/{file} 需要 384 × 384 的 PNG，单张最多 4 MiB。其他尺寸请用立绘或外观清单。");
            throw new InvalidDataException("无法读取 a057。请按 frame_0_100.png、frame_1_100.png 连续命名，时长为 10–9999 毫秒，最多 500 帧。");
        }
        try
        {
            using var stream = File.OpenRead(idle.Frames[0]);
            var source = new PngBitmapDecoder(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
            source.CopyPixels(new Int32Rect(0, 0, 1, 1), new byte[16], 16, 0);
        }
        catch (Exception ex) when (ex is IOException or FileFormatException or NotSupportedException or InvalidOperationException or ArgumentException or System.Runtime.InteropServices.COMException)
        {
            throw new InvalidDataException("首帧无法解码，请重新导出 a057 里的第一张 PNG。", ex);
        }
        return pack;
    }

    internal static void UseAnimation(Window host, LocalPack pack,StockRole? role=null)
    {
        var prefs = Sunrise.Read<object>(host, "prefs");
        var property = prefs.GetType().GetProperty("Assets")!;
        var previous=property.GetValue(prefs) as string;
        var destination=role?.Link??pack.Root;
        var cabinet=Closet(host);
        var before=cabinet.Book;
        var after=before.ChangePack(previous,destination);
        if(after!=before)cabinet.Save(after);
        try
        {
            property.SetValue(prefs,destination);
            host.GetType().GetMethod("ActivateLook", Instance)!.Invoke(host, [pack, null]);
        }
        catch
        {
            property.SetValue(prefs,previous);
            if(after!=before)cabinet.Save(before);
            throw;
        }
    }

    static async void PickAnimation(Window host, StackPanel list, TextBlock feedback)
    {
        try
        {
            var dialog = new OpenFolderDialog { Title = "选择动画包文件夹（打开后能看到 animations 或 pet）", AddToRecent = false };
            if (dialog.ShowDialog(host) != true || !list.IsAncestorOf(feedback)) return;
            string root = dialog.FolderName;
            var choose = Parts<Button>(list).Single(b => System.Windows.Automation.AutomationProperties.GetAutomationId(b) == "look.folder");
            feedback.Text = "正在检查待机帧…";
            feedback.SetResourceReference(TextBlock.ForegroundProperty, "Hint");
            feedback.Visibility = Visibility.Visible;
            choose.IsEnabled = false;
            LocalPack pack;
            try { pack = await Task.Run(() => CheckAnimation(root)); }
            finally { choose.IsEnabled = true; }
            if (!list.IsAncestorOf(feedback) || CurrentResource(host) != ResourcePart.Look || Sunrise.Read<bool>(host, "skinBusy")) return;
            UseAnimation(host, pack);
        }
        catch (Exception ex)
        {
            if (!list.IsAncestorOf(feedback)) return;
            var error = ex.GetBaseException();
            feedback.Text = (ex is InvalidDataException ? ex.Message : error is UnauthorizedAccessException or IOException ?
                "无法读取这份动画包，请检查文件位置及权限。" : "动画包未能加载，请检查文件格式。") + " 当前形象未更改。";
            feedback.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
            feedback.Visibility = Visibility.Visible;
            Reveal(host, feedback, false);
        }
    }
}
