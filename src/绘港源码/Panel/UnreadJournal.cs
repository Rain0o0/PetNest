using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    public static bool OwnsUnread(Window host) =>
        live.TryGetValue(host,out var panel) && !panel.fallback && panel.Get<string>("journalTab")=="unread";

    /// <summary>锁定打开这页时的最后一个事件；只更新这个位置及以前的手记。</summary>
    long LastJournalEvent()
    {
        using var command=MemoryDatabase(pet.Dialog).CreateCommand();
        command.CommandText="SELECT COALESCE(MAX(seq),0) FROM events";
        return Convert.ToInt64(command.ExecuteScalar());
    }

    void ShowUnread(Action recent)
    {
        var end=LastJournalEvent();
        var page=pet.Inbox();
        int shown=page.Recent.Count;
        if (page.Count==0)
        {
            hint.Text="查看活动结果、街坊来信和到期提醒。";
            Add(Paper(Entry("mail","没有未读手记","读过的内容仍在「全部手记」里。",
                Cmd("查看全部",recent,id:"notes.history"))));
            return;
        }
        bool multiple=page.Count>shown;
        hint.Text=multiple ? $"还有 {page.Count} 条未读，先显示最早的 {shown} 条。" : "按时间从早到晚排列。已读内容仍在「全部手记」中。";
        void Read(long seq)
        {
            pet.MarkRead(seq);
            Refresh();
        }
        var all=Cmd("全部已读",()=>Read(end),!multiple,"notes.all");
        AutomationProperties.SetHelpText(all,$"将这 {page.Count} 条手记标为已读");
        FrameworkElement choice=all;
        if(multiple)
        {
            var batch=Cmd("本页已读",()=>Read(page.LastSeq),true,"notes.page");
            AutomationProperties.SetHelpText(batch,$"只标记本页的 {shown} 条手记");
            choice=Flow(batch,all);
        }
        string When(long stamp)=>DateTimeOffset.FromUnixTimeMilliseconds(stamp).ToLocalTime().ToString("M 月 d 日");
        string first=When(page.Recent[0].Time), last=When(page.Recent[^1].Time);
        var heading=Text(first==last ? first : first+" — "+last,14,"Ink",true);
        var row=IconRow(null,heading,choice,130);
        row.Margin=new Thickness(2,0,0,9);
        Add(row);
        foreach(var item in page.Recent)
        {
            var when=DateTimeOffset.FromUnixTimeMilliseconds(item.Time).ToLocalTime();
            string date=when.ToString(first==last ? "HH:mm" : "M/d HH:mm");
            var detail=ReceiptDetails(item);
            string text=detail.Length==0 ? date : date+"   ·   "+detail;
            var amount=item.Delta==0 ? null : Text((item.Delta>0 ? "+" : "")+Rules.Money(item.Delta)+" 贝壳",14,item.Delta>0 ? "Mint" : "Amber",true);
            Add(Paper(Entry(null,ReceiptHeading(item),text,amount)));
        }
    }
}
