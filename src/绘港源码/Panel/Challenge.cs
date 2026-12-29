namespace PetNest.Harbor;

internal sealed record DayRecord(int Day, int Best, int? Independent, int Days, int Streak, int Gold, bool Perfect)
{
    public bool Valid() => Day > 0 && Day <= DateOnly.MaxValue.DayNumber && Best is >= 1 and <= 1000000 &&
        (Independent == null || Independent >= Best && Independent <= 1000000) &&
        Days > 0 && Days <= Day && Streak > 0 && Streak <= Days && Gold >= 0 && Gold <= Days &&
        (!Perfect || Independent == Best && Gold != 0);

    public static DayRecord? Finish(DayRecord? previous, int current, int issued, int result, int par, bool independent)
    {
        if (current <= 0 || issued != current || previous?.Day > current || result < par || par < 1 || result > 1000000) return previous;
        bool repeat = previous?.Day == current;
        int best = repeat ? Math.Min(previous!.Best, result) : result;
        int? solo = repeat ? previous!.Independent : null;
        if (independent && (solo == null || result < solo)) solo = result;
        int days = (previous?.Days ?? 0) + (repeat ? 0 : 1);
        int streak = repeat ? previous!.Streak : previous?.Day == current - 1 ? previous.Streak + 1 : 1;
        bool perfect = solo == par;
        int gold = (previous?.Gold ?? 0) + (perfect && !(repeat && previous!.Perfect) ? 1 : 0);
        return new(current, best, solo, days, streak, gold, perfect);
    }

    public string Progress(int day) => (Day == day ? Perfect ? "今日金章" : "今天已完成" : "今天未完成") +
        $"　累计 {Days} 天" + (Day >= day - 1 && Streak > 1 ? $"　连续 {Streak} 天" : "") + $"　金章 {Gold} 枚";
}

internal sealed record TideTarget(int Day, int Index, Catch Fish, int Par);

internal static class Challenges
{
    static readonly Lazy<string[]> layouts = new(() => CargoRound.Paths
        .Where(x => x.Value.Count is >= 6 and <= 15 && !CargoRound.Docks.Any(d => x.Key == d.Layout))
        .Select(x => x.Key).Order(StringComparer.Ordinal).ToArray());
    static readonly Lazy<int> interval = new(() =>
    {
        int total = layouts.Value.Length;
        for (int i = total * 7 / 17; i < total; i++)
        {
            int a = total, b = i;
            while (b != 0) (a, b) = (b, a % b);
            if (a == 1) return i;
        }
        return 1;
    });

    internal static int Count=>layouts.Value.Length;
    internal static DockPuzzle Cargo(int day)
    {
        string layout = layouts.Value[(int)((day * (long)interval.Value + 613) % layouts.Value.Length)];
        return new("今日货单", layout, CargoRound.Paths[layout].Count);
    }

    internal static int Target(Catch fish)
    {
        var line = new HashSet<Haul> { new(4, fish.Distance, LineState.Hooked) };
        for (int turn = 0; turn < fish.Pull.Length && line.Count != 0; turn++)
        {
            var following = new HashSet<Haul>();
            foreach (var current in line)
            for (int move = 0; move < PierRod.Move.Length; move++)
            {
                var after = PierRod.Evaluate(fish, turn, current, move);
                if (after.Status == LineState.Landed) return turn + 1;
                if (after.Status == LineState.Hooked) following.Add(after);
            }
            line = following;
        }
        return 0;
    }

    // 连续选同一档就能上岸的浪序不作为题目。
    static bool NeedsAdjustment(Catch fish)
    {
        for (int action = 0; action <= 1; action++)
        {
            var line = new Haul(4, fish.Distance, LineState.Hooked);
            for (int turn = 0; turn < fish.Pull.Length && line.Status == LineState.Hooked; turn++)
                line = PierRod.Evaluate(fish, turn, line, action);
            if (line.Status == LineState.Landed) return false;
        }
        return true;
    }

    // 自由潮不占每日目标。每道新浪先跑收线搜索，避免出现无法起鱼的局面。
    internal static TideTarget Drift(int seed,int index)
    {
        var basis=PierRod.Species[index];
        var rolls=new Random(seed);
        for(int n=0;n<48;n++)
        {
            int[] waves=basis.Pull.Select(x=>Math.Clamp(x+rolls.Next(-1,2),-2,3)).ToArray();
            rolls.Shuffle(waves);
            int offset=rolls.Next(3);
            var next=basis with{Pull=waves,Distance=basis.Distance+offset};
            int best=Target(next);
            if(best>0 && NeedsAdjustment(next) && !basis.Pull.SequenceEqual(waves))return new(0,index,next,best);
        }
        return new(0,index,basis,Target(basis));
    }

    internal static TideTarget Fishing(int day)
    {
        int index = day % PierRod.Species.Length * 5 % PierRod.Species.Length;
        var basis = PierRod.Species[index];
        var waves = new Random(day);
        for (int attempt = 0; attempt < 24; attempt++)
        {
            var pull = (int[])basis.Pull.Clone();
            waves.Shuffle(pull);
            pull[0] = waves.Next(-1, 3);
            pull[^2] = waves.Next(-2, 3);
            if (basis.Pull.SequenceEqual(pull)) continue;
            var next = basis with { Pull = pull, Distance = basis.Distance + waves.Next(2) };
            int turns = Target(next);
            if (turns != 0 && NeedsAdjustment(next)) return new(day, index, next, turns);
        }
        return new(day, index, basis, Target(basis));
    }
}
