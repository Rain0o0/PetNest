using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PetNest.Application;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    internal static Button InfoButton(string name, string copy, string id)
    {
        var b = new Button
        {
            Style = Chrome.Get("IsleHelp"),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            ToolTip = new TextBlock { Text = copy, MaxWidth = 296, LineHeight = 21, TextWrapping = TextWrapping.Wrap }
        };
        ToolTipService.SetInitialShowDelay(b, 260);
        ToolTipService.SetShowDuration(b, 25000);
        Name(b, "说明：" + name, id);
        AutomationProperties.SetHelpText(b, copy);
        return b;
    }

    internal static DockPanel WithInfo(FrameworkElement label, Button button)
    {
        var group = new DockPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
            Margin = label.Margin, LastChildFill = true
        };
        Name(group, AutomationProperties.GetName(button), "explain." + AutomationProperties.GetAutomationId(button));
        label.Margin = new Thickness();
        label.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(button, Dock.Right);
        group.Children.Add(button);
        group.Children.Add(label);
        return group;
    }

    sealed partial class Guide
    {
        List<Detail> Annotate(int page, Companion pet)
        {
            foreach (var prior in Parts<TextBlock>(list).Where(t => t.Text.Trim() == "ⓘ" && t.ToolTip is TextBlock).ToArray())
                if (prior.Parent is WrapPanel row) row.Children.Remove(prior);
            List<Detail> result = [];

            void NextTo(string key, string selector, string label, string copy)
            {
                if (Find(selector, false) is not { } anchor || anchor.Parent is not Panel parent ||
                    anchor.Visibility != Visibility.Visible || anchor is TextBlock { Text.Length: 0 }) return;
                int pos = parent.Children.IndexOf(anchor);
                if (pos < 0) return;
                if (key == "money.total" && parent.Parent is Panel metrics)
                {
                    foreach (var column in metrics.Children.OfType<StackPanel>().Where(c => c != parent))
                    {
                        if (column.Children.Count != 2 || column.Children[0] is not TextBlock title) continue;
                        column.Children.RemoveAt(0);
                        title.VerticalAlignment = VerticalAlignment.Center;
                        column.Children.Insert(0, new Grid { MinHeight = 26, Children = { title } });
                    }
                }
                var detail = new Detail(key, label, copy);
                var button = Link(detail);
                parent.Children.RemoveAt(pos);
                var group = WithInfo(anchor, button);
                DockPanel.SetDock(group, DockPanel.GetDock(anchor));
                Grid.SetRow(group, Grid.GetRow(anchor));
                Grid.SetColumn(group, Grid.GetColumn(anchor));
                Grid.SetColumnSpan(group, Grid.GetColumnSpan(anchor));
                parent.Children.Insert(pos, group);
                result.Add(detail);
            }

            switch (page)
            {
                case 0:
                    NextTo("plan.floor", "@保留精力|@时 · 保留精力", "自动安排的精力下限", "这部分精力留给手动操作。下限越高，可自动安排的项目越少。修改时段或下限会取消单次授权。");
                    break;
                case 2:
                    NextTo("job.rate", "@优先看", "工钱和效率", "技能每高出岗位要求一级，工资加 2，最多加 8。开工时饱腹达到 80 加 1，此时心情达到 70 再加 1。每天前 3 小时全薪，超出部分按半薪计。每点精力收入按这班的工钱除以所需精力计算。");
                    break;
                case 3:
                    if (pet.Modules.MoneyEnabled)
                        NextTo("store.pay", "@付款方式", "付款与额度", "钱包和活期分开结算，活期余额需扣除目标罐的预留额。仅部分装饰可赊购，账单在银行手动偿还。");
                    NextTo("bag.free", "@背包库存", "库存与回收", "可用数量不含预留。只有从小铺买来且没用过的普通物品可以回收。收起摆件不扣库存。");
                    break;
                case 6:
                    NextTo("look.layer", "鼠标穿透", "鼠标穿透", "点击会落到下方的窗口。在托盘图标上按中键仍可聊天。要恢复桌宠点击，请在托盘关闭鼠标穿透。");
                    NextTo("gesture.hold", "@长按时间|@长按时长|@长按", "长按与单击", "长按需保持位置不动，达到设定时间后松开。允许 350 至 1500 毫秒。单击会等待双击判定结束。");
                    break;
                case 7:
                    NextTo("model.connect", "@服务地址|@API 地址|@接口地址", "连接参数", "填写服务方的 HTTPS 接口地址和模型 ID，不是网页链接或模型文件。保存只更改连接，不改回复参数。");
                    NextTo("model.read", "@资料与授权", "资料授权", "手记、偏好和图片分别授权。切换云服务时需要重新开启。打开「按需看屏」后，发送“帮我看看屏幕”会附上当前主屏。");
                    NextTo("model.window", "@回复设置", "上下文与采样", "上下文包括提问、历史和回复，单位是词元，不等于字数。至少给输入留 1024。温度越低，措辞通常越稳定。云端月上限按请求次数计算。");
                    break;
                case 8:
                    NextTo("voice.decision", "@主动搭话", "主动搭话", "使用当前聊天模型，云端调用计入本月额度。点「调整」设置话题、间隔和安静时段。检查条件不会发消息或截屏。");
                    break;
                case 9:
                    if (Field<bool>("showPackages"))
                        NextTo("data.permission", "@扩展工坊", "扩展授权", "扩展按版本授权。外部程序每次运行前都需确认。锁屏或开启隐私模式时不运行扩展。");
                    else
                        NextTo("data.packageScope", "@备份生活档案", "备份范围", "备份和快照共用这组选项。长期偏好只保存已确认的内容。个人计时、纸船便笺、已读状态和外部资源留在本机。");
                    break;
                case 10:
                case 11:
                    NextTo("money.backlog", "@小镇日待补算", "小镇日补算", "每次最多补算 30 天。离开较久时，需要点几次，直到剩余天数清零。");
                    if (result.Count > 0) break;
                    NextTo("bank.share", "@工资 %", "工资分配与预留", "每次领工资时，按设定比例转入活期并预留给目标。达到目标后停止分配，取用前先解除预留。");
                    if (page == 11 && Field<string>("marketTab") == "ticket")
                        NextTo("market.limit", "@限价", "限价与冻结", "买单只按不高于限价的价格成交，卖单相反。挂单冻结贝壳或股数，连续 4 次更新未成交就解冻。交易手续费为成交额的 0.2%，至少 0.01 贝壳。");
                    if (result.Count == 0)
                        NextTo("money.total", "@净资产", "净资产口径", "钱包、银行本金、冻结资金与持仓市值相加，再扣除待还账单。目标罐预留额已含在活期内，不重复计算。");
                    break;
                case 12:
                    NextTo("travel.limit", "@分钟（选填）|#pace.limit", "行程时间上限", "按分钟限制行程，留空不限。上限不能短于所选行程的最短用时。");
                    break;
                case 13:
                    NextTo("craft.nested", "#material.nested", "先做饭团", "已有饭团优先抵扣。选择自己做时，清单会把缺少的饭团换算为米袋和香草，并计入所需时间和精力。");
                    break;
                case 16:
                    NextTo("agenda.repeat", "#agenda.weekly", "每周与推迟", "从所选日期起，每 7 天提醒一次。选「完成本次」后，下次仍按原来的时间提醒。「稍后 10 分钟」只推迟本次。");
                    break;
            }
            return result;
        }
    }
}
