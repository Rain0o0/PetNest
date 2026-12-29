using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed partial class Guide
    {
        Sheet Adapt(Sheet sheet, int page, Companion pet, bool settings)
        {
            if (settings) return sheet;
            if (page == 0 && pet.Modules.Life && !Field<bool>("planningPage") && !Field<bool>("moreActivities"))
            {
                if (pet.Trip != null)
                    return new("查看旅行进度，等待来信或提前召回。",
                        [S("选「看行程」查看停靠站、来信和返程时间。", "看行程"),
                         S("正常返程后再安排照料或工作。提前召回不退票。")]);
                if (pet.Current != null || pet.Queue.Count > 0)
                    return Activity(pet);
            }
            if (page is 1 or 2 && pet.Current != null && Has("start."))
                return sheet with {
                    Steps = [sheet.Steps[0], S("选「排在后面」加入队列；不会打断当前活动。", "#start.")]
                };
            if (page == 1 && Field<string>("skill") == "subject" && Find("开始练习") != null)
                return sheet with { Purpose = "管理个人课题，记录计时练习和达标情况。",
                    Steps = [S("在已登记的课题旁选「开始练习」。", "开始练习"),
                        Find("标记达标") != null ? S("达到完成标准后，点「标记达标」。", "标记达标") :
                        S("需要新课题时，填写五项内容并登记。", "$field")] };
            if (page == 3 && Has("shopping.return"))
                return new("按备料清单补齐材料。",
                    [S("查看预填数量，按需修改，核对报价。", "#quantity.|#buy."),
                     S("购买后返回工坊核对剩余缺口。", "#shopping.return")]);
            if (page == 12 && pet.Trip is { Recalled: true } && Field<string>("journeyTab") == "plan")
                return new("桌宠正在返程，本次不再前往下一站。",
                    [S("等待到家，已收到的信仍可在信箱查看。", "信箱"),
                     S("到家后再出发，完成一次完整旅行才能收到纸船回信。")]);
            if (page == 13 && Field<string>("workTab") == "plant" && pet.Garden is { } garden)
            {
                bool ripe = pet.Now.ToUnixTimeMilliseconds() >= garden.End;
                if (ripe)
                    return sheet with { Purpose = "香草已经成熟，收获后可再次播种。", Steps =
                        [S("选「收获」将两份香草放入背包。", "收获"), S("在手作页查看香草的用途，花盆可以继续用。", "手作")] };
                return sheet with { Purpose = garden.Watered ? "香草已浇水，等待成熟。" : "查看生长进度，选择是否提前成熟。",
                    Steps = [garden.Watered ? S("查看剩余时间。每盆只能浇一次水。") :
                        S("选「浇水」把成熟时间提前 15 分钟。", "浇水"),
                        S("成熟后回到窗台花园，点「收获」。", "窗台花园")] };
            }
            if (page == 13 && Has("offer.yes."))
                return sheet with { Purpose = "确认是否预留一件成品给今天的委托。", Steps =
                    [S("核对物品和报酬，不合适就点「先不接」。", "#offer.no."),
                     S("选「确认接下」预留一件，稍后还需手动交付。", "#offer.yes.")] };
            if (page == 13 && Has("offer.take.") && !Has("offer.plan."))
                return sheet with { Steps = [S("比较三件成品的报酬，每天只选一件。", "#order."),
                    S("选择「接下委托」，核对物品后确认。", "#offer.take.")] };
            if (page == 13 && Has("material.close"))
            {
                return new("估算需要补买的材料和动手制作的时间。",
                    [Has("material.amount.") ? S("选择份数，核对库存、费用和精力。", "#material.amount.") : S("这件物品只做一件。先核对材料和费用。", "#material.total"),
                     S("有缺口时去补买；回到配方后逐件开工。", "#material.shop|#material.close")]);
            }
            if (page == 13 && Field<string>("workTab") == "task" && pet.OrderToday() is { } order)
            {
                if (order.Status == "held")
                    return new("交付预留的成品，或取消委托取回物品。",
                        [S("核对物品和报酬，在次日 04:00 前交付。", "交付"),
                         S("放弃本次报酬时选「取消」。", "取消")]);
                return new(order.Status == "completed" ? "今日委托已交付，可在手记核对报酬。" : "今日委托已取消，预留的成品已退回。",
                    [S("打开背包或手记核对结果。"), S("次日 04:00 后可接下一份委托。", "每日委托")]);
            }
            return sheet;
        }

        Sheet Activity(Companion pet)
        {
            var current = pet.Current;
            if (current == null)
                return new("核对活动队列，手动开始第一项。",
                    [S("查看队首所需的技能和精力。", "@接下来"), S("选择「开始队首」，或移除不需要的安排。", "开始队首|移除")]);
            var next = pet.Queue.Count > 0 ? S("在「接下来」查看顺序，点「移除」取消安排。", "移除|@接下来")
                : Has("home.exercise") ? S("点「开始练习」或「查看解析」，不影响活动计时。", "#home.exercise")
                : pet.Game != null ? S("回游艺室查看本局进度。", "继续这一局")
                : S("需要调整自动安排，选择「活动设置」。", "活动设置");
            return new(current.Paused ? "活动已暂停。点「继续」恢复计时，也可提前结束。" : "查看当前活动，还可暂停或安排后续活动。",
                [S(current.Paused ? "主动暂停会保留，重启不会自动开始。" : "学习、工作和休息会在重启后继续。暂时不想继续时点「暂停」。", "$pause"), next]);
        }
    }
}
