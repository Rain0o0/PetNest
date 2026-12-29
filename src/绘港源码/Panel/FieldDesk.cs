using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed class Strip(FieldWork work,WorkChoice item):FrameworkElement
{
    void FieldScale(Drawing d,double w)
    {
        const string ink="#205263",green="#167A65",red="#AD492D",grid="#B5CFC6";
        if(work.Code==29)
        {
            double step=(w-18)/12;
            for(int i=0;i<12;i++)
            {
                bool primary=(i-work.Target[0]+13)%12<work.Target[1];
                bool secondary=(i-item.A+13)%12<item.B;
                double x=9+i*step;
                d.Box(x,6,Math.Max(1,step-2),8,primary?ink:grid,2);
                d.Box(x,16,Math.Max(1,step-2),8,secondary?red:grid,2);
                if(step>12) d.Caption(x+step/2-1,33,(i+1).ToString(),10,ink);
            }
            return;
        }
        if(work.Code is 24 or 22)
        {
            int top=Math.Max(work.Target[1],work.Items.Max(q=>q.B));
            double x(int v)=>13+(w-26)*v/top;
            for(int n=0;n<=top;n+=Math.Max(1,top/12)) d.Line(x(n),8,x(n),35,grid,1);
            void Slab(int left,int right,double y,string fill)
            {
                d.Box(x(left),y,x(right)-x(left),8,fill,3);
                foreach(int v in new[]{left,right}) d.Line(x(v),y-2,x(v),y+10,fill,1.5);
            }
            Slab(work.Target[0],work.Target[1],9,ink);
            Slab(item.A,item.B,26,red);
            return;
        }
        if(w>=135) d.Under(7,6,.62,()=>d.Symbol(Trek.Desks[work.Kind].Key));
        double left=w>=135?45:8,len=Math.Max(8,w-left-40);
        void DrawValue(int val,int max,double y,string color)
        {
            double end=left+len*val/Math.Max(1,max);
            d.Box(left,y-3.5,len,7,grid,3);
            d.Box(left,y-3.5,end-left,7,color,3);
            d.Dot(end,y,4,color,"#FAFFF7",1);
            d.Caption(w-18,y,val.ToString(),11.5,ink);
        }
        int a=work.Items.Max(q=>q.A),b=work.Items.Max(q=>q.B);
        if(work.Code is 27 or 13 or 19 or 16) a=b=Math.Max(a,b);
        DrawValue(item.A,a,12,green);
        DrawValue(item.B,b,30,red);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth;
        if(w<40 || ActualHeight<10) return;
        var d=new Drawing(dc);
        const string ink="#205263",green="#167A65",red="#AD492D",gold="#F3B449";
        d.Box(0,0,w,ActualHeight,"#E0EEE7",7);
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize),7,7));
        double dx=w-28;
        void Bar(int k,int top,int n,string color,int target,double h=7)
        {
            double y=top;
            d.Box(14,y,dx,h,"#BED7D0",3);
            d.Box(14,y,dx*k/n,h,color,3);
            if(target>0)
            {
                double x=14+dx*target/n;
                d.Line(x,y-4,x,y+h+4,ink,2);
                d.Dot(x,y-3,2.4,ink);
            }
        }
        if(work.Duty!=0) FieldScale(d,w);
        else switch(work.Kind)
        {
            case 0:
                double scale=dx/32;
                for(int i=0;i<32;i+=2) d.Line(14+i*scale,22,14+i*scale,32,ink,1.5);
                d.Line(14,24,w-14,24,ink,2); d.Line(14,30,w-14,30,ink,2);
                for(int i=item.B;i<=32;i+=item.Inputs[2])
                {
                    d.Line(14+i*scale,7,14+i*scale,37,red,2);
                    d.Dot(14+i*scale,8,4,red);
                }
                d.Under(14+item.A*scale-14,2,.58,()=>d.Symbol("ferry"));
                break;
            case 1:
                Bar(item.A,9,10,"#CB782C",work.Target[0]);
                Bar(item.B,27,10,"#2A899D",work.Target[1]);
                break;
            case 2:
                double gap=Math.Min(dx/item.A,29);
                for(int i=0;i<item.A;i++)
                    d.Under(w/2+(i-(item.A-1)*.5)*gap,14,Math.Min(1,gap/24),()=>
                    {
                        d.Path("M-10,-3 Q-9,6 0,6 Q9,6 10,-3 Z","#FFFEF2",ink,1);
                        d.Oval(0,-3,10,3,gold,ink,1);
                    });
                Bar(item.B,28,11,green,0,5);
                break;
            case 3:
                for(int i=0;i<dx/3;i++)
                {
                    double x=14+i*3;
                    double r=2+item.B*(.4+Math.Abs(Math.Sin(x*.3)*Math.Cos(item.A*i*.002)))*1.4;
                    d.Line(x,22-r,x,22+r,green,1.8);
                }
                break;
            case 4:
                for(int i=1;i<=12;i++)
                {
                    double x=14+(i-1)*dx/11;
                    d.Line(x,21,x,26,i==item.A?red:ink,1);
                    if(i==work.Target[0]) d.Dot(x,11,5,green);
                    if(i==item.A) d.Dot(x,33,5,red);
                }
                d.Line(14,22,w-14,22,ink,1);
                break;
            case 5:
                double step=dx/12;
                for(int j=0;j<12;j++)
                {
                    double x=14+step*j;
                    d.Box(x,6,step-2,8,(item.B>>j&1)==1?ink:"#BCD5CB",2);
                    d.Box(x,16,step-2,8,(item.A>>j&1)==1?"#D27A31":"#BCD5CB",2);
                    if(step>11) d.Caption(x+step/2-1,33,(j+1).ToString(),10,ink);
                }
                break;
        }
        dc.Pop();
    }
}

