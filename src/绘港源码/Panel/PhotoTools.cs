using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Application;
using PetNest.Contracts;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    public static void StylePhotoEditor(Window frame)
    {
        if (SystemParameters.HighContrast || frame.Content is not UIElement root) return;
        frame.SetResourceReference(Control.BackgroundProperty,"CanvasFill");
        frame.SetResourceReference(Control.ForegroundProperty,"Ink");
        var apply=frame.FindName("Apply") as Button;
        foreach (var button in Parts<Button>(root))
        {
            button.Style=Chrome.Get("HarborButton");
            button.MinHeight=32;
            if(button==apply) Primary(button); else Secondary(button);
        }
    }

    public static void WireWindowChoice(Window chooser)
    {
        if (chooser.FindName("Choices") is not ListBox choices || chooser.FindName("Primary") is not Button submit) return;
        var baseStyle = SystemParameters.HighContrast ? choices.ItemContainerStyle : Chrome.Get("PhotoWindowRow");
        var rows = new Style(typeof(ListBoxItem), baseStyle);
        void Choose(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || !submit.IsEnabled || sender is not ListBoxItem {IsSelected:true}) return;
            e.Handled = true;
            submit.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,submit));
        }
        rows.Setters.Add(new EventSetter(Control.MouseDoubleClickEvent,new MouseButtonEventHandler(Choose)));
        choices.ItemContainerStyle = rows;
        if (SystemParameters.HighContrast) return;
        chooser.SetResourceReference(Control.BackgroundProperty,"Paper");
        choices.SetResourceReference(Control.ForegroundProperty,"Ink");
        choices.SetResourceReference(Control.BackgroundProperty,"Paper");
        choices.SetResourceReference(Control.BorderBrushProperty,"TideEdge");
        ScrollViewer.SetHorizontalScrollBarVisibility(choices,ScrollBarVisibility.Disabled);
        choices.Resources[typeof(ScrollBar)] = Chrome.Get("ReadingScroll");
        if (chooser.Content is UIElement body)
            foreach (var button in Parts<Button>(body))
            {
                button.Style=Chrome.Get("HarborButton");
                if (button == submit) Primary(button); else Secondary(button);
            }
    }

    public static void AcceptWindowChoice(Window chooser)
    {
        if (chooser.IsVisible && chooser.Owner is Window host && !Quiet(host) && ChatSelected(host) &&
            Sunrise.Option<ChatOptions>(host,"Chat").Screen) chooser.DialogResult = true;
    }

    static void ImageTools(Window host, Panel composer, WrapPanel row, TextBox input, ChatOptions options, DialogSession session)
    {
        bool Attached() => ChatSelected(host) && composer.IsAncestorOf(input) &&
            ReferenceEquals(Sunrise.Read<TextBox?>(host,"editor"), input);
        void Note(string text, bool error) => StudioCall(host,"Notice",text,error);
        void Update()
        {
            if (input.Parent is DockPanel editor && FindAction(editor,"发送") is { } send)
                send.IsEnabled = !PhotoBusy(host) && (!string.IsNullOrWhiteSpace(input.Text) || Gallery(host).Pending != null);
        }
        var port = new PhotoInput(host, input, Attached, Note, Update);
        if (FindAction(row,"选图") is not { } pick || FindAction(row,"更多 ▾") is not { } more) return;
        string hint = "回车发送，Shift + 回车换行。Ctrl + V 可粘贴图片，也可拖入图片文件。";
        AutomationProperties.SetHelpText(input,hint);
        input.ToolTip = hint;
        Chrome.SetWatermark(input, Gallery(host).Pending != null ? "可以补充问题，也可以直接发图" : "给"+PetName(host)+"发消息…　Ctrl+V 粘贴图片");
        var left = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        var right = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        void Add(Button item, string? id = null, string? shape = null)
        {
            if (item.Parent == row) row.Children.Remove(item);
            if (id != null) Name(item, (string)item.Content, id);
            item.Margin = new Thickness(0,0,5,5);
            item.Padding = new Thickness(8,4,8,4);
            item.FontSize = 13;
            item.MinHeight = 29;
            item.Style = Chrome.Get("HarborButton");
            Secondary(item);
            if (shape != null)
            {
                var dock = new StackPanel { Orientation=Orientation.Horizontal };
                var glyph = new System.Windows.Shapes.Path { Data=Geometry.Parse(shape), StrokeThickness=1.4,
                    StrokeLineJoin=PenLineJoin.Round, StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round,
                    Width=17, Height=17, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,5,0) };
                glyph.SetBinding(System.Windows.Shapes.Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){Source=item});
                dock.Children.Add(glyph);
                dock.Children.Add(new TextBlock { Text=(string)item.Content, VerticalAlignment=VerticalAlignment.Center });
                item.Content=dock;
                item.SetResourceReference(Control.BackgroundProperty,"Frost");
                item.SetResourceReference(Control.ForegroundProperty,"Mint");
            }
            left.Children.Add(item);
        }
        Add(pick,"chat.pick","M2 3 H15 V14 H2 Z M2 12 L6 8 L9 11 L11 9 L15 13 M12 6 A1.1 1.1 0 1 1 9.8 6 A1.1 1.1 0 1 1 12 6");
        var paste = ChatButton("粘贴图片","chat.paste",()=>port.FromClipboard(true));
        paste.ToolTip = "Ctrl + V　把剪贴板里的图放入待发区";
        Add(paste,shape:"M5.5 3 H3 V15 H14 V3 H11.5 M6 1.5 H11 V5 H6 Z M6 8 H11 M6 11 H9");
        if (options.Screen)
        {
            void Capture(bool window)
            {
                if (!Attached() || !host.IsVisible || Quiet(host) || PhotoBusy(host) || session.Busy || options != Sunrise.Option<ChatOptions>(host,"Chat")) return;
                async Task Read()
                {
                    object? primary = null;
                    if (!window)
                    {
                        var type = host.GetType().Assembly.GetType("PetNest.Desktop.CaptureArea",true)!;
                        var displays = (Array)type.GetMethod("Displays")!.Invoke(null,null)!;
                        primary = displays.Cast<object>().FirstOrDefault(d => type.GetProperty("Primary")!.GetValue(d) is true);
                        if (primary == null) throw new ChatIssue("没找到主屏，请改用粘贴图片。");
                    }
                    Note(window ? "正在打开窗口列表…" : "正在准备主屏截图…",false);
                    await (Task)StudioCall(host,"Attach",primary,false,window)!;
                }
                StudioCall(host,"UiTask",(Func<Task>)Read);
            }
            var screen = ChatButton("截主屏","chat.screen",()=>Capture(false));
            screen.ToolTip = "收起面板，截取主显示器一次。发送前可裁剪。";
            var window = ChatButton("截窗口","chat.window",()=>Capture(true));
            window.ToolTip = "双击窗口名附图。";
            Add(screen);
            Add(window);
        }
        if (FindAction(row,"再附上图") is { } last) Add(last,"chat.reuse");
        ButtonText(more,"更多 ▾","chat.photos");
        more.ToolTip = options.Screen ? "其他显示器、最近图片和暂存设置" : "按需看屏、最近图片和暂存设置";
        Add(more);
        foreach (var b in row.Children.OfType<Button>().ToArray())
        {
            row.Children.Remove(b);
            b.MinHeight = 29;
            b.Margin = new Thickness(0,0,5,5);
            b.Padding = new Thickness(8,4,8,4);
            b.FontSize = 13;
            right.Children.Add(b);
        }
        int position = composer.Children.IndexOf(row);
        composer.Children.RemoveAt(position);
        var pair = new ToolRail(left,right) { Margin = new Thickness(0,0,-5,0) };
        composer.Children.Insert(position,pair);
        foreach (var item in composer.Children.OfType<DockPanel>())
        {
            if (FindAction(item,"查看与裁剪") is not { } crop) continue;
            Name(crop,"查看与裁剪","chat.crop");
            if (FindAction(item,"移除") is { } remove) Name(remove,"移除图片","chat.remove");
            item.Margin = new Thickness(0,3,0,1);
        }
    }

    // 按两个工具组实际宽度换行，保持图片入口与模型选项各自完整。
    sealed class ToolRail : Panel
    {
        bool stack;
        public ToolRail(Panel files, Panel settings)
        {
            Children.Add(files);
            Children.Add(settings);
        }
        protected override Size MeasureOverride(Size available)
        {
            var limit = new Size(available.Width,double.PositiveInfinity);
            foreach(UIElement child in Children) child.Measure(limit);
            var a=Children[0].DesiredSize;
            var b=Children[1].DesiredSize;
            stack=a.Width+b.Width+12 > available.Width;
            return stack ? new Size(Math.Max(a.Width,b.Width),a.Height+b.Height) :
                new Size(a.Width+b.Width+12,Math.Max(a.Height,b.Height));
        }
        protected override Size ArrangeOverride(Size size)
        {
            var a=Children[0].DesiredSize;
            var b=Children[1].DesiredSize;
            Children[0].Arrange(new Rect(0,0,stack ? size.Width : Math.Max(0,size.Width-b.Width-12),a.Height));
            Children[1].Arrange(new Rect(stack?0:Math.Max(0,size.Width-b.Width),stack?a.Height:0,stack?size.Width:b.Width,b.Height));
            return size;
        }
    }

    static BitmapSource Thumbnail(Window host, Attachment photo)
    {
        var preview = host.GetType().Assembly.GetType("PetNest.Desktop.Pictures",true)!.GetMethod("Preview")!;
        return (BitmapSource)preview.Invoke(null,[photo.Data,126])!;
    }
}
