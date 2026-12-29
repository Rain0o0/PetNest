using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void LinkSpeechText(ModuleDefinition m,ModuleDefinition core)
    {
        var speech=m.GetType("PetNest.Application.SpeechText");
        var prepare=Find(speech,"Prepare");
        prepare.Name="PrepareWithOptions";
        prepare.Parameters.Add(new ParameterDefinition("skipStageDirections",ParameterAttributes.None,m.TypeSystem.Boolean));
        var clean=Target(prepare,"DialogText","Clean");
        Before(prepare,clean.Next,Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,Hook(m,core,"ReplyText","ForSpeech")));
        var standard=new MethodDefinition("Prepare",prepare.Attributes,m.TypeSystem.String);
        standard.Parameters.Add(new ParameterDefinition("original",ParameterAttributes.None,m.TypeSystem.String));
        speech.Methods.Add(standard);
        var il=standard.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Call,prepare);
        il.Emit(OpCodes.Ret);
    }

    static MethodDefinition VoiceSwitch(ModuleDefinition m,TypeDefinition options)
    {
        const string name="SkipStageDirections";
        var field=new FieldDefinition("<"+name+">k__BackingField",FieldAttributes.Private,m.TypeSystem.Boolean);
        options.Fields.Add(field);
        const MethodAttributes access=MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        var get=new MethodDefinition("get_"+name,access,m.TypeSystem.Boolean);
        var set=new MethodDefinition("set_"+name,access,m.TypeSystem.Void);
        set.Parameters.Add(new ParameterDefinition("value",ParameterAttributes.None,m.TypeSystem.Boolean));
        options.Methods.Add(get);
        options.Methods.Add(set);
        options.Properties.Add(new PropertyDefinition(name,PropertyAttributes.None,m.TypeSystem.Boolean){GetMethod=get,SetMethod=set});
        var il=get.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld,field);
        il.Emit(OpCodes.Ret);
        il=set.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Stfld,field);
        il.Emit(OpCodes.Ret);
        foreach(var c in options.Methods.Where(x=>x.IsConstructor && !x.IsStatic))
        {
            var ret=c.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret);
            if(c.Parameters.Count==0) Before(c,ret,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Stfld,field));
            else Before(c,ret,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldfld,field),Instruction.Create(OpCodes.Stfld,field));
        }
        var equal=options.Methods.Single(x=>x.Name=="Equals" && x.Parameters[0].ParameterType==options);
        var first=equal.Body.Instructions[0];
        Before(equal,first,Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Brfalse,first),Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld,field),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldfld,field),
            Instruction.Create(OpCodes.Beq,first),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Ret));
        var hash=Find(options,"GetHashCode");
        Before(hash,hash.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,field),Instruction.Create(OpCodes.Xor));
        return get;
    }

    // 合成、自动播放、按需重播都按同一选项选择缓存；消息本身的 ID、排队标记与冷启动等待不变。
    static void LinkVoice(ModuleDefinition m,ModuleDefinition core,TypeDefinition studio)
    {
        var service=m.GetType("PetNest.Desktop.VoiceService");
        var options=m.GetType("PetNest.Desktop.VoiceOptions");
        var skip=VoiceSwitch(m,options);
        var get=Find(service,"get_Options");
        var state=service.NestedTypes.Single(t=>t.Name.StartsWith("<Prepare>"));
        var prepare=Find(state,"MoveNext");
        var prep=Target(prepare,"SpeechText","Prepare");
        var textType=((MethodReference)prep.Operand).DeclaringType;
        var filtered=new MethodReference("PrepareWithOptions",m.TypeSystem.String,textType);
        filtered.Parameters.Add(new ParameterDefinition(m.TypeSystem.String));
        filtered.Parameters.Add(new ParameterDefinition(m.TypeSystem.Boolean));
        Before(prepare,prep,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,state.Fields.Single(x=>x.Name=="<>4__this")),
            Instruction.Create(OpCodes.Call,get),Instruction.Create(OpCodes.Callvirt,skip));
        prep.Operand=filtered;

        var publish=Find(service,"Publish");
        var turn=(FieldReference)publish.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && i.Operand is FieldReference {Name:"turn"}).Operand;
        var cleared=publish.Body.Instructions.Single(i=>i.OpCode==OpCodes.Initobj && i.Previous.Operand is FieldReference {Name:"pending"});
        Before(publish,cleared.Next,Instruction.Create(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Ldfld,turn),
            Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,get),Instruction.Create(OpCodes.Callvirt,skip),
            Instruction.Create(OpCodes.Call,Hook(m,core,"ReplyText","AudioTurn")),Instruction.Create(OpCodes.Stfld,turn));

        var calls=m.GetTypes().Where(t=>t==studio || t.FullName.StartsWith(studio.FullName+"/")).SelectMany(t=>t.Methods)
            .Where(x=>x.HasBody).SelectMany(x=>x.Body.Instructions).Where(i=>i.Operand is MethodReference r && r.DeclaringType.Name==service.Name).ToList();
        foreach(string method in new[]{"Playable","Play","Forget"})
        {
            var original=Find(service,method);
            bool forget=method=="Forget";
            var wrap=new MethodDefinition(method+(forget?"Both":"Turn"),original.Attributes,original.ReturnType);
            wrap.Parameters.Add(new ParameterDefinition(forget?m.TypeSystem.String:turn.FieldType));
            service.Methods.Add(wrap);
            var il=wrap.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            if(forget)
            {
                il.Emit(OpCodes.Call,original);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Call,Hook(m,core,"ReplyText","Variant"));
            }
            else
            {
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call,get);
                il.Emit(OpCodes.Callvirt,skip);
                il.Emit(OpCodes.Call,Hook(m,core,"ReplyText","CacheId"));
            }
            il.Emit(OpCodes.Call,original);
            il.Emit(OpCodes.Ret);
            var matches=calls.Where(i=>((MethodReference)i.Operand).Name==method).ToArray();
            if(matches.Length!=(method=="Play"?1:3)) throw new InvalidDataException("缓存入口不符："+method);
            foreach(var hit in matches)
            {
                if(!forget)
                {
                    if(hit.Previous.Operand is not MethodReference {Name:"get_Id",DeclaringType.Name:"Turn"}) throw new InvalidDataException("重播消息入口不符");
                    hit.Previous.OpCode=OpCodes.Nop;
                    hit.Previous.Operand=null;
                }
                hit.Operand=wrap;
            }
        }
    }
}
