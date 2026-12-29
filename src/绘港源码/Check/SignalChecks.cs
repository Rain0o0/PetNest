using System.Windows;
using System.Windows.Controls;
using PetNest.Harbor;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void QuietSignals()
    {
        var events=new List<(Moment Kind,string Text)>();
        CompanionSignals.For(pet).Raised+=(kind,detail)=>events.Add((kind,detail));
        void End()
        {
            pet.SkipPreview(TimeSpan.FromMilliseconds(pet.Current!.Plan.Duration+100));
            pet.Pulse();
        }
        var a=pet.Book.Jobs["runner"];
        var b=pet.Book.Jobs["nursery"];
        pet.Start(a);pet.Enqueue(b);
        Require(events.Count==0,"queue is not a life notification");
        End();
        Require(pet.Current?.Plan.Id==b.Id && events is [(Moment.Finished,_)] &&
            events.Single().Text.Contains(a.Label),"auto-queue completion did not signal exactly once");
        End();
        Require(pet.Current==null && events.Count==2 && events[1].Text.Contains(b.Label),"plain completion duplicated or absent");
        pet.Start(a);pet.Enqueue(pet.Book.Jobs.Values.First(x=>x.Level>0));End();
        Require(pet.Current==null && pet.Queue.Count==1 && events.Count==3 && events[^1].Kind==Moment.Finished &&
            !events[^1].Text.Contains("暂缓"),"blocked queue mixed with settlement");
        pet.RemoveQueued(pet.Queue[0].Key);
        pet.Start(a);pet.Pause();pet.Stop(pet.Current!.Key);
        Require(events.Count==3,"partial work sent completion");
        pet.StartFocus();pet.SkipPreview(TimeSpan.FromMinutes(25.01));pet.Pulse();
        pet.StartFocus(true);pet.SkipPreview(TimeSpan.FromMinutes(5.01));pet.Pulse();
        pet.StartFocus();pet.StopFocus();
        Require(events.Count==5 && events[3].Kind==Moment.FocusEnded && events[4].Kind==Moment.RestEnded,"timer duplication");
        int wait=(pet.State.Satiety-19)/2;
        Require(wait>1,"hunger setup");
        pet.Care(wait-1);
        Require(events.Count==5,"early hunger");
        pet.Care(1);pet.Care(1);
        Require(events.Count==6 && events.Last().Kind==Moment.Hungry,"hunger must signal once on crossing");
        var prior=pet.Inbox();
        pet.MarkRead(prior.LastSeq);
        pet.MarkRead(prior.LastSeq);
        Require(events.Count==6 && pet.Unread==0,"read or repeat moved life state");
        using(var other=new Screen(System.IO.Path.Combine(folder,"second")))
        {
            other.pet.StartFocus(true);
            other.pet.SkipPreview(TimeSpan.FromMinutes(6));
            Require(events.Count==6 && other.pet.Unread==1,"signal crossed profiles");
        }
        Require(((TextBlock)avatar.FindName("Words")).Text=="" && !All<Border>(avatar).Any(b=>Id(b)=="pet.status" && b.IsVisible),"hidden window got a popup");
        CheckHidden();
        Console.WriteLine("PASS typed signals: finished=3 (queue / empty / blocked), early stop=0, focus=1, break=1, canceled=0, hunger crossing=1, repeated read=0, cross-profile=0");
    }
}
