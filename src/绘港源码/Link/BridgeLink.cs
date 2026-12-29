using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static Instruction StudioText(TypeDefinition studio, string text) =>
        studio.Module.GetTypes().Where(t => t == studio || t.FullName.StartsWith(studio.FullName + "/"))
            .SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
            .Single(i => i.OpCode == OpCodes.Ldstr && i.Operand as string == text);

    static void ConnectBridge(TypeDefinition studio, AssemblyDefinition panel)
    {
        var layer = panel.MainModule.GetType("PetNest.Harbor.HarborPanel");
        var vramMessage = StudioText(studio, "请填入两个 0.1–256 的数字，如 4 / 7。");
        vramMessage.Operand = "本地模型和云端配本地声库的显存上限都需在 0.1–256 GiB 之间。";
        var studioModule = studio.Module;
        var connection = Find(studio, "Connections");
        var code = connection.Body.Instructions;
        var caption = code.Single(i => i.OpCode == OpCodes.Ldstr && i.Operand as string == "回复设置");
        if (caption.Previous.OpCode != OpCodes.Ldarg_0 || code[^2].Operand is not MethodReference { Name: "WithInput" } ||
            code[^1].OpCode != OpCodes.Ret || !code.Any(i => i.Operand as string == "保存回复设置"))
            throw new InvalidDataException("回复设置入口与预期不符。");
        while (code[^1] != caption) code.RemoveAt(code.Count - 1);
        caption.OpCode = OpCodes.Call;
        caption.Operand = studioModule.ImportReference(Find(layer, "ReplyForms"));
        code.Add(Instruction.Create(OpCodes.Ret));
        var tabAction = studioModule.GetTypes().Where(t => t.FullName.StartsWith(studio.FullName + "/"))
            .SelectMany(t => t.Methods).Single(m => m.HasBody && m.Name.StartsWith("<ShowGroup>") &&
                m.Body.Instructions.Any(i => i.Operand is MethodReference { Name: "set_SelectedIndex" }));
        var declaration = tabAction.Body.Instructions;
        var child = declaration.Single(i => i.Operand is FieldReference { Name: "Nav" });
        var click = declaration.Single(i => i.Operand is MethodReference { Name: "set_SelectedIndex" });
        declaration.Remove(child);
        click.OpCode = OpCodes.Call;
        click.Operand = studioModule.ImportReference(Find(layer, "OpenTab"));
        var app = studioModule.GetType("PetNest.Desktop.App");
        var launch = Find(app, "Open");
        var display = launch.Body.Instructions.Single(i => i.Operand is MethodReference { Name: "Open" } method && method.DeclaringType == studio);
        if (display.Previous.OpCode != OpCodes.Ldarg_1 || display.Previous.Previous.Operand is not FieldReference { Name: "studio" })
            throw new InvalidDataException("托盘导航入口与预期不符。");
        var alter = launch.Body.GetILProcessor();
        alter.InsertBefore(display.Previous, Instruction.Create(OpCodes.Dup));
        alter.InsertBefore(display.Previous, Instruction.Create(OpCodes.Ldarg_1));
        alter.InsertBefore(display.Previous, Instruction.Create(OpCodes.Call, studioModule.ImportReference(Find(layer, "PrepareEntry"))));
        var shortcut = Find(studio, "Hotkey").Body.Instructions.Single(i =>
            i.Operand is MethodReference { Name: "Open" } entry && entry.DeclaringType == studio);
        if (shortcut.OpCode != OpCodes.Call || shortcut.Previous.OpCode != OpCodes.Ldloc_0)
            throw new InvalidDataException("面板快捷键入口与预期不符。");
        shortcut.Operand = studioModule.ImportReference(Find(layer, "OpenFromShortcut"));
        var navigate = studioModule.ImportReference(Find(layer, "Navigate"));
        var routeCalls = studioModule.GetTypes().Where(t => t == studio || t.FullName.StartsWith(studio.FullName + "/"))
            .SelectMany(t => t.Methods).Where(m => m.HasBody && m.Name.StartsWith('<'))
            .SelectMany(m => m.Body.Instructions)
            .Where(i => i.Operand is MethodReference { Name: "Open" } mr && mr.DeclaringType == studio).ToArray();
        if (routeCalls.Length != 42) throw new InvalidDataException("面板按钮入口数变化：" + routeCalls.Length);
        var browse = studioModule.ImportReference(Find(layer, "Catalogue"));
        var home = studioModule.GetTypes().Where(t => t == studio || t.FullName.StartsWith(studio.FullName + "/"))
            .SelectMany(t => t.Methods).Where(m => m.HasBody && m.Name.StartsWith("<Home>"))
            .Single(m => m.Body.Instructions.Any(i => routeCalls.Contains(i) && i.Previous.OpCode == OpCodes.Ldc_I4_3)
                && !m.Body.Instructions.Any(i => i.OpCode == OpCodes.Stfld && i.Operand is FieldReference { Name: "shop" }));
        foreach (var call in routeCalls)
        {
            call.OpCode = OpCodes.Call;
            call.Operand = home.Body.Instructions.Contains(call) ? browse : navigate;
        }
    }
}
