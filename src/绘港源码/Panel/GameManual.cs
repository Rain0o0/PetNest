using PetNest.Application;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed partial class Guide
    {
        Sheet GamesGuide(int page, Companion pet, HarborPanel? panel)
        {
            if (page == 14 && Field<string>("area") == "relay" && panel != null)
            {
                var route = panel.delivery;
                if (Has("relay.timer"))
                    return new("计时赛结束后才能继续投递。",
                        [S("返回游艺室，先完成当前计时赛。", "#relay.timer"), S("再回港湾镇继续投递。", "#relay.back")]);
                if (route.Current is { } board) return Board(board.Ticket, true);
                if (route.Done)
                    return new("回看结局和本次成绩，或尝试另一条路线。",
                        [S("在投递簿中选「重读」，查看已完成的故事。", "#relay.read."),
                         S("选「再送一趟」，从第一站重新搭配路线。", "#relay.again")]);
                int limit = 1 << (2 - route.Stage);
                int preferred = Enumerable.Range(0, 2).FirstOrDefault(i => route.Found(i, panel.book.Tides.Deliveries.Keys) < limit, -1);
                return new("每站二选一，连续解开三道谜题，收集八种结局。",
                    [preferred < 0 ? S("这条支线的结局已集齐，可任选一处刷新纪录。", "#relay.choose.") :
                        S("比较两个去处，选一条还有新结局的路线。", "#relay.choose." + preferred),
                     S("解题后进入下一站，第三站结束时记入投递簿。")]);
            }
            if (page == 15 && pet.Game is { } match)
            {
                string rule = match.Kind switch {
                    "palette" => "按提示选色块。每组三面旗，选错从本组第一面重来。",
                    "beats" => "照谱敲两轮。第一拍定起点，后七拍在白点进入黄框时敲。音序决定通关，节奏另计分。",
                    "sky" => "按航线依次点星。连错回起点，走过的星会变灰。",
                    "shelf" => "按书号从小到大排，每层三本。放错一本，重排这一层。",
                    _ => "把一块拖到另一块上，或依次点两块交换。按数字从左到右还原。"
                };
                if(panel?.Plus==true)rule=Festival.Rule(match.Kind);
                if (pet.Current?.Paused == true)
                    return new(Arcade.Games[match.Kind].Title + "已暂停。",
                        [S("点上方的「继续」恢复计时。", "$pause"), S(rule)]);
                return new(Arcade.Games[match.Kind].Title + "：在限定时间内完成。",
                    [S(rule, "$arena"), S("点「暂停」停表。")]);
            }
            if(Has("studio.record"))
                return new("用 13 个琴键自由弹奏，不计分。",[
                    S("数字 1 到 8 弹白键，Q、W、E、R、T 弹黑键。","#studio.tap."),
                    S("点「录一段」记录节奏，最多 48 个音。停下后可回放、续录或撤回。","#studio.record"),
                    S("回到记谱可继续挑战。","#studio.back")]);
            if(Has("free.next"))
                return new("连续拿到三星可刷新连胜纪录。",[S("点「下一局」保持难度，或切到其他难度。","#free.next"),S("点「回游艺室」换游戏。","#arcade.back")]);
            if(Has("free.skip") && panel?.liveSet?.Board is {} active)
                return new(active.Rules,[S(active.Ticket.Id=="sound"?"用数字键试音。盖住乐谱后，按顺序弹出各音。":"达到目标且不用提示可得三星。","#key.listen|#tile."),
                    S("切换难度或选「换一题」会结束当前连胜。","#free.grade.|#free.skip")]);
            if(Has("pilot.again"))
                return new("这张航图已完成，海星按最好成绩保留。",
                    [S("重走这张图，不用提示、以最低油耗回到灯塔可得三星。","#pilot.again"),
                     Has("pilot.next") ? S("点「下一张航图」继续。","#pilot.next") : S("全部航图已解锁，可以回到白灯塔。","#pilot.tower")]);
            if(Has("pilot.chart."))
                return new("收齐编号浮灯，在油用完前驶入右上角的灯塔。",
                    [S("点相邻水格或用 W A S D 驾船。按编号收灯；未轮到的灯不计。","#tile."),
                     Has("pilot.wait") ? S("涨潮能过浅滩；点船原地等潮也扣一格油。漩涡扣三格。","#pilot.wait") :
                     S("完成当前图后解锁下一张。", "#pilot.chart."),
                     S("走错按 Z 退一步。不用提示、以最低油耗到达得三星。","#undo")]);
            if(Has("post.flip")) return new("这张明信片已收入生活手记。",
                [S("点插画翻面，看后续来信并选择邮戳。","#post.art"),
                 S("可以换上这处窗景；窗外昼夜仍跟着本地时间。","#pin")]);
            if (Has("replay")) return new("查看本局成绩，重试或继续。",
                [S("核对最佳步数，想改进成绩可选「再玩一次」。", "#replay"),
                 S("想换个谜题，返回街景或游艺室。", "#back")]);
            if (Has("undo") && (page == 14 ? panel?.visiting : panel?.daily) is Ticket ticket) return Board(ticket);
            if (page == 14) return Village();
            if(panel?.dock==-2 && Has("cargo.stack."))
                return new("将三类货箱送到相应码头，空出中转台。",[S("拖动顶箱，或按两个码头的编号。","#cargo.stack."),
                    S("首次送齐记成绩。不用提示并走最短路线可保持连胜。","#cargo.next|#cargo.swap")]);
            if (Has("cargo.next"))
            {
                bool daily = panel?.dock == -1;
                return new(daily ? "今日货单已送齐，可以再试最短走法。" : "本关已完成，可以继续调箱或刷新纪录。",
                    [S("选「重新摆」重试，历史最佳成绩保留。", "#cargo.reset"),
                     S(daily ? "点「看护照」查看每日金章。" : "点关卡编号选关，或按右下角的按钮接着玩。", "#cargo.next")]);
            }
            if (Has("cargo.stack."))
                return new("将三类货箱送到同标志的码头，中转台留空。",
                    [S("拖动顶箱，或依次点两处码头。数字键 1–4 也可以选。", "#cargo.stack."),
                     S("对照最短步数优化顺序，可撤销或重新摆。", "#cargo.undo|#cargo.reset")]);
            if(Has("waves.next"))
                return new("每道自由潮只按第一次结果计分。",[S("再钓同一条可以练习。","#rod.again|#rod.alt"),S("选「下一潮」换鱼和浪头。","#waves.next")]);
            if(Has("reel.pause"))
                return new("让鱼留在绿色抄网里，收线进度到 100% 就能钓起。",
                    [S("按住水面或空格上提，松手下沉。轻点可微调。"),
                     S("鱼越靠近网心，收线越快；出网会倒退。拉力过线时松手，Esc 暂停。","#reel.pause")]);
            if(Has("reel.retry"))
                return new("实钓结束后可以重试、换鱼或收竿。",
                    [Has("fish.trade")?S("送鱼去码头换贝壳，或放回潮池。鱼谱都会保留。","#fish.trade|#fish.release"):S("再试一次，或者换条鱼。","#reel.retry"),
                     S("点「回钓点」查看图鉴。","#reel.leave")]);
            if (Has("rod.pull."))
                return new("在浪头用完前收回鱼线，拉力保持 1 至 8。",
                    [S("先读下一道浪，再看各按钮预告的拉力。", "#rod.pull."),
                     S("选收线或放松。距离归零且拉力安全时钓获。", "#rod.pull.1")]);
            if (Has("rod.stamps"))
                return new("本次潮汐挑战已完成，成绩按回合数记录。",
                    [S("选「再钓这条」尝试用更少回合完成。", "#rod.alt"),
                     S("选「看护照」查看金章与称号。", "#rod.stamps")]);
            if (Has("rod.pin"))
                return new("常规钓获已记入鱼谱，可摆到小屋窗台。",
                    [S("选「摆到窗台」更换小画，不会消耗收藏。", "#rod.pin"),
                     S("选「换个钓点」回到图鉴。", "#rod.again")]);
            if (Has("rod.again"))
                return new("查看本次跑鱼的原因，选择重试或换钓点。",
                    [S("核对最后的拉力，选「再钓这条」重试。", "#rod.again"),
                     S("要换目标，选「换个钓点」。", "#rod.alt")]);
            if (Has("rod.depth."))
                return new("选择钓点，收集九种潮池鱼。",
                    [S("选「浅滩 · 实钓」按住控网；也可选较慢的「回合钓」。", "#reel.zone.|#rod.depth."),
                     S("切换图鉴查看各钓点记录，或挑战今日潮汐。", "#rod.daily|#rod.album.")]);
            return new("白灯塔航图按油耗评星，计时赛每局 60 秒。",
                [S("选「码头调箱」整理货箱，或接今日货单。", "#arcade.cargo"),
                 S("选「潮池手竿」实钓或按回合钓鱼。", "#arcade.rod"),
                 S("自由局可换题。计时赛可切到进阶，两种成绩分开记录。", "#free.|#timed.")]);
        }

        static Sheet Board(Ticket ticket, bool relay = false)
        {
            var (goal, first, second) = ticket.Id switch
            {
                "ferry" => ("把每段铁轨连成一条通路。", "从左上角起点开始，点轨道使其旋转 90°。", "从橙点标出的断口向后接轨，经过每段铁轨，从右下角出站。"),
                "green" => ("让每一盆都长出绿叶。", "点花盆会翻转本盆及上下左右四盆的干湿状态。", "先处理最上排，再用下一排修正上一排。"),
                "tower" => ("收齐浮灯，把船送回右上角的灯塔。", "点小船上下左右的海面，避开礁石。", "按编号收灯。可以沿原路返回，留意剩下的油量。"),
                "kitchen" => ("用一盘面包装好两份订单。", "照第一张单选面包。再点可放回。", "给第二袋留够分量。第一袋封好后，点「退一步」可以拆袋。"),
                "sound" => ("记住乐谱，并按原顺序弹出旋律。", "点「听一遍」或按数字键试音，记好后盖住乐谱。", "弹错从本句开头重弹。盖谱后再听算提示。"),
                _ => ("按借书单的顺序配好书签。", "开局可点「记位置」，看完再盖回书签。", "每次翻两张。找对了才能接着找下一对。")
            };
            return new(goal, [S(first, "#ready|#tile."), S(second, "#tile.")]);
        }

        Sheet Village() => Field<string>("area") switch
        {
            "neighbours" when Has("story.back") => new("按居民的请求完成故事目标。",
                [Find("答应帮忙") != null ? S("读完请求后，选「答应帮忙」开始故事。", "答应帮忙") :
                     S("核对当前步骤，按要求准备或向居民回话。", "#story.recipe|#story.buy|#story.advance|看图书编目|选散步路线|选远行路线"),
                 S("选「返回居民」查看其他请求和回信。", "#story.back")]),
            "neighbours" => new("选择一位居民，查看请求和回信。",
                [S("点居民旁的按钮，查看当前故事。", "#story."),
                 S("达到条件后选「去回话」，已完成的可重读。", "去回话|读回信")]),
            "visit" => new("查看今日来客，决定是否招待。",
                [S("查看来客和话题，可先了解居民故事。", "#visit.story"),
                 Find("请进来坐") != null ? S("选「请进来坐」或「改天再约」，每天只能答复一次。", "请进来坐") :
                     S("今天已答复。点日历里的名字，提前看居民故事。", "@来客日历")]),
            "week" => new("查看最近七个小镇日的活动统计。",
                [S("核对日期、完成班次与收入。", "#area.week"), S("旅行详情在足迹中，收藏可在兴趣页查看。", "看足迹|#area.album")]),
            "album" => new("查看亲密度、兴趣与收藏。",
                [S("对照今日进度，了解不同活动的积累。", "#area.album"), S("去明信片册或游艺室补齐收藏。", "#album|去游艺室")]),
            "dream" => new("备齐远行所需的钱、餐食和装备。",
                [S("选择目的地，核对还差多少贝壳、需要哪件装备。", "#wish.place."),
                 Find("准备远行") != null ? S("选「准备远行」，到旅行页核对车票再出发。", "准备远行") :
                     S("便当可以自己做，装备在小铺购买。", "去工坊|看装备")]),
            _ => new("在街景中解谜，或跟进居民的故事。",
                [S("点地图中的地点，按来信要求完成谜题。", "#map."),
                 S("进「接力邮差」连解三站，收集八种结局。", "#area.relay"),
                 S("选「居民故事」查看请求，选「今日来客」招待街坊。", "#area.neighbours")])
        };
    }
}
