using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly (string Key, string Title)[] Pins =
    [
        ("rod", "潮池手竿"), ("trip", "散步和远行"), ("lab", "进阶研习"), ("cargo", "码头调箱"),
        ("short", "短班"), ("market", "买食物"), ("garden", "窗台花园"), ("clock", "专注与日程")
    ];

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    sealed record PageLayout([property: JsonRequired] bool Letters, [property: JsonRequired] bool Recent, [property: JsonRequired] string[] Shortcuts)
    {
        internal static PageLayout Default => new(true, true, ["rod", "trip", "lab"]);
        internal bool Valid() => Shortcuts is { Length: <= 3 } && Shortcuts.Distinct().Count() == Shortcuts.Length &&
            Shortcuts.All(key => Pins.Any(p => p.Key == key));
    }

    readonly string? layoutPath;
    bool layoutReadOnly;
    PageLayout arrangement = PageLayout.Default;
    PageLayout? editing;
    string? replacePin;

    void LoadLayout()
    {
        if (layoutPath == null || !File.Exists(layoutPath)) return;
        try
        {
            using var input = File.OpenRead(layoutPath);
            if (input.Length > 4096 || JsonSerializer.Deserialize<PageLayout>(input) is not { } result || !result.Valid())
                throw new InvalidDataException();
            arrangement = result;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            layoutReadOnly = true;
        }
    }

    bool SaveLayout(PageLayout value)
    {
        if (layoutPath == null || layoutReadOnly) return false;
        string temporary = layoutPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(value));
            File.Move(temporary, layoutPath, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    void LayoutControls()
    {
        if (!arrangement.Recent && TopRow(list, FindAction(list, "查看手记")) is { } recent)
            list.Children.Remove(recent);
        if (FindAction(list, "去学堂") is not { Parent: WrapPanel actions } || TopRow(list, actions) is not { } row ||
            !Get<bool>("moreActivities"))
        {
            editing = null;
            return;
        }
        void CloseLayout()
        {
            editing = null;
            Refresh(true, "layout.edit");
        }
        if (editing is not { } draft)
        {
            Append(actions, Cmd("自定义首页", () =>
            {
                replacePin=null;
                editing = arrangement;
                Refresh(true, "layout.heading");
            }, id: "layout.edit"));
            return;
        }

        void Change(PageLayout next, string target)
        {
            if(!next.Valid())return;
            replacePin=null;
            editing = next;
            Refresh(true, target);
        }
        var heading = Text("首页显示", 15, "Ink", true, 0, 7);
        Name(heading, heading.Text, "layout.heading");
        Button Option(string key, string title, bool selected, Action apply)
        {
            var button = Filter((selected ? "✓ " : "") + title, selected, apply, key);
            Name(button, title + (selected ? "，已选，再按移除" : "，未选，按下添加"), key);
            return button;
        }
        var sections = new WrapPanel();
        sections.Children.Add(Option("layout.letters", "今日来信", draft.Letters,
            () => Change(draft with { Letters = !draft.Letters }, "layout.letters")));
        sections.Children.Add(Option("layout.recent", "最近的手记", draft.Recent,
            () => Change(draft with { Recent = !draft.Recent }, "layout.recent")));
        var choices = new WrapPanel();
        foreach (var (key, title) in Pins)
        {
            int index = Array.IndexOf(draft.Shortcuts, key);
            var item = Option("layout.pin." + key, index < 0 ? title : $"{index + 1}  {title}", index >= 0, () =>
            {
                if(index<0 && draft.Shortcuts.Length==3)
                {
                    replacePin=replacePin==key?null:key;
                    Refresh(true,replacePin==null?"layout.pin."+key:"layout.replace");
                    return;
                }
                string[] next = index >= 0 ? draft.Shortcuts.Where(k => k != key).ToArray() : [.. draft.Shortcuts, key];
                Change(draft with { Shortcuts = next }, "layout.pin." + key);
            });
            if(index<0 && draft.Shortcuts.Length==3)
            {
                Name(item,title+"，选择要替换的入口","layout.pin."+key);
                item.ToolTip="换入快捷栏";
                if(replacePin==key)Warm(item);
            }
            choices.Children.Add(item);
        }
        var save = Cmd("应用布局", () =>
        {
            var saved = SaveLayout(draft);
            arrangement = draft;
            editing = null;
            Set("moreActivities", false);
            Refresh(false);
            Notify(saved ? "首页布局已保存。" : previewMode ? "布局已应用。" :
                "已应用，但无法保存布局。原文件未改动，下次启动需重新设置。", !saved && !previewMode);
        }, true, "layout.apply");
        var reset = Cmd("恢复默认", () => Change(PageLayout.Default, "layout.heading"), id: "layout.reset");
        var cancel = Cmd("取消", CloseLayout, id: "layout.cancel");
        var card = Stack(heading, sections, Text($"空闲时的快捷入口　{draft.Shortcuts.Length} / 3", 14, "Ink", true, 6),
            choices);
        if(replacePin is {} pending)
        {
            string title=Pins.First(p=>p.Key==pending).Title;
            var prompt=Text("把哪一项换成「"+title+"」？",13,"Ink",true,5,5);
            Name(prompt,prompt.Text,"layout.replace");
            var buttons=new WrapPanel();
            foreach(string slot in draft.Shortcuts)
            {
                string label=Pins.First(p=>p.Key==slot).Title;
                Append(buttons,Cmd(label,()=>Change(draft with{Shortcuts=draft.Shortcuts.Select(p=>p==slot?pending:p).ToArray()},
                    "layout.pin."+pending),id:"layout.swap."+slot));
            }
            Append(buttons,Cmd("不替换",()=>Change(draft,"layout.pin."+pending),id:"layout.keep"));
            card.Children.Add(Stack(prompt,buttons));
            save.IsEnabled=false;
        }
        if (!pet.Modules.TripsEnabled && draft.Shortcuts.Contains("trip"))
            card.Children.Add(Text("旅行暂停时，此处显示码头调箱。", 12, "Hint", false, 2));
        if (layoutReadOnly)
            card.Children.Add(Text("无法读取原布局，更改暂时无法保存。", 12, "Amber", false, 2));
        card.Children.Add(Rule(10));
        card.Children.Add(Flow(save, cancel, reset));
        list.Children.Insert(list.Children.IndexOf(row) + 1, Paper(card));
    }
}
