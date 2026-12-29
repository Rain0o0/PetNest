using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record RoleDraft(string Persona, string Avoid, int Tone, int Length);
    sealed class ModelEdits
    {
        internal string[]? Limits;
        internal RoleDraft? Role;
        internal string? Saved;
        internal string? Error;
        internal int Invalid = -1;
    }

    static readonly ConditionalWeakTable<Window, ModelEdits> edits = new();

    static TextBox ModelField(string caption, string key, string text, int length)
    {
        var field = Chrome.EditBox(new TextBox
        {
            Text = text, MaxLength = length, Padding = new Thickness(9, 7, 9, 7),
            VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
        });
        Name(field, caption, key);
        return field;
    }

    static ComboBox RoleChoice(string label, string key, string[] choices, int selected)
    {
        var combo = new ComboBox
        {
            ItemsSource = choices, SelectedIndex = selected,
            MinWidth = 132, Padding = new Thickness(8, 5, 6, 5)
        };
        Name(combo, label, key);
        return combo;
    }

    static FrameworkElement FieldLabel(string label, FrameworkElement field)
    {
        var text = Text(label, 12, bottom: 3);
        AutomationProperties.SetLabeledBy(field, text);
        var slot = new Grid { MinHeight = label is "开始时间" or "结束时间" or "名称" or "目标金额" or "工资 %" or "保留精力" ? 29 : 0 };
        slot.Children.Add(text);
        return Stack(slot, field);
    }

    // 两个草稿只属于当前窗口。每次提交都基于最新配置，绝不读取另一组控件里的值。
    public static void ReplyForms(Window host)
    {
        var list = (StackPanel)host.FindName("ContentList");
        var tip = (TextBlock)host.FindName("Tip");
        var current = Sunrise.Option<ChatOptions>(host, "Chat");
        if (current.Provider == Backend.Offline || CurrentResource(host) == ResourcePart.Model) return;
        var state = edits.GetOrCreateValue(host);
        var apply = host.GetType().GetMethod("ApplyOptions", Instance)!.CreateDelegate<Action<ChatOptions>>(host);
        var render = host.GetType().GetMethod("Render", Instance)!.CreateDelegate<Action<bool>>(host);
        string[] saved = [current.Window.ToString(), current.MaxReply.ToString(), current.Temperature.ToString(CultureInfo.InvariantCulture),
            current.Timeout.ToString(), current.MonthlyCalls.ToString()];
        string[] labels = ["上下文容量", "回复上限", "温度", "超时（秒）", "每月云请求"];
        string[] keys = ["window", "max", "temp", "timeout", "quota"];
        string[] ranges = ["2048–32768", "96–4096", "0–1.5", "10–300 秒", "0–50000 次"];
        var fields = labels.Select((name, i) => ModelField(name, "reply." + keys[i], (state.Limits ?? saved)[i], 6)).ToArray();
        bool cloud = current.IsCloud;
        if (!cloud && state.Invalid == 4) { state.Invalid = -1; state.Error = null; }
        var limits = new InputGrid(100, cloud ? 5 : 4);
        for (int i = 0; i < fields.Length; i++)
        {
            fields[i].ToolTip = labels[i] + "：" + ranges[i];
            if (cloud || i != 4) limits.Children.Add(FieldLabel(labels[i], fields[i]));
        }
        var original = new RoleDraft(current.Persona, current.Avoid, (int)current.Tone, (int)current.Length);
        var draft = state.Role ?? original;
        var tone = RoleChoice("语气", "role.tone", ["自然", "温和", "俏皮", "简洁直接"], draft.Tone);
        var length = RoleChoice("篇幅", "role.length", ["跟随角色", "一两句话", "需要时展开"], draft.Length);
        var avoid = ModelField("不希望角色做的事", "role.avoid", draft.Avoid, 80);
        avoid.ToolTip = "例如：不要反复问候，或给用户起外号";
        var persona = ModelField("角色设定", "role.persona", draft.Persona, 240);
        persona.TextWrapping = TextWrapping.Wrap;
        persona.MinHeight = 56;
        persona.VerticalContentAlignment = VerticalAlignment.Top;
        var options = new InputGrid(144, 2) { Margin = new Thickness(0, 0, 0, 8) };
        options.Children.Add(FieldLabel("语气", tone));
        options.Children.Add(FieldLabel("篇幅", length));
        var role = Stack(options, FieldLabel("不希望角色做的事（可选，最多 80 字）", avoid),
            Text("人设与说话习惯（最多 240 字）", 12, top: 8, bottom: 3), persona);

        void Commit(bool isRole, ChatOptions changed)
        {
            var before = state.Limits;
            var prior = state.Role;
            if (isRole) state.Role = null;
            else { state.Limits = null; state.Error = null; state.Invalid = -1; }
            state.Saved = isRole ? "role" : "reply";
            try
            {
                if (changed != Sunrise.Option<ChatOptions>(host, "Chat")) apply(changed);
                else render(true);
                tip.Text = isRole ? "角色设定已保存。" : "回复设置已保存。";
                if (state.Limits != null || state.Role != null)
                    tip.Text += isRole ? "回复设置仍有未保存的修改。" : "角色设定仍有未保存的修改。";
            }
            catch
            {
                state.Limits = before;
                state.Role = prior;
                state.Saved = null;
                throw;
            }
        }

        void Group(bool isRole, FrameworkElement content, TextBox[] inputs)
        {
            string key = isRole ? "role" : "reply";
            string heading = isRole ? "角色设定" : "回复设置";
            var headingRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var status = Text("", 12, "Mint", true);
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            Name(status, heading + "状态", key + ".status");
            DockPanel.SetDock(status, Dock.Right);
            headingRow.Children.Add(status);
            var title = Text(heading, 15, "Ink", true);
            title.HorizontalAlignment = HorizontalAlignment.Left;
            if (isRole) title.ToolTip = Persona.Edition(current);
            headingRow.Children.Add(title);
            var explanation = Text("", 12);
            AutomationProperties.SetLiveSetting(explanation, AutomationLiveSetting.Polite);
            Border? group = null;
            var undo = ChatButton("撤销修改", key + ".undo", Revert);
            var submit = ChatButton("保存" + heading, key + ".save", Save);
            submit.MinHeight = undo.MinHeight = 33;
            submit.FontSize = undo.FontSize = 13;
            Primary(submit);
            var actions = Flow(undo, submit);
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            var row = new Pair(explanation, actions, 165, 10) { Margin = new Thickness(0, 9, 0, 0) };
            group = Paper(Stack(headingRow, content, row), 15);
            Name(group, heading, "form." + key);
            list.Children.Add(group);

            bool Connected() => group != null && list.Children.Contains(group);
            void Sync()
            {
                bool dirty = isRole ? state.Role != null : state.Limits != null;
                status.Text = dirty ? "未保存" : state.Saved == key ? "已保存" : "";
                status.SetResourceReference(TextBlock.ForegroundProperty, dirty ? "Amber" : state.Saved == key ? "Mint" : "Hint");
                undo.Visibility = dirty ? Visibility.Visible : Visibility.Collapsed;
                bool invalid = !isRole && state.Error != null;
                explanation.SetResourceReference(TextBlock.ForegroundProperty, invalid ? "Amber" : "Hint");
                explanation.Text = isRole ? cloud ? "使用云端模型时，角色设定也会发给服务方。" : "只影响模型对话，不改变外观和声音。" :
                    state.Error ?? (int.TryParse(fields[1].Text, out int max) && max <= 512
                        ? "部分模型会把思考计入回复上限。若没有正文，可试 1024 或更高。"
                        : "容量与回复上限按词元计，至少给提问和历史留出 1024。");
                if (!isRole)
                {
                    for (int j = 0; j < fields.Length; j++)
                    {
                        if (j == state.Invalid) fields[j].SetResourceReference(Control.BorderBrushProperty, "Amber");
                        else fields[j].ClearValue(Control.BorderBrushProperty);
                    }
                }
            }

            void Mark()
            {
                if (!Connected()) return;
                if (state.Saved == key) state.Saved = null;
                if (isRole)
                {
                    var value = new RoleDraft(persona.Text, avoid.Text, tone.SelectedIndex, length.SelectedIndex);
                    state.Role = value == original ? null : value;
                }
                else
                {
                    var values = fields.Select(f => f.Text).ToArray();
                    state.Limits = values.SequenceEqual(saved) ? null : values;
                    state.Invalid = -1;
                    state.Error = null;
                }
                Sync();
            }

            void Revert()
            {
                if (!Connected()) return;
                if (isRole) state.Role = null;
                else { state.Limits = null; state.Error = null; state.Invalid = -1; }
                state.Saved = null;
                render(true);
                tip.Text = "已撤销" + heading + "的修改。";
                tip.SetResourceReference(TextBlock.ForegroundProperty, "Hint");
            }

            void Reject(int field, string message)
            {
                state.Error = message;
                state.Invalid = field;
                Sync();
                tip.Text = message;
                tip.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
                if (host.IsActive) { fields[field].Focus(); fields[field].SelectAll(); }
            }

            void Save()
            {
                if (!Connected()) return;
                try
                {
                    var latest = Sunrise.Option<ChatOptions>(host, "Chat");
                    if (isRole)
                    {
                        var edited = latest with { Persona = persona.Text.Trim(), Avoid = avoid.Text.Trim(),
                            Tone = (VoiceTone)tone.SelectedIndex, Length = (ReplyLength)length.SelectedIndex };
                        if (edited.Persona.Length == 0)
                        {
                            if (host.IsActive) persona.Focus();
                            throw new ChatIssue("请填写人设与说话习惯，不能只填空格。");
                        }
                        if (edited.Normalize() != edited) throw new ChatIssue("人设最多 240 字，行为限制最多 80 字。");
                        Commit(true, edited);
                        return;
                    }
                    var numbers = new int[5];
                    int[] min = [2048, 96, 0, 10, 0], max = [32768, 4096, 0, 300, 50000];
                    double temperature = 0;
                    for (int i = 0; i < fields.Length; ++i)
                    {
                        if (!cloud && i == 4) { numbers[i] = latest.MonthlyCalls; continue; }
                        string value = fields[i].Text.Trim();
                        if (i == 2)
                        {
                            if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out temperature)
                                || !double.IsFinite(temperature) || temperature is < 0 or > 1.5)
                            { Reject(i, "温度范围为 0–1.5，小数请用英文句点。"); return; }
                        }
                        else if (!int.TryParse(value, out numbers[i]) || numbers[i] < min[i] || numbers[i] > max[i])
                        { Reject(i, labels[i] + "应为整数，范围 " + ranges[i] + "。"); return; }
                    }
                    if (numbers[1] > numbers[0] - 1024)
                    { Reject(1, $"当前窗口下回复上限不能超过 {numbers[0] - 1024}。"); return; }
                    var changes = latest with { Window = numbers[0], MaxReply = numbers[1], Temperature = temperature,
                        Timeout = numbers[3], MonthlyCalls = numbers[4] };
                    if (changes.Normalize() != changes) { Reject(2, "温度精度过高，请减少小数位。"); return; }
                    Commit(false, changes);
                }
                catch (Exception ex)
                {
                    explanation.Text = tip.Text = ex.GetBaseException().Message;
                    explanation.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
                    tip.SetResourceReference(TextBlock.ForegroundProperty, "Amber");
                }
            }

            foreach (var field in inputs)
            {
                field.TextChanged += (_, _) => Mark();
                field.PreviewKeyDown += (_, e) =>
                {
                    if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat) return;
                    e.Handled = true;
                    Save();
                };
            }
            if (isRole)
            {
                tone.SelectionChanged += (_, _) => Mark();
                length.SelectionChanged += (_, _) => Mark();
            }
            Sync();
        }
        Group(false, limits, fields);
        Group(true, role, [avoid, persona]);
        state.Saved = null;
    }
}

// 字段名和输入框整体换行，不把标签留在上一行。
internal sealed class InputGrid(double minimum, int count) : Panel
{
    const double Gap = 10;
    int columns;
    double height;
    protected override Size MeasureOverride(Size size)
    {
        double width = double.IsFinite(size.Width) ? size.Width : count * (minimum + Gap);
        columns = Math.Clamp((int)((width + Gap) / (minimum + Gap)), 1, count);
        if (count == 5 && columns == 4) columns = 3;
        height = 0;
        foreach (UIElement child in Children)
        {
            child.Measure(new Size(Math.Max(1, (width + Gap) / columns - Gap), double.PositiveInfinity));
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new Size(width, Math.Max(0, Math.Ceiling((double)Children.Count / columns) * (height + Gap) - Gap));
    }
    protected override Size ArrangeOverride(Size size)
    {
        for (int i = 0; i < Children.Count; ++i)
        {
            int row = i / columns;
            int n = Math.Min(columns, Children.Count - row * columns);
            double cell = (size.Width + Gap) / n;
            Children[i].Arrange(new Rect((i % columns) * cell, row * (height + Gap), Math.Max(0, cell - Gap), height));
        }
        return size;
    }
}
