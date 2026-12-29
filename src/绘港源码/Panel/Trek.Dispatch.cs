namespace PetNest.Harbor;

internal static partial class Trek
{
    sealed record Parcel(string Item, int Window, int Weight, int Work, string Situation, string Op, string Relay);
    static readonly Parcel[] MailBags =
    [
        new("引水单",58,5,10,"第三根桥桩的水尺刚换过，图上的零点还在旧位置。","把验潮员签过字的水尺图钉在引水单后","交给回程的引水员"),
        new("种子单",126,3,14,"两批种子同名，蓝蜡封的那批要先送去试种。","按封蜡和采收地核对种子袋","留在温室的干燥柜"),
        new("伞样",106,2,12,"雨伞铺寄出的不是伞，是一卷标着接缝位置的样纸。","沿纸边垫上竹片，给伞样加固","改走不折件专柜"),
        new("订货联",76,4,11,"面粉车只等这一联。店里把临时加的半袋麦粉写在背面。","抄全正反两面的数量，核对磨坊戳记","托下趟空车捎回磨坊"),
        new("桥检簿",172,2,16,"两岸各有一枚桥章，少一枚都看不出是谁巡完了全程。","过桥补齐对岸的钢印","放进山口的巡查箱"),
        new("换班表",155,5,14,"守塔人的船一周换两次班，表上夹着一张临时调班条。","照调班条重排上下岛的名单","交给留岛值守的人"),
        new("版税回执",138,2,13,"一张回执夹在折页里，纸薄，正反两面的号都透了出来。","垫上黑卡，逐位抄清回执号","请印坊暂存到账房开门"),
        new("摊位凭条",66,4,10,"靠风车的摊位已分成两半，两张凭条却还写着同一个号。","在两联凭条上分清东摊和西摊","转到理事会补签"),
        new("观测底片",201,3,17,"底片盒比信封厚，不能进滚筒。外侧还画着一箭头。","照箭头把底片装进硬壳，贴手拣签","锁进观测台的待发柜"),
        new("借展单",181,3,15,"旧编号写在展托底下，借展单上却只有新号。","对照两版目录补一张索引","转给下一班库管"),
        new("远洋信",98,5,13,"船名重了一个字。邮戳上的港代码能把两条船分开。","凭港代码换掉错挂的邮袋牌","改随下一班远洋船寄出"),
        new("月票册",121,3,12,"电车改过线，旧票上有两站的名字已经对不上了。","把新旧站名对照表夹进票册","寄存在总站值班室")
    ];

    // 在全部可走的次序中比较加权误点和路程，封袋期限只计实际巡访分钟。
    static CircuitSheet PostRun(int index, bool alt, int[] area)
    {
        int delta=Edition(index).Delta;
        int Window(int k)
        {
            var bag=MailBags[k];
            bool changed=delta switch {
                -15 or -8 or 25=>bag.Weight>=4,
                -10 or 20 or 30 or -6=>bag.Weight<=3,
                -18=>Sites[k].Y>52,
                12=>bag.Weight>=3, -22=>Sites[k].X>=46, _=>true
            };
            return bag.Window+(changed?delta:0);
        }
        int best=int.MaxValue, totalLate=0, transit=0;
        int[] path=[];
        foreach(var order in Orders)
        {
            var p=Track(area,order);
            int clock=0,miss=0,late=0,travel=0;
            for(int i=0;i<5;i++)
            {
                var bag=MailBags[p[i]];
                travel+=Time(p,i);
                clock+=Time(p,i)+Sites[p[i]].Stop+bag.Work;
                int due=Window(p[i]);
                if(clock>due)
                {
                    miss++;
                    late+=(clock-due)*bag.Weight;
                }
            }
            int score=alt ? 32*travel+late+miss*40 : 3000*miss+late+travel;
            if(score>=best) continue;
            best=score; path=p; totalLate=miss; transit=travel;
        }
        int at=0;
        var proof=new string[5];
        var legs=new FieldStop[5];
        for(int i=0;i<5;i++)
        {
            int j=path[i];
            var bag=MailBags[j];
            at+=Time(path,i)+Sites[j].Stop+bag.Work;
            int spare=Window(j)-at;
            string solution=spare>=0 ? $"赶上原班，余 {spare} 分钟" : $"晚了 {-spare} 分钟，{bag.Relay}";
            proof[i]=$"{bag.Item}　{at} / {Window(j)} 分　{(spare>=0?"交接":"转寄")} · 急度 {bag.Weight}";
            legs[i]=Step(path,i,bag.Work,bag.Op,bag.Situation,$"{bag.Item} · {solution}",
                $"{bag.Situation}{bag.Op}。第 {at} 分钟到交接台，{solution}。");
        }
        return new(index,alt,$"原班交接 {5-totalLate} 袋，转寄 {totalLate} 袋。五段路共 {transit} 分钟。",legs,proof,best);
    }

