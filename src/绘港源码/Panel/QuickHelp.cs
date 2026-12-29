using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PetNest.Harbor;

public static partial class Chrome
{
    static MenuItem MenuHelp()
    {
        var group = new MenuItem { Header = "操作说明", Style = Get("FlyoutItem") };
        AutomationProperties.SetAutomationId(group, "pet.help");
        foreach (var text in new[]
        {
            "桌边聊天　点桌宠气泡，或在桌宠或托盘图标上按鼠标中键。",
            "移动桌宠　按住 Ctrl 再拖动，不影响已设定的手势。",
            "鼠标穿透　点击会落在桌宠下方的窗口。要恢复操作，从托盘选「找回桌宠并关闭穿透」。",
        })
        {
            var note = new MenuItem { Header = text, Style = Get("FlyoutItem"), IsEnabled = false, MaxWidth = 262, Cursor = Cursors.Arrow };
            AutomationProperties.SetName(note, text);
            group.Items.Add(note);
        }
        return group;
    }

    static (string Label, string Copy)? Detail(string title) => title switch
    {
        "确认长期记忆" => ("保存范围", "补充内容会和原文一起保留。订正只改选中的一条。清空聊天不会删除已确认的偏好。"),
        "编辑本轮上下文" => ("修改影响", "保存后，后面的消息仍可查看，但不再发给模型。根据这轮原文保存的偏好也会失效。"),
        "确认贝壳交易" => ("价格与余额", "确认前如果股价或余额变了，请按最新数额重新核对。"),
        "本轮读取授权" => ("本轮授权", "只决定本轮能否引用生活资料。取消后保留记录，下次仍会询问。"),
        "授权当前版本" => ("版本授权", "授权只对当前版本的内容有效。内容变更后需要重新授权。"),
        _ when title.StartsWith("删除这轮消息") => ("删除范围", "本次问答和来源偏好会被移除。后面的对话不再进入模型上下文，生活账本不变。"),
        _ => null
    };

    internal static FrameworkElement LabeledTitle(TextBlock heading, string title, Panel content)
    {
        if (Detail(title) is not { } detail) return heading;
        var button = HarborPanel.InfoButton(detail.Label, detail.Copy, "dialog.help");
        var body = new TextBlock
        {
            Text = detail.Copy, TextWrapping = TextWrapping.Wrap, FontSize = 13, LineHeight = 21,
            Margin = new Thickness(0, 6, 0, 2), Visibility = Visibility.Collapsed
        };
        body.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        AutomationProperties.SetAutomationId(body, "dialog.detail");
        AutomationProperties.SetLiveSetting(body, AutomationLiveSetting.Polite);
        button.Click += (_, _) =>
        {
            bool show = body.Visibility != Visibility.Visible;
            body.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetItemStatus(button, show ? "正在显示说明" : "");
        };
        content.Children.Insert(0, body);
        var row = HarborPanel.WithInfo(heading, button);
        return row;
    }
}
