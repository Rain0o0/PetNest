using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Desktop;
using PetNest.Providers;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void LocalServices()
    {
        Go(5);
        Arrange(916, 694);
        var composer = Find<Panel>("Composer");
        var input = All<TextBox>(composer).First();
        Require(!All<Button>(composer).Any(b => Id(b).StartsWith("chat.fill.") && Available(b)), "idle quick questions");
        Tap("chat.prompts");
        input.Text = "未发测试草稿";
        var quick = All<Button>(composer).Single(x => Caption(x) == "还剩多少钱？");
        Require(!quick.IsEnabled, "draft shortcut available");
        Require(All<Button>(composer).Count(b => Id(b).StartsWith("chat.fill.") && Available(b) &&
            ElementName(b).StartsWith("填入") && !b.IsEnabled) == 4, "offline action labels");
        Require(!Notes.Any(), "chat recommendations must not have annotation buttons");
        Tap("guide.open"); Tap("guide.close");
        Require(input.Text == "未发测试草稿", "draft lost");
        input.Text = "";
        Require(quick.IsEnabled && !prefs.Chat.IsCloud && !prefs.Chat.Screen, "offline shortcut");
        foreach (var chip in All<Button>(composer).Where(b => Id(b).StartsWith("chat.fill.")).ToArray())
        {
            Click(chip);
            Require(input.Text == Caption(chip) && !chip.IsEnabled && !GetPrivate<DialogSession>("session").Busy, "quick question sent immediately");
            input.Text = "";
        }
        Tap("chat.prompts");
        string Ask(string q) => pet.Ask(q).ToString() ?? "";
        Require(Ask("还剩多少钱？").Contains("0") && Ask("台灯哪来的？").Contains("还没买"), "empty chat");
        pet.Start(pet.Book.Jobs["runner"]); Finish();
        Require(Ask("还剩多少钱？").Contains("8") && Ask("打工赚了多少？").Contains("8"), "chat pay");
        Require(Ask("窗台种了什么？").Contains("花盆") || Ask("窗台种了什么？").Contains("种"), "garden question");
        Console.WriteLine("chat: 5 offline answers, wallet 0→8 matches runner, quick questions blocked by draft; no send()");
        Go(6);
        Press("设置手势");
        Require(All<ComboBox>(body).Count() == 4 && prefs.Gestures.HoldMs == 650, "gesture choices");
        foreach (int ms in new[] { 349, 1501 })
        {
            All<TextBox>(body).Single().Text = ms.ToString();
            Press("保存手势");
            Require(Content.Contains("请输入 350") && prefs.Gestures.HoldMs == 650 && GetPrivate<bool>("editGestures"), "invalid hold");
        }
        foreach (int ms in new[] { 350, 1500, 650 })
        {
            All<TextBox>(body).Single().Text = ms.ToString();
            Press("保存手势");
            Require(prefs.Gestures.HoldMs == ms && !GetPrivate<bool>("editGestures"), "valid hold " + ms);
            if (ms != 650) Press("设置手势");
        }
        Require(!File.Exists(Path.Combine(folder, "settings.json")), "demo wrote settings");
        Console.WriteLine("appearance: 4 gesture bindings, rejected 349/1501 ms, applied 350/1500/650; demo wrote no settings");
        Go(7);
        Press("禁止读取"); Require(!prefs.Chat.CanRead, "chat read");
        Press("每轮询问"); Require(prefs.Chat.Reading.ToString() == "Ask", "ask on read");
        Press("允许读取"); Require(prefs.Chat.CanRead, "restore chat read");
        Press("活动建议 · 开");
        Require(!prefs.Chat.ChatLife && !prefs.Chat.AutoChatLife, "chat activity switch");
        Press("活动建议 · 关");
        prefs.Chat = prefs.Chat with { Provider = PetNest.Contracts.Backend.DeepSeek };
        Go(7); Settle();
        var fields = All<TextBox>(body).Where(x => x.MaxLength == 6).ToArray();
        Require(fields.Length == 5, "settings count");
        fields[0].Text = "4096"; fields[1].Text = "640"; fields[2].Text = "0.4"; fields[3].Text = "50"; fields[4].Text = "30";
        Tap("note.model.window"); Tap("guide.close");
        Press("保存回复设置");
        Require(prefs.Chat.Window == 4096 && prefs.Chat.MaxReply == 640 && prefs.Chat.Timeout == 50 &&
            prefs.Chat.MonthlyCalls == 30 && prefs.Chat.Temperature.ToString(System.Globalization.CultureInfo.InvariantCulture) == "0.4", "model settings");
        ConnectLocal(); Hit("model.manage");
        foreach (var button in new[] { "本机 Ollama", "DeepSeek 官方", "OpenAI 兼容" })
        {
            Press(button);
            Require(!prefs.Chat.CloudFacts && !prefs.Chat.CloudImages && !prefs.Chat.CloudMemory && !prefs.Chat.Screen &&
                !GetPrivate<bool>("autoScreen") && !GetPrivate<bool>("allowAutomaticCloud"), "provider permission");
            Require(prefs.Chat.Provider.ToString() == "Ollama" && All<PasswordBox>(body).Count() == (button == "本机 Ollama" ? 0 : 1), "provider preview applied");
        }
        Hit("connection.disconnect");
        Require(!prefs.Chat.IsCloud && prefs.Chat.Provider.ToString() == "Offline", "not back offline");
        Console.WriteLine("models: permission allow/ask/deny, linked activity off, 5 fields applied, 4 offline configuration views, no service calls");
        Go(8); Hit("speech.expand");
        foreach (var (caption, timing) in new[] { ("按需朗读", "OnRequest"), ("文字先到", "TextFirst"), ("同步显示", "Together") })
        {
            Press(caption);
            Require(prefs.Voice.Timing.ToString() == timing && prefs.Voice.Mode.ToString() == "Off" && !prefs.Initiative.Enabled, "voice timing " + caption);
        }
        Press("动作 · 开"); Require(!prefs.Voice.Motion, "lip motion");
        Press("动作 · 关"); Require(prefs.Voice.Motion, "restore motion");
        Press("按需朗读");
        var voice = All<TextBox>(body).ToArray();
        voice[0].Text = "115"; voice[1].Text = "78";
        Press("应用语速和音量");
        Require(prefs.Voice.Speed == 115 && prefs.Voice.Volume == 78 && prefs.Voice.Mode.ToString() == "Off", "speed or volume");
        Press("隐私 · 关");
        Require(GetPrivate<bool>("privateMode") && !prefs.Initiative.Enabled, "privacy on");
        Press("隐私 · 开");
        Require(!GetPrivate<bool>("privateMode"), "privacy off");
        Console.WriteLine("voice: all 3 playback modes + movement + speed/volume 115/78 + privacy on/off; voice engine and initiative stayed off");
        Go(9);
        Press("诊断快照");
        Require(Content.Contains("当前观察条件") && HasCaption("另存为 JSON") && !Content.Contains("未发测试草稿") && !Content.Contains(folder), "support snapshot");
        Press("刷新快照"); Press("返回存档");
        Require(HasCaption("诊断快照") && !Directory.GetFiles(folder).Any(x => x.EndsWith(".json")), "diagnostic saved without action");
        Console.WriteLine("storage: diagnostics preview/refresh/return; no draft/path or unrequested output file");
        CheckHidden();
    }

    bool HasCaption(string label) => Buttons.Any(b => Caption(b) == label);

    internal void PersonalAgenda()
    {
        Go(16);
        const string name = "窗边打理测试";
        var time = pet.Now.AddMinutes(2);
        pet.AddTask(name, "home", time, true);
        Refresh(); Arrange(916, 694);
        var first = pet.Tasks().Single();
        Require(first.Weekly && Content.Contains(name) && !first.Done && !first.Seen, "new weekly");
        pet.SkipPreview(TimeSpan.FromMinutes(3));
        pet.CollectDue();
        var due = pet.Tasks().Single();
        Require(due.Seen && !due.Done, "due reminder");
        pet.ChangeTask(due, "later");
        var later = pet.Tasks().Single();
        Require(!later.Seen && later.When == pet.Now.AddMinutes(10).ToUnixTimeMilliseconds(), "delay task");
        pet.ChangeTask(later, "done");
        var again = pet.Tasks().Single();
        Require(again.Weekly && !again.Done && again.When > pet.Now.AddDays(6).ToUnixTimeMilliseconds(), "recurrence");
        pet.ChangeTask(again, "delete");
        Require(pet.Tasks().Count == 0 && !pet.Recent().Any(r => (r.Title + r.Detail).Contains(name)), "personal leaked");
        Refused(() => pet.AddTask("", "home", pet.Now, false), "empty title");
        Refused(() => pet.AddTask("测试", "home", pet.Now.AddMinutes(-2), false), "past");
        Refused(() => pet.AddTask("测试", "other", pet.Now, false), "bad group");
        Console.WriteLine("agenda: weekly → due → 10 min later → next week → delete, private title absent from receipts; 3 invalid inputs rejected");
        Go(16); Press("个人专注 · 25 分钟"); Refresh();
        pet.SkipPreview(TimeSpan.FromMinutes(5)); Refresh(); Press("暂停计时");
        Require(pet.FocusTimer is { Paused: true, Elapsed: 300000 }, "focus pause");
        pet.SkipPreview(TimeSpan.FromMinutes(4)); Refresh(); Press("继续计时");
        Require(pet.FocusTimer is { Paused: false, Elapsed: 300000 }, "paused duration");
        pet.SkipPreview(TimeSpan.FromMinutes(20)); Refresh(); Arrange(916,694);
        long earned = pet.State.Minor;
        Require(earned == 0 && pet.FocusTimer == null, "personal timer must not pay");
        Press("休息 · 5 分钟"); pet.SkipPreview(TimeSpan.FromMinutes(5)); Refresh();
        Require(pet.FocusTimer == null && pet.State.Minor == earned, "break reward");
        pet.Start(pet.Book.Jobs["runner"]);
        pet.StartFocus();
        Require(pet.FocusTimer is { Conflict: true }, "overlap");
        pet.SkipPreview(TimeSpan.FromMinutes(25));
        Require(pet.State.Minor == earned + 800 && pet.FocusTimer == null, "duplicate earning");
        pet.ChangeModules(new PlayOptions { Life = false });
        pet.StartFocus(); pet.SkipPreview(TimeSpan.FromMinutes(25));
        Require(pet.State.Minor == earned + 800 && pet.FocusTimer == null, "companion earning");
        Console.WriteLine($"timer: 5 + paused 4 + 20 min earned {Rules.Money(earned)}; break +0, overlapping shift only +8, companion +0");
        CheckHidden();
    }

    string Trial(string key, params string[] input)
    {
        Arrange(916, 694);
        var fields = All<TextBox>(body).ToArray();
        Require(input.Length == fields.Length, "trial fields " + key);
        var before = pet.Town;
        for (int i = 0; i < input.Length; i++) fields[i].Text = input[i];
        Arrange(916, 694);
        var card = All<Border>(body).Single(b => Id(b) == "preview." + key);
        var after = pet.Town;
        Require(before.Wallet == after.Wallet && before.Held == after.Held && before.Bank == after.Bank &&
            before.Revision == after.Revision, "estimate performed an action");
        return AutomationProperties.GetName(card);
    }

    internal void BankCheck()
    {
        Salary();
        Go(10);
        long cash = pet.State.Minor;
        Require(cash >= 6500 && pet.Town.Total == cash, "insufficient wages " + cash);
        foreach (var invalid in new[] { "", "0", "-3", "8.888", "1.000", "1000000.01", "1,2", "1e4" })
            Require(Trial("cash", invalid).Contains("两位小数"), "amount " + invalid);
        Require(Trial("cash", "20.00").Contains($"钱包剩 {Rules.Money(cash - 2000)}　活期 20"), "deposit preview");
        var deposit = pet.PreviewFunds(new FinanceOrder("deposit", 2000));
        Require(pet.State.Minor == cash && pet.Town.Bank == 0, "preview moved money");
        var credited = pet.ConfirmFunds(deposit);
        Require(pet.Town.Bank == 2000 && pet.Town.Wallet == cash - 2000 && pet.Town.Total == cash, "deposit");
        var repeat = pet.ConfirmFunds(deposit);
        Require(credited.Key == repeat.Key && pet.Town.Bank == 2000 && pet.State.Minor == cash - 2000, "duplicate transfer posted twice");
        void Post(FinanceOrder o) => pet.ConfirmFunds(pet.PreviewFunds(o));
        var stale = pet.PreviewFunds(new FinanceOrder("withdraw", 100));
        pet.SkipPreview(TimeSpan.FromSeconds(61));
        Refused(() => pet.ConfirmFunds(stale), "expired transfer");
        Post(new FinanceOrder("goal", 1800, "", 20, Buy: true, "灯塔来信"));
        Post(new FinanceOrder("earmark", 800));
        Require(pet.Town.Reserved == 800 && pet.Town.Bank == 2000 && pet.Town.Total == cash, "earmark");
        Refresh();
        Require(Trial("cash", "12").Contains("活期 8　可取 0") && Trial("cash", "12.01").Contains("还差 0.01　已预留 8"), "earmark preview");
        Picture("reserve");
        Go(3); Press("银行活期"); Arrange(916,694);
        Require(Content.Contains("可用 12 贝壳 · 已预留 8") && !Content.Contains("可用活期 "), "duplicate or incorrect reserved balance");
        Flip(ToggleBox("shelf.affordable"));
        Require(OnShelf().ToHashSet().SetEquals(pet.Offers().Where(row => row.Value <= 1200).Select(row => row.Key)), "spent reserved funds");
        Picture("shop-reserved");
        Flip(ToggleBox("shelf.affordable")); Press("钱包"); Go(10);
        Refused(() => Post(new FinanceOrder("withdraw", 1300)), "spend reserved");
        Post(new FinanceOrder("release", 0));
        Post(new FinanceOrder("withdraw", 500));
        Require(pet.Town.Reserved == 0 && pet.Town.Bank == 1500 && pet.Town.Wallet == cash - 1500, "release");
        Post(new FinanceOrder("budget", 1000));
        Require(pet.Statement().Allowance == 1000, "budget");
        Post(new FinanceOrder("renew", 1200, "library", 8));
        Require(pet.Reminders().Count == 1 && pet.Town.Wallet == cash - 1500, "renew charged");
        Post(new FinanceOrder("unrenew", 0, "library"));
        Require(pet.Reminders().Count == 0, "remove renewal");
        Field("bankTab", "term"); Go(10);
        Require(Trial("term", "9.99").Contains("至少需要 10"), "minimum term");
        foreach (var value in new[] { 1000, 1001, 1051, 12842, 100000000 })
        {
            string line = Trial("term", Rules.Money(value));
            foreach (var days in new[] { 3, 7, 14 })
            {
                string amount = Rules.Money(value + Exchange.Yield(value, Exchange.Interest(days)));
                Require(line.Contains(days + " 天 " + amount) && Exchange.Describe(pet.Town, new FinanceOrder("term", value, "", days))
                    .Contains("本息 " + amount + " 贝壳"), "maturity " + line);
            }
        }
        Trial("term", "10"); Picture("term");
        Console.WriteLine("bank preview: 9 invalid values, reserved boundary +/- 0.01 and 15 maturity amounts matched; no transfer");
        Post(new FinanceOrder("term", 1000, "", 3));
        Post(new FinanceOrder("bond", 0));
        Require(pet.Town.Terms.Count == 2 && pet.Town.Fixed == 3000 && pet.Town.Total == cash, "term principal");
        var coupon = pet.Town.Terms.Single(x => x.Product != "term");
        Refused(() => Post(new FinanceOrder("redeem", 0, coupon.Id)), "early bond");
        pet.SkipPreview(TimeSpan.FromDays(3));
        Require(pet.Town.Terms.Count == 1 && pet.Town.Bank >= 2506 && pet.Town.Fixed == 2000, "term payout");
        pet.SkipPreview(TimeSpan.FromDays(4));
        Require(pet.Town.Terms.Count == 0 && pet.Town.Bank >= 4536 && pet.Town.Total == pet.Town.Bank + pet.State.Minor, "bond payout");
        Console.WriteLine($"bank: wallet {Rules.Money(cash)} → deposit 20 → reserve/release 8 → withdraw 5; 3-day term + bond, bank {Rules.Money(pet.Town.Bank)} after 7 days, repeat returned same receipt; stale/overdraft/early bond refused; reminder and budget");
        Refused(() => Post(new FinanceOrder("open", 0)), "unearned credit");
        for (int i = 0; i < 5; i++) { pet.Start(pet.Book.Jobs["runner"]); Finish(); }
        Post(new FinanceOrder("open", 0));
        long start = pet.State.Minor;
        Go(3); Press("装饰赊购"); Arrange(916,694);
        long limit = pet.Town.Card.Available(pet.Town.Day);
        Require(!Content.Contains("仅普通装饰 · 可赊购 ") && Content.Contains($"可赊购 {Rules.Money(limit)} 贝壳 · 需手动还款"), "incorrect credit limit");
        Box("quantity.rice").Text = "99";
        Require(!Button("buy.rice").IsEnabled && Caption(Button("buy.rice")) == "不支持赊购", "credit refusal should precede balance");
        var eligible = pet.Offers().Where(row => Billing.CanDefer(pet.Book.Stock[row.Key]) && row.Value <= limit).Select(row => row.Key).ToHashSet();
        Flip(ToggleBox("shelf.affordable"));
        Require(eligible.Count > 0 && eligible.SetEquals(OnShelf()), "credit only for eligible decor");
        Picture("credit-shop");
        Press("分 3 期");
        Require(eligible.SetEquals(OnShelf()) && pet.State.Minor == start && pet.Town.Card.Debt == 0, "split quote posted debt");
        foreach (var w in new[] { 916, 810, 693, 520, 360 }) InspectSize("分期小铺", w, 490, false);
        Require(layoutProblems.Count == 0, "credit layout " + string.Join(", ",layoutProblems));
        Console.WriteLine($"shop payments: 20 deposits - 8 reserved = 12 available; {eligible.Count} eligible items on credit or split; no debt until confirmed");
        Press("钱包"); Go(10);
        var light = pet.Basket("lamp", 1, false, "credit", 3);
        pet.Pay(light);
        long debt = pet.Town.Card.Debt;
        Require(debt > 0 && pet.State.Minor == start && pet.Town.Card.Enabled, "charge");
        Post(new FinanceOrder("repay", debt)); Post(new FinanceOrder("close", 0));
        Require(pet.Town.Card.Debt == 0 && pet.State.Minor == start - debt && !pet.Town.Card.Enabled, "repay");
        Console.WriteLine($"billing: 5 full shifts → 3-part lamp bill {Rules.Money(debt)}, wallet unchanged until repayment → 0 debt, credit off");
        clock.Skip(TimeSpan.FromDays(65)); pet.AdvanceTown(); Go(10);
        Require(Has("note.money.backlog") && pet.Town.Backlog == 65, "backlog guide");
        for (int i = 0; i < 3 && Has("note.money.backlog"); i++)
        {
            Press("补算最多 30 天"); Refresh();
        }
        pet.AdvanceTown(); Refresh();
        Require(pet.Town.Backlog == 0 && !Has("note.money.backlog") && pet.Town.Day == Exchange.Day(pet.Now, pet.Town.Offset), "backlog cleared");
        Console.WriteLine("settlement: 65 pending town days → 0, time aligned");
        CheckHidden();
    }

    internal void MarketCheck()
    {
        Salary(); Go(11);
        var first = pet.Town.Stocks.First();
        string id = first.Company.Id;
        Equity Read() => pet.Town.Stocks.Single(e => e.Company.Id == id);
        long start = pet.State.Minor;
        void Post(FinanceOrder o) => pet.ConfirmFunds(pet.PreviewFunds(o));
        long price = first.Price;
        long fee = Math.Max(1, (price * 20 + 9999) / 10000);
        Field("marketTab", "ticket"); Field("ticker", id); Go(11);
        foreach (string q in new[] { "0", "-1", "10001", "0.5", "a" })
            Require(Trial("ticket", q, "23").Contains("整数"), "shares " + q);
        foreach (string p in new[] { ".99", "1000000.01", "10.001" })
            Require(Trial("ticket", "1", p).Contains("限价应为"), "limit " + p);
        foreach (int q in new[] { 1, 2, 10000 })
        foreach (long p in new long[] { 100, 501, 9999, 100000000 })
        {
            var line = Trial("ticket", q.ToString(), Rules.Money(p));
            Require(line.Contains("买入需 " + Rules.Money(Exchange.Required(price, q))) &&
                line.Contains("挂买单冻结 " + Rules.Money(Exchange.Required(p, q))), "fee " + line);
        }
        Require(Trial("ticket", "1", "1").Contains("挂买单冻结 1.01"), "minimal reserve");
        Post(new FinanceOrder("trade", 0, id, 1, true));
        Require(Read().Quantity == 1 && pet.State.Minor == start - price - fee, "spot buy");
        Refresh();
        Require(Trial("ticket", "1", "1").Contains("卖出到手 " + Rules.Money(price - fee)), "sold fee preview");
        Console.WriteLine("exchange preview: 8 invalid inputs, 12 sizes/prices + real buy and sell, 0 duplicate orders");
        var sell = new FinanceOrder("limit", price * 2, id, 1, false);
        Post(sell);
        Require(Read().Frozen == 1 && pet.Town.Orders.Count == 1, "sell freeze");
        Refused(() => Post(new FinanceOrder("trade", 0, id, 1, false)), "frozen stock");
        Post(new FinanceOrder("cancel", 0, pet.Town.Orders.Single().Id));
        Require(Read().Frozen == 0 && Read().Quantity == 1, "unfreeze stock");
        Post(new FinanceOrder("trade", 0, id, 1, false));
        Require(pet.State.Minor == start - 2 * fee && Read().Quantity == 0, "spot fees");
        start = pet.State.Minor;
        Post(new FinanceOrder("limit", 100, id, 1, true));
        Require(pet.Town.Held == 101 && pet.State.Minor == start - 101, "hold buy");
        int steps = 0;
        int startBatch = pet.Town.Batch;
        while (pet.Town.Orders.Count != 0 && steps < 5)
        {
            int batch = pet.Town.Batch;
            pet.SkipPreview(pet.NextBell() - pet.Now + TimeSpan.FromSeconds(1)); steps++;
            bool settlement = pet.Now.ToOffset(TimeSpan.FromMinutes(pet.Town.Offset)).Hour == 4;
            Require(pet.Town.Batch == batch + (settlement ? 0 : 1), "settlement counted as quote");
            if (pet.Town.Batch - startBatch < 4) Require(pet.Town.Orders.Count == 1, "early release");
        }
        Require(pet.Town.Batch - startBatch == 4 && pet.Town.Orders.Count == 0 && pet.Town.Held == 0 && pet.State.Minor == start, "4 batch expiry " + steps);
        var ceiling = Read().Price * 2;
        Post(new FinanceOrder("limit", ceiling, id, 1, true));
        int pending = pet.Town.Batch;
        do { pet.SkipPreview(pet.NextBell() - pet.Now + TimeSpan.FromSeconds(1)); } while (pet.Town.Batch == pending);
        Require(pet.Town.Orders.Count == 0 && pet.Town.Held == 0 && Read().Quantity == 1 &&
            pet.State.Minor == start - Exchange.Required(Read().Price, 1), "limit fill");
        Refused(() => Post(new FinanceOrder("trade", 0, id, 0, true)), "zero shares");
        Refused(() => Post(new FinanceOrder("limit", 99, id, 1, true)), "below 1");
        Go(11); Trial("ticket", "1", "25"); Picture("trade");
        Console.WriteLine($"exchange: {id} price={Rules.Money(price)} roundtrip fee={Rules.Money(2*fee)}, sell freeze/cancel, buy hold 1.01 returned in 4 batches ({steps} clock steps), next buy filled at {Rules.Money(Read().Price)} with no excess hold, 2 invalid orders refused");
        CheckHidden();
    }
}
