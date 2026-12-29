using System.IO;
using PetNest.Harbor;
using static Harbor.Check.Screen;

namespace Harbor.Check;

internal static class RoundChecks
{
    static string State(Round r) => $"{r.Status} {r.Moves} {r.Boat} {r.Mask} {r.Playing} {r.First} {r.Second} {r.Won} {string.Join(',', r.Tiles)}";
    public static Round Solve(Ticket t, bool undo)
    {
        var r = new Round(t);
        string begin = State(r);
        Require(!r.Won && !r.Move(100) && !r.Move(-2) && begin == State(r), $"initial state {t.Key}");
        for (int step = 0; step < 120 && !r.Won; step++)
        {
            string before = State(r);
            var hint = r.Hint();
            Require(r.Move(hint.Cell), $"illegal hint {t} {hint} {r.Status}");
            if (undo && !r.Won)
            {
                r.Undo();
                Require(before == State(r) && r.UsedHelp, $"undo {t.Key}");
                Require(r.Move(hint.Cell), "replay");
            }
        }
        Require(r.Won && r.Moves > 0 && !r.Move(0), $"unsolved {t} {State(r)}");
        var noHelp = new Round(t);
        foreach (int step in r.Steps) Require(noHelp.Move(step), "trace");
        Require(!noHelp.UsedHelp && State(noHelp) == State(r), $"determinism {t.Key}");
        noHelp.Reset();
        Require(State(noHelp) == begin && !noHelp.UsedHelp, "reset");
        return r;
    }

    static void Detours(int startDay)
    {
        var random = new Random(21903);
        int moves = 0;
        for (int i = 0; i < 360; i++)
        {
            var r = new Round(Ticket.Daily(startDay + i));
            for (int step = 0; step < 21 && !r.Won; step++)
            {
                if(r.Ticket.Id=="tower" && !r.CanFinish)
                {
                    int fuel=r.RemainingFuel;
                    r.Undo();
                    Require(r.RemainingFuel>fuel && r.CanFinish,"no retreat");
                }
                var legal = Enumerable.Range(-1, r.Tiles.Length + 1).Where(r.Legal).ToArray();
                Require(legal.Length > 0, $"stuck before hint: {r.Ticket}");
                string before = State(r);
                int cell = legal[random.Next(legal.Length)];
                Require(r.Move(cell), $"random move: {r.Ticket}");
                moves++;
                if (!r.Won && step % 4 == 0)
                {
                    r.Undo();
                    Require(before == State(r), $"undo random: {r.Ticket}");
                }
            }
            if(!r.CanFinish) r.Undo();
            for (int j = 0; j < 120 && !r.Won; j++)
                Require(r.Move(r.Hint().Cell), $"blocked hint after detour: {r.Ticket} {r.Status}");
            Require(r.Won, $"unsolved after detour: {r.Ticket}");
        }
        Console.WriteLine($"PASS: 360 random detours with {moves} legal moves, undos and hints reached a solution");
    }

    internal static int Test(string path)
    {
        var folder = Directory.CreateDirectory(Path.Combine(path, "isolated-" + Guid.NewGuid().ToString("N"))).FullName;
        const int day = 739968;
        var temp = new Notebook(folder, true);
        var unfinished = new Round(Ticket.Album.First());
        temp.Finish(unfinished, day);
        Require(temp.Count == 0, "unearned");
        temp.Finish(Solve(new("green", 2), false), day);
        Require(temp.Count == 0, "locked");
        foreach (var t in Ticket.Album)
        {
            var r = Solve(t, true);
            temp.Finish(r, day);
            var once = temp.Score(t);
            Require(once is { Solo: null, FirstDay: day } && once.Best == r.Moves, "hinted record");
            temp.Finish(r, day + 1);
            Require(once == temp.Score(t), "duplicate reward");
            var replay = new Round(t);
            foreach (int move in r.Steps) replay.Move(move);
            temp.Finish(replay, day + 2);
            Require(temp.Score(t)!.Solo == replay.Moves && temp.Score(t)!.FirstDay == day, "personal best");
            Console.WriteLine($"{t.Key} {t.Story.Title} steps={r.Moves} solved, undo/replay/reset OK");
        }
        temp.Pin(Ticket.Album.Last());
        temp.Answer("code.1");
        Require(temp.Count == 18 && Directory.GetFiles(folder).Length == 0, "demo wrote file");
        var ids = new HashSet<(string, int)>();
        for (int i = 0; i < 1800; i++)
        {
            var t = Ticket.Daily(day + i);
            ids.Add((t.Id, t.Chapter));
            var r = Solve(t, i % 60 == 0);
            temp.Finish(r, day + i);
            Require(temp.Score(t)?.Best == r.Moves && temp.Score(Ticket.Daily(day + i + 1)) == null, "daily");
        }
        Require(ids.Count == 18 && temp.Count == 18, "daily coverage");
        Console.WriteLine("PASS: 1800 daily boards across 6 games x 3 levels, demo writes=0");
        Detours(day);
        var book = new Notebook(folder, false);
        var first = Ticket.Album.First();
        book.Pin(first);
        Require(book.Display == null, "locked pin");
        book.Finish(Solve(first, false), day);
        book.Pin(first);
        book.Answer("archive");
        book.Answer("archive");
        var restored = new Notebook(folder, false);
        Require(restored.Warning == null && restored.Count == 1 && restored.Display == first && restored.Data.Practice.SetEquals(["archive"]), "save round-trip");
        var filename = Directory.GetFiles(folder).Single();
        foreach (var damaged in new[] { "{oops", """{"Cards":{"green.0":{"Best":1,"FirstDay":4000000}}}""",
            """{"Cards":{"green.2":{"Best":1,"FirstDay":739968}}}""", """{"Practice":["wrong"]}""", """{"Pin":"x"}""" })
        {
            File.WriteAllText(filename, damaged);
            var bad = new Notebook(folder, false);
            bad.Answer("archive");
            Require(bad.Warning != null && File.ReadAllText(filename) == damaged, "protect damaged file");
        }
        Console.WriteLine("PASS: separate profiles, earned pins only, best scores, deduplication, damaged file preserved");
        return 0;
    }
}
