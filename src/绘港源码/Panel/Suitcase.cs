using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Tides;
using Itinerary = PetNest.Contracts.Ticket;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    bool slow;
    bool chooseRoutes;
    Itinerary? itinerary;
    string? scrap;
    long ticketAt;

    static string Duration(int minutes) => minutes < 60 ? $"{minutes} 分钟" : minutes % 60 == 0 ?
        $"{minutes / 60} 小时" : $"{minutes / 60} 小时 {minutes % 60} 分";

    static string Span(string tier, bool linger)
    {
        var (min, max) = Voyage.Bounds(tier, linger);
        return tier == "near" ? $"{min}–{max} 分钟" : $"{min / 60}–{max / 60} 小时";
    }

    static FrameworkElement Postmark(Journey route, string title, string line, FrameworkElement? action = null, string? note = null)
    {
        var dock = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        dock.Children.Add(new Coastline(route.Id) { Width = 96, Height = 68, Margin = new Thickness(0, 0, 14, 0) });
        var copy = Stack(Text(title, 15, "Ink", true), Text(line, 13, "Hint", false, 3));
        if (note != null) copy.Children.Add(Text(note, 12, "Mint", true, 3));
        dock.Children.Add(copy);
        return action == null ? dock : new Pair(dock, action, 288);
    }

    void SelectTier(string tier)
    {
        if (Get<string>("tier") == tier) return;
        Set("tier", tier);
        Get<HashSet<string>>("packed").Clear();
        Set("upperLimit", "");
    }

    void Suitcase(string tier)
    {
        var tools = list.Children.Cast<UIElement>().OfType<WrapPanel>().Take(2).ToArray();
        if (tools.Length < 2) return;
        list.Children.Clear();
        foreach (var row in tools) Add(row);
        var gear = Get<HashSet<string>>("packed");
        gear.RemoveWhere(k => pet.Free(k) < 1);
        if (pinnedStop != null && destination != null && pinnedStop.Route != destination) pinnedStop = null;
        RouteReminder(tier, gear);
        string food = tier switch { "far" => "bento", "day" => Get<string>("meal"), _ => "" };
        var fare = Outings.Terms(tier).Fare;
        var (min, _) = Voyage.Bounds(tier, slow);
        hint.Text = slow ? "点地点预览慢游车票。带对装备，还能多收一页剪贴。" : "选一站看车票，点「确认出发」才扣车费和餐食。";
        var modes = new WrapPanel();
        modes.Children.Add(Text("出门多久　", 13, "Hint", true, 0, 6));
        foreach (bool more in new[] { false, true })
        {
            string tag = more ? "慢游" : "轻装";
            modes.Children.Add(Filter($"{tag} · {Span(tier, more)}", slow == more, () =>
            {
                slow = more;
                Refresh(true);
            }, more ? "pace.slow" : "pace.light"));
        }
        var bag = Stack(modes);
        if (tier == "day")
        {
            var foodRow = new WrapPanel();
            foodRow.Children.Add(Text("带份午饭　", 13, "Hint", true, 0, 6));
            foreach (var item in new[] { "riceball", "bento" })
                foodRow.Children.Add(Filter($"{pet.Book.Stock[item].Name} × {pet.Free(item)}", food == item,
                    () => { Set("meal", item); Refresh(true); }, "pack." + item));
            bag.Children.Add(foodRow);
        }
        var choices = pet.Book.Stock.Values.Where(g => g.Kind == "gear" && pet.Free(g.Id) > 0).ToList();
        if (choices.Count > 0)
        {
            var kit = new WrapPanel();
            kit.Children.Add(Text("随身装备　", 13, "Hint", true, 0, 6));
            foreach (var item in choices)
            {
                bool held = gear.Contains(item.Id);
                var choice=Filter((held ? "✓ " : "") + item.Name, held, () =>
                {
                    if (!gear.Remove(item.Id))
                    {
                        if (gear.Count >= (tier == "far" ? 2 : 1))
                        {
                            if (tier == "far") { Notify("远行最多携带两件。请先移除一件行李。", true); return; }
                            gear.Clear();
                        }
                        gear.Add(item.Id);
                    }
                    Refresh(true);
                }, "pack." + item.Id);
                choice.ToolTip=PierMarket.Chance(item.Id)>0?item.Effect:"额外见闻 · "+string.Join("、",pet.Book.Routes.Values.Where(r=>r.Gear==item.Id).Select(r=>r.Name));
                kit.Children.Add(choice);
            }
            bag.Children.Add(kit);
        }
        bool missingMeal = food != "" && pet.Free(food) == 0;
        bool shortOfFare = fare > pet.State.Minor;
        bool needGear = tier == "far" && gear.Count == 0;
        string meal = tier == "near" ? "水壶免费借" : $"带{pet.Book.Stock[food].Name}一份";
        string summary = meal + (tier == "far" ? "，带一到两件装备。" : "，装备可带一件，也可不带。");
        if (shortOfFare) summary = "车费还差 " + Rules.Money(fare - pet.State.Minor) + " 贝壳。散步不用车费。";
        else if (missingMeal) summary = $"还缺一份{pet.Book.Stock[food].Name}。在小铺买，或去工坊做。";
        else if (needGear) summary = $"背包里有便当。远行还要{(choices.Count == 0 ? "买" : "选")}一到两件装备。";
        var shop = shortOfFare ? Cmd("去打工", () => Go(2), id: "pack.work")
            : Cmd(missingMeal ? "买份午饭" : "挑装备", () => Go(3, "shop", missingMeal ? "food" : "gear"), id: "pack.shop");
        bag.Children.Add(new Pair(Text(summary, 13, shortOfFare || missingMeal || needGear ? "Amber" : "Hint"), shop));
        var cutoff = new TextBox
        {
            Text = Get<string>("upperLimit"), Width = 66, MaxLength = 4, Padding = new Thickness(7, 5, 7, 5),
            VerticalContentAlignment = VerticalAlignment.Center, ToolTip = $"可留空。此行至少 {min} 分钟。"
        };
        Chrome.EditBox(cutoff);
        Name(cutoff, "时间上限，分钟，选填", "pace.limit");
        cutoff.TextChanged += (_, _) =>
        {
            Set("upperLimit", cutoff.Text);
            if (tip.Text.StartsWith("时间上限") || tip.Text.StartsWith("这趟至少"))
                Notify($"这趟至少 {min} 分钟。没有上限就留空。");
        };
        var cap = Flow(Text("最多", 13), cutoff, Text("分钟（选填）", 13));
        var skip = Get<HashSet<string>>("exclusions");
        var stops = pet.Book.Routes.Values.Where(r => r.Tier == tier).ToArray();
        int candidates = stops.Count(r => !skip.Contains(r.Id));
        var edit = Cmd(chooseRoutes ? "收起范围" : $"随机范围 {candidates}/{stops.Length}", () =>
        {
            chooseRoutes = !chooseRoutes;
            Refresh(true, chooseRoutes ? "pick.choices" : "pick.edit");
        }, id: "pick.edit");
        edit.ToolTip = "限定随机抽选的地点，不影响手动选站。";
        var random = Cmd("帮我挑一站", () => PreviewTrip(tier, null), id: "route-random");
        random.IsEnabled = candidates > 0;
        bag.Children.Add(new Pair(cap, Flow(edit, random), 196) { Margin = new Thickness(0, 8, 0, 0) });
        if (chooseRoutes)
        {
            var group = new WrapPanel();
            foreach (var route in stops)
            {
                bool keep = !skip.Contains(route.Id);
                var item = Filter((keep ? "✓ " : "") + route.Name, keep, () =>
                {
                    if (!skip.Remove(route.Id)) skip.Add(route.Id);
                    Refresh(true, "skip." + route.Id);
                }, "skip." + route.Id);
                Name(item, route.Name + (keep ? "，参与随机" : "，不参与随机"), "skip." + route.Id);
                group.Children.Add(item);
            }
            var all = Cmd("全选", () =>
            {
                foreach (var route in stops) skip.Remove(route.Id);
                Refresh(true, "pick.choices");
            }, id: "pick.reset");
            all.IsEnabled = candidates < stops.Length;
            var picker = Stack(Rule(10),
                new Pair(Text($"选中 {candidates} / {stops.Length} 站。只影响随机，手动选站不限。", 13, "Ink", true), all),
                group);
            group.Margin = new Thickness(0, 8, 0, -6);
            Name(picker, "限制随机选站范围", "pick.choices");
            bag.Children.Add(picker);
        }
        if (candidates == 0)
            bag.Children.Add(Text("没有可随机选择的地点。请在「随机范围」里至少选一站，或直接预览下面的行程。", 13, "Amber", false, 6));
        Add(Paper(bag, 14));
        var visits = pet.Album().ToDictionary(a => a.Route);
        foreach (var route in stops.OrderByDescending(r => r.Id == destination))
        {
            var see = Cmd("预览行程", () => PreviewTrip(tier, route.Id), id: "route." + route.Id);
            int count = Voyage.Coasts[route.Id].Scenes.Count(s => book.Tides.Findings.Contains(s.Title));
            var past = visits.TryGetValue(route.Id, out var visit) ? $"去过 {visit.Visits} 次" : "";
            string title = route.Name + (past == "" ? "" : $"　{past}") + (count == 0 ? "" : $"　见闻 {count}/4");
            string equipment = pet.Book.Stock[route.Gear].Name;
            bool packed = gear.Contains(route.Gear);
            var moment=LocalOutings.At(route.Id,pet.Now.Hour);
            string scene=packed?moment.Kit:moment.Plain;
            string tipText = slow ? "慢游线索：" + Voyage.Coasts[route.Id].Slow.Title : "纪念物：" + route.Souvenir;
            string kit = packed ? equipment + "已带上" : "额外见闻需" + equipment;
            int bonus=gear.Where(k=>PierMarket.Fits(k,route.Id)).Select(PierMarket.Chance).DefaultIfEmpty().Max();
            if(bonus>0) kit+=$" · 没找到纪念物时，另有 {bonus}% 机会";
            var info = Postmark(route, title, scene + "。", note: tipText + "　·　" + kit);
            see.Content = new Pair(info, Text("›", 21, "Mint", true), 154, 8) { IsHitTestVisible = false };
            see.HorizontalAlignment = see.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            see.Padding = new Thickness(12, 9, 14, 9);
            see.Margin = new Thickness(0, 0, 0, 8);
            see.SetResourceReference(Control.BackgroundProperty, "Paper");
            see.SetResourceReference(Control.BorderBrushProperty, "Line");
            see.ToolTip = "预览前往" + route.Name + "的车票，确认前不扣费。";
            var words=Parts<TextBlock>(info).First(b=>b.Text==scene+"。");
            relayLight+=()=>
            {
                var now=LocalOutings.At(route.Id,pet.Now.Hour);
                string line=packed?now.Kit:now.Plain;
                words.Text=line+"。";
                Name(see,$"预览行程：{title}，{line}，{tipText}，{kit}","route."+route.Id);
            };
            Name(see, $"预览行程：{title}，{scene}，{tipText}，{kit}", "route." + route.Id);
            Add(see);
        }
    }

    void PreviewTrip(string tier, string? place)
    {
        string value = Get<string>("upperLimit").Trim();
        int cap = 0;
        if (value != "" && (!int.TryParse(value, System.Globalization.NumberStyles.None, null, out cap) || cap <= 0))
        {
            Notify("时间上限请填正整数，或留空。", true);
            return;
        }
        int min = Voyage.Bounds(tier, slow).Min;
        if (cap > 0 && cap < min)
        {
            Notify($"这趟至少要 {min} 分钟。可以放宽时限，或选更短的行程。", true);
            return;
        }
        var pack = new Pack(tier, place, Get<HashSet<string>>("packed").ToArray(),
            tier == "near" ? null : tier == "far" ? "bento" : Get<string>("meal"), cap,
            place == null ? Get<HashSet<string>>("exclusions").Where(k => pet.Book.Routes.TryGetValue(k, out var r) && r.Tier == tier).ToArray() : null);
        var ticket = pet.Prepare(pack);
        itinerary = Voyage.Pace(ticket, slow, cap);
        ticketAt = Environment.TickCount64;
        Refresh(false, "ticket.back");
    }

    void TicketPage(Itinerary ticket)
    {
        list.Children.Clear();
        title.Text = "核对车票";
        var stop = ticket.Route;
        var time = Duration(ticket.Minutes);
        var food = ticket.Food == null ? "免费水壶" : pet.Book.Stock[ticket.Food].Name + " × 1";
        string cost = ticket.Fare == 0 ? "免车费" : "车费 " + Rules.Money(ticket.Fare) + " 贝壳";
        string luggage = ticket.Gear.Length == 0 ? "没带装备" : string.Join("、", ticket.Gear.Select(k => pet.Book.Stock[k].Name));
        hint.Text = "车票保留 1 分钟。确认出发前不扣费。";
        var image = new Coastline(stop.Id, true) { Height = 126, Margin = new Thickness(0, 0, 0, 13) };
        var head = new Pair(Text($"港湾镇  →  {stop.Name}", 20, "Ink", true), Text(Voyage.IsSlow(ticket) ? "慢游" : "轻装", 15, "Mint", true));
        var eta=Text("",13,"Hint",false,5,12);
        string restriction=(ticket.Gear.Length==0?"":"到家后归还装备。")+
            (ticket.Fare>0?"提前召回不退车费和餐食。":"");
        var here=Text("",14,"Ink",true);
        var there=Text("",13,"Hint",false,4);
        relayLight=()=>
        {
            var first=pet.Now.AddMinutes((double)ticket.Minutes/(ticket.Steps+1));
            var arrival=LocalOutings.At(stop.Id,first.Hour);
            here.Text="「"+LocalOutings.At(stop.Id,pet.Now.Hour).Letter+"。」";
            there.Text=$"预计 {first:HH:mm} 到第一站，"+(ticket.Bonus?$"带上{pet.Book.Stock[stop.Gear].Name}，可以{arrival.Kit}。":arrival.Plain+"。");
        };
        var body = Stack(head, eta, image,here,there,
            Rule(), Text(cost + "　" + food + "　" + luggage, 14, "Ink", true,0,restriction.Length==0?12:0));
        if(restriction.Length!=0)body.Children.Add(Text(restriction,13,ticket.Fare>0?"Amber":"Hint",false,5,12));
        var back = Cmd("返回打包", () => { itinerary = null; Refresh(false, "route." + stop.Id); }, id: "ticket.back");
        bool expired=false;
        long previous=-1;
        var depart = Cmd("确认出发", () =>
        {
            if(expired){PreviewTrip(stop.Tier,stop.Id);return;}
            Depart(ticket);
        }, true, "ticket.go");
        void Update()
        {
            if(expired || itinerary!=ticket)return;
            long remaining=60000-(Environment.TickCount64-ticketAt);
            if(!previewMode)remaining=Math.Min(remaining,ticket.Expires-pet.Now.ToUnixTimeMilliseconds());
            long seconds=Math.Max(0,(remaining+999)/1000);
            if(seconds==previous)return;
            previous=seconds;
            string arrival=previewMode?"体验档可快进。":$"现在出发，预计 {pet.Now.AddMinutes(ticket.Minutes):MM/dd HH:mm} 到家。";
            eta.Text=$"{time}　沿途 {ticket.Steps} 站　{arrival}";
            relayLight?.Invoke();
            if(seconds==0)
            {
                expired=true;
                hint.Text="车票已过期。行李已保留，刷新后请重新核对时间。";
                ButtonText(depart,"刷新车票","ticket.refresh");
                eta.Text="上次预览："+time;
                there.Visibility=Visibility.Collapsed;
            }
            else if(seconds<=15) hint.Text=$"车票还保留 {seconds} 秒。确认出发前不扣费。";
        }
        Update();
        stockTimers.Add(Update);
        body.Children.Add(new Pair(back, depart));
        Add(Paper(body, 18));
    }

    void Depart(Itinerary ticket)
    {
        if (ticket != itinerary || pet.Trip != null) return;
        if (Environment.TickCount64 - ticketAt >= 60000 || !previewMode && ticket.Expires <= pet.Now.ToUnixTimeMilliseconds())
        {
            Refresh(true,"ticket.refresh");
            return;
        }
        if (previewMode && ticket.Expires <= pet.Now.ToUnixTimeMilliseconds())
        {
            var fresh = pet.Prepare(new Pack(ticket.Route.Tier, ticket.Route.Id, ticket.Gear, ticket.Food, ticket.Minutes, null));
            if (fresh.Fare != ticket.Fare || fresh.Route != ticket.Route || fresh.Food != ticket.Food || !fresh.Gear.SequenceEqual(ticket.Gear))
                throw new InvalidOperationException("刚才的行李变了，返回打包再看看。");
            ticket = Voyage.Pace(fresh, Voyage.IsSlow(ticket), ticket.Minutes) with { Minutes = ticket.Minutes };
        }
        pet.Depart(ticket);
        itinerary = null;
        Refresh();
    }

    void OpenScraps()
    {
        scrap = null;
        Set("journeyTab", "scraps");
        Refresh();
    }

    void Scrapbook()
    {
        list.Children.Clear();
        title.Text = "沿途剪贴簿";
        hint.Text = "轻装出门会遇见两种故事中的一种。慢游另有一页，带对装备还能再收一页。";
        var back = Cmd(scrap == null ? "回到旅行" : "翻回目录", () =>
        {
            if (scrap != null) scrap = null;
            else Set("journeyTab", "plan");
            Refresh();
        }, id: "scraps.back");
        var found = book.Tides.Findings;
        Add(new Pair(back, Text($"剪下了 {found.Count} / 48 页", 14, "Mint", true)) { Margin = new Thickness(0, 0, 0, 10) });
        var block = new StackPanel();
        if (scrap == null)
        {
            foreach (var route in pet.Book.Routes.Values)
            {
                int count = Voyage.Coasts[route.Id].Scenes.Count(x => found.Contains(x.Title));
                if (block.Children.Count != 0) block.Children.Add(Rule());
                string suffix = book.Tides.Landscape == route.Id ? "　窗景" : "";
                block.Children.Add(Postmark(route, route.Name + $"　{count} / 4" + suffix, $"摘录 ·「{route.Line}。」",
                    Cmd(count > 0 ? "翻开" : "看线索", () => { scrap = route.Id; Refresh(); }, id: "scrap." + route.Id)));
            }
        }
        else
        {
            var place = pet.Book.Routes[scrap];
            block.Children.Add(new Coastline(place.Id, true) { Height = 122 });
            var notes = Voyage.Coasts[place.Id].Scenes;
            if (book.Tides.Seen(place.Id))
            {
                bool active = book.Tides.Landscape == place.Id;
                var pin = Cmd(active ? "回小屋看看" : "换成窗景", () =>
                {
                    book.Window(place.Id);
                    corner = "buddy";
                    Go(3, "shop", "room");
                }, true, "scraps.pin");
                block.Children.Add(new Pair(Section(place.Name), pin) { Margin = new Thickness(0, 9, 0, 5) });
            }
            else block.Children.Add(Section(place.Name));
            var tips = new[] { "轻装出发", "再走一次轻装路线", "慢游，晚一点回家", "带上" + pet.Book.Stock[place.Gear].Name };
            for (int i = 0; i < notes.Length; i++)
            {
                var note = notes[i];
                bool have = found.Contains(note.Title);
                if (i > 0) block.Children.Add(Rule());
                block.Children.Add(Entry(have ? "check" : "mail", have ? note.Title : $"空着的第 {i + 1} 页",
                    have ? note.Encounter + note.Note : $"线索：{tips[i]}。"));
            }
            if (pet.Trip == null)
                block.Children.Add(new Pair(Text($"下次，去{place.Name}？", 14, "Ink", true), Cmd("去打包", () =>
                {
                    destination = place.Id;
                    Set("journeyTab", "plan");
                    SelectTier(place.Tier);
                    Refresh();
                }, true, "scraps.pack")) { Margin = new Thickness(0, 14, 0, 0) });
        }
        Add(Paper(block, 18));
    }
}
