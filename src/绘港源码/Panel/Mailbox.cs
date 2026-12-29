using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string mailFilter = "";
    int mailPage;

    void FlipTo(string id)
    {
        scrap = id;
        Go(12, "journeyTab", "scraps");
    }

    static string TravelClock(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("MM/dd HH:mm");

    void OnTheRoad(Visit trip, Journey route)
    {
        bool headingBack = trip.Recalled || trip.Visited == trip.Total;
        string stage = trip.Recalled ? "提前返程" : headingBack ? "正在回家" : trip.Visited == 0 ? "刚刚出发" : $"到达第 {trip.Visited} 站";
        string pace = trip.Why.StartsWith("慢游") ? "慢游" : "轻装";
        string gear = trip.Gear.Length == 0 ? "这次没带装备" : "随身带着 " + string.Join("、", trip.Gear.Select(g => pet.Book.Stock[g].Name));
        hint.Text = headingBack ? "回程的风小了。翻翻信箱，看看这趟带回了什么。" : "每到一站，信箱里就多一封信。";
        if (tip.Text.Contains('「') && tip.Text.Contains('\n')) tip.Text = $"{route.Name}捎来一封信，沿途剪贴簿也更新了。";
        var fast = list.Children.OfType<WrapPanel>().FirstOrDefault(x => x.Children.OfType<Button>().Any(b => b.Content as string == "快进至到家"));
        list.Children.RemoveRange(1, list.Children.Count - 1);
        string when = $"预计 {TravelClock(trip.Due)} 到家";
        if (!headingBack && trip.Next != trip.Due) when = $"{TravelClock(trip.Next)} 到站，{when}";
        var titleRow = Postmark(route, $"{pace}　{stage}", when, Cmd("写消息", () => Go(5), id: "trip.chat"),
            gear);
        Add(Paper(titleRow));
        if (fast != null)
        {
            if (trip.Next == trip.Due)
                foreach (var b in fast.Children.OfType<Button>().Where(b => b.Content as string == "快进至归期"))
                    b.Visibility = Visibility.Collapsed;
            Add(fast);
        }
        if (trip.Footprints.Count == 0)
        {
            var message = trip.Recalled ? "还没到第一站就掉头了。这次没有留下足迹。" :
                route.Line + "。到了就给你写信。";
            Add(Paper(Entry("mail", route.Name, message)));
            return;
        }
        foreach (var note in trip.Footprints.AsEnumerable().Reverse())
            MailRow(note, route);
    }

    void MailRow(Receipt note, Journey? place)
    {
        var page = new StackPanel();
        var head = Stack(Text(note.Title, 15, "Ink", true), Text(TravelClock(note.Time), 12, "Hint"));
        if (place != null)
        {
            var open = Cmd("翻剪贴簿", () => FlipTo(place.Id), id: "letter." + place.Id);
            page.Children.Add(IconRow("mail", head, open));
        }
        else page.Children.Add(head);
        page.Children.Add(Text(note.Detail, 14, "Ink", false, 10));
        Add(Paper(page, 17));
    }

    void ReadTravelMail(List<Receipt> letters)
    {
        list.Children.RemoveRange(1, list.Children.Count - 1);
        title.Text = "旅行信箱";
        hint.Text = "最近的信在上面。想找某一封，可以按行程筛选。";
        if (letters.Count == 0)
        {
            Add(Paper(Entry("mail", "信箱还空着", "到第一站时，第一封信就会寄回来。", Cmd(pet.Trip == null ? "去打包" : "看行程",
                () => Go(12, "journeyTab", "plan"), true, "mail.plan"))));
            return;
        }
        var shelf = new WrapPanel();
        foreach (var (key, label) in new[] { ("", "全部"), ("near", "散步"), ("day", "半日游"), ("far", "远行") })
        {
            shelf.Children.Add(Filter(label, key == mailFilter, () =>
            {
                mailFilter = key;
                mailPage = 0;
                Refresh(false, "mail.filter." + key);
            }, "mail.filter." + key));
        }
        var rows = letters.Where(n => mailFilter == "" || pet.Book.Routes.GetValueOrDefault(n.Subject)?.Tier == mailFilter).ToArray();
        const int size = 6;
        int pages = Math.Max(1, (rows.Length + size - 1) / size);
        mailPage = Math.Clamp(mailPage, 0, pages - 1);
        var flip = new WrapPanel();
        if (mailPage > 0) Append(flip, Cmd("更新的信", () => { mailPage--; Refresh(); }, id: "mail.newer"));
        Append(flip, Text(pages == 1 ? $"共 {rows.Length} 封" : $"第 {mailPage + 1} / {pages} 页"));
        if (mailPage + 1 < pages) Append(flip, Cmd("更早的信", () => { mailPage++; Refresh(); }, id: "mail.older"));
        Add(new Pair(shelf, flip, 255) { Margin = new Thickness(0, 0, 0, 6) });
        if (rows.Length == 0) Add(Paper(Entry("mail", "还没收到这类信", "换一栏看看，或者等下一次出发。")));
        foreach (var row in rows.Skip(mailPage * size).Take(size))
            MailRow(row, pet.Book.Routes.GetValueOrDefault(row.Subject));
    }

    void TravelAlbum()
    {
        list.Children.RemoveRange(1, list.Children.Count - 1);
        var album = pet.Album();
        title.Text = "旅行图鉴";
        hint.Text = $"去过 {album.Count(a => pet.Book.Routes.ContainsKey(a.Route))} / {pet.Book.Routes.Count} 处，带回 {album.Sum(a => a.Gifts)} 件纪念物。";
        var visits = album.ToDictionary(a => a.Route);
        foreach (var (tier, name) in new[] { ("near", "散步"), ("day", "半日游"), ("far", "远行") })
        {
            var routes = pet.Book.Routes.Values.Where(r => r.Tier == tier).OrderByDescending(r => visits.ContainsKey(r.Id)).ToArray();
            var page = new StackPanel();
            page.Children.Add(Section($"{name}　{routes.Count(r => visits.ContainsKey(r.Id))} / {routes.Length}"));
            foreach (var place in routes)
            {
                page.Children.Add(Rule(9));
                var visit = visits.GetValueOrDefault(place.Id);
                var item = visit?.Gifts > 0 ? $"{visit.Souvenir} × {visit.Gifts}" : $"可带回{place.Souvenir}";
                var buttons = new WrapPanel();
                if (visit?.First is { } key && pet.Dialog.ById(key) is { } note)
                    Append(buttons, Cmd("查看来历", () => Chrome.Info(host, TravelClock(note.Time) + "\n" + note.Detail, visit.Souvenir),
                        id: "origin." + place.Id));
                Append(buttons, Cmd(book.Tides.Seen(place.Id) ? "翻剪贴簿" : "看线索", () => FlipTo(place.Id), id: "album." + place.Id));
                string past = visit == null ? "还没去过" : $"去过 {visit.Visits} 次" + (tier == "far" ? "　已盖章" : "");
                page.Children.Add(Postmark(place, place.Name, item, buttons, past));
            }
            Add(Paper(page));
        }
        foreach (var old in album.Where(s => !pet.Book.Routes.ContainsKey(s.Route)))
            Add(Paper(Entry("boat", old.Name + "　旧路线", $"去过 {old.Visits} 次　{old.Souvenir} × {old.Gifts}")));
    }
}
