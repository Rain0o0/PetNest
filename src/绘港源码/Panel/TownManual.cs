using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed partial class Guide
    {
        Sheet Bank()
        {
            if (Find("补算最多") != null) return Settlement();
            var sheet = Field<string>("bankTab") switch
            {
                "term" => new Sheet("用钱包里的贝壳购买定存或小镇券。",
                    [S("填写定存本金，查看三种期限的到期金额。", "$field"),
                     S("存满 10 贝壳才能选期限。到期后本息转入活期。", "3 天|@到期本息"),
                     S("小镇券单独按张购买，选「认购」查看确认信息。", "认购")]),
                "goal" => new Sheet("从活期中预留一笔钱，供以后使用。",
                    [S("填写名称、目标金额和工资分配比例，再点「保存目标罐」。", "$field"),
                     S("需要使用时，先解除预留，再到活期取回钱包。", "解除预留")]),
                "ledger" => new Sheet("逐笔核对最近的收支。",
                    [S("按时间和说明核对收据金额。", "收支"), S("要看整月的收入分类，切换到月结与预算。", "月结与预算")]),
                "month" => new Sheet("查看月度生活结余，设置消费提醒。",
                    [S("切换月份，核对工资、购物和旅行等收支。", "本月"),
                     S("回到本月填写预算，超支时在购买前提示。", "设置月预算|本月")]),
                "credit" => new Sheet("在小铺先拿摆件，之后用钱包还款。",
                    [Find("关闭赊购") != null ? S("去小铺选摆件，付款方式选「装饰赊购」。关闭后只可还款。", "关闭赊购") :
                        S("在打工页做完五个整班，回到这里启用赊购。", "启用赊购|#credit.work"),
                     S("有账单时，核对到期日，用钱包还最早一期或全部结清。", "还最早一期|全部结清")]),
                "renew" => new Sheet("每月把一笔预计花费写进生活手记，不会扣贝壳。",
                    [S("选择事项，填写每月几号提醒、预计花多少贝壳。", "$field"), S("核对日期后保存。要修改提醒，再次选中该事项。", "#renew.submit")]),
                _ when Find("#cash.earn") != null => new Sheet("活期用于存放暂时不用的贝壳。",
                    [S("点「看短班」比较已解锁的工作。", "#cash.earn"),
                     S("工资到账后填写金额，选「存入活期」。预留给目标罐的钱不能取出。", "$field")]),
                _ => new Sheet("把贝壳存入活期，或取回钱包。",
                    [S("输入金额，核对试算中的余额变化。", "$field"),
                     S("从钱包转入时，点「存入活期」并确认。", "存入活期"),
                     S("从活期转回时，点「取到钱包」。预留部分不可取。", "取到钱包")])
            };
            return sheet;
        }

        static Sheet Settlement() => new("先补算离线时段，再查看可用余额或下单。",
            [S("核对待补算天数，每次最多推进 30 天。", "补算最多"), S("若仍有积压，重复操作，直到恢复交易入口。")]);

        Sheet Market()
        {
            if (Find("补算最多") != null) return Settlement();
            var sheet = Field<string>("marketTab") switch
            {
                "ticket" => new Sheet("查看走势，选择现价成交或限价挂单。",
                    [S("先确认公司和股数；限价单还要填写价格。", "$field"),
                     S("核对买卖方向与费用，确认后到挂单或成交页查看。", "挂单")]),
                "open" => new Sheet(Find("撤单") != null ? "核对仍在等待成交的订单。" : "目前没有等待成交的订单。",
                    Find("撤单") != null ? [S("查看限价、剩余报价次数和冻结数量。"), S("不再等待时，选择撤单并确认。", "撤单")] :
                        [S("到「成交与分红」核对是否已经成交。", "成交与分红"), S("回「全部行情」查看最新报价。", "全部行情")]),
                "fills" => new Sheet("查看买卖和分红记录。",
                    [S("按时间核对成交、限价和分红记录。", "成交与分红"), S("没有成交时，到挂单页查看还能等几次报价。", "挂单")]),
                _ => new Sheet("每次更新股价时，证券所会检查挂单能否成交。",
                    [S("公司动态会影响当天的首次报价。点公司看股价和走势。", "#quote."),
                     S("核对价格与可卖股数，买卖前还需确认。", "交易")])
            };
            return sheet;
        }

        Sheet Journey(Companion pet)
        {
            if(Has("ticket.refresh"))
                return new("车票已过期，餐食和贝壳都没有扣除。",
                    [S("点「刷新车票」重新计算时间。", "#ticket.refresh"), S("需要调整行李时点「返回打包」。", "#ticket.back")]);
            if (Has("ticket.go"))
                return new("出发前核对车票和携带物品。",
                    [S("查看时长、车费、餐食和装备。不合适可返回打包。", "#ticket.back"),
                     S("确认出发后才会扣除车费和餐食。", "#ticket.go")]);
            if (Has("request.route."))
                return new("按线索规划路线，收集指定的旅行见闻。",
                    [S("选择故事，核对三站的地点、步调和装备。", "#request.story."),
                     Find("按线索打包") != null ? S("点「按线索打包」带入建议，再预览行程。", "按线索打包") :
                     pet.Trip != null ? S("回到当前行程，等到家后再打包。", "#request.back") :
                     S("这条路线已集齐。点「翻看见闻」重读故事。", "翻看见闻")]);
            return Field<string>("journeyTab") switch
            {
                "circuit" when Has("sheets.close") => new("每张折页讲一段沿途往事，按完成的巡访册数展开。",
                    [Has("sheets.index")? S("从目录切换已收到的折页，每张有六段。","#sheets.index") :
                     S("本篇展开进度显示在图章下方。","#sheets.stamp|#sheets.close"),
                     Has("sheets.check") ? S("给本篇中的巡访补上联签，可以提前读下一段。","#sheets.check") :
                     S("回到归档查看交付记录。","#sheets.close")]),
                "circuit" when Has("crew.volume") => new("这里按委托人收录回信和交付记录。",
                    [S("点「翻到这一册」看写信当天完成的五站。","#crew.volume"),
                     S("点「全部」可回到总目录，继续读海岸折页。","#album.desk.-1")]),
                "circuit" when Has("crew.bye.") => new("巡访已全部完成。可以重读回信和交付记录。",
                    [S("点人名，从该委托人的最后一封信往前翻。","#crew.bye."),
                     S("打开海岸折页，按路线重读故事。","#circuit.complete")]),
                "circuit" when Has("bench.item.") => new("任选一站，在四份方案里选出合适的一份。",
                    [S("对照题目和图例，点方案查看算法。","#bench.item."),
                     S("换一站，或返回路线。每册五站都答对可留下联签。","#bench.site.|#bench.back")]),
                "circuit" when Has("circuit.stop.") => new("每册巡访有五站，完成后会保留委托成果。",
                    [S("点地图站号看现场。可选「帮忙核对」，也可以交给桌宠。","#circuit.stop."),
                     Has("circuit.start") ? S("从第一站按顺序出发。可在今天页暂停。","#circuit.start") :
                     Has("circuit.pin") ? S("用这一站的风景装点首页和小屋。","#circuit.pin") :
                     S("回今天页查看计时，或打开归档翻看交付记录。","#circuit.running|#circuit.library"),
                     Has("circuit.complete") ? S("所有巡访已结束，海岸折页可从目录重读。","#circuit.complete") :
                     S("开启连续巡访后，桌宠会按活动时段自己接下一站。","#circuit.manage")]),
                "circuit" => new("按委托人翻阅完成的巡访册。",
                    [S("选一册重读沿途记录，或打开下一册。","#circuit.book.|#circuit.next"),
                     Has("sheets.open") ? S("点人名读回信，点「读折页」看沿途故事。","#sheets.open") : S("返回旅行可查看普通行程。","#circuit.back")]),
                "mail" when Has("mail.plan") => new("信箱里还没有来信，抵达第一站后再来查看。",
                    [pet.Trip == null ? S("点「去打包」选路线，确认后出发。", "#mail.plan") :
                        S("点「看行程」查看下一站的到达时间。", "#mail.plan"),
                     S("也可先在「沿途剪贴簿」查看各地的收集线索。", "#scraps.open")]),
                "mail" => new("按行程查找途中寄回的信。",
                    [S("用行程类型筛选来信，新信排在前面。", "#mail.filter."),
                     Has("letter.") ? S("选「翻剪贴簿」查看同一地点的其他见闻。", "#letter.") :
                        S("此分类暂无来信。点「全部」清除筛选。", "全部")]),
                "album" => new("查看到访地点和纪念物来源。",
                    [S("按行程类型查找地点，查看到访次数和纪念物。", "@散步"),
                     S("点「看线索」或「翻剪贴簿」查看当地见闻。", "#album.")]),
                "scraps" => new("查看每个地点的四页故事与收集线索。",
                    Has("scrap.") ? [S("选地点，点「看线索」或「翻开」查看收集条件。", "#scrap."),
                        S("点「回到旅行」查看行程或打包。", "#scraps.back")] :
                        [Has("scraps.pin") ? S("已收集的风景可设为窗景，在小屋查看。", "#scraps.pin") :
                            S("查看空页上的线索，下次旅行时调整步调或装备。"),
                         Has("scraps.pack") ? S("选「去打包」带入地点，确认前不会出发。", "#scraps.pack") :
                            S("点「翻回目录」查看其他地点。", "#scraps.back")]),
                _ when pet.Trip != null => new("查看下一站和预计到家时间。",
                    [S("在行程中核对到站时间，切到信箱阅读新信。", "信箱"),
                     S("到家后查看旅行图鉴与沿途剪贴簿。", "#scraps.open")]),
                _ when Has("pick.reset") => new("选择可随机抽到的地点，不影响手动选站。",
                    [S("点地点切换勾选。至少选一站，或用「全选」恢复。", "#skip."),
                     S("点「帮我挑一站」预览车票。确认前不会出发。", "#route-random|#pick.edit")]),
                _ => new("选择路线和行李，预览费用与到家时间。",
                    [Has("request.resume") ? S("按标记查看这条线索，需要时点「看路线」核对要求。", "#request.resume") :
                     S("做五站委托选「巡访册」，找见闻选「寻景路线」。", "#circuit.open|#route.request"),
                     S("选择行程类型和步调，按需填写时间上限。", "#pace.light|#pace.limit"),
                     S("点地点预览行程，或选「帮我挑一站」。核对车票后再出发。", "预览行程")])
            };
        }

        Sheet WorkshopGuide() => Field<string>("workTab") switch
        {
            "plant" => new("种植香草，收获后用于手作。",
                [S("备好一只花盆和一包花种，点「播种」。", "播种|看花盆|看花种"),
                 S("浇水能提前 15 分钟收获。点「香草茶」查看做法。", "香草茶")]),
            "task" => new("用一件成品完成当天的手作委托。",
                [S("先核对报酬与补料费，缺成品时点「算备料」。", "#offer.plan.|#order."),
                 S("有成品后选「接下委托」，核对后确认。", "#offer.take.|#offer.yes.")]),
            _ => new("按配方备齐材料，制作背包物品。",
                [S("选「备料」查看每种材料还缺多少、补齐要花多少贝壳。", "#material.plan."),
                 Find("开始制作") != null ? S("选「开始制作」，一次制作一件。", "开始制作") :
                     S("选「学烹饪」等按钮补课，或按配方补齐缺少的材料。", "看缺的材料|#craft."),
                 S("在「每日委托」查看今天可交付的成品和报酬。", "每日委托")])
        };
    }
}
