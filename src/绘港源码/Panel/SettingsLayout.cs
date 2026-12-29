using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static void ModelLinks(Window host, StackPanel list)
    {
        var reply = Parts<Border>(list).FirstOrDefault(b => AutomationProperties.GetAutomationId(b) == "form.reply");
        var role = Parts<Border>(list).FirstOrDefault(b => AutomationProperties.GetAutomationId(b) == "form.role");
        if (list.Children[0] is not WrapPanel providers) return;
        var model = Sunrise.Option<ChatOptions>(host, "Chat");
        if (model.Provider == Backend.Offline)
            ((TextBlock)host.FindName("PageHint")).Text = "管理桌宠可以记住和引用的内容。";
        PermissionRows(host, list, model);
        var back = Detach(FindAction(providers, "回到聊天"));
        providers.Children.Clear();
        if (back != null) providers.Children.Add(back);
        if (model.Provider == Backend.Offline)
        {
            Detach(FindAction(list, "按需看屏 · 开") ?? FindAction(list, "按需看屏 · 关"));

            list.Children.Remove(providers);
            if (Labeled(list, "不用模型，也可以查") is { } local && TopRow(list, local) is Border intro)
            {
                var open=ResourceButton(host,list,"接入聊天模型","model.quick",()=>ShowResource(host,ResourcePart.Model));
                var actions=Flow(open);
                if(Detach(back) is {} returnButton)actions.Children.Add(returnButton);
                intro.Child = Entry("library", "本地手记", "当前只查询生活记录。接入模型后可对话，设置回复方式和角色。", actions);
                Name(intro, "本地手记", "model.offline");
            }
            return;
        }
        if (reply == null || role == null) return;
        if (TopRow(list, FindAction(list, "保存连接")) is { } connection)
        {
            int index = list.Children.IndexOf(connection);
            list.Children.Remove(connection);
            bool needsKey = model.IsCloud && !Sunrise.Read<PetNest.Providers.ModelGateway>(host, "gateway").HasCloudKey;
            var manage = ResourceButton(host, list, "连接设置", "model.manage", () => ShowResource(host, ResourcePart.Model));
            string info = needsKey ? "尚未填写 API 密钥。" : model.IsCloud ? "云端模型 · 已保存密钥" : "使用本机模型服务。";
            var summary = Paper(Entry("mail", model.Model, info, manage), 14);
            Name(summary, "当前模型", "model.current");
            list.Children.Insert(index, summary);
        }
        var links = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        foreach (var (card, title, key) in new[] { (reply, "回复设置", "reply"), (role, "角色设定", "role") })
        {
            var first = Parts<FrameworkElement>(card).First(x => x is TextBox or ComboBox);
            var jump = ChatButton(title, "model.jump." + key, () => Reveal(host, first, true, true));
            jump.ToolTip = "跳到" + title;
            jump.SetResourceReference(Control.BackgroundProperty, "Paper");
            links.Children.Add(jump);
        }
        list.Children.RemoveAt(0);
        var head = new Pair(providers, links, 138, 8) { Margin = new Thickness(0, 0, 0, 5) };
        list.Children.Insert(0, head);
    }

    static void PermissionRows(Window host, StackPanel list, ChatOptions model)
    {
        if (FindAction(list, "读取手记") is not { Parent: WrapPanel options } allow) return;
        ButtonText(allow, "允许读取", "model.access");
        foreach (var (label, mode) in new[] { ("允许读取", ReadMode.Allow), ("每轮询问", ReadMode.Ask), ("禁止读取", ReadMode.Deny) })
            if (FindAction(options, label) is { } button)
                AutomationProperties.SetItemStatus(button, mode == model.Reading ? "已选中" : "未选中");
        string permission = model.Reading == ReadMode.Deny ? "不提供生活记录和偏好，也不引用旧对话。已有记录仍保留。" :
            model.IsCloud && !model.CloudFacts ? "未授权云端手记，模型无法查阅桌宠状态、活动和账本。" :
            model.Reading == ReadMode.Ask ? "每次发送前，先询问是否允许读取桌宠状态、活动和账本。" :
            model.IsCloud ? "聊天时可向当前云服务提供相关的桌宠状态、活动和账本。" :
            "可在本机查询桌宠状态、活动和账本。";
        var note = Text(permission, 12, "Hint", false, 1, 9);
        Name(note, permission, "model.scope");
        list.Children.Insert(list.Children.IndexOf(options) + 1, note);
        void Rename(string original, string label, string id, string explanation)
        {
            if ((FindAction(list, original + " · 开") ?? FindAction(list, original + " · 关")) is not { } button) return;
            bool active = ((string)button.Content).EndsWith("开", StringComparison.Ordinal);
            ButtonText(button, label + (active ? " · 开" : " · 关"), id);
            button.ToolTip = explanation;
            AutomationProperties.SetHelpText(button, explanation);
        }
        Rename("聊天联动", "活动建议", "model.propose", "允许在回复中建议学习、工作或休息。关闭后也会关闭自动执行。");
        Rename("对话自动安排", "自动执行建议", "model.execute", "聊天建议只能用已授权的活动和背包物品。自动买饭请在「今天 → 活动设置」单独开启。");
        Rename("手动截屏", "按需看屏", "model.screen", "可手动截屏，或发送「帮我看看屏幕」附上此刻的主屏。云端模型还需开启「云端图片」。");
        Rename("心情", "情绪反应", "model.mood", "在首页显示短时情绪。空闲时，桌宠可随回复做动作，不改变养成的心情数值。");
        if (model.IsCloud && FindAction(list, "按需看屏 · " + (model.Screen ? "开" : "关")) is { Parent: WrapPanel permissions })
        {
            int index = list.Children.IndexOf(permissions);
            if (index >= 0)
            {
                var cloud = new WrapPanel();
                foreach (var b in permissions.Children.OfType<Button>().Where(x => x.Content is string name && name.StartsWith("云端")).ToArray())
                {
                    permissions.Children.Remove(b);
                    cloud.Children.Add(b);
                }
                if (cloud.Children.Count != 0)
                {
                    list.Children.Insert(index + 1, Text("允许发送给当前云服务", 13, "Ink", true, 5, 5));
                    list.Children.Insert(index + 2, cloud);
                }
            }
        }
        if (FindAction(list, "新增") is { } add)
        {
            ButtonText(add, "新增偏好", "model.add");
            MemoryThreads(host,list,add);
        }
    }

    static void SoundControls(Window host, StackPanel list)
    {
        if (FindAction(list, "应用") is { Parent: WrapPanel speed } apply)
        {
            FieldRow(speed, "voice", ["语速 %（75–135）", "音量 %（0–100）"], "应用语速和音量");
            if (TopRow(list, speed) is Border group) Name(group, "语速和音量", "form.voice");
            TrackFields(host, apply, Parts<TextBox>(speed).ToArray());
        }
        if (FindAction(list, "保存听写参数") is { } save)
        {
            var fields = Parts<TextBox>(list).Where(f => AutomationProperties.GetName(f).StartsWith("声音打断阈值") ||
                AutomationProperties.GetName(f).StartsWith("句末停顿")).ToArray();
            foreach (var field in fields)
                AutomationProperties.SetAutomationId(field, field.MaxLength == 3 ? "dictation.threshold" : "dictation.silence");
            ButtonText(save, "保存听写参数", "dictation.submit");
            if (fields.Length > 0)
            {
                Frame(list, "dictation", "听写参数", fields[0], save, true);
                TrackFields(host, save, fields);
            }
        }
        if (FindAction(list, "回到聊天") is { } back &&
            Parts<TextBlock>(list).FirstOrDefault(t => t.Text == "语音输入")?.Parent is DockPanel head)
        {
            list.Children.Remove(back);
            DockPanel.SetDock(back, Dock.Right);
            back.Margin = new Thickness(10, 0, 0, 0);
            back.Style = Chrome.Get("HarborButton");
            back.ClearValue(Control.BackgroundProperty);
            back.ClearValue(Control.ForegroundProperty);
            back.HorizontalAlignment = HorizontalAlignment.Right;
            head.Children.Insert(0, back);
        }
        if ((FindAction(list, "启用") ?? FindAction(list, "暂停")) is { } proactive)
            ButtonText(proactive, proactive.Content as string == "暂停" ? "暂停主动搭话" : "启用主动搭话", "voice.proactive");
        if (FindAction(list, "设置显存上限") is not { Parent: DockPanel box } set ||
            box.Children.OfType<TextBox>().FirstOrDefault() is not { } original || box.Parent is not Border card) return;
        string[] values = original.Text.Split('/', StringSplitOptions.TrimEntries);
        if (values.Length != 2) return;
        var hint = Parts<TextBlock>(list).FirstOrDefault(t => t.Text.StartsWith("本机模型 / 云端模型配本地声库",StringComparison.Ordinal));
        if (hint != null) list.Children.Remove(hint);
        var model = Sunrise.Option<ChatOptions>(host, "Chat");
        var voice = Sunrise.Option<object>(host, "Voice");
        bool gpu = (bool)host.GetType().GetProperty("GpuNeeded", Instance)!.GetValue(host)!;
        if (!gpu || model.Provider != Backend.Ollama && !HasLibrary(LibraryRoot(voice))) list.Children.Remove(card);
        else
        {
            int slot = model.IsCloud ? 1 : 0;
            string title = model.Provider == Backend.Ollama ? "本机模型" : "本地朗读声库";
            var field = ModelField(title + "显存上限", model.IsCloud ? "vram.cloud" : "vram.local", values[slot], 10);
            field.TextChanged += (_, _) =>
            {
                values[slot] = field.Text.Trim();
                original.Text = string.Join(" / ", values);
            };
            box.Children.Remove(set);
            ButtonText(set, "设置显存上限", "vram.submit");
            TrackFields(host, set, field);
            set.VerticalAlignment = VerticalAlignment.Bottom;
            set.HorizontalAlignment = HorizontalAlignment.Right;
            string cost = model.Provider == Backend.Ollama ? "共享的 Ollama 进程也计入占用。" : "仅影响主动搭话，不影响手动聊天。";
            card.Child = Stack(new Pair(FieldLabel(title + "（GiB）", field), set, 162, 12),
                Text("范围 0.1–256 GiB。" + cost, 12, top: 8));
            Name(card, "主动搭话显存上限", "form.vram");
        }
    }
}
