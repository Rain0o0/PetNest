namespace PetNest.Harbor;

internal static partial class Trek
{
    // 五个现场各做一道不同的工序。两种路线共用同一组现场条件，换走法不会更换题目。
    static int Duty(int here,int[] group)=>(Array.IndexOf(group,here)+group.Sum(i=>Sites[i].Stop))%5;

    sealed partial class Desk(int kind,int here,int[] others,int duty)
    {
        int Road(int i)=>Link(here,i).Minutes;
        string Place(int i)=>Sites[i].Short;
        static int Rounds(int n,int k)=>(n+k-1)/k;

        FieldWork Offer(string topic,string question,string standard,string outcome,string bars,int[] target,Func<int,WorkChoice> row)=>
            new FieldWork(kind,here,topic,question,standard,outcome,target,Array.ConvertAll<int,WorkChoice>(others,i=>row(i)))
            {Duty=duty,Bars=bars};

        static WorkChoice Row(int i,string name,string data,int a,int b,int p,int s,int t,string reason,params int[] input)
        {
            return new(i,name,data,a,b,(p,s,t,0),reason,input);
        }

        public FieldWork Make()=>kind switch
        {
            0=>Post(),1=>Plants(),2=>Supper(),3=>Sound(),4=>Paper(),_=>Lights()
        };

        FieldWork Post()
        {
            var local=MailBags[here];
            if(duty==1)
            {
                int at=local.Window/2+local.Work;
                return Offer("赶最后一次收件",$"办完{local.Item}已经是第 {at} 分钟。哪处收件台来得及赶，又能最早封袋？",
                    "走到柜台，还要留够办件时间。优先选赶得上的最早一班；全都赶不上，选迟得最少的，仍相同就少走路。",
                    "送件人拐去了","路上／办件",[at],i=>
                {
                    var x=MailBags[i];
                    int road=Road(i),ready=at+road+x.Work, late=Math.Max(0,ready-x.Window);
                    string slot=late==0?$"赶得上第 {x.Window} 分钟封袋。":$"错过封袋 {late} 分钟，要转寄。";
                    return Row(i,Place(i),$"走 {road} 分 · 办件 {x.Work} 分\n第 {x.Window} 分钟封袋",road,x.Work,
                        late==0?0:1,late==0?x.Window:late,road,$"第 {ready} 分钟办好。{slot}",x.Window,road,x.Work);
                });
            }
            if(duty==2)
            {
                int load=local.Work+local.Weight+others.Sum(x=>MailBags[x].Weight);
                return Offer("拼车送件",$"算上{local.Item}，退件台积了 {load} 盒。借一辆车往返搬，选哪一辆？",
                    "空车都在退件台。每趟装一次车，最后不必开回来。先求总时间最短，再比末趟空位，最后选先封袋的。",
                    "借了这辆车：","载量／单程",[load],i=>
                {
                    int size=Sites[i].Stop,road=Road(i),pack=MailBags[i].Weight,due=MailBags[i].Window;
                    int trips=Rounds(load,size),minutes=road*(trips*2-1)+pack*trips,left=size*trips-load;
                    return Row(i,Place(i),$"载 {size} 盒 · 单程 {road} 分\n装车 {pack} 分 · 第 {due} 分钟封袋",size,road,
                        minutes,left,due,$"{trips} 趟跑 {trips*2-1} 段路，用 {minutes} 分钟。最后空 {left} 格。",size,road,pack,due);
                });
            }
            if(duty==3)
            {
                int a=local.Work,w=local.Weight;
                return Offer("急件换位",$"{local.Item}要核对 {a} 分钟，急度 {w}。把它挪到谁前面，能省下最多等候分？",
                    "一件在等，另一件在办。等候分＝等候分钟 × 等待件的急度。比较换位前后省下的分数；一样多时先动封袋较晚的一件。",
                    "换位单核对的是","核对时间／急度",[a,w],i=>
                {
                    var x=MailBags[i];
                    int before=x.Work*w,after=a*x.Weight,save=before-after;
                    string say=save<0?$"多 {-save} 分，照旧排。":save==0?"前后一样，照旧排。":$"少 {save} 分。";
                    return Row(i,x.Item,$"核对 {x.Work} 分 · 急度 {x.Weight}\n第 {x.Window} 分钟封袋",x.Work,x.Weight,-save,-x.Window,0,
                        $"等候分从 {before} 变成 {after}，{say}",x.Work,x.Weight,x.Window);
                });
            }
            int start=local.Window/2-local.Work,end=local.Window/2+local.Work+local.Weight;
            return Offer("双人签收",$"{local.Item}要两人签。这里的签收员在第 {start} 到 {end} 分钟当班，跟哪一班搭档？",
                "选重叠时间最长的；没有重叠就选两班间隔最短的。刚好交班算零分钟。相同再比路程。",
                "给搭班的站点留了条：","上班／下班",[start,end],i=>
            {
                var x=MailBags[i];
                int a=x.Window/2-x.Work,b=x.Window/2+x.Work+x.Weight,road=Road(i);
                int left=Math.Max(a,start),right=Math.Min(b,end);
                string line=left<right?$"第 {left} 到 {right} 分钟都在，重叠 {right-left} 分钟。":
                    left==right?"正好在交班时碰头。":$"两班差 {left-right} 分钟，得请一位晚点走。";
                return Row(i,Place(i),$"第 {a} 到 {b} 分钟在岗\n路程 {road} 分",a,b,left-right,road,0,line,a,b,road);
            });
        }

