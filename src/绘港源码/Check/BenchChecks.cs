using System.IO;
using System.Windows.Controls;
using PetNest.Harbor;
using PetNest.Tides;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void BenchChecks()
    {
        Go(12);
        Hit("circuit.open");
        var memo=HarborPanel.Ledger(panel);
        int attempts=0;
        var notes=new HashSet<string>();
        foreach(int k in Enumerable.Range(0,6))
        {
            Hit("circuit.choose");Hit("circuit.crew."+k);
            Hit("circuit.help");
            var sheet=Trek.Solve(k);
            foreach(int i in Enumerable.Range(0,5))
            {
                Hit("bench.site."+i);
                var work=Trek.WorkAt(sheet,i);
                Require(Content.Contains(work.Question),"site discrepancy "+k+"/"+i);
                int wrong=Array.FindIndex(work.Items,row=>!work.Correct(row));
                Require(wrong>=0,"no distractor");
                Hit("bench.item."+wrong);
                Require(memo.Tides.Signed(k)==i && Content.Contains(work.Items[wrong].Solution) && Content.Contains(work.HintFor(work.Items[wrong])),"incorrect validation");
                int good=Array.IndexOf(work.Items,work.Pick);
                Hit("bench.item."+good);
                Require(memo.Tides.Signed(k)==i+1 && Content.Contains(work.Pick.Solution) &&
                    Content.Contains(work.Note(work.Pick)) && Content.Contains(work.Review),"good answer");
                Settle(802,743);
                var feedback=All<System.Windows.Controls.Border>(body).Single(x=>Id(x)=="bench.result");
                Require(InView(feedback),"hidden answer "+work.Topic);
                Picture("feedback-"+work.Code,802,743);
                Hit("bench.item."+good);
                Require(memo.Tides.Signed(k)==i+1 && pet.State.Minor==0 && pet.Current==null,"replay");
                attempts+=3;
                Picture("task-"+work.Code,802,743);
                if(i==0) Picture("sample-"+k,1000,866);
                if(i==1) Picture("compact-"+k,625,674);
            }
            Require(Content.Contains("五站都核对过了"),"signature");
            Hit("bench.back");
            Require(Button("circuit.help").Content!.ToString()!.Contains("联签"),"signature lost");
            foreach(int j in Enumerable.Range(0,5))
                foreach(int x in Enumerable.Range(0,12)) Require(notes.Add(Trek.FieldNote(k+6*j,x)),"note");
        }
        var loaded=new Notebook(folder,false);
        Require(loaded.Warning==null && loaded.Tides.Checks.Count==6 && loaded.Tides.Checks.Keys.All(n=>loaded.Tides.Signed(n)==5),"reopen");
        foreach(int x in Enumerable.Range(0,Trek.Total)) loaded.Tides.Checks[x]=Trek.Region(x).Sum(s=>1<<s);
        Require(loaded.Tides.Valid(),"large stamps");
        loaded.Manage(true,true);
        Require(new Notebook(folder,false).Tides.Checks.Count==Trek.Total,"long term signatures");
        loaded.Tides.Checks[0]=4096;
        Require(!loaded.Tides.Valid(),"invalid margin");
        Console.WriteLine($"PASS 6 desks, 30 stations, {attempts} selections, {notes.Count} different follow-ups, wrong / right / replay, no cost, reopened all {Trek.Total} signatures, notebook={new FileInfo(Path.Combine(folder,"tide-notebook.json")).Length} bytes");
    }

    internal void TripClock()
    {
        var lines=new HashSet<string>();
        int samples=0;
        foreach(var route in pet.Book.Routes.Values)
        {
            var ticket=new PetNest.Contracts.Ticket("orbit",route,0,Outings.Terms(route.Tier).Count,0,null,
                [route.Gear],true,new Dictionary<string,int>(),"test",false,60000);
            foreach(int h in new[]{9,14,18,23})
            {
                var tide=LocalOutings.At(route.Id,h);
                Require(lines.Add(tide.Letter) && tide.Plain.Length>4 && tide.Kit.Length>4,"different moments");
            }
            for(int h=0;h<24;h++)
            {
                var now=new DateTimeOffset(2027,3,9,h,0,0,TimeZoneInfo.Local.GetUtcOffset(new DateTime(2027,3,9,h,0,0)));
                var stamp=now.ToUnixTimeMilliseconds();
                foreach(bool gear in new[]{true,false})
                {
                    var choice=LocalOutings.At(route.Id,h);
                    var text=LocalOutings.Footprint(ticket with {Bonus=gear},1,stamp);
                    Require(text.StartsWith(Daylight.Period(h)) && text.Contains(gear?choice.Kit:choice.Plain) &&
                        LocalOutings.Boat(route,stamp)==choice.Letter,"time mismatch "+route.Id);
                    samples++;
                }
            }
        }
        Go(12);Press("散步 · 免费");
        var here=LocalOutings.At("pier",15);
        Require(Content.Contains(here.Plain),"pack daylight");
        clock.Skip(TimeSpan.FromMinutes(207));
        HarborPanel.CheckClock(panel);
        Require(Content.Contains(LocalOutings.At("pier",18).Plain) && !Content.Contains(here.Plain),"evening");
        Hit("route.pier");
        Require(Content.Contains(LocalOutings.At("pier",18).Letter) && Content.Contains(LocalOutings.At("pier",19).Plain),"first stop clock");
        Picture("dusk-ticket");
        Hit("ticket.go");
        pet.SkipPreview(TimeSpan.FromHours(15));
        var letter=pet.Letters().Single(r=>r.Subject=="pier");
        Require(letter.Detail.Contains(LocalOutings.At("pier",19).Plain) && letter.Detail.StartsWith("晚上"),"offline receipt: "+letter.Detail);
        Console.WriteLine($"PASS route postcards={lines.Count}, travel samples={samples}; 18:59→19:00 uses event hour even after 15h skip; {letter.Detail.Split('\n')[0]}");
    }
}