    sealed record Seedling(string Species, string Plot, int Light, int Water, int Want, int Drink, int Capacity, string Hint, string Inspect);
    static readonly Seedling[] Nursery=
    [
        new("滨菊","旧船箱",8,3,8,4,14,"船板缝里总漏土。底下垫了块旧麻布，水还过得去。","把翘起的根团扶正"),
        new("铁线蕨","雾培架",4,9,3,9,16,"棚顶的遮阳帘收了一截，最外排的叶尖有点卷。","给细根留一层旧土"),
        new("酢浆草","檐下砖槽",3,5,6,5,20,"滴水线正好切过砖槽，左边湿，右边干。","按鳞茎大小分开装篮"),
        new("迷迭香","南墙陶盆",7,3,8,3,11,"靠烤炉的墙摸起来还温着。盆边那圈土比中间干得快。","去掉压在盆边的一段枯枝"),
        new("石菖蒲","溪边石池",3,10,4,10,18,"水面退下去一掌宽，石壁上留着一道青线。","照原来的水线给根茎做记号"),
        new("景天","背风石缝",9,2,9,2,9,"石缝里积得住沙，却留不住水。上一次的嫩芽都靠里长。","用浅盘托住贴地的枝条"),
        new("薄荷","渠旁木斗",5,8,6,8,24,"木斗底下钻出几根走茎，已经绕过隔板。","顺着节间把缠在一起的根拆开"),
        new("百里香","风车花台",7,4,8,3,15,"风车的影子扫过花台，只有正中那一格一直亮着。","给每丛枝条系上来源签"),
        new("虎耳草","台阶阴坡",4,5,4,7,13,"台阶下的落叶压得很实，掀开才见到细小的匍匐茎。","连着小株剪下匍匐茎"),
        new("玉簪","北窗深盆",2,7,3,7,12,"北窗只有短短一段散射光，盆土上盖着细树皮。","数清芽眼再把根丛分开"),
        new("鼠尾草","信箱长槽",6,4,7,4,17,"旧信箱改的花槽只有一头开孔，搬动后要先找平。","用纸圈护住新长的顶芽"),
        new("金盏菊","站台花带",8,6,7,5,22,"花带靠车道的一边落灰多，另一边刚补过土。","把已经现蕾的几株单独装箱")
    ];

    static CircuitSheet Beds(int index,bool alt,int[] area)
    {
        int volume=index/6%12;
        int lightAt(int k)=>Math.Clamp(Nursery[k].Light+(volume switch {
            1 when Sites[k].X<50=>-2, 2 when Sites[k].Y<48=>2,
            5 when Sites[k].Y<=40=>-1, 6 when Sites[k].X<=46=>1,
            10 when Sites[k].Y>=55=>3, _=>0 }),1,10);
        int waterAt(int k)=>Math.Clamp(Nursery[k].Water+(volume switch {
            3 when Sites[k].Y>=55=>-3, 4 when Sites[k].X>50=>3, 5 when Sites[k].Y<=40=>1,
            9 when Sites[k].Y>=60=>-2, _=>0 }),1,10);
        int roomAt(int k)=>Nursery[k].Capacity+(volume switch {
            7 when Nursery[k].Capacity>=16=>-4,8 when Nursery[k].Capacity<16=>4,_=>0});
        int sent(int k)=>Nursery[k].Capacity-(volume==11?1:0);
        int dry(int i,int j)=>Math.Max(0,Nursery[i].Drink-waterAt(j));
        int shade(int i,int j)=>Math.Abs(Nursery[i].Want-lightAt(j));
        int wet(int i,int j)=>Math.Max(0,waterAt(j)-Nursery[i].Drink);
        int cost(int i,int j)=>shade(i,j)*(alt?2:8)+dry(i,j)*(alt?9:2)+wet(i,j)*3+Link(i,j).Minutes/4+Math.Max(0,sent(i)-roomAt(j));
        int score(int[] p)=>Enumerable.Range(0,5).Sum(i=>cost(area[i],area[p[i]]));
        var best=Exchanges.MinBy(score)!;
        var proof=new string[5];
        int sum=0,light=0,water=0;
        int[] path=Walk(area);
        var legs=new FieldStop[5];
        for(int i=0;i<5;i++)
        {
            int a=path[i], b=area[best[Array.IndexOf(area,a)]];
            var plant=Nursery[a]; var bed=Nursery[b];
            string change=plant.Want==lightAt(b)?"光照正好":plant.Want<lightAt(b)?$"遮去 {shade(a,b)} 格光":$"补 {shade(a,b)} 格光";
            string drink=dry(a,b)>0?$"补水 {dry(a,b)} 格":wet(a,b)>0?$"排水 {wet(a,b)} 格":"湿度合适";
            int count=Math.Min(sent(a),roomAt(b));
            sum+=count;light+=shade(a,b);water+=dry(a,b);
            string move=$"{plant.Species} → {Sites[b].Short}的{bed.Plot}";
            proof[i]=$"{count} 株{move}　{change}，{drink}";
            legs[i]=Step(path,i,13+plant.Capacity/5,plant.Inspect,plant.Hint,move,
                $"{plant.Hint}{plant.Inspect}，挑出 {count} 株{plant.Species}送到{Sites[b].Short}的{bed.Plot}。{change}，{drink}。");
        }
        return new(index,alt,$"{sum} 株换了床。五处合计调光 {light} 格，另补水 {water} 格。",legs,proof,score(best));
    }
}