        FieldWork Plants()
        {
            var x=Nursery[here];
            int n=x.Capacity;
            if(duty==1)
            {
                int batch=n+others.Sum(i=>Nursery[i].Capacity)/4;
                return Offer("搭架运苗",$"连同{x.Species}的备苗，今天送 {batch} 盆。哪一座架子省时间？",
                    "推到苗圃就卸货，空架送回再装，最后一趟不用回来。只计路程，时间相同选空位少的。",
                    "推走的是","每架盆数／单程",[batch],i=>
                {
                    int k=Nursery[i].Capacity,road=Road(i),trips=Rounds(batch,k);
                    int t=(2*trips-1)*road,unused=trips*k-batch;
                    return Row(i,Place(i)+"的架子",$"装 {k} 盆 · 单程 {road} 分",k,road,t,unused,0,
                        $"{trips} 趟，共走 {t} 分钟。最后一趟空 {unused} 位。",k,road);
                });
            }
            if(duty==2)
            {
                int need=n*x.Drink;
                return Offer("接雨水",$"{x.Species}有 {n} 盆，每盆要 {x.Drink} 小杯。哪边的蓄水槽用起来最合适？",
                    "总水量＝槽数 × 每槽杯数。先找够浇的，余水越少越好；都不够就选缺口最小的。一样多选近的。",
                    "水管接到","水槽数量／每槽杯数",[n,x.Drink],i=>
                {
                    var y=Nursery[i]; int k=y.Capacity,water=y.Water,t=Road(i),total=k*water;
                    string line=total>=need?$"浇完余 {total-need} 杯。":$"还差 {need-total} 杯。";
                    return Row(i,y.Plot,$"{k} 槽 · 每槽 {water} 杯\n接管 {t} 分",k,water,total<need?1:0,Math.Abs(total-need),t,
                        $"共 {total} 杯，要用 {need} 杯。{line}",k,water,t);
                });
            }
            if(duty==3)
            {
                int want=x.Want*3-x.Light;
                return Offer("换一扇窗",$"{n} 盆{x.Species}上午受光 {x.Light} 格。一天分三段，每段平均要 {x.Want} 格，下午两段搬到哪儿？",
                    "先让尽可能多的盆有位置，再比全天光照总量与目标的差，差值相同选搬得近的。",
                    "给幼苗腾出","容量／每段光照",[n,x.Light,x.Want],i=>
                {
                    var y=Nursery[i]; int k=y.Capacity,light=y.Light,t=Road(i),diff=Math.Abs(want-2*light);
                    return Row(i,y.Plot,$"{k} 个盆位 · 每段 {light} 格\n搬运 {t} 分",k,light,-Math.Min(n,k),diff,t,
                        $"容纳 {Math.Min(n,k)} 盆。全天 {x.Light+2*light} 格，与目标 {3*x.Want} 格差 {diff} 格。",k,light,t);
                });
            }
            return Offer("对调两床样苗",$"这里有 {n} 个位置，光照 {x.Light} 格。{x.Species}要 {x.Want} 格。和哪边交换，两个品种都好照顾？",
                "双方交换同样多的样苗。两边各算调整光照的格数，加起来最少的优先。再比能交换的盆数，最后选近的。",
                "对调的另一种苗是","现有光照／需要光照",[n,x.Light,x.Want],i=>
            {
                var y=Nursery[i];int a=Math.Abs(x.Light-y.Want),b=Math.Abs(y.Light-x.Want),k=Math.Min(n,y.Capacity),t=Road(i);
                return Row(i,y.Species,$"有 {y.Light} 格 · 要 {y.Want} 格\n{y.Capacity} 个位置 · 路程 {t} 分",y.Light,y.Want,
                    a+b,-k,t,$"这边调 {a} 格，对面调 {b} 格，合计 {a+b} 格，双方各换 {k} 盆。",y.Capacity,y.Light,y.Want,t);
            });
        }

