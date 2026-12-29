using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Harbor.Check;

internal sealed partial class Screen
{
    IEnumerable<Button> Surface => Buttons.Where(b => b.ActualHeight > 0 && b.TemplatedParent == null && Available(b));

    static bool Available(FrameworkElement element)
    {
        for (DependencyObject? p = element; p is UIElement e; p = System.Windows.Media.VisualTreeHelper.GetParent(p))
            if (e.Visibility != Visibility.Visible) return false;
        return true;
    }

    void Inventory(string label)
    {
        var controls = All<FrameworkElement>(body).Concat(All<FrameworkElement>(Find<Panel>("Composer")))
            .Where(x => x.ActualHeight > 0 && x.TemplatedParent == null && Available(x))
            .Where(x => x is System.Windows.Controls.Button or TextBox or TextBlock or ComboBox or CheckBox or Slider or DatePicker)
            .Select(x => new
            {
                kind = x.GetType().Name,
                key = Id(x),
                value = x switch { Button b => Caption(b), TextBlock t => t.Text, _ => ElementName(x) },
                enabled = x.IsEnabled
            }).Where(x => !string.IsNullOrWhiteSpace(x.value) || x.key.Length != 0).ToList();
        var entry = new { page = nav.SelectedIndex, label, hint = Find<TextBlock>("PageHint").Text, controls };
        File.AppendAllText(Path.Combine(folder, "controls.jsonl"), JsonSerializer.Serialize(entry) + "\n", new UTF8Encoding(false));
    }

    internal void SailCompare()
    {
        for (int p = 0; p < 17; p++)
        {
            Go(p); SetOffset(0);
            Inventory("首页-" + TitleNow);
            Picture("surface-" + p);
            Console.WriteLine($"PAGE {p:00} {TitleNow} buttons={Surface.Count()} entries={All<TextBox>(body).Count(b => b.ActualHeight > 0 && Available(b))} height={body.ActualHeight:F0}");
            if (p == 0)
            {
                Press("更多安排"); Settle();
                bool layouts = Has("layout.edit");
                if (layouts) { Hit("layout.edit"); Settle(); }
                Picture("personalize");
                Console.WriteLine($"TODAY editor={layouts} options={Surface.Count(b => Id(b).StartsWith("layout.pin."))}");
                if (layouts) { Hit("layout.cancel"); Settle(); }
                Press("收起安排"); Settle();
            }
            if (p == 2)
                Console.WriteLine($"JOBS visible={Surface.Count(b => Id(b).StartsWith("exercise."))} studyLinks={Surface.Count(b => Id(b).StartsWith("job.study."))}");
            if (p == 5)
            {
                var composer = All<Button>(Find<Panel>("Composer")).Where(Available).ToList();
                Console.WriteLine($"CHAT direct={composer.Count(b => Id(b).StartsWith("chat.direct."))} picker={composer.Any(b => Id(b) == "chat.prompts")} permissions={Has("chat.access")}");
            }
            if (p == 8)
            {
                Console.WriteLine($"LIBRARY direct={Surface.Count(b => Caption(b).StartsWith("肥鱼 ·"))} setup={Has("library.expand")} system={HasCaption("Windows 语音")}");
                Console.WriteLine($"VOICE off speed={Surface.Any(b => Id(b) == "voice.submit")} gpu={Surface.Any(b => Id(b) == "vram.submit")} conditional={Surface.Any(b => Id(b) == "speech.expand")}");
            }
            if (p == 10)
            {
                Console.WriteLine($"CASH enabled={Surface.Count(b => b.IsEnabled && Caption(b) is "存入活期" or "取到钱包")}");
            }
            if (p == 11)
                Console.WriteLine($"QUOTES repeated={Surface.Count(b => Caption(b) == "查看与交易")} named={Surface.Count(b => Id(b).StartsWith("quote."))}");
            if (p == 12)
            {
                Console.WriteLine($"TRAVEL perRoute={Surface.Count(b => Id(b).StartsWith("skip."))} picker={Surface.Any(b => Id(b) == "pick.edit")}");
            }
        }
        CheckHidden();
        Console.WriteLine("PASS sail-compare pages=17 windows=0");
    }
}
