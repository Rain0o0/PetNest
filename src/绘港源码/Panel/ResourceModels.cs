using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Providers;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static string BackendName(Backend provider) => provider switch
    {
        Backend.Ollama => "本机 Ollama",
        Backend.DeepSeek => "DeepSeek 官方",
        Backend.Compatible => "OpenAI 兼容",
        _ => "本地手记"
    };

    // 选择服务只编辑草稿。只有明确提交后才调用原来的切换流程，沿用旧会话分区和权限重置规则。
    static void ModelSetup(Window host, StackPanel list, ResourceView view)
    {
        var current = Sunrise.Option<ChatOptions>(host, "Chat");
        var session = Sunrise.Read<DialogSession>(host, "session");
        var gateway = Sunrise.Read<ModelGateway>(host, "gateway");
        var apply = host.GetType().GetMethod("ApplyOptions", Instance)!.CreateDelegate<Action<ChatOptions>>(host);
        var inspect = Detach(FindAction(list, "查看能力"));
        Detach(FindAction(list, "清除密钥"));
        if (current.IsCloud && !gateway.HasCloudKey && view.Status.StartsWith("连接已保存"))
            view.Status = "";
        var budget = Labeled(list, "本月云端请求")?.Text;
        var capability = Sunrise.Read<string>(host, "capability");
        list.Children.Clear();
        bool connected = current.Provider != Backend.Offline;
        var status = Text(view.Status, 13, "Mint", true, 3, 8);
        Name(status, "连接结果", "connection.result");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        void Report(string note, bool error)
        {
            status.Text = note;
            status.Visibility = note.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            status.SetResourceReference(TextBlock.ForegroundProperty, error ? "Amber" : "Mint");
            if (error && !note.EndsWith("尚未保存") && list.IsAncestorOf(status)) Reveal(host, status, false);
        }
        Report(view.Status, false);
        bool Ready()
        {
            if (!session.Busy && !Sunrise.Read<bool>(host, "locked")) return true;
            Report("当前正在对话或已锁屏，稍后再修改连接。", true);
            return false;
        }
        var active = Stack();
        if (connected)
        {
            var stop = ResourceButton(host, list, "停用模型", "connection.disconnect", () =>
            {
                if (!Ready()) return;
                view.Drafts.Clear();
                view.DraftProvider = null;
                view.Status = "已改用本地手记。历史对话和角色设定仍保留。";
                apply(current with { Provider = Backend.Offline, Screen = false, Think = false, CloudFacts = false,
                    CloudMemory = false, CloudImages = false });
            });
            string auth = current.IsCloud && !gateway.HasCloudKey ? "尚未填写 API 密钥。" : "";
            active.Children.Add(Entry("mail", BackendName(current.Provider) + "  ·  " + current.Model,
                Contact(host).KeyIssue ?? (auth.Length>0 ? auth : current.IsCloud ? (Sunrise.Read<bool>(host,"demo") ? "已填密钥" : "密钥已保存") : "使用本机服务"), stop));
            var usage = Flow(ResourceButton(host, list, "回复与记忆设置", "connection.preferences", () => OpenTab(host, 7)));
            if (inspect != null) Append(usage, inspect);
            if(current.IsCloud && (gateway.HasCloudKey || Contact(host).KeyIssue!=null))
                Append(usage, ResourceButton(host,list,"清除密钥","connection.forget",()=>
                {
                    if(!Ready()) return;
                    StoreKey(host,current,"");
                    view.Status="密钥已清除";
                    RenderSettings(host);
                }));
            active.Children.Add(Rule(12));
            active.Children.Add(usage);
            if (!string.IsNullOrEmpty(capability)) active.Children.Add(Text(capability, 12, top: 7));
            if (budget != null) active.Children.Add(Text(budget, 12, top: 6));
        }
        else active.Children.Add(Entry("library", "本地手记", "未连接聊天模型。可离线查课程、收支和物品来源。"));
        list.Children.Add(Paper(active, 15));
        var selected = view.DraftProvider ?? current.Provider;
        var choices = new WrapPanel();
        foreach (Backend provider in new[] { Backend.Ollama, Backend.DeepSeek, Backend.Compatible })
        {
            var pick = ResourceButton(host, list, BackendName(provider), "connection.type." + provider, () =>
            {
                if (provider == selected) return;
                view.DraftProvider = provider;
                view.Status = "";
                QueueTarget(host, provider == Backend.Compatible ? "connection.address" : "connection.model");
                RenderSettings(host);
            });
            if (provider == selected) Primary(pick);
            AutomationProperties.SetItemStatus(pick, provider == selected ? "已选中" : "未选中");
            Append(choices, pick);
        }
        var controls = Stack();
        if (connected || selected == Backend.Offline)
            controls.Children.Add(Text(connected ? "修改连接" : "接入模型", 15, "Ink", true, bottom: 9));
        controls.Children.Add(choices);
        var form = Paper(controls, 17);
        Name(form, "聊天模型连接", "form.connection");
        list.Children.Add(form);
        if (selected == Backend.Offline)
        {
            controls.Children.Add(Text("连接正在运行的模型服务，不导入模型文件。请按服务提供的接口选择。", 13, top: 6));
            controls.Children.Add(status);
            return;
        }
        bool custom = selected == Backend.Compatible, local = selected == Backend.Ollama;
        var defaults = new ChatOptions();
        var savedModel = (current with { Provider = selected }).Model;
        bool known = selected == current.Provider || savedModel != (defaults with { Provider = selected }).Model;
        string modelValue = known || selected == Backend.DeepSeek ? savedModel : "";
        string url = custom ? (current.Endpoint != defaults.Endpoint || known ? current.Endpoint : "") :
            local ? "http://127.0.0.1:11434" : "https://api.deepseek.com";
        if (view.Drafts.TryGetValue(selected, out var draft)) (modelValue, url) = draft;
        var identity = ModelField("模型 ID", "connection.model", modelValue, 150);
        var endpoint = ModelField("服务地址", "connection.address", url, 300);
        var secret = new PasswordBox { MaxLength = 512, Padding = new Thickness(9, 7, 9, 7) };
        if (!SystemParameters.HighContrast) secret.Style = Chrome.Get("TideSecret");
        Name(secret, "API 密钥", "connection.key");
        controls.Children.Add(Text(local ? "先启动 Ollama 并准备聊天模型。可从本机列表选择，或填入完整名称（含标签）。只连接 " + url + "。" :
            custom ? "填服务方的 Chat Completions 地址，如 https://api.example.com/v1。末尾的 /chat/completions 会自动补齐。模型 ID 从服务方的模型列表复制。" :
            "从服务方控制台取得 API 密钥，在下方选模型。请求发送至 api.deepseek.com，可能产生费用。", 13, top: 6, bottom: 10));
        if (custom) controls.Children.Add(FieldLabel("服务地址（HTTPS）", endpoint));
        if (selected == Backend.DeepSeek)
        {
            string[] models = ["deepseek-flash", "deepseek-v4-pro"];
            var combo = RoleChoice("模型 ID", "connection.model", models, Math.Max(0, Array.IndexOf(models, modelValue)));
            combo.SelectionChanged += (_, _) => { if (combo.SelectedItem is string value) identity.Text = value; };
            controls.Children.Add(FieldLabel("模型 ID", combo));
        }
        else
        {
            var id = FieldLabel("模型 ID", identity);
            if (custom) { id.Margin = new Thickness(0, 9, 0, 0); controls.Children.Add(id); }
            else
            {
                var choicesHere = new WrapPanel();
                Button lookup = null!;
                lookup = ResourceButton(host, list, "读取本机列表", "connection.discover", async () =>
                {
                    lookup.IsEnabled = false;
                    choicesHere.Children.Clear();
                    Report("正在读取本机服务中的模型列表…", false);
                    try
                    {
                        using var time = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                        var entries = await gateway.LocalModels(time.Token);
                        if (!list.IsAncestorOf(lookup)) return;
                        foreach (var item in entries.Distinct().Take(60))
                        {
                            var choice = ResourceButton(host, list, item.Length > 27 ? item[..24] + "…" : item,
                                "connection.pick." + choicesHere.Children.Count, () => identity.Text = item);
                            choice.ToolTip = item;
                            Append(choicesHere, choice);
                        }
                        Report(entries.Length == 0 ? "本机服务中还没有模型，请先在 Ollama 中安装。" :
                            "点名称填入模型 ID，保存后切换。", entries.Length == 0);
                    }
                    catch (Exception) { if (list.IsAncestorOf(lookup)) Report("无法读取本机列表。请检查 Ollama 是否正在运行，或手动输入模型 ID。", true); }
                    finally { lookup.IsEnabled = true; }
                });
                lookup.VerticalAlignment = VerticalAlignment.Bottom;
                controls.Children.Add(new Pair(id, lookup, 186, 9));
                controls.Children.Add(choicesHere);
            }
        }
        bool hasKey = gateway.HasCloudKey && selected == current.Provider;
        if (!local)
        {
            string? Saved()
            {
                try
                {
                    string saved=Origin(current with {Provider=selected,Endpoint=endpoint.Text});
                    return KeyPath(host,saved) is string path && System.IO.File.Exists(path) ? saved : null;
                }
                catch(ChatIssue) {return null;}
            }
            var password = FieldLabel(hasKey || Saved()!=null ? "API 密钥（同一服务留空保留）" : "API 密钥", secret);
            password.Margin = new Thickness(0, 9, 0, 0);
            controls.Children.Add(password);
        }
        void Changed()
        {
            if (!list.IsAncestorOf(form)) return;
            view.Drafts[selected] = (identity.Text, endpoint.Text);
            view.Status = "";
            Report("连接尚未保存", true);
        }
        endpoint.TextChanged += (_, _) => { secret.Clear(); Changed(); };
        identity.TextChanged += (_, _) => Changed();
        secret.PasswordChanged += (_, _) => Changed();
        if (view.Drafts.ContainsKey(selected)) Report("连接尚未保存", true);
        void Submit()
        {
            if (!Ready()) return;
            string id = identity.Text.Trim();
            if (id.Length is 0 or > 150 || id.Any(char.IsControl))
            {
                Report("请填写服务中实际使用的模型 ID。", true);
                return;
            }
            if (id.Contains('\\') || id.StartsWith('/') || id.Contains("://", StringComparison.Ordinal))
            {
                Report("这里填服务方的模型 ID，不是文件路径或网址。可从模型列表复制完整名称。", true);
                return;
            }
            string address;
            try { address = custom ? ChatOptions.Address(endpoint.Text) : current.Endpoint; }
            catch (ChatIssue ex) { Report(ex.Message, true); return; }
            bool same = selected == current.Provider && address == current.Endpoint;
            string password = local ? "" : secret.Password.Trim();
            if(!local && password.Length==0 && !(same && hasKey))
            {
                try
                {
                    if(ReadKey(host,Origin(current with {Provider=selected,Endpoint=address})).Length==0)
                    { Report("请填写当前服务的 API 密钥。",true);return; }
                }
                catch(Exception e) when(e is not OutOfMemoryException)
                { Report("无法读取此服务的密钥，请重新填写。",true);return; }
            }
            if(password.Length>512 || password.Any(c=>c is <'!' or >'~'))
            {Report("请填写有效的单行 API 密钥。",true);return;}
            var next = current with { Provider = selected, Screen = same && current.Screen, Think = same && current.Think };
            next = selected switch
            {
                Backend.Ollama => next with { Local = id },
                Backend.DeepSeek => next with { Cloud = id },
                _ => next with { Endpoint = address, CustomModel = id, CustomTools = same && next.CustomTools, CustomVision = same && next.CustomVision }
            };
            if (next.Normalize().Route != next.Route) { Report("请检查模型 ID 和服务地址。", true); return; }
            if(password.Length>0)
            {
                try { StoreKey(host,next,password); }
                catch(ChatIssue e) {Report(e.Message,true);return;}
            }
            secret.Clear();
            view.Drafts.Clear();
            view.DraftProvider = null;
            view.Status = "连接已保存";
            QueueTarget(host, "connection.preferences");
            apply(next);
            if(password.Length>0 && !gateway.HasCloudKey)
            {
                gateway.SetCloudKey(password,Origin(next));
                RenderSettings(host);
            }
        }
        var submit = ResourceButton(host, list, "保存连接", "connection.submit", Submit);
        Primary(submit);
        CommitOnEnter(identity, submit);
        controls.Children.Add(Rule(9));
        controls.Children.Add(new Pair(Text("保存后用于对话。切换云服务需重新授权手记和偏好。", 12), submit, 175, 10));
        controls.Children.Add(status);
    }
}
