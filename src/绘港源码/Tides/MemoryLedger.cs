using System.Data.Common;
using PetNest.Contracts;

namespace PetNest.Tides;

// 每个主题沿用原库的一条 confirmed 索引。未过期的旧版作为沿革，仍各自保留原文与消息来源。
public static class MemoryLedger
{
    public const string Active = "subject='user' AND (status='confirmed' OR (status='superseded' AND valid_until IS NULL))";
    const string Family = "(canonical_key=$0 OR ($0 IN ('称呼','user.display_name') AND canonical_key IN ('称呼','user.display_name')))";
    public static string Topic(string key) => key=="user.display_name" ? "称呼" : key;

    const string ReferencesTopic="(instr(source,'偏好：')>0 AND (instr(source,$0)>0 OR instr(source,'偏好：主题摘要')>0) OR ($0 IN ('称呼','user.display_name') AND instr(source,'称呼')>0))";

    static void Promote(DbTransaction tx,string key) =>
        Execute(tx,"UPDATE memories SET status='confirmed' WHERE id=(SELECT id FROM memories WHERE "+Active+" AND "+Family+" ORDER BY valid_from DESC,rowid DESC LIMIT 1) AND NOT EXISTS(SELECT 1 FROM memories WHERE subject='user' AND status='confirmed' AND "+Family+")",key);

    static DbCommand Command(DbTransaction tx,string sql,params object[] args)
    {
        var cmd=tx.Connection!.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText=sql;
        for(int i=0;i<args.Length;i++)
        {
            var p=cmd.CreateParameter();
            p.ParameterName="$"+i;
            p.Value=args[i];
            cmd.Parameters.Add(p);
        }
        return cmd;
    }

    static int Execute(DbTransaction tx,string sql,params object[] args)
    {
        using var cmd=Command(tx,sql,args);
        return cmd.ExecuteNonQuery();
    }

    static long Number(DbTransaction tx,string sql,params object[] args)
    {
        using var cmd=Command(tx,sql,args);
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    static void Validate(string key,string value)
    {
        if(key.Length is <1 or >32 || value.Length is <1 or >160 || key.Any(char.IsControl) || value.Any(char.IsControl))
            throw new ChatIssue("请填写 1–32 字的主题和 1–160 字的单行内容。");
    }

    public static void Add(DbConnection db,string key,string value,Turn? source)
    {
        key=key.Trim();
        value=value.Trim();
        Validate(key,value);
        using var tx=db.BeginTransaction();
        if(source!=null && Number(tx,"SELECT count(*) FROM turns WHERE id=$0 AND rev=$1 AND route=$2",source.Id,source.Revision,source.Route)!=1)
            throw new ChatIssue("来源消息有变化。请重新打开后再保存。");
        if(Number(tx,"SELECT count(*) FROM memories WHERE subject='user' AND status='confirmed' AND "+Family+" AND value=$1",key,value)>0)
        {
            tx.Commit();
            return;
        }
        long revision=checked(1+Number(tx,"SELECT coalesce(max(rev),0) FROM memories WHERE subject='user' AND "+Family,key));
        Execute(tx,"UPDATE memories SET status='superseded' WHERE subject='user' AND status='confirmed' AND "+Family,key);
        string id=Guid.NewGuid().ToString("N");
        Execute(tx,"INSERT INTO memories(id,subject,canonical_key,value,status,rev,valid_from,valid_until) VALUES($0,'user',$1,$2,'confirmed',$3,$4,NULL)",
            id,key,value,revision,DateTimeOffset.Now.ToUnixTimeMilliseconds());
        if(source!=null) Execute(tx,"INSERT INTO memory_sources VALUES($0,'turn',$1,$2)",id,source.Id,source.Revision);
        tx.Commit();
    }

    // 只有手动订正或忘记才会撤掉指明的原文。修改一条不影响同主题其他原文或它们的来源。
    public static void Change(DbConnection db,MemoryNote original,string? replacement)
    {
        replacement=replacement?.Trim();
        if(replacement!=null) Validate(original.Key,replacement);
        if(replacement==original.Value) return;
        using var tx=db.BeginTransaction();
        const string lookup=Active+" AND canonical_key=$0 AND rev=$1 AND value=$2";
        using var find=Command(tx,"SELECT id FROM memories WHERE "+lookup,original.Key,original.Revision,original.Value);
        if(find.ExecuteScalar() is not string id) throw new ChatIssue("这条记忆有变化。请重新打开后再试。");
        Execute(tx,"UPDATE turns SET included=0 WHERE included=1 AND ("+ReferencesTopic+" OR instr(body,$1)>0 OR instr(question,$1)>0 OR id IN(SELECT source_id FROM memory_sources WHERE source_kind='turn' AND memory_id=$2))",original.Key,original.Value,id);
        if(replacement!=null)
        {
            Execute(tx,"UPDATE memories SET value=$0 WHERE id=$1",replacement,id);
            Execute(tx,"DELETE FROM memory_sources WHERE memory_id=$0",id);
        }
        else
        {
            Execute(tx,"DELETE FROM memories WHERE id=$0",id);
            Promote(tx,original.Key);
        }
        tx.Commit();
    }

    public static void Revoke(DbConnection db,string key)
    {
        using var tx=db.BeginTransaction();
        key=key.Trim();
        if(Number(tx,"SELECT count(*) FROM memories WHERE subject='user' AND "+Family,key)>0)
        {
            Execute(tx,"UPDATE turns SET included=0 WHERE included=1 AND ("+ReferencesTopic+" OR EXISTS(SELECT 1 FROM memories WHERE subject='user' AND "+Family+" AND (instr(turns.question,value)>0 OR instr(turns.body,value)>0)) OR id IN(SELECT s.source_id FROM memory_sources s JOIN memories m ON s.memory_id=m.id WHERE s.source_kind='turn' AND m.subject='user' AND "+Family+"))",key);
            Execute(tx,"DELETE FROM memories WHERE subject='user' AND "+Family,key);
        }
        tx.Commit();
    }

    // 仅撤回来源确实被修改的记录，保留相同主题的独立来源。沿用消息编辑正在使用的事务。
    public static void Invalidate(DbTransaction tx,Turn prior)
    {
        if(Number(tx,"SELECT count(*) FROM turns WHERE id=$0 AND route=$1 AND rev=$2",prior.Id,prior.Route,prior.Revision)!=1)
            throw new ChatIssue("消息已被修改，重新打开后再试。");
        Execute(tx,"UPDATE turns SET included=0 WHERE route=$0 AND seq>(SELECT seq FROM turns WHERE id=$1)",prior.Route,prior.Id);
        var affected=new HashSet<string>();
        using(var records=Command(tx,"SELECT canonical_key FROM memories WHERE id IN(SELECT memory_id FROM memory_sources WHERE source_kind='turn' AND source_id=$0)",prior.Id))
        using(var rows=records.ExecuteReader())
            while(rows.Read()) affected.Add(rows.GetString(0));
        if(affected.Count==0) return;
        Execute(tx,"DELETE FROM memories WHERE id IN(SELECT memory_id FROM memory_sources WHERE source_kind='turn' AND source_id=$0)",prior.Id);
        foreach(string key in affected)
        {
            Promote(tx,key);
            Execute(tx,"UPDATE turns SET included=0 WHERE included=1 AND "+ReferencesTopic,key);
        }
    }

    public static List<MemoryNote> Heads(List<MemoryNote> notes) =>
        notes.DistinctBy(n=>Topic(n.Key)).ToList();
}
