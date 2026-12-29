using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Application;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed class IndexQuery
    {
        internal string Draft="",Words="";
        internal int Days;
        internal long Ceiling;
        internal Stack<long> Previous=new();
    }

    IndexQuery indexQuery=new();

    // 查询只涉及生活手记。以打开检索时的记录号为上界，新事件不会把正在阅读的结果挤到下一页。
    static long LastEntry(Companion owner)
    {
        using var command=MemoryDatabase(owner.Dialog).CreateCommand();
        command.CommandText="SELECT coalesce(max(rowid),0) FROM journal";
        return Convert.ToInt64(command.ExecuteScalar());
    }

    internal static (Receipt[] Found,long Next) LocateEntries(Companion owner,string query,int days,long before)
    {
        using var command=MemoryDatabase(owner.Dialog).CreateCommand();
        var phrases=query.Split((char[]?)null,StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var conditions=new List<string>{"rowid<$last"};
        Value(command,"$last",before);
        if(days>0)
        {
            DateTime from=owner.Now.LocalDateTime.Date.AddDays(1-days);
            conditions.Add("time>=$start");
            Value(command,"$start",new DateTimeOffset(from).ToUnixTimeMilliseconds());
        }
        for(int k=0;k<phrases.Length;k++)
        {
            var key="$p"+k;
            conditions.Add($"instr(lower(title || ' ' || detail),lower({key}))>0");
            Value(command,key,phrases[k]);
        }
        command.CommandText="SELECT rowid,id,category,subject,title,detail,delta,time FROM journal WHERE "+
            string.Join(" AND ",conditions)+" ORDER BY rowid DESC LIMIT 21";
        using var rows=command.ExecuteReader();
        var found=new List<Receipt>(20);
        long after=0;
        while(rows.Read())
        {
            if(found.Count==20)return(found.ToArray(),after);
            after=rows.GetInt64(0);
            found.Add(new(rows.GetString(1),rows.GetString(2),rows.GetString(3),rows.GetString(4),rows.GetString(5),rows.GetInt64(6),rows.GetInt64(7)));
        }
        return(found.ToArray(),0);
    }

    void JournalIndex()
    {
        var search=indexQuery;
        title.Text="查找手记";
        hint.Text="按标题和正文查找。多个词用空格隔开，结果需同时包含这些词。";
        var field=Chrome.EditBox(new TextBox{Text=search.Draft,FontSize=14,MaxLength=60,VerticalContentAlignment=VerticalAlignment.Center});
        Name(field,"手记关键词","entries.query");
        field.CaretIndex=field.Text.Length;
        field.TextChanged+=(_,_)=>search.Draft=field.Text;
        void Find(int days)
        {
            search.Days=days;
            search.Words=field.Text.Trim();
            search.Ceiling=LastEntry(pet)+1;
            search.Previous.Clear();
            Refresh(false,"entries.query");
        }
        var submit=Cmd("查找",()=>Find(search.Days),true,"entries.submit");
        CommitOnEnter(field,submit);
        var periods=Flow();
        foreach(var (n,label) in new[]{(0,"全部日期"),(1,"今天"),(7,"近七天"),(30,"近三十天")})
            periods.Children.Add(Filter(label,search.Days==n,()=>Find(n),"entries.days."+n));
        var line=Flow(submit);
        Append(line,Cmd("重置",()=>{field.Text="";Find(0);},id:"entries.reset"));
        Add(Paper(Stack(new Pair(field,line,172,10),periods),13));
        long cursor=search.Previous.TryPeek(out var pos)?pos:search.Ceiling;
        var (hits,next)=LocateEntries(pet,search.Words,search.Days,cursor);
        string scope=search.Words.Length>0?"「"+search.Words+"」":"全部手记";
        if(hits.Length==0)
        {
            Add(Paper(Entry("library","没找到符合条件的手记",search.Words.Length>0?"可缩短关键词或扩大日期范围。":"所选日期没有记录。")));
            return;
        }
        var pages=Flow();
        if(search.Previous.Count>0)
            pages.Children.Add(Cmd("上一页",()=>{search.Previous.Pop();Refresh(false,"entries.page");},id:"entries.back"));
        if(next>0)
            Append(pages,Cmd("更早的手记",()=>{search.Previous.Push(next);Refresh(false,"entries.page");},id:"entries.next"));
        string stats=$"{scope}　·　第 {search.Previous.Count+1} 页　{hits.Length} 条";
        var pageMark=Text(stats,13,"Hint",true);
        Name(pageMark,stats,"entries.page");
        Add(new Pair(pageMark,pages,160){Margin=new Thickness(0,0,0,6)});
        var results=Stack();
        foreach(var hit in hits)
        {
            var time=DateTimeOffset.FromUnixTimeMilliseconds(hit.Time).ToLocalTime();
            var details=ReceiptDetails(hit);
            var caption=$"{time:yyyy/MM/dd HH:mm}"+(details.Length==0?"":"　"+details);
            var amount=hit.Delta==0?null:Text((hit.Delta>0?"+":"")+Rules.Money(hit.Delta)+" 贝壳",14,hit.Delta>0?"Mint":"Amber",true);
            if(results.Children.Count>0)results.Children.Add(Rule());
            results.Children.Add(Entry(null,ReceiptHeading(hit),caption,amount));
        }
        Add(Paper(results));
    }
}
