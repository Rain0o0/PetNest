using PetNest.Harbor;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void CoveMoney()
    {
        void Draw(string name)
        {
            Refresh(); Settle();
            Picture(name);
            foreach (var (w,h) in new[]{(916,694),(680,520),(515,460),(360,302)})
            {
                Settle(w,h);
                InspectSize(name,w,h,false);
            }
            Require(layoutProblems.Count==0,string.Join("; ",layoutProblems.Take(4)));
            Settle();
        }
        void Post(FinanceOrder o)
        {
            var offer = pet.PreviewFunds(o);
            Require(!offer.Summary.Contains("游戏") && !offer.Summary.Contains("撮合"),"unexpected wording");
            pet.ConfirmFunds(offer);
        }
        var legacy = new Receipt("demo","bank","renew","已订阅提醒 · 读书会","从下一个匹配日开始，每月 2 日提醒「读书会」预计 3 贝壳。仅游戏提醒，不会扣款。",0,0);
        Require(HarborPanel.ReceiptHeading(legacy)=="已添加每月提醒 · 读书会" && HarborPanel.ReceiptDetails(legacy)=="每月 2 日提醒「读书会」预计 3 贝壳，记入生活手记。" &&
            HarborPanel.ReceiptDetails(legacy with {Category="personal"})==legacy.Detail && legacy.Detail.Contains("仅游戏"),"old receipt isolation");
        var oldOrder = legacy with { Category="limit",Detail="买入一股。按限价冻结，后续 4 批撮合，到期自动解冻。" };
        Require(!HarborPanel.ReceiptDetails(oldOrder).Contains("撮合") && oldOrder.Detail.Contains("撮合"),"legacy quote");
        Go(10); Press("收支"); Settle();
        Require(Content.Contains("还没有收支记录"),"empty wallet ledger");
        Press("装饰赊购"); Settle();
        Require(Has("credit.work") && Content.Contains("再做完 5 个整班") && Content.Contains("6.66、6.66、6.68"),"locked credit");
        Hit("credit.work"); Require(nav.SelectedIndex==2,"job link");
        while(pet.Town.Card.Shifts<5)
        {
            int n=pet.Town.Card.Shifts;
            pet.Start(pet.Book.Jobs["runner"]); Finish();
            Require(pet.Town.Card.Shifts==n+1,"shift count");
        }
        Field("bankTab","credit"); Go(10); Draw("credit-ready");
        Require(HasCaption("启用赊购") && Content.Contains("30 贝壳"),"credit not ready");
        Post(new FinanceOrder("open",0)); Draw("credit-open");
        long wallet=pet.Town.Wallet;
        pet.Pay(pet.Basket("lamp",1,false,"credit",3));
        Draw("installments");
        long debt=pet.Town.Card.Debt;
        Require(pet.Town.Wallet==wallet && debt>0 && pet.Town.Card.Pending.Count==3 && Content.Contains("最早一期"),"installments");
        pet.SkipPreview(TimeSpan.FromDays(10)); Draw("past-due");
        Require(pet.Town.Card.PastDue(pet.Town.Day) && Content.Contains("逾期"),"late");
        long first=pet.Town.Card.Pending[0].Amount;
        Post(new FinanceOrder("repay",first,"",1));
        Require(pet.Town.Card.Debt==debt-first && pet.Town.Wallet==wallet-first,"first payment");
        Post(new FinanceOrder("repay",debt-first)); Post(new FinanceOrder("close",0));
        Require(pet.Town.Card.Debt==0 && pet.Town.Wallet==wallet-debt,"final payment");

        Press("每月提醒"); Settle();
        TextBox Day()=>Box("renew.field.0");
        TextBox Amount()=>Box("renew.field.1");
        Button Add()=>Button("renew.submit");
        string Sample()=>All<TextBlock>(body).Single(x=>Id(x)=="renew.preview").Text;
        foreach (var value in new[] {"0","29","-1","x",""}) { Day().Text=value; Require(!Add().IsEnabled,"bad reminder day"); }
        Day().Text="2";
        foreach (var value in new[] {"0","2.456","-1","x","1000001",""}) { Amount().Text=value; Require(!Add().IsEnabled,"bad reminder amount"); }
        Amount().Text="13.25";
        string service=Billing.Services.Keys.ElementAt(1);
        Hit("renew.option."+service);
        Require(Amount().Text=="13.25" && Day().Text=="2" && Add().IsEnabled && Sample().Contains(Billing.Services[service]) && Sample().Contains("13.25"),"reminder draft switch");
        var today=DateOnly.FromDayNumber(pet.Town.Day);
        var due = new DateOnly(today.Year,today.Month,2);
        if (due<=today) due=due.AddMonths(1);
        Require(Sample().Contains(due.ToString("yyyy/MM/dd")),"next date");
        Picture("draft");
        wallet=pet.Town.Wallet;
        Click(Add());
        Draw("reminder-created");
        Require(pet.Reminders() is [{Day:2,Amount:1325}] && pet.Town.Wallet==wallet,"reminder creation");
        Require(pet.BillQuestion("有哪些每月提醒？")!=null && pet.BillQuestion("我有什么订阅？")!=null,"old + new queries");
        var reader = new PetNest.Application.JournalReader(pet,true);
        Require(reader.PreRead("每月提醒",null)?.Source=="小镇日历" && new PetNest.Application.JournalReader(pet,false).PreRead("每月提醒",null)?.Source=="未授权",
            "calendar access guard");
        Hit("renew.option."+service);
        Require(!Add().IsEnabled && Sample().Contains("已设置"),"duplicate allowed");
        pet.SkipPreview(TimeSpan.FromDays(due.DayNumber-today.DayNumber));
        Require(pet.Town.Wallet==wallet && pet.Recent().Any(r=>r.Subject=="reminder" && r.Title.Contains(Billing.Services[service]) && r.Detail.Contains("13.25")),"due receipt");
        Go(4); Hit("journal.trade"); Draw("reminder-due");
        Require(Content.Contains("每月提醒") && Content.Contains("13.25"),"journal receipt");
        foreach(var key in Billing.Services.Keys.Where(k=>k!=service)) Post(new FinanceOrder("renew",500,key,8));
        Field("bankTab","renew"); Go(10); Draw("reminders-all");
        Require(Has("renew.submit") && Buttons.Count(b=>Caption(b)=="移除提醒")==4,"all four services");
        Hit("renew.option."+service);
        Require(!Add().IsEnabled && Day().Text=="2" && Amount().Text=="13.25","edit preset");
        Day().Text="16";Amount().Text="7.05";
        Hit("renew.option."+Billing.Services.Keys.First(k=>k!=service));
        Require(!Add().IsEnabled && Day().Text=="8","drafts crossed");
        Hit("renew.option."+service);
        Require(Add().IsEnabled && Day().Text=="16" && Amount().Text=="7.05" && Caption(Add())=="保存更改","edit lost");
        var keyBefore=pet.Reminders().Single(x=>x.Service==service).Key;
        Click(Add());Settle();
        Require(pet.Reminders().Count==4 && pet.Reminders().Single(x=>x.Service==service) is {Day:16,Amount:705} changed &&
             changed.Key!=keyBefore && pet.Recent().Any(x=>x.Key==changed.Key && x.Title.StartsWith("已更新")) && pet.Town.Wallet==wallet,"not amended "+Status);
        Hit("renew.option."+service);
        Require(!Add().IsEnabled,"edit does not settle");
        Draw("reminder-edited");
        foreach(var key in Billing.Services.Keys) Post(new FinanceOrder("unrenew",0,key));
        Require(pet.Reminders().Count==0 && pet.Town.Wallet==wallet,"removal changed wallet");
        Console.WriteLine("reminders: 11 invalid, switch keeps draft, one click + next date + journal, no charge; duplicate blocked, four services, edited in place, removed; credit: 5 full shifts, 3 installments, overdue and paid");

        Field("marketTab","quotes"); Go(11);
        int search=0;
        while(!pet.Town.News.Contains("窑炉维护") && search++<125) pet.SkipPreview(TimeSpan.FromDays(1));
        Draw("news");
        Require(Content.Contains("公司动态") && Content.Contains("早盘报价") && !Content.Contains("撮合"),"company news");
        Require(pet.Town.News.Contains("窑炉维护") && Content.Contains("不利于"),"kiln event "+pet.Town.News);
        var day=Exchange.Day(clock.Now,pet.Town.Offset);
        var night=Exchange.At(day,4,pet.Town.Offset).AddMinutes(5);
        if (night<clock.Now) night=night.AddDays(1);
        pet.SkipPreview(night-clock.Now);
        Draw("night");
        Require(Content.Contains("04:00 日结") && Content.Contains("明天 08:00"),"next bell hours");
        string symbol=pet.Town.Stocks[0].Company.Id;
        long balance=pet.Town.Wallet;
        Post(new FinanceOrder("limit",100,symbol,1));
        Field("marketTab","open"); Go(11); Draw("limit");
        Require(pet.Town.Held==101 && Content.Contains("剩余 4 次更新") && !Content.Contains("撮合"),"order count");
        pet.SkipPreview(pet.NextBell()-pet.Now+TimeSpan.FromSeconds(1));
        Refresh(); Settle();
        Require(pet.Town.Held==101 && Content.Contains("今天 08:00"),"settlement counted as price update");
        for(int n=0;n<4;n++) pet.SkipPreview(pet.NextBell()-pet.Now+TimeSpan.FromSeconds(1));
        Draw("expired");
        Require(pet.Town.Held==0 && pet.Town.Orders.Count==0 && pet.Town.Wallet==balance,"refund");
        Console.WriteLine($"money dark={prefs.DarkMode} kiln=explained 04:00=settle 08:00=price orders=4 refund=1.01 commits=manual issues=0");
        CheckHidden();
    }
}
