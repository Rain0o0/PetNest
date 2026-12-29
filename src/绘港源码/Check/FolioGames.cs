using System.IO;
using PetNest.Harbor;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static int[] BestTrail(Round r)
    {
        for(int i=0;i<128 && !r.Won;i++)
        {
            var tip=r.Hint();
            Require(r.Move(tip.Cell),$"illegal {r.Ticket} {tip} {r.Status}");
        }
        Require(r.Won && r.Moves>0 && r.Stars==1,"unsolved "+r.Ticket);
        return r.Steps.ToArray();
    }

    internal void CurrentSeedCheck()
    {
        const int count=360;
        foreach(var place in Letters.Street)
        {
            var hash=new HashSet<string>();
            int shortest=9999,longest=0;
            for(int grade=0;grade<3;grade++)
            for(int n=1;n<=count;n++)
            {
                var ticket=new Ticket(place.Id,grade);
                var r=new Round(ticket,n,true);
                string stamp=r.Keyprint;
                hash.Add(stamp);
                Require(!r.Won && r.Target>0 && !r.Move(int.MinValue) && !r.Move(100),"starts");
                var moves=BestTrail(r);
                shortest=Math.Min(r.Moves,shortest);
                longest=Math.Max(r.Moves,longest);
                r.Reset();
                Require(r.Keyprint==stamp && !r.Won && !r.UsedHelp && r.Moves==0,"reset");
                foreach(int i in moves) Require(r.Move(i),"cannot replay "+ticket);
                Require(r.Won && r.Stars==3 && !r.Move(moves[0]),$"{place.Id} score {r.Stars} {r.Volume} {r.Target}");
                Require(r.Keyprint==new Round(ticket,n,true).Keyprint,place.Id+" not repeatable");
            }
            Require(hash.Count>count*1.8,place.Id+" variety "+hash.Count);
            Console.WriteLine($"PASS {place.Id}: {count*3} generated / solved / replayed; {hash.Count} distinct, {shortest}..{longest} moves");
        }
        int total=Challenges.Count;
        var slips=new HashSet<string>();
        for(int d=1;d<=total;d++)
        {
            var job=Challenges.Cargo(d);
            Require(slips.Add(job.Layout),"duplicate layout");
            var game=new CargoRound(job);
            Unload(game);
        }
        Require(slips.Count>30000,"too few layouts");
        Console.WriteLine($"PASS cargo: {slips.Count} solvable, all shortest paths verified, no duplicate in cycle");
        var tidebook=new HashSet<string>();
        int steady=0;
        for(int fish=0;fish<9;fish++)
        for(int n=1;n<=300;n++)
        {
            var trip=Challenges.Drift(n,fish);
            var line=new PierRod();
            line.Cast(fish,trip);
            tidebook.Add(fish+"."+trip.Fish.Distance+"."+string.Join(",",trip.Fish.Pull));
            foreach(var m in CastPath(trip.Fish))line.Pull(m);
            Require(line.Line.Status==LineState.Landed && line.Turn==trip.Par,"uncatchable");
            var fresh=Land(fish,n);
            if(fresh.Poise>0)steady++;
            Require(fresh.Phase==ReelPhase.Caught && fresh.Poise<=3 && fresh.Progress==1,"reel "+fish+"/"+n);
        }
        Console.WriteLine($"PASS free fishing: 2700 catchable, {tidebook.Count} unique; 2700 live plays, {steady} steady bonuses.");
        for(int i=0;i<KeyTone.Pitch.Length;i++)
        {
            var clip=KeyTone.Synthesize(i);
            int size=BitConverter.ToInt32(clip,40);
            Require(clip.AsSpan(0,4).SequenceEqual("RIFF"u8) && size==clip.Length-44 && size>10000 && BitConverter.ToInt32(clip,24)==KeyTone.Rate,"RIFF");
            var samples=Enumerable.Range(0,size/2).Select(n=>(int)BitConverter.ToInt16(clip,44+n*2)).ToArray();
            int peak=samples.Max(x=>Math.Abs(x));
            Require(peak>2000 && peak<12000 && Math.Abs(samples[^1])<100 && samples[0]==0,"envelope");
            if(i<6 || i>=10)
            {
                int last=0;double best=0;
                for(int f=220;f<600;f++)
                {
                    double x=0,y=0,delta=2*Math.PI*f/KeyTone.Rate;
                    for(int n=0;n<samples.Length;n+=4){x+=samples[n]*Math.Cos(delta*n);y+=samples[n]*Math.Sin(delta*n);}
                    if(x*x+y*y>best){best=x*x+y*y;last=f;}
                }
                Require(Math.Abs(last-KeyTone.Pitch[i])<=1.5,"pitch "+i+" "+last);
                Console.WriteLine("PCM "+i+": "+last+" Hz, peak "+peak);
            }
        }
        Console.WriteLine("PASS thirteen key pitches, four original percussion effects, envelope/RIFF. Silent test sink.");
    }

    internal void CurrentGames(bool dark)
    {
        if(dark)Theme();
        Go(15);
        Picture("shelf",916,844);
        var book=Detail<Notebook>("book");
        long wallet=pet.Town.Wallet;
        var heard=new List<int>();
        KeyTone.Listen=(i,data)=>heard.Add(i);
        try
        {
            foreach(var place in Letters.Street)
            {
                Hit("free."+place.Id);
                Hit("free.grade.2");
                Hit("free.skip");
                var run=Detail<FreeSet>("liveSet");
                var r=run.Board;
                Require(r.Ticket.Id==place.Id && r.Free && r.Ticket.Chapter==2 && !Has("replay"),"open");
                Picture(place.Id,914,718);
                if(place.Id=="sound")
                {
                    Hit("key.desk");
                    Require(Has("studio.record") && !Button("studio.play").IsEnabled,"blank tape");
                    Hit("studio.record");
                    int[] keys=[0,10,1,11,2,12,13,3,14,4,15,16,5];
                    for(int n=0;n<keys.Length;n++)Hit("studio.tap."+n);
                    Hit("studio.record");
                    Require(heard.SequenceEqual(keys),"chromatic key maps");
                    Hit("studio.undo");
                    Hit("studio.clear");
                    Require(!Button("studio.play").IsEnabled,"uncleared tape");
                    Hit("studio.clear");Hit("studio.loop");
                    Hit("studio.play");
                    Require(heard.Count>13 && heard[13]==0,"playback not started");
                    var until=Environment.TickCount64+5500;
                    while(Environment.TickCount64<until && heard.Count<26)
                    {
                        panel.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                        Thread.Sleep(5);
                    }
                    Require(heard.Skip(13).Take(13).SequenceEqual(keys.Take(12).Append(0)),"loop timing "+string.Join(",",heard));
                    Hit("studio.play");Picture("studio");
                    Hit("studio.record");
                    for(int n=0;n<40;n++)Hit("studio.tap."+(n%13));
                    Require(!Button("studio.record").IsEnabled && ReadLabel("studio.length").Text=="48 / 48 个音","record overflow");
                    Hit("studio.back");
                    Require(!r.Playing && r.Moves==0 && !r.UsedHelp,"improvisation affected challenge");
                    Console.WriteLine("KEYDESK 13 notes, undo, clear, restore, replay, loop, cap 48, no score leak");
                    heard.Clear();
                    Picture("sound-small",692,552);
                    Require(r.Tiles.Length==8 && !Has("help"),"challenge keys");
                    for(int i=0;i<8;i++)Hit("tile."+i);
                    Require(heard.SequenceEqual(new[]{0,1,2,12,3,4,16,5}),"white notes differ");
                    heard.Clear();
                    Hit("tile.2");
                    Require(!r.Playing && heard.SequenceEqual(new[]{2}),"audition");
                    Hit("key.sound");Hit("tile.1");
                    Require(heard.Count==1 && book.Tides.QuietKeys,"mute");
                    Hit("key.sound");Hit("key.listen");
                    Require(heard.Count==2 && heard[1]==KeyTone.Natural[r.Melody[0]],"listen");
                    Hit("key.listen");
                }
                if (place.Id == "library")
                {
                    Hit("book.study");
                    Require(r.Studying && !Button("tile.0").IsEnabled && !Button("help").IsEnabled, "preview lock");
                    Picture("study",720,640);
                    Hit("book.study");
                    Require(!r.Studying && Button("tile.0").IsEnabled && !r.UsedHelp, "study end");
                }
                var steps=BestTrail(r);
                r.Reset();Refresh();
                if (place.Id == "kitchen")
                {
                    int first = r.Capacity;
                    foreach (var i in steps.Take(first)) Hit("tile."+i);
                    Require(r.Sealed != 0 && !Button("tile."+steps[0]).IsEnabled, "first bag not sealed");
                    Picture("sealed",720,635);
                    Hit("undo");
                    Require(r.Sealed == 0 && r.Count == first - 1, "undo pack");
                    Hit("reset");
                }
                foreach(int step in steps)Hit(step<0?"ready":"tile."+step);
                Require(r.Won && Has("free.next") && book.Tides.Runs[place.Id]==new FreeScore(1,1,1),"finish "+place.Id);
                Require(run.Score(book.Tides.Runs[place.Id])==new FreeScore(1,1,1),"duplicate");
                if(place.Id=="sound")Require(heard.Skip(2).SequenceEqual(r.Melody.Select(n=>KeyTone.Natural[n])),"keys did not follow input");
                if(place.Id=="library")Picture("stars");
                Hit("free.next");
                Require(run.Board.Keyprint!=r.Keyprint && !run.Board.Won && run.Chain==1,"next board");
                if(place.Id=="sound")
                {
                    Hit("ready");
                    int first=run.Board.Melody[0];
                    Hit("tile."+(first>0?first-1:1));
                    Require(run.Board.Status.Contains(first>0?"高些":"低些"),"pitch direction");
                    Picture("playing",692,552);
                    Hit("reset");
                    Require(run.Board.UsedHelp && !run.Board.Playing,"reveal after error");
                    Hit("ready");
                }
                Hit("help");
                Require(run.Board.UsedHelp,"hint");
                if(Has("reset") && Button("reset").IsEnabled)Hit("reset");
                Require(run.Board.UsedHelp,"hint scrubbed by reset");
                Hit("arcade.back");
                Hit("free."+place.Id);
                Require(run.Board.UsedHelp && Has("free.skip"),"resume");
                Hit("arcade.back");
            }
            Hit("arcade.cargo");Hit("cargo.free");Hit("cargo.swap");
            var shipment=Detail<Dictionary<int,CargoRound>>("cargo")[-2];
            Picture("random-cargo");
            Unload(new CargoRound(shipment.Puzzle),i=>Hit("cargo.stack."+i));
            Require(Has("cargo.next") && book.Tides.Runs["cargo"]==new FreeScore(1,1,1),"cargo recorded");
            Hit("cargo.reset");
            Unload(new CargoRound(shipment.Puzzle),i=>Hit("cargo.stack."+i));
            Require(book.Tides.Runs["cargo"].Finished==1,"duplicate cargo");
            Hit("cargo.next");
            Require(Detail<Dictionary<int,CargoRound>>("cargo")[-2].Layout!=shipment.Puzzle.Layout,"cargo duplicate");
            Require(book.Tides.Valid() && book.Tides.Records.Count==0 && book.Count==0 && book.Tides.Manifest==null && pet.Town.Wallet==wallet,"economy leak");
            Hit("arcade.back");Hit("arcade.rod");Hit("waves.cast");
            var drift=Detail<PierRod>("rod").Tide!;
            Picture("waves");
            foreach(int move in CastPath(drift.Fish))Hit("rod.pull."+move);
            Require(book.Tides.Tide==null && book.Tides.Runs["waves"]==new FreeScore(1,1,1),"free tide not counted");
            Hit("rod.alt");
            foreach(int move in CastPath(drift.Fish))Hit("rod.pull."+move);
            Require(book.Tides.Runs["waves"].Finished==1 && Has("waves.next"),"free tide double");
            Hit("waves.next");
            Require(Detail<PierRod>("rod").Tide!.Index!=drift.Index,"new tide");
            var path=Path.Combine(folder,"independent");
            Directory.CreateDirectory(path);
            var other=new Notebook(path,false);
            foreach(var pair in book.Tides.Runs)other.SaveRun(pair.Key,pair.Value);
            other.MuteKeys(true);
            var saved=new Notebook(path,false);
            Require(saved.Tides.QuietKeys && saved.Tides.Runs.Count==8 && saved.Tides.Valid(),"stats not saved");
            Console.WriteLine("PASS 6 free tables, 3 tiers, skip, replay, demo, mute, 8 saved records, cargo, waves, no cash/story/daily leakage.");
        }
        finally{KeyTone.Listen=null;}
    }
}