        FieldWork Supper()
        {
            var x=Meals[here];
            int n=x.Queue;
            if(duty==1)
            {
                int orders=n+others.Sum(k=>Meals[k].Queue-Meals[k].Yield);
                return Offer("饭盒拼单",$"{x.Guest}顺路捎回四处的加单，一共 {orders} 盒。找谁借一摞周转箱？",
                    "按整箱收借箱票。总票数越少越好，同样多选空位少的，最后选近的。",
                    "借箱单给了","每箱份数／每箱票数",[orders],i=>
                {
                    var y=Meals[i];int k=y.Queue,rate=y.Pot,t=Road(i);
                    int count=Rounds(orders,k),left=count*k-orders;
                    return Row(i,y.Guest,$"每箱 {k} 盒，用票 {rate} 张\n运来要 {t} 分钟",k,rate,count*rate,left,t,
                        $"{count} 箱用票 {count*rate} 张，还能放 {left} 盒。",k,rate,t);
                });
            }
            if(duty==2)
            {
                int cook=x.Work+x.Pot;
                return Offer("两口灶并火",$"这边的{x.Recipe}还要 {cook} 分钟。另一口灶从备菜开始，做好马上送来，哪道能同时上桌？",
                    "另一边的备菜、煮制、送餐依次进行。选两道上桌时间最接近的；相同就多带几份，再比送餐时间。",
                    "配菜选了","备菜／上灶",[cook],i=>
                {
                    var y=Meals[i];
                    int t=Road(i),end=y.Work+y.Pot+t,diff=Math.Abs(end-cook);
                    string gap=end==cook?"正好同时到":end<cook?$"比主菜早 {diff} 分钟":$"比主菜晚 {diff} 分钟";
                    return Row(i,y.Recipe,$"备菜 {y.Work} 分 · 煮 {y.Pot} 分\n送 {t} 分 · 可带 {y.Yield} 份",y.Work,y.Pot,
                        diff,-y.Yield,t,$"第 {end} 分钟上桌，{gap}。",y.Work,y.Pot,t,y.Yield);
                });
            }
            if(duty==3)
            {
                return Offer("合锅加餐",$"{x.Guest}有 {n} 个人，午餐改去隔壁搭伙。去哪儿最少剩饭？",
                    "先合计两班人数，再按对方的锅开足整锅。余饭越少越好；一样少就选总煮制时间短的，再选近的。",
                    "两班人聚在","原有人数／每锅份数",[n],i=>
                {
                    var y=Meals[i];int t=Road(i),total=n+y.Queue,pots=Rounds(total,y.Yield),left=y.Yield*pots-total;
                    return Row(i,y.Guest,$"原有 {y.Queue} 人 · 每锅 {y.Yield} 份\n一锅 {y.Pot} 分 · 走 {t} 分",y.Queue,y.Yield,
                        left,pots*y.Pot,t,$"共 {total} 人，煮 {pots} 锅用 {pots*y.Pot} 分钟，余 {left} 份。",y.Queue,y.Yield,y.Pot,t);
                });
            }
            int lack=n-x.Yield;
            return Offer("补最后几份",$"{x.Guest}第一锅后还差 {lack} 份。别的摊位各煮了三锅，哪边能匀过来？",
                "先留足对方自己的饭，只带走剩下的。能补齐就选送得快的；都不够，选补得最多的。同样快选交班后余量大的。",
                "补餐从这里送来：","本摊人数／每锅份数",[lack],i=>
            {
                var y=Meals[i];int t=Road(i),stock=Math.Max(0,y.Yield*3-y.Queue),serve=Math.Min(lack,stock);
                int finish=t+y.Pot;
                return Row(i,y.Guest,$"{y.Queue} 人 · 每锅 {y.Yield} 份\n装盒 {y.Pot} 分 · 送 {t} 分",y.Queue,y.Yield,
                    -serve,finish,-(stock-serve),$"三锅出 {3*y.Yield} 份，能匀 {stock} 份。{finish} 分钟送到，还差 {lack-serve} 份。",y.Queue,y.Yield,y.Pot,t);
            });
        }

