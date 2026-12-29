using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static readonly string[] PageLabels = ["今天", "学堂", "打工", "小铺与背包", "生活手记", "聊天", "外观与动作", "模型与记忆", "语音与主动",
        "存档与诊断", "银行", "证券所", "旅行", "工坊与花园", "港湾镇", "游艺室", "专注与日程"];
    static readonly int[][] SidebarPages = [[0], [5], [4,1,2,3,16], [14,12,13,15,10,11], [6,7,8,9]];
    readonly HashSet<int> visitedPages = [];
    readonly List<string> transitions = [];
    int walkWidth = 916, walkHeight = 694, menuRoutes, shellClicks;
    void FinishLayout() => Settle(walkWidth, walkHeight);

    void LogTransition(string from, string command, int expected, string checkpoint = "")
    {
        FinishLayout();
        Require(nav.SelectedIndex == expected && body.Children.Count > 0 && TitleNow.Length > 0, $"{from} {command} reached {nav.SelectedIndex} {TitleNow}, expected {expected}");
        var rail = Find<ListBox>("Rail");
        Require(SidebarPages[rail.SelectedIndex].Contains(expected), $"rail mismatch {rail.SelectedIndex} {expected}");
        var tabs = Find<WrapPanel>("SubPages").Children.OfType<Button>().ToArray();
        if (tabs.Length > 0)
            Require(tabs.Count(t => AutomationProperties.GetItemStatus(t) == "当前页面") == 1 &&
                tabs.Any(t => Caption(t) == (TitleNow is "外部资源" or "形象与动画" or "朗读声库" or "聊天模型" or "内容与扩展" or "搭配预设" ? "外部资源" : PageLabels[expected]) && AutomationProperties.GetItemStatus(t) == "当前页面"), "tab mismatch " + command);
        string visibility = "";
        if (checkpoint.Length > 0)
        {
            var target = All<FrameworkElement>(body).FirstOrDefault(e => Id(e) == checkpoint || e is Button b && Caption(b) == checkpoint);
            Require(target != null && VisibleIn(target, shell), $"missing destination {checkpoint} for {from} > {command} page {TitleNow}: " +
                string.Join(",", Buttons.Take(22).Select(x => Id(x) + "/" + Caption(x))));
            visibility = InView(target!) ? "视口内" : CheckReachable(command, target!, checkpoint);
        }
        visitedPages.Add(expected);
        string result = $"{from}\t{command}\t{expected}\t{TitleNow}\t{checkpoint}\t{Viewport.VerticalOffset:F0}\t{prefs.DarkMode}\t{visibility}";
        transitions.Add(result);
        Console.WriteLine("PATH " + result);
    }

    string CheckReachable(string command, FrameworkElement target, string key)
    {
        string context = (command, key) switch
        {
            ("标签 · 存档与诊断", "诊断快照") => "存档页下部的诊断入口",
            ("stamp.go.story" or "桌宠菜单 · 居民与纪念册", "story.library") => "居民列表中的旧书店",
            ("area.album", "去游艺室") => "纪念册中的游艺贴纸",
            ("scrap.pier", "scraps.pack") => "阅读线索后去打包",
            ("request.route.pier" or "home.trip", "route.pier") => "核对行李后预览栈桥",
            ("标签 · 银行", "看行情") => "活期页下部的证券所入口",
            ("返回今天", "home.trip") => "首页的旅行入口",
            ("装饰赊购", "去看装饰") => "账单下方的装饰入口",
            _ => throw new InvalidOperationException($"unexpected hidden target: {command} > {key}")
        };
        var start = Viewport.VerticalOffset;
        Require(start < 2, $"unexpected initial scroll: {command} {start}");
        if (command == "request.route.pier") OnScreen("request.resume");
        if (command == "home.trip") OnScreen("pace.light");
        if (key == "story.library")
            Require(Buttons.Any(x => Id(x).StartsWith("story.") && InView(x)), "no residents visible at entry");
        SetOffset(BoundsOf(target).Top - Viewport.ViewportHeight / 3, walkWidth, walkHeight);
        Require(InView(target) && target.IsEnabled && HitAt(target, shell), "unreachable " + key);
        SetOffset(start, walkWidth, walkHeight);
        Require(Math.Abs(Viewport.VerticalOffset - start) < 1, "scroll not restored " + key);
        return "滚动可达：" + context;
    }

    void RealClick(Button button)
    {
        FinishLayout();
        if (body.IsAncestorOf(button) && !InView(button))
        {
            double desired = BoundsOf(button).Top - Viewport.ViewportHeight / 3;
            SetOffset(desired, walkWidth, walkHeight);
        }
        string label = Id(button) + ":" + Caption(button);
        Require(InView(button) && HitAt(button, shell), $"not clickable {TitleNow} {label} {button.ActualWidth}×{button.ActualHeight} v={Viewport.ViewportHeight} y={Viewport.VerticalOffset}");
        Click(button);
        ++shellClicks;
    }

    void Via(string key, int page, string checkpoint = "", int occurrence = 0)
    {
        FinishLayout();
        var from = TitleNow;
        var button = All<Button>(body).Concat(All<Button>(Find<Panel>("Composer")))
            .Where(b => (Id(b) == key || Caption(b) == key) && VisibleIn(b, shell)).Skip(occurrence).FirstOrDefault();
        if (button == null) throw new Exception($"no link {from} > {key}: " + string.Join(",", Buttons.Take(32).Select(x => Id(x) + "/" + Caption(x))));
        RealClick(button);
        LogTransition(from, key, page, checkpoint);
    }

    void Sidebar(int index, int page)
    {
        FinishLayout();
        string from = TitleNow;
        var rail = Find<ListBox>("Rail");
        var tab = (ListBoxItem)rail.Items[index];
        Require(tab.IsEnabled && VisibleIn(tab, shell) && HitAt(tab, shell), "rail invisible " + index);
        tab.IsSelected = true;
        LogTransition(from, "侧栏 · " + ElementName(tab), page);
    }

    void Subtab(int page, string checkpoint = "")
    {
        FinishLayout();
        var from = TitleNow;
        var link = Find<WrapPanel>("SubPages").Children.OfType<Button>().Single(b => Caption(b) == PageLabels[page]);
        RealClick(link);
        LogTransition(from, "标签 · " + PageLabels[page], page, checkpoint);
    }

    void OnScreen(string name)
    {
        FinishLayout();
        var target = All<FrameworkElement>(body).FirstOrDefault(x => Id(x) == name || x is Button b && Caption(b) == name);
        Require(target != null && InView(target), $"offscreen {TitleNow} {name} scroll={Viewport.VerticalOffset:F0} height={Viewport.ViewportHeight:F0} y={(target == null ? -1 : BoundsOf(target).Top):F0}");
    }

    void WalkMenus()
    {
        var entries = avatar.ContextMenu!.Items.OfType<MenuItem>().SelectMany(item =>
            item.HasItems ? item.Items.OfType<MenuItem>() : new[] { item }).ToArray();
        var menuMap = new (string caption, int page)[] { ("打开 PetNest",0), ("桌边聊天",5), ("学习",1), ("打工",2), ("小铺与背包",3),
            ("旅行与来信",12), ("居民与纪念册",14), ("游艺室",15), ("专注与日程",16), ("调整外观和大小",6) };
        int actual = -1;
        void Receive(int page) => actual = page;
        avatar.ShowPanel += Receive;
        try
        {
            foreach (var (caption, page) in menuMap)
            {
                string from = TitleNow;
                var item = entries.Single(x => x.Header as string == caption);
                actual = -1;
                Require(item.IsEnabled, "menu disabled " + caption);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
                Require(actual == page && !avatar.ContextMenu.IsOpen, "menu target " + caption + " " + actual);
                HarborPanel.PrepareEntry(panel, actual);
                if (nav.SelectedIndex == actual) Refresh(); else nav.SelectedIndex = actual;
                LogTransition(from, "桌宠菜单 · " + caption, page, page switch
                {
                    1 => "lab.open", 2 => "jobs.all", 3 => "shelf.shop", 6 => "设置手势", 12 => "route-random",
                    14 => "story.library", 15 => "arcade.cargo", _ => ""
                });
                ++menuRoutes;
            }
        }
        finally { avatar.ShowPanel -= Receive; }
    }

    void SaveRoutes(string name)
    {
        File.WriteAllLines(Path.Combine(folder, "routes.tsv"),
            transitions.Prepend("来源\t点击或选择\t页号\t抵达页面\t目标控件\t滚动位置\t深色\t校验点位置"), new UTF8Encoding(true));
        Console.WriteLine($"ROUTES {name} pages={visitedPages.Count} transitions={transitions.Count} buttons={shellClicks} petMenu={menuRoutes} distinct={transitions.Select(t => string.Join('|', t.Split('\t').Take(3))).Distinct().Count()}");
    }

    void ShortcutDestinations()
    {
        void Jump(int index, string checkpoint)
        {
            HarborPanel.OpenFromShortcut(panel, index);
            FinishLayout();
            Require(nav.SelectedIndex == index, "unexpected shortcut landing " + index);
            OnScreen(checkpoint);
        }
        Go(0); Press("玩法设置"); Jump(0, "更多安排");
        Jump(5, "资料权限");
        var field = All<TextBox>(Find<Panel>("Composer")).First();
        field.Text = "快捷键草稿";
        Jump(5, "资料权限");
        Require(field.Text == "快捷键草稿" && field == All<TextBox>(Find<Panel>("Composer")).First(), "chat editor reset");
        field.Text = "";
        Jump(6, "设置手势"); Press("设置手势"); Jump(6, "设置手势");
        Jump(16, "agenda.title");
        Box("agenda.title").Text = "待办草稿";
        Jump(16, "agenda.title");
        Require(Box("agenda.title").Text == "待办草稿", "reminder editor reset");
        Box("agenda.title").Text = "";
        Jump(9, "诊断快照");
        External(); Press("管理扩展"); Jump(9, "诊断快照");
        Press("诊断快照"); Jump(9, "诊断快照");
        Require(!HasCaption("返回存档"), "hotkey kept a subpage");
        Console.WriteLine("KEY DESTINATIONS routes=10 pages=5 drafts=2 no OS keys");
    }

    internal void BridgeRoutes(bool narrow)
    {
        if (narrow) { walkWidth = 690; walkHeight = 540; }
        FinishLayout();
        Sidebar(1, 5);
        foreach (int group in new[] { 2, 3, 4, 0 })
        {
            Sidebar(group, SidebarPages[group][0]);
            if (group == 0) break;
            foreach (int i in SidebarPages[group]) Subtab(i);
        }
        Require(visitedPages.Count == 17, "missing page");
        Via("home.room", 3, "room.buddy");
        Sidebar(0,0); Via("home.letter",14,"game.story"); Via("back",14,"map.library");
        Sidebar(0,0); Via("home.rod",15,"rod.daily"); Via("arcade.back",15,"daily");
        Sidebar(0,0);
        Via("更多安排", 0, "打开日程"); OnScreen("去学堂");
        foreach (var key in new[] { "home.focus", "home.rest" })
        {
            Via(key + ".info", 0, key + ".detail"); OnScreen(key + ".detail");
            var note = All<TextBlock>(body).Single(t => Id(t) == key + ".detail");
            Require(note.Text.Length > 3 && All<Border>(body).Single(x => Id(x) == key + ".card").IsAncestorOf(note), "detached " + key);
            Require(Caption(Button(key + ".info")) == "收起说明" && pet.Current == null, "unexpected start " + key);
            Via(key + ".info", 0);
            Require(note.Visibility == Visibility.Collapsed && Caption(Button(key + ".info")) != "工作详情", "close " + key);
        }
        Via("打开日程", 16, "agenda.title");
        Sidebar(0, 0);
        Via("选工作", 2, "jobs.all");
        Subtab(3); Via("房间", 3, "room.sill");
        Sidebar(0, 0);
        Via("逛小铺", 3, "buy.fruit");
        Require(GetPrivate<string>("shop") == "全部", "old room intercepted shop");
        Subtab(1); Via("自定义课题", 1, "登记课题");
        Picture("subject-page", walkWidth, walkHeight); OnScreen("登记课题");
        Sidebar(0, 0); Via("去学堂", 1, "lab.open");
        Sidebar(0, 0); Via("收起安排", 0, "更多安排");
        Via("活动设置", 0, "care.only"); OnScreen("care.only");
        Via("只看建议", 0, "应用时段"); OnScreen("应用时段");
        Via("改为手动", 0, "只看建议"); OnScreen("只看建议");
        Via("收起设置", 0, "活动设置"); OnScreen("活动设置");
        Via("聊两句", 5, "chat.access"); OnScreen("chat.access");
        Via("chat.access", 7, "model.access"); OnScreen("model.access");
        Require(!Has("reply.save") && !Has("role.save"), "offline reply controls");
        External(); Via("resources.model", 7, "connection.type.Ollama");
        Via("connection.type.Ollama", 7, "connection.model");
        Box("connection.model").Text = "local-ui-test";
        Via("connection.submit", 7, "connection.preferences");
        Via("connection.preferences", 7, "model.access");
        Require(Has("reply.save") && Has("role.save"), "missing separate save buttons");
        Via("model.jump.reply", 7, "reply.max"); OnScreen("reply.max");
        Via("model.jump.role", 7, "role.persona"); OnScreen("role.persona");
        Via("回到聊天", 5, "chat.ask.food");
        Via("对话设置", 7, "model.manage");
        Via("回到聊天", 5);
        Via("chat.context", 5, "chat.reply"); OnScreen("chat.reply");
        Via("chat.reply", 7, "reply.max"); OnScreen("reply.max");
        Via("model.manage", 7, "connection.disconnect"); Via("connection.preferences", 7, "model.manage");
        Subtab(8); Via("回到聊天", 5);
        Sidebar(4, 6); Via("设置手势", 6, "保存手势"); Subtab(6, "设置手势");
        Via("设置手势", 6); Picture("gesture-page", walkWidth, walkHeight); OnScreen("保存手势");
        Via("取消", 6, "设置手势");
        Subtab(9); Via("诊断快照", 9, "刷新快照"); Via("刷新快照", 9, "返回存档");
        Via("返回存档", 9, "诊断快照"); OnScreen("诊断快照");
        Require(Has("backup.submit"), "lost backup action");
        Via("诊断快照", 9); Subtab(9, "诊断快照");
        External(); Via("管理扩展", 9, "返回外部资源"); Via("返回外部资源", 9, "管理扩展"); OnScreen("管理扩展");
        Sidebar(0, 0); Via("玩法设置", 0, "返回今天"); Via("语音与主动", 8, "朗读设置");
        Via("speech.expand",8,"应用语速和音量"); Via("speech.expand",8,"启用听写");
        Via("input.expand",8,"免按住"); Via("input.expand",8,"听写设置");
        Via("gpu.expand",8,"设置显存上限"); Via("gpu.expand",8,"调整上限");
        External(); Via("resources.model", 7, "connection.disconnect"); Via("connection.disconnect", 7, "connection.type.Ollama");
        Sidebar(0, 0);
        Via("home.lab", 1, "lab.back"); Via("lab.back", 1, "lab.open"); OnScreen("lab.open");
        foreach (var item in pet.Book.Skills)
        {
            string lesson = "exercise." + item.Key + ".1";
            Via(item.Value, 1, lesson);
            Via(lesson, 1, "exercise.back");
            Via("exercise.back", 1, lesson); OnScreen(lesson);
        }
        Subtab(2, "jobs.all");
        Via("jobs.all", 2, "jobs.open");
        foreach (string job in pet.Book.Jobs.Keys)
        {
            Via("exercise." + job, 2, "exercise.back");
            Via("exercise.back", 2, "exercise." + job);
            OnScreen("exercise." + job);
        }
        Via("jobs.locked", 2);
        var locked = Buttons.First(x => Id(x).StartsWith("job.study."));
        string skill = pet.Book.Jobs[Id(locked)["job.study.".Length..]].Skill;
        Via(Id(locked), 1, "exercise." + skill + ".1");
        Subtab(3); foreach (var tab in new[] { "食物","玩具","摆件","材料","装备","礼物","全部" })
        {
            Via(tab, 3, "shelf.search");
            Require(Buttons.Any(b => Id(b).StartsWith("buy.")), tab + " empty");
        }
        Via("我的背包", 3, "回小铺"); Via("回小铺", 3, "buy.fruit");
        Via("房间", 3, "room.sill"); Via("room.sill", 3, "room.garden"); OnScreen("room.garden");
        Via("room.buddy", 3, "room.choices"); OnScreen("room.choices");
        Via("room.sill", 3, "room.garden"); OnScreen("room.garden"); Picture("sill-actions", walkWidth, walkHeight);
        Via("room.garden", 13, "看花盆");
        Via("看花盆", 3, "buy.pot");
        Via("纪念展", 3, "shelf.shop"); Subtab(3, "buy.fruit");
        Subtab(4); Via("journal.recent", 4, "step.class");
        Via("step.class", 1, "exercise.back"); Subtab(4); Via("step.work", 2, "exercise.back");
        Via("exercise.back", 2, "exercise.archive"); OnScreen("exercise.archive");
        Subtab(4); Via("step.lamp", 3, "buy.lamp");
        Subtab(4); Via("goal.pot", 4, "step.seed"); Via("step.seed", 13, "看花盆");
        Sidebar(2, 4); Via("goal.food", 4, "step.cook"); Via("step.cook", 1, "exercise.back");
        Subtab(4);
        foreach (string tab in new[] { "unread","study","room","travel","trade","recent","album","book" }) Via("journal." + tab, 4);
        Via("exam.start", 4, "exam.back");
        Via("exam.back", 4, "exam.start");
        Via("journal.passport", 4, "stamp.go.class");
        foreach (var (stamp, page, key) in new (string,int,string)[]
        {
            ("class",1,"lab.open"), ("work",2,"jobs.all"), ("maker",13,"material.plan.riceball"),
            ("study",1,"lab.back"), ("exam",4,"exam.start"), ("post",14,"map.library"), ("relay",14,"relay.back"),
            ("story",14,"story.library"), ("shore",12,"request.back"), ("dock",15,"cargo.daily"),
            ("fish",15,"rod.daily"), ("timed",15,"daily"), ("tide",15,"daily")
        })
        {
            Via("stamp.go." + stamp, page, key);
            if (page == 1 || page == 2) Subtab(4);
            else if (page != 4) Sidebar(2, 4);
            Via("journal.passport", 4, "stamp.go.class");
        }
        Sidebar(0,0);
        Via("查看手记", 4, "journal.recent");
        Require(GetPrivate<string>("journalTab") == "recent" && TitleNow == "生活手记", "stale journal");
        Sidebar(0,0); Via("home.map", 14, "map.library");
        foreach (var id in pet.Book.People.Keys)
        {
            Via("map." + id, 14, "game.story");
            Via("game.story", 14, "story.back");
            Require(GetPrivate<string>("inspected") == id, id + " wrong neighbour");
            Via("story.back", 14, "story." + id); OnScreen("story." + id);
            Via("area.walk", 14, "map." + id);
        }
        Via("map.visit", 14, "visit.story"); Via("visit.story", 14, "story.back");
        Via("area.week",14,"看足迹"); Via("看足迹",12,"mail.plan");
        Require(GetPrivate<string>("journeyTab") == "mail", "footprints lost");
        Sidebar(2,4); Subtab(3); Via("纪念展",3,"去旅行"); Via("去旅行",12,"route-random");
        Require(GetPrivate<string>("journeyTab") == "plan", "exhibit still in mailbox");
        Picture("exhibit-plan", walkWidth, walkHeight);
        Subtab(14); Via("area.album",14,"去游艺室"); Via("去游艺室",15,"daily");
        Subtab(14); Via("area.album",14,"album"); Via("album",4,"journal.recent");
        Sidebar(3,14); Via("area.dream",14);
        Via("看银行",10,"保存目标罐"); Subtab(14,"map.library"); Via("area.dream",14); Via("看装备",3,"buy.compass");
        Sidebar(3,14); Via("area.dream",14); Via("去工坊",13,"material.plan.bento"); OnScreen("material.plan.bento");
        Picture("wish-recipe", walkWidth, walkHeight);
        Via("material.plan.bento",13,"material.amount.1"); OnScreen("material.amount.1");
        Via("material.shop",3,"shopping.return");
        Via("shopping.return",13,"material.close"); Via("material.close",13,"material.plan.bento");
        Via("窗台花园",13); Via("每日委托",13); Via("手作",13); Via("去补材料",3,"buy.paper");
        Sidebar(3,14); Subtab(12);
        Via("信箱",12,"mail.plan"); Via("mail.plan",12,"route.pier"); Via("旅行图鉴",12);
        Via("scraps.open",12,"scrap.pier"); Via("scrap.pier",12,"scraps.pack");
        Via("scraps.pack",12,"route.pier"); Via("route.pier",12,"ticket.back");
        Via("ticket.back",12,"route.pier"); OnScreen("route.pier");
        Via("route.request",12,"request.story.0"); Via("request.story.0",12,"request.route.pier");
        Via("request.route.pier",12,"route.pier"); Picture("packing-by-clue", walkWidth, walkHeight);
        Via("远行 · 12 贝壳",12);
        Box("pace.limit").Text = "5";
        GetPrivate<HashSet<string>>("packed").Add("compass");
        Sidebar(0,0); Via("home.trip",12,"route.pier");
        Require(GetPrivate<string>("tier") == "near", "home trip landed far");
        Require(Box("pace.limit").Text == "" && GetPrivate<HashSet<string>>("packed").Count == 0, "retained limits from a different tier");
        Box("pace.limit").Text = "60";
        Sidebar(0,0); Via("home.trip",12,"route.pier");
        Require(Box("pace.limit").Text == "60", "lost same-tier draft");
        Subtab(15); Via("games.walk",14,"map.ferry"); Subtab(15);
        Via("daily",15,"back"); Via("back",15,"arcade.cargo");
        Via("arcade.cargo",15,"cargo.daily"); Via("arcade.back",15,"arcade.rod");
        Via("arcade.rod",15,"rod.daily"); Subtab(15,"daily");
        string firstQuote = "quote." + pet.Town.Stocks.First().Company.Id;
        Subtab(11); Via("成交与分红",11); Subtab(10,"看行情"); Via("看行情",11,firstQuote);
        foreach (var stock in pet.Town.Stocks)
        {
            Via("quote." + stock.Company.Id,11,"现价买入");
            Require(GetPrivate<string>("ticker") == stock.Company.Id, "wrong trade company");
            Via("全部行情",11,firstQuote);
        }
        Via("交易",11,"挂买单"); Via("挂单 0",11); Via("成交与分红",11);
        Subtab(10);
        foreach (var tab in new[] { "定存与小镇券","目标罐","收支","月结与预算","装饰赊购","每月提醒","活期" }) Via(tab,10);
        WalkMenus();
        Sidebar(0,0); Via("玩法设置",0); Via("暂停银行与证券",0,"启用银行与证券");
        Via("暂停旅行",0,"启用旅行");
        Sidebar(3,14);
        Require(!Has("area.dream") && Find<WrapPanel>("SubPages").Children.OfType<Button>().All(b => Caption(b) is not ("旅行" or "银行" or "证券所")), "paused tabs still shown");
        Via("area.week",14);
        Require(!Buttons.Any(b => Caption(b) == "看足迹" && VisibleIn(b, shell)), "paused week link");
        Sidebar(2,4); Subtab(3); Via("纪念展",3);
        Require(!Buttons.Any(b => Caption(b) == "去旅行" && VisibleIn(b, shell)), "paused exhibit link");
        Sidebar(0,0); Via("玩法设置",0); Via("切到纯陪伴",0,"恢复养成");
        Via("返回今天",0,"打开聊天"); Via("打开聊天",5); Sidebar(2,16);
        Require(Find<WrapPanel>("SubPages").Children.Count == 0 && ((ListBoxItem)Find<ListBox>("Rail").Items[3]).Visibility == Visibility.Collapsed, "life rail");
        Sidebar(0,0); Via("玩法设置",0); Via("恢复养成",0); Via("启用银行与证券",0);
        Via("启用旅行",0); Via("返回今天",0,"home.trip");
        Require(pet.Modules.Life && pet.Modules.TripsEnabled && pet.Modules.MoneyEnabled, "module restore");
        for (int i = 0; i < 5; i++) { pet.Start(pet.Book.Jobs["runner"]); Finish(); }
        pet.ConfirmFunds(pet.PreviewFunds(new PetNest.Contracts.FinanceOrder("open", 0)));
        Sidebar(3,14); Subtab(10); Via("装饰赊购",10,"去看装饰"); Via("去看装饰",3,"buy.lamp");
        Require(GetPrivate<string>("shop") == "decor" && GetPrivate<string>("payFrom") == "wallet" && pet.Town.Card.Debt == 0, "decor link used credit");
        SaveRoutes(narrow ? "dark" : "light");
        ShortcutDestinations();
        CheckHidden();
    }
}
