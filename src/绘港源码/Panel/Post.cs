using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PetNest.Harbor;

internal sealed class PostalPrint(Ticket card, int firstDay, string author, int seal) : FrameworkElement
{
    public static readonly string[] Labels = ["潮纹", "山茶", "北辰"];
    public static readonly string[] Inks = ["#135E74","#A83E27","#433F78"];
    static readonly string[] Notes =
    [
        "月牙形的缺口是这条线的记号。哪天从山那边回来，凭它还能换一趟短驳。",
        "箱主后来寄了张照片。那只箱子打开来，里面是给外孙做的半座木头车站。",
        "末班车照例空着头一排。今天收车，有人把一小撮白毛仔细扫进了失物袋。",
        "那株矮了半截的苗，翻盆才看见，根已经绕了两圈。给它换了只深盆。",
        "早上沿着银线找了一圈。蜗牛没啃嫩叶，倒把写着自己名字的纸签吃掉了。",
        "你们那一格的种子醒了。它先把土顶出一道细缝，过了两天才肯探头。",
        "浮灯底下刻了船名，有一盏写着我父亲的姓。老船拆了快十年了。",
        "雾散以后，那只铃还在响。我把它卸下来，挂在了进塔的第一扇门上。",
        "你们走后我才发现锅底还沉着两枚蛤蜊。下回吃饭，碗要再大一号。",
        "司机每天都来买一样重的面包。问过才知道，另一半要留给对开的那趟车。",
        "纸袋没舍得扔。我沿着折痕把它裁开，正好够垫在窗边的三只陶盆底下。",
        "码头那张长桌借了出去。还回来时，桌角多了一把用铅笔画的餐叉。",
        "我把末尾的音多留了一拍。你若经过琴房，推门之前，先在窗边听一会儿。",
        "今早的汽笛低了半个音。原来是艘新船，连船头刷的蓝也跟昨天不一样。",
        "下楼数了数，十六级台阶。最后一行谱子不必补了，正好留给脚步声。",
        "翻到照片背面，才知道老站台比现在长得多。桥下那排石墩原来是它的地基。",
        "那张借书卡上，最后一行写着花房的地址。书还了，夹在里面的叶子倒留到了今天。",
        "薄册子有人来借了。我问他看到哪一页，他说，先读了夹在中间的书签。"
    ];
    public int Number { get; } = Array.IndexOf(Letters.Street,card.Place)*3+card.Chapter;
    public string Note => Notes[Number];
    public int Mark { get; private set; } = seal;
    public bool Reverse { get; private set; }

    public void Turn()
    {
        Reverse=!Reverse;
        InvalidateVisual();
        if(!IsVisible || !SystemParameters.ClientAreaAnimation) return;
        RenderTransformOrigin=new Point(.5,.5);
        var turn=new ScaleTransform(1,1);
        RenderTransform=turn;
        turn.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.3,1,TimeSpan.FromMilliseconds(175))
            {EasingFunction=new QuadraticEase { EasingMode=EasingMode.EaseOut },FillBehavior=FillBehavior.Stop});
    }

    public void Stamp(int value)
    {
        Mark=value;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<10 || ActualHeight<10) return;
        dc.PushTransform(new ScaleTransform(ActualWidth/468,ActualHeight/268));
        var d=new Drawing(dc);
        d.Box(.8,.8,466.4,266.4,"#FFFAEB",8,"#BCAB89",1.6);
        var day=DateOnly.FromDayNumber(firstDay);
        void Letter(double x,double y,string value,int size,double width=410,string ink="#284452",bool script=false)
        {
            var txt=new FormattedText(value,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily(script?"KaiTi,STKaiti,Microsoft YaHei UI":"Microsoft YaHei UI"),FontStyles.Normal,
                    FontWeights.Medium,FontStretches.Normal),size,Drawing.B(ink),VisualTreeHelper.GetDpi(this).PixelsPerDip)
                    {MaxTextWidth=width,LineHeight=30};
            dc.DrawText(txt,new Point(x,y));
        }
        string group=$"{Number+1:00}  /  18";
        if(!Reverse)
        {
            dc.PushClip(new RectangleGeometry(new Rect(10,10,448,211),3,3));
            d.Poster(card);
            dc.Pop();
            Letter(18,227,card.Place.Place+"   ·   "+card.Story.Title,19);
            d.Caption(408,243,group,17,"#79533B");
        }
        else
        {
            for(int i=0;i<30;i++)
            {
                d.Line(20+14.6*i,14,25+14.6*i,10,i%2==0?"#B96A51":"#407986",3);
                d.Line(20+14.6*i,258,25+14.6*i,254,i%2==0?"#B96A51":"#407986",3);
            }
            d.Line(322,30,322,236,"#DFC7A2");
            for(int i=0;i<5;i++) d.Line(23,83+30*i,303,83+30*i,"#EDDCC0",1.3);
            Letter(24,21,"又记一笔",18,270,"#996042");
            Letter(23,54,Note,20,280,"#223F48",true);
            Letter(26,212,author+"  ·  "+card.Place.Place,18,280,"#864128");
            d.Box(361,35,67,79,"#F3D8A9",1,"#986044",1);
            for(int j=0;j<10;j++) foreach(var x in new[]{361,428}) d.Dot(x,39+j*8,2.5,"#FFFAEB");
            for(int j=0;j<8;j++) foreach(var y in new[]{35,114}) d.Dot(366+j*8,y,2.5,"#FFFAEB");
            d.Box(367,41,55,67,"#FFF3CD",1,"#CE945B",1);
            d.Under(370,42,1,()=>d.Symbol(card.Id));
            d.Caption(395,97,day.ToString("yyyy"),13,"#8C4728");
            d.Caption(393,223,day.ToString("yyyy.MM.dd"),16,"#5E5D58");
        }
        if(Mark>=0) d.Cancellation(Reverse?382:397,Reverse?152:64,Mark,day,Reverse);
        dc.Pop();
    }
}
