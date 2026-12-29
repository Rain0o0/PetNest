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
    // 普通提醒只写手记，扣款、挂单及移除操作仍需核对。
    public static void ReviewOrder(Window host, Companion pet, FinanceOrder order)
    {
        Button? initialSave=null;
        if(order.Kind=="renew")
        {
            var list=(StackPanel)host.FindName("ContentList");
            var save=Parts<Button>(list).FirstOrDefault(b=>AutomationProperties.GetAutomationId(b)=="renew.submit");
            initialSave=save;
            var existing=pet.Reminders().SingleOrDefault(r=>r.Service==order.Ref);
            if(existing!=null || save?.Tag is Renewal)
            {
                if(existing==null || save?.Tag is not Renewal expected || expected.Key!=existing.Key)
                    throw new InvalidOperationException("提醒已变动，请重新选择。");
                if(existing.Day==order.Count && existing.Amount==order.Amount)return;
                order=order with {Name=PetNest.Tides.RenewalEdit.Change};
            }
        }
        var preview = pet.PreviewFunds(order);
        if (order.Kind is not ("renew" or "budget"))
        {
            bool removing = order.Kind == "unrenew";
            string title = removing ? "移除每月提醒" : "确认贝壳交易";
            string text = preview.Summary + (removing ? "" : "\n\n本次预览 60 秒内有效。");
            if (Chrome.Ask(host, text, title, MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
        }
        committing.Add(pet,new object());
        try { pet.ConfirmFunds(preview); }
        finally { committing.Remove(pet); }
        if(initialSave!=null && host.FindName("ContentList") is StackPanel root && root.IsAncestorOf(initialSave))
            StudioCall(host,"Render",true);
    }

    // 只在读旧版内置收据时替换旧措辞，不改动原始记录、笔记、聊天和存档。
    public static string ReceiptHeading(Receipt item)
    {
        if (item.Category != "bank" || !item.Title.Contains(" · ")) return item.Title;
        string suffix = item.Title[item.Title.IndexOf(" · ",StringComparison.Ordinal)..];
        return item.Subject switch
        {
            "renew" when item.Title.StartsWith("已订阅") => "已添加每月提醒" + suffix,
            "reminder" when item.Title.StartsWith("今日订阅") => "每月提醒" + suffix,
            "statement" when item.Title.StartsWith("装饰账") => "装饰赊购" + suffix,
            _ => item.Title
        };
    }

    public static string ReceiptDetails(Receipt item)
    {
        if (item.Category is "quest" or "subject") return PetNest.Tides.StoryNotes.ForDisplay(item);
        string text = item.Detail;
        const string old = "从下一个匹配日开始，";
        if (item.Category == "bank" && item.Subject == "renew" && text.StartsWith(old) && text.IndexOf('。') is int end && end > old.Length)
            return text[old.Length..end] + "，记入生活手记。";
        if (item.Category == "limit" && text.IndexOf("。按限价冻结，",StringComparison.Ordinal) is int split && split > 0)
            return text[..(split+1)] + "挂单后最多等 4 次股价更新。未成交则退回冻结的贝壳或股票。";
        return text;
    }

    sealed partial class Guide
    {
        void FinancePage(Companion pet, int page)
        {
            var town = pet.Town;
            if (town.Backlog > 0) return;
            if (list.Children.OfType<TextBlock>().FirstOrDefault(x => x.Text.StartsWith("净资产已扣除")) is { } debt)
            {
                debt.Margin = new Thickness(1,0,0,10);
                debt.SetResourceReference(TextBlock.ForegroundProperty,town.Card.PastDue(town.Day) ? "Amber" : "Hint");
            }
            var hint = (TextBlock)host.FindName("PageHint");
            if (page == 11)
            {
                MarketNews(pet, town);
                switch (Field<string>("marketTab"))
                {
                    case "open":
                        hint.Text = "查看成交条件。撤单后，冻结的贝壳或股票会退回。";
                        PendingOrders(town);
                        break;
                    case "ticket":
                        hint.Text = "现价单立即成交。限价单等股价更新。";
                        if (list.Children.OfType<Border>().FirstOrDefault(b=>Parts<TextBlock>(b).Any(t=>t.Text=="钱包可花")) is { } balance)
                        {
                            balance.Padding = new Thickness(14,8,14,8);
                            balance.Margin = new Thickness(0,0,0,8);
                        }
                        break;
                    case "fills":
                        hint.Text = "按时间查看买卖记录、分红和到期退回的挂单。";
                        break;
                }
                return;
            }
            switch (Field<string>("bankTab"))
            {
                case "credit":
                    hint.Text = "在小铺先拿摆件，之后用钱包还款。可一次还清，也可分 3 期。";
                    DecorCredit(town);
                    break;
                case "renew":
                    hint.Text = "选一项设置提醒，已设置的项目可以直接修改。";
                    ReminderView(pet, town);
                    break;
                case "cash":
                    if (TopRow(list, FindAction(list, "看行情")) is Border exchange)
                        exchange.Child = MarketLink(exchange, town);
                    break;
                case "ledger":
                    var caption = Parts<TextBlock>(list).FirstOrDefault(x => x.Text.StartsWith("最近的收支"));
                    if (caption != null)
                    {
                        caption.Text = "最近收支";
                        hint.Text = "按时间查看收据。活期付款和赊购不会从钱包扣款。";
                        if (TopRow(list, caption) is { } header && !list.Children.Cast<UIElement>().Skip(list.Children.IndexOf(header)+1).OfType<Border>().Any())
                            list.Children.Insert(list.Children.IndexOf(header)+1, Paper(Entry("list", "还没有收支记录", "还没有收支。工资、购物和存取款都会记入账本。", null)));
                    }
                    break;
                case "term":
                    hint.Text = "存定期或买小镇券，到期本息转入活期。";
                    break;
                case "month":
                    hint.Text = "核对每月的生活收支。设好预算后，购物超支前会有提示。";
                    break;
                case "goal":
                    hint.Text = "发工资时自动留一部分存进活期，存够就停。";
                    break;
            }
        }

        FrameworkElement MarketLink(Border original, TownView town)
        {
            var action = Detach(FindAction(original, "看行情"));
            return Entry("list", "小镇证券所", $"查看 {town.Stocks.Count} 家公司的股价、持仓和挂单。", action);
        }

        void DecorCredit(TownView town)
        {
            var card = town.Card;
            var toggle = FindAction(list, card.Enabled ? "关闭赊购" : "启用赊购");
            if (toggle == null || TopRow(list, toggle) is not Border main) return;
            int at = list.Children.IndexOf(main);
            if (list.Children[at+1] is not Border totals) return;
            bool eligible = card.Shifts >= 5;
            bool late = card.PastDue(town.Day);
            string amount = Rules.Money(card.Available(town.Day));
            string title = !eligible ? $"再做完 {5-card.Shifts} 个整班就能赊购" :
                late ? "有逾期欠款，已暂停赊购" : card.Enabled ? $"还能赊购 {amount} 贝壳" : "已满足开通条件";
            string copy = !eligible ? $"已完成 {card.Shifts} / 5 个整班。试做不算整班。" :
                late ? "把过期的部分还清后，才能再赊购。" :
                card.Enabled ? "去小铺选摆件，把付款方式切到「装饰赊购」。" : "启用后可在小铺选择「装饰赊购」，额度为 30 贝壳。";
            Detach(toggle);
            var first = toggle;
            if (!eligible)
            {
                first = ChatButton("去打工", "credit.work", () => { if (list.Children.Contains(main)) Navigate(host, 2); });
                Primary(first);
            }
            else if (!card.Enabled) Primary(toggle);
            first.Margin = new Thickness();
            var info = Stack(Entry("lamp", title, copy, first));
            if (card.Debt == 0)
            {
                list.Children.Remove(totals);
                info.Children.Add(Rule(11));
                var parts = Billing.Split(2000,3);
                info.Children.Add(Text("分期怎么算？", 14, "Ink", true));
                info.Children.Add(Text($"例如，20 贝壳的台灯分 3 期，依次还 {string.Join("、",parts.Select(Rules.Money))} 贝壳，不收利息。", 13, "Ink", top:4));
                info.Children.Add(Text("每 7 天出一次账。出账后 3 天内，回这里用钱包还款。", 13, top:4));
            }
            else
            {
                var due = card.Pending.First();
                var date = DateOnly.FromDayNumber(due.Due);
                var summary = Stack(Text($"待还 {Rules.Money(card.Debt)} 贝壳　·　已出账 {Rules.Money(card.Billed(town.Day))}", 15, "Ink", true),
                    Text($"最早一期 {Rules.Money(due.Amount)} 贝壳，{date:MM/dd} 04:00 { (late ? "已逾期" : "前还清") }。", 13, late ? "Amber" : "Hint", top:4));
                if (list.Children.OfType<WrapPanel>().FirstOrDefault(p => p.Children.OfType<Button>().Any(b => b.Content is string s && s.StartsWith("还最早一期"))) is { } actions)
                {
                    list.Children.Remove(actions);
                    actions.Margin = new Thickness(0,10,0,-5);
                    summary.Children.Add(actions);
                    if (list.Children.OfType<TextBlock>().FirstOrDefault(t => t.Text.StartsWith("钱包不足")) is { } shortfall)
                    {
                        list.Children.Remove(shortfall);
                        shortfall.Margin = new Thickness(0,7,0,0);
                        summary.Children.Add(shortfall);
                    }
                }
                totals.Child = summary;
            }
            main.Child = info;
        }

        // 切换项目不重建输入框；预览与实际入账共用小镇日和金额上限。
        void ReminderView(Companion pet, TownView town)
        {
            var submit = FindAction(list, "记下提醒");
            if (submit == null || TopRow(list, submit) is not Border { Child: StackPanel form } card) return;
            var inputs = Parts<TextBox>(form).ToArray();
            var sample = Parts<TextBlock>(form).SingleOrDefault(t => t.Text == "提醒预览");
            if (inputs.Length != 2 || sample == null || form.Children[0] is not WrapPanel choices) return;
            var saved = pet.Reminders();
            string current = Field<string>("serviceKey");
            if (!Billing.Services.ContainsKey(current)) return;
            var headings = Parts<TextBlock>(list).FirstOrDefault(t => t.Text.StartsWith("每月在生活手记"));
            if (headings != null) headings.Text = saved.Count == 0 ? "到时写入手记，不扣贝壳" : $"已设置 {saved.Count} 项　·　到时写入手记，不扣贝壳";
            var day = inputs[0];
            var cost = inputs[1];
            sample.Margin = new Thickness(0, 10, 0, 0);
            sample.FontSize = 13;
            sample.TextWrapping = TextWrapping.Wrap;
            AutomationProperties.SetLiveSetting(sample, AutomationLiveSetting.Polite);
            Name(sample, "下次提醒", "renew.preview");
            var drafts=new Dictionary<string,(string Day,string Cost)>();
            bool choosing=true;
            var fresh=(Day:day.Text,Cost:cost.Text);
            void Update()
            {
                if (card.Parent != list || choosing) return;
                var before=saved.FirstOrDefault(x=>x.Service==current);
                if(before==null)fresh=(day.Text,cost.Text);
                else drafts[current]=(day.Text,cost.Text);
                string service = Billing.Services[current];
                bool ok = false;
                if (!int.TryParse(day.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int n) || n is < 1 or > 28)
                    sample.Text = "每月几号提醒？填 1 到 28 之间的整数。";
                else if (!ParseShells(cost.Text, out long minor))
                    sample.Text = "预计花费填 0.01 到 100 万贝壳，最多两位小数。";
                else
                {
                    var now = DateOnly.FromDayNumber(town.Day);
                    var next = new DateOnly(now.Year,now.Month,n);
                    if (next <= now) next = next.AddMonths(1);
                    bool same=before!=null && before.Day==n && before.Amount==minor;
                    sample.Text = (same?"已设置　":"下次提醒　")+$"{next:yyyy/MM/dd} 04:00　·　{service}，预计 {Rules.Money(minor)} 贝壳";
                    ok = !same;
                }
                sample.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Mint" : sample.Text.StartsWith("已设置")?"Hint":"Amber");
                submit.IsEnabled = ok;
            }
            choices.Children.Clear();
            choices.Margin = new Thickness(0, 0, 0, 5);
            var buttons = new Dictionary<string,Button>();
            void Pick(string key)
            {
                if (card.Parent != list) return;
                current = key;
                WriteField(host,"serviceKey",key);
                var prior=saved.FirstOrDefault(x=>x.Service==key);
                choosing=true;
                var pair=prior==null ? fresh : drafts.GetValueOrDefault(key,(prior.Day.ToString(),Rules.Money(prior.Amount)));
                day.Text=pair.Item1;
                cost.Text=pair.Item2;
                submit.Tag=prior;
                ButtonText(submit,prior==null?"记下提醒":"保存更改","renew.submit");
                choosing=false;
                foreach (var (id, option) in buttons)
                {
                    if (id == key) Primary(option); else Secondary(option);
                    AutomationProperties.SetItemStatus(option, id == key ? "已选中" : "");
                }
                Update();
            }
            foreach (var (key, value) in Billing.Services)
            {
                var choice = ChatButton(value, "renew.option."+key, () => Pick(key));
                choice.FontSize = 13;
                choice.MinHeight = 30;
                buttons[key] = choice;
                choices.Children.Add(choice);
            }
            day.TextChanged += (_,_) => Update();
            cost.TextChanged += (_,_) => Update();
            Pick(current);
        }

        void PendingOrders(TownView town)
        {
            var orders = Parts<Button>(list).Where(b => b.Content is "撤单").ToArray();
            if (orders.Length != town.Orders.Count) return;
            for (int i=0; i<orders.Length; i++)
            {
                var order=town.Orders[i];
                if (TopRow(list,orders[i]) is not Border row || Parts<TextBlock>(row).FirstOrDefault(t => t.Text.StartsWith("限价 ")) is not { } label) continue;
                string held = order.Buy ? Rules.Money(order.Reserve)+" 贝壳" : order.Count+" 股";
                label.Text = $"股价{(order.Buy ? "不高于" : "不低于")} {Rules.Money(order.Price)} 贝壳时{(order.Buy ? "买入" : "卖出")}。剩余 {order.Expires-town.Batch} 次更新，已冻结 {held}。";
                orders[i].ToolTip = "撤单后退回已冻结的" + held + "。";
            }
        }

        // 开市提示、公司消息和处理挂单是三件事，分别说明来源和时间。
        void MarketNews(Companion pet, TownView town)
        {
            var refresh = FindAction(list, "刷新");
            if (refresh == null || TopRow(list,refresh) is not Border section) return;
            var now = pet.Now.ToOffset(TimeSpan.FromMinutes(town.Offset));
            var bell = pet.NextBell();
            var price = bell.Hour == 4 ? bell.AddHours(4) : bell;
            string date = price.Date == now.Date ? "今天" : "明天";
            var company = town.Stocks.Select(s => s.Company).FirstOrDefault(c => town.News == c.Name+" · "+c.Up || town.News == c.Name+" · "+c.Down);
            var headline = company == null ? "小镇行情" : "公司动态　" + town.News;
            var caption = Text(headline, 15, "Ink", true);
            var block = Stack(caption);
            if (company != null)
            {
                bool up = town.News == company.Name+" · "+company.Up;
                block.Children.Add(Text($"这条消息{(up ? "有利于" : "不利于")}{company.Name}，只影响 08:00 的早盘报价。股价也受同行和大盘影响。", 13, "Hint", top:3));
            }
            string local = now.Offset == pet.Now.Offset ? "" : $"（本地 {pet.Now:HH:mm}）";
            string settlement = bell.Hour == 4 ? $"　·　{bell:HH:mm} 日结" : "";
            var next = Text($"小镇 {now:HH:mm}{local}{settlement}　·　{date} {price:HH:mm} 更新股价，检查挂单", 13, "Mint", top:4);
            Name(next, next.Text, "market.next");
            block.Children.Add(next);
            Detach(refresh);
            refresh.ToolTip = "核对当前时间和最新成交，不会提前更新股价。";
            section.Child = new Pair(block, refresh, 190);
        }
    }
}
