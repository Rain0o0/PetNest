using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Harbor;
using Ticket = PetNest.Harbor.Ticket;
using Practice = PetNest.Harbor.Practice;
using PetNest.Application;
using PetNest.Desktop;

namespace Harbor.Check;

internal sealed partial class Screen
{
    IEnumerable<Button> Buttons => All<Button>(body).Where(b => b.Visibility == Visibility.Visible);
    string Content => string.Join("\n", All<TextBlock>(body).Where(t => t.Visibility == Visibility.Visible).Select(x => x.Text));
    string Status => Find<TextBlock>("Tip").Text;
    static string Id(DependencyObject d) => AutomationProperties.GetAutomationId(d);
    bool Has(string id) => Buttons.Any(b => Id(b) == id);
    Button Button(string id, bool caption = false) => Buttons.FirstOrDefault(b => caption ? b.Content as string == id : Id(b) == id)
        ?? throw new Exception($"page {nav.SelectedIndex}: missing {id}; {Status}; controls: " +
            string.Join(" ", Buttons.Take(35).Select(b => Id(b) + "=" + b.Content)));
    void Click(Button button)
    {
        Require(button.IsEnabled && button.IsHitTestVisible, "disabled: " + button.Content);
        button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        CheckHidden();
    }
    void Hit(string id, bool caption = false)
    {
        Arrange(916, 694);
        Click(Button(id, caption));
        Arrange(916, 694);
    }
    void Press(string text) => Hit(text, true);
    void Theme()
    {
        Click(Find<Button>("ThemeSwitch"));
        Arrange(916, 694);
    }

    public void Compare()
    {
        foreach (int page in new[] { 0, 4, 1, 2, 3, 12, 13, 14, 15 })
        {
            Go(page);
            Arrange(916, 694);
            var markers = Buttons.Where(x =>
                Id(x) is "pat" or "home.map" or "journal.album" or "journal.book" or "daily" or "goal.go" or "map.ferry" or "map.green"
                || Id(x).StartsWith("exercise.") || Id(x).StartsWith("route.") || Id(x).StartsWith("craft.") || Id(x).StartsWith("buy."));
            string summary = page switch
            {
                0 => $"pet={Has("pat")} walk={Has("home.map")}",
                4 => $"album={Has("journal.album")} exercises={Has("journal.book")} goal={Has("goal.go")}",
                14 => $"places={Buttons.Count(x => Id(x).StartsWith("map.") && x.Content.ToString()!.Contains("/3"))}",
                15 => $"daily={Has("daily")} timed={Buttons.Count(b => Id(b).StartsWith("timed."))}",
                _ => "enhanced=" + markers.Count()
            };
            Console.WriteLine($"page={page} {summary}");
            if (page is 0 or 4 or 14) Picture("compare-" + page);
        }
        Go(0);
        Arrange(916, 694);
        int before = pet.State.Mood;
        if (Has("pat")) { Hit("pat"); Hit("pat"); }
        Console.WriteLine($"pat-twice mood={before}->{pet.State.Mood} practice-files={Directory.GetFiles(folder, "harbor-notebook*").Length}");
    }

