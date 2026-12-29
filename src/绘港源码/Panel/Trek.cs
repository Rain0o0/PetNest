using System.Globalization;
using PetNest.Contracts;

namespace PetNest.Harbor;

internal record Surveyor(string Key, string Name, string Series, string Field, string First, string Other, string Task, string Cue);
internal record Landmark(string Id, string Name, int X, int Y, int Stop, string Short, string Early, string Noon, string Late, string Night);
internal record Crossing(string Name, int Minutes);
internal record FieldStop(int Site, int Minutes, string Activity, string Clue, string Decision, string Record);
internal record CircuitSheet(int Index, bool Alt, string Result, FieldStop[] Legs, string[] Proof, int Grade)
{
    public Volume Volume => Trek.Edition(Index);
    public int Desk => Index % Trek.Desks.Length;
    public Surveyor Owner => Trek.Desks[Desk];
    public string Policy => Alt ? Owner.Other : Owner.First;
    public int Minutes => Legs.Sum(x => x.Minutes);
    public bool Differs(CircuitSheet other) => !Proof.SequenceEqual(other.Proof) || Result!=other.Result;
    public string Code => Trek.Code(Index);
    public string Title => Trek.Sites[Legs[0].Site].Short + "至" + Trek.Sites[Legs[^1].Site].Short;
    public int OnSite(int part)=>Legs[part].Minutes-Trek.Transit(this,part);
    public string Way(int part)=>part==0?Volume.Brief:Trek.Detail(Legs[part-1].Site,Legs[part].Site);
    public int Work(int part) => 4 + Legs[part].Minutes / 12;
    public Plan Segment(int part)
    {
        var step = Legs[part];
        string place = Trek.Sites[step.Site].Name;
        string detail = $"{Owner.Name} · {Code}《{Volume.Title}》第 {part+1} 站\n{step.Record}";
        var work=Trek.WorkAt(this,part);
        detail+="\n"+work.Outcome;
        if (part == 4) detail += "\n" + Result + "\n" + Volume.Close;
        var from = part == 0 ? "从港湾镇出发" : "经" + Trek.Link(Legs[part-1].Site,step.Site).Name + "前往" + place;
        return new Plan("survey", Trek.Key(Index, Alt, part), $"{Owner.Series} · {place}", Owner.Field, 0, step.Minutes, 0, Work(part), Owner.Cue,
            [from, step.Activity, step.Decision+" · "+work.Topic], step.Clue, detail);
    }
}

// 每个课题只占一个无序地点集合。走法、取舍、日期和读档都不会增加册数。
internal static partial class Trek
{
    public static readonly Surveyor[] Desks =
    [
        new("ferry","岬","最后一班船","map","少误点","少绕路","五袋信，五个封袋时刻。快船先靠哪一站？","walk"),
        new("green","禾","借一畦地","garden","先看光照","少浇水","五处苗床轮休。每箱苗都得换一个地方，不能挤在同一床。","work"),
        new("kitchen","小麦","流动饭车","cook","多供几份","少留剩饭","把两口锅和一车食材分给五个摊位。先备几锅，才能赶上交班？","work"),
        new("sound","秋弦","港湾五重奏","music","接得平顺","保留反差","每处各录两遍。选出五段，按谱接成一条声轨。","music"),
        new("library","砚","散页修复室","words","按装订痕","按手稿内容","五片散页分藏在五家。先核对纸口，再试排一册能读通的手稿。","log"),
        new("tower","漪","雾中引航","astro","照顾暗区","省灯油","航道分十二段，每个灯位可以偏转一格。让夜航的船看清浮标。","log")
    ];
    public const int Groups = 792;
    public static int Total => Groups * Desks.Length;
    static readonly int[][] Sequenced = Arrange();
    static readonly int[][] Orders = Enumerate([0,1,2,3,4],0).ToArray();
    static readonly int[][] Exchanges = Orders.Where(p => p.Where((v,k) => v==k).Count()==0).ToArray();

