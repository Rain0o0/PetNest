using System.Windows;
using System.Windows.Controls;

namespace PetNest.Harbor;

internal sealed class Delivery
{
    public sealed record Stop(string Id, string Gift, string Action, string Request, string Reply);
    public sealed record Ending(string Name, string Letter);

    static readonly Stop[] route =
    [
        new("kitchen", "面包", "装一袋面包", "小麦递来两张纸条，一张记着个数，一张记着重量。", "小麦把纸袋口卷了两道。一路上都闻得到麦香。"),
        new("green", "花种", "带一包花种", "禾腾不出手。先帮忙浇透这盘苗，桌上那包种子就能带走。", "禾写下「三月播种」，把小纸包塞进邮袋的夹层。"),
        new("sound", "曲谱", "捎一段曲子", "秋弦在纸上写下一串音符，想听你试奏一遍。", "秋弦给最后一个音符添了一条小尾巴。曲子有了名字，叫《晚风》。"),
        new("library", "旧信", "找一封旧信", "砚记得信夹在一对书签中间。先把散落的书签配好对。", "砚把信压平。那层浅蓝色的信封，已经在书里等了三年。"),
        new("ferry", "车站", "赶末班车", "岬举起了信号旗。把转辙器拨到位，末班车就能靠站。", ""),
        new("tower", "灯塔", "乘船去灯塔", "漪在塔顶打了两次灯。沿途收齐浮灯，再从背风处靠岸。", "")
    ];

    public static readonly Ending[] Endings =
    [
        new("车厢里的小合奏", "末班车只坐着三个人。岬拿纸袋打拍子，对面的乘客用口哨吹高音。车开到终点，最后一块面包刚好分完。"),
        new("会唱歌的面包屑", "漪刚哼到第二行，塔外就有海鸥接了一声。她把面包屑扫到窗台上，把合唱的部分补进谱子里。"),
        new("还热着呢", "信上只有一句话：「下夜班，记得吃早饭。」岬把纸袋贴在脸颊上。那天最后一班车准点进站，站台上的灯却多亮了十分钟。"),
        new("窗台上的第二只碟子", "漪认出了信封上的笔迹。她把面包掰成两半，找出另一只碟子。天一亮，交班的人推门进来，说了声「我回来了」。"),
        new("站台报春", "岬把花种撒进废枕木之间。开春后，每逢第一班列车进站，售票亭里就会响起那段短短的《晚风》。"),
        new("风的谱架", "漪把花种分进七只空罐头盒，照着曲谱高低排在石阶上。风从海面吹来，嫩叶依次弯下腰。"),
        new("寄到下一站", "信上画着一列绿皮火车。岬给沿线每个小站分了一点花种。后来，每张回寄的车票背面都夹着一片花瓣。"),
        new("灯塔下的花园", "旧信里有张小地图，红点正落在塔下那片空地。漪挖开松土，找到一块写着「留给春天」的木牌。她把花种撒在木牌四周。")
    ];

    public int Stage { get; private set; }
    public int Path { get; private set; }
    public int Moves { get; private set; }
    public bool Helped { get; private set; }
    public Round? Current { get; private set; }
    public bool Done => Stage == 3;
    int selected;

    public static bool Valid(int path, Stamp? stamp) => (uint)path < Endings.Length &&
        stamp is { Best: > 0, FirstDay: > 0 } && stamp.FirstDay <= DateOnly.MaxValue.DayNumber &&
        (stamp.Solo == null || stamp.Solo >= stamp.Best);

    public Stop Option(int side) => route[Stage * 2 + side];
    public Stop Chosen => Option(selected);
    public Stop Last => route[(Stage - 1) * 2 + (Path & 1)];

    public static string Address(int path, int length = 3) => string.Join("  →  ",
        Enumerable.Range(0, length).Select(n => route[2 * n + ((path >> (length - n - 1)) & 1)].Gift));

    public int Found(int side, IEnumerable<int> delivered) =>
        delivered.Count(id => (id >> (2 - Stage)) == (Path * 2 + side));

    public Round Board(int side) => new(new Ticket(Option(side).Id, Stage), 1871 + Stage * 151 + Path * 67);

    public bool Choose(int side)
    {
        if (Done || Current != null || (uint)side > 1) return false;
        selected = side;
        Current = Board(side);
        return true;
    }

    public void Back() => Current = null;

    public bool Finish(Round game)
    {
        if (game != Current || Done || !game.Won) return false;
        Moves += game.Moves;
        Helped |= game.UsedHelp;
        Path = Path * 2 + selected;
        Stage++;
        Current = null;
        return true;
    }
}

public sealed partial class HarborPanel
{
    Delivery delivery = new();
    int? receipt;

    void OpenDelivery()
    {
        visiting = null;
        Go(14, "area", "relay");
    }

    Border DeliveryEntry()
    {
        int n = book.Tides.Deliveries.Count;
        string progress = delivery.Done ? Delivery.Endings[delivery.Path].Name :
            delivery.Stage > 0 || delivery.Current != null ? $"第 {delivery.Stage + 1} 站，邮袋还在这里。" : "每站选一处街景，解三道谜题，把邮袋送到车站或灯塔。";
        return Paper(Entry("mail", $"接力邮差　{n}/8", progress,
            Cmd(delivery.Done ? "查看结局" : delivery.Current != null || delivery.Stage > 0 ? "接着送" : "出发投递",
                OpenDelivery, id: "area.relay")), 13, "Frost");
    }

