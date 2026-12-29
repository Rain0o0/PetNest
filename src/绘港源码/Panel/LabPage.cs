using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    Seminar? seminar;
    int variant;
    string? selection;
    bool labHint;
    bool missedOnce;
    readonly Dictionary<string, int> variants = new();

    static FrameworkElement ApplicationExample(string key)
    {
        var example = Text(CourseNotes.ById[key].Application, 13, "Ink", false, 2);
        Name(example, example.Text, "concept." + key);
        return Stack(Text("应用示例", 13, "Mint", true, 7), example);
    }

    Seminar? Review(string? skip = null)
        => Labs.Catalog.FirstOrDefault(c => c.Key != skip && book.Tides.Revisit.Contains(c.Key));

    void OpenLab(Seminar study, bool change = false)
    {
        exercise = answer = selection = null;
        labHint = missedOnce = false;
        sum=null;
        seminar = study;
        variant = variants.GetValueOrDefault(study.Key);
        if (change) variant = (variant + 1) % 3;
        variants[study.Key] = variant;
        Go(1, "skill", study.Subject);
    }

    void SeminarPage(Seminar study)
    {
        if(sum!=null && sum.Card.Key==study.Key){Calculate(sum,study);return;}
        list.Children.Clear();
        var subject = pet.Book.Skills[study.Subject];
        title.Text = subject + "研习";
        hint.Text = "答错或看过提示的题会收入待复习。独立答对一次后移出。";
        var c = study.Variant(variant);
        bool solved = selection == c.Answer;
        var tab = new WrapPanel();
        var chapters=Labs.Catalog.Where(x=>x.Subject==study.Subject).OrderBy(x=>x.Lesson).ToArray();
        foreach (var part in chapters)
        {
            var prefix = book.Tides.Revisit.Contains(part.Key) ? "↺ " : book.Tides.Studies.Contains(part.Key) ? "✓ " : "";
            var b = Filter(prefix + part.Field, study == part, () => OpenLab(part), "lab.topic." + part.Key);
            b.ToolTip = part.Name + (prefix == "↺ " ? " · 待复习" : "");
            tab.Children.Add(b);
        }
        Add(tab);
        var back = Cmd("返回课程", () => { seminar = null; Refresh(false, "lab.open"); }, id: "lab.back");
        var retry = Cmd("换一道变式题", () => OpenLab(study, true), id: "lab.again");
        retry.ToolTip = "同一知识点的三道题轮换出现。";
        var tools = Flow(retry, back);
        Add(new Pair(Text(study.Name, 18, "Ink", true), tools, 185) { Margin = new Thickness(0, 4, 0, 10) });
        var brief = Stack(Text($"例 {variant + 1}　{study.Field}", 13, "Mint", true, 0, 3),
            Text(c.Scene, 14, "Ink"), Text(c.Question, 15, "Ink", true, 6));
        var figure = new StudySketch(study.Subject, study.Lesson, variant) { Width = 143, Height = 99, IsHitTestVisible = false };
        var card = Stack(new Pair(brief, figure, 234), Rule(8));
        var choices = c.Options(study.Seed(variant));
        for (int k = 0; k < choices.Length; k++)
        {
            string value = choices[k];
            string id = "lab.choice." + k;
            bool chosen = selection == value;
            var b = Cmd(value, () =>
            {
                if (selection == c.Answer) return;
                selection = value;
                if (value != c.Answer) missedOnce = true;
                book.Study(study.Key, value == c.Answer, !labHint && !missedOnce);
                Refresh(true, value == c.Answer ? "lab.next" : id);
            }, false, id);
            var tag = Text(chosen ? solved ? "✓" : "×" : ((char)('A' + k)).ToString(), 14, chosen && !solved ? "Amber" : "Mint", true);
            tag.Width = 30;
            var line = new DockPanel();
            var copy = Text(value, 14, chosen && !solved ? "Amber" : "Ink", chosen);
            line.Children.Add(tag);
            line.Children.Add(copy);
            b.Content = line;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.Margin = new Thickness(0, 0, 0, 5);
            b.Padding = new Thickness(13, 5, 13, 5);
            b.SetResourceReference(Control.BackgroundProperty, chosen ? solved ? "Frost" : "Sand" : "CanvasFill");
            if (chosen) b.SetResourceReference(Control.BorderBrushProperty, solved ? "Mint" : "Amber");
            if (solved) { b.IsHitTestVisible = false; b.Focusable = false; }
            Name(b, $"{(char)('A' + k)}，{value}" + (chosen ? solved ? "，正确" : "，答案有误" : ""), id);
            card.Children.Add(b);
        }
        if (solved)
        {
            var method = Text(c.Reason, 14, "Ink", false, 6, 5);
            AutomationProperties.SetLiveSetting(method, AutomationLiveSetting.Polite);
            card.Children.Add(Text("解题思路", 14, "Mint", true, 6));
            card.Children.Add(method);
            card.Children.Add(Text(c.Takeaway, 13, "Hint"));
            card.Children.Add(ApplicationExample(study.Key));
        }
        else if (missedOnce || labHint)
        {
            var clue = Text("提示：" + c.Clue, 14, missedOnce ? "Amber" : "Mint", false, 7, 3);
            AutomationProperties.SetLiveSetting(clue, AutomationLiveSetting.Polite);
            card.Children.Add(clue);
        }
        Add(Paper(card, 17));
        var controls = new WrapPanel();
        if (!solved && !labHint && !missedOnce)
            Append(controls, Cmd("查看提示", () => { labHint = true; Refresh(true, "lab.choice.0"); }, id: "lab.clue"));
        if (solved)
        {
            var next = chapters[(Array.IndexOf(chapters,study)+1)%chapters.Length];
            if (book.Tides.Revisit.Contains(study.Key))
                Append(controls, Cmd("独立重练", () => OpenLab(study, true), true, "lab.next"));
            else
                Append(controls, Cmd("下一题 · " + next.Field, () => OpenLab(next), true, "lab.next"));
        }
        if (Review(study.Key) is { } review)
            Append(controls, Cmd("待复习 · " + book.Tides.Revisit.Count, () => OpenLab(review, true), id: "lab.retry"));
        if(solved && Chalk.Problems(study.Subject,0).Any(p=>p.Key==study.Key))
            Append(controls,Cmd("动手算",()=>OpenCalculation(study.Subject,study.Key),id:"lab.calculate"));
        Append(controls, Cmd("练习簿", PracticeBook, id: "lab.book"));
        Add(new Pair(controls, Text($"已答对　{book.Tides.Studies.Count} / {Labs.Catalog.Count}", 13, "Mint", true), 225));
    }
}
