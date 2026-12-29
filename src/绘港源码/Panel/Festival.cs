using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Contracts;
using PetNest.Domain;

namespace PetNest.Harbor;

// 进阶赛以本局已有棋盘为种子。切换页面和暂停不会洗牌，也不改变存档里的行动顺序。
internal static class Festival
{
    internal static readonly string[] Stars=["北","岸","灯","海","舟","风","湾","石","云"];
    internal static readonly string[] Colors=["红","蓝","黄","青","紫","橙"];
    internal static readonly string[] Signs=["圆形","三角","菱形","星形","方形","十字"];
    internal static string Rule(string kind)=>kind switch
    {
        "palette"=>"看题目选颜色或形状。每组三面旗，选错重配这一组。",
        "beats"=>"看谱敲完第一轮，第二轮凭记忆重奏。",
        "shelf"=>"按 A、B、C 的顺序排。放错一本，重排这一架。",
        "puzzle"=>"藏起编号，对照小图拼回旅途风景。",
        "sky"=>"点亮第一颗星后航线收起。连错就从起点重走。",
        _=>""
    };
    internal static int Sign(Board b,int hue)=>(hue+1+(b.Tiles[0]+b.Progress/2)%5)%6;
    internal static string Flag(Board b,int hue)=>Colors[hue]+" · "+Signs[Sign(b,hue)];
    internal static string Order(Board b)
    {
        int n=b.Path[b.Progress];
        return b.Progress%2==0?"按颜色　"+Colors[n]+"色":"按形状　"+Signs[Sign(b,n)];
    }

    internal static string Shelf(Board b,int id)
    {
        int j=id/3*3;
        int[] row=[b.Tiles[j],b.Tiles[j+1],b.Tiles[j+2]];
        Array.Sort(row);
        int serial=11+7*row[id%3]+(b.Tiles[(j+4)%9]+id)%7;
        return $"{(char)('A'+id/3)}-{serial:00}";
    }

    internal static string Route(Board game,int index)=>string.Join(" → ",game.Path.Skip(index).Select(n=>Stars[n]));
}

internal sealed class FlagArt(int hue,int sign): FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        if(ActualHeight<=0 || ActualWidth<=0)return;
        var d=new Drawing(dc);
        string ink=new[]{"#D43A3A","#2F69BE","#FFCD36","#27B3A9","#9F5ABE","#F3873F"}[hue];
        d.Fit(ActualWidth/56,ActualHeight/44);
        d.Box(7,4,43,30,ink,3,Drawing.Navy,1.5);
        d.Line(6,2,6,41,"#A77040",3);
        d.Dot(6,3,2.75,"#FFC862",Drawing.Navy,1);
        if(sign==0)d.Dot(29,19,9,Drawing.Cream,Drawing.Navy,1.4);
        else if(sign==4)d.Box(21,11,16,16,Drawing.Cream,1,Drawing.Navy,1.4);
        else d.Path(sign switch
        {
            1=>"M29,9 L39,27 19,27 Z",
            2=>"M29,8 L40,19 29,30 18,19 Z",
            3=>"M29,8 L32,15 40,16 34,21 36,29 29,25 22,29 24,21 18,16 26,15 Z",
            _=>"M26,9 H32 V16 H39 V22 H32 V29 H26 V22 H19 V16 H26 Z"
        },Drawing.Cream,Drawing.Navy,1.4);
        d.End();
    }
}

internal sealed class ScenicKey(string spot):FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<=0 || ActualHeight<=0)return;
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize),5,5));
        var d=new Drawing(dc);
        var h=ActualHeight/144;
        double half=ActualWidth/h/2;
        dc.PushTransform(new MatrixTransform(h,0,0,h,ActualWidth/2,0));
        d.Shoreline(spot,(int)(half+2),true);
        dc.Pop();
        dc.Pop();
    }
}

