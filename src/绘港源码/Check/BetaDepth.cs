using Board = PetNest.Contracts.Board;
using PetNest.Domain;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static bool BlindRound(Round r, int seed, bool cycle)
    {
        var random = new Random(seed);
        int limit = Math.Clamp(4 * r.Target, 24, 100);
        int next = 0;
        r.Reset();
        if (r.Ticket.Id == "sound") r.Move(-1);
        for (int n = 0; n < limit && !r.Won; n++)
        {
            var cells = Enumerable.Range(0, r.Tiles.Length).Where(r.Legal).ToArray();
            if (cells.Length == 0) break;
            int choice = cycle ? cells.FirstOrDefault(x => x >= next, cells[0]) : cells[random.Next(cells.Length)];
            if (!r.Move(choice)) throw new InvalidOperationException("legal move declined");
            next = (choice + 1) % r.Tiles.Length;
        }
        return r.Won;
    }

    static int[] OpenCells(Board game) => Enumerable.Range(0, game.Tiles.Length)
        .Where(i => game.Kind is not ("shelf" or "sky") || !game.Path.Take(game.Progress).Contains(game.Tiles[i])).ToArray();

    static bool BlindRace(Board game, int seed, bool cycle)
    {
        var random = new Random(seed);
        int next = 0;
        for (int n = 0; n < 60 && !game.Won; n++)
        {
            var cells = OpenCells(game);
            if (cells.Length == 0) break;
            int choice = cycle ? cells.FirstOrDefault(x => x >= next, cells[0]) : cells[random.Next(cells.Length)];
            game = Arcade.Tap(game, choice);
            next = (choice + 1) % game.Tiles.Length;
        }
        return game.Won;
    }

    static void CheckRace(string kind, int samples)
    {
        int random = 0, cycle = 0, checks = 0;
        for (int n = 1; n <= samples; n++)
        {
            var game = Arcade.Open(kind, n.ToString(), "");
            if (BlindRace(game, 321 + n, true)) cycle++;
            if (BlindRace(game, 321 + n, false)) random++;
            for (int step = 0; step < 60 && !game.Won; step++)
            {
                int at = game.Progress;
                int right = kind == "puzzle" ? game.Selected >= 0 ? Array.IndexOf(game.Tiles, game.Selected) :
                    OpenCells(game).First(i => game.Tiles[i] != i) : Array.IndexOf(game.Tiles, game.Path[at]);
                int wrong = OpenCells(game).FirstOrDefault(i => i != right, -1);
                if (kind != "puzzle" && wrong >= 0)
                {
                    var miss = Arcade.Tap(game, wrong);
                    int expect = kind switch { "beats" => at / 4 * 4, "sky" => 0, _ => at / 3 * 3 };
                    Require(miss.Progress == expect && miss.Slips == game.Slips + 1 && !miss.Won,
                        $"{kind} miss at {at} should rewind to {expect}, got {miss.Progress}");
                    checks++;
                }
                game = Arcade.Tap(game, right);
            }
            Require(game.Won, "unreachable race: " + kind);
        }
        Console.WriteLine($"race {kind}: {samples} solved, {checks} miss positions, random={random}, cycle={cycle}");
        Require(cycle <= samples / 12 && random <= samples / 10, "unguarded race " + kind);
    }

    static void CheckMechanic(Round r)
    {
        if (r.Ticket.Id == "kitchen")
        {
            int[] best = BestTrail(r);
            r.Reset();
            int size = r.Capacity;
            foreach (var i in best.Take(size)) Require(r.Move(i), "first bag");
            Require(r.Count == 0 && r.TotalPacked == size && r.TotalWeight == r.Goal && !r.Won &&
                best.Take(size).All(k => r.Packed(k) && !r.Legal(k)), "stock reused");
            r.Undo();
            Require(r.Sealed == 0 && r.Count == size - 1, "undo seal");
            foreach (var i in best.Skip(size - 1)) Require(r.Move(i), "remaining stock");
            Require(r.Won && r.TotalPacked == best.Length && r.TotalWeight == best.Sum(i => r.Tiles[i]), "bag totals");
        }
        if (r.Ticket.Id == "library")
        {
            int wanted = r.Requested;
            int other = (wanted + 1) % (r.Tiles.Length / 2);
            r.Study();
            Require(r.Studying && !r.Move(0) && r.FaceUp(0) && !r.UsedHelp, "study lock");
            r.Study();
            int a = Array.IndexOf(r.Tiles, other), b = Array.LastIndexOf(r.Tiles, other);
            Require(r.Move(a) && r.Move(b) && r.Count == 0 && r.Requested == wanted, "out of order pair");
            r.Study();
            Require(!r.Studying && !r.UsedHelp, "midgame peek");
            Require(r.Move(Array.IndexOf(r.Tiles, wanted)) && r.Move(Array.LastIndexOf(r.Tiles, wanted)) &&
                r.Count == 2 && r.Requested != wanted && !r.Legal(Array.IndexOf(r.Tiles, wanted)), "matched pair");
            r.Undo();
            Require(r.Count == 0 && r.Requested == wanted && r.UsedHelp, "undo pair");
        }
        if (r.Ticket.Id == "sound")
        {
            r.Move(-1);
            for (int i = 0; i < r.Melody.Length; i++)
            {
                int pitch = r.Melody[i];
                Require(r.Move((pitch + 1) % r.Tiles.Length) && r.WrongNotes == 1 &&
                    r.Progress == r.PhraseStart(i) && !r.Won, "rewind phrase");
                r.Undo();
                Require(r.WrongNotes == 0 && r.Progress == i && r.UsedHelp && r.Move(pitch), "undo pitch");
            }
            Require(r.Won && r.Stars == 1, "undo scoring");
        }
    }

    internal void BetaDepth()
    {
        const int samples = 300;
        foreach (string kind in Arcade.Games.Keys) CheckRace(kind, samples);
        foreach (var place in Letters.Street)
        for (int grade = 0; grade <= 2; grade++)
        {
            int cycle = 0, random = 0;
            for (int sample = 1; sample <= samples; sample++)
            {
                var r = new Round(new Ticket(place.Id, grade), sample * 4051, true);
                CheckMechanic(r);
                if (BlindRound(r, 3408 + sample, true)) cycle++;
                if (BlindRound(r, 3408 + sample, false)) random++;
                r.Reset();
                var path = BestTrail(r);
                r.Reset();
                Require(path.All(i => r.Move(i)) && r.Won && r.Stars == 3, "independent score");
            }
            Console.WriteLine($"free {place.Id}/{grade}: {samples} solved, cycle={cycle}, random={random}");
            Require(cycle <= samples / 8 && random <= samples / 6, "unguarded round " + place.Id);
        }
        int trials = 0;
        for (int id = 0; id < PierRod.Species.Length; id++)
        {
            var basis = PierRod.Species[id];
            Require(CastPath(basis).Distinct().Count() >= 2, "one-button catch");
            for (int seed = 1; seed <= samples; seed++)
            {
                var target = Challenges.Drift(seed, id);
                foreach (int step in Enumerable.Range(0, 3))
                {
                    var rod = new PierRod();
                    rod.Cast(id, target);
                    while (rod.On) rod.Pull(step);
                    Require(rod.Line.Status != LineState.Landed, "one-button tide");
                    trials++;
                }
            }
        }
        Console.WriteLine($"PASS 5400 free boards + 1500 timed rounds; {trials} held-key tide attempts, no catch.");
    }
}
