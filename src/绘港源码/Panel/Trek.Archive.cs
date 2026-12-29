namespace PetNest.Harbor;

internal static partial class Trek
{
    sealed record Leaf(string Object, string Copy, string Detail, string Op, int Before, int After, int Sequence, int Fold);
    static readonly Leaf[] Fragments=
    [
        new("渡船票","过海那天，我先在栈桥买了张回程不写日期的票。","票背有一层薄糨糊，背光看能见到半个页码。","描下水印外圈的断口",7,12,1,1),
        new("苗木签","那株小树没带走。园丁说，等它长过窗台再来量一次。","麻线穿过两层纸，外面的孔比里面大一圈。","把穿孔方向记在衬纸上",3,8,5,2),
        new("赊账页","伞匠把钱记在账上，叫我回来的时候再结。","装订线下面露出半个草写的字，和账本上的姓名不同。","用透明纸叠出被遮住的字",12,5,3,1),
        new("配方边角","口粮只剩一个硬面包，我用它换了隔壁学徒画的路线图。","油渍从页眉洇到页脚，纸边却还留着一条白线。","量出白边和装订口的距离",5,10,6,3),
        new("桥头便笺","吊桥断了一股绳，同行的人决定绕过山背。","铅笔字写到一半突然变粗，下面垫过另一张带折痕的纸。","沿折痕比对上一张留下的压印",8,2,7,2),
        new("值班日志","我在岛上借住了三天，白墙上刻着三条新潮线。","潮线旁边有两组针眼，其中一组后来被纸条补过。","分开标注原孔和补缀孔",10,3,2,3),
        new("试印页","印坊把我画的地图印了十二张，河的两岸恰好反过来。","试印页留着裁切十字，短边上还有一串反字。","借小镜子辨认反写的地名",2,11,10,4),
        new("摊位存根","一只空箱换了四支铅笔。往后的路，全靠它们记。","存根是沿尺边撕开的，撕口里夹着一点蓝色纤维。","用放大镜数一段撕口的齿数",11,6,4,4),
        new("坐标草图","我们从山顶重画海岸，远处的岬角比旧图多伸出一截。","坐标旁的数字擦过一次，笔尖却在纸背压出了沟。","从侧面打光，抄下原来的读数",6,1,8,5),
        new("收藏印","图交给馆员保管，她在空白处盖了一枚小小的鱼印。","红印缺了一条鱼尾，印泥在纸边的厚薄也不均匀。","把鱼印的边缘和对页残印拼齐",1,9,9,5),
        new("未寄的信","信的开头改了三遍，末尾只有一句：我坐下一班车回来。","信封舌上粘着一截书脊布，布纹斜着穿过封口。","对照布纹辨认信封原先朝向",9,4,11,6),
        new("末站车票","车停在旧街口。下车前，我把车票夹进这本簿子的末页。","检票钳留下星形缺口，底下两张也压出了浅印。","按星尖朝向复原三张纸的叠放",4,7,12,6)
    ];

    static CircuitSheet Binding(int index,bool alt,int[] area)
    {
        int delta=Edition(index).Delta;
        int prefix(Leaf leaf)=>delta switch {
            -1=>leaf.After, 1 when leaf.Sequence<=6=>leaf.Before+1,
            -2 when leaf.Sequence>6=>leaf.Before-2,_=>leaf.Before};
        int suffix(Leaf leaf)=>delta==-1?leaf.Before:leaf.After;
        int best=int.MaxValue, aligned=0, inversions=0;
        int[] path=[];
        foreach(var order in Orders)
        {
            var p=Track(area,order);
            int reverse=0, seam=0, pairs=0, binding=0;
            for(int i=0;i<5;i++)
            {
                var leaf=Fragments[p[i]];
                for(int j=0;j<i;j++) if(Fragments[p[j]].Sequence>leaf.Sequence) reverse++;
                if(delta==4 && i==0 && leaf.Sequence>4) binding+=20;
                if(delta==10 && i<3 && leaf.Sequence>=10) binding+=25;
                if(delta==7 && leaf.Sequence<7)
                    for(int j=0;j<i;j++) if(Fragments[p[j]].Sequence>leaf.Sequence) binding+=20;
                if(i==0) continue;
                var prev=Fragments[p[i-1]];
                if(suffix(prev)==prefix(leaf)) pairs++;
                int gap=Math.Abs(suffix(prev)-prefix(leaf)), fold=Math.Abs(prev.Fold-leaf.Fold);
                seam+=gap+fold;
                binding+=delta switch{
                    2 when i==1=>fold*10,5 when prev.Sequence==5 || leaf.Sequence==5=>-gap,
                    6 when (prev.Sequence<=6)!=(leaf.Sequence<=6)=>16,3=>fold*8,_=>0
                };
            }
            int cost=alt ? reverse*12+seam-2*pairs : seam*3+reverse-14*pairs;
            cost+=binding+(delta==12?reverse*28:0);
            if(cost>=best) continue;
            best=cost; path=p; aligned=pairs; inversions=reverse;
        }
        var proof=new string[5];
        var legs=new FieldStop[5];
        for(int i=0;i<5;i++)
        {
            var leaf=Fragments[path[i]];
            string mark=i==0?"留作扉页":suffix(Fragments[path[i-1]])==prefix(leaf)?"纸口吻合":"加一张隔页";
            proof[i]=$"第 {i+1} 页 · {leaf.Object}　{leaf.Copy}";
            legs[i]=Step(path,i,i>0 && mark=="加一张隔页"?19:15,leaf.Op,leaf.Detail,$"{leaf.Object} · {mark}",
                $"{leaf.Detail}{leaf.Op}。前后纸口为 {prefix(leaf)}、{suffix(leaf)}，{mark}。原文：“{leaf.Copy}”");
        }
        return new(index,alt,$"四道接缝里有 {aligned} 道吻合，另垫 {4-aligned} 页。与游记的先后次序相反的有 {inversions} 对。",legs,proof,best);
    }

