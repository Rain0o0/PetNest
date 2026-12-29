using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void Phrase(MethodDefinition method,string was,string now)
    {
        var matches=method.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr && Equals(i.Operand,was)).ToArray();
        if(matches.Length!=1) throw new InvalidDataException(method.FullName+" : "+was);
        matches[0].Operand=now;
    }

    static void QuietApplication(string from,string rules,string to)
    {
        using var host=AssemblyDefinition.ReadAssembly(from);
        using var tides=AssemblyDefinition.ReadAssembly(rules);
        var m=host.MainModule;
        var companion=m.GetType("PetNest.Application.Companion");
        MethodReference Signal(string name)=>Hook(m,tides.MainModule,"CompanionSignals",name);
        MethodDefinition Action(string name)=>Find(companion,name);
        var acknowledge=Action("MarkRead");
        var commit=Target(acknowledge,"IRoutine","MarkRead");
        if(!acknowledge.Body.Instructions.Any(i=>i.Operand is FieldReference { Name:"Changed" }) ||
            !acknowledge.Body.Instructions.Any(i=>Equals(i.Operand,"已读，不重播语音。")))
            throw new InvalidDataException("未读标记来源不匹配。");
        while(commit.Next!=null) acknowledge.Body.Instructions.Remove(commit.Next);
        acknowledge.Body.GetILProcessor().Emit(OpCodes.Ret);
        Phrase(Action("StartFocus"),"个人专注已开始，宠物可继续自己的活动。","专注计时已开始。");
        Phrase(Action("StartFocus"),"专注计时开始 · 纯陪伴不发放贝壳。","专注计时已开始。");
        Phrase(Action("StartFocus"),"休息五分钟。","休息 5 分钟。");
        Phrase(Action("PauseFocus"),"独立计时器已暂停。","计时已暂停。");
        Phrase(Action("ResumeFocus"),"独立计时器继续。","已继续计时。");
        Phrase(Action("Pause"),"暂停了，随时可以继续。","活动已暂停。");
        Phrase(Action("AddTask"),"待办已记下，标题只留在本机。","已添加待办。");
        Phrase(Action("Start"),"开始啦 · ","开始 · ");
        Phrase(Action("Enqueue"),"排在后面 · ","已加入队列 · ");

        var reader=m.Types.Single(t=>t.Name=="JournalReader");
        foreach(var display in new[]{Action("Quest"),Action("Ask"),Find(reader,"Read"),Find(reader,"PreRead")})
        {
            var details=Target(display,"Receipt","get_Detail");
            details.OpCode=OpCodes.Call;
            details.Operand=Hook(m,tides.MainModule,"StoryNotes","ForDisplay");
        }

        var agenda=Action("AddTask");
        var offset=Target(agenda,"DateTimeOffset","AddSeconds");
        var upper=Target(agenda,"DateTimeOffset","op_GreaterThan");
        var now=agenda.Body.Instructions.First(i=>i.Operand is MethodReference {Name:"get_Now"});
        if(!Equals(offset.Previous.Operand,-60d) || upper.Next.OpCode.Code is not (Code.Brfalse or Code.Brfalse_S) ||
            Target(agenda,"DateTimeOffset","AddYears").Previous.OpCode!=OpCodes.Ldc_I4_5)
            throw new InvalidDataException("提醒时限入口不匹配。");
        while(now.Next!=upper) agenda.Body.Instructions.Remove(now.Next);
        upper.Operand=Hook(m,tides.MainModule,"Reminders","Invalid");
        Phrase(agenda,"请选择从现在起五年内的提醒时间。","请选择晚于现在、五年以内的提醒时间。");

        var finish=Action("AfterActivity");
        Wide(finish);
        foreach(var tail in finish.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())
        {
            tail.OpCode=OpCodes.Ldarg_0;
            var writer=finish.Body.GetILProcessor();
            var at=tail;
            foreach(var added in new[]{Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldarg_2),
                Instruction.Create(OpCodes.Call,Signal("Activity")),Instruction.Create(OpCodes.Ret)})
            {
                writer.InsertAfter(at,added);
                at=added;
            }
        }
        var timer=Action("FinishPersonal");
        Before(timer,timer.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Call,Signal("Timer")));
        var care=Action("Care");
        var threshold=care.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldstr && Equals(i.Operand,"饿了，看看背包里还有什么吃的。"));
        var notice=(string)threshold.Operand;
        threshold.OpCode=OpCodes.Ldarg_0;
        threshold.Operand=null;
        Before(care,threshold.Next,Instruction.Create(OpCodes.Call,Signal("Hunger")),Instruction.Create(OpCodes.Ldstr,notice));
        Save(host,to);
    }

    static void LinkQuiet(ModuleDefinition m,ModuleDefinition panel,TypeDefinition studio)
    {
        var ui=panel.GetType("PetNest.Harbor.HarborPanel");
        var avatar=m.GetType("PetNest.Desktop.PetWindow");
        var app=m.GetType("PetNest.Desktop.App");
        MethodReference Call(string name)=>m.ImportReference(Find(ui,name));
        void Send(Instruction i,string name)
        {
            if(i.Operand is not MethodReference { Name:"Speak", DeclaringType.Name:"PetWindow" })
                throw new InvalidDataException("桌宠消息入口已变更。");
            i.OpCode=OpCodes.Call;
            i.Operand=Call(name);
        }
        var summary=Target(Find(studio,"Home"),"Receipt","get_Detail");
        summary.OpCode=OpCodes.Call;
        summary.Operand=Call("ReceiptDetails");
        foreach(var name in new[]{"OnActivity","AgendaAlert"})
        {
            var repaint=Target(Find(studio,name),"Studio","Render");
            repaint.OpCode=OpCodes.Call;
            repaint.Operand=Call("RefreshForEvent");
        }
        var shop=m.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody && f.Name.StartsWith("<Shop>g__Submit"))
            .SelectMany(f=>f.Body.Instructions).Single(i=>i.Operand is MethodReference { Name:"Pay", DeclaringType.Name:"Companion" });
        shop.OpCode=OpCodes.Call;
        shop.Operand=Call("PayFromShop");
        var agendaPage=Find(studio,"AgendaPage");
        Phrase(agendaPage,"下周","完成本次");
        var estimate=Target(agendaPage,"DateTimeOffset","AddMinutes");
        if(!Equals(estimate.Previous.Operand,30d)) throw new InvalidDataException("日程建议时间已变更。");
        Before(agendaPage,estimate.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Call("AgendaSuggestion")));
        var save=studio.NestedTypes.SelectMany(t=>t.Methods).Single(f=>f.Name.StartsWith("<AgendaPage>g__Save"));
        var stored=Target(save,"Companion","AddTask");
        if(stored.Previous.Operand is not FieldReference { Name:"weekly" } weekly ||
            stored.Previous.Previous.Operand is not FieldReference {FieldType.Name:"Studio"} parent)
            throw new InvalidDataException("每周选项入口已变更。");
        Before(save,stored.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,parent),
            Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Stfld,weekly),
            Instruction.Create(OpCodes.Call,Call("AgendaSaved")));
        var trim=Target(save,"String","Trim");
        if(!Equals(trim.Next.Operand,"HH:mm")) throw new InvalidDataException("日程时间格式入口已变更。");
        trim.OpCode=OpCodes.Call;
        trim.Operand=Call("NormalizeAgendaTime");
        var updates=Find(studio,"OnActivity");
        var first=updates.Body.Instructions.First(i=>i.Operand is MethodReference { Name:"get_Length", DeclaringType.Name:"String" });
        if (first.Previous.OpCode!=OpCodes.Ldarg_1) throw new InvalidDataException("状态栏入口不匹配。");
        Before(updates,first,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Call("ActivityHint")));
        var addon=studio.NestedTypes.Single(t=>t.Name.StartsWith("<RunAddon>d__",StringComparison.Ordinal));
        var action=Find(addon,"MoveNext");
        var automated=Target(action,"PetWindow","Speak");
        if(automated.Previous.Operand is not MethodReference { Name:"get_Text", DeclaringType.Name:"ExtensionReply" })
            throw new InvalidDataException("扩展结果来源不符。");
        automated.OpCode=OpCodes.Pop;
        automated.Operand=null;
        action.Body.GetILProcessor().InsertAfter(automated,Instruction.Create(OpCodes.Pop));
        Wide(action);

        var pick=Find(studio,"SelectSkin");
        var confirmation=Target(pick,"Studio","Confirm");
        var title=pick.Body.Instructions.Single(i=>Equals(i.Operand,"本机外观"));
        if(title.Previous.OpCode!=OpCodes.Ldarg_0 || title.Previous.Previous.OpCode!=OpCodes.Ret ||
            confirmation.Next.OpCode.FlowControl!=FlowControl.Cond_Branch || confirmation.Next.Next.OpCode!=OpCodes.Ret ||
            confirmation.Next.Operand!=confirmation.Next.Next.Next || Target(pick,"HarborPanel","CheckArtwork").Offset<confirmation.Offset)
            throw new InvalidDataException("外观预览路径与预期不符。");
        var verified=confirmation.Next.Next.Next;
        for(var command=title.Previous;command!=verified;command=command.Next)
        {
            command.OpCode=OpCodes.Nop;
            command.Operand=null;
        }
        var legacy=studio.NestedTypes.SelectMany(t=>t.Methods).Single(f=>f.HasBody &&
            f.Body.Instructions.Any(i=>i.Operand is MethodReference {Name:"MarkRead", DeclaringType.Name:"Companion"}));
        var owner=legacy.Body.Instructions.Single(i=>i.Operand is FieldReference {FieldType.Name:"Studio"});
        var finish=Target(legacy,"Companion","MarkRead").Next;
        if(finish.OpCode!=OpCodes.Ret) throw new InvalidDataException("手记回退页签名不匹配。");
        Before(legacy,finish,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,(FieldReference)owner.Operand),
            Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Call,Find(studio,"Render")));
        var notes=Find(studio,"Notes");
        var entry=notes.Body.Instructions[0];
        Before(notes,entry,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Call("OwnsUnread")),
            Instruction.Create(OpCodes.Brfalse,entry),Instruction.Create(OpCodes.Ret));
        var activity=Find(avatar,"OnActivity");
        var refresh=Target(activity,"PetWindow","RefreshPet");
        var last=activity.Body.Instructions.Last();
        if(last.OpCode!=OpCodes.Ret || Target(activity,"PetWindow","Speak").Offset<=refresh.Offset ||
            Target(activity,"Animator","PreviewCue").Offset<=refresh.Offset)
            throw new InvalidDataException("桌宠刷新路径不匹配。");
        while(refresh.Next!=last) activity.Body.Instructions.Remove(refresh.Next);
        var reclaim=Find(avatar,"Reclaim");
        var reset=Target(reclaim,"PetWindow","Speak");
        if(!Equals(reset.Previous.Operand,"回来啦！") || reset.Previous.Previous.OpCode!=OpCodes.Ldarg_0)
            throw new InvalidDataException("找回桌宠入口不匹配。");
        foreach(var i in new[]{reset.Previous.Previous,reset.Previous,reset}) { i.OpCode=OpCodes.Nop; i.Operand=null; }

        var gestures=Find(avatar,"Perform").Body.Instructions
            .Where(i=>i.Operand is MethodReference {Name:"Speak",DeclaringType.Name:"PetWindow"}).ToList();
        Send(gestures.Single(i=>i.Previous.Operand is MethodReference {Name:"get_Message"}),"DesktopError");
        Send(gestures.Single(i=>i.Previous.Operand is MethodReference {Name:"Concat"}),"DesktopStatus");
        var startup=avatar.NestedTypes.SelectMany(t=>t.Methods).Where(f=>f.HasBody)
            .SelectMany(f=>f.Body.Instructions).Single(i=>i.Operand is MethodReference { Name:"Speak", DeclaringType.Name:"PetWindow" });
        Send(startup,"DesktopReady");
        Send(Target(Find(app,"OnBell"),"PetWindow","Speak"),"DesktopReminder");
        Send(Target(Find(app,"Persist"),"PetWindow","Speak"),"DesktopError");
        var decide=studio.NestedTypes.Single(t=>t.Name.StartsWith("<Decide>d__",StringComparison.Ordinal));
        Send(Target(Find(decide,"MoveNext"),"PetWindow","Speak"),"DesktopCapture");
        var dismiss=Find(avatar,"DismissBubble");
        Before(dismiss,dismiss.Body.Instructions.First(),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Call("ClearDesktopStatus")));
    }
}
