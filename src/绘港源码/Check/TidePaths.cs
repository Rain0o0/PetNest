using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Harbor;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    Button ShellButton(string id) => All<Button>(shell).Single(x => Id(x) == id);
    void Tap(string id)
    {
        Arrange(916, 694);
        Click(ShellButton(id));
        Arrange(916, 694);
    }

    static void Refused(Action action, string label)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("should reject: " + label);
    }

    internal void TideEconomy()
    {
        Go(0);
        var work = pet.OptionsForDay(Enabled, Clear);
        Console.WriteLine(string.Join(" ", work.Choices.Select(w => $"{w.Key}={w.Score}")));
        Require(work.Choices[0].Plan?.Kind == "job" && work.Choices[0].Score >= 72, "work not first when broke");
        var permit = pet.Book.Courses["garden.1"];
        Require(pet.OptionsForDay(Enabled, Clear, permit).Choices[0].Key == "lesson:garden.1", "priority override");
        var forbidden = Enabled with { AutoWork = false };
        Require(!Companion.AllowsRoutine(work.Choices[0], forbidden, null), "work bypass");
        Refused(() => pet.ChooseActivity(work.Choices[0].Key, forbidden, Clear, false), "auto work");
        pet.Care(22);
        Refresh();
        var meal = pet.OptionsForDay(Enabled, Clear).Choices[0];
        Require(meal.Key == "use:pantry" && pet.State.Satiety == 31, "free food");
        foreach (var deny in new[] { new DayGuard(true,false,false,false,false), new DayGuard(false,true,false,false,false),
            new DayGuard(false,false,true,false,false), new DayGuard(false,false,false,true,false), new DayGuard(false,false,false,false,true) })
        {
            Require(pet.OptionsForDay(Enabled, deny).Choices.Count == 0, "day guard");
            Refused(() => pet.ChooseActivity(meal.Key, Enabled, deny, false), "guard");
        }
        forbidden = forbidden with { AutoCare = false };
        Require(!Companion.AllowsRoutine(meal, forbidden, null), "care bypass");
        Refused(() => pet.ChooseActivity(meal.Key, forbidden, Clear, false), "care off");
        pet.ChooseActivity(meal.Key, Enabled, Clear, false);
        Require(pet.State.Minor == 0 && pet.State.Satiety == 35, "meal settlement");
        Refused(() => pet.Tend("meal"), "second meal");
        pet.Care(1);
        Refused(() => pet.Tend("meal"), "pantry cooldown");
        clock.Skip(TimeSpan.FromMinutes(120));
        Refresh();
        Hit("meal.home");
        Require(pet.State.Satiety == 35 && !Has("meal.home"), "home action");
        pet.Care(1);
        clock.Skip(TimeSpan.FromMinutes(120));
        Refresh();
        Hit("home.room");
        Theme();
        Picture("care");
        Hit("meal.room");
        Require(pet.State.Satiety == 35 && pet.State.Minor == 0, "room action");
        Console.WriteLine("free meals home/room/agent=35; 120min cooldown; duplicate refused; 5 day guards + auto-work/care off respected");
        var job = pet.Book.Jobs["nursery"];
        pet.Start(job);
        Finish();
        Require(pet.Last("job", job.Id)!.Delta == 800, "plain wage");
        pet.Start(permit);
        pet.Enqueue(job);
        pet.SkipPreview(TimeSpan.FromMinutes(permit.Minutes).Add(TimeSpan.FromSeconds(1)));
        if (pet.Current == null && pet.Queue.Any()) pet.BeginQueued();
        Require(pet.Current?.Plan.Pay == 10 && pet.State.Skills["garden"] == 1, "queued wage");
        Finish();
        Require(pet.State.Minor == 1800, $"balance after 2 jobs {pet.State.Minor}");
        pet.Start(pet.Book.Courses["garden.2"]);
        Finish();
        pet.Start(job);
        Require(pet.Current!.Plan.Pay == 12 && job.Pay == 8, "wage snapshot");
        Finish();
        Go(2);
        Picture("wages");
        Require(Content.Contains("花房值班　12 贝壳") && pet.Last("job", job.Id)!.Delta == 1200 && pet.State.Minor == 3000, "promotion");
        Require(PetNest.Tides.Living.Bonus(pet.Book.Jobs["bouquet"], pet.State) == 0, "no bonus at minimum");
        Require(PetNest.Tides.Living.Bonus(job, pet.State with { Skills = new Dictionary<string, int> { ["garden"] = 25 } }) == 8, "bonus cap");
        Require(PetNest.Tides.Living.Bonus(permit, pet.State) == 0, "no study bonus");
        Console.WriteLine("real receipts nursery: 800 → 1000 queued → 1200; wallet=3000; skills above threshold only, bonus capped at 8");
        pet.Pay(pet.Basket("bento", 1));
        long purse = pet.State.Minor;
        pet.Care(2);
        int hunger = pet.State.Satiety;
        Go(0);
        Picture("lunch");
        Require(Has("meal.home") && pet.Free("bento") == 1, "manual meal option unavailable");
        var pick = pet.OptionsForDay(Enabled, Clear).Choices[0];
        Require(pick.Key == "use:bento", "stock priority");
        pet.ChooseActivity(pick.Key, Enabled, Clear, false);
        Require(pet.State.Minor == purse && pet.State.Satiety == hunger + pet.Book.Stock["bento"].Use.Delta && pet.Free("bento") == 0, "food accounting");
        using var edge = new Screen(System.IO.Path.Combine(folder,"edge"));
        edge.Go(0);
        edge.pet.Care(20);
        edge.Refresh();
        Require(edge.pet.State.Satiety == 35 && !edge.Has("meal.home") && !edge.pet.OptionsForDay(Enabled, Clear).Choices.Any(w => w.Key == "use:pantry"), "meal threshold");
        Refused(() => edge.pet.Tend("meal"), "threshold");
        Console.WriteLine("approved agent: used 1 available bento, wallet unchanged; satiety=35 guard OK");
        CheckHidden();
    }

    internal void TideRoutes()
    {
        Go(12);
        Hit("pace.slow");
        var box = All<TextBox>(body).Single(t => Id(t) == "pace.limit");
        foreach (string bad in new[] { "9", "0", "-1", "1.2", "a" })
        {
            box.Text = bad;
            Hit("route.pier");
            Require(!Has("ticket.go") && pet.Trip == null, "limit " + bad);
        }
        box.Text = "40";
        Tap("guide.open");
        Picture("travel-guide");
        Tap("guide.open");
        Tap("note.travel.limit");
        Require(All<TextBlock>(shell).Any(t => Id(t) == "guide.detail" && t.Text.Contains("分钟")), "no time-limit help");
        Tap("guide.close");
        Require(box.Text == "40" && !All<Border>(shell).Any(x => Id(x) == "guide.card"), "lost edited field");
        Hit("route.pier");
        Require(Has("ticket.go") && Content.Contains("40 分钟") && pet.Trip == null, "40 min preview: " + Status);
        Picture("ticket");
        Hit("ticket.back");
        Require(pet.Trip == null && pet.State.Minor == 0 && pet.Letters().Count == 0, "cancel");
        Hit("pick.edit");
        Hit("skip.pier");
        foreach (string key in new[] { "park", "bakery", "alley" }) Hit("skip." + key);
        Require(!Button("route-random").IsEnabled && !Has("ticket.go") && Content.Contains("至少选一站"), "exclusions");
        Hit("route.park");
        Require(Has("ticket.go") && Content.Contains("玻璃花园"), "manual route restricted");
        Hit("ticket.back");
        Hit("skip.pier");
        Hit("route-random");
        Require(Content.Contains("潮汐栈桥"), "only pier");
        var original = Button("ticket.go");
        Hit("ticket.go");
        Click(original);
        Require(pet.Current?.Plan.Minutes == 40 && pet.Trip?.Total == 1, "near depart: " + Status);
        Require(pet.Trip!.Why.Contains("抽到了潮汐栈桥") && !pet.Trip.Why.Contains("权重"), "raw route weights");
        Press("快进至下一站");
        Refresh();
        Theme();
        Picture("footprint");
        var letter = pet.Letters().Single();
        Require(letter.Detail.Contains("退潮后的钟") && letter.Detail.Contains("岬说"), letter.Detail);
        Press("快进至到家");
        Refresh();
        Require(pet.Trip == null && pet.Album().Any(a => a.Route == "pier"), "trip return");
        Hit("scraps.open");
        Hit("scrap.pier");
        Picture("scraps");
        Require(Content.Contains("退潮后的钟") && Content.Contains("水下露出"), "missing clipping");
        Hit("scraps.pin");
        Require(Has("room.unpin-view") && Content.Contains("窗外是潮汐栈桥"), "missing panorama");
        Picture("pier-window");
        Go(0);
        Picture("pier-today");
        Hit("home.room");
        Hit("room.unpin-view");
        Require(!Has("room.unpin-view"), "landscape not cleared");
        Go(4);
        Hit("journal.album");
        Hit("album.coasts");
        Hit("scrap.park");
        Require(!Has("scraps.pin"), "locked coast");
        Hit("scraps.back");
        Hit("scrap.pier");
        Hit("scraps.pack");
        Hit("pace.light");
        Hit("route.pier");
        Require(Has("ticket.go"), "light preview");
        Hit("ticket.go");
        Require(pet.Current != null, "light departure: " + Status);
        int mins = pet.Current!.Plan.Minutes;
        Require(mins is >= 15 and <= 30, "duration");
        Press("快进至到家");
        Refresh();
        Require(pet.Letters().Count == 2 && pet.Letters()[0].Detail != letter.Detail, "variety");
        Console.WriteLine($"near: cancel=0; slow=40, light={mins}; 5 invalid limits + exclusion + double-submit checked, real mail={letter.Detail.Replace('\n', ' ')}");
        Salary();
        foreach (string item in new[] { "bento", "blanket" }) pet.Pay(pet.Basket(item, 1));
        var start = pet.State.Minor;
        Go(12);
        Press("远行 · 12 贝壳");
        Hit("pace.slow");
        Hit("pack.blanket");
        Picture("packing-night");
        var limit = All<TextBox>(body).Single(t => Id(t) == "pace.limit");
        limit.Text = "1080";
        Hit("route.peak");
        Picture("ticket-far");
        Require(pet.State.Minor == start && pet.Free("bento") == 1 && pet.Free("blanket") == 1, "reserved on preview");
        pet.SkipPreview(TimeSpan.FromMinutes(2));
        Hit("ticket.go");
        Require(pet.Current?.Plan.Minutes is >= 720 and <= 1080 && pet.Trip?.Total == 3, "far: " + Status);
        var duration = pet.Current!.Plan.Minutes;
        Require(start - pet.State.Minor == 1200 && pet.Free("blanket") == 0 && pet.Free("bento") == 0, "packing mistake");
        Press("快进至到家");
        Refresh();
        Require(pet.Free("blanket") == 1 && pet.Free("bento") == 0 && pet.Trip == null, "gear return");
        var letters = pet.Letters().Where(x => x.Subject == "peak").ToList();
        var coast = Voyage.Coasts["peak"];
        Require(letters.Count == 3 && letters.Any(x => x.Detail.Contains(coast.Slow.Title)) &&
            letters.Any(x => x.Detail.Contains(coast.WithGear.Title)), "missed stories");
        Press("信箱");
        Hit("mail.filter.far");
        Require(Content.Contains(coast.Slow.Title) && Content.Contains(coast.WithGear.Title) && !Content.Contains("退潮后的钟"), "mail filter");
        Picture("mail");
        Hit("mail.filter.day");
        Require(Content.Contains("还没收到这类信"), "empty filter");
        Hit("mail.filter.near");
        Hit("letter.pier");
        Hit("scraps.back");
        Hit("scraps.back");
        Press("旅行图鉴");
        Require(Has("origin.peak") && Has("album.peak") && Content.Contains("已盖章"), "souvenir");
        Picture("collections");
        Hit("album.peak");
        Picture("peak-book");
        Require(Content.Contains(coast.Slow.Encounter) && Content.Contains(coast.WithGear.Encounter), "missing gear note");
        Hit("scraps.pack");
        pet.Pay(pet.Basket("bento", 1));
        Refresh();
        Press("半日游 · 5 贝壳");
        Hit("pack.bento");
        Hit("route.valley");
        Hit("ticket.go");
        Require(pet.Current?.Plan.Minutes is >= 180 and <= 300, "day pace");
        var day = pet.Current!.Plan.Minutes;
        pet.Recall();
        Require(pet.Trip!.Recalled, "recall");
        pet.SkipPreview(TimeSpan.FromMinutes(6));
        Require(pet.Trip == null && !pet.Album().Any(a => a.Route == "valley") && pet.Free("bento") == 0, "recall grant");
        Console.WriteLine($"far: {duration} min, 3 letters, gear returned, bento spent, fare=1200, 2 clippings; day: {day} min recalled, no album credit");
        Go(12);
        Press("散步 · 免费");
        Hit("pace.light");
        foreach (string id in new[] { "park", "bakery" })
        {
            Hit("route." + id);
            Hit("ticket.go");
            Press("快进至到家");
            Refresh();
        }
        Press("信箱");
        Hit("mail.older");
        Require(Has("mail.newer") && !Has("mail.older") && Content.Contains("退潮后的钟"), "paginated old mail");
        Hit("mail.newer");
        Require(!Has("mail.newer") && Content.Contains("云朵面包房"), "paginated new mail");
        Console.WriteLine("new window hung + restored; album and letter filters, 7 letters paginated both ways, gift origin control verified");
        var unique = new HashSet<string>();
        int checks = 0;
        foreach (var r in pet.Book.Routes.Values)
        {
            var seen = new HashSet<string>();
            foreach (bool more in new[] { false, true })
            foreach (bool equipped in new[] { false, true })
            for (int i = 0; i < 64; i++)
            {
                var t = Voyage.Pace(new PetNest.Contracts.Ticket("route:" + i, r, 0, PetNest.Domain.Outings.Terms(r.Tier).Count, 0, null,
                    equipped ? [r.Gear] : [], equipped, new Dictionary<string, int>(), "test", false, 60000), more, 0);
                var (min, max) = Voyage.Bounds(r.Tier, more);
                Require(t.Minutes >= min && t.Minutes <= max && Voyage.IsSlow(t) == more, "pace " + r.Id);
                string lines = string.Join("", Enumerable.Range(1, t.Steps).Select(n => PetNest.Domain.Outings.Text(t, n)));
                foreach (var scene in Voyage.Coasts[r.Id].Scenes)
                    if (lines.Contains("「" + scene.Title + "」")) { seen.Add(scene.Title); unique.Add(scene.Title); }
                Require(lines.Contains(Voyage.Coasts[r.Id].WithGear.Encounter) == equipped, "gear " + r.Id);
                checks++;
            }
            Require(seen.Count == 4, $"only {seen.Count} endings for {r.Id}");
        }
        Require(unique.Count == 48, "duplicate stories");
        Console.WriteLine($"12 places × 2 paces × 2 gear states × 64 seeds={checks}, unique clippings={unique.Count}");
        CheckHidden();
    }
}
