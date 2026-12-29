using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static string ColorOf(Brush? value) => value is SolidColorBrush c ? c.Color.ToString() : value?.GetType().Name ?? "inherit";

    void Standalone(FrameworkElement surface, string name, int w, int h)
    {
        surface.Measure(new Size(w, h));
        surface.Arrange(new Rect(new Size(w, h)));
        surface.UpdateLayout();
        var image = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        image.Render(surface);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(file);
        CheckHidden();
    }

    internal void IsleSurvey()
    {
        var paper = new List<string>();
        int prompts = 0, inline = 0, detached = 0;
        void Tree(FrameworkElement parent, int depth = 0)
        {
            string text = parent switch { TextBlock t => t.Text, Button b => Caption(b), TextBox tb => tb.Text, _ => "" };
            paper.Add(new string(' ', depth) + parent.GetType().Name + " " + Id(parent) + " " + OneLine(text[..Math.Min(text.Length, 54)]) +
                $" {parent.ActualWidth:0}x{parent.ActualHeight:0}");
            if (depth >= 4 || parent is Control or TextBlock) return;
            foreach (var kid in LogicalTreeHelper.GetChildren(parent).OfType<FrameworkElement>()) Tree(kid, depth + 1);
        }
        for (int i = 0; i < 17; i++)
        {
            Go(i); Arrange(916, 694);
            foreach (var note in Notes.ToList())
            {
                prompts++;
                if (note.Parent is DockPanel group && Id(group).StartsWith("explain.")) inline++;
                else detached++;
            }
            paper.Add("\nSECTION " + i);
            Tree(body);
        }
        File.WriteAllLines(Path.Combine(folder, "tree.txt"), paper);
        Console.WriteLine($"entrances=17 prompts={prompts} inline={inline} detached={detached}");
        Go(16);
        pet.AddTask("复核课程索引的命名与排序规则", "work", pet.Now.AddMinutes(1), true);
        pet.SkipPreview(TimeSpan.FromMinutes(2)); pet.CollectDue(); Refresh();
        foreach (var phase in new[] { "light", "dark" })
        {
            if (phase == "dark") Theme();
            Picture("agenda-" + phase);
            Picture("agenda-" + phase + "-small", 618, 522);
            var picker = All<DatePicker>(body).Single();
            var date = (DatePickerTextBox)picker.Template.FindName("PART_TextBox", picker);
            var weekly = All<CheckBox>(body).First(b => b.Content as string == "每周");
            var background = date.Background is SolidColorBrush { Color.A: 0 } ? picker.Background : date.Background;
            Console.WriteLine($"{phase} date={ColorOf(date.Foreground)}/{ColorOf(background)} weekly={ColorOf(weekly.Foreground)} field={Id(picker)}");
            var popup = (Popup)picker.Template.FindName("PART_Popup", picker);
            if (popup.Child is FrameworkElement root)
            {
                root.ApplyTemplate();
                Standalone(root, "calendar-" + phase, 308, 290);
                var day = All<CalendarDayButton>(root).FirstOrDefault(x => !x.IsInactive && !x.IsSelected);
                Console.WriteLine($"calendar {phase} child={root.GetType().Name} days={All<CalendarDayButton>(root).Count()} fg={ColorOf(day?.Foreground)}");
            }
        }
        Go(3); Picture("shop-dark"); Picture("shop-small", 585, 498);
        Console.WriteLine($"shelf search={All<TextBox>(body).Count(t => Id(t) == "shelf.search")} groups={All<Border>(body).Count(t => Id(t).StartsWith("shelf.group."))} illustrations={All<FrameworkElement>(body).Count(t => Id(t).StartsWith("stock.art."))}");
        Theme(); Picture("shop-light");
        Go(1); Picture("school-light");
        Console.WriteLine($"lessons with subject headings={All<TextBlock>(body).Count(t => Id(t).StartsWith("lesson.title."))}");
        Hit("lab.open"); Picture("lab-light");
        Go(0); Picture("home-light");
        Go(3);
        Salary();
        foreach (var k in new[] { "rice", "fruit", "lamp", "seed", "paper" })
            if (pet.Offers().ContainsKey(k)) pet.Pay(pet.Basket(k, 1));
        Field("shop", "bag"); Go(3); Picture("bag-light");
        Theme(); Picture("bag-dark");
        Console.WriteLine("inventory=" + string.Join(" | ", pet.Book.Stock.Values.Select(x => x.Kind + ":" + x.Id + ":" + x.Name)));
        CheckHidden();
    }
}
