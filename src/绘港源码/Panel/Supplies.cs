using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

internal sealed record Supply(string Item, int Need, int Have, long? Price)
{
    public int Short => Math.Max(0, Need - Have);
    public long? Cost => Short == 0 ? 0L : Short * Price;
}

internal sealed record SupplyList(Supply[] Items, int Count, int Minutes, int Energy, int Prep)
{
    public bool Ready => Items.All(x => x.Short == 0);
    public long? Cost => Items.Any(x => x.Cost == null) ? null : Items.Sum(x => x.Cost!.Value);
}

public sealed partial class HarborPanel
{
    string? planning;
    int portions = 1;
    bool makeRice;
    bool shoppingPlan;
    string? checkOffer;

    void CommissionBoard()
    {
        int day = Day;
        var current = pet.OrderToday();
        if (current != null)
        {
            checkOffer = null;
            if (current.Status == "held")
                list.Children.Insert(1, Paper(Entry("mail", "次日 04:00 前交付",
                    "成品已留好。交付后收款，取消会退回成品，今天不能再接另一件。"), 13, "Frost"));
            return;
        }
        string[] candidates = ["postcard", "bell", "bouquet"];
        var offers = list.Children.OfType<Border>().ToArray();
        if (offers.Length != candidates.Length) return;
        var prices = pet.Offers();
        var state = pet.State;
        hint.Text = "每天只能接一件委托。备好成品再接，次日 04:00 前交付。";
        foreach (var (id, i) in candidates.Select((key, index) => (key, index)))
        {
            var item = pet.Book.Stock[id];
            var r = pet.Book.Recipes[id];
            long pay = (item.Price + 3L) * 100;
            int owned = Math.Max(0, pet.Free(id) - state.Placed.Values.Count(x => x == id));
            var plan = NeedsFor(r, 1, false, prices);
            var available = owned > 0;
            string estimate = available ? $"有 {owned} 件可交，不用再买材料。" :
                plan.Cost is long cost ? $"补料 {Rules.Money(cost)}　" +
                    (pay >= cost ? $"交付后净增 {Rules.Money(pay - cost)} 贝壳" : $"补料比报酬多 {Rules.Money(cost - pay)} 贝壳") :
                    "小铺缺报价，可去配方核对。";
            var price = Text(estimate, 13, available || plan.Cost <= pay ? "Mint" : "Amber", true, 4);
            Name(price, estimate, "offer.balance." + id);
            string status = available ? "已备好成品" : $"{pet.Book.Skills[r.Skill]} {r.Level} 级　制作 {r.Minutes} 分钟　精力 −2";
            var lines = Stack(Text($"{item.Name}　报酬 {Rules.Money(pay)} 贝壳", 15, "Ink", true), Text(status, 12, "Hint", false, 3), price);
            var actions = Flow(Cmd("看做法", () => { checkOffer = null; RecipePage(id); }, id: "order." + id));
            if (available)
            {
                if (checkOffer != id)
                    Append(actions, Cmd("接下委托", () => { checkOffer = id; Refresh(true, "offer.no." + id); }, true, "offer.take." + id));
                else
                {
                    lines.Children.Add(Text("接下后预留一件，今天不能换单。", 12, "Amber", true, 4));
                    Append(actions, Cmd("先不接", () => { checkOffer = null; Refresh(true, "offer.take." + id); }, id: "offer.no." + id));
                    Append(actions, Cmd("确认接下", () =>
                    {
                        if (checkOffer != id) return;
                        checkOffer = null;
                        if (Day != day || pet.OrderToday() != null) { Refresh(); Notify("今天的委托已更新，请重新核对。", true); return; }
                        pet.Request(id, "take");
                        Refresh();
                    }, true, "offer.yes." + id));
                }
            }
            else Append(actions, Cmd("算备料", () =>
            {
                checkOffer = null;
                planning = id;
                portions = 1;
                makeRice = false;
                RecipePage(id);
            }, id: "offer.plan." + id));
            int index = list.Children.IndexOf(offers[i]);
            list.Children.RemoveAt(index);
            list.Children.Insert(index, Paper(new Pair(ProductLabel(r.Id, lines), actions, 208), 14));
        }
    }

