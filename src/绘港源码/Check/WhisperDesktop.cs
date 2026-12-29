using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Infrastructure;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktopW(string name,IntPtr device,IntPtr mode,int flags,int access,IntPtr security);
    [DllImport("user32.dll")]
    static extern IntPtr GetThreadDesktop(uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool GetUserObjectInformationW(IntPtr handle,int index,StringBuilder name,int len,out int actual);
    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")]
    static extern bool CloseDesktop(IntPtr desk);

    sealed class DelayedReply:IModelGateway
    {
        public bool HasCloudKey=>false;
        public TaskCompletionSource<Completion> Source=new();
        public int Calls;
        public Task<string[]> LocalModels(CancellationToken token)=>Task.FromResult(Array.Empty<string>());
        public Task<ModelFeatures> Inspect(ChatOptions options,CancellationToken token)=>Task.FromResult(Caps);
        public Task<Completion> Complete(CompletionRequest request,CancellationToken token)
        {
            Calls++;
            return Source.Task.WaitAsync(token);
        }
    }

    static App PreviewApplication()
    {
        var dispatcher=Dispatcher.CurrentDispatcher;
        using var gate=dispatcher.DisableProcessing();
        var posted=new List<DispatcherOperation>();
        void Capture(object sender,DispatcherHookEventArgs e)=>posted.Add(e.Operation);
        dispatcher.Hooks.OperationPosted+=Capture;
        var app=new App {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        dispatcher.Hooks.OperationPosted-=Capture;
        Require(posted.Count!=0 && posted.All(job=>job.Abort()),"startup dispatch was not isolated");
        app.InitializeComponent();
        return app;
    }

    internal static int WhisperNative(string folder)
    {
        CheckPopup(folder);
        using var disk=new Store(Path.Combine(Path.GetFullPath(folder),"isolated.sqlite3"));
        Require(disk.ResumePoint() is {Elapsed:19000,Paused:false},"actual App.OnExit did not save running activity");
        Console.WriteLine("PASS native: private desktop confirmed; no input desktop switch; lazy session; bubble, middle, menu, gesture; enter; draft; lock; privacy; hide; Escape; full panel; HWND popup closed; delayed send, cancel, next draft, failed reply; real OnExit=19000 running");
        return 0;
    }

    static void CheckPopup(string root)
    {
        string folder=Path.GetFullPath(root);
        Directory.CreateDirectory(folder);
        var preview=PreviewApplication();
        var settings=new Settings {Top=false,SkinKey="builtin",GuideDone=true};
        string file=Path.Combine(folder,"isolated.sqlite3");
        using var store=new Store(file);
        var clock=new Clock();
        var model=new Companion(Handbook.Load(),store,clock);
        var pet=new PetWindow(model,settings,null) {ShowInTaskbar=false,ShowActivated=false};
        preview.MainWindow=pet;
        void Set(string key,object value)=>typeof(App).GetField(key,Private)!.SetValue(preview,value);
        Set("demo",true);Set("avatar",pet);Set("pet",model);Set("prefs",settings);Set("profile",folder);Set("store",store);
        Studio? StudioNow()=>typeof(App).GetField("studio",Private)!.GetValue(preview) as Studio;
        int full=0;
        pet.ShowPanel+=page=>
        {
            full++;
            Require(page==5,"wrong tab");
            typeof(App).GetMethod("Open",Private)!.Invoke(preview,[page]);
        };
        static void Pump()=>Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        Window? Floating()=>preview.Windows.OfType<Window>().SingleOrDefault(w=>w.Owner==pet && w.IsVisible);
        void Middle()
        {
            pet.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Middle)
                { RoutedEvent=Mouse.PreviewMouseDownEvent, Source=pet });
            Pump();
        }
        void Menu()
        {
            var item=pet.ContextMenu!.Items.OfType<MenuItem>().Single(i=>i.Header as string=="桌边聊天");
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,item));
            Pump();
        }
        void Bubble()
        {
            var bubble=(Border)pet.FindName("Bubble");
            bubble.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
                { RoutedEvent=UIElement.MouseLeftButtonDownEvent, Source=bubble });
            Pump();
        }
        static void KeyDown(UIElement field,Key key)
        {
            field.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(field)!,Environment.TickCount,key)
                {RoutedEvent=Keyboard.PreviewKeyDownEvent,Source=field});
            Pump();
        }
        TextBox Input()=>All<TextBox>(Floating()!).Single(b=>Id(b)=="desk.input");
        try
        {
            pet.Show();Pump();
            Require(StudioNow()==null && pet.IsVisible,"preview initialized studio early");
            Middle();
            var studio=StudioNow();
            Require(Floating()!=null && full==0 && studio is {IsVisible:false} && new WindowInteropHelper(studio).Handle==IntPtr.Zero,"opened panel instead of pocket; windows="+full);
            var popup=Floating()!;
            Require(new WindowInteropHelper(popup).Handle!=IntPtr.Zero && popup.ShowInTaskbar==false,"popup HWND");
            double originalX=popup.Left;
            pet.Left=pet.Left+20;
            Pump();
            Require(double.IsFinite(popup.Left+originalX) && popup.Owner==pet,"position");
            Menu();
            Require(Floating()==popup && full==0,"duplicate popup");
            var voice=All<Button>(popup).Single(b=>Id(b)=="desk.speech");
            foreach(var active in new[]{true,false})
            {
                voice.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent,voice));
                Pump();
                Require((settings.Voice.Mode!=PetNest.Desktop.SpeechMode.Off)==active && (string)voice.Content==(active?"语音 · 开":"语音 · 关") &&
                    !studio!.IsVisible && Floating()==popup,"floating speech switch: "+voice.Content+" / "+settings.Voice.Mode);
            }
            Console.WriteLine("PASS floating speech switch: off → on → off, no panel, no speech requested.");
            Input().Text="家常饭能补多少饱腹？";
            KeyDown(Input(),Key.Enter);
            Require(store.Turns(settings.Chat.Route).Count==1 && Input().Text=="" && !studio!.IsVisible,"submit");
            Input().Text="接着写";
            KeyDown(Input(),Key.Escape);
            Require(Floating()==null,"escape");
            pet.Speak("**抬头**再见。");
            Require(((TextBlock)pet.FindName("Words")).Text=="（抬头）再见。","visible stage boundaries");
            Bubble();
            Require(Floating()!=null && Input().Text=="接着写" && full==0,"bubble draft handoff");
            studio!.SessionLock(true); Pump();
            Require(Floating()==null,"lock hid no popup");
            studio.SessionLock(false);
            var perform=typeof(PetWindow).GetMethod("Perform",Private)!;
            perform.Invoke(pet,[Enum.Parse(perform.GetParameters()[0].ParameterType,"Chat")]);Pump();
            Require(Floating()!=null && full==0,"gesture");
            var privacy=typeof(Studio).GetMethod("ApplyPrivacy",Private)!;
            privacy.Invoke(studio,null);Pump();
            Require(Floating()==null,"privacy");
            Middle();
            Require(Floating()==null && full==0,"privacy reopened");
            privacy.Invoke(studio,null);
            Menu();
            Require(Floating()!=null,"menu");
            pet.Hide();Pump();
            Require(Floating()==null,"avatar hidden");
            pet.Show();Pump();Middle();
            var expand=All<Button>(Floating()!).Single(b=>Id(b)=="desk.expand");
            expand.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent,expand));Pump();
            Require(Floating()==null && full==1 && studio.IsVisible && ((ListBox)studio.FindName("Nav")).SelectedIndex==5,"panel handoff");
            Require(((TextBox)typeof(Studio).GetField("editor",Private)!.GetValue(studio)!).Text=="接着写","handoff lost draft");
            studio.Hide();
            var next=new DelayedReply();
            var session=new DialogSession(model,next);
            typeof(Studio).GetField("session",Private)!.SetValue(studio,session);
            typeof(Studio).GetMethod("ApplyOptions",Private)!.Invoke(studio,[LocalChat]);
            Middle();
            Button Send()=>All<Button>(Floating()!).Single(b=>Id(b)=="desk.send");
            void WaitFor(Func<bool> ready,string reason)
            {
                long started=Environment.TickCount64;
                do { Pump(); if(ready()) return; } while(Environment.TickCount64-started<2500);
                throw new InvalidOperationException(reason+" | "+((TextBlock)studio.FindName("Tip")).Text);
            }
            Input().Text="只发送一次。";
            KeyDown(Input(),Key.Enter);
            WaitFor(()=>session.Busy && next.Calls==1 && (string)Send().Content=="取消","busy state");
            Input().Text="这是下一条草稿";
            KeyDown(Input(),Key.Enter);
            Require(session.Busy && next.Calls==1,"duplicate enter");
            next.Source.SetResult(new Completion("**抬头**收到。","stop",[]));
            WaitFor(()=>!session.Busy && (string)Send().Content=="发送","completion");
            Require(store.Turns(settings.Chat.Route).Count==1 && Input().Text=="这是下一条草稿" &&
                ((TextBlock)pet.FindName("Words")).Text=="（抬头）收到。","reply/draft collision");
            next.Source=new();
            KeyDown(Input(),Key.Enter);
            WaitFor(()=>session.Busy && next.Calls==2,"cancel setup");
            var stop=Send();
            stop.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent,stop));
            WaitFor(()=>!session.Busy && Input().Text=="这是下一条草稿" && Send().IsEnabled,"cancel draft");
            next.Source=new();
            KeyDown(Input(),Key.Enter);
            WaitFor(()=>session.Busy && next.Calls==3,"failure setup");
            next.Source.SetException(new ChatIssue("模拟请求失败"));
            WaitFor(()=>!session.Busy && Input().Text=="这是下一条草稿" && Send().IsEnabled,"failed request draft");
            Require(store.Turns(settings.Chat.Route).Count==1 && !studio.IsVisible,"failure or cancellation committed a duplicate");
            KeyDown(Input(),Key.Escape);
            CoveNative(studio,model,folder,Pump);
            pet.SetThrough(true);
            using var trayMenu=new OffscreenTray();
            Chrome.Tray(trayMenu);
            foreach(string title in TrayLabels(true))
            {
                if(trayMenu.Items.Count==6) trayMenu.Items.Add(new Forms.ToolStripSeparator());
                trayMenu.Items.Add(title);
            }
            Chrome.ReadyTray(trayMenu);
            trayMenu.Prepare();
            var chat=trayMenu.Items["desk.chat"]!;
            var start=trayMenu.Items["desk.resume"]!;
            Require(chat.Text=="桌边聊天" && !start.Available && pet.Through,"through tray rows");
            Middle();
            Require(Floating()==null,"through pet must not capture");
            chat.PerformClick();
            Pump();
            Require(Floating() is {IsVisible:true} && !studio.IsVisible && pet.Through && full==1,"tray chat changed click-through");
            var pat=All<Button>(Floating()!).Single(b=>Id(b)=="desk.pat");
            pat.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent,pat));Pump();
            Require(pet.Through && pet.IsVisible && ((TextBlock)pet.FindName("Words")).Text is "我在呢。" or "嗯，舒服多了。","through pat");
            KeyDown(Input(),Key.Escape);
            using var tray=new Forms.NotifyIcon();
            HarborPanel.BindTray(tray,pet);
            typeof(Forms.NotifyIcon).GetMethod("OnMouseClick",Private)!.Invoke(tray,[new Forms.MouseEventArgs(Forms.MouseButtons.Middle,1,0,0,0)]);
            Pump();
            Require(Floating()!=null && !tray.Visible && pet.Through,"tray middle click");
            pet.Hide();Pump();trayMenu.Prepare();
            Require(chat.Text=="显示桌宠并聊天" && Floating()==null,"hidden tray chat");
            chat.PerformClick();Pump();
            Require(pet.IsVisible && Floating()!=null && pet.Through && full==1,"hidden tray restore");
            model.Start(model.Book.Courses["garden.1"]);
            model.Pause();
            trayMenu.Prepare();
            Require(start.Available,"paused tray");
            start.PerformClick();
            trayMenu.Prepare();
            Require(model.Current is {Paused:false} && !start.Available,"resume from tray");
            Console.WriteLine("PASS through: tray menu + middle click / restore hidden / pat / resume / original flag retained");
            clock.Skip(TimeSpan.FromSeconds(19));
        }
        finally
        {
            Floating()?.Close();
            StudioNow()?.Exit();
            pet.Close();
            Console.WriteLine("closing isolated application");
            var frame=new DispatcherFrame();
            preview.Exit+=(_,_)=>{Console.WriteLine("isolated exit dispatched");frame.Continue=false;};
            preview.Shutdown();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(()=>frame.Continue=false));
            if(frame.Continue) Dispatcher.PushFrame(frame);
            Console.WriteLine("isolated close drained");
        }
    }
}