    public void Playthrough()
    {
        Go(0);
        Picture("home");
        Go(4);
        Hit("journal.album");
        Require(Button("card.green.0").IsEnabled && !Button("card.green.1").IsEnabled, "unearned chapters");
        Picture("album-empty");
        Go(0);
        Hit("pat");
        Require(pet.State.Mood == 62, "real pat");
        Hit("pat");
        Require(pet.State.Mood == 62, "pat cooldown");
        Hit("home.map");
        Require(Has("map.ferry"), "map from home");
        Picture("town");
        Picture("town-small", 580, 412);
        Theme();
        Picture("town-dark");
        Theme();
        int moves = 0;
        foreach (var address in Letters.Street)
        {
            Hit("map." + address.Id);
            for (int level = 0; level < 3; level++)
            {
                var ticket = new Ticket(address.Id, level);
                var solver = new Round(ticket);
                string name = "game-" + ticket.Key;
                Require(Content.Contains(ticket.Story.Title), "no task " + ticket.Key);
                if (level == 0) { Picture(name); Picture(name + "-small", 690, 540); }
                if (address.Id == "tower" && level == 2) { Theme(); Picture(name + "-dark"); Theme(); }
                if (address.Id == "ferry" && level == 0)
                {
                    Hit("help");
                    Require(Content.Contains("第 1 行"), "track hint");
                    Hit("tile.0");
                    Require(Button("undo").IsEnabled, "undo enabled");
                    Hit("undo");
                    Require(!Button("undo").IsEnabled, "rewound");
                    Hit("tile.0");
                    Hit("back");
                    Hit("map.resume");
                    Require(Button("undo").IsEnabled, "resumed draft");
                    Hit("reset");
                    Require(!Button("undo").IsEnabled, "reset");
                }
                while (!solver.Won)
                {
                    var guess = solver.Hint();
                    Require(solver.Move(guess.Cell), "illegal step");
                    Hit(guess.Cell == -1 ? "ready" : "tile." + guess.Cell);
                    moves++;
                    if (solver.Moves == 2 && level == 0) Picture(name + "-two");
                }
                Require(Has("pin") && Content.Contains(ticket.Story.Answer), "no card " + ticket.Key);
                if (level == 0) Picture("reward-" + address.Id);
                if (level == 2) { Hit("pin"); Hit("back"); }
                else Hit("next");
            }
            Require(Button("map." + address.Id).Content.ToString()!.Contains("3/3"), "bad count " + address.Id);
        }
        Picture("town-done");
        Require(Content.Contains("十八张"), "no finale");
        Hit("album");
        Picture("album");
        Picture("album-narrow", 600, 500);
        Theme();
        Picture("album-dark");
        Theme();
        Hit("card.green.1");
        Require(Content.Contains(Ticket.Album.ElementAt(4).Story.Answer), "not an earned card");
        Hit("pin");
        Hit("see.home");
        Require(Find<TextBlock>("PageHint").Text.Contains("空出来的窗格"), "pin not shown");
        Picture("home-pinned");
        Hit("home.room");
        Picture("pinned-room");
        Go(0);
        Theme();
        Picture("home-dark");
        Theme();
        Go(15);
        Hit("daily");
        var daily = new Round(Ticket.Daily(pet.Community.Day));
        while (!daily.Won)
        {
            int i = daily.Hint().Cell;
            Require(daily.Move(i), "daily");
            Hit(i == -1 ? "ready" : "tile." + i);
        }
        Require(Content.Contains("今天最好"), "daily score");
        Hit("back");
        Require(Content.Contains("今天最好"), "lost best");
        pet.SkipPreview(TimeSpan.FromDays(1));
        Refresh();
        Arrange(916, 694);
        Require(!Content.Contains("今天最好"), "did not roll over");
        Require(!File.Exists(Path.Combine(folder, "harbor-notebook.json")) && pet.State.Minor == 0 && pet.Current == null, "demo side effect");
        Console.WriteLine($"PASS: 6 map pins, 18 postcard chapters ({moves} UI moves), hints, undo/reset/resume, pin, gallery, daily rollover; two pats 60->62->62; coins unchanged");
    }

