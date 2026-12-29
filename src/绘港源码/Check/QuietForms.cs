using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Harbor;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void QuietForms()
    {
        Go(16);Settle();
        Box("agenda.title").Text="听摄影课";
        var suggested=(ReminderDay.SelectedDate,Box("agenda.time").Text);
        pet.SkipPreview(TimeSpan.FromMinutes(8));
        HarborPanel.RefreshForEvent(panel,true);Settle();
        Require(suggested==(ReminderDay.SelectedDate,Box("agenda.time").Text),"draft shifted with clock");
        Box("agenda.title").Clear();
        Refresh();Settle();
        Require(Box("agenda.time").Text==pet.Now.AddMinutes(30).ToLocalTime().ToString("HH:mm"),"empty form stuck on old clock");
        Box("agenda.title").Text="听摄影课";
        var local=pet.Now.ToLocalTime();
        var date=local.AddDays(1).Date;
        var title=Box("agenda.title");
        ReminderDay.SelectedDate=date;
        Box("agenda.time").Text="9:05";
        Settle();
        Require(Content.Contains("09:05"),"single hour preview");
        ReminderDay.Text="2027/02/29";
        Settle();
        Require(ReminderDay.SelectedDate==null && AutomationProperties.GetItemStatus(ReminderDay).Contains("日期无效"),
            "invalid day silently reverted: "+ReminderDay.Text+" "+ReminderDay.SelectedDate+" "+Content);
        Press("记下待办");
        Require(pet.Tasks().Count==0 && Box("agenda.title").Text==title.Text,"invalid date saved");
        Picture("bad-day");
        HarborPanel.RefreshForEvent(panel,true);Settle();
        Refresh();Settle();
        Require(ReminderDay.SelectedDate==null && AutomationProperties.GetItemStatus(ReminderDay).Contains("日期无效"),
            "refresh filled invalid day");
        ReminderDay.SelectedDate=date;
        ReminderDay.SelectedDate=null;
        Box("agenda.time").Clear();
        Refresh();Settle();
        Require(ReminderDay.SelectedDate==null && Box("agenda.time").Text.Length==0,"filled deliberately cleared day or time");
        Box("agenda.time").Text="9:05";
        ReminderDay.SelectedDate=local.AddYears(5).AddDays(1).Date;
        Settle();
        Require(Content.Contains("五年以内"),"missing range limit");
        Press("记下待办");
        Require(pet.Tasks().Count==0,"date too far");
        ReminderDay.SelectedDate=local.Date;
        Box("agenda.time").Text=local.ToString("HH:mm");
        Settle();
        Require(Content.Contains("这个时间已过"),"current minute warning");
        Press("记下待办");
        Require(pet.Tasks().Count==0 && Box("agenda.title").Text=="听摄影课","current minute was saved");
        ReminderDay.SelectedDate=date;
        Box("agenda.time").Text="9:05";
        Settle();
        Require(!Status.Contains("五年") && !Status.Contains("无效") && !Status.Contains("24 小时"),"stale reminder error");
        Picture("short-hour");
        Flip(ToggleBox("agenda.weekly"));
        var draftTime=Box("agenda.time").Text;
        Box("agenda.time").Text="9:99";
        Press("记下待办");Settle();
        Require(pet.Tasks().Count==0 && ToggleBox("agenda.weekly").IsChecked==true,"failed save lost repeat");
        Box("agenda.time").Text=draftTime;
        Press("记下待办");Settle();
        var at=new DateTimeOffset(date.AddHours(9).AddMinutes(5),TimeZoneInfo.Local.GetUtcOffset(date.AddHours(9)));
        Require(pet.Tasks().Single().When==at.ToUnixTimeMilliseconds() && Box("agenda.title").Text.Length==0,
            "normalized clock did not save: "+Status);
        Require(pet.Tasks().Single().Weekly && ToggleBox("agenda.weekly").IsChecked==false,"weekly flag leaked after save");
        var next=pet.Now.AddMinutes(30).ToLocalTime();
        Require((ReminderDay.SelectedDate,Box("agenda.time").Text)==(next.Date,next.ToString("HH:mm")),"stale time after save");
        Go(9); Settle();
        typeof(PetNest.Desktop.Studio).GetMethod("FillReminder",Private)!.Invoke(panel,[new PetNest.Application.ReminderDraft("取相纸",45)]);
        Settle();
        Require(Box("agenda.title").Text=="取相纸" && ToggleBox("agenda.weekly").IsChecked==false &&
                Box("agenda.time").Text==pet.Now.AddMinutes(45).ToLocalTime().ToString("HH:mm") && pet.Tasks().Count==1,
                "addon draft blocked or autosaved");
        Console.WriteLine("PASS draft: +8 min stable; invalid, cleared and retry preserved; repeat reset on success; addon draft available");
        foreach(int delta in new[]{-61,-60,-1,0})
            Refused(()=>pet.AddTask("过去","work",pet.Now.AddSeconds(delta),false),"old instant "+delta);
        pet.AddTask("下一秒","work",pet.Now.AddSeconds(1),false);
        pet.AddTask("五年","home",pet.Now.AddYears(5),true);
        Refused(()=>pet.AddTask("超过五年","work",pet.Now.AddYears(5).AddSeconds(1),false),"beyond range");
        Require(pet.Tasks().Count==3,"boundary cases");
        foreach(var sample in new[]{"0:00","00:00"," 9:30 ","09:30","23:59"})
            Require(Reminders.Parse(sample,out _),"valid "+sample);
        foreach(var sample in new[]{"0:0","24:00","9:99","9:01a","-1:30","12","9:"})
            Require(!Reminders.Parse(sample,out _),"invalid "+sample);
        foreach (var (w,h) in new[]{ (670,530),(780,566),(916,694),(1280,780) })
        {
            Refresh();Settle(w,h);
            InspectSize("agenda-range",w,h,false);
        }
        Require(layoutProblems.Count==0,string.Join(" / ",layoutProblems.Take(4)));
        Console.WriteLine("PASS agenda: 9:05=09:05, invalid leap day not reverted, current minute rejected; 7 instant boundaries, 12 clock forms, 4 sizes");
        CheckHidden();
    }
}
