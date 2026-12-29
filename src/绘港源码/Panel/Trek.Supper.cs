namespace PetNest.Harbor;

internal static partial class Trek
{
    sealed record Dish(string Recipe, string Guest, int Queue, int Yield, int Pot, int Work, string Request, string Prep);
    static readonly Dish[] Meals=
    [
        new("青葱烩饭","卸货班",13,7,9,13,"扛箱子的人得轮着来，第一拨吃完，第二拨的碗还不能凉。","把葱白煨软，葱绿留到盛饭时再放"),
        new("南瓜浓汤","换盆组",9,5,7,12,"长桌上全是育苗盘，午饭得用能单手端走的小搪瓷杯。","把烤过的瓜肉压进汤里，用烤籽收尾"),
        new("芝麻卷饼","裱伞匠",8,5,6,13,"扎伞线容易沾油，师傅要了厚一点的饼皮和两层纸。","折起饼底，把芝麻酱包在内层"),
        new("苹果面包布丁","出炉班",11,6,8,15,"架上的隔夜面包片厚薄不一，先切成一样大的小块。","把苹果丁塞进面包缝，分两次淋蛋奶液"),
        new("蘑菇炖面","修桥队",15,8,11,14,"修桥的人从两岸过来。靠下游的那桌要晚一刻钟。","分装面和汤，最后浇上煎过的蘑菇"),
        new("海苔饭卷","换灯班",7,4,6,12,"岛上交班只停一小会儿，午饭要能装进工作服口袋。","把饭压成薄层，在封口处留一道空白"),
        new("豆腐盖饭","印刷间",10,6,7,12,"印刷间没有水池，空饭盒要跟下一车纸一起回收。","把卤汁收稠，盒盖扣紧前擦净四边"),
        new("杂蔬锅贴","赶集摊主",17,9,10,16,"摊主们凑过来点菜，有人专门要底下那片脆边。","给锅贴之间留点缝，整盘倒扣保住脆底"),
        new("栗子焖饭","仪器组",8,5,9,15,"值守的人把一张手绘地图压在锅盖下，标出了送饭的小门。","掀盖拌松栗子饭，把窗边那份单独装好"),
        new("番茄焗豆","修复室",12,7,8,14,"库房里不许带吃的，修复室在院子里拼了两张桌子。","用面包片垫底，焗豆的汁刚好浸到中间"),
        new("芋头咸粥","分拣台",14,8,10,14,"分拣线不能同时停，前台借了五只带盖碗。","芋头分两次下锅，留一半完整的块"),
        new("卷心菜炒面","检修库",16,9,9,13,"站务员借来一排饭盒，检修库那边还有两位临时代班。","先盛出面条，再把脆菜梗铺在最上面")
    ];

    // 小锅先保底，大锅在五处共用，试算每个摊位的第二批。多出的份数不抵别处的缺口。
    static CircuitSheet Cart(int index,bool alt,int[] area)
    {
        var path=Walk(area);
        int delta=Edition(index).Delta, volume=index/6%12;
        int spare=area.Sum(x=>Meals[x].Pot)*3/5+(volume is 4 or 5 or 9 or 10?delta:0);
        Dish Menu(int k)
        {
            var x=Meals[k];
            int change=volume switch{
                1 or 11=>delta, 2 when Sites[k].Y>=55=>delta,
                3 when Sites[k].Y<50=>delta,6 when Sites[k].Y>=50=>delta,
                8 when x.Queue>10=>delta,_=>0
            };
            return x with {Queue=x.Queue+change,Yield=x.Yield+(volume==7 && x.Queue>10?1:0)};
        }
        Dish[] menu=Array.ConvertAll(path,Menu);
        int best=int.MaxValue, used=0, extra=0, served=0, waste=0, demand=0;
        int packs(int mask,int i)=>(mask>>i&1)+1;
        for(int mask=0;mask<32;mask++)
        {
            int pot=0, guests=0, left=0, total=0, gap=0;
            for(int i=0;i<5;i++)
            {
                var dish=menu[i];
                int n=packs(mask,i);
                int boxes=dish.Yield*n;
                pot+=(n-1)*dish.Pot;
                total+=dish.Queue;
                guests+=Math.Min(dish.Queue,boxes);
                left+=Math.Max(0,boxes-dish.Queue);
                gap=Math.Max(gap,dish.Queue-boxes);
            }
            if(pot>spare) continue;
            int loss=alt ? 9*left+4*(total-guests)+gap*2 : 16*(total-guests)+left+gap*2;
            int cost=loss*32+pot;
            if(cost>=best) continue;
            best=cost; used=pot; extra=mask; served=guests; waste=left; demand=total;
        }
        var proof=new string[5];
        var legs=new FieldStop[5];
        for(int i=0;i<5;i++)
        {
            var dish=menu[i];
            int n=packs(extra,i);
            int gap=dish.Queue-dish.Yield*n;
            string note=gap==0?"刚好分完":gap>0?$"另有 {gap} 人领了餐券":$"余 {-gap} 份";
            string take=$"{dish.Recipe} · {n} 锅，{note}";
            proof[i]=$"{dish.Guest}　{dish.Queue} 人，{dish.Yield} 份 × {n} 锅　{note}";
            legs[i]=Step(path,i,dish.Work+(n-1)*dish.Pot,dish.Prep,dish.Request,take,
                $"{dish.Request}{dish.Prep}。{dish.Guest}报了 {dish.Queue} 人，做了 {n*dish.Yield} 份{dish.Recipe}，{note}。");
        }
        return new(index,alt,$"共 {demand} 人，供餐 {served} 份，发券 {demand-served} 张，余 {waste} 份。加锅用了 {used}/{spare} 分钟。",legs,proof,best);
    }

