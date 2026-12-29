using System.Globalization;

namespace PetNest.Harbor;

internal sealed record Proof(string Scene, string Question, string Answer, string Other, string Third, string Clue,
    string Reason, string Takeaway)
{
    public string[] Options(int seed)
    {
        string[] choices = [Answer, Other, Third];
        if (seed % 2 == 1) (choices[1], choices[2]) = (choices[2], choices[1]);
        return [choices[seed % 3], choices[(seed + 1) % 3], choices[(seed + 2) % 3]];
    }
}

internal sealed record Seminar(string Subject, int Lesson, string Name, string Field, Func<int, Proof> Variant)
{
    public string Key => Subject + "." + Lesson;
    public int Seed(int turn) => Subject.Aggregate(17, (n, ch) => (n * 17 + ch) % 271) + Lesson + turn;
}

internal static partial class Labs
{
    static T Pick<T>(int variant, T a, T b, T c) => variant switch { 0 => a, 1 => b, _ => c };
    static string F(decimal n) => n.ToString("0.##", CultureInfo.InvariantCulture);
    public static readonly IReadOnlyList<Seminar> Catalog = [.. StudioCases(), .. FieldCases(), .. HarborCases(), .. PierSchool.Labs];
    public static readonly IReadOnlyDictionary<string, Seminar> ByKey = Catalog.ToDictionary(c => c.Key);

