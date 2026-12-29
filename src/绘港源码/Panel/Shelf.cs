using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PetNest.Domain;
using PetNest.Application;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly (string Code, string Label)[] Shelves =
        [("food", "食物"), ("toy", "玩具"), ("decor", "摆件"), ("material", "材料"), ("gear", "装备"), ("gift", "礼物")];
    string shelfTab = "", shelfQuery = "", inventoryKind = "";
    bool withinBudget, specials;
    Func<string, long>? purchasedUnits;
    readonly List<Action> stockTimers=new();

    // 复用状态栏时钟，等待结束后原地启用玩具，背包的筛选和滚动位置保持不变。
    void WatchItem(Button button,PetNest.Contracts.Good item,string label,bool room)
    {
        long available=item.Kind=="toy" && pet.Last("use",item.Id) is {} log ? log.Time+PierMarket.Interval(item):0L;
        string? last=null;
        int value=-1;
        bool? away=null;
        void Update()
        {
            long wait=available>0?available-pet.Now.ToUnixTimeMilliseconds():0;
            string line=wait<=0?label:room?$"{label}（等 {Math.Ceiling(wait/60000d)} 分钟）":$"等 {Math.Ceiling(wait/60000d)} 分钟";
            if(line!=last) button.Content=last=line;
            int score=PierMarket.Value(item,pet.State);
            bool travel=pet.Trip!=null;
            bool allow=!travel && score<100 && wait<=0;
            if(button.IsEnabled!=allow) button.IsEnabled=allow;
            if(score==value && away==travel) return;
            away=travel;
            value=score;
            button.ToolTip=travel?"桌宠回来后可以使用。":PierMarket.Preview(item,pet.State)+
                (room && item.Use.Consume?$"，背包里有 {pet.Free(item.Id)} 份。":"");
        }
        ToolTipService.SetShowOnDisabled(button,true);
        Update();
        stockTimers.Add(Update);
    }

    public static void ItemClock(Window host)
    {
        if(live.TryGetValue(host,out var p) && p.page is 3 or 12 or 13)
            foreach(var update in p.stockTimers) update();
    }
    sealed record StockRow(string Id, string Group, string Tags, bool Affordable, Border Container, int Free, int Total, TextBlock Extra, string More, Button? Recipes);
    sealed record ShelfGroup(string Code, string Caption, Border Pane, TextBlock Header, TextBlock Legend, StockRow[] Rows);

    static string ShelfKind(string kind) => kind == "seed" ? "material" : kind;

    // 回收仅按未使用的购入批次计数，沿用当前档案的只读查询，不另开数据库。
    int Returnable(string id, int free)
    {
        if (free < 2) return free;
        if (purchasedUnits == null)
        {
            var store = typeof(Companion).GetField("store", Instance)?.GetValue(pet);
            var read = store?.GetType().GetMethod("Number", Instance, [typeof(string), typeof(object[])])
                ?.CreateDelegate<Func<string, object?[], long>>(store);
            if (read == null) return 1;
            purchasedUnits = item => read("SELECT unused FROM purchase_lots WHERE item=$0", [item]);
        }
        return (int)Math.Clamp(purchasedUnits(id), 0, free);
    }

    WrapPanel ShelfNavigation(string tab, Grid? search)
    {
        var filters = (WrapPanel)list.Children[0];
        var links = filters.Children.OfType<Button>().TakeLast(3).ToArray();
        bool browsing = tab is not ("bag" or "room" or "exhibit");
        var tabs = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        tabs.Children.Add(Filter("小铺", browsing, () => Go(3, "shop", "全部"), "shelf.shop"));
        foreach (var link in links)
        {
            filters.Children.Remove(link);
            tabs.Children.Add(link);
        }
        foreach (var tabButton in tabs.Children.OfType<Button>()) tabButton.Padding = new Thickness(9, 5, 9, 5);
        foreach (var filter in filters.Children.OfType<Button>())
        {
            filter.Padding = new Thickness(6, 5, 6, 5);
            filter.Margin = new Thickness(0, 0, 4, 6);
        }
        var band = Band(tabs, "小铺与收藏");
        band.Margin = new Thickness();
        Name(band, "小铺与收藏", "shelf.tabs");
        list.Children.RemoveAt(0);
        FrameworkElement head = search == null ? band : new Pair(band, search, 254, 8);
        head.Margin = new Thickness(0, 0, 0, 9);
        list.Children.Insert(0, head);
        return filters;
    }

    Grid SearchBox(Action update)=>LookupField(shelfQuery, "搜索名称或用途", "shelf", value=>{shelfQuery=value;update();});

    Grid LookupField(string value,string label,string group,Action<string> update)
    {
        var grid = new Grid { Width = 195, Height = 35, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        var input = Chrome.EditBox(new TextBox { Padding = new Thickness(29, 5, 27, 5), FontSize = 13, MaxLength = 48, Text = value });
        Name(input, label, group+".search");
        var placeholder = Text(label, 13);
        placeholder.IsHitTestVisible = false;
        placeholder.Margin = new Thickness(30, 0, 0, 0);
        var glass = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M 12 7 A 5 5 0 1 1 2 7 A 5 5 0 1 1 12 7 M 11 11 L 15 15"), StrokeThickness = 1.6,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0), IsHitTestVisible = false
        };
        glass.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Hint");
        var clear = Cmd("×", () => { input.Clear(); if (host.IsActive) input.Focus(); }, id: group+".clear");
        clear.ToolTip = "清除搜索";
        AutomationProperties.SetName(clear, "清除搜索");
        clear.HorizontalAlignment = HorizontalAlignment.Right;
        clear.Margin = new Thickness(0, 0, 3, 0);
        clear.Padding = new Thickness();
        clear.Width = 25;
        clear.MinHeight = 26;
        Secondary(clear);
        clear.FontSize = 17;
        grid.Children.Add(input);
        grid.Children.Add(placeholder);
        grid.Children.Add(glass);
        grid.Children.Add(clear);
        void Sync()
        {
            bool empty = input.Text.Length == 0;
            placeholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            clear.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        }
        input.TextChanged += (_, _) => { Sync(); update(input.Text); };
        input.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || input.Text.Length == 0) return;
            input.Clear();
            e.Handled = true;
        };
        Sync();
        return grid;
    }

    void ArrangeShelf(string tab, Dictionary<string, Border> lookup, Dictionary<string, long> offers, long budget, HashSet<string> priority, HashSet<string> buyable)
    {
        bool bag = tab == "bag";
        string context = (bag ? "bag" : "shop") + ":" + shopping;
        if (shelfTab != context)
        {
            shelfQuery = inventoryKind = "";
            withinBudget = specials = false;
            shelfMetric.Clear();
            shelfTab = context;
        }
        var groups = new List<ShelfGroup>();
        DockPanel? lamp = null;
        Border? rename = null;
        var result = Text("", 12);
        Name(result, "匹配数量", "shelf.count");
        AutomationProperties.SetLiveSetting(result, AutomationLiveSetting.Polite);
        var available = new CheckBox { Content = "只看可买", IsChecked = withinBudget, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        if (!SystemParameters.HighContrast) available.Style = Chrome.Get("IsleWeekly");
        Name(available, "仅显示当前付款方式能买一件的商品", "shelf.affordable");
        available.ToolTip = "只看当前付款方式能买到至少一件的商品";
        var sale = new CheckBox { Content = "特价", IsChecked = specials, FontSize = 13, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0,0,10,0), ToolTip = "只看今天降价的商品" };
        if (!SystemParameters.HighContrast) sale.Style = Chrome.Get("IsleWeekly");
        Name(sale,"只看特价","shelf.sale");
        var reset = Cmd("重置筛选", () => { shelfQuery = inventoryKind = ""; withinBudget = specials = false; shelfMetric.Clear(); Refresh(); }, id: "shelf.reset");
        var empty = Paper(new Pair(Text("当前分类没有符合条件的物品。", 14, "Ink"), reset), 13);
        Name(empty, "没有匹配的物品", "shelf.empty");
        void ApplyFilter()
        {
            Narrow();
            if (guides.TryGetValue(host, out var helper)) helper.RefreshTargets();
        }
        sale.Click += (_,_)=>{ specials=sale.IsChecked==true; ApplyFilter(); };
        available.Click += (_, _) => { withinBudget = available.IsChecked == true; ApplyFilter(); };
        void Narrow()
        {
            string[] words = shelfQuery.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            int count = 0;
            foreach (var group in groups)
            {
                int shown = 0, free = 0, owned = 0;
                long lowest = long.MaxValue, highest = 0;
                foreach (var item in group.Rows)
                {
                    bool match = (!bag || inventoryKind.Length == 0 || inventoryKind == item.Group) &&
                        (bag || !withinBudget || item.Affordable) &&
                        (bag || !specials || offers.TryGetValue(item.Id,out long low) && low<pet.Book.Stock[item.Id].Price*100) && words.All(x => item.Tags.Contains(x, StringComparison.OrdinalIgnoreCase));
                    item.Container.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                    if (!match) continue;
                    free += item.Free;
                    owned += item.Total;
                    if (offers.TryGetValue(item.Id, out long price))
                    {
                        lowest = Math.Min(lowest, price);
                        highest = Math.Max(highest, price);
                    }
                    item.Container.BorderThickness = new Thickness(0, shown == 0 ? 0 : 1, 0, 0);
                    shown++;
                }
                group.Header.Text = $"{group.Caption}   {shown} 种";
                group.Legend.Text = bag ? (owned > free ? $"可用 {free} 件，预留 {owned - free} 件" : $"共 {owned} 件")
                    : lowest < highest ? $"单价 {Rules.Money(lowest)}–{Rules.Money(highest)} 贝壳" : "";
                group.Pane.Visibility = shown > 0 ? Visibility.Visible : Visibility.Collapsed;
                count += shown;
            }
            result.Text = count == lookup.Count ? $"{count} 种" : $"{count} / {lookup.Count} 种";
            empty.Visibility = count == 0 && lookup.Count != 0 ? Visibility.Visible : Visibility.Collapsed;
            if (lamp != null && rename != null)
            {
                bool showLamp = groups.SelectMany(g => g.Rows).Any(r => r.Id == "lamp" && r.Container.Visibility == Visibility.Visible);
                lamp.Visibility = rename.Visibility = showLamp ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        var categories = ShelfNavigation(tab, lookup.Count == 0 ? null : SearchBox(ApplyFilter));
        var content = list.Children.Cast<UIElement>().Skip(1).ToList();
        list.Children.RemoveRange(1, list.Children.Count - 1);
        var rowIds = lookup.ToDictionary(x => x.Value, x => x.Key);
        var items = content.OfType<Border>().Where(rowIds.ContainsKey)
            .Select(b => StockEntry(rowIds[b], b, bag, offers, priority.Contains(rowIds[b]), buyable.Contains(rowIds[b]))).ToList();
        var tools = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        if (bag)
        {
            hint.Text = items.Count == 0 ? "在小铺购买或到工坊制作物品，成品会放进背包。" : "预留物品暂不能用。「回收」会卖给小铺，「收起」只把摆件移回背包。";
            var types = Shelves.Where(k => items.Any(x => x.Group == k.Code)).Prepend(("", "全部")).ToList();
            if (types.All(k => k.Item1 != inventoryKind)) inventoryKind = "";
            if (items.Count > 0)
            {
                tools.Children.Add(Text("背包库存", 13, "Hint", true, 6));
                foreach (var (code, label) in types)
                    tools.Children.Add(Filter(label, code == inventoryKind, () => { inventoryKind = code; Refresh(); }, "shelf.bag." + (code == "" ? "all" : code)));
            }
        }
        else
        {
            hint.Text = "特价和部分摆件每天换一批。";
            tools = categories;
        }
        if (items.Count != 0)
        {
            var end = bag ? (FrameworkElement)result : new Pair(result, Flow(sale,available), 48, 12);
            Add(new Pair(tools, end, bag ? 225 : 322, 6) { Margin = new Thickness(0, 0, 0, 4) });
        }
        lamp = content.OfType<DockPanel>().FirstOrDefault(x => Parts<TextBlock>(x).Any(t => t.Text.StartsWith("台灯的名字")));
        rename = content.OfType<Border>().FirstOrDefault(x => Parts<Button>(x).Any(b => b.Content as string == "改名"));
        foreach (var part in content)
        {
            if (part == lamp || part == rename || part is Border b && rowIds.ContainsKey(b)) continue;
            if (part is TextBlock msg && (msg.Text.StartsWith("普通品可填写数量") ||
                msg.Text.StartsWith("可用活期 ") || msg.Text.StartsWith("仅普通装饰 · 可赊购 "))) continue;
            if (part is WrapPanel row && Parts<TextBlock>(row).Any(t => t.Text.StartsWith("付款方式")))
            {
                if (FindAction(row, "活期借记") is { } bank)
                {
                    ButtonText(bank, "银行活期", "shelf.bank");
                    bank.ToolTip = "直接从活期扣款。目标罐里预留的钱不能用于购物。";
                }
                FrameworkElement note;
                var payment = Get<string>("payFrom");
                if (payment is "credit" or "split")
                    note = Text($"可赊购 {Rules.Money(budget)} 贝壳 · 需手动还款", 13, "Amber", true);
                else if (payment == "bank" && pet.Town.Reserved > 0)
                    note = Text($"可用 {Rules.Money(budget)} 贝壳 · 已预留 {Rules.Money(pet.Town.Reserved)}", 13, "Mint", true);
                else if (pet.State.Minor == 0 && payment == "wallet")
                {
                    var wage = Cmd($"看短班 · {Wage(pet.Book.Jobs["runner"])}", () => JobDetails("runner"), id: "shelf.wage");
                    wage.ToolTip = "查看车站递送的班次、精力和工资，不会自动开始。";
                    wage.Padding = new Thickness(9, 4, 9, 4);
                    note = Flow(Text("钱包为空", 12, "Hint", false, 5), wage);
                }
                else note = Text($"可用 {Rules.Money(budget)} 贝壳", 13, "Mint", true);
                bool expanded = Parts<Button>(row).Count() > 2;
                Add(new Pair(row, note, expanded ? 392 : 232, 6) { Margin = new Thickness(0, 0, 0, 3) });
            }
            else Add(part);
        }
        foreach (var (code, label) in Shelves.Prepend(("need", "清单缺口")))
        {
            var rows = items.Where(x => x.Group == code).OrderBy(x=>code=="gear" && PierMarket.Chance(x.Id)>0).ToArray();
            if (rows.Length == 0) continue;
            var header = Text(label, 13, "Mint", true);
            Name(header, label, "shelf.section." + code);
            var band = new DockPanel { Margin = new Thickness(2, 0, 2, 4) };
            var legend = Text("", 12);
            Name(legend, label + "汇总", "shelf.legend." + code);
            DockPanel.SetDock(legend, Dock.Right);
            band.Children.Add(legend);
            band.Children.Add(header);
            var box = Stack(band);
            foreach (var row in rows) box.Children.Add(row.Container);
            CompareHeader(code,rows,box,bag,offers,ApplyFilter);
            var pane = Paper(box, 12);
            pane.Padding = new Thickness(13, 10, 13, 3);
            Name(pane, label, "shelf.group." + code);
            groups.Add(new(code, label, pane, header, legend, rows));
            Add(pane);
        }
        Add(empty);
        if (lamp != null && rename != null)
        {
            var name = Parts<TextBox>(rename).FirstOrDefault();
            if (name != null) Name(name, "台灯名称", "shelf.lamp.name");
            if (rename.Child is UIElement edit)
            {
                rename.Child = null;
                lamp.Margin = new Thickness(0, 0, 0, 8);
                rename.Child = Stack(lamp, edit);
                Name(rename, "台灯名称", "form.lamp");
            }
            Add(rename);
        }
        Narrow();
    }

    DockPanel ProductLabel(string id, FrameworkElement lines)
    {
        var detail = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        var icon = new StockArt(id) { Width = 37, Height = 37, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        Name(icon, pet.Book.Stock[id].Name, "stock.art." + id);
        detail.Children.Add(icon);
        detail.Children.Add(lines);
        return detail;
    }

    StockRow StockEntry(string id, Border source, bool bag, Dictionary<string, long> offers, bool pending, bool affordable)
    {
        var product = pet.Book.Stock[id];
        string kind = ShelfKind(product.Kind);
        int total = pet.State.Inventory.GetValueOrDefault(id);
        int free = pet.Free(id);
        int sellable = 0;
        var tray = Parts<StackPanel>(source).First(p => p.Orientation == Orientation.Horizontal);
        var controls = tray.Children.OfType<FrameworkElement>().ToArray();
        tray.Children.Clear();
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        if (kind=="gift" && free>0 && bag)
        {
            var give=Cmd("送给桌宠",()=>
            {
                if(pet.Free(id)<1 || pet.Trip!=null || pet.State.Mood>=100) return;
                pet.Use(id);
                var actual=pet.Last("use",id)?.Detail;
                Refresh(true);
                if(actual!=null) Notify(product.Name+" · "+actual);
            },id:"shelf.give."+id);
            WatchItem(give,product,"送给桌宠",false);
            give.Margin=new Thickness(6,2,0,2);
            give.MinHeight=33;
            actions.Children.Add(give);
        }
        foreach (var control in controls)
        {
            control.Margin = new Thickness(6, 2, 0, 2);
            control.VerticalAlignment = VerticalAlignment.Center;
            if (control is TextBox quantity)
            {
                quantity.TextAlignment = TextAlignment.Center;
                quantity.Height = 33;
                quantity.Width = 49;
                quantity.Padding = new Thickness(4, 3, 4, 3);
            }
            if (control is Button action)
            {
                string label = action.Content as string ?? "";
                action.Style = buttonStyle;
                action.Padding = new Thickness(9, 5, 9, 5);
                action.MinHeight = 33;
                if (AutomationProperties.GetAutomationId(action) == "buy." + id)
                {
                    action.MinWidth = 122;
                }
                else if (label.StartsWith("回收") && controls.OfType<TextBox>().FirstOrDefault() is { } recycle)
                {
                    action.MinWidth = 102;
                    long value = pet.Recovery(product);
                    sellable = value > 0 ? Returnable(id, free) : 0;
                    int maximum = Math.Min(99, sellable);
                    recycle.ToolTip = $"可回收 {sellable} 件，每次最多 {maximum} 件。";
                    void Quote()
                    {
                        bool valid = int.TryParse(recycle.Text.Trim(), System.Globalization.NumberStyles.None,
                            System.Globalization.CultureInfo.InvariantCulture, out int count) && count >= 1 && count <= maximum;
                        action.IsEnabled = valid;
                        string price = Rules.Money(valid ? value * count : value);
                        action.Content = valid ? "回收 · " + price : maximum == 0 ? "不可回收" :
                            count > maximum ? $"最多 {maximum} 件" : "请填正整数";
                        action.ToolTip = valid ? $"回收 {count} 件可得 {price} 贝壳，确认后扣除库存。" : $"仅回收小铺购入且未使用的部分。本次可回收 {maximum} 件。";
                        ToolTipService.SetShowOnDisabled(action, true);
                        Name(action, $"回收{product.Name}，" + action.Content, "shelf.sell." + id);
                    }
                    recycle.TextChanged += (_, _) => Quote();
                    Quote();
                }
                else
                {
                    Name(action,label+product.Name,"shelf.use."+id);
                    if(kind is "food" or "toy") WatchItem(action,product,label,false);
                }
            }
            actions.Children.Add(control);
        }
        var name = Text(product.Name, 15, "Ink", true);
        var summary = product.Effect.Replace("饱腹+","饱腹 +").Replace("心情+","心情 +").Replace("精力+","精力 +");
        if(kind=="toy" && id is "ball" or "kite") summary=$"心情 +{product.Use.Delta} · 间隔 10 分钟";
        if(kind=="gear" && PierMarket.Chance(id)==0)
            summary="额外见闻 · "+string.Join("、",pet.Book.Routes.Values.Where(r=>r.Gear==id).Select(r=>r.Name));
        if(bag && product.Use.Stat!=null) summary=PierMarket.Preview(product,pet.State);
        bool sale=!bag && offers.TryGetValue(id,out long markdown) && markdown<product.Price*100;
        if (!bag && offers.TryGetValue(id, out long price)) summary += "  ·  单价 " + Rules.Money(price);
        else if (bag && controls.OfType<TextBox>().Any()) summary += "  ·  回收单价 " + Rules.Money(pet.Recovery(product));
        if (total > free) summary += $"  ·  已预留 {total - free}";
        else if (bag && sellable < free && kind is "food" or "material" or "gift")
            summary += sellable > 0 ? $"  ·  可回收 {sellable} 件" : "  ·  不可回收";
        string owned = total == 0 ? "" : bag ? $"可用 {free} / {total}" : $"已有 {total}";
        var caption = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        caption.Children.Add(name);
        if(sale)
        {
            var tag=Text($"特价 · 原价 {product.Price}",12,"Amber",true);
            tag.Margin=new Thickness(10,2,0,0);
            Name(tag,tag.Text,"shelf.offer."+id);
            caption.Children.Add(tag);
        }
        if (owned != "")
        {
            var tally = Text(owned, 12, free < total ? "Amber" : "Mint", true);
            tally.Margin = new Thickness(10, 2, 0, 0);
            Name(tally, owned, "shelf.held." + id);
            caption.Children.Add(tally);
        }
        var summaryLine = Text(summary, 12);
        var extra=Text("",12,"Mint",true,2);
        extra.Visibility=Visibility.Collapsed;
        Name(extra,product.Name+"对比","shelf.extra."+id);
        var lines=Stack(caption,summaryLine,extra);
        var description = ProductLabel(id,lines);
        string use="",full="";
        Button? recipes=null;
        if(product.Use.Stat!=null) description.ToolTip=bag?product.Effect:PierMarket.Preview(product,pet.State);
        if(kind=="material")
        {
            var related=pet.Book.Recipes.Values.Where(r=>r.Inputs.ContainsKey(id)).Select(r=>pet.Book.Stock[r.Id].Name).ToArray();
            if(related.Length>0)
            {
                full="可制作："+string.Join("、",related);
                use=related.Length<=4?full:"可制作："+string.Join("、",related.Take(3))+$"等 {related.Length} 种";
                recipes=Cmd("查看配方",()=>
                {
                    craftQuery=product.Name;
                    craftKind="all";
                    recipe=planning=null;
                    Go(13,"workTab","make");
                },id:"shelf.recipes."+id);
            }
            else if(id=="seed")
            {
                use="一包花种种一盆香草。";
                recipes=Cmd("看花盆",()=>Go(13,"workTab","plant"),id:"shelf.recipes.seed");
            }
            if(recipes!=null)
            {
                Name(recipes,(string)recipes.Content+"："+product.Name,"shelf.recipes."+id);
                recipes.FontSize=12;
                recipes.MinHeight=27;
                recipes.Padding=new Thickness(8,3,8,3);
                recipes.Margin=new Thickness(0,4,0,0);
                recipes.Visibility=Visibility.Collapsed;
                lines.Children.Add(recipes);
            }
        }
        else if(kind=="gear")
        {
            int chance=PierMarket.Chance(id);
            var routes=pet.Book.Routes.Values.Where(r=>chance>0?PierMarket.Fits(id,r.Id):r.Gear==id).Select(r=>r.Name);
            if(chance>0)use="适用："+string.Join("、",routes);
            else use="带上这件装备，会遇到额外的沿途见闻。";
        }
        if(full.Length==0)full=use;
        if(full.Length>0)description.ToolTip=full;
        var shell = new Border
        {
            Padding = new Thickness(2, 7, 2, 7),
            Child = actions.Children.Count == 0 ? description : new Pair(description, actions, 175, 5)
        };
        shell.SetResourceReference(Border.BorderBrushProperty, "Line");
        Name(shell, product.Name, "shelf.item." + id);
        string tags = $"{product.Name} {product.Effect} {full} {summary} {(sale?"特价":"")} {Shelves.FirstOrDefault(t => t.Code == kind).Label} {id}";
        return new StockRow(id, pending ? "need" : kind, tags, affordable, shell, free, total,extra,use,recipes);
    }
}
