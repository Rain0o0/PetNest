using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string? destination;
    string? recipe;
    string craftKind="all", craftQuery="";
    string? shopping;

    void Travel()
    {
        string tab = Get<string>("journeyTab");
        var letters = pet.Letters();
        book.Keep(letters);
        if (tab != "plan" || pet.Trip != null) itinerary = null;
        if (tab != "mail") { mailFilter = ""; mailPage = 0; }
        if (tab == "circuit") { SurveyMenu(); return; }
        if (tab == "scraps") { Scrapbook(); return; }
        if (tab == "requests") { RequestList(); return; }
        if (list.Children[0] is not WrapPanel tools) return;
        tools.Children.Add(Filter("巡访册",false,()=>Circuits(),"circuit.open"));
        tools.Children.Add(Filter($"沿途剪贴簿  {book.Tides.Findings.Count}/48", false, OpenScraps, "scraps.open"));
        int complete = RouteStory.Shelf.Count(a => a.Stops.All(t => t.Found(book.Tides.Findings)));
        tools.Children.Add(Filter($"寻景路线  {complete}/4", false, OpenRequests, "route.request"));
        if (tab == "mail") { ReadTravelMail(letters); return; }
        if (tab == "album") { TravelAlbum(); return; }
        if (tab != "plan") return;
        if (pet.Trip is { } trip)
        {
            var route = pet.Book.Routes.Values.FirstOrDefault(r => r.Name == trip.Name);
            if (route != null) OnTheRoad(trip, route);
            return;
        }
        if (itinerary != null) { TicketPage(itinerary); return; }
        Suitcase(Get<string>("tier"));
    }

    void RecipePage(string id)
    {
        if (planning != id) planning = null;
        recipe = id;
        craftKind="all";
        craftQuery="";
        Go(13, "workTab", "make");
    }

    static readonly Dictionary<string, string> HowTo = new()
    {
        ["cracker"] = "面团压薄，切成方片。表面扎几排小孔，烤出来不容易鼓包。",
        ["eggroll"] = "鸡蛋摊成薄片，撒上切碎的香草，沿着边卷紧。",
        ["soymilk"] = "浸好的黄豆磨成细浆，过滤后充分煮熟，趁热装杯。",
        ["lime"] = "取一半水果榨汁，一半切片，沿杯壁倒入气泡水。",
        ["peach"] = "果干切碎铺在杯底。冷却后的奶冻翻过来，果粒正好在最上面。",
        ["sandwich"] = "烤好两片面包，夹入切碎的熟鸡蛋，沿对角线切开。",
        ["plum"] = "茶汤放凉，添上一小把果干，给杯底留一点回甘。",
        ["miso"] = "黄豆焖软了再下汤，盛碗后加米饭和香草。",
        ["cocoa"] = "把坚果烘香磨碎，和可可一起拌进热牛奶。",
        ["noodle"] = "鸡蛋面擀成薄片切条，煮好后用新鲜香草拌匀。",
        ["chowder"] = "留一小勺玉米粒，其余与牛奶打成浓汤，盛出后再撒上玉米和香草。",
        ["pilaf"] = "坚果切成两种大小，碎的和米一起焖，大的出锅时再撒上。",
        ["picnic"] = "饭团单独包好，另一层放水果干和玉米，拎起来时不容易压扁。",
        ["pinwheel"] = "纸张沿对角线剪到中心附近，隔一角向内折，留一点转动的空隙。",
        ["bookmark"] = "厚纸裁成窄条，给穿线孔留够边距。棉线对折，绕出短流苏。",
        ["soap"] = "陶泥捏成浅托，边缘留一道沥水槽，放入裹好香草的香皂。",
        ["pouch"] = "香草晾干，棉布反面缝好再翻过来，装到七分满后抽紧袋口。",
        ["shellbox"] = "木壳内固定黄铜机芯，合上盖试转一圈，玻璃珠留作旋钮。",
        ["knit"] = "两端织紧，中段稍松，最后把布标缝到靠近围巾末端的位置。",
        ["snow"] = "木座上固定玻璃罩，用一圈黄铜片压住边沿。细线剪碎，做成落雪。",
        ["spin"] = "把木片修成圆盘，转轴穿过中心。在桌上试转，调到不往一边偏。",
        ["ring"] = "底板上立起短木柱，棉线编圈，圈的内径要比木柱大一指。",
        ["whistle"] = "陶泥捏成中空的腔体，留好气道和指孔，在表面压出一片叶纹。",
        ["maze"] = "木条围成窄道，拐角要比玻璃珠略宽。封顶前先滚一遍。",
        ["pennants"] = "布片裁成三角，照颜色间隔排好。沿上边折出一道穿线的缝。",
        ["prints"] = "把叶脉拓到薄纸上，蓝墨铺满留白之外的部分，压平后再装框。",
        ["skymap"] = "按季节画出星区，黄铜圈上标出时刻，中心转轴留在北天极。",
        ["starclock"] = "木片磨出圆形表盘，把月相刻度放在外圈，玻璃珠标出满潮的位置。",
        ["globe"] = "先把经纬网描在纸上，剪成细长的瓣，再从赤道向两极贴合。",
        ["greenbox"] = "拼好木框，装上透明窗。靠背板的位置留给最高的香草。",
        ["jukebox"] = "木板做成箱体，黄铜转盘旁装上唱臂，细线连起升降机构。",
        ["tube"] = "三层纸错开接缝卷成筒，外面包布。画稿入筒前先垫一层纸。",
        ["net"] = "用两根棉线轮流打结，网眼在底部收密，最后绑到木柄上。",
        ["tongs"] = "黄铜片弯成两条钳臂，在夹口贴两块软木，避免磨花表面。",
        ["lupe"] = "两片玻璃前后对准，黄铜圈做镜框。折回手柄时，镜面正好藏进保护套。",
        ["case"] = "木盒内铺两层棉布，给物件的四角各留一小块软垫。",
        ["riceball"] = "把香草切碎拌进米饭，手心沾水，捏出一个圆角三角形。",
        ["tea"] = "稍微揉开香草，与茶叶一起冲泡。",
        ["bento"] = "把饭团和苹果分在两层，盖上盒盖前添一片香草。",
        ["postcard"] = "把叶片夹在两张纸之间压平。翻开时，沿着叶脉描一圈。",
        ["boat"] = "先折船底，再用第二张纸做帆。成品可在纪念展寄出。",
        ["bell"] = "调整玻璃珠之间的距离，使木片摆动时先后碰响两颗珠子。",
        ["frame"] = "两块木片拼出方角，嵌一颗玻璃珠，给照片留一圈窄边。",
        ["bouquet"] = "三枝香草错开高低，棉线绕两圈，扎成禾喜欢的小花束。",
        ["badge"] = "沿着木片刻一条小船走过的路，用玻璃珠标出终点。",
        ["lantern"] = "把纸糊在木架上，等棱角干透，再用棉线穿过灯顶。"
    };

    bool SingleCopy(Recipe r) => pet.Book.Stock[r.Id].Kind is "decor" or "gear" or "toy" && r.Id is not ("frame" or "bell" or "lantern");

    void Workshop()
    {
        string tab = Get<string>("workTab");
        if(tab!="make"){craftQuery="";craftKind="all";recipe=planning=null;}
        if (tab != "task") checkOffer = null;
        if (tab == "plant") { Garden(); return; }
        if (tab == "task")
        {
            CommissionBoard();
            return;
        }
        if (tab != "make") return;
        hint.Text="材料栏显示可用量和所需量。中途结束制作会退回材料。";
        list.Children.RemoveRange(1, list.Children.Count - 1);
        bool Trained(Recipe r) => pet.State.Skills.GetValueOrDefault(r.Skill) >= r.Level;
        bool InStock(Recipe r) => r.Inputs.All(p => pet.Free(p.Key) >= p.Value);
        int ready = pet.Book.Recipes.Values.Count(r => Trained(r) && InStock(r) && !Made(r));
        var prices = pet.Offers();
        var total=Text("",14,"Ink",true);
        Name(total,"匹配的配方数","craft.count");
        AutomationProperties.SetLiveSetting(total,AutomationLiveSetting.Polite);
        var matches=new List<(string Terms,FrameworkElement Row,FrameworkElement? Divider)>();
        var note=Text("",13,"Hint");
        Name(note,"当前分类没有匹配的配方","craft.empty");
        void Narrow(string value)
        {
            craftQuery=value;
            var words=value.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            int count=0;
            foreach(var (terms,row,divider) in matches)
            {
                bool found=words.All(w=>terms.Contains(w,StringComparison.OrdinalIgnoreCase));
                row.Visibility=found?Visibility.Visible:Visibility.Collapsed;
                if(divider!=null)divider.Visibility=found && count>0?Visibility.Visible:Visibility.Collapsed;
                if(found)count++;
            }
            total.Text=words.Length==0 && craftKind=="all"?$"配方 {pet.Book.Recipes.Count}　可制作 {ready}":$"匹配 {count} / {matches.Count} 份配方";
            note.Text=matches.Count==0 ? "暂无可制作的配方。点「全部」查看等级和材料要求。" : "没找到配方。试试材料名或切换分类。";
            note.Visibility=count==0?Visibility.Visible:Visibility.Collapsed;
        }
        var search=LookupField(craftQuery,"搜配方、材料或技能","craft",value=>
        {
            Narrow(value);
            if(guides.TryGetValue(host,out var helper))helper.RefreshTargets();
        });
        var actions=Flow(search,Cmd("去补材料", () => { shopping = null; Go(3, "shop", "material"); }));
        Add(new Pair(total,actions,150,6) { Margin = new Thickness(0,4,0,7) });
        bool Made(Recipe r)=>SingleCopy(r) && pet.State.Inventory.GetValueOrDefault(r.Id)>0;
        bool Match(Recipe r)=>craftKind switch
        {
            "all"=>true,"ready"=>Trained(r) && InStock(r) && !Made(r),_=>pet.Book.Stock[r.Id].Kind==craftKind
        };
        var kinds=Flow();
        foreach(var (key,label) in new[]{("all","全部"),("ready","可制作"),("food","食物"),("gift","礼物"),("toy","玩具"),("decor","摆件"),("gear","装备")})
            kinds.Children.Add(Filter(label,craftKind==key,()=>{craftKind=key;planning=recipe=null;Refresh();},"craft.filter."+key));
        kinds.Margin=new Thickness(0,0,-6,4);
        Add(kinds);
        if (planning != null && pet.Book.Recipes.TryGetValue(planning, out var goal)) PlanCard(goal, prices);
        var rows = new StackPanel();
        foreach (var r in pet.Book.Recipes.Values.Where(Match).OrderByDescending(r => r.Id == (planning ?? recipe))
            .ThenByDescending(Trained).ThenByDescending(r => Trained(r) && InStock(r)).ThenBy(r => r.Level))
        {
            var item = pet.Book.Stock[r.Id];
            bool level = Trained(r);
            string amounts = string.Join("　", r.Inputs.Select(k => $"{pet.Book.Stock[k.Key].Name} {pet.Free(k.Key)}/{k.Value}"));
            var need = NeedsFor(r, 1, false, prices);
            var missing = need.Ready ? 0 : 1;
            string cost = need.Ready ? "材料齐了" : need.Cost is long value ? $"补齐约 {Rules.Money(value)} 贝壳" : "部分材料暂无报价";
            string effect = r.Id switch
            {
                "tea" => "饮用后" + item.Effect,
                "riceball" or "bento" => "食用后" + item.Effect,
                "boat" => "赠礼或寄便笺 · 心情 +5",
                _ => item.Effect
            };
            effect=effect.Replace("饱腹+","饱腹 +").Replace("心情+","心情 +").Replace("精力+","精力 +");
            var name = new WrapPanel();
            name.Children.Add(Text(item.Name + "　", 16, "Ink", true));
            name.Children.Add(Text(effect, 12, "Mint", true));
            string status = $"{pet.Book.Skills[r.Skill]} {r.Level} 级　制作 {r.Minutes} 分钟　消耗 2 精力";
            var details = Stack(name, Text(status, 12, "Hint", false, 2),
                Text(amounts + "　" + cost, 13, level && missing == 0 ? "Mint" : "Hint", false, 4));
            var button = Cmd(!level ? "学" + pet.Book.Skills[r.Skill] : missing > 0 ? "看缺的材料" : pet.Current == null ? "开始制作" : "有活动在进行", () =>
            {
                if (!level) Go(1, "skill", r.Skill);
                else if (missing > 0) ShoppingFor(r.Id, false);
                else pet.Craft(r.Id);
            }, level && missing == 0 && pet.Current == null, "craft." + r.Id);
            button.IsEnabled = pet.Current == null || !level || missing > 0;
            if(Made(r))
            {
                button.Content="已拥有";button.IsEnabled=false;
                button.ToolTip="背包里已有这件物品。";
            }
            Name(button, button.Content + "：" + item.Name, "craft." + r.Id);
            var plan = Cmd("备料", () =>
            {
                if (planning != r.Id) { portions = 1; makeRice = false; }
                planning = r.Id;
                Refresh(false, SingleCopy(r)?"material.close":"material.amount." + portions);
            }, id: "material.plan." + r.Id);
            if(Made(r)) plan.Visibility=Visibility.Collapsed;
            Name(plan, "计算备料：" + item.Name, "material.plan." + r.Id);
            if (r.Id == recipe && planning == null) details.Children.Add(Text(HowTo[r.Id], 13, "Hint", false, 4));
            var divider=rows.Children.Count==0?null:Rule(9);
            if(divider!=null)rows.Children.Add(divider);
            var line = new Pair(ProductLabel(r.Id, details), Flow(plan, button), 252, 8);
            Name(line, item.Name + "配方", "workshop.recipe." + r.Id);
            matches.Add(($"{item.Name} {effect} {status} {amounts}",line,divider));
            rows.Children.Add(line);
        }
        rows.Children.Add(note);
        Narrow(craftQuery);
        Add(Paper(rows, 16));
    }

    // 复用面板时钟，进入发芽、抽叶、成熟阶段时才重绘操作区。
    void Garden()
    {
        var plant=pet.Garden;
        long now=pet.Now.ToUnixTimeMilliseconds();
        var fast=Detach(FindAction(list,"快进至成熟"));
        list.Children.RemoveRange(1,list.Children.Count-1);
        hint.Text="离线也会生长。每盆可浇一次水，最多提早 15 分钟收获。";
        bool pot=pet.Free("pot")>0,seed=pet.Free("seed")>0;
        void Tend(string action)
        {
            int seen=generation;
            pet.Tend(action);
            if(seen==generation)Refresh(true);
        }
        if(plant==null)
        {
            if(pot && seed)
            {
                Add(Paper(Entry("soil","播一盆香草",$"花种 {pet.Free("seed")} 包。每次用一包，花盆可以重复使用。",
                    Cmd("播种",()=>Tend("plant"),true))));
            }
            else
            {
                string needs=!pot && !seed?"花盆和花种":!pot?"花盆":"一包花种";
                var buy=Flow();
                if(!pot) Append(buy,Cmd("看花盆",()=>Go(3,"shop","decor"),true));
                if(!seed) Append(buy,Cmd("看花种",()=>Go(3,"shop","material"),pot));
                Add(Paper(Entry("soil","还差"+needs,GardenBill(pet.Offers()),buy)));
            }
        }
        else
        {
            int Stage(long time) => time>=plant.End?3:time-plant.Start>=3600000?2:time-plant.Start>=900000?1:0;
            int stage=Stage(now);
            if(stage==3)
                Add(Paper(Entry("green","香草成熟了","这一盆能收两份香草。",Cmd("收获",()=>Tend("harvest"),true))));
            else
            {
                var bar=new ProgressBar{Height=6, Maximum=1, Margin=new Thickness(0,12,0,0)};
                bar.SetResourceReference(Control.ForegroundProperty,"Mint");
                bar.SetResourceReference(Control.BackgroundProperty,"Frost");
                Name(bar,"香草生长进度","plant.progress");
                string phase=stage==0?"刚播下种子":stage==1?"小芽冒头了":"叶子展开了";
                var line=Text("",13,"Hint",false,3);
                Name(line,"距离香草成熟","plant.remaining");
                FrameworkElement action=plant.Watered?Text("已浇水",13,"Mint",true):Cmd("浇水",()=>Tend("water"),true);
                var body=Stack(IconRow(stage==0?"soil":"green",Stack(Text(phase,15,"Ink",true),line),action),bar);
                var due=DateTimeOffset.FromUnixTimeMilliseconds(plant.End).ToLocalTime();
                if(!plant.Watered) action.ToolTip="浇一次水，最多提前 15 分钟成熟。";
                int seen=generation,previous=-1;
                bool queued=false;
                void Update()
                {
                    var t=pet.Now.ToUnixTimeMilliseconds();
                    if(Stage(t)!=stage && !queued)
                    {
                        queued=true;
                        host.Dispatcher.InvokeAsync(()=>{if(seen==generation && page==13)Refresh(true);});
                    }
                    int left=(int)Math.Ceiling(Math.Max(0,plant.End-t)/60000.0);
                    if(left==previous)return;
                    previous=left;
                    bar.Value=Math.Clamp((t-plant.Start)/(double)Math.Max(1,plant.End-plant.Start),0,1);
                    line.Text=$"预计 {due:MM/dd HH:mm} 成熟，还需 {Duration(left)}。";
                }
                Update();
                stockTimers.Add(Update);
                Add(Paper(body));
                if(fast!=null){fast.Margin=new Thickness(0,0,0,10);Add(fast);}
            }
        }
        int herb=pet.Free("herb");
        var recipes=Flow(Cmd("香草茶",()=>RecipePage("tea")),Cmd("饭团",()=>RecipePage("riceball")),Cmd("花束",()=>RecipePage("bouquet")));
        Add(Paper(Entry("green",$"香草　{herb} 份",plant==null?"两小时成熟，每盆收两份。":"每次收获两份香草。",recipes)));
    }

    void Storefront()
    {
        string tab = Get<string>("shop");
        if (tab != "全部") shopping = null;
        if (tab == "room") Room();
        if (tab is "room" or "exhibit")
        {
            if (tab == "exhibit" && !pet.Modules.TripsEnabled && FindAction(list, "去旅行") is { } travel)
            {
                travel.Visibility = Visibility.Collapsed;
                if (Parts<TextBlock>(list).FirstOrDefault(t => t.Text.StartsWith("完整旅行有机会")) is { } why)
                    why.Text = "旅行已暂停。在「今天 → 玩法设置」启用旅行后，可带回纪念物。";
            }
            ShelfNavigation(tab, null);
            return;
        }
        var rows = list.Children.OfType<Border>().ToArray();
        var offers = pet.Offers();
        var town = pet.Town;
        var payment = pet.Modules.MoneyEnabled ? Get<string>("payFrom") : "wallet";
        long budget = payment switch
        {
            "bank" => town.Bank - town.Reserved,
            "credit" or "split" => town.Card.Available(town.Day),
            _ => town.Wallet
        };
        var lookup = new Dictionary<string, Border>();
        var buyable = new HashSet<string>();
        foreach (var row in rows)
        {
            string? heading = Parts<TextBlock>(row).FirstOrDefault()?.Text;
            var item = pet.Book.Stock.Values.FirstOrDefault(g => heading == g.Name || heading?.StartsWith(g.Name + "   × ", StringComparison.Ordinal) == true);
            if (item == null) continue;
            lookup[item.Id] = row;
            var buy = Parts<Button>(row).FirstOrDefault(b => b.Content is string text && text.EndsWith(" 贝壳 · 买", StringComparison.Ordinal));
            var quantity = Parts<TextBox>(row).FirstOrDefault();
            if (quantity != null)
            {
                Name(quantity, item.Name + (tab == "bag" ? "回收数量" : "购买数量"), "quantity." + item.Id);
                quantity.ToolTip = "数量 1 至 99";
            }
            if (buy == null || !offers.TryGetValue(item.Id, out long price)) continue;
            bool excluded = payment is "credit" or "split" && !Billing.CanDefer(item);
            bool allowed = buy.IsEnabled && !excluded;
            if (allowed && budget >= price) buyable.Add(item.Id);
            void Amount()
            {
                bool valid = int.TryParse(quantity?.Text.Trim() ?? "1", System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int amount) && amount is >= 1 and <= 99;
                string sum = Rules.Money(valid ? price * amount : price);
                string text = valid ? $"购买 · {sum} 贝壳" : "填 1 至 99 件";
                buy.IsEnabled = valid && allowed && budget >= price * amount;
                buy.Content = excluded ? "不支持赊购" : !valid || buy.IsEnabled ? text :
                    budget < price * amount ? $"差 {Rules.Money(price * amount - budget)} 贝壳" : "暂不可买";
                if (buy.IsEnabled) Primary(buy);
                else
                {
                    buy.SetResourceReference(Control.BackgroundProperty, "Frost");
                    buy.SetResourceReference(Control.ForegroundProperty, "Hint");
                }
                Name(buy, buy.IsEnabled ? $"购买{item.Name}，{sum} 贝壳" : $"{item.Name}，{buy.Content}", "buy." + item.Id);
                buy.ToolTip = excluded ? "仅部分摆件支持赊购。这件商品可改用钱包或银行活期。" :
                    !valid ? "数量要填 1 到 99 之间的整数。" :
                    price * amount > budget ? $"总价 {sum} 贝壳，还差 {Rules.Money(price * amount - budget)} 贝壳。" :
                    !allowed ? "这件商品不能用当前方式付款。" : $"单价 {Rules.Money(price)} 贝壳，"+(payment=="wallet"?"点击直接从钱包支付。":"付款前可核对账单。");
                ToolTipService.SetShowOnDisabled(buy, true);
            }
            Amount();
            if (quantity != null) quantity.TextChanged += (_, _) => Amount();
        }
        var pinned = new HashSet<string>();
        if (shopping != null && pet.Book.Recipes.TryGetValue(shopping, out var recipeInfo))
        {
            var plan = NeedsFor(recipeInfo, shoppingPlan ? portions : 1, shoppingPlan && makeRice, offers);
            var lack = plan.Items.Where(x => x.Short > 0).ToArray();
            int first = lookup.Values.Select(row => list.Children.IndexOf(row)).DefaultIfEmpty(list.Children.Count).Min();
            foreach (var missing in lack.Reverse())
            {
                if (!lookup.TryGetValue(missing.Item, out var row)) continue;
                pinned.Add(missing.Item);
                if (shoppingPlan && Parts<TextBox>(row).FirstOrDefault() is { } field) field.Text = missing.Short.ToString();
                list.Children.Remove(row);
                list.Children.Insert(first, row);
            }
            string missingText = lack.Length == 0 ? "材料齐了，可以回工坊看看。" :
                "还缺 " + string.Join("、", lack.Select(x => $"{pet.Book.Stock[x.Item].Name} × {x.Short}")) + "。";
            if (shoppingPlan && lack.Length > 0) missingText += "已预填缺口，逐项购买前请核对。";
            var note = Entry(IconFor(recipeInfo.Skill), $"做 {plan.Count} 份{pet.Book.Stock[recipeInfo.Id].Name}", missingText, Cmd("回到配方", () =>
            {
                shopping = null;
                if (!shoppingPlan) planning = null;
                RecipePage(recipeInfo.Id);
            }, id: "shopping.return"));
            list.Children.Insert(first, Paper(note));
        }
        ArrangeShelf(tab, lookup, offers, budget, pinned, buyable);
    }
}
