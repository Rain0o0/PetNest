using System.Data.Common;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static DbConnection MemoryDatabase(IDialogStore store) =>
        (DbConnection)store.GetType().GetField("db",Instance)!.GetValue(store)!;

    public static void SaveNote(IDialogStore store,string key,string value,Turn? source,MemoryNote? previous)
    {
        if(previous is { Revision:>0 }) MemoryLedger.Change(MemoryDatabase(store),previous,value);
        else store.Remember(key,value,source);
    }

    static void MemoryThreads(Window host,StackPanel list,Button add)
    {
        if(TopRow(list,add) is not { } header) return;
        var store=(IDialogStore)host.GetType().GetProperty("History",Instance)!.GetValue(host)!;
        var notes=store.Notes();
        if(notes.Count==0) return;
        var topics=notes.GroupBy(n=>MemoryLedger.Topic(n.Key)).Select(g=>g.ToList()).ToArray();
        int first=list.Children.IndexOf(header)+1;
        var rows=list.Children.OfType<FrameworkElement>().Skip(first).Take(topics.Length).ToArray();
        if(rows.Length!=topics.Length || rows.Any(r=>FindAction(r,"订正")==null || FindAction(r,"忘记")==null)) return;
        if(Labeled(header,"已有 ") is { } counter) counter.Text=$"{topics.Length} 个主题 · {notes.Count} 条记录";
        list.Children.RemoveRange(first,rows.Length);
        var cards=new StackPanel();
        list.Children.Insert(first,cards);

        bool ConfirmNote(string title,string text)=>(bool)host.GetType().GetMethod("Confirm",BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null,[host,title,text])!;
        void Open(MemoryNote note)=>host.GetType().GetMethod("NoteEditor",Instance)!.Invoke(host,[note,null,null]);
        void Remove(MemoryNote note,bool topic)
        {
            string label=MemoryLedger.Topic(note.Key);
            string copy=topic ? $"忘记「{label}」下的全部记录？" : $"只忘记这条记录？\n{note.Value}\n";
            if(!ConfirmNote(topic?"忘记整个主题":"忘记这条记录",copy+"相关聊天原文仍可查看。")) return;
            host.GetType().GetMethod("StopDialog",Instance)!.Invoke(host,null);
            if(topic) store.Revoke(note.Key);
            else MemoryLedger.Change(MemoryDatabase(store),note,null);
            host.GetType().GetMethod("Render",Instance)!.Invoke(host,[true]);
        }

        FrameworkElement ThreadCard(List<MemoryNote> group,int index)
        {
            string id="memory."+index;
            var head=group[0];
            string label=MemoryLedger.Topic(head.Key);
            var body=new StackPanel();
            var details=new StackPanel();
            var append=ResourceButton(host,list,"补充",id+".add",()=>Open(new MemoryNote(head.Key,"",0)));
            var actions=Flow(append);
            string summary=Conversation.TopicSummary(group);
            if(group.Count==1)
            {
                Append(actions,ResourceButton(host,list,"订正",id+".edit.0",()=>Open(head)));
                Append(actions,ResourceButton(host,list,"忘记",id+".remove.0",()=>Remove(head,false)));
                summary=head.Value;
            }
            else
            {
                string more=$"原文 {group.Count} 条";
                Button toggle=null!;
                toggle=ResourceButton(host,list,more,id+".show",()=>
                {
                    if(details.Children.Count>0)
                    {
                        details.Children.Clear();
                        ButtonText(toggle,more,id+".show");
                        return;
                    }
                    ButtonText(toggle,"收起原文",id+".show");
                    int shown=0;
                    void Batch()
                    {
                        int end=Math.Min(group.Count,shown+6);
                        while(shown<end)
                        {
                            int at=shown++;
                            var row=group[at];
                            var edit=ResourceButton(host,list,"订正",id+".edit."+at,()=>Open(row));
                            var remove=ResourceButton(host,list,"忘记这条",id+".remove."+at,()=>Remove(row,false));
                            details.Children.Add(Rule(10));
                            var text=Text(row.Value,13,"Ink");
                            details.Children.Add(IconRow(null,at==0?Stack(Text("最新",12,"Mint",true,0,3),text):text,Flow(edit,remove)));
                        }
                        if(shown<group.Count)
                        {
                            Button next=null!;
                            next=ResourceButton(host,list,$"继续查看 · 还剩 {group.Count-shown} 条",id+".more",()=>
                            {
                                details.Children.Remove(next);
                                Batch();
                            });
                            next.Margin=new Thickness(0,10,0,0);
                            details.Children.Add(next);
                        }
                        else
                        {
                            var forget=ResourceButton(host,list,"忘记整个主题",id+".forget",()=>Remove(head,true));
                            forget.Margin=new Thickness(0,12,0,0);
                            forget.HorizontalAlignment=HorizontalAlignment.Right;
                            details.Children.Add(forget);
                        }
                    }
                    Batch();
                });
                Append(actions,toggle);
            }
            var title=Text(label,15,"Ink",true);
            var note=Text(summary,13,"Hint",false,4);
            body.Children.Add(IconRow(null,Stack(title,note),actions));
            body.Children.Add(details);
            return Paper(body);
        }

        int visible=0;
        void Page()
        {
            int end=Math.Min(topics.Length,visible+6);
            while(visible<end)
            {
                cards.Children.Add(ThreadCard(topics[visible],visible));
                visible++;
            }
            if(visible==topics.Length) return;
            Button next=null!;
            next=ResourceButton(host,list,$"更多主题 · 还剩 {topics.Length-visible} 个","memory.more",()=>
            {
                cards.Children.Remove(next);
                Page();
            });
            cards.Children.Add(next);
        }
        Page();
    }
}
