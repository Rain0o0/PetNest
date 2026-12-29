using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Tides;

namespace PetNest.Harbor;

public static class Sunrise
{
    sealed class Schedule
    {
        internal DateTimeOffset? WorkUntil;
        internal DateTimeOffset Retry;
        internal DateTimeOffset Announced;
        internal bool Out;
    }

    static readonly ConditionalWeakTable<Companion,Schedule> Schedules = new();
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static T Read<T>(Window w,string name) => (T)w.GetType().GetField(name,Private)!.GetValue(w)!;
    internal static T Option<T>(Window host, string key)
    {
        var prefs = Read<object>(host,"prefs");
        return (T)prefs.GetType().GetProperty(key)!.GetValue(prefs)!;
    }
    internal static DailyOptions Daily(Window host) => Option<DailyOptions>(host,"Daily");
    internal static DayGuard Guard(Window host) => (DayGuard)host.GetType().GetMethod("Guard",Private)!.Invoke(host,null)!;
    internal static int Wait(Companion pet) => Living.Wait(pet.Last("garden","meal"),pet.Now);
    internal static DateTimeOffset ReadyAt(Companion pet) => pet.Last("garden","meal") is { } last
        ? DateTimeOffset.FromUnixTimeMilliseconds(last.Time).ToOffset(pet.Now.Offset).AddMinutes(Living.Interval)
        : pet.Now;
    internal static bool Hungry(Companion pet) => pet.Modules.Life && pet.State.Satiety < Living.Hungry && pet.Trip == null;
    internal static bool Ready(DailyOptions options) => options.Enabled && options.AutoCare;
    internal static DailyOptions ForMeal(Companion pet, DailyOptions options) =>
        options.ResumeAt != null && Schedules.GetOrCreateValue(pet).WorkUntil == options.ResumeAt
            ? options with { ResumeAt = null } : options;

    public static DateTimeOffset Remember(DateTimeOffset until, Companion pet)
    {
        Schedules.GetOrCreateValue(pet).WorkUntil = until;
        return until;
    }

    public static DateTimeOffset Next(DateTimeOffset ordinary, Window host, Companion pet)
    {
        if (!Hungry(pet) || !Ready(Daily(host)) || pet.Current != null) return ordinary;
        var state = Schedules.GetOrCreateValue(pet);
        var early = pet.Now.AddSeconds(5);
        if (state.Retry > early) early = state.Retry;
        return early < ordinary ? early : ordinary;
    }

    public static void Changed(Companion pet)
    {
        Schedules.GetOrCreateValue(pet).Retry = default;
    }

    public static bool Soon(Window host, Companion pet, DateTimeOffset? next)
    {
        if (!pet.Modules.Life || pet.Trip != null) return false;
        var state = Schedules.GetOrCreateValue(pet);
        if (state.Out && (!Hungry(pet) || pet.CareItem("satiety") != null))
        {
            state.Out = false;
            state.Retry = default;
        }
        return Hungry(pet) && pet.Current == null && next > pet.Now.AddSeconds(5) && state.Retry <= pet.Now &&
            Ready(Daily(host));
    }

    internal static string? Block(Companion pet, DailyOptions daily, DayGuard guard)
    {
        if (!Ready(daily)) return "自动照料未开启";
        var options = ForMeal(pet,daily);
        if (Companion.Limits(options,guard,pet.Now) is { } reason)
            return options.ResumeAt > pet.Now && !guard.Busy && !guard.Private && !guard.Locked && !guard.Hidden && !guard.Quiet
                ? $"暂缓至 {options.ResumeAt:HH:mm}" : reason;
        if (pet.Current != null) return "当前活动结束后再吃";
        if (pet.FocusTimer != null) return "专注计时结束后再吃";
        if (pet.Queue.Count != 0) return "正在等待队列里的活动";
        return null;
    }

    public static string Explain(Window host, Companion pet, bool chat = false)
    {
        if (!Hungry(pet)) return "";
        var food = pet.CareItem("satiety");
        var daily = Daily(host);
        int wait = Wait(pet);
        var guard = Guard(host);
        if (chat) guard = guard with { Busy = false };
        bool buy=food==null && Rations.WillBuy(host,pet);
        string stock = buy ? $"背包里没有吃的，已允许花 {Rations.Price(pet)} 贝壳买一份饭团" : food == null ? wait == 0 ? "没有可用食物，家常饭可补到 35" : $"没有可用食物，{ReadyAt(pet):HH:mm:ss} 可领家常饭"
            : $"背包有{food.Name}，饱腹 +{food.Use.Delta}";
        if (!Ready(daily)) return chat ? stock + "。未开启自动照料。" : stock + "。";
        string? why = Block(pet,daily,guard);
        if (why == "不在允许时段") why = $"照料时段为 {daily.StartHour:00}:00–{daily.StopHour:00}:00";
        if (why != null) return chat ? stock + "。自动照料暂停：" + why + "。" : why.EndsWith("再吃")?why+"。":why+"，暂不自动进食。";
        if (!buy && food == null && wait > 0) return stock + "。";
        var next = (DateTimeOffset?)host.GetType().GetProperty("NextDayCheck")!.GetValue(host);
        string when = next > pet.Now ? $"{next:HH:mm:ss} 检查" : "等待自动照料";
        if(buy) return $"{when}，将花 {Rations.Price(pet)} 贝壳买一份饭团。";
        return $"{when}，优先吃{food?.Name ?? "家常饭"}。";
    }

