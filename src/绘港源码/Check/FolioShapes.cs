using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Frames;
using PetNest.Harbor;
using RigMap=PetNest.Frames.Map;
using Maker=PetNest.Frames.Press;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 两个独立的离屏几何样本，覆盖宽体、窄体、悬浮、无手脚和有损压缩的纯色底图。
    static byte[] Signal(bool wide,bool matte,bool broken=false)
    {
        var visual=new DrawingVisual();
        var w=wide?624:244;
        var h=wide?240:660;
        using(var g=visual.RenderOpen())
        {
            Brush C(string color)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+color));
            var ink=C("1B3656");
            var frame=new Pen(ink,7){LineJoin=PenLineJoin.Round};
            void Oval(double x,double y,double a,double b,string fill,bool edge=true)=>g.DrawEllipse(C(fill),edge?frame:null,new(x,y),a,b);
            void Box(double x,double y,double a,double b,string fill,int radius=10,bool edge=true)=>g.DrawRoundedRectangle(C(fill),edge?frame:null,new(x,y,a,b),radius,radius);
            if(matte)g.DrawRectangle(Brushes.White,null,new Rect(0,0,w,h));
            if(broken)
            {
                if(matte)g.DrawRectangle(new LinearGradientBrush(Colors.Gold,Colors.OliveDrab,45),null,new Rect(0,0,w,h));
            }
            else if(wide)
            {
                g.DrawGeometry(C("ECB266"),frame,Geometry.Parse("M 491,113 L 581,63 Q 603,54 587,83 L 571,115 L 589,148 Q 603,178 576,167 L 492,132 Z"));
                Box(202,143,183,48,"DA743C",24);
                Oval(283,113,246,69,"407E98");
                Oval(274,114,194,64,"81CEE3");
                Oval(273,119,152,58,"FFE5BA");
                for(int i=0;i<2;i++)
                {
                    Oval(212+120*i,117,13,16,"203645",false);
                    Oval(215+120*i,111,4,5,"FFFFFF",false);
                }
                Oval(279,136,12,6,"954631",false);
                Box(106,73,86,10,"FFF0CA",4,false);Box(361,74,76,8,"FFF0CA",4,false);
            }
            else
            {
                Box(75,400,25,199,"44827D");Box(141,400,25,199,"44827D");
                Box(54,572,54,38,"204B69");Box(130,572,54,38,"204B69");
                Box(20,280,33,154,"E89D4A",16);Box(191,280,33,154,"E89D4A",16);
                Box(49,237,147,225,"237779",30);
                Box(75,280,92,108,"FAEDC1",14);
                Oval(121,327,28,28,"EF714D");
                Box(112,55,16,73,"EAB766");
                Oval(120,48,22,22,"E97054");
                Box(28,102,187,157,"E87552",44);
                Box(47,126,150,100,"FFF5CF",42);
                for(int i=0;i<2;i++)
                {
                    Oval(87+70*i,172,12,19,"1D3344",false);
                    Oval(91+70*i,165,4,4,"FFFFFF",false);
                }
            }
        }
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
        BitmapEncoder codec=matte?new JpegBitmapEncoder{QualityLevel=93}:new PngBitmapEncoder();
        codec.Frames.Add(BitmapFrame.Create(bmp));
        using var buffer=new MemoryStream();codec.Save(buffer);return buffer.ToArray();
    }

    void OtherShapes()
    {
        string Store(string file,byte[] image)
        {
            string path=Path.Combine(folder,file);File.WriteAllBytes(path,image);return path;
        }
        foreach(bool matte in new[]{false,true})
        {
            string sample=Store(matte?"杂色.jpg":"空白.png",Signal(true,matte,true));
            try{Portrait.Load(sample);throw new Exception("invalid art accepted");}catch(InvalidDataException){}
        }
        foreach(bool wide in new[]{false,true})
        {
            string name=wide?"浮舟":"信标";
            var img=Portrait.Load(Store(name+(wide?".png":".jpg"),Signal(wide,!wide)));
            Require(img.Removed!=wide && (img.Bounds.Width>img.Bounds.Height)==wide,name+" crop");
            var map=wide ?
                RigMap.Local with {Head=[.43,.48,.29,.4],Eyes=[[.316,.492,.028,.13],[.528,.492,.028,.13]],Tail=[.934,.495,.077,.344],Mouth=[.433,.616,.025,.058],Nature="glide"}:
                RigMap.Local with {Head=[.50,.265,.44,.14],Eyes=[[.336,.251,.065,.039],[.67,.251,.065,.039]],Hands=[[.09,.64,.085,.072],[.91,.64,.085,.072]],Feet=[[.309,.96,.135,.039],[.669,.96,.135,.039]],Tail=[.5,.04,.09,.041]};
            var core=Maker.Render(img,RigMap.Parse(map.Save()),"core",Path.Combine(folder,name));
            Require(core.Total==1092 && core.Results.All(s=>s.Peak>0),name+" incomplete");
            Require(core.Style==(wide?"摆尾":"前肢联动"),name+" invalid anatomy: "+core.Style);
            var check=HarborPanel.CheckAnimation(core.Folder);
            Require(check.Menu.Count==18 && check.Read("a053")!.Frames.Length==80,"player rejected "+name);
            Console.WriteLine("PASS "+name+" matte="+img.Removed+" "+img.Bounds+" "+core.Summary);
        }
    }
}
