using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed record CoastalFold(int Number,int Count,int Length,int? Invite)
{
    public CoastalStory Tale=>Trek.Folios[Number];
    public int Left=>12-(Count-1)%12;
    public bool Sealed=>Count==72;
    public (Landmark A,Landmark B) Ends
    {
        get
        {
            int k=0;
            for(int a=0;a<11;a++)
                for(int b=a+1;b<12;b++)
                    if(k++==Number) return (Trek.Sites[a],Trek.Sites[b]);
            throw new ArgumentOutOfRangeException();
        }
    }

    // 折页只从已归档的实绩推导。每十二册自然读到一段，联签可以提前读，不多计时或重复领赏。
    public static CoastalFold? Read(IReadOnlyList<OpenBook> archive,TidePages notes,int? number=null)
    {
        if(archive.Count==0) return null;
        int last=(archive.Count-1)/72;
        int i=Math.Clamp(number??last,0,last);
        int start=i*72;
        int count=Math.Min(archive.Count-start,72), open=(count+11)/12;
        int? first=null;
        for(int p=start;p<start+count && open<6;p++)
        {
            int key=archive[p].Index;
            if(notes.Signed(key)==5) open++;
            else first??=key;
        }
        return new(i,count,open,open<6?first:null);
    }
}

internal sealed class WaySeal(CoastalFold fold) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        var d=new Drawing(dc);
        const string paper="#FFFAE6";
        string ink=fold.Sealed?"#AF472B":"#225C65";
        dc.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));
        dc.PushTransform(new RotateTransform(-9));
        d.Dot(1,3,41,"#39223735");
        d.Dot(0,0,41,paper,ink,1.5);
        d.Dot(0,0,32,paper,ink,1.5);
        for(int i=0;i<72;i++)
        {
            double a=i*Math.PI/36;
            double x=Math.Sin(a),y=-Math.Cos(a);
            d.Line(x*34,y*34,x*38,y*38,i<fold.Count?ink:"#DFD8BE",i%12==0?2.7:1.5);
        }
        d.Caption(0,0,$"{fold.Number+1:00}",23,ink);
        d.Caption(0,-19,fold.Sealed?"集 齐":"海 岸",11,ink);
        for(int i=0;i<6;i++) d.Dot((i-2.5)*6.9,17,2.35,i<fold.Length?ink:"#D7D5BB");
        dc.Pop();
        dc.Pop();
    }
}

public sealed partial class HarborPanel
{
    int foldAt=-1;
    bool foldIndex;
    void OpenFold(int at)
    {
        foldIndex=false;
        bench=marginPick=showing=examining=-1;
        libraryView=true;
        foldAt=at;
        Go(12,"journeyTab","circuit");
    }

    void FoldPreview(TrekLog log)
    {
        var latest=CoastalFold.Read(log.Finished,book.Tides);
        if(latest==null) return;
        var story=latest.Tale;
        string status=latest.Sealed?"已集齐":$"已展开 {latest.Length}/6 段";
        Add(Paper(Entry("mail","海岸折页   ·   "+story.Route,$"《{story.Title}》　{status}。点上方人名读回信。",
            Cmd("读折页",()=>OpenFold(latest.Number),id:"sheets.open"))));
    }

    void FoldReader(TrekLog log)
    {
        var pages=CoastalFold.Read(log.Finished,book.Tides,foldAt);
        if(pages==null) {foldAt=-1;SurveyLibrary(log);return;}
        int n=pages.Number;
        int available=1+(log.Finished.Count-1)/72;
        var pair=pages.Ends;
        var note=pages.Tale;
        title.Text="海岸折页";
        hint.Text=$"已收到 {available}/{Trek.Folios.Length} 张   ·   {log.Finished.Count} 册巡访   ·   六段读完一个故事";
        var index=Filter(foldIndex?"收起目录":"目录",foldIndex,()=>{foldIndex=!foldIndex;Refresh();},"sheets.index");
        var previous=Cmd("上一张",()=>OpenFold(n-1),id:"sheets.prev");
        var next=Cmd("下一张",()=>OpenFold(n+1),id:"sheets.next");
        previous.IsEnabled=n>0;
        next.IsEnabled=n+1<available;
        FrameworkElement controls=available>1?Flow(previous,index,next):Text("01   /   66　　"+note.Route,14,"Mint",true);
        var leave=Cmd("返回归档",()=>OpenFold(-1),id:"sheets.close");
        Add(new Pair(controls,leave,228){Margin=new Thickness(0,0,0,12)});
        if(foldIndex)
        {
            var choices=new WrapPanel();
            for(int i=0;i<available;i++)
            {
                int no=i;
                var item=Trek.Folios[i];
                var option=Filter($"{i+1:00}  {item.Route}",i==n,()=>OpenFold(no),"sheets.goto."+i);
                option.ToolTip=item.Title;
                choices.Children.Add(option);
            }
            Add(Band(choices,"已收录的路线"));
        }
        var cover=new Grid { Height=134,Margin=new Thickness(0,0,0,12) };
        cover.ColumnDefinitions.Add(new ColumnDefinition());
        cover.ColumnDefinitions.Add(new ColumnDefinition());
        cover.Children.Add(new Coastline(pair.A.Id){Margin=new Thickness(0,0,1,0)});
        var other=new Coastline(pair.B.Id){Margin=new Thickness(1,0,0,0)};
        Grid.SetColumn(other,1);
        cover.Children.Add(other);
        var seal=new WaySeal(pages);
        Grid.SetColumnSpan(seal,2);
        Name(seal,$"海岸折页第 {n+1} 张，集章 {pages.Count}/72，正文 {pages.Length}/6 段","sheets.stamp");
        cover.Children.Add(seal);
        var titleBar=new Pair(Text(note.Title,20,"Ink",true),Text(note.Route+$"   ·   {pair.A.Short} — {pair.B.Short}",13,"Mint",true),160);
        var body=Stack(cover,titleBar);
        for(int i=0;i<pages.Length;i++)
        {
            var paragraph=Text(note.Lines[i],15,"Ink",false,10);
            paragraph.LineHeight=26;
            Name(paragraph,note.Lines[i],"sheets.line."+i);
            body.Children.Add(paragraph);
        }
        body.Children.Add(Rule(12));
        string text=pages.Length==6?
            pages.Sealed?(log.Finished.Count==Trek.Total && n+1==available?"最后一枚章也盖好了。这本折页沿着 66 条路，走完了。":"这张折页已盖满 72 枚章。"):
            $"这一篇读完了。再归档 {73-pages.Count} 册，翻到下一篇。"
            :pages.Invite==null?$"已联签。再归档 {pages.Left} 册可读下一段，给新一册联签可提前读。":
            $"再归档 {pages.Left} 册，或给这张折页里的一册补上联签，就能读下一段。";
        if(pages.Length==6 && n+1==Trek.Folios.Length && !pages.Sealed)
            text=$"还差 {72-pages.Count} 枚章，就集齐了 66 张折页。";
        var noteText=Text(text,13,"Hint");
        if(pages.Invite is int indexOfBook)
        {
            var sign=Cmd("去核对",()=>
            {
                showing=bench=indexOfBook;
                marginPick=-1;
                var sheet=log.Find(indexOfBook)!.Sheet;
                examining=Array.FindIndex(sheet.Legs,l=>!book.Tides.DoneAt(sheet.Index,l.Site));
                Refresh();
            },id:"sheets.check");
            body.Children.Add(new Pair(noteText,sign));
        }
        else body.Children.Add(noteText);
        Add(Paper(body,18));
    }
}
