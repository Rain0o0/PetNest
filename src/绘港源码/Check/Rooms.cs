using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    void TestPay()
    {
        typeof(PetNest.Infrastructure.Store).GetMethod("Post",Private)!.Invoke(save,
            [new PetNest.Contracts.Receipt(Guid.NewGuid().ToString("N"),"fixture","budget","测试预算","",2000L,pet.Now.ToUnixTimeMilliseconds()),"fixture.budget",null,true]);
        typeof(PetNest.Application.Companion).GetMethod("Refresh",Private)!.Invoke(pet,["测试预算",false]);
        pet.SkipPreview(TimeSpan.FromMinutes(25));
    }

    void Salary()
    {
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                TestPay();
            }
            pet.SkipPreview(TimeSpan.FromDays(1));
        }
    }

    internal void RoomTest()
    {
        Go(0);
        Hit("home.room");
        Picture("empty");
        Hit("room.sill");
        Require(Content.Contains("花盆"), "empty slot");
        Hit("room.buddy");
        Hit("room.pat");
        Require(pet.State.Mood == 62, "mood pat");
        Salary();
        foreach (string item in new[] { "lamp", "pot", "fruit", "ball", "seed" }) pet.Pay(pet.Basket(item, 1));
        pet.Tend("plant");
        pet.Tend("water");
        pet.Start(pet.Book.Courses["code.1"]);
        Finish();
        Picture("day");
        Require(pet.State.Satiety == 74, "lesson satiety");
        Hit("care.fruit");
        Require(pet.Free("fruit") == 0 && pet.State.Satiety == 86, "fruit count");
        Hit("care.ball");
        Require(pet.Free("ball") == 1 && pet.State.Mood == 67 && !Button("care.ball").IsEnabled, "toy cooldown");
        Hit("room.lamp");
        Hit("room.hide");
        Require(!pet.Room.Items.ContainsKey("lamp") && pet.Free("lamp") == 1, "put away");
        Hit("room.put.lamp");
        Require(pet.Room.Items["lamp"] == "lamp", "replace");
        pet.NameLamp("海风吹过窗台时留下的那盏小台灯");
        Refresh();
        Hit("room.sill");
        Picture("little");
        for (int i = 0; i < 28; i++)
        {
            foreach (var g in pet.Book.Stock.Values.Where(g => g.Kind == "decor" && pet.Free(g.Id) == 0 && pet.Offers().ContainsKey(g.Id)))
                pet.Pay(pet.Basket(g.Id, 1));
            if (pet.Room.Items.Count == 7) break;
            pet.SkipPreview(TimeSpan.FromDays(1));
        }
        Require(pet.Room.Items.Count == 7, "seven placements " + string.Join(",", pet.Room.Items.Keys));
        pet.SkipPreview(TimeSpan.FromHours(3));
        Hit("room.buddy");
        Picture("cozy");
        Theme();
        Picture("cozy-dark");
        Hit("room.wall2");
        Picture("cozy-small", 650, 502);
        var left = pet.Room.Items["wall"];
        var right = pet.Room.Items["wall2"];
        Press("左右墙互换");
        Refresh();
        Require(pet.Room.Items["wall2"] == left && pet.Room.Items["wall"] == right, "swap");
        Hit("room.sill");
        Hit("room.garden");
        Require(nav.SelectedIndex == 13, "garden jump");
        Press("收获");
        Require(pet.Free("herb") == 2, "ripe herb");
        Console.WriteLine("PASS: room empty->7 placements, lamp hide/place, swap walls, ripe pot, fruit 1->0, toy retained on cooldown, no duplicate item");
    }

    internal static void Persistence(string folder)
    {
        string profile = Path.Combine(folder, "profile-" + Guid.NewGuid().ToString("N"));
        using (var first = new Screen(profile, demo: false))
        {
            first.Go(0);
            first.Hit("home.map");
            first.Hit("map.green");
            var solver = new Round(new PetNest.Harbor.Ticket("green", 0));
            while (!solver.Won)
            {
                int cell = solver.Hint().Cell;
                first.Hit("tile." + cell);
                solver.Move(cell);
            }
            first.Hit("pin");
            first.Go(1);
            first.Hit("exercise.code.1");
            first.Hit("choice.书名和作者");
        }
        string file = Path.Combine(profile, "harbor-notebook.json");
        var bytes = File.ReadAllBytes(file);
        using (var second = new Screen(profile, demo: false))
        {
            second.Go(0);
            Require(second.Find<TextBlock>("PageHint").Text.Contains("第一片叶子"), "pin not restored");
            second.Go(4);
            second.Hit("journal.album");
            second.Hit("card.green.0");
            Require(second.Content.Contains("第一片叶子"), "chapter not restored");
            second.Go(1);
            second.Hit("exercise.code.1");
            Require(second.Has("practice.again"), "answer not restored");
        }
        using (var third = new Screen(profile))
        {
            third.Go(0);
            Require(!third.Find<TextBlock>("PageHint").Text.Contains("第一片叶子"), "profile leak");
            third.Go(1);
            third.Hit("exercise.code.1");
            Require(!third.Has("practice.again"), "demo read profile");
            third.Hit("choice.书名和作者");
        }
        Require(bytes.SequenceEqual(File.ReadAllBytes(file)), "demo overwrote file");
        Console.WriteLine("PASS: isolated temporary profile, 2 panel lifetimes -> pin, postcard and correct exercise restored; demo neither reads nor writes profile");
    }

    internal void Layout()
    {
        var sizes = new[] { (916, 694), (1200, 830), (720, 480), (520, 360), (360, 218) };
        var issues = new HashSet<string>();
        int pages = 0;
        int targets = 0;
        int tiles = 0;
        int interactive = 0;
        void Verify(string label)
        {
            foreach (var (w, h) in sizes)
            {
                Arrange(w, h);
                pages++;
                var viewer = Find<ScrollViewer>("Viewer");
                if (viewer.ExtentWidth > viewer.ViewportWidth + 2) issues.Add($"{label} w={w} extent {viewer.ExtentWidth}/{viewer.ViewportWidth}");
                if (viewer.ViewportHeight <= 2) issues.Add($"{label} w={w} no vertical room");
                foreach (var b in Buttons)
                {
                    if (b.ActualWidth <= 0 || b.ActualHeight <= 0) continue;
                    var transform = b.TransformToAncestor(body);
                    var p = transform.Transform(new Point());
                    if (p.X < -1 || transform.Transform(new Point(b.ActualWidth, 0)).X > body.ActualWidth + 2)
                        issues.Add($"{label} w={w}, button={Id(b)} {b.Content} bounds={p.X:0.0}+{b.ActualWidth:0.0} > {body.ActualWidth:0.0}");
                    var clip = LayoutInformation.GetLayoutClip(b);
                    if (clip != null && (clip.Bounds.Width < b.ActualWidth - 1 || clip.Bounds.Height < b.ActualHeight - 1))
                        issues.Add($"{label} w={w} clipped={Id(b)} {b.Content} {clip.Bounds}");
                    if (b.IsEnabled && (Id(b).StartsWith("cargo.stack.") || Id(b).StartsWith("rod.pull.") || Id(b).StartsWith("lab.choice.") ||
                        Id(b).StartsWith("home.") || Id(b).StartsWith("time.") || Id(b).StartsWith("route.")))
                    {
                        Point at = transform.Transform(new Point(b.ActualWidth * .5, b.ActualHeight * .5));
                        DependencyObject? top = VisualTreeHelper.HitTest(body, at)?.VisualHit;
                        while (top is not null and not System.Windows.Controls.Button) top = VisualTreeHelper.GetParent(top);
                        if (top != b || string.IsNullOrWhiteSpace(AutomationProperties.GetName(b))) issues.Add($"{label} w={w} inaccessible {Id(b)}");
                        interactive++;
                    }
                    if (b.Content is Tile && b.IsEnabled)
                    {
                        Point xy = transform.Transform(new Point(b.ActualWidth / 2, b.ActualHeight / 2));
                        DependencyObject? target = VisualTreeHelper.HitTest(body, xy)?.VisualHit;
                        while (target != null && target is not System.Windows.Controls.Button) target = VisualTreeHelper.GetParent(target);
                        if (target != b || string.IsNullOrEmpty(AutomationProperties.GetName(b))) issues.Add($"{label} w={w} board target={Id(b)} {xy}");
                        tiles++;
                    }
                    if (VisualTreeHelper.GetParent(b) is VillageMap or InteriorMap)
                    {
                        var scene = (UIElement)VisualTreeHelper.GetParent(b);
                        foreach (double dy in new[] { b.ActualHeight * .4, b.ActualHeight - 11 })
                        {
                            var location = b.TransformToAncestor(scene).Transform(new Point(b.ActualWidth * .5, dy));
                            DependencyObject? target = VisualTreeHelper.HitTest(scene, location)?.VisualHit;
                            while (target != null && target is not System.Windows.Controls.Button) target = VisualTreeHelper.GetParent(target);
                            if (target != b || string.IsNullOrEmpty(AutomationProperties.GetName(b))) issues.Add($"{label} w={w} target={Id(b)} point={location} hit={(target == null ? "none" : Id(target))}");
                            targets++;
                        }
                    }
                }
            }
            Arrange(916, 694);
        }
        foreach (int id in new[] { 0, 4, 1, 2, 3, 12, 13, 14, 15 })
        {
            Go(id);
            Verify("page" + id);
        }
        Go(14);
        foreach (var a in Letters.Street)
        {
            Hit("map." + a.Id);
            Verify(a.Id);
            if(a.Id=="sound")Hit("ready");
            Hit("help");
            Verify(a.Id + ".help");
            Hit("back");
        }
        Hit("area.neighbours");
        Verify("residents");
        Hit("story.green");
        Verify("story");
        Hit("area.visit");
        Verify("visit");
        Go(4);
        Hit("journal.album");
        Verify("album");
        Hit("journal.book");
        Verify("book");
        Hit("practice.code.1");
        Verify("lesson");
        Hit("choice.书名和作者");
        Verify("lesson.answer");
        Go(0);
        Hit("home.room");
        Verify("room");
        Hit("room.wall2");
        Verify("room.wall");
        Go(13);
        Press("窗台花园");
        Verify("garden");
        Press("每日委托");
        Verify("commissions");
        Go(0);
        Theme();
        Verify("dark");
        Hit("home.lab");
        Verify("seminar");
        Hit("lab.topic.garden.1");
        Hit("lab.clue");
        Verify("clue");
        var topic = Labs.ByKey["garden.1"];
        var v = topic.Variant(0);
        Hit("lab.choice." + Array.IndexOf(v.Options(topic.Seed(0)), v.Answer));
        Verify("solved");
        Hit("lab.back");
        Go(0);
        Hit("home.trip");
        Verify("journey");
        Hit("pace.slow");
        Hit("route.pier");
        Verify("ticket");
        Hit("ticket.back");
        Hit("scraps.open");
        Verify("scrapbook");
        Hit("scrap.pier");
        Verify("clippings");
        Go(0);
        Hit("home.rod");
        Verify("fishing");
        Hit("rod.depth.0");
        Verify("cast");
        foreach (int move in CastPath(PierRod.Species[0])) Hit("rod.pull." + move);
        Verify("catch");
        Hit("arcade.back");
        Hit("arcade.cargo");
        Hit("cargo.stack.0");
        Verify("cargo");
        Hit("cargo.hint");
        Verify("cargo.hint");
        Hit("arcade.back");
        Require(pet.Current == null && pet.Trip == null && pet.State.Minor == 0 && pet.State.Energy == 80, "new home action spent resources");
        Go(12);
        Hit("pace.light");
        Hit("route.park");
        Hit("ticket.go");
        Verify("travelling");
        Press("快进至下一站");
        Refresh();
        Verify("travel-letter");
        Press("快进至到家");
        Refresh();
        Press("信箱");
        Verify("mailbox");
        Press("旅行图鉴");
        Verify("collections");
        Hit("album.park");
        Verify("visited");
        Hit("scraps.pin");
        Verify("new-window");
        Go(15);
        foreach (string kind in PetNest.Domain.Arcade.Games.Keys)
        {
            Hit("timed." + kind);
            Refresh();
            Verify("timed." + kind);
            for (int i = 0; i < 20 && pet.Game is { } game; i++)
            {
                int slot = kind == "puzzle" ? game.Selected >= 0 ? Array.IndexOf(game.Tiles, game.Selected) :
                    Enumerable.Range(0, 9).First(n => game.Tiles[n] != n) : Array.IndexOf(game.Tiles, game.Path[game.Progress]);
                Hit("time." + slot);
            }
            Refresh();
            Require(pet.Game == null, "timed game did not end");
        }
        Go(0);
        pet.Care(22);
        Refresh();
        Verify("hungry");
        Tap("guide.open");
        Verify("guide");
        Picture("hungry-small", 520, 360);
        Tap("guide.open");
        foreach (string issue in issues) Console.WriteLine(issue);
        Console.WriteLine($"WPF layout checks={pages}, map and room hit tests={targets}, board hit tests={tiles}, new controls={interactive}, overflow/clip/target issues={issues.Count}");
        Require(issues.Count == 0 && targets >= 140 && tiles > 100 && interactive > 100, "layout");
    }

    internal void Paths()
    {
        var rail = Find<ListBox>("Rail");
        void Select(int group, int page, string marker)
        {
            rail.SelectedIndex = group;
            Arrange(916, 694);
            Require(nav.SelectedIndex == page && Has(marker), "side navigation " + group);
        }
        Select(2, 4, "goal.go");
        Select(3, 14, "map.ferry");
        Click(Find<WrapPanel>("SubPages").Children.OfType<System.Windows.Controls.Button>().Single(b => b.Content as string == "旅行"));
        Arrange(916, 694);
        Require(nav.SelectedIndex == 12, "trip tab");
        int routes = 0;
        foreach (string tier in new[] { "散步", "半日游", "远行" })
        {
            Click(Buttons.Single(b => b.Content is string label && label.StartsWith(tier + " · ")));
            Arrange(916, 694);
            routes += Buttons.Count(b => Id(b).StartsWith("route.") && pet.Book.Routes.ContainsKey(Id(b)[6..]));
        }
        Require(routes == 12 && pet.Trip == null, "route count " + routes);
        Select(0, 0, "home.map");
        Console.WriteLine("PASS: rail to diary, town, 12 route previews across three tiers without departure, home");
        foreach (var (goal, stage, page, marker) in new[]
        {
            ("lamp", "class", 1, "start.code.1"), ("lamp", "work", 2, "start.archive"), ("lamp", "lamp", 3, "buy.lamp"),
            ("pot", "planter", 3, "buy.pot"), ("pot", "seed", 13, ""), ("pot", "herb", 13, ""),
            ("food", "cook", 1, "start.cook.1"), ("food", "rice", 3, "buy.rice"), ("food", "riceball", 13, "craft.riceball")
        })
        {
            Go(4);
            Hit("goal." + goal);
            if (stage is "seed" or "cook") Picture("path-" + goal);
            Hit("step." + stage);
            Require(nav.SelectedIndex == page && (marker.Length == 0 ? Content.Contains("花盆") : Has(marker)), "path " + stage);
            Require(pet.Current == null && pet.State.Minor == 0 && !pet.State.Inventory.Any(), "unexpected cost " + stage);
        }
        Go(3);
        Press("全部");
        var scroller = Find<ScrollViewer>("Viewer");
        var bar = All<ScrollBar>(scroller).Single(b => b.Orientation == Orientation.Vertical && b.ActualWidth > 1);
        var track = All<Track>(bar).Single();
        Require(bar.Maximum > 0 && track.Thumb != null && track.IncreaseRepeatButton != null, "scroll thumb");
        scroller.ScrollToEnd();
        Arrange(916, 694);
        Require(scroller.VerticalOffset > 0 && Math.Abs(bar.Value - bar.Maximum) < 1, "scroll end");
        scroller.ScrollToTop();
        Arrange(916, 694);
        Require(scroller.VerticalOffset == 0 && bar.Value == 0, "scroll reset");
        Go(0);
        Press("上第一课 · 10 分钟");
        Require(pet.Current?.Plan.Id == "code.1", "home lesson");
        Finish();
        Press("图书编目 · 25 分钟");
        Require(pet.Current?.Plan.Id == "archive", "home job");
        Finish();
        Require(pet.State.Minor == 2400, "home salary");
        Go(4);
        Hit("goal.lamp");
        Hit("step.lamp");
        pet.Pay(pet.Basket("lamp", 1));
        Go(4);
        Hit("step.lamp");
        Require(Has("room.hide"), "lamp not in room");
        Go(0);
        Hit("home.map");
        Hit("area.neighbours");
        Hit("story.library");
        Press("答应帮忙");
        Refresh();
        Hit("story.advance");
        Refresh();
        Hit("story.advance");
        Refresh();
        Hit("story.advance");
        Refresh();
        Hit("story.back");
        Require(Button("story.library").Content as string == "读回信", "finished status");
        Console.WriteLine("PASS: 9 clickable growth steps without automatic charges, scroll bounds, home start -> work -> lamp -> room and letter");
    }
}
