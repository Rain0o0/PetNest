using PetNest.Contracts;

namespace PetNest.Tides;

public record Finding(string Title, string Encounter, string Note);
public record Shore(string Route, Finding First, Finding Second, Finding Slow, Finding WithGear)
{
    public Finding[] Scenes => [First, Second, Slow, WithGear];
}

public static class Voyage
{
    public static (int Min, int Max) Bounds(string tier, bool slow) => (tier, slow) switch
    {
        ("near", false) => (15, 30), ("near", true) => (40, 60),
        ("day", false) => (60, 120), ("day", true) => (180, 300),
        ("far", false) => (240, 480), ("far", true) => (720, 1080),
        _ => throw new ArgumentException("没有这条航线。")
    };

    public static Ticket Pace(Ticket ticket, bool slow, int limit)
    {
        var (min, max) = Bounds(ticket.Route.Tier, slow);
        if (limit > 0) max = Math.Min(max, limit);
        if (limit < 0 || max < min) throw new InvalidOperationException($"这趟至少要 {min} 分钟。放宽时限，或选一条短行程。");
        int minutes = min + Roll(ticket.Key, max - min + 1);
        var details = ticket.Reason.Split(" · ");
        if (details[0].Contains("权重", StringComparison.Ordinal)) details[0] = $"抽到了{ticket.Route.Name}";
        else details[0] = $"去{ticket.Route.Name}";
        return ticket with
        {
            Minutes = minutes,
            Reason = (slow ? "慢游 · " : "轻装 · ") + string.Join(" · ", details),
            Gift = ticket.Gift || slow && ticket.Bonus && Roll(ticket.Key + "印", 2) == 1
        };
    }

    static int Roll(string key, int n)
    {
        uint value = 17;
        foreach (char c in key) value = unchecked(value * 31 + c);
        return (int)(value % n);
    }

    public static bool IsSlow(Ticket t) => t.Minutes >= Bounds(t.Route.Tier, true).Min;
    public static Finding Story(Ticket t)
    {
        var shore = Coasts[t.Route.Id];
        if (IsSlow(t)) return shore.Slow;
        return Roll(t.Key, 2) == 0 ? shore.First : shore.Second;
    }

    public static string AddStory(string original, Ticket ticket, int step)
    {
        if (!Coasts.TryGetValue(ticket.Route.Id, out var place)) return original;
        var scene = Story(ticket);
        string line = step switch
        {
            1 => $"「{scene.Title}」{scene.Encounter}\n{original}",
            2 => scene.Note + "\n" + original,
            _ => original + "\n" + (ticket.Route.Id switch
            {
                "peak" => "下山的车开过最后一道弯，车窗里还看得见那座白穹顶。",
                "reef" => "砚在票根背面描了一圈螺纹，还写了个小小的展品号。",
                "station" => "船刚离岸，邮差就举起一块纸板，上面写着「记得拆信」。",
                "loop" => "电车摇摇晃晃进了站。岬在月台那头挥了挥帽子。",
                _ => scene.Note
            })
        };
        if (ticket.Steps == 1) line += "。\n" + scene.Note;
        if (ticket.Bonus && step == ticket.Steps) line += $"\n「{place.WithGear.Title}」{place.WithGear.Encounter} {place.WithGear.Note}";
        return line+(step==ticket.Steps?PierMarket.ExtraLine(ticket):"");
    }