    public void School()
    {
        Go(4);
        Picture("diary");
        Hit("goal.go");
        Picture("practice");
        Hit("choice.只写书名");
        Require(Content.Contains(Practice.Cases["code.1"].Clue), "wrong answer clue");
        Picture("retry");
        Hit("choice.书名和作者");
        Require(Content.Contains(Practice.Cases["code.1"].Result), "no response");
        Picture("right");
        Hit("practice.again");
        Hit("choice.书名和作者");
        Hit("practice.book");
        Picture("exercises");
        Require(pet.State.Skills.Count == 0 && pet.Current == null, "practice added skill");
        var data = pet.Book.Courses.Values.Concat(pet.Book.Jobs.Values).ToArray();
        Require(Practice.Cases.Count == data.Length && data.Length == 150, "incomplete scenarios");
        foreach (var plan in data)
        {
            if (plan.Kind == "job") Hit("quiz.jobs"); else Hit("quiz.courses");
            Hit("practice." + plan.Id);
            var quiz = Practice.Cases[plan.Id];
            Require(quiz.Choices(plan.Id).Distinct().Count() == 3 && Content.Contains(quiz.Scene), "question " + plan.Id);
            if (Has("practice.again")) Hit("practice.again");
            Hit("choice." + quiz.Third);
            Require(Content.Contains(quiz.Clue), "feedback " + plan.Id);
            if (plan.Kind == "lesson") Require(Content.Contains(CourseNotes.ById[plan.Id].Objective) &&
                !Content.Contains(CourseNotes.ById[plan.Id].Application), "objective or solution shown early " + plan.Id);
            Hit("choice." + quiz.Answer);
            Require(Content.Contains(quiz.Result), "solution " + plan.Id);
            if (plan.Kind == "lesson") Require(ReadLabel("concept." + plan.Id).Text == CourseNotes.ById[plan.Id].Application, "worked example " + plan.Id);
            if (plan.Id == "archive") { Picture("job"); Picture("job-narrow", 550, 410); }
            Hit("practice.book");
        }
        Require(Content.Contains("54 / 54") && Content.Contains("96 / 96"), "progress " + Content[..Math.Min(100, Content.Length)]);
        Require(pet.Current == null && pet.State.Minor == 0 && pet.State.Energy == 80 && pet.State.Skills.Count == 0, "exercise changed currency or training");
        Hit("journal.recent");
        Hit("goal.go");
        Hit("start.code.1");
        Require(pet.Current?.Plan.Id == "code.1", "could not start class");
        Go(0);
        Picture("in-class");
        Hit("home.exercise");
        Require(Has("practice.again"), "in-class review");
        Require(Button("start.code.1").Content as string == "排队复习", "lesson queue unavailable");
        Finish();
        Go(4);
        Require(pet.State.Skills["code"] == 1 && Content.Contains("去书店帮砚编目"), "no job unlocked");
        Hit("goal.go");
        Hit("start.archive");
        Finish();
        Require(pet.State.Minor == 2400, "wrong wages");
        Go(4);
        Picture("progress");
        Hit("goal.go");
        Require(Has("buy.lamp"), "shop link");
        pet.Pay(pet.Basket("lamp", 1));
        Go(4);
        Require(Content.Contains("书桌边有了一盏灯") && pet.State.Minor == 400, "missing lamp");
        Hit("goal.go");
        Require(Content.Contains("书签"), "no library story");
        int tie = pet.Community.Ties.GetValueOrDefault("library");
        Press("答应帮忙");
        for (int i = 0; i < 3; i++)
        {
            Refresh();
            Arrange(916, 694);
            var entry = pet.Neighbourhood().Single(r => r.Person.Id == "library");
            Require(entry.Stage == i && entry.Ready && Has("story.advance"), $"library stage {entry.Stage} ready {entry.Ready}");
            Hit("story.advance");
        }
        Refresh();
        Picture("story-finished");
        var completed = pet.Neighbourhood().Single(r => r.Person.Id == "library");
        Require(completed.Status == "done" && Content.Contains(completed.Person.Letter) && !Has("story.advance"), "missing letter");
        int newTie = pet.Community.Ties.GetValueOrDefault("library");
        Require(newTie > tie, "no relationship");
        Console.WriteLine($"PASS: 96 lessons + 54 jobs all wrong/right cases, free replay, zero practice wages, code.1 -> job archive -> +24 -> lamp -> 4 shells -> library 3 stages, letter and tie {tie}->{newTie}");
    }

    void Finish()
    {
        Require(pet.Current != null, "nothing to finish");
        pet.SkipPreview(TimeSpan.FromMilliseconds(pet.Current!.Plan.Duration + 1000));
        Refresh();
        Arrange(916, 694);
        Require(pet.Current == null, "still running");
    }

