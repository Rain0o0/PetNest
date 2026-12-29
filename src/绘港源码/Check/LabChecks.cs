using System.Windows;
using System.Windows.Controls;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void FieldSchool()
    {
        int attempts = 0;
        void Pick(Seminar topic, int n, bool right)
        {
            var row = topic.Variant(n);
            var labels = row.Options(topic.Seed(n));
            Require(Content.Contains(row.Scene) && Content.Contains(row.Question), "missing case " + topic.Key + "/" + n);
            Require(labels.Length == 3 && labels.Distinct().Count() == 3, "choices " + topic.Key + "/" + n);
            int id = Array.IndexOf(labels, right ? row.Answer : row.Other);
            Require(Content.Contains(labels[id]), "choice not present " + topic.Key);
            Hit("lab.choice." + id);
            Require(right ? Content.Contains(row.Reason) && Content.Contains(row.Takeaway) : Content.Contains(row.Clue) && !Content.Contains(row.Reason),
                "feedback " + topic.Key + "/" + n + " " + Status);
            var extension = CourseNotes.ById[topic.Key].Application;
            Require(Content.Contains(extension) == right, "misplaced concept " + topic.Key);
            attempts++;
        }
        Require(Labs.ByKey.Count == 96 && pet.Book.Courses.Keys.ToHashSet().SetEquals(Labs.ByKey.Keys), "not all courses");
        Require(CourseNotes.ById.Keys.ToHashSet().SetEquals(Labs.ByKey.Keys) &&
            CourseNotes.ById.Values.Select(x => x.Title).Distinct().Count() == 96 &&
            CourseNotes.ById.Values.Select(x => x.Objective).Distinct().Count() == 96 &&
            CourseNotes.ById.Values.Select(x => x.Application).Distinct().Count() == 96, "lesson note coverage");
        var prompts = new HashSet<string>();
        foreach (var entry in Labs.Catalog)
        for (int n = 0; n < 3; n++)
        {
            var v = entry.Variant(n);
            Require(v.Options(entry.Seed(n)).Distinct().Count() == 3, "duplicate answer " + entry.Key + "/" + n);
            Require(prompts.Add(v.Scene + v.Question), "duplicate example " + entry.Key + "/" + n);
            Require(v.Reason.Length >= 24 && v.Takeaway.Length >= 18, "short reasoning " + entry.Key);
        }
        foreach (var skill in pet.Book.Skills.Keys)
        {
            Field("skill", skill);
            Go(1);
            Arrange(916,694);
            foreach (var plan in pet.Book.Courses.Values.Where(p => p.Skill == skill))
            {
                var note = CourseNotes.ById[plan.Id];
                Require(ReadLabel("lesson.title." + plan.Id).Text == note.Title && Content.Contains(note.Objective), "missing objective " + plan.Id);
            }
            if (skill == "garden") Picture("garden-classes");
            Hit("lab.open");
            foreach (var entry in Labs.Catalog.Where(x => x.Subject == skill))
            {
                Hit("lab.topic." + entry.Key);
                if (entry.Key == "garden.1") Picture("seedlings");
                if (entry.Key == "code.3") Picture("double-entry");
                Pick(entry, 0, false);
                if (entry.Key == "garden.1") Picture("seedlings-hint");
                Pick(entry, 0, true);
                if (entry.Key == "code.3")
                {
                    Theme(); Picture("retries-dark",916,842); Theme();
                    Require(ReadLabel("concept.code.3").Text.Contains("幂等键"), "AI retry example");
                }
                if (entry.Key == "photo.3")
                {
                    Theme();
                    Picture("photo-solved");
                    Picture("photo-narrow", 520, 360);
                    Theme();
                }
                Require(Has("lab.next"), "no retry");
                if (entry.Key == "code.1")
                {
                    Hit("lab.book");
                    Require(Has("lab.review"), "no revisit");
                    Picture("lab-review");
                    Hit("lab.review");
                }
                else Hit("lab.next");
                Pick(entry, 1, true);
                Hit("lab.again");
                Pick(entry, 2, true);
                if (entry.Key == "nature.4") Picture("catalogue");
            }
            Hit("lab.back");
            Require(Button("lab.open").Content.ToString()!.EndsWith("8/8"), $"progress {skill}");
        }
        Go(4);
        Hit("journal.book");
        Require(!Has("lab.review") && Button("quiz.lab").Content.ToString()!.Contains("96 / 96"), "progress");
        Hit("practice.garden.2");
        Hit("choice." + Practice.Cases["garden.2"].Answer);
        Hit("lab.extend");
        Require(Content.Contains(Labs.ByKey["garden.2"].Name), "extension link");
        Hit("lab.clue");
        Require(Content.Contains(Labs.ByKey["garden.2"].Variant(2).Clue), "free hint");
        Require(pet.State.Skills.Count == 0 && pet.State.Minor == 0 && pet.Current == null && pet.State.Energy == 80, "paid grants");
        Console.WriteLine("applications: 96 unique lesson objectives and 96 worked examples; 288 correct results include the matching example, 96 incorrect attempts withhold it");
        Console.WriteLine($"12 skills / 96 advanced cases / {prompts.Count} unique example prompts / {attempts} UI answers: clue → explanation → clean retry; no free skill, wage or cost");
        CheckHidden();
    }
}
