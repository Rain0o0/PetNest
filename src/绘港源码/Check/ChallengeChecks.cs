using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    HarborPanel Detail()
    {
        var live = (ConditionalWeakTable<Window, HarborPanel>)typeof(HarborPanel).GetField("live", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        if (!live.TryGetValue(panel, out var surface)) throw new InvalidOperationException("no active harbor object");
        return surface;
    }
    T Detail<T>(string key)=>(T)typeof(HarborPanel).GetField(key,Private)!.GetValue(Detail())!;

    static void Unload(CargoRound round, Action<int>? press = null)
    {
        int limit = CargoRound.Paths[round.Layout].Count;
        for (int n = 0; n < limit; n++)
        {
            var step = CargoRound.Paths[round.Layout];
            Require(step.Count == limit - n, "layout distance");
            foreach (int index in new[] { step.From, step.To })
            {
                round.Select(index);
                press?.Invoke(index);
            }
        }
        Require(round.Won && round.Moves == round.Puzzle.Par, "unreachable cargo");
    }

    static void Season(int day)
    {
        var layouts = new HashSet<string>();
        var catches = new HashSet<string>();
        int low = 100, high = 0, fast = 100, longCast = 0;
        for (int i = 0; i < 3660; i++)
        {
            var game = new CargoRound(-1, day + i);
            Require(layouts.Add(game.Layout) && CargoRound.Docks.All(x => x.Layout != game.Layout) &&
                Challenges.Cargo(day + i) == game.Puzzle, "manifest " + i);
            low = Math.Min(low, game.Puzzle.Par);
            high = Math.Max(high, game.Puzzle.Par);
            Unload(game);
            var next = Challenges.Fishing(day + i);
            var again = Challenges.Fishing(day + i);
            catches.Add(next.Index + "/" + next.Fish.Distance + "/" + string.Join(":", next.Fish.Pull));
            var steps = CastPath(next.Fish);
            Require(steps.Count == next.Par && again.Fish.Pull.SequenceEqual(next.Fish.Pull), "daily tide " + i);
            var tackle = new PierRod();
            tackle.Cast(next.Index, next);
            foreach (int action in steps) tackle.Pull(action);
            Require(tackle.Line.Status == LineState.Landed && tackle.Turn == next.Par, "invalid daily wave");
            fast = Math.Min(fast, next.Par);
            longCast = Math.Max(longCast, next.Par);
        }
        Require(catches.Count > 1500, "daily fish variety");
        Console.WriteLine($"3660 town days: cargo {layouts.Count} distinct solvable manifests, {low}..{high} moves; fishing {catches.Count} distinct species/wave/distance sets, {fast}..{longCast} turns; all par paths replayed");
        var one = DayRecord.Finish(null, day, day, 10, 8, false);
        var two = DayRecord.Finish(one, day, day, 8, 8, true);
        var same = DayRecord.Finish(two, day, day, 8, 8, true);
        var tomorrow = DayRecord.Finish(two, day + 1, day + 1, 9, 9, true);
        var missing = DayRecord.Finish(tomorrow, day + 3, day + 3, 10, 9, true);
        Require(one is { Best: 10, Independent: null, Gold: 0 } && two is { Best: 8, Independent: 8, Gold: 1, Streak: 1 } &&
            same == two && tomorrow is { Streak: 2, Gold: 2, Days: 2 } && missing is { Streak: 1, Gold: 2, Days: 3 }, "score replay");
        Require(DayRecord.Finish(tomorrow, day, day, 8, 8, true) == tomorrow &&
            DayRecord.Finish(one, day + 1, day, 8, 8, true) == one &&
            DayRecord.Finish(null, day, day, 3, 4, true) == null, "stale day accepted");
    }

    internal void ChallengesCheck()
    {
        Go(15); Hit("arcade.cargo"); Hit("cargo.daily");
        int day = pet.Community.Day;
        Season(day);
        var pages = Detail<Notebook>("book").Tides;
        void Solve() => Unload(new CargoRound(-1, day), i => Hit("cargo.stack." + i));
        Hit("cargo.hint"); Hit("cargo.stack." + CargoRound.Paths[Challenges.Cargo(day).Layout].From);
        Solve();
        Require(pages.Manifest is { Independent: null, Gold: 0 } && pages.Records.Count == 0, "hint earned solo");
        Hit("cargo.reset"); Solve();
        Require(pages.Manifest is { Perfect: true, Gold: 1, Days: 1 } && pages.Records.Count == 0 && Has("cargo.next"), "cargo result");
        Picture("manifest-gold");
        Hit("cargo.next");
        Require(Has("stamp.pin.tide") && !Has("stamp.pin.dock"), "passport mixed records");
        Hit("stamp.pin.tide"); Go(0);
        Require(Find<TextBlock>("PageHint").Text.Contains("潮汐领航员"), "crest missing");
        Picture("title");
        Go(4); Hit("journal.passport"); Hit("stamp.filter.earned");
        Require(Has("stamp.pin.tide") && !Has("stamp.go.exam"), "passport filter");
        Picture("title-page");
        Hit("stamp.pin.tide"); Hit("stamp.filter.all"); Hit("stamp.go.fish");
        Require(Has("rod.daily") && pages.Crest == null, "clear crest");
        var target = Challenges.Fishing(day);
        Hit("rod.daily");
        foreach (int move in CastPath(target.Fish)) Hit("rod.pull." + move);
        Require(Has("rod.stamps") && !Has("rod.pin") && pages.Records.Count == 0 && pages.Tide is { Perfect: true, Gold: 1, Days: 1 }, "daily fish result");
        Picture("tide-gold");
        Hit("rod.alt");
        foreach (int move in CastPath(target.Fish)) Hit("rod.pull." + move);
        Require(pages.Tide is { Gold: 1, Days: 1 }, "duplicate gold");
        Hit("rod.again"); Hit("rod.daily");
        pet.SkipPreview(TimeSpan.FromDays(1)); Refresh(); Arrange(916, 694);
        Require(Has("rod.daily") && !Has("rod.end") && pet.Community.Day > day, "tide rollover");
        Hit("arcade.back"); Hit("arcade.cargo"); Hit("cargo.daily");
        var nextDay = pet.Community.Day;
        var current = Detail<Dictionary<int, CargoRound>>("cargo")[-1];
        Require(current.Day == nextDay && !current.Won && current.Moves == 0, "reset after midnight");
        Unload(new CargoRound(-1, nextDay), i => Hit("cargo.stack." + i));
        Require(pages.Manifest is { Days: 2, Streak: 2, Gold: 2 } && pages.Records.Count == 0 && pet.State.Minor == 0 && pet.State.Energy == 80 &&
            pet.Current == null && pet.Game == null, "daily reward or cost");
        Console.WriteLine("UI: assisted → solo gold → passport → wear/remove → fish at par twice = 1 gold; next day manifest streak 2, 0 regular records, 0 debits");
        TrialFiles(day);
        CheckHidden();
    }

    void TrialFiles(int day)
    {
        string dir = Path.Combine(folder, "log-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "tide-notebook.json");
        string old = """{"Format":1,"Findings":["退潮后的钟"],"Studies":["code.1"],"Revisit":[],"Records":{"fish.5":9,"cargo.0":2},"FishSketch":5,"Landscape":"pier"}""";
        File.WriteAllText(path, old, new UTF8Encoding(false));
        var first = new Notebook(dir, false);
        Require(first.Warning == null && File.ReadAllText(path) == old && first.Tides.Exams.Rounds == 0, "0.22 open mutated notes");
        var game = new CargoRound(-1, day);
        Unload(game); first.FinishCargo(game, day);
        first.Wear("tide");
        var rod = new PierRod();
        var fish = Challenges.Fishing(day);
        rod.Cast(fish.Index, fish);
        foreach (int n in CastPath(fish.Fish)) rod.Pull(n);
        first.FinishFishing(rod, day);
        var test = new Exam(first.Tides, day);
        foreach (var q in test.Questions) q.Submit(q.Task.Answer);
        first.Grade(test); first.Grade(test);
        var loaded = new Notebook(dir, false);
        var copy = loaded.Tides;
        Require(loaded.Warning == null && copy.Manifest?.Gold == 1 && copy.Tide?.Gold == 1 && copy.Crest == "tide" && copy.Exams is { Rounds: 1, Best: 5, Perfect: 1 } &&
            copy.Records.Count == 2 && copy.FishSketch == 5 && copy.Landscape == "pier" && copy.Studies.Contains("code.1"), "0.23 data lost");
        string latest = File.ReadAllText(path);
        var demo = new Notebook(dir, true);
        demo.Wear("class"); demo.FinishCargo(game, day);
        Require(latest == File.ReadAllText(path) && demo.Tides.Tide == null, "demo file access");
        foreach (var broken in new[] { """{"Exams":null}""", """{"Crest":"missing"}""", """{"Manifest":{"Day":42}}""",
            """{"Tide":{"Day":1,"Streak":2,"Days":1,"Best":7}}""", """{"Exams":{"Rounds":1,"Best":9}}""" })
        {
            File.WriteAllText(path, broken, new UTF8Encoding(false));
            var bad = new Notebook(dir, false); bad.Wear("tide");
            Require(bad.Warning != null && File.ReadAllText(path) == broken, "broken profile overwritten");
        }
        Console.WriteLine("notebook: 0.22 read-only load; 0.23 daily logs + quiz + crest round-trip; demo isolated; 5 malformed records preserved");
    }

    internal void ExamsCheck()
    {
        int day = pet.Community.Day;
        var model = new TidePages();
        var seen = new HashSet<string>();
        int rounds = 600;
        for (int n = 0; n < rounds; n++)
        {
            var exam = new Exam(model, day + n / 3);
            Require(exam.Questions.Length == 5 && exam.Questions.DistinctBy(x => x.Study.Subject).Count() == 5 && !exam.Finish(model), "sampling");
            if (model.Revisit.Count == 1) Require(exam.Item.Study.Key == model.Revisit.First(), "weak points not first");
            exam.Next();
            Require(exam.Position == 0, "skip unanswered");
            for (int j = 0; j < 5; j++)
            {
                var q = exam.Item;
                seen.Add(q.Study.Key + "." + q.Variant);
                Require(q.Options.Distinct().Count() == 3 && !q.Submit("invalid") && q.Submit(j == 4 && n % 3 == 0 ? q.Task.Other : q.Task.Answer) &&
                    !q.Submit(q.Task.Answer), "option submission");
                exam.Next();
            }
            Require(exam.Finish(model) && !exam.Finish(model) && model.Valid(), "duplicate grade");
        }
        Require(model.Exams is { Rounds: 600, Points: 2800, Best: 5, Perfect: 400 } && model.Studies.Count == 96 && seen.Count == 288, "coverage " + seen.Count);
        Console.WriteLine($"sampling: {rounds} rounds / 3000 answers / {seen.Count} variants, five disciplines each, revisit priority + one grade only; {model.Exams.Points} points, {model.Exams.Perfect} perfect");
        Go(4); Hit("journal.book"); Hit("exam.start");
        var live = Detail<Exam>("exam");
        var pages = Detail<Notebook>("book").Tides;
        string missed = live.Item.Study.Key;
        void Submit(int bad)
        {
            for (int i = 0; i < 5; i++)
            {
                var item = Detail<Exam>("exam").Item;
                int index = Array.IndexOf(item.Options, i == bad ? item.Task.Other : item.Task.Answer);
                var stale = Button("exam.choice." + index);
                Hit("exam.choice." + index);
                Click(stale);
                Require(Content.Contains(item.Task.Reason) && Content.Contains(item.Task.Takeaway) && !Has("exam.choice.0"), "exam feedback");
                if (i == 1 && bad == 0)
                {
                    Go(2); Go(4); Hit("journal.book"); Hit("exam.start");
                    Require(Detail<Exam>("exam") == live && live.Position == 1 && Content.Contains(item.Task.Reason) && pages.Exams.Rounds == 0, "resume exam");
                }
                Hit("exam.next");
            }
        }
        Submit(0);
        Require(pages.Exams is { Rounds: 1, Last: 4 } && pages.Revisit.SetEquals([missed]) && pages.Studies.Count == 4 &&
            Content.Contains("答对 4 / 5") && Has("exam.review." + missed), "4/5 feedback");
        Picture("exam-four");
        Hit("exam.review." + missed);
        Require(Has("lab.back") && Detail<Seminar>("seminar").Key == missed && Detail<int>("variant") != live.Questions[0].Variant, "review");
        Go(4); Hit("journal.book"); Hit("exam.start"); Hit("exam.result");
        Require(Detail<Exam>("exam").Item.Study.Key == missed, "wrong selection");
        Submit(-1);
        Require(pages.Exams is { Rounds: 2, Best: 5, Last: 5, Points: 9, Perfect: 1 } && pages.Revisit.Count == 0, "second score");
        Hit("journal.passport"); Hit("stamp.filter.earned");
        Require(Has("stamp.pin.study") && Has("stamp.pin.exam") && !Has("stamp.pin.class"), "exam stamps");
        Require(pet.State.Minor == 0 && pet.State.Skills.Values.Sum() == 0 && pet.State.Energy == 80 && pet.Current == null, "quiz gained xp or money");
        Console.WriteLine("UI: 4/5 with break and resume → review new variant → 5/5, 9/10 total, 2 titles, 0 skill or wallet change");
        CheckHidden();
    }
}
