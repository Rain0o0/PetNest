using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void Wide(MethodDefinition method)
    {
        var jumps=typeof(OpCodes).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)!)
            .Where(o=>o.OperandType==OperandType.InlineBrTarget).ToDictionary(o=>o.Name);
        foreach(var i in method.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
            i.OpCode=jumps[i.OpCode.Name[..^2]];
    }

    static void Before(MethodDefinition method,Instruction anchor,params Instruction[] inserts)
    {
        Wide(method);
        var il=method.Body.GetILProcessor();
        foreach(var insert in inserts) il.InsertBefore(anchor,insert);
    }

    static MethodReference Hook(ModuleDefinition m,ModuleDefinition core,string type,string name) =>
        m.ImportReference(Find(core.GetType("PetNest.Tides."+type),name));

    static Instruction Target(MethodDefinition method,string type,string name) =>
        method.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name==name && r.DeclaringType.Name==type);

    static void LinkMemory(string from,string rules,string to)
    {
        using var host=AssemblyDefinition.ReadAssembly(from);
        using var tides=AssemblyDefinition.ReadAssembly(rules);
        var m=host.MainModule;
        var core=tides.MainModule;
        if(host.Name.Name=="Contracts")
        {
            var address=Find(m.GetType("PetNest.Contracts.ChatOptions"),"Address");
            address.Body.Instructions.Single(i=>i.Operand is "请填 HTTPS 接口地址，不要把密钥放进网址。").Operand=
                "请填写 HTTPS 服务地址，例如 https://api.example.com/v1。";
        }
        else if(host.Name.Name=="Application")
        {
            var session=m.GetType("PetNest.Application.DialogSession");
            var state=session.NestedTypes.Single(t=>t.Name.StartsWith("<SendAsync>"));
            var send=Find(state,"MoveNext");
            var count=Target(send,"IDialogStore","Turns").Previous.Previous.Previous;
            if(count.Operand is not sbyte n || n!=40) throw new InvalidDataException("历史读取点不符");
            count.OpCode=OpCodes.Ldc_I4;
            count.Operand=int.MaxValue;
            var capture=state.Fields.Single(f=>f.Name=="<>8__1");
            var question=session.NestedTypes.Single(t=>t.FullName==capture.FieldType.FullName).Fields.Single(f=>f.Name=="question");
            Instruction NotesCall(string name)=>send.Body.Instructions.Single(i=>i.Operand is GenericInstanceMethod g && g.Name==name && g.GenericArguments[0].Name=="MemoryNote");
            var where=NotesCall("Where");
            Before(send,where,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,capture),Instruction.Create(OpCodes.Ldfld,question));
            where.Operand=Hook(m,core,"Conversation","RecallNotes");
            var take=NotesCall("Take");
            if(take.Previous.OpCode!=OpCodes.Ldc_I4_3) throw new InvalidDataException("偏好入口不符");
            take.Previous.OpCode=OpCodes.Ldc_I4_7;
            send.Body.Instructions.Single(i=>i.Operand is "只给完整、简短的结论，省略推理过程和内部标记。").Operand=
                "简短、完整地回答。只写对白和 **动作或内心独白**，不展示推理或控制字段。";
            var guide=m.GetType("PetNest.Application.ReplyIntent").Fields.Single(f=>f.Name=="Guide");
            guide.Constant=((string)guide.Constant).Replace("，不含隐私","").Replace("reply 为必填中文正文","reply 为必填中文正文，内心独白和动作置于 **双星号** 内");
            LinkSpeechText(m,core);
        }
        else
        {
            var store=m.GetType("PetNest.Infrastructure.Store");
            var read=Find(store,"ReadTurn");
            Before(read,read.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),Instruction.Create(OpCodes.Call,Hook(m,core,"ReplyText","History")));
            Target(Find(store,"Turns"),"Math","Clamp").Operand=Hook(m,core,"Conversation","HistoryLimit");
            string active=(string)core.GetType("PetNest.Tides.MemoryLedger").Fields.Single(f=>f.Name=="Active").Constant;
            var strings=m.GetTypes().SelectMany(t=>t.Methods).Where(x=>x.HasBody).SelectMany(x=>x.Body.Instructions).Where(i=>i.OpCode==OpCodes.Ldstr).ToArray();
            Instruction Sql(string prefix)=>strings.Single(i=>((string)i.Operand).StartsWith(prefix,StringComparison.Ordinal));
            Sql("SELECT canonical_key,value,rev FROM memories WHERE ").Operand="SELECT canonical_key,value,rev FROM memories WHERE "+active+
                " AND (valid_until IS NULL OR valid_until>$0) ORDER BY valid_from DESC,rowid DESC";
            Sql(" WHERE subject='user' AND status='confirmed'").Operand=" WHERE "+active;
            Sql("SELECT count(*) FROM memories WHERE status<>'confirmed'").Operand=
                "SELECT count(*) FROM memories WHERE NOT ("+active+") OR length(value)>160 OR length(canonical_key)>32";
            foreach(var (method,target,field) in new[]{("Remember","Add","db"),("Revoke","Revoke","db"),("Invalidate","Invalidate","transaction")})
            {
                var hook=Find(store,method);
                hook.Body=new MethodBody(hook);
                var il=hook.Body.GetILProcessor();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld,store.Fields.Single(f=>f.Name==field));
                foreach(var p in hook.Parameters) il.Emit(OpCodes.Ldarg,p);
                il.Emit(OpCodes.Call,Hook(m,core,"MemoryLedger",target));
                il.Emit(OpCodes.Ret);
                if(method!="Invalidate")
                {
                    var capture=store.NestedTypes.Single(t=>t.Methods.Any(v=>v.Name.StartsWith("<"+method+">b__")));
                    if(capture.Methods.Count!=2) throw new InvalidDataException("记忆事务入口不符");
                    store.NestedTypes.Remove(capture);
                }
            }
        }
        Save(host,to);
    }

    static void LinkEcho(ModuleDefinition host,ModuleDefinition panel,ModuleDefinition core,TypeDefinition studio)
    {
        var ui=panel.GetType("PetNest.Harbor.HarborPanel");
        var editor=Find(studio,"NoteEditor");
        var save=Target(editor,"IDialogStore","Remember");
        Before(editor,save,Instruction.Create(OpCodes.Ldarg_1));
        save.OpCode=OpCodes.Call;
        save.Operand=host.ImportReference(Find(ui,"SaveNote"));
        editor.Body.Instructions.Single(i=>i.Operand is "称呼").Operand="偏好";
        var category=Target(editor,"ReplyIntent","get_Category");
        if(category.Next.Operand is not "·") throw new InvalidDataException("建议主题入口不符");
        for(var i=category.Next;i.OpCode!=OpCodes.Br;i=i.Next)
        {
            if(i.OpCode.FlowControl is FlowControl.Cond_Branch or FlowControl.Return) throw new InvalidDataException("建议主题边界不符");
            i.OpCode=OpCodes.Nop;
            i.Operand=null;
        }
        var settings=Find(studio,"Connections");
        var notes=Target(settings,"IDialogStore","Notes");
        Before(settings,notes.Next,Instruction.Create(OpCodes.Call,Hook(host,core,"MemoryLedger","Heads")));
        LinkVoice(host,core,studio);
    }
}
