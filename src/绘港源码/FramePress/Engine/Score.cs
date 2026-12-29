using System.IO;
using System.Globalization;
using System.Text;

namespace PetNest.Frames;

internal sealed record Clip(string Id,string Title,string Group,string Cue,string Motion,string Prop,int Beats,int Length,int Ms,int Seed)
{
    internal string Key=>Id+" · "+Title;
    internal bool Meal=>Motion=="eat" || Group=="饭桌" || Prop is "dumpling" or "leaf";
    internal bool Core=>Cue!="-";
    internal int Duration=>Ms*Length;
}

// 每行是一段有独立节拍和道具的动作。cue 与 LocalPack.Binding 对齐，附加片段按编号点播。
internal static class Repertoire
{
    const string Parts="""
057 待机 呼吸 idle rest none 1 32 100
002 四处张望 日常 look turn look 1 24 90
020 散步 日常 walk walk tracks 2 20 75
097 被提起 日常 drag carry wind 2 20 75
079 摸摸头 日常 pat tuck hearts 1 24 85
086 说话 交谈 talk speak voice 3 24 75
053 伏案打工 当班 work type desk 4 32 70
103 随手记 当班 log write memo 3 30 75
012 调试程序 当班 code type screen 5 30 70
054 翻书学习 当班 study read pages 1 32 95
050 拉琴 当班 music bow violin 2 32 80
055 整理卷宗 当班 focus file folders 2 28 90
028 午饭 饭桌 eat eat lunch 2 28 90
017 午睡 日常 sleep nap bed 1 36 120
016 转魔方 游艺 play tap cube 3 30 80
018 去旅行 日常 travel walk trip 2 24 80
077 招手问好 交谈 welcome wave greeting 2 24 85
056 收工庆祝 当班 reward leap confetti 1 28 75
051 班前巡视 当班 - turn list 1 28 100
052 遇到难题 当班 - sigh sweat 1 30 100
100 伸个懒腰 日常 - stretch rays 1 32 95
045 打哈欠 日常 - yawn yawn 1 30 110
102 轻快摇摆 交谈 - dance star 2 24 75
095 吓了一跳 交谈 - startle bang 1 24 75
081 害羞 交谈 - blush mirror 1 28 95
065 暖暖的拥抱 交谈 - hug heart 1 30 100
058 哼小调 日常 - hum notes 2 32 90
019 敲敲桌面 日常 - tap knock 2 20 85
022 小车来回跑 游艺 - turn car 1 32 90
061 放陀螺 游艺 - spin top 3 30 70
044 吹笛子 游艺 - hum flute 2 32 80
090 荡秋千 游艺 - swing seat 1 32 75
105 吹泡泡 游艺 - hum bubbles 1 32 90
001 下一步棋 游艺 - tap board 1 28 95
064 摇扇纳凉 时令 - wave fan 3 30 75
070 放风筝 时令 - fly kite 1 36 85
000 抛接彩球 游艺 - juggle balls 3 36 65
003 望月 时令 - gaze moon 1 36 120
004 旋步 游艺 - spin ribbon 1 28 75
005 空口袋 钱包 - sigh empty 1 30 90
006 还差一点 钱包 - read coins 1 30 90
007 找零钱 钱包 - turn purse 2 28 85
008 数钱 钱包 - file count 3 30 75
009 记账 钱包 - write ledger 2 28 90
010 存满一罐 钱包 - leap jar 2 32 85
011 偷吃被发现 饭桌 - startle cookie 1 32 80
013 写春联 时令 - write scroll 3 36 85
014 变出一朵花 游艺 - bloom sprout 1 36 85
015 林间散步 游艺 - walk birds 2 28 90
021 跳起来接星星 游艺 - leap falling 1 26 80
023 蹲一下 日常 - squat pebbles 1 24 90
024 放飞纸鸽 游艺 - fly dove 1 36 80
025 踏着拍子 游艺 - dance beat 4 32 65
026 嚼字块 饭桌 - eat letters 2 32 80
027 快融化的冰棒 饭桌 - eat ice 3 30 75
029 剥蟹 饭桌 - tap crab 2 32 90
030 烤年糕 时令 - eat cake 1 30 105
031 早饭 饭桌 - eat toast 1 24 100
032 晚饭 饭桌 - eat dinner 2 34 90
033 吃汤圆 时令 - eat riceballs 2 32 90
034 添白饭 饭桌 - file rice 2 28 90
035 拆粽子 时令 - tap leaf 2 30 80
036 糖葫芦 饭桌 - eat fruit 2 32 85
037 腊八粥 时令 - eat porridge 1 32 110
038 切西瓜 饭桌 - eat melon 2 32 80
039 菊花糕 时令 - eat chrys 1 30 110
040 吃长面 饭桌 - eat noodles 1 36 95
041 吃青团 时令 - eat green 2 30 95
042 包饺子 时令 - type dumpling 3 30 85
043 充气球 游艺 - hum balloon 1 32 95
046 滚雪球 时令 - tap snowman 2 36 90
047 零食袋 饭桌 - eat chips 3 33 75
048 行礼 日常 - bowdown petals 1 30 90
049 转个圈 游艺 - spin orbit 1 32 70
059 翻牌魔术 游艺 - wave cards 2 28 80
060 梦里惊醒 日常 - startle alarm 1 32 90
062 拆礼物 日常 - bloom gift 1 32 90
063 登高看菊 时令 - gaze daisies 1 36 95
066 收红包 时令 - leap envelope 1 28 85
067 放天灯 时令 - fly lantern 1 36 95
068 放河灯 时令 - bowdown boat 1 36 100
069 看烟花 时令 - gaze fireworks 2 36 85
071 挑围巾 日常 - turn fabric 1 32 90
072 出门前 日常 - file keys 1 24 90
073 晨起刷牙 日常 - hum brush 4 28 70
074 吃火锅 饭桌 - eat pot 2 32 90
075 起床 日常 - stretch dawn 1 36 95
076 说再见 交谈 - wave goodbye 3 30 85
078 打招呼 交谈 - bowdown bell 1 26 90
080 看向这边 交谈 - turn question 1 30 85
082 玩水 游艺 - wave splash 2 32 75
083 差一点就赢 游艺 - startle pad 1 32 80
084 踩水花 游艺 - jump ripple 2 32 70
085 发呆自语 交谈 - speak think 2 30 100
087 边擦边聊 交谈 - wipe cloth 2 28 85
088 穿线 时令 - read thread 1 32 90
089 舞狮 时令 - dance drums 2 28 80
091 幽灵派对 时令 - swing ghost 2 32 80
092 看浪头 时令 - jump wave 1 32 85
093 蝴蝶绕圈 时令 - turn butterfly 1 36 85
094 小跑 日常 - walk run 3 30 60
096 落叶堆 时令 - squat leaves 1 36 80
098 挂彩灯 时令 - stretch tree 1 36 95
099 讨糖 时令 - juggle pumpkin 2 32 80
101 踢毽子 游艺 - jump shuttle 2 30 75
104 摇木马 游艺 - swing horse 2 32 80
""";
    internal static readonly Clip[] Legacy=Parts.Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(row=>
    {
        var t=row.Trim().Split(' ');
        int I(int i)=>int.Parse(t[i],CultureInfo.InvariantCulture);
        return new Clip("a"+t[0],t[1],t[2],t[3],t[4],t[5],I(6),I(7),I(8),I(0));
    }).ToArray();
    static Clip Direct(Clip c)
    {
        (int frames,int ms)=c.Cue switch
        {
            "idle"=>(52,86),"look"=>(52,70),"walk"=>(36,58),"drag"=>(44,65),
            "pat"=>(48,72),"talk"=>(56,66),"work"=>(80,64),"log"=>(64,66),
            "code"=>(72,62),"study"=>(72,73),"music"=>(72,69),"focus"=>(68,70),
            "eat"=>(72,69),"sleep"=>(72,91),"play"=>(60,66),"travel"=>(56,65),
            "welcome"=>(60,64),"reward"=>(56,67),
            _ when c.Group=="饭桌"=>(60,72),
            _ when c.Motion is "walk" or "dance" or "spin"=>(44,61),
            _ when c.Motion is "juggle" or "swing" or "gaze"=>(60,73),
            _=>(48,70)
        };
        return c with{Length=frames,Ms=ms};
    }
    internal static readonly Clip[] All=Legacy.Select(Direct).ToArray();
    internal static readonly Clip[] Main=All.Where(x=>x.Core).ToArray();
    internal static Clip One(string id)=>All.SingleOrDefault(x=>x.Id==id)??throw new InvalidDataException("没有这个动作编号。请查看动作表。");
    internal static Clip[] Select(string mode)=>mode switch {"all"=>All,"core"=>Main,_=>[One(mode)]};
    internal static string Tsv()
    {
        var data=new StringBuilder("动作编号\t动作名\t分类\t自动绑定\t动作组\t运动\t道具\t总帧数\t标准单帧毫秒\t标准时长毫秒\n");
        foreach(var c in All)data.AppendLine($"{c.Id}\t{c.Title}\t{c.Group}\t{c.Cue}\t{Map.Group(c)}\t{c.Motion}\t{c.Prop}\t{c.Length}\t{c.Ms}\t{c.Duration}");
        return data.ToString();
    }
}
