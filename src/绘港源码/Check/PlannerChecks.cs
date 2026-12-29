using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Harbor;
using PetNest.Domain;
using PetNest.Tides;
using GameTicket = PetNest.Contracts.Ticket;

namespace Harbor.Check;

internal sealed partial class Screen
{
    TextBlock ReadLabel(string id) => All<TextBlock>(body).Single(b => Id(b) == id);
    TextBox Number(string item) => All<TextBox>(body).Single(b => Id(b) == "quantity." + item);

    internal void CompareShifts()
    {
        Go(2); Settle();
        Require(Buttons.Count(b => Id(b).StartsWith("exercise.")) == 12 && !Buttons.Any(b => Id(b).StartsWith("job.study.")), "initial qualification filter");
        Hit("jobs.all");
        int orders = 0, simulations = 0;
        void Order(string sort)
        {
            Hit("job.sort." + sort);
            var state = pet.State;
            var jobs = Buttons.Select(Id).Where(x => x.StartsWith("exercise.")).Select(x => pet.Book.Jobs[x[9..]]).ToList();
            int Pay(Plan p) => p.Pay + Math.Clamp(state.Skills.GetValueOrDefault(p.Skill) - p.Level, 0, 4) * 2;
            decimal Rate(Plan p) => sort switch {
                "rate" => Pay(p) * 60m / p.Minutes, "energy" => Pay(p) / (decimal)p.Energy, "time" => -p.Minutes, _ => -p.Level
            };
            Require(jobs.Count == pet.Book.Jobs.Count && jobs.Distinct().Count() == pet.Book.Jobs.Count, "jobs missing");
            bool blocked = false;
            decimal last = decimal.MaxValue;
            foreach (var job in jobs)
            {
                bool now = Rules.Block(job, state) != null;
                Require(!blocked || now, "available after locked");
                if (now != blocked) last = decimal.MaxValue;
                decimal rate = Rate(job);
                Require(rate <= last, $"order {sort} {job.Id} {rate} > {last}");
                if (sort is "rate" or "energy")
                    Require(ReadLabel("job.rate." + job.Id).Text.StartsWith($"{rate:0.##} 贝壳"), "display rate");
                blocked = now;
                last = rate;
                orders++;
            }
        }
        void Calculate()
        {
            foreach (int aim in new[] { 9, 12, 18, 20, 30, 50 })
            {
                Hit("job.goal." + aim);
                long gap = aim * 100L - pet.State.Minor;
                var fields = All<TextBlock>(body).Where(t => Id(t).StartsWith("job.count.")).ToArray();
                var jobs = pet.Book.Jobs.Values.Where(x => pet.State.Skills.GetValueOrDefault(x.Skill) >= x.Level).ToList();
                Require(fields.Length == (gap > 0 ? jobs.Count : 0), "plan count");
                foreach (var job in jobs)
                {
                    if (gap <= 0) continue;
                    var line = fields.Single(t => Id(t) == "job.count." + job.Id);
                    int pay = job.Pay + PetNest.Tides.Living.Bonus(job, pet.State);
                    int count = (int)Math.Ceiling(gap / (pay * 100m));
                    Require(line.Text.Contains($"还需 {count} 班") && line.Text.Contains($"精力 −{count * job.Energy}"), "rounding " + job.Id);
                    simulations++;
                }
            }
        }
        foreach (string sort in new[] { "level", "time", "rate", "energy" }) Order(sort);
        Hit("job.target"); Calculate();
        Require(pet.State.Minor == 0 && pet.Current == null && pet.Queue.Count == 0 && pet.State.Energy == 80, "planner started shift");
        Hit("jobs.open");
        Require(Buttons.Count(b => Id(b).StartsWith("exercise.")) == 12, "open jobs");
        Hit("start.nursery"); Finish();
        Require(pet.State.Minor == 800, "before wage");
        pet.Start(pet.Book.Courses["garden.1"]); Finish(); Go(2);
        Hit("jobs.all"); Order("rate"); Order("energy"); Calculate();
        Require(Content.Contains("花房值班　10 贝壳") && ReadLabel("job.rate.nursery").Text.StartsWith("2 贝壳"), "bonus not in calculator");
        Hit("start.nursery"); Finish();
        Require(pet.State.Minor == 1800, "pay after training"); Calculate();
        Hit("job.goal.18");
        Require(Content.Contains("已经够了"), "target paid");
        Console.WriteLine($"jobs: {orders} ranked entries, {simulations} actual shift estimates, 6 targets, 12 open; nursery 8 → course → 10, wallet 18");
    }

