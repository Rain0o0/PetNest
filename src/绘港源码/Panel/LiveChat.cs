using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Providers;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    [GeneratedRegex(@"^(?:(?:桌宠|你|麻烦|能不能|可不可以|能否|可以|帮我|给我|替我|请|能|现在|快|赶紧|先|来|一下|劳烦|帮忙|想让你|我想让你|我想请你)[，,、 ]*){0,8}(?:(?:看看|看一看|看|瞧瞧|瞧|瞅瞅|瞅|检查|读|观察|分析|识别|查看)(?:一下|一眼|一看|下)?(?:我的|我|现在的|现在|当前的|当前|这个|电脑|的|主|这块|一下|此时|此刻|整个| ){0,8}(?:屏幕|主屏|桌面)|(?<shot>截(?:取)?(?:一张|一下|个|下|张|一幅)?(?:当前的?|我的|现在的|主|电脑)?(?:屏幕|屏|图)))",RegexOptions.CultureInvariant,60)]
    private static partial Regex DirectScreen();

    [GeneratedRegex(@"不(?:要|用|需|许|必|可以|准|允许|想|该|希望|会(?:再|去)?(?:看屏|截图|截屏|上传)|能(?:再|去)?(?:看屏|截图|截屏|上传))|(?<!识|区|特|分)别|禁止|取消|拒绝|停止|无需|暂缓|先等等|算了|切勿|算啦|等等再|不行了|不许|不截|不同意|不能够截|没有授权|勿截|免截|勿拍|假如|如果|假设|举例|示例|翻译|转述|复述|[“”‘’「」『』<>\x22\x27\x60]|(?:怎么|如何|怎样)截|(?:屏幕|桌面)截图",RegexOptions.CultureInvariant,60)]
    private static partial Regex NotScreen();

    [GeneratedRegex(@"^(?:[，,。！？?!：:、；;]|$|(?:吧|啦|呀|吗|呢|可以吗|行吗|好[不嘛吗]?好?)(?:[，,。！？?!]|$)|(?:然后|并|再)?(?:分析|看|检查|帮我|读|告诉我|找|识别|给我|说说|解释))",RegexOptions.CultureInvariant,60)]
    private static partial Regex ShotTask();

    [GeneratedRegex(@"^(?:[，,。！？?!：:、；;]|$|(?:吧|啦|呀|吗|呢|哦|可以吗|行吗|行不行|好不好|好吗)(?:[，,。！？?!]|$)|(?:上|里|中)(?!网|班)|(?:的)?(?:报错|错误提示|弹窗|提示框|内容|画面|文字|右上角|左上角|右下角|左下角)|有没有|有什么|显示的|现在显示|正在显示|然后|并(?:分析|告诉我|看看)|帮我|告诉我|找一下|分析一下)",RegexOptions.CultureInvariant,60)]
    private static partial Regex ViewTask();

    [GeneratedRegex(@"(?:不|别|免|勿|禁止|拒绝|谢绝|避免|没(?:授权|允许|同意)|无须|无需|未经同意).{0,32}(?:上传|上云|联网|发送|外传|发到|发给|发往|发出|发图|提交|分享|传到|传给|传出|云端|服务器|发走|发上去)|(?:仅|只|限于)(?:在|限|用|能|可|许|给|是|允许|交给|让|于|使用|留在|这台|我|的){0,8}(?:本机|本地|离线|单机)|(?:本机|本地|离线)(?:处理|分析|识别|回答|读取|就好|模型处理)|localonly|noupload|offlineonly",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,60)]
    private static partial Regex LocalOnly();

    [GeneratedRegex(@"^[，,、。！？：:；; ]*(?:的)?(?:方法|教程|设置|工具|功能|快捷键|权限|开关|亮度怎么调|分辨率怎么调|是什么|是截屏|是截图|坏了|截图键|按钮|软件怎么用|需要什么|要怎么|怎么用|壁纸怎么换|截图|怎么保存|如何保存|保存在哪|文件|录制|有害|需要权限|时长统计|上瘾|上的截图|上网课|上太久|内容怎么保存|上的录制按钮|这(?:两|几个|三)?(?:个)?(?:字|词|短语|句)|有(?:什么|啥)(?:用|好处|坏处|害处|危害|影响|意思)|时间长|时间久|多久|眼睛|会不会|英语|英文|拼音|读音|近义词|怎么读|怎么写|怎么发|怎么操作|怎么关|怎么开)",RegexOptions.CultureInvariant,60)]
    private static partial Regex AboutScreen();

    enum ScreenScope { None, Now, Local, Declined }

    // 只识别用户本轮的直接请求。谈及截图功能、否定指令和引用别人说的话都不等于授权。
    static ScreenScope RequestedScreen(string question,string petName)
    {
        string line=question.Trim();
        if(line.Length is 0 or >240 || line.Contains('\n') || line.Contains('\r')) return ScreenScope.None;
        try
        {
            if(petName.Length>0 && line.StartsWith(petName,StringComparison.Ordinal))
                line=line[petName.Length..].TrimStart('，',',',' ','：',':','、');
            var m=DirectScreen().Match(line);
            if(!m.Success) return ScreenScope.None;
            var rest=Regex.Replace(line[m.Length..],@"[\s\u200b-\u200d\ufeff]","");
            if(AboutScreen().IsMatch(rest)) return ScreenScope.None;
            if(!(m.Groups["shot"].Success ? ShotTask().IsMatch(rest) : ViewTask().IsMatch(rest))) return ScreenScope.None;
            bool restricted=LocalOnly().IsMatch(rest);
            if(NotScreen().IsMatch(rest)) return restricted ? ScreenScope.Declined : ScreenScope.None;
            return restricted ? ScreenScope.Local : ScreenScope.Now;
        }
        catch(RegexMatchTimeoutException){return ScreenScope.None;}
    }

    internal static Attachment? CurrentImage(string question,ChatOptions options,Attachment? chosen,bool automatic,
        bool blocked,bool hasKey,string petName,Func<byte[]> capture)
    {
        if(automatic) return chosen;
        var request=RequestedScreen(question,petName);
        if(options.IsCloud && request is (ScreenScope.Local or ScreenScope.Declined))
            throw new ChatIssue("本轮未截屏或发送。只在本机看屏，请切换到本机视觉模型。");
        if(chosen!=null || request is ScreenScope.None or ScreenScope.Declined) return chosen;
        if(blocked) throw new ChatIssue("锁屏或隐私模式下不能看屏幕。");
        if(options.Provider==Backend.Offline || options.Provider==Backend.Compatible && !options.CustomVision ||
            options.Provider==Backend.DeepSeek && options.Model!="deepseek-flash")
            throw new ChatIssue("当前聊天模型不能看图。到「外部资源 → 聊天模型」换用支持识图的模型。");
        if(!options.Screen) throw new ChatIssue("请在「模型与记忆」开启「按需看屏」。");
        if(options.IsCloud && !options.CloudImages) throw new ChatIssue("请在「模型与记忆」开启「云端图片」。");
        if(options.IsCloud && !hasKey) throw new ChatIssue("请先填写当前模型的密钥。");
        var data=capture();
        if(data.Length==0) throw new ChatIssue("没截到主屏，请重试。");
        return new Attachment(data,"本轮主屏",true,Obtained:DateTimeOffset.Now);
    }

    // 仅手动提交的当前消息进入此处。按要求生成的附图不放入最近图片，失败或取消也不跨轮附带。
    public static async Task<DialogResult> PostRequest(DialogSession session,string question,ChatOptions options,
        Attachment? chosen,bool approve,bool automatic,CancellationToken token,Window host)
    {
        var state=Contact(host);
        int wave=++state.Wave;
        long version=Sunrise.Read<long>(host,"epoch");
        state.Draft="";
        state.Show=null;
        try
        {
            byte[] Capture()
            {
                var take=host.GetType().Assembly.GetType("PetNest.Desktop.Pictures")!.GetMethod("Primary",BindingFlags.Static|BindingFlags.Public)!;
                return (byte[])take.Invoke(null,null)!;
            }
            Attachment? image;
            try
            {
                image=CurrentImage(question,options,chosen,automatic,Quiet(host),Sunrise.Read<ModelGateway>(host,"gateway").HasCloudKey,PetName(host),Capture);
            }
            catch(ChatIssue issue) {return new(null,issue.Message);}
            catch(Exception e) when(e is not OutOfMemoryException) {return new(null,"无法截取主屏，请手动附图。");}

            void Receive(string partial)
            {
                if(host.Dispatcher.HasShutdownStarted) return;
                host.Dispatcher.InvokeAsync(()=>
                {
                    if(state.Wave!=wave || Quiet(host) || Sunrise.Read<long>(host,"epoch")!=version || !session.Busy) return;
                    if(partial.Length>0 && state.Draft.Length==0 && host.FindName("Tip") is TextBlock tip && tip.Text=="正在等 "+options.Model+" 回复…")
                        tip.Text="";
                    state.Draft=partial;
                    state.Show?.Invoke(partial);
                    if(desktop.TryGetValue(AvatarOf(host),out var link)) link.Thread?.Preview(partial);
                },DispatcherPriority.Background);
            }
            using var scope=LiveWire.Listen(Receive);
            var result=await session.SendAsync(question,options,image,approve,automatic,token);
            if(result.Reply==null && image!=null && chosen==null && state.Wave==wave && Sunrise.Read<long>(host,"epoch")==version)
                WriteField(host,"waiting",question);
            return result;
        }
        finally
        {
            if(state.Wave==wave)
            {
                state.Wave++;
                state.Draft="";
                state.Show=null;
            }
        }
    }

    static void PreviewReply(Window host,StackPanel live,DockPanel notice)
    {
        var state=Contact(host);
        var bubble=ChatBubble(Text("",14,"Ink"),false);
        var viewer=(ScrollViewer)host.FindName("Viewer");
        live.Children.Add(bubble);
        void Update(string content)
        {
            bool follow=viewer.ScrollableHeight-viewer.VerticalOffset<36;
            bool has=content.Length!=0;
            notice.Visibility=has?Visibility.Collapsed:Visibility.Visible;
            bubble.Visibility=has?Visibility.Visible:Visibility.Collapsed;
            if(has) bubble.Child=FormattedReply(content,"stream",false,true);
            if(follow) viewer.ScrollToEnd();
        }
        state.Show=Update;
        Update(state.Draft);
    }
}
