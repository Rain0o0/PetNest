using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    // 附图仍通过原会话检查模型、权限、路由和有效期，剪贴板改由输入框接收。
    static void BindPhotos(ModuleDefinition m, TypeDefinition studio, Func<string, MethodReference> call)
    {
        static MethodDefinition AsyncBody(TypeDefinition owner, string name)
            => Find(owner.NestedTypes.Single(t => t.Name.StartsWith("<"+name+">d__")), "MoveNext");

        static void RemoveRange(Instruction first, Instruction last)
        {
            for (Instruction? i = first; i != null; i = i.Next)
            {
                i.OpCode = OpCodes.Nop;
                i.Operand = null;
                if (i == last) return;
            }
            throw new InvalidDataException("未匹配到附图操作。");
        }

        var menu = Find(studio, "ImageOptions");
        foreach (string label in new[] { "粘贴图片", "截窗口…" })
        {
            var arg = menu.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == label);
            var item = arg.Next.Next.Next.Next;
            if (item.Operand is not MethodReference target || !target.Name.Contains("g__Item|")) throw new InvalidDataException(label);
            RemoveRange(arg.Previous, item);
        }
        var attach = AsyncBody(studio, "Attach");
        var questions = attach.Body.Instructions.Where(i => i.Operand is MethodReference { Name: "Confirm", DeclaringType.Name: "Studio" }).ToArray();
        if (questions.Length != 2) throw new InvalidDataException("附图预览不匹配。");
        foreach (var ask in questions)
        {
            var title = attach.Body.Instructions.TakeWhile(i=>i!=ask).Last(i => i.OpCode == OpCodes.Ldstr &&
                (string)i.Operand is "收起面板后截取" or "读取一次剪贴板图片");
            if (ask.Next.OpCode.Code is not (Code.Brfalse or Code.Brfalse_S) ||
                ask.Next.Next.Next.Next.Operand is not MethodReference active || !active.Name.Contains("g__Active|"))
                throw new InvalidDataException("附图范围检查不匹配。");
            RemoveRange(title.Previous, ask.Next);
        }
        var xaml = m.Resources.OfType<EmbeddedResource>().Single(r => r.Name == "PetNest.g.resources");
        var data = xaml.GetResourceData();
        var labelBytes = "截取预览"u8;
        int at = data.AsSpan().IndexOf(labelBytes);
        if (at < 0 || data.AsSpan().LastIndexOf(labelBytes) != at) throw new InvalidDataException("缺少附图按钮默认文本。");
        "截取窗口"u8.CopyTo(data.AsSpan(at,labelBytes.Length));
        m.Resources[m.Resources.IndexOf(xaml)] = new EmbeddedResource(xaml.Name,xaml.Attributes,data);

        var crop = Find(m.GetType("PetNest.Desktop.CropWindow"), ".ctor");
        Before(crop, crop.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),
            Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Call, call("StylePhotoEditor")));

        var chooser = m.GetType("PetNest.Desktop.WindowChooser");
        var init = Find(chooser, ".ctor");
        Before(init, init.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret),
            Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Call, call("WireWindowChoice")));
        var preview = AsyncBody(chooser,"PreviewSelection");
        var marker = preview.Body.Instructions.Single(i=>i.OpCode == OpCodes.Ldstr && (string)i.Operand == "，不是持续共享。");
        var end = preview.Body.Instructions.SkipWhile(i=>i!=marker).First(i=>i.Operand is MethodReference {Name:"set_Text"});
        if (preview.Body.Variables[1].VariableType.FullName != chooser.FullName) throw new InvalidDataException("窗口预览不匹配。");
        Wide(preview);
        Before(preview, end.Next, Instruction.Create(OpCodes.Ldloc_1), Instruction.Create(OpCodes.Call,call("AcceptWindowChoice")));

        var submit = AsyncBody(studio,"Submit");
        if (submit.Body.Variables[1].VariableType.FullName != studio.FullName) throw new InvalidDataException("发送入口不匹配。");
        var trim = Target(submit,"String","Trim");
        var send = Target(submit,"DialogSession","SendAsync");
        var question = submit.Body.Instructions.TakeWhile(i=>i!=send).Last(i => i.OpCode==OpCodes.Ldfld && i.Operand is FieldReference { Name:"question" });
        Wide(submit);
        foreach (var anchor in new[] { trim, question.Next })
            Before(submit,anchor,Instruction.Create(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Call,call("PictureText")));
    }
}
