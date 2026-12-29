using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace PetNest.Harbor;

internal sealed record Sum(string Key,string Title,string Question,string Unit,int Result,string Tip,string Proof)
{
    public bool Read(string text,out int value)
    {
        string input=text.Trim().Normalize(NormalizationForm.FormKC).Replace('−','-');
        return int.TryParse(input,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out value);
    }
}

// 已知条件随题目保留。答案和推导取自同一组数值，不消费精力，也不发放工资。
internal static class Chalk
{
    internal static Sum[] Problems(string subject,int seed)
    {
        var r=new Random(seed);
        int N(int lo,int hi)=>r.Next(lo,hi+1);
        switch(subject)
        {
            case "code":
            {
                int head=N(1,95),len=N(4,42),part=N(1,9),a=N(5,31),b=N(3,25),end=N(2,8);
                return [
                    new("code.5","定位分片",$"索引从 0 开始。跳过 {head} 条记录后，每 {len} 条切成一片。第 {part} 片按 [起点, 终点) 表示，终点填多少？","",head+len*part,
                        "第一片从跳过的条数开始，终点不属于该片。",$"终点 = {head} + {len} × {part} = {head+len*part}。最后一条的索引是 {head+len*part-1}。"),
                    new("code.8","算最短工期",$"下载用 {head} 秒，完成后可同时解包和建立索引，分别用 {a} 秒和 {b} 秒。两者完成后校验 {end} 秒。资源充足，最快多久结束？","秒",head+Math.Max(a,b)+end,
                        "同时进行的两个步骤只用等到较慢的那个结束。",$"{head} + max({a}, {b}) + {end} = {head+Math.Max(a,b)+end} 秒。")];
            }
            case "cook":
            {
                int flour=N(3,30)*100,ratio=N(57,82),brine=N(4,45)*25,fold=N(2,6),baseRate=N(2,4);
                return [
                    new("cook.5","按面粉算水量",$"面粉 {flour} 克，烘焙百分比中的加水率为 {ratio}%。不使用其他液体，要称多少水？","克",flour*ratio/100,
                        "烘焙百分比以面粉质量为 100%。",$"{flour} × {ratio}% = {flour*ratio/100} 克。分母是面粉质量，不是面团总重。"),
                    new("cook.7","调整浓度",$"有 {brine} 克盐水，盐的质量分数为 {fold*baseRate}%。只加清水，降到 {baseRate}% 需加多少水？","克",brine*(fold-1),
                        "盐的质量不变。先求稀释后的总质量，再扣掉原来的量。",$"浓度变成原来的 1/{fold}，总质量要变成 {fold} 倍。加水 {brine} × ({fold} − 1) = {brine*(fold-1)} 克。")];
            }
            case "art":
            {
                int width=N(84,250),bleed=N(2,6),dpi=N(10,24),pause=N(2,12);
                return [
                    new("art.5","给明信片留出血",$"成品宽 {width} 毫米，印厂要求每边留 {bleed} 毫米出血。原稿宽度至少是多少？","毫米",width+bleed*2,
                        "尺寸线之外，左边和右边各加一段。",$"{width} + 2 × {bleed} = {width+bleed*2} 毫米。安全区在裁切线以内，不增加画布宽度。"),
                    new("art.8","保留停顿",$"原动画每秒 {dpi} 帧，回头的姿势持续 {pause} 帧。改用每秒 {dpi*3} 帧，停顿时间不变，同一姿势应持续几帧？","帧",pause*3,
                        "先把原来停留的帧数换算成秒。",$"{pause} ÷ {dpi} × {dpi*3} = {pause*3} 帧。每秒帧数翻到三倍，停留帧数也要变成三倍。")];
            }
            case "music":
            {
                int bpm=N(6,18)*10,bars=N(2,12),meter=N(2,5),ms=N(2,25),rate=4*N(4,12);
                return [
                    new("music.5","跟节拍器排时长",$"每分钟 {bpm} 拍，每小节 {meter} 拍。练习 {bars*bpm/10} 小节，没有停顿。合计用时多久？","秒",bars*meter*6,
                        "每拍用时为 60 除以每分钟的拍数。",$"{bars*bpm/10} × {meter} × 60 ÷ {bpm} = {bars*meter*6} 秒。"),
                    new("music.6","缓冲区延迟",$"每秒采样 {rate*1000} 次。单声道声卡每次攒够 {rate*ms} 个采样点再提交。填满一次缓冲区对应多少毫秒？","毫秒",ms,
                        "每秒的采样点数除以 1000 就是每毫秒的点数。",$"{rate*ms} ÷ {rate} = {ms} 毫秒。这只计算一个缓冲区，未加上其他处理时间。")];
            }
            case "garden":
            {
                int gap=N(8,25),edge=N(5,20),pots=N(3,14),length=2*edge+gap*(pots-1)+N(0,gap-1),rain=N(3,42),area=N(4,47);
                return [
                    new("garden.6","沿边排花盆",$"花槽长 {length} 厘米，首尾的花盆中心距端点至少各 {edge} 厘米。相邻两盆中心至少相隔 {gap} 厘米，最多放几盆？","盆",pots,
                        "扣除两头留空。能排下几个完整间隔，就能多放一盆。",$"可用长度 {length-2*edge} 厘米，可排 {pots-1} 个间隔，包括起点共 {pots} 盆。"),
                    new("garden.7","接雨水",$"水平接水面 {area} 平方米，降雨 {rain} 毫米，忽略损耗和溢出。水桶能接到多少升水？","升",rain*area,
                        "1 平方米上积水 1 毫米，体积是 1 升。",$"{area} × {rain} = {rain*area} 升。斜屋顶要用水平投影面积。")];
            }
            case "photo":
            {
                int hz=N(2,21)*50,speed=hz*N(2,16),k=N(4,12),edge=N(180,540)*k;
                return [
                    new("photo.5","估计拖影",$"镜头固定，海鸟在画面上匀速移动，每秒移过 {speed} 像素。曝光 1/{hz} 秒，位移有多少像素？","像素",speed/hz,
                        "像素位移等于画面中的速度乘以曝光时间。",$"{speed} ÷ {hz} = {speed/hz} 像素。不必换算海鸟的实际飞行速度。"),
                    new("photo.7","给横幅裁图",$"一张宽 {edge} 像素的横图要裁成 {k}:3 的宽高比，保留全部宽度，高度足够。成品高多少？","像素",edge*3/k,
                        "先求宽度每一份对应多少像素。",$"高 = {edge} ÷ {k} × 3 = {edge*3/k} 像素。裁剪不需要重采样。")];
            }
            case "words":
            {
                int month=N(1,12),a=N(1,15),b=N(a+2,28),books=N(25,80),paused=N(3,20);
                return [
                    new("words.5","读懂截止日",$"通知写着「自 {month} 月 {a} 日起至 {month} 月 {b} 日止，首尾两日均可借阅」。不另设休息日。开放几天？","天",b-a+1,
                        "把开始和结束设成同一天，试试公式是否能得到 1。",$"{b} − {a} + 1 = {b-a+1} 天。「含当日」决定了最后要不要加一。"),
                    new("words.7","限定词的范围",$"馆员说：「这 {books} 本书中，除了 {paused} 本正在修补，其余都已上架。」根据这句话，至少能确定有几本已上架？","本",books-paused,
                        "只统计「其余」覆盖的范围。",$"已明确上架的是 {books} − {paused} = {books-paused} 本。没有给出修补完成的日期，不能据此推断何时全部上架。")];
            }
            case "astro":
            {
                int degree=N(1,11),minute=N(1,59),sec=N(0,59),from=N(245,359),to=N(1,90);
                return [
                    new("astro.5","把角距记成角秒",$"星图上两点的角距离为 {degree}°{minute}′{sec}″。每度 60 角分，每角分 60 角秒。换成角秒是多少？","角秒",degree*3600+minute*60+sec,
                        "度与角秒之间隔着两级六十进制。",$"{degree} × 3600 + {minute} × 60 + {sec} = {degree*3600+minute*60+sec} 角秒。"),
                    new("astro.7","转动寻星镜",$"方位角从正北起顺时针增加。现在指向 {from}°，目标在 {to}°。顺时针第一次到达目标，需要转几度？","度",360-from+to,
                        "先算到正北还有多少度，再从 0° 接着走。",$"360° − {from}° + {to}° = {360-from+to}°。不能直接取两个读数之差的绝对值。")];
            }
            case "craft":
            {
                int n=N(3,16),length=N(21,74),cut=N(2,5),seam=N(5,18),height=N(100,320);
                return [
                    new("craft.5","算锯口损耗",$"把一根木条分成 {n} 段，每段净长 {length} 毫米。两端已齐，每刀损耗 {cut} 毫米，最后一段不再切。原木条需多长？","毫米",n*length+(n-1)*cut,
                        "只有相邻两段之间需要下刀。",$"成品共 {n*length} 毫米，另有 {n-1} 条锯缝。{n*length} + {n-1} × {cut} = {n*length+(n-1)*cut} 毫米。"),
                    new("craft.7","给布袋留缝份",$"布袋单片成品高 {height} 毫米。底部留 {seam} 毫米缝份，顶部卷边两次，每次折入 {cut*4} 毫米。裁片需多高？","毫米",height+seam+8*cut,
                        "顶部卷两次，折入长度也算两次。",$"{height} + {seam} + 2 × {cut*4} = {height+seam+8*cut} 毫米。")];
            }
            case "money":
            {
                int cost=N(30,200),gain=N(3,13),each=N(2,9),first=N(14,71),purchase=N(6,23),sold=N(1,first),damaged=N(1,5),total=(cost+gain-1)/gain;
                return [
                    new("money.5","市集保本线",$"摊位费 {cost} 贝壳。每件售价 {gain+each} 贝壳，售出一件才发生 {each} 贝壳成本。没有其他费用，最少卖几件可保本？","件",total,
                        "先看多卖一件能摊掉多少摊位费。件数只能取整数。",$"每件贡献 {gain} 贝壳。卖 {total-1} 件还差 {cost-(total-1)*gain} 贝壳，卖 {total} 件后结余 {total*gain-cost} 贝壳。"),
                    new("money.8","盘点仓库",$"期初有 {first} 箱，本周入库 {purchase} 箱，售出 {sold} 箱，另有 {damaged} 箱破损报废。没有其他进出，期末应有几箱？","箱",first+purchase-sold-damaged,
                        "把入库记为增加，销售和报废都记为减少。",$"{first} + {purchase} − {sold} − {damaged} = {first+purchase-sold-damaged} 箱。盘点实数与账面数的差额还需另查。")];
            }
            case "map":
            {
                int east=N(2,32),north=N(2,21),scale=N(1,9)*25,height=N(2,18),run=N(2,14);
                return [
                    new("map.7","街区最短路",$"从邮局到码头相差 {east} 格东西距离、{north} 格南北距离。每格 {scale} 米，只能沿方格边走，没有障碍。最短路有多少米？","米",(east+north)*scale,
                        "不能走对角线。东西和南北的格数都要走够。",$"({east} + {north}) × {scale} = {(east+north)*scale} 米。转弯的顺序不改变这条最短路的长度。"),
                    new("map.6","算平均坡度",$"坡道起点到终点的水平距离是 {100*run} 米，净升高 {height*run} 米。按高差除以水平距离，平均坡度为百分之几？","%",height,
                        "用水平距离作分母，不用斜面长度。",$"{height*run} ÷ {100*run} × 100% = {height}%。坡度百分数和坡角的度数并不相等。")];
            }
            case "nature":
            {
                int delta=N(1,80),mark=N(10,165),c=N(15,84);
                int[] values=[c,c-N(1,6),c-N(7,13),c+N(1,5),c+N(7,50)];
                r.Shuffle(values);
                string data=string.Join("、",values);
                return [
                    new("nature.5","对齐两把水尺",$"乙尺的零点比甲尺高 {delta} 厘米。两尺都向上读数，甲尺读到 {mark} 厘米。同一水面在乙尺上的换算读数是多少？可填负数。","厘米",mark-delta,
                        "把甲尺零点设为 0，乙尺零点就在上方。",$"水面相对乙尺零点的高度是 {mark} − {delta} = {mark-delta} 厘米。读数为负表示低于乙尺零点。"),
                    new("nature.6","找中间的观测值",$"五次观察记录的个体数分别是 {data}。这组数据的中位数是多少？","只",c,
                        "按大小重新排序，取第 3 个数。",$"排序为 {string.Join("、",values.Order())}。居中的是 {c}，极端的最大值不影响这个位置。")];
            }
            default:throw new ArgumentOutOfRangeException(nameof(subject));
        }
    }
}

