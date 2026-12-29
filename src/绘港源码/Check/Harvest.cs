using System.Diagnostics;
using PetNest.Contracts;
using PetNest.Domain;
using System.IO;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static Store HarvestCopy(string output,Clock clock)
    {
        var target=Directory.CreateDirectory(output);
        var source=Path.Combine(target.Parent!.FullName,"season");
        string table=Path.Combine(source,"连续巡访.csv");
        var end=File.ReadLines(table).Last().Split(',');
        Require(end.Length==12 && end[8]=="4752" && int.Parse(end[0])>1000,"incomplete season");
        var clone=Path.Combine(target.FullName,"review.sqlite3");
        File.Copy(Path.Combine(source,"from-campaign.sqlite3"),clone,false);
        clock.Skip(TimeSpan.FromMinutes(748).Add(TimeSpan.FromDays(int.Parse(end[0]))));
        return new Store(clone);
    }

    // 用整季的实际账本和全部 23760 个签注位置，检查长档案查询、压缩、快照与跨机恢复。
    void CheckArchiveRecords()
    {
        var timer=Stopwatch.StartNew();
        var page=HarborPanel.LocateEntries(pet,"",0,long.MaxValue);
        Require(page.Found.Length==20 && page.Next>0,"archive page size");
        var more=HarborPanel.LocateEntries(pet,"",0,page.Next);
        Require(more.Found.Length==20 && !more.Found.Intersect(page.Found).Any(),"archive cursor repeat");
        var hit=HarborPanel.LocateEntries(pet,page.Found[0].Title,0,long.MaxValue);
        Require(hit.Found.Any(i=>i==page.Found[0]),"lookup missing latest");
        var none=HarborPanel.LocateEntries(pet,"未出现过的词_7625",0,long.MaxValue);
        Require(none.Found.Length==0 && none.Next==0,"unknown archive result");
        var lookup=timer.ElapsedMilliseconds;
        var cards=new Notebook(folder,true);
        cards.Tides.Provision=cards.Tides.Circuit=true;
        foreach(int i in Enumerable.Range(0,Trek.Total))
            cards.Tides.Checks[i]=Trek.Region(i).Aggregate(0,(mask,station)=>mask|(1<<station));
        var extra=TravelCase.Capture(cards);
        var doc=TravelCase.Pack(((Store)pet.Dialog).ExportLife(false),extra);
        string directory=Directory.CreateDirectory(Path.Combine(folder,"restored-season")).FullName;
        var shelf=new LifeShelf(directory);
        var copy=shelf.Read(shelf.Save(doc));
        Require(doc.AsSpan().SequenceEqual(copy),"rotating snapshot altered bytes");
        var dest=Path.Combine(directory,"harbor.sqlite3");
        HarborPanel.SettleLife(copy,dest,pet.Book);
        using var restored=new Store(dest);
        var past=new Notebook(directory,false);
        Require(past.Warning==null && !past.Tides.Circuit && !past.Tides.Provision && past.Tides.Checks.Count==Trek.Total &&
            past.Tides.Checks.All(pair=>cards.Tides.Checks[pair.Key]==pair.Value && past.Tides.Signed(pair.Key)==5),"lost campaign evidence");
        Console.WriteLine($"PASS long backup: signatures={past.Tides.Checks.Count*5} journal search={lookup}ms books={extra.Harbor.Length+extra.Tide.Length} archive={doc.Length}, {restored.CheckIntegrity()}");
    }

    // 只读回整季模拟导入的独立副本，在接近真实规模的记录上检查入口、归档翻页和翻看成本。
    internal void Harvest()
    {
        var elapsed=Stopwatch.StartNew();
        var log=TrekLog.Read(pet);
        var baseline=pet.State.Minor;
        int unread=pet.Unread;
        Require(log.Active==null && log.Finished.Count==4752 && log.Next()==null && log.Finished.Select(a=>a.Index).Distinct().Count()==4752,"all shelves");
        var options=new DailyOptions {Enabled=true, AutoStudy=true, AutoCare=true, AutoWork=true};
        long Meter(Action act,int repeats=1)
        {
            long before=elapsed.ElapsedMilliseconds;
            for(int k=0;k<repeats;k++) act();
            return elapsed.ElapsedMilliseconds-before;
        }
        long entries=Meter(()=>TrekLog.Read(pet),100);
        long pay=Meter(()=>Rations.Pay(pet,options),100);
        long today=Meter(()=>{Go(0);Settle();});
        Go(12);
        Hit("circuit.open");
        Require(Content.Contains("所有委托都已归档"),"finished campaign");
        Require(Has("circuit.complete") && !Has("circuit.manage"),"stale auto toggle");
        Settle(874,782);
        Require(All<Coastline>(body).Count()==6 && All<Coastline>(body).All(t=>t.ActualHeight>50),"letter sites");
        foreach(var (w,h) in new[]{(670,530),(916,694),(1280,780)}) InspectSize("finale",w,h,false);
        Require(layoutProblems.Count==0,string.Join(" / ",layoutProblems.Take(4)));
        Picture("finale",874,782);
        Hit("crew.bye.0");
        var all=new HashSet<string>();
        foreach(int actor in Enumerable.Range(0,6))
        {
            Hit("album.desk."+actor);
            for(int n=11;n>=0;n--)
            {
                var letter=Trek.Letter(actor,n);
                Require(Content.Contains(letter.Subject) && Content.Contains(letter.Lines) && all.Add(letter.Lines),"letter "+n);
                Require((n>0)==Button("crew.prev").IsEnabled && (n<11)==Button("crew.next").IsEnabled,"direction");
                if(n>0) Hit("crew.prev");
            }
        }
        Require(all.Count==72 && all.Sum(x=>x.Length)>3500,"story length");
        Console.WriteLine($"read {all.Count} letters / {all.Sum(x=>x.Length)} characters; 6 × 12 from the actual archive");
        Hit("circuit.next");
        long album=Meter(()=>{Hit("circuit.library");Settle();});
        Require(Has("circuit.book.4751") && !Has("circuit.book.4743") && Box("circuit.number").Text=="1","paging");
        Picture("archive",920,830);
        void Jump(string s)
        {
            Box("circuit.number").Text=s;
            Hit("circuit.jump");
            Settle();
        }
        Jump("595");
        Require(Has("circuit.book.4751"),"bad page changed list");
        Jump("594");
        Require(Has("circuit.book.0") && !Button("circuit.more").IsEnabled,"first book");
        Hit("circuit.book.0");
        Require(Has("circuit.pin") && !Has("circuit.start"),"first not archived");
        Hit("circuit.catalog");
        Hit("album.desk.5");
        Jump("99");
        Require(Has("circuit.book.5") && !Has("circuit.book.4"),"crew filter");
        Hit("album.desk.-1");
        Hit("sheets.open");
        Require(Content.Contains(Trek.Folios[65].Lines.Last()) && !Has("sheets.check") && !Button("sheets.next").IsEnabled,"last letter");
        Picture("last",910,1000);
        Hit("sheets.index");
        Require(Has("sheets.goto.65") && !Has("sheets.goto.66"),"66 full stops");
        Picture("index",905,827);
        Hit("sheets.goto.0");
        Require(Content.Contains(Trek.Folios[0].Lines.Last()),"first letter");
        Hit("sheets.close");
        Theme();
        Go(4);
        Settle();
        Require(pet.Unread==unread,"read side effect");
        Go(12);
        Hit("circuit.open");
        Hit("circuit.library");
        Hit("circuit.book.4751");
        Picture("dark",770,804);
        Hit("circuit.help");
        Require(Has("bench.item.3"),"last worksheet");
        Require(pet.State.Minor==baseline && unread==pet.Unread && pet.Current==null,"review mutated profile");
        CheckArchiveRecords();
        Console.WriteLine($"PASS complete season: 4752 archived, 594 pages, invalid page blocked, 99 filtered pages, 66 seals, 2 themes, no wallet changes; unread={unread}");
        Console.WriteLine($"warm read ×100={entries}ms; pay ×100={pay}ms; home={today}ms; library={album}ms, total {elapsed.ElapsedMilliseconds}ms");
    }
}
