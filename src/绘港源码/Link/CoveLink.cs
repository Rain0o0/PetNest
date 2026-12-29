using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Harbor.Link;

internal static partial class Program
{
    static void LinkCove(ModuleDefinition m, ModuleDefinition panel, TypeDefinition studio)
    {
        var ui = panel.GetType("PetNest.Harbor.HarborPanel");
        MethodReference Call(string name) => m.ImportReference(Find(ui, name));
        var order = Find(studio, "Order");
        _ = Target(order, "Companion", "PreviewFunds");
        _ = Target(order, "Companion", "ConfirmFunds");
        order.Body = new MethodBody(order);
        var il = order.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, studio.Fields.Single(f => f.Name == "pet"));
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, Call("ReviewOrder"));
        il.Emit(OpCodes.Ret);
        foreach (string method in new[] { "Notes", "BankPage", "ExchangePage" })
        {
            var body = Find(studio, method).Body;
            foreach (var (property,handler) in new[]{("get_Title","ReceiptHeading"),("get_Detail","ReceiptDetails")})
            {
                var getter = body.Instructions.Single(i => i.Operand is MethodReference r && r.DeclaringType.Name == "Receipt" && r.Name == property);
                getter.OpCode = OpCodes.Call;
                getter.Operand = Call(handler);
            }
        }
        BindPhotos(m, studio, Call);
    }

    static void TownCopy(string file, string from, string to)
    {
        using var assembly = AssemblyDefinition.ReadAssembly(from);
        var m = assembly.MainModule;
        void Caption(string type, string method, string before, string after)
        {
            var body = Find(m.Types.Single(x => x.Name == type), method).Body;
            var hit = body.Instructions.Single(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == before);
            hit.Operand = after;
        }
        switch (file)
        {
            case "Domain.dll":
                Caption("Exchange", "Describe", "按限价冻结，后续 4 批撮合，到期自动解冻。", "挂单时冻结贝壳或股票。接下来 4 次更新中，价格合适就成交，否则到期退回。");
                Caption("Billing", "Explain", "。仅游戏提醒，不会扣款。", "，记入生活手记。");
                Caption("Billing", "Explain", "从下一个匹配日开始，每月 ", "每月 ");
                Caption("Billing", "Explain", "选择订阅项目、每月 1–28 日和正数金额。", "选择提醒事项，日期填 1–28，金额要大于 0。");
                Caption("Billing", "Explain", "不存在的订阅项目。", "找不到这条提醒。");
                Caption("Billing", "Explain", "」的每月提醒，不动用资金。", "」的每月提醒？");
                Caption("Billing", "Explain", "开通 30 贝壳装饰额度。每 7 天出账，3 天宽限，不收利息或费用；逾期停止新赊购。需手动还款。", "可先拿走最多 30 贝壳的摆件，免利息。每 7 天出账，出账后 3 天内用钱包还款。逾期会暂停赊购。");
                break;
            case "Infrastructure.dll":
                foreach (var site in m.Types.Single(t => t.Name == "Store").Methods.Where(t=>t.HasBody && t.Name.Contains("CheckBilling"))
                    .SelectMany(t=>t.Body.Instructions).Where(i=>i.OpCode==OpCodes.Ldstr && (string)i.Operand=="装饰账单、月历和转账明细不符。"))
                    site.Operand = "摆件欠款、日期和转账记录不一致。";
                Caption("Store", "ActOnBill", "已订阅提醒 · ", "已添加每月提醒 · ");
                Caption("Store", "DailyBills", "今日订阅提醒 · ", "每月提醒 · ");
                Caption("Store", "DailyBills", "装饰账单 · 今日出账", "装饰赊购 · 今日出账");
                Caption("Store", "DailyBills", " · 仅提醒，未扣款。", "。");
                break;
            case "Application.dll":
                Caption("Companion", "BillQuestion", "没有小镇订阅提醒。", "还没设置每月提醒。");
                Caption("Companion", "Commitments", "有未结清的装饰账单，请先还清。", "还有摆件没付清，请先到银行的「装饰赊购」还款。");
                Caption("Companion", "Pay", " · 已记入装饰账单", " · 还款请到「银行 → 装饰赊购」");
                var reader = Find(m.Types.Single(x => x.Name == "JournalReader"),"PreRead");
                var keys = reader.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "余额").ToArray();
                if (keys.Length != 3 || keys[0].Previous.OpCode != OpCodes.Ldc_I4_2 || keys[1].Previous.Operand is not (sbyte)22) throw new InvalidDataException("生活读取关键词不匹配。");
                keys[1].Operand = "每月提醒";
                var question = Find(m.Types.Single(x => x.Name == "Companion"), "BillQuestion");
                var replace = new MethodReference("Replace", m.TypeSystem.String, m.TypeSystem.String) { HasThis = true };
                replace.Parameters.Add(new ParameterDefinition(m.TypeSystem.String));
                replace.Parameters.Add(new ParameterDefinition(m.TypeSystem.String));
                Before(question, question.Body.Instructions.First(), Instruction.Create(OpCodes.Ldarg_1),
                    Instruction.Create(OpCodes.Ldstr, "每月提醒"), Instruction.Create(OpCodes.Ldstr, "订阅"),
                    Instruction.Create(OpCodes.Callvirt, replace), Instruction.Create(OpCodes.Starg, question.Parameters[0]));
                break;
            default: throw new ArgumentException(file);
        }
        Save(assembly, to);
    }
}
