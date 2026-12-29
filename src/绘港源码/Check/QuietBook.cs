using System.IO;
using System.Windows;
using System.Windows.Controls;
using PetNest.Desktop;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void QuietBook()
    {
        int signals=0;
        var moments=new List<Moment>();
        CompanionSignals.For(pet).Raised+=(kind,_)=>moments.Add(kind);
        pet.Changed+=_=>signals++;
        void Note()
        {
            pet.StartFocus(rest:true);
            pet.SkipPreview(TimeSpan.FromMinutes(5.01));
            Require(pet.FocusTimer==null,"rest still active");
        }
        for(int i=0;i<45;i++) Note();
        Require(moments.Count==45 && moments.All(x=>x==Moment.RestEnded),"typed timer events");
        Require(pet.Unread==45 && pet.Inbox().Recent.Count==20,"unread fixture");
        var first=pet.Inbox();
        string[] Rows()
        {
            var ids=new List<string>();
            long cursor=long.MaxValue;
            while(cursor>0)
            {
                var log=pet.Browse("recent",cursor);
                ids.AddRange(log.Rows.Select(r=>r.Key));
                cursor=log.Next;
            }
            return ids.ToArray();
        }
        var ids=Rows();
        var original=pet.State.Minor;
        Go(4); Settle();
        Hit("journal.unread"); Settle();
        Require(Content.Contains("本页已读") || Has("notes.page"),"missing page");
        Require(Has("notes.all") && Has("notes.page") && pet.Unread==45,"missing controls");
        Picture("backlog"); Picture("backlog-narrow",670,530);
        foreach(var (w,h) in new[]{(670,530),(780,566),(916,694),(1280,780)})
        {
            Settle(w,h); InspectSize("unread-45",w,h,false);
        }
        var originalAll=Button("notes.all");
        int clean=signals;
        Hit("notes.page");
        Require(clean==signals,"journal action published a life event");
        Require(pet.Unread==25 && pet.Inbox().LastSeq>first.LastSeq && pet.Inbox().Recent.All(r=>first.Recent.All(k=>k.Key!=r.Key)),"watermark");
        Click(originalAll);
        Require(pet.Unread==25,"stale button acknowledged a new page");
        var current=Button("notes.all");
        Note();
        Require(pet.Unread==26,"missed late entry");
        clean=signals;
        Click(current); Settle();
        Require(pet.Unread==1 && Has("notes.all") && !Has("notes.page") && pet.Inbox().Recent.Single().Key==Rows()[0],"late entry lost");
        Picture("late");
        Hit("notes.all"); Settle();
        Require(pet.Unread==0 && Has("notes.history") && !Has("notes.all") && !Has("notes.page"),"read not reflected");
        Require(signals==clean,"read-all raised a life event");
        Require(Rows().Skip(1).SequenceEqual(ids) && pet.State.Minor==original && moments.Count==46,"read altered history, cash or life notifications");
        Hit("notes.history"); Settle();
        Require(HasCaption("更早的手记") && !Has("notes.all"),"archive unreachable");
        Press("更早的手记"); Settle();
        Require(Content.Contains("第 2 页"),"archive page number");
        Press("上一页"); Settle();
        Require(Content.Contains("第 1 页"),"archive navigation");
        Hit("journal.find");Settle();
        Require(Has("entries.next") && !Has("entries.back"),"archive search");
        var name=first.Recent[0].Title;
        Box("entries.query").Text=name;
        Hit("entries.submit");Settle();Picture("journal-filter");
        Require(Has("entries.next") && !Has("entries.back"),"term missing "+name);
        Hit("entries.next");Settle();Require(ReadLabel("entries.page").Text.Contains("第 2 页"),"search cursor");
        Hit("entries.next");Settle();Require(ReadLabel("entries.page").Text.Contains("6 条") && !Has("entries.next"),"search page tail");
        Hit("entries.back");Settle();Require(Has("entries.next"),"search back");
        Box("entries.query").Text="% _ '";Hit("entries.days.7");Settle();
        Require(!Has("entries.next") && Content.Contains("没找到符合条件"),"wildcard leak");
        Hit("entries.reset");Settle();Require(Has("entries.next") && Box("entries.query").Text=="","search reset");
        Hit("journal.recent"); Settle();
        Require(signals==clean && pet.State.Minor==original && pet.Unread==0,"search marked read / emitted");
        Hit("journal.unread"); Settle();
        Require(pet.Unread==0 && Has("notes.history"),"reopened empty inbox");
        Require(layoutProblems.Count==0,string.Join(" / ",layoutProblems.Take(4)));
        Console.WriteLine($"PASS inbox: 45 -> 25 -> +1 -> 1 -> 0, late arrival kept, stale click ignored; 46 receipts preserved over 2 pages; wallet unchanged, read-events=0, signals={signals} moments={moments.Count}, 4 sizes");
        CheckHidden();
    }
}
