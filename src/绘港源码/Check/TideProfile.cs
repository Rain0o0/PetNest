using System.IO;
using System.Text;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal static int TideProfile(string work)
    {
        string area = Path.GetFullPath(Path.Combine(work, "independent-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(area);
        string original = Path.Combine(area, "harbor-notebook.json");
        string tide = Path.Combine(area, "tide-notebook.json");
        File.WriteAllText(original, "{\"Format\":1,\"Cards\":{},\"Practice\":[\"code.1\"],\"Pin\":null,\"Daily\":0,\"DailyBest\":null}", new UTF8Encoding(false));
        byte[] legacy = File.ReadAllBytes(original);
        var pages = new Notebook(area, false);
        Require(pages.Warning == null && pages.Data.Practice.Contains("code.1") && !File.Exists(tide), "legacy notebook");
        pages.Study("code.3", false, false);
        pages.Study("code.3", true, false);
        pages.Record("fish.5", 10, true);
        pages.Record("fish.5", 9, true);
        pages.Record("fish.5", 10, true);
        pages.Record("cargo.0", 2, true);
        pages.DisplayFish(5);
        pages.DisplayFish(3);
        pages.Window("pier");
        Require(pages.Tides.Landscape == null, "could pin unvisited pier");
        pages.Keep([new Receipt("local", "mail", "pier", "足迹", "「退潮后的钟」一则记录", 0, 0)]);
        pages.Window("pier");
        pages.Window("station");
        Require(legacy.SequenceEqual(File.ReadAllBytes(original)), "old notebook touched");
        var copy = new Notebook(area, false);
        Require(copy.Warning == null && copy.Tides.FishSketch == 5 && copy.Tides.Records["fish.5"] == 9 &&
            copy.Tides.Records["cargo.0"] == 2 && copy.Tides.Findings.Contains("退潮后的钟") && copy.Tides.Landscape == "pier" &&
            copy.Tides.Studies.Contains("code.3") && copy.Tides.Revisit.Contains("code.3"), "notebook persistence");
        copy.Study("code.3", true, true);
        byte[] latest = File.ReadAllBytes(tide);
        var demo = new Notebook(area, true);
        demo.Study("words.3", true, true);
        demo.Record("fish.3", 1, true);
        Require(demo.Tides.FishSketch == null && !demo.Tides.Studies.Contains("code.3") &&
            latest.SequenceEqual(File.ReadAllBytes(tide)) && legacy.SequenceEqual(File.ReadAllBytes(original)), "demo touched notes");
        Require(!new Notebook(area, false).Tides.Revisit.Contains("code.3"), "clean retry did not persist");
        foreach (var bad in new[] { "{", "null", "{\"Format\":2}", "{\"Findings\":[\"x\"]}", "{\"FishSketch\":98}", "{\"Landscape\":\"pier\"}",
                     "{\"Records\":{\"fish.0\":-1}}", "{\"Studies\":null}", "{\"Revisit\":[\"absent\"]}", new string(' ', 131073) })
        {
            File.WriteAllText(tide, bad);
            var damaged = new Notebook(area, false);
            damaged.Study("map.2", true, true);
            Require(damaged.Warning != null && File.ReadAllText(tide) == bad && damaged.Data.Practice.Contains("code.1"), "overwrote bad tide profile");
        }
        Console.WriteLine("PASS: 0.21 notebook unchanged, independent new records reload, isolated demo, unknown coast + invalid fish blocked, review cleared, 10 damaged notebook inputs preserved");

        var catalog = Handbook.Load();
        string source = Path.Combine(area, "test.sqlite3");
        string target = Path.Combine(area, "recover.sqlite3");
        var clock = new Clock();
        void Advance(Companion buddy) => buddy.SkipPreview(TimeSpan.FromMilliseconds(buddy.Current!.Plan.Duration + 1200));
        using (var first = new Store(source))
        {
            var pet = new Companion(catalog, first, clock);
            pet.Start(catalog.Courses["garden.1"]);
            Advance(pet);
            pet.Start(catalog.Jobs["nursery"]);
            pet.SkipPreview(TimeSpan.FromMinutes(3));
            pet.Pause();
        }
        using (var second = new Store(source))
        {
            var pet = new Companion(catalog, second, clock);
            Require(pet.Current is { Paused: true, Plan.Pay: 10 }, "pay snapshot reopen");
            pet.Resume();
            Advance(pet);
            Require(pet.State.Minor == 1000, "saved pay");
            var trip = pet.Prepare(new Pack("near", "pier", [], null, 40, null));
            pet.Depart(Voyage.Pace(trip, true, 40));
        }
        clock.Skip(TimeSpan.FromMinutes(23));
        using (var third = new Store(source))
        {
            var pet = new Companion(catalog, third, clock);
            Require(pet.Trip?.Visited == 1 && pet.Current?.Plan.Minutes == 40 &&
                pet.Letters().Single().Detail.Contains("退潮后的钟"), "offline route half");
        }
        clock.Skip(TimeSpan.FromMinutes(19));
        using (var fourth = new Store(source))
        {
            var pet = new Companion(catalog, fourth, clock);
            Require(pet.Trip == null && pet.Current == null && pet.Album().Single().Visits == 1 && pet.Letters().Count == 1, "offline finish exactly once");
            Store.ImportLife(fourth.ExportLife(false), target, catalog);
        }
        using (var restored = new Store(target))
        {
            var pet = new Companion(catalog, restored, clock);
            Require(pet.State.Minor == 1000 && pet.Letters().Single().Detail.Contains("退潮后的钟") && pet.State.Skills["garden"] == 1, "life import");
        }
        Console.WriteLine("PASS: temporary SQLite 4 lifetimes: 10-shell shift resumed, offline slow trip 23+19 minutes / 1 letter / 1 arrival, .petlife export-import");
        return 0;
    }
}
