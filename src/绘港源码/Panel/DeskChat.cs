using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Tides;
using Forms=System.Windows.Forms;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    // 房间灯具只跟随默认外形；外部帧接管画面时同步收起。
    public static void SyncDeskLamp(FrameworkElement lamp, Visibility requested, FrameworkElement fallback)
    {
        if (requested != Visibility.Visible)
        {
            lamp.Visibility = requested;
            return;
        }
        if (!System.Windows.Data.BindingOperations.IsDataBound(lamp, UIElement.VisibilityProperty))
            lamp.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding(nameof(UIElement.Visibility))
            {
                Source = fallback,
                Mode = System.Windows.Data.BindingMode.OneWay
            });
    }

    sealed class DeskLink
    {
        public Window? Studio;
        public DeskThread? Thread;
        public Window? Popup;
        public string? Profile;
        public bool Requesting;
        public StatusStrip? Strip;
    }

    static readonly ConditionalWeakTable<Window,DeskLink> desktop=new();
    static Window AvatarOf(Window host)=>Sunrise.Read<Window>(host,"avatar");
    static object? StudioCall(Window host,string method,params object?[] args)=>
        host.GetType().GetMethod(method,Instance)!.Invoke(host,args);
    static void WriteField(Window host,string field,object? value)=>host.GetType().GetField(field,Instance)!.SetValue(host,value);
    static bool Quiet(Window host)=>Sunrise.Read<bool>(host,"privateMode") || Sunrise.Read<bool>(host,"locked") || Sunrise.Read<bool>(host,"disposed");
    static Action<int>? PanelRoute(Window avatar)=>Sunrise.Read<Action<int>?>(avatar,"ShowPanel");

    public static void BindStudio(Window host)
    {
        var avatar=AvatarOf(host);
        BadgeIcon(host);
        var link=desktop.GetOrCreateValue(avatar);
        link.Studio=host;
        host.Closed+=(_,_)=>
        {
            if(link.Studio!=host) return;
            link.Popup?.Close();
            link.Studio=null;
        };
        SetPetName(host);
        NameSwitcher(host);
    }

    public static void BindAvatar(Window avatar,string? profile)
    {
        BadgeIcon(avatar);
        var link=desktop.GetOrCreateValue(avatar);
        link.Profile=profile;
        var model=Sunrise.Read<Companion>(avatar,"pet");
        BindFeedback(avatar,model,link);
        if(avatar.FindName("Bubble") is FrameworkElement bubble) bubble.ToolTip="点气泡，接着聊";
        avatar.PreviewMouseDown+=(_,e)=>
        {
            if(e.ChangedButton!=MouseButton.Middle || !avatar.IsVisible || Sunrise.Option<bool>(avatar,"MouseThrough")) return;
            if(PanelRoute(avatar) is not { } show) return;
            e.Handled=true;
            OpenDeskChat(show,5,avatar);
        };
        avatar.ContextMenuOpening+=(_,_)=>RefreshDeskMenu(avatar,model);
        avatar.IsVisibleChanged+=(_,_)=>{ if(!avatar.IsVisible) link.Popup?.Close(); };
        avatar.Closed+=(_,_)=>link.Popup?.Close();
        PrepareWardrobe(avatar,profile);
    }

    internal static void RefreshDeskMenu(Window avatar,Companion model)
    {
        if(avatar.ContextMenu is not { } menu) return;
        var previous=menu.Items.OfType<MenuItem>().FirstOrDefault(x=>AutomationProperties.GetAutomationId(x)=="pet.resume");
        if(previous!=null) menu.Items.Remove(previous);
        if(model.Current is not {Paused:true} run || !CanContinue(run) || !model.Modules.Life) return;
        var item=new MenuItem { Header="继续 · "+run.Plan.Label };
        Name(item,"继续"+run.Plan.Label,"pet.resume");
        if(!SystemParameters.HighContrast) item.Style=Chrome.Get("FlyoutItem");
        item.Click+=(_,_)=>
        {
            if(model.Current is not {Paused:true} current || current.Key!=run.Key || !model.Modules.Life) return;
            try { model.Resume(); }
            catch(Exception ex) { DesktopError(avatar,ex.GetBaseException().Message); }
        };
        menu.Items.Insert(Math.Min(2,menu.Items.Count),item);
    }

    public static string WelcomeCaption(Window avatar)
    {
        var model=Sunrise.Read<Companion>(avatar,"pet");
        bool through=Sunrise.Option<bool>(avatar,"MouseThrough");
        if(model.Current is not { } run) return through?"在托盘图标上按鼠标中键，直接聊。":"鼠标中键点桌宠，打开聊天。";
        if(!run.Paused) return "继续"+run.Plan.Label+"，从上次停下的地方计时。";
        if(CanContinue(run) && model.Modules.Life) return run.Plan.Label+(through?"已暂停。右键托盘图标可继续。":"已暂停。右键选择「继续」。");
        return model.Game!=null?"上次的进度还在，去游艺室继续吧。":"活动已暂停，在「今天」点「继续」。";
    }

    public static string SpokenCaption(string line)
    {
        var body=new StringBuilder();
        int at=0;
        foreach(var (index,length,width) in ReplyText.StageRanges(line))
        {
            string aside=line[(index+width)..(index+length-width)].Trim();
            body.Append(line,at,index-at);
            body.Append(aside.StartsWith('（') && aside.EndsWith('）')?aside:"（"+aside+"）");
            at=index+length;
        }
        return at==0?line:body.Append(line,at,line.Length-at).ToString();
    }

    static void Say(Window avatar,string text)=>avatar.GetType().GetMethod("Speak")!.Invoke(avatar,[text]);

    static void Touch(Window host)
    {
        var avatar=AvatarOf(host);
        var companion=Sunrise.Read<Companion>(avatar,"pet");
        if(Quiet(host) || companion.Game!=null) return;
        if(companion.Trip!=null) { DesktopStatus(avatar,companion.Trip.Name+(companion.Trip.Recalled?" · 在回家的路上":" · 旅行中"));return; }
        try
        {
            int initial=companion.State.Mood;
            companion.Pat();
            var animator=avatar.GetType().GetProperty("Animator")!.GetValue(avatar)!;
            animator.GetType().GetMethod("PreviewCue")!.Invoke(animator,["pat"]);
            string message=companion.State.Mood>initial?"嗯，舒服多了。":"我在呢。";
            if(avatar.IsVisible) Say(avatar,message);
            else StudioCall(host,"Notice",message,false);
        }
        catch(Exception ex) { StudioCall(host,"Notice",ex.GetBaseException().Message,true); }
    }

    internal static Window? TrayAvatar()
    {
        var avatar=System.Windows.Application.Current?.MainWindow;
        return avatar!=null && desktop.TryGetValue(avatar,out _) && !avatar.Dispatcher.HasShutdownStarted?avatar:null;
    }

    internal static bool CanResumeHere(Window? avatar)
    {
        if(avatar==null) return false;
        var model=Sunrise.Read<Companion>(avatar,"pet");
        return model.Modules.Life && model.Current is {Paused:true} run && CanContinue(run);
    }

    internal static void ResumeHere(Window? avatar)
    {
        if(avatar==null || !CanResumeHere(avatar)) return;
        try { Sunrise.Read<Companion>(avatar,"pet").Resume(); }
        catch(Exception ex) { DesktopError(avatar,ex.GetBaseException().Message); }
    }

    internal static void TrayChat(Window? avatar)
    {
        if(avatar==null || PanelRoute(avatar) is not { } show) return;
        avatar.Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(()=>
        {
            if(TrayAvatar()!=avatar || Sunrise.Read<bool>(avatar,"closed")) return;
            if(!avatar.IsVisible) avatar.Show();
            OpenDeskChat(show,5,avatar);
        }));
    }

    public static void BindTray(Forms.NotifyIcon tray,Window avatar)
    {
        tray.MouseClick+=(_,e)=>{if(e.Button==Forms.MouseButtons.Middle) TrayChat(avatar);};
    }

    public static void HideDeskChat(Window host,bool value)
    {
        if(value && desktop.TryGetValue(AvatarOf(host),out var link)) link.Popup?.Close();
    }

    public static Window QuestionOwner(Window host,string title)
    {
        if(title is "本轮读取授权" && desktop.TryGetValue(AvatarOf(host),out var link) && link.Requesting && link.Popup is { IsVisible:true } popup) return popup;
        return host;
    }

    public static void DeskReply(Window host,Turn turn)
    {
        if(!Quiet(host) && desktop.TryGetValue(AvatarOf(host),out var link)) link.Thread?.Refresh(true);
    }

    // 复用本次运行的 Studio 和生命周期回调。只创建对话控制器，不显示主面板。
    static Window? ConnectStudio(Window avatar,DeskLink link)
    {
        if(link.Studio!=null) return link.Studio;
        var app=System.Windows.Application.Current;
        if(app?.MainWindow!=avatar || app.Dispatcher.HasShutdownStarted) return null;
        var type=avatar.GetType().Assembly.GetType("PetNest.Desktop.App")!;
        var field=type.GetField("studio",Instance);
        if(field==null || !type.IsInstanceOfType(app)) return null;
        if(field.GetValue(app) is Window active) return link.Studio=active;
        if(type.GetMethod("NewStudio",Instance)!.Invoke(app,null) is not Window created) return null;
        field.SetValue(app,created);
        return link.Studio=created;
    }

    public static void OpenDeskChat(Action<int> open,int tab,Window avatar)
    {
        var link=desktop.GetOrCreateValue(avatar);
        if(avatar.Dispatcher.HasShutdownStarted) return;
        if(!avatar.IsVisible) {open(tab);return;}
        try
        {
            if(ConnectStudio(avatar,link) is not { } host) { open(tab); return; }
            if(Quiet(host)) return;
            if(link.Popup is { IsVisible:true } previous)
            {
                previous.Activate();
                link.Thread?.Focus();
                return;
            }
            var popup=new Window
            {
                Title=PetName(host)+" · 桌边聊天",WindowStyle=WindowStyle.None,AllowsTransparency=true,
                ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,
                Width=352,Height=432,Owner=avatar,Topmost=avatar.Topmost,WindowStartupLocation=WindowStartupLocation.Manual,
                UseLayoutRounding=true,SnapsToDevicePixels=true,FontFamily=host.FontFamily
            };
            var thread=new DeskThread(host,()=>{popup.Close();open(tab);},popup.Close);
            link.Thread=thread;
            link.Popup=popup;
            popup.Content=thread.View;
            var watch=new DispatcherTimer(DispatcherPriority.Background,avatar.Dispatcher) { Interval=TimeSpan.FromMilliseconds(350) };
            void Position(object? sender,EventArgs args)
            {
                if(!avatar.IsVisible || Quiet(host)) { popup.Close();return; }
                var work=System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(avatar).Handle).WorkingArea;
                var a=avatar.PointFromScreen(new Point(work.Left,work.Top));
                var b=avatar.PointFromScreen(new Point(work.Right,work.Bottom));
                var frame=PlaceBeside(new Rect(avatar.Left,avatar.Top,avatar.ActualWidth,avatar.ActualHeight),
                    new Rect(avatar.Left+a.X,avatar.Top+a.Y,b.X-a.X,b.Y-a.Y));
                popup.Width=frame.Width;
                popup.Height=frame.Height;
                popup.Left=frame.Left;
                popup.Top=frame.Top;
                popup.Topmost=avatar.Topmost;
            }
            void Follow(object? sender,EventArgs args)
            {
                try { Position(sender,args); if(link.Popup==popup) thread.Refresh(false); }
                catch(Exception) { if(link.Popup==popup) popup.Close(); }
            }
            popup.Closed+=(_,_)=>
            {
                watch.Stop();
                avatar.LocationChanged-=Position;
                if(link.Popup==popup) { link.Thread=null;link.Popup=null; }
                thread.Detach();
            };
            popup.PreviewKeyDown+=(_,e)=>
            {
                if(e.Key==Key.Escape) { e.Handled=true;popup.Close(); }
                else if(e.Key==Key.M && Keyboard.Modifiers==ModifierKeys.Control) {e.Handled=true;StudioCall(host,"StopSpeech");}
            };
            watch.Tick+=Follow;
            avatar.LocationChanged+=Position;
            Position(null,EventArgs.Empty);
            popup.Show();
            thread.Focus();
            watch.Start();
        }
        catch(Exception)
        {
            link.Popup?.Close();
            open(tab);
        }
    }

    internal static Rect PlaceBeside(Rect anchor,Rect area)
    {
        double w=Math.Min(352,area.Width),h=Math.Min(432,area.Height);
        double x=anchor.Right+6;
        if(x+w>area.Right-4 && (anchor.Left-area.Left>=w+6 || anchor.Left-area.Left>area.Right-anchor.Right)) x=anchor.Left-w-6;
        return new Rect(Math.Clamp(x,area.Left,area.Right-w),Math.Clamp(anchor.Bottom-h,area.Top,area.Bottom-h),w,h);
    }

    // 轻窗不保有独立历史或草稿；模型、权限、语音和记忆均走原有提交链。
    internal sealed class DeskThread
    {
        readonly Window host;
        readonly DeskLink link;
        readonly DialogSession session;
        readonly TextBox input;
        readonly Button send,read,pat,paste,speech;
        readonly StackPanel photoLine = new();
        Attachment? shownPhoto;
        readonly TextBlock status,identity;
        readonly StackPanel lines=new();
        readonly ScrollViewer history;
        Turn? newest;
        string route="",pending="",observedDraft="";
        bool detached,syncing,wasBusy,wasPreparingPhoto,synthesizing;
        public Border View {get;}
        public void Detach()=>detached=true;
        public void Focus()=>input.Focus();

        public DeskThread(Window host,Action expand,Action close)
        {
            this.host=host;
            link=desktop.GetOrCreateValue(AvatarOf(host));
            session=Sunrise.Read<DialogSession>(host,"session");
            var frame=new DockPanel();
            var top=new DockPanel { Margin=new Thickness(0,0,0,8) };
            var wide=ChatButton("完整对话","desk.expand",expand);
            var hide=ChatButton("收起","desk.close",close);
            hide.ToolTip="Esc 收起，保留草稿";
            var tools=Flow(speech=SpeechSwitch(host,false,true),wide,hide);
            DockPanel.SetDock(tools,Dock.Right);
            top.Children.Add(tools);
            top.Children.Add(PetFace(host,34));
            identity=Text(PetName(host),16,"Ink",true);
            identity.TextTrimming=TextTrimming.CharacterEllipsis;
            identity.TextWrapping=TextWrapping.NoWrap;
            Name(identity,identity.Text,"desk.name");
            top.Children.Add(identity);
            DockPanel.SetDock(top,Dock.Top);
            frame.Children.Add(top);
            input=Chrome.EditBox(new TextBox
            {
                FontSize=14,AcceptsReturn=true,MaxLength=8000,TextWrapping=TextWrapping.Wrap,MinHeight=40,
                MaxHeight=88,Padding=new Thickness(8,7,8,7),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                ToolTip="回车发送，Shift + 回车换行"
            });
            Name(input,"桌边消息","desk.input");
            input.TextChanged+=(_,_)=>ChangeDraft();
            input.PreviewKeyDown+=(_,e)=>
            {
                if(e.Key!=Key.Enter || Keyboard.Modifiers!=ModifierKeys.None) return;
                e.Handled=true;
                if(!session.Busy && send!.IsEnabled) Send();
            };
            send=ChatButton("发送","desk.send",Send);
            send.Margin=new Thickness(6,0,0,0);
            send.MinHeight=40;
            send.VerticalAlignment=VerticalAlignment.Bottom;
            Primary(send);
            var editor=new DockPanel { Margin=new Thickness(0,7,0,0) };
            DockPanel.SetDock(send,Dock.Right);
            editor.Children.Add(send);
            editor.Children.Add(input);
            read=ChatButton("朗读","desk.read",ReadLast);
            pat=ChatButton("摸摸","desk.pat",()=>Touch(host));
            var line=new DockPanel { Margin=new Thickness(0,6,0,0) };
            var port = new PhotoInput(host,input,()=>!detached,State,()=>Refresh(true),()=>route);
            paste=ChatButton("粘贴图片","desk.paste",()=>port.FromClipboard(true));
            paste.ToolTip="Ctrl + V 粘贴图片，也可以拖入图片文件";
            var actions=Flow(paste,pat,read);
            DockPanel.SetDock(actions,Dock.Right);
            line.Children.Add(actions);
            status=Text("",12);
            status.MaxHeight=57;
            status.TextTrimming=TextTrimming.CharacterEllipsis;
            Name(status,"桌边聊天状态","desk.status");
            line.Children.Add(status);
            var bottom=Stack(photoLine,line,editor);
            DockPanel.SetDock(bottom,Dock.Bottom);
            frame.Children.Add(bottom);
            history=new ScrollViewer { Content=lines,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
            if(!SystemParameters.HighContrast) history.Resources[typeof(ScrollBar)]=Chrome.Get("ReadingScroll");
            frame.Children.Add(history);
            View=Paper(frame,13);
            View.CornerRadius=new CornerRadius(19);
            View.Margin=new Thickness(1);
            View.SetResourceReference(Border.BorderBrushProperty,"TideEdge");
            Name(View,"桌边聊天","desk.thread");
            Refresh(true);
        }

        void ShowPhoto()
        {
            photoLine.Children.Clear();
            shownPhoto = Gallery(host).Pending;
            if (shownPhoto is not { } photo) return;
            var preview = new Image { Source = Thumbnail(host,photo), Width=56, Height=44, Stretch=Stretch.Uniform, Margin=new Thickness(0,0,8,0) };
            var remove = ChatButton("移除","desk.remove",()=>
            {
                if (detached || Quiet(host) || session.Busy || PhotoBusy(host) || !ReferenceEquals(Gallery(host).Pending,photo)) return;
                Gallery(host).Forget(photo);
                StudioCall(host,"ScheduleExpiry");
                if (ChatSelected(host)) StudioCall(host,"Render",true);
                Refresh(true);
                Focus();
            });
            remove.Margin=new Thickness();
            remove.Visibility = session.Busy || PhotoBusy(host) ? Visibility.Collapsed : Visibility.Visible;
            var dock = new DockPanel();
            DockPanel.SetDock(remove,Dock.Right);
            dock.Children.Add(remove);
            dock.Children.Add(preview);
            var name = Text(session.Busy ? "本轮附图" : photo.Earlier ? "旧图待发" : "图片待发",13,"Ink",true);
            Name(name,name.Text,"desk.photo");
            dock.Children.Add(Stack(name,Text(photo.Label,12)));
            var frame = Paper(dock,7,"Frost");
            frame.Margin = new Thickness(0,3,0,0);
            photoLine.Children.Add(frame);
        }
        ChatOptions Options=>Sunrise.Option<ChatOptions>(host,"Chat");
        bool BusyVoice(string property)
        {
            var voice=Sunrise.Read<object>(host,"voice");
            return voice.GetType().GetProperty(property)?.GetValue(voice) is true;
        }
        void State(string text,bool error=false)
        {
            status.Text=text;
            status.ToolTip=text;
            status.SetResourceReference(TextBlock.ForegroundProperty,error?"Amber":"Hint");
        }
        void ChangeDraft()
        {
            if(detached || syncing || Quiet(host)) return;
            if(Options.Route!=route || observedDraft!=Sunrise.Read<string>(host,"draft"))
            {
                Refresh(false);
                State("草稿刚有改动，请核对。",true);
                return;
            }
            observedDraft=input.Text;
            if(Sunrise.Read<TextBox?>(host,"editor") is { } full)
            {
                full.Text=input.Text;
                full.CaretIndex=full.Text.Length;
            }
            else
            {
                WriteField(host,"draft",input.Text);
                WriteField(host,"modifiedDraft",true);
                WriteField(host,"draftPosition",null);
                if(Sunrise.Read<string>(host,"waiting").Length>0) WriteField(host,"editedAfterSend",true);
                if(session.Automatic) StudioCall(host,"StopDialog");
            }
            UpdateActions();
        }
        void UpdateActions()
        {
            send.Content=session.Busy?"取消":"发送";
            send.IsEnabled=session.Busy || (!PhotoBusy(host) && (!string.IsNullOrWhiteSpace(input.Text) || shownPhoto!=null) && !link.Requesting);
            paste.Visibility=Options.Provider==Backend.Offline ? Visibility.Collapsed:Visibility.Visible;
            paste.IsEnabled=!session.Busy && !PhotoBusy(host) && !link.Requesting;
            var voice=Sunrise.Option<object>(host,"Voice");
            bool reading=BusyVoice("Playing") || BusyVoice("Preparing");
            read.Content=reading?"停播":"朗读";
            read.Visibility=reading || (newest!=null && voice.GetType().GetProperty("Mode")?.GetValue(voice)?.ToString()!="Off") ? Visibility.Visible:Visibility.Collapsed;
            read.IsEnabled=reading || (!session.Busy && newest!=null);
            pat.Visibility=Sunrise.Read<Companion>(host,"pet").Game==null?Visibility.Visible:Visibility.Collapsed;
        }
        Border? preview;
        public void Preview(string body)
        {
            if(detached || Quiet(host)) return;
            if(body.Length==0)
            {
                if(preview!=null) lines.Children.Remove(preview);
                preview=null;
                return;
            }
            bool follow=history.ScrollableHeight-history.VerticalOffset<34;
            if(preview==null)
            {
                preview=ChatBubble(Text("",14,"Ink"),false,true);
                lines.Children.Add(preview);
            }
            preview.Child=FormattedReply(body,"desktop.stream",true,true);
            if(follow) history.ScrollToEnd();
        }
        void Paint()
        {
            preview=null;
            lines.Children.Clear();
            var turns=Sunrise.Read<Companion>(host,"pet").Dialog.Turns(route,4);
            newest=turns.LastOrDefault();
            if(newest==null && pending.Length==0)
            {
                var prompt=Options.Provider==Backend.Offline?"现在心情怎么样？":"今天有什么想和我聊的？";
                var ask=ChatButton(prompt,"desk.prompt",()=>
                {
                    if(input.Text.Length>0 || session.Busy || detached) return;
                    input.Text=prompt;
                    input.CaretIndex=input.Text.Length;
                    Focus();
                });
                ask.ToolTip="填入问题，确认后再发";
                var blank=Stack(new Motif("mail",52) {Width=52,Height=52,HorizontalAlignment=HorizontalAlignment.Center},
                    Text(Options.Provider==Backend.Offline?"查一查今天的手记":"从这里开始聊",15,"Ink",true,8,8),ask);
                blank.Margin=new Thickness(0,28,0,12);
                blank.HorizontalAlignment=HorizontalAlignment.Center;
                if(Options.Provider==Backend.Offline && !Options.CanRead) { ask.Visibility=Visibility.Collapsed;blank.Children.Add(Text("到完整对话开启手记读取。")); }
                lines.Children.Add(blank);
            }
            foreach(var row in turns)
            {
                if(!row.Automatic) lines.Children.Add(ChatBubble(Text(row.Question,14,"Ink"),true,true));
                var bubble=ChatBubble(Text("",14,"Ink"),false,true);
                bubble.Child=FormattedReply(row.Body,"desk."+row.Id,true);
                lines.Children.Add(bubble);
            }
            if(pending.Length>0) lines.Children.Add(ChatBubble(Text(pending,14,"Ink"),true,true));
            if(session.Busy) Preview(Contact(host).Draft);
            history.ScrollToEnd();
        }
        public void Refresh(bool force)
        {
            if(detached || Quiet(host)) return;
            string current=Options.Route;
            string draft=Sunrise.Read<string>(host,"draft"),waiting=Sunrise.Read<string>(host,"waiting");
            bool redraw=force || current!=route || pending!=waiting || wasBusy!=session.Busy || wasPreparingPhoto!=PhotoBusy(host) || !ReferenceEquals(shownPhoto,Gallery(host).Pending);
            wasPreparingPhoto=PhotoBusy(host);
            route=current;
            pending=waiting;
            wasBusy=session.Busy;
            if(input.Text!=draft)
            {
                syncing=true;
                input.Text=draft;
                input.CaretIndex=draft.Length;
                syncing=false;
            }
            observedDraft=draft;
            bool preparing=BusyVoice("Preparing");
            if(!redraw && session.Busy && preparing!=synthesizing) State(preparing?"准备朗读…":"正在回复…");
            synthesizing=preparing;
            if(redraw)
            {
                SyncSwitch(host,speech,false,true);
                identity.Text=PetName(host);
                Chrome.SetWatermark(input,Options.Provider==Backend.Offline?"问问今天的手记…":"给"+identity.Text+"发消息…");
                Paint();
                ShowPhoto();
                if (shownPhoto!=null) Chrome.SetWatermark(input,"可以补充问题，也可以直接发图");
                State(PhotoBusy(host)?"正在准备图片…":session.Busy?
                    (BusyVoice("Preparing")?"准备朗读…":"正在回复…"):Options.Provider==Backend.Offline?"本地手记":Options.Model);
            }
            UpdateActions();
        }
        async void ReadLast()
        {
            try
            {
                if(detached || Quiet(host)) return;
                if(BusyVoice("Playing") || BusyVoice("Preparing")) { StudioCall(host,"StopSpeech");State("已停播");return; }
                if(newest is not { } turn || session.Busy || turn.Route!=Options.Route) return;
                var voice=Sunrise.Read<object>(host,"voice");
                if(voice.GetType().GetMethod("PlayableTurn")!.Invoke(voice,[turn]) is true) StudioCall(host,"Replay",turn);
                else await (Task)StudioCall(host,"ReadPublished",turn,true)!;
                if(!detached) State(((TextBlock)host.FindName("Tip")).Text);
            }
            catch(Exception ex) { State(ex.GetBaseException().Message,true); }
        }
        async void Send()
        {
            if(detached || Quiet(host)) return;
            try
            {
                if(session.Busy)
                {
                    StudioCall(host,"StopDialog");
                    if(((ListBox)host.FindName("Nav")).SelectedIndex==5) RenderSettings(host);
                    Refresh(true);
                    State("已取消，保留草稿。");
                    return;
                }
                if(link.Requesting || PhotoBusy(host) || string.IsNullOrWhiteSpace(input.Text) && shownPhoto==null) return;
                if(!ReferenceEquals(shownPhoto,Gallery(host).Pending)) {Refresh(true);State("待发图片已变更，请核对。",true);return;}
                if(route!=Options.Route || input.Text!=Sunrise.Read<string>(host,"draft")) {Refresh(true);State("草稿已更新，请核对。",true);return;}
                link.Requesting=true;
                var task=(Task)StudioCall(host,"Submit",input.Text)!;
                Refresh(true);
                await task;
                if(detached || Quiet(host)) return;
                Refresh(true);
                var tip=(TextBlock)host.FindName("Tip");
                if(tip.Text.Length>0 && !tip.Text.StartsWith("已回复")) State(tip.Text,input.Text.Length>0);
                if(input.IsVisible) Focus();
            }
            catch(Exception ex) { State(ex.GetBaseException().Message,true); }
            finally
            {
                link.Requesting=false;
                if(!detached && !Quiet(host)) UpdateActions();
            }
        }
    }
}