    internal void MaterialsCheck()
    {
        Go(13); Arrange(916, 694);
        Require(Buttons.Count(b => Id(b).StartsWith("material.plan.")) == 46, "recipe plans");
        Box("craft.search").Text="香草 烹饪"; Arrange(916,694);
        var herbs=pet.Book.Recipes.Values.Count(r=>r.Skill=="cook" && r.Inputs.ContainsKey("herb"));
        Require(herbs>=2 && ReadLabel("craft.count").Text.StartsWith($"匹配 {herbs} /"),"name and ingredient search "+ReadLabel("craft.count").Text);
        Picture("recipes-matched");
        Box("craft.search").Text="无人机";Arrange(916,694);
        Require(ReadLabel("craft.empty").Visibility==Visibility.Visible,"empty search");
        Hit("craft.clear");
        Require(ReadLabel("craft.empty").Visibility==Visibility.Collapsed,"clear search");
        int singles=0,totals = 0, items = 0;
        foreach (var recipe in pet.Book.Recipes.Values)
        {
            Hit("material.plan." + recipe.Id);
            bool single=pet.Book.Stock[recipe.Id].Kind is "toy" or "gear" or "decor" && recipe.Id is not ("bell" or "frame" or "lantern");
            if(single)singles++;
            Require(Has("material.amount.2")!=single,"single-copy limit "+recipe.Id);
            for (int count = 1; count <= (single?1:5); count++)
            {
                if(!single) Hit("material.amount." + count);
                long sum = 0;
                foreach (var (key, value) in recipe.Inputs)
                {
                    var price = pet.Offers()[key] * value * count;
                    sum += price;
                    Require(ReadLabel("material.need." + key).Text == $"缺 {value * count}　{Rules.Money(price)} 贝壳", "need " + key);
                    items++;
                }
                Require(ReadLabel("material.total").Text.Contains($"补齐约 {Rules.Money(sum)} 贝壳") &&
                    Content.Contains($"精力 −{count * 2}。"), "need total " + recipe.Id);
                totals++;
            }
            Hit("material.close");
        }
        Require(pet.State.Minor == 0 && !pet.State.Inventory.Any() && pet.Current == null, "plan purchase");
        Salary();
        pet.Start(pet.Book.Courses["cook.1"]); Finish();
        pet.Start(pet.Book.Courses["cook.2"]); Finish();
        pet.Pay(pet.Basket("riceball", 1));
        pet.Pay(pet.Basket("herb", 1));
        Go(13);
        Hit("material.plan.bento"); Hit("material.amount.2"); Hit("material.nested");
        var before = pet.State.Minor;
        long cost = pet.Offers()["fruit"] * 2 + pet.Offers()["herb"] * 2 + pet.Offers()["rice"];
        Require(ReadLabel("material.total").Text.Contains(Rules.Money(cost)) && Content.Contains("13 分钟，精力 −6"), "nest totals");
        Picture("bento-list");
        Hit("material.shop");
        Require(Number("fruit").Text == "2" && Number("herb").Text == "2" && Number("rice").Text == "1" &&
            pet.State.Minor == before && pet.Free("riceball") == 1, "prefill");
        foreach (var (id, count) in new[] { ("fruit", 2), ("rice", 1), ("herb", 2) })
        {
            Require(Button("buy." + id).IsEnabled, "purchase available " + id);
            pet.Pay(pet.Basket(id, count));
            Refresh(); Arrange(916, 694);
        }
        Require(pet.State.Minor == before - cost && Content.Contains("材料齐了"), "actual purchase cost");
        Hit("shopping.return"); Require(ReadLabel("material.total").Text == "材料齐了", "plan after shopping");
        Hit("material.first"); Hit("craft.riceball"); Finish();
        Require(pet.Free("riceball") == 2 && pet.Free("herb") == 2, "first step");
        Hit("craft.bento"); Finish();
        Require(pet.Free("bento") == 1 && pet.Free("herb") == 1 && pet.Queue.Count == 0, "no batch auto craft");
        Hit("craft.bento"); Finish();
        Require(pet.Free("bento") == 2 && pet.Free("riceball") == 0 && pet.Free("fruit") == 0 && pet.Free("herb") == 0 && pet.Free("rice") == 0, "supply accounting");
        Go(4); Hit("journal.passport");
        Require(Has("stamp.pin.maker") && ReadLabel("stamp.progress.maker").Text.Contains("2 / 4"), "craft stamp");
        Console.WriteLine($"materials: {singles} unique items, {totals} available plans / {items} input rows match shop offers; 1 riceball + 1 herb owned; nested x2 = 13 min / 6 energy / {Rules.Money(cost)} shells, purchases exact, 1+2 independent crafts, 0 surplus");
    }

