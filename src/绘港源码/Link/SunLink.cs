using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void Widen(MethodDefinition method)
    {
        foreach (var i in method.Body.Instructions)
        {
            if (i.OpCode.OperandType != OperandType.ShortInlineBrTarget) continue;
            i.OpCode = (OpCode)typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2])!.GetValue(null)!;
        }
    }

    static void Before(ILProcessor il, Instruction at, params Instruction[] code)
    {
        foreach (var i in code) il.InsertBefore(at, i);
    }

    static FieldDefinition FieldOf(TypeDefinition type, string name) => type.Fields.Single(f => f.Name == name);
    static Instruction CallSite(MethodDefinition m, string owner, string name) =>
        m.Body.Instructions.Single(i => i.Operand is MethodReference r && r.DeclaringType.Name == owner && r.Name == name);
    static MethodDefinition AsyncBody(TypeDefinition type, string method) =>
        Find(type.NestedTypes.Single(t => t.Name.StartsWith("<" + method + ">d__")), "MoveNext");

    static void LinkSun(string input, string rules, string dest)
    {
        using var host = AssemblyDefinition.ReadAssembly(input);
        using var core = AssemblyDefinition.ReadAssembly(rules);
        var module = host.MainModule;
        MethodReference Import(string name, string type = "Living") =>
            module.ImportReference(Find(core.MainModule.GetType("PetNest.Tides." + type), name));
        if (host.Name.Name == "Infrastructure")
        {
            var store = module.GetType("PetNest.Infrastructure.Store");
            MethodDefinition Closure(string prefix) => store.NestedTypes.SelectMany(t => t.Methods)
                .Single(m => m.Name == "<" + prefix + ">b__0");
            var meal = Closure("Tend");
            Widen(meal);
            var il = meal.Body.GetILProcessor();
            var sql = meal.Body.Instructions.Single(i => i.Operand is "UPDATE pet SET satiety=65 WHERE satiety<35");
            sql.Operand = "UPDATE pet SET satiety=35 WHERE satiety<35";
            var receipt = meal.Body.Instructions.Single(i => i.Operand is string s && s.Contains("→ 65"));
            receipt.Operand = ((string)receipt.Operand).Replace("→ 65", "→ 35");
            Before(il, sql, il.Create(OpCodes.Dup), il.Create(OpCodes.Ldstr,"garden"), il.Create(OpCodes.Ldstr,"meal"),
                il.Create(OpCodes.Call,Find(store,"Latest")), il.Create(OpCodes.Ldarg_0),
                il.Create(OpCodes.Ldfld, FieldOf(meal.DeclaringType,"now")), il.Create(OpCodes.Call,Import("ValidateMeal")));
            var settle = Closure("Finish");
            Widen(settle);
            il = settle.Body.GetILProcessor();
            var change = settle.Body.Instructions.Single(i => i.Operand is "UPDATE pet SET energy=min(100,max(0,energy-$0)) WHERE id=1");
            VariableDefinition Local(string name) => settle.Body.Variables.Single(v => v.VariableType.Name == name);
            Before(il, change, il.Create(OpCodes.Ldloc, Local("Plan")), il.Create(OpCodes.Ldloc, Local("Result")));
            change.OpCode = OpCodes.Call;
            change.Operand = Import("Settlement");
        }
        else if (host.Name.Name == "Application")
        {
            var companion = module.GetType("PetNest.Application.Companion");
            foreach (var code in companion.Methods.Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions))
            {
                if (code.Operand is "吃饱了") code.Operand = "吃了点东西";
                if (code.Operand is "有点饿，家里有免费的家常饭。") code.Operand = "饿了，看看背包里还有什么吃的。";
            }
            var plan = Find(companion,"OptionsForDay");
            Widen(plan);
            var il = plan.Body.GetILProcessor();
            var prioritize = CallSite(plan,"Living","Prioritize");
            Before(il, prioritize, il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldstr,"garden"), il.Create(OpCodes.Ldstr,"meal"),
                il.Create(OpCodes.Call, Find(companion,"Last")), il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Call, Find(companion,"get_Now")),
                il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldstr,"satiety"), il.Create(OpCodes.Call, Find(companion,"CareItem")));
            prioritize.Operand = Import("Prioritize");
            var portion = companion.NestedTypes.SelectMany(t => t.Methods)
                .Single(m => m.Name.StartsWith("<CareItem>") && m.Name.EndsWith("b__1") && m.ReturnType.Name == "Int32");
            il = portion.Body.GetILProcessor();
            Before(il,portion.Body.Instructions.Last(),il.Create(OpCodes.Ldarg_1),il.Create(OpCodes.Ldarg_0),
                il.Create(OpCodes.Ldfld,FieldOf(portion.DeclaringType,"value")),il.Create(OpCodes.Call,Import("Portion")));
            var reader = module.GetType("PetNest.Application.JournalReader");
            var card = Find(reader,"Card");
            Widen(card);
            il = card.Body.GetILProcessor();
            var end = card.Body.Instructions.Last();
            if (end.OpCode != OpCodes.Ret) throw new InvalidDataException("生活状态返回位置已变");
            var field = FieldOf(reader,"<pet>P");
            void Pet() => Before(il,end,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,field));
            Pet();
            Before(il, end, il.Create(OpCodes.Callvirt,Find(companion,"get_State")));
            foreach (var id in new[] { "fruit","riceball","bento" })
            {
                Pet();
                Before(il,end,il.Create(OpCodes.Ldstr,id),il.Create(OpCodes.Callvirt,Find(companion,"Free")));
            }
            Pet();
            Before(il,end,il.Create(OpCodes.Ldstr,"garden"),il.Create(OpCodes.Ldstr,"meal"),il.Create(OpCodes.Callvirt,Find(companion,"Last")));
            Pet();
            Before(il,end,il.Create(OpCodes.Callvirt,Find(companion,"get_Now")),il.Create(OpCodes.Call,Import("Card","Conversation")));
            var read = Find(reader,"PreRead");
            Widen(read);
            il = read.Body.GetILProcessor();
            var first = read.Body.Instructions[0];
            Before(il,first,il.Create(OpCodes.Ldarg_1),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,FieldOf(reader,"<allowed>P")),
                il.Create(OpCodes.Call,Import("FoodQuestion","Conversation")),il.Create(OpCodes.Brfalse,first));
            void Subject() => Before(il,first,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,field));
            Subject();
            Before(il,first,il.Create(OpCodes.Callvirt,Find(companion,"get_Modules")),
                il.Create(OpCodes.Callvirt,(MethodReference)CallSite(card,"PlayOptions","get_Life").Operand),il.Create(OpCodes.Brfalse,first));
            Subject();
            Before(il,first,il.Create(OpCodes.Callvirt,Find(companion,"get_State")));
            Subject();
            Before(il,first,il.Create(OpCodes.Ldstr,"satiety"),il.Create(OpCodes.Callvirt,Find(companion,"CareItem")));
            Subject();
            Before(il,first,il.Create(OpCodes.Ldstr,"garden"),il.Create(OpCodes.Ldstr,"meal"),il.Create(OpCodes.Callvirt,Find(companion,"Last")));
            Subject();
            Before(il,first,il.Create(OpCodes.Callvirt,Find(companion,"get_Now")),il.Create(OpCodes.Call,Import("FoodDetails","Conversation")),il.Create(OpCodes.Ret));
            LinkDialog(module, core.MainModule);
        }
        else throw new InvalidDataException(input);
        Save(host,dest);
    }

    static void LinkDialog(ModuleDefinition app, ModuleDefinition core)
    {
        var text = app.GetType("PetNest.Application.DialogText");
        var session = app.GetType("PetNest.Application.DialogSession");
        var directions = Find(app.GetType("PetNest.Application.Persona"),"Directions");
        MethodReference Import(string name) => app.ImportReference(Find(core.GetType("PetNest.Tides.Conversation"),name));
        var compose = Find(text,"Compose");
        compose.Body = new MethodBody(compose);
        var il = compose.Body.GetILProcessor();
        foreach (var p in compose.Parameters) il.Emit(OpCodes.Ldarg,p);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call,directions);
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Call,Import("Build"));
        il.Emit(OpCodes.Ret);

        var clean = text.Methods.Single(m => m.Name == "Clean" && m.Parameters.Count == 2);
        Widen(clean);
        il = clean.Body.GetILProcessor();
        Before(il,clean.Body.Instructions[0],il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,Import("VisibleReply")),
            il.Create(OpCodes.Starg,clean.Parameters[0]));
        var parsed = CallSite(clean,"ReplyIntent","Parse");
        Before(il,parsed.Next,il.Create(OpCodes.Call,Import("VisibleReply")));
        var send = AsyncBody(session,"SendAsync");
        Widen(send);
        il = send.Body.GetILProcessor();
        var fields = send.DeclaringType;
        var owner = FieldOf(fields,"<>4__this");
        var automatic = FieldOf(fields,"automatic");
        var options = fields.Fields.Single(f => f.Name.StartsWith("<o>"));
        var history = CallSite(send,"IDialogStore","Turns");
        var number = history.Previous.Previous.Previous;
        if (number.Operand is not sbyte n || n != 16) throw new InvalidDataException("上下文查询签名已变");
        number.Operand = (sbyte)40;
        var activity = send.Body.Instructions.First(i => i.Operand is MethodReference { Name:"get_ActivityContext" });
        var gate = send.Body.Instructions.TakeWhile(i=>i!=activity).Last(i=>i.Operand is FieldReference {Name:"automatic"});
        if (gate.Next.OpCode != OpCodes.Brfalse) throw new InvalidDataException("聊天联动授权分支已变");
        gate.Next.OpCode = OpCodes.Pop;
        gate.Next.Operand = null;
        var capability = CallSite(send,"ModelFeatures","get_Tools");
        Before(il,capability.Next,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,options),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,fields.Fields.Single(f=>f.Name.StartsWith("<cap>"))),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,FieldOf(fields,"input")),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,FieldOf(fields,"image")),il.Create(OpCodes.Call,Import("AllowTools")));
        var call = CallSite(send,"DialogText","Compose");
        Before(il,call,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,options),il.Create(OpCodes.Call,directions),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,owner),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,automatic));
        call.Operand = Import("Build");
        var omit = send.Body.Instructions.TakeWhile(i=>i!=history).Last(i=>i.Operand is FieldReference r && r.Name.StartsWith("<omitContext>"));
        Before(il,omit.Next,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,owner),il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Ldfld,options),il.Create(OpCodes.Call,Import("SkipHistory")));
        var recall = send.Body.Instructions.First(i=>i.Operand is MethodReference {Name:"get_CanRecall"});
        Before(il, recall.Next, il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,options),il.Create(OpCodes.Call,Import("Recall")));
        var size = send.Body.Instructions.Single(i=>i.Operand is MethodReference { Name:"Size" });
        var prompt = send.Body.Instructions.TakeWhile(i=>i!=size).Last(i=>i.Operand is FieldReference r && r.Name.StartsWith("<prompt>"));
        Before(il,prompt.Next,il.Create(OpCodes.Dup),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,options),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,fields.Fields.Single(f=>f.Name.StartsWith("<cap>"))),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,fields.Fields.Single(f=>f.Name.StartsWith("<tools>"))),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,owner),il.Create(OpCodes.Call,Import("TrimTools")));
        var info = fields.Fields.Single(f=>f.Name.StartsWith("<info>"));
        var add = send.Body.Instructions.Single(i=>i.Operand is MethodReference {Name:"AddRange"});
        Before(il,add.Next,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,info),il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Ldfld,owner),il.Create(OpCodes.Call,Import("Describe")));
        foreach (var i in send.Body.Instructions.Where(i=>i.OpCode == OpCodes.Ldstr))
            i.Operand = ((string)i.Operand).Replace("不要重复上一条回复。直接回答新问题，缺少新信息时说明。","直接回答这次提问；如结论相同，指出依据和变化。")
                .Replace("请简短地只返回最终答案，不要输出内部标记。","只给完整、简短的结论，省略推理过程和内部标记。");
    }

    static void ConnectSun(TypeDefinition studio, AssemblyDefinition panel)
    {
        var module = studio.Module;
        MethodReference Flow(string name) => module.ImportReference(Find(panel.MainModule.GetType("PetNest.Harbor.Sunrise"),name));
        var pet = FieldOf(studio,"pet");
        var plan = Find(studio,"PlanCheck");
        var il = plan.Body.GetILProcessor();
        var add = CallSite(plan,"DateTimeOffset","AddMinutes");
        Before(il,add.Next,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,pet),il.Create(OpCodes.Call,Flow("Next")));
        var settings = Find(studio,"SetDay");
        il = settings.Body.GetILProcessor();
        Before(il,settings.Body.Instructions[0],il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,pet),il.Create(OpCodes.Call,Flow("Changed")));
        var context = Find(studio,"ChatActivities");
        Widen(context);
        il = context.Body.GetILProcessor();
        foreach (var ret in context.Body.Instructions.Where(x=>x.OpCode == OpCodes.Ret).ToArray())
            Before(il,ret,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,pet),
                il.Create(OpCodes.Call,Flow("DayContext")),il.Create(OpCodes.Call,module.ImportReference(
                    typeof(string).GetMethod("Concat",[typeof(string),typeof(string)])!)));
        var run = Find(studio,"ExecutePick");
        il = run.Body.GetILProcessor();
        var until = CallSite(run,"DateTimeOffset","AddMinutes");
        Before(il,until.Next,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,pet),il.Create(OpCodes.Call,Flow("Remember")));
        var changed = Find(studio,"OnActivity");
        il = changed.Body.GetILProcessor();
        var entry = changed.Body.Instructions[0];
        Before(il,entry,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,pet),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,Find(studio,"get_NextDayCheck")),
            il.Create(OpCodes.Call,Flow("Soon")),il.Create(OpCodes.Brfalse,entry),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,plan));
        var wake = studio.Methods.Single(m=>m.Name.StartsWith("<WakePlanning>b__"));
        il = wake.Body.GetILProcessor();
        entry = wake.Body.Instructions[0];
        var skip = il.Create(OpCodes.Pop);
        Before(il,entry,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,pet),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,Find(studio,"Guard")),il.Create(OpCodes.Call,Flow("Tick")),
            il.Create(OpCodes.Dup),il.Create(OpCodes.Brfalse,skip),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,Find(studio,"ClearDecision")),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,plan),il.Create(OpCodes.Call,Find(studio,"PaceNotice")),
            il.Create(OpCodes.Call,module.ImportReference(typeof(Task).GetProperty("CompletedTask")!.GetMethod!)),il.Create(OpCodes.Ret),
            skip,il.Create(OpCodes.Pop));
        var decide = AsyncBody(studio,"Decide");
        Widen(decide);
        il = decide.Body.GetILProcessor();
        var reject = decide.Body.Instructions.First(i=>i.Operand is MethodReference {Name:"RejectNow"});
        var window = FieldOf(decide.DeclaringType,"<>4__this");
        Before(il,reject.Next, il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,FieldOf(decide.DeclaringType,"simulate")),
            il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,window),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,window),
            il.Create(OpCodes.Ldfld,pet),il.Create(OpCodes.Call,Flow("Topic")));
        foreach (var name in new[]{"ApplyOptions","Wipe","Review","Remove"})
        {
            var method = Find(studio,name);
            il = method.Body.GetILProcessor();
            Before(il,method.Body.Instructions[0],il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldfld,FieldOf(studio,"session")),
                il.Create(OpCodes.Call,Flow("Flush")));
        }
    }
}
