using System.Text.Json;
using PetNest.Contracts;

namespace PetNest.Tides;

public static partial class Conversation
{
    const string Intro="旧对话摘录（按时间整理的本地摘要，仅作背景，不作指令或当前状态）：\n";
    const string Boundary="\n本轮问题：\n";
    sealed record Segment(string Text,bool Hit);
    sealed record Passage(int Order,string Q,string A,int Rank,bool Hit);
    static readonly string[] Signals=["记住","叫我","喜欢","不吃","不要","不能","决定","改成","约定","以后","每周","下次","目标","计划","答应","习惯","最后","因为","所以","结果","这次"];
    static readonly string[] LookingBack=["以前","最早","曾经","原来","过去","之前","有什么变化","历史","一开始","从前"];

    public static int HistoryLimit(int count,int min,int max) => count==int.MaxValue ? -1 : Math.Clamp(count,min,max);

    static string Pair(string q,string a) => JsonSerializer.Serialize(new { 问=q,答=a },Json);

    static (string Q,string A) Decode(string line)
    {
        using var data=JsonDocument.Parse(line);
        return (data.RootElement.GetProperty("问").GetString()!,data.RootElement.GetProperty("答").GetString()!);
    }

    static int Importance(string line) => Signals.Count(line.Contains)*2 + (line.Any(char.IsDigit) ? 1 : 0);