    SupplyList NeedsFor(Recipe item, int amount, bool prepare, IReadOnlyDictionary<string, long> offers)
    {
        var need = item.Inputs.ToDictionary(x => x.Key, x => x.Value * amount);
        int prep = 0;
        int duration = item.Minutes * amount;
        if (prepare && need.TryGetValue("riceball", out int rice))
        {
            prep = Math.Max(0, rice - pet.Free("riceball"));
            need["riceball"] -= prep;
            var first = pet.Book.Recipes["riceball"];
            foreach (var (key, count) in first.Inputs)
                need[key] = need.GetValueOrDefault(key) + count * prep;
            duration += first.Minutes * prep;
        }
        var rows = need.Where(x => x.Value > 0).Select(x =>
            new Supply(x.Key, x.Value, pet.Free(x.Key), offers.TryGetValue(x.Key, out long price) ? price : null)).ToArray();
        return new SupplyList(rows, amount, duration, (amount + prep) * 2, prep);
    }

    void ShoppingFor(string key, bool plan)
    {
        shopping = key;
        shoppingPlan = plan;
        Go(3, "shop", "全部");
    }

    void PlanCard(Recipe r, IReadOnlyDictionary<string, long> offers)
    {
        bool single=SingleCopy(r);
        if(single)portions=1;
        var plan = NeedsFor(r, portions, makeRice, offers);
        var selectors = new WrapPanel { Margin = new Thickness(0, 0, 0, 2) };
        foreach (int amount in Enumerable.Range(1,single?0:5))
            selectors.Children.Add(Filter(amount + " 份", amount == portions,
                () => { portions = amount; Refresh(true, "material.amount." + amount); }, "material.amount." + amount));
        var card = Stack(new Pair(Text(pet.Book.Stock[r.Id].Name + "　备料清单", 16, "Ink", true),
            Cmd("收起清单", () => { planning = null; Refresh(false, "material.plan." + r.Id); }, id: "material.close")),
            Text(HowTo[r.Id], 13, "Hint", false, 4, 6), selectors);
        if(single)selectors.Visibility=Visibility.Collapsed;
        Name(selectors, "计划份数", "material.selector");
        if (r.Inputs.ContainsKey("riceball"))
        {
            var prep = new WrapPanel();
            foreach (bool own in new[] { false, true })
                prep.Children.Add(Filter(own ? "缺的饭团自己做" : "直接补饭团", makeRice == own,
                    () => { makeRice = own; Refresh(true); }, own ? "material.nested" : "material.direct"));
            card.Children.Add(prep);
        }
        foreach (var row in plan.Items)
        {
            string detail = row.Short == 0 ? "够用" : row.Cost is long cost ? $"缺 {row.Short}　{Rules.Money(cost)} 贝壳" : $"缺 {row.Short}　暂无报价";
            var name = Text($"{pet.Book.Stock[row.Item].Name}　需要 {row.Need}　可用 {row.Have}", 13, "Ink");
            var need = Text(detail, 13, row.Short == 0 ? "Mint" : "Amber", true);
            Name(need, name.Text + "，" + detail, "material.need." + row.Item);
            card.Children.Add(new Pair(name, need, 186) { Margin = new Thickness(0, 2, 0, 4) });
        }
        card.Children.Add(Rule(8));
        long cash = pet.State.Minor;
        var total = plan.Ready ? "材料齐了" : plan.Cost is not long due ? "部分材料暂无报价" :
            $"补齐约 {Rules.Money(due)} 贝壳　" + (due > cash ? $"钱包还差 {Rules.Money(due - cash)} 贝壳" : "钱包够用");
        var price = Text(total, 14, "Ink", true);
        Name(price, total, "material.total");
        card.Children.Add(price);
        string steps = (plan.Prep > 0 ? $"先做 {plan.Prep} 个饭团，再" : "") +
            $"做 {plan.Count} 份{pet.Book.Stock[r.Id].Name}，共 {Duration(plan.Minutes)}，精力 −{plan.Energy}。";
        card.Children.Add(Text(steps, 13, "Hint", false, 3, 9));
        var buttons = new WrapPanel();
        if (!plan.Ready)
            Append(buttons, Cmd("按清单逛小铺", () => ShoppingFor(r.Id, true), true, "material.shop"));
        if (plan.Prep > 0)
            Append(buttons, Cmd("看饭团配方", () => { planning = null; RecipePage("riceball"); }, id: "material.first"));
        if (pet.State.Skills.GetValueOrDefault(r.Skill) < r.Level)
            Append(buttons, Cmd("去学" + pet.Book.Skills[r.Skill], () => Go(1, "skill", r.Skill), id: "material.lesson"));
        if (buttons.Children.Count > 0) card.Children.Add(buttons);

        Add(Paper(card, 16, "Frost"));
    }
}
