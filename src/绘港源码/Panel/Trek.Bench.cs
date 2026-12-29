namespace PetNest.Harbor;

internal sealed record WorkChoice(int Site,string Name,string Data,int A,int B,(int First,int Next,int Third,int Last) Cost,string Solution,int[] Inputs);

internal sealed partial record FieldWork(int Kind,int Site,string Topic,string Question,string Rule,string Conclusion,
    int[] Target,WorkChoice[] Items)
{
    public WorkChoice Pick => Items.MinBy(row=>row.Cost)!;
    public bool Correct(WorkChoice row) => row.Cost==Pick.Cost;
    public string Note(WorkChoice choice) => Trek.FieldNote(Code,Duty==0?choice.Site:Site);
    public string Outcome => Conclusion+Pick.Name+"。"+Pick.Solution+"\n"+Review+"\n"+Note(Pick);
    public int Duty {get;init;}
    public string Bars {get;init;}="";
    public int Code=>Kind+6*Duty;
    public string Formula => Code+":"+string.Join(',',Target)+":"+string.Join(';',Items.Select(x=>string.Join(',',x.Inputs)).Order(StringComparer.Ordinal));
}

internal static partial class Trek
{
    // 一站处理一件联络事务。只看现场需求和其余四站的实际条件，与册号、日期、走法无关。
    internal static FieldWork WorkAt(CircuitSheet sheet,int point)
    {
        int here=sheet.Legs[point].Site;
        int[] sources=sheet.Legs.Where(x=>x.Site!=here).Select(x=>x.Site).Order().ToArray();
        int task=Duty(here,Sequenced[sheet.Index]);
        if(task!=0) return new Desk(sheet.Desk,here,sources,task).Make();
        WorkChoice[] Compare(Converter<int,WorkChoice> pick) => Array.ConvertAll(sources,pick);
        string shortName(int i)=>Sites[i].Short;
        switch(sheet.Desk)
        {
            case 0:
            {
                var mail=MailBags[here];
                int packing=1+mail.Weight;
                return new(0,here,"选一班接驳车",$"{mail.Item}有份副本要捎回镇里。打包要 {packing} 分钟，在哪儿转车最早送到？",
                    "打包后步行到车站，乘最早能赶上的班车回镇。踩点也能上车，同样早到选少走路的。",
                    "副本转到",[packing],Compare(i=>
                {
                    int ride=Link(here,i).Minutes,back=Approach(i);
                    int time=packing+ride;
                    int first=MailBags[i].Work+MailBags[i].Weight;
                    int interval=Sites[i].Stop+MailBags[i].Weight;
                    int wait=first+interval*Math.Max(0,(time-first+interval-1)/interval);
                    string reason=wait==first?"赶上首班":wait==time?"正好搭上下一班":$"错过首班，再等 {wait-time} 分钟";
                    return new(i,shortName(i),$"步行 {ride} 分 · 车程 {back} 分\n首班 {first} 分后 · 每 {interval} 分一班",time,first,(wait+back,ride,0,0),
                        $"第 {time} 分钟到，{reason}，第 {wait+back} 分钟送到。",[ride,first,interval,back]);
                }));
            }
            case 1:
            {
                var plant=Nursery[here];
                int light=plant.Want,water=plant.Drink;
                return new(1,here,"找个暂养盆",$"{plant.Species}的留样要先过一夜。目标是光照 {light} 格、湿度 {water} 格，选哪处省事？",
                    "看临时架的原始条件。光照和湿度每差一格调一次，两项相加，次数相同选近的。",
                    "留样暂放在",[light,water],Compare(i=>
                {
                    int a=Nursery[i].Light,b=Nursery[i].Water,road=Link(here,i).Minutes;
                    int da=Math.Abs(light-a),db=Math.Abs(water-b);
                    return new(i,shortName(i),$"光照 {a} 格 · 湿度 {b} 格 · 路程 {road} 分",a,b,(da+db,road,0,0),
                        $"调光 {da} 次，调湿 {db} 次，路上 {road} 分钟。",[a,b,road]);
                }));
            }
            case 2:
            {
                var menu=Meals[here];
                int count=menu.Queue;
                return new(2,here,"借锅热汤",$"{menu.Guest}有 {count} 只汤碗要预热。只能借一口锅，连送锅带预热，哪口最快？",
                    "送锅的时间只算一次。每锅不论装几只都要热够时间。同样快的选空位少的。",
                    "预热用的是",[count],Compare(i=>
                {
                    int bowls=Meals[i].Yield,time=Meals[i].Pot,delivery=Link(here,i).Minutes;
                    int n=(count+bowls-1)/bowls,left=n*bowls-count;
                    return new(i,shortName(i)+"的锅",$"送锅 {delivery} 分 · 每锅 {bowls} 只，每锅 {time} 分",bowls,time,(n*time+delivery,left,0,0),
                        $"{count} 只分 {n} 锅，送锅加预热共 {delivery+n*time} 分钟，末锅空 {left} 位。",[bowls,time,delivery]);
                }));
            }
            case 3:
            {
                var take=Sampler[here].Close;
                int pulse=here is 10 or 11?take.Pulse/2:take.Pulse;
                string clip=$"「{take.Voice}」"+(pulse==take.Pulse?"":"的半速版");
                return new(3,here,"剪一段过门",$"{clip}每分钟 {pulse} 拍、响度 {take.Level}。哪段远景声接上来最平顺？",
                    "每分钟拍数每差一拍记一分，响度每差一格记四分。总分越小越平顺。",
                    "试音接入",[pulse,take.Level],Compare(i=>
                {
                    var v=Sampler[i].Wide;
                    int a=Math.Abs(pulse-v.Pulse),b=Math.Abs(take.Level-v.Level);
                    return new(i,v.Voice,$"{v.Pulse} 拍/分 · 响度 {v.Level}",v.Pulse,v.Level,(a+b*4,0,0,0),
                        $"拍数差 {a}，响度差 {b}，合计 {a+b*4} 分。",[v.Pulse,v.Level]);
                }));
            }
            case 4:
            {
                var leaf=Fragments[here];
                int border=leaf.After,fold=leaf.Fold;
                return new(4,here,"补一张衬纸",$"{leaf.Object}右沿在 {border} 毫米处，折线深 {fold} 格。借哪张纸作衬改动最少？",
                    "比对原件的右沿和衬纸的左沿。每差一毫米修一次，折线每差一格压两次。总次数一样，选少压折线的。",
                    "衬纸照着这份摹本裁：",[border,fold],Compare(i=>
                {
                    var v=Fragments[i];
                    int a=Math.Abs(border-v.Before),b=Math.Abs(fold-v.Fold);
                    return new(i,v.Object,$"左沿 {v.Before} 毫米 · 折线 {v.Fold} 格",v.Before,v.Fold,(a+2*b,b,0,0),
                        $"纸沿修 {a} 次，折线压 {2*b} 次，共 {a+2*b} 次。",[v.Before,v.Fold]);
                }));
            }
            default:
            {
                int[] beam(int i)
                {
                    var lamp=Mirrors[i];
                    return Enumerable.Range(-lamp.Wide,lamp.Wide+2).Select(n=>Sector(lamp.Bearing-1+n)+1).Order().ToArray();
                }
                int[] lit=beam(here);
                return new(5,here,"试开一盏备用灯",$"主灯直射 {string.Join("、",lit)} 号水道。再开哪盏直灯能多照几条水道？",
                    "重叠的水道不算。新增一样多就选油耗低的，油耗也相同就选路程短的。",
                    "联试选了",lit,Compare(i=>
                {
                    int[] add=beam(i);
                    int gain=add.Except(lit).Count(),oil=Mirrors[i].Oil+Mirrors[i].Wide,road=Link(here,i).Minutes;
                    int bits=add.Sum(n=>1<<(n-1)),baseBits=lit.Sum(n=>1<<(n-1));
                    return new(i,shortName(i)+"的灯",$"水道 {string.Join("、",add)} · 耗油 {oil} 格 · 路程 {road} 分",bits,baseBits,(-gain,oil,road,0),
                        $"多照 {gain} 条，共照 {gain+lit.Length} 条，另耗油 {oil} 格，路程 {road} 分钟。",[bits,oil,road]);
                }));
            }
        }
    }
}
