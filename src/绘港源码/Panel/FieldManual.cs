using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed partial class Guide
    {
        static Step S(string line, string target = "") => new(line, target);

        Sheet Manual(int page, bool settings, Companion pet, HarborPanel? panel)
        {
            return page switch
            {
                0 when settings => new("选择桌宠参与哪些活动。",
                    [S("切换养成或纯陪伴，再单独设置银行和旅行。", "切到纯陪伴|恢复养成"),
                     S("返回今天查看生效后的入口。", "返回今天")]),
                0 when !pet.Modules.Life => new("纯陪伴模式可聊天、换外观、记日程。",
                    [S("选聊天或专注，不必照料饱腹和心情。", "聊|个人专注|专注"),
                     S("需要上课、打工或旅行时，选「恢复养成」。", "恢复养成|玩法设置")]),
                0 => Today(pet),
                1 or 2 when Has("exercise.back") => new(page == 1 ? "随堂练习用于检验本课知识。" : "试做用于熟悉工作内容。",
                    [S(Has("practice.again") ? "查看解析，或点「重新作答」再练一次。" : "阅读情境，选择一个答案。", "#practice.again|#choice."),
                     S("返回列表后，另选上课或上班开始计时。", "#exercise.back")]),
                1 when Has("chalk.back") => new("用给出的数据计算答案，每题都有推导。",
                    [Has("chalk.submit") ? S("在单位左边填整数，回车核对。答错后可看解法。", "#chalk.value") :
                         S("对照推导检查结果。选「再算一题」会更换数据。", "#chalk.again"),
                     S("切换题型可练习另一项知识。", "#chalk.tab.")]),
                1 when Has("lab.back") => new("进阶研习用同一原理解决不同问题。",
                    [S("选择知识点，读题后选出答案。", "#lab.choice.|#lab.topic."),
                     S("答对后可查看推导和应用示例，点「换一道变式题」再次验证。", "#lab.again")]),
                1 when Field<string>("skill") == "subject" => new("把自己的学习任务登记为计时练习。",
                    [S("填主题、资料标题、目标、完成标准和时长。", "$field"),
                     S("选「登记课题」保存，再在课题旁点「开始练习」。", "登记课题")]),
                1 => new("学堂用于提升技能，也可以单独做题。",
                    [S("选学科查看课程，点「随堂练习」答题。", pet.Book.Skills.GetValueOrDefault(Field<string>("skill")) ?? ""),
                     S("选「上课」开始计时，完成整节课才能升级。", "上课"),
                     S("「进阶研习」做选择题，「动手算」自己填答案。", "#lab.open")]),
                2 => new("比较岗位收入，选择桌宠能完成的班次。",
                    [S("默认只看已解锁的岗位。选「全部岗位」查看解锁条件。", "#jobs.open|#job.sort.rate"),
                     Has("job.goal.") ? S("选目标金额，查看所需班次和到手收入。已有余额时可改为从现在另赚一笔。", "#job.goal.") :
                         S("选「算班次」，按钱包目标估算时间和精力，已扣目标罐分配。", "#job.target"),
                     Find("上班") != null ? S("可先试做，选「上班」才开始计时。", "上班") :
                         S("未解锁的岗位可以试做，达到技能要求后再上班。", "#exercise.|#jobs.all")]),
                3 => Store(pet),
                4 => Journal(panel),
                5 or 6 or 7 or 8 or 9 or 16 => Settings(page),
                10 => Bank(),
                11 => Market(),
                12 => Journey(pet),
                13 => WorkshopGuide(),
                14 or 15 => GamesGuide(page, pet, panel),
                _ => new("选择功能后查看操作条件。", [S("使用顶部标签切换页面。"), S("使用 F1 查看当前页面的操作步骤。")])
            };
        }

        Sheet Today(Companion pet)
        {
            if (Field<bool>("planningPage") && Find("只看建议") != null)
                return new("决定哪些活动交给桌宠。",
                    [S("「只看建议」不自动开始活动。", "只看建议"),
                     S("「只自动照料」管吃饭和休息。「交给桌宠」还会安排上课、打工。", "#care.only|交给桌宠")]);
            if (Field<bool>("planningPage"))
                return new("设置桌宠可以自行安排的活动。",
                    [S("自动照料先用背包里的物品。另开「自动买饭」才会花贝壳。", "#rations.buy|自动照料"),
                     S("填写时段与保留精力，点「应用时段」。", "应用时段"),
                     S("点「看看建议」查看下一项活动和理由。", "看看建议")]);
            if (Find("#layout.apply") != null)
                return new("调整首页的来信、手记和快捷入口。",
                    [S("最多放三个快捷入口。选满后，点新入口再选要替换的旧入口。", "#layout.letters"),
                     S("点「应用布局」保存。", "#layout.apply")]);
            if (Field<bool>("moreActivities"))
                return new("选择临时活动，或调整首页内容。",
                    [S("按精力和饱腹选择活动；可到「选工作」比较岗位。", "选工作"),
                     S("在「自定义首页」选择常用入口。", "#layout.edit"),
                     S("选「收起安排」返回常用操作。", "收起安排")]);
            return new("查看桌宠状态，安排下一项活动。",
                [S(pet.Trip != null ? "旅行期间可查收来信，到家后再照料。" :
                     pet.State.Satiety < 35 ? "可吃背包食物。家常饭每两小时一份，只补到 35。" : "选「更多安排」休息、专注或自定义首页。", "#meal.home|更多安排|#home.room|#home.map"),
                 S("选「活动设置」调整自动照料、学习和打工。", "活动设置|#home.map")]);
        }

        Sheet Store(Companion pet)
        {
            string tab = Field<string>("shop");
            if (tab == "room")
                return new("布置小屋、照料桌宠、切换窗景。",
                    [S("点图中的位置，查看可放置的物品。", "#room.sill|#room."),
                     S("点中间的坐垫，查看桌宠状态与照料选项。", "#room.buddy")]);
            if (tab == "exhibit")
                return new("展出旅行纪念物，或用纸船寄一条便笺。",
                    [S(Find("展出") != null ? "选「展出」陈列纪念物，最多同时放三件。" :
                        pet.Exhibits().Count == 0 ? "完整旅行有机会带回纪念物，回来后可在此展出。" : "最多同时展出三件，收起不会丢失收藏。", "展出|收起|去旅行|纪念展"),
                     S(pet.Boat() is { Reply: null } ? "纸船已寄出，完成下一趟旅行后回此页查看回信。" :
                         pet.Modules.TripsEnabled ? "写好便笺后放走一只纸船，完整旅行归来后查看回信。" : "恢复旅行玩法后才能放纸船。", "放纸船|@寄给未来")]);
            if (tab == "bag" && Find("回小铺") != null)
                return new("背包里还没有物品。可从小铺购买，或在工坊制作。",
                    [S("点「回小铺」选购，先看余额和单价。", "回小铺"),
                     S("在「食物」分类购买一份，回背包点「喂食」。")]);
            if (tab == "bag")
                return new("按分类或名称查找背包里的物品。",
                    [S("核对可用数量，再选择喂食、玩具或摆件操作。", "喂食|玩一会儿|摆上|收起"),
                     S("回收时输入数量，核对按钮上的返还总额。", "#quantity.|回收")]);
            return new("在小铺购买物品，已购商品可在「我的背包」使用。",
                [pet.Modules.MoneyEnabled
                     ? S("按名称或用途搜索。「只看可买」按所选账户能否买一件筛选。", "钱包|银行活期|全部")
                     : S("按名称或用途搜索。「只看可买」仅显示钱包余额够买一件的商品。", "#shelf.search|全部"),
                 S("点「饱腹」等可按实际恢复量排序。填好件数，购买按钮上显示总价。", "#quantity.|#buy.")]);
        }

        Sheet Journal(HarborPanel? panel)
        {
            if (Has("exam.result"))
                return new("核对本轮得分，选择需要巩固的知识点。",
                    [S("点「复习这题」或「换道题」，练习同一原理的新题面。", "#exam.review."),
                     S("选「再做五题」开始新一轮，或返回练习簿。", "#exam.result")]);
            if (Has("exam.next"))
                return new("核对答案与解题过程。",
                    [S("对照解析找出关键条件，同一题不能重复计分。"),
                     S("选「下一题」继续，最后一题后选「查看成绩」。", "#exam.next")]);
            if (Has("exam.choice."))
                return new("完成五道跨学科练习，找出需要复习的知识点。",
                    [S("每题只选一次，提交后查看解析。", "#exam.choice.|#exam.review."),
                     S("答完五题可复习错题，中途可回练习簿。", "#exam.back")]);
            string tab = string.IsNullOrEmpty(panel?.journalView) ? Field<string>("journalTab") : panel!.journalView;
            return tab switch
            {
                "album" when Has("post.flip") => new("查看回信，给已解锁的明信片盖邮戳。",
                    [S("点插画翻面，再选邮戳。","#post.art"),
                     S("可设为窗景，或回到明信片册。","#pin|#album.back")]),
                "album" => new("查看街坊来信，完成谜题收集明信片。",
                    [Has("album.back") ? S("选「返回明信片册」查看其他故事。", "#album.back") :
                     S("点一张卡片，查看已收的信或开始新谜题。", "#card."),
                     Has("album.replay") ? S("选「再玩一次」重新挑战这封信。", "#album.replay") :
                     S("每处街景有三封信，解开谜题后可设为窗景。", "逛小镇")]),
                "book" => new("查看答题进度，练习薄弱知识点。",
                    [S("切换随堂练习、岗位试做和进阶研习。", "随堂练习|#practice."),
                     S("选「五题自测」混合练习，答完查看解析。", "#exam.start")]),
                "passport" => new("按主题收集印章，查看还缺哪一步。",
                    [S("选「还可收集」，查看盖章条件和完成数量。", "#stamp.filter.next"),
                     S("选一项未完成的目标，查看做法。", "#stamp.go.")]),
                "unread" when Has("notes.page") => new("先显示最早的 20 条未读手记。",
                    [S("选「本页已读」读下一页。", "#notes.page"),
                     S("选「全部已读」同时标记其他页。", "#notes.all"),
                     S("读过的内容在「全部手记」里。", "#journal.recent")]),
                "unread" when Has("notes.all") => new("按时间查看新手记。",
                    [S("看完后选「全部已读」。", "#notes.all"),
                     S("选「全部手记」回看原记录。", "#journal.recent")]),
                "unread" => new("这里只列未读手记。",
                    [S("选「全部手记」回看原记录。", "#journal.recent"),
                     S("选「明信片」查收街坊来信。", "#journal.album")]),
                "find" => new("按关键词和日期在全部手记里查找。",
                    [S("填入物品名、岗位或人名，回车查找。留空可只筛日期。","#entries.query"),
                     S("选日期范围切换结果，点「重置」清空条件。","#entries.reset")]),
                "recent" => new("查看近期活动，按步骤完成生活目标。",
                    [Find("#step.") != null ? S("选择一个三步目标，点步骤查看相关功能。", "#step.") : Has("goals.toggle")?S("点「展开目标」查看下一步。", "#goals.toggle"):S("选择「查找」，按日期和关键词搜索。","#journal.find"),
                     S("进「港湾护照」查看印章、佩戴称号。", "#journal.passport"),
                     S("进「练习簿」做五题自测，复习错题。", "#journal.book")]),
                _ => new("按类别查找已发生的生活记录。",
                    [S("选择未读、活动、物品、小镇与旅行或银行与证券。", "#journal.unread"),
                     S("选「全部手记」清除分类筛选。", "#journal.recent")])
            };
        }
    }
}
