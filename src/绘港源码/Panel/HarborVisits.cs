using System.Windows;
using System.Windows.Controls;
using PetNest.Domain;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string wish="station";

    // 日历和到访用同一个小镇日与客人序列。点日期只能预读故事，不能提前答复来客。
    void GuestDates(int today)
    {
        var store=pet.GetType().GetField("store",Instance)?.GetValue(pet);
        var calendar=store?.GetType().GetMethod("CalendarRow",Instance)?.Invoke(store,null);
        if(calendar?.GetType().GetProperty("Seed")?.GetValue(calendar) is not string seed)return;
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Rows=2,Columns=3,Margin=new Thickness(0,1,-8,0)};
        for(int n=1;n<=6;n++)
        {
            int day=today+n;
            var date=DateOnly.FromDayNumber(day);
            var guest=pet.Book.People[District.Visitor(seed,day,pet.Book.People.Keys)];
            string when=$"{date:MM/dd}　周{"日一二三四五六"[(int)date.DayOfWeek]}";
            var view=Cmd(guest.Name,()=>StoryOf(guest.Id),id:"guest.day."+n);
            view.Content=Stack(Text(when,12),Text(guest.Name+" · "+guest.Role,14,"Ink",true,3));
            view.Padding=new Thickness(11,9,11,9);
            view.Margin=new Thickness(0,0,8,8);
            view.HorizontalContentAlignment=HorizontalAlignment.Left;
            view.HorizontalAlignment=HorizontalAlignment.Stretch;
            view.ToolTip=guest.Title;
            Name(view,$"{when}来客：{guest.Name}，查看故事「{guest.Title}」","guest.day."+n);
            grid.Children.Add(view);
        }
        Add(Section("来客日历"));
        Add(grid);
    }

    // 计算采购的实际缺口，已有任意一件可用装备时不把额外见闻的推荐装备算进必需开支。
    void TravelWish()
    {
        hint.Text="选一个目的地，查看还缺什么。出发前可以改行李。";
        var destinations=pet.Book.Routes.Values.Where(r=>r.Tier=="far").OrderByDescending(r=>r.Id=="station").ToArray();
        var place=destinations.FirstOrDefault(r=>r.Id==wish)??destinations[0];
        var filters=Flow();
        foreach(var candidate in destinations)
            Append(filters,Filter(candidate.Name,place==candidate,()=>{wish=candidate.Id;Refresh(true);},"wish.place."+candidate.Id));
        filters.Margin=new Thickness(0,0,-6,6);
        Add(filters);
        var town=pet.Town;
        var offers=pet.Offers();
        var equipment=pet.Book.Stock.Values.Where(x=>x.Kind=="gear").ToArray();
        var held=equipment.Where(x=>pet.Free(x.Id)>0)
            .OrderByDescending(x=>x.Id==place.Gear)
            .ThenByDescending(x=>PierMarket.Fits(x.Id,place.Id)?PierMarket.Chance(x.Id):0).FirstOrDefault();
        var cheapest=equipment.Where(x=>offers.ContainsKey(x.Id)).MinBy(x=>offers[x.Id]);
        var gear=pet.Book.Stock[place.Gear];
        bool meal=pet.Free("bento")>0;
        long fare=Outings.Terms("far").Fare, lunch=offers.GetValueOrDefault("bento"), cash=town.Wallet;
        long bill=fare+(meal?0:lunch)+(held==null && cheapest!=null?offers[cheapest.Id]:0);
        var album=pet.Album().FirstOrDefault(a=>a.Route==place.Id);
        string prompt=place.Id switch
        {
            "loop"=>"从起点坐回起点，留一张打满孔的车票。",
            "reef"=>"去档案馆查查，最早的珊瑚印章刻了什么。",
            "peak"=>"带上毯子等天黑，看看一夜能拍下多少条星轨。",
            _=>"从远洋邮局给家里寄封信，看看邮戳要绕多远才回来。"
        };
        string seen=album==null?"还没去过":$"去过 {album.Visits} 次";
        Add(Paper(Postmark(place,place.Name+"　·　"+seen,prompt,note:"纪念物："+place.Souvenir)));
        string label=held!=null && meal?"行李已备齐":$"按小铺现价补齐行李和车票，至少要 {Rules.Money(bill)} 贝壳";
        var balance=Text(label,14,"Ink",true);
        Name(balance,label,"wish.total");
        var start=Stack(balance);
        if(bill>cash)
        {
            string shortfall=$"钱包还差 {Rules.Money(bill-cash)} 贝壳";
            if(pet.Modules.MoneyEnabled && town.Bank>town.Reserved)
                shortfall+=$"　·　活期可取 {Rules.Money(town.Bank-town.Reserved)} 贝壳";
            start.Children.Add(Text(shortfall,13,"Amber",false,4));
        }
        var pack=Flow();
        if(pet.Trip!=null) Append(pack,Cmd("看行程",()=>Go(12,"journeyTab","plan"),true,"wish.enroute"));
        else if(held!=null && meal && cash>=fare)
            Append(pack,Cmd("准备远行",()=>
            {
                if(pet.Trip!=null || pet.Free(held.Id)<1 || pet.Free("bento")<1 || pet.State.Minor<fare){Refresh(true);return;}
                itinerary=null;
                pinnedStop=null;
                destination=place.Id;
                SelectTier("far");
                slow=false;
                Set("upperLimit","");
                var packed=Get<HashSet<string>>("packed");
                packed.Clear();
                packed.Add(held.Id);
                Go(12,"journeyTab","plan");
            },true,"wish.pack"));
        else if(bill>cash)Append(pack,Cmd("去打工",()=>Go(2),true,"wish.work"));
        var list=Stack(new Pair(start,pack),Rule());
        var money=Flow();
        if(pet.Modules.MoneyEnabled)
        {
            Append(money,Cmd("看银行",()=>Go(10,"bankTab","goal")));
            if(cash<bill && town.Bank>town.Reserved)Append(money,Cmd("取活期",()=>Go(10,"bankTab","cash")));
        }
        list.Children.Add(Entry("shell", (cash>=fare?"✓  ":"")+$"车票　{Rules.Money(fare)} 贝壳",
            $"钱包 {Rules.Money(cash)} 贝壳"+(town.Reserved>0 && pet.Modules.MoneyEnabled?$"　·　另有目标罐预留 {Rules.Money(town.Reserved)} 贝壳":""),money));
        list.Children.Add(Rule());
        var lunchOptions=Flow(Cmd("去工坊",()=>RecipePage("bento")));
        if(!meal)Append(lunchOptions,Cmd("看便当",()=>Go(3,"shop","food"),id:"wish.lunch"));
        list.Children.Add(Entry("kitchen",(meal?"✓  ":"")+"双层便当 × 1",
            meal?$"背包里有 {pet.Free("bento")} 份。":$"小铺 {Rules.Money(lunch)} 贝壳。学到烹饪 2 级也可自己做。",lunchOptions));
        list.Children.Add(Rule());
        string info=held!=null?$"带上{held.Name}。":cheapest!=null?$"最便宜的是{cheapest.Name}，{Rules.Money(offers[cheapest.Id])} 贝壳。":"";
        info+=$"{gear.Name}能解锁一页额外见闻。";
        list.Children.Add(Entry("list",(held!=null?"✓  ":"")+"至少一件装备",info,Cmd("看装备",()=>Go(3,"shop","gear"))));
        Add(Paper(list));
    }
}