public sealed partial class HarborPanel
{
    int bench=-1, marginPick=-1;
    bool AtDesk(CircuitSheet sheet,int pos)
    {
        if(bench!=sheet.Index) { bench=marginPick=-1;return false; }
        var work=Trek.WorkAt(sheet,pos);
        var who=sheet.Owner;
        var journal=book.Tides;
        bool done=journal.DoneAt(sheet.Index,work.Site);
        int completed=journal.Signed(sheet.Index);
        hint.Text=$"{who.Name}   ·   {sheet.Code}   ·   亲手核对 {completed}/5";
        bool fromFold=foldAt>=0 && showing>=0;
        var back=Cmd(fromFold?"回到折页":"回到路线",()=>
        {
            if(fromFold) OpenFold(foldAt);
            else {bench=marginPick=-1;Refresh();}
        },id:"bench.back");
        var heading=new Pair(Text(work.Topic,21,"Ink",true),back);
        var tabs=new WrapPanel{Margin=new Thickness(0,10,0,0)};
        for(int i=0;i<5;i++)
        {
            int point=i, site=sheet.Legs[i].Site;
            string tab=(journal.DoneAt(sheet.Index,site)?"✓ ":"") + Trek.Sites[site].Short;
            tabs.Children.Add(Filter(tab,pos==point,()=>{examining=point;marginPick=-1;Refresh(true,"form.bench.question");},"bench.site."+i));
        }
        string[] key=["小车是到站时间，红点是发车时间。","上排是光照，下排是湿度。短线是目标。","碗数表示容量，底线表示每锅用时。",
            "对照拍数和响度。","标尺上点是原件，下点是衬纸。","上排是主灯，下排是备用灯。"];
        var intro=Stack(heading,tabs,Text(work.Question,15,"Ink",true,7,4),Text(work.Rule,13,"Hint"));
        var instruction=Paper(intro);
        Name(instruction,work.Question,"form.bench.question");
        Add(instruction);
        string legend=work.Code switch
        {
            29=>"上排是主灯，下排是搭档。深色表示亮起。",
            24=>"上排是本站班次，下排是对方班次。",
            22=>"上排是原件，下排是另一张纸。色条标出水印范围。",
            _ when work.Duty>0=>"图中从上到下："+work.Bars+"。同一行可横向比较。",
            _=>key[work.Kind]
        };
        Add(Text(legend,12,"Hint",false,0,6));
        var answers=new UniformGrid {Columns=2,Margin=new Thickness(0,0,-8,2)};
        int best=Array.IndexOf(work.Items,work.Pick);
        var selected=marginPick>=0?work.Items[marginPick]:null;
        foreach(var row in work.Items)
        {
            int index=Array.IndexOf(work.Items,row);
            var opt=Cmd(row.Name,()=>
            {
                marginPick=index;
                book.Confirm(sheet,pos,index);
                Refresh(true,work.Correct(row)?"bench.result":"bench.item."+index);
            },id:"bench.item."+index);
            opt.HorizontalAlignment=HorizontalAlignment.Stretch;
            opt.VerticalAlignment=VerticalAlignment.Stretch;
            opt.VerticalContentAlignment=VerticalAlignment.Stretch;
            opt.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            opt.Margin=new Thickness(0,0,8,8);
            opt.Padding=new Thickness(12,9,12,9);
            bool active=index==marginPick || selected==null && done && best==index;
            string flag=active?(work.Correct(row)?"合适":"再看看"):"";
            opt.SetResourceReference(Control.BackgroundProperty,active?"Frost":"Paper");
            opt.SetResourceReference(Control.BorderBrushProperty,active?"Mint":"ButtonLine");
            opt.Content=Stack(new Pair(Text(row.Name,14,"Ink",true),Text(flag,12,"Mint",true),92,4),
                new Strip(work,row){Height=43,Margin=new Thickness(0,6,0,4)}, Text(row.Data,12.5,"Hint"));
            Name(opt,$"{row.Name}　{row.Data} {flag}","bench.item."+index);
            answers.Children.Add(opt);
        }
        var casework=Stack(answers);
        Name(casework,"四份方案与核对结果","form.bench");
        Add(casework);
        if(selected==null && !done)
        {
            Add(Text("可以自己挑，也可以留给桌宠。五站都答对，归档时会留下联签。",13));
            return true;
        }
        var choice=selected??work.Pick;
        bool good=work.Correct(choice);
        string detail=choice.Solution;
        string line=good?work.Note(choice)+"\n"+work.Review:work.HintFor(choice);
        if(good && (selected==null || selected==work.Pick) && work.Items.Count(work.Correct)>1) detail+=" 同样合适的也算。";
        var response=Stack(Text((good?"已核对 · ":"")+choice.Name+"　"+detail,14,"Ink",true,0,5),Text(line,13,"Hint"));
        if(completed==5 && good) response.Children.Add(Text(showing>=0 ?
            "五站都核对过了。联签已补在归档册上。" : "五站都核对过了。归档时，这一册会带上你的联签。",12,"Mint",true,7));
        if(good && completed<5)
        {
            int to=Enumerable.Range(1,5).Select(d=>(pos+d)%5).First(i=>!journal.DoneAt(sheet.Index,sheet.Legs[i].Site));
            string place=Trek.Sites[sheet.Legs[to].Site].Short;
            var next=Cmd("接着核对 · "+place,()=>{examining=to;marginPick=-1;Refresh(false,"form.bench.question");},id:"bench.next");
            next.HorizontalAlignment=HorizontalAlignment.Right;
            next.Margin=new Thickness(0,7,0,0);
            response.Children.Add(next);
        }
        var result=Paper(response,15,good?"Frost":"Paper");
        Name(result,detail+" "+line,"bench.result");
        casework.Children.Add(result);
        return true;
    }
}
