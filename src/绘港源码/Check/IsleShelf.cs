using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Domain;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    IEnumerable<string> OnShelf() => All<Border>(body).Where(b => Id(b).StartsWith("shelf.item.") && b.Visibility == Visibility.Visible)
        .Select(b => Id(b)["shelf.item.".Length..]);

    void CatalogArt()
    {
        var wall = new UniformGrid { Columns = 6, Rows = 5, Background = (Brush)shell.FindResource("Paper") };
        HashSet<string> samples = [];
        foreach (var product in pet.Book.Stock.Values)
        {
            var icon = new StockArt(product.Id) { Width = 48, Height = 48 };
            icon.Measure(new Size(48,48));
            icon.Arrange(new Rect(0,0,48,48));
            var bitmap = new RenderTargetBitmap(48,48,96,96,PixelFormats.Pbgra32);
            bitmap.Render(icon);
            byte[] raster = new byte[48*48*4];
            bitmap.CopyPixels(raster, 48*4, 0);
            Require(raster.Distinct().Count() > 20 && samples.Add(Convert.ToBase64String(raster)), "empty or duplicate art " + product.Id);
            var caption = new TextBlock { Text = product.Name, FontSize = 13, TextAlignment = TextAlignment.Center, Margin = new Thickness(0,4,0,0),
                Foreground = (Brush)shell.FindResource("Ink") };
            wall.Children.Add(new StackPanel { Children = { icon, caption }, VerticalAlignment = VerticalAlignment.Center });
        }
        Standalone(wall, "stock", 588, 460);
        Console.WriteLine($"catalog: {samples.Count} distinct non-empty item illustrations");
    }

    internal void IsleShelf()
    {
        Go(3); Arrange(916,694);
        CatalogArt();
        var stock = pet.Offers();
        var original = OnShelf().ToHashSet();
        var all = original.Count;
        Require(all == stock.Count && original.SetEquals(stock.Keys), "catalog differs from offers: " + all + " vs " + stock.Count);
        Require(All<StockArt>(body).Count() == all && All<Border>(body).Count(b => Id(b).StartsWith("shelf.group.")) == 6, "item grouping");
        Require(Buttons.Where(b => Id(b).StartsWith("buy.")).All(b => !b.IsEnabled && Caption(b).StartsWith("差 ")), "insufficient wallet not signalled");
        foreach (var (tag, label) in new[] { ("food","食物"), ("toy","玩具"), ("decor","摆件"), ("material","材料"), ("gear","装备"), ("gift","礼物") })
        {
            Press(label);
            var kinds = stock.Keys.Where(id => pet.Book.Stock[id].Kind == tag || tag == "material" && pet.Book.Stock[id].Kind == "seed").ToHashSet();
            Require(kinds.Count > 0 && kinds.SetEquals(OnShelf()), "category " + label);
            Require(ReadLabel("shelf.section." + tag).Text == $"{label}   {kinds.Count} 种", "section count " + tag);
        }
        Press("食物");
        var natural=OnShelf().ToArray();
        Box("quantity.riceball").Text="4";
        foreach(string stat in new[]{"satiety","mood","energy"})
        {
            Hit("shelf.sort.food."+stat);
            int[] gains=OnShelf().Select(k=>PetNest.Tides.PierMarket.Recovered(pet.Book.Stock[k],pet.State,stat)).ToArray();
            Require(gains.Length==natural.Length && gains[0]>0 && gains.SequenceEqual(gains.OrderDescending()),"shelf stat order "+stat);
            Require(ReadLabel("shelf.extra."+OnShelf().First()).Text.Contains("每点") && Box("quantity.riceball").Text=="4","shelf price or draft");
            if(stat=="satiety")Picture("compare-food");
            Hit("shelf.sort.food."+stat);
            Require(OnShelf().SequenceEqual(natural),"clear order");
        }
        Press("材料");Hit("shelf.sort.material.use");
        Require(ReadLabel("shelf.extra.rice").Text.Contains("饭团"),"ingredient uses");
        Box("shelf.search").Text="饭团";
        Require(OnShelf().Contains("rice"),"recipe search");
        Hit("shelf.clear");
        Settle();
        Picture("compare-materials");
        Require(ReadLabel("shelf.extra.herb").Text.Length<37 && Has("shelf.recipes.herb"),"long or missing ingredient action");
        Hit("shelf.recipes.herb");Settle();
        Require(Box("craft.search").Text==pet.Book.Stock["herb"].Name && ReadLabel("craft.empty").Visibility==Visibility.Collapsed,"material to recipes");
        Go(3);
        Press("全部");
        Require(original.SetEquals(OnShelf()), "lost items after all categories");
        Flip(ToggleBox("shelf.affordable"));
        Require(!OnShelf().Any() && ReadLabel("shelf.count").Text == $"0 / {all} 种" && Has("shelf.reset"), "zero funds");
        Picture("not-affordable");
        Hit("shelf.reset");
        Box("shelf.search").Text = "食物 饱腹";
        var edible = OnShelf().ToList();
        Require(edible.Count > 1 && edible.All(k => pet.Book.Stock[k].Kind == "food" && pet.Book.Stock[k].Effect.Contains("饱腹")), "tag search");
        Tap("guide.open");
        Box("shelf.search").Text = " 米袋  "; Arrange(916,694);
        Require(OnShelf().SequenceEqual(["rice"]) && Id((FrameworkElement)ShellButton("guide.find.1").CommandTarget) == "quantity.rice", "guide in hidden row");
        Box("shelf.search").Text = "没有这种配料"; Arrange(916,694);
        Require(!OnShelf().Any() && !All<Button>(shell).Any(b => Id(b) == "guide.find.1"), "hidden guide");
        Tap("guide.close"); Hit("shelf.clear");
        Require(OnShelf().Count() == all && pet.State.Minor == 0 && pet.State.Inventory.Count == 0, "search charged");
        Press("我的背包");
        Require(HasCaption("回小铺") && !All<TextBox>(body).Any(b => Id(b) == "shelf.search"), "empty bag fields");
        Picture("empty-bag");
        Press("回小铺");
        pet.Start(pet.Book.Jobs["runner"]); Finish(); Refresh(); Arrange(916,694);
        Require(pet.State.Minor == 800, "first wage");
        Flip(ToggleBox("shelf.affordable"));
        var canAfford = pet.Offers().Where(t => t.Value <= pet.State.Minor).Select(t => t.Key).ToHashSet();
        Require(canAfford.SetEquals(OnShelf()), "affordable filter");
        Picture("affordable-light");
        Press("银行活期");
        Require(!OnShelf().Any() && pet.State.Minor == 800 && !Content.Contains("可用活期 ") && Content.Contains("可用 0 贝壳"), "bank balance mixed with wallet");
        Press("钱包");
        Require(canAfford.SetEquals(OnShelf()), "wallet not restored");
        Box("quantity.rice").Text = "99";
        Require(!Button("buy.rice").IsEnabled && OnShelf().Contains("rice") && pet.State.Minor == 800, "invalid amount must be editable");
        Flip(ToggleBox("shelf.affordable"));
        Salary(); Refresh(); Arrange(916,694);
        var available = pet.Offers();
        int offers = 0;
        foreach (var (k,price) in available)
        {
            var purchase = Button("buy." + k);
            Require(purchase.IsEnabled == (price <= pet.State.Minor), "purchase " + k);
            if (!purchase.IsEnabled) continue;
            var preview = pet.Basket(k,1);
            Require(preview.Unit == price && Caption(purchase) == $"购买 · {Rules.Money(price)} 贝壳", "quote " + k);
            offers++;
        }
        Require(offers >= 20, "poor funded selection");
        Theme(); Picture("funded-dark"); Picture("funded-narrow",535,480);
        foreach (var w in new[] { 360, 480, 535, 585, 618, 690, 916, 1280 })
            InspectSize("有余额的小铺", w, Math.Max(268, w * 3 / 4), false);
        Arrange(916,694);
        var before = pet.State.Minor;
        var basket = new Dictionary<string,int> { ["rice"]=3, ["fruit"]=3, ["seed"]=2, ["paper"]=1, ["lamp"]=1, ["ball"]=1, ["boat"]=1, ["lens"]=1 };
        foreach (var (id, count) in basket)
        {
            if (All<TextBox>(body).Any(t => Id(t) == "quantity." + id)) Box("quantity." + id).Text = count.ToString();
            Require(Caption(Button("buy." + id)) == $"购买 · {Rules.Money(available[id] * count)} 贝壳", "basket quote " + id);
            pet.Pay(pet.Basket(id,count));
        }
        long cost = basket.Sum(line => available[line.Key] * line.Value);
        Require(pet.State.Minor == before - cost && basket.All(p => pet.Free(p.Key) == p.Value), "settlement");
        Press("我的背包");
        Require(OnShelf().ToHashSet().SetEquals(basket.Keys), "bag count");
        Picture("owned-dark");
        Theme(); Picture("owned-light");
        Hit("shelf.bag.material");
        Require(OnShelf().ToHashSet().SetEquals(["rice","seed","paper"]), "materials include seeds");
        Require(ReadLabel("shelf.legend.material").Text == "共 6 件", "material aggregate");
        Require(All<TextBox>(body).All(t => Id(t) != "shelf.lamp.name" || All<Border>(body).Any(b => b.Visibility != Visibility.Visible && t.IsDescendantOf(b))), "unrelated lamp");
        Box("shelf.search").Text = "配料";
        Require(OnShelf().SequenceEqual(["rice"]), "bag filter intersection");
        var recycle = Box("quantity.rice");
        foreach (var invalid in new[] { "0", "4", "-1", "xx", "", "1.5", "100" })
        {
            recycle.Text = invalid;
            Require(!Button("shelf.sell.rice").IsEnabled && pet.Free("rice") == 3 && pet.State.Minor == before - cost, "recycle guard: " + invalid);
        }
        recycle.Text = "2";
        var value = 2 * pet.Recovery(pet.Book.Stock["rice"]);
        Require(Button("shelf.sell.rice").IsEnabled && Caption(Button("shelf.sell.rice")) == "回收 · " + Rules.Money(value), "recycle quote");
        Picture("filtered");
        pet.Pay(pet.Basket("rice",2,true)); Refresh(); Arrange(916,694);
        Require(pet.State.Minor == before - cost + value && pet.Free("rice") == 1 && ReadLabel("shelf.held.rice").Text == "可用 1 / 1", "recycle settlement");
        Hit("shelf.clear"); Hit("shelf.bag.all");
        foreach (var (w,h) in new[] { (916,694), (690,530), (520,360), (360,218) })
            InspectSize("背包", w,h,false);
        Require(layoutProblems.Count == 0, string.Join(", ", layoutProblems));
        var placed = pet.State.Placed.Values.Contains("lamp");
        Hit("shelf.use.lamp"); Refresh(); Arrange(916,694);
        Require(pet.State.Placed.Values.Contains("lamp") != placed && pet.Free("lamp") == 1, "move consumed furniture");
        Hit("shelf.use.fruit"); Refresh(); Arrange(916,694);
        Require(pet.Free("fruit") == 2 && pet.State.Minor == before - cost + value, "feeding");
        Press("房间"); Hit("shelf.shop");
        Require(OnShelf().Any() && Box("shelf.search").Text == "" && ToggleBox("shelf.affordable").IsChecked == false, "stale filters");
        Go(13); Picture("craft-light");
        Require(All<StockArt>(body).Count() == pet.Book.Recipes.Count, "recipe art");
        pet.Start(pet.Book.Courses["cook.1"]); Finish();
        if (pet.Free("herb") == 0) pet.Pay(pet.Basket("herb",1));
        Refresh(); Hit("material.plan.riceball");
        Require(ReadLabel("material.total").Text == "材料齐了", "recipe ready");
        Hit("craft.riceball"); Go(3); Press("我的背包"); Theme();
        Box("shelf.search").Text = "米袋"; Picture("reserved-dark");
        Require(ReadLabel("shelf.held.rice").Text == "可用 0 / 1" && !Buttons.Any(x => Id(x) == "shelf.sell.rice" && x.IsEnabled) &&
            ReadLabel("shelf.legend.material").Text == "可用 0 件，预留 1 件", "reserved ingredient offered for sale");
        Refused(() => pet.Pay(pet.Basket("rice",1,true)), "reserved rice");
        Finish();
        Require(pet.Free("riceball") == 1 && pet.Free("rice") == 0, "craft output");
        Console.WriteLine($"workshop: {pet.Book.Recipes.Count} illustrated recipes, reserved ingredient cannot be sold, 1 riceball produced");
        pet.Pay(pet.Basket("riceball", 1)); Refresh(); Arrange(916,694);
        Box("shelf.search").Text = "饭团"; Box("quantity.riceball").Text = "2";
        Picture("mixed");
        Require(pet.Free("riceball") == 2 && Content.Contains("可回收 1 件") && !Button("shelf.sell.riceball").IsEnabled &&
            Caption(Button("shelf.sell.riceball")) == "最多 1 件", "mixed stock: cannot return crafted portion");
        Refused(() => pet.Pay(pet.Basket("riceball", 2, true)), "crafted + bought");
        Box("quantity.riceball").Text = "1";
        Require(Button("shelf.sell.riceball").IsEnabled, "bought portion missing");
        pet.Pay(pet.Basket("riceball", 1, true)); Refresh(); Arrange(916,694);
        Require(pet.Free("riceball") == 1 && !Has("shelf.sell.riceball") && Has("shelf.use.riceball"), "crafted portion after sale");
        Console.WriteLine("mixed stock: 1 crafted + 1 bought → 2 usable, 1 refundable → 1 crafted left");
        Console.WriteLine("shelf layout: 8 widths, six category switches and live counts; all returned to the same inventory");
        Console.WriteLine($"shelf: {all} items / 6 sections, {offers} unit quotes; at 0 shells → 0, at 8 shells → {canAfford.Count} affordable; search and guide targets OK");
        Console.WriteLine($"bag: {basket.Count} products, cost {Rules.Money(cost)}, recycle 2 rice +{Rules.Money(value)}, 7 invalid counts blocked; 1 fruit used, lamp moved without consuming; 4 sizes");
        CheckHidden();
    }
}
