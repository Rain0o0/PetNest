using System.Numerics;

namespace PetNest.Harbor;

internal sealed partial class Round
{
    readonly record struct Order(int Grams, int Wheat);
    int secondCount;
    Order secondBag;
    int[] firstOptions = [];
    int[] secondOptions = [];
    public int Sealed { get; private set; }
    public int Capacity => Sealed == 0 ? count : secondCount;
    public int TotalPacked => Count + BitOperations.PopCount((uint)Sealed);
    public int TotalWeight => Sum + (Sealed == 0 ? 0 : Goal);
    public bool Packed(int i) => (Sealed & (1 << i)) != 0;

    Order Weigh(int mask)
    {
        int grams = 0;
        for (uint bits = (uint)mask; bits != 0; bits &= bits - 1)
            grams += Tiles[BitOperations.TrailingZeroCount(bits)];
        return new(grams, BitOperations.PopCount((uint)(mask & Marks)));
    }

    // 两张订单共用一盘面包。优先出有多种第一袋配法、但须给第二袋留货的题。
    void MakeBread()
    {
        int[] weights = Enumerable.Range(3, 16).ToArray();
        random.Shuffle(weights);
        for (int i = 0; i < Tiles.Length; i++) Tiles[i] = weights[i] * 10;
        count = Ticket.Chapter + 2 + (Free && Columns == 4 ? 1 : 0);
        secondCount = Ticket.Chapter == 2 ? 3 : 2;
        Distribute();

        int[] picks = Enumerable.Range(1, Full).Where(m => BitOperations.PopCount((uint)m) == count &&
            BitOperations.PopCount((uint)(m & Marks)) == InBag).ToArray();
        var baskets = picks.GroupBy(Weigh).Select(g => g.ToArray()).ToArray();
        random.Shuffle(baskets);
        int[] first = baskets.FirstOrDefault(b => b.Length > 1) ?? baskets[0];
        Goal = Weigh(first[0]).Grams;
        var next = Enumerable.Range(1, Full).Where(m => BitOperations.PopCount((uint)m) == secondCount &&
            first.Any(a => (a & m) == 0)).GroupBy(Weigh).ToArray();
        random.Shuffle(next);
        var chosen = Ticket.Chapter == 0 ? next[0] :
            next.FirstOrDefault(group => first.Any(a => group.All(b => (a & b) != 0))) ?? next[0];
        secondBag = chosen.Key;
        secondOptions = chosen.ToArray();
        firstOptions = first.Where(a => secondOptions.Any(b => (a & b) == 0)).ToArray();
    }

    void Pack(int i)
    {
        Mask ^= 1 << i;
        if (Sealed != 0) Won = secondOptions.Contains(Mask);
        else if (firstOptions.Contains(Mask))
        {
            Sealed = Mask;
            Mask = 0;
        }
    }

    int BreadSolution()
    {
        int[] options = Sealed == 0 ? firstOptions : secondOptions;
        int change = options.Where(m => (m & Sealed) == 0).Select(m => m ^ Mask)
            .MinBy(m => BitOperations.PopCount((uint)m));
        int remove = change & Mask;
        return BitOperations.TrailingZeroCount((uint)(remove == 0 ? change : remove));
    }

    public string[] OrderLine(int bag)
    {
        bool closed = bag == 1 && Sealed != 0;
        bool active = bag == (Sealed == 0 ? 1 : 2);
        var order = bag == 1 ? new Order(Goal, InBag) : secondBag;
        string Cell(int current, int target) => active ? $"{current}/{target}" : target.ToString();
        return [closed ? "① 已封" : bag == 1 ? "①" : "②",
            Cell(Count, bag == 1 ? count : secondCount), Cell(Sum, order.Grams),
            Cell(BitOperations.PopCount((uint)(Mask & Marks)), order.Wheat)];
    }

    string Weight()
    {
        string Bag(int number)
        {
            var row = OrderLine(number);
            return $"{row[0]} {row[1]} 个、{row[2]} 克" + (Marks == 0 ? "" : $"、全麦 {row[3]} 个");
        }
        return Bag(1) + "\n" + Bag(2);
    }

    public string BreadNote()
    {
        if (Count == 0) return "";
        var target = Sealed == 0 ? new Order(Goal, InBag) : secondBag;
        int delta = Sum - target.Grams;
        int extra = BitOperations.PopCount((uint)(Mask & Marks)) - target.Wheat;
        if (delta > 0) return $"重了 {delta} 克，点已选的面包放回去。";
        if (extra > 0) return $"多了 {extra} 个全麦包。";
        if (Count < Capacity && delta == 0) return "分量够了，个数还不够。换几个小的。";
        if (Count < Capacity) return $"还差 {Capacity - Count} 个、{-delta} 克。";
        if (delta < 0) return $"轻了 {-delta} 克，换个重些的。";
        if (extra < 0) return $"少了 {-extra} 个全麦包。";
        return Won ? "" : "这袋分量正好，但剩下的凑不齐第二袋。换一组。";
    }
}
