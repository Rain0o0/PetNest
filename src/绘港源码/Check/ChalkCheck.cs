using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void CalculationCheck()
    {
        Go(1);Settle();
        var pages=HarborPanel.Ledger(panel).Tides;
        var seeds=new Dictionary<string,HashSet<string>>();
        var examples=new Dictionary<string,HashSet<int>>();
        foreach(var key in pet.Book.Skills.Keys)
        {
            foreach(int seed in Enumerable.Range(0,720))
            foreach(var item in Chalk.Problems(key,seed))
            {
                Require(Labs.ByKey[item.Key].Subject==key && item.Read(item.Result.ToString(),out int exact) && exact==item.Result &&
                    item.Proof.Contains(item.Result.ToString()) && item.Tip.Length>10,"answer or proof: "+item);
                Require(!item.Read("abc",out _) && item.Read("－１２",out int number) && number==-12,"numeric input");
                if(!seeds.ContainsKey(item.Key)) { seeds.Add(item.Key,[]);examples.Add(item.Key,[]); }
                seeds[item.Key].Add(item.Question);
                examples[item.Key].Add(item.Result);
            }
            Field("skill",key);Go(1);Settle();
            Hit("chalk.open");
            Sum Task()=>Detail<HarborPanel.Calculation>("sum").Card;
            foreach(var trial in Chalk.Problems(key,0))
            {
                Hit("chalk.tab."+trial.Key);
                var first=Task();
                Require(first.Key==trial.Key && Content.Contains(first.Question),"wrong task");
                Box("chalk.value").Text="3x";
                Hit("chalk.submit");
                Require(Content.Contains("整数") && !pages.Revisit.Contains(trial.Key),"invalid marked");
                Box("chalk.value").Text=(first.Result+1).ToString();
                Theme();Refresh();Settle();
                Require(Box("chalk.value").Text==(first.Result+1).ToString() && first==Task(),"draft reset");
                Hit("chalk.submit");
                Require(Content.Contains(first.Tip) && pages.Revisit.Contains(first.Key) && !pages.Studies.Contains(first.Key),"mistake");
                Hit("chalk.proof");Require(Content.Contains(first.Proof),"missing proof");
                Hit("chalk.again");
                Require(Task().Key==first.Key && Task().Question!=first.Question,"fixed question");
                Hit("chalk.tip");
                Box("chalk.value").Text=Task().Result.ToString();Hit("chalk.submit");
                Require(pages.Revisit.Contains(first.Key),"hinted answer removed flag");
                Hit("chalk.again");Box("chalk.value").Text=Task().Result.ToString();Hit("chalk.submit");
                Require(!pages.Revisit.Contains(first.Key) && pages.Studies.Contains(first.Key),"independent answer");
                Hit("chalk.next");Require(Task().Key!=first.Key,"topic");
                if(key=="code")Picture("test-"+trial.Key);
            }
            Hit("chalk.back");
            Hit("lab.open");Hit("lab.topic."+key+".1");
            for(int n=1;n<=8;n++)
            {
                var lab=Detail<Seminar>("seminar");
                Require(lab.Key==key+"."+n && Content.Contains("/ 96"),"sequence / total: "+lab.Key);
                var row=lab.Variant(0);
                Hit("lab.choice."+Array.IndexOf(row.Options(lab.Seed(0)),row.Answer));
                Hit("lab.next");
            }
            Require(Detail<Seminar>("seminar").Lesson==1,"cycle");
            Hit("lab.back");
        }
        Require(seeds.Count==24 && seeds.Min(p=>p.Value.Count)>85 && examples.Min(p=>p.Value.Count)>=10,"thin variants");
        Require(pages.Studies.Count==96 && pages.Revisit.Count==0 && pet.State.Skills.Count==0 && pet.State.Minor==0 && pet.Current==null,"practice paid out");
        Go(4);Hit("journal.passport");
        Require(ReadLabel("stamp.progress.study").Text.Contains("96 / 96") && Content.Contains("已集齐"),"stamp total");
        Go(2);Hit("start.runner");Finish();Go(2);Hit("job.target");Hit("job.extra");Hit("job.goal.12");
        Require(ReadLabel("job.count.runner").Text.Contains("到手 16 贝壳") && ReadLabel("job.headline").Text.Contains("20 贝壳"),"cash goal");
        Hit("job.total");
        Require(ReadLabel("job.count.runner").Text.Contains("还需 1 班"),"switch basis");
        var job=pet.Book.Jobs["runner"];
        var (count,net,held)=HarborPanel.PlanPay(2000,job,2,0,0,0,pet.Now,pet.Town.Offset,2,80);
        Require(count==3 && net==2600 && held==0,"saturation bonus");
        Console.WriteLine($"PASS: {seeds.Count} practical topics, {seeds.Sum(p=>p.Value.Count)} distinct exercises in {720*24} generated, 12 × 8 next buttons, hint/wrong/retry, theme draft & full passport; cash targets, bonus drop");
        CheckHidden();
    }
}
