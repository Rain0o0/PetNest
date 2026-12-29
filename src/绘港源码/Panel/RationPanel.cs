using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    void DailyEnvelope(DailyOptions daily)
    {
        if(!Get<bool>("planningPage")) return;
        var row=list.Children.Cast<UIElement>().FirstOrDefault(e=>Parts<Button>(e)
            .Any(b=>b.Content is string label && (label.StartsWith("自动打工") || label=="只看建议")));
        if(row==null) return;
        var status=Rations.Pay(pet,daily);
        var stack=Stack(Text("买饭与巡访",15,"Ink",true));
        if(!daily.Enabled)
        {
            stack.Children.Add(Text("启用自动照料后可开「自动买饭」。",13,"Hint",false,4));
        }
        else
        {
            var controls=new WrapPanel{Margin=new Thickness(0,10,0,0)};
            bool enabled=book.Tides.Provision;
            var buy=Filter(enabled?"自动买饭 · 开":"自动买饭 · 关",enabled,()=>
            {
                if(!Sunrise.Daily(host).AutoCare) return;
                book.Manage(meal:!enabled);
                Refresh(true);
                Notify(enabled?"已停止自动买饭。":"缺粮时可用钱包买饭团。");
            },"rations.buy");
            buy.IsEnabled=daily.AutoCare;
            controls.Children.Add(buy);
            bool complete=pet.Modules.TripsEnabled && TrekLog.Read(pet).Finished.Count==Trek.Total;
            if(pet.Modules.TripsEnabled)
            {
                var survey=Filter(book.Tides.Circuit?"连续巡访 · 开":"连续巡访 · 关",book.Tides.Circuit,ToggleCircuit,"rations.walk");
                survey.IsEnabled=daily.AutoStudy;
                if(!complete) controls.Children.Add(survey);
                controls.Children.Add(Filter("打开巡访册",false,()=>Circuits(),"rations.book"));
            }
            string shopping=daily.AutoCare
                ? $"先吃背包里的食物。允许买饭后，饱腹低于 45 或临近收工时可补餐。饭团每份 {Rations.Price(pet)} 贝壳，每天最多 {Rations.MealCap} 份。"
                : "开启自动照料后可设置买饭。";
            string travel=!pet.Modules.TripsEnabled?"":complete?"巡访已全部完成，六位委托人的回信收在巡访册里。":daily.AutoStudy?"连续巡访优先于上课，每走完五站自动换一册。":"连续巡访需要开启自动学习。";
            stack.Children.Add(controls);
            stack.Children.Add(Text(shopping,13,"Hint",false,3));
            if(travel.Length>0) stack.Children.Add(Text(travel,13,"Hint",false,2));
            if(Sunrise.Read<bool>(host,"askLocal") && (book.Tides.Provision || book.Tides.Circuit && !complete))
                stack.Children.Add(Text(complete?"优先买饭和打工，其余时间由本地模型安排。":"买饭、打工和巡访优先，其余时间由本地模型安排。",12,"Hint",false,3));
            if(daily.AutoWork)
            {
                stack.Children.Add(Rule(9));
                string label=status.Deposit>0?"扣除存款后":"今日底薪";
                stack.Children.Add(Text($"{label}  {Rules.Money(status.TakeHome)} / {status.Goal} 贝壳　·　买饭 {status.Bought*Rations.Price(pet)} 贝壳",13,"Mint",true));
                if(status.Deposit>0)
                    stack.Children.Add(Text($"底薪 {Rules.Money(status.Base)} 贝壳，已存入目标罐 {Rules.Money(status.Deposit)} 贝壳。",12,"Hint",false,3));
                stack.Children.Add(Text("每天 04:00 重算。余额充足时少排班，技能加成和钓鱼收入另计。",12,"Hint",false,3));
            }
        }
        var card=Paper(stack);
        Name(card,"买饭与巡访","rations.setup");
        list.Children.Insert(list.Children.IndexOf(row)+1,card);
    }

    UIElement? InTheField(Plan? plan)
    {
        if(!pet.Modules.TripsEnabled || plan!=null && plan.Kind!="survey") return null;
        var log=TrekLog.Read(pet);
        var job=TrekLog.Running(pet)??log.Active;
        if(job!=null)
        {
            var sheet=job.Sheet;
            var stop=sheet.Legs[job.Part];
            string heading=sheet.Code+$"　·　第 {job.Part+1}/5 站";
            string here=plan==null?"下一站："+Trek.Sites[stop.Site].Name+"。":"";
            return Paper(Entry(sheet.Owner.Key,heading,here+stop.Clue,Cmd("看巡访册",()=>Circuits(),true,"home.circuit")));
        }
        if(log.Finished.LastOrDefault() is not { } last || pet.Now.ToUnixTimeMilliseconds()-log.When(last.Index)>3600000) return null;
        return Paper(Entry(last.Sheet.Owner.Key,"已归档 · "+last.Sheet.Code,last.Sheet.Result,Cmd("查收",()=>{
            showing=last.Index; examining=foldAt=bench=-1;libraryView=true;Go(12,"journeyTab","circuit");
        },true,"home.product")));
    }
}
