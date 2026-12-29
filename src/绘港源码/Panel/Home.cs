using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string? patReply;
    DateTimeOffset replyUntil;

    void Home()
    {
        if (list.Children.Count == 0 || list.Children[0] is not Border { Child: Grid } original) return;
        var d = pet.Community;
        var state = pet.State;
        var plan = pet.Current?.Plan;
        string status = Parts<TextBlock>(original).First(x => x.FontSize > 20).Text;
        if (plan?.Kind == "lesson" && CourseNotes.ById.TryGetValue(plan.Id, out var subject))
            status = (pet.Current!.Paused ? "课程已暂停 · " : "正在学习 · ") + subject.Title;
        if(plan==null) status=PetName(host)+"在陪你";
        else if(JustRestored(pet)) status="接着上次 · "+plan.Label;
        var line = Get<TextBlock?>("currentFeeling");
        var pin = book.Display;
        var coast = book.Tides.Landscape is string route ? pet.Book.Routes[route] : null;
        int hour = pet.Now.Hour;
        if (pet.Now >= replyUntil || plan != null || Sunrise.Hungry(pet)) patReply = null;
        var picture = new Scene(coast?.Id ?? pin?.Id ?? "tower", hour, d.Weather, true, patReply != null, pet.Trip != null) { IsHitTestVisible = false };
        if (pet.Trip == null) Follow(picture);
        string Subtitle() => pet.Current is {Paused:true} paused && CanContinue(paused) ? "已暂停。点上方的「继续」恢复计时。" :
            Sunrise.Hungry(pet) ? "饿了 · " + Sunrise.Explain(host, pet) :
            pet.Current is {Paused:false} duty && PetNest.Tides.ShiftJournal.For(duty,pet.Now) is { } note ? Rules.Stage(duty)+" · "+note.Task :
            pet.Current is { } current ? Rules.Stage(current) :
            state.Energy < 35 ? "精力不足，休息一会儿再继续。" :
            state.Mood < 40 ? "心情偏低。摸摸头或玩一会儿玩具能改善心情。" :
            coast != null ? Outside(coast.Id,pet.Now.Hour) :
            pin != null ? $"窗外换成了{pin.Value.Place.Place}的景色。" :
            state.Placed.Values.Contains("lamp") && PetNest.Tides.Daylight.Night(pet.Now.Hour) ? $"「{state.Lamp}」亮了，桌边暖烘烘的。" :
            pet.Community.Weather switch
            {
                "星夜" when pet.Now.Hour is >=22 or <6 => "夜深了，只有桥头的几盏灯还亮着。",
                "星夜" => "灯塔的光绕过小岛，掠过海面。",
                "海雾" => "看不清对岸，倒听见了渡船的汽笛。",
                "阵雨" => "雨点敲着窗台，刚好凑成四拍。",
                "微风" => "海风翻过书页，露出半张车票。",
                "多云" => "云从屋顶飘过去，船也快靠岸了。",
                _ when pet.Now.Hour<9 => "太阳刚翻过东边的屋顶，码头已经开工了。",
                _ when pet.Now.Hour>=17 => "海面泛起金光，渡船正往码头靠。",
                _ => "阳光落在窗台上。"
            };
        var viewName = coast?.Name ?? pin?.Story.Title;
        string Header() => LocalSky() + (viewName != null ? $"　窗景：{viewName}" : "")
            + (book.Tides.Crest is string badge?"　称号：" + StampLine.Crests[badge]:"");
        var top = new DockPanel();
        var caption = new DockPanel { Margin = new Thickness(0, 3, 0, 0) };
        if (line != null)
        {
            var feeling = Text(pet.Expression.Brief, 12, "White", false, 1);
            feeling.MaxWidth = 146;
            feeling.Margin = new Thickness(9, 0, 0, 0);
            Set("currentFeeling", feeling);
            DockPanel.SetDock(feeling, Dock.Right);
            (plan == null ? top : caption).Children.Add(feeling);
        }
        var remark = Text(patReply ?? Subtitle(), 13, "White");
        relayLight=()=>{
            hint.Text=Header();
            string text=pet.Now<replyUntil && patReply!=null?patReply:Subtitle();
            if(remark.Text!=text)
            {
                remark.Text=text;
                Name(remark,text,"hero.detail");
                if(pet.State.Satiety<35 && pet.Trip==null) Highlight(remark,true,true);
            }
        };
        if (state.Satiety < 35 && pet.Trip == null)
            Highlight(remark, true, true);
        Name(remark, remark.Text, "hero.detail");
        caption.Children.Add(remark);
        top.Children.Add(Text(status, 21, "White", true));
        var measures = new UniformGrid { Rows = 1, Columns = 3, Margin = new Thickness(0, 13, 0, 0) };
        foreach (var (name, val, tooltip) in new[]
        {
            ("精力", state.Energy, "小憩 10 分钟可恢复 10 点精力。"),
            ("饱腹", state.Satiety, "低于 35 时可吃家常饭，两小时一次，只补到 35。饱腹达到 80 后，开工有额外报酬。"),
            ("心情", state.Mood, "摸头、玩玩具或完成小游戏能改善心情。")
        })
        {
            var bar = new ProgressBar
            {
                Value = val, Height = 5, BorderThickness = new Thickness(0), Margin = new Thickness(0, 6, 0, 0),
                Foreground = Drawing.B(val < 35 ? "#FFCB82" : "#ACE7BF"), Background = Drawing.B("#527C77")
            };
            Name(bar, name + val, "meter." + name);
            var number = Text($"{name}  {val}", 13, "White", true);
            Name(number, number.Text, "hero." + name);
            if (val < 35) number.Foreground = Drawing.B("#FFDA90");
            var meter = Stack(number, bar);
            meter.Margin = new Thickness(0, 0, 14, 0);
            meter.ToolTip = tooltip;
            measures.Children.Add(meter);
        }
        var headings = Stack(top, caption, measures);
        headings.Margin = new Thickness(21, 13, 0, 15);
        headings.MaxWidth = 354;
        headings.HorizontalAlignment = HorizontalAlignment.Stretch;
        var hero = new Grid { MinHeight = 164, Margin = new Thickness(0, 0, 0, 10) };
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54, GridUnitType.Star), MinWidth = 284 });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46, GridUnitType.Star) });
        Grid.SetColumnSpan(picture, 2);
        hero.Children.Add(picture);
        hero.Children.Add(headings);
        var native = list.Children.Cast<UIElement>().ToList();
        var quick = native.OfType<WrapPanel>().FirstOrDefault(x => x.Children.OfType<Button>().Any(b => b.Content as string is "更多安排" or "收起安排"));
        list.Children.Remove(original);
        foreach (var old in native.OfType<Border>().Where(x => Parts<Button>(x).Any(b => b.Content as string == "家常饭")))
            list.Children.Remove(old);
        if (quick != null)
        {
            list.Children.Remove(quick);
            if (pet.Trip == null)
            {
                var pat = Cmd("摸摸头", Pat, id: "pat");
                pat.ToolTip = "每十分钟可以加一次心情，最多加 2 点。";
                pat.Margin = new Thickness(0, 0, 8, 10);
                quick.Children.Insert(0, pat);
                if (state.Satiety < 35)
                {
                    foreach (var food in quick.Children.OfType<Button>().ToArray())
                    {
                        if (food.Content as string == "去买点吃的")
                        {
                            quick.Children.Remove(food);
                            if (pet.CareItem("satiety") == null)
                            {
                                var buy = Cmd("去补食物", () => Go(3,"shop","food"), id: "home.food");
                                buy.Margin = new Thickness(0, 0, 8, 10);
                                quick.Children.Insert(1, buy);
                                if (Sunrise.Wait(pet) > 0 && pet.Offers().TryGetValue("fruit", out var apple) && state.Minor < apple && plan == null)
                                {
                                    var shift = pet.Book.Jobs["runner"];
                                    if (Rules.Block(shift,state) == null)
                                    {
                                        var shortJob = Cmd("看短班", () => { jobOrder = "time"; workFilter = "open"; Go(2); }, true, "home.shift");
                                        shortJob.Margin = new Thickness(0, 0, 8, 10);
                                        shortJob.ToolTip = $"苹果 {Rules.Money(apple)} 贝壳。{shift.Label}一班 {shift.Minutes} 分钟，{Wage(shift)}。";
                                        quick.Children.Insert(1, shortJob);
                                    }
                                }
                            }
                        }
                        else if (food.Content is string label && label.StartsWith("吃")) Warm(food);
                    }
                    var meal = Meal("meal.home");
                    meal.Margin = new Thickness(0, 0, 8, 10);
                    int index = quick.Children.OfType<Button>().Any(x => x.Content is string label && label.StartsWith("吃")) ? 2 : 0;
                    quick.Children.Insert(Math.Min(index, quick.Children.Count), meal);
                }
            }
            var town = Cmd("逛小镇", Map, id: "home.map");
            var house = Cmd("回小屋", () => { corner = "buddy"; Go(3, "shop", "room"); }, id: "home.room");
            house.Margin = new Thickness(0, 0, 8, 10);
            quick.Children.Insert(Math.Max(0, quick.Children.Count - 1), house);
            town.Margin = new Thickness(0, 0, 8, 10);
            quick.Children.Insert(Math.Max(0, quick.Children.Count - 1), town);
            var strip = new ActionRows();
            var actions = quick.Children.Cast<FrameworkElement>().ToArray();
            quick.Children.Clear();
            foreach (var button in actions)
            {
                button.HorizontalAlignment = HorizontalAlignment.Stretch;
                strip.Children.Add(button);
            }
            list.Children.Insert(0, strip);
        }
        var daily = Sunrise.Daily(host);
        if (!daily.Enabled && Get<bool>("planningPage") &&
            Parts<Button>(list).FirstOrDefault(b => b.Content as string == "只看建议") is { Parent: WrapPanel options })
        {
            var care = Cmd("只自动照料", () => host.GetType().GetMethod("SetDay", Instance)!.Invoke(host,
                [daily with { Enabled = true, AutoCare = true, AutoStudy = false, AutoWork = false, ResumeAt = null }]), id: "care.only");
            care.ToolTip = "使用背包物品、安排小憩。需要时可另开「自动买饭」。";
            Append(options, care);
        }
        DailyEnvelope(daily);
        list.Children.Insert(0, hero);
        UIElement? feature = null;
        if (InTheField(plan) is { } survey) feature=survey;
        else if (plan != null && Practice.Cases.TryGetValue(plan.Id, out var exerciseCase))
        {
            var action = Cmd(book.Data.Practice.Contains(plan.Id) ? "查看解析" : "开始练习", () => OpenExercise(plan), true, "home.exercise");
            feature = Paper(Entry(IconFor(plan.Skill), plan.Kind == "lesson" ? CourseNotes.ById[plan.Id].Title : plan.Label + " · 岗位试做", exerciseCase.Scene, action));
        }
        else if (pet.Game != null)
            feature = Paper(Entry("star", pet.Current!.Plan.Label, "回到游艺室继续。", Cmd("继续这一局", () => Go(15), true)));
        else if (pet.Garden is { } g && pet.Now.ToUnixTimeMilliseconds() >= g.End)
            feature = Paper(Entry("green", "窗台的香草长好了", "可收获两份香草。", Cmd("去收香草", () => Go(13, "workTab", "plant"), true)));
        else if (arrangement.Letters)
        {
            var ticket = book.Next(d.Visitor);
            var person = pet.Book.People[d.Visitor];
            var progress = book.Earned(d.Visitor);
            var play = Cmd(progress == 3 ? "看明信片" : ticket.Place.Game, () =>
            {
                if (progress == 3) Album(); else Begin(ticket);
            }, true, "home.letter");
            var description = progress == 3 ? $"{ticket.Place.Place}的三封信已收齐。" : ticket.Story.Request;
            feature = Paper(Entry(d.Visitor, $"{person.Name}的来信　{ticket.Story.Title}", description, play));
        }
        int at = quick == null ? 1 : 2;
        if (feature != null) list.Children.Insert(at++, feature);
        if (plan == null && pet.Game == null && arrangement.Shortcuts.Length != 0) list.Children.Insert(at, Discover());
        LayoutControls();
        if (list.Children[^1] is Border last) last.Margin = new Thickness(0, 0, 0, 1);
    }

    UniformGrid Discover()
    {
        var pins = arrangement.Shortcuts.Select(key => key == "trip" && !pet.Modules.TripsEnabled ? "cargo" : key).Distinct().ToArray();
        var links = new UniformGrid { Columns = pins.Length, Margin = new Thickness(-4, 0, -4, 10) };
        void Link(string key, string caption, string sub, FrameworkElement art, Action move)
        {
            var b = Cmd(caption, move, id: "home." + key);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.VerticalAlignment = VerticalAlignment.Stretch;
            b.Padding = new Thickness(10, 9, 10, 9);
            b.Margin = new Thickness(4, 0, 4, 0);
            b.SetResourceReference(Control.BackgroundProperty, "Paper");
            b.SetResourceReference(Control.BorderBrushProperty, "Line");
            art.Width = 49;
            art.Height = 37;
            art.Margin = new Thickness(0, 0, 9, 0);
            var content = new DockPanel { IsHitTestVisible = false };
            content.Children.Add(art);
            content.Children.Add(Stack(Text(caption, 14, "Ink", true), Text(sub, 12, "Hint", false, 1)));
            b.Content = content;
            Name(b, caption + "，" + sub, "home." + key);
            links.Children.Add(b);
        }
        void Hall(string key)
        {
            daily = null;
            freeTable = key;
            Go(15);
        }
        foreach (string key in pins)
        {
            switch (key)
            {
                case "rod":
                    Link(key, rod.On ? "接着钓" : "潮池手竿", Caught > 0 ? $"见过 {Caught} 种鱼" : "浅滩有鱼咬钩", new ArcadeArt("rod"), () => Hall("rod"));
                    break;
                case "cargo":
                    Link(key, "码头调箱", $"送完 {Shipped} / 8 船", new ArcadeArt("cargo"), () => Hall("cargo"));
                    break;
                case "trip":
                    Link(key, "散步和远行", book.Tides.Findings.Count > 0 ? $"剪贴 {book.Tides.Findings.Count} / 48" : "去栈桥等退潮", new Coastline("pier"),
                        () =>
                        {
                            itinerary = null;
                            destination = "pier";
                            pinnedStop = null;
                            SelectTier(pet.Book.Routes["pier"].Tier);
                            Go(12, "journeyTab", "plan");
                        });
                    break;
                case "lab":
                    var topic = Review() ?? Labs.Catalog.FirstOrDefault(c => c.Subject == "garden" && !book.Tides.Studies.Contains(c.Key))
                        ?? Labs.Catalog.FirstOrDefault(c => !book.Tides.Studies.Contains(c.Key)) ?? Labs.Catalog[Day % Labs.Catalog.Count];
                    Link(key, "进阶研习", topic.Field, new StudySketch(topic.Subject, topic.Lesson, 0), () => OpenLab(topic, book.Tides.Revisit.Contains(topic.Key)));
                    break;
                case "short":
                    Link(key, "看短班", "已解锁的岗位", new StockArt("paper"), () => { jobOrder = "time"; workFilter = "open"; Go(2); });
                    break;
                case "market":
                    Link(key, "去小铺", "挑点吃的", new StockArt("bento"), () => Go(3, "shop", "food"));
                    break;
                case "garden":
                    Link(key, "窗台花园", pet.Garden is not { } plant ? "播种与浇水" :
                        plant.End <= pet.Now.ToUnixTimeMilliseconds() ? "可以收获了" : "香草生长中", new StockArt("pot"), () => Go(13, "workTab", "plant"));
                    break;
                case "clock":
                    Link(key, "专注与日程", pet.FocusTimer == null ? "待办与提醒" : "查看计时", new StockArt("bell"), () => Go(16));
                    break;
            }
        }
        return links;
    }

    void Pat()
    {
        if (pet.Trip != null) return;
        int old = pet.State.Mood;
        pet.Pat();
        int amount = pet.State.Mood - old;
        patReply = amount > 0 ? $"往你手心里蹭了蹭。心情 +{amount}。" :
            old >= 100 ? "舒服地眯起眼睛，又往你这边挪了挪。" : "还想再蹭一下。等会儿再加心情。";
        replyUntil = pet.Now.AddMinutes(3);
        if (page == 3) roomReply = patReply;
        if (page == 0 && pet.Current != null) Notify(patReply);
        Refresh(true, page == 3 ? "room.pat" : "pat");
    }
}
