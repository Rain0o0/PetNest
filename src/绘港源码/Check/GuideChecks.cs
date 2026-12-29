using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Application;
using PetNest.Harbor;
using PetNest.Domain;
using Ticket = PetNest.Harbor.Ticket;

namespace Harbor.Check;

internal sealed partial class Screen
{
    readonly List<FieldLog> stats = [];
    readonly HashSet<string> layoutProblems = new();
    readonly HashSet<string> expanded = [];
    readonly Dictionary<int, string> primaryNames = [];
    record FieldLog(int Page, string Name, string State, string Purpose, int Steps, int Locate, Dictionary<string, string> Notes,
        int Opens, int Sizes, bool NoChange, Dictionary<string, string> Labels, bool Dark, List<TargetLog> Targets);
    record TargetLog(int Number, string Step, string Id, string Kind, string Caption);

    string UserState()
    {
        var fields = All<TextBox>(shell).Where(t => t.Visibility == Visibility.Visible).Select(t => t.Text);
        var choices = All<Selector>(body).Select(s => s.SelectedIndex);
        var toggles = All<ToggleButton>(body).Select(s => s.IsChecked);
        var state = pet.State;
        return JsonSerializer.Serialize(new
        {
            nav.SelectedIndex, fields, choices, toggles, state.Minor, state.Energy, state.Satiety, state.Mood,
            state.Skills, state.Inventory, active = pet.Current?.Plan.Id, trip = pet.Trip?.Name, game = pet.Game?.Progress,
            tasks = pet.Tasks().Count, notes = pet.Recent().Count, queue = pet.Queue.Count,
            paused = pet.Current?.Paused, order = pet.OrderToday()?.Status, pet.Town.Bank, pet.Town.Held
        });
    }

    void InspectSize(string scene, int w, int h, bool guide)
    {
        Arrange(w, h);
        var viewer = Find<ScrollViewer>("Viewer");
        void Check(bool pass, string why)
        {
            if (!pass) layoutProblems.Add(scene + " " + w + "×" + h + " " + why);
        }
        Check(viewer.ExtentWidth <= viewer.ViewportWidth + 2, $"extent {viewer.ExtentWidth:0}/{viewer.ViewportWidth:0}");
        Check(viewer.ViewportHeight > 2 || w <= 360 && nav.SelectedIndex == 5, $"body height={viewer.ViewportHeight:0}");
        foreach (var b in Buttons.Where(b => b.IsVisible || b.ActualHeight > 0))
        {
            if (b.ActualWidth <= 0) continue;
            var matrix = b.TransformToAncestor(body);
            double left = matrix.Transform(new Point()).X;
            double right = matrix.Transform(new Point(b.ActualWidth, b.ActualHeight)).X;
            string what = Id(b) is { Length: > 0 } id ? id : Caption(b);
            Check(left >= -2 && right <= body.ActualWidth + 2, $"overflow {what} {left:0}..{right:0} of {body.ActualWidth:0}");
            var clip = LayoutInformation.GetLayoutClip(b);
            if (clip != null) Check(clip.Bounds.Width >= b.ActualWidth - 1 && clip.Bounds.Height >= b.ActualHeight - 1, "clipped " + what);
            if (!Id(b).StartsWith("note.")) continue;
            Check(b.ActualHeight >= 26 && b.IsEnabled && b.IsHitTestVisible, "hit area " + what);
            var center = matrix.Transform(new Point(b.ActualWidth * .5, b.ActualHeight * .5));
            if (b.Parent is DockPanel anchor && anchor.Children.Count == 2 && anchor.Children[1] is FrameworkElement sibling)
            {
                var bounds = sibling.TransformToAncestor(body).TransformBounds(new Rect(sibling.RenderSize));
                Check(bounds.Width > 0 && bounds.Height > 0 && center.X >= bounds.Right - 1 &&
                    Math.Abs(center.Y - bounds.Top - bounds.Height / 2) <= 2, "not next to label " + what);
            }
            var top = VisualTreeHelper.HitTest(body, center)?.VisualHit;
            while (top is not null and not System.Windows.Controls.Button) top = VisualTreeHelper.GetParent(top);
            Check(top == b, "hit test " + what);
        }
        if (!guide) { HitGeometry(scene, w, h); return; }
        var card = All<Border>(shell).Single(b => Id(b) == "guide.card");
        var scroll = (ScrollViewer)card.Child;
        Check(scroll.ViewportHeight >= 45 && scroll.ExtentWidth <= scroll.ViewportWidth + 2, $"guide {scroll.ViewportHeight:0}h");
        Check(LayoutInformation.GetLayoutClip(ShellButton("guide.open")) == null, "guide toggle clipped");
        foreach (var action in All<Button>(card))
        {
            var bounds = action.TransformToAncestor(card).TransformBounds(new Rect(action.RenderSize));
            Check(bounds.Left >= 0 && bounds.Right <= card.ActualWidth + 1, "guide clipped " + Id(action));
        }
    }