public sealed partial class HarborPanel
{
    bool Plus=>book.Tides.Festival;
    Dictionary<string,int> BestTimes=>Plus?book.Tides.Overtime:book.Tides.Races;
    Dictionary<int,int> Bars=>Plus?book.Tides.Encore:book.Tides.Rhythm;
    void Races()
    {
        var tabs=new WrapPanel();
        void Mode(string label,bool value)
        {
            string id=value?"races.plus":"races.classic";
            tabs.Children.Add(Filter(label,Plus==value,()=>
            {
                if(Plus==value || pet.Game!=null)return;
                book.SetFestival(value);Refresh(true,id);
            },id));
        }
        Mode("标准",false);Mode("进阶",true);
        Add(new Pair(Section("计时游戏　每局 60 秒"),tabs,204){Margin=new Thickness(0,0,0,6)});
    }

    void RaceCard(Board game,UniformGrid layout,string? scene)
    {
        if(layout.Parent is not Border owner)return;
        int index=list.Children.IndexOf(owner)-1;
        if(index<0 || game.Kind=="beats")return;
        string head="",sub="";
        FrameworkElement? extra=null;
        switch(game.Kind)
        {
            case "palette":
                int next=game.Path[game.Progress];
                head=Plus?Festival.Order(game):"找出　"+Festival.Colors[next]+"色"+Festival.Signs[next];
                sub=Plus?"每两题换图案。选错要重配这组三面旗。":"三色一组，选错从本组开头重来。";
                var line=new WrapPanel();
                for(int i=0;i<game.Path.Length;i++)
                {
                    var item=Text(i<game.Progress?"✓":Plus?i%2==0?"色":"形":Festival.Colors[game.Path[i]],13,
                        i==game.Progress?"White":i<game.Progress?"Mint":"Hint",true);
                    item.TextAlignment=TextAlignment.Center;
                    var chip=new Border{Child=item,Width=26,Height=26,CornerRadius=new CornerRadius(6),Padding=new Thickness(0,3,0,0),Margin=new Thickness(2)};
                    chip.SetResourceReference(Border.BackgroundProperty,i==game.Progress?"ActionFill":i<game.Progress?"Frost":"CanvasFill");
                    line.Children.Add(chip);
                }
                extra=line;
                break;
            case "sky":
                bool hidden=Plus && game.Progress>0;
                head=hidden?"已连接　"+string.Join(" → ",game.Path.Take(game.Progress).Select(n=>Festival.Stars[n])):
                    "航线　"+Festival.Route(game,game.Progress);
                sub=!Plus?"按航线点星，连错回起点。":hidden?"凭记忆继续，连错回起点。":"点亮第一颗星后航线收起，连错会再显示。";
                if(hidden)
                {
                    Button peek=null!;
                    peek=Cmd("看一眼",()=>
                    {
                        peek.Content=Festival.Route(game,game.Progress);
                        Name(peek,"剩余航线 "+peek.Content,"time.peek");
                        peek.IsEnabled=false;
                    },id:"time.peek");
                    peek.ToolTip="显示到下一次连星";
                    extra=peek;
                }
                break;
            case "shelf":
                head=Plus?"书架　"+(char)('A'+game.Progress/3)+"　·　第 "+(game.Progress%3+1)+" 本":$"找出　A{game.Progress+1:00}";
                sub=Plus?"同架从小到大，放错重排这一架。":"从 A01 排到 A09，每层三本，放错重排本层。";
                break;
            case "puzzle":
                head=game.Theme;
                sub=Plus?"按小图复原。拖动或点两块交换。":"按编号拼回原图。拖动或依次点两块交换。";
                if(game.Selected>=0)sub="已选好一块，再点另一块交换。";
                extra=new ScenicKey(scene??"islet"){Width=160,Height=49};
                break;
        }
        bool missed=pet.Current?.Key==missedRun && correction!=null;
        if(missed)sub=correction!;
        var content=Stack(Text(head,16,"Ink",true),Text(sub,13,missed?"Amber":"Hint",false,3));
        Name(content,head+"。"+sub,"race.cue");
        list.Children.RemoveAt(index);
        list.Children.Insert(index,Paper(extra==null?(UIElement)content:new Pair(content,extra,210),12));
    }
}
