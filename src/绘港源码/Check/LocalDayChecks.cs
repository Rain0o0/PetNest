using System.IO;
using System.Windows.Controls;
using System.Windows;
using PetNest.Harbor;
using PetNest.Domain;
using PetNest.Tides;
using PetNest.Application;
using PetNest.Infrastructure;
using Ticket=PetNest.Harbor.Ticket;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void InspectCircuits()
    {
        Go(12);
        Picture("travel");
        Hit("circuit.open");
        Require(TitleNow=="巡访册" && Has("circuit.start"),"no book");
        Picture("first",970,780);
        Hit("circuit.choose");
        Hit("circuit.crew.3");
        Require(Has("circuit.other"),"alternate mix");
        Hit("circuit.other");
        Hit("circuit.stop.3");
        Picture("narrow",712,584);
        Hit("circuit.start");
        Require(TrekLog.Running(pet) is {Index:3,Alt:true,Part:0},"start");
        Go(0);
        Picture("walking");
        Hit("home.circuit");
        for(int i=0;i<5;i++)
        {
            Require(pet.Current?.Plan.Kind=="survey","no current "+i);
            Advance(pet.Current!.Plan.Minutes);
            Go(12);
            if(!Has("circuit.library")) Hit("circuit.open");
            if(i<4) Hit("circuit.start");
        }
        Require(TrekLog.Read(pet).Finished.Count==1,"lost book");
        Require(pet.Browse("travel").Rows.Count(r=>r.Category=="survey")==5,"survey outside travel journal");
        Hit("circuit.library");Hit("circuit.book.3");
        Picture("kept",956,800);
        Hit("circuit.pin");
        Require(HarborPanel.Ledger(panel).Tides.Landscape!=null,"stamp");
        SetOffset(1200);
        Picture("report");
        Hit("circuit.manage");
        Require(nav.SelectedIndex==0,"enable on home");
        Press("交给桌宠");
        Hit("rations.buy");Hit("rations.walk");
        var pages=HarborPanel.Ledger(panel).Tides;
        Require(pages.Provision && pages.Circuit && prefs.Daily.AutoStudy && prefs.Daily.AutoCare,"daily settings");
        SetOffset(BoundsOf(Button("rations.walk")).Top-230);
        Picture("options",960,760);
        Press("自动照料 · 开");
        Require(!pages.Provision && pages.Circuit,"care permission");
        Press("改为手动");
        Require(!pages.Circuit,"survey permission");
        Console.WriteLine($"walk/finish/review/pin ok; pages={TrekLog.Read(pet).Finished.Count}, auto cleared on revoke");
    }

    internal void ClockBoundaries()
    {
        Go(0);
        var journal=HarborPanel.Ledger(panel);
        for(int i=0;i<3;i++) journal.Data.Cards[new Ticket("tower",i).Key]=new Stamp(9,pet.Community.Day,9);
        journal.Pin(new Ticket("tower",2));
        Go(0);
        Picture("afternoon");
        Require(All<Scene>(body).First().SceneHour==15,"pin must not fix hour");
        Go(3);Field("shop","room");Go(3);Picture("room");
        var map=All<InteriorMap>(body).Single();
        Require(map.CurrentLight is {Hour:15,Night:false},"room daylight");
        Require(ReadLabel("room.message").Text.Contains("雨滴"),"room report at 15h");
        clock.Skip(TimeSpan.FromMinutes(207));
        HarborPanel.CheckClock(panel);
        Require(map.CurrentLight is {Hour:18,Night:false},"sunset");
        clock.Skip(TimeSpan.FromMinutes(1));
        HarborPanel.CheckClock(panel);
        Require(map.CurrentLight is {Hour:19,Night:true},"night");
        Require(Sunrise.DayContext(panel,pet).Contains("19:00（晚上）"),"chat time");
        Picture("room-night");
        Go(14);Field("area","walk");Go(14);Picture("village-night");
        var town=All<VillageMap>(body).Single();
        Require(town.Night,"village dark");
        clock.Skip(TimeSpan.FromHours(11));
        HarborPanel.CheckClock(panel);
        Require(!town.Night && pet.Community.Weather!="星夜","dawn");
        Picture("village-dawn");
        journal.Tides.Stamped.Add("peak");journal.Window("peak");
        Go(0);Picture("peak");
        var home=All<Scene>(body).First();
        clock.Skip(TimeSpan.FromHours(16));
        HarborPanel.CheckClock(panel);
        Require(home.SceneHour==22 && Find<TextBlock>("PageHint").Text.Contains("深夜"),"hero clock");
        Picture("peak-night");
        ulong hours=0;
        foreach(var weather in new[]{"星夜","晴","海雾","多云","微风","阵雨"})
            for(int h=0;h<24;h++)
            {
                string sky=Daylight.Weather(weather,h);
                Require((h<6||h>=19) ? sky!="晴":sky!="星夜","sky");
                if(weather is not ("星夜" or "晴")) Require(sky==weather,"weather lost");
                hours++;
            }
        var soft=new Clock();
        using var db=new Store(":memory:");
        var late=new Companion(pet.Book,db,soft);
        soft.Skip(TimeSpan.FromMinutes(388));
        late.Observe(true);
        soft.Skip(TimeSpan.FromHours(8));late.Observe(true);
        Require(late.State.Satiety==59,"22-06");
        late.Start(pet.Book.Jobs["clerk"]);
        soft.Skip(TimeSpan.FromMinutes(15));late.Observe(true);
        Require(late.State.Satiety==57,"day work");
        Console.WriteLine($"clock snapshots={hours}; 15h/18:59/19:00/06:00/22:00 in place; no reset; overnight=75→59");
    }
}