    void ReadPage(string label, bool picture = false)
    {
        int page = nav.SelectedIndex;
        Arrange(916, 694);
        string heading = Find<TextBlock>("PageTitle").Text;
        primaryNames.TryAdd(page, heading);
        Inventory(label);
        Require(EnabledGuide, label + " no guide");
        var notes = Notes.ToArray();
        Require(!All<TextBlock>(body).Any(x => x.Text.Trim() == "ⓘ" && x.ToolTip != null), label + " legacy help");
        Require(notes.Length <= (page == 7 ? 3 : 1) && notes.Length == notes.Select(Id).Distinct().Count(), label + " cluttered or duplicate annotations");
        foreach (var note in notes)
        {
            Require(note.Parent is DockPanel block && block.Children.Count == 2 && Id(block).StartsWith("explain.") &&
                block.Children[1] is FrameworkElement anchor && anchor.Visibility == Visibility.Visible && !Id(anchor).StartsWith("note."),
                label + " detached annotation");
            Require(note.Content == null && note.ActualWidth <= 27, label + " text rail");
            Require(note.ToolTip is TextBlock copy && copy.Text == AutomationProperties.GetHelpText(note) &&
                ToolTipService.GetInitialShowDelay(note) <= 400 && ToolTipService.GetShowDuration(note) >= 10000,
                label + " missing hover help");
        }
        var values = notes.ToDictionary(Id, AutomationProperties.GetHelpText);
        var labels = notes.ToDictionary(Id, n => AutomationProperties.GetName(n).Replace("说明：", ""));
        Require(values.Values.All(s => s.Length >= 12 && !s.Contains('\ufffd')), label + " unclear help");
        var sizes = new[] { (916, 694), (520, 360), (360, 218) };
        foreach (var (w, h) in sizes) InspectSize(label, w, h, false);
        Arrange(916, 694);
        if (picture) Picture("page-" + label);
        string before = UserState();
        Tap("guide.open");
        var card = All<Border>(shell).Single(b => Id(b) == "guide.card");
        string purpose = AutomationProperties.GetName(card);
        Require(!purpose.Contains("。。") && !purpose.Contains('\ufffd'), "punctuation " + label);
        var steps = All<TextBlock>(card).Where(t => Id(t).StartsWith("guide.step.")).ToList();
        Require(steps.Count is 2 or 3 && steps.All(t => t.Text.Length is >= 6 and <= 62), label + " unclear steps");
        if (purpose.Contains("选择功能后查看操作条件")) throw new Exception("fallback help: " + label);
        string[] locations = All<Button>(card).Select(Id).Where(id => id.StartsWith("guide.find.")).ToArray();
        foreach (var (w, h) in sizes) InspectSize(label, w, h, true);
        if (picture) Picture("guide-" + label, 720, 492);
        Tap("guide.close");
        List<TargetLog> targets = [];
        foreach (string id in locations)
        {
            Tap("guide.open");
            var target = (FrameworkElement)ShellButton(id).CommandTarget;
            int n = int.Parse(id.Split('.')[^1]);
            string caption = target switch { Button btn => Caption(btn), TextBlock text => text.Text, UniformGrid => AutomationProperties.GetName(target), _ => "" };
            Require(target.IsEnabled && target.Visibility == Visibility.Visible &&
                (target is TextBlock or UniformGrid || target.IsHitTestVisible && target.Focusable), "unavailable target " + label + ":" + id);
            targets.Add(new(n + 1, steps[n].Text, Id(target), target.GetType().Name, caption));
            Tap(id);
            Landing(label, id, target);
            Require(!All<Border>(shell).Any(b => Id(b) == "guide.card") && before == UserState(), "locator side effect " + label + ":" + id);
        }
        int opened = 0;
        foreach (var (name, description) in values)
        {
            bool unique = expanded.Add(name + description);
            var button = ShellButton(name);
            Require(AutomationProperties.GetName(button).StartsWith("说明：") && button.ToolTip != null, name + " not named");
            Tap(name);
            var note = All<TextBlock>(shell).Single(x => Id(x) == "guide.detail");
            Require(AutomationProperties.GetItemStatus(button) == "正在显示说明", "inactive help " + name);
            Require(note.Text == description && All<Border>(shell).Count(b => Id(b) == "guide.card") == 1, name + " click");
            if (unique && opened == 0 && picture) Picture("note-" + label);
            Tap("guide.close");
            Require(AutomationProperties.GetItemStatus(button) == "", "stale help " + name);
            Require(!All<Border>(shell).Any(b => Id(b) == "guide.card") && before == UserState(), "changed state " + label + ":" + name);
            if (unique) opened++;
        }
        Require(before == UserState(), label + " changed state");
        Require(targets.Count > 0, "no navigation in " + label);
        stats.Add(new(page, primaryNames[page], label, purpose, steps.Count, locations.Length, values, opened, sizes.Length * 2, true, labels, prefs.DarkMode, targets));
        Console.WriteLine($"{page:00} {label} steps={steps.Count} locate={locations.Length} notes={values.Count} distinct opens={opened}");
    }

