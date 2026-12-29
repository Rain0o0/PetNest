using System.Runtime.CompilerServices;
using PetNest.Tides;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed class ReminderFields
    {
        public DateTimeOffset Suggested;
        public bool Editing;
        public bool NoDay;
        public bool InvalidDay;
        public bool NoTime;
    }

    static readonly ConditionalWeakTable<Window,ReminderFields> reminders=new();

    /// <summary>空表单可以跟随时钟。动笔后固定原先显示的时间，直到成功提交。</summary>
    public static DateTimeOffset AgendaSuggestion(DateTimeOffset proposed,Window host)
    {
        var draft=reminders.GetOrCreateValue(host);
        if(draft.Editing && !draft.NoDay && !draft.NoTime && !draft.InvalidDay &&
            Sunrise.Read<string>(host,"taskText").Length==0 && Sunrise.Read<string>(host,"taskTime").Length==0 &&
            !Sunrise.Read<DateTime?>(host,"taskDate").HasValue && !Sunrise.Read<bool>(host,"weekly"))
            draft.Editing=false;
        if(!draft.Editing) draft.Suggested=proposed;
        return draft.Suggested;
    }

    public static void AgendaSaved(Window host)=>reminders.Remove(host);

    public static string NormalizeAgendaTime(string value)=>Reminders.Normalize(value);

    static void FormatAgenda(Window host,StackPanel list,Companion pet)
    {
        var editor = list.Children.OfType<TextBox>().FirstOrDefault(x => x.MaxLength == 100);
        var date = Parts<DatePicker>(list).SingleOrDefault();
        if (editor == null || date?.Parent is not WrapPanel fields ||
            fields.Children.OfType<CheckBox>().FirstOrDefault() is not { } repeat ||
            fields.Children.OfType<TextBox>().FirstOrDefault() is not { } time) return;
        var draft=reminders.GetOrCreateValue(host);
        if (draft.NoDay && !Sunrise.Read<DateTime?>(host,"taskDate").HasValue) date.SelectedDate=null;
        else draft.NoDay=draft.InvalidDay=false;
        if (draft.NoTime && Sunrise.Read<string>(host,"taskTime").Length==0) time.Clear();
        else draft.NoTime=false;
        Name(editor, "提醒内容", "agenda.title");
        Name(date, "提醒日期", "agenda.date");
        Name(time, "提醒时间，24 小时制", "agenda.time");
        Name(repeat, "每周重复", "agenda.weekly");
        date.Language = XmlLanguage.GetLanguage("zh-CN");
        date.Width = 157;
        date.Height = time.Height = 37;
        time.Width = 76;
        time.TextAlignment = TextAlignment.Center;
        time.ToolTip = "24 小时制，例如 09:30";
        date.ToolTip = "可键入日期或从日历选取，最远五年。";
        if (!SystemParameters.HighContrast)
        {
            date.Style = Chrome.Get("IsleDate");
            repeat.Style = Chrome.Get("IsleWeekly");
        }
        date.ApplyTemplate();
        if (date.Template?.FindName("PART_TextBox", date) is DatePickerTextBox dateBox)
        {
            Name(dateBox, "提醒日期，可直接输入", "agenda.date.input");
            Chrome.EditBox(dateBox);
        }
        var header = list.Children.OfType<DockPanel>().SelectMany(Parts<TextBlock>).FirstOrDefault(t => t.Text.StartsWith("新增提醒"));
        if (header != null) { header.Text = "新增提醒"; Name(header, header.Text, "agenda.heading"); }
        var index = list.Children.IndexOf(editor);
        list.Children.RemoveAt(index);
        var field = new Grid { Margin = editor.Margin };
        editor.Margin = new Thickness();
        field.Children.Add(editor);
        var placeholder = Text("提醒内容", 14);
        placeholder.IsHitTestVisible = false;
        placeholder.Margin = new Thickness(12, 0, 0, 0);
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        field.Children.Add(placeholder);
        void Hint() => placeholder.Visibility = editor.Text.Length == 0 && !editor.IsKeyboardFocused ? Visibility.Visible : Visibility.Collapsed;
        editor.TextChanged += (_, _) => Hint();
        editor.GotKeyboardFocus += (_, _) => Hint();
        editor.LostKeyboardFocus += (_, _) => Hint();
        Hint();
        list.Children.Insert(index, field);
        var submit = fields.Children.OfType<Button>().Single();
        var preview = Text("", 12, "Hint", false, 2);
        Name(preview, "提醒时间预览", "agenda.preview");
        AutomationProperties.SetLiveSetting(preview, AutomationLiveSetting.Polite);
        var footer=(TextBlock)host.FindName("Tip");
        string? lastError=null;
        void Editing()
        {
            draft.Editing=true;
            if (lastError!=null && footer.Text==lastError)
            {
                footer.Text="";
                footer.SetResourceReference(TextBlock.ForegroundProperty,"Hint");
            }
            lastError=null;
        }
        editor.TextChanged+=(_,_)=>Editing();
        void TimeFeedback(bool submitted)
        {
            bool invalid = (submitted || time.Text.Length == time.MaxLength) &&
                !Reminders.Parse(time.Text,out _);
            time.Tag = invalid ? "agenda.bad.time" : "agenda.time";
            AutomationProperties.SetItemStatus(time, invalid ? "请输入 24 小时制时间，例如 09:30" : "");
            string message;
            bool warning = invalid || draft.InvalidDay;
            if (draft.InvalidDay) message = "日期无效，请重新输入或从日历选择。";
            else if (date.SelectedDate is not { } day) message = "请选择提醒日期。";
            else if (!Reminders.Parse(time.Text,out var when))
                message = "按 24 小时制填写时间，例如 09:30。";
            else
            {
                var moment = DateTime.SpecifyKind(day.Date + when.ToTimeSpan(), DateTimeKind.Unspecified);
                string week = "周" + "日一二三四五六"[(int)day.DayOfWeek];
                string summary = $"{moment:M 月 d 日}（{week}）{moment:HH:mm}";
                if (TimeZoneInfo.Local.IsInvalidTime(moment)) { message = "本地时区没有这个时刻，请换个时间。"; warning = true; }
                else if (Reminders.Invalid(new DateTimeOffset(moment,TimeZoneInfo.Local.GetUtcOffset(moment)),pet.Now))
                {
                    message = moment <= pet.Now.LocalDateTime ? "这个时间已过，请选择之后的日期或时间。" : "请选择五年以内的提醒时间。";
                    warning = true;
                }
                else message = repeat.IsChecked == true ? $"{moment:M 月 d 日 HH:mm} 首次提醒，之后每{week}同一时间提醒。" : $"提醒一次　{summary}";
            }
            AutomationProperties.SetItemStatus(date, draft.InvalidDay ? message : "");
            preview.Text = message;
            preview.SetResourceReference(TextBlock.ForegroundProperty, warning ? "Amber" : "Hint");
            AutomationProperties.SetName(preview, message);
        }
        date.SelectedDateChanged += (_, _) =>
        {
            Editing();
            draft.NoDay=!date.SelectedDate.HasValue;
            if (!draft.NoDay) draft.InvalidDay=false;
            TimeFeedback(false);
        };
        date.DateValidationError += (_, e) =>
        {
            e.ThrowException=false;
            Editing();
            draft.InvalidDay=draft.NoDay=true;
            date.SelectedDate=null;
            TimeFeedback(true);
        };
        repeat.Checked += (_, _) => { Editing(); TimeFeedback(false); };
        repeat.Unchecked += (_, _) => { Editing(); TimeFeedback(false); };
        time.TextChanged += (_, _) =>
        {
            Editing();
            draft.NoTime=time.Text.Length==0;
            TimeFeedback(false);
        };
        time.LostKeyboardFocus += (_, _) =>
        {
            if (Reminders.Parse(time.Text,out _)) time.Text=Reminders.Normalize(time.Text);
            TimeFeedback(true);
        };
        submit.Click += (_, _) =>
        {
            if (!list.IsAncestorOf(submit)) return;
            TimeFeedback(true);
            if (draft.InvalidDay || date.SelectedDate==null)
                footer.Text="请选择有效的提醒日期。";
            lastError=footer.Text;
        };
        TimeFeedback(false);
        fields.Children.Clear();
        date.Margin = time.Margin = repeat.Margin = submit.Margin = new Thickness();
        repeat.VerticalAlignment = submit.VerticalAlignment = VerticalAlignment.Center;
        var clock = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 7) };
        clock.Children.Add(date);
        time.Margin = new Thickness(8, 0, 0, 0);
        clock.Children.Add(time);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 7) };
        actions.Children.Add(repeat);
        submit.Margin = new Thickness(14, 0, 0, 0);
        submit.MinHeight = 36;
        actions.Children.Add(submit);
        fields.Children.Add(clock);
        fields.Children.Add(actions);
        var presets=new WrapPanel{Margin=new Thickness(0,1,0,1)};
        void Quick(string label,string id,Func<DateTimeOffset,DateTimeOffset> after)
        {
            var b=ResourceButton(host,list,label,"agenda."+id,()=>
            {
                var target=after(pet.Now.ToLocalTime()).ToLocalTime();
                Editing();
                draft.NoDay=draft.InvalidDay=draft.NoTime=false;
                date.SelectedDate=target.Date;
                time.Text=target.ToString("HH:mm");
                TimeFeedback(false);
            });
            Secondary(b);
            b.FontSize=12;
            b.MinHeight=28;
            b.Padding=new Thickness(9,3,9,3);
            b.ToolTip="填入日期和时间";
            Append(presets,b);
        }
        Quick("10 分钟后","ten",t=>t.AddMinutes(10));
        Quick("1 小时后","hour",t=>t.AddHours(1));
        Quick("明早 9 点","morning",t=>new DateTimeOffset(t.Date.AddDays(1).AddHours(9)));
        var shortcuts=new Pair(presets,preview,212,9){Margin=new Thickness(0,0,0,5)};
        list.Children.Insert(list.Children.IndexOf(fields) + 1,shortcuts);
        foreach (var card in list.Children.OfType<Border>())
        {
            if (card.Child is not DockPanel panel || panel.Children.Count != 2 ||
                panel.Children[0] is not StackPanel tools || tools.Orientation != Orientation.Horizontal ||
                panel.Children[1] is not StackPanel detail) continue;
            if (!tools.Children.OfType<Button>().Any(b => b.Content as string == "删除")) continue;
            var due = detail.Children.OfType<TextBlock>().LastOrDefault();
            if (due?.Text.Contains("已到期") == true) due.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
            var tray = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var buttons = tools.Children.OfType<Button>().ToArray();
            tools.Children.Clear();
            foreach (var button in buttons)
            {
                button.Style = Chrome.Get("HarborButton");
                if (button.Content as string == "完成本次")
                    button.ToolTip="下次仍按原定的星期和时间提醒。";
                if (button.Content as string == "删除")
                {
                    Secondary(button);
                    button.SetResourceReference(Control.ForegroundProperty, "Hint");
                }
                tray.Children.Add(button);
            }
            panel.Children.Clear();
            card.Child = new Pair(detail, tray, 170, 9);
        }
        FocusBoard(host,list,pet);
    }
}
