using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static string Rules(string panel) => Path.Combine(Path.GetDirectoryName(panel)!, "PetNest.Tides.dll");

    // 新档案使用与具体形象无关的描述；已写入的旧默认值由设置读取层按整串匹配迁移。
    static void LinkDefaultRole(string source, string dest)
    {
        using var assembly = AssemblyDefinition.ReadAssembly(source);
        var options = assembly.MainModule.GetType("PetNest.Contracts.ChatOptions");
        var ctor = options.Methods.Single(m => m.IsConstructor && !m.IsStatic && !m.HasParameters);
        var previous = ctor.Body.Instructions.Single(i => i.Operand as string == "小鲸鱼，嘴上有点倔却心软。说话自然、简短，能开玩笑，不预设亲密关系。");
        previous.Operand = "有点倔，但心软。说话自然简短，偶尔开个玩笑，不预设亲密关系。";
        Save(assembly, dest);
    }

    // 改用同一套目录解析规则处理初次加载和已保存的旧包，不改变原来的动作绑定、缓存和帧时序。
    static void LinkFolders(string source, string rules, string dest)
    {
        using var assembly = AssemblyDefinition.ReadAssembly(source);
        using var logic = AssemblyDefinition.ReadAssembly(rules);
        var host = assembly.MainModule;
        var pack = host.GetType("PetNest.Infrastructure.LocalPack");
        var layout = logic.MainModule.GetType("PetNest.Tides.AnimationLayout");
        var ctor = pack.Methods.Single(m => m.IsConstructor && m.Parameters.Count == 1);
        var body = ctor.Body.Instructions;
        var frames = pack.Fields.Single(f => f.Name == "animations");
        var root = Find(pack, "Read").Body.Instructions.Single(i => i.Operand is MethodReference { Name: "get_Root" });
        root.OpCode = OpCodes.Ldfld;
        root.Operand = frames;
        var listFiles = Find(pack, "Read").Body.Instructions.Single(i => i.Operand is MethodReference
            { Name: "EnumerateFiles", DeclaringType.Name: "Directory", Parameters.Count: 2 });
        listFiles.Operand = host.ImportReference(Find(layout, "FrameFiles"));
        var combine = body.Where(i => i.Operand is MethodReference { Name: "Combine" }).ToArray();
        if (combine.Length != 2 || combine[0].Previous.Operand as string != "animations" ||
            combine[1].Previous.Operand as string != "action-menu.json")
            throw new InvalidDataException("找不到动画与动作菜单的读取位置。");
        void Redirect(Instruction call, int count, string method)
        {
            var prior = call.Previous;
            for (int n = 0; n < count; ++n, prior = prior.Previous)
            {
                if (prior.OpCode != OpCodes.Ldstr) throw new InvalidDataException("目录构造顺序异常。");
                prior.OpCode = OpCodes.Nop;
                prior.Operand = null;
            }
            call.Operand = host.ImportReference(Find(layout, method));
        }
        Redirect(combine[0], 3, "Frames");
        Redirect(combine[1], 2, "MenuFile");
        var check = body.Single(i => i.Operand is MethodReference { Name: "IsNullOrWhiteSpace" });
        check.Previous.OpCode = OpCodes.Ldarg_0;
        var edit = ctor.Body.GetILProcessor();
        edit.InsertBefore(check, edit.Create(OpCodes.Ldfld, frames));
        var menuBytes = body.Single(i => i.Operand is MethodReference { Name: "ReadAllBytes" });
        edit.InsertAfter(menuBytes, edit.Create(OpCodes.Call, host.ImportReference(Find(layout, "Manifest"))));
        var store = combine[1].Next;
        if (store.OpCode != OpCodes.Stloc_0 || ctor.Body.ExceptionHandlers.All(h => h.TryStart != store.Next))
            throw new InvalidDataException("无法确认可选菜单的异常边界。");
        var skip = body.First(i => i.OpCode == OpCodes.Ret);
        edit.InsertAfter(store, edit.Create(OpCodes.Brfalse_S, skip));
        edit.InsertAfter(store, edit.Create(OpCodes.Ldloc_0));
        Find(pack, "get_Label").Body.Instructions.Single(i => i.Operand as string == "大肥鱼").Operand = "动画包";
        var shelf = host.GetType("PetNest.Infrastructure.SkinShelf");
        var import = Find(shelf, "Import").Body;
        var parse = import.Instructions.Single(i => i.Operand is MethodReference { Name: "Parse", DeclaringType.Name: "SkinShelf" });
        var readFile = import.GetILProcessor();
        readFile.InsertBefore(parse, readFile.Create(OpCodes.Call, host.ImportReference(Find(layout, "Manifest"))));
        Save(assembly, dest);
    }

    // 上版已切断自动查找。这里仅更新用户主动配置的入口，保留确认、授权和上版设置读取逻辑。
    static void LinkInputs(ModuleDefinition host, ModuleDefinition panel, TypeDefinition studio)
    {
        var ui = panel.GetType("PetNest.Harbor.HarborPanel");
        var code = host.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions).ToArray();
        if (code.Count(i => i.Operand is MethodReference { Name: "ConfiguredAssets" }) != 2 ||
            !code.Any(i => i.Operand is MethodReference { Name: "RestoreResources" }) ||
            Find(studio, "SetVoice").Body.Instructions.Any(i => i.Operand is MethodReference { Name: "Locate" }))
            throw new InvalidDataException("未找到泊岸版的资源登记入口。");
        var jumps = typeof(OpCodes).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!)
            .Where(op => op.OperandType == OperandType.InlineBrTarget).ToDictionary(op => op.Name);
        foreach (string name in new[] { "InstallAddon", "SelectSkin", "Import", "ImportCards", "SelectTrustedProgram" })
        {
            var method = Find(studio, name);
            var reads = method.Body.Instructions.Where(i => i.Operand is MethodReference { Name: "get_FileName", DeclaringType.Name: "FileDialog" }).ToArray();
            if (reads.Length != (name == "Import" ? 2 : 1)) throw new InvalidDataException("文件入口不符：" + name);
            foreach (var jump in method.Body.Instructions.Where(i => i.OpCode.OperandType == OperandType.ShortInlineBrTarget))
                jump.OpCode = jumps[jump.OpCode.Name[..^2]];
            var insert = method.Body.GetILProcessor();
            var next = reads[0].Next;
            insert.InsertBefore(next, name == "SelectSkin" ? insert.Create(OpCodes.Ldarg_1) : insert.Create(OpCodes.Ldstr, name));
            insert.InsertBefore(next, insert.Create(OpCodes.Call, host.ImportReference(Find(ui, name == "SelectSkin" ? "CheckArtwork" : "CheckInput"))));
        }
        var shortName = Find(studio, "ProfileLabel").Body.Instructions.Single(i => i.Operand is MethodReference { Name: "Substring" });
        if (shortName.Previous.OpCode != OpCodes.Ldc_I4_8 || shortName.Previous.Previous.OpCode != OpCodes.Ldc_I4_0)
            throw new InvalidDataException("档案名长度规则与预期不符。");
        shortName.Previous.OpCode = OpCodes.Nop;
        shortName.Previous.Previous.OpCode = OpCodes.Nop;
        shortName.OpCode = OpCodes.Call;
        shortName.Operand = host.ImportReference(Find(ui, "ShortProfileName"));
        var app = host.GetType("PetNest.Desktop.App");
        if (Find(app, "BuildTray").Body.Instructions.Count(i => i.Operand is MethodReference { Name: "Tray" }) != 1)
            throw new InvalidDataException("托盘菜单入口异常。");
        var tray = Find(app, "BuildTray").Body;
        var assign = tray.Instructions.Single(i => i.Operand is MethodReference { Name: "set_ContextMenuStrip", DeclaringType.Name: "NotifyIcon" });
        var install = Find(panel.GetType("PetNest.Harbor.Chrome"), "ReadyTray");
        var il = tray.GetILProcessor();
        il.InsertBefore(assign, il.Create(OpCodes.Call, host.ImportReference(install)));
    }
}
