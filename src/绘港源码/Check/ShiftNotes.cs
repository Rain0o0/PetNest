using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Tides;
namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void ShiftNotes()
    {
        var cases=new HashSet<string>();
        foreach(var p in pet.Book.Jobs.Values)
        {
            var r=new Run("shift",p,p.Duration,false,0);
            var prefix=Rules.Settle(r,0,0);
            int count=PierWork.Names.ContainsKey(p.Id)?6:p.Id is "clerk" or "nursery" or "runner" or "kitchen_help"?12:4;
            for(int i=0;i<count;i++)
            {
                var now=pet.Now.AddMinutes((i+1)*p.Minutes);
                var note=ShiftJournal.For(r,now)!;
                var receipt=save.Preview(r,now);
                Require(note==ShiftJournal.For(r with {Elapsed=0},now.AddMinutes(-p.Minutes)) && cases.Add(note.End),"repeated or unmatched "+p.Id);
                Require(receipt.Detail.Contains(note.End) && receipt with {Detail=prefix.Detail}==prefix,"changed pay "+p.Id);
                var shorted=r with {Elapsed=p.Duration-1};
                Require(save.Preview(shorted,now)==Rules.Settle(shorted,0,0),"paid out early");
            }
        }
        Go(0);
        var a=pet.Book.Jobs["runner"];
        pet.Start(a);
        Go(0);
        var current=ShiftJournal.For(pet.Current!,pet.Now)!;
        Require(Content.Contains(current.Task),"no shift on home "+current.Task);
        Picture("short-job");
        Advance(a.Minutes);
        Require(pet.Last("job","runner")!.Detail==current.End,"job result mismatch");
        Console.WriteLine($"PASS {pet.Book.Jobs.Count} jobs, {cases.Count} handovers; all base pay, energy and early stop unchanged; {current.Task} → {current.End}");
    }
}
