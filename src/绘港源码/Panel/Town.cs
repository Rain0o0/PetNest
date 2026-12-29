using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly Dictionary<string, string[]> Chatter = new()
    {
        ["ferry"] = ["我又在站台捡到一张问路的纸条。能帮我把最容易走错的地方画下来吗？",
            "沿着水边走一小段就好，看看旅客会在哪个路口停下。", "这里画一个圈吧。两条车线交会的地方，外地人最容易坐反。", "最后那页留给远方。等你带回一枚远行的路线章，这册地图就齐了。"],
        ["green"] = ["花房里的苗太多，窗户却不够。你家窗台能分一点阳光给它们吗？",
            "先种一盆香草。别担心，出门几天它也不会枯。", "想把香草扎成一束，留给今天最后一位客人。", "来玻璃花园看看吧，靠近窗户的叶子都朝着同一边。"],
        ["tower"] = ["灯罩换下来了，蓝玻璃还闪着光。我舍不得扔，想给它办个小展。",
            "去一趟灯塔小岛吧。要是捡到蓝玻璃片，记得带回来。", "借我展出那片蓝玻璃好吗？它仍然归你。", "还差一段声音。我想在展柜旁挂一只你亲手做的风铃。"],
        ["kitchen"] = ["有一年我坐船回家，口袋里装着妈妈做的便当。你觉得里面会有什么？",
            "先尝一口柑橘果酱吧。酸不酸？", "怎么把水果带上船，又不弄湿米饭？学堂有一节旅行便当课。", "让我尝尝你的双层便当。要是还有一盒，正好赶上末班船。"],
        ["sound"] = ["我写到第三小节就停笔了，好像少了一种声音。陪我出去听一听？",
            "先听一场雨吧。屋檐下的滴答声最适合数拍子。", "听说回声山谷里，唱一句会有人替你接下半句。", "把雨声和回声写进海边组曲。最后那一拍留给汽笛。"],
        ["library"] = ["昨天收店，一阵风吹散了书签。我照着借阅单找，却多出一本书。",
            "能来编一班目录吗？我想知道是不是哪本书登记了两次。", "你也看见 A03 了？把那张原始工单翻出来对照一下。", "借书人替我们把书签一张张捡回来了。一起写封回信吧。"]
    };

    void StoryOf(string id)
    {
        Set("area", "neighbours");
        Set("inspected", id);
        Go(14);
    }

    void Town()
    {
        string area = Get<string>("area");
        if (area == "dream" && !pet.Modules.TripsEnabled)
        {
            area = "walk";
            Set("area", area);
            visiting = null;
        }
        string? inspected = Get<string?>("inspected");
        bool onMap = area == "walk";
        bool story = area == "neighbours";
        var native = list.Children.Cast<UIElement>().Skip(1).ToArray();
        list.Children.Clear();
        if (area == "relay")
        {
            DeliveryPage();
            return;
        }
        if (onMap && visiting is Ticket t)
        {
            Play(t);
            return;
        }
        var tabs = new ActionRows();
        foreach (var (key, label) in new[] { ("walk", "逛小镇"), ("neighbours", "居民故事"), ("visit", "今日来客"),
            ("week", "七日周报"), ("album", "收藏与兴趣"), ("dream", "旅行愿望") })
        {
            if (key == "dream" && !pet.Modules.TripsEnabled && key != area) continue;
            tabs.Children.Add(Filter(label, key == area, () =>
            {
                visiting = null;
                Go(14, "area", key);
            }, "area." + key));
        }
        Add(Band(tabs, "港湾镇分区"));
        if (onMap) { Walk(); return; }

        var d = pet.Community;
        hint.Text = LocalSky()+$"　今天来串门的是{pet.Book.People[d.Visitor].Name}。";
        string header=hint.Text;
        relayLight=()=>{ if(hint.Text==header) hint.Text=header=LocalSky()+$"　今天来串门的是{pet.Book.People[pet.Community.Visitor].Name}。"; };
        if (story && inspected == null)
        {
            var stories = pet.Neighbourhood();
            hint.Text = $"居民回信　{stories.Count(s => s.Status == "done")} / {stories.Count}　暂停后可从上次的进度继续。";
            var rows = new StackPanel();
            foreach (var s in stories.OrderByDescending(s => s.Ready).ThenBy(s => s.Status == "active" ? 0 : s.Status == "done" ? 2 : 1))
            {
                var n = s.Person;
                string state = s.Status switch
                {
                    "done" => $"已收到「{n.Reward}」",
                    "paused" => $"暂时搁下　{s.Stage}/{n.Steps.Length}",
                    "active" => $"{s.Stage}/{n.Steps.Length}　{n.Steps[s.Stage].Label}",
                    _ => $"{n.Role}　熟悉度 {d.Ties.GetValueOrDefault(n.Id)}"
                };
                var button = Cmd(s.Ready ? "去回话" : s.Status switch
                {
                    "done" => "读回信", "active" => "看进展", "paused" => "接着聊", _ => "听听看"
                }, () => StoryOf(n.Id), s.Ready, "story." + n.Id);
                if (rows.Children.Count > 0) rows.Children.Add(Rule());
                rows.Children.Add(IconRow(n.Id, Stack(Text($"{n.Name}　{n.Title}", 15, "Ink", true),
                    Text(s.Status == "new" ? $"「{Chatter[n.Id][0]}」" : state, 13, "Hint", false, 3)), button));
                Name(button, button.Content + "：" + n.Name + "的故事", "story." + n.Id);
                button.ToolTip = state;
            }
            Add(Paper(rows, 18));
            return;
        }

        if (story && inspected != null)
        {
            var s = pet.Neighbourhood().Single(a => a.Person.Id == inspected);
            var n = s.Person;
            var place = Letters.Find(n.Id);
            string words = s.Status switch
            {
                "done" => $"「{n.Reward}」已经收进了收藏册。",
                "new" => $"「{Chatter[n.Id][0]}」",
                _ => $"「{Chatter[n.Id][s.Stage + 1]}」"
            };
            hint.Text = $"{n.Role} {n.Name}　熟悉度 {d.Ties.GetValueOrDefault(inspected)}　{place.Place}";
            Add(Paper(Stack(IconRow(inspected, Text($"{n.Name}　{n.Title}", 17, "Ink", true),
                Cmd("返回居民", () =>
                {
                    QueueTarget(host, "story." + n.Id);
                    Go(14, "area", "neighbours");
                }, id: "story.back")),
                Text(place.Greeting, 13, "Hint", false, 8), Text(words, 14, "Ink", false, 5),
                Text(s.Status == "done" ? "回信已收到。" :
                    $"办完会收到「{n.Reward}」。" + (n.Steps.Skip(s.Stage).Any(step=>step.Test=="gift") ? "送礼前可以核对要送的物品。" : ""),
                    12, "Mint", false, 7)), 18));
            var steps = new StackPanel();
            for (int j = 0; j < n.Steps.Length; j++)
            {
                bool current = j == s.Stage && s.Status == "active";
                bool done = j < s.Stage;
                string ready=n.Steps[j].Test switch
                {
                    "gift"=>"可以送礼", "show"=>"可以展出", "taste"=>"可以试吃",
                    "letter"=>"可以寄信", "proof"=>"可以核对", _=>"可以回话"
                };
                if (j != 0) steps.Children.Add(Rule(8));
                steps.Children.Add(new Pair(Text($"{j + 1:00}　{n.Steps[j].Label}", 14, current ? "Mint" : "Ink", current),
                    Text(done ? "已办好" : current ? s.Ready ? ready : "正在办" : "待办", 12, done || current ? "Mint" : "Hint", true)));
            }
            Add(Paper(steps));
            foreach (var row in native.Skip(1 + n.Steps.Length))
            {
                if (s.Status == "active" && row is WrapPanel actions && actions.Children.Count > 0)
                {
                    var button = (Button)actions.Children[0];
                    var step = n.Steps[s.Stage];
                    if (s.Ready)
                    {
                        string prompt = step.Test switch
                        {
                            "gift" => "确认送礼", "show" => "同意展出", "taste" => "尝一勺果酱",
                            "letter" => "寄出感谢信", "proof" => "核对工单", _ => $"告诉{n.Name}"
                        };
                        button.Content = prompt;
                        Name(button, prompt, "story.advance");
                    }
                    else
                    {
                        var action = PrepareStep(step);
                        action.Margin = button.Margin;
                        actions.Children.RemoveAt(0);
                        actions.Children.Insert(0, action);
                        if (step.Test == "gift" && pet.Offers().TryGetValue(step.Target, out long price))
                        {
                            var gift = pet.Book.Stock[step.Target];
                            var see = Cmd($"去小铺看看 · {Rules.Money(price)} 贝壳", () => Go(3, "shop", gift.Kind), id: "story.buy");
                            see.Margin = button.Margin;
                            actions.Children.Insert(1, see);
                        }
                    }
                }
                Add(row);
            }
            return;
        }

        if (area == "visit")
        {
            var v = pet.Book.People[d.Visitor];
            var local = Letters.Find(v.Id);
            string state = d.Response switch
            {
                1 => $"聊完「{v.Title}」，{v.Name}挥挥手回去了。熟悉度 {d.Ties.GetValueOrDefault(v.Id)}。",
                -1 => $"和{v.Name}约好改天再见，熟悉度没变。",
                _ => $"「{Chatter[v.Id][0]}」"
            };
            hint.Text = "每天 04:00 更新。招待来客，熟悉度 +1；婉拒不扣分。";
            Add(Paper(Stack(IconRow(v.Id, Text($"{v.Name}   ·   {v.Role}", 16, "Ink", true),
                Cmd("看居民故事", () => StoryOf(v.Id), id: "visit.story")),
                Text(d.Response == 0 ? local.Greeting : $"今天的话题：{v.Title}", 13, "Hint", false, 8),
                Text(state, 14, "Ink", false, 5))));
            foreach (var item in native.Skip(1))
            {
                if (item is Border) continue;
                Add(item);
            }
            GuestDates(d.Day);
            return;
        }
        if(area=="dream"){TravelWish();return;}
        if(area=="week")hint.Text="统计近七天的活动，凌晨 4 点换日。纪念徽章按历次记录累计。";
        if (area == "album")
        {
            hint.Text="亲密度每天最多增加 10 点。每门学科的兴趣每天最多增加 1 点。";
            Add(Paper(Entry("mail", $"街坊的明信片　{book.Count} / 18", "明信片可以挂在小屋窗前。", Cmd("翻明信片册", Album, id: "album"))));
        }
        foreach (var item in native)
        {
            if (area == "week" && !pet.Modules.TripsEnabled)
                foreach (var button in Parts<Button>(item).Where(b => b.Content as string == "看足迹")) button.Visibility = Visibility.Collapsed;
            Add(item);
        }
    }

    Button PrepareStep(GoalStep step)
    {
        switch (step.Test)
        {
            case "lesson":
                string skill = pet.Book.Courses[step.Target].Skill;
                return Cmd("去学" + pet.Book.Skills[skill], () => Go(1, "skill", skill), true);
            case "job" or "proof":
                return Cmd("看图书编目", () => JobDetails("archive"), true);
            case "garden":
                return Cmd("去窗台花园", () => Go(13, "workTab", "plant"), true);
            case "craft" or "gift":
                return Cmd("看" + pet.Book.Stock[step.Target].Name + "的做法", () => RecipePage(step.Target), true, "story.recipe");
            default:
                string id = step.Test == "show" ? "islet" : step.Target;
                var route = pet.Book.Routes.GetValueOrDefault(id);
                if (!pet.Modules.TripsEnabled)
                {
                    var paused = Cmd("旅行已暂停", () => { });
                    paused.IsEnabled = false;
                    Add(Text("在「今天 → 玩法设置」恢复旅行，就能继续这段故事。", 13, "Amber", false, 0, 8));
                    return paused;
                }
                if (step.Test == "show") Add(Text("去灯塔小岛带回蓝玻璃片后再来。展出不消耗纪念物。", 13, "Mint", false, 0, 8));
                return Cmd(route == null ? step.Test == "near" ? "选散步路线" : "选远行路线" : "看" + route.Name, () =>
                {
                    Set("tier", route?.Tier ?? step.Test);
                    Get<HashSet<string>>("packed").Clear();
                    Set("upperLimit", "");
                    destination = route?.Id;
                    Go(12, "journeyTab", "plan");
                }, true);
        }
    }

    static Border Rule(double spacing = 12)
    {
        var line = new Border { Height = 1, Margin = new Thickness(0, spacing, 0, spacing) };
        line.SetResourceReference(Border.BackgroundProperty, "Line");
        return line;
    }
}