        static int Gcd(int a,int b)
        {
            while(b>0) (a,b)=(b,a%b);
            return a;
        }

        FieldWork Sound()
        {
            var x=Sampler[here].Close;
            if(duty==1)
            {
                return Offer("对准音高",$"「{x.Voice}」的音级是 {x.Key}，每分钟 {x.Pulse} 拍。接哪段近景，移调最少？",
                    "音级 0 到 11 围成一圈，11 和 0 只差一个半音。找最短距离。一样近时先比速度差，再选较慢的一段。",
                    "近景换成","音级／速度",[x.Key,x.Pulse],i=>
                {
                    var y=Sampler[i].Close;
                    int gap=Math.Abs(y.Key-x.Key),step=Math.Min(gap,12-gap),diff=Math.Abs(y.Pulse-x.Pulse);
                    return Row(i,y.Voice,$"音级 {y.Key} · {y.Pulse} 拍/分",y.Key,y.Pulse,step,diff,y.Pulse,
                        $"移 {step} 个半音，速度相差 {diff} 拍/分。",y.Key,y.Pulse);
                });
            }
            if(duty==2)
            {
                return Offer("三拍贴两拍",$"「{x.Voice}」每分钟 {x.Pulse} 拍、响度 {x.Level}。底下叠一条慢轨，让它的两拍正好顶三拍。",
                    "慢轨速度乘 3，与原速乘 2 比较，差越小越好。再比响度差，最后选慢的。",
                    "底轨用了","速度／响度",[x.Pulse,x.Level],i=>
                {
                    var y=Sampler[i].Wide;
                    int off=Math.Abs(y.Pulse*3-x.Pulse*2),gap=Math.Abs(x.Level-y.Level);
                    return Row(i,y.Voice,$"{y.Pulse} 拍/分 · 响度 {y.Level}",y.Pulse,y.Level,
                        off,gap,y.Pulse,$"三倍慢轨 {y.Pulse*3}，两倍原速 {x.Pulse*2}，相差 {off}。响度差 {gap} 格。",y.Pulse,y.Level);
                });
            }
            if(duty==3)
            {
                int cap=12-x.Level;
                return Offer("给报幕留位置",$"「{x.Voice}」占 {x.Level} 格，速度 {x.Pulse} 拍/分。配一段底声，两段合计最多占 12 格。",
                    "先选不超格的，让底声尽量响亮。都超格时选需要压低最少的。再比速度差，最后选较慢的。",
                    "报幕底下是","响度／速度",[x.Level,x.Pulse],i=>
                {
                    var y=Sampler[i].Wide;
                    int diff=Math.Abs(y.Pulse-x.Pulse),v=cap-y.Level;
                    string tail=v<0?$"要压低 {-v} 格":v==0?"刚好用满":$"空 {v} 格";
                    return new WorkChoice(i,y.Voice,$"响度 {y.Level} · {y.Pulse} 拍/分",y.Level,y.Pulse,
                        (v<0?1:0,Math.Abs(v),diff,y.Pulse),$"共占 {12-v} 格，{tail}。速度差 {diff} 拍/分。",[y.Level,y.Pulse]);
                });
            }
            return Offer("下一次合拍",$"「{x.Voice}」每分钟 {x.Pulse} 拍。和另一段从同一拍起，哪段能最先再合拍？",
                "两种拍速的最大公约数越大，再次合拍越快。相同时先比速度差，再选慢的。",
                "搭配的节拍是","拍速／原速",[x.Pulse],i=>
            {
                var y=Sampler[i].Close;
                int factor=Gcd(x.Pulse,y.Pulse);
                return Row(i,y.Voice,$"{y.Pulse} 拍/分",y.Pulse,x.Pulse,-factor,Math.Abs(x.Pulse-y.Pulse),y.Pulse,
                    $"最大公约数是 {factor}。原声走 {x.Pulse/factor} 拍，搭档走 {y.Pulse/factor} 拍，再次合拍。",y.Pulse);
            });
        }

