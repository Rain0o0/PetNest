using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static PictureShelf Gallery(Window host) => Sunrise.Read<PictureShelf>(host, "gallery");
    static bool PhotoBusy(Window host) => Sunrise.Read<bool>(host, "imageBusy");
    static bool ChatSelected(Window host) => ((ListBox)host.FindName("Nav")).SelectedIndex == 5;
    public static string PictureText(string question, Window host) =>
        string.IsNullOrWhiteSpace(question) && Gallery(host).Pending != null ? "[图片]" : question;

    internal sealed class PhotoInput
    {
        static readonly ConditionalWeakTable<TextBox,PhotoInput> editors = new();
        readonly Window host;
        readonly TextBox input;
        readonly DialogSession session;
        readonly Func<bool> attached;
        readonly Action<string,bool> report;
        readonly Action update;
        readonly Func<string> observedRoute;
        internal Func<IDataObject?> ClipboardReader { get; set; } = Clipboard.GetDataObject;
        internal IModelGateway Inspector { get; set; }
        internal Task Operation { get; private set; } = Task.CompletedTask;
        internal static PhotoInput? For(TextBox box) => editors.TryGetValue(box, out var item) ? item : null;

        internal PhotoInput(Window host, TextBox input, Func<bool> attached, Action<string,bool> report, Action update, Func<string>? route = null)
        {
            this.host = host;
            this.input = input;
            this.attached = attached;
            this.report = report;
            this.update = update;
            session = Sunrise.Read<DialogSession>(host, "session");
            Inspector = Sunrise.Read<IModelGateway>(host, "gateway");
            string initial = Options.Route;
            observedRoute = route ?? (()=>initial);
            editors.Add(input, this);
            CommandManager.AddPreviewCanExecuteHandler(input, CanPaste);
            CommandManager.AddPreviewExecutedHandler(input, Paste);
            input.AllowDrop = true;
            input.PreviewDragOver += Dragging;
            input.PreviewDragEnter += Dragging;
            input.PreviewDrop += Dropped;
        }

        ChatOptions Options => Sunrise.Option<ChatOptions>(host,"Chat");

        void CanPaste(object sender, CanExecuteRoutedEventArgs e)
        {
            if (e.Command != ApplicationCommands.Paste || input.IsReadOnly || !input.IsEnabled) return;
            e.CanExecute = true;
            e.Handled = true;
        }

        void Paste(object sender, ExecutedRoutedEventArgs e)
        {
            if (e.Command != ApplicationCommands.Paste || input.IsReadOnly || !input.IsEnabled) return;
            e.Handled = FromClipboard(false);
        }

        internal bool FromClipboard(bool explicitImage)
        {
            if (!attached() || input.IsReadOnly || !input.IsEnabled) return true;
            try
            {
                var data = ClipboardReader();
                if (data != null && PhotoReader.HasPicture(data))
                {
                    Start(data, "粘贴图片");
                    return true;
                }
                if (explicitImage) report("剪贴板里没有图片。复制一张图，或直接拖进输入框。",true);
                return explicitImage;
            }
            catch (Exception)
            {
                report("暂时读不到剪贴板，请重新复制后再粘贴。",true);
                return true;
            }
        }

        void Dragging(object sender, DragEventArgs e)
        {
            try { if (!PhotoReader.HasPicture(e.Data)) return; }
            catch (Exception) { e.Handled = true; e.Effects = DragDropEffects.None; return; }
            e.Handled = true;
            e.Effects = !input.IsReadOnly && attached() && !Quiet(host) && !session.Busy && !PhotoBusy(host) &&
                (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : DragDropEffects.None;
        }

        void Dropped(object sender, DragEventArgs e)
        {
            Dragging(sender, e);
            if (e.Handled && e.Effects == DragDropEffects.Copy) Start(e.Data, "拖入图片");
        }

        internal void Start(IDataObject data, string label)
        {
            if (!attached()) return;
            if (PhotoBusy(host)) { report("上一张图还在处理，请稍等。",true); return; }
            Operation = Prepare(data, label);
        }

        async Task Prepare(IDataObject data, string label)
        {
            if (Quiet(host)) { report("隐私模式或锁屏时不能附图。", true); return; }
            if (session.Busy) { report("回复结束后再附图。", true); return; }
            if (Sunrise.Read<object?>(host,"recognizing") != null) { report("先结束听写，再附图。",true); return; }
            var o = Options;
            if (o.Provider == Backend.Offline) { report("本地手记不能看图。到「外部资源 → 聊天模型」接入识图模型。",true); return; }
            if (o.IsCloud && !o.CloudImages) { report("请先到「模型与记忆」开启云端图片。",true); return; }
            if (o.Route != observedRoute()) { report("聊天模型已切换，请重新附图。",true); return; }

            int ticket = Sunrise.Read<int>(host,"imageEpoch") + 1;
            long epoch = Sunrise.Read<long>(host,"epoch");
            bool Current() => !Quiet(host) && attached() && o == Options && !session.Busy &&
                ticket == Sunrise.Read<int>(host, "imageEpoch") && epoch == Sunrise.Read<long>(host, "epoch");
            WriteField(host,"imageEpoch",ticket);
            WriteField(host,"imageBusy",true);
            string? message = null;
            bool ok = false;
            try
            {
                update();
                report("正在准备图片…",false);
                using var time = CancellationTokenSource.CreateLinkedTokenSource(Sunrise.Read<CancellationTokenSource>(host,"lifetime").Token);
                time.CancelAfter(TimeSpan.FromSeconds(8));
                var capabilities = await Inspector.Inspect(o, time.Token);
                if (!Current()) return;
                time.Token.ThrowIfCancellationRequested();
                if (!capabilities.Vision)
                    throw new ChatIssue("当前模型看不了图片。到「外部资源 → 聊天模型」换一个支持识图的模型。");
                var now = DateTimeOffset.Now;
                var bytes = await PhotoReader.Read(host, data, time.Token);
                time.Token.ThrowIfCancellationRequested();
                if (!Current()) return;
                Gallery(host).Prepare(o.Route, new Attachment(bytes, label, Obtained:now), DateTimeOffset.Now);
                StudioCall(host,"ScheduleExpiry");
                message = "图片已放在输入框旁，按 Enter 发送。";
                ok = true;
            }
            catch (OperationCanceledException) { message = "准备图片超时。请检查模型连接后重试。"; }
            catch (ChatIssue error) { message = error.Message; }
            catch (Exception) { message = "读不到这张图。请重新复制，或换一张 JPG、PNG 或 BMP。"; }
            finally
            {
                WriteField(host,"imageBusy",false);
                bool current = Current();
                if (!Quiet(host))
                {
                    if (ChatSelected(host) && (ok || !attached() || !ReferenceEquals(input,Sunrise.Read<TextBox?>(host,"editor"))))
                        StudioCall(host, "Render", true);
                    if (attached()) update();
                    if (current && message != null) report(message,!ok);
                }
            }
        }
    }
}