    void DeliveryPage()
    {
        var route = delivery;
        var stamps = book.Tides.Deliveries;
        title.Text = "接力邮差";
        hint.Text = $"已收集 {stamps.Count} / 8 个结局　不限时，不消耗精力或物品。";
        var menu = Flow(Cmd("返回街景", Map, id: "relay.back"));
        var where = route.Done ? "邮件已送达" : $"第 {route.Stage + 1} / 3 站";
        if (route.Current != null) Append(menu, Cmd("重选本站", () =>
        {
            route.Back();
            Refresh(false, "relay.choose.0");
        }, id: "relay.leave"));
        else if (route.Done) Append(menu, Cmd("再送一趟", () =>
        {
            if (delivery != route) return;
            delivery = new();
            receipt = null;
            Refresh(false, "relay.choose.0");
        }, true, "relay.again"));
        Add(new Pair(Text(where, 17, "Ink", true), menu, 158) { Margin = new Thickness(0, 2, 0, 9) });
        if (pet.Game != null)
        {
            Add(Paper(Entry("star", "游艺室还有一局", "计时赛结束后可从这站继续送信。",
                Cmd("回游艺室", () => Go(15), true, "relay.timer"))));
            return;
        }
        if (route.Current is { } round)
        {
            var stop = route.Chosen;
            Add(Text(pet.Book.People[stop.Id].Name + "　·　" + stop.Action, 15, "Ink", true, 0, 8));
            Puzzle(round.Ticket, round, false, stop.Request, () =>
            {
                if (delivery != route || !route.Finish(round)) return;
                if (route.Done) book.Deliver(route, Day);
                Refresh(false, route.Done ? "relay.again" : "relay.choose.0");
                if (book.Warning != null) Notify(book.Warning, true);
            });
            return;
        }
        if (route.Done)
        {
            var letter = Delivery.Endings[route.Path];
            string result = $"本趟共 {route.Moves} 步　" + (route.Helped ? "用过提示" : "独立完成");
            if (stamps.TryGetValue(route.Path, out var record)) result += $"　最好 {record.Best} 步";
            var art = new Scene(route.Last.Id, pet.Now.Hour, pet.Community.Weather, false, true) { Width = 306, Height = 146 };
            Add(Paper(Stack(new Pair(Stack(Text(Delivery.Address(route.Path), 13, "Mint", true),
                Text(letter.Name, 18, "Ink", true, 7, 6), Text(letter.Letter, 14, "Ink")), art, 210, 16, true),
                new Pair(Text(result, 13), Cmd("查看护照", OpenPassport, id: "relay.passport")))));
        }
        else
        {
            var invite = route.Stage switch { 0 => "邮袋里装点什么？", 1 => "再替谁捎个口信？", _ => "天快黑了，最后一站去哪儿？" };
            if (route.Stage != 0) Add(Paper(Entry(route.Last.Id, Delivery.Address(route.Path, route.Stage) + $"　·　{route.Moves} 步", route.Last.Reply), 13, "Frost"));
            Add(Section(invite));
            for (int i = 0; i < 2; i++)
            {
                int side = i;
                var stop = route.Option(side);
                var place = Letters.Find(stop.Id);
                int got = route.Found(side, stamps.Keys);
                int limit = 1 << (2 - route.Stage);
                var choice = Cmd(stop.Action, () =>
                {
                    if (delivery != route || pet.Game != null || !route.Choose(side)) return;
                    receipt = null;
                    Refresh(false, "relay.leave");
                }, id: "relay.choose." + side);
                var status = got == 0 ? "未走过" : got == limit ? "已集齐" : $"结局 {got}/{limit}";
                Add(Paper(Entry(stop.Id, place.Place + " · " + pet.Book.People[stop.Id].Name,
                    place.Game + "　" + status, choice), 14));
            }
        }
        Add(Section($"投递簿　{stamps.Count}/8"));
        var log = new StackPanel();
        for (int i = 0; i < 8; i++)
        {
            int id = i;
            string name = Delivery.Address(id);
            if (!stamps.TryGetValue(id, out var mark))
            {
                log.Children.Add(Text(name + "　·　尚未送达", 13, "Hint", false, 5, 5));
                continue;
            }
            var ending = Delivery.Endings[id];
            var view = Cmd(receipt == id ? "收起" : "重读", () =>
            {
                receipt = receipt == id ? null : id;
                Refresh(true, "relay.read." + id);
            }, id: "relay.read." + id);
            log.Children.Add(new Pair(Text(name + "　·　" + ending.Name, 13, "Ink", true), view));
            if (receipt == id)
            {
                string score = $"最好 {mark.Best} 步" + (mark.Solo is int solo ? $"　独立 {solo} 步" : "　尚无独立纪录");
                log.Children.Add(Text(ending.Letter, 14, "Ink", false, 4, 6));
                log.Children.Add(Text($"{DateOnly.FromDayNumber(mark.FirstDay):M 月 d 日} 首次送达　{score}", 12, "Mint", false, 0, 8));
            }
        }
        Add(Paper(log, 14));
    }
}
