using System.IO;
using System.Text;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    int DeliverLeg(int side, bool assist = false, bool pause = false, string? survey = null)
    {
        var route = Detail<Delivery>("delivery");
        int stage = route.Stage;
        int prefix = route.Path;
        int prior = route.Moves;
        var solver = route.Board(side);
        Hit("relay.choose." + side);
        var board = route.Current ?? throw new InvalidOperationException("no puzzle");
        Require(!route.Finish(board) && !route.Choose(1 - side), "skip stage");
        if (survey != null) ReadPage(survey, true);
        if (assist) Hit("help");
        if (pause)
        {
            int first = solver.Hint().Cell;
            Hit(first < 0 ? "ready" : "tile." + first);
            Go(0);
            Go(14);
            Require(route.Current == board && board.Steps.Count == 1, "switch lost progress");
            Hit("relay.back"); Hit("area.relay");
            Require(route.Current == board && board.Steps.Count == 1, "return to town lost progress");
            Hit(first<0?"reset":"undo");
            Require(board.Steps.Count == 0 && board.UsedHelp == assist, "undo counts");
        }
        int moves = 0;
        while (!solver.Won)
        {
            var cell = solver.Hint().Cell;
            Require(++moves <= 150 && solver.Move(cell), "broken solution");
            Hit(cell < 0 ? "ready" : "tile." + cell);
        }
        Require(route.Current == null && route.Stage == stage + 1 && route.Path == 2 * prefix + side &&
            route.Moves == prior + solver.Moves && !route.Finish(board), "delivery duplicate or stale step");
        return moves;
    }

    internal void DeliveryChecks()
    {
        Go(14);
        Hit("area.relay");
        int day = pet.Community.Day;
        var book = Detail<Notebook>("book");
        string directory = Path.Combine(folder, "delivery-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var disk = new Notebook(directory, false);
        var data = book.Tides;
        var titles = new HashSet<string>();
        var addresses = new HashSet<string>();
        var boards = new HashSet<string>();
        int taps = 0;
        for (int id = 0; id < 8; id++)
        {
            if (id > 0) Hit("relay.again");
            var route = Detail<Delivery>("delivery");
            if (id == 0)
            {
                Picture("start");
                Hit("relay.choose.1"); Hit("help"); Picture("help"); Hit("relay.leave");
                Require(route.Stage == 0 && route.Current == null && !route.Helped && route.Moves == 0, "branch switch");
            }
            for (int j = 0; j < 3; j++)
            {
                int side = (id >> (2 - j)) & 1;
                Require(route.Found(side, data.Deliveries.Keys) == id % (1 << (2 - j)), "missing branch " + id);
                var puzzle = route.Board(side);
                boards.Add(puzzle.Ticket.Id + ":" + string.Join(",", puzzle.Tiles) + "/" + string.Join(",", puzzle.Melody) + "/" + puzzle.Mask);
                if (id == 3 && j == 1) Theme();
                taps += DeliverLeg(side, id == 0 && j == 0, id == 0 && j != 2);
                if (id == 3 && j == 1) Picture("third");
                disk.Deliver(route, day);
                Require(disk.Tides.Deliveries.Count == id + (j == 2 ? 1 : 0), "early credit");
            }
            Require(!route.Choose(0) && route.Done && route.Path == id && data.Deliveries.Count == id + 1 &&
                data.Deliveries[id].Best == route.Moves && data.Deliveries[id].FirstDay == day &&
                (id == 0 ? data.Deliveries[id].Solo == null : data.Deliveries[id].Solo == route.Moves), "receipt " + id);
            var letter = Delivery.Endings[id];
            Require(titles.Add(letter.Name) && addresses.Add(Delivery.Address(id)) && Content.Contains(letter.Letter), "ending " + id);
            Hit("relay.read." + id);
            Require(Content.Contains("首次送达"), "reopen");
            Hit("relay.read." + id);
            if (id == 3) Picture("ending");
        }
        Hit("relay.again");
        for (int i = 0; i < 3; i++) DeliverLeg(0);
        var replay = Detail<Delivery>("delivery");
        disk.Deliver(replay, day + 1);
        disk.Deliver(replay, day + 2);
        disk.Wear("relay");
        var restored = new Notebook(directory, false);
        Require(data.Deliveries.Count == 8 && data.Deliveries[0].Solo == replay.Moves && restored.Tides.Crest == "relay" &&
            data.Deliveries.All(pair => restored.Tides.Deliveries.GetValueOrDefault(pair.Key) == pair.Value) &&
            book.Count == 0 && book.Data.Daily == 0 && pet.State is { Minor: 0, Energy: 80, Satiety: 75 } &&
            data.Records.Count == 0 && data.Manifest == null && data.Tide == null, "replay mixed books");
        Hit("relay.passport"); Hit("stamp.pin.relay");
        Require(data.Crest == "relay" && Content.Contains("完成不同投递结局　8 / 8"), "3 stamps");
        Hit("stamp.go.relay"); Hit("relay.back");
        Require(Has("area.relay"), "town return");
        string path = Path.Combine(directory, "tide-notebook.json");
        foreach (var broken in new[] { """{"Deliveries":null}""", """{"Deliveries":{"8":{"Best":1,"FirstDay":1}}}""",
            """{"Deliveries":{"0":{"Best":4,"FirstDay":2,"Solo":1}}}""", """{"Crest":"relay"}""" })
        {
            File.WriteAllText(path, broken, new UTF8Encoding(false));
            var bad = new Notebook(directory, false);
            bad.Deliver(replay, day);
            Require(bad.Warning != null && File.ReadAllText(path) == broken, "bad relay overwrite");
        }
        Require(boards.Count == 14, "duplicate puzzles: " + boards.Count);
        Console.WriteLine($"delivery: 8 endings × 3 legs, {boards.Count} distinct boards, {taps} solution taps; pause/undo/change, 1 assisted replay → solo, 3 seals; 0 postcard/currency/energy changes, reload and 4 invalid records verified");
    }
}