    public void Living()
    {
        Go(14);
        Hit("area.neighbours");
        Picture("people");
        foreach (var a in Letters.Street)
        {
            Hit("story." + a.Id);
            Require(Content.Contains(a.Greeting), "no greeting " + a.Id);
            if (a.Id == "ferry") Picture("story");
            Press("答应帮忙");
            Refresh();
            Arrange(916, 694);
            Require(pet.Neighbourhood().Single(x => x.Person.Id == a.Id).Status == "active", "accept " + a.Id);
            if (a.Id == "kitchen")
            {
                Hit("story.advance");
                Refresh();
                Require(pet.Neighbourhood().Single(x => x.Person.Id == a.Id).Stage == 1, "advance");
                Picture("story-next");
            }
            Press("晚点再做");
            Refresh();
            Hit("story.back");
        }
        Hit("area.visit");
        Picture("guest");
        Press("请进来坐");
        Refresh();
        Require(pet.Community.Response == 1, "visit did not count");
        Go(13);
        Picture("make");
        Press("窗台花园");
        Picture("pot");
        pet.Start(pet.Book.Focus);
        Finish();
        Require(pet.State.Minor == 0, "focus no income");
        TestPay();
        Require(pet.State.Minor == 2000, "shop budget");
        pet.Pay(pet.Basket("pot", 1));
        pet.Pay(pet.Basket("seed", 1));
        Refresh();
        Press("播种");
        Refresh();
        Press("浇水");
        Refresh();
        Require(pet.Garden is { Watered: true }, "garden");
        Picture("plant");
        Press("快进至成熟");
        Picture("harvest");
        Press("收获");
        Refresh();
        Require(pet.Free("herb") == 2, "harvest");
        Press("每日委托");
        Hit("order.postcard");
        Require(Has("craft.postcard"), "recipe link");
        pet.Start(pet.Book.Courses["cook.1"]);
        Finish();
        Hit("craft.riceball");
        Require(Has("shopping.return") && Content.Contains("还缺 米袋"), "shopping list");
        Picture("shopping");
        pet.Start(pet.Book.Jobs["runner"]);
        Finish();
        var qty = All<TextBox>(body).Single(q => Id(q) == "quantity.rice");
        long money = pet.State.Minor;
        foreach (string bad in new[] { "0", "", "-1", "99", "aa" })
        {
            qty.Text = bad;
            Require(!Button("buy.rice").IsEnabled, "quantity accepted " + bad);
        }
        qty.Text = "2";
        string sum = Rules.Money(pet.Offers()["rice"] * 2);
        Require(Button("buy.rice").Content as string == $"购买 · {sum} 贝壳" && Button("buy.rice").IsEnabled && pet.State.Minor == money, "quantity cost");
        qty.Text = "1";
        pet.Pay(pet.Basket("rice", 1));
        Refresh();
        Hit("shopping.return");
        Hit("craft.riceball");
        Finish();
        Require(pet.Free("riceball") == 1 && pet.Free("herb") == 1, "riceball");
        Go(4);
        Hit("goal.food");
        Require(Content.Contains("饭团捏好了"), "milestone");
        Go(12);
        Picture("route");
        Hit("pick.edit");
        Hit("skip.pier");
        Require(GetPrivate<HashSet<string>>("exclusions").Contains("pier"), "exclusions");
        pet.Depart(pet.Prepare(new Pack("near", "pier", [], null, 0, null)));
        Refresh();
        Picture("walking");
        Go(0);
        Picture("travel-home");
        Require(!Has("pat"), "pat during trip");
        Hit("home.room");
        Require(!Has("room.pat"), "room during trip");
        Picture("travel-room");
        Go(12);
        Press("快进至到家");
        Refresh();
        Require(pet.Trip == null && pet.Album().Any(a => a.Route == "pier"), "travel");
        Go(15);
        Hit("timed.palette");
        Refresh();
        Picture("timed");
        Require(pet.Game != null, "original arcade");
        Finish();
        pet.ChangeModules(new PlayOptions { Life = false });
        Go(0);
        Arrange(916, 694);
        Require(!Has("pat") && !Has("home.map") && !Has("home.trip") && !Has("home.lab"), "companion leaked");
        Picture("quiet");
        pet.ChangeModules(new PlayOptions { Life = true, Travel = false, Finance = false });
        Go(0);
        Arrange(916, 694);
        Require(!Has("home.trip") && Has("home.cargo") && Has("home.rod"), "travel off shortcut");
        Hit("home.cargo");
        Require(Has("cargo.stack.1") && pet.Trip == null, "alternate game entrance");
        Hit("arcade.back");
        Go(14);
        Arrange(916, 694);
        Require(!Has("area.dream") && !All<Button>(Find<WrapPanel>("SubPages")).Any(b => b.Content as string is "旅行" or "银行" or "证券所"), "modules");
        Console.WriteLine("PASS: all residents accept/pause, story advance, guest, garden seed/water/harvest, live quantity and budget guards, exact materials -> riceball, pier walk (no pat), original arcade, life/trip/finance gates");
    }

    T GetPrivate<T>(string key) => (T)typeof(Studio).GetField(key, Private)!.GetValue(panel)!;
}
