using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PetNest.Contracts;

namespace PetNest.Harbor;

internal sealed record StampLine(string Key, string Icon, string Goal, int Done, int[] Steps, string Verb, Action Go)
{
    public static readonly IReadOnlyDictionary<string, string> Crests = new Dictionary<string, string>
    {
        ["class"] = "灯下读书人", ["work"] = "轮班好手", ["maker"] = "手作匠", ["study"] = "研习生",
        ["exam"] = "博学多闻", ["post"] = "街角信使", ["story"] = "街坊知己", ["shore"] = "沿海寻景人",
        ["dock"] = "调箱能手", ["fish"] = "观潮人", ["timed"] = "游艺达人", ["tide"] = "潮汐领航员",
        ["relay"] = "接力邮差"
    };

    public int Rank => Steps.Count(x => Done >= x);
    public int GoalCount => Steps[Math.Min(Rank, Steps.Length - 1)];
    public string Title => Crests[Key];
}

public sealed partial class HarborPanel
{
    string stampMode = "all";

    void OpenPassport()
    {
        stampMode = "all";
        journalView = "passport";
        Go(4);
    }

    IEnumerable<StampLine> Lines()
    {
        var data = book.Tides;
        void Game(string table)
        {
            if (pet.Game != null) { Go(15); return; }
            daily = null;
            freeTable = table;
            Go(15);
        }
        yield return new("class", "library", "完成课程", pet.State.Skills.Values.Sum(), [1, 12, 48, pet.Book.Courses.Count], "选课", () => Go(1));
        yield return new("work", "list", "完成不同岗位", pet.Book.Jobs.Values.Count(pet.Completed), [1, 6, 18, pet.Book.Jobs.Count], "看岗位", () => Go(2));
        int made = pet.Book.Recipes.Values.Count(r => pet.Completed(new Plan("craft", r.Id, "", r.Skill, r.Level, 0, 0, 0, "", [], "", "")));
        yield return new("maker", "riceball", "制作不同物品", made, [1, 4, 10], "看配方", () => Go(13, "workTab", "make"));
        yield return new("study", "camera", "答对研习知识点", data.Studies.Count, [1, 12, 48, Labs.Catalog.Count], "去研习",
            () => OpenLab(Review() ?? Labs.Catalog.FirstOrDefault(q => !data.Studies.Contains(q.Key)) ?? Labs.Catalog[0]));
        yield return new("exam", "star", "五题自测满分", data.Exams.Perfect, [1, 3, 10], "去练习簿", PracticeBook);
        yield return new("post", "mail", "收集街坊明信片", book.Count, [1, 6, 18], "逛小镇", Map);
        yield return new("relay", "mail", "完成不同投递结局", data.Deliveries.Count, [1, 4, 8], "去投递", OpenDelivery);
        yield return new("story", "green", "完成居民故事", pet.Neighbourhood().Count(s => s.Status == "done"), [1, 3, 6], "找居民",
            () => Go(14, "area", "neighbours"));
        yield return new("shore", "ferry", "收集旅行剪贴", data.Findings.Count, [1, 12, 48],
            pet.Modules.TripsEnabled ? "找风景" : "旅行暂停", OpenRequests);
        yield return new("dock", "boat", "完成常规调箱", Shipped, [1, 4, 8], "去码头", () =>
        {
            dock = Enumerable.Range(0, 8).FirstOrDefault(i => !data.Records.ContainsKey("cargo." + i));
            Game("cargo");
        });
        yield return new("fish", "water", "收集不同潮池鱼", Caught, [1, 3, 9], "看潮池", () => Game("rod"));
        yield return new("timed", "tower", "获得计时贴纸", pet.Stickers().Distinct().Count(), [1, 3, 5], "去游艺室", () => Game(""));
        yield return new("tide", "shell", "获得每日挑战金章", (data.Manifest?.Gold ?? 0) + (data.Tide?.Gold ?? 0), [1, 5, 14],
            "看挑战", () => Game(""));
    }

