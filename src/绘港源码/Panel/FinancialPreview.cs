using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed partial class Guide
    {
        // 复用公司原有的交易入口，整块报价可点；只在有持仓时展开盈亏。
        void Quotes(TownView town)
        {
            if (town.Backlog != 0 || town.Stocks.Count == 0) return;
            var entries = Parts<Button>(list).Where(b => b.Content as string == "查看与交易").ToArray();
            if (entries.Length != town.Stocks.Count || entries.Any(b => b.Parent is not Panel)) return;
            var rows = entries.Select(b => TopRow(list, b)).ToArray();
            if (rows.Any(row => row == null) || rows.Distinct().Count() != entries.Length) return;
            int at = list.Children.IndexOf(rows[0]!);
            if (rows.Where((row, i) => list.Children.IndexOf(row!) != at + i).Any()) return;
            static string Signed(long amount) => (amount > 0 ? "+" : "") + Rules.Money(amount);
            var grid = new InputGrid(266, 2) { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < entries.Length; i++)
            {
                var b = entries[i];
                var stock = town.Stocks[i];
                var company = stock.Company;
                long delta = stock.History.Length > 1 ? stock.Price - stock.History[^2] : 0;
                string price = Rules.Money(stock.Price) + " 贝壳";
                string change = delta == 0 ? "持平" : "变动 " + Signed(delta);
                string held = $"持有 {stock.Quantity} 股" + (stock.Frozen > 0 ? $"（冻结 {stock.Frozen} 股）" : "") +
                    "　浮动盈亏 " + Signed(stock.Gain);
                var value = Text(price, 15, "Ink", true);
                var motion = Text(change, 12, delta == 0 ? "Hint" : delta > 0 ? "Mint" : "Amber", delta != 0, 3);
                motion.TextAlignment = TextAlignment.Right;
                var label = Stack(Text(company.Name, 15, "Ink", true), Text(company.Id + "  /  " + company.Sector, 12, top: 3));
                var content = Stack(new Pair(label, Stack(value, motion), 96, 8));
                if (stock.Quantity != 0 || stock.Gain != 0 || stock.Frozen != 0)
                    content.Children.Add(Text(held, 12, "Mint", true, 6));
                ((Panel)b.Parent).Children.Remove(b);
                b.Style = Chrome.Get("HarborButton");
                b.HorizontalAlignment = b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                b.VerticalAlignment = VerticalAlignment.Stretch;
                b.Padding = new Thickness(14, 10, 12, 10);
                b.Margin = new Thickness(0);
                b.SetResourceReference(Control.BackgroundProperty, "Paper");
                b.SetResourceReference(Control.BorderBrushProperty, "Line");
                b.Content = new Pair(content, Text("›", 20, "Mint", true), 160, 10) { IsHitTestVisible = false };
                b.ToolTip = company.Name + " · " + held + "。点此查看走势和交易。";
                Name(b, $"查看{company.Name}走势与交易，{company.Id}，{company.Sector}，{price}，{change}，{held}", "quote." + company.Id);
                grid.Children.Add(b);
            }
            list.Children.RemoveRange(at, rows.Length);
            list.Children.Insert(at, grid);
            ((TextBlock)host.FindName("PageHint")).Text = "点公司看走势。每天 8、12、16、20 点更新股价，并按新价检查挂单。";
        }

        static bool ParseShells(string value, out long minor)
        {
            minor = 0;
            string text = value.Trim();
            int dot = text.IndexOf('.');
            if (dot >= 0 && text.Length - dot > 3 ||
                !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount) ||
                amount <= 0 || amount > 1000000) return false;
            minor = (long)(amount * 100);
            return true;
        }

        static string Wallet(long wallet, long due) => wallet >= due
            ? $"钱包剩 {Rules.Money(wallet - due)}" : $"钱包还差 {Rules.Money(due - wallet)}";

        static (string, string) SavingsPreview(TownView town, bool fixedTerm, string value)
        {
            if (!ParseShells(value, out long amount))
                return ("金额应大于 0，最多两位小数，上限 100 万。", "");
            if (fixedTerm)
            {
                if (amount < 1000) return ("定存至少需要 10 贝壳。", "");
                var payouts = new[] { 3, 7, 14 }.Select(days =>
                    $"{days} 天 {Rules.Money(amount + Exchange.Yield(amount, Exchange.Interest(days)))}");
                return ("到期本息　" + string.Join("　·　", payouts), "本金从钱包支付，" + Wallet(town.Wallet, amount) + "。");
            }
            long free = town.Bank - town.Reserved;
            if (town.Wallet == 0 && town.Bank == 0)
                return ("钱包和活期都没有余额。", "完成一班工作后，可把工资存入活期。");
            string deposit = town.Wallet < amount ? "暂不能存入，" + Wallet(town.Wallet, amount) :
                $"存入后　{Wallet(town.Wallet, amount)}　活期 {Rules.Money(town.Bank + amount)}";
            string withdraw = amount <= free
                ? $"取出后　钱包 {Rules.Money(town.Wallet + amount)}　活期 {Rules.Money(town.Bank - amount)}　可取 {Rules.Money(free - amount)}"
                : $"暂不能取出，可用活期还差 {Rules.Money(amount - free)}" + (town.Reserved == 0 ? "" : $"　已预留 {Rules.Money(town.Reserved)}");
            return (deposit, withdraw);
        }

        static (string, string) TradePreview(TownView town, Equity item, string units, string price)
        {
            if (!int.TryParse(units.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count is < 1 or > 10000)
                return ("股数应为 1 至 10000 的整数。", "");
            long gross = item.Price * count;
            long fee = Exchange.Fee(gross);
            long free = item.Quantity - item.Frozen;
            string sale = count > free ? $"可卖 {free} 股" : "卖出到手 " + Rules.Money(gross - fee);
            string shortfall=town.Wallet<gross+fee?"（"+Wallet(town.Wallet,gross+fee)+"）":"";
            string spot = $"现价　买入需 {Rules.Money(gross + fee)}{shortfall}　{sale}　每笔手续费 {Rules.Money(fee)}";
            if (!ParseShells(price, out long limit) || limit < 100)
                return (spot, "限价应为每股 1–1,000,000 贝壳，最多两位小数。");
            long hold = Exchange.Required(limit, count);
            return (spot, $"限价　挂买单冻结 {Rules.Money(hold)}　{Wallet(town.Wallet, hold)}" +
                (count <= free ? $"　挂卖单冻结 {count} 股" : ""));
        }

        void AttachPreview(Companion pet, int page)
        {
            if (!pet.Modules.MoneyEnabled || page is not (10 or 11)) return;
            var tab = Field<string>(page == 10 ? "bankTab" : "marketTab");
            if (page == 10 ? tab is not ("cash" or "term") : tab != "ticket") return;
            var inputs = Parts<TextBox>(list).ToArray();
            if (inputs.Length != (page == 10 ? 1 : 2)) return;
            FrameworkElement row = inputs[^1];
            while (row.Parent is FrameworkElement parent && parent != list) row = parent;
            if (row.Parent != list) return;
            var town = pet.Town;
            if (town.Backlog != 0) return;
            var ticker = page == 11 ? Field<string>("ticker") : null;
            var stock = page == 11 ? town.Stocks.FirstOrDefault(x => x.Company.Id == ticker) ?? town.Stocks[0] : null;
            var top = Text("", 13, "Ink", true);
            var sub = Text("", 13, "Hint", false, 4);
            var preview = Stack(top, sub);
            var card = Paper(preview, 12, "Frost");
            if (tab == "cash" && town.Wallet == 0 && town.Bank == 0)
            {
                var link = ChatButton("看短班", "cash.earn", () =>
                {
                    if (!list.IsAncestorOf(preview)) return;
                    var movement = routes.GetOrCreateValue(host);
                    movement.ShortShifts = true;
                    try { Navigate(host, 2); }
                    finally { movement.ShortShifts = false; }
                });
                link.Margin = new Thickness();
                card.Child = null;
                card.Child = new Pair(preview, link);
            }
            var actions = Parts<Button>(row).Where(b => b.IsEnabled).ToArray();
            bool State(string label, bool allowed)
            {
                var button = actions.FirstOrDefault(b => b.Content as string == label);
                if (button == null || button.IsEnabled == allowed) return false;
                button.IsEnabled = allowed;
                return true;
            }
            bool UpdateActions()
            {
                if (stock != null)
                {
                    bool units = int.TryParse(inputs[0].Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int count)
                        && count is >= 1 and <= 10000;
                    bool limit = ParseShells(inputs[1].Text, out long price) && price >= 100;
                    bool sale = units && count <= stock.Quantity - stock.Frozen;
                    bool changed = State("现价买入", units && town.Wallet >= Exchange.Required(stock.Price, count));
                    changed |= State("现价卖出", sale);
                    changed |= State("挂买单", units && limit && town.Wallet >= Exchange.Required(price, count));
                    changed |= State("挂卖单", sale && limit);
                    return changed;
                }
                bool valid = ParseShells(inputs[0].Text, out long amount);
                bool canPay = valid && amount <= town.Wallet;
                if (tab == "term")
                {
                    bool ok = canPay && amount >= 1000;
                    return State("3 天 · 0.6%", ok) | State("7 天 · 1.8%", ok) | State("14 天 · 4.2%", ok);
                }
                return State("存入活期", canPay) | State("取到钱包", valid && amount <= town.Bank - town.Reserved);
            }
            AutomationProperties.SetLiveSetting(card, AutomationLiveSetting.Polite);
            void Draw()
            {
                var (a, b) = stock != null ? TradePreview(town, stock, inputs[0].Text, inputs[1].Text)
                    : SavingsPreview(town, tab == "term", inputs[0].Text);
                top.Text = (a.StartsWith("暂不能") || a.StartsWith("钱包和活期") || a.StartsWith("金额应") || a.StartsWith("股数应") ||
                    a.StartsWith("定存至少") ? "" : "试算　") + a;
                sub.Text = b;
                sub.Visibility = b.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                Name(card, top.Text + "。" + sub.Text, "preview." + tab);
            }
            foreach (var field in inputs) field.TextChanged += (_, _) =>
            {
                Draw();
                if (UpdateActions() && list.IsAncestorOf(card)) RefreshTargets();
            };
            Draw();
            UpdateActions();
            if (row is Border { Child: StackPanel form })
            {
                card.Margin = new Thickness(0, 9, 0, 0);
                form.Children.Add(card);
            }
            else list.Children.Insert(list.Children.IndexOf(row) + 1, card);
            if (page == 11 && Parts<Button>(list).FirstOrDefault(b => b.Content as string == "刷新") is { } refresh)
            {
                FrameworkElement news = refresh;
                while (news.Parent is FrameworkElement parent && parent != list) news = parent;
                if (news.Parent != list || list.Children.IndexOf(news) >= list.Children.IndexOf(row)) return;
                list.Children.Remove(news);
                list.Children.Insert(list.Children.IndexOf(TopRow(list, card)!) + 1, news);
            }
        }
    }
}
