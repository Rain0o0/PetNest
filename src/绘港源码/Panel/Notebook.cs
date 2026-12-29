using System.IO;
using System.Text.Json;

namespace PetNest.Harbor;

internal record Stamp(int Best, int FirstDay, int? Solo);
internal sealed class Pages
{
    public int Format { get; set; } = 1;
    public Dictionary<string, Stamp> Cards { get; set; } = [];
    public HashSet<string> Practice { get; set; } = [];
    public Dictionary<string,int> Seals { get; set; } = [];
    public string? Pin { get; set; }
    public int Daily { get; set; }
    public Stamp? DailyBest { get; set; }
}

internal sealed class TidePages
{
    public int Format { get; set; } = 1;
    public HashSet<string> Findings { get; set; } = [];
    public HashSet<string> Studies { get; set; } = [];
    public HashSet<string> Revisit { get; set; } = [];
    public Dictionary<string,FreeScore> Runs {get;set;}=[];
    public bool QuietKeys {get;set;}
    public bool Festival {get;set;}
    public Dictionary<string,int> Overtime {get;set;}=[];
    public Dictionary<int,int> Encore {get;set;}=[];
    public Dictionary<string, int> Records { get; set; } = [];
    public Dictionary<int, Stamp> Deliveries { get; set; } = [];
    public DayRecord? Manifest { get; set; }
    public DayRecord? Tide { get; set; }
    public ExamHistory Exams { get; set; } = new();
    public Dictionary<string, int> Attempts { get; set; } = [];
    public string? Crest { get; set; }
    public int? FishSketch { get; set; }
    public string? Landscape { get; set; }
    public bool Provision {get;set;}
    public Dictionary<int,int> Reels {get;set;}=[];
    public bool HasFish(int id)=>Reels.ContainsKey(id) || Records.ContainsKey(PierRod.Key(id));
    public Dictionary<int,int> Helm {get;set;}=[];
    public Dictionary<string,int> Races {get;set;}=[];
    public Dictionary<int,int> Rhythm {get;set;}=[];
    public bool Circuit {get;set;}
    public Dictionary<int,int> Checks {get;set;}=[];
    public bool DoneAt(int index,int site)=>(Checks.GetValueOrDefault(index)&(1<<site))!=0;
    public int Signed(int index)=>System.Numerics.BitOperations.PopCount((uint)Checks.GetValueOrDefault(index));
    public HashSet<string> Stamped {get;set;}=[];

    public bool Seen(string route) => PetNest.Tides.Voyage.Coasts.TryGetValue(route, out var place) &&
        place.Scenes.Any(s => Findings.Contains(s.Title));

    public bool Valid()
    {
        if(Runs==null || Runs.Any(t=>t.Value is not {Valid:true} || t.Key is not ("cargo" or "waves") && !Letters.Street.Any(a=>a.Id==t.Key)))return false;
        if(Races==null || Overtime==null || Races.Concat(Overtime).Any(row=>!PetNest.Domain.Arcade.Games.ContainsKey(row.Key) || row.Value is <1 or >60000)) return false;
        if(Rhythm==null || Encore==null || Rhythm.Concat(Encore).Any(row=>!Cadence.Rates.Contains(row.Key) || row.Value is <0 or >7)) return false;
        if(Checks==null || Checks.Count>Trek.Total || Checks.Any(row=>!Trek.Fits(row.Key,row.Value))) return false;
        if(Reels==null || Reels.Any(p=>(uint)p.Key>=PierRod.Species.Length || p.Value is <1 or >31000)) return false;
        if (Helm==null || Helm.Count>HarborPanel.Charts.Length || Helm.Any(p=>p.Key<0 || p.Key>=Helm.Count || p.Value is <1 or >3)) return false;
        if (Format != 1 || Stamped==null || Stamped.Any(id=>!PetNest.Tides.Voyage.Coasts.ContainsKey(id)) || Findings == null || Studies == null || Revisit == null || Records == null ||
            Manifest?.Valid() == false || Tide?.Valid() == false || Exams == null || !Exams.Valid() ||
            Deliveries == null || Deliveries.Any(p => !Delivery.Valid(p.Key, p.Value)) ||
            Crest == "relay" && Deliveries.Count == 0 ||
            Attempts == null || Attempts.Count > Labs.Catalog.Count ||
            Attempts.Any(p => !Labs.ByKey.ContainsKey(p.Key) || p.Value < 1 || p.Value > Exams.Rounds) ||
            Crest != null && !StampLine.Crests.ContainsKey(Crest) ||
            FishSketch is int fish && ((uint)fish >= PierRod.Species.Length || !HasFish(fish)) ||
            Studies.Concat(Revisit).Any(k => string.IsNullOrWhiteSpace(k) || !Labs.ByKey.ContainsKey(k))) return false;
        var titles = PetNest.Tides.Voyage.Coasts.Values.SelectMany(x => x.Scenes).Select(s => s.Title).ToHashSet();
        if (!Findings.IsSubsetOf(titles) || Landscape != null && !Seen(Landscape) && !Stamped.Contains(Landscape)) return false;
        var keys = Enumerable.Range(0, CargoRound.Docks.Length).SelectMany(x => new[] { "cargo." + x, "solo." + x })
            .Concat(Enumerable.Range(0, PierRod.Species.Length).Select(PierRod.Key)).ToHashSet();
        return Records.All(item => keys.Contains(item.Key) && item.Value is > 0 and <= 1000000);
    }
}

