using System.Text.Json;
using PetNest.Contracts;

namespace PetNest.Tides;

// 同一份配料、间隔和装备规则用于结算、背包与出发预览。
public static class PierMarket
{
    sealed record Perk(string Kind,string? Stat,int Delta,int Wait,int Chance,string[]? Routes,string? Line);
    static readonly Dictionary<string,Perk> Rules=Read();

    static Dictionary<string,Perk> Read()
    {
        using var stream=typeof(PierMarket).Assembly.GetManifestResourceStream("PierRules.json")!;
        return JsonSerializer.Deserialize<Dictionary<string,Perk>>(stream,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    public static int Interval(Good item) => 60000*(Rules.GetValueOrDefault(item.Id) is {Wait:>0} p?p.Wait:10);

    public static int Value(Good item,Wallet current)=>item.Use.Stat switch
    {
        "mood"=>current.Mood,"energy"=>current.Energy,_=>current.Satiety
    };

    public static int Effect(Good item,string stat)=>
        item.Use.Stat==stat?item.Use.Delta:Rules.TryGetValue(item.Id,out var perk) && perk.Stat==stat?perk.Delta:0;

    public static int Recovered(Good item,Wallet current,string stat)
    {
        if(item.Use.Stat==null || Value(item,current)>=100)return 0;
        int held=stat switch{"satiety"=>current.Satiety,"mood"=>current.Mood,"energy"=>current.Energy,_=>100};
        return Math.Clamp(Effect(item,stat),0,Math.Max(0,100-held));
    }

    public static string Preview(Good item,Wallet current)
    {
        if(item.Use.Stat==null) return "";
        string Line(string stat,int inc)
        {
            (string label,int start)=stat switch
            {
                "mood"=>("心情",current.Mood),"energy"=>("精力",current.Energy),_=>("饱腹",current.Satiety)
            };
            return $"{label} {start} → {Math.Min(100,start+inc)}";
        }
        string result=Line(item.Use.Stat,item.Use.Delta);
        if(Value(item,current)>=100) return result.Split(' ')[0]+"已满";
        return Rules.TryGetValue(item.Id,out var p)&&p.Stat!=null?result+"，"+Line(p.Stat,p.Delta):result;
    }

    public static string Verb(Good item)=>item.Kind switch
    {
        "toy"=>"玩","gift"=>"送给桌宠 · ",_=>Drink(item.Id)?"喝":"吃"
    };

    public static bool Drink(string id)=>id is "tea" or "lime" or "cocoa" or "soymilk" or "plum" or "porridge" or "chowder";
    public static string Enjoy(Good item)=>item.Kind=="gift"?"送给桌宠 · ":"享用";

    // 数据库的两项变动和扣除库存共用原 Use 事务；主项已满时不扣物品。
    public static string Extra(string detail,Good item,Func<string,object?[],long> read,Func<string,object?[],int> write)
    {
        if(!Rules.TryGetValue(item.Id,out var p)||p.Stat==null) return detail;
        (string field,string label)=p.Stat switch
        {
            "mood"=>("mood","心情"),"satiety"=>("satiety","饱腹"),"energy"=>("energy","精力"),
            _=>throw new InvalidDataException("物品属性不在目录中")
        };
        long before=read("SELECT "+field+" FROM pet WHERE id=1",[]);
        int delta=(int)Math.Min(p.Delta,100-before);
        if(delta<=0) return detail+"；"+label+"已满";
        if(write($"UPDATE pet SET {field}={field}+$0 WHERE id=1",[delta])!=1)
            throw new InvalidOperationException("没有找到桌宠的状态记录");
        return detail+$"；{label} {before} → {before+delta}";
    }

    // 每个分类轮换，不对旧版自动采购的口粮加价或随机断货。
    public static Dictionary<string,long> Specials(Dictionary<string,long> prices,int day)
    {
        foreach(var group in Rules.Where(kv=>prices.ContainsKey(kv.Key)&&kv.Value.Kind!="decor"&&
            kv.Key is not ("boat" or "postcard" or "badge" or "bouquet")).GroupBy(kv=>kv.Value.Kind))
        {
            var ids=group.Select(p=>p.Key).Order(StringComparer.Ordinal).ToArray();
            int count=group.Key switch {"food"=>3,"material"=>2,_=>1};
            for(int i=0;i<Math.Min(count,ids.Length);i++)
            {
                string id=ids[(int)((((long)day*count+i)%ids.Length+ids.Length)%ids.Length)];
                prices[id]=prices[id]*4/5;
            }
        }
        return prices;
    }

    static Perk? Fit(Ticket ticket)=>ticket.Gear.Select(id=>Rules.GetValueOrDefault(id))
        .Where(p=>p?.Routes?.Contains(ticket.Route.Id)==true).MaxBy(p=>p!.Chance);

    // 路线专属插曲仍由指定装备开启。额外装备取适用率最高的一件，仅在第一次落空后判定。
    public static Ticket Pack(Ticket ticket)
    {
        if(Fit(ticket) is not {} kit) return ticket;
        uint seed=17;
        foreach(char c in ticket.Key+"寻物") seed=unchecked(seed*31+c);
        return ticket with
        {
            Gift=ticket.Gift || seed%100<kit.Chance,
            Reason=ticket.Reason+$" · 落空时另有 {kit.Chance}% 机会找到纪念物"
        };
    }

    public static string ExtraLine(Ticket ticket)=>ticket.Gift&&Fit(ticket) is {Line:{} line}?"\n"+line:"";
    public static bool Fits(string item,string route)=>Rules.GetValueOrDefault(item)?.Routes?.Contains(route)==true;
    public static int Chance(string item)=>Rules.GetValueOrDefault(item)?.Chance??0;
}
