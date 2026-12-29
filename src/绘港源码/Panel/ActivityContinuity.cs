using System.Runtime.CompilerServices;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record RecoveredRun(string Key,long At);
    static readonly ConditionalWeakTable<Companion,RecoveredRun> recovered=new();

    internal static bool CanContinue(Run? run) => run?.Plan.Kind is "lesson" or "job" or "rest" or "craft" or "study" or "subject" or "survey";

    // 先读取上次落盘时的真实状态。旧版的暂停、游戏和个人计时都需要本人确认，旅行沿用墙钟。
    public static Companion OpenCompanion(Handbook book,ISave store,IClock clock,PlayOptions? modules)
    {
        var prior=store.ResumePoint();
        var model=new Companion(book,store,clock,modules);
        if(prior is {Paused:false} && CanContinue(prior) && model.Modules.Life && model.Current is {Paused:true} current &&
            current.Key==prior.Key && current.Elapsed==prior.Elapsed && model.Trip==null && model.Game==null)
        {
            model.Resume();
            recovered.Add(model,new RecoveredRun(current.Key,current.Elapsed));
        }
        return model;
    }

    // 退出时保存最后一个时间片，不把仍在计时的活动改写成手动暂停。
    public static void SaveActivity(Companion pet,ISave store)
    {
        if(!CanContinue(pet.Current)) { pet.Pause(); return; }
        pet.Pulse();
        if(pet.Current is {Paused:false} current)
        {
            if(CanContinue(current)) store.Save(current);
            else pet.Pause();
        }
    }

    internal static bool JustRestored(Companion model) =>
        recovered.TryGetValue(model,out var stamp) && model.Current is {Paused:false} run && run.Key==stamp.Key && run.Elapsed-stamp.At<90000;
}