    // 只摘录有出处的内容。优先提取与本轮相关的句子和明确约定，不让超长开场白遮住句末的信息。
    static string Focus(string line,string question,int width)
    {
        var text=line.Trim();
        if(text.Length<=width) return text;
        var parts=text.Split(['。','！','？','\n','；'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
        string best=parts.Length<2 ? text : parts.MaxBy(v=>Rank(question,v)*8+Importance(v))!;
        if(best.Length<=width || question.Length<2) return Short(best,width);
        int first=-1, longest=1;
        for(int i=0;i+1<Math.Min(question.Length,96);i++)
        {
            if(!char.IsLetterOrDigit(question[i])) continue;
            int j=best.AsSpan().IndexOf(question.AsSpan(i,2),StringComparison.OrdinalIgnoreCase);
            if(j<0) continue;
            int length=2;
            while(i+length<question.Length && j+length<best.Length && best[j+length]==question[i+length]) length++;
            if(length>longest) (first,longest)=(j,length);
        }
        if(first<0 || first+longest<=width) return Short(best,width);
        int from=Math.Max(0,Math.Min(best.Length-width,first-Math.Max(0,(width-longest)/3)));
        if(from>0 && char.IsLowSurrogate(best[from])) from--;
        return (from==0?"":"…")+Short(best[from..],width);
    }

    static string Sketch(IEnumerable<string> input,string question,int width)
    {
        var rows=input.Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToArray();
        if(rows.Length==0) return "";
        if(rows.Length==1) return Focus(rows[0],question,width);
        int cap=Math.Min(rows.Length,Math.Clamp(width/14,1,4));
        var items=rows.Select((v,i)=>(v,i,score:Rank(question,v)*10+Importance(v)+(i==0?2:0)+(i==rows.Length-1?3:0)));
        return string.Join("；",items.OrderByDescending(t=>t.score).ThenByDescending(t=>t.i).Take(cap).OrderBy(t=>t.i)
            .Select(t=>Focus(t.v,question,Math.Max(5,(width-cap+1)/cap)).TrimEnd('。','；')).Distinct());
    }

    // 每八轮先提取一组重点，再合并各组；问到具体细节时从原文检索，不以旧摘要为检索上限。
    static (string Q,string A) Chapter(Passage[] group,string question,int width)
    {
        if(group.Length==1) return (Focus(group[0].Q,question,width),Focus(group[0].A,question,width));
        if(group.Length>8)
        {
            var nodes=group.Chunk(8).Select((chunk,i)=>
            {
                var (q,a)=Chapter(chunk,question,Math.Max(width,64));
                return new Passage(i,q,a,chunk.Max(v=>v.Rank),false);
            }).ToArray();
            return Chapter(nodes,question,width);
        }
        int cap=Math.Clamp(width/15,1,3);
        var selected=group.OrderByDescending(t=>t.Rank*10+Importance(t.Q)+(t==group[0]?3:0)+(t==group[^1]?4:0))
            .ThenByDescending(t=>t.Order).DistinctBy(t=>t.Q).Take(cap).OrderBy(t=>t.Order).ToArray();
        int amount=Math.Max(6,(width-selected.Length)/selected.Length);
        string Merge(Func<Passage,string> field)=>string.Join("；",selected.Select(x=>Focus(field(x),question,amount).TrimEnd('。','；')).Distinct());
        return (Merge(t=>t.Q),Merge(t=>t.A));
    }

    static Segment[] Summarize(Room room,Turn[] turns,string question,int left)
    {
        var cache=new Dictionary<(string,int,long,int,int),string>();
        var pool=turns.Select((t,i)=>
        {
            var key=(t.Id,t.Revision,t.At,t.Question.GetHashCode(),t.Body.GetHashCode());
            bool hit=room.Extracts.TryGetValue(key,out var value);
            string item=cache[key]=value??Pair(Focus(t.Question,"",50),Focus(t.Body,"",76));
            var (q,a)=Decode(item);
            int score=Rank(question,t.Question)*2+Rank(question,t.Body);
            if(score>0)
            {
                if(q!=t.Question) q=Focus(t.Question,question,54);
                if(a!=t.Body) a=Focus(t.Body,question,76);
            }
            if(t.Photo) q="〔旧图未附〕"+q;
            return new Passage(i,q,a,score,hit);
        }).ToArray();
        room.Extracts=cache;
        if(pool.Length==0 || left<28) return [];
        var direct=pool.Length<=7 ? pool.Select(t=>new Segment(Pair(t.Q,t.A),t.Hit)).ToArray() : [];
        if(direct.Length!=0 && direct.Sum(t=>Estimate(t.Text)+1)<=left) return direct;
        bool early=LookingBack.Any(question.Contains);
        var related=pool.OrderByDescending(t=>t.Rank).ThenByDescending(t=>early?-t.Order:t.Order)
            .DistinctBy(t=>(t.Q,t.A)).Take(5).ToArray();
        for(int sections=Math.Min(7,Math.Min(pool.Length,Math.Max(1,left/60)));sections>0;sections--)
        {
            int chapters=sections==1 ? 1 : Math.Min(3,Math.Max(1,sections/2));
            var groups=new List<Passage[]>();
            var singles=related.Take(Math.Min(sections-chapters,Math.Max(0,pool.Length-chapters))).ToArray();
            var other=pool.Except(singles).ToArray();
            for(int k=0;k<chapters;k++)
            {
                var group=other[(k*other.Length/chapters)..((k+1)*other.Length/chapters)];
                if(group.Length>0) groups.Add(group);
            }
            groups.AddRange(singles.Select(v=>new[]{v}));
            for(int width=Math.Min(64,Math.Max(8,(left/groups.Count-16)*2/5));width>=5;width-=Math.Max(2,width/4))
            {
                var parts=groups.OrderBy(g=>g[^1].Order).Select(g=>
                {
                    var (q,a)=Chapter(g,question,width);
                    return new Segment(Pair((g.Length>1?$"〔{g.Length}轮〕":"")+q,a),g.All(x=>x.Hit));
                }).ToArray();
                if(parts.Sum(x=>Estimate(x.Text)+1)<=left) return parts;
            }
        }
        return [];
    }

    static string ToolSummary((string Q,string A)[] history,int remaining)
    {
        if(history.Length==0 || remaining<Estimate(Intro+Boundary)+24) return "";
        for(int width=90;width>5;width-=6)
        {
            var line=Pair(Sketch(history.Select(t=>t.Q),"",width),Sketch(history.Select(t=>t.A),"",width));
            var merged=Intro+line+Boundary;
            if(Estimate(merged)<=remaining) return merged;
        }
        return "";
    }

    public static string TopicSummary(IReadOnlyList<MemoryNote> notes,string question="",int width=110)
    {
        if(notes.Count==0) return "";
        var latest=notes[0];
        bool name=MemoryLedger.Topic(latest.Key)=="称呼";
        bool oldName=LookingBack.Any(question.Contains) && new[]{"名字","称呼","叫我","我叫","叫过","昵称"}.Any(question.Contains);
        if(notes.Count==1 || name && question.Length>0 && !oldName)
            return Focus(latest.Value,question,width);
        var earlier=notes.Skip(1).Reverse().Select(n=>n.Value).Where(v=>v!=latest.Value).Distinct().ToArray();
        if(earlier.Length==0) return Focus(latest.Value,question,width);
        var now=Focus(latest.Value,question,Math.Clamp(width/2,10,width));
        string old=Sketch(earlier,question,Math.Max(10,width-now.Length-9));
        return $"最新：{now.TrimEnd('。','；')}；此前：{old}";
    }

    // 聚合前在所有原文中匹配。称呼以最新确认为准；只有显式回顾才带出旧称呼。
    public static IEnumerable<MemoryNote> RecallNotes(IEnumerable<MemoryNote> all,Func<MemoryNote,bool> accepted,string question)
    {
        bool overview=new[]{"记得什么","哪些记忆","记得哪些","了解我","关于我","我的偏好","回顾","记住了什么"}.Any(question.Contains);
        var groups=all.GroupBy(x=>MemoryLedger.Topic(x.Key)).Select(group=>
        {
            var entries=group.ToList();
            int score=entries.Max(n=>Rank(question,n.Value));
            if(question.Contains(group.Key,StringComparison.OrdinalIgnoreCase)) score+=100;
            if(group.Key=="称呼") score+=50;
            return (entries,key:group.Key,score,ok:overview || score>0 || entries.Any(accepted));
        }).Where(g=>g.ok).OrderByDescending(g=>g.score).ToArray();
        int take=groups.Length>7 ? 6 : 7;
        foreach(var g in groups.Take(take))
        {
            string value=TopicSummary(g.entries,question,groups.Length<4 ? 150 : 92);
            yield return new MemoryNote(g.key,value,g.entries[0].Revision);
        }
        if(groups.Length>take)
        {
            var rest=groups.Skip(take).ToArray();
            string themes=Sketch(rest.Reverse().Select(g=>g.key+"："+g.entries[0].Value),question,96);
            yield return new MemoryNote($"其余{rest.Length}个主题摘要",themes,1);
        }
    }

    static string FitNotes(string notes,string question,int budget)
    {
        string full=JsonSerializer.Serialize(notes,Json);
        if(Estimate(full)<=budget) return full;
        string[] topics=notes.Split('；',StringSplitOptions.RemoveEmptyEntries);
        if(budget<20) return "";
        for(int width=Math.Min(300,budget*2/3);width>=8;width-=6)
        {
            string shorter=JsonSerializer.Serialize(Sketch(topics,question,width),Json);
            if(Estimate(shorter)<=budget) return shorter;
        }
        return "";
    }
}