        FieldWork Paper()
        {
            var x=Fragments[here];
            if(duty==1)
            {
                return Offer("找对页",$"{x.Object}编在第 {x.Sequence} 页，折线深 {x.Fold} 格。十二页的册子拆散了，哪页像是同一张纸的另一半？",
                    "这批纸按两页页码相加等于 13 配对。先找最接近的，再比折线深浅差，最后选页码小的。",
                    "先摆在对面的是","页码／折线",[x.Sequence,x.Fold],i=>
                {
                    var y=Fragments[i];int sum=x.Sequence+y.Sequence,diff=Math.Abs(x.Fold-y.Fold);
                    return Row(i,y.Object,$"第 {y.Sequence} 页 · 折线 {y.Fold} 格",y.Sequence,y.Fold,
                        Math.Abs(sum-13),diff,y.Sequence,$"页码相加是 {sum}，与 13 差 {Math.Abs(sum-13)}。折线差 {diff} 格。",y.Sequence,y.Fold);
                });
            }
            if(duty==2)
            {
                return Offer("纸缝试排",$"{x.Object}左侧缺口在 {x.Before} 毫米，右侧在 {x.After} 毫米。哪张放在它旁边最合缝？",
                    "可以放左边，也可以放右边。只比相接的两条边，取较小的误差。相同时选页码较小的。",
                    "试排在旁边的是","左侧／右侧",[x.Before,x.After],i=>
                {
                    var y=Fragments[i];int a=Math.Abs(x.Before-y.After),b=Math.Abs(x.After-y.Before);
                    return Row(i,y.Object,$"左 {y.Before} 毫米 · 右 {y.After} 毫米\n第 {y.Sequence} 页",y.Before,y.After,
                        Math.Min(a,b),y.Sequence,0,$"放左边差 {a} 毫米，放右边差 {b} 毫米。"+(a==b?"两边都行。":a<b?"放在左边。":"放在右边。"),
                        y.Before,y.After,y.Sequence);
                });
            }
            if(duty==3)
            {
                int left=Math.Min(x.Before,x.After),right=Math.Max(x.Before,x.After);
                return Offer("叠水印",$"{x.Object}的水印沿尺子从 {left} 毫米延到 {right} 毫米。拿另一张叠在上面，哪张能对上最长的一段？",
                    "两段都有的部分才算重叠。只碰到端点算零。一样长时选外露部分短的，最后选页码小的。",
                    "压在透光台上的是","水印起点／终点",[left,right],i=>
                {
                    var y=Fragments[i];int l=Math.Min(y.Before,y.After),r=Math.Max(y.Before,y.After);
                    int overlap=Math.Max(0,Math.Min(r,right)-Math.Max(l,left)),extra=r-l-overlap;
                    return Row(i,y.Object,$"第 {y.Sequence} 页 · 从 {l} 到 {r} 毫米",l,r,-overlap,extra,y.Sequence,
                        $"有 {overlap} 毫米重叠，后来那张有 {extra} 毫米露在外面。",l,r,y.Sequence);
                });
            }
            int seek=x.Sequence,fold=x.Fold;
            return Offer("给旧线留余地",$"第 {seek} 页的{x.Object}压痕深 {fold} 格。补一段线，接到另外一页上。",
                "页码每差 1 用 3 厘米，两头另留出压痕深度对应的厘米数。先选用线最少的，再选靠前的一页。",
                "棉线穿向","页码／压痕",[seek,fold],i=>
            {
                var y=Fragments[i];int gap=Math.Abs(y.Sequence-seek),hold=fold+y.Fold,size=gap*3+hold;
                return Row(i,y.Object,$"第 {y.Sequence} 页 · 压痕 {y.Fold} 格",y.Sequence,y.Fold,
                    size,y.Sequence,0,$"跨 {gap} 页，留线 {hold} 厘米，合计 {size} 厘米。",y.Sequence,y.Fold);
            });
        }