    public static string Code(int index) => $"{Desks[index%6].Series} {index/6+1:000}";
    public static string Key(int index,bool alt,int part) => FormattableString.Invariant($"coast1.{index:D4}.{(alt?1:0)}.{part}");
    public static bool Parse(string id, out int index, out bool alt, out int part)
    {
        index=part=-1;
        alt=false;
        if (id.Length!=15 || !id.StartsWith("coast1.",StringComparison.Ordinal) || id[11]!='.' || id[13]!='.' ||
            id[12] is not ('0' or '1') || id[14] is <'0' or >'4') return false;
        alt=id[12]=='1';
        part=id[14]-'0';
        return int.TryParse(id.AsSpan(7,4), NumberStyles.None, CultureInfo.InvariantCulture, out index) && index>=0 && index<Total;
    }

    static IEnumerable<int[]> Enumerate(int[] a,int at)
    {
        if (at==a.Length) { yield return [..a]; yield break; }
        for(int i=at;i<a.Length;i++)
        {
            (a[at],a[i])=(a[i],a[at]);
            foreach(var result in Enumerate(a,at+1)) yield return result;
            (a[at],a[i])=(a[i],a[at]);
        }
    }

    static int[][] Arrange()
    {
        int[] masks=Enumerable.Range(1,4095).Where(m=>System.Numerics.BitOperations.PopCount((uint)m)==5).ToArray();
        int[] offsets=[0,167,293,412,539,678];
        var order=new int[4752][];
        for(int i=0;i<order.Length;i++)
        {
            int mask=masks[(i/6*307 + offsets[i%6])%Groups];
            order[i]=Enumerable.Range(0,12).Where(n=>(mask&(1<<n))!=0).ToArray();
        }
        return order;
    }

    public static int[] Region(int index) => [..Sequenced[index]];
    public static bool Fits(int index,int marks)
    {
        if((uint)index>=Total || marks<=0) return false;
        foreach(int site in Sequenced[index]) marks&=~(1<<site);
        return marks==0;
    }
    public static CircuitSheet Solve(int index, bool alt = false)
    {
        var sites=Region(index);
        return (index%6) switch
        {
            0 => PostRun(index, alt, sites),
            1 => Beds(index, alt, sites),
            2 => Cart(index, alt, sites),
            3 => Score(index, alt, sites),
            4 => Binding(index, alt, sites),
            _ => Beacons(index, alt, sites)
        };
    }

    static int[] Track(int[] area, int[] order) => Array.ConvertAll(order, i=>area[i]);
    public static int Transit(CircuitSheet sheet,int part) => part==0 ? Approach(sheet.Legs[0].Site) :
        Link(sheet.Legs[part-1].Site,sheet.Legs[part].Site).Minutes;
    static int Approach(int site) => 4 + (Math.Abs(Sites[site].X-50)+Math.Abs(Sites[site].Y-48))/10;
    public static Crossing Link(int a,int b)
    {
        if(a==b) throw new ArgumentException("同一地点没有接驳线");
        if(a>b) (a,b)=(b,a);
        int n=a*(23-a)/2 + b-a-1;
        return Crossings[n];
    }

    static int Time(int[] route,int i) => i==0 ? Approach(route[i]) : Link(route[i-1],route[i]).Minutes;
    static int[] Walk(int[] area)
    {
        var best = Orders.MinBy(p => {
            int v=Approach(area[p[0]]);
            for(int i=1;i<5;i++) v+=Link(area[p[i-1]],area[p[i]]).Minutes;
            return v;
        })!;
        return Track(area,best);
    }

    static FieldStop Step(int[] path, int i, int work, string action, string clue, string decision, string line)
    {
        return new FieldStop(path[i], Time(path,i)+Sites[path[i]].Stop+work, action, clue, decision,line);
    }

    public static string Span(int minutes) => minutes<60 ? $"{minutes} 分钟" :
        minutes%60==0 ? $"{minutes/60} 小时" : $"{minutes/60} 小时 {minutes%60} 分钟";
}
