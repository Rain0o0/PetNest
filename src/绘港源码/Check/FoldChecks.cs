using PetNest.Harbor;
using PetNest.Contracts;
using System.Windows.Controls;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void FoldReader()
    {
        var shelf=new List<OpenBook>();
        var blank=new TidePages();
        var text=new HashSet<string>();
        var turns=new HashSet<(int,int)>();
        Require(CoastalFold.Read(shelf,blank)==null && Trek.Letters(0)==0,"empty fold");
        for(int no=0;no<12;no++)
        {
            var milestone=Trek.Deliveries[no];
            Require(Trek.Letters(milestone-1)==no && Trek.Letters(milestone)==no+1,"letter milestones");
        }
        Require(Trek.Folios.Length==66 && Trek.Folios.Select(x=>x.Title).Distinct().Count()==66,"stories");
        for(int n=0;n<Trek.Total;n++)
        {
            shelf.Add(new OpenBook(n,n%2==1,5));
            var leaf=CoastalFold.Read(shelf,blank)!;
            Require(leaf.Number==n/72 && leaf.Count==n%72+1 && leaf.Length==n%72/12+1 && leaf.Sealed==(n%72==71),"stamp count");
            if(!turns.Add((leaf.Number,leaf.Length))) continue;
            var (a,b)=leaf.Ends;
            string route=Trek.Link(Array.IndexOf(Trek.Sites,a),Array.IndexOf(Trek.Sites,b)).Name;
            string line=leaf.Tale.Lines[leaf.Length-1];
            Require(leaf.Tale.Route==route && leaf.Tale.Lines.Length==6 && text.Add(line) && line.Length>=24,"story "+leaf.Number);
        }
        Require(text.Count==396 && turns.Count==396 && CoastalFold.Read(shelf,blank,7777)!.Number==65,"corpus");
        Go(12);Hit("circuit.open");Hit("circuit.library");
        Require(!Has("sheets.open"),"unearned");
        void Earn(Plan plan)
        {
            var job=save.Create(plan,pet.Book.Revision,pet.Now);
            clock.Skip(TimeSpan.FromMinutes(plan.Minutes));
            var receipt=save.Finish(job with{Elapsed=plan.Duration},pet.Now);
            Require(receipt.Subject==plan.Id,"activity");
        }
        for(int index=0;index<73;index++)
        {
            var s=Trek.Solve(index);
            for(int i=0;i<5;i++)
            {
                Plan plan=s.Segment(i);
                if(save.Snapshot().Energy<plan.Energy) Earn(pet.Book.Rest);
                Earn(plan);
            }
            if(index==0)
            {
                Refresh(); Hit("album.desk.0");
                Require(Content.Contains(Trek.Letter(0,0).Lines) && !Has("crew.prev") && !Has("album.desk.1"),"unearned letter");
                Hit("crew.volume");
                Require(Content.Contains(Trek.Code(0)) && Has("circuit.pin"),"letter linked volume");
                Hit("circuit.catalog"); Hit("album.desk.-1"); Hit("sheets.open");
                Require(Content.Contains(Trek.Folios[0].Lines[0]) && !Content.Contains(Trek.Folios[0].Lines[1]),"first reveal");
                Picture("start",944,760);
                Hit("sheets.check");
                for(int i=0;i<5;i++)
                {
                    var work=Trek.WorkAt(s,i);
                    Hit("bench.item."+Array.IndexOf(work.Items,work.Pick));
                    if(i<4) Hit("bench.next");
                }
                Hit("bench.back");
                Require(Content.Contains(Trek.Folios[0].Lines[1]) && !Has("sheets.check"),"signature");
                Picture("early",680,710);
                Hit("sheets.close");
            }
        }
        Refresh(); Hit("sheets.open");
        Require(Content.Contains(Trek.Folios[1].Lines[0]) && Has("sheets.check"),"next");
        Hit("sheets.prev");
        Require(Trek.Folios[0].Lines.All(Content.Contains) && !Has("sheets.check"),"seal");
        Picture("full",970,952);
        Hit("sheets.index"); Hit("sheets.goto.1");
        Require(!Button("sheets.next").IsEnabled && !Has("sheets.goto.2"),"index");
        Hit("sheets.close");
        Require(Has("circuit.book.72"),"back to archive");
        Picture("directory",938,768);
        Hit("circuit.more");
        Require(Has("circuit.book.64"),"pagination");
        Hit("album.desk.2");
        Require(Content.Contains(Trek.Letter(2,2).Lines) && !Button("crew.next").IsEnabled,"letters up to nine");
        Hit("crew.prev");
        Require(Content.Contains(Trek.Letter(2,1).Lines) && Button("crew.next").IsEnabled,"previous reply");
        Picture("letter",890,784);
        Hit("crew.volume");
        Require(Content.Contains(Trek.Code(20)),"actual fourth volume");
        Hit("circuit.catalog");
        Require(Content.Contains(Trek.Letter(2,1).Lines),"reply changed on return");
        Console.WriteLine($"PASS 66 routes / {text.Count} original paragraphs, {text.Sum(x=>x.Length)} characters, 4752 milestones, 73 real completions, manual sign→early read, paging, seal and index");
        CheckHidden();
    }
}
