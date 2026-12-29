using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void AlmanacApplication(string from,string rules,string to)
    {
        using var a=AssemblyDefinition.ReadAssembly(from);
        using var t=AssemblyDefinition.ReadAssembly(rules);
        var m=a.MainModule;
        var companion=m.GetType("PetNest.Application.Companion");
        var now=Find(companion,"get_Now");
        var day=Find(companion,"get_Community");
        var site=Target(day,"ICommunity","DayInfo");
        Before(day,site.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,now),
            Instruction.Create(OpCodes.Call,Hook(m,t.MainModule,"Daylight","Here")));
        var observe=Find(companion,"Observe");
        var elapsed=Target(observe,"Math","Max");
        if(elapsed.Next.OpCode!=OpCodes.Add) throw new InvalidOperationException("活动时钟已变化");
        Before(observe,elapsed.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,now),
            Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Find(companion,"get_Current")),
            Instruction.Create(OpCodes.Call,Hook(m,t.MainModule,"Daylight","Effective")));
        Save(a,to);
    }

    static void AlmanacStore(string from,string rules,string to)
    {
        using var a=AssemblyDefinition.ReadAssembly(from);
        using var t=AssemblyDefinition.ReadAssembly(rules);
        var m=a.MainModule;
        var store=m.GetType("PetNest.Infrastructure.Store");
        var preview=Find(store,"Preview");
        Before(preview,Target(preview,"Rules","Settle").Next,
            Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldarg_2),
            Instruction.Create(OpCodes.Call,Hook(m,t.MainModule,"ShiftJournal","Settle")));
        var browse=Find(store,"Browse");
        Phrase(browse," AND category IN ('mail','trip','depart','bottle','visit','quest','play')",
            " AND category IN ('mail','trip','depart','bottle','visit','quest','play','survey','catch')");
        var progress=store.NestedTypes.SelectMany(x=>x.Methods).Single(x=>x.Name=="<TravelTick>b__0");
        var text=Target(progress,"Outings","Text");
        var timestamp=text.Next.Next.Next;
        if(timestamp.Operand is not VariableDefinition moment || moment.VariableType.MetadataType!=MetadataType.Int64)
            throw new InvalidDataException("旅行时间戳未匹配");
        Before(progress,text,Instruction.Create(OpCodes.Ldloc,moment));
        text.Operand=Hook(m,t.MainModule,"LocalOutings","Footprint");
        var reply=Target(progress,"Journey","get_Line");
        if(reply.Next.Next.OpCode!=OpCodes.Ldloc_2 || progress.Body.Variables[2].VariableType.MetadataType!=MetadataType.Int64)
            throw new InvalidDataException("回港时间未匹配");
        Before(progress,reply,Instruction.Create(OpCodes.Ldloc_2));
        reply.OpCode=OpCodes.Call;
        reply.Operand=Hook(m,t.MainModule,"LocalOutings","Boat");
        var trip=Find(store,"RememberTrip");
        Before(trip,Target(trip,"District","Sky").Next,Instruction.Create(OpCodes.Ldarg_3),
            Instruction.Create(OpCodes.Call,Hook(m,t.MainModule,"Daylight","Stamp")));
        var export=Find(store,"WriteLife");
        var recover=Find(store,"ImportLife");
        int bound=(int)t.MainModule.GetType("PetNest.Tides.ShelfArchive").Fields.Single(f=>f.Name=="Limit").Constant;
        export.Body.Instructions.Single(i=>Equals(i.Operand,67108608)).Operand=bound-256;
        recover.Body.Instructions.Single(i=>Equals(i.Operand,67108864)).Operand=bound;
        Phrase(export,"备份超过 64 MiB。","档案展开后超过 256 MiB。");
        Before(export,export.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),
            Instruction.Create(OpCodes.Call,Hook(m,t.MainModule,"ShelfArchive","Pack")));
        Before(recover,recover.Body.Instructions.First(),Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call,Hook(m,t.MainModule,"ShelfArchive","Expand")),
            Instruction.Create(OpCodes.Starg,recover.Parameters[0]));
        Save(a,to);
    }

    static void AlmanacPanel(ModuleDefinition m,ModuleDefinition panel,TypeDefinition studio)
    {
        MethodReference H(string name)=>m.ImportReference(Find(panel.GetType("PetNest.Harbor.HarborPanel"),name));
        var rhythm=Find(studio,"Rhythm");
        var help=rhythm.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldstr && ((string)i.Operand).StartsWith("饱腹低于 35 时，约 5 秒后"));
        help.Operand="平时饱腹低于 35 时先吃未预留的食物。开启自动买饭后会提前补餐，缺粮才花贝壳。实在没吃的，家常饭每两小时可补到 35。锁屏、隐藏、专注、安静时段或手动暂缓期间不安排。";
        var change=Find(studio,"SetDay");
        Before(change,change.Body.Instructions[0],Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,H("ResetRations")));
        var desktop=m.GetType("PetNest.Desktop.PetWindow");
        var animation=desktop.NestedTypes.SelectMany(t=>t.Methods).Single(i=>i.HasBody &&
            i.Body.Instructions.Any(op=>op.OpCode==OpCodes.Ldfld && op.Operand is FieldReference f && f.Name=="sky"));
        var sky=animation.Body.Instructions.Single(i=>i.Operand is FieldReference {Name:"sky"});
        var self=(FieldReference)sky.Previous.Operand;
        Before(animation,sky.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,self),
            Instruction.Create(OpCodes.Ldfld,desktop.Fields.Single(f=>f.Name=="pet")),Instruction.Create(OpCodes.Call,H("CurrentSky")));
    }
}
