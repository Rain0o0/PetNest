namespace PetNest.Harbor;

internal record DockPuzzle(string Name, string Layout, int Par);

internal sealed class CargoRound
{
    public static readonly DockPuzzle[] Docks =
    [
        new("初次靠岸", "AAA|BB|CC|BC", 2),
        new("两艘晚船", "AAA|BBC|CCB|", 3),
        new("趁潮卸货", "AA|BBC|CAC|B", 5),
        new("给栈桥让路", "C|BB|CAA|BCA", 7),
        new("临时加一班", "CA|BCA|CA|BB", 9),
        new("急件先走", "A|CCA|BBA|BC", 11),
        new("雾里的旗子", "BAB|CAC||BCA", 13),
        new("末班货轮", "CAC|ACB|ABB|", 16)
    ];
    public const string Goal = "AAA|BBB|CCC|";
    public static readonly string[] Pier = ["日光", "月湾", "星港", "中转"];
    public static readonly string[] Mark = ["太阳", "月亮", "星星"];
    readonly Stack<string> undo = new();
    public int Level { get; }
    public int Day { get; }
    public DockPuzzle Puzzle { get; }
    public string Layout { get; private set; }
    internal CargoRound(DockPuzzle free)
    {
        Level=-2;
        Puzzle=free;
        Layout=Puzzle.Layout;
    }

    public CargoRound(int level, int day = 0)
    {
        Level = level;
        Day = day;
        Puzzle = day == 0 ? Docks[level] : Challenges.Cargo(day);
        Layout = Puzzle.Layout;
    }
    public int Selected { get; private set; } = -1;
    public int Moves => undo.Count;
    public bool Won => Layout == Goal;
    public bool UsedHint { get; private set; }
    public string Status { get; private set; } = "拖动顶箱，或按两个码头的编号（1–4）。";
    static readonly Lazy<Dictionary<string, (int From, int To, int Count)>> paths = new(BuildPaths);
    internal static IReadOnlyDictionary<string, (int From, int To, int Count)> Paths => paths.Value;

    internal static string? Transfer(string[] lanes, int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from > 3 || to > 3 || lanes[from].Length == 0 || lanes[to].Length >= 3) return null;
        var next = (string[])lanes.Clone();
        next[to] += lanes[from][^1];
        next[from] = lanes[from][..^1];
        return string.Join("|", next);
    }

    static Dictionary<string, (int From, int To, int Count)> BuildPaths()
    {
        var found = new Dictionary<string, (int, int, int)>(33600, StringComparer.Ordinal) { [Goal] = (-1, -1, 0) };
        var queue = new Queue<string>();
        queue.Enqueue(Goal);
        while (queue.TryDequeue(out var current))
        {
            var lanes = current.Split('|');
            int count = found[current].Item3 + 1;
            for (int from = 0; from < 4; from++)
            for (int to = 0; to < 4; to++)
                if (Transfer(lanes, from, to) is { } next && found.TryAdd(next, (to, from, count))) queue.Enqueue(next);
        }
        return found;
    }

    public bool Drag(string original,int from,int to)
    {
        if(Won || original!=Layout || Transfer(Layout.Split('|'),from,to)==null) return false;
        Selected=from;
        Select(to);
        return true;
    }

    public void Select(int pier)
    {
        if (Won || pier is < 0 or > 3) return;
        var piles = Layout.Split('|');
        if (Selected == pier)
        {
            Selected = -1;
            Status = "放回原处了。";
        }
        else if (Selected == -1)
        {
            if (piles[pier] == "") { Status = "空码头。先选有货的一列。"; return; }
            Selected = pier;
            Status = $"吊起了{Mark[piles[pier][^1] - 'A']}箱。点目标码头放下。";
        }
        else if (Transfer(piles, Selected, pier) is { } moved)
        {
            undo.Push(Layout);
            Layout = moved;
            Status = $"箱子落到{Pier[pier]}码头了。";
            Selected = -1;
        }
        else Status = "这列已满三层，请换一列。";
    }

    public void Undo()
    {
        if (Won || !undo.TryPop(out var prev)) return;
        Selected = -1;
        Layout = prev;
        Status = "吊车退回上一步。";
    }

    public void Hint()
    {
        if (Won) return;
        UsedHint = true;
        var move = Paths[Layout];
        Selected = move.From;
        Status = $"把{Pier[move.From]}的顶箱放到{Pier[move.To]}。从这里最快还要 {move.Count} 步。";
    }
}

