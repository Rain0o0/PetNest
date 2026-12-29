using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record FieldBasis(string Text);
    sealed record LiveEdit(string Id,string Text,int Cursor,int Selection,bool Focused);
    static readonly ConditionalWeakTable<TextBox,FieldBasis> initialValues=new();
    static readonly ConditionalWeakTable<Companion,object> committing=new();

    static IEnumerable<TextBox> LiveFields(StackPanel list,int page)
    {
        if(page is not (3 or 10 or 11 or 16)) yield break;
        if(page==16)
        {
            foreach(var calendar in Parts<DatePicker>(list))
                if(calendar.IsEnabled && calendar.Template?.FindName("PART_TextBox",calendar) is TextBox {IsReadOnly:false} input &&
                    AutomationProperties.GetAutomationId(input)=="agenda.date.input") yield return input;
        }
        foreach(var field in Parts<TextBox>(list))
        {
            string id=AutomationProperties.GetAutomationId(field);
            if (field.IsReadOnly || !field.IsEnabled) continue;
            if (page==3 && (id.StartsWith("quantity.") || id=="shelf.search") ||
                page==10 && id.Split('.')[0] is "cash" or "deposit" or "goal" or "earmark" or "budget" or "renew" && id.Contains(".field.") ||
                page==11 && (id.StartsWith("market.field.") || id.StartsWith("order.field.")) ||
                page==16 && id is "agenda.title" or "agenda.time")
                yield return field;
        }
    }

    static void TrackLiveControls(StackPanel list,int page)
    {
        foreach(var field in LiveFields(list,page))
            if(field is not System.Windows.Controls.Primitives.DatePickerTextBox)
                initialValues.GetValue(field,b=>new(b.Text));
    }

    /// <summary>只在同一页的状态通知重绘期间交接当前编辑值。切页、提交和切换证券不继承输入。</summary>
    public static void RefreshForEvent(Window host,bool keep)
    {
        var page=(ListBox)host.FindName("Nav");
        int index=page.SelectedIndex;
        var list=(StackPanel)host.FindName("ContentList");
        var model=Sunrise.Read<Companion>(host,"pet");
        string? Scope()=>index switch
        {
            3 => Sunrise.Read<string>(host,"shop"),
            10 => Sunrise.Read<string>(host,"bankTab")+":"+Sunrise.Read<string>(host,"serviceKey"),
            11 => Sunrise.Read<string>(host,"marketTab")+":"+Sunrise.Read<string>(host,"ticker"),
            _ => null
        };
        bool capture=keep && !Quiet(host) && !committing.TryGetValue(model,out _);
        string? key=capture ? Scope() : null;
        LiveEdit[] edits=capture ? LiveFields(list,index)
            .Where(f=>f.IsKeyboardFocusWithin || initialValues.TryGetValue(f,out var value) && value.Text!=f.Text)
            .Select(f=>new LiveEdit(AutomationProperties.GetAutomationId(f),f.Text,f.SelectionStart,f.SelectionLength,f.IsKeyboardFocusWithin)).ToArray() : [];
        StudioCall(host,"Render",keep);
        if (edits.Length==0 || page.SelectedIndex!=index || Scope()!=key || Quiet(host)) return;
        foreach(var field in LiveFields(list,index))
        {
            string id=AutomationProperties.GetAutomationId(field);
            if (edits.FirstOrDefault(e=>e.Id==id) is not { } draft) continue;
            if (draft.Focused && host.IsActive && host.IsVisible &&
                (Keyboard.FocusedElement is null or TextBox || Keyboard.FocusedElement==host)) field.Focus();
            if (field.Text!=draft.Text) field.Text=draft.Text;
            field.Select(Math.Min(draft.Cursor,field.Text.Length),draft.Selection);
        }
    }

    // 钱包按钮已列明总价。报价变化、回收、借记和赊购仍单独核对。
    public static bool ShopApproval(Window host,string title,string details,Purchase quote)
    {
        if(!quote.Sell && quote.Source=="wallet" && host.FindName("ContentList") is StackPanel body)
        {
            string id="buy."+quote.Item;
            var shown=Parts<Button>(body).FirstOrDefault(b=>AutomationProperties.GetAutomationId(b)==id);
            string amount=PetNest.Domain.Rules.Money(quote.Unit*quote.Quantity);
            if(shown?.IsEnabled==true && shown.Content is string label && label=="购买 · "+amount+" 贝壳") return true;
        }
        return Chrome.Ask(host,details,title,MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK;
    }

    public static Receipt PayFromShop(Companion model,Purchase quote)
    {
        committing.Add(model,new object());
        try { return model.Pay(quote); }
        finally { committing.Remove(model); }
    }
}
