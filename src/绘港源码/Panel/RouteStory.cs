using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Tides;

namespace PetNest.Harbor;

internal sealed record Clue(string Route, string Kind, string Line)
{
    internal bool Found(ISet<string> entries)
    {
        var shore = Voyage.Coasts[Route];
        return Kind switch
        {
            "slow" => entries.Contains(shore.Slow.Title),
            "kit" => entries.Contains(shore.WithGear.Title),
            _ => entries.Contains(shore.First.Title) || entries.Contains(shore.Second.Title)
        };
    }
}

internal sealed record RouteStory(string Name, string Person, string Start, string End, Clue[] Stops)
{
    internal static readonly RouteStory[] Shelf =
    [
        new("末班车的钟声", "岬", "「末班电车进站时，海面也会响一声。我想给它补一张时刻表。」",
            "岬在末班车那一行画了三样东西：铜钟、一道光，还有一小截弯轨。到站时间写的是「潮水刚好」。",
            [new("pier", "slow", "在栈桥等潮水退下，看看钟声从哪里来。"),
             new("islet", "kit", "带相机上岛，替漪留一张灯室的照片。"),
             new("loop", "light", "坐一趟环线，看看钟响时谁还没下车。")]),
        new("一封防水的信", "砚", "「有封信被雨打湿了，地址只剩半个字。也许还能找到收信的人。」",
            "砚沿着旧折痕把信折成小船。船头补上了地址，船尾还剩一点没晕开的蓝墨水。第二天，柜台上多了一把蓝伞。",
            [new("alley", "light", "在画伞师傅的屋檐下找一找那种蓝。"),
             new("paper", "slow", "在纸舟街找一找河灯会留下的船。"),
             new("station", "kit", "照着旧邮戳，把这封信送回码头。")]),
        new("口袋里的海", "禾", "「我见过一滴水，里面装着整座花房。还能装下什么呢？」",
            "禾把三张小画叠在窗玻璃上。等风一吹，水珠里晃着一座桥，桥下游过一群发蓝光的鱼。",
            [new("park", "kit", "记下叶背上的小小花房。"),
             new("valley", "light", "到绳桥边捡一小段声音。"),
             new("reef", "slow", "去档案馆找一张闭馆后的照片。")]),
        new("山顶的早餐", "小麦", "「观测台值夜班的人什么时候吃早餐？我得倒着算第一炉面包的时间。」",
            "小麦把准点送到的纸袋拆开当餐布。天边那一轮月亮刚刚淡下去，面包的热气正好往上升。",
            [new("bakery", "slow", "问问夜班司机取面包的时间。"),
             new("bazaar", "light", "穿过风车摊位，问问上山的路。"),
             new("peak", "kit", "带一条毯子，等山顶的云散开。")])
    ];
}

public sealed partial class HarborPanel
{
    int routeStory;
    Clue? pinnedStop;

    void OpenRequests()
    {
        if (!pet.Modules.TripsEnabled) return;
        itinerary = null;
        Go(12, "journeyTab", "requests");
    }

    string RequestRule(Clue c) => c.Kind switch
    {
        "kit" => "带" + pet.Book.Stock[pet.Book.Routes[c.Route].Gear].Name + "，走到最后一站",
        "slow" => "慢游 · " + Span(pet.Book.Routes[c.Route].Tier, true),
        _ => "轻装 · " + Span(pet.Book.Routes[c.Route].Tier, false)
    };

    void RequestList()
    {
        list.Children.Clear();
        title.Text = "寻景路线";
        hint.Text = "每条路线有三处线索，可分次、按任意顺序完成。集齐后读一封回信。";
        var found = book.Tides.Findings;
        var tabs = new WrapPanel();
        int chapters = 0;
        foreach (var (entry, n) in RouteStory.Shelf.Select((v, i) => (v, i)))
        {
            int count = entry.Stops.Count(c => c.Found(found));
            if (count == 3) chapters++;
            tabs.Children.Add(Filter($"{entry.Name}  {count}/3", n == routeStory, () => { routeStory = n; Refresh(); }, "request.story." + n));
        }
        var back = Cmd(pet.Trip != null ? "回到行程" : "返回打包", () => Go(12, "journeyTab", "plan"), id: "request.back");
        Add(new Pair(Text($"路线回信　{chapters} / {RouteStory.Shelf.Length}", 16, "Ink", true), back) { Margin = new Thickness(0, 0, 0, 9) });
        Add(tabs);
        var story = RouteStory.Shelf[routeStory];
        bool complete = story.Stops.All(c => c.Found(found));
        var letter = Entry("mail", story.Person + (complete ? "的回信" : "的托付"), complete ? story.End : story.Start);
        Name(letter, story.Name + (complete ? " 已完成" : " 收集中"), "request.letter");
        Add(Paper(letter, 14, "Frost"));
        foreach (var clue in story.Stops)
        {
            var place = pet.Book.Routes[clue.Route];
            bool done = clue.Found(found);
            bool hasGear = pet.Free(place.Gear) > 0;
            string line = RequestRule(clue);
            if (clue.Kind == "kit" && !hasGear && pet.Trip == null) line += "　背包里还没有";
            string fare = place.Tier switch { "near" => "免费", "day" => "5 贝壳", _ => "12 贝壳" };
            var button = Cmd(done ? "翻看见闻" : pet.Trip != null ? "尚在旅途" : "按线索打包", () =>
            {
                if (done) { FlipTo(place.Id); return; }
                if (pet.Trip != null) return;
                destination = place.Id;
                pinnedStop = clue;
                slow = clue.Kind == "slow";
                SelectTier(place.Tier);
                if(!int.TryParse(Get<string>("upperLimit"),out int cap) || cap<Voyage.Bounds(place.Tier,slow).Min)Set("upperLimit","");
                var luggage = Get<HashSet<string>>("packed");
                if (clue.Kind == "kit" && pet.Free(place.Gear) > 0)
                {
                    if (place.Tier != "far" || luggage.Count > 1) luggage.Clear();
                    luggage.Add(place.Gear);
                }
                Go(12, "journeyTab", "plan");
            }, !done && pet.Trip == null, "request.route." + place.Id);
            button.IsEnabled = done || pet.Trip == null;
            Name(button, $"{button.Content}，{place.Name}，{line}", "request.route." + place.Id);
            Add(Paper(Postmark(place, (done ? "✓　" : "") + place.Name + (done ? "　已找到" : "　" + fare),
                clue.Line, button, done ? "已收录在沿途剪贴簿" : line), 14));
        }
    }

    void RouteReminder(string tier, HashSet<string> gear)
    {
        if (pinnedStop is not { } stop || pet.Book.Routes[stop.Route] is not { } place || tier != place.Tier) return;
        bool done = stop.Found(book.Tides.Findings);
        bool ready = done || (stop.Kind == "kit" ? gear.Contains(place.Gear) : slow == (stop.Kind == "slow"));
        var label = Text((done ? "✓　已找到：" : "寻景：") + place.Name + (done ? "　回路线看进度" : "　" + RequestRule(stop)),
            13, ready ? "Mint" : "Amber", true);
        Add(new Pair(label, Flow(Cmd("看路线", OpenRequests, id: "request.resume"),
            Cmd("取消标记", () => { destination = null; pinnedStop = null; Refresh(true); }, id: "request.clear")), 211)
            { Margin = new Thickness(0, 1, 0, 10) });
    }
}
