using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Harbor;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 仅泵送异步任务，绝不运行应用启动队列或改动系统剪贴板。
    sealed class PhotoContext : SynchronizationContext
    {
        readonly BlockingCollection<(SendOrPostCallback call, object? data)> queue = new();
        public override void Post(SendOrPostCallback d, object? state) => queue.Add((d,state));
        public void Until(Func<bool> done)
        {
            long start = Environment.TickCount64;
            while (!done())
            {
                if (Environment.TickCount64-start > 8000) throw new TimeoutException("photo worker");
                if (queue.TryTake(out var post,30)) post.call(post.data);
            }
        }
        public void Finish(Task operation)
        {
            Until(()=>operation.IsCompleted);
            operation.GetAwaiter().GetResult();
        }
    }

    sealed class PhotoModel : IModelGateway
    {
        public bool HasCloudKey => false;
        public int Inspections;
        public bool Vision = true;
        public bool Fail;
        public TaskCompletionSource<ModelFeatures>? Hold;
        public readonly List<CompletionRequest> Calls = [];
        public Task<string[]> LocalModels(CancellationToken token) => Task.FromResult(Array.Empty<string>());
        public Task<ModelFeatures> Inspect(ChatOptions options,CancellationToken token)
        {
            Inspections++;
            return Hold?.Task ?? Task.FromResult(Caps with { Vision=Vision });
        }
        public Task<Completion> Complete(CompletionRequest request,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Calls.Add(request);
            if (Fail) throw new ChatIssue("测试回复失败");
            return Task.FromResult(new Completion("看见海边的灯塔了。","stop",[]));
        }
    }

    static RenderTargetBitmap CoastPhoto(int w=410,int h=205)
    {
        var drawing = new Coastline("pier",true);
        drawing.Measure(new Size(w,h));
        drawing.Arrange(new Rect(0,0,w,h));
        drawing.UpdateLayout();
        var output = new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        output.Render(drawing);
        output.Freeze();
        return output;
    }

    static byte[] EncodePhoto(BitmapSource pixels,BitmapEncoder encoder)
    {
        using var result = new MemoryStream();
        encoder.Frames.Add(BitmapFrame.Create(pixels));
        encoder.Save(result);
        return result.ToArray();
    }

    static bool ExecutePaste(TextBox box)
    {
        bool handled = false, reached = false;
        ExecutedRoutedEventHandler test = (_,e) =>
        {
            if (e.Command != ApplicationCommands.Paste) return;
            reached = true;
            handled = e.Handled;
            e.Handled = true;
        };
        box.AddHandler(CommandManager.PreviewExecutedEvent,test,true);
        try
        {
            Require(ApplicationCommands.Paste.CanExecute(null,box),"WPF disabled image-only paste");
            ApplicationCommands.Paste.Execute(null,box);
            Require(reached,"paste routing");
            return handled;
        }
        finally { box.RemoveHandler(CommandManager.PreviewExecutedEvent,test); }
    }

    internal void CovePhotos()
    {
        var context = new PhotoContext();
        var old = SynchronizationContext.Current;
        try
        {
            SynchronizationContext.SetSynchronizationContext(context);
            PhotoTests(context);
        }
        finally { SynchronizationContext.SetSynchronizationContext(old); }
    }

    void PhotoTests(PhotoContext context)
    {
        var gateway = new PhotoModel();
        var session = new DialogSession(pet,gateway);
        Field("session",session);
        var gallery = GetPrivate<PictureShelf>("gallery");
        var local = LocalChat with { Reading=ReadMode.Deny, Screen=true };
        prefs.Chat = local;
        Go(5); Settle();
        TextBox Full() => GetPrivate<TextBox>("editor");
        var sample = CoastPhoto();
        var png = EncodePhoto(sample,new PngBitmapEncoder());
        var raw = EncodePhoto(sample,new BmpBitmapEncoder());
        var bitmap = new DataObject();
        bitmap.SetData(DataFormats.Bitmap,sample,false);
        int reads = 0;
        HarborPanel.PhotoInput Port(TextBox box, IDataObject data)
        {
            var port = HarborPanel.PhotoInput.For(box) ?? throw new Exception("no paste handler");
            port.Inspector = gateway;
            port.ClipboardReader = () => { reads++; return data; };
            return port;
        }
        void Paste(IDataObject data,bool direct=false)
        {
            var editor = Full();
            var handler = Port(editor,data);
            int before = reads;
            if (direct) Tap("chat.paste");
            else Require(ExecutePaste(editor),"not accepted");
            context.Finish(handler.Operation);
            Settle();
            Require(reads==before+1,"duplicate clipboard read");
            CheckHidden();
        }
        void Remove()
        {
            Tap("chat.remove");
            Require(gallery.Pending==null,"not removed");
        }
        bool Valid() => gallery.Pending is { Data: [255,216,..,255,217], Screen:false } photo && !photo.Stale(DateTimeOffset.Now);
        const string text = "这张图里，灯塔在什么位置？";
        Full().Text=text; Full().Select(2,3);
        var ordinary = new DataObject(DataFormats.UnicodeText,"照常粘贴文字");
        var original = Port(Full(),ordinary);
        Require(Full().AllowDrop && reads==0 && ApplicationCommands.Paste.CanExecute(null,Full()) && reads==0,"clipboard polled");
        Require(!ExecutePaste(Full()) && reads==1 && gateway.Inspections==0 && gallery.Pending==null,"plain text swallowed");
        Require(Full().ContextMenu?.Items.OfType<MenuItem>().Any(x=>x.Command==ApplicationCommands.Paste && x.CommandTarget==Full())==true,"context menu");
        Paste(bitmap);
        Require(Valid() && Full().Text==text && Full().SelectionStart==2 && Full().SelectionLength==3 && gateway.Calls.Count==0,"bitmap/draft: "+Status);
        Picture("pending");
        foreach(var (w,h) in new[]{(916,694),(686,540),(455,455),(360,270)}) InspectSize("pending",w,h,false);
        Require(layoutProblems.Count==0,string.Join("; ",layoutProblems));
        Picture("pending-narrow",670,530);
        Picture("pending-compact",455,455);
        Settle(); Remove();
        var stream = new MemoryStream(png); stream.Position=6;
        var copy = new DataObject(); copy.SetData("PNG",stream,false); copy.SetText("不替换草稿");
        Paste(copy,true);
        Require(Valid() && stream.Position==6 && Full().Text==text,"PNG stream");
        var earlier = gallery.Pending;
        Paste(new DataObject("PNG",new byte[]{2,4,5,9}));
        Require(ReferenceEquals(earlier,gallery.Pending) && Full().Text==text && Status.Contains("读不到"),"bad PNG lost last photo");
        Remove();
        Paste(new DataObject(DataFormats.Dib,new MemoryStream(raw[14..])));
        Require(Valid(),"DIB: "+Status);
        Remove();
        var file = Path.Combine(folder,"灯塔示例.png");
        File.WriteAllBytes(file,png);
        DataObject Files(params string[] paths) => new(DataFormats.FileDrop,paths);
        Paste(Files(file,file));
        Require(gallery.Pending==null && Status.Contains("一张"),"multiple file paste");
        Paste(Files(Path.Combine(folder,"示例.txt")));
        Require(gallery.Pending==null && Status.Contains("JPG"),"invalid extension");
        Paste(Files(file));
        Require(Valid() && !gallery.Pending!.Description.Contains(folder),"file paste: "+Status);
        Remove();
        var drop = Port(Full(),Files(file));
        int oldReads = reads;
        drop.Start(Files(file),"拖入图片");
        context.Finish(drop.Operation);
        Require(Valid() && gallery.Pending!.Label=="拖入图片" && reads==oldReads,"drop");
        Remove();
        gateway.Vision = false;
        Paste(bitmap);
        Require(gallery.Pending==null && Status.Contains("看不了图片") && Full().Text==text,"no vision: "+Status);
        gateway.Vision = true;
        int before = gateway.Inspections;
        foreach(string flag in new[]{"locked","privateMode","imageBusy"})
        {
            Field(flag,true); Paste(bitmap); Field(flag,false);
            Require(gallery.Pending==null && gateway.Inspections==before,"guard "+flag);
        }
        prefs.Chat = local with {Provider=Backend.Compatible, CustomModel="fixture", Endpoint="https://fixture.invalid/v1",CloudImages=false};
        Refresh(); Paste(bitmap);
        Require(gallery.Pending==null && gateway.Inspections==before,"cloud-off guard");
        prefs.Chat = local with {Provider=Backend.Offline}; Refresh(); Paste(bitmap);
        Require(gallery.Pending==null && gateway.Inspections==before && Status.Contains("本地手记"),"offline guard");
        prefs.Chat = local; Refresh(); Settle();
        var late = Port(Full(),bitmap);
        gateway.Hold = new TaskCompletionSource<ModelFeatures>();
        Require(ExecutePaste(Full()) && GetPrivate<bool>("imageBusy"),"waiting for capability");
        Go(0); gateway.Hold.SetResult(Caps);
        context.Finish(late.Operation);
        Require(!GetPrivate<bool>("imageBusy") && gallery.Pending==null && gateway.Calls.Count==0,"stale paste landed");
        gateway.Hold=null;
        Go(5); Settle();
        Full().Text = "";
        Paste(bitmap,true);
        Button Send() => All<Button>(Find<Panel>("Composer")).Single(b=>Caption(b)=="发送");
        Require(Valid() && Send().IsEnabled && save.Turns(local.Route).Count==0,"image only action");
        gateway.Fail=true;
        Click(Send());
        context.Until(()=>!session.Busy && gateway.Calls.Count==1);
        Settle();
        Require(Valid() && Full().Text=="" && save.Turns(local.Route).Count==0,"failed reply restore");
        gateway.Fail=false;
        Click(Send());
        context.Until(()=>!session.Busy && save.Turns(local.Route).Count==1);
        Settle();
        Require(gallery.Pending==null && !Send().IsEnabled && gateway.Calls.Count==2 &&
            gateway.Calls.Last().Messages.Count(m=>m.Photo!=null)==1 && save.Turns(local.Route).Single() is { Photo:true, Question:"[图片]" },"image-only submit");
        Go(0); Settle();
        var desk = new HarborPanel.DeskThread(panel,()=>{},()=>{});
        RenderDesk(desk.View,"desk-empty");
        var input=All<TextBox>(desk.View).Single(b=>Id(b)=="desk.input");
        Button Tool(string id) => All<Button>(desk.View).Single(b=>Id(b)=="desk."+id);
        input.Text=text;
        var pocket = Port(input,bitmap);
        prefs.Chat = local with { Provider=Backend.Offline };
        desk.Refresh(false);
        Require(Tool("paste").Visibility==Visibility.Collapsed,"desk stale model");
        prefs.Chat=local;
        desk.Refresh(false);
        gateway.Vision=false;
        Require(ExecutePaste(input),"desk paste error");
        context.Finish(pocket.Operation);
        desk.Refresh(false);
        Require(All<TextBlock>(desk.View).Single(b=>Id(b)=="desk.status").Text.Contains("看不了图片") && gallery.Pending==null,"desk error lost");
        gateway.Vision=true;
        Require(ExecutePaste(input),"desk paste command");
        context.Finish(pocket.Operation);
        desk.Refresh(false);
        RenderDesk(desk.View,"desk-pending");
        Require(Valid() && input.Text==text && Tool("send").IsEnabled && nav.SelectedIndex==0,"desk pending");
        Click(Tool("remove"));
        Require(gallery.Pending==null && input.Text==text,"desk remove kept draft");
        Click(Tool("paste")); context.Finish(pocket.Operation); desk.Refresh(true);
        Require(Valid() && gateway.Calls.Count==2,"desk auto submit");
        Click(Tool("send")); context.Until(()=>!session.Busy && gateway.Calls.Count==3);
        desk.Refresh(true);
        Require(gallery.Pending==null && input.Text=="" && save.Turns(local.Route).Count==2 &&
            gateway.Calls.Last().Messages.Count(m=>m.Photo!=null)==1 && nav.SelectedIndex==0,"desk photo send");
        desk.Detach(); CheckHidden();
        Console.WriteLine($"photo dark={prefs.DarkMode} paste=bitmap,PNG,DIB,file,drop text=native invalid=preserved guards=6 delayed=discarded pending=preview+remove send=photo-only+desk failed=restored commits=2 clipboard=synthetic HWND=0");
    }
}
