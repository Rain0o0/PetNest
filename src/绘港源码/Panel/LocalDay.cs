using System.Windows;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    readonly DispatcherTimer lightTimer=new(DispatcherPriority.Background) { Interval=TimeSpan.FromSeconds(10) };
    Action? relayLight;
    (int Year,int Day,int Hour,TimeSpan Offset) lastLight;
    string lastStage="";

    public static string CurrentSky(string sky, Companion pet) => Daylight.Weather(sky,pet.Now.Hour);

    public static void ResetRations(Window host, DailyOptions next)
    {
        var ledger=Ledger(host);
        var prefs=ledger.Tides;
        bool provision=next.Enabled && next.AutoCare && prefs.Provision;
        bool circuit=next.Enabled && next.AutoStudy && prefs.Circuit;
        if(provision!=prefs.Provision || circuit!=prefs.Circuit) ledger.Manage(provision,circuit);
    }

    static string Outside(Landmark place,int hour)=>hour switch
    {
        <6 or >=19=>place.Night, <11=>place.Early, <17=>place.Noon, _=>place.Late
    };
    static string Outside(string route,int hour) => Outside(Trek.Sites.First(x=>x.Id==route),hour);

    void ClockEvents()
    {
        lightTimer.Tick+=(_,_)=>SunPosition();
        host.IsVisibleChanged+=(_,_)=>{
            if(host.IsVisible) { SunPosition(); lightTimer.Start(); }
            else lightTimer.Stop();
        };
        host.Closed+=(_,_)=>lightTimer.Stop();
        if(host.IsVisible) lightTimer.Start();
    }

    string LocalSky()=> $"{pet.Now:M 月 d 日}　周{"日一二三四五六"[(int)pet.Now.DayOfWeek]}   ·   {Daylight.Period(pet.Now.Hour)}   ·   {pet.Community.Weather}";

    // 只更新当前页的景物和时段文案，不重建编辑框、活动队列或进行中的棋盘。
    void SunPosition(bool fresh=false)
    {
        if(page is not (0 or 3 or 12 or 14 or 15) || !pet.Modules.Life) return;
        var now=pet.Now;
        var phase=(now.Year,now.DayOfYear,now.Hour,now.Offset);
        string stage=pet.Current is { } run ? PetNest.Domain.Rules.Stage(run) : "";
        if(!fresh && phase==lastLight && stage==lastStage) return;
        var weather=pet.Community.Weather;
        foreach(var scene in Parts<Scene>(list)) scene.Arrive(now.Hour,weather);
        foreach(var map in Parts<InteriorMap>(list)) map.Arrive(now.Hour,weather);
        foreach(var coast in Parts<Coastline>(list)) coast.Arrive(now.Hour,weather);
        foreach(var map in Parts<VillageMap>(list)) map.Arrive(now.Hour,weather);
        relayLight?.Invoke();
        lastLight=phase;
        lastStage=stage;
    }

    internal static void CheckClock(Window w)
    {
        if(live.TryGetValue(w,out var p)) p.SunPosition();
    }
}
