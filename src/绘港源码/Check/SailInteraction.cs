using System.IO;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PetNest.Contracts;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    void OpenLayout()
    {
        Go(0); Settle();
        if (HasCaption("更多安排")) Press("更多安排");
        Hit("layout.edit"); Settle();
        Require(!Has("layout.edit") && Has("layout.cancel") && Has("layout.apply") && InView(All<TextBlock>(body).Single(x => Id(x) == "layout.heading")), "editor not reached");
    }

    void ClearLayout()
    {
        Hit("layout.letters"); Hit("layout.recent");
        foreach (string key in new[] { "rod", "trip", "lab" }) Hit("layout.pin." + key);
    }

    internal void SailLayout()
    {
        OpenLayout();
        Hit("layout.pin.garden");
        Require(!Button("layout.apply").IsEnabled && Has("layout.swap.rod"),"no replacement");
        Picture("replace",712,561);
        Hit("layout.swap.rod");
        Require(Button("layout.pin.garden").Content.ToString()!.StartsWith("✓ 1") && !Has("layout.swap.rod"),"wrong slot");
        Hit("layout.pin.rod");Hit("layout.swap.garden");
        Hit("layout.pin.market");Hit("layout.keep");
        Require(Button("layout.pin.rod").Content.ToString()!.StartsWith("✓ 1"),"shortcut order");
        ClearLayout(); Hit("layout.cancel");
        Require(Has("home.rod") && Has("home.letter") && HasCaption("查看手记"), "cancel lost defaults");
        OpenLayout(); ClearLayout(); Hit("layout.apply"); Settle();
        Require(!Has("home.letter") && !Has("home.lab") && !HasCaption("查看手记") && Has("pat"), "quiet layout");
        Require(!File.Exists(Path.Combine(folder, "home-layout.json")), "demo wrote preferences");
        Picture("quiet");
        pet.Start(pet.Book.Courses["code.1"]); Go(0); Settle();
        Require(Has("home.exercise") && !Has("home.letter"), "hidden active lesson"); Finish();
        pet.Care(22); Go(0); Settle();
        Require(Has("meal.home") && Has("home.food") && !Has("home.letter"), "hidden hunger");
        Picture("quiet-hungry");

        string profile = Path.Combine(folder, "personal-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(profile, "home-layout.json");
        using (var clean = new Screen(profile, demo: false))
        {
            clean.OpenLayout(); clean.ClearLayout();
            foreach (string key in new[] { "garden", "market", "clock" }) clean.Hit("layout.pin." + key);
            clean.Hit("layout.apply"); clean.Settle();
            Require(File.Exists(path) && !Directory.EnumerateFiles(profile, "*.tmp").Any(), "no atomic preference file");
            clean.Picture("pinned");
        }
        using (var reopened = new Screen(profile, dark: true, demo: false))
        {
            reopened.Go(0); reopened.Settle();
            string[] expected = ["home.garden", "home.market", "home.clock"];
            Require(reopened.Surface.Select(Id).Where(expected.Contains).SequenceEqual(expected) &&
                !reopened.Has("home.letter") && !reopened.HasCaption("查看手记"), "lost pin order");
            reopened.Picture("pinned-dark", 690, 540);
            reopened.Via("home.clock", 16, "agenda.title"); reopened.Go(0);
            reopened.Via("home.market", 3, "buy.fruit");
            Require(reopened.GetPrivate<string>("shop") == "food" && !reopened.Has("buy.lamp"), "wrong food tab");
            reopened.Go(0); reopened.Via("home.garden", 13, "看花盆");
            reopened.OpenLayout();
            reopened.Hit("layout.pin.market"); reopened.Hit("layout.pin.clock");
            reopened.Hit("layout.pin.cargo"); reopened.Hit("layout.pin.short");
            reopened.Hit("layout.apply");
            reopened.Via("home.cargo", 15, "cargo.daily"); reopened.Go(0);
            reopened.Via("home.short", 2, "job.sort.time");
            Require(reopened.pet.Current == null && reopened.pet.State.Minor == 0, "shortcut started shift");
            reopened.OpenLayout(); reopened.Hit("layout.reset"); reopened.Hit("layout.apply");
        }
        foreach (string file in new[] { "pinned.png", "pinned-dark.png" })
            File.Copy(Path.Combine(profile, file), Path.Combine(folder, file), true);
        using (var defaults = new Screen(profile, demo: false))
        {
            defaults.Go(0); defaults.Settle();
            Require(defaults.Has("home.letter") && defaults.Has("home.rod") && defaults.Has("home.trip") &&
                defaults.Has("home.lab") && defaults.HasCaption("查看手记"), "restore defaults");
        }
        string[] badLayouts = ["{", "null", new string('x', 4097),
            """{"Shortcuts":[]}""",
            """{"Letters":true,"Recent":true,"Shortcuts":["trip"],"Future":true}""",
            """{"Letters":true,"Recent":true,"Shortcuts":["unknown"]}""",
            """{"Letters":true,"Recent":false,"Shortcuts":["rod","rod"]}""",
            """{"Letters":true,"Recent":true,"Shortcuts":["rod","lab","trip","clock"]}"""];
        foreach (string bad in badLayouts)
        {
            File.WriteAllText(path, bad);
            using var invalid = new Screen(profile, demo: false);
            invalid.OpenLayout();
            Require(invalid.Has("home.rod") && invalid.Content.Contains("无法读取原布局"), "invalid settings accepted");
            invalid.Hit("layout.letters"); invalid.Hit("layout.apply");
            Require(!invalid.Has("home.letter") && File.ReadAllText(path) == bad, "invalid source overwritten");
        }
        Console.WriteLine($"LAYOUT options=8 defaults=3 demoNoWrite=True order=True cancel=True reset=True shortcuts=5 hunger=True exercise=True protected={badLayouts.Length}");
    }

    internal void SailActions()
    {
        Go(5); Settle();
        var composer = Find<Panel>("Composer");
        var entry = All<TextBox>(composer).First();
        foreach (var button in Surface.Where(b => Id(b).StartsWith("chat.ask.")).ToArray())
        {
            Click(button);
            Require(entry.Text == ElementName(button) && !button.IsEnabled, "suggestion not filled");
            var reply = GetPrivate<PetNest.Application.DialogSession>("session").SendAsync(entry.Text, prefs.Chat).GetAwaiter().GetResult();
            Require(reply.Reply != null && !reply.Reply.Body.Contains("我现在只会查本地记录"), "unsupported offline question " + entry.Text);
            Console.WriteLine($"EXAMPLE {entry.Text} {reply.Reply!.Body}");
            entry.Text = "";
        }
        Go(6); Settle();
        foreach (var (key, min, max) in new[] { ("look.size", 96, 480), ("look.transparency", 0, 90) })
        {
            var gauge = All<Slider>(body).Single(t => Id(t) == key);
            var track = Part<Track>(gauge, "PART_Track");
            Require(track.Minimum == min && track.Maximum == max && track.Value == gauge.Value &&
                track.Thumb.ActualWidth >= 16 && track.ActualHeight >= 16 && gauge.IsMoveToPointEnabled &&
                gauge.IsSnapToTickEnabled && gauge.Focusable, "slider " + key);
            Console.WriteLine($"SLIDER {key} range={min}:{max} current={track.Value} thumb={track.Thumb.ActualWidth} focusable=True");
        }
        Go(7); Press("禁止读取"); Go(5); Settle();
        Require(!Has("chat.ask.food") && !All<Button>(composer).Any(b => Id(b).StartsWith("chat.fill.") || Id(b) == "chat.prompts"), "suggested denied data");
        Go(7); Press("允许读取"); Press("情绪反应 · 开");
        Require(!prefs.Chat.Mood, "mood label did not affect actual setting"); Press("情绪反应 · 关");
        Go(8); Settle();
        Require(!Has("voice.submit") && !Has("vram.submit") && Has("input.enable"), "too many idle settings");
        var stale = Button("speech.expand");
        Hit("speech.expand"); Settle();
        Require(Has("voice.submit") && !Has("vram.submit"), "voice expanded other sections");
        Box("voice.field.0").Text = "119";
        Hit("speech.expand"); Settle();
        Require(Content.Contains("尚未应用") && !Has("voice.submit"), "draft warning missing");
        Click(stale); Settle();
        Require(!Has("voice.submit"), "stale expand changed settings");
        Hit("speech.expand");
        Require(Box("voice.field.0").Text == "119" && prefs.Voice.Speed != 119, "draft lost or applied");
        Hit("voice.submit");
        Require(prefs.Voice.Speed == 119 && prefs.Voice.Mode.ToString() == "Off", "saving voice enabled it");
        Hit("input.expand"); Press("免按住"); Hit("input.expand");
        Require(!Has("dictation.submit") && !GetPrivate<bool>("enableMic") && !prefs.Initiative.Enabled, "manual permission changed");
        Require(!Has("gpu.expand"), "GPU shown offline"); ConnectLocal(); Go(8);
        Hit("gpu.expand"); Settle(); Require(InView(Button("vram.submit")), "GPU settings landed outside viewport");
        Go(9); Settle();
        Require(!Content.Contains("Ctrl+5"), "keyboard dump");
        Hit("keys.expand"); Settle();
        Require(Content.Contains("Ctrl+5") && Content.Contains("F1") && Content.Contains("F8"), "missing keyboard shortcuts");
        Picture("shortcuts"); Hit("keys.expand");
        Console.WriteLine("SETTINGS speech/gpu/dictation/keys=4 drafts=True staleIgnored=True off=True mic=False initiative=False");

        Go(10); Settle();
        bool Can(string title) => Button(title, true).IsEnabled;
        Require(!Can("存入活期") && !Can("取到钱包") && Has("cash.earn") && !Content.Contains("存入后"), "empty enables transfer");
        Via("cash.earn", 2, "job.sort.time");
        Require(pet.Current == null && pet.State.Minor == 0, "job auto-started");
        Salary(); Go(10); Settle();
        Trial("cash", "1.001"); Require(!Can("存入活期") && !Can("取到钱包"), "invalid transfer");
        Trial("cash", Rules.Money(pet.Town.Wallet)); Require(Can("存入活期") && !Can("取到钱包"), "exact deposit");
        Trial("cash", Rules.Money(pet.Town.Wallet + 1)); Require(!Can("存入活期"), "overdraft");
        void Post(FinanceOrder order) => pet.ConfirmFunds(pet.PreviewFunds(order));
        Post(new FinanceOrder("deposit", 2000)); Post(new FinanceOrder("goal", 2000, "", 10, Buy: true, "短途旅行"));
        Post(new FinanceOrder("earmark", 800)); Refresh();
        Trial("cash", "12"); Require(Can("取到钱包") && Can("存入活期"), "exact withdrawal");
        Trial("cash", "12.01"); Require(!Can("取到钱包") && Can("存入活期"), "reserved funds available");
        Press("定存与小镇券"); Trial("term", "9.99"); Require(!Can("3 天 · 0.6%"), "term below minimum");
        Trial("term", "10"); Require(Can("3 天 · 0.6%") && Can("7 天 · 1.8%") && Can("14 天 · 4.2%"), "term minimum");
        Console.WriteLine("WALLET empty=0 funded=2 reserve=8 exact=12 plus0.01=blocked invalid=blocked minimum=10");
        Go(11); Settle();
        var first = pet.Town.Stocks.First();
        Require(Surface.Count(b => Id(b).StartsWith("quote.")) == pet.Town.Stocks.Count && !HasCaption("查看与交易"), "quote links");
        foreach (var item in pet.Town.Stocks)
            Require(ElementName(Button("quote." + item.Company.Id)).Contains(item.Company.Name), "company label");
        Hit("quote." + first.Company.Id);
        Trial("ticket", "1", "0.99");
        Require(Can("现价买入") && !Can("现价卖出") && !Can("挂买单") && !Can("挂卖单"), "invalid limit leaked");
        Trial("ticket", "0", "1"); Require(!Can("现价买入") && !Can("挂买单"), "zero units");
        Trial("ticket", "1", "1"); Require(Can("挂买单") && !Can("挂卖单"), "valid limit");
        Post(new FinanceOrder("trade", 0, first.Company.Id, 1, true)); Refresh();
        Trial("ticket", "1", "1"); Require(Can("挂卖单") && Can("现价卖出"), "owned stock");
        Post(new FinanceOrder("limit", first.Price * 2, first.Company.Id, 1, false)); Refresh();
        Trial("ticket", "1", "1");
        Require(!Can("挂卖单") && !Can("现价卖出") && pet.Town.Orders.Count == 1, "frozen stock sale");
        Press("全部行情"); Settle();
        var activeQuote = Button("quote." + first.Company.Id);
        Require(All<TextBlock>(activeQuote).Any(t => t.Text.Contains("持有 1 股（冻结 1 股）")), "frozen shares invisible");
        Console.WriteLine("STOCK quantity=0 blocked separateLimit=True owned=1 sell=True frozen=1 sell=False");
        CheckHidden();
    }
}
