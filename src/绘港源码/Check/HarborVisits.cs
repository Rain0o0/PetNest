using System.Windows;
using System.Windows.Controls;
using PetNest.Harbor;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal static int FolioTimedEvents(string name,string folder)
    {
        _=PreviewApplication();
        bool dark=name.EndsWith("-dark");
        bool harbor=name.StartsWith("folio-harbor");
        using var run=new Screen(folder,dark:harbor && dark);
        if(harbor)run.HarborChecks();
        else run.CurrentGames(dark);
        run.CheckHidden();
        Console.WriteLine("PASS: private desktop, HWND=0, no activation, built-in skin, memory-only store");
        return 0;
    }

    void HarborChecks()
    {
        Go(14);
        Hit("area.visit");Settle();
        var names=Enumerable.Range(1,6).Select(k=>ElementName(Button("guest.day."+k))).ToArray();
        Require(names.Distinct().Count()==6,"visitor sequence");
        Picture("guests");
        Hit("guest.day.1");
        var first=pet.Book.People[GetPrivate<string>("inspected")];
        Require(names[0].Contains(first.Name) && pet.Community.Response==0,"early response");
        foreach(var text in names)
        {
            int before=pet.Community.Day;
            pet.SkipPreview(TimeSpan.FromDays(1));Refresh();
            var next=pet.Community;
            Require(next.Day==before+1 && text.Contains(pet.Book.People[next.Visitor].Name),"incorrect arrival "+text);
        }
        Go(14);Hit("area.dream");Settle();
        var prices=pet.Offers();
        long low=pet.Book.Stock.Values.Where(g=>g.Kind=="gear" && prices.ContainsKey(g.Id)).Min(g=>prices[g.Id]);
        long total=low+prices["bento"]+1200;
        Require(ReadLabel("wish.total").Text.Contains(Rules.Money(total)) && !Has("wish.pack"),"true deficit");
        Picture("packing-empty");
        Salary();
        foreach(var item in new[]{"compass","blanket","lens","bento","pot","seed"})pet.Pay(pet.Basket(item,1));
        long cash=pet.State.Minor;
        foreach(var place in pet.Book.Routes.Values.Where(r=>r.Tier=="far"))
        {
            Go(14);Hit("area.dream");Hit("wish.place."+place.Id);
            Require(Has("wish.pack"),"missing packing "+Status);
            if(place.Id=="peak")Picture("packing-full");
            Hit("wish.pack");
            Require(GetPrivate<HashSet<string>>("packed").SetEquals([place.Gear]) && Detail<string>("destination")==place.Id,"wish gear");
            Hit("route."+place.Id);Settle();
            Require(Has("ticket.go") && pet.Trip==null,"wish preview "+Status);
            typeof(HarborPanel).GetField("ticketAt",Private)!.SetValue(Detail(),Environment.TickCount64-61000);
            HarborPanel.ItemClock(panel);Settle();
            Require(Has("ticket.refresh") && !Has("ticket.go"),"unmarked expired ticket");
            if(place.Id=="peak")Picture("ticket-expired");
            Hit("ticket.refresh");Settle();
            Require(Has("ticket.go") && pet.Trip==null && pet.State.Minor==cash && pet.Free("bento")==1 && Content.Contains(place.Name),"double charge or lost route");
            Hit("ticket.back");
        }
        Go(13);Press("窗台花园");Press("播种");Settle();
        Require(HasCaption("浇水"),"not planted");
        Press("浇水");Settle();
        pet.SkipPreview(TimeSpan.FromMinutes(13));
        HarborPanel.ItemClock(panel);Settle();
        Require(ReadLabel("plant.remaining").Text.Contains("1 小时 32 分"),"growth time "+ReadLabel("plant.remaining").Text);
        Picture("plant-watered");
        pet.SkipPreview(TimeSpan.FromMinutes(92));HarborPanel.ItemClock(panel);
        panel.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));Settle();
        Require(HasCaption("收获"),"garden stayed stale");
        Press("收获");Settle();
        Require(pet.Free("herb")==2 && !All<ProgressBar>(body).Any(p=>Id(p)=="plant.progress"),"empty plot");
        Picture("plant-empty");
        Console.WriteLine("Calendar matches 6/6 dates; wishes 4/4 match gear, costs and route; 4 expired and reissued tickets, no deductions; garden 105 minutes, 2 herbs without manual refresh");
    }
}
