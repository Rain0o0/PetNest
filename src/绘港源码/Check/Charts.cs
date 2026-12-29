using PetNest.Application;
using PetNest.Contracts;
using PetNest.Harbor;
using PetNest.Domain;
using PetNest.Infrastructure;
using System.IO;
using System.Text;

namespace Harbor.Check;

internal sealed partial class Screen
{
    void Advance(int minutes)
    {
        clock.Skip(TimeSpan.FromMinutes(minutes));
        pet.Pulse();
        pet.AdvanceTown();
    }

    internal void Charts()
    {
        var seen=new HashSet<string>();
        var hash=new HashSet<string>();
        var plans=new HashSet<string>();
        int total=0, min=9999,max=0, differences=0;
        var tasks=new Dictionary<string,int>();
        var atStop=new Dictionary<string,int>();
        var units=new List<(int index,int site,string signature,int duration,int work,int best,int first,int second,int road1,int road2,string chosen)>();
        var cases=new Dictionary<int,HashSet<string>>();
        var notes=new HashSet<string>();
        var visibleA=new HashSet<string>();
        var visibleB=new HashSet<string>();
        var choices=new HashSet<string>();
        var feedback=new HashSet<string>();
        int tips=0,longest=0;
        using var slips=new StreamWriter(Path.Combine(folder,"现场对照.csv"),false,new UTF8Encoding(true));
        slips.WriteLine("册号,地点,工序,比较依据（与算式输入同序）,四项实绩");
        int ties=0,trivial=0,strict=0;
        int[] times=new int[6], alternate=new int[6];
        using var writer=new StreamWriter(Path.Combine(folder,"航线核算.csv"),false,new UTF8Encoding(true));
        writer.WriteLine("册号,委托人,地点集合,方案甲分钟,方案乙分钟,计入分钟,甲路线,乙路线,甲结果,乙结果");
        Require(Trek.Sites.Length==pet.Book.Routes.Count && Trek.Sites.All(x=>pet.Book.Routes[x.Id].Name==x.Name),"routes");
        for(int i=0;i<Trek.Total;i++)
        {
            var a=Trek.Solve(i);
            var b=Trek.Solve(i,true);
            string identifier(string[] parts)=>string.Join("／",parts);
            string region(CircuitSheet trip)=>identifier(trip.Legs.Select(s=>Trek.Sites[s.Site].Name).Order(StringComparer.Ordinal).ToArray());
            string route(CircuitSheet trip)=>identifier(trip.Legs.Select(s=>Trek.Sites[s.Site].Short).ToArray());
            Require(a.Legs.Select(s=>s.Site).Distinct().Count()==5 && region(a)==region(b) && seen.Add(a.Owner.Key+region(a)),"duplicate commission");
            Require(hash.Add(identifier(a.Proof)), "duplicate solutions");
            Require(pet.Book.People[a.Owner.Key].Name==a.Owner.Name && pet.Book.Skills.ContainsKey(a.Owner.Field),"owner");
            Require(a.Proof.Length==5 && b.Proof.Length==5 && a.Proof.All(t=>t.Length>7),"proof");
            if(!a.Proof.SequenceEqual(b.Proof) || a.Result!=b.Result) {differences++;alternate[a.Desk]++;}
            var duties=new HashSet<int>();
            for(int slot=0;slot<5;slot++)
            {
                int site=a.Legs[slot].Site;
                int match=Array.FindIndex(b.Legs,l=>l.Site==site);
                var work=Trek.WorkAt(a,slot);
                var other=Trek.WorkAt(b,match);
                Require(work.Items.Length==4 && work.Items.All(v=>v.Site!=site && v.Inputs.Length>0) &&
                    work.Items.Select(n=>n.Site).Distinct().Count()==4 && other.Formula==work.Formula &&
                    other.Pick.Solution==work.Pick.Solution && work.Items.Count(work.Correct)>=1,"worksheet "+i);
                Require(duties.Add(work.Duty),"repeated operation in one volume");
                if(!cases.ContainsKey(work.Code)) cases.Add(work.Code,[]);
                cases[work.Code].Add(work.Formula);
                if(work.Items.All(work.Correct)) trivial++;
                if(work.Items.Count(work.Correct)>1) ties++;
                int length=Math.Min(a.Legs[slot].Minutes,b.Legs[match].Minutes);
                tasks[work.Formula]=Math.Min(length,tasks.GetValueOrDefault(work.Formula,int.MaxValue));
                int actual=Math.Min(a.OnSite(slot),b.OnSite(match));
                Require(actual>0 && actual<length,"transit");
                if(work.Items.Count(work.Correct)==1) strict+=Math.Min(actual,length*4/5);
                atStop[work.Formula]=Math.Min(actual,atStop.GetValueOrDefault(work.Formula,int.MaxValue));
                notes.Add(work.Note(work.Pick));
                string line=work.Review;
                longest=Math.Max(longest,line.Length);
                Require(line==other.Review && work.Items.All(x=>line.Contains(x.Name) && line.Contains(work.Measure(x))) &&
                    work.Outcome.Contains(line) && !line.Contains('-') && !line.Contains(',') && !line.Contains('\n'),"review");
                string Rank(WorkChoice row)
                {
                    var (w,x,y,z)=row.Cost;
                    return $"{w}/{x}/{y}/{z}";
                }
                string ranks=string.Join(";",work.Items.OrderBy(x=>string.Join(',',x.Inputs),StringComparer.Ordinal).Select(Rank));
                slips.WriteLine($"{a.Code},{Trek.Sites[site].Name},{work.Code},{ranks},{line}");
                visibleA.Add(a.Legs[slot].Record+"\n"+work.Outcome);
                visibleB.Add(b.Legs[match].Record+"\n"+work.Outcome);
                choices.Add(work.Outcome);
                foreach(var candidate in work.Items)
                {
                    string tip=work.HintFor(candidate);
                    if(work.Correct(candidate)) Require(tip=="","accepted");
                    else
                    {
                        Require(tip.Length>=9,"short hint");
                        tips++;
                        feedback.Add(tip);
                    }
                }
                string picked=string.Join(";",work.Items.Where(work.Correct).Select(r=>string.Join(',',r.Inputs)));
                Require(work.Outcome.Contains(work.Note(work.Pick)) && work.Note(work.Pick).Length>=12,"missing response");
                units.Add((i,site,work.Formula,length,actual,work.Items.Count(work.Correct),
                    a.Legs[slot].Minutes,b.Legs[match].Minutes,Trek.Transit(a,slot),Trek.Transit(b,match),picked));
            }
            int minutes=Math.Min(a.Minutes,b.Minutes);
            times[a.Desk]+=minutes;
            total+=minutes; min=Math.Min(min,minutes);max=Math.Max(max,Math.Max(a.Minutes,b.Minutes));
            writer.WriteLine($"{a.Code},{a.Owner.Name},{region(a)},{a.Minutes},{b.Minutes},{minutes},{route(a)},{route(b)},{a.Result},{b.Result}");
            foreach(var trip in new[]{a,b})
            {
                int duration=0;
                for(int part=0;part<5;part++)
                {
                    Plan p=trip.Segment(part);
                    Require(Trek.Parse(p.Id,out var idx,out var alt,out var spot) && idx==i && alt==trip.Alt && spot==part && plans.Add(p.Id),p.Id);
                    Require(p.Minutes is >=20 and <=75 && p.Energy is >0 and <15 && p.Stages.Length==3 && pet.Book.Actions.ContainsKey(p.Cue) && p.Pay==0,p.Label);
                    duration+=p.Minutes;
                    var run=new Run("test",p,p.Duration,false,0);
                    var result=Rules.Settle(run,0,0);
                    Require(result.Passed && result.Amount==0 && result.Detail.Contains(trip.Legs[part].Record) &&
                        !Rules.Settle(run with{Elapsed=p.Duration-1},0,0).Passed, "settlement");
                }
                Require(duration==trip.Minutes,"wrong minutes");
            }
        }
        int honest=tasks.Values.Sum();
        var credits=new HashSet<string>();
        int[] profession=new int[6];
        using(var output=new StreamWriter(Path.Combine(folder,"逐站核算.csv"),false,new UTF8Encoding(true)))
        {
            var sites=new HashSet<string>();
            output.WriteLine("委托人,册号,地点,算式输入（同类无序）,两条路线较短站时长,去重后计入分钟,扣除交通后本站分钟,去重后净计分钟,同分最优数,单站合格分钟（未按结果去重）,甲站时长,乙站时长,甲接驳分钟,乙接驳分钟,最优候选数据");
            foreach(var x in units)
            {
                int minutes=x.duration==tasks[x.signature] && credits.Add(x.signature)?x.duration:0;
                int net=x.work==atStop[x.signature] && sites.Add(x.signature)?x.work:0;
                profession[x.index%6]+=minutes;
                output.WriteLine($"{Trek.Desks[x.index%6].Name},{Trek.Code(x.index)},{Trek.Sites[x.site].Name},\"{x.signature}\",{x.duration},{minutes},{x.work},{net},{x.best},{(x.best==1 ? Math.Min(net,minutes*4/5) : 0)},{x.first},{x.second},{x.road1},{x.road2},\"{x.chosen}\"");
            }
        }
        Console.WriteLine($"work orders: distinct numeric inputs={tasks.Count}/{units.Count}; duplicate minutes excluded, min per site={honest/60}h{honest%60}m ({honest}), by trade={string.Join('/',profession)}, ties={ties}, trivial={trivial}");
        Require(visibleA.Count==23760 && visibleB.Count==23760 && tips>71000 && feedback.Count>=60 && longest<=140,"differentiated receipts");
        Console.WriteLine($"primary receipts without heading A={visibleA.Count} B={visibleB.Count} standalone={choices.Count} longest={longest} hints={tips} variants={feedback.Count}");
        Console.WriteLine("distinct field notes in auto results="+notes.Count);
        Require(notes.Count==360,"short follow-ups");
        Console.WriteLine("station rules="+cases.Count+" × 792; "+string.Join("/",cases.OrderBy(x=>x.Key).Select(x=>x.Value.Count)));
        int netTime=atStop.Values.Sum();
        Console.WriteLine($"without transport and repeats: {netTime/60}h{netTime%60}m ({netTime} min); excluding ties & allowing at least 20% for approach = {strict/60}h{strict%60}m ({strict})");
        Require(tasks.Count==23760 && units.Count==tasks.Count && trivial==0 && strict>=600000 && netTime>=600000,"strict unique work time");
        Require(cases.Count==30 && cases.All(x=>x.Value.Count==792),"incomplete stations");
        Require(credits.Count==tasks.Count && profession.Sum()==honest && honest>=600000,"non-repeating work under 10,000 hours");
        int paths=Enumerable.Range(0,12).SelectMany(a=>Enumerable.Range(a+1,11-a).Select(b=>Trek.Detail(a,b))).Distinct().Count();
        Require(paths==66 && Enumerable.Range(0,72).Select(i=>Trek.Edition(i).Title).Distinct().Count()==72,"chapters");
        Console.WriteLine("connections="+paths+", episodes=72");
        Require(seen.Count==4752 && hash.Count==seen.Count && total>=600000 && min>100,"hours");
        Console.WriteLine($"catalog={seen.Count}, products={hash.Count}, cases={plans.Count}, shortest={min}, longest={max}, distinct strategies={differences} / {string.Join('/',alternate)}, hours={total/60}h{total%60}m, minutes={string.Join('/',times)}");
        foreach(var i in Enumerable.Range(0,6))
        {
            var trip=Trek.Solve(i);
            for(int part=0;part<5;part++)
            {
                if(pet.State.Energy<20)
                {
                    pet.Start(pet.Book.Rest);Advance(pet.Book.Rest.Minutes);
                }
                var plan=trip.Segment(part);
                pet.Start(plan); Advance(plan.Minutes-1);
                Require(pet.Current?.Plan.Id==plan.Id && !pet.Completed(plan),"early");
                Advance(1);
                Require(pet.Current==null && pet.Completed(plan) && pet.Last("survey")?.Detail==plan.Outcome, "real store");
            }
        }
        Console.WriteLine($"segments=30; DB={save.CheckIntegrity()}; wallet={pet.State.Minor}; desktop hidden");
        CheckHidden();
    }
}
