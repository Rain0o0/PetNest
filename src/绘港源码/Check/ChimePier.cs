using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    void PierScene(string sql,params object[] values)
    {
        typeof(Store).GetMethod("Exec",Private)!.Invoke(save,[sql,values]);
        typeof(Companion).GetMethod("Refresh",Private)!.Invoke(pet,["情景样本",false]);
    }

    void Full(int n)
    {
        PierScene("UPDATE pet SET satiety=$0,energy=$0,mood=$0 WHERE id=1",n);
    }

    // 同时验证库内变动、物品消耗、背包按钮恢复，以及装备不影响原有路线的开启条件。
    internal void PierMarketCheck()
    {
        var goods=pet.Book.Stock.Values;
        typeof(Store).GetMethod("Post",Private)!.Invoke(save,
            [new Receipt(Guid.NewGuid().ToString("N"),"fixture","budget","全货架测试","",300000L,pet.Now.ToUnixTimeMilliseconds()),"fixture.budget",null,true]);
        Full(52);
        Go(3);Settle();
        long money=pet.State.Minor;
        var unit=pet.Offers()["cracker"];
        Box("quantity.cracker").Text="2";
        Require(Caption(Button("buy.cracker"))=="购买 · "+Rules.Money(2*unit)+" 贝壳","stale quote");
        Hit("buy.cracker");
        Require(pet.Free("cracker")==2 && pet.State.Minor==money-2*unit,"wallet confirmation "+Status);
        var reader=new PetNest.Application.JournalReader(pet,true);
        Require(reader.Card(false).Contains("苏打饼×2") && !new PetNest.Application.JournalReader(pet,false).Card(false).Contains("苏打饼"),"food state and read permission");
        Flip(ToggleBox("shelf.sale"));
        var sales=OnShelf().ToHashSet();
        Require(sales.Count>=8 && sales.SetEquals(pet.Offers().Where(p=>p.Value<pet.Book.Stock[p.Key].Price*100).Select(p=>p.Key)),"sale filter");
        Picture("specials",966,808);
        Flip(ToggleBox("shelf.sale"));
        int count=0,extra=0,wait=0;
        foreach(var g in goods.Where(g=>g.Kind is "gift" or "food" or "toy"))
        {
            string id=g.Id;
            if(pet.Free(id)==0) pet.Pay(pet.Basket(id,1));
            Full(100);
            int before=pet.Free(id);
            if(g.Kind=="food") Require(reader.Card(false).Contains(g.Name+"×"+before),"food absent from chat "+id);
            bool skipped=false;
            try {pet.Use(id);}catch(InvalidOperationException){skipped=true;}
            Require(skipped && pet.Free(id)==before,"full stat "+id);
            Full(28);
            var old=pet.State;
            var line=PierMarket.Preview(g,old);
            if(id=="soap")
            {
                Go(3);Press("我的背包");Hit("shelf.give.soap");
            }
            else pet.Use(id);
            int gain=PierMarket.Value(g,pet.State)-PierMarket.Value(g,old);
            var second=new[]{("mood","心情",pet.State.Mood),("energy","精力",pet.State.Energy),("satiety","饱腹",pet.State.Satiety)}.Where(x=>x.Item1!=g.Use.Stat && x.Item3!=28).ToList();
            Require(gain==g.Use.Delta && before-pet.Free(id)==(g.Use.Consume?1:0) && second.Count<2,"use "+id+" "+Status);
            Require(g.Effect.Contains("+"+gain) && line.Contains("28 → "+(28+gain)),"primary preview "+id+" "+line+" "+g.Effect);
            foreach(var (_,label,value) in second)
            {
                Require(line.Contains(label+" 28 → "+value) && g.Effect.Contains(label+" +"+(value-28)) &&
                    pet.Last("use",id)?.Detail.Contains(label+" 28 → "+value)==true,"secondary preview "+id+" "+g.Effect+" "+line);
                extra++;
            }
            count++;
            if(g.Kind!="toy") continue;
            skipped=false;
            try{pet.Use(id);}catch(InvalidOperationException){skipped=true;}
            Require(skipped,"cooldown bypass "+id);
            if(id=="spin")
            {
                Refresh();Settle();
                Require(!Button("shelf.use.spin").IsEnabled && Caption(Button("shelf.use.spin")).Contains("等"),"countdown");
                clock.Skip(TimeSpan.FromMilliseconds(PierMarket.Interval(g)));
                HarborPanel.ItemClock(panel);
                Require(Button("shelf.use.spin").IsEnabled && !Caption(Button("shelf.use.spin")).Contains("等"),"stuck disabled after cooldown");
            }
            else clock.Skip(TimeSpan.FromMilliseconds(PierMarket.Interval(g)));
            pet.Use(id);
            Require(pet.Free(id)==before,"toy consumed");
            wait++;
        }
        Full(99);
        if(pet.Free("cracker")==0) pet.Pay(pet.Basket("cracker",1));
        pet.Use("cracker");
        Require(pet.State is {Satiety:100,Mood:100},"dual cap");
        int supported=0,bypassed=0;
        foreach(var tool in goods.Where(g=>PierMarket.Chance(g.Id)>0))
        foreach(var r in pet.Book.Routes.Values)
        {
            var trial=new PetNest.Contracts.Ticket("trial",r,0,Outings.Terms(r.Tier).Count,0,null,[tool.Id],false,new Dictionary<string,int>(),"test",false,60000);
            bool fit=PierMarket.Fits(tool.Id,r.Id);
            if(!fit)
            {
                Require(PierMarket.Pack(trial)==trial,"foreign route");
                bypassed++;
                continue;
            }
            int recovered=0;
            for(int j=1;j<=400;j++)
            {
                var roll=trial with {Key="case:"+j};
                var final=PierMarket.Pack(roll);
                Require(final==PierMarket.Pack(roll) && !final.Bonus && PierMarket.Pack(roll with {Gift=true}).Gift,"changed route outcome");
                if(final.Gift) recovered++;
            }
            Require(Math.Abs(recovered/4d-PierMarket.Chance(tool.Id))<8,"recovery chance "+tool.Name+": "+recovered);
            supported++;
        }
        Require(count==44 && extra>=20 && wait==12 && supported>=6 && bypassed>0,"incomplete catalog");
        Console.WriteLine($"PASS wallet exact 2x quote → single click; specials={sales.Count}, all gifts/food/toys={count}, dual effects={extra}, cap and no loss, chat food card={goods.Count(g=>g.Kind=="food")}, cooldown+reuse={wait}, gear/route fits={supported}, other pairs unchanged={bypassed}.");
    }

    internal void PierFocusCheck()
    {
        int Bond()=>(int)typeof(Store).GetMethod("Bond",Private)!.Invoke(save,[null])!;
        long money=pet.State.Minor;
        const string goal="整理访谈：核对第三段时间码";
        pet.AddTask(goal,"work",pet.Now.AddHours(2),false);
        Go(16);Settle();Hit("focus.pick");Hit("focus.link.0");
        Require(Box("focus.goal").Text==goal,"select task");
        Hit("focus.solo");
        Require(pet.FocusTimer is {Break:false} && pet.Current==null && Content.Contains(goal),"solo not running "+Content);
        Picture("personal");
        pet.SkipPreview(TimeSpan.FromMinutes(26));
        Refresh();Settle();
        Require(pet.State.Minor==money && pet.FocusTimer==null && pet.Tasks().Any(t=>t.Name==goal && !t.Done) && Has("focus.done"),"timer decided task or paid "+Content);
        Picture("review");
        Hit("focus.done");
        Require(!pet.Tasks().Any(t=>t.Name==goal && !t.Done) && !Has("focus.again") && !Has("focus.done"),"done state");
        Box("focus.goal").Text="校对初稿";
        Hit("focus.solo");pet.SkipPreview(TimeSpan.FromMinutes(26));Refresh();Settle();
        Hit("focus.again");Require(pet.FocusTimer!=null && Content.Contains("校对初稿"),"repeat lost goal");
        pet.SkipPreview(TimeSpan.FromMinutes(26));Refresh();Settle();
        Hit("focus.break");Require(pet.FocusTimer is {Break:true},"break");
        pet.SkipPreview(TimeSpan.FromMinutes(6));Refresh();Settle();
        Require(Bond()==0 && pet.State.Minor==money,"personal reward");
        var focus=pet.Book.Focus;
        var legacy=focus with {Pay=20};
        Require(focus.Pay==0 && Rules.Settle(new Run("old",legacy,legacy.Duration,false,0),0,0).Amount==0,"legacy reward leak");
        Full(94);
        Box("focus.goal").Text="一起读完这一节";
        Hit("focus.join");Hit("focus.toggle");Require(pet.Current is {Paused:true},"pause");
        Hit("focus.toggle");Require(pet.Current is {Paused:false},"resume");
        Picture("together");Hit("focus.stop");
        Require(pet.Current==null && Bond()==0,"stopped");
        for(int i=1;i<=6;i++)
        {
            Full(94);
            Hit("focus.join");Require(pet.Current?.Plan.Kind=="focus","no shared timer: "+Status);
            Finish();
            Require(pet.State.Minor==money && Bond()==Math.Min(10,i*2),"bond/cash at "+i+" "+Bond());
        }
        Require(!Content.Contains("奖励次数") && !Content.Contains("奖励上限"),"legacy string");
        Console.WriteLine("PASS solo target+task, manual completion, repeat and break; legacy Pay=20 → 0, 6 shared + cancel/pause/resume, shell delta=0, daily bond=10.");
    }

    internal void PierWorkCheck()
    {
        void SettleOne()
        {
            var plan=pet.Current!.Plan;
            pet.SkipPreview(TimeSpan.FromMilliseconds(plan.Duration+1000));
            Require(pet.Current==null,"unfinished "+plan.Id);
        }
        foreach(var lesson in pet.Book.Courses.Values.OrderBy(p=>p.Level))
        {
            Full(86);
            pet.Start(lesson);
            SettleOne();
            Require(pet.State.Skills[lesson.Skill]==lesson.Level,"skill level "+lesson.Id);
        }
        Require(pet.State.Skills.Count==12 && pet.State.Skills.Values.All(v=>v==8),"8 levels");
        var name=Path.Combine(folder,Guid.NewGuid().ToString("N")+".db");
        Store.ImportLife(save.ExportLife(false),name,pet.Book);
        using(var disk=new Store(name))
        {
            var restored=new Companion(pet.Book,disk,clock);
            Require(restored.State.Skills.OrderBy(p=>p.Key).SequenceEqual(pet.State.Skills.OrderBy(p=>p.Key)) &&
                restored.Recent().SequenceEqual(pet.Recent()),"level 8 import");
        }
        Console.WriteLine($"PASS all {pet.Book.Courses.Count} lessons teach to level 8; SQLite export/import preserved skill and journal.");
        int overtime=0;
        bool snapshot=false;
        foreach(var job in pet.Book.Jobs.Values)
        {
            Full(90);
            var pay=Rations.Pay(pet);
            int done=Exchange.Day(pet.Now.AddMinutes(job.Minutes).AddSeconds(1),pet.Town.Offset)==pay.Day?pay.Minutes:0;
            var bonus=PetNest.Tides.Living.Bonus(job,pet.State);
            long estimate=HarborPanel.EstimateWage(job,bonus,done);
            if(done>=180)
            {
                overtime++;
                if(!snapshot)
                {
                    Go(2);Settle();Hit("job.sort.rate");
                    Require(Content.Contains("半薪"),"overtime rate missing");
                    Picture("extended-shift");
                    Go(5);snapshot=true;
                }
            }
            long money=pet.State.Minor;
            pet.Start(job);
            SettleOne();
            Require(pet.State.Minor-money==estimate && pet.Last("job",job.Id)?.Delta==estimate,
                $"unexpected pay {job.Id}: {pet.State.Minor-money} != {estimate} at {done}");
        }
        int projections=0;
        var last=Exchange.At(Exchange.Day(pet.Now,pet.Town.Offset)+1,0,pet.Town.Offset).AddMinutes(-40);
        foreach(var job in pet.Book.Jobs.Values)
        foreach(int prior in new[]{0,160,180,220})
        foreach(int split in new[]{0,25,50})
        {
            int turns=HarborPanel.ShiftsToWallet(5000,job,0,split,1600,prior,last,pet.Town.Offset);
            int minutes=prior;
            long wallet=0,left=1600;
            var stamp=last;
            for(int n=0;n<turns;n++)
            {
                Require(wallet<5000,"too many shifts");
                var day=Exchange.Day(stamp,pet.Town.Offset);
                stamp=stamp.AddMinutes(job.Minutes);
                if(Exchange.Day(stamp,pet.Town.Offset)!=day) minutes=0;
                long total=Rules.Settle(new Run("wallet",job,job.Duration,false,0),minutes,0).Amount;
                long put=Math.Min(left,total*split/100);
                left-=put;wallet+=total-put;minutes+=job.Minutes;
            }
            Require(wallet>=5000,"too few shifts");
            projections++;
        }
        Require(overtime>1,"overtime not exercised");
        Console.WriteLine($"PASS all {pet.Book.Jobs.Count} timed shifts, estimate=paid; half-pay={overtime}, day-boundary savings simulations={projections}.");
        foreach(var recipe in pet.Book.Recipes.Values)
        {
            Full(94);
            int before=pet.Free(recipe.Id);
            var costs=recipe.Inputs.Select(pair=>(Key:pair.Key,Have:pet.Free(pair.Key),N:pair.Value)).ToArray();
            foreach(var x in costs)
                typeof(Store).GetMethod("Supply",Private)!.Invoke(save,[x.Key,x.N]);
            pet.Craft(recipe.Id);
            Require(costs.All(x=>pet.Free(x.Key)==x.Have),"craft holds "+recipe.Id);
            SettleOne();
            Require(pet.Free(recipe.Id)==before+1 && costs.All(x=>pet.Free(x.Key)==x.Have),"craft result "+recipe.Id);
        }
        Console.WriteLine($"PASS all {pet.Book.Recipes.Count} recipes; materials reserved, consumed once, output +1.");
    }
}