    sealed record Take(string Voice, int Pulse, int Key, int Level);
    sealed record TrackPair(Take Close,Take Wide,string Note,string Listen);
    static readonly TrackPair[] Sampler =
    [
        new(new("滑轮的三连响",96,2,6),new("栈桥下的水",72,5,3),"吊钩停住以后，绳子还会在槽里弹三下。","等跳板收起，把话筒移到木桩背面"),
        new(new("喷壶的细响",84,7,4),new("风吹玻璃穹顶",60,0,2),"玻璃把脚步声送回来了，比铁架上滴下的水晚一点。","避开水柱，贴着走道录一遍尾音"),
        new(new("撑伞的脆响",108,4,6),new("竹篾的摩擦",88,9,3),"同一把伞慢慢开，响的是竹子；一下撑开，响的是绷紧的布。","在巷口和檐下各留一拍空白"),
        new(new("揉面落案",92,0,7),new("计时铃",120,7,5),"面团落下去有两声，第二声很闷，是案板弹回来。","把案板的重拍对到铃声前面"),
        new(new("桥索的低鸣",76,3,5),new("三层回声",64,8,4),"山壁把喊声拆开了，中间那一声反倒最清楚。","等最远的回声消失再停机"),
        new(new("齿轮咬合",100,6,6),new("岛背的浪",68,11,5),"塔顶的马达每转一圈都会停一下，海浪刚好填进空隙。","让转轴走满两圈，标下停顿"),
        new(new("压纸板",112,1,5),new("纸船蹭过石沿",78,5,2),"压纸板先碰到左边。站到另一头，前后两响的轻重就对调了。","把翻页的沙沙声留在最后"),
        new(new("秤砣落盘",124,9,8),new("风车木叶",90,2,4),"风车每转一周，有一片叶子会擦到旧木牌。","从木牌旁收一段匀速转动的声音"),
        new(new("穹顶开合",80,10,7),new("风向杯",116,0,3),"齿条的声音很长，掐头去尾，能听出两次换挡。","给每一次换挡做个剪辑标记"),
        new(new("索引抽屉",104,5,5),new("展厅脚步",70,10,3),"抽屉拉到头有一道毡垫，只在推回去的时候响。","开着相邻的抽屉，比较木箱共鸣"),
        new(new("邮戳落纸",128,8,7),new("邮袋滑架",84,3,4),"一叠信越盖越薄，最后几枚邮戳明显更亮。","截下最后八次落戳，保留纸张的底噪"),
        new(new("扳道器",118,11,8),new("过弯的车铃",94,4,5),"车铃在弯道那头响过一次，过站时又响了一次。","退到雨棚外，连着收下远近两声")
    ];

    static CircuitSheet Score(int index,bool alt,int[] area)
    {
        var path=Walk(area);
        Take Pick(int m,int i)=>(m>>i&1)==0?Sampler[path[i]].Close:Sampler[path[i]].Wide;
        int delta=Edition(index).Delta;
        int best=int.MaxValue, chosen=0, steps=0, mix=0;
        for(int mask=0;mask<32;mask++)
        {
            int shift=0,gain=0,cuts=0,production=0;
            for(int i=0;i<5;i++)
            {
                var left=Pick(mask,i);
                var right=Pick(mask,(i+1)%5);
                bool near=(mask>>i&1)==0;
                production+=delta switch
                {
                    >30=>Math.Abs(left.Pulse-delta),
                    -2 when near && i<2=>45, 3 when !near && i<3=>45,
                    5=>Math.Max(0,left.Level-5)*32, -5 when i>=3=>left.Level*12,
                    4=>Math.Max(0,4-left.Level)*35, -1 when i==2=>left.Level*16,
                    12 when i==4=>Math.Abs(left.Pulse-right.Pulse)*3,_=>0
                };
                int key=Math.Abs(left.Key-right.Key);
                shift+=Math.Abs(left.Pulse-right.Pulse);
                gain+=Math.Abs(left.Level-right.Level);
                cuts+=Math.Min(key,12-key);
            }
            int cost=alt ? Math.Abs(shift-132)+Math.Abs(gain-16)*7+cuts*2 : shift+gain*6+cuts*3;
            cost+=production;
            if(cost>=best) continue;
            best=cost; chosen=mask; steps=shift; mix=gain;
        }
        var proof=new string[5];
        var legs=new FieldStop[5];
        for(int i=0;i<5;i++)
        {
            var s=Sampler[path[i]]; var take=Pick(chosen,i);
            var prior=Pick(chosen,(i+4)%5);
            string mic=(chosen>>i&1)==0?"近轨":"远轨";
            string pass=prior.Level>take.Level ? "压低上一段的尾音" : prior.Level<take.Level?"推迟这一段的重拍":"在同一拍换轨";
            proof[i]=$"{mic} · {take.Voice}　{take.Pulse} 拍/分　响度 {take.Level}　{pass}";
            legs[i]=Step(path,i,14+Math.Abs(take.Pulse-prior.Pulse)/6,s.Listen,s.Note,$"留下{mic}的{take.Voice}",
                $"{s.Note}{s.Listen}。留下{take.Voice}，接在{prior.Voice}后面，{pass}。");
        }
        return new(index,alt,$"五段首尾相接。相邻节拍数相差合计 {steps}，响度起伏 {mix} 格。",legs,proof,best);
    }
}
