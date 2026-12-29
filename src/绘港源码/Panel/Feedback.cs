using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    enum Priority { Context, Result, Due, Warning, Capture }

    /// <summary>独立于聊天和语音的短时提示，不抢键盘、不创建额外窗口。</summary>
    sealed class StatusStrip
    {
        readonly Grid scene;
        readonly Border strip;
        readonly TextBlock text;
        readonly TextBlock mark;
        readonly DispatcherTimer timer;
        readonly FrameworkElement bubble;
        Priority current;

        public StatusStrip(Window avatar)
        {
            scene=(Grid)avatar.FindName("Scene");
            bubble=(FrameworkElement)avatar.FindName("Bubble");
            text=new TextBlock { FontSize=12, FontWeight=FontWeights.Medium, TextWrapping=TextWrapping.Wrap,
                TextAlignment=TextAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis,
                MaxHeight=52, VerticalAlignment=VerticalAlignment.Center };
            mark=new TextBlock {FontFamily=new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),FontSize=14,
                VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,7,0)};
            var line=new DockPanel {Children={mark,text}};
            strip=new Border { Padding=new Thickness(10,6,10,6), Margin=new Thickness(6,4,6,6),
                CornerRadius=new CornerRadius(7), BorderThickness=new Thickness(1), IsHitTestVisible=false, Child=line,
                HorizontalAlignment=HorizontalAlignment.Center, Visibility=Visibility.Collapsed };
            Grid.SetRowSpan(strip,Math.Max(1,scene.RowDefinitions.Count));
            Grid.SetColumnSpan(strip,Math.Max(1,scene.ColumnDefinitions.Count));
            Panel.SetZIndex(strip,100);
            Name(strip,"桌面提示","pet.status");
            scene.Children.Add(strip);
            timer=new DispatcherTimer(DispatcherPriority.Normal,avatar.Dispatcher);
            timer.Tick+=(_,_)=>Hide();
            bubble.IsVisibleChanged+=(_,_)=>Place();
            bubble.SizeChanged+=(_,_)=>Place();
            strip.SizeChanged+=(_,_)=>Place();
        }

        void Place()
        {
            bool occupied=bubble.IsVisible && (!bubble.IsArrangeValid || bubble.TranslatePoint(new Point(),scene).Y<strip.ActualHeight+8);
            strip.VerticalAlignment=occupied ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        }

        public void Hide()
        {
            timer.Stop();
            strip.Visibility=Visibility.Collapsed;
            text.Text="";
            current=Priority.Context;
        }

        public void Show(string value,Priority priority)
        {
            if (priority<current && timer.IsEnabled) return;
            timer.Stop();
            current=priority;
            text.Text=value;
            mark.Text=priority switch
            {
                Priority.Due=>"\uE823", Priority.Result=>"\uE73E", Priority.Warning=>"\uE7BA",
                Priority.Capture=>"\uE722", _=>"\uE946"
            };
            if (SystemParameters.HighContrast)
            {
                strip.Background=SystemColors.WindowBrush;
                strip.BorderBrush=text.Foreground=mark.Foreground=SystemColors.WindowTextBrush;
            }
            else
            {
                strip.SetResourceReference(Border.BackgroundProperty,"Frost");
                mark.SetResourceReference(TextBlock.ForegroundProperty,priority>=Priority.Warning ? "Amber" : "Mint");
                strip.SetResourceReference(Border.BorderBrushProperty,priority>=Priority.Warning ? "Amber" : "ButtonLine");
                text.SetResourceReference(TextBlock.ForegroundProperty,priority>=Priority.Warning ? "Amber" : "Ink");
            }
            strip.Visibility=Visibility.Visible;
            Place();
            timer.Interval=TimeSpan.FromSeconds(priority==Priority.Capture ? 4 : priority==Priority.Warning ? 8 : 5);
            timer.Start();
        }
    }

    static void BindFeedback(Window avatar,Companion model,DeskLink link)
    {
        var signals=CompanionSignals.For(model);
        void React(Moment moment,string detail)
        {
            if (!avatar.IsVisible || link.Studio is { } host && Quiet(host)) return;
            bool idle=FreeForReminder(avatar);
            if (moment==Moment.Finished)
            {
                if (idle)
                {
                    var animator=avatar.GetType().GetProperty("Animator")!.GetValue(avatar)!;
                    animator.GetType().GetMethod("PreviewCue")!.Invoke(animator,["reward"]);
                }
                if(link.Studio is not {IsVisible:true}) ShowStrip(avatar,detail,Priority.Result);
                return;
            }
            if (moment==Moment.Hungry)
            {
                if(idle && !Sunrise.Option<InitiativeOptions>(avatar,"Initiative").IsQuiet(model.Now))
                    Say(avatar,"有点饿了，背包里还有吃的吗？");
                return;
            }
            DesktopReminder(avatar,moment==Moment.RestEnded ? "休息结束" : "专注结束");
        }
        signals.Raised+=React;
        avatar.Closed+=(_,_)=>{ signals.Raised-=React; link.Strip?.Hide(); };
    }

    static void ShowStrip(Window avatar,string text,Priority rank)
    {
        if (!desktop.TryGetValue(avatar,out var link) || !avatar.IsVisible || string.IsNullOrWhiteSpace(text) ||
            link.Studio is { } host && Quiet(host)) return;
        (link.Strip??=new StatusStrip(avatar)).Show(text,rank);
    }

    public static string ActivityHint(string message,Window host)
    {
        int page=((ListBox)host.FindName("Nav")).SelectedIndex;
        return page is >=5 and <=9 ? "" : message;
    }

    internal static bool FreeForReminder(Window avatar) =>
        avatar.IsVisible && desktop.TryGetValue(avatar,out var link) && (link.Studio==null || !Quiet(link.Studio)) &&
        avatar.FindName("Bubble") is FrameworkElement {IsVisible:false} &&
        Sunrise.Read<object?>(avatar,"line")==null && link.Popup is not {IsVisible:true};

    internal static void MealReminder(Window avatar,string text)
    {
        if (FreeForReminder(avatar)) Say(avatar,text);
    }

    public static void DesktopReady(Window avatar,string text)
    {
        var model=Sunrise.Read<Companion>(avatar,"pet");
        if(model.Current!=null || model.Trip!=null || !Sunrise.Option<bool>(avatar,"GuideDone"))
            DesktopStatus(avatar,text);
    }

    public static void DesktopStatus(Window avatar,string text)=>ShowStrip(avatar,text,Priority.Context);
    public static void DesktopReminder(Window avatar,string text)=>ShowStrip(avatar,text,Priority.Due);
    public static void DesktopCapture(Window avatar,string text)=>ShowStrip(avatar,text,Priority.Capture);
    public static void ClearDesktopStatus(Window avatar)
    {
        if (desktop.TryGetValue(avatar,out var link)) link.Strip?.Hide();
    }

    public static void DesktopError(Window avatar,string text)
    {
        if (desktop.TryGetValue(avatar,out var link) && link.Studio is { } host && !Quiet(host))
        {
            StudioCall(host,"Notice",text,true);
            if(host.IsVisible) return;
        }
        ShowStrip(avatar,text,Priority.Warning);
    }
}
