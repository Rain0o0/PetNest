using System.Numerics;

namespace PetNest.Harbor;

internal readonly record struct Suggestion(int Cell, string Text);

internal sealed partial class Round
{
    readonly Random random;
    readonly List<int> history = [];
    readonly int[] solution;
    int[] initial = [];
    int initialMask;
    int buoyMask;
    int initialBoat;
    int count;
    int last = -1;
    int missedAt;
    public Ticket Ticket { get; }
    public int Columns { get; }
    public int[] Tiles { get; }
    public int[] Melody { get; private set; } = [];
    public int Mask { get; private set; }
    public int Boat { get; private set; }
    public int First { get; private set; } = -1;
    public int Second { get; private set; } = -1;
    public int Goal { get; private set; }
    public int Moves => history.Count - (Playing ? 1 : 0);
    public int Count => BitOperations.PopCount((uint)Mask);
    public int Sum => Enumerable.Range(0, Tiles.Length).Where(Marked).Sum(i => Tiles[i]);
    public bool Playing { get; private set; }
    public bool Won { get; private set; }
    public int Progress { get; private set; }
    public bool UsedHelp { get; private set; }
    public IReadOnlyList<int> Steps => history;
    int Full => (1 << Tiles.Length) - 1;
    public bool Marked(int i) => (Mask & (1 << i)) != 0;
    int[] requests = [];
    public static readonly string[] Bookmarks = ["车站", "叶子", "灯塔", "面包", "音符", "书本", "信封", "帆船"];
    public int Requested => Count / 2 < requests.Length ? requests[Count / 2] : -1;
    public bool Studying { get; private set; }
    public void Study() => Studying = Ticket.Id == "library" && Moves == 0 && !Studying;
    public bool FaceUp(int i) => Studying || Marked(i) || First == i || Second == i;
    public int WrongNotes { get; private set; }
    public int PhraseStart(int i) => Melody.Length switch
    {
        6 => i / 3 * 3,
        10 when i >= 7 => 7,
        _ => i >= 4 ? 4 : 0
    };
    public static readonly string[] Notes = ["哆", "来", "咪", "发", "嗦", "啦", "西", "高哆"];

    public Round(Ticket ticket, int variation = 0,bool free=false)
    {
        Ticket = ticket;
        Free=free;
        random = new Random(unchecked(ticket.Seed + variation));
        int level = ticket.Chapter;
        Columns = ticket.Id switch
        {
            "ferry" or "green" => free && level==2 ? 5 : level == 0 ? 3 : 4,
            "kitchen" when free && level==2 => 4,
            "tower" => level == 0 ? 4 : 5,
            "library" => level == 0 ? 5 : 4,
            "sound" => free ? 2+level : 2,
            _ => 3
        };
        int rows = ticket.Id == "library" ? 2 + level : ticket.Id=="kitchen"?3:ticket.Id=="sound"?2:Columns;
        Tiles = new int[Columns * rows];
        solution = new int[Tiles.Length];
        switch (ticket.Id)
        {
            case "ferry": MakeTracks(); break;
            case "green": Distribute();MakeGarden(); break;
            case "tower": MakeSea(); break;
            case "kitchen": MakeBread(); break;
            case "sound":
                Melody = Enumerable.Range(0, 4 + level * (free?3:2)).Select(_ => random.Next(Tiles.Length)).ToArray();
                if (Melody.Distinct().Count() == 1) Melody[1] = (Melody[1] + 1) % 4;
                break;
            case "library":
                for (int i = 0; i < Tiles.Length; i++) Tiles[i] = i / 2;
                random.Shuffle(Tiles);
                requests = Enumerable.Range(0, Tiles.Length / 2).ToArray();
                random.Shuffle(requests);
                Distribute();
                break;
            default: throw new ArgumentOutOfRangeException(nameof(ticket));
        }
        Target=TargetSteps();
        initial = (int[])Tiles.Clone();
        initialMask = Mask;
        initialBoat = Boat;
        Reset();
    }

    IEnumerable<int> Adjacent(int i)
    {
        if (i >= Columns) yield return i - Columns;
        if (i % Columns < Columns - 1) yield return i + 1;
        if (i < Tiles.Length - Columns) yield return i + Columns;
        if (i % Columns > 0) yield return i - 1;
    }

    int Edge(int from, int to) => (to - from) switch
    {
        -1 => 8,
        1 => 2,
        var d when d == Columns => 4,
        _ => 1
    };

    public static int Rotate(int piece) => ((piece << 1) & 15) | (piece >> 3);

