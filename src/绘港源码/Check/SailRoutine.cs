using System.IO;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void SailRoutine()
    {
        Go(4); Settle();
        Require(Content.Contains("暂无手记") && !HasCaption("回到今天") && Has("step.class"), "empty diary loses goals or has dead end");
        Hit("journal.unread");
        Require(Content.Contains("没有未读手记") && Has("journal.recent") && Has("notes.history") &&
            !Has("notes.all") && !Has("notes.page") && !Content.Contains("还没写过"), "unread should not imply no activity");
        Hit("journal.recent"); Hit("goal.pot");
        var shop = pet.Offers();
        Require(Content.Contains("补齐 " + Rules.Money(shop["pot"] + shop["seed"]) + " 贝壳"), "price mismatch at zero");
        Hit("goal.go");
        Require(Has("start.runner") && pet.Current == null, "starter job link");
        Salary();
        pet.Pay(pet.Basket("pot", 1));
        Go(4); Hit("goal.pot");
        Require(Content.Contains("补齐 " + Rules.Money(pet.Offers()["seed"]) + " 贝壳"), "existing planter counted");
        Hit("goal.go");
        Require(Has("buy.seed") && !Has("buy.pot"), "seed not in materials");
        pet.Pay(pet.Basket("seed", 1));
        Go(4); Hit("goal.pot"); Hit("goal.go"); Press("播种"); Refresh(); Press("浇水");
        pet.SkipPreview(TimeSpan.FromMinutes(17));
        Go(4); Hit("goal.pot"); Settle();
        var remain = Math.Ceiling((pet.Garden!.End - pet.Now.ToUnixTimeMilliseconds()) / 60000.0);
        Require(Content.Contains($"还需 {remain} 分钟") && Content.Contains("已经浇过水"), "stale plant progress");
        Picture("plant-summary");
        pet.SkipPreview(TimeSpan.FromMinutes(remain)); Go(4); Hit("goal.pot");
        Require(Content.Contains("香草可以摘了") && Caption(Button("goal.go")) == "去收香草", "no harvest link");
        Hit("goal.go"); Press("收获"); Refresh();
        Require(pet.Free("herb") == 2, "growth time skipped actual harvest");
        Console.WriteLine($"GARDEN empty={shop["pot"] + shop["seed"]} ownedPot={shop["seed"]} wateredAfter17={remain} harvested=2 unread=True");

        Go(13); Press("手作"); Settle();
        Require(Content.Contains("饮用后精力 +8") && Content.Contains("制作 3 分钟　消耗 2 精力") &&
            Content.Contains("食用后饱腹 +22") && Content.Contains("赠礼或寄便笺"), "recipe costs mixed with effect");
        Go(12); Settle();
        foreach (var route in pet.Book.Routes.Values.Where(t => t.Tier == "near"))
        {
            var choice = Button("route." + route.Id);
            Require(choice.Content is Panel && ElementName(choice).Contains(route.Name) &&
                ElementName(choice).Contains(pet.Book.Stock[route.Gear].Name), "route card " + route.Name);
            Hit("route." + route.Id);
            Require(Has("ticket.back") && Content.Contains("→  " + route.Name) && pet.Trip == null, "incorrect route " + route.Name);
            Hit("ticket.back");
        }
        Require(!Surface.Any(b => Id(b).StartsWith("skip.")), "random choices not folded");
        Via("pick.edit", 12, "skip.pier");
        Box("pace.limit").Text = "32";
        Via("skip.pier", 12, "skip.pier");
        Require(Box("pace.limit").Text == "32" && Content.Contains("选中 3 / 4"), "picker lost limit");
        Via("半日游 · 5 贝壳", 12, "pick.edit");
        Require(Content.Contains("选中 4 / 4"), "exclusion leaked to next tier");
        var first = Surface.First(b => Id(b).StartsWith("skip."));
        string foreign = Id(first)[5..];
        Hit(Id(first)); Press("散步 · 免费");
        Require(Content.Contains("选中 3 / 4"), "selection not kept by tier");
        Hit("pick.reset");
        Require(GetPrivate<HashSet<string>>("exclusions").SetEquals([foreign]), "reset crossed tier");
        foreach (var key in new[] { "pier","alley","park","bakery" }) Hit("skip." + key);
        Require(!Button("route-random").IsEnabled, "empty scope active");
        Picture("no-random");
        Hit("pick.edit"); Hit("route.pier");
        Require(Has("ticket.back") && pet.Trip == null, "manual trip leaked");
        Hit("ticket.back");
        Console.WriteLine("PICKER limit=32 exclusions=per-tier reset=local empty=blocked manual=preview-only");

        foreach (var (percent, target, wallet, shifts) in new[] { (50, 5000L, 12, 3), (50, 500L, 18, 3), (25, 1000L, 20, 4) })
        {
            using var sample = new Screen(Path.Combine(folder, "split" + percent + "-" + target));
            sample.pet.ConfirmFunds(sample.pet.PreviewFunds(new FinanceOrder("goal", target, "", percent, Buy: true, "测试分配")));
            sample.Go(2); sample.Hit("job.target"); sample.Hit("job.goal." + wallet);
            string text = sample.ReadLabel("job.count.runner").Text;
            Require(text.Contains($"还需 {shifts} 班") && sample.Content.Contains($"每班先存 {percent}%") &&
                sample.pet.State.Minor == 0 && sample.pet.Town.Reserved == 0 && sample.pet.Current == null, "bad preview " + text);
            for (int i = 0; i < shifts; i++)
            {
                Require(sample.pet.State.Minor < wallet * 100, "extra shift");
                sample.pet.Start(sample.pet.Book.Jobs["runner"]);
                sample.Finish();
            }
            Require(sample.pet.State.Minor >= wallet * 100, "insufficient shifts");
            Console.WriteLine($"SHIFT reserve={target} percent={percent} goal={wallet} count={shifts} actual={sample.pet.State.Minor} held={sample.pet.Town.Reserved}");
        }
    }
}