    public static readonly IReadOnlyDictionary<string, Shore> Coasts = new Shore[]
    {
        new("pier",
            new("鞋底的小船", "木板缝里卡着一条纸船。引航员拿了根长钩，轻轻一挑，它又能走了。", "船底写着：去海的另一边。"),
            new("木桩上的白帽", "海鸥们一只占一根木桩。最后一只落在引航员帽子上。", "他站了好一会儿，没舍得动。"),
            new("退潮后的钟", "多等了半潮，水下露出一口旧铜钟。鱼群在钟口进进出出。", "岬说它以前给夜班船报时。如今只有浪大时听得见。"),
            new("北边的刻痕", "按指北针的方向绕到桩背，找到了第一道刻线。", "木头上还有半个小掌印。")),
        new("park",
            new("迟到的叶子", "标牌挂好才发现，最矮的那棵苗把新叶藏在了牌子后面。", "禾把牌子往旁边挪了两指。"),
            new("玻璃上的来客", "一只瓢虫绕着自己的倒影走了三圈。", "它落在禾的草帽上，跟着去了下一间温室。"),
            new("傍晚才开的窗", "最后一拨客人走后，屋顶的玻璃窗一扇扇掀开。花房里忽然闻得到海。", "禾剪了一截香草夹进票根。回来的路上整只口袋都是清香。"),
            new("倒着的花房", "叶背挂着一滴水，玻璃穹顶在水珠里倒了个个儿。", "把它画进了笔记本最小的一格。")),
        new("alley",
            new("两种蓝", "画伞师傅没带蓝颜料，借了天空的颜色。半边伞面还是白的。", "走到屋檐下，才看见另一半细密的蓝点。"),
            new("雨巷里的一步", "巷口的石砖会响。小孩踩着长短不一的节拍一路跑过去。", "回程试着走了一遍，落了最后两拍。"),
            new("百把伞的影子", "在巷子尽头坐到太阳偏西，伞影慢慢接成一条彩色小河。", "师傅在河里补了一条鱼。它游到了隔壁家的墙上。"),
            new("没湿的色样", "阵雨把样纸吹了一地。防雨包里还好好装着最后一张。", "师傅把这种灰蓝取名叫雨停前。")),
        new("bakery",
            new("找不到的果酱", "小麦蒙着眼睛分辨果酱。第三匙尝了两次，还是猜不出。", "那一瓶是昨天两瓶剩下的，混在了一起。"),
            new("歪耳朵", "烤盘角落有块面包鼓起一边，远看像在听人说话。", "小麦单独留了个纸袋，袋口也折成一只耳朵。"),
            new("夜班的第一炉", "店里快打烊了，后厨却刚开始忙。第一炉是给夜班电车司机的。", "司机隔着车窗举起热面包。那趟车上，整排人都在笑。"),
            new("夹页里的香气", "把六只烤盘出炉的顺序记好了。最后一行落了一点面粉。", "翻开笔记本，还能闻见糖。")),
        new("valley",
            new("三次回声", "朝石壁喊了一声，山谷答了三次。最后一次是一只鸟接的。", "秋弦把那一声单独留在了谱尾。"),
            new("桥下的哨音", "绳桥底下的芦苇被风吹出了哨音。桥一晃，声音就低了。", "回信的信封边，画着一根长长的芦苇。"),
            new("听见山谷睡着", "等到风停，山谷里只剩鞋底踩碎松针的声音。", "录音最后有一小段安静。秋弦说这段也得留着。"),
            new("两座桥", "等水面平下来，桥影才刚好合拢。", "小相机拍下了两座一模一样的桥。")),
        new("islet",
            new("值班簿", "漪的值班簿里夹着好多小纸片。每一张都记着一艘平安回港的船。", "今天又添了一艘，名字叫白帆。"),
            new("旋梯上的脚印", "塔里每隔几级就有一道湿脚印，一直通到顶楼。", "原来是漪提上来的水桶在漏水。"),
            new("雾里有两盏灯", "雾拖到入夜才散。漪关掉雾号时，远海另一盏灯刚好亮了。", "两座塔隔着海面轮流眨眼，像一句说不完的晚安。"),
            new("第一道光", "把镜头对准塔尖，光束恰好擦过一只飞鸟。", "漪选了那一张，贴在值班簿封面。")),
        new("paper",
            new("一页旧报纸", "摊主递来一张旧报纸。折完才看见，船头正印着一行天气预报。", "明天有风，顺航。"),
            new("折痕里的街道", "把摊主的纸船拆开，折痕正好连成街区的轮廓。", "沿着最长的线，找到了他的第一家小店。"),
            new("河上的灯会", "等到桥边挂灯，家家户户把纸船放进水里。最小的那条走在最前头。", "灯会散了很久，桥洞里还晃着一小团光。"),
            new("不会漏雨的船", "借防雨包当工作台，给船舱加了道弯弯的顶。", "一滴雨顺着船篷滑进河里。")),
        new("bazaar",
            new("换来的钥匙", "一枚旧纽扣换了把铜钥匙，下一位摊主又拿一张地图来换。", "地图上画了把相同的钥匙，可惜没画锁。"),
            new("风车停了半圈", "大风车突然不转了，集市上的人齐刷刷抬起头。", "一顶草帽卡在叶片上。大家都认识帽子的主人。"),
            new("最后一个摊位", "收摊后，空地上又铺开一块布。摊主拿一天里听来的故事换别人的。", "换回来一段关于远洋邮局的传闻。"),
            new("三张价签", "笔记本记下同一只杯子的三种叫价。最后一张写着：换一个笑话。", "小麦听完笑话，问杯子还在不在。")),
        new("peak",
            new("银色屋脊", "山脚的房顶覆了一层亮霜。一束车灯在中间拐了个很慢的弯。", "等灯开到山顶，才认出是清早那班车。"),
            new("迷路的星图", "穹顶里捡到一张星图，角落画了座小小的房子。", "沿着星图上的折痕看，房子正对着港湾。"),
            new("日出前的底片", "在观测台守了一夜。天快亮时，最后一颗星刚好落在山脊凹口。", "冲洗出的弧线上，能看见光从深蓝慢慢变成橙红。"),
            new("毯子上的月光", "裹着旅行毯等到云开，月亮在毯边描了一条银线。", "回来抖开毯子，掉出一根松针。")),
        new("reef",
            new("错放的展签", "小小的壳旁边摆着一张写满字的展签。砚把它翻到背面。", "背面只有一句：这是孩子捡到的第一件藏品。"),
            new("潮声抽屉", "拉开蓝色抽屉，里面排了九只螺壳。每个都贴着一处海滩的名字。", "砚把最小的那只留在了听音台。"),
            new("闭馆后的蓝光", "灯一排排熄了，水面反光爬满天花板。墙上的鱼群像是动了起来。", "砚说，这场展览只在闭馆后才开始。"),
            new("一对螺旋", "隔着玻璃拍下两种壳纹，把照片并在一起。", "它们从相反的方向转向中心。")),
        new("station",
            new("信里的海风", "写到一半风把信纸掀了起来。邮差拿一枚贝壳压住纸角。", "贝壳下面留了一个空白，刚好画艘船。"),
            new("寄往昨天", "投递口上方挂着一只慢了半天的钟。邮差说它一直这样。", "在明天收到昨天的信，也不错。"),
            new("等一班夜船", "邮差没有收工。远处的航标闪了三下，最后一船信才靠岸。", "有一封写着：给还在邮局等我的人。"),
            new("找回的地址", "依着指北针往旧码头走，找到了信封上画的红屋顶。", "收信人带着印泥，郑重盖了个小章。")),
        new("loop",
            new("空白的一站", "车站牌上留了个空格。司机说，那里以前有座会开花的车站。", "电车减速的时候，窗外飘进来两片花瓣。"),
            new("换座位的乘客", "每过一站，靠窗的乘客就换到另一边。", "跟着换过两次，才发现这样能一直看着海。"),
            new("绕城的最后一圈", "坐到车厢里只剩两个人，岬拿出一张没有打孔的老车票。", "终点站到了，他把旧票留给了今天最后一位乘客。"),
            new("地图上多出的一站", "指针已经回到出发的方向，站名却和来时不一样。", "岬把两个名字圈起来，中间画了条换乘线。"))
    }.ToDictionary(s => s.Route);
}
