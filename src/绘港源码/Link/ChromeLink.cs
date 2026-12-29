using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static partial void InstallChrome(ModuleDefinition host, ModuleDefinition panel)
    {
        var studio = host.GetType("PetNest.Desktop.Studio");
        var chrome = panel.GetType("PetNest.Harbor.Chrome");
        MethodReference Use(string name) => host.ImportReference(Find(chrome, name));
        var theme = Find(studio, "SetPalette");
        var il = theme.Body.GetILProcessor();
        foreach (var end in theme.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray())
        {
            end.OpCode = OpCodes.Ldarg_0;
            il.Append(il.Create(OpCodes.Call, Use("Palette")));
            il.Append(il.Create(OpCodes.Ret));
        }
        var input = Find(studio, "Input").Body;
        var editBox = input.GetILProcessor();
        editBox.InsertBefore(input.Instructions.Single(i => i.OpCode == OpCodes.Ret), editBox.Create(OpCodes.Call, Use("EditBox")));
        var right = Find(host.GetType("PetNest.Desktop.PetWindow"), "BuildMenu");
        var editor = right.Body.GetILProcessor();
        var ret = right.Body.Instructions.Single(i => i.OpCode == OpCodes.Ret);
        editor.InsertBefore(ret, editor.Create(OpCodes.Call, Use("PetMenu")));
        var app = host.GetTypes().Single(t => t.Name == "App" && t.Methods.Any(m => m.Name == "BuildTray"));
        var tray = Find(app, "BuildTray");
        var edit = tray.Body.GetILProcessor();
        var menu = tray.Body.Instructions.Single(i => i.OpCode == OpCodes.Newobj &&
            i.Operand is MethodReference { DeclaringType.Name: "ContextMenuStrip" });
        edit.InsertAfter(menu, edit.Create(OpCodes.Call, Use("Tray")));
        int boxes = 0, flyouts = 0, editors = 0;
        foreach (var method in host.GetTypes().Where(t => t == studio || t.FullName.StartsWith(studio.FullName + "/")).SelectMany(t => t.Methods).Where(m => m.HasBody))
        {
            foreach (var i in method.Body.Instructions.ToArray())
            {
                if (i.Operand is not MethodReference target) continue;
                if (method.Name is "Review" or "NoteEditor" && target.DeclaringType.FullName == "System.Windows.Window" && target.Name == "ShowDialog")
                {
                    i.OpCode = OpCodes.Call;
                    i.Operand = Use("EditDialog");
                    editors++;
                    continue;
                }
                if (i.OpCode == OpCodes.Newobj && target.DeclaringType.FullName == "System.Windows.Controls.ContextMenu")
                {
                    var e = method.Body.GetILProcessor();
                    e.InsertAfter(i, e.Create(OpCodes.Call, Use("Flyout")));
                    flyouts++;
                }
                if (i.OpCode != OpCodes.Call || target.DeclaringType.FullName != "System.Windows.MessageBox" ||
                    target.Name != "Show" || target.Parameters[0].ParameterType.FullName != "System.Windows.Window") continue;
                if (target.Parameters.Count is not (3 or 6)) throw new InvalidDataException(target.FullName);
                i.Operand = Use(target.Parameters.Count == 6 ? "Ask" : "Info");
                boxes++;
            }
        }
        if (flyouts != 1 || boxes < 4 || editors != 2) throw new InvalidDataException($"弹窗入口数不符：{flyouts}/{boxes}/{editors}");
    }
}