        static int Distance(int a,int b)=>Math.Min(Math.Abs(a-b),12-Math.Abs(a-b));

        FieldWork Lights()
        {
            var x=Mirrors[here];
            int center=x.Bearing;
            if(duty==1)
            {
                return Offer("两灯对望",$"主灯对着 {center} 号水道。需要另一盏灯照向它正对面，哪盏转得最少？",
                    "十二条水道围成一圈，差六格就是对面。沿近的一侧数要转几格。再比油耗，最后选路近的。",
                    "对岸接应的是","方向／每轮耗油",[center],i=>
                {
                    var y=Mirrors[i];int aim=Sector(center-1+6)+1;
                    int dist=Distance(y.Bearing,aim),cost=y.Oil+y.Wide,road=Road(i);
                    return Row(i,Place(i)+"的灯",$"对着 {y.Bearing} 号 · 耗油 {cost} 格\n路程 {road} 分",y.Bearing,cost,
                        dist,cost,road,$"对面是 {aim} 号水道，从 {y.Bearing} 号转 {dist} 格。",y.Bearing,cost,road);
                });
            }
            if(duty==2)
            {
                int supply=Sites[here].Stop*2+x.Oil;
                return Offer("一桶备用灯油",$"守灯人分到 {supply} 格油。亮一轮扣一轮的油，哪盏能点亮最多轮？",
                    "对准主灯的方向要先花油，每转一格扣一格，十二格首尾相接。比整轮数，再比剩油多，最后选近的。主灯方向是 "+center+" 号。",
                    "备用油送到","方向／每轮耗油",[supply,center],i=>
                {
                    var y=Mirrors[i];int adjust=Distance(center,y.Bearing),fee=y.Oil+y.Wide,road=Road(i);
                    int loops=(supply-adjust)/fee,last=(supply-adjust)%fee;
                    return Row(i,Place(i)+"的灯",$"对着 {y.Bearing} 号 · 每轮 {fee} 格\n路程 {road} 分",y.Bearing,fee,
                        -loops,-last,road,$"转灯花 {adjust} 格，能亮 {loops} 轮，余 {last} 格。",y.Bearing,fee,road);
                });
            }
            if(duty==3)
            {
                int end=Sector(center-1+4+x.Wide)+1;
                return Offer("沿岸接力",$"巡灯艇从 {center} 号驶往 {end} 号水道，途中要停靠一处补给。走哪条线最短？",
                    "十二条水道围成一圈。每段都能选近的一边走，把两段的格数相加，平手选取货时间短的。",
                    "补给交给","水道编号／取货时间",[center,end],i=>
                {
                    var y=Mirrors[i];int a=Distance(center,y.Bearing),b=Distance(y.Bearing,end),t=Road(i)+y.Oil;
                    return Row(i,Place(i),$"停靠 {y.Bearing} 号 · 取货 {t} 分",y.Bearing,t,a+b,t,0,
                        $"先行 {a} 格，再行 {b} 格，共 {a+b} 格，取货用 {t} 分钟。",y.Bearing,t);
                });
            }
            return Offer("分清信号",$"主灯每十二拍循环一次，第 {center} 拍起连亮 {2+x.Wide} 拍。要配一盏不容易看混的灯。",
                "数只有一盏灯亮的拍数，越多越好。第 12 拍后回到第 1 拍。同样多时选省油的，再选路近的。",
                "配对的是","首拍／持续拍数",[center,2+x.Wide],i=>
            {
                var y=Mirrors[i];int mask(int a,int b)=>Enumerable.Range(0,b).Sum(k=>1<<Sector(a+k-1));
                int diff=System.Numerics.BitOperations.PopCount((uint)(mask(center,2+x.Wide)^mask(y.Bearing,2+y.Wide)));
                int t=Road(i);
                return Row(i,Place(i)+"的灯",$"第 {y.Bearing} 拍起亮 {2+y.Wide} 拍\n每轮耗油 {y.Oil} 格 · 路程 {t} 分",y.Bearing,2+y.Wide,
                    -diff,y.Oil,t,$"一亮一暗的有 {diff} 拍，其余 {12-diff} 拍相同。",y.Bearing,2+y.Wide,y.Oil,t);
            });
        }
    }
}