    void MakeTracks()
    {
        int[][] paths = Columns == 3
            ? [[0, 1, 4, 3, 6, 7, 8], [0, 3, 4, 1, 2, 5, 8], [0, 1, 2, 5, 4, 3, 6, 7, 8]]
            : [[0, 1, 5, 4, 8, 9, 13, 14, 10, 6, 7, 11, 15],
               [0, 4, 5, 1, 2, 3, 7, 6, 10, 9, 8, 12, 13, 14, 15],
               [0, 1, 2, 6, 5, 4, 8, 12, 13, 9, 10, 11, 15],
               [0, 4, 8, 12, 13, 9, 5, 1, 2, 3, 7, 6, 10, 14, 15]];
        int[] road = Free ? LayTrack() : paths[random.Next(paths.Length)];
        if (random.Next(2) == 1) road = road.Reverse().Select(x => Tiles.Length - 1 - x).ToArray();
        count = road.Length;
        for (int j = 0; j < road.Length; j++)
        {
            int i = road[j];
            int a = j == 0 ? 8 : Edge(i, road[j - 1]);
            int b = j == road.Length - 1 ? 2 : Edge(i, road[j + 1]);
            solution[i] = Tiles[i] = a | b;
            int twist = random.Next(4);
            for (int k = 0; k < twist; k++) Tiles[i] = Rotate(Tiles[i]);
        }
        if (solution[0] == Tiles[0]) Tiles[0] = Rotate(Tiles[0]);
    }

    void FollowTrack()
    {
        Mask = 0;
        Gap=0;
        int i = 0, entry = 8;
        while (i >= 0 && !Marked(i) && (Tiles[i] & entry) != 0)
        {
            Mask |= 1 << i;
            int exit = Tiles[i] ^ entry;
            if (i == Tiles.Length - 1 && exit == 2)
            {
                Won = Count == count;
                Gap=Won?-1:i;
                return;
            }
            int next = Adjacent(i).FirstOrDefault(j => Edge(i, j) == exit, -1);
            Gap=next>=0 && Tiles[next]!=0?next:i;
            entry = Rotate(Rotate(exit));
            i = next;
        }
    }

    int Water(int i)
    {
        int pattern = 1 << i;
        foreach (var j in Adjacent(i)) pattern |= 1 << j;
        return pattern;
    }

    void MakeGarden()
    {
        var pots = Enumerable.Range(0, Tiles.Length).ToArray();
        for (int attempt = 0; attempt < 64; attempt++)
        {
            random.Shuffle(pots);
            Mask = Full ^ Marks;
            foreach (int i in pots.Take(Free?random.Next(Ticket.Chapter+3,Tiles.Length*2/3+1):Ticket.Chapter * 2 + 3)) Mask ^= Water(i);
            if (BitOperations.PopCount((uint)GardenSolution()) >= Ticket.Chapter + 2) return;
        }
        if ((Mask^Marks) == Full) Mask ^= Water(0);
    }

    int GardenSolution()
    {
        int best = 0, cost = int.MaxValue;
        for (int top = 0; top < 1 << Columns; top++)
        {
            int trial = Mask^Marks, actions = 0;
            for (int i = 0; i < Tiles.Length; i++)
            {
                bool pour = i < Columns ? (top & (1 << i)) != 0 : (trial & (1 << (i - Columns))) == 0;
                if (!pour) continue;
                trial ^= Water(i);
                actions |= 1 << i;
            }
            int clicks = BitOperations.PopCount((uint)actions);
            if (trial != Full || clicks >= cost) continue;
            best = actions;
            cost = clicks;
        }
        return best;
    }

    public bool Buoy(int i) => (buoyMask & (1 << i)) != 0;

    int MatchingCard()
    {
        return Enumerable.Range(0, Tiles.Length).First(i => Tiles[i] == Requested && (Second >= 0 || First != i));
    }

    string ReadingList()
    {
        if (Won) return $"已配好 {requests.Length} 对";
        int index = Count / 2;
        string task = $"借书单 {index+1}/{requests.Length}　找「{Bookmarks[Requested]}」";
        string next = index + 1 < requests.Length ? $"下一对：{Bookmarks[requests[index+1]]}" : "最后一对";
        if (Studying) return task + "\n" + next;
        if (Second >= 0)
            next = Tiles[First] == Tiles[Second] ? $"「{Bookmarks[Tiles[First]]}」还没轮到。" : "这两张不配对";
        return task + "\n" + next;
    }

