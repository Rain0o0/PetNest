using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PetNest.Tides;

namespace PetNest.Harbor;

internal sealed class CoastChart(CircuitSheet trip,int selected,int done,int hour) : Panel
{
    Point PointOf(int id,Size size)
    {
        var s=Trek.Sites[id];
        return new Point(size.Width*s.X/100.0,size.Height*s.Y/100.0);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width=double.IsFinite(availableSize.Width)?availableSize.Width:500;
        foreach(UIElement b in Children) b.Measure(new Size(32,32));
        return new Size(width,Math.Clamp(width*0.34,182,222));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        for(int i=0;i<Children.Count;i++)
        {
            var p=PointOf(trip.Legs[i].Site,finalSize);
            Children[i].Arrange(new Rect(p.X-16,p.Y-16,32,32));
        }
        return finalSize;
    }

    public void SetHour(int local)
    {
        hour=local;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if(ActualHeight<=0 || ActualWidth<=0) return;
        var d=new Drawing(dc);
        bool night=Daylight.Night(hour);
        string sea=night?"#173F55":"#80CDD0",land=night?"#375F56":"#E8E1B1";
        string water=night?"#305B69":"#ADE0DE", edge=night?"#618577":"#FBF0CF";
        string ink=night?"#AAD9CA":"#617B5D";
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize),12,12));
        dc.DrawRectangle(Drawing.Fade(sea,night?"#275E6A":"#66B6BD"),null,new Rect(RenderSize));
        for(int y=5;y<ActualHeight;y+=14)
            for(int x=y*17%35;x<ActualWidth;x+=47)
                d.Line(x,y,x+8+x%5,y,water,1.1);
        d.Fit(ActualWidth/640.0,ActualHeight/218.0);
        d.Path("M-36,82 Q31,118 72,97 Q118,87 126,119 L130,144 Q171,158 199,139 Q220,121 248,143 Q263,169 303,179 L351,171 Q393,151 450,151 Q514,132 565,149 Q628,138 651,83 L685,-20 -36,-20 Z",land,edge,6);
        d.Path("M53,85 Q92,17 134,62 L188,35 199,66 230,33 297,7 328,18 368,58 341,78 265,53 230,94 175,77 118,86 Z",night?"#39695E":"#B1C58B");
        d.Path("M362,6 Q344,37 375,55 Q401,78 367,99 C345,122 422,118 393,164",null,sea,9);
        d.Path("M108,73 C200,96 265,33 318,52 S544,109 586,80",null,edge,3);
        d.Oval(97,188,41,16,land,edge,4);
        d.Oval(472,173,36,15,land,edge,4);
        d.Oval(522,188,11,6,land,edge,3);
        d.Oval(560,177,14,8,land,edge,3);
        d.End();
        for(int k=0;k<12;k++)
        {
            if(trip.Legs.Any(a=>a.Site==k)) continue;
            var p=PointOf(k,RenderSize);
            d.Dot(p.X,p.Y,3.7,ink,edge,1);
        }
        for(int k=1;k<5;k++)
        {
            var a=PointOf(trip.Legs[k-1].Site,RenderSize);
            var b=PointOf(trip.Legs[k].Site,RenderSize);
            d.Line(a.X,a.Y,b.X,b.Y,night?"#294758":"#FFF3CC",6);
            var line=new Pen(Drawing.B(k<done?"#299770":night?"#F5CD85":"#9C452C"),2.7) { DashStyle=k<done?DashStyles.Solid:new DashStyle([2.5,1.7],0) };
            dc.DrawLine(line,a,b);
        }
        var cursor=PointOf(trip.Legs[selected].Site,RenderSize);
        d.Dot(cursor.X,cursor.Y,19,"#C2FFE5AD","#9E4829",2);
        d.Caption(24,17,"N",10,night?"#FFFFFF":Drawing.Navy);
        d.Line(24,26,24,41,ink,2);
        d.Line(18,33,24,25,ink,2);
        d.Line(30,33,24,25,ink,2);
        dc.Pop();
    }
}
