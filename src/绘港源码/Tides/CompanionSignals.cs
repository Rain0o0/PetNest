using System.Runtime.CompilerServices;
using PetNest.Contracts;

namespace PetNest.Tides;

public enum Moment { Finished, Hungry, FocusEnded, RestEnded }

/// <summary>只发布有独立生命周期的事件，不把界面状态文字当成对话。</summary>
public sealed class CompanionSignals
{
    static readonly ConditionalWeakTable<object,CompanionSignals> channels = new();
    public static CompanionSignals For(object owner) => channels.GetOrCreateValue(owner);
    public event Action<Moment,string>? Raised;

    static void Emit(object owner, Moment kind, string detail = "")
    {
        if (channels.TryGetValue(owner,out var channel)) channel.Raised?.Invoke(kind,detail);
    }

    public static void Activity(object owner,bool completed,string receipt)
    {
        if (completed) Emit(owner,Moment.Finished,receipt);
    }

    public static void Timer(object owner,Personal timer,bool canceled)
    {
        if (!canceled) Emit(owner,timer.Break ? Moment.RestEnded : Moment.FocusEnded);
    }

    public static void Hunger(object owner) => Emit(owner,Moment.Hungry);
}
