using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace PetNest.Harbor;

internal sealed record ExamHistory(int Rounds = 0, int Best = 0, int Last = 0, int Points = 0, int Perfect = 0)
{
    public bool Valid() => Rounds is >= 0 and <= 1000000 && Best is >= 0 and <= 5 && Last >= 0 && Last <= Best &&
        Points >= Best && Points <= Rounds * Best && Perfect >= 0 && Perfect <= Rounds &&
        Perfect * 5 <= Points && (Best == 5) == (Perfect > 0);

    public ExamHistory Add(int points) => points < 0 || points > 5 || Rounds >= 1000000 ? this :
        new(Rounds + 1, Math.Max(points, Best), points, Points + points, Perfect + (points == 5 ? 1 : 0));
}

internal sealed record Question(Seminar Study, int Variant, int Seed)
{
    public Proof Task { get; } = Study.Variant(Variant);
    public string[] Options => Task.Options(Seed);
    public string? Answer { get; private set; }
    public bool Correct => Answer == Task.Answer;
    public bool Submit(string choice)
    {
        if (Answer != null || !Options.Contains(choice)) return false;
        Answer = choice;
        return true;
    }
}

internal sealed class Exam
{
    public Question[] Questions { get; }
    public int Position { get; private set; }
    public bool Saved { get; private set; }
    public bool Complete => Questions.All(x => x.Answer != null);
    public int Points => Questions.Count(x => x.Correct);
    public Question Item => Questions[Position];

    public Exam(TidePages pages, int day)
    {
        int round = pages.Exams.Rounds;
        var random = new Random(unchecked(day * 31 + round * 101));
        var pool = Labs.Catalog.OrderBy(x => pages.Revisit.Contains(x.Key) ? 0 : !pages.Studies.Contains(x.Key) ? 1 : 2)
            .ThenBy(x => pages.Attempts.GetValueOrDefault(x.Key))
            .ThenBy(_ => random.Next()).DistinctBy(x => x.Subject).Take(5);
        Questions = pool.Select(t =>
        {
            int version = (t.Seed(1) + pages.Attempts.GetValueOrDefault(t.Key)) % 3;
            return new Question(t, version, random.Next(100000));
        }).ToArray();
    }

    public void Next()
    {
        if (Item.Answer != null && Position + 1 < Questions.Length) Position++;
    }

    public bool Finish(TidePages pages)
    {
        if (Saved || !Complete) return false;
        Saved = true;
        foreach (var q in Questions)
        {
            pages.Attempts[q.Study.Key] = Math.Min(1000000, pages.Attempts.GetValueOrDefault(q.Study.Key) + 1);
            if (q.Correct)
            {
                pages.Revisit.Remove(q.Study.Key);
                pages.Studies.Add(q.Study.Key);
            }
            else pages.Revisit.Add(q.Study.Key);
        }
        pages.Exams = pages.Exams.Add(Points);
        return true;
    }
}

public sealed partial class HarborPanel
{
    Exam? exam;
    bool report;

    void ExamEntry()
    {
        var history = book.Tides.Exams;
        var caption = history.Rounds == 0 ? "五门学科各一题，优先复习错题。不限时。" :
            $"已完成 {history.Rounds} 轮　上次 {history.Last}/5　最好 {history.Best}/5　满分 {history.Perfect} 次";
        var more = exam is { Complete: false };
        if (more) caption = $"已答 {exam!.Questions.Count(x => x.Answer != null)} / 5 题　退出程序前可继续。";
        var begin = Cmd(more ? "继续自测" : exam?.Complete == true ? "查看成绩" : "五题自测", () =>
        {
            exam ??= new Exam(book.Tides, Day);
            journalView = "exam";
            report = exam.Complete;
            Refresh();
        }, true, "exam.start");
        Add(Paper(Entry("library", "混合自测", caption, begin), 14));
    }

