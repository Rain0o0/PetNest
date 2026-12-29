using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Windows;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

internal sealed record OpenBook(int Index, bool Alt, int Part)
{
    public CircuitSheet Sheet => Trek.Solve(Index,Alt);
    public Plan Next => Sheet.Segment(Part);
}

// 进度只认已有活动表的完整结算。增量读已完成的记录，不另存一份可能与钱包脱节的进度。
internal sealed class TrekLog
{
    static readonly ConditionalWeakTable<Companion,TrekLog> logs = new();
    readonly Dictionary<int,OpenBook> known=[];
    readonly List<OpenBook> finished=[];
    readonly Dictionary<int,long> lastAt=[];
    readonly int[] counts=new int[6];
    readonly bool[] lastChoice=new bool[6];
    int head;
    long through;
    public IReadOnlyList<OpenBook> Finished => finished;
    public OpenBook? Active {get;private set;}
    public int Count(int owner) => counts[owner];
    public long When(int index) => lastAt.GetValueOrDefault(index);
    public OpenBook? Find(int index) => known.GetValueOrDefault(index);

    public int Fresh(int desk=-1)
    {
        int start=desk<0?head:head+(desk-head%6+6)%6;
        for(int n=start;n<Trek.Total;n+=desk<0?1:6)
            if(!known.ContainsKey(n)) return n;
        return -1;
    }

    void Feed(int index,bool alt,int number,long stamp)
    {
        if(known.TryGetValue(index,out var before))
        {
            if(before.Part!=number || before.Alt!=alt) return;
        }
        else if(number!=0) return;
        var next=new OpenBook(index,alt,number+1);
        known[index]=next;
        lastAt[index]=stamp;
        if(number==4)
        {
            counts[index%6]++;
            lastChoice[index%6]=alt;
            finished.Add(next);
            Active=null;
        }
        else Active=next;
        while(known.ContainsKey(head)) head++;
    }

    public static TrekLog Read(Companion pet)
    {
        var log=logs.GetOrCreateValue(pet);
        if(log.finished.Count==Trek.Total) return log;
        using var c=HarborPanel.LifeDb(pet).CreateCommand();
        c.CommandText="SELECT a.rowid,a.definition_id,j.time FROM activities a NOT INDEXED JOIN journal j ON j.id=a.id "+
            "WHERE a.rowid>$since AND a.kind='survey' AND a.status='completed' ORDER BY a.rowid";
        HarborPanel.Value(c,"$since",log.through);
        using var reader=c.ExecuteReader();
        while(reader.Read())
        {
            log.through=reader.GetInt64(0);
            if(Trek.Parse(reader.GetString(1),out int id,out bool alt,out int n)) log.Feed(id,alt,n,reader.GetInt64(2));
        }
        return log;
    }

    // 按人记上一次的选择。两种做法结果相同时不消耗轮换，接手半册时沿用已定方案。
    public OpenBook? Next(bool? alt=null,int desk=-1)
    {
        if(Active!=null) return Active;
        int id=Fresh(desk);
        if(id<0) return null;
        int actor=id%6;
        if(alt.HasValue || counts[actor]==0) return new OpenBook(id,alt??false,0);
        bool last=lastChoice[actor];
        return new OpenBook(id,Trek.Solve(id).Differs(Trek.Solve(id,true))?!last:last,0);
    }

    public static OpenBook? Running(Companion pet)
    {
        if(pet.Current?.Plan is {Kind:"survey"} plan && Trek.Parse(plan.Id,out int n,out bool alt,out int i))
            return new OpenBook(n,alt,i);
        return null;
    }

    public static string? Block(Companion pet, OpenBook job)
    {
        if(!pet.Modules.Life || !pet.Modules.TripsEnabled) return "旅行已关闭";
        if(pet.Current!=null || pet.Trip!=null || pet.FocusTimer!=null || pet.Queue.Count>0) return "先完成手头的安排";
        if(job.Index<0 || job.Index>=Trek.Total || job.Part is <0 or >4) return "这册已经归档";
        var log=Read(pet);
        if(log.Active!=null && log.Active!=job) return "手上还有一册没做完";
        if(log.Find(job.Index) is { } known ? known!=job : job.Part!=0) return "站次已变，重新打开巡访册";
        if(pet.State.Satiety<35) return "先吃点东西";
        return Rules.Block(job.Next,pet.State);
    }

    public static void Start(Companion pet,OpenBook job)
    {
        if(Block(pet,job) is { } reason) throw new InvalidOperationException(reason);
        pet.Start(job.Next);
    }
}

public sealed partial class HarborPanel
{
    static readonly ConditionalWeakTable<Window,Notebook> notebooks=new();
    internal static Notebook Ledger(Window host) => notebooks.GetValue(host, w=>
        new Notebook(Sunrise.Read<string>(w,"profile"),Sunrise.Read<bool>(w,"demo")));
    internal static DbConnection LifeDb(Companion pet)=>MemoryDatabase(pet.Dialog);
    internal static void Value(DbCommand command, string key, object value)
    {
        var p=command.CreateParameter(); p.ParameterName=key; p.Value=value; command.Parameters.Add(p);
    }
}
