using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using PetNest.Harbor;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void FullShelf()
    {
        var elapsed=Stopwatch.StartNew();
        int minutes=0,naps=0,index=0,count=0;
        using var db=new Store(":memory:",()=>"walk-coast");
        var watch=new Clock();
        var model=new Companion(pet.Book,db,watch);
        void Apply(Plan p)
        {
            var run=db.Create(p,model.Book.Revision,watch.Now);
            watch.Skip(TimeSpan.FromMinutes(p.Minutes));
            var receipt=db.Finish(run with{Elapsed=p.Duration},watch.Now);
            Require(receipt.Subject==p.Id && receipt.Delta==0 && receipt.Detail==p.Outcome,"incorrect settlement");
        }
        while(index<Trek.Total)
        {
            var route=Trek.Solve(index);
            var other=Trek.Solve(index,true);
            if(other.Minutes<route.Minutes) route=other;
            for(int i=0;i<5;i++)
            {
                var segment=route.Segment(i);
                if(db.Snapshot().Energy<segment.Energy)
                {
                    Apply(model.Book.Rest);naps++;
                }
                Apply(segment);
                count++;
                minutes+=segment.Minutes;
            }
            index++;
            if(index%396==0)
            {
                int cleared=TrekLog.Read(model).Finished.Count;
                Require(index==cleared,"progress");
                Console.WriteLine($"books={index}; legs={count}; min={minutes}; rests={naps}; t={elapsed.Elapsed.TotalSeconds:0.0}");
            }
        }
        var log=TrekLog.Read(model);
        Require(minutes>=600000 && log.Finished.Count==Trek.Total && log.Next()==null && Enumerable.Range(0,6).All(i=>log.Count(i)==792),"unfinished");
        Require(TrekLog.Block(model,new OpenBook(0,true,0))!=null,"could repeat");
        Console.WriteLine($"complete: {db.CheckIntegrity()}; {minutes/60}h {minutes%60}m");
        byte[] export=db.ExportLife(false);
        Require(export.AsSpan().StartsWith("PetNest-life-2\n"u8) && export.Length<67108864,"long form");
        bool refused=false;
        try { PetNest.Tides.ShelfArchive.Expand(export[..^5]); }
        catch(InvalidDataException) { refused=true; }
        Require(refused,"truncated archive");
        string otherDb=Path.Combine(folder,"complete.sqlite3");
        Console.WriteLine($"petlife={export.Length} bytes; sha256={Convert.ToHexString(SHA256.HashData(export))}");
        Store.ImportLife(export,otherDb,model.Book);
        using var copy=new Store(otherDb);
        var restored=new Companion(pet.Book,copy,watch);
        var restoredLog=TrekLog.Read(restored);
        Require(restoredLog.Next()==null && restoredLog.Finished.SequenceEqual(log.Finished),"transfer mismatch");
        Require(CoastalFold.Read(restoredLog.Finished,new TidePages()) is {Number:65,Length:6,Sealed:true},"last spread");
        Console.WriteLine($"export+restore={restoredLog.Finished.Count}; {copy.CheckIntegrity()}; t={elapsed.Elapsed.TotalSeconds:0.0}");
    }
}