    void ExamPage(Exam test)
    {
        title.Text = "五题自测";
        hint.Text = "每题只选一次。答完五题后更新练习簿，不消耗桌宠的时间或精力。";
        void Back()
        {
            journalView = "book";
            Refresh(false, "exam.start");
        }
        var back = Cmd("回练习簿", Back, id: "exam.back");
        if (report && test.Complete)
        {
            var history = book.Tides.Exams;
            var next = Cmd("再做五题", () => { exam = new Exam(book.Tides, Day); report = false; Refresh(); }, true, "exam.result");
            Add(Paper(Entry("check", $"答对 {test.Points} / 5 题",
                $"第 {history.Rounds} 轮　最好 {history.Best}/5　待复习 {book.Tides.Revisit.Count} 个知识点", Flow(back, next)), 16, "Frost"));
            foreach (var item in test.Questions.OrderBy(x => x.Correct))
            {
                var retry = Cmd(item.Correct ? "换道题" : "复习这题", () =>
                {
                    variants[item.Study.Key] = item.Variant;
                    OpenLab(item.Study, true);
                }, id: "exam.review." + item.Study.Key);
                var headed = Text((item.Correct ? "✓　" : "×　") + item.Study.Field + "　·　" + pet.Book.Skills[item.Study.Subject],
                    15, item.Correct ? "Mint" : "Amber", true);
                var row = Stack(new Pair(headed, retry, 186), Text(item.Task.Scene + " " + item.Task.Question, 13, "Ink", false, 3));
                if (!item.Correct) row.Children.Add(Text("你的选择：" + item.Answer, 13, "Amber", false, 4));
                row.Children.Add(Text("答案：" + item.Task.Answer + "　" + item.Task.Reason, 13, "Hint", false, 4));
                Add(Paper(row, 14));
            }
            return;
        }

        var q = test.Item;
        var task = q.Task;
        var info = $"{test.Position + 1} / 5　{pet.Book.Skills[q.Study.Subject]}　·　{q.Study.Field}";
        Add(new Pair(Text(info, 16, "Ink", true), back) { Margin = new Thickness(0, 2, 0, 8) });
        var progress = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Columns = 5, Margin = new Thickness(0, 0, -4, 12) };
        foreach (var part in test.Questions)
        {
            var segment = new Border { Height = 5, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 4, 0) };
            segment.SetResourceReference(Border.BackgroundProperty, part.Answer == null ? "Line" : part.Correct ? "Mint" : "Amber");
            progress.Children.Add(segment);
        }
        Name(progress, $"答对 {test.Points} 题，已答 {test.Questions.Count(x => x.Answer != null)} 题", "exam.progress");
        Add(progress);
        var text = Stack(Text(task.Scene, 14, "Ink"), Text(task.Question, 15, "Ink", true, 8));
        var art = new StudySketch(q.Study.Subject, q.Study.Lesson, q.Variant) { Width = 143, Height = 99, IsHitTestVisible = false };
        var card = Stack(new Pair(text, art, 234), Rule(8));
        if (q.Answer == null)
        {
            foreach (var (value, k) in q.Options.Select((v, i) => (v, i)))
            {
                string label = (char)('A' + k) + "　" + value;
                var choice = Cmd(label, () =>
                {
                    if (!q.Submit(value)) return;
                    book.Grade(test);
                    Refresh(false, "exam.next");
                }, id: "exam.choice." + k);
                choice.Content = Text(label, 14, "Ink");
                choice.HorizontalAlignment = HorizontalAlignment.Stretch;
                choice.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                choice.Margin = new Thickness(0, 2, 0, 5);
                choice.SetResourceReference(Control.BackgroundProperty, "CanvasFill");
                choice.SetResourceReference(Control.BorderBrushProperty, "Line");
                card.Children.Add(choice);
            }
        }
        else
        {
            var response = Text(q.Correct ? "✓　答对了：" + task.Answer : "×　你选了：" + q.Answer, 14, q.Correct ? "Mint" : "Amber", true);
            AutomationProperties.SetLiveSetting(response, AutomationLiveSetting.Polite);
            card.Children.Add(response);
            if (!q.Correct) card.Children.Add(Text("正确答案：" + task.Answer, 14, "Ink", true, 5));
            card.Children.Add(Text(task.Reason, 14, "Ink", false, 8));
            card.Children.Add(Text(task.Takeaway, 13, "Hint", false, 4, 13));
            card.Children.Add(Cmd(test.Complete ? "查看成绩" : "下一题", () =>
            {
                if (test.Complete) report = true;
                else test.Next();
                Refresh(false, report ? "exam.result" : "exam.choice.0");
            }, true, "exam.next"));
        }
        Add(Paper(card));
    }
}
