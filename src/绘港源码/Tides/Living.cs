using PetNest.Contracts;

namespace PetNest.Tides;

public static class Living
{
    public const int Hungry = 35;
    public const int Dinner = 35;
    public const int Interval = 120;
    public const string Pantry = "pantry";

    public static int Bonus(Plan plan, Wallet state)
    {
        if (plan.Kind != "job") return 0;
        int level = state.Skills.GetValueOrDefault(plan.Skill);
        return 2 * Math.Clamp(level - plan.Level, 0, 4) + Condition(plan, state);
    }

    public static int Condition(Plan p, Wallet state) =>
        p.Kind == "job" && state.Satiety >= 80 ? state.Mood >= 70 ? 2 : 1 : 0;

    public static int Portion(int distance, Good item, int current)
    {
        if (item.Use.Stat == "mood" && item.Use.Consume) return distance+100;
        if (current >= Hungry || item.Use.Stat != "satiety") return distance;
        int gain = item.Use.Delta;
        return current + gain >= 40 ? gain : 200 - gain;
    }

    public static int Cost(Plan p) => p.Kind is "job" or "lesson" or "subject" ? Math.Clamp((p.Minutes + 14) / 15, 1, 3) : 0;

    public static string Settlement(Plan p, Result result)
    {
        int cost = result.Passed ? Cost(p) : 0;
        return $"UPDATE pet SET energy=min(100,max(0,energy-$0)),satiety=max(0,satiety-{cost}) WHERE id=1";
    }

    public static int Wait(Receipt? prior, DateTimeOffset now)
    {
        if (prior == null) return 0;
        return Math.Max(0, (int)Math.Ceiling(Interval - (now.ToUnixTimeMilliseconds() - prior.Time) / 60000.0));
    }

    public static void ValidateMeal(Receipt? prior, DateTimeOffset now)
    {
        int minutes = Wait(prior, now);
        if (minutes > 0) throw new InvalidOperationException($"家常饭还需 {minutes} 分钟。可以先吃背包里的食物。");
    }

    public static void StartShift(ref Plan plan, ref string revision, Wallet state)
    {
        int bonus = Bonus(plan, state);
        if (bonus == 0) return;
        plan = plan with { Pay = checked(plan.Pay + bonus) };
        revision += ".tide." + bonus.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public static Suggestions Prioritize(Suggestions suggestions, Wallet state, Receipt? prior, DateTimeOffset now, Good? food)
    {
        var choices = suggestions.Choices.ToList();
        string? block = null;
        if (state.Satiety < Hungry)
        {
            int wait = Wait(prior, now);
            if (food != null)
            {
                choices.RemoveAll(w => w.Key == "use:" + food.Id);
                choices.Insert(0, new Wish("use:" + food.Id, "吃" + food.Name,
                    $"饱腹 {state.Satiety} → {Math.Min(100, state.Satiety + food.Use.Delta)}，用掉 1 份{food.Name}。", 120, null));
            }
            else if (wait == 0)
                choices.Insert(0, new Wish("use:" + Pantry, "吃家常饭", $"没有可用的食物。家常饭只补到 {Dinner}，两小时一次。", 120, null));
            else block = $"没有可用的食物，家常饭还需 {wait} 分钟。";
        }
        else if (state.Minor < 2000)
        {
            for (int i = 0; i < choices.Count; i++)
            {
                var wish = choices[i];
                if (wish.Plan is not { Kind: "job" } job || wish.Score is < 30 or >= 79) continue;
                int rate = job.Pay + Bonus(job, state);
                choices[i] = wish with
                {
                    Score = Math.Max(wish.Score, state.Minor < 1200 ? 72 : 53),
                    Reason = $"钱包里还不到 {(state.Minor < 1200 ? 12 : 20)} 贝壳。去做{job.Label}，{job.Minutes} 分钟一班，整班报酬 {rate} 贝壳。"
                };
            }
        }
        return new Suggestions(choices.Count == 0 ? block ?? suggestions.Block : null, choices.OrderByDescending(w => w.Score).Take(3).ToList());
    }
}
