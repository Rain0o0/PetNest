using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string journalView = "";
    string milestone = "lamp";
    bool jobBook;
    bool hideGoals;

    void Album()
    {
        journalView = "album";
        openCard = null;
        Go(4);
    }

    void PracticeBook()
    {
        journalView = "book";
        jobBook = exercise != null && pet.Book.Jobs.ContainsKey(exercise);
        Go(4);
    }

    void Diary()
    {
        string tab = Get<string>("journalTab");
        var history = Get<Stack<long>>("journalHistory");
        var native = list.Children.Cast<UIElement>().Skip(1).ToArray();
        list.Children.Clear();
        void Select(string key)
        {
            journalView = key is "album" or "book" or "passport" ? key : "";
            openCard = null;
            indexQuery=new();
            history.Clear();
            if (journalView == "") Set("journalTab", key);
            Refresh();
        }
        string current = journalView == "exam" ? "book" : journalView;
        var shelf = new UniformGrid { Columns = 3, Margin = new Thickness(-3, 0, -3, 10) };
        foreach (var (key, text, image, result) in new[] {
            ("passport", "港湾护照", "star", $"{Lines().Sum(x => x.Rank)} 枚印章"),
            ("album", "明信片", "mail", $"收到 {book.Count} 张"),
            ("book", "练习簿", "library", $"答对 {book.Data.Practice.Count+book.Tides.Studies.Count} 题") })
        {
            bool chosen = current == key;
            var b = Filter(text, chosen, () => Select(key), "journal." + key);
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.HorizontalContentAlignment = HorizontalAlignment.Center;
            b.Padding = new Thickness(5, 6, 5, 6);
            b.Margin = new Thickness(3, 0, 3, 0);
            b.MinHeight = 52;
            b.SetResourceReference(Control.BackgroundProperty, chosen ? "ChatYou" : "Paper");
            b.SetResourceReference(Control.BorderBrushProperty, chosen ? "Mint" : "ButtonLine");
            b.Content = new StackPanel { IsHitTestVisible = false, Orientation = Orientation.Horizontal, Children = {
                new Motif(image, 30) { Width = 30, Height = 30, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center },
                Stack(Text(text, 14, chosen ? "Mint" : "Ink", true), Text(result, 12)) }};
            System.Windows.Automation.AutomationProperties.SetHelpText(b, result);
            shelf.Children.Add(b);
        }
        Add(shelf);
        if (current.Length == 0)
        {
            var tabs = new WrapPanel();
            foreach (var (key, text) in new[] { ("recent", "全部手记"), ("unread", $"未读 {pet.Unread}"),
                ("study", "活动"), ("room", "物品"), ("travel", "小镇与旅行"), ("trade", "银行与证券") })
                tabs.Children.Add(Filter(text, tab == key, () => Select(key), "journal." + key));
            var filters=Band(tabs, "筛选手记");
            if(LastEntry(pet)>0)
            {
                var find=Cmd("查找",()=>
                {
                    indexQuery=new(){Ceiling=LastEntry(pet)+1};
                    journalView="find";
                    Refresh(false,"entries.query");
                },id:"journal.find");
                find.ToolTip="按关键词和日期查找全部手记";
                Add(new Pair(filters,find,445,8));
            }
            else Add(filters);
        }
        else
        {
            var back = Cmd("‹  全部手记", () => Select("recent"), id: "journal.recent");
            back.Margin = new Thickness(0, 0, 0, 10);
            back.MinHeight = 29;
            back.Padding = new Thickness(10, 4, 10, 4);
            Add(back);
        }
        if (journalView == "find") {JournalIndex();return;}
        if (journalView == "exam" && exam != null) { ExamPage(exam); return; }
        if (journalView == "passport") { Passport(); return; }
        if (journalView == "album") { ShowAlbum(); return; }
        if (journalView == "book") { PracticeSummary(); return; }
        if (tab == "unread") { ShowUnread(() => Select("recent")); return; }
        if (tab == "recent" && history.Count == 0)
        {
            var d = pet.Community;
            hint.Text = $"已修 {pet.State.Skills.Values.Sum()} 门课　·　亲密度 {d.Affinity} / 1000";
            Growth();
        }
        bool empty = native.Length == 1 && native[0] is Border && Parts<TextBlock>(native[0]).Any(x => x.Text == "这里还没写过手记");
        if (!empty)
        {
            if (tab == "recent" && history.Count == 0) Add(Section("最近的事"));
            foreach (var row in native) Add(row);
            return;
        }
        var (label, button, mode) = tab switch
        {
            "room" => ("还没有物品记录", "逛小铺", 3),
            "trade" => ("还没有存取或交易记录", "看银行", 10),
            "travel" => ("还没有小镇消息或旅行见闻", "逛小镇", 14),
            "study" => ("还没有上课或打工记录", "去学堂", 1),
            _ => ("暂无手记", "", 0)
        };
        var action = mode == 0 || (mode == 10 && !pet.Modules.MoneyEnabled) ? null : Cmd(button, () => { if (mode == 14) Map(); else if (mode == 3) Go(3, "shop", "全部"); else if (mode == 10) Go(10, "bankTab", "cash"); else Go(mode); });
        Add(Paper(IconRow(tab == "recent" ? "mail" : "library",Text(label,14,"Ink",true),action)));
    }

    long? ShoppingCost(IReadOnlyDictionary<string, long> offers, params string[] items)
    {
        long cost = 0;
        foreach (var id in items)
        {
            if (pet.Free(id) > 0) continue;
            if (!offers.TryGetValue(id, out var price)) return null;
            cost += price;
        }
        return cost;
    }

    string GardenBill(IReadOnlyDictionary<string, long> offers)
    {
        string label = pet.Free("pot") > 0 ? "花种" : pet.Free("seed") > 0 ? "花盆" : "花盆和花种";
        return ShoppingCost(offers, "pot", "seed") is long amount
            ? $"补齐{label}要 {Rules.Money(amount)} 贝壳。" : $"去小铺查看{label}的价格。";
    }

    void Growth()
    {
        var w = pet.State;
        bool lamp = pet.Last("buy", "lamp") != null;
        bool trained = w.Skills.GetValueOrDefault("code") >= 1;
        bool worked = pet.Completed(pet.Book.Jobs["archive"]);
        bool sowed = pet.Last("garden", "plant") != null;
        bool picked = pet.Last("garden", "harvest") != null;
        bool cooked = pet.Completed(new Plan("craft", "riceball", "", "cook", 1, 0, 0, 0, "", [], "", ""));
        bool knows = w.Skills.GetValueOrDefault("cook") >= 1;
        bool prepared = pet.Free("rice") > 0 && pet.Free("herb") > 0;
        bool bought = pet.Free("pot") > 0 && pet.Free("seed") > 0;
        var offers = pet.Offers();
        long? lampPrice = offers.TryGetValue("lamp", out long price) ? price : null;
        long? potPrice = ShoppingCost(offers, "pot", "seed");
        long? foodPrice = ShoppingCost(offers, "rice", "herb");
        string Price(long? amount) => amount is long cost ? Rules.Money(cost) + " 贝壳" : "查看价格";
        bool Short(long? amount) => amount.HasValue && amount.Value > w.Minor;
        var panel = new StackPanel();
        var tabs = new WrapPanel();
        var paths = new[] { ("lamp", "点亮书桌", trained, worked, lamp), ("pot", "窗台香草", bought || sowed, sowed, picked),
            ("food", "做个饭团", knows, prepared || cooked, cooked) };
        foreach (var (id, name, a, b, c) in paths)
        {
            int completed = (a ? 1 : 0) + (b ? 1 : 0) + (c ? 1 : 0);
            tabs.Children.Add(Filter($"{name}  {completed}/3", id == milestone, () =>
            {
                milestone = id;
                Refresh(true, "goal." + id);
            }, "goal." + id));
        }
        var toggle = Cmd(hideGoals ? "展开目标" : "收起目标", () => { hideGoals = !hideGoals; Refresh(true, "goals.toggle"); }, id: "goals.toggle");
        toggle.MinHeight = 28;
        toggle.Padding = new Thickness(8, 3, 8, 3);
        if (hideGoals)
        {
            var active = paths.First(x => x.Item1 == milestone);
            Add(new Pair(Text($"阶段目标　{active.Item2}", 14, "Ink", true), toggle, 165) { Margin = new Thickness(0, 0, 0, 6) });
            return;
        }
        panel.Children.Add(new Pair(tabs, toggle, 230, 6));
        var path = new UniformGrid { Columns = 3, Margin = new Thickness(-4, 5, -4, 2) };
        void Step(string key, string icon, string label, string details, bool done, Action go)
        {
            var button = Cmd(label, go, id: "step." + key);
            var symbol = new Motif(icon) { Width = 38, Height = 38, HorizontalAlignment = HorizontalAlignment.Center };
            var stamp = new Grid { Width = 58, Children = { symbol } };
            if (done) stamp.Children.Add(new Motif("check", 19)
                { Width = 19, Height = 19, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Right });
            var name = Text(label, 13, done ? "Mint" : "Ink", true, 2);
            var note = Text(done ? "已办好" : details, 12, done ? "Mint" : "Hint", false, 1);
            name.TextAlignment = note.TextAlignment = TextAlignment.Center;
            button.Content = Stack(stamp, name, note);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.Padding = new Thickness(4, 5, 4, 5);
            button.Margin = new Thickness(4, 0, 4, 0);
            Secondary(button);
            button.ToolTip = done ? label + " · 已办好" : label + " · " + details;
            Name(button, button.ToolTip.ToString()!, "step." + key);
            path.Children.Add(button);
        }
        if (milestone == "lamp")
        {
            Step("class", "library", "给书架编索引", "第一课 · 10 分钟", trained, () => OpenExercise(pet.Book.Courses["code.1"]));
            Step("work", "list", "去书店帮忙", "一班挣 " + Wage(pet.Book.Jobs["archive"]), worked, () => JobDetails("archive"));
            Step("lamp", "lamp", "添一盏台灯", "小铺 · " + Price(lampPrice), lamp, () =>
            {
                corner = "lamp";
                Go(3, "shop", lamp ? "room" : "decor");
            });
        }
        else if (milestone == "pot")
        {
            Step("planter", "soil", "买花盆和花种", bought || sowed ? "已备齐" : "补齐 " + Price(potPrice), bought || sowed, () =>
            {
                if(bought || sowed) Go(13,"workTab","plant");
                else Go(3,"shop",pet.Free("pot")==0?"decor":"material");
            });
            Step("seed", "water", "播种和浇水", "窗台花园", sowed, () => Go(13, "workTab", "plant"));
            Step("herb", "green", "摘一把香草", "每盆收两份", picked, () => Go(13, "workTab", "plant"));
        }
        else
        {
            Step("cook", "library", "学煮米饭", "烹饪 · 10 分钟", knows, () => OpenExercise(pet.Book.Courses["cook.1"]));
            Step("rice", "green", "备米和香草", "各一份", prepared || cooked, () => Go(3, "shop", "material"));
            Step("riceball", "riceball", "捏饭团", "工坊 · 3 分钟", cooked, () => RecipePage("riceball"));
        }
        panel.Children.Add(path);
        panel.Children.Add(Rule(10));
        void Detail(string icon, string header, string message, string verb, Action go)
            => panel.Children.Add(Entry(icon, header, message, Cmd(verb, go, true, "goal.go")));
        void Earn(string label, long amount, string category)
        {
            var town = pet.Town;
            long free = pet.Modules.MoneyEnabled ? town.Bank - town.Reserved : 0;
            if (free >= amount)
            {
                Detail("ferry", label + "要 " + Price(amount), $"钱包不够。银行活期还有 {Price(free)} 可用，可在小铺切换付款方式。", "去小铺", () => Go(3, "shop", category));
                return;
            }
            if (w.Minor + free >= amount)
            {
                Detail("ferry", label + "要 " + Price(amount), $"从活期取出 {Price(amount - w.Minor)}，钱包里的贝壳就够了。", "查看活期", () => Go(10, "bankTab", "cash"));
                return;
            }
            var runner = pet.Book.Jobs["runner"];
            Detail("ferry", $"钱包里有 {Price(w.Minor)}", $"{label}还差 {Price(amount - w.Minor)}。车站递送一班 {runner.Minutes} 分钟，预计 {Wage(runner)}。", "看车站递送", () => JobDetails("runner"));
        }
        if (milestone == "lamp")
        {
            if (!trained) Detail("lamp", "旧书店在招人", "砚在找人编目。学完程序设计第一课，就能接这份活。", "看第一课", () => OpenExercise(pet.Book.Courses["code.1"]));
            else if (!worked) Detail("library", "去书店帮砚编目", "砚在借阅单上发现了两个 A03。翻翻柜台上的小票，帮他查一查。", "看图书编目", () => JobDetails("archive"));
            else if (!lamp && Short(lampPrice)) Earn("小台灯", lampPrice!.Value, "decor");
            else if (!lamp) Detail("lamp", "挑盏灯带回家", $"钱包里有 {Price(w.Minor)}。买下小台灯后，可以给它取个名字。", "看小台灯", () => Go(3, "shop", "decor"));
            else Detail("star", "书桌边有了一盏灯", $"学过编目，赚过工钱，也买到了「{w.Lamp}」。书店里还有一桩书签的谜案。", "去找砚", () => StoryOf("library"));
        }
        else if (milestone == "pot")
        {
            if (picked) Detail("green", "摘过第一把香草了", "禾在花房留了一扇朝海的窗，带着你的收成去找她聊聊吧。", "去找禾", () => StoryOf("green"));
            else if (pet.Garden is { } plant)
            {
                double remaining = Math.Ceiling((plant.End - pet.Now.ToUnixTimeMilliseconds()) / 60000.0);
                Detail("green", remaining <= 0 ? "香草可以摘了" : "新叶正往窗边长",
                    remaining <= 0 ? "这盆能收两份香草。花盆留着，下次还能种。" :
                    $"还需 {remaining} 分钟。" + (plant.Watered ? "这盆已经浇过水了。" : "浇一次水，能早 15 分钟收。"),
                    remaining <= 0 ? "去收香草" : "看看花盆", () => Go(13, "workTab", "plant"));
            }
            else if (bought) Detail("green", "把种子安顿好", "一包花种种一盆，收成之后花盆还能再用。", "去播种", () => Go(13, "workTab", "plant"));
            else if (Short(potPrice)) Earn("补齐花盆和花种", potPrice!.Value, pet.Free("pot") > 0 ? "material" : "decor");
            else if (pet.Free("pot") == 0) Detail("soil", "先找一只花盆", GardenBill(offers) + (pet.Free("seed") > 0 ? "花种已有了。" : "花种在小铺的材料栏。"), "看花盆", () => Go(3, "shop", "decor"));
            else Detail("soil", "给花盆挑种子", GardenBill(offers) + "花种在小铺的材料栏。", "买花种", () => Go(3, "shop", "material"));
        }
        else
        {
            if (!knows) Detail("kitchen", "从一锅米饭开始", "学完烹饪第一课，就能在工坊做饭团和泡香草茶。", "去学烹饪", () => OpenExercise(pet.Book.Courses["cook.1"]));
            else if (cooked) Detail("kitchen", "饭团捏好了", "小麦还记得坐船回家的那顿饭。问问店里今天有没有柑橘果酱？", "找小麦", () => StoryOf("kitchen"));
            else if (!prepared && Short(foodPrice)) Earn("补齐饭团材料", foodPrice!.Value, "material");
            else Detail("kitchen", prepared ? "材料齐了，动手吧" : "找米袋和香草",
                $"手边有米袋 {pet.Free("rice")} 份、香草 {pet.Free("herb")} 份。各用一份，能做一个饭团。",
                prepared ? "去工坊" : "看材料", () => { if (prepared) RecipePage("riceball"); else Go(3, "shop", "material"); });
        }
        Add(Paper(panel, 18));
    }

    void ShowAlbum()
    {
        hint.Text = $"街坊的明信片　{book.Count} / 18　选一张翻面、盖邮戳，或设为窗景。";
        if (openCard is { } t && book.Score(t) != null)
        {
            Add(Postcard(t, false));
            Add(Flow(Cmd("返回明信片册", Album, id: "album.back"),
                Cmd("再玩一次", () => Begin(t, true), id: "album.replay")));
            return;
        }
        if (pet.Modules.TripsEnabled && book.Tides.Findings.Count != 0)
            Add(Paper(Entry("boat", "路上带回的风景", "翻一页沿途剪贴，把去过的地方挂到窗外。",
                Cmd("翻剪贴簿", () => { scrap = null; Go(12, "journeyTab", "scraps"); }, id: "album.coasts"))));
        if (book.Count == 0)
            Add(Paper(Entry("mail", "第一张明信片", "在小镇选一户街坊，解开信里的谜题，就能收到明信片。", Cmd("逛小镇", Map, true))));
        foreach (var a in Letters.Street)
        {
            var earned = book.Earned(a.Id);
            var who = pet.Book.People[a.Id];
            var links = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -8, 8) };
            for (int i = 0; i < a.Mail.Length; i++)
            {
                var card = new Ticket(a.Id, i);
                bool done = book.Score(card) != null;
                bool pinned = book.Display == card;
                var label = done ? (pinned ? "窗景 · " : "") + card.Story.Title :
                    i == earned ? "拆第 " + (i + 1) + " 封信" : "第 " + (i + 1) + " 封信";
                var action = Cmd(label, () =>
                {
                    if (done) { openCard = card; Refresh(); }
                    else Begin(card);
                }, false, "card." + card.Key);
                Name(action, $"{a.Place}，{label}", "card." + card.Key);
                var caption = Text(label, 12.5, pinned || i == earned ? "Mint" : done ? "Ink" : "Hint", done || i == earned, 5);
                caption.TextAlignment = TextAlignment.Center;
                FrameworkElement image = done ? new PostalPrint(card,book.Score(card)!.FirstDay,who.Name,book.Seal(card)) :
                    new Grid { Children = { new Motif(i == earned ? "mail" : "closed", 76)
                        { Width = 76, Height = 76, Opacity = i == earned ? 1 : 0.68, HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center } } };
                image.Width = 390;
                image.Height = done ? 223 : 108;
                action.Content = Stack(new Viewbox { Child = image, MaxHeight = done ? 134 : 76 }, caption);
                action.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                action.HorizontalAlignment = HorizontalAlignment.Stretch;
                action.VerticalAlignment = VerticalAlignment.Stretch;
                action.Margin = new Thickness(0, 0, 8, 0);
                action.Padding = new Thickness(6);
                action.SetResourceReference(Control.BackgroundProperty, pinned || i == earned ? "Frost" : "Paper");
                action.SetResourceReference(Control.BorderBrushProperty, pinned ? "Mint" : "Line");
                action.ToolTip = done ? $"读{who.Name}的回信 · {card.Story.Title}" : card.Story.Title;
                action.IsEnabled = i <= earned;
                if (!action.IsEnabled)
                {
                    action.ToolTip = "先解开上一封信里的谜题。";
                    ToolTipService.SetShowOnDisabled(action, true);
                }
                links.Children.Add(action);
            }
            Add(Text($"{a.Place}　{who.Name}寄来 {earned} / 3 张", 14, "Ink", true, 4, 7));
            Add(links);
        }
    }

    void PracticeSummary()
    {
        var learned = book.Data.Practice;
        hint.Text = "练习可以重做。桌宠上课才升技能，完成班次才领工资。";
        var tabs = new WrapPanel();
        tabs.Children.Add(Filter($"随堂练习  {pet.Book.Courses.Keys.Count(learned.Contains)} / {pet.Book.Courses.Count}", !jobBook,
            () => { jobBook = false; Refresh(); }, "quiz.courses"));
        tabs.Children.Add(Filter($"岗位试做  {pet.Book.Jobs.Keys.Count(learned.Contains)} / {pet.Book.Jobs.Count}", jobBook,
            () => { jobBook = true; Refresh(); }, "quiz.jobs"));
        tabs.Children.Add(Filter($"进阶研习  {book.Tides.Studies.Count} / {Labs.Catalog.Count}", false, () =>
        {
            var next = Review() ?? Labs.Catalog.FirstOrDefault(x => !book.Tides.Studies.Contains(x.Key)) ?? Labs.Catalog[0];
            OpenLab(next);
        }, "quiz.lab"));
        Add(tabs);
        ExamEntry();
        if (Review() is { } missed)
            Add(Paper(Entry("library", $"待复习　{book.Tides.Revisit.Count} 题", missed.Name + " · " + missed.Field,
                Cmd("换一道同类题", () => OpenLab(missed, true), id: "lab.review"))));
        var stack = new StackPanel();
        foreach (var skill in pet.Book.Skills)
        {
            var topics = (jobBook ? pet.Book.Jobs : pet.Book.Courses).Values.Where(p => p.Skill == skill.Key).ToArray();
            if (topics.Length == 0) continue;
            int num = topics.Count(c => learned.Contains(c.Id));
            var actions = new WrapPanel();
            foreach (var p in topics)
            {
                var b = Cmd((learned.Contains(p.Id) ? "✓  " : "") + (CourseNotes.ById.GetValueOrDefault(p.Id)?.Title ?? p.Label), () => OpenExercise(p), id: "practice." + p.Id);
                b.Margin = new Thickness(0, 0, 6, 5);
                b.FontSize = 12;
                b.Padding = new Thickness(9, 4, 9, 4);
                if (!learned.Contains(p.Id))
                {
                    b.SetResourceReference(Control.BackgroundProperty, "CanvasFill");
                    b.SetResourceReference(Control.ForegroundProperty, "Hint");
                }
                actions.Children.Add(b);
            }
            if (stack.Children.Count > 0) stack.Children.Add(Rule(9));
            stack.Children.Add(IconRow(num == topics.Length ? "star" : IconFor(skill.Key),
                Stack(Text($"{skill.Value}　{num} / {topics.Length}", 14, "Ink", true, 0, 6), actions)));
        }
        Add(Paper(stack));
    }
}
