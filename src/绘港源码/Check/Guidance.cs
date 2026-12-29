using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static double Luma(Color c)
    {
        static double Linear(double b) => b <= 0.04045 ? b / 12.92 : Math.Pow((b + 0.055) / 1.055, 2.4);
        return .2126 * Linear(c.R / 255.0) + .7152 * Linear(c.G / 255.0) + .0722 * Linear(c.B / 255.0);
    }

    void CheckPalette()
    {
        int combinations = 0;
        double minimum = 99;
        foreach (string ink in new[] { "Ink", "Hint", "Mint", "Amber" })
        foreach (string paper in new[] { "Paper", "Frost", "CanvasFill" })
        {
            var fg = ((SolidColorBrush)shell.FindResource(ink)).Color;
            var bg = ((SolidColorBrush)shell.FindResource(paper)).Color;
            double f = Luma(fg), b = Luma(bg);
            double ratio = (Math.Max(f, b) + .05) / (Math.Min(f, b) + .05);
            if (ratio < 4.5) Console.WriteLine($"contrast: {ink} {fg}/{paper} {bg} {ratio:0.000}");
            minimum = Math.Min(minimum, ratio);
            combinations++;
        }
        Console.WriteLine($"theme {(prefs.DarkMode ? "dark" : "light")} guide contrast: {combinations} pairs min {minimum:0.00}:1");
        Require(minimum >= 4.5, "insufficient label contrast");
    }

    internal void GuidanceChecks()
    {
        for (int i = 0; i < 2; i++)
        {
            Go(2); Arrange(916, 694);
            CheckPalette();
            string state = UserState();
            bool Open() => All<Border>(shell).Any(b => Id(b) == "guide.card");
            bool KeyPress(Key key, ModifierKeys mods = ModifierKeys.None, bool repeat = false)
            {
                bool handled = HarborPanel.GuideKey(panel, key, mods, repeat);
                Arrange(916, 694);
                return handled;
            }
            Require(!Open() && !KeyPress(Key.Escape) && !KeyPress(Key.F1, ModifierKeys.Control), "intercept other shortcut");
            Require(KeyPress(Key.F1) && Open() && KeyPress(Key.F1, repeat: true) && Open(), "F1 repeated");
            Require(KeyPress(Key.F1) && !Open(), "F1 close");
            var help = Notes.First(); string name = Id(help);
            Tap(name); Require(Open() && KeyPress(Key.Escape) && !Open(), "Esc detail");
            Tap(name); Tap(name); Require(!Open(), "retap detail");
            Tap(name); Require(KeyPress(Key.F1) && Open() && !All<TextBlock>(shell).Any(b => Id(b) == "guide.detail"), "switch help");
            Go(5); Arrange(916, 694);
            Require(!Open(), "help carried across page");
            Tap("guide.open");
            var draft = All<TextBox>(Find<Panel>("Composer")).First();
            draft.Text = "保留这个草稿";
            Require(KeyPress(Key.Escape) && draft.Text == "保留这个草稿", "Esc changed draft");
            draft.Text = "";
            Go(2); Arrange(916, 694);
            Require(state == UserState(), "keyboard side effect");
            var target = Button("job.target");
            var layer = AdornerLayer.GetAdornerLayer(target);
            var marker = Locator.Attach(target);
            Require(layer != null && marker is { IsHitTestVisible: false, Focusable: false } &&
                layer.GetAdorners(target).Contains(marker), "marker not attached");
            Picture(prefs.DarkMode ? "ring-night" : "ring-light");
            marker!.Remove(); marker.Remove();
            Require(layer!.GetAdorners(target)?.Contains(marker) != true && state == UserState(), "stale marker");
            Theme();
        }
        Console.WriteLine("guidance: keyboard handler F1, repeat, Ctrl+F1 pass-through, Esc, re-tap, draft, page switch and transparent locator attach/detach passed in both themes");
        CheckHidden();
    }
}
