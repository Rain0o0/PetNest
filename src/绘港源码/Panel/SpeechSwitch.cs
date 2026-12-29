using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    // 同一套声库切换声线不重复授权；使用新的本地可执行目录时仍需用户确认。
    public static bool VoiceConsent(Window host,string title,string prompt,object next)
    {
        var previous=Sunrise.Option<object>(host,"Voice");
        var path=LibraryRoot(next);
        var settings=GetContact(host);
        if(!string.IsNullOrWhiteSpace(path) && (IsLibraryVoice(previous) && LibraryRoot(previous)==path ||
            settings.KnownLibrary==path)) return true;
        if(Chrome.Ask(QuestionOwner(host,title),prompt,title,MessageBoxButton.OKCancel,MessageBoxImage.Question,
                MessageBoxResult.Cancel)!=MessageBoxResult.OK) return false;
        RememberContact(host,settings with {KnownLibrary=path});
        return true;
    }

    static void SpeechHeader(Window host,StackPanel list)
    {
        if(FindAction(list,"Windows 语音") is not { Parent: WrapPanel row } || row.Parent!=list) return;
        Detach(FindAction(row,"不朗读"));
        int index=list.Children.IndexOf(row);
        list.Children.Remove(row);
        var cfg=SpeechPick.Capture(Sunrise.Option<object>(host,"Voice"));
        var panel=Stack();
        var button=SpeechSwitch(host,true);
        string detail=cfg.Mode=="Off" ? "只显示文字" : cfg.Describe+" · "+(cfg.Volume==0 ? "已静音" :
            cfg.Timing switch {"Together"=>"语音就绪后播放","OnRequest"=>"点消息下的朗读按钮播放",_=>"先显示文字，语音随后播放"});
        var commands=Flow(button);
        if(pickExtra() is {} extra)
        {
            if(extra.Parent is Panel owner) owner.Children.Remove(extra);
            extra.Margin=button.Margin;
            commands.Children.Add(extra);
        }
        Button? pickExtra()
        {
            var more=Parts<Button>(list).FirstOrDefault(b=>AutomationProperties.GetAutomationId(b)=="speech.expand");
            if(more==null || TopRow(list,more) is not Border old) return null;
            if(Parts<TextBlock>(old).Any(x=>x.Text.Contains("尚未应用"))) detail+=" · 有尚未应用的更改";
            list.Children.Remove(old);
            return more;
        }
        panel.Children.Add(Entry(null,"语音合成",detail,commands));
        if(row.Children.Count>1)
        {
            panel.Children.Add(Rule(10));
            panel.Children.Add(new Pair(Text("声线",13,"Ink",true),row,78));
        }
        else
        {
            row.HorizontalAlignment=HorizontalAlignment.Left;
            panel.Children.Add(row);
            row.Visibility=Visibility.Collapsed;
        }
        list.Children.Insert(index,Paper(panel,14));
    }

    static void SyncSwitch(Window host,Button b,bool settings,bool compact)
    {
        var pick=SpeechPick.Capture(Sunrise.Option<object>(host,"Voice"));
        bool on=pick.Mode!="Off";
        string state=on ? "开" : "关";
        string title=settings ? on ? "关闭合成" : "开启合成" : (compact?"语音":"语音合成")+" · "+state;
        ButtonText(b,title,settings?"speech.enabled":compact?"desk.speech":"chat.speech");
        if(on) Primary(b); else Secondary(b);
        string hint=on ? "关闭语音合成，保留文字和声线设置" : "自动朗读新回复";
        if(pick.Timing=="OnRequest" && !on) hint="恢复按需朗读";
        b.ToolTip=hint;
        b.IsEnabled=!Quiet(host);
        AutomationProperties.SetHelpText(b,hint);
        AutomationProperties.SetItemStatus(b,on?"已开启":"已关闭");
    }

    static Button SpeechSwitch(Window host,bool settings,bool compact=false)
    {
        var b=ChatButton("","",()=>
        {
            if(Quiet(host)) return;
            try { ToggleSynthesis(host); }
            catch(Exception ex) when(ex is not OutOfMemoryException)
            { StudioCall(host,"Notice",ex.GetBaseException().Message,true); }
        });
        if(settings) { b.MinHeight=32;b.FontSize=13;b.Margin=new Thickness(); }
        SyncSwitch(host,b,settings,compact);
        return b;
    }

    // 当轮停播与全局开关分开；改变声线不终止模型正在生成的文字。
    internal static void ToggleSynthesis(Window host)
    {
        if(Quiet(host)) return;
        var voice=Sunrise.Read<object>(host,"voice");
        var prefs=Sunrise.Read<object>(host,"prefs");
        var original=Sunrise.Option<object>(host,"Voice");
        var pick=SpeechPick.Capture(original);
        var saved=GetContact(host);
        bool off=pick.Mode=="Off";
        bool local=saved.LastEngine=="Feiyu" && saved.KnownLibrary==pick.Root && !string.IsNullOrWhiteSpace(pick.Root);
        var mode=off ? (local?"Feiyu":"Windows") : "Off";
        if(!off)
        {
            RememberContact(host,saved with {LastEngine=pick.Mode,KnownLibrary=pick.Mode=="Feiyu" ? pick.Root : saved.KnownLibrary});
            if(Sunrise.Read<DialogSession>(host,"session").Busy) WriteField(host,"muteTurn",true);
            StudioCall(host,"StopReading");
        }
        var next=(pick with {Mode=mode}).Compose(original);
        var prop=prefs.GetType().GetProperty("Voice")!;
        void Configure(object value)
        {
            voice.GetType().GetMethod("Configure")!.Invoke(voice,[value]);
            prop.SetValue(prefs,value);
        }
        try
        {
            Configure(next);
            Sunrise.Read<Action>(host,"persist")();
        }
        catch { Configure(original); throw; }
        StudioCall(host,"Render",true);
        if(desktop.TryGetValue(AvatarOf(host),out var link)) link.Thread?.Refresh(true);
    }
}
