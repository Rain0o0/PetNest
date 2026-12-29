using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static DailyOptions Enabled => new() { Enabled = true, AutoStudy = true, AutoWork = true, AutoCare = true, StartHour = 0, StopHour = 23, Floor = 20 };
    static DayGuard Clear => new(false, false, false, false, false);

    internal void TideCompare()
    {
        Go(0);
        Arrange(916, 694);
        Console.WriteLine($"home guide={All<System.Windows.Controls.Button>(shell).Any(b => Id(b) == "guide.open")} pet={Has("pat")}");
        foreach (string tier in new[] { "near", "day", "far" })
        {
            var terms = Outings.Terms(tier);
            Console.WriteLine($"trip {tier}: {terms.Min}..{terms.Max} min, fare={terms.Fare}, stops={terms.Count}");
        }
        Go(12);
        Picture("route");
        Console.WriteLine($"travel pace={Has("pace.slow")} routes={Buttons.Count(b=>Id(b).StartsWith("route."))}");
        Go(1);
        Picture("lessons");
        Console.WriteLine($"lesson lab={Has("lab.open")}");
        Go(15);
        Picture("arcade");
        Console.WriteLine($"arcade extra={Buttons.Count(b=>Id(b).StartsWith("arcade."))}");
        Go(0);
        pet.Care(22);
        Refresh();
        Picture("hungry");
        Theme();
        Picture("hungry-night");
        var options = pet.OptionsForDay(Enabled, Clear);
        Console.WriteLine($"satiety={pet.State.Satiety} free_action={Has("meal.home")} auto_meal={options.Choices.Any(x=>x.Key=="use:pantry")}");
        pet.Tend("meal");
        Console.WriteLine($"after meal satiety={pet.State.Satiety} wallet={pet.State.Minor}");
        pet.Start(pet.Book.Courses["garden.1"]);
        Finish();
        pet.Start(pet.Book.Jobs["nursery"]);
        Finish();
        Console.WriteLine($"garden={pet.State.Skills["garden"]} nursery wages={pet.Last("job","nursery")!.Delta} wallet={pet.State.Minor}");
        Go(14);
        Picture("town-night");
        Console.WriteLine($"town places={Buttons.Count(b=>Id(b).StartsWith("map.") && b.Content.ToString()!.Contains("/3"))}");
        CheckHidden();
    }
}