    static IEnumerable<Seminar> StudioCases()
    {
        yield return new("code", 1, "书名相同，架号不同", "复合键", i =>
        {
            var name = Pick(i, "海风", "窗台", "旧航线");
            return new($"馆藏系统按版本登记架号。《{name}》有两位不同的作者，其中一位出了两版。每种版本只有一本，版次按作者从 1 数起。",
                "用字典按版本查询架号，哪组字段可以作为唯一键？",
                "书名、作者、版次", "书名和版次", "书名和作者", "先给两位作者各写一条第 1 版，再加一条第 2 版。",
                "只写书名和版次，两本第 1 版会撞在一起。只写书名和作者，同一作者的两版又会撞在一起。三个字段一起用，在这批书里才够。",
                "键要能区分实际要找的那一件东西。将来同版进两本，就该给每本分配独立馆藏号。");
        });
        yield return new("code", 2, "哪条提醒排在前面", "先进先出", i =>
        {
            var n = 2 + i;
            return new($"窗口按入队顺序处理提醒，最先排好的是 1、2、3、4、5 号。处理掉前 {n} 条后，6 号才进队。",
                "下一条出队的是几号？", $"{n + 1} 号", "6 号", $"{n} 号",
                "已处理的不要再数。新人只能排在队尾。",
                $"删掉 1 到 {n} 号，队首是 {n + 1} 号。6 号进队并不会把原来的队首挤走。",
                "遇到「后来者先处理」才要考虑栈。排队、撤销和按优先级插队是三种不同的规则。");
        });
        yield return new("code", 3, "并发重试与重复结算", "幂等与唯一约束", i =>
        {
            var n = 2 + i;
            return new($"系统有 {n} 个并发线程，几乎同时收到同一笔领奖请求。重试沿用原单号，奖励只能发放一次。登记与入账均在同一数据库内完成。",
                "哪种做法能防止重复入账？", "单号唯一，插入成功和发奖在同一事务内", "先查没领过，再分开写入和发奖", "按钮点过后停用一秒",
                "两个线程可能同时查到「未领取」。还要考虑登记完成、入账前发生中断的情况。",
                "唯一约束让同一单号只能落一条记录。把登记和发奖放在同一事务里，失败就一起撤销，重试不会多发，也不会只登记没发奖。",
                "禁用按钮能减少误操作，却无法处理网络重试。是否允许再次记账，需要由服务端判断。");
        });
        yield return new("code", 4, "照片页的最后一格", "半开区间", i =>
        {
            int total = Pick(i, 23, 39, 53), step = Pick(i, 8, 10, 12);
            int start = total / step * step;
            return new($"照片从 0 编号，共 {total} 张，每页最多 {step} 张。切片 [a, b) 保留 a，不保留 b。不能越过末尾。",
                "最后一页要取哪个区间？", $"[{start}, {total})", $"[{start}, {total - 1})", $"[{start + 1}, {total})",
                "最后一张的编号比总数少 1。区间的右边再往后挪一格。",
                $"前 {total / step} 页占了 {start} 张。最后一页从 {start} 到 {total - 1}，写作 [{start}, {total})，共 {total - start} 张。",
                "半开区间的长度是右端减左端。把上一页的右端直接用作下一页的左端，就不会漏图。");
        });
        yield return new("cook", 1, "锅里的水少了一点", "比例与固定损耗", i =>
        {
            int rice = Pick(i, 150, 180, 220), loss = 20 + 5 * i;
            return new($"小麦这口锅每次会蒸发 {loss} 克水。按她试过的配方，每 100 克干米最后要吸收 120 克水，锅里不留水。",
                $"这次煮 {rice} 克干米，按这个模型一开始要加多少水？",
                $"{rice * 12 / 10 + loss} 克", $"{rice * 12 / 10} 克", $"{rice * 12 / 10 - loss} 克",
                "把最后米吸收的和中途跑掉的分开算。",
                $"要吸收 {rice} × 1.2 = {rice * 12 / 10} 克，蒸发的 {loss} 克也来自锅里，起始共 {rice * 12 / 10 + loss} 克。",
                "固定损耗和跟分量一起变的部分要分开。换锅、换米后，先试一小份再估算。");
        });
        yield return new("cook", 2, "最后一个饭团", "整数约束", i =>
        {
            int rice = Pick(i, 560, 680, 780), filling = Pick(i, 115, 180, 157);
            int a = rice / 80, b = filling / 20, n = Math.Min(a, b);
            return new($"每个饭团要 80 克熟米和 20 克馅。柜台还剩 {rice} 克熟米、{filling} 克馅。",
                "不改大小，最多能捏几个完整的？", $"{n} 个", $"{Math.Max(a,b)} 个", $"{n - 1} 个",
                "分别算米和馅各够做几个，任何一份材料都不能透支。",
                $"米够 {a} 个，馅够 {b} 个。取较小的 {n}，最后剩米 {rice - n * 80} 克、馅 {filling - n * 20} 克。",
                "整套产品看最先用完的材料。余量不够一整套时，不要把小数四舍五入。");
        });
        yield return new("cook", 3, "一筐果肉能用多少", "净料率", i =>
        {
            int clean = Pick(i, 75, 80, 90), n = 5 + i;
            return new($"试切时，每 100 克整果能留下 {clean} 克果肉。今天要用 {clean * n} 克果肉，按相同比例估算。",
                "应准备多少克整果？", $"{100 * n} 克", $"{clean * n} 克", $"{clean * n + 100 - clean} 克",
                "净料率 = 可用部分 ÷ 整果。要找的是分母。",
                $"{clean * n} ÷ {clean}% = {100 * n} 克。也可以数一数：需要 {n} 份 {clean} 克的净果肉，每份从 100 克整果里来。",
                "试切只是样本。品种或成熟度不同，实际净料率可能改变。");
        });
        yield return new("cook", 4, "便当的出锅顺序", "并行与关键路径", i =>
        {
            int pot = 18 + i * 3, pan = 10 + i, box = 4 + i;
            return new($"米饭要 {pot} 分钟，配菜要 {pan} 分钟。两口锅同时开火，各自独立。两样都好后，统一装盒还需 {box} 分钟。",
                "从开火到装完，最少要多久？", $"{pot + box} 分钟", $"{pot + pan + box} 分钟", $"{pot} 分钟",
                "两口锅重叠的时间只算一遍，装盒不能提前。",
                $"配菜先好，仍要等到第 {pot} 分钟。之后装盒 {box} 分钟，最短用时 {pot + box} 分钟。",
                "想再省一分钟，应先缩短煮饭或装盒的时间。配菜再快也改变不了等待。");
        });
        yield return new("art", 1, "灯下的半透明色片", "按通道混色", i =>
        {
            int baseValue = 40 + 20 * i, top = 200, opacity = Pick(i, 25, 50, 75);
            int result = (baseValue * (100 - opacity) + top * opacity) / 100;
            return new($"插画练习把这一通道的数值当线性强度。底色 {baseValue}，前景 {top}，前景不透明度 {opacity}%。输出取两者的加权平均。",
                "叠完后这个通道是多少？", $"{result}", $"{top * opacity / 100}", $"{baseValue + top * opacity / 100}",
                "前景占多少，底色就只剩下互补的比例。",
                $"{top} × {opacity}% + {baseValue} × {100 - opacity}% = {result}。不能把整份底色再加上去。",
                "这是线性混合的练习。真实软件的色彩空间和混合模式不同，吸管读数未必一样。");
        });
        yield return new("art", 2, "画面里的路灯", "单点透视", i =>
        {
            int size = 96 + 24 * i, times = i + 2;
            return new($"两根路灯一样高，镜头保持水平。按针孔成像模型，画上高度与沿镜头方向的深度成反比。近处的灯高 {size} 像素。",
                $"另一根灯的深度是它的 {times} 倍，画多高？", $"{size / times} 像素", $"{size * times} 像素", $"{size - times} 像素",
                "远处的灯应该更小。想想哪一种算法会让高度和深度的乘积不变。",
                $"把深度乘 {times}，就要把高度除以 {times}。{size} ÷ {times} = {size / times} 像素。",
                "相同实物的投影高度可以用来检查透视。灯杆倾斜、机位俯仰时，先检查这个简化模型还能不能用。");
        });
        yield return new("art", 3, "褪色的海报", "视觉编码", i =>
        {
            var role = Pick(i, "开往灯塔和花房的两条线", "两种不同票价", "两个入口的队伍");
            return new($"一张海报只用红绿两色区分{role}，旧复印机把它们印成了同一种灰。尺寸不能加大。",
                "哪种修改最能让黑白版也读得懂？", "颜色之外再加实线、虚线和文字标签", "只把两种颜色的饱和度调高", "把图例挪到右上角",
                "把色彩这一层拿掉，看看信息还剩下几种线索。",
                "实线、虚线和文字不依赖色相。复印后即便只剩灰色，也能沿着线型和标签辨认。",
                "用两种独立线索讲同一件重要的事。画好以后试一次缩小和灰度预览。");
        });
        yield return new("art", 4, "翻页小动画", "帧率与停留", i =>
        {
            int fps = Pick(i, 12, 24, 30), seconds = i + 2, hold = Pick(i, 2, 3, 5);
            return new($"短片每秒 {fps} 帧，长 {seconds} 秒。每幅新画连续显示 {hold} 帧，画面不复用。",
                "需要画多少幅？", $"{fps * seconds / hold} 幅", $"{fps * seconds} 幅", $"{fps * seconds * hold} 幅",
                "先算时间轴有多少格，再把连续几格圈成一幅。",
                $"共有 {fps} × {seconds} = {fps * seconds} 帧，{hold} 帧共用一幅，需 {fps * seconds / hold} 幅原画。",
                "播放帧率和每秒新画的张数是两个数。让一幅画多停留几格，就能做出顿一下的节奏。");
        });
        yield return new("music", 1, "雨声里的四拍", "速度与时长", i =>
        {
            int bpm = Pick(i, 60, 96, 120), bars = Pick(i, 8, 12, 15);
            return new($"秋弦给一段四四拍标了每分钟 {bpm} 个四分音符。每小节四拍，共 {bars} 个完整小节，没有额外停顿。",
                "按这个速度从头弹到尾要多久？", $"{bars * 4 * 60 / bpm} 秒", $"{bars * 4} 分钟", $"{bars * 4 * 60 / bpm / 2} 秒",
                "总拍数除以每分钟的拍数，得到分钟数。再乘 60 换算成秒。",
                $"一共 {bars} × 4 = {bars * 4} 拍。用总拍数除以每分钟的拍数，再换成秒：{bars * 4} ÷ {bpm} × 60 = {bars * 4 * 60 / bpm} 秒。",
                "速度决定每一拍有多长，拍号告诉你每小节怎么分组。");
        });
        yield return new("music", 2, "三和弦少了哪一音", "音程结构", i =>
        {
            int root = Pick(i, 48, 55, 60);
            return new($"琴键按半音连续编号。此处的大三和弦从根音向上先走 4 个半音，再走 3 个半音。根音编号 {root}。",
                "从低到高，应按哪三键？", $"{root}、{root + 4}、{root + 7}", $"{root}、{root + 3}、{root + 7}", $"{root}、{root + 4}、{root + 8}",
                "最后的 3 个半音是从中间那一键出发。",
                $"先到 {root} + 4 = {root + 4}，再加 3 到 {root + 7}。把 4 和 3 交换，最外两音不变，中间一音会下降。",
                "把两个和弦的根音对齐，听中间那个音如何改变和弦色彩。");
        });
        yield return new("music", 3, "重复乐句的回声", "延时与拍点", i =>
        {
            int bpm = Pick(i, 75, 100, 120), ms = 60000 / bpm;
            return new($"小提琴每分钟走 {bpm} 个四分音符。秋弦想让回声隔一个八分音符出现，按均分节拍算。",
                "延时应设多少毫秒？", $"{ms / 2} 毫秒", $"{ms} 毫秒", $"{ms * 2} 毫秒",
                "一分钟是 60000 毫秒。一个八分音符正好占半拍。",
                $"每个四分音符持续 60000 ÷ {bpm} = {ms} 毫秒，八分音符用一半，也就是 {ms / 2} 毫秒。",
                "切换曲速后要重新算延时，或者直接让延时跟随节拍。");
        });
        yield return new("music", 4, "港口录音占多少地方", "未压缩 PCM", i =>
        {
            int khz = Pick(i, 24, 32, 48), sec = i + 4;
            return new($"两声道各自每秒采样 {khz} 000 次，每个采样值占 2 字节。录 {sec} 秒，不压缩，不计文件头。1 kB 按 1000 字节算。",
                "原始数据占多少 kB？", $"{khz * sec * 4} kB", $"{khz * sec * 2} kB", $"{khz * sec * 8} kB",
                "每个采样时刻有左、右两个数，每个占 2 字节。",
                $"{khz} 000 × 2 声道 × 2 字节 × {sec} 秒，除以 1000，得到 {khz * sec * 4} kB。",
                "先拆成「每秒多少时刻、每时刻几个值、每个值多大」。压缩后的文件不能直接套这个式子。");
        });
    }
}
