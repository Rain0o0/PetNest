using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static Button ChatButton(string label, string id, Action action)
    {
        var button = new Button
        {
            Style = Chrome.Get("HarborButton"), Content = label, MinHeight = 28, FontSize = 12,
            Margin = new Thickness(0, 0, 6, 5), Padding = new Thickness(10, 5, 10, 5)
        };
        Name(button, label, id);
        button.Click += (_,_) => { if (button.IsEnabled) action(); };
        return button;
    }

    static void FormatChat(Window host, Companion pet)
    {
        var list = (StackPanel)host.FindName("ContentList");
        var composer = (Panel)host.FindName("Composer");
        var row = composer.Children.OfType<WrapPanel>().FirstOrDefault();
        if (row == null || Parts<TextBox>(composer).FirstOrDefault(x => AutomationProperties.GetName(x)=="聊天消息") is not { } input) return;
        var session = Sunrise.Read<DialogSession>(host,"session");
        var options = Sunrise.Option<ChatOptions>(host,"Chat");
        bool local = options.Provider == Backend.Offline;
        if (FindAction(row, "切换模型") is { } change)
        {
            if (local) row.Children.Remove(change);
            else ButtonText(change, "对话设置", "chat.preferences");
        }
        if (FindAction(row, "选图") is { } image)
        {
            const string help = "选择 JPG、JPEG、PNG 或 BMP，不超过 20 MiB、4000 万像素。选好后先预览，发送消息时才提交。";
            image.ToolTip = help;
            AutomationProperties.SetHelpText(image, help);
        }
        bool quiet = Sunrise.Read<bool>(host,"privateMode") || Sunrise.Read<bool>(host,"locked");
        bool canOffer = !quiet && options.CanRead;
        void Fill(string question)
        {
            if (session.Busy || input.Text.Length > 0 || !composer.IsAncestorOf(input) ||
                Sunrise.Read<bool>(host, "privateMode") || Sunrise.Read<bool>(host, "locked")) return;
            input.Text = question;
            input.CaretIndex = input.Text.Length;
            if (host.IsVisible && host.IsActive) input.Focus();
        }
        if (local)
        {
            var shortcuts = row.Children.OfType<Button>().Where(b => b.Content is string s && s.EndsWith('？')).ToArray();
            foreach (var old in shortcuts) row.Children.Remove(old);
            if (canOffer && shortcuts.Length > 0)
            {
                int first = 0;
                var chips = new List<Button>();
                var preferences = disclosures.GetOrCreateValue(host);
                bool expanded = preferences.Contains("chat.prompts");
                Button? more = null;
                void Sync()
                {
                    bool writable = input.Text.Length == 0 && !session.Busy;
                    foreach (var b in chips)
                    {
                        b.IsEnabled = writable;
                        b.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
                    }
                    if (more == null) return;
                    ButtonText(more, expanded ? "收起问题" : "常用问题", "chat.prompts");
                    AutomationProperties.SetItemStatus(more, expanded ? "已展开" : "已收起");
                }
                more = ChatButton("常用问题", "chat.prompts", () =>
                {
                    if (more == null || !composer.IsAncestorOf(more)) return;
                    expanded = !expanded;
                    if (expanded) preferences.Add("chat.prompts"); else preferences.Remove("chat.prompts");
                    Sync();
                });
                more.ToolTip = "选择问题填入输入框，可修改后再发送。";
                row.Children.Add(more);
                foreach (var old in shortcuts)
                {
                    string question = (string)old.Content;
                    string id = "chat.fill." + first++;
                    var chip = ChatButton(question, id, () => Fill(question));
                    Name(chip, "填入：" + question, id);
                    chip.Padding = new Thickness(7, 5, 7, 5);
                    chip.ToolTip = "点问题填入输入框，已有草稿时不替换。";
                    ToolTipService.SetShowOnDisabled(chip, true);
                    chips.Add(chip);
                    row.Children.Add(chip);
                }
                input.TextChanged += (_, _) => Sync();
                Sync();
            }
        }
        var turns = list.Children.OfType<Border>().Where(x=>x.Tag is string).ToArray();
        foreach (var item in turns) ArrangeTurn(host, item);
        if(session.Busy && list.Children.OfType<Border>().FirstOrDefault(b=>Parts<TextBlock>(b).Any(t=>t.Text=="聊聊今天")) is {} welcome)
            list.Children.Remove(welcome);
        if (turns.Length == 0 && !session.Busy && list.Children.OfType<Border>().FirstOrDefault() is { } opening)
        {
            if (Parts<Button>(opening).FirstOrDefault(x => x.Content as string == "模型与记忆") is { Parent: Panel parent } open)
            {
                parent.Children.Remove(open);
                var permission = ChatButton("资料权限", "chat.access", () =>
                {
                    if (!list.IsAncestorOf(opening)) return;
                    QueueTarget(host, "model.access");
                    Navigate(host, 7);
                });
                permission.Margin = new Thickness();
                string headline = local ? "和"+PetName(host)+"查手记" : "和"+PetName(host)+"聊聊";
                string copy = local ? !options.CanRead ? "手记读取已关闭。允许读取后，可查询课程、物品和收支。" :
                    options.Reading == ReadMode.Ask ? "每次查手记前都会先询问。接入模型后可自由对话。" :
                    "可查课程、物品和收支。接入模型后可自由对话。" :
                    "对话按模型分开保存。在「上下文」里选择是否引用历史。";
                FrameworkElement actions=permission;
                if(local)
                {
                    var linkModel=ResourceButton(host,list,"接入模型","chat.connect",()=>ShowResource(host,ResourcePart.Model));
                    actions=Flow(linkModel,permission);
                }
                opening.Child = Entry(local ? "library" : "mail", headline, copy, actions);
            }
            if (pet.Modules.Life && canOffer)
            {
                var prompts = new StackPanel();
                prompts.Children.Add(Text("试着问", 14, "Ink", true, 2, 7));
                void Suggest(string icon, string topic, string question, string id)
                {
                    var b = ChatButton(question, "chat.ask." + id, () => Fill(question));
                    b.HorizontalAlignment = HorizontalAlignment.Stretch;
                    b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    Secondary(b);
                    b.Margin = new Thickness(0,0,0,3);
                    b.Padding = new Thickness(8,7,8,7);
                    var dock = new DockPanel();
                    var arrow = Text("填入",12,"Mint",true);
                    DockPanel.SetDock(arrow,Dock.Right);
                    arrow.Margin = new Thickness(9,0,3,0);
                    dock.Children.Add(arrow);
                    var symbol = new Motif(icon,30) {Width=30,Height=30,Margin=new Thickness(0,0,12,0),VerticalAlignment=VerticalAlignment.Center};
                    dock.Children.Add(symbol);
                    dock.Children.Add(Stack(Text(topic,12,"Hint"),Text(question,14,"Ink",true,1)));
                    b.Content=dock;
                    ToolTipService.SetShowOnDisabled(b,true);
                    void State()
                    {
                        b.IsEnabled=input.Text.Length==0 && !session.Busy;
                        b.ToolTip=input.Text.Length>0?"输入框里还有草稿。":session.Busy?"等当前回复结束后再试。":null;
                    }
                    input.TextChanged += (_,_)=>State();
                    State();
                    prompts.Children.Add(b);
                }
                Suggest("riceball", "日常照料", options.Reading == ReadMode.Allow && Sunrise.Hungry(pet) ? "为什么还没自动吃饭？" : "家常饭能补多少饱腹？", "food");
                Suggest("green", "窗台花园", local ? "窗台种了什么？" : "怎样判断盆栽该不该浇水？", "garden");
                if (local) Suggest("star", "当前状态", "现在心情怎么样？", "status");
                else Suggest("shell", "收支", "按我现在的余额，怎么留出下次旅行的路费？", "wallet");
                list.Children.Add(Paper(prompts,14));
            }
        }
        if (options.Provider != Backend.Offline) ContextControl(host,list,row,session,options);
        ChatTools(host,pet,row,input,quiet);
        row.Children.Add(SpeechSwitch(host,false));
        ImageTools(host,composer,row,input,options,session);
        if(session.Busy && list.Children.OfType<Border>().LastOrDefault(b=>b.Tag==null && Parts<TextBlock>(b).Any(t=>t.Text.StartsWith("正在生成 · "))) is { } pending)
        {
            var text=Sunrise.Read<string>(host,"waiting");
            var live=Stack();
            if(!string.IsNullOrWhiteSpace(text)) live.Children.Add(ChatBubble(Text(text,14,"Ink"),true));
            var notice=new DockPanel();
            notice.Children.Add(PetFace(host,30));
            notice.Children.Add(Text(PetName(host)+"正在回复…",14,"Mint",true));
            live.Children.Add(notice);
            PreviewReply(host,live,notice);
            pending.Child=live;
            pending.Background=Brushes.Transparent;
            pending.Padding=new Thickness();
            pending.BorderThickness=new Thickness();
            Name(pending,"等待回复","chat.pending");
        }
        if(!quiet && desktop.TryGetValue(AvatarOf(host),out var link)) link.Thread?.Refresh(true);
    }

    static void ArrangeTurn(Window host, Border item)
    {
        if (item.Child is not StackPanel group || group.Children.Count < 3 ||
            group.Children[0] is not DockPanel head || group.Children[^1] is not TextBlock source ||
            !(source.Text.StartsWith("依据  /  ") || source.Text.StartsWith("主动  /  "))) return;
        bool initiated = source.Text.StartsWith("主动");
        string key = item.Tag.ToString()!;
        if (!initiated && group.Children[1] is TextBlock q && q.Text.StartsWith("你    "))
        {
            q.Text = "你　" + q.Text[5..];
            q.FontSize = 14;
            q.LineHeight = 23;
            q.Margin = new Thickness(0,5,0,2);
            q.SetResourceReference(TextBlock.ForegroundProperty,"Mint");
        }
        if (group.Children[initiated ? 1 : 2] is TextBlock reply)
        {
            reply.LineHeight = 25;
            reply.Margin = new Thickness(0,7,0,9);
            string original=reply.Text;
            reply.Tag=original;
            int start=0;
            foreach(var (index,length,width) in ReplyText.StageRanges(original))
            {
                if(start==0) reply.Inlines.Clear();
                if(index>start) reply.Inlines.Add(new System.Windows.Documents.Run(original[start..index]));
                string aside=original[(index+width)..(index+length-width)].Trim();
                if(!(aside.StartsWith('（') && aside.EndsWith('）'))) aside="（"+aside+"）";
                var stage=new System.Windows.Documents.Run(aside) { FontSize=13 };
                stage.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty,"Hint");
                reply.Inlines.Add(stage);
                start=index+length;
            }
            if(start>0 && start<original.Length) reply.Inlines.Add(new System.Windows.Documents.Run(original[start..]));
            string visible=start==0?original:string.Concat(reply.Inlines.OfType<System.Windows.Documents.Run>().Select(x=>x.Text));
            Name(reply,visible,"chat.answer."+key);
        }
        TurnLayout(host,group,item,head,initiated,key);
        string label = initiated ? "主动消息" : "依据";
        string[] info = source.Text.Split("  /  ",2);
        if(info.Length!=2 || string.IsNullOrWhiteSpace(info[1])) {source.Visibility=Visibility.Collapsed;return;}
        var facts = info[1].Split(" / ");
        string count = facts.FirstOrDefault(x=>x.StartsWith("原文 ")) ?? "";
        string detail = string.Join("　·　",facts.Where(x=>x!="同模型近期对话"));
        if (detail.Length==0) return;
        source.Text = detail;
        source.LineHeight = 20;
        source.Margin = new Thickness(0,3,0,0);
        source.Visibility = Visibility.Collapsed;
        Name(source,source.Text,"chat.trace."+key);
        Button? toggle = null;
        toggle = ChatButton(label + " ▸", "chat.details."+key, () =>
        {
            bool open = source.Visibility == Visibility.Visible;
            source.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
            toggle!.Content = label + (open ? " ▸" : " ▾");
            AutomationProperties.SetItemStatus(toggle,open ? "已收起" : "已展开");
            if (!open) Reveal(host, source, false);
        });
        toggle.Margin = new Thickness(0,0,7,4);
        toggle.Padding = new Thickness(8,3,8,3);
        toggle.MinHeight=27;
        if(group.Children.OfType<WrapPanel>().FirstOrDefault(x=>x.Children.OfType<Button>().Any(b=>AutomationProperties.GetAutomationId(b)=="chat.more."+key)) is { } actions)
        {
            actions.Children.Add(toggle);
        }
        else group.Children.Insert(group.Children.Count-1,toggle);
    }

    static void ContextControl(Window host, StackPanel list, WrapPanel toolbar, DialogSession session, ChatOptions o)
    {
        var content = new StackPanel();
        var panel = Paper(content,14);
        panel.Visibility = Visibility.Collapsed;
        Name(panel,"对话上下文","chat.panel");
        var text = Text("",13,"Ink",false,0,7);
        var usage = Text("",12,"Hint",false,1,7);
        var row = new WrapPanel();
        content.Children.Add(text);
        content.Children.Add(usage);
        content.Children.Add(row);
        var excerpts = new StackPanel { Visibility=Visibility.Collapsed };
        Name(excerpts,"上次附加的对话摘录","chat.excerpts");
        content.Children.Add(excerpts);
        list.Children.Add(panel);
        Button toggle = null!, preview = null!;
        void ClosePreview()
        {
            excerpts.Children.Clear();
            excerpts.Visibility = Visibility.Collapsed;
            preview.Content = "查看上次摘要";
            AutomationProperties.SetName(preview, "查看上次摘要");
        }
        Button button = null!;
        button = ChatButton("上下文","chat.context",()=>
        {
            bool open = panel.Visibility != Visibility.Visible;
            panel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetItemStatus(button!, open ? "已展开" : "已收起");
            if (open) Reveal(host, panel, false);
            else ClosePreview();
        });
        button.ToolTip = "查看历史引用方式、权限与本机摘要缓存。";
        toolbar.Children.Insert(Math.Min(1,toolbar.Children.Count),button);
        toggle = ChatButton("不带历史","chat.history",()=>
        {
            if (session.Busy) return;
            try {RememberContact(host,GetContact(host) with {Detached=!Conversation.Isolated(session)});}
            catch(ChatIssue e){Update(e.Message);return;}
            Conversation.Separate(session,!Conversation.Isolated(session));
            Update("已更新历史引用设置。");
        });
        var clear = ChatButton("清除摘要缓存","chat.clear",()=>
        {
            if (session.Busy) return;
            Conversation.Clear(session);
            Update("本机摘要已清除。原文保留，需要时重新整理。");
        });
        IReadOnlyList<string> ReadPreview() => session.Busy || Sunrise.Read<bool>(host,"locked") ||
            Sunrise.Read<bool>(host,"privateMode") ? [] : Conversation.Preview(session,o);
        preview = ChatButton("查看上次摘要","chat.preview",()=>
        {
            if (excerpts.Visibility == Visibility.Visible) { ClosePreview(); return; }
            excerpts.Visibility = Visibility.Visible;
            preview.Content = "收起摘要";
            AutomationProperties.SetName(preview, "收起摘要");
            var lines = ReadPreview();
            if (lines.Count==0) { excerpts.Children.Add(Text("摘要已过期或当前不可用。",12,"Hint")); return; }
            foreach(string line in lines) excerpts.Children.Add(Text(line,13,"Ink",false,8,2));
            Reveal(host, excerpts, false);
        });
        var reply = ChatButton("回复设置", "chat.reply", () =>
        {
            QueueTarget(host, "reply.max");
            Navigate(host, 7);
        });
        row.Children.Add(reply);
        row.Children.Add(toggle);
        row.Children.Add(preview);
        row.Children.Add(clear);
        toggle.IsEnabled = !session.Busy && o.Reading!=ReadMode.Deny;
        clear.IsEnabled = !session.Busy;
        void Update(string? hint=null)
        {
            bool detached = Conversation.Isolated(session);
            ClosePreview();
            preview.Visibility = ReadPreview().Count>0 ? Visibility.Visible : Visibility.Collapsed;
            string header = detached || o.Reading==ReadMode.Deny ? "上下文 · 不带历史" : "上下文";
            button.Content=header;
            AutomationProperties.SetName(button,header);
            toggle.Content = detached ? "恢复引用" : "不带历史";
            AutomationProperties.SetName(toggle,toggle.Content.ToString());
            string scope = o.Reading == ReadMode.Deny ? "已禁止读取。本轮不附带历史、手记或已确认的偏好。" :
                (detached ? "不引用旧对话。" :
                "最多引用最近 4 轮原文，更早的对话由本机整理成相关摘要。") +
                (o.Reading == ReadMode.Ask ? "发送前逐次询问。" :
                    $"生活状态{(o.CanRead?"可用":"关闭")}，已确认的记忆{(o.CanRecall?"可用":"关闭")}。");
            text.Text = scope;
            usage.Text = hint ?? (Conversation.Last(session) is { } u ? $"上次输入：{u.Label}。" + (u.Reused>0 ? $"复用 {u.Reused} 条摘要。" : "") :
                $"上下文共 {o.Window} 个词元，最多预留 {o.MaxReply} 个给回复。清缓存不删原文。");
        }
        Update();
    }
}
