using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void LinkRules(string input, AssemblyDefinition core, string dest)
    {
        using var host = AssemblyDefinition.ReadAssembly(input);
        var module = host.MainModule;
        MethodReference Import(string type, string method) =>
            module.ImportReference(Find(core.MainModule.GetType("PetNest.Tides." + type), method));
        switch (host.Name.Name)
        {
            case "Domain":
            {
                var outings = module.GetType("PetNest.Domain.Outings");
                var limits = Find(outings, "Terms").Body.Instructions;
                foreach (var (old, revised) in new[] { (30,60), (120,300), (480,1080) })
                {
                    var value = limits.Single(i => (i.OpCode == OpCodes.Ldc_I4 || i.OpCode == OpCodes.Ldc_I4_S) && Convert.ToInt32(i.Operand) == old);
                    value.OpCode = OpCodes.Ldc_I4;
                    value.Operand = revised;
                }
                var text = Find(outings, "Text").Body;
                var il = text.GetILProcessor();
                var ret = text.Instructions.Single(i => i.OpCode == OpCodes.Ret);
                ret.OpCode = OpCodes.Ldarg_0;
                il.Append(il.Create(OpCodes.Ldarg_1));
                il.Append(il.Create(OpCodes.Call, Import("Voyage", "AddStory")));
                il.Append(il.Create(OpCodes.Ret));
                break;
            }
            case "Infrastructure":
            {
                var store = module.GetType("PetNest.Infrastructure.Store");
                var create = Find(store, "CreateCore");
                var il = create.Body.GetILProcessor();
                Insert(il, create.Body.Instructions[0],
                    il.Create(OpCodes.Ldarga, create.Parameters[0]), il.Create(OpCodes.Ldarga, create.Parameters[1]),
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Call, Find(store, "Snapshot")),
                    il.Create(OpCodes.Call, Import("Living", "StartShift")));
                var meal = module.GetTypes().SelectMany(t => t.Methods).Single(m => m.HasBody &&
                    m.Body.Instructions.Any(i => i.Operand is string sql && sql == "UPDATE pet SET satiety=35 WHERE satiety<35"));
                int count = 0;
                foreach (var item in meal.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr))
                {
                    var old = (string)item.Operand;
                    var revised = old.Replace("satiety=35 WHERE satiety<35", "satiety=65 WHERE satiety<35").Replace("→ 35", "→ 65");
                    if (old != revised) count++;
                    item.Operand = revised;
                }
                if (count != 2) throw new InvalidDataException("家常饭的结算和手记不一致。");
                break;
            }
            case "Application":
            {
                var companion = module.GetType("PetNest.Application.Companion");
                var options = Find(companion, "OptionsForDay");
                var il = options.Body.GetILProcessor();
                var last = options.Body.Instructions.Last(i => i.OpCode == OpCodes.Newobj &&
                    i.Operand is MethodReference ctor && ctor.DeclaringType.Name == "Suggestions");
                Insert(il, last.Next, il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Call, Find(companion, "get_State")),
                    il.Create(OpCodes.Call, Import("Living", "Prioritize")));
                var use = Find(companion, "Use");
                il = use.Body.GetILProcessor();
                var original = use.Body.Instructions[0];
                var equal = module.ImportReference(typeof(string).GetMethod("op_Equality", new[] { typeof(string), typeof(string) })!);
                Insert(il, original, il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Ldstr, "pantry"), il.Create(OpCodes.Call, equal),
                    il.Create(OpCodes.Brfalse, original), il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldstr, "meal"),
                    il.Create(OpCodes.Call, Find(companion, "Tend")), il.Create(OpCodes.Ret));
                break;
            }
            default: throw new InvalidDataException(host.Name.Name);
        }
        Save(host, dest);
    }
}
