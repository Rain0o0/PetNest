using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    void PrepareItem(string id)
    {
        var recipe = pet.Book.Recipes[id];
        while (pet.State.Skills.GetValueOrDefault(recipe.Skill) < recipe.Level)
        {
            int level = pet.State.Skills.GetValueOrDefault(recipe.Skill) + 1;
            pet.Start(pet.Book.Courses[recipe.Skill + "." + level]);
            Finish();
        }
        foreach (var (item, need) in recipe.Inputs)
            if (pet.Free(item) < need) pet.Pay(pet.Basket(item, need - pet.Free(item)));
        pet.Craft(id);
    }

    internal void CommissionChecks()
    {
        Go(13); Salary(); Press("每日委托");
        string[] items = ["postcard", "bell", "bouquet"];
        long bills = 0;
        long wages = 0;
        foreach (string id in items)
        {
            var recipe = pet.Book.Recipes[id];
            long payout = (pet.Book.Stock[id].Price + 3L) * 100;
            long needed = recipe.Inputs.Sum(x => Math.Max(0, x.Value - pet.Free(x.Key)) * pet.Offers()[x.Key]);
            long wallet = pet.State.Minor;
            var line = ReadLabel("offer.balance." + id).Text;
            Require(line.Contains("补料 " + Rules.Money(needed)) && line.Contains(Rules.Money(Math.Abs(payout - needed)) + " 贝壳"), id + " quote " + line);
            Hit("offer.plan." + id);
            Require(Has("material.close") && Has("material.amount.1") && pet.State.Minor == wallet && pet.OrderToday() == null, "preview charged");
            PrepareItem(id);
            Require(pet.Free(id) == 0, "early output");
            Finish(); Press("每日委托");
            Require(pet.State.Minor == wallet - needed && pet.Free(id) == 1 && Has("offer.take." + id), "recipe charge " + id);
            Console.WriteLine($"commission {id}: cash cost={Rules.Money(needed)}, payout={Rules.Money(payout)}, delta={Rules.Money(payout-needed)}");
            bills += needed;
            wages += payout;
        }
        void Take(string id)
        {
            Hit("offer.take." + id);
            Require(Has("offer.yes." + id) && pet.Free(id) == 1 && pet.OrderToday() == null, "pending reservation");
            Hit("offer.yes." + id);
            Require(pet.OrderToday() is { Status: "held" } order && order.Item == id && pet.Free(id) == 0 && !Has("note.task.held") && Content.Contains("次日 04:00 前交付"), "held " + id);
        }
        long balance = pet.State.Minor;
        Hit("offer.take.postcard"); Picture("review");
        Hit("offer.no.postcard");
        Require(pet.Free("postcard") == 1 && pet.OrderToday() == null && pet.State.Minor == balance, "withdraw review");
        Take("postcard");
        Press("取消"); Refresh();
        Require(pet.OrderToday() is { Status: "cancelled" or "canceled" } && pet.Free("postcard") == 1 && pet.State.Minor == balance, "cancel " + pet.OrderToday()?.Status);
        Refused(() => pet.Request("postcard", "take"), "second after cancel");
        pet.SkipPreview(TimeSpan.FromDays(1)); Refresh();
        Take("bell");
        pet.SkipPreview(TimeSpan.FromDays(1)); Refresh();
        Require(pet.OrderToday() == null && pet.Free("bell") == 1 && pet.State.Minor == balance, "expired");
        long received = 0;
        foreach (string id in items)
        {
            Take(id); Press("交付"); Refresh();
            received += (pet.Book.Stock[id].Price + 3L) * 100;
            Require(pet.OrderToday() is { Status: "completed" } && pet.Free(id) == 0 && pet.State.Minor == balance + received, "deliver " + id);
            Refused(() => pet.Request(id, "deliver"), "duplicate delivery");
            Refused(() => pet.Request(id, "take"), "second take");
            pet.SkipPreview(TimeSpan.FromDays(1)); Refresh();
        }
        Require(wages == received && pet.State.Minor - balance == wages, "commission total");
        Console.WriteLine($"orders: 3 matched estimates, materials {Rules.Money(bills)}, received {Rules.Money(wages)}, net {Rules.Money(wages - bills)}, 1 cancel + 1 expiry returned, 7 repeats rejected");
        CheckHidden();
    }
}