internal sealed class Notebook
{
    readonly string? file;
    readonly string? tideFile;
    bool tideReadOnly;
    string? tideWarning;
    string? paperWarning;
    bool readOnly;
    public Pages Data { get; private set; } = new();
    public TidePages Tides { get; private set; } = new();
    public string? Warning => paperWarning ?? tideWarning;
    public int Count => Data.Cards.Count;
    public Ticket? Display => Data.Pin is null || Tides.Landscape != null ? null : Ticket.Album.First(t => t.Key == Data.Pin);
    public Stamp? Score(Ticket t) => t.Day == 0 ? Data.Cards.GetValueOrDefault(t.Key)
        : Data.Daily == t.Day ? Data.DailyBest : null;
    public int Earned(string resident) => Letters.Find(resident).Mail
        .Select((_, i) => new Ticket(resident, i)).TakeWhile(t => Score(t) != null).Count();
    public Ticket Next(string id) => new(id, Math.Min(Earned(id), 2));

    internal static bool Valid(Pages data)
    {
        static bool Record(Stamp? s) => s is { Best: > 0, FirstDay: > 0 } && s.FirstDay <= DateOnly.MaxValue.DayNumber &&
            (s.Solo == null || s.Solo >= s.Best);
        if (data is not { Format: 1, Cards: not null, Practice: not null } ||
            data.Seals==null || data.Seals.Any(p=>!data.Cards.ContainsKey(p.Key) || (uint)p.Value>=PostalPrint.Labels.Length) ||
            data.Cards.Any(p => !Record(p.Value) || !Ticket.Album.Any(t => t.Key == p.Key)) ||
            data.Practice.Any(k => string.IsNullOrEmpty(k) || !Practice.Cases.ContainsKey(k)) ||
            data.Pin != null && !data.Cards.ContainsKey(data.Pin) ||
            data.DailyBest == null && data.Daily != 0 ||
            data.DailyBest != null && (!Record(data.DailyBest) || data.Daily != data.DailyBest.FirstDay)) return false;
        return !Ticket.Album.Any(t => t.Chapter > 0 && data.Cards.ContainsKey(t.Key) &&
            !data.Cards.ContainsKey(new Ticket(t.Id, t.Chapter - 1).Key));
    }

