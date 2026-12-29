using PetNest.Tides;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed class Portrait:FrameworkElement
    {
        internal Portrait(Window host,double size)
        {
            Width=Height=size;
            if(AvatarOf(host).FindName("Sprite") is Image sprite && CurrentPack(host).Ready)
                SetBinding(PetFrame.Source,new Binding(nameof(Image.Source)){Source=sprite,Mode=BindingMode.OneWay});
            IsMouseDirectlyOverChanged+=(_,_)=>InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc) =>
            new Drawing(dc).ChatPortrait(Math.Min(ActualWidth,ActualHeight),PetFrame.Read(this),IsMouseOver);
    }

    static Border PetFace(Window host,double size)
    {
        var art=new Portrait(host,size-3);
        var frame=new Border
        {
            Width=size,Height=size,CornerRadius=new CornerRadius(size/2),Child=art,
            VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)
        };
        frame.SetResourceReference(Border.BackgroundProperty,"ChatYou");
        return frame;
    }

    static Border ChatBubble(TextBlock text,bool mine,bool small=false)
    {
        var bubble=Paper(text,small?10:14,mine?"ChatYou":"ChatPaper");
        bubble.CornerRadius=mine?new CornerRadius(15,4,15,15):new CornerRadius(4,15,15,15);
        bubble.HorizontalAlignment=mine?HorizontalAlignment.Right:HorizontalAlignment.Left;
        bubble.Margin=mine?new Thickness(small?22:36,2,0,small?8:12):new Thickness(0,0,small?22:16,8);
        bubble.SetResourceReference(Border.BorderBrushProperty,mine?"ChatStroke":"Line");
        return bubble;
    }

    static void TurnLayout(Window host,StackPanel group,Border item,DockPanel head,bool initiated,string key)
    {
        if(head.Children[0] is not WrapPanel commands || head.Children[1] is not TextBlock stamp) return;
        var reply=group.Children[initiated?1:2] as TextBlock;
        if(reply==null) return;
        group.Children.Remove(reply);
        group.Children.Remove(head);
        head.Children.Clear();
        int at=0;
        if(!initiated && group.Children[0] is TextBlock q && q.Text.StartsWith("你　"))
        {
            group.Children.Remove(q);
            q.Text=q.Text[2..];
            q.Margin=new Thickness();
            q.LineHeight=23;
            q.FontWeight=FontWeights.Normal;
            q.SetResourceReference(TextBlock.ForegroundProperty,"Ink");
            Name(q,"你："+q.Text,"chat.question."+key);
            group.Children.Insert(at++,ChatBubble(q,true));
        }
        string petName=PetName(host);
        var label=Text(petName,13,"Mint",true);
        label.TextTrimming=TextTrimming.CharacterEllipsis;
        label.TextWrapping=TextWrapping.NoWrap;
        label.MaxWidth=104;
        var top=new DockPanel { Margin=new Thickness(0,0,0,5) };
        top.Children.Add(PetFace(host,28));
        top.Children.Add(label);
        stamp.Margin=new Thickness(10,0,0,0);
        stamp.LineHeight=18;
        stamp.TextWrapping=TextWrapping.Wrap;
        if(initiated) stamp.Text="主动消息  ·  "+stamp.Text;
        top.Children.Add(stamp);
        group.Children.Insert(at++,top);
        reply.Margin=new Thickness();
        var bubble=ChatBubble(reply,false);
        if(reply.Tag is string markup && (ReplyText.Parts(markup).Any(x=>x.Kind!="text") || ReplyText.InlineFormat().IsMatch(markup)))
            bubble.Child=FormattedReply(markup,key,false);
        group.Children.Insert(at++,bubble);
        var voice=Sunrise.Option<object>(host,"Voice");
        if(voice.GetType().GetProperty("Mode")?.GetValue(voice)?.ToString()=="Off")
            foreach(var read in commands.Children.OfType<Button>().Where(b=>!b.IsEnabled && b.Content is "朗读" or "重播"))
                read.Visibility=Visibility.Collapsed;
        var extras=commands.Children.OfType<Button>().Where(b=>b.Content is "编辑" or "删除").ToArray();
        foreach(Button action in commands.Children.OfType<Button>())
        {
            action.Style=Chrome.Get("HarborButton");
            action.MinHeight=27;
            action.Margin=new Thickness(0,0,5,4);
            action.Padding=new Thickness(9,4,9,4);
            action.FontSize=12;
            Secondary(action);
        }
        if(extras.Length>0)
        {
            foreach(var other in extras) other.Visibility=Visibility.Collapsed;
            bool expanded=false;
            Button? toggle=null;
            toggle=ChatButton("更多","chat.more."+key,()=>
            {
                expanded=!expanded;
                foreach(var other in extras) other.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
                toggle!.Content=expanded?"收起":"更多";
                AutomationProperties.SetItemStatus(toggle,expanded?"已展开":"已收起");
            });
            toggle.ToolTip="编辑或删除这条对话";
            toggle.Padding=new Thickness(9,4,9,4);
            toggle.MinHeight=27;
            Secondary(toggle);
            commands.Children.Add(toggle);
        }
        commands.Margin=new Thickness(0);
        group.Children.Insert(at,commands);
        item.Background=Brushes.Transparent;
        item.Padding=new Thickness(0,0,0,4);
        item.BorderThickness=new Thickness(0);
        item.Margin=new Thickness(0,0,0,12);
    }

    static void ChatTools(Window host,Companion pet,WrapPanel toolbar,TextBox input,bool quiet)
    {
        var avatar=AvatarOf(host);
        var desk=ChatButton("桌边聊","chat.desk",()=>
        {
            if(!avatar.IsVisible)
            {
                StudioCall(host,"Notice","桌宠已隐藏，请在托盘菜单中显示桌宠。",true);
                return;
            }
            OpenDeskChat(PanelRoute(avatar) ?? (tab=>Navigate(host,tab)),5,avatar);
        });
        desk.ToolTip="点桌宠气泡，或在桌宠、托盘图标上按中键。两边共用草稿和记录。";
        desk.IsEnabled=!quiet;
        var header = (DockPanel)((Border)host.FindName("Wallet")).Parent;
        var tools = new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,9,0) };
        Name(tools,"和桌宠互动","chat.pet.tools");
        DockPanel.SetDock(tools,Dock.Right);
        header.Children.Insert(Math.Max(0,header.Children.Count-1),tools);
        desk.Margin=new Thickness(0,0,5,0);
        tools.Children.Add(desk);
        if(!quiet && pet.Game==null)
        {
            var pat=ChatButton("摸摸","chat.pat",()=>Touch(host));
            pat.ToolTip="摸摸桌宠，和在桌面上轻点一样";
            pat.Margin=new Thickness();
            tools.Children.Add(pat);
        }
        var settings=Sunrise.Option<ChatOptions>(host,"Chat");
        string title=PetName(host);
        Chrome.SetWatermark(input,settings.Provider==Backend.Offline?"查课程、物品或收支…":"给"+title+"发消息…");
        if(host.FindName("PageHint") is TextBlock hint)
        {
            var source=settings.Provider==Backend.Offline?"本地手记":settings.Provider==Backend.Ollama?"本机模型":"云端模型";
            var model=hint.Text.Split("  /  ")[0];
            hint.Text=title+"  ·  "+source+(source==model?"":"  /  "+model);
            if(Sunrise.Read<bool>(host,"demo")) hint.Text+="  /  体验档";
        }
        input.Padding=new Thickness(11,8,11,8);
        input.MinHeight=43;
        input.FontSize=15;
        input.SetResourceReference(Control.BorderBrushProperty,"TideEdge");
        if(input.Parent is DockPanel editor)
        {
            if(FindAction(editor,"发送") is { } send)
            {
                void UpdateSend()=>send.IsEnabled=!PhotoBusy(host) && (!string.IsNullOrWhiteSpace(input.Text) || Gallery(host).Pending != null);
                input.TextChanged+=(_,_)=>UpdateSend();
                UpdateSend();
                send.MinHeight=42;
                send.Padding=new Thickness(15,7,15,7);
                Primary(send);
            }
            editor.Margin=new Thickness(0,3,0,0);
        }
        foreach(var action in toolbar.Children.OfType<Button>())
        {
            if(action.Tag is "here") continue;
            if(action.BorderThickness==new Thickness() || action.Background==Brushes.Transparent) Secondary(action);
        }
    }
}