    public Suggestion Hint()
    {
        if (Won) return new(-1, "已经完成了。");
        Studying = false;
        UsedHelp = true;
        if(Ticket.Id=="tower") return TideHint();
        int i = Ticket.Id switch
        {
            "green" => BitOperations.TrailingZeroCount((uint)GardenSolution()),
            "kitchen" => BreadSolution(),
            "library" => MatchingCard(),
            "ferry" => Enumerable.Range(0, Tiles.Length).First(i => Tiles[i] != solution[i]),
            _ => Playing ? Melody[Progress] : -1
        };
        string verb = Ticket.Id switch
        {
            "green" => "浇一浇", "tower" => "把船划到", "ferry" => "转一下",
            "kitchen" => Marked(i) ? "放回" : "拿起", "library" => "翻开", _ => ""
        };
        return new(i, Ticket.Id == "sound" ? i < 0 ? "记好后，先把乐谱盖上。" : $"下一个音是「{Notes[i]}」。"
            : $"{verb}第 {i / Columns + 1} 行、第 {i % Columns + 1} 列。");
    }

    public bool Legal(int i)
    {
        if (Won || Studying) return false;
        if (i < 0) return i == -1 && Ticket.Id == "sound" && !Playing;
        if (i >= Tiles.Length) return false;
        return Ticket.Id switch
        {
            "ferry" => Tiles[i] != 0,
            "tower" => CanSail(i),
            "kitchen" => !Packed(i) && (Count < Capacity || Marked(i)),
            "sound" => Playing,
            "library" => !Marked(i) && (Second >= 0 || First != i),
            _ => true
        };
    }

    public bool Move(int i)
    {
        if (!Legal(i)) return false;
        history.Add(i);
        last = i;
        switch (Ticket.Id)
        {
            case "ferry":
                Tiles[i] = Rotate(Tiles[i]);
                FollowTrack();
                break;
            case "green":
                Mask ^= Water(i);
                Won = (Mask^Marks) == Full;
                break;
            case "tower":
                Sail(i);
                break;
            case "kitchen":
                Pack(i);
                break;
            case "sound":
                if (i == -1) Playing = true;
                else if (i == Melody[Progress]) { Progress++; last = -1; }
                else { missedAt = Progress; Progress = PhraseStart(Progress); WrongNotes++; }
                Won = Progress == Melody.Length;
                break;
            case "library":
                if (First == -1 || Second >= 0) { First = i; Second = -1; }
                else if (Tiles[First] == Tiles[i] && Tiles[i] == Requested) { Mask |= (1 << First) | (1 << i); First = -1; Longest=Math.Max(Longest,++Chain); }
                else { Second = i; Chain=0; }
                Won = Mask == Full;
                break;
        }
        return true;
    }

    public void Reset()
    {
        Array.Copy(initial, Tiles, Tiles.Length);
        history.Clear();
        Mask = initialMask;
        Boat = initialBoat;
        Sealed = WrongNotes = 0;
        spent=0;
        First = Second = last = -1;
        Progress = Chain = Longest = 0;
        Playing = Won = UsedHelp = Studying = false;
        if (Ticket.Id == "ferry") FollowTrack();
    }

    public void Replay()
    {
        bool helped=Free && (UsedHelp || (Ticket.Id is "library" or "sound") && Moves>0);
        Reset();
        UsedHelp=helped;
    }

    public void Undo()
    {
        if (history.Count == 0 || Won) return;
        bool help = UsedHelp || Free && (Ticket.Id=="library" || Ticket.Id=="sound" && Playing && Moves>0);
        int[] previous = history.Take(history.Count - 1).ToArray();
        Reset();
        foreach (int i in previous) Move(i);
        UsedHelp = help;
    }

    public void ListenAgain(){if(Playing)UsedHelp=true;}

    public string Status => Ticket.Id switch
    {
        "ferry" => $"接通 {Count} / {count} 段",
        "green" when Marks!=0=>$"符合要求 {BitOperations.PopCount((uint)(Mask^Marks))}/{Tiles.Length} 盆",
        "green" => $"长叶 {Count} / {Tiles.Length} 盆",
        "tower" => CourseStatus,
        "kitchen" => Weight(),
        "sound" when !Playing => $"记住这 {Melody.Length} 个音",
        "sound" when last >= 0 && !Won => $"第 {missedAt + 1} 个音要{(last < Melody[missedAt] ? "高些" : "低些")}，从第 {Progress + 1} 个音重来",
        "sound" => $"弹对 {Progress} / {Melody.Length} 个音",
        _ => ReadingList()
    };
}