    sealed record Lamp(int Bearing,int Oil,int Wide,string Watch,string Set);
    static readonly Lamp[] Mirrors=
    [
        new(9,2,1,"桥边吊机每卸完一船就转向西面，会挡住一小截照线。","在起重臂收回的位置立一根标杆"),
        new(12,3,0,"玻璃幕墙反出一排假灯，远处看比真灯还整齐。","给靠玻璃的一侧装一块遮光板"),
        new(11,2,0,"支在巷口的长伞把灯斑削掉了一个角。","把灯架抬过伞沿，重画光斑边界"),
        new(5,3,1,"屋脊两侧都能架灯，烟囱偏偏夹在两束光中间。","从后屋檐量出烟囱的遮挡角"),
        new(10,4,0,"山谷出口很窄。向左走一步，对岸的浮标就不见了。","沿小径插旗，找出两边都看得见的位置"),
        new(8,2,1,"塔顶的灯扫得远，塔脚下却有一圈照不到的水。","用小反射镜分一束光给近岸"),
        new(7,2,0,"水渠的亮线会被误看作航道，桥眼下最明显。","用黑布试出挡掉水面倒影的角度"),
        new(2,3,1,"风车叶片掠过时，灯号会平白多闪一下。","在叶尖外侧架一盏校对灯"),
        new(1,4,1,"山顶看得远，低云一来光束就散在半空。","沿图纸压低灯头，对准第一排浮标"),
        new(6,3,0,"档案馆的外墙反光很强，礁石上的白漆反倒看不清了。","把照线移出白墙的反光带"),
        new(4,2,1,"邮船停靠后，桅杆会在灯前投下一道很细的阴影。","把两种泊位都标进试灯图"),
        new(3,3,0,"车站灯箱和航标在海面上重叠，游客常把两者认错。","对齐站牌和浮标，改用窄光口")
    ];

    static readonly string[] Shoals=["北岬","风口","涵洞","邮船湾","煤仓","东礁","纸厂","塔脚","浮桥","旧港","青石滩","河口"];
    static int Sector(int value)=>(value+24)%12;

    // 窄光口照相邻两段，宽光口照三段；偏转后覆盖区整体移动，重复照明不算新的航段。
    static CircuitSheet Beacons(int index,bool alt,int[] area)
    {
        var path=Walk(area);
        string[] head=["偏左","正中","偏右"];
        int shift(int policy,int i)=>policy/(i switch {0=>1,1=>3,2=>9,3=>27,_=>81})%3 - 1;
        int cost(Lamp lamp,int direction)=>lamp.Oil+lamp.Wide+(direction==0?0:2);
        int priority=Edition(index).Delta;
        int best=int.MaxValue, aim=0, total=0, visible=0;
        int[] covered=[];
        for(int code=0;code<243;code++)
        {
            int[] lit=new int[12];
            int oil=0;
            for(int i=0;i<5;i++)
            {
                var lamp=Mirrors[path[i]];
                int turn=shift(code,i);
                oil+=cost(lamp,turn);
                for(int n=-lamp.Wide;n<=1;n++) lit[Sector(lamp.Bearing-1+turn+n)]++;
            }
            int seen=lit.Count(v=>v>0);
            int gaps=Enumerable.Range(0,12).Count(k=>lit[k]==0 && lit[(k+1)%12]==0);
            int loss=alt?6*(12-seen)+3*gaps+oil*2:30*(12-seen)+6*gaps+oil;
            if(priority>0 && lit[priority-1]==0) loss+=65;
            if(loss>=best) continue;
            best=loss; aim=code; total=oil; visible=seen; covered=lit;
        }
        var proof=new string[5];
        var legs=new FieldStop[5];
        for(int i=0;i<5;i++)
        {
            var lamp=Mirrors[path[i]];
            int turn=shift(aim,i);
            string angle=head[turn+1];
            string span=string.Join("、",Enumerable.Range(-lamp.Wide,lamp.Wide+2).Select(n=>Shoals[Sector(lamp.Bearing-1+turn+n)]));
            proof[i]=$"{Sites[path[i]].Short} · {angle}　{span}　用油 {cost(lamp,turn)} 格";
            legs[i]=Step(path,i,14+lamp.Wide*3+Math.Abs(turn),lamp.Set,lamp.Watch,$"灯口{angle} · {span}",
                $"{lamp.Watch}{lamp.Set}。图上把灯口调到{angle}，能照到{span}。");
        }
        string rest=visible==12?"全线可见。":"需引水的暗段："+string.Join("、",Shoals.Where((_,i)=>covered[i]==0))+"。";
        return new(index,alt,$"照亮 {visible}/12 段，耗油 {total} 格。{rest}",legs,proof,best);
    }
}
