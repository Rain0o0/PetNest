using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Desktop;

namespace Harbor.Check;

internal sealed partial class Screen
{
    ScrollViewer Viewport => Find<ScrollViewer>("Viewer");
    static string ElementName(DependencyObject value) => AutomationProperties.GetName(value);
    string TitleNow => Find<TextBlock>("PageTitle").Text;
    Rect BoundsOf(FrameworkElement control) => control.TransformToAncestor(body).TransformBounds(new Rect(control.RenderSize));

    void SetOffset(double offset, int width = 916, int height = 694)
    {
        Arrange(width, height);
        Viewport.ScrollToVerticalOffset(Math.Max(0, offset));
        Arrange(width, height);
        Arrange(width, height);
    }

    internal void BridgeInspect()
    {
        for (int index = 0; index < 17; ++index)
        {
            Go(index);
            SetOffset(0);
            var rail = Find<ListBox>("Rail");
            Console.WriteLine($"#{index} {TitleNow} | {rail.SelectedIndex}={ElementName((DependencyObject)rail.SelectedItem)} | {string.Join(" ", All<Button>(Find<WrapPanel>("SubPages")).Select(Caption))} | {body.ActualWidth:F0}x{body.ActualHeight:F0} viewport {Viewport.ViewportHeight:F0}");
            foreach (var group in body.Children.OfType<FrameworkElement>())
            {
                string snippet(FrameworkElement item)
                {
                    string name = item switch
                    {
                        Button b => "[" + (Id(b).Length > 0 ? Id(b) + ":" : "") + Caption(b) + "]",
                        TextBlock t => t.Text.Trim().Split('\n')[0],
                        TextBox or ComboBox or CheckBox or Slider or PasswordBox or DatePicker => "<" + item.GetType().Name + ":" + ElementName(item) + ">",
                        _ => ""
                    };
                    if (item is TextBlock && name.Length > 20) name = name[..20];
                    return name;
                }
                var items = All<FrameworkElement>(group).Where(x => x.ActualHeight > 0 && x.Visibility == Visibility.Visible && x.TemplatedParent == null).Select(snippet).Where(x => x.Length > 0);
                Console.WriteLine($"{BoundsOf(group).Top,4:F0}+{group.ActualHeight,3:F0} {group.GetType().Name} {string.Join(" ", items)}");
            }
            Picture("top-" + index);
            if (Viewport.ScrollableHeight > 2)
            {
                SetOffset(Viewport.ScrollableHeight);
                Picture("foot-" + index);
            }
        }
    }

    internal void BridgeCompare()
    {
        prefs.Chat = prefs.Chat with { Provider = PetNest.Contracts.Backend.DeepSeek };
        Go(7);
        SetOffset(0);
        var fields = All<TextBox>(body).Where(x => x.MaxLength == 6).TakeLast(5).ToArray();
        Require(fields.Length == 5, "reply fields");
        var persona = All<TextBox>(body).Single(x => ElementName(x) == "角色设定");
        var saveReply = Button("保存回复设置", true);
        var savePersona = Buttons.SingleOrDefault(x => Caption(x) == "保存角色设定");
        double buttonGap = BoundsOf(saveReply).Top - fields.Max(x => BoundsOf(x).Bottom);
        var previous = prefs.Chat;
        var newMax = previous.MaxReply == 1024 ? 768 : 1024;
        fields[1].Text = newMax.ToString();
        persona.Text = "惯用短句，涉及数字要说明单位。";
        SetOffset(BoundsOf(fields[0]).Top - 90);
        Picture("reply-before-save");
        Press("保存回复设置");
        var chat = prefs.Chat;
        var draft = All<TextBox>(body).Single(x => ElementName(x) == "角色设定");
        Console.WriteLine($"REPLY controls={fields.Length} gap={buttonGap:F0} ownRoleSave={savePersona != null} max={previous.MaxReply}->{chat.MaxReply} changedRole={chat.Persona != previous.Persona} draftKept={draft.Text == persona.Text}");
        Require(chat.MaxReply == newMax, "reply not saved");
        SetOffset(Viewport.ScrollableHeight);
        Picture("role-after-save");
        if (savePersona != null) Press("保存角色设定");
        Console.WriteLine($"ROLE max={prefs.Chat.MaxReply} committed={prefs.Chat.Persona == persona.Text}");
        Go(0);
        Settle();
        Press("更多安排");
        Settle();
        var expanded = Button("去学堂", true);
        Console.WriteLine($"EXTRA inView={InView(expanded)} offset={Viewport.VerticalOffset:F0} targetY={BoundsOf(expanded).Y:F0}");
        Picture("activities");
        var explain = Buttons.Last(b => Caption(b) is "工作详情" or "小憩说明");
        SetOffset(BoundsOf(explain).Bottom - Viewport.ViewportHeight + 4);
        string before = Caption(explain);
        Click(explain); Settle();
        var note = All<TextBlock>(body).Single(t => t.Text == pet.Book.Rest.Detail + "。完成后：" + pet.Book.Rest.Outcome);
        Console.WriteLine($"NOTE button={before} inView={InView(note)} petsIdle={pet.Current == null}");
        Picture("activity-detail");
        Click(explain); Settle();
        Press("收起安排"); Settle();
        SetOffset(0);
        Press("活动设置"); Settle();
        Press("只看建议");
        Settle();
        Console.WriteLine($"TIME applyInView={InView(Button("应用时段", true))}");
        Picture("schedule-landing");
        SetOffset(BoundsOf(Button("应用时段", true)).Top - 190);
        Picture("schedule");
        Press("改为手动");
        Press("收起设置");
        Go(6);
        SetOffset(0);
        Picture("desktop-controls");
        Press("设置手势");
        Settle();
        Picture("gesture-controls");
        Click(All<Button>(Find<WrapPanel>("SubPages")).Single(b => Caption(b) == "外观与动作"));
        Settle();
        Console.WriteLine($"TAB actual={TitleNow} backToAppearance={HasCaption("设置手势")}");
        Go(10);
        Press("目标罐");
        SetOffset(0);
        Picture("goal-controls");
        Press("每月提醒");
        SetOffset(0);
        Picture("renew-controls");
        Go(11);
        string quote = "quote." + pet.Town.Stocks.First().Company.Id;
        if (Has(quote)) Hit(quote); else Press("查看与交易");
        SetOffset(0);
        Picture("trade-controls");
        Go(1);
        Press("自定义课题");
        SetOffset(0);
        Picture("subject-controls");
        Go(9);
        Settle();
        SetOffset(BoundsOf(Button("保存备份", true)).Top - 170);
        Picture("backup-controls");
        Go(8);
        SetOffset(0);
        Picture("chat-controls");
        if (Has("input.expand")) Hit("input.expand");
        Press("免按住");
        Settle();
        SetOffset(BoundsOf(Button("保存听写参数", true)).Top - 180);
        Picture("dictation-controls");
        Go(16);
        SetOffset(0);
        Picture("agenda-controls");
        Theme();
        Go(7);
        Settle();
        ConnectLocal();
        SetOffset(0);
        Picture("provider-dark");
        Tap("guide.open");
        var target = All<Button>(shell).First(x => x.CommandTarget is Button b && Caption(b) == "保存回复设置");
        var action = (Button)target.CommandTarget;
        Click(target);
        Settle();
        Console.WriteLine($"GUIDE visible={InView(action)} target=保存回复设置");
        Picture("locator-dark");
        SetOffset(double.MaxValue, 690, 540);
        Picture("role-dark", 690, 540);
        CheckHidden();
    }
}
