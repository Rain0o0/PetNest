using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PetNest.Frames;
using RigMap=PetNest.Frames.Map;
using FramePress=PetNest.Frames.Press;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    internal sealed partial class FrameStudio
    {
        Button Btn(string label,string id,Action click,bool primary=false)
        {
            var b=ChatButton(label,"press."+id,()=>{
                if(!Here)return;
                try {click();}
                catch(Exception ex){Notice(Problem(ex),true);}
            });
            b.Margin=new Thickness();b.MinHeight=33;b.FontSize=13;
            if(primary)Primary(b);
            return b;
        }

        internal void View(StackPanel list)
        {
            stopPlay?.Invoke();stopPlay=null;report=null;
            list.Children.Clear();
            if(ShowModel)
            {
                var panel=ModelSettings();list.Children.Add(panel);
                Reveal(host,panel,false,true);return;
            }
            var back=Btn("返回形象与动画","back",()=>ShowResource(host,ResourcePart.Look));
            var kit=Btn("导出工具和提示词…","export",()=>Folder(true));
            back.HorizontalAlignment=HorizontalAlignment.Left;
            var bar=new Pair(back,kit,150){Margin=new Thickness(0,0,0,11)};
            if(Active!=null){kit.IsEnabled=false;back.ToolTip="离开会停止本次制作。";}
            list.Children.Add(bar);
            var result=Text("",13,"Mint",true,6);
            Name(result,"制作结果","press.status");AutomationProperties.SetLiveSetting(result,AutomationLiveSetting.Polite);
            var progress=new ProgressBar{Height=7,Minimum=0,Maximum=100,Margin=new Thickness(0,12,0,0)};
            Name(progress,"动画制作进度","press.progress");progress.SetResourceReference(Control.ForegroundProperty,"Mint");
            report=()=>
            {
                string info=Active!=null && meter!=null?$"{meter.Action}　{meter.Done:N0} / {meter.Total:N0} 帧":Message;
                result.Text=info;
                result.SetResourceReference(TextBlock.ForegroundProperty,Failed?"Amber":"Mint");
                result.Visibility=info.Length==0?Visibility.Collapsed:Visibility.Visible;
                progress.Visibility=Active!=null && meter!=null?Visibility.Visible:Visibility.Collapsed;
                progress.Value=meter==null?0:100d*meter.Done/meter.Total;
            };
            report();
            if(Editing && Photo!=null && Plan!=null)
            {
                list.Children.Add(Editor(Photo,Plan));list.Children.Add(result);return;
            }
            var left=Stack();
            Button pick=Btn(Photo==null?"选择立绘…":"换一张…","image",()=>Open(false),Photo==null);
            var chosen=Text(Photo==null?"单张 PNG 或 JPEG":FileLabel,14,"Ink",true);
            chosen.TextWrapping=TextWrapping.NoWrap;chosen.TextTrimming=TextTrimming.CharacterEllipsis;chosen.ToolTip=FileLabel;
            left.Children.Add(IconRow(null,chosen,pick,120));
            if(Photo==null)left.Children.Add(Text("尽量用透明底全身像。纯色背景会自动去除。",13,top:6));
            left.Children.Add(Rule(13));
            string title=Extended?"已补齐的方案":External?"导入的方案":Local?"本地模板":Model.Name;
            string detail=Extended?"沿用试做定位，其余动作用本地模板。":External?"沿用导入的动作，在本机核对双眼。":Local?"在本机识别双眼和前肢，不发送图片。":
                "只发送裁剪后的立绘和动作要求。";
            var form=Btn(Model.Configured?"模型设置":"配置视觉模型","model",EditModel);
            var modelRow=IconRow(null,Text(title,14,"Ink",true),form,110);
            left.Children.Add(modelRow);left.Children.Add(Text(detail,13,top:3,bottom:9));
            var method=Flow();
            if(!Local)Append(method,Btn("用本地模板","local",()=>{InvalidatePlan();Local=true;Notice("");Show();}));
            if(Model.Configured && (Local||External))Append(method,Btn("用视觉模型","ai",()=>{InvalidatePlan();Local=false;Notice("");Show();}));
            var import=Btn("导入方案…","import",()=>Open(true));
            import.IsEnabled=Photo!=null;
            Append(method,import);
            if(Photo!=null && Plan!=null)Append(method,Btn("调整定位","adjust",()=>{Editing=true;Notice("");Show();}));
            if(Plan!=null && !Complete)
            {
                var fill=Btn("其余动作用模板","fill",FillMotions);
                fill.ToolTip="保留已试过的动作和定位，其他动作在本机补齐。";
                Append(method,fill);
            }
            left.Children.Add(method);
            left.Children.Add(Rule(13));
            var choices=Repertoire.All.OrderByDescending(c=>c.Id=="a053").ToArray();
            var choose=RoleChoice("试做或播放的动作","press.motion",choices.Select(c=>c.Title+"　"+c.Id).ToArray(),Array.FindIndex(choices,c=>c.Id==ClipId));
            choose.MaxDropDownHeight=290;
            var scope=RoleChoice("整包范围","press.scope",["完整 · 106 段","日常 · 18 段"],Short?1:0);
            choose.SelectionChanged+=(_,_)=>{
                if(choose.SelectedIndex>=0 && list.IsAncestorOf(choose))
                {ClipId=choices[choose.SelectedIndex].Id;Position=0;Stopped=false;Show();}
            };
            scope.SelectionChanged+=(_,_)=>{if(scope.SelectedIndex>=0 && list.IsAncestorOf(scope)){Short=scope.SelectedIndex==1;Show();}};
            var rightSelect=FieldLabel("整包范围",scope);
            left.Children.Add(new Pair(FieldLabel("动作",choose),rightSelect,153,9));
            var visual=CanvasCard();
            var scene=new Pair(left,visual,285,20,true){VerticalAlignment=VerticalAlignment.Center};
            Name(scene,"立绘与动作","press.setup");
            var work=Stack(scene);
            work.Children.Add(Rule(14));
            if(Active!=null)
            {
                left.IsEnabled=false;visual.IsEnabled=false;
                work.Children.Add(IconRow(null,Stack(result,progress),Btn("停止","cancel",()=>{
                    Active?.Cancel();Notice("正在停止…");
                }),150));
            }
            else
            {
                string mode=Short?"core":"all";
                var sample=Btn("试做一个动作","sample",()=>Produce(true),Photo!=null && Output==null);
                var all=Btn("生成整包","build",()=>Produce(false),Photo!=null && Output!=null);
                var actions=Flow(sample,all);
                sample.IsEnabled=Photo!=null && (!External || Ready(ClipId));
                all.IsEnabled=Photo!=null && (!External || Complete);
                
                var cost=Text(External && !Ready(ClipId)?"方案中没有此动作，可用模板补齐。":Local||External?"":Request(ClipId) && Request(mode)?"试做或整包各请求 1 次":
                    Request(mode)?"试做用已存定位 · 整包再请求 1 次":Request(ClipId)?"换动作需请求 1 次":"复用定位，不再请求模型",12);
                if(!Local && !External)cost.ToolTip="同一立绘和配置下，已取得的动作参数可复用。";
                work.Children.Add(cost.Text.Length>0?new Pair(actions,cost,228,10):actions);
                work.Children.Add(result);
                if(Output is { } output)
                {
                    var row=Flow(Btn("打开文件夹","open",Browse));
                    if(Tested is "core" or "all")Append(row,Btn("换上这套动画","use",Use,true));
                    work.Children.Add(Rule(11));
                    var path=Text(Path.GetFileName(output.Folder),12);
                    path.TextWrapping=TextWrapping.NoWrap;path.TextTrimming=TextTrimming.CharacterEllipsis;path.ToolTip=output.Folder;
                    work.Children.Add(IconRow(null,Stack(Text(Tested is "core" or "all"?"成品目录":"样片 · "+output.Results[0].Title,14,"Ink",true),path),row,136));
                }
            }
            list.Children.Add(Paper(work,18));
            if(Active==null)
            {
                var change=Btn("更改位置…","output",()=>Folder(false));
                var where=Text(Destination,12);where.ToolTip=Destination;
                where.TextTrimming=TextTrimming.CharacterEllipsis;where.TextWrapping=TextWrapping.NoWrap;
                list.Children.Add(Paper(IconRow(null,Stack(Text("保存到",13,"Ink",true),where),change,148),14));
                if(Photo==null)list.Children.Add(Text("用 Codex 制作时，先导出工具，再把立绘和《给 Codex 的制作指令》交给它。",12,bottom:8));
            }
        }

        FrameworkElement ModelSettings()
        {
            var url=ModelField("视觉服务地址","press.address",Address,600);
            var name=ModelField("视觉模型 ID","press.name",ModelName,180);
            var key=new PasswordBox{Padding=new Thickness(9,7,9,7),MaxLength=1024};
            if(!SystemParameters.HighContrast)key.Style=Chrome.Get("TideSecret");
            Name(key,"动画模型密钥","press.key");
            string old=Model.Endpoint;
            var help=Text("",12,top:6,bottom:8);
            void Note()
            {
                bool same=false;
                try{same=FrameModel.Route(url.Text)==old;}catch(InvalidDataException){}
                help.Text=Model.Token.Length>0?(same?"留空沿用已保存的密钥。":"服务地址已变更，请填写新服务的密钥。"):"服务不需要密钥时留空。";
            }
            Note();
            url.TextChanged+=(_,_)=>{Address=url.Text;Note();};
            name.TextChanged+=(_,_)=>ModelName=name.Text;
            var save=Btn("保存动画模型","save",()=>{
                try{Commit(FrameModel.Create(Model,url.Text,name.Text,key.Password,false));key.Clear();}
                catch(Exception ex){help.Text=Problem(ex);help.SetResourceReference(TextBlock.ForegroundProperty,"Amber");}
            },true);
            var cancel=Btn("取消","cancelModel",()=>{key.Clear();ShowModel=false;Show();});
            var actions=Flow(save,cancel);
            if(Model.Token.Length>0)Append(actions,Btn("清除密钥","clearKey",()=>{Commit(Model with {Token=""});key.Clear();Notice("已清除动画模型密钥。");}));
            var pane=Stack(Text("动画模型",16,"Ink",true),
                Text("模型须支持 Chat Completions 图片输入，不要求生成图片。",13,top:4,bottom:10),
                FieldLabel("服务地址",url),Text("例如 https://example.org/v1，或本机 http://127.0.0.1:11434/v1。",12,top:4,bottom:9),
                FieldLabel("视觉模型 ID",name),Text("请从服务方的模型列表复制完整名称。",12,top:4,bottom:9),
                FieldLabel("API 密钥",key),help,actions);
            Name(pane,"动画模型设置","press.settings");
            return Paper(pane);
        }

        static BitmapSource Source(byte[] data)
        {
            using var stream=new MemoryStream(data,false);
            var bmp=new PngBitmapDecoder(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
            bmp.Freeze();return bmp;
        }
        FrameworkElement CanvasCard()
        {
            var image=new Image{Width=212,Height=212,Stretch=Stretch.Uniform};
            var empty=Stack(new Motif("boat",60){Width=60,Height=60,HorizontalAlignment=HorizontalAlignment.Center},
                Text("把立绘拖到这里",13,"Ink",true,14));
            empty.HorizontalAlignment=HorizontalAlignment.Center;
            var canvas=new Grid{Width=212,Height=212};
            canvas.Children.Add(image);
            if(Photo==null)canvas.Children.Add(empty);
            void Color()
            {
                if(Photo==null)canvas.SetResourceReference(Panel.BackgroundProperty,"Paper");
                else canvas.Background=new SolidColorBrush(DarkCanvas?System.Windows.Media.Color.FromRgb(32,46,58):System.Windows.Media.Color.FromRgb(238,244,239));
            }
            Color();
            Name(image,"动画预览","press.preview");
            var pad=Paper(canvas,5);pad.HorizontalAlignment=HorizontalAlignment.Center;
            pad.Margin=new Thickness(0,0,0,6);
            pad.AllowDrop=true;
            pad.DragOver+=(_,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
            pad.Drop+=(_,e)=>{
                e.Handled=true;
                if(Active!=null || ShowModel || !Here)return;
                if(e.Data.GetData(DataFormats.FileDrop) is string[] {Length:1} files)
                {
                    if(string.Equals(Path.GetExtension(files[0]),".json",StringComparison.OrdinalIgnoreCase))Import(files[0]);
                    else SelectImage(files[0]);
                }
                else Notice("一次只能选择一张立绘。",true);
            };
            var stack=Stack(pad);
            stack.HorizontalAlignment=HorizontalAlignment.Center;
            if(Photo==null)return stack;
            if(Output is not { } output || output.Results.FirstOrDefault(x=>x.Id==ClipId) is not { } film)
            {
                image.MaxWidth=176;image.MaxHeight=176;
                image.Source=Source(Photo.Reference);
                var caption=Text("原画预览",12);caption.HorizontalAlignment=HorizontalAlignment.Center;stack.Children.Add(caption);
                return stack;
            }
            var frames=new BitmapSource?[film.Count];
            var clean=new BitmapSource?[film.Count];
            bool solo=false;
            Rig? live=null;
            var clip=Repertoire.One(film.Id);
            BitmapSource ActorFrame(int index)
            {
                if(clean[index] is { } cached)return cached;
                live??=new Rig(output.Binding!);
                using var bitmap=live.Frame(clip,index,true);
                var px=PetNest.Frames.Portrait.Read(bitmap);
                var src=BitmapSource.Create(bitmap.Width,bitmap.Height,96,96,PixelFormats.Pbgra32,null,px,bitmap.Width*4);
                src.Freeze();
                return clean[index]=src;
            }
            var timer=new DispatcherTimer(DispatcherPriority.Background,host.Dispatcher){Interval=TimeSpan.FromMilliseconds(film.Ms)};
            var number=Text("",12);
            var seek=new Slider{Minimum=1,Maximum=film.Count,Value=Position+1,Width=212,Height=26,TickFrequency=1,
                SmallChange=1,LargeChange=5,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Margin=new Thickness(0,0,0,4)};
            if(!SystemParameters.HighContrast)seek.Style=Chrome.Get("SailGauge");
            Name(seek,"拖动查看每一帧","press.seek");
            seek.ToolTip="拖动查看动作，也可用左右方向键逐帧检查。";
            stack.Children.Add(seek);
            bool fault=false,closeup=false;
            Int32Rect focus=default;
            int blinkFrame=-1;
            if(output.Blinks && output.Applied is {Eyes:{Length:2} pair} plan && Photo is { } art)
            {
                double amount=0;
                for(int i=0;i<film.Count;i++)
                {
                    var time=Pose.At(clip,plan,i/(double)film.Count);
                    double shut=output.Binding?.Actor is { } doll?new Act(doll,clip,time).Close:time.Close;
                    if(shut<=amount)continue;
                    amount=shut;blinkFrame=i;
                }
                var bounds=art.Bounds;
                int size=(int)Math.Clamp(96+bounds.Width*Math.Abs(pair[1][0]-pair[0][0]),144,248);
                int left=(int)(bounds.Left+bounds.Width*pair.Average(a=>a[0]))-size/2;
                int top=(int)(bounds.Top+bounds.Height*pair.Average(a=>a[1]))-size/2;
                int max=PetNest.Frames.Portrait.Side-size;
                focus=new Int32Rect(Math.Clamp(left,0,max),Math.Clamp(top,0,max),size,size);
            }
            void Play(int n)
            {
                if(fault)return;
                Position=(n+film.Count)%film.Count;
                try
                {
                    string file=Path.Combine(output.Folder,"animations",film.Id,$"frame_{Position}_{film.Ms}.png");
                    var frame=solo?ActorFrame(Position):(frames[Position]??=Source(File.ReadAllBytes(file)));
                    image.Source=closeup?new CroppedBitmap(frame,focus):frame;
                    number.Text=$"{Position+1}/{film.Count}";
                    seek.Value=Position+1;
                }
                catch(Exception){timer.Stop();fault=true;Notice("找不到预览帧。请检查输出目录。",true);}
            }
            void Sync()
            {
                timer.IsEnabled=!Stopped && !fault && image.IsVisible && Here && Active==null && !ShowModel;
            }
            image.IsVisibleChanged+=(_,_)=>Sync();
            image.Unloaded+=(_,_)=>timer.Stop();
            timer.Tick+=(_,_)=>{if(Quiet(host) || !Here){timer.Stop();return;}Play(Position+1);};
            stopPlay=timer.Stop;
            Play(Position);
            Button pause=null!;
            pause=Btn(Stopped?"播放":"暂停","pause",()=>{
                Stopped=!Stopped;ButtonText(pause,Stopped?"播放":"暂停","press.pause");Sync();
            });
            void Seek(int frame)
            {
                Stopped=true;Sync();ButtonText(pause,"播放","press.pause");Play(frame);
            }
            seek.ValueChanged+=(_,e)=>{
                int frame=(int)Math.Round(e.NewValue)-1;
                if(frame!=Position)Seek(frame);
            };
            var step=Btn("下一帧","next",()=>Seek(Position+1));
            var theme=Btn("换底色","backdrop",()=>{DarkCanvas=!DarkCanvas;Color();});
            WrapPanel row;
            if(blinkFrame>=0)
            {
                Button zoom=null!;
                zoom=Btn("看眨眼","face",()=>{
                    closeup=!closeup;
                    ButtonText(zoom,closeup?"看全身":"看眨眼","press.face");
                    if(closeup)Seek(blinkFrame);else Play(Position);
                });
                zoom.ToolTip="放大表情，暂停在眼睑合拢的一帧";
                row=Flow(pause,step,zoom,theme);
                foreach(var b in new[]{pause,step,zoom,theme}){b.MinWidth=0;b.Padding=new Thickness(5,4,5,4);}
            }
            else row=Flow(pause,step,theme);
            row.HorizontalAlignment=HorizontalAlignment.Center;
            stack.Children.Add(row);
            number.HorizontalAlignment=HorizontalAlignment.Center;
            Name(number,"帧序号","press.counter");
            if(output.Binding!=null)
            {
                var hide=new CheckBox{Content="隐藏道具",IsChecked=false,FontSize=12,VerticalAlignment=VerticalAlignment.Center};
                Name(hide,"隐藏道具","press.solo");
                if(!SystemParameters.HighContrast)hide.Style=Chrome.Get("IsleWeekly");
                hide.ToolTip="只看角色动作，不改动已生成的动画包。";
                hide.Click+=(_,_)=>{solo=hide.IsChecked==true;Play(Position);};
                number.VerticalAlignment=VerticalAlignment.Center;
                var bar=Flow(number,hide);bar.HorizontalAlignment=HorizontalAlignment.Center;
                stack.Children.Add(bar);
            }
            else stack.Children.Add(number);
            return stack;
        }
    }
}
