using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void LinkWhisper(ModuleDefinition m,ModuleDefinition panel,TypeDefinition studio)
    {
        var ui=panel.GetType("PetNest.Harbor.HarborPanel");
        MethodReference Call(string name)=>m.ImportReference(Find(ui,name));
        var app=m.GetType("PetNest.Desktop.App");
        var avatar=m.GetType("PetNest.Desktop.PetWindow");
        var create=Find(app,"OnStartup").Body.Instructions.Single(i=>i.OpCode==OpCodes.Newobj && i.Operand is MethodReference {DeclaringType.Name:"Companion"});
        create.OpCode=OpCodes.Call;
        create.Operand=Call("OpenCompanion");

        var tray=Find(app,"BuildTray");
        Before(tray,tray.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),
            Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,app.Fields.Single(f=>f.Name=="tray")),
            Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,app.Fields.Single(f=>f.Name=="avatar")),
            Instruction.Create(OpCodes.Call,Call("BindTray")));
        var exit=Find(app,"OnExit");
        var pause=Target(exit,"Companion","Pause");
        Before(exit,pause,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,app.Fields.Single(f=>f.Name=="store")));
        pause.OpCode=OpCodes.Call;
        pause.Operand=Call("SaveActivity");

        var status=Find(studio,"DrawStatus");
        var label=Target(status,"LocalPack","get_Label");
        Before(status,label.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Call("PetCaption")));
        var studioInit=Find(studio,".ctor");
        Before(studioInit,studioInit.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,Call("BindStudio")));
        var petInit=Find(avatar,".ctor");
        Before(petInit,petInit.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_3),Instruction.Create(OpCodes.Call,Call("BindAvatar")));

        var loaded=avatar.NestedTypes.SelectMany(t=>t.Methods).Single(method=>method.HasBody && method.Body.Instructions.Any(i=>i.Operand as string=="有个暂停的活动等你继续。"));
        foreach(var i in loaded.Body.Instructions.Where(i=>i.Operand as string is "有个暂停的活动等你继续。" or "右键可打开面板或聊天。").ToArray())
        {
            i.OpCode=OpCodes.Ldarg_0;
            i.Operand=null;
            Before(loaded,i.Next,Instruction.Create(OpCodes.Ldfld,loaded.DeclaringType.Fields.Single(f=>f.FieldType==avatar)),Instruction.Create(OpCodes.Call,Call("WelcomeCaption")));
        }
        var speak=Find(avatar,"Speak");
        Before(speak,speak.Body.Instructions[0],Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,Call("SpokenCaption")),
            Instruction.Create(OpCodes.Starg,speak.Parameters[0]));
        int routes=0;
        foreach(var method in avatar.NestedTypes.SelectMany(t=>t.Methods).Append(Find(avatar,"Perform")).Where(x=>x.HasBody))
        {
            var send=method.Body.Instructions.SingleOrDefault(i=>i.OpCode==OpCodes.Callvirt && i.Previous?.OpCode==OpCodes.Ldc_I4_5 &&
                i.Operand is MethodReference {Name:"Invoke"} && i.Previous.Previous?.Previous?.Previous?.Previous?.Previous?.Operand is FieldReference {Name:"ShowPanel"});
            if(send==null) continue;
            var load=new List<Instruction>{Instruction.Create(OpCodes.Ldarg_0)};
            if(method.DeclaringType!=avatar) load.Add(Instruction.Create(OpCodes.Ldfld,method.DeclaringType.Fields.Single(x=>x.FieldType==avatar)));
            Before(method,send,load.ToArray());
            send.OpCode=OpCodes.Call;
            send.Operand=Call("OpenDeskChat");
            routes++;
        }
        if(routes!=3) throw new InvalidDataException($"桌宠聊天入口不全：{routes}/3");

        var confirm=Find(studio,"Confirm");
        Before(confirm,confirm.Body.Instructions[0],Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call,Call("QuestionOwner")),Instruction.Create(OpCodes.Starg,confirm.Parameters[0]));
        var present=Find(studio,"Present");
        var receive=Target(present,"PetWindow","Speak");
        Before(present,receive.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,Call("DeskReply")));
        var privacy=Find(studio,"ApplyPrivacy");
        var enabled=privacy.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && i.Operand is FieldReference {Name:"privateMode"});
        Before(privacy,enabled.Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,(FieldReference)enabled.Operand),Instruction.Create(OpCodes.Call,Call("HideDeskChat")));
        var sessionLock=Find(studio,"SessionLock");
        Before(sessionLock,sessionLock.Body.Instructions[0],Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,Call("HideDeskChat")));
    }
}