    public static string DayContext(Window host, Companion pet)
    {
        string line = Explain(host,pet,true);
        string moment=$"\n港湾镇本地时间：{pet.Now:yyyy-MM-dd HH:mm}（{Daylight.Period(pet.Now.Hour)}），镇上{pet.Community.Weather}。";
        if(TrekLog.Running(pet) is { } job)
        {
            var sheet=job.Sheet;
            string phase=pet.Current!.Paused?"已暂停":PetNest.Domain.Rules.Stage(pet.Current);
            moment+=$"巡访：{sheet.Owner.Name}的《{sheet.Volume.Title}》，第{job.Part+1}站，{phase}。";
        }
        return moment+(line.Length == 0 ? "" : "\n照料情况（尚未执行）：" + line);
    }

    internal static string? Shortage(Companion pet, bool enabled, int ignored, bool blocked)
    {
        if (!enabled || ignored >= 3 || blocked || !Hungry(pet) || pet.Current != null || pet.FocusTimer != null ||
            pet.Queue.Count != 0 || pet.CareItem("satiety") != null) return null;
        var state = Schedules.GetOrCreateValue(pet);
        state.Out = true;
        if (state.Announced > pet.Now) return null;
        state.Announced = pet.Now.AddHours(4);
        if (pet.State.Minor >= 500) return "背包里没吃的了。下次去小铺，能带个苹果吗？";
        if (Wait(pet) > 0) return $"背包里没吃的了，家常饭要等到 {ReadyAt(pet):HH:mm}。";
        return "背包里没吃的了。今天能帮我带份饭团吗？";
    }

    static string? Reminder(Window host, Companion pet)
    {
        if(!HarborPanel.CareAllowed(host) || Rations.WillBuy(host,pet)) return null;
        var options = Option<InitiativeOptions>(host,"Initiative");
        return Shortage(pet,options.Enabled,Read<Initiative>(host,"schedule").Ignored,
            options.IsQuiet(pet.Now) || options.IsQuiet(DateTimeOffset.Now));
    }

    static void Speak(Window host, string text)
    {
        var avatar = Read<Window>(host,"avatar");
        HarborPanel.MealReminder(avatar,text);
    }

    public static string? Topic(string? rejection, bool simulate, Window host, Companion pet)
    {
        if(rejection!=null) return rejection;
        if(HarborPanel.ContactReason(host,pet,simulate) is {} reason) return reason;
        if(simulate || !Hungry(pet)) return null;
        if (!HarborPanel.FreeForReminder(Read<Window>(host,"avatar"))) return "等当前对话结束后再提醒。";
        if (Reminder(host,pet) is not { } text) return null;
        Speak(host,text);
        return "已提醒补充食物";
    }

    public static string? Tick(Window host, Companion pet, DayGuard guard) =>
        Rations.Tick(host,pet,guard) ?? CheckMeal(host,pet,guard,text=>Speak(host,text),HarborPanel.FreeForReminder(Read<Window>(host,"avatar")));

    internal static string? CheckMeal(Window host, Companion pet, DayGuard guard, Action<string> show, bool available = true)
    {
        var daily = Daily(host);
        if (!Ready(daily) || !Hungry(pet)) return null;
        var schedule = Schedules.GetOrCreateValue(pet);
        var now = pet.Now;
        if (Block(pet,daily,guard) is { } reason)
        {
            schedule.Retry = now.AddSeconds(guard.Busy ? 30 : 60);
            return "等待自动照料 · " + reason;
        }
        var options = ForMeal(pet,daily);
        var choices = pet.OptionsForDay(options,guard);
        var food = pet.CareItem("satiety");
        schedule.Out = food == null;
        string? reminder = food == null && available ? Reminder(host,pet) : null;
        var key = "use:" + (food?.Id ?? Living.Pantry);
        if (!choices.Choices.Any(w=>w.Key == key))
        {
            int wait = Wait(pet);
            schedule.Retry = now.AddMinutes(Math.Clamp(wait,1,5));
            if (reminder != null) show(reminder);
            if (food == null && wait > 0 && choices.Choices.Count > 0 && !(daily.ResumeAt > now)) return null;
            return wait > 0 ? $"没有可用食物 · {ReadyAt(pet):HH:mm:ss} 可再吃家常饭" : choices.Block ?? "等待下一次照料";
        }
        int before = pet.State.Satiety;
        schedule.Retry = now.AddMinutes(1);
        pet.ChooseActivity(key,options,guard,false);
        if (reminder != null) show(reminder);
        if (!Hungry(pet)) schedule.Retry = default;
        return $"自动照料 · {food?.Name ?? "家常饭"} · 饱腹 {before} → {pet.State.Satiety}";
    }

    public static void Flush(object session) => Conversation.Clear(session);
}
