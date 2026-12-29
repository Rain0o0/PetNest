using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static void CaptureClient(Window window,string file)
    {
        window.UpdateLayout();
        var view=(FrameworkElement)window.Content;
        var margin=view.Margin;
        var output=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth+margin.Left+margin.Right),
            (int)Math.Ceiling(view.ActualHeight+margin.Top+margin.Bottom),96,96,PixelFormats.Pbgra32);
        output.Render(window);
        File.WriteAllBytes(file,EncodePhoto(output,new PngBitmapEncoder()));
    }

    static void CheckWindowPicker<T>(Studio studio,string folder) where T:class
    {
        var app=typeof(Studio).Assembly;
        var binding=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        object New(string name,params object[] args)=>Activator.CreateInstance(app.GetType("PetNest.Desktop."+name,true)!,binding,null,args,null)!;
        T first=(T)New("WindowChoice",(nint)222,73u,74u,"离屏测试 · 港湾明信片",410,205);
        T second=(T)New("WindowChoice",(nint)223,83u,84u,"离屏测试 · 海风站的信",410,205);
        var photo=EncodePhoto(CoastPhoto(),new JpegBitmapEncoder());
        int reads=0;
        Func<IReadOnlyList<T>> choices=()=>[first,second];
        Func<nint,T> selected=h=>h==222 ? first : second;
        Func<T,byte[]> render=t=>{Require(ReferenceEquals(t,first),"wrong synthetic window"); Interlocked.Increment(ref reads);return photo;};
        var reader=New("WindowFrame",selected,render);
        var allowed = new Func<bool>(()=>true);
        foreach(bool dark in new[]{false,true})
        {
            typeof(Studio).GetMethod("SetPalette",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[dark]);
            var window=(Window)New("WindowChooser",choices,reader,allowed);
            window.Owner=studio;
            Exception? error=null;
            var timeout = new DispatcherTimer { Interval=TimeSpan.FromSeconds(4) };
            timeout.Tick+=(_,_)=>{timeout.Stop();if(window.IsVisible)window.DialogResult=false;};
            window.ContentRendered+=(_,_) =>
            {
                try
                {
                    var view=(FrameworkElement)window.Content;
                    var button=(Button)window.FindName("Primary");
                    var list=(ListBox)window.FindName("Choices");
                    Require(!button.IsEnabled && list.Items.Count==2,"empty selection");
                    list.SelectedIndex=0;
                    view.UpdateLayout();
                    Require(button.IsEnabled && (string)button.Content=="截取并附图","wrong picker "+button.IsEnabled+" "+button.Content);
                    Require(All<TextBlock>(list).Any(t=>t.Text.Contains("港湾明信片")) && All<TextBlock>(list).Any(t=>t.Text.Contains("海风站")),"missing window title");
                    Require(list.Background is SolidColorBrush paint && (paint.Color.R < 128)==dark,"wrong picker theme");
                    CaptureClient(window,Path.Combine(folder,dark?"chooser-dark.png":"chooser.png"));
                    if (!dark) button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,button));
                    else
                    {
                        var target=(ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
                        target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
                            {RoutedEvent=Control.MouseDoubleClickEvent,Source=target});
                    }
                }
                catch(Exception ex){ error=ex; if(window.IsVisible)window.DialogResult=false; }
            };
            timeout.Start();
            bool ok=window.ShowDialog()==true;
            timeout.Stop();
            if (error!=null) throw new InvalidOperationException("window picker",error);
            Require(ok && window.GetType().GetProperty("Selected",binding)!.GetValue(window) is Attachment { WindowOnly:true, Screen:true } acquired && acquired.Data.SequenceEqual(photo),
                "no synthetic capture, dark="+dark+" reads="+reads);
        }
        typeof(Studio).GetMethod("SetPalette",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[false]);
        Require(reads==2,"extra acquisition");
        Console.WriteLine("PASS window picker: synthetic window names and frame; light click + dark double-click; exactly 2 reads; no second confirmation");
    }

    // 仅能从已绑定独立桌面的测试入口调用。不给实际剪贴板、屏幕或模型发送请求。
    static void CoveNative(Studio studio, Companion model, string folder, Action pump)
    {
        var fake = new PhotoModel();
        var session = new DialogSession(model,fake);
        typeof(Studio).GetField("session",Private)!.SetValue(studio,session);
        var chat = LocalChat with {Reading=ReadMode.Deny, Screen=false};
        typeof(Studio).GetMethod("ApplyOptions",Private)!.Invoke(studio,[chat]);
        studio.Show();
        HarborPanel.Navigate(studio,5);
        pump();
        var gallery = (PictureShelf)typeof(Studio).GetField("gallery",Private)!.GetValue(studio)!;
        TextBox Editor() => (TextBox)typeof(Studio).GetField("editor",Private)!.GetValue(studio)!;
        Button ActionById(string id) => All<Button>(studio).Single(b=>Id(b)==id);
        void TapButton(Button b)
        {
            Require(b.IsVisible && b.IsEnabled && b.ActualWidth>10,"disabled action: "+Id(b));
            b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,b));
            pump();
        }
        Require(!All<Button>(studio).Any(b=>Id(b) is "chat.screen" or "chat.window"),"captures enabled when off");
        TapButton(ActionById("chat.photos"));
        var menu=(ContextMenu)typeof(Studio).GetField("imageMenu",Private)!.GetValue(studio)!;
        var labels=menu.Items.OfType<MenuItem>().Select(x=>x.Header.ToString()!).ToArray();
        Require(menu.IsOpen && labels.Count(s=>s=="按需看屏设置…")==1 && !labels.Any(s=>s=="粘贴图片" || s.Contains("截窗口")),"photo menu duplicates: "+string.Join("/",labels));
        menu.IsOpen=false;
        pump();
        var input = Editor();
        input.Text="先把图片放在这里";
        input.Select(2,2);
        input.Focus();
        var photo=HarborPanel.PhotoInput.For(input)!;
        var clipboard = new DataObject();
        clipboard.SetData(DataFormats.Bitmap,CoastPhoto(),false);
        int reads=0;
        photo.ClipboardReader=()=>{reads++;return clipboard;};
        photo.Inspector=fake;
        studio.Dispatcher.Invoke(new Action(()=>Require(ExecutePaste(input),"native routed paste")),DispatcherPriority.Input);
        long start=Environment.TickCount64;
        while(!photo.Operation.IsCompleted && Environment.TickCount64-start<5000) pump();
        Require(photo.Operation.IsCompleted,"private paste timeout");
        photo.Operation.GetAwaiter().GetResult();
        pump();
        Require(reads==1 && fake.Inspections==1 && fake.Calls.Count==0 && gallery.Pending!=null && Editor().Text=="先把图片放在这里" &&
            Editor().SelectionStart==2 && Editor().SelectionLength==2,"private paste lost draft/selection");
        var original=gallery.Pending!;
        foreach(bool accept in new[]{false,true})
        {
            typeof(Studio).GetMethod("SetPalette",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[accept]);
            Exception? cropError=null;
            studio.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>
            {
                CropWindow? crop=null;
                try
                {
                    crop=System.Windows.Application.Current.Windows.OfType<CropWindow>().Single(w=>w.IsVisible && w.Owner==studio);
                    var apply=(Button)crop.FindName("Apply");
                    Require(!apply.IsEnabled,"empty crop");
                    crop.SelectRegion(new Point(10,10),new Point(12,13));
                    Require(!apply.IsEnabled,"tiny crop");
                    crop.SelectRegion(new Point(44,32),new Point(256,185));
                    Require(apply.IsEnabled && crop.Selection!=null,"valid crop");
                    Require(crop.Background is SolidColorBrush background && (background.Color.R<128)==accept,"crop window color mismatch");
                    CaptureClient(crop,Path.Combine(folder,accept?"crop-dark.png":"crop.png"));
                    if(accept) apply.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,apply));
                }
                catch(Exception ex) { cropError=ex; }
                finally { if(crop?.IsVisible==true) crop.DialogResult=false; }
            }));
            studio.Dispatcher.Invoke(new Action(()=>TapButton(ActionById("chat.crop"))),DispatcherPriority.Input);
            if(cropError!=null) throw new InvalidOperationException("private crop",cropError);
            start=Environment.TickCount64;
            while((bool)typeof(Studio).GetField("imageBusy",Private)!.GetValue(studio)! && Environment.TickCount64-start<5000) pump();
            Require(accept ? gallery.Pending is {Cropped:true} && gallery.Pending.Obtained==original.Obtained && !gallery.Pending.Data.SequenceEqual(original.Data)
                : ReferenceEquals(gallery.Pending,original),"crop lost original or renewed expiry");
        }
        typeof(Studio).GetMethod("SetPalette",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[false]);
        Console.WriteLine("PASS crop: WPF apply and cancel, tiny drag rejected, original age retained, no transmission");
        TapButton(ActionById("chat.remove"));
        Require(gallery.Pending==null && Editor().Text=="先把图片放在这里","remove");
        typeof(Studio).GetMethod("ApplyOptions",Private)!.Invoke(studio,[chat with {Screen=true}]);
        pump();
        Require(ActionById("chat.screen").IsVisible && ActionById("chat.window").IsVisible,"missing direct action");
        var type = typeof(Studio).Assembly.GetType("PetNest.Desktop.WindowChoice",true)!;
        typeof(Screen).GetMethod("CheckWindowPicker",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!
            .MakeGenericMethod(type).Invoke(null,[studio,folder]);
        Require(gallery.Pending==null && fake.Calls.Count==0,"synthetic chooser escaped");
        var origin=model.Town;
        HarborPanel.Navigate(studio,10);
        pump();
        Require(!All<Button>(studio).Any(b=>Id(b)=="chat.desk"),"stale chat actions");
        Exception? error=null;
        bool inspected=false;
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>
        {
            Window? dialog=null;
            try
            {
                dialog=System.Windows.Application.Current.Windows.OfType<Window>().Single(w=>w.IsVisible && w.Owner==studio);
                Require(dialog.Title=="确认贝壳交易","wrong dialog: "+dialog.Title);
                string Copy()=>string.Join("|",All<TextBlock>(dialog).Select(t=>t.Text));
                Require(Copy().Contains("60 秒") && Copy().Contains("灯塔来信") && !Copy().Contains("游戏"),"preview: "+Copy());
                var help=All<Button>(dialog).Single(b=>Id(b)=="dialog.help");
                TapButton(help);
                var detail=All<TextBlock>(dialog).Single(t=>Id(t)=="dialog.detail");
                Require(detail.IsVisible && detail.Text.Contains("股价或余额") && !Copy().Contains("游戏"),"dialog note");
                var panel=(FrameworkElement)dialog.Content;
                panel.UpdateLayout();
                var frame=new RenderTargetBitmap((int)Math.Ceiling(panel.ActualWidth),(int)Math.Ceiling(panel.ActualHeight),96,96,PixelFormats.Pbgra32);
                frame.Render(panel);
                File.WriteAllBytes(Path.Combine(folder,"confirm.png"),EncodePhoto(frame,new PngBitmapEncoder()));
                inspected=true;
            }
            catch(Exception ex) { error=ex; }
            finally { if (dialog?.IsVisible==true) dialog.DialogResult=false; }
        }));
        var order=new FinanceOrder("goal",4000,"",10,true,"灯塔来信");
        typeof(Studio).GetMethod("Order",Private)!.Invoke(studio,[order]);
        pump();
        if (error!=null) throw new InvalidOperationException("private dialog",error);
        Require(inspected && model.Town.Goal==origin.Goal && model.Town.Target==origin.Target && model.Town.Wallet==origin.Wallet,"cancelled goal changed");
        studio.Hide();
        pump();
        Console.WriteLine("PASS native cove: real WPF menu; simulated bitmap paste, one read, selection preserved, no send; remove; confirmation + help checked; cancel leaves balance and goal unchanged");
    }
}
