using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Domain;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void DockPuzzle()
    {
        Require(CargoRound.Paths.Count == 33600, $"states {CargoRound.Paths.Count}");
        foreach (var (layout, turn) in CargoRound.Paths)
        {
            if (layout == CargoRound.Goal) { Require(turn.Count == 0, "goal"); continue; }
            var next = CargoRound.Transfer(layout.Split('|'), turn.From, turn.To);
            Require(next != null && CargoRound.Paths[next].Count == turn.Count - 1, "dead end " + layout);
        }
        Go(15);
        Hit("arcade.cargo");
        Picture("cargo-start");
        Hit("cargo.stack.3");
        Hit("cargo.stack.0");
        Require(Content.Contains("已满三层") && !Button("cargo.undo").IsEnabled, "full deck");
        Hit("cargo.stack.3");
        Hit("cargo.stack.3");
        Hit("cargo.stack.2");
        Hit("cargo.undo");
        Require(!Button("cargo.undo").IsEnabled, "undo");
        Hit("cargo.hint");
        Require(Content.Contains("最快还要 2 步"), "wrong hint");
        Go(0);
        Go(15);
        Arrange(916, 694);
        Require(Content.Contains("最快还要 2 步"), "resume cargo");
        Hit("cargo.reset");
        int total = 0;
        for (int level = 0; level < CargoRound.Docks.Length; level++)
        {
            var r = new CargoRound(level);
            Require(CargoRound.Paths[r.Layout].Count == r.Puzzle.Par, "par " + level);
            Hit("cargo.level." + level);
            if (level == 3) { Theme(); Picture("cargo-dark"); }
            if (level == 7) { Hit("cargo.hint"); Picture("cargo-hint"); Hit("cargo.reset"); }
            while (!r.Won)
            {
                var (a, b, length) = CargoRound.Paths[r.Layout];
                r.Select(a);
                Hit("cargo.stack." + a);
                r.Select(b);
                Hit("cargo.stack." + b);
                total++;
                Require(r.Moves <= 16, "loop");
            }
            Require(Has("cargo.next") && Content.Contains("最短走法"), "cargo win " + level);
        }
        Picture("cargo-win");
        Hit("arcade.back");
        Require(Content.Contains("过关 8/8"), "cargo collection");
        Console.WriteLine($"cargo: {CargoRound.Paths.Count} states, each hint reduces distance by 1, 8 levels won in {total} moves, full/undo/reset/resume/flag");
        Hit("arcade.rod");
        Picture("rod-empty");
        Hit("rod.depth.0");
        Hit("rod.pull.0");
        Hit("rod.pull.0");
        Require(Content.Contains("线断了"), "tension");
        Hit("rod.again");
        Hit("rod.pull.2");
        Hit("rod.pull.2");
        Require(Content.Contains("脱钩") || Content.Contains("线松了"), "slack");
        Hit("rod.again");
        Go(14);
        Go(15);
        Arrange(916, 694);
        Require(Has("rod.pull.0"), "resume fish");
        int turns = 0;
        foreach (var (fish, id) in PierRod.Species.Select((f, i) => (f, i)))
        {
            if (id > 0) Hit("rod.depth." + id / 3);
            Require(Content.Contains(fish.Name), "species " + id);
            var r = new PierRod();
            r.Cast(id);
            if (id == 3) { Theme(); Picture("rod-green"); }
            if (id == 6) { Theme(); Picture("rod-deep"); }
            var moves = CastPath(fish);
            foreach (int action in moves)
            {
                var forecast = r.Predict(action);
                r.Pull(action);
                Require(r.Line == forecast && r.Line.Tension is >= 1 and <= 8, "forecast");
                Hit("rod.pull." + action);
                turns++;
            }
            Require(r.Line.Status == LineState.Landed && Content.Contains("入册了") && Content.Contains(fish.Detail), "land " + id);
            if (id == 7)
            {
                Picture("catch");
                Hit("rod.pin");
                Require(Has("room.unpin-fish") && Content.Contains("星港的船旗"), "room prizes");
                Picture("prizes");
                Hit("room.unpin-fish");
                Require(!Has("room.unpin-fish"), "fish pinned");
                Go(15);
            }
            Hit("rod.again");
        }
        Require(Content.Contains("9 / 9"), "fish index");
        Picture("rod-album");
        Hit("rod.print.8");
        Hit("rod.fish.8");
        Require(Content.Contains("银河邮差"), "rerun");
        Hit("rod.end");
        Hit("arcade.back");
        Require(pet.State.Minor == 0 && pet.Current == null && pet.Game == null && pet.State.Energy == 80, "mini-game costs");
        Go(0);
        Hit("home.room");
        Require(Content.Contains("银河邮差"), "fish display");
        Console.WriteLine($"fishing: nine species in {turns} moves, snap + slack + retry + swap + re-catch, gear/coins/energy unchanged");
        CheckHidden();
    }

    static List<int> CastPath(Catch fish)
    {
        var start = new Haul(4, fish.Distance, LineState.Hooked);
        var frontier = new Dictionary<Haul, List<int>> { [start] = [] };
        for (int turn = 0; turn < fish.Pull.Length; turn++)
        {
            var after = new Dictionary<Haul, List<int>>();
            foreach (var (haul, history) in frontier)
            for (int move = 0; move < 3; move++)
            {
                var state = PierRod.Evaluate(fish, turn, haul, move);
                if (state.Status == LineState.Landed) return [.. history, move];
                if (state.Status == LineState.Hooked) after.TryAdd(state, [.. history, move]);
            }
            frontier = after;
        }
        throw new InvalidOperationException("no legal path: " + fish.Name);
    }

    internal void TimeTrials()
    {
        Go(12);
        Hit("route.park");
        Hit("ticket.go");
        Press("快进至到家");
        Refresh();
        Go(15);
        Theme();
        Picture("games-dark");
        foreach (string kind in Arcade.Games.Keys)
        {
            Hit("timed." + kind);
            Require(pet.Game?.Kind == kind, "start " + kind);
            Refresh();
            Picture("trial-" + kind);
            if (kind == "palette")
            {
                Click(Find<System.Windows.Controls.Button>("PauseRun"));
                Refresh();
                Click(Find<System.Windows.Controls.Button>("PauseRun"));
                Refresh();
                Arrange(916, 694);
            }
            Require(All<ArcadeArt>(body).Count() == pet.Game!.Tiles.Length, "missing art " + kind);
            Require(All<ArcadeArt>(body).All(x => x.ActualHeight >= 28 && x.ActualWidth >= 42),
                "blank timed tiles " + kind + ": " + string.Join(",", All<ArcadeArt>(body).Select(t => t.RenderSize)));
            int taps = 0;
            while (pet.Game is { } state)
            {
                int slot = kind == "puzzle" ? state.Selected >= 0 ? Array.IndexOf(state.Tiles, state.Selected) :
                    Enumerable.Range(0, 9).First(n => state.Tiles[n] != n) : Array.IndexOf(state.Tiles, state.Path[state.Progress]);
                Require(AutomationProperties.GetName(Button("time." + slot)).Length > 0, "unnamed");
                Hit("time." + slot);
                if (kind == "puzzle" && taps == 0) Picture("puzzle-selection");
                Require(++taps <= 18, "unexpected taps");
            }
            Refresh();
            Require(pet.Stickers().Contains(kind), "missing sticker " + kind);
            Console.WriteLine($"timed {kind}: {taps} UI presses, sticker awarded");
        }
        Require(pet.Stickers().Count == 5 && pet.State.Mood == 70, "timed rewards " + pet.State.Mood);
        CheckHidden();
    }
}
