using System.IO;
using System.Windows.Controls;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void ContinuityChecks()
    {
        Go(0); Salary();
        ExtraFields();
        SaveStats();
    }

    void ExtraFields()
    {
        Go(1);
        Press("自定义课题"); Press("填入示例");
        int xp = pet.State.Skills.Values.Sum();
        Require(All<TextBox>(body).Count(t => t.Text.Length > 0) == 5 && pet.Subjects().Count == 0, "example");
        ReadPage("课题示例", true);
        Press("登记课题");
        var subject = pet.Subjects().Single();
        Require(subject.Completed == 0 && !subject.Confirmed && subject.Minutes == 10, "registered");
        var actual=PetNest.Domain.DailyLife.Session(subject);
        var old=actual with {Outcome=actual.Outcome+"没有读取资料，计时不代表学会"};
        var validate=typeof(PetNest.Infrastructure.Store).GetMethod("ValidateSubject",Private)!;
        validate.Invoke(save,[actual]);
        validate.Invoke(save,[old]);
        foreach(var invalid in new[]{old with {Outcome="旧内容"},old with {Minutes=11},actual with {Stages=["A","B","C"]}})
        {
            try {validate.Invoke(save,[invalid]);throw new InvalidOperationException("bad subject accepted");}
            catch(System.Reflection.TargetInvocationException ex) when(ex.InnerException is InvalidDataException){}
        }
        Refused(() => pet.ConfirmGoal(subject.Id), "unearned confirmation");
        Press("开始练习"); Finish();
        ReadPage("课题待验收");
        Require(pet.Subjects().Single().Completed == 1, "subject time");
        Require(pet.Last("subject",subject.Id) is {} entry && !entry.Detail.Contains("计时不代表学会"),"subject receipt");
        pet.ConfirmGoal(subject.Id); Refresh();
        Require(!pet.Last("subject",subject.Id)!.Detail.Contains("仅为用户"),"goal receipt");
        Refused(() => pet.ConfirmGoal(subject.Id), "confirmed twice");
        Require(pet.Subjects().Single().Confirmed && pet.State.Skills.Values.Sum() == xp, "subject skill");
        ReadPage("课题已达标");
        Console.WriteLine("topics: 5 example fields → 1 registration → 10 min → confirmed, 2 invalid confirmations refused, 0 skill added");
        Go(9);
        var extensions = Path.Combine(AppContext.BaseDirectory, "extensions");
        Require(!Directory.Exists(extensions) || !Directory.EnumerateFileSystemEntries(extensions).Any(), "isolate extension directory");
        External(); Press("管理扩展");
        ReadPage("扩展工坊", true);
        Require(Has("note.data.permission"), "package guide");
        Press("返回外部资源");
        Console.WriteLine("extensions: empty local shelf, open → permission help → return, no extensions installed or executed");
        if (pet.Free("lamp") == 0) pet.Pay(pet.Basket("lamp", 1));
        pet.NameLamp("南风");
        Field("shop", "bag"); Go(3); ReadPage("背包有摆件");
        Field("shop", "room"); Go(3);
        ReadPage("小屋摆件");
        var lamp = pet.Room.Items.GetValueOrDefault("lamp");
        Require(lamp == "lamp", "missing lamp");
        pet.RememberRoom("日光书桌");
        var layout = pet.Layouts().Single();
        Hit("room.lamp"); Hit("room.hide");
        Require(!pet.Room.Items.ContainsKey("lamp"), "lamp not removed");
        pet.Furnish(layout); Refresh();
        Require(pet.Room.Items.GetValueOrDefault("lamp") == lamp && pet.Free("lamp") == 1, "reused layout");
        ReadPage("已存方案");
        pet.ForgetRoom(layout);
        Require(pet.Layouts().Count == 0 && pet.Room.Items.GetValueOrDefault("lamp") == lamp && pet.Free("lamp") == 1, "forget layout");
        Console.WriteLine("room layout: save → lamp off → apply → forget, 1 item kept");
        if (pet.Free("boat") == 0) pet.Pay(pet.Basket("boat", 1));
        const string message = "把码头的风带回来";
        Field("shop", "exhibit"); Go(3);
        Arrange(916, 694);
        var text = All<TextBox>(body).Single(b => b.MaxLength == 60);
        text.Text = message;
        ReadPage("纸船便笺", true);
        Require(text.Text == message && pet.Boat() == null, "draft boat");
        pet.FloatBoat(message); Refresh();
        Require(pet.Free("boat") == 0 && pet.Boat() is { Reply: null, Text: message }, "boat launch");
        Refused(() => pet.FloatBoat("重复寄出"), "boat repeat");
        ReadPage("等待纸船");
        Field("journeyTab", "plan"); Field("tier", "near"); Go(12);
        Hit("route.pier"); Hit("ticket.go"); Refresh();
        Require(pet.Trip != null, "boat trip start: " + Status);
        pet.Recall(); Refresh();
        Require(pet.Trip is { Recalled: true }, "no recall");
        ReadPage("召回途中");
        pet.SkipPreview(TimeSpan.FromMinutes(6)); Refresh();
        Require(pet.Trip == null && pet.Boat()?.Reply == null, "recalled credited");
        Hit("route.pier"); Hit("ticket.go"); Refresh();
        Require(pet.Trip != null, "full boat trip: " + Status);
        Press("快进至到家"); Refresh();
        Require(pet.Boat()?.Reply is { Length: > 0 } && !pet.Recent().Any(r => (r.Title + r.Detail).Contains(message)), "missing or exposed boat reply");
        Field("shop", "exhibit"); Go(3); ReadPage("纸船回信", true);
        Console.WriteLine("boat: 1 consumed, duplicate blocked, recalled trip 0 replies, complete trip 1 reply, local note absent from receipts");
    }
}
