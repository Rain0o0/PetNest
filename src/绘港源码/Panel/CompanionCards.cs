using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Frames;
using FramePress=PetNest.Frames.Press;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly Dictionary<StockRole,BitmapSource> portraits=[];

    static BitmapSource RolePicture(Rig painter,Clip clip,int index)
    {
        using var image=painter.Frame(clip,index);
        var data=PetNest.Frames.Portrait.Read(image);
        var frame=BitmapSource.Create(image.Width,image.Height,96,96,PixelFormats.Pbgra32,null,data,image.Width*4);
        var sprite=new CroppedBitmap(frame,new Int32Rect(16,8,352,352));
        sprite.Freeze();
        return sprite;
    }

    // 悬停或键盘聚焦时只在卡片内播放一遍问候，不切换桌宠、不请求模型。
    static void GreetOnFocus(Button card,Image thumbnail,StockRole role)
    {
        if(!portraits.TryGetValue(role,out var still))
        {
            using var source=new System.IO.MemoryStream(role.Still(),false);
            var frame=BitmapFrame.Create(source,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            still=new CroppedBitmap(frame,new Int32Rect(16,8,352,352));
            still.Freeze();
            portraits.Add(role,still);
        }
        thumbnail.Source=still;
        CancellationTokenSource? playing=null;
        void Stop()
        {
            playing?.Cancel();
            playing=null;
            thumbnail.Source=still;
        }
        async void Play()
        {
            if(playing!=null || !card.IsEnabled || !SystemParameters.ClientAreaAnimation)return;
            using var source=new CancellationTokenSource();
            playing=source;
            var ct=source.Token;
            try
            {
                await Task.Delay(130,ct);
                var clip=Repertoire.One("a077");
                var rig=await Task.Run(()=>new Rig(new Skeleton(role.Art,role.Directions)),ct);
                ct.ThrowIfCancellationRequested();
                int delay=FramePress.Timing(clip,role.Directions)*2;
                for(int i=0;i<clip.Length;i+=2)
                {
                    var tick=Task.Delay(delay,ct);
                    int at=i;
                    var frame=await Task.Run(()=>RolePicture(rig,clip,at),ct);
                    ct.ThrowIfCancellationRequested();
                    thumbnail.Source=frame;
                    await tick;
                }
            }
            catch(OperationCanceledException){}
            catch(Exception ex) when(ex is IOException or InvalidDataException or ArgumentException or System.Runtime.InteropServices.ExternalException){}
            finally
            {
                if(playing==source){thumbnail.Source=still;playing=null;}
            }
        }
        card.Click+=(_,_)=>{if(card.IsEnabled)Play();};
        card.MouseEnter+=(_,_)=>Play();
        card.GotKeyboardFocus+=(_,_)=>Play();
        card.MouseLeave+=(_,_)=>{if(!card.IsKeyboardFocusWithin)Stop();};
        card.LostKeyboardFocus+=(_,_)=>{if(!card.IsMouseOver)Stop();};
        card.Unloaded+=(_,_)=>Stop();
    }

    static void CompanionCards(Window host,StackPanel list)
    {
        var view=resources.GetOrCreateValue(host);
        var current=Sunrise.Option<string?>(host,"SkinKey")==null && HasLook(host)?
            StockRole.Find(Sunrise.Option<string?>(host,"Assets")):null;
        var wall=new UniformGrid{Rows=1,Columns=StockRole.All.Length,Margin=new Thickness(-4,9,-4,0)};
        var caption=new DockPanel();
        var note=Text("每人 106 个动作",12);
        DockPanel.SetDock(note,Dock.Right);
        caption.Children.Add(note);
        caption.Children.Add(Text("内置角色",15,"Ink",true));
        var feedback=Text("",13,"Mint",true);
        Name(feedback,"角色切换进度","look.stock.status");
        var cancel=ResourceButton(host,list,"取消","look.stock.cancel",()=>view.LoadingRole?.Cancel());
        DockPanel.SetDock(cancel,Dock.Right);
        var progress=new DockPanel{Margin=new Thickness(0,9,0,0),Visibility=Visibility.Collapsed};
        progress.Children.Add(cancel);
        progress.Children.Add(feedback);
        foreach(var role in StockRole.All)
        {
            bool selected=current==role;
            var button=ResourceButton(host,list,(selected?"正在使用":"换成")+role.Name,"look.stock."+role.Id,
                ()=>{if(!selected)Choose(role);});
            button.Margin=new Thickness(4,0,4,0);
            button.Padding=new Thickness(2,6,2,9);
            button.HorizontalAlignment=HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            button.SetResourceReference(Control.BackgroundProperty,selected?"ButtonSurface":"Paper");
            button.SetResourceReference(Control.BorderBrushProperty,selected?"Mint":"ButtonLine");
            button.BorderThickness=new Thickness(selected?2:1);
            var artwork=new Image{Height=124,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Stretch};
            RenderOptions.SetBitmapScalingMode(artwork,BitmapScalingMode.HighQuality);
            var tint=(Color)ColorConverter.ConvertFromString(role.Directions.Accent);
            var wash=new LinearGradientBrush(Color.FromArgb(33,tint.R,tint.G,tint.B),
                Color.FromArgb(0,tint.R,tint.G,tint.B),90);
            var tile=new Border{CornerRadius=new CornerRadius(9),Background=wash,Child=artwork};
            var name=Text(role.Name,15,"Ink",true,2);
            var job=Text(role.Trade,12,"Hint",false,0,6);
            var label=Text(selected?"使用中":"换上",12,selected?"White":"Mint",true);
            name.TextAlignment=job.TextAlignment=label.TextAlignment=TextAlignment.Center;
            var action=new Border{Child=label,MinWidth=72,HorizontalAlignment=HorizontalAlignment.Center,
                CornerRadius=new CornerRadius(7),Padding=new Thickness(7,3,7,3)};
            action.SetResourceReference(Border.BackgroundProperty,selected?"ActionFill":"ButtonSurface");
            button.Content=Stack(tile,name,job,action);
            button.ToolTip=role.Name+" · "+role.Trade;
            Name(artwork,role.Name,"look.portrait."+role.Id);
            wall.Children.Add(button);
            GreetOnFocus(button,artwork,role);
        }
        var block=Paper(Stack(caption,wall,progress),15);
        Name(block,"内置角色","look.stock");
        list.Children.Add(block);

        async void Choose(StockRole role)
        {
            if(view.LoadingRole!=null || Sunrise.Read<bool>(host,"skinBusy") || Quiet(host))return;
            var prior=Sunrise.Option<string?>(host,"Assets");
            var skin=Sunrise.Option<string?>(host,"SkinKey");
            using var source=new CancellationTokenSource();
            view.LoadingRole=source;
            var ct=source.Token;
            bool Here()=>resources.TryGetValue(host,out var open) && open==view && list.IsAncestorOf(wall);
            progress.Visibility=Visibility.Visible;
            wall.IsEnabled=false;
            feedback.SetResourceReference(TextBlock.ForegroundProperty,"Mint");
            feedback.Text="正在读取"+role.Name+"的动作…";
            cancel.Visibility=Visibility.Visible;
            int last=0;
            var report=new Progress<Meter>(m=>{
                if(source!=view.LoadingRole || ct.IsCancellationRequested || last>m.Done || !Here())return;
                last=m.Done;
                feedback.Text=m.Done==m.Total?"正在检查动画…":$"离线制作 · {role.Name}  {m.Done*100/m.Total}%   {m.Action}";
            });
            try
            {
                var pack=await Task.Run(()=>role.Prepare(StockRole.Home,StockRole.Cache,report,ct),ct);
                ct.ThrowIfCancellationRequested();
                if(!Here() || Quiet(host) || prior!=Sunrise.Option<string?>(host,"Assets") ||
                    skin!=Sunrise.Option<string?>(host,"SkinKey") || Sunrise.Read<bool>(host,"skinBusy"))return;
                view.LoadingRole=null;
                UseAnimation(host,pack,role);
                StudioCall(host,"Notice","已换成"+role.Name+"。",false);
                if(Here())RenderSettings(host);
            }
            catch(OperationCanceledException){progress.Visibility=Visibility.Collapsed;}
            catch(Exception ex)
            {
                feedback.SetResourceReference(TextBlock.ForegroundProperty,"Amber");
                feedback.Text="未切换。"+ex.GetBaseException().Message;
                cancel.Visibility=Visibility.Collapsed;
            }
            finally
            {
                if(view.LoadingRole==source)view.LoadingRole=null;
                wall.IsEnabled=true;
            }
        }
    }
}
