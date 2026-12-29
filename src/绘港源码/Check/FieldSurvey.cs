using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static string OneLine(string text) => text.Replace('\r', ' ').Replace('\n', ' ').Trim();
    static string Caption(Button b) => b.Content as string ?? AutomationProperties.GetName(b);
    IEnumerable<Button> Notes => All<Button>(shell).Where(b => b.Visibility == Visibility.Visible &&
        Id(b).StartsWith("note.", StringComparison.Ordinal));
    bool EnabledGuide => All<Button>(shell).Any(b => Id(b) == "guide.open" && b.Visibility == Visibility.Visible);
    internal void FieldSurvey(bool inventory)
    {
        int pages = 0, hints = 0;
        var report = new StringBuilder();
        for (int index = 0; index < 17; index++)
        {
            Go(index);
            Arrange(916, 694);
            string title = Find<TextBlock>("PageTitle").Text;
            var items = Buttons.Select(b => OneLine(Caption(b))).ToList();
            var fields = All<TextBox>(body).Select(b => OneLine(AutomationProperties.GetName(b)));
            int count = Notes.Count();
            Console.WriteLine($"tab={index} {title} guide={EnabledGuide} notes={count}");
            if (EnabledGuide) pages++;
            hints += count;
            report.AppendLine($"[{index}] {title} {Find<TextBlock>("PageHint").Text}");
            report.AppendLine("buttons: " + string.Join("|", items));
            report.AppendLine("fields: " + string.Join("|", fields));
            report.AppendLine("titles: " + string.Join("|", All<TextBlock>(body).Where(t => t.Text.Length is >= 2 and <= 32 &&
                t.FontWeight.ToOpenTypeWeight() >= 500).Select(t => OneLine(t.Text)).Distinct()));
            if (inventory || index is 0 or 1 or 12 or 15) Picture("s" + index);
            if (EnabledGuide && (inventory || index is 0 or 1 or 12 or 15))
            {
                Tap("guide.open");
                Require(All<Border>(shell).Any(b => Id(b) == "guide.card"), "guide did not open " + title);
                Picture("g" + index);
                Tap("guide.open");
            }
        }
        Go(15);
        Hit("arcade.cargo");
        bool manifest = Has("cargo.daily");
        Hit("arcade.back");
        Hit("arcade.rod");
        bool fish = Has("rod.daily");
        Go(2);
        Arrange(916, 694);
        bool earning = Has("job.sort.rate");
        Go(4);
        Arrange(916, 694);
        bool passport = Has("journal.passport");
        Hit("journal.book");
        bool test = Has("exam.start");
        Go(13);
        Arrange(916, 694);
        bool basket = Buttons.Any(b => Id(b).StartsWith("material.plan."));
        Go(12);
        Arrange(916, 694);
        bool outing = Has("route.request");
        Console.WriteLine($"guides={pages}/17 notes={hints} cargo={manifest} fish={fish} paySort={earning} passport={passport} quiz={test} materials={basket} trips={outing}");
        Console.WriteLine($"wallet={pet.State.Minor} energy={pet.State.Energy} satiety={pet.State.Satiety} xp={pet.State.Skills.Values.Sum()} idle={pet.Trip == null && pet.Current == null}");
        Require(pet.State.Minor == 0 && pet.State.Energy == 80 && pet.State.Satiety == 75 && pet.Trip == null && pet.Current == null, "survey changed gameplay");
        if (inventory) File.WriteAllText(Path.Combine(folder, "inventory.txt"), report.ToString(), Encoding.UTF8);
        CheckHidden();
    }
}