internal record Catch(string Name, string Color, string Detail, int Distance, int[] Pull);
internal enum LineState { Waiting, Hooked, Landed, Loose, Snapped, Escaped }
internal record Haul(int Tension, int Distance, LineState Status);

internal sealed class PierRod
{
    public static readonly string[] Water = ["浅滩", "藻林", "深沟"];
    public static readonly string[] Move = ["收两格", "慢收一格", "放松鱼线"];
    public static readonly Catch[] Species =
    [
        new("杏仁鳍", "#FFBC57", "翻身时，背鳍像一片烤脆的杏仁。", 7, [2, 0, 1, 0, 0, 2]),
        new("青柠泡泡", "#A8D672", "吓了一跳，吐出一串碧绿的小泡。", 8, [0, 2, -1, 0, 0, 1, 2]),
        new("红帆仔", "#F17757", "红鳍露出水面，远看像一艘刚出港的帆船。", 8, [1, 2, 0, 0, -2, 0]),
        new("薄荷斑", "#4ED7BE", "躲在海草里，尾尖还沾着一粒白沙。", 9, [2, -1, 0, 2, 1, -2, 2, -1]),
        new("花窗鲷", "#FCA8AB", "鳞片拼成一扇花窗，转个身又换了颜色。", 10, [1, -2, 2, 2, -2, 0, 1, 2]),
        new("小铜铃", "#F4C56E", "尾巴上的斑点，刚好凑成一对铜铃。", 10, [2, -1, -1, 2, 3, -2, 2, 0]),
        new("暮蓝飞梭", "#79B5FF", "它一头扎进浪里，身后拖了道蓝光。", 10, [2, 3, 3, 2, 1, -1, 2, 0, -2, 0]),
        new("紫藤灯", "#C7A1EE", "住在最深的石缝里，提着一盏小灯。", 11, [2, 3, 2, 1, 3, -2, 1, -1, 0, 1]),
        new("银河邮差", "#F7E292", "身上有一串会发光的点，像张寄往夜空的邮票。", 12, [2, 2, -1, 3, 1, -1, 2, 2, -2, 2, -2])
    ];
    public int Index { get; private set; }
    public TideTarget? Tide { get; private set; }
    public Catch Fish => Tide?.Fish ?? Species[Index];
    public int Turn { get; private set; }
    public Haul Line { get; private set; } = new(4, 0, LineState.Waiting);
    public int Remaining => Fish.Pull.Length - Turn;
    public bool On => Line.Status == LineState.Hooked;
    public static string Key(int fish) => "fish." + fish;

    public void Cast(int index, TideTarget? target = null)
    {
        if ((uint)index >= Species.Length || On || target != null && target.Index != index) return;
        Tide = target;
        Index = index;
        Turn = 0;
        Line = new Haul(4, Fish.Distance, LineState.Hooked);
    }

    public void Pack()
    {
        Tide = null;
        Line = new Haul(4, 0, LineState.Waiting);
    }

    internal static Haul Evaluate(Catch species, int turn, Haul previous, int mode)
    {
        if (previous.Status != LineState.Hooked || mode is < 0 or > 2 || turn >= species.Pull.Length) return previous;
        int force = previous.Tension + species.Pull[turn] + (mode == 0 ? 2 : mode == 1 ? -1 : -4);
        int distance = Math.Max(0, previous.Distance - (mode == 0 ? 2 : mode == 1 ? 1 : 0));
        var state = force switch
        {
            <= 0 => LineState.Loose,
            > 8 => LineState.Snapped,
            _ when distance == 0 => LineState.Landed,
            _ when turn + 1 == species.Pull.Length => LineState.Escaped,
            _ => LineState.Hooked
        };
        return new Haul(force, distance, state);
    }

    public Haul Predict(int move) => Evaluate(Fish, Turn, Line, move);
    public void Pull(int move)
    {
        if (!On || move is < 0 or > 2) return;
        Line = Predict(move);
        Turn++;
    }
}