    public Notebook(string profile, bool demo)
    {
        if (demo) return;
        tideFile = Path.Combine(profile, "tide-notebook.json");
        if (File.Exists(tideFile))
        {
            try
            {
                using var input = File.OpenRead(tideFile);
                if (input.Length > 128 * 1024) throw new InvalidDataException();
                var data = JsonSerializer.Deserialize<TidePages>(input);
                if (data == null || !data.Valid()) throw new InvalidDataException();
                Tides = data;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            {
                tideReadOnly = true;
                tideWarning = "潮汐手册没能打开，原文件已保留。这次的研习、剪贴和游艺记录只留到退出。";
            }
        }
        file = Path.Combine(profile, "harbor-notebook.json");
        if (!File.Exists(file)) return;
        try
        {
            using var stream = File.OpenRead(file);
            if (stream.Length > 128 * 1024) throw new InvalidDataException();
            var data = JsonSerializer.Deserialize<Pages>(stream);
            if (data == null || !Valid(data)) throw new InvalidDataException();
            Data = data;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            readOnly = true;
            paperWarning = "没能读出明信片册，原文件已保留。这次的明信片和练习只记到退出。";
        }
    }

    public void Manage(bool? meal=null, bool? circuit=null)
    {
        if(tideReadOnly) throw new InvalidOperationException("潮汐手册无法写入，请检查档案后重试。");
        bool oldMeal=Tides.Provision, oldCircuit=Tides.Circuit;
        Tides.Provision=meal??oldMeal;
        Tides.Circuit=circuit??oldCircuit;
        SaveTides();
        if(tideWarning!=null)
        {
            Tides.Provision=oldMeal; Tides.Circuit=oldCircuit;
            throw new InvalidOperationException("设置没有保存，仍按原来的安排执行。");
        }
    }

    public void Answer(string id)
    {
        if (Data.Practice.Add(id) || paperWarning != null) Save();
    }

    public void Keep(IEnumerable<PetNest.Contracts.Receipt> letters)
    {
        bool changed = false;
        foreach (var note in letters)
        {
            if (note.Category != "mail" || !PetNest.Tides.Voyage.Coasts.TryGetValue(note.Subject, out var coast)) continue;
            foreach (var scene in coast.Scenes)
                if (note.Detail.Contains($"「{scene.Title}」"))
                    changed |= Tides.Findings.Add(scene.Title);
        }
        if (changed) SaveTides();
    }

    public void Study(string key, bool right, bool independent)
    {
        bool changed = right && Tides.Studies.Add(key);
        changed |= right && independent ? Tides.Revisit.Remove(key) : Tides.Revisit.Add(key);
        if (changed) SaveTides();
    }

    public void Grade(Exam test)
    {
        if (test.Finish(Tides)) SaveTides();
    }

    public void Wear(string? key)
    {
        if (key == Tides.Crest || key != null && !StampLine.Crests.ContainsKey(key)) return;
        Tides.Crest = key;
        SaveTides();
    }

    public void Record(string game, int result, bool lower = false)
    {
        if (result < 1 || result > 1000000) return;
        int best = Tides.Records.GetValueOrDefault(game);
        if (best > 0 && (lower ? best <= result : best >= result)) return;
        Tides.Records[game] = result;
        SaveTides();
    }

    public void SaveRun(string id,FreeScore score)
    {
        if(!score.Valid || score==Tides.Runs.GetValueOrDefault(id))return;
        Tides.Runs[id]=score;
        SaveTides();
    }

    public void MuteKeys(bool quiet)
    {
        Tides.QuietKeys=quiet;
        SaveTides();
    }

    public void FinishCargo(CargoRound game, int day)
    {
        if (!game.Won || game.Level<0 && game.Day==0) return;
        if (game.Day == 0)
        {
            Record("cargo." + game.Level, game.Moves, true);
            if (!game.UsedHint) Record("solo." + game.Level, game.Moves, true);
            return;
        }
        var score = DayRecord.Finish(Tides.Manifest, day, game.Day, game.Moves, game.Puzzle.Par, !game.UsedHint);
        if (score == Tides.Manifest) return;
        Tides.Manifest = score;
        SaveTides();
    }

    public void FinishFishing(PierRod rod, int day)
    {
        if (rod.Line.Status != LineState.Landed) return;
        if (rod.Tide is not { } trip)
        {
            Record(PierRod.Key(rod.Index), rod.Turn, true);
            return;
        }
        if(trip.Day==0)return;
        var score = DayRecord.Finish(Tides.Tide, day, trip.Day, rod.Turn, trip.Par, true);
        if (score == Tides.Tide) return;
        Tides.Tide = score;
        SaveTides();
    }

    public bool Confirm(CircuitSheet sheet,int point,int choice)
    {
        if((uint)point>=5 || (uint)choice>=4) return false;
        var work=Trek.WorkAt(sheet,point);
        if(!Trek.Fits(sheet.Index,1<<work.Site) || !work.Correct(work.Items[choice])) return false;
        if(!Tides.DoneAt(sheet.Index,work.Site))
        {
            Tides.Checks[sheet.Index]=Tides.Checks.GetValueOrDefault(sheet.Index)|(1<<work.Site);
            SaveTides();
        }
        return true;
    }

    public void SetFestival(bool plus)
    {
        if(plus==Tides.Festival)return;
        Tides.Festival=plus;
        SaveTides();
    }

    public void RecordSprint(SprintResult race)
    {
        if(race.Millis<1 || race.Millis>60000 || !PetNest.Domain.Arcade.Games.ContainsKey(race.Game)) return;
        bool changed=false;
        var records=race.Plus?Tides.Overtime:Tides.Races;
        var marks=race.Plus?Tides.Encore:Tides.Rhythm;
        if(records.GetValueOrDefault(race.Game,int.MaxValue)>race.Millis)
        {
            records[race.Game]=race.Millis;
            changed=true;
        }
        if(race.Game=="beats" && Cadence.Rates.Contains(race.Rate) && race.OnTime is >=0 and <=7 && marks.GetValueOrDefault(race.Rate,-1)<race.OnTime)
        {
            marks[race.Rate]=race.OnTime;
            changed=true;
        }
        if(changed) SaveTides();
    }

    public void RecordReel(Angler game)
    {
        if(game.Phase!=ReelPhase.Caught || Tides.Reels.GetValueOrDefault(game.Id,int.MaxValue)<=game.ScoreMs) return;
        Tides.Reels[game.Id]=game.ScoreMs;
        SaveTides();
    }

    public void SaveCourse(int i,Round r)
    {
        if(!r.Won || r.Ticket.Id!="tower" || i<0 || i>Tides.Helm.Count || i>=HarborPanel.Charts.Length) return;
        int stars=r.UsedHelp?1:r.UsedFuel==r.BestFuel?3:2;
        if(stars<=Tides.Helm.GetValueOrDefault(i)) return;
        Tides.Helm[i]=stars;
        SaveTides();
    }

    public void DisplayFish(int? fish)
    {
        if (fish is int index && ((uint)index >= PierRod.Species.Length || !Tides.HasFish(index))) return;
        Tides.FishSketch = fish;
        SaveTides();
    }

    public void Window(string? route)
    {
        if (route == Tides.Landscape || route != null && !Tides.Seen(route) && !Tides.Stamped.Contains(route)) return;
        Tides.Landscape = route;
        SaveTides();
    }

    public int Seal(Ticket t) => Data.Seals.GetValueOrDefault(t.Key,-1);

    public void Frank(Ticket t,int mark)
    {
        if(t.Day!=0 || Score(t)==null || (uint)mark>=PostalPrint.Labels.Length || Seal(t)==mark) return;
        Data.Seals[t.Key]=mark;
        Save();
    }

    public void Pin(Ticket? t)
    {
        if (t != null && (t.Value.Day != 0 || Score(t.Value) == null)) return;
        Window(null);
        Data.Pin = t?.Key;
        Save();
    }

    public void Deliver(Delivery route, int day)
    {
        if (!route.Done) return;
        var previous = Tides.Deliveries.GetValueOrDefault(route.Path);
        int best = Math.Min(route.Moves, previous?.Best ?? int.MaxValue);
        int? independent = route.Helped ? previous?.Solo : Math.Min(route.Moves, previous?.Solo ?? int.MaxValue);
        var record = new Stamp(best, previous?.FirstDay ?? day, independent);
        if (previous == record || !Delivery.Valid(route.Path, record)) return;
        Tides.Deliveries[route.Path] = record;
        SaveTides();
    }

    public void Finish(Round round, int day)
    {
        var t = round.Ticket;
        if (!round.Won || t.Day != 0 && t.Day != day || t.Day == 0 && t.Chapter > Earned(t.Id)) return;
        var old = Score(t);
        int best = Math.Min(round.Moves, old?.Best ?? int.MaxValue);
        int? solo = round.UsedHelp ? old?.Solo : Math.Min(round.Moves, old?.Solo ?? int.MaxValue);
        var stamp = new Stamp(best, old?.FirstDay ?? day, solo);
        if (t.Day == 0) Data.Cards[t.Key] = stamp;
        else if (day >= Data.Daily)
        {
            Data.Daily = day;
            Data.DailyBest = stamp;
        }
        Save();
    }

    void Save()
    {
        if (file == null || readOnly) return;
        paperWarning = SaveFile(file, Data) ? null : "明信片册没能写入存档。检查文件夹后，再做一道练习或换一次窗景就能重试。";
    }

    void SaveTides()
    {
        if (tideFile == null || tideReadOnly) return;
        tideWarning = Tides.Valid() && SaveFile(tideFile, Tides) ? null : "潮汐手册没能保存。检查文件夹后再做一道研习题。";
    }

    static bool SaveFile<T>(string path, T pages)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(pages));
            File.Move(temp, path, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); } catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
