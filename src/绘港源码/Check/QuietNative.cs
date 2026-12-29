using System.IO;
using System.Reflection;
using PetNest.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal static int QuietNative(string path, string mode)
    {
        QuietJournal(path,mode);
        return 0;
    }

    static void QuietJournal(string output, string mode)
    {
        var folder=Directory.CreateDirectory(Path.GetFullPath(output)).FullName;
        var preview=PreviewApplication();
        var settings=new Settings { Top=false, SkinKey="builtin", GuideDone=true, DarkMode=mode.EndsWith("-dark",StringComparison.Ordinal) };
        using var saved=new Store(":memory:");
        var time=new Clock();
        var model=new Companion(Handbook.Load(),saved,time);
        var window=new PetWindow(model,settings,null) {ShowInTaskbar=false,ShowActivated=false};
        preview.MainWindow=window;
        void Set(string key,object value)=>typeof(App).GetField(key,Private)!.SetValue(preview,value);
        Set("demo",true);Set("avatar",window);Set("pet",model);Set("prefs",settings);Set("profile",folder);Set("store",saved);
        var studio=new Studio(model,window,settings,true,()=>{},folder) {ShowInTaskbar=false,ShowActivated=false};
        System.Windows.Input.InputMethod.SetIsInputMethodEnabled(studio,false);
        Set("studio",studio);
        static void Drain()=>Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        string Words()=>((TextBlock)window.FindName("Words")).Text;
        var list=(StackPanel)studio.FindName("ContentList");
        var tip=(TextBlock)studio.FindName("Tip");
        Button WithId(string key)=>All<Button>(list).Single(b=>Id(b)==key);
        void Choose(Button button)
        {
            Require(button.IsEnabled && button.IsVisible && button.ActualWidth>=10,"unavailable: "+Caption(button));
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,button));
            Drain();
        }
        void Pic(Window view,string tag)=>CaptureClient(view,Path.Combine(folder,tag+".png"));
        try
        {
            window.Show(); Drain();
            model.Start(model.Book.Jobs["runner"]);
            model.SkipPreview(TimeSpan.FromMilliseconds(model.Current!.Plan.Duration+1000));
            Require(model.Current==null && model.Unread>0,"missing journal");
            studio.Show();
            HarborPanel.Navigate(studio,4); Drain();
            Choose(WithId("journal.unread"));
            int before=model.Unread;
            var action=All<Button>(list).Single(b=>Caption(b).Contains("已读"));
            Pic(studio,"unread");
            const string chat="海风正好，去走走吗？";
            window.DismissBubble();
            window.Speak(chat);
            var voice=(SpeechTrack)Activator.CreateInstance(typeof(SpeechTrack),Private,null,[60000,new byte[3000]],null)!;
            window.SetSpeech(voice);
            bool OwnsLine()=>ReferenceEquals(typeof(PetWindow).GetField("line",Private)!.GetValue(window),voice) &&
                (bool)typeof(PetWindow).GetField("belongsToSpeech",Private)!.GetValue(window)!;
            Require(OwnsLine(),"speech fixture");
            Choose(action);
            Console.WriteLine($"journal {Caption(action)} unread={before}->{model.Unread} bubble={Words()} speech={OwnsLine()} tip={tip.Text}");
            Pic(window,"bubble");
            Pic(studio,"read");
            Require(model.Unread==0 && model.Browse("recent",long.MaxValue).Rows.Count>=before,"journal was lost");
            if(mode!="quiet-compare") Require(Words()==chat && OwnsLine() && Caption(WithId("journal.unread")).Contains("0") && All<Button>(list).Any(b=>Id(b)=="notes.history"),"read left stale view or replaced chat");
            model.StartFocus();
            Console.WriteLine($"focus running={model.FocusTimer!=null} bubble={Words()}");
            Pic(window,"timer");
            if(mode!="quiet-compare") Require(Words()==chat,"timer replaced chat");
            void Page(int index,string? key=null,string? value=null)
            {
                HarborPanel.Navigate(studio,index);
                if (key!=null)
                {
                    typeof(Studio).GetField(key,Private)!.SetValue(studio,value);
                    typeof(Studio).GetMethod("Render",Private)!.Invoke(studio,[false]);
                }
                Drain();
            }
            TextBox[] Inputs()=>All<TextBox>(list).Where(b=>b.IsVisible && !b.IsReadOnly).ToArray();
            Page(10);
            Inputs().Single().Text="7.25";
            if(mode!="quiet-compare")
            {
                Inputs().Single().Focus();
                Inputs().Single().Select(1,2);
            }
            model.PauseFocus();Drain();
            Console.WriteLine($"cash draft 7.25->{Inputs().Single().Text} after pause, bubble={Words()}");
            Pic(studio,"amount");
            if(mode=="quiet-compare") {Console.WriteLine("PASS private desktop: native journal, focus and bank amount");return;}
            Require(Inputs().Single() is {Text:"7.25",IsKeyboardFocusWithin:true,SelectionStart:1,SelectionLength:2},"redraw lost cash selection");
            int events=0;
            void Silent(string context,Action change)
            {
                change();Drain();
                Require(OwnsLine() && Words()==chat && !tip.Text.Contains("重播语音"),context+" interrupted pet");
                events++;
            }
            void Fields(int index,string tab,string[] draft,Action change)
            {
                Page(index,index==11?"marketTab":"bankTab",tab);
                var fields=Inputs();
                Require(fields.Length==draft.Length,tab+" controls: "+string.Join(",",fields.Select(b=>Id(b)+"="+b.Text)));
                for(int i=0;i<fields.Length;i++) fields[i].Text=draft[i];
                fields[0].Select(1,1);
                Silent(tab,change);
                Require(Inputs().Select(b=>b.Text).SequenceEqual(draft),tab+" inputs reset: "+string.Join(",",Inputs().Select(b=>b.Text)));
            }
            Fields(10,"term",["8.10"],model.ResumeFocus);
            Fields(10,"goal",["沿海车票","26","12"],model.PauseFocus);
            Fields(10,"renew",["28","4.20"],model.ResumeFocus);
            Fields(11,"ticket",["9","25.68"],model.PauseFocus);
            Page(3);
            TextBox Box(string key)=>Inputs().Single(b=>Id(b)==key);
            Box("quantity.rice").Text="3";
            Box("shelf.search").Text="米袋";
            Box("shelf.search").Focus();Box("shelf.search").Select(1,0);
            Silent("shop",model.ResumeFocus);
            Require(Box("quantity.rice").Text=="3" && Box("shelf.search") is {Text:"米袋",IsKeyboardFocusWithin:true,SelectionStart:1},"shopping reset");
            Page(16);
            Box("agenda.title").Text="准备下一课";
            Box("agenda.time").Text="17:22";
            var typing=Box("agenda.date.input");
            typing.Focus();typing.Text="2027/0";typing.CaretIndex=6;
            Silent("personal stop",model.StopFocus);
            Require(Box("agenda.title").Text=="准备下一课" && Box("agenda.time").Text=="17:22","agenda lost");
            var partial=Box("agenda.date.input");
            Require(partial is {Text:"2027/0",IsKeyboardFocusWithin:true,CaretIndex:6},
                "lost calendar edit: "+partial.Text+" caret "+partial.CaretIndex+" focus "+partial.IsKeyboardFocusWithin);
            partial.Text="2027/02/15";
            Box("agenda.title").Focus();Drain();
            Require(All<DatePicker>(list).Single().SelectedDate==new DateTime(2027,2,15),"calendar edit not saved");
            Console.WriteLine("PASS edits: cash selection, shop caret, partial date and focus preserved, date committed");
            Silent("agenda",()=>model.AddTask("复习笔记","work",model.Now.AddMinutes(2),false));
            Silent("later",()=>model.ChangeTask(model.Tasks().Single(),"later"));
            Silent("delete",()=>model.ChangeTask(model.Tasks().Single(),"delete"));
            Silent("subject",()=>model.AddSubject("线性透视","读书笔记","画三只盒子","确定消失点",10));
            Silent("room",()=>model.RememberRoom("窗边书桌"));
            Silent("start",()=>model.Start(model.Book.Jobs["runner"]));
            Silent("queue",()=>model.Enqueue(model.Book.Jobs["nursery"]));
            Silent("cancel queue",()=>model.RemoveQueued(model.Queue.Single().Key));
            Silent("pause",model.Pause); Silent("resume",model.Resume);
            Silent("finish",()=>model.SkipPreview(TimeSpan.FromMilliseconds(model.Current!.Plan.Duration+1000)));
            var fruit=model.Book.Stock.Values.Single(x=>x.Name=="苹果").Id;
            Silent("order",()=>model.Pay(model.Basket(fruit,1)));
            Silent("food",()=>model.Use(fruit));
            Silent("room restore",()=>window.Reclaim());
            Page(5);
            tip.Text="正在编辑这条消息";
            Silent("chat status",()=>model.StartFocus());
            Require(tip.Text=="正在编辑这条消息","activity invaded chat notice");
            Silent("stop focus",model.StopFocus);
            Page(7);
            tip.Text="连接设置尚未保存";
            Silent("settings status",()=>model.StartFocus());
            Require(tip.Text=="连接设置尚未保存","activity invaded settings notice");
            Silent("cancel",model.StopFocus);
            var broken=Path.Combine(folder,"blocked-path.fixture");
            File.WriteAllText(broken,"not a directory");
            try
            {
                Set("profile",broken); Set("demo",false);
                typeof(App).GetMethod("Persist",Private)!.Invoke(preview,null);
                Drain();
                Require(tip.Text.Contains("未保存") && tip.Text.Contains("档案") && Words()==chat && OwnsLine(),"save failure routed to pet");
            }
            finally { Set("demo",true);Set("profile",folder); }
            Page(10,"bankTab","cash");
            Require(Box("cash.field.0").Text=="10","transaction value leaked on return");
            Page(16);
            Silent("focus break",()=>model.StartFocus(true));
            Silent("break due",()=>model.SkipPreview(TimeSpan.FromMinutes(5.1)));
            var bar=All<Border>(window).Single(t=>Id(t)=="pet.status");
            Require(bar.IsVisible && All<TextBlock>(bar).Any(t=>t.Text.Contains("休息结束")),"missing timer alert");
            Pic(window,"due");
            window.DismissBubble();
            Require(!bar.IsVisible && Words()=="","clear");
            model.StartFocus();model.StopFocus();Drain();
            Require(!bar.IsVisible && Words()=="","cancel timer should be silent");
            model.AddTask("查看明信片","work",model.Now.AddMinutes(1),false);
            time.Skip(TimeSpan.FromSeconds(65));
            Set("present",true);
            typeof(App).GetMethod("OnBell",Private)!.Invoke(preview,null);Drain();
            Require(Words()=="" && bar.IsVisible && All<TextBlock>(bar).Any(t=>t.Text.Contains("待办") && !t.Text.Contains("明信片")),"due reminder routing");
            Pic(window,"agenda");
            window.DismissBubble();
            model.Care((model.State.Satiety-19)/2);Drain();
            Require(model.State.Satiety<=20 && Words().Contains("饿"),"hunger lost: "+model.State.Satiety+" "+Words());
            Pic(window,"hungry");
            window.Speak("回复还没说完。");window.SetSpeech(voice);
            model.StartFocus();model.PauseFocus();model.ResumeFocus();model.StopFocus();Drain();
            Require(Words()=="回复还没说完。" && OwnsLine(),"speech lost under timer churn");
            typeof(HarborPanel).GetMethod("DesktopCapture",BindingFlags.Public|BindingFlags.Static)!.Invoke(null,[window,"4 秒后截取主屏，隐藏桌宠可取消"]);
            Drain();
            Require(bar.IsVisible && Words()=="回复还没说完。" && OwnsLine(),"capture warning replaced speech");
            studio.SessionLock(true);Drain();
            Require(!bar.IsVisible && Words()=="","lock left a live caption");
            typeof(HarborPanel).GetMethod("DesktopReminder",BindingFlags.Public|BindingFlags.Static)!.Invoke(null,[window,"到期"]);
            Drain();
            Require(!bar.IsVisible && Words()=="","notification while locked");
            studio.SessionLock(false);Drain();
            Require(!bar.IsVisible && Words()=="","stale reminder on unlock");
            Console.WriteLine("PASS panel: no stale edit after leaving, failed settings save visible, no screen read, warning + lock/unlock cleared");
            Console.WriteLine($"PASS quiet events={events} + calendar due, timer ended, hunger, original speech owner, order and queue, draft checks=7");
            Console.WriteLine("PASS private desktop: journal click, read watermark and focus; synthetic data; no input desktop switch");
        }
        finally
        {
            window.SetSpeech(null);
            System.Windows.Input.Keyboard.ClearFocus();
            HarborPanel.Navigate(studio,4);
            Drain();
            studio.Exit();
            window.Close();
            Require(!studio.IsVisible && !window.IsVisible && new System.Windows.Interop.WindowInteropHelper(studio).Handle==IntPtr.Zero &&
                new System.Windows.Interop.WindowInteropHelper(window).Handle==IntPtr.Zero,"window survived close");
            var frame=new DispatcherFrame();
            bool exited=false;
            preview.Exit+=(_,_)=>{exited=true;frame.Continue=false;};
            preview.Shutdown();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(()=>frame.Continue=false));
            if(frame.Continue) Dispatcher.PushFrame(frame);
            Require(exited,"native exit did not complete");
            Console.WriteLine("native close: HWND=0, app exit verified");
        }
    }
}
