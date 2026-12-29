using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using PetNest.Tides;
using PetNest.Domain;
using Plan = PetNest.Contracts.Plan;

namespace PetNest.Harbor;

internal static class PetFrame
{
    internal static readonly DependencyProperty Source = DependencyProperty.RegisterAttached(
        "Source", typeof(ImageSource), typeof(PetFrame),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    internal static ImageSource? Read(FrameworkElement owner) => owner.GetValue(Source) as ImageSource;
}

public sealed partial class HarborPanel
{
    const string Needs = @"饱腹(?:度)?(?: *[0-9]+)?|饿了|家常饭";
    const string People = @"秋弦|小麦(?!粉)|(?<!海|山)岬|禾(?!苗|本科)|(?<!涟)漪|砚(?!台)";
    static readonly Regex Details = new($@"(?<need>{Needs})|(?<people>{People})|(?<stamp>「(?![^「」\r\n]{{0,15}}(?:{Needs}|{People}))[^「」\r\n]{{2,16}}」)", RegexOptions.CultureInvariant);

    void Follow(FrameworkElement frame)
    {
        if (Get<Window>("avatar").FindName("Sprite") is Image sprite)
            BindingOperations.SetBinding(frame, PetFrame.Source, new Binding(nameof(Image.Source)) { Source = sprite, Mode = BindingMode.OneWay });
    }

    internal static void Highlight(TextBlock label, bool hungry, bool onScene = false)
    {
        string line = label.Text;
        if (AutomationProperties.GetAutomationId(label).StartsWith("hero.") || string.IsNullOrEmpty(line) || line.Length > 2500 || BindingOperations.IsDataBound(label, TextBlock.TextProperty)
            || label.Inlines.Count > 1 || !onScene && label.Foreground is SolidColorBrush { Color: { R: > 248, G: > 248, B: > 248 } }) return;
        int written = 0;
        foreach (Match match in Details.Matches(line))
        {
            bool alert = match.Groups["need"].Success;
            if (alert && !hungry || !alert && onScene || match.Groups["stamp"].Success && !line.Contains('。')) continue;
            if (written == 0) label.Inlines.Clear();
            if (match.Index > written) label.Inlines.Add(new Run(line[written..match.Index]));
            var word = new Run(match.Value) { FontWeight = FontWeights.Bold };
            if (onScene) word.Foreground = Drawing.B("#FFDA90");
            else if (alert) word.SetResourceReference(TextElement.ForegroundProperty, "Amber");
            else if (match.Groups["people"].Success)
                word.SetResourceReference(TextElement.ForegroundProperty, "TideName");
            else word.SetResourceReference(TextElement.ForegroundProperty, "Mint");
            label.Inlines.Add(word);
            written = match.Index + match.Length;
        }
        if (written > 0 && written < line.Length) label.Inlines.Add(new Run(line[written..]));
    }

    static void Warm(Button b)
    {
        b.SetResourceReference(Control.ForegroundProperty, "Amber");
        b.SetResourceReference(Control.BackgroundProperty, "Sand");
        b.FontWeight = FontWeights.SemiBold;
    }

    Button Meal(string id)
    {
        int wait = Sunrise.Wait(pet);
        var b = Cmd(wait == 0 ? "家常饭 · 免费" : $"家常饭 · {Sunrise.ReadyAt(pet):HH:mm}", () =>
        {
            if (pet.Trip != null || pet.State.Satiety >= Living.Hungry || Sunrise.Wait(pet) > 0) { Refresh(true); return; }
            int before = pet.State.Satiety;
            pet.Tend("meal");
            string line = $"吃了家常饭，饱腹 {before} → {pet.State.Satiety}。两小时后可再领。";
            replyUntil = pet.Now.AddMinutes(3);
            if (id == "meal.room") roomReply = line;
            else patReply = line;
            Refresh(true);
            Notify(line);
        }, id: id);
        b.FontWeight = FontWeights.SemiBold;
        b.Background = Drawing.B("#FFCA75");
        b.Foreground = Drawing.B("#522F12");
        b.IsEnabled = wait == 0;
        if (wait != 0)
        {
            b.SetResourceReference(Control.BackgroundProperty, "Frost");
            b.SetResourceReference(Control.ForegroundProperty, "Hint");
            int currentGeneration = generation;
            var timer = new DispatcherTimer(DispatcherPriority.Background);
            void Arm()
            {
                timer.Stop();
                if (currentGeneration != generation || !b.IsVisible) return;
                double left = (Sunrise.ReadyAt(pet) - pet.Now).TotalSeconds;
                if (left <= 0) { Refresh(true); return; }
                timer.Interval = TimeSpan.FromSeconds(Math.Max(1, left / (previewMode ? 60 : 1)));
                timer.Start();
            }
            timer.Tick += (_,_) => Arm();
            b.IsVisibleChanged += (_,_) => Arm();
        }
        ToolTipService.SetShowOnDisabled(b, true);
        b.ToolTip = wait == 0 ? $"只补到 {Living.Dinner}，每两小时一份。不会消耗贝壳或背包食物。"
            : $"{Sunrise.ReadyAt(pet):HH:mm:ss} 可以再领。可以先吃背包里的食物。";
        return b;
    }

    // 工资以结算时所在的小镇日为准，只有超出前 180 分钟的部分按半薪计。
    internal static long EstimateWage(Plan job,int bonus,int worked)
    {
        int full=Math.Clamp(180-worked,0,job.Minutes);
        return 100L*(job.Pay+bonus)*(job.Minutes+full)/(2*job.Minutes);
    }

    int WorkedAtEnd(Plan job)
    {
        int offset=pet.Town.Offset;
        var pay=Rations.Pay(pet,Sunrise.Daily(host));
        return Exchange.Day(pet.Now.AddMinutes(job.Minutes),offset)==pay.Day?pay.Minutes:0;
    }

    string Wage(Plan job,int? minutes=null)
    {
        int worked=minutes??WorkedAtEnd(job);
        int bonus = Living.Bonus(job, pet.State);
        int fit = Living.Condition(job, pet.State);
        string detail = worked>=180?"半薪":worked+job.Minutes>180?$"后 {worked+job.Minutes-180} 分钟半薪":
            string.Join("，", new[] { bonus > fit ? $"技能 +{bonus-fit}" : "", fit > 0 ? $"状态 +{fit}" : "" }.Where(x=>x.Length>0));
        return $"{Rules.Money(EstimateWage(job,bonus,worked))} 贝壳" + (detail.Length == 0 ? "" : $"（{detail}）");
    }

    string Gain(Plan lesson)
    {
        var plan = pet.Book.Jobs.Values.Where(j => j.Skill == lesson.Skill && j.Level < lesson.Level && lesson.Level-j.Level<=4)
            .OrderByDescending(j => j.Level).ThenBy(j => j.Minutes).FirstOrDefault();
        if (plan == null) return "";
        int wage = plan.Pay + 2 * Math.Min(4, lesson.Level - plan.Level);
        return $"　学完后，{plan.Label}全薪 {wage} 贝壳/班";
    }
}