    void SaveStats()
    {
        GeometryReport();
        foreach (var n in layoutProblems.Take(35)) Console.WriteLine("ISSUE " + n);
        File.WriteAllText(Path.Combine(folder, "issues.txt"), string.Join("\n", layoutProblems), Encoding.UTF8);
        File.WriteAllText(Path.Combine(folder, "coverage.json"), JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
        Console.WriteLine($"pages={stats.Select(s => s.Page).Distinct().Count()} states={stats.Count} guide steps={stats.Sum(s => s.Steps)} locate clicks={stats.Sum(s => s.Locate)} distinct explainer opens={stats.Sum(s => s.Opens)} layout scans={stats.Sum(s => s.Sizes)} issues={layoutProblems.Count}");
        Require(layoutProblems.Count == 0, "layout overflow/clip");
    }

    internal void ManualChecks()
    {
        for (int i = 0; i < 17; i++)
        {
            Go(i);
            ReadPage("主页" + i, true);
            if (i == 4 || i == 11) Theme();
        }
        Go(0);
        Press("更多安排"); ReadPage("更多安排");
        Hit("layout.edit"); ReadPage("自定义首页", true); Hit("layout.cancel");
        Press("收起安排");
        Press("活动设置"); ReadPage("活动设置", true); Press("只看建议"); ReadPage("活动时段", true);
        Press("改为手动"); Press("收起设置");
        Press("玩法设置"); ReadPage("玩法设置"); Press("返回今天");
        Go(1);
        Press("自定义课题"); ReadPage("自定义课题"); Press("程序设计");
        Hit("exercise.code.1"); ReadPage("随堂题");
        Hit("choice." + Practice.Cases["code.1"].Answer); ReadPage("随堂题解答"); Hit("exercise.back");
        var lessonPanel=Detail();
        typeof(HarborPanel).GetField("chalkSeed",Private)!.SetValue(lessonPanel,82607);
        Hit("chalk.open");ReadPage("动手算",true);
        Box("chalk.value").Text="0";Hit("chalk.submit");ReadPage("核算提示");
        Hit("chalk.proof");ReadPage("核算推导",true);Hit("chalk.back");
        Hit("lab.open"); ReadPage("进阶研习", true); Hit("lab.clue"); ReadPage("研习提示"); Hit("lab.back");
        Go(2);
        Hit("jobs.all"); ReadPage("全部岗位");
        Hit("jobs.locked"); ReadPage("未解锁岗位");
        Hit("jobs.open");
        Hit("exercise.runner"); ReadPage("岗位试做"); Hit("exercise.back");
        Hit("job.sort.rate"); Hit("job.target"); ReadPage("岗位试算", true);
        foreach (var (tab, name) in new[] { ("food", "食物"), ("material", "材料"), ("gear", "装备"), ("gift", "礼物"),
            ("decor", "摆件"), ("toy", "玩具"), ("bag", "背包"), ("room", "窗边小屋"), ("exhibit", "纪念展") })
        {
            Field("shop", tab); Go(3); ReadPage(name);
        }
        Field("shop","food");Go(3);Hit("shelf.sort.food.satiety");ReadPage("食物对比",true);
        Field("shop","material");Go(3);Hit("shelf.sort.material.use");ReadPage("材料用途",true);
        Go(4);
        foreach (var tab in new[] { "album", "book", "unread", "room", "study", "trade", "travel", "passport" })
        {
            if (tab == "unread") Hit("journal.recent");
            Hit("journal." + tab); ReadPage("手记-" + tab, tab is "passport" or "book");
        }
        Hit("journal.book");
        Hit("exam.start"); ReadPage("自测", true);
        for (int i = 0; i < 5; i++)
        {
            Hit("exam.choice.0");
            if (i == 0) ReadPage("自测解析", true);
            Hit("exam.next");
        }
        ReadPage("自测成绩", true);
        Hit("exam.back");
        Go(5);
        var input = All<TextBox>(Find<Panel>("Composer")).First();
        Tap("chat.prompts"); ReadPage("聊天常用问题", true);
        input.Text = "未发送的测试草稿";
        ReadPage("聊天草稿");
        Require(input.Text == "未发送的测试草稿", "draft lost");
        input.Text = "";
        Tap("chat.prompts");
        Go(6);
        Press("设置手势"); ReadPage("设置手势", true);
        External(); ReadPage("外部资源", true);
        Hit("resources.presets"); ReadPage("搭配预设",true); Hit("resources.back");
        Hit("resources.look"); ReadPage("外观资源", true);
        Hit("look.make");ReadPage("制作动画",true);
        Hit("press.model");ReadPage("动画模型");Hit("press.cancelModel");
        Hit("press.back");Hit("resources.back");
        Hit("resources.voice"); ReadPage("声库配置", true); Hit("resources.back");
        Hit("resources.model"); ReadPage("聊天模型", true);
        foreach (var model in new[] { "本机 Ollama", "DeepSeek 官方", "OpenAI 兼容" })
        {
            Press(model);
            ReadPage("连接-" + model, model == "OpenAI 兼容");
            Require(prefs.Chat.Provider == PetNest.Contracts.Backend.Offline, "browsing model changed connection");
            if (model == "OpenAI 兼容") Require(Notes.Any(x => Id(x) == "note.model.connect"), "custom endpoint help");
        }
        Hit("resources.back"); Hit("resources.addons"); ReadPage("内容扩展"); Hit("resources.back");
        Subtab(7, "model.access"); ReadPage("连接-本地手记");
        foreach (var provider in new[] { PetNest.Contracts.Backend.Ollama, PetNest.Contracts.Backend.DeepSeek, PetNest.Contracts.Backend.Compatible })
        {
            prefs.Chat = prefs.Chat with { Provider = provider };
            Go(7); ReadPage("已接入-" + provider, true);
            if (prefs.Chat.IsCloud) Require(Notes.Any(x => Id(x) == "note.model.read" && AutomationProperties.GetHelpText(x).Contains("图片分别授权") && AutomationProperties.GetHelpText(x).Contains("按需看屏")), "cloud permissions not consolidated");
            Go(8); ReadPage("主动-" + provider);
            Go(5); ReadPage("聊天-" + provider);
        }
        prefs.Chat = prefs.Chat with { Provider = PetNest.Contracts.Backend.Ollama };
        Go(8); Hit("speech.expand"); ReadPage("朗读设置", true);
        Hit("input.expand"); Press("免按住"); ReadPage("免按住听写");
        Hit("gpu.expand"); ReadPage("显存上限");
        prefs.Chat = prefs.Chat with { Provider = PetNest.Contracts.Backend.Offline };
        Go(9); Hit("keys.expand"); ReadPage("面板快捷键", true); Hit("keys.expand");
        Press("诊断快照"); ReadPage("诊断快照", true); Press("返回存档");
        Go(10);
        foreach (var tab in new[] { "cash", "term", "goal", "ledger", "month", "credit", "renew" })
        {
            Field("bankTab", tab); Go(10); ReadPage("银行-" + tab, tab == "goal");
        }
        foreach (var tab in new[] { "quotes", "ticket", "open", "fills" })
        {
            Field("marketTab", tab); Go(11); ReadPage("证券-" + tab, tab == "ticket");
        }
        Go(12);
        Hit("circuit.open"); ReadPage("五站巡访", true);
        Hit("circuit.help"); ReadPage("联签核对", true); Hit("bench.back");
        Hit("circuit.library"); ReadPage("空归档"); Hit("circuit.back");
        Hit("pick.edit"); Hit("skip.pier"); ReadPage("随机范围", true);
        Hit("pick.reset"); Hit("pick.edit");
        Hit("route.request");
        for (int i = 0; i < 4; i++)
        {
            Hit("request.story." + i); ReadPage("寻景" + i, i == 0);
        }
        Hit("request.story.0");
        Hit("request.route.pier"); ReadPage("线索打包");
        Hit("route.pier"); ReadPage("核对车票"); Hit("ticket.back");
        Press("信箱"); ReadPage("空信箱"); Press("旅行图鉴"); ReadPage("旅行图鉴");
        Hit("scraps.open"); ReadPage("剪贴簿"); Hit("scrap.pier"); ReadPage("剪贴详情");
        Hit("scraps.pack"); Hit("route.pier"); Hit("ticket.go"); Refresh(); ReadPage("正在旅行");
        Go(0); ReadPage("旅行中"); Go(12);
        Press("信箱"); ReadPage("等待首封信"); Hit("mail.plan");
        Hit("route.request"); ReadPage("旅途中看线索"); Hit("request.back");
        Press("快进至到家"); Refresh(); Press("信箱"); ReadPage("抵达来信");
        Hit("mail.filter.far"); ReadPage("分类暂无来信"); Hit("mail.filter.near");
        Hit("letter.pier"); ReadPage("来信窗景"); Hit("scraps.back"); Hit("scraps.back");
        Go(13);
        Hit("material.plan.bento"); Hit("material.amount.5"); Hit("material.nested"); ReadPage("备料清单", true);
        Hit("material.shop"); ReadPage("采购清单", true); Hit("shopping.return");
        Press("窗台花园"); ReadPage("窗台花园"); Press("每日委托"); ReadPage("每日委托");
        Go(14);
        foreach (var tab in new[] { "visit", "week", "album", "dream", "neighbours" })
        {
            Hit("area." + tab); ReadPage("小镇-" + tab);
        }
        Hit("story.library"); ReadPage("街坊故事"); Hit("story.back"); Hit("area.walk");
        Hit("area.visit"); Press("改天再约"); Refresh(); ReadPage("来客已答复"); Hit("area.walk");
        Theme();
        foreach (var place in Letters.Street)
        {
            Hit("map." + place.Id); ReadPage("街景-" + place.Id, place.Id == "ferry"); Hit("back");
        }
        Hit("map.kitchen");
        var solver = new Round(new Ticket("kitchen", 0));
        while (!solver.Won)
        {
            int cell = solver.Hint().Cell;
            solver.Move(cell); Hit("tile." + cell);
        }
        ReadPage("街景通关");
        Hit("back"); Hit("area.relay"); ReadPage("投递起点", true);
        DeliverLeg(1, survey: "投递花种"); ReadPage("投递中途");
        Hit("relay.back"); ReadPage("地图续送"); Hit("area.relay");
        DeliverLeg(0, survey: "投递曲谱");
        DeliverLeg(1, survey: "投递灯塔");
        ReadPage("投递结局", true);
        Hit("relay.read.5"); ReadPage("投递簿");
        Hit("relay.back"); ReadPage("地图回看");
        Go(4); Hit("journal.album"); Hit("card.kitchen.0"); ReadPage("已收明信片"); Hit("album.back");
        Go(15);
        Hit("daily"); ReadPage("今日一局"); Hit("back");
        foreach(var place in Letters.Street)
        {
            var run=new FreeSet(place.Id,2,new Random(811));
            Detail<Dictionary<string,FreeSet>>("freeSets")[place.Id]=run;
            Hit("free."+place.Id);
            ReadPage("自由局-"+place.Id,place.Id=="sound");
            if(place.Id=="sound")
            {
                Hit("key.desk");
                ReadPage("随手弹",true);
                Hit("studio.back");
            }
            if(place.Id=="kitchen")
            {
                var steps=BestTrail(run.Board);
                run.Board.Reset();Refresh();
                foreach(int i in steps)Hit("tile."+i);
                ReadPage("自由局结算");
            }
            Hit("arcade.back");
        }
        Hit("arcade.pilot"); ReadPage("白灯塔航图",true);
        Hit("tile."+HarborPanel.Trial(0).Hint().Cell); ReadPage("航行中"); Hit("undo"); Hit("pilot.back");
        Hit("arcade.cargo"); ReadPage("调箱");
        Unload(new CargoRound(0), i => Hit("cargo.stack." + i)); ReadPage("常规货单完成");
        Hit("cargo.daily"); ReadPage("每日货单", true);
        Unload(new CargoRound(-1, pet.Community.Day), i => Hit("cargo.stack." + i));
        ReadPage("每日货单完成");
        Detail<Dictionary<int,CargoRound>>("cargo")[-2]=new CargoRound(Challenges.Cargo(3344));
        Hit("cargo.free");ReadPage("随机货单");Hit("arcade.back");
        Hit("arcade.rod"); ReadPage("潮池图鉴", true); Hit("rod.daily"); ReadPage("每日垂钓", true);
        foreach (int move in CastPath(Challenges.Fishing(pet.Community.Day).Fish)) Hit("rod.pull." + move);
        ReadPage("潮汐金章", true); Hit("rod.again");
        Hit("rod.depth.0"); ReadPage("常规垂钓"); Hit("rod.pull.0"); Hit("rod.pull.0"); ReadPage("跑鱼");
        Hit("rod.again");
        foreach (int move in CastPath(PierRod.Species[0])) Hit("rod.pull." + move);
        ReadPage("常规钓获", true);
        Hit("rod.pin"); ReadPage("小屋鱼画"); Hit("room.unpin-fish");
        Go(15); if (Has("arcade.back")) Hit("arcade.back");
        foreach (var key in Arcade.Games.Keys)
        {
            Hit("timed." + key); Refresh(); ReadPage("计时-" + key);
            if (key == "palette")
            {
                Click(Find<System.Windows.Controls.Button>("PauseRun")); Refresh(); ReadPage("计时暂停");
                Click(Find<System.Windows.Controls.Button>("PauseRun")); Refresh();
            }
            Finish();
        }
        Hit("races.plus");
        foreach(var game in Arcade.Games.Keys)
        {
            Hit("timed."+game);Refresh();ReadPage("进阶-"+game);
            Finish();
        }
        Hit("races.classic");
        MoreStates();
        ExtraFields();
        ActiveBalances();
        pet.ChangeModules(new PlayOptions { Life = false });
        Go(0); ReadPage("纯陪伴"); Go(16); ReadPage("纯陪伴日程");
        SaveStats();
        ConfirmDestinations();
        Require(stats.Select(s => s.Page).Distinct().Count() == 17 && stats.Count >= 175 && expanded.Count is >= 12 and <= 25, "guide coverage / annotation limit");
        Require(stats.Where(s => s.State == "主页" + s.Page).Sum(x => x.Notes.Count) <= 15, "too many notes on entrances");
    }

    internal void ContextChecks()
    {
        MoreStates();
        SaveStats();
    }

    void MoreStates()
    {
        Go(0);
        pet.Start(pet.Book.Courses["garden.1"]); Refresh();
        ReadPage("上课中");
        pet.Enqueue(pet.Book.Jobs["nursery"]); Refresh();
        ReadPage("活动队列", true);
        Go(1); ReadPage("学堂排队");
        Go(2); ReadPage("岗位排队");
        pet.Pause(); Go(0);
        ReadPage("课程暂停");
        pet.Stop(pet.Current!.Key); Refresh();
        Require(pet.Current == null && pet.Queue.Count == 1, "queue loss");
        ReadPage("队首待开始");
        Press("开始队首"); Refresh(); ReadPage("打工中"); Finish();
        pet.Care(25); Refresh();
        Require(pet.State.Satiety < 35, "meal threshold");
        ReadPage("饥饿", true); Hit("meal.home");
        Go(16);
        pet.AddTask("周末晒被子", "home", pet.Now.AddMinutes(1), true);
        pet.SkipPreview(TimeSpan.FromMinutes(2)); Refresh(); ReadPage("每周到期");
        Press("个人专注 · 25 分钟"); Refresh(); ReadPage("个人专注");
        Press("暂停计时"); Refresh(); ReadPage("专注暂停");
        Press("继续计时"); pet.SkipPreview(TimeSpan.FromMinutes(26)); Refresh();
        pet.ChangeTask(pet.Tasks().Single(), "delete");
        Salary();
        Go(13);
        Press("窗台花园");
        foreach (string item in new[] { "pot", "seed" }) pet.Pay(pet.Basket(item, 1));
        Refresh(); Press("播种"); Refresh(); ReadPage("幼苗");
        Press("浇水"); Refresh(); ReadPage("已经浇过");
        Press("快进至成熟"); ReadPage("成熟"); Press("收获"); Refresh();
        Press("每日委托"); PrepareItem("postcard"); Go(0); ReadPage("手作中"); Finish();
        Go(13); ReadPage("有可交成品");
        Hit("offer.take.postcard"); ReadPage("核对委托", true);
        Hit("offer.yes.postcard"); ReadPage("待交付");
        Press("交付"); Refresh(); ReadPage("已交付");
        pet.SkipPreview(TimeSpan.FromDays(1)); Refresh();
        PrepareItem("postcard"); Finish(); Hit("offer.take.postcard"); Hit("offer.yes.postcard");
        Press("取消"); Refresh(); ReadPage("已取消");
        clock.Skip(TimeSpan.FromDays(65)); pet.AdvanceTown();
        Go(10); ReadPage("银行待补算");
        Go(11); ReadPage("证券待补算");
        for (int i = 0; i < 3; i++) pet.AdvanceTown(true);
        Require(pet.Town.Backlog == 0, "settlement not caught up");
        Go(0);
    }
}
