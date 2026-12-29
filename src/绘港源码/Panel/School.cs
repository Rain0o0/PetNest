using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string? exercise;
    string? answer;
    string workFilter = "open";
    string jobOrder = "level", jobSkill="";
    bool jobSubjects;
    int wageGoal;
    long wageBasis;

    static string IconFor(string skill) => skill switch
    {
        "garden" => "green", "code" or "words" => "library", "cook" => "kitchen",
        "map" => "ferry", "music" => "sound", "craft" => "boat", "nature" => "shell",
        "money" => "mail", "astro" => "star", "art" => "tower", _ => "camera"
    };

    void OpenExercise(Plan plan)
    {
        seminar = null;
        exercise = plan.Id;
        answer = null;
        if (plan.Kind == "lesson") Go(1, "skill", plan.Skill); else Go(2);
    }

    void JobDetails(string id)
    {
        workFilter = "all";
        jobSkill="";jobSubjects=false;
        OpenExercise(pet.Book.Jobs[id]);
    }

    void Classroom()
    {
        string skill = Get<string>("skill");
        if (seminar != null && skill == seminar.Subject) { SeminarPage(seminar); return; }
        seminar = null;
        if (skill == "subject") return;
        if (exercise != null && pet.Book.Courses.TryGetValue(exercise, out var chosen) && chosen.Skill == skill)
        {
            ExercisePage(chosen);
            return;
        }
        var native = list.Children.Cast<UIElement>().ToArray();
        int index = Array.FindIndex(native, c => c is WrapPanel filters && filters.Children.Count == pet.Book.Skills.Count + 1);
        if (index < 0) return;
        var cards = pet.Book.Courses.Values.Where(c => c.Skill == skill).OrderBy(c => c.Level).ToArray();
        int current = pet.State.Skills.GetValueOrDefault(skill);
        list.Children.Clear();
        int before = index;
        if (index > 0 && native[index - 1] is Border recommendation &&
            Parts<Button>(recommendation).Any(b => b.Content as string == "看这门课")) before--;
        foreach (var row in native.Take(before)) Add(row);
        Add(native[index]);
        var subject = pet.Book.Skills[skill];
        hint.Text = "上课提升桌宠技能。单独答题不消耗精力。";
        var next = cards.FirstOrDefault(x => x.Level == current + 1);
        var prompt = pet.Recommendation();
        var tally = cards.Count(c => book.Data.Practice.Contains(c.Id));
        var advanced = Labs.Catalog.Where(x => x.Subject == skill).ToList();
        var topic = advanced.FirstOrDefault(x => book.Tides.Revisit.Contains(x.Key)) ??
            advanced.FirstOrDefault(x => !book.Tides.Studies.Contains(x.Key)) ?? advanced[0];
        int complete = advanced.Count(x => book.Tides.Studies.Contains(x.Key));
        var lab = Cmd($"进阶研习  {complete}/{advanced.Count}", () => OpenLab(topic), true, "lab.open");
        lab.ToolTip = $"本次研习：{topic.Field}。每个知识点提供 3 道变式题。";
        var math=Cmd("动手算",()=>OpenCalculation(skill),id:"chalk.open");
        math.ToolTip="按题目给出的数据自行计算。换题时数字会变化。";
        var info = new Pair(Text($"{subject}　已修 {current} / {cards.Length} 课", 16, "Ink", true),
            Flow(Text($"练习 {tally}/{cards.Length}", 13, "Mint", true), math, lab))
            { Margin = new Thickness(0, 4, 0, 9) };
        Add(info);
        var lessons = new StackPanel();
        foreach (var plan in cards)
        {
            bool done = book.Data.Practice.Contains(plan.Id);
            string unlocks = Unlocks(plan);
            var topicNote = CourseNotes.ById[plan.Id];
            var read = Cmd(done ? "查看解析" : "随堂练习", () => OpenExercise(plan), id: "exercise." + plan.Id);
            read.ToolTip = $"第 {plan.Level} 课 · {topicNote.Title}，{(done ? "查看答案与应用示例" : "练习后查看解析")}";
            AutomationProperties.SetName(read, read.Content + "：" + topicNote.Title);
            var buttons = Flow(read, Start(plan));
            var heading = Text(topicNote.Title, 15, "Ink", true);
            Name(heading, topicNote.Title, "lesson.title." + plan.Id);
            heading.ToolTip = plan.Label;
            string reward = unlocks.Length == 0 ? "" : (plan.Level <= current ? "　已解锁：" : "　解锁：") + unlocks;
            var detail = Stack(heading, Text(topicNote.Objective, 13, "Hint", false, 2),
                Text($"{plan.Minutes} 分钟　精力 −{plan.Energy}　饱腹 −{PetNest.Tides.Living.Cost(plan)}" + reward + (plan.Level > current ? Gain(plan) : ""),
                    12, plan == next ? "Mint" : "Hint", false, 2));
            var number = Text(plan.Level <= current ? "✓" : $"{plan.Level:00}", 16, plan == next || plan.Level <= current ? "Mint" : "Hint", true);
            number.Width = 38;
            number.VerticalAlignment = VerticalAlignment.Top;
            AutomationProperties.SetName(number, $"第 {plan.Level} 课" + (plan.Level <= current ? "，已完成" : ""));
            var content = new DockPanel { Children = { number, detail } };
            if (lessons.Children.Count > 0) lessons.Children.Add(Rule(8));
            lessons.Children.Add(new Pair(content, buttons, 226, 10));
        }
        Add(Paper(lessons, 16));
        if (prompt != null && prompt.Plan.Skill != skill && before == 0 && CourseNotes.ById.TryGetValue(prompt.Plan.Id, out var suggestion))
        {
            var choose = Cmd($"查看{pet.Book.Skills[prompt.Plan.Skill]}课程", () => Go(1, "skill", prompt.Plan.Skill), id: "suggest");
            choose.ToolTip = prompt.Reason;
            Add(new Pair(Text($"推荐选修　{suggestion.Title}", 13), choose));
        }
    }

    string Unlocks(Plan lesson)
    {
        var jobs = pet.Book.Jobs.Values.Where(x => x.Skill == lesson.Skill && x.Level == lesson.Level).Select(x => x.Label);
        var items = pet.Book.Recipes.Values.Where(x => x.Skill == lesson.Skill && x.Level == lesson.Level).Select(x => pet.Book.Stock[x.Id].Name);
        return string.Join("、", jobs.Concat(items));
    }

    Button Start(Plan plan)
    {
        var caption = plan.Kind == "job" ? "上班" : pet.State.Skills.GetValueOrDefault(plan.Skill) >= plan.Level ? "复习" : "上课";
        var b = start(plan, caption);
        if (!b.IsEnabled && plan.Kind == "lesson" && plan.Level > 1 && b.Content is string reason && reason.StartsWith("先达到"))
            b.Content = $"先学第 {plan.Level - 1} 课";
        if (plan.Id == pet.Current?.Plan.Id && plan.Kind == pet.Current.Plan.Kind && b.IsEnabled)
            b.Content = plan.Kind == "job" ? "再排一班" : "排队复习";
        Name(b, $"{b.Content}，{plan.Label}", "start." + plan.Id);
        if (!b.IsEnabled) ToolTipService.SetShowOnDisabled(b, true);
        return b;
    }

    // 逐班估算，切换小镇日时重置全薪额度，预留金额不超过目标罐余量。
    internal static int ShiftsToWallet(long gap,Plan job,int bonus,int share,long toReserve,int worked,DateTimeOffset now,int offset)
        =>PlanPay(gap,job,bonus,share,toReserve,worked,now,offset).Shifts;

    internal static (int Shifts,long Cash,long Saved) PlanPay(long gap,Plan job,int bonus,int share,long toReserve,int worked,DateTimeOffset now,int offset,
        int condition=0,int fullness=0)
    {
        int count=0;
        long cash=0,saved=0;
        while(gap>0)
        {
            int day=Exchange.Day(now,offset);
            now=now.AddMinutes(job.Minutes);
            if(Exchange.Day(now,offset)!=day) worked=0;
            int shiftExtra=fullness>=80?bonus:bonus-condition;
            long gross=EstimateWage(job,shiftExtra,worked);
            fullness-=PetNest.Tides.Living.Cost(job);
            long reserved=Math.Min(toReserve,gross*Math.Clamp(share,0,50)/100);
            if(gross<=reserved) throw new InvalidOperationException("该岗位没有可用收入。");
            toReserve-=reserved;
            cash+=gross-reserved;
            saved+=reserved;
            gap-=gross-reserved;
            worked+=job.Minutes;
            count++;
        }
        return (count,cash,saved);
    }

    void Work()
    {
        if (routes.GetOrCreateValue(host).ShortShifts)
        {
            workFilter = "open";
            jobOrder = "time";
            jobSkill="";jobSubjects=false;
            exercise = null;
        }
        if (exercise != null && pet.Book.Jobs.TryGetValue(exercise, out var selected))
        {
            ExercisePage(selected);
            return;
        }
        list.Children.Clear();
        var state = pet.State;
        var shift=Rations.Pay(pet,Sunrise.Daily(host));
        int offset=pet.Town.Offset;
        var now=pet.Now;
        int DayMinutes(Plan job)=>Exchange.Day(now.AddMinutes(job.Minutes),offset)==shift.Day?shift.Minutes:0;
        decimal Pay(Plan job)=>EstimateWage(job,PetNest.Tides.Living.Bonus(job,state),DayMinutes(job))/100m;
        decimal Rate(Plan job) => jobOrder switch
        {
            "rate" => Pay(job) * 60m / Math.Max(1, job.Minutes),
            "energy" => Pay(job) / (decimal)Math.Max(1, job.Energy),
            "time" => -job.Minutes,
            _ => -job.Level
        };
        var jobs = pet.Book.Jobs.Values.OrderBy(job => Rules.Block(job, state) != null)
            .ThenByDescending(Rate).ThenBy(job => job.Level).ToArray();
        bool Qualified(Plan job) => pet.State.Skills.GetValueOrDefault(job.Skill) >= job.Level;
        int unlocked = jobs.Count(Qualified);
        string bonus=shift.Premium>0?$"，加成 {Rules.Money(shift.Premium)}":"";
        hint.Text = $"已解锁 {unlocked}/{jobs.Length}　·　今日底薪 {Rules.Money(shift.Base)} 贝壳{bonus}。试做不计薪。";
        if(shift.Minutes>=140) hint.Text+=shift.Minutes>=180?"今天已满 3 小时，之后半薪。":$"今天还剩 {180-shift.Minutes} 分钟全薪。";
        var tabs = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        foreach (var (id, text) in new[] { ("open", "已解锁"), ("all", "全部岗位"), ("locked", "待解锁"), ("done", "做过的") })
            tabs.Children.Add(Filter(text, workFilter == id, () => { workFilter = id; Refresh(); }, "jobs." + id));
        Add(Band(tabs, "岗位筛选"));
        var sort = new WrapPanel();
        sort.Children.Add(Text("优先看", 13, "Hint", true, 0, 6));
        foreach (var (id, text) in new[] { ("level", "低门槛"), ("time", "短班"), ("rate", "每小时收入"), ("energy", "每点精力收入") })
            sort.Children.Add(Filter(text, jobOrder == id, () => { jobOrder = id; Refresh(false, "job.sort." + id); }, "job.sort." + id));
        var calculate = Cmd(wageGoal == 0 ? "算班次" : "收起试算", () => { wageGoal = wageGoal == 0 ? 20 : 0; wageBasis=state.Minor>=2000?state.Minor:0; Refresh(false, "job.target"); }, id: "job.target");
        var fields=Filter((jobSkill==""?"按学科":pet.Book.Skills[jobSkill])+(jobSubjects?" ▴":" ▾"),jobSkill!="" || jobSubjects,
            ()=>{jobSubjects=!jobSubjects; Refresh(false,"job.fields");},"job.fields");
        Add(new Pair(sort, Flow(fields,calculate), 248) { Margin = new Thickness(0, 1, 0, 7) });
        if(jobSubjects)
        {
            var bar=Flow();
            foreach(var key in pet.Book.Skills.Keys.Prepend(""))
            {
                var text=key==""?"全部":pet.Book.Skills[key];
                bar.Children.Add(Filter(text,key==jobSkill,()=>
                {
                    jobSkill=key;jobSubjects=false;
                    if(key!="" && workFilter=="done" && !jobs.Any(j=>j.Skill==key&&pet.Completed(j))) workFilter="all";
                    Refresh(false,"job.fields");
                },"job.subject."+(key==""?"all":key)));
            }
            Add(bar);
        }
        long targetMinor=wageGoal*100L+wageBasis;
        long gap = wageGoal==0?0:Math.Max(0,targetMinor - state.Minor);
        var account = wageGoal > 0 && pet.Modules.MoneyEnabled ? pet.Town : null;
        long toReserve = account == null ? 0 : Math.Max(0, account.Target - account.Reserved);
        int share = toReserve > 0 ? account!.Share : 0;
        if (wageGoal != 0)
        {
            var aims = new WrapPanel();
            foreach (int target in new[] { 9, 12, 18, 20, 30, 50 })
                aims.Children.Add(Filter(target + " 贝壳", target == wageGoal, () => { wageGoal = target; Refresh(true, "job.goal." + target); }, "job.goal." + target));
            var basis=Flow(Filter("钱包总额",wageBasis==0,()=>{wageBasis=0;Refresh(true,"job.total");},"job.total"));
            if(state.Minor>0 || wageBasis!=0)
                Append(basis,Filter("另赚一笔",wageBasis!=0,()=>{wageBasis=state.Minor;Refresh(true,"job.extra");},"job.extra"));
            var deficit = gap == 0 ? "已经够了" : $"还差 {Rules.Money(gap)} 贝壳";
            string split = share == 0 ? "" : $"每班先存 {share}% 到目标罐，再存 {Rules.Money(toReserve)} 贝壳就满。";
            var headline=Text($"钱包目标 {Rules.Money(targetMinor)} 贝壳　{deficit}",14,"Ink",true);
            Name(headline,headline.Text,"job.headline");
            Add(Paper(Stack(new Pair(headline,basis,154),aims,
                Text(split + "按连续上班估算，计入半薪和班次的饱腹消耗，不计休息与进食。",12)),14,"Frost"));
        }
        var group = new StackPanel();
        foreach (var job in jobs.Where(j=>jobSkill=="" || j.Skill==jobSkill).Where(job => workFilter switch
        {
            "open" => Qualified(job), "locked" => !Qualified(job), "done" => pet.Completed(job), _ => true
        }))
        {
            string needed = job.Level == 0 ? "无需经验" : $"{pet.Book.Skills[job.Skill]} {job.Level} 级";
            string titleText = $"{job.Label}　{Wage(job,DayMinutes(job))}";
            var tryWork = Cmd(book.Data.Practice.Contains(job.Id) ? "看解答" : "试做", () => OpenExercise(job), id: "exercise." + job.Id);
            var action = Qualified(job) ? Start(job) : Cmd("学" + pet.Book.Skills[job.Skill], () => Go(1, "skill", job.Skill), id: "job.study." + job.Id);
            Name(tryWork, (book.Data.Practice.Contains(job.Id) ? "看解答：" : "试做：") + job.Label, "exercise." + job.Id);
            if (!Qualified(job))
            {
                string skill = pet.Book.Skills[job.Skill];
                int level = state.Skills.GetValueOrDefault(job.Skill);
                needed = $"{skill} {level}/{job.Level} 级";
                action.ToolTip = $"还差 {job.Level - level} 级。去学堂查看{skill}课程，不会自动上课。";
            }
            var facts = Text($"{needed}　{job.Minutes} 分钟　精力 −{job.Energy}　饱腹 −{PetNest.Tides.Living.Cost(job)}", 12, Qualified(job) ? "Hint" : "Amber", false, 2);
            var details = Stack(Text(titleText, 15, "Ink", true));
            details.Children.Add(Text(string.Join("  →  ", job.Stages), 13, "Hint", false, 3));
            details.Children.Add(facts);
            if (jobOrder is "rate" or "energy")
            {
                var value = Text($"{Rate(job):0.##} 贝壳 / " + (jobOrder == "rate" ? "小时" : "点精力"), 13, "Mint", true, 4);
                Name(value, value.Text, "job.rate." + job.Id);
                details.Children.Add(value);
            }
            if (gap > 0 && Qualified(job))
            {
                var (shifts,net,reserved) = PlanPay(gap,job,PetNest.Tides.Living.Bonus(job,state),share,toReserve,shift.Minutes,now,offset,
                    PetNest.Tides.Living.Condition(job,state),state.Satiety);
                string held=reserved>0?$"　存入 {Rules.Money(reserved)}":"";
                var plan = Text($"还需 {shifts} 班　共 {Duration(shifts * job.Minutes)}　精力 −{shifts * job.Energy}　到手 {Rules.Money(net)} 贝壳"+held+
                    (shifts * job.Energy > state.Energy ? "　需休息" : ""), 13, "Mint", true, 3);
                Name(plan, plan.Text, "job.count." + job.Id);
                details.Children.Add(plan);
            }
            if (group.Children.Count > 0) group.Children.Add(Rule());
            group.Children.Add(IconRow(IconFor(job.Skill), details, Flow(tryWork, action), 239));
        }
        if(group.Children.Count==0 && jobSkill!="")
            group.Children.Add(Entry("library","当前筛选下没有"+pet.Book.Skills[jobSkill]+"岗位","",
                Cmd("查看本学科全部岗位",()=>{workFilter="all";Refresh();},id:"job.subject.more")));
        else if (group.Children.Count == 0)
            group.Children.Add(Entry("library", workFilter == "done" ? "还没上过完整的一班" : "岗位都解锁了",
                workFilter == "done" ? "车站递送只用十分钟，不需要先上课。" : "每个岗位还可以试做一道题。",
                Cmd("看已解锁的岗位", () => { workFilter = "open"; Refresh(); })));
        Add(Paper(group, 18));
    }

    void ExercisePage(Plan plan)
    {
        bool school = plan.Kind == "lesson";
        bool solved = book.Data.Practice.Contains(plan.Id);
        var quiz = Practice.Cases[plan.Id];
        bool right = answer == quiz.Answer;
        bool shown = right || solved && answer == null;
        list.Children.Clear();
        hint.Text = school ? "答题记入练习簿。桌宠上课后才提升技能。" : "试做不消耗精力。选「上班」并完成班次才有工资。";
        void Close()
        {
            exercise = answer = null;
            Refresh(false, "exercise." + plan.Id);
        }
        var back = Cmd(school ? "返回课程" : "返回岗位", Close, id: "exercise.back");
        var controls = Flow(back, Start(plan));
        string condition = school ? $"{pet.Book.Skills[plan.Skill]}  ·  第 {plan.Level} 课"
            : Wage(plan) + "　" + (plan.Level == 0 ? "无需经验" : $"{pet.Book.Skills[plan.Skill]} {plan.Level} 级");
        var lesson = school ? CourseNotes.ById[plan.Id] : null;
        Add(new Pair(Stack(Text(lesson?.Title ?? plan.Label, 19, "Ink", true),
            Text($"{condition}　{plan.Minutes} 分钟　精力 −{plan.Energy}　饱腹 −{PetNest.Tides.Living.Cost(plan)}", 13, "Hint", false, 2)), controls, 236)
            { Margin = new Thickness(0, 4, 0, 13) });
        string fragment = lesson?.Objective ?? PetNest.Tides.PierWork.Names.GetValueOrDefault(plan.Id)?.Tip ?? fieldNote(plan).Replace("｜", "\n延伸阅读：");
        string extra = school ? Unlocks(plan) : string.Join("  →  ", plan.Stages);
        var prompt = Text(quiz.Scene, 16, "Ink", true, 0, 12);
        var choices = new WrapPanel();
        foreach (var choice in quiz.Choices(plan.Id))
        {
            var b = Cmd(choice, () =>
            {
                answer = choice;
                if (choice == quiz.Answer) book.Answer(plan.Id);
                Refresh(true, choice == quiz.Answer ? "practice.again" : "choice." + choice);
            }, shown && choice == quiz.Answer, "choice." + choice);
            b.Margin = new Thickness(0, 0, 7, 7);
            if (answer == choice && !right)
            {
                b.SetResourceReference(Control.BackgroundProperty, "Sand");
                b.SetResourceReference(Control.ForegroundProperty, "Amber");
            }
            if (shown)
            {
                b.IsHitTestVisible = false;
                b.Focusable = false;
                if (choice == quiz.Answer) b.Content = "✓  " + choice;
            }
            choices.Children.Add(b);
        }
        var hands = Stack(IconRow(IconFor(plan.Skill), Text(school ? "随堂练习" : "岗位试做", 14, "Mint", true)),
            Rule(9), prompt, choices);
        if (shown)
        {
            var response = Text(quiz.Result, 14, "Mint", false, 6, 4);
            AutomationProperties.SetLiveSetting(response, AutomationLiveSetting.Polite);
            hands.Children.Add(response);
            var again = Cmd("重新作答", () =>
            {
                answer = "";
                Refresh(true, "choice." + quiz.Choices(plan.Id)[0]);
            }, id: "practice.again");
            var actions = Flow(again, Cmd("练习簿", PracticeBook, id: "practice.book"));
            if (school && Labs.ByKey.TryGetValue(plan.Id, out var deeper))
                Append(actions, Cmd("进阶：" + deeper.Field, () => OpenLab(deeper), id: "lab.extend"));
            actions.Margin = new Thickness(0, 7, 0, 0);
            hands.Children.Add(actions);
            if (school && pet.State.Skills.GetValueOrDefault(plan.Skill) >= plan.Level && extra != "")
            {
                foreach (var j in pet.Book.Jobs.Values.Where(j => j.Level == plan.Level && j.Skill == plan.Skill))
                    Append(actions, Cmd("看" + j.Label, () => JobDetails(j.Id)));
                foreach (var r in pet.Book.Recipes.Values.Where(r => r.Level == plan.Level && r.Skill == plan.Skill))
                    Append(actions, Cmd("做" + pet.Book.Stock[r.Id].Name, () => RecipePage(r.Id)));
            }
        }
        else if (!string.IsNullOrEmpty(answer))
        {
            var clue = Text("提示：" + quiz.Clue, 14, "Amber", false, 5);
            AutomationProperties.SetLiveSetting(clue, AutomationLiveSetting.Polite);
            hands.Children.Add(clue);
        }
        Add(Paper(hands, 19));
        var note = Stack(Text(school ? "学习目标" : "交班单", 14, "Ink", true),
            Text(school ? fragment : $"交班记录：{plan.Outcome}。", 13, "Hint", false, 5));
        if (shown && lesson != null) note.Children.Add(ApplicationExample(plan.Id));
        if (extra != "") note.Children.Add(Text((school ? "完成课程后解锁：" : "操作顺序：") + extra, 13, "Mint", false, 5));
        if (!school && plan.Level > pet.State.Skills.GetValueOrDefault(plan.Skill))
        {
            var learn = Cmd("去学" + pet.Book.Skills[plan.Skill], () => { exercise = null; Go(1, "skill", plan.Skill); });
            learn.HorizontalAlignment = HorizontalAlignment.Left;
            learn.Margin = new Thickness(0, 10, 0, 0);
            note.Children.Add(learn);
        }
        Add(Paper(note));
    }
}
