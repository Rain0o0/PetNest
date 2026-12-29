using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Harbor.Link;

internal static partial class Program
{
    // 保留旧档编号和顺序，只追加课程、岗位及配方，补全旧礼物的使用方式。
    static void PierCatalog(ModuleDefinition m,ModuleDefinition core)
    {
        var old=m.Resources.OfType<EmbeddedResource>().Single(x=>x.Name=="catalog.json");
        int slot=m.Resources.IndexOf(old);
        using var original=old.GetResourceStream();
        var catalog=JsonNode.Parse(original)!.AsObject();
        foreach(var file in new[]{"PierGoods","PierCourses","PierJobs"})
        {
            using var input=typeof(Program).Assembly.GetManifestResourceStream(file+".json")!;
            var added=JsonNode.Parse(input)!.AsObject();
            foreach(var (key,values) in added)
            {
                var set=catalog[key]!.AsArray();
                foreach(var entry in values!.AsArray())
                {
                    string id=entry!["id"]!.GetValue<string>();
                    var found=set.SingleOrDefault(n=>n!["id"]!.GetValue<string>()==id);
                    if(found==null)
                    {
                        var data=entry.DeepClone().AsObject();
                        foreach(var extra in new[]{"tip","notes","trial","late","objective","application","practice","seminar","variants"}) data.Remove(extra);
                        set.Add(data);
                    }
                    else if(key=="goods" && found["kind"]!.GetValue<string>()=="gift" && found["name"]!.GetValue<string>()==entry["name"]!.GetValue<string>())
                        set[set.IndexOf(found)]=entry.DeepClone();
                    else throw new InvalidDataException("重复编号："+id);
                }
            }
        }
        catalog["version"]="0.4.0";
        m.Resources[slot]=new EmbeddedResource(old.Name,old.Attributes,JsonSerializer.SerializeToUtf8Bytes(catalog));
        var select=Find(m.GetType("PetNest.Domain.Outings"),"Select");
        Before(select,select.Body.Instructions.Last(),Instruction.Create(OpCodes.Call,Hook(m,core,"PierMarket","Pack")));
    }

    static void PierStore(ModuleDefinition m,ModuleDefinition core)
    {
        var store=m.GetType("PetNest.Infrastructure.Store");
        var validate=store.NestedTypes.SelectMany(t=>t.Methods).Single(d=>d.Name=="<ImportRows>b__2");
        ReplaceOp(validate.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_I4_4),OpCodes.Ldc_I4_8);
        var offers=Find(store,"Offers");
        var take=Target(offers,"Enumerable","Take").Previous;
        if(take.OpCode!=OpCodes.Ldc_I4_2) throw new InvalidDataException("摆件轮换数量");
        ReplaceOp(take,OpCodes.Ldc_I4_6);
        var day=offers.Body.Variables[0].VariableType.Resolve().Fields.Single(f=>f.Name=="c");
        Before(offers,offers.Body.Instructions.Last(),Instruction.Create(OpCodes.Ldloc_0),
            Instruction.Create(OpCodes.Ldfld,day),Instruction.Create(OpCodes.Callvirt,Find(day.FieldType.Resolve(),"get_Day")),
            Instruction.Create(OpCodes.Call,Hook(m,core,"PierMarket","Specials")));
        var use=store.NestedTypes.SelectMany(t=>t.Methods).Single(d=>d.Name=="<Use>b__0");
        var interval=use.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_I4 && (int)i.Operand==600000);
        var closure=use.DeclaringType.Fields.Single(x=>x.Name=="<>4__this");
        var item=use.DeclaringType.Fields.Single(x=>x.Name=="good");
        void ReadItem(Instruction op,string name)
        {
            Before(use,op,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,item));
            ReplaceOp(op,OpCodes.Call,Hook(m,core,"PierMarket",name));
        }
        ReadItem(interval,"Interval");
        ReadItem(ByText(use,"享用"),"Enjoy");
        ByText(use,"刚玩过啦，十分钟后再来吧。").Operand="玩具还在冷却中。";
        var detail=Target(use,"Effect","get_Consume").Previous.Previous.Previous.Previous;
        if(detail.OpCode!=OpCodes.Stloc_1) throw new InvalidDataException("状态记录");
        var hook=Hook(m,core,"PierMarket","Extra");
        Before(use,detail,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,item));
        void Delegate(string name,int n)
        {
            var ctor=new MethodReference(".ctor",m.TypeSystem.Void,hook.Parameters[n].ParameterType){HasThis=true};
            ctor.Parameters.Add(new ParameterDefinition(m.TypeSystem.Object));
            ctor.Parameters.Add(new ParameterDefinition(m.TypeSystem.IntPtr));
            Before(use,detail,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,closure),
                Instruction.Create(OpCodes.Ldftn,Find(store,name)),Instruction.Create(OpCodes.Newobj,ctor));
        }
        Delegate("Number",2);
        Delegate("Exec",3);
        Before(use,detail,Instruction.Create(OpCodes.Call,hook));
    }

    static void PierCare(ModuleDefinition m,ModuleDefinition core)
    {
        var care=m.GetType("PetNest.Application.Companion").NestedTypes.SelectMany(t=>t.Methods).Single(x=>x.Name=="<CareItem>b__0");
        var wait=care.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_I4 && (int)i.Operand==600000);
        Before(care,wait,Instruction.Create(OpCodes.Ldarg_1));
        ReplaceOp(wait,OpCodes.Call,Hook(m,core,"PierMarket","Interval"));
        LinkFoodCard(m,core);
    }

    // 未预留库存来自当前档案，状态卡和小铺共用同一份货架。
    static void LinkFoodCard(ModuleDefinition m,ModuleDefinition core)
    {
        var pet=m.GetType("PetNest.Application.Companion");
        var card=Find(m.GetType("PetNest.Application.JournalReader"),"Card");
        var hook=Hook(m,core,"Conversation","Card");
        var free=ByText(card,"fruit");
        var start=ByText(card,"riceball");
        var last=ByText(card,"bento").Next;
        if(free.Next.Operand is not MethodReference {Name:"Free"} || last.Operand is not MethodReference {Name:"Free"} ||
           free.Next.Next.Next.Next!=start || start.Next.Next.Next.Next!=last.Previous) throw new InvalidDataException("旧版食物状态卡不匹配");
        var stock=m.GetMemberReferences().OfType<MethodReference>()
            .Single(x=>x.DeclaringType.FullName=="PetNest.Domain.Handbook" && x.Name=="get_Stock");
        var ctor=new MethodReference(".ctor",m.TypeSystem.Void,hook.Parameters[3].ParameterType){HasThis=true};
        ctor.Parameters.Add(new ParameterDefinition(m.TypeSystem.Object));
        ctor.Parameters.Add(new ParameterDefinition(m.TypeSystem.IntPtr));
        ReplaceOp(free,OpCodes.Callvirt,Find(pet,"get_Book"));
        ReplaceOp(free.Next,OpCodes.Callvirt,stock);
        ReplaceOp(start,OpCodes.Ldftn,Find(pet,"Free"));
        ReplaceOp(start.Next,OpCodes.Newobj,ctor);
        ClearOps(start.Next.Next,last.Next);
        Target(card,"Conversation","Card").Operand=hook;
    }
}
