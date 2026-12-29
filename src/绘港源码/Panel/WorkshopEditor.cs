using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PetNest.Frames;
using RigMap=PetNest.Frames.Map;
using Rectangle=System.Windows.Shapes.Rectangle;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    internal sealed partial class FrameStudio
    {
        static readonly string[] PartsOfFace=["头部","画面左眼","画面右眼","嘴","左手或前爪","右手或前爪","左脚","右脚","尾巴或发梢"];
        double[]?[]? draft;
        int region;
        bool draftBlink;
        int draftStage;

        // 在裁去空白的参考图上框选，位置和大小按主体比例保存，与屏幕缩放无关。
        FrameworkElement Editor(PetNest.Frames.Portrait photo,RigMap plan)
        {
            double[]? Side(double[][]? pair,int i)=>pair switch
            {
                {Length:2}=>pair.OrderBy(p=>p[0]).ElementAt(i),
                {Length:1} when (pair[0][0]<.5?0:1)==i=>pair[0],
                _=>null
            };
            if(draft==null)
            {
                draftBlink=plan.Eyes is not {Length:0};
                draftStage=plan.Stage switch {"hands"=>1,"soft"=>2,_=>0};
            }
            var areas=draft??=[plan.Head,Side(plan.Eyes,0),Side(plan.Eyes,1),plan.Mouth,Side(plan.Hands,0),Side(plan.Hands,1),Side(plan.Feet,0),Side(plan.Feet,1),plan.Tail];
            var bmp=Source(photo.Reference);
            double ratio=336d/Math.Max(bmp.PixelWidth,bmp.PixelHeight);
            double w=ratio*bmp.PixelWidth,h=ratio*bmp.PixelHeight;
            var picture=new Image{Source=bmp,Width=w,Height=h,Stretch=Stretch.Fill};
            var pad=new Canvas{Background=new SolidColorBrush(Color.FromRgb(236,242,241)),Width=w,Height=h,Cursor=Cursors.Cross,ClipToBounds=true};
            Name(pad,"在角色上拖出定位框","press.regions");
            var pick=RoleChoice("角色部位","press.part",PartsOfFace,region);
            var description=Text("",13,top:6,bottom:10);
            var style=RoleChoice("动作方式","press.style",["自动识别","按掌心绑定","轻动态"],draftStage);
            var hint=Text("",12,top:4,bottom:10);
            void UpdateChoice()
            {
                hint.Text=draftStage switch
                {
                    1=>"正面站姿、双手分开时使用。框住手掌，不含袖口。",
                    2=>"保留原画里的手臂，只做小幅动作。",
                    _=>"自动识别双手、前肢或鱼尾。抱着物品或双臂交叉时，建议选「轻动态」。"
                };
            }
            UpdateChoice();
            style.SelectionChanged+=(_,_)=>{
                if(style.SelectedIndex<0)return;
                draftStage=style.SelectedIndex;UpdateChoice();
            };
            var blink=new CheckBox{Content="自动眨眼",IsChecked=draftBlink,FontSize=13,VerticalAlignment=VerticalAlignment.Center};
            if(!SystemParameters.HighContrast)blink.Style=Chrome.Get("IsleWeekly");
            Name(blink,"自动眨眼","press.blink");
            blink.ToolTip="只在能辨认双眼时眨眼。关闭后不改动眼睛。";
            Button remove=null!;
            remove=Btn("去掉这个部位","removePart",()=>{
                areas[region]=null;
                if(region is 1 or 2 && areas[1]==null && areas[2]==null){draftBlink=false;blink.IsChecked=false;}
                Repaint();
            });
            Rectangle Box(double x,double y,double width,double height,bool focus)
            {
                var rect=new Rectangle{Width=width,Height=height,IsHitTestVisible=false,
                    Stroke=focus?Brushes.DarkOrange:Brushes.Teal,StrokeThickness=focus?2.7:1.6,
                    Fill=new SolidColorBrush(focus?Color.FromArgb(43,240,160,45):Color.FromArgb(30,0,130,109))};
                Canvas.SetLeft(rect,x);Canvas.SetTop(rect,y);pad.Children.Add(rect);
                return rect;
            }
            void Repaint()
            {
                pad.Children.Clear();pad.Children.Add(picture);
                for(int i=0;i<areas.Length;i++)
                    if((draftBlink || i is not (1 or 2)) && areas[i] is { } a)Box((a[0]-a[2])*w,(a[1]-a[3])*h,2*a[2]*w,2*a[3]*h,i==region);
                remove.IsEnabled=region!=0 && areas[region]!=null;
                description.Text=region switch
                {
                    0=>"框住头和脸。没有脸时，框住主要摆动的部分。",
                    1 or 2=>"框住眼睑，避开眉毛。识别不清时保留原画表情。",
                    3=>"框住嘴，标出进食或说话的位置。",
                    4 or 5=>"只框手、前爪或鳍的末端，不要圈进躯干。",
                    6 or 7=>"框住脚掌和脚底，避开小腿。",
                    _=>"选择会跟着动作摆动的末端。"
                };
                if(areas[region]==null)description.Text="尚未标记。"+description.Text;
            }
            Repaint();
            blink.Click+=(_,_)=>{draftBlink=blink.IsChecked==true;Repaint();};
            pick.SelectionChanged+=(_,_)=>{if(pick.SelectedIndex>=0){region=pick.SelectedIndex;Repaint();}};
            Point start=default;
            Rectangle? line=null;
            Rect Bounds(Point p)=>new(start,new Point(Math.Clamp(p.X,0,w),Math.Clamp(p.Y,0,h)));
            pad.MouseLeftButtonDown+=(_,e)=>
            {
                start=e.GetPosition(pad);line=Box(start.X,start.Y,0,0,true);
                pad.CaptureMouse();e.Handled=true;
            };
            pad.MouseMove+=(_,e)=>{
                if(!pad.IsMouseCaptured || line==null)return;
                var rect=Bounds(e.GetPosition(pad));Canvas.SetLeft(line,rect.X);Canvas.SetTop(line,rect.Y);line.Width=rect.Width;line.Height=rect.Height;
            };
            pad.MouseLeftButtonUp+=(_,e)=>{
                if(!pad.IsMouseCaptured || line==null)return;
                var rect=Bounds(e.GetPosition(pad));line=null;pad.ReleaseMouseCapture();e.Handled=true;
                double rx=rect.Width/(w*2),ry=rect.Height/(h*2);
                double min=region==0?.035:region==8?.008:.004,max=region switch{0=>.8,1 or 2=>.19,3=>.2,8=>.52,_=>.38};
                if(rx<min || ry<min || rx>max || ry>max)
                {
                    Repaint();description.Text="框得"+(rx<min||ry<min?"太小":"太大")+"了，请沿这个部位重新拖一个框。";return;
                }
                if(region is 1 or 2){draftBlink=true;blink.IsChecked=true;}
                areas[region]=[rect.X/w+rx,rect.Y/h+ry,rx,ry];Repaint();
            };
            pad.LostMouseCapture+=(_,_)=>{if(line!=null){line=null;Repaint();}};
            double[][] Two(int n)=>areas.Skip(n).Take(2).OfType<double[]>().ToArray();
            RigMap Update()=>plan with{Stage=draftStage switch{1=>"hands",2=>"soft",_=>"auto"},Head=areas[0],Eyes=!draftBlink?[]:areas[1]==null && areas[2]==null?null:Two(1),Mouth=areas[3],Hands=Two(4),Feet=Two(6),Tail=areas[8]};
            var save=Btn("应用定位","accept",()=>{
                if(draftStage==1)
                {
                    var test=Update();
                    if(test.Hands?.Length!=2 || new Skeleton(photo,test).Actor is not {Paddles:false,Swim:false})
                    {
                        region=areas[4]==null?4:5;pick.SelectedIndex=region;Repaint();
                        description.Text="掌心需在脸下方，一左一右，各框一次。";
                        return;
                    }
                }
                Plan=RigMap.Parse(Update().Save());Editing=false;draft=null;Output=null;Tested=null;Position=0;Stopped=false;
                Notice("定位已更新。请试做一个动作。");Show();
            },true);
            var cancel=Btn("取消","discard",()=>{Editing=false;draft=null;Notice("");Show();});
            var export=Btn("保存方案…","planFile",()=>{
                var dialog=new Microsoft.Win32.SaveFileDialog{Title="保存动作方案",FileName="rig.json",Filter="动作方案|*.json",AddToRecent=false};
                if(dialog.ShowDialog(host)==true)AtomicBytes(dialog.FileName,System.Text.Encoding.UTF8.GetBytes(Update().Save()));
            });
            var group=Stack(Text("调整定位",16,"Ink",true),Text("选部位，再在图上拖出方框。左右以画面为准。",13,top:4,bottom:11),
                FieldLabel("动作方式",style),hint,pick,description,Flow(remove,export,blink),Rule(12),Flow(save,cancel));
            var viewer=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=pad,MaxWidth=336,MaxHeight=336,HorizontalAlignment=HorizontalAlignment.Center};
            return Paper(new Pair(group,viewer,204,18,true));
        }
    }
}