    internal void ScenicCheck()
    {
        Go(12);
        var book = Detail<Notebook>("book");
        var routes = RouteStory.Shelf.SelectMany(s => s.Stops).Select(c => c.Route).ToHashSet();
        Require(routes.Count == 12 && routes.SetEquals(pet.Book.Routes.Keys), "story stops");
        for (int j = 0; j < 6 && pet.State.Minor < 45000; j++) Salary();
        foreach (string item in new[] { "lens", "compass", "book", "blanket", "riceball", "bento" })
            pet.Pay(pet.Basket(item, item is "riceball" or "bento" ? 4 : 1));
        long balance = pet.State.Minor;
        int stops = 0, replies = 0;
        Go(12); Hit("route.request");
        foreach (var (story, index) in RouteStory.Shelf.Select((s, i) => (s, i)))
        {
            Hit("request.story." + index);
            Require(Content.Contains(story.Start), "intro " + index);
            foreach (var clue in story.Stops)
            {
                var place = pet.Book.Routes[clue.Route];
                long start = pet.State.Minor;
                bool longTrip = clue.Kind == "slow";
                var bounds = Voyage.Bounds(place.Tier, longTrip);
                Hit("request.route." + clue.Route);
                Require(GetPrivate<string>("tier") == place.Tier && Detail<bool>("slow") == longTrip &&
                    pet.Current == null && pet.State.Minor == start && !clue.Found(book.Tides.Findings), "route plan " + clue.Route);
                if (clue.Kind == "kit") Require(GetPrivate<HashSet<string>>("packed").Contains(place.Gear), "wrong kit");
                if (place.Tier == "far" && GetPrivate<HashSet<string>>("packed").Count == 0) Hit("pack.compass");
                if (place.Tier == "day") Hit("pack.riceball");
                Hit("route." + clue.Route);
                var ticket = Detail<GameTicket>("itinerary");
                Require(ticket.Route.Id == clue.Route && ticket.Minutes >= bounds.Min && ticket.Minutes <= bounds.Max &&
                    pet.State.Minor == start && pet.Trip == null, "preview " + clue.Route);
                Hit("ticket.go");
                Require(pet.Trip?.Name == place.Name && pet.State.Minor == start - ticket.Fare, "charge " + clue.Route + ": " + Status);
                Press("快进至到家"); Refresh(); Arrange(916, 694);
                Require(pet.Trip == null && pet.Letters().Any(r => r.Subject == place.Id) && clue.Found(book.Tides.Findings), "missing receipt " + place.Id);
                Hit("route.request");
                Require(Caption(Button("request.route." + clue.Route)) == "翻看见闻", "not marked " + clue.Route);
                stops++;
            }
            Require(Content.Contains(story.End), "missing letter " + story.Name);
            Picture("reply-" + index);
            replies++;
            Console.WriteLine($"{story.Name}: 3/3 → reply, clippings={book.Tides.Findings.Count}, spent={Rules.Money(balance - pet.State.Minor)}");
        }
        Require(balance - pet.State.Minor == 6800 && pet.Free("riceball") == 0 && pet.Free("bento") == 0 && pet.Album().Count == 12 &&
            new[] { "lens", "compass", "book", "blanket" }.All(k => pet.Free(k) == 1), "travel total");
        int written = book.Tides.Findings.Count;
        Hit("request.route.peak");
        Require(Has("scraps.pin") && Has("scraps.pack") && book.Tides.Findings.Count == written, "replay new award");
        Go(4); Hit("journal.passport");
        Require(Has("stamp.pin.shore") && ReadLabel("stamp.progress.shore").Text.Contains("/ 48"), "passage mark");
        Console.WriteLine($"travel: {stops} confirmed journeys → {replies} endings, 68 shells spent, 4 meals + 4 bento consumed, 4 equipment returned; replay no duplicate");
    }
}