public sealed partial class HarborPanel
{
    internal sealed class Calculation(Sum task)
    {
        internal readonly Sum Card=task;
        internal string Input="",Problem="";
        internal int Errors;
        internal bool Clue,Done,Explained;
    }
    Calculation? sum;
    readonly Dictionary<string,int> chalkRun=[];
    int chalkSeed=Random.Shared.Next();

    void OpenCalculation(string subject,string? key=null,bool rotate=false)
    {
        var items=Chalk.Problems(subject,unchecked(++chalkSeed));
        var next=key==null?items.FirstOrDefault(x=>book.Tides.Revisit.Contains(x.Key))??
            items.FirstOrDefault(x=>!book.Tides.Studies.Contains(x.Key))??items[0]:
            items.Single(x=>(x.Key==key)!=rotate);
        for(int retry=0;retry<12 && sum?.Card.Question==next.Question;retry++)
            next=Chalk.Problems(subject,unchecked(++chalkSeed)).Single(x=>x.Key==next.Key);
        exercise=answer=selection=null;
        seminar=Labs.ByKey[next.Key];
        sum=new(next);
        Go(1,"skill",subject);
    }

    void Calculate(Calculation slate,Seminar lesson)
    {
        list.Children.Clear();
        var item=slate.Card;
        var skill=lesson.Subject;
        title.Text=pet.Book.Skills[skill]+" · 动手算";
        hint.Text="填入整数，按 Enter 核对。答错或看过提示的题，独立答对一次就算复习完成。";
        var topics=Flow();
        foreach(var other in Chalk.Problems(skill,0))
            topics.Children.Add(Filter(other.Title,item.Key==other.Key,()=>
            {
                if(other.Key!=item.Key)OpenCalculation(skill,other.Key);
            },"chalk.tab."+other.Key));
        var back=Cmd("返回课程",()=>{sum=null;seminar=null;Refresh(false,"chalk.open");},id:"chalk.back");
        Add(new Pair(topics,back,222){Margin=new Thickness(0,0,0,9)});
        var body=Stack(IconRow(IconFor(skill),Text(lesson.Field,14,"Mint",true)),Rule(10),Text(item.Question,16,"Ink",true,0,15));
        if(!slate.Done && !slate.Explained)
        {
            var input=Chrome.EditBox(new TextBox{Width=122,Text=slate.Input,FontSize=16,MaxLength=14,VerticalContentAlignment=VerticalAlignment.Center});
            Name(input,"答案"+(item.Unit.Length>0?"，单位："+item.Unit:""),"chalk.value");
            var message=Text(slate.Problem,13,"Amber",true,4);
            message.Visibility=slate.Problem.Length==0?Visibility.Collapsed:Visibility.Visible;
            AutomationProperties.SetLiveSetting(message,AutomationLiveSetting.Polite);
            input.TextChanged+=(_,_)=>
            {
                slate.Input=input.Text;
                slate.Problem="";
                message.Visibility=Visibility.Collapsed;
            };
            var check=Cmd("核对",()=>
            {
                if(!list.IsAncestorOf(input) || slate!=sum || slate.Done || slate.Explained)return;
                if(!item.Read(input.Text,out int value))
                {
                    message.Text=slate.Problem="只填整数，单位已标在右侧。";
                    if(item.Unit.Length==0)message.Text=slate.Problem="请填整数。";
                    message.Visibility=Visibility.Visible;
                    input.SelectAll();
                    return;
                }
                slate.Done=value==item.Result;
                if(!slate.Done)
                {
                    slate.Errors++;
                    slate.Problem=$"{value}{item.Unit} 不对。";
                    slate.Input="";
                }
                bool independent=slate.Done && slate.Errors==0 && !slate.Clue;
                chalkRun[skill]=independent?chalkRun.GetValueOrDefault(skill)+1:0;
                book.Study(item.Key,slate.Done,independent);
                Refresh(true,slate.Done?"chalk.next":"chalk.value");
            },true,"chalk.submit");
            CommitOnEnter(input,check);
            var tools=Flow(input);
            if(item.Unit!="")Append(tools,Text(item.Unit,14,"Hint"));
            Append(tools,check);
            if(slate.Errors==0 && !slate.Clue)
                Append(tools,Cmd("提示",()=>{slate.Clue=true;Refresh(true,"chalk.value");},id:"chalk.tip"));
            else
                Append(tools,Cmd("看解法",()=>
                {
                    slate.Explained=true;
                    chalkRun[skill]=0;
                    book.Study(item.Key,false,false);
                    Refresh(true,"chalk.again");
                },id:"chalk.proof"));
            body.Children.Add(tools);
            body.Children.Add(message);
            if(slate.Clue || slate.Errors>0)
                body.Children.Add(Text(item.Tip,13,"Hint",false,5));
            input.CaretIndex=input.Text.Length;
        }
        else
        {
            string heading=(slate.Done?"答对了　":"答案　")+item.Result+item.Unit;
            int run=chalkRun.GetValueOrDefault(skill);
            if(run>=2)heading+=$"　连续答对 {run} 题";
            var mark=Text(heading,16,"Mint",true);
            AutomationProperties.SetLiveSetting(mark,AutomationLiveSetting.Polite);
            body.Children.Add(mark);
            body.Children.Add(Text(item.Proof,14,"Ink",false,8,12));
            var tools=Flow(Cmd("再算一题",()=>OpenCalculation(skill,item.Key),!slate.Done,"chalk.again"));
            Append(tools,Cmd("换个知识点",()=>OpenCalculation(skill,item.Key,true),slate.Done,"chalk.next"));
            Append(tools,Cmd("回到研习",()=>OpenLab(lesson),id:"chalk.lesson"));
            body.Children.Add(tools);
        }
        Add(Paper(body,17));
    }
}
