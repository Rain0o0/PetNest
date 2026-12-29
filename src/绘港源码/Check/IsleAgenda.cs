using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static T Part<T>(Control parent, string name) where T : FrameworkElement
        => parent.Template.FindName(name, parent) as T ?? throw new InvalidOperationException(parent.GetType().Name + ": no " + name);

    TextBox Box(string key) => All<TextBox>(body).Single(b => Id(b) == key);
    CheckBox ToggleBox(string key) => All<CheckBox>(body).Single(b => Id(b) == key);
    DatePicker ReminderDay => All<DatePicker>(body).Single(b => Id(b) == "agenda.date");

    void Flip(CheckBox input)
    {
        input.IsChecked = input.IsChecked != true;
        input.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, input));
        Arrange(916, 694);
    }

    static Color Solid(Brush brush) => (brush as SolidColorBrush)?.Color ?? throw new Exception("not solid: " + brush);

    void Scaled(FrameworkElement root, string name, double factor)
    {
        var dpi = 96 * factor;
        var shot = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * factor), (int)Math.Ceiling(root.ActualHeight * factor), dpi, dpi, PixelFormats.Pbgra32);
        shot.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(shot));
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(file);
        CheckHidden();
    }

    void InspectAgendaTheme(string phase)
    {
        int pairs = 0;
        double minimum = 99;
        void Check(Brush fg, Brush bg, string key)
        {
            Color ink = Solid(fg), face = Solid(bg);
            Require(face.A == 255 && ink.A == 255, "translucent " + key);
            double f = Luma(ink), b = Luma(face);
            double ratio = (Math.Max(f,b) + .05) / (Math.Min(f,b) + .05);
            Require(ratio >= 4.5, $"{phase} {key} {ink}/{face}: {ratio:0.00}");
            minimum = Math.Min(minimum, ratio);
            pairs++;
        }
        var date = ReminderDay;
        var title = Box("agenda.title");
        var time = Box("agenda.time");
        var week = ToggleBox("agenda.weekly");
        var tick = Part<System.Windows.Shapes.Path>(week, "tick");
        var field = Part<DatePickerTextBox>(date, "PART_TextBox");
        var face = Part<Border>(date, "frame");
        var canvas = (Brush)shell.FindResource("CanvasFill");
        var paper = (Brush)shell.FindResource("Paper");
        Require(Solid(face.Background) == Solid(paper) && Solid(field.Background).A == 0 &&
            Solid(paper).R < 128 == (phase == "dark"), phase + " unthemed date box");
        Require(date.SelectedDate != null && field.Text.Length >= 8 && field.ActualWidth >= 100, "date value clipped");
        Check(title.Foreground, title.Background, "reminder");
        Check(time.Foreground, time.Background, "time");
        Check(field.Foreground, face.Background, "date");
        Check(week.Foreground, canvas, "weekly");
        Check(Button("个人专注 · 25 分钟", true).Foreground, Button("个人专注 · 25 分钟", true).Background, "focus");
        Check(Button("休息 · 5 分钟", true).Foreground, Button("休息 · 5 分钟", true).Background, "rest");
        var hook = Part<Button>(date, "PART_Button");
        Require(hook.ActualWidth >= 30 && !hook.Focusable && hook.IsEnabled, "date selector target");
        Require(!week.IsChecked.GetValueOrDefault() && tick.Visibility != Visibility.Visible, "weekly initial");
        Flip(week);
        Require(week.IsChecked == true && tick.Visibility == Visibility.Visible, "weekly hidden check");
        Check(tick.Stroke, Part<Border>(week, "box").Background, "check mark");
        Picture("weekly-" + phase);
        Scaled(shell, "weekly-" + phase + "-125", 1.25);
        Flip(week);
        var popup = Part<Popup>(date, "PART_Popup");
        Require(!popup.IsOpen && popup.Placement == PlacementMode.Bottom, "unanchored popup");
        var cal = (Calendar)popup.Child;
        var beginDay = date.SelectedDate!.Value;
        Standalone(cal, phase + "-days", 286, 278);
        var item = All<CalendarItem>(cal).Single();
        var header = Part<Button>(item, "PART_HeaderButton");
        var days = Part<Grid>(item, "PART_MonthView");
        var months = Part<Grid>(item, "PART_YearView");
        var buttons = All<CalendarDayButton>(days).ToArray();
        Require(days.Visibility == Visibility.Visible && buttons.Length == 42 && buttons.Count(b => b.IsSelected) == 1 &&
            Solid(cal.Background) == Solid(paper), "calendar day grid " + phase);
        foreach (var b in buttons)
        {
            Require(b.ActualWidth >= 31 && b.ActualHeight >= 24, "undersized day");
            Check(b.Foreground, Solid(b.Background).A > 0 ? b.Background : paper, "day " + b.Content);
        }
        Check(header.Foreground, paper, "month header");
        var start = cal.DisplayDate;
        Click(Part<Button>(item, "PART_NextButton"));
        Require(cal.DisplayDate.Month == start.AddMonths(1).Month, "next month");
        Click(Part<Button>(item, "PART_PreviousButton"));
        Require(cal.DisplayDate.Month == start.Month && cal.DisplayDate.Year == start.Year, "previous month");
        foreach (var view in new[] { CalendarMode.Year, CalendarMode.Decade })
        {
            Click(header);
            Standalone(cal, phase + "-" + view, 286, 278);
            var options = All<CalendarButton>(months).ToArray();
            Require(cal.DisplayMode == view && days.Visibility == Visibility.Collapsed && months.Visibility == Visibility.Visible &&
                options.Length == 12 && options.All(b => b.ActualWidth >= 50 && b.ActualHeight >= 35), "broken " + view + " month=" + days.Visibility + " year=" + months.Visibility);
            foreach (var b in options) Check(b.Foreground, Solid(b.Background).A > 0 ? b.Background : paper, view + " " + b.Content);
        }
        foreach (var view in new[] { CalendarMode.Year, CalendarMode.Month })
        {
            var matches = All<CalendarButton>(months).Where(b => b.DataContext is DateTime d &&
                (view == CalendarMode.Year ? d.Year == beginDay.Year : d.Month == beginDay.Month)).ToArray();
            Require(matches.Length == 1, "ambiguous calendar cell " + view);
            Click(matches[0]); cal.UpdateLayout();
            Require(cal.DisplayMode == view, "calendar cannot return to " + view);
        }
        var choose = date.SelectedDate.Value.AddDays(1);
        var selectedCell = All<CalendarDayButton>(days).Single(b => b.DataContext is DateTime d && d.Date == choose.Date);
        Click(selectedCell);
        Arrange(916, 694);
        Require(date.SelectedDate == choose && date.Text == field.Text && selectedCell.IsSelected, "calendar selection did not reach date field");
        Standalone(cal, phase + "-selected", 286, 278);
        Scaled(cal, phase + "-selected-150", 1.5);
        date.SelectedDate = null;
        Arrange(916,694);
        var placeholder = Part<ContentControl>(field, "PART_Watermark");
        Require(placeholder.Visibility == Visibility.Visible && !string.IsNullOrWhiteSpace(placeholder.Content?.ToString()),
            "empty date prompt");
        Picture(phase + "-clear-date");
        date.Text = choose.ToString("yyyy/MM/dd");
        Arrange(916,694);
        Require(date.SelectedDate == choose && placeholder.Visibility != Visibility.Visible, "typed date mismatch");
        Console.WriteLine($"{phase} agenda: date {ColorOf(field.Foreground)}/{ColorOf(face.Background)}, weekly {ColorOf(week.Foreground)}; {pairs} text/tick pairs min {minimum:0.00}:1; 42 days, 12 months, 12 years, prev/next and selection OK");
    }

    internal void IsleAgenda()
    {
        Go(16);
        Picture("empty-light");
        Require(Content.Contains("错过的提醒也会留在这里") && All<Button>(body).Any(b=>b.Content?.ToString()=="记下待办") && !Content.Contains("任务标题仅存本机档案"), "empty reminder guidance");
        InspectAgendaTheme("light");
        Theme();
        InspectAgendaTheme("dark");
        string draft = "同步研发排期，复核语音模型的上下文窗口和推理延迟";
        Box("agenda.title").Text = draft;
        Hit("agenda.morning");
        Require(ReminderDay.SelectedDate==pet.Now.LocalDateTime.Date.AddDays(1) && Box("agenda.time").Text=="09:00","next morning");
        Hit("agenda.hour");
        Require(Box("agenda.time").Text==pet.Now.AddHours(1).LocalDateTime.ToString("HH:mm"),"hour quick set");
        Hit("agenda.ten");
        Require(pet.Tasks().Count==0 && Box("agenda.title").Text==draft && Box("agenda.time").Text==pet.Now.AddMinutes(10).LocalDateTime.ToString("HH:mm"),"ten minute quick set");
        Picture("quick-dark");
        var selected = pet.Now.AddMinutes(4).ToLocalTime();
        ReminderDay.SelectedDate = selected.Date;
        Box("agenda.time").Text = "29:98";
        Flip(ToggleBox("agenda.weekly"));
        Press("记下待办");
        Require(pet.Tasks().Count == 0 && Status.Contains("24 小时") && Box("agenda.title").Text == draft, "invalid time consumed draft");
        Require(Content.Contains("按 24 小时制填写") && AutomationProperties.GetItemStatus(Box("agenda.time")).Contains("24 小时") &&
            Solid(Part<Border>(Box("agenda.time"), "field").BorderBrush) == Solid((Brush)shell.FindResource("Amber")), "missing time feedback");
        Picture("bad-time-dark");
        Box("agenda.time").Text = selected.ToString("HH:mm");
        Require(AutomationProperties.GetItemStatus(Box("agenda.time")) == "", "stale time error");
        string weekday = "周" + "日一二三四五六"[(int)selected.DayOfWeek];
        Require(Content.Contains("之后每" + weekday) && Content.Contains(selected.ToString("HH:mm")), "weekly preview");
        string prev = UserState();
        Hit("note.agenda.repeat");
        Require(HarborPanel.GuideKey(panel, Key.Escape, ModifierKeys.None, false), "Esc weekly");
        Tap("guide.open"); Tap("guide.close");
        Theme(); Theme(); Refresh(); Arrange(916,694);
        Require(UserState() == prev && ReminderDay.SelectedDate == selected.Date && ToggleBox("agenda.weekly").IsChecked == true, "help or theme lost draft");
        Press("记下待办");
        Require(pet.Tasks().Single() is { Weekly: true, Group: "work" } saved && saved.Name == draft &&
            saved.When == selected.ToUnixTimeMilliseconds() && Box("agenda.title").Text == "", "weekly save " + Status);
        pet.SkipPreview(TimeSpan.FromMinutes(5)); pet.CollectDue(); Refresh();
        foreach (var (w,h) in new[] { (916,694), (688,540), (520,360), (360,218) })
        {
            Picture("due-dark-" + w, w,h);
            InspectSize("到期提醒",w,h,false);
            Require(Content.Contains("已到期") && HasCaption("稍后 10 分钟") && HasCaption("完成本次") && !HasCaption("下周"), "missing due actions");
        }
        Require(layoutProblems.Count == 0, string.Join(",",layoutProblems));
        Press("稍后 10 分钟"); Refresh();
        Require(pet.Tasks().Single().When == pet.Now.AddMinutes(10).ToUnixTimeMilliseconds(), "wrong snooze");
        Press("完成本次"); Refresh();
        Require(pet.Tasks().Single().When == selected.AddDays(7).ToUnixTimeMilliseconds(), "snooze shifted weekly anchor");
        Press("个人专注 · 25 分钟"); pet.SkipPreview(TimeSpan.FromMinutes(2)); Refresh();
        Press("暂停计时"); Refresh(); Picture("pause-dark");
        Require(pet.FocusTimer is { Paused:true, Elapsed:120000 }, "focus pause");
        Press("继续计时"); pet.SkipPreview(TimeSpan.FromMinutes(23)); Refresh();
        Require(pet.FocusTimer == null && pet.Tasks().Single().Weekly && !pet.Tasks().Single().Done, "focus changed task");
        Press("休息 · 5 分钟"); Refresh(); Picture("rest-dark"); pet.SkipPreview(TimeSpan.FromMinutes(5)); Refresh();
        Require(pet.FocusTimer == null, "break");
        Press("学习");
        var label = string.Concat(Enumerable.Repeat("回归测试：检查日期、计时、任务状态和撤销结果，确认输入内容能在窄窗口完整换行。", 3))[..100];
        Box("agenda.title").Text = label;
        ReminderDay.SelectedDate = pet.Now.ToLocalTime().Date.AddDays(1);
        Box("agenda.time").Text = "00:00";
        if (ToggleBox("agenda.weekly").IsChecked == true) Flip(ToggleBox("agenda.weekly"));
        Press("记下待办"); Refresh(); Arrange(916,694);
        Require(pet.Tasks().Single(t => !t.Weekly) is { Group: "study", Name.Length: 100, Done: false }, "non-recurring task");
        Press("完成"); Refresh(); Picture("complete-dark",688,960);
        Require(pet.Tasks().Count(t => t.Done) == 1 && HasCaption("撤销"), "task completion");
        InspectSize("长标题待办", 360,218,false);
        Press("撤销"); Refresh(); Arrange(916,694);
        Require(!pet.Tasks().Any(t => t.Done) && !pet.Recent().Any(r => (r.Title + r.Detail).Contains(label)) &&
            layoutProblems.Count == 0, "undo or task privacy " + string.Join(", ",layoutProblems));
        Console.WriteLine("agenda edges: decade → year → month; clear and type date; 100-character one-off study reminder at midnight, complete and undo, no diary leak");
        Console.WriteLine("agenda UI: invalid time rejected, draft survived explanation, guide, theme and redraw; save → due → +10 min → next week; pause/resume 25 min + break 5 min; 4 sizes, 125/150% off-screen renders");
        CheckHidden();
    }
}