    void Passport()
    {
        title.Text = "港湾护照";
        if (pet.Modules.TripsEnabled) book.Keep(pet.Letters());
        var lines = Lines().ToArray();
        int filled = lines.Sum(x => x.Rank);
        var crest = book.Tides.Crest;
        string current = crest != null ? $"正在佩戴：{StampLine.Crests[crest]}" : "每组首枚印章可解锁一个称号";
        hint.Text = $"收集 {filled} / {lines.Sum(row=>row.Steps.Length)} 枚印章　{current}";
        var filters = new WrapPanel();
        foreach (var (key, name) in new[] { ("all", "全部"), ("next", "还可收集"), ("earned", "已有称号") })
            filters.Children.Add(Filter(name, key == stampMode, () => { stampMode = key; Refresh(false, "stamp.filter." + key); }, "stamp.filter." + key));
        Add(new Pair(Text("我的印章", 16, "Ink", true), filters) { Margin = new Thickness(0, 2, 0, 7) });
        var items = lines.Where(s => stampMode == "next" ? s.Rank < s.Steps.Length : stampMode != "earned" || s.Rank > 0).ToArray();
        if (items.Length == 0)
            Add(Paper(Entry("mail", stampMode == "earned" ? "还没有称号" : $"{lines.Sum(row=>row.Steps.Length)} 枚都集齐了",
                stampMode == "earned" ? "每组获得一枚印章后可佩戴对应称号。" : "佩戴的称号显示在「今天」。",
                Cmd("查看全部", () => { stampMode = "all"; Refresh(); }, id: "stamp.all"))));
        foreach (var line in items)
        {
            int rank = line.Rank;
            var target = line.GoalCount;
            bool active = crest == line.Key;
            string summary = line.Goal + $"　{line.Done} / {target}" + (rank == line.Steps.Length ? "　已集齐" : "");
            var marks = new UniformGrid { Rows = 1, Width = 29*line.Steps.Length, Margin = new Thickness(0, 0, 7, 0) };
            foreach (int count in line.Steps)
            {
                bool passed = line.Done >= count;
                var text = Text(passed ? "✓" : count.ToString(), 12, passed ? "White" : "Hint", true);
                text.TextAlignment = TextAlignment.Center;
                var seal = new Border { Child = text, CornerRadius = new CornerRadius(12), Width = 24, Height = 24,
                    BorderThickness = new Thickness(1), ToolTip = line.Goal + " " + count + (passed ? " · 已获得" : " · 未获得") };
                seal.SetResourceReference(Border.BackgroundProperty, passed ? "ActionFill" : "Paper");
                seal.SetResourceReference(Border.BorderBrushProperty, passed ? "ActionFill" : "TideEdge");
                marks.Children.Add(seal);
            }
            var actions = Flow(marks);
            if (rank > 0 || active)
            {
                var pin = Cmd(active ? "取下" : "佩戴", () =>
                {
                    book.Wear(active ? null : line.Key);
                    Refresh(true, "stamp.pin." + line.Key);
                }, !active, "stamp.pin." + line.Key);
                Name(pin, (active ? "取下" : "佩戴") + line.Title, "stamp.pin." + line.Key);
                Append(actions, pin);
            }
            var link = Cmd(line.Verb, line.Go, id: "stamp.go." + line.Key);
            link.IsEnabled = line.Key != "shore" || pet.Modules.TripsEnabled;
            Append(actions, link);
            var name = Text(line.Title + (active ? "　·　已佩戴" : ""), 15, active ? "Mint" : "Ink", true);
            var description = Text(summary, 13, "Hint", false, 4);
            Name(description, $"{line.Title}，{summary}，已获得 {rank} 枚印章", "stamp.progress." + line.Key);
            Add(Paper(IconRow(line.Icon, Stack(name, description), actions, 227), 14, active ? "Frost" : "Paper"));
        }
    }
}
