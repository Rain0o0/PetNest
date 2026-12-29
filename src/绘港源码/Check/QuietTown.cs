using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    /// <summary>核对目录中的原始名称、居民任务、实际按钮以及写入后的回信。</summary>
    internal void QuietTown()
    {
        int states=0;
        void Layout(string key)
        {
            foreach(var (w,h) in new[]{(916,694),(670,530),(488,620),(1280,850)})
            {
                Settle(w,h);
                InspectSize(key,w,h,false);
            }
            states++;
            Settle();
        }
        Require(pet.Book.Jobs["audit"].Outcome.Contains("账面差额") && pet.Book.Courses["music.3"].Outcome.Contains("用弓长度"),
            "course and shift outcomes: "+pet.Book.Jobs["audit"].Outcome+" | "+pet.Book.Courses["music.3"].Outcome);
        var actor=pet.Book.People["library"];
        Require(actor.Steps[0].Label.Contains(pet.Book.Jobs["archive"].Label) && actor.Steps[2].Label.Contains("捡回书签的读者"),
            "job/story mismatch");
        Go(14);
        Hit("area.neighbours");
        foreach(var person in Letters.Street)
        {
            Hit("story."+person.Id);
            var steps=pet.Book.People[person.Id].Steps;
            Require(steps.All(step=>Content.Contains(step.Label)) && !Content.Contains("不联网") &&
                Content.Contains("送礼前")==steps.Any(step=>step.Test=="gift"),"story mismatch "+person.Id);
            Layout("town-"+person.Id);
            Hit("story.back");
        }
        Go(0);
        pet.Start(pet.Book.Courses["code.1"]);Finish();
        pet.Start(pet.Book.Jobs["archive"]);Finish();
        long before=pet.State.Minor;
        Go(14);
        if(!Has("story.library")) Hit("area.neighbours");
        Hit("story.library");
        Press("答应帮忙");
        foreach(var step in new[]{("可以回话","告诉砚"),("可以核对","核对工单"),("可以寄信","寄出感谢信")})
        {
            Refresh();Settle();
            Require(Content.Contains(step.Item1) && Caption(Button("story.advance"))==step.Item2,"story step: "+step);
            Require(!Status.Contains(" · 依据 "), "internal ID in progress status");
            if(step.Item2=="寄出感谢信") Picture("send");
            Layout("town-"+step.Item2);
            Hit("story.advance");
        }
        Refresh();Settle();
        Require(Content.Contains(actor.Letter) && !Has("story.advance") && pet.State.Minor==before,"letter not delivered");
        Layout("town-letter");
        Picture("letter");
        Hit("story.back");
        Require(Caption(Button("story.library"))=="读回信","reopen letter");
        Hit("story.library");
        Require(Content.Contains(actor.Letter) && !Has("story.advance"),"repeat read");
        var originals=pet.Recent().Where(x=>x.Category=="quest").ToArray();
        var proof=originals.Where(x=>x.Detail.Contains(" · 依据 ")).ToArray();
        Require(proof.Length==2 && proof.All(r=>!HarborPanel.ReceiptDetails(r).Contains("依据")),"receipt ID projection");
        var legacy=proof[0] with {Detail="寄出一封本地致谢信（不联网） · 收到「读书角回顾册」"};
        var personal=legacy with {Category="note"};
        Require(HarborPanel.ReceiptDetails(legacy)=="给捡回书签的读者寄封感谢信 · 收到「读书角回顾册」" &&
            HarborPanel.ReceiptDetails(personal)==legacy.Detail,"legacy record scope");
        Go(4);
        foreach(var tab in new[]{"unread","recent","travel"})
        {
            Hit("journal."+tab);
            Require(!Content.Contains(" · 依据 ") && Content.Contains("A03"),"journal source in "+tab);
            if(tab=="unread")
                Require(pet.Unread==2 && pet.Inbox().Recent.Select(r=>r.Category).SequenceEqual(new[]{"lesson","job"}) &&
                    !Content.Contains("读书角回顾册"),"self-directed quest became unread");
            else Require(Content.Contains("读书角回顾册") && Content.Contains("给捡回书签的读者寄封感谢信"),"quest missing in "+tab);
            Layout("story-"+tab);
            if(tab=="travel") Picture("journal");
        }
        Require(pet.Recent().Where(x=>x.Category=="quest").SequenceEqual(originals),"read changed source facts");
        Require(states==13 && layoutProblems.Count==0,string.Join(" / ",layoutProblems.Take(4)));
        Console.WriteLine("PASS town: residents=6, gift hint=2, library=3 steps + reread, wallet unchanged; proof hidden in both views, raw=2; 13 states x 4 sizes");
        CheckHidden();
    }
}
