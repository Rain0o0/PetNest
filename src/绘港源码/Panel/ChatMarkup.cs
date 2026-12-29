using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
using PetNest.Tides;
using SpanRun=System.Windows.Documents.Run;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static TextBlock DialogueLine(string text,double size=14)
    {
        var block=Text("",size,"Ink");
        block.LineHeight=Math.Ceiling(size*1.68);
        void Put(string part)
        {
            if(part.Length==0) return;
            int start=0;
            foreach(Match m in ReplyText.InlineFormat().Matches(part))
            {
                if(m.Index>start) block.Inlines.Add(new SpanRun(part[start..m.Index]));
                bool code=m.Value[0]=='\u0060';
                var segment=new SpanRun(code ? m.Value[1..^1] : m.Value);
                if(code)
                {
                    segment.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");
                    segment.SetResourceReference(TextElement.BackgroundProperty,"ChatYou");
                }
                segment.SetResourceReference(TextElement.ForegroundProperty,"Mint");
                block.Inlines.Add(segment);
                start=m.Index+m.Length;
            }
            if(start<part.Length) block.Inlines.Add(new SpanRun(part[start..]));
        }
        int pos=0;
        foreach(var (at,count,width) in ReplyText.StageRanges(text))
        {
            Put(text[pos..at]);
            var line=text[(at+width)..(at+count-width)].Trim();
            var aside=new SpanRun(line.StartsWith('（') && line.EndsWith('）')?line:"（"+line+"）"){FontSize=13};
            aside.SetResourceReference(TextElement.ForegroundProperty,"Hint");
            block.Inlines.Add(aside);
            pos=at+count;
        }
        Put(text[pos..]);
        return block;
    }

    static FrameworkElement ReplyTable(string text,bool compact)
    {
        var rows=text.ReplaceLineEndings().Split(Environment.NewLine,StringSplitOptions.RemoveEmptyEntries)
            .Select(ReplyText.Cells)
            .Where(r=>r.Any(v=>v.Trim(':','-',' ').Length>0)).ToArray();
        int columns=rows.Length>0?rows.Max(x=>x.Length):0;
        if(columns<1 || columns>7 || rows.Length>48) return Text(text,13,"Ink");
        bool vertical=compact && columns>3 && rows.Length>1;
        var grid=new Grid{Margin=new Thickness(0,5,0,4)};
        for(int i=0;i<(vertical?2:columns);i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(vertical&&i==0?0.72:1,GridUnitType.Star)});
        void Cell(int i,int j,string value,bool first)
        {
            var label=DialogueLine(value,13);
            if(first) label.FontWeight=FontWeights.SemiBold;
            FrameworkElement content=label;
            if(!first && (value.EndsWith('%') || value.EndsWith('％')) && double.TryParse(value[..^1],System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,out double percent) && percent is >=0 and <=100)
            {
                var bar=new Grid { Height=4,Margin=new Thickness(0,2,0,0) };
                bar.ColumnDefinitions.Add(new(){Width=new GridLength(percent,GridUnitType.Star)});
                bar.ColumnDefinitions.Add(new(){Width=new GridLength(100-percent,GridUnitType.Star)});
                bar.SetResourceReference(Panel.BackgroundProperty,"Line");
                var indicator=new Border {CornerRadius=new CornerRadius(2)};
                indicator.SetResourceReference(Border.BackgroundProperty,"Mint");
                bar.Children.Add(indicator);
                content=Stack(label,bar);
            }
            var box=new Border{Child=content,Padding=new Thickness(compact?6:10,6,compact?6:10,6),BorderThickness=new Thickness(0,0,0,1)};
            if(first) box.SetResourceReference(Border.BackgroundProperty,"ChatYou");
            box.SetResourceReference(Border.BorderBrushProperty,"Line");
            while(grid.RowDefinitions.Count<=i) grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            Grid.SetRow(box,i);
            Grid.SetColumn(box,j);
            grid.Children.Add(box);
        }
        int dest=0;
        for(int i=0;i<rows.Length;i++)
        for(int j=0;j<columns;j++)
        {
            var value=j<rows[i].Length?rows[i][j]:"";
            if(!vertical) Cell(i,j,value,i==0);
            else if(i>0)
            {
                Cell(dest,0,j<rows[0].Length?rows[0][j]:"",true);
                Cell(dest++,1,value,false);
            }
        }
        return grid;
    }

    static FrameworkElement DisplayBlock(ReplyPart part,bool compact,bool pending)
    {
        string text=part.Body;
        switch(part.Kind)
        {
            case "title": return Text(text,compact?15:17,"Ink",true,6,4);
            case "item":
            case "ordered":
                string mark="•";
                if(part.Kind=="ordered")
                {
                    int end=text.IndexOf(' ');
                    if(end>0){mark=text[..end];text=text[(end+1)..];}
                }
                else if(text.StartsWith("[ ] ") || text.StartsWith("[x] ",StringComparison.OrdinalIgnoreCase))
                {mark=text[1]==' '?"□":"✓";text=text[4..];}
                var entry=new DockPanel{Margin=new Thickness(0,1,0,1)};
                var item=Text(mark,14,"Mint",true,1);
                item.MinWidth=21;item.VerticalAlignment=VerticalAlignment.Top;
                entry.Children.Add(item);entry.Children.Add(DialogueLine(text));
                return entry;
            case "rule": return Rule(8);
            case "quote":
                var strip=new Border {Child=DialogueLine(text),BorderThickness=new Thickness(3,0,0,0),Padding=new Thickness(10,4,8,4)};
                strip.SetResourceReference(Border.BorderBrushProperty,"Mint");
                strip.SetResourceReference(Border.BackgroundProperty,"ChatYou");
                return strip;
            case "table":return ReplyTable(text,compact);
            case "code":
                var code=Text(text,13,"Ink");
                code.FontFamily=new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");
                var panel=Stack();
                if(!pending && !compact)
                {
                    var button=ChatButton("复制代码","chat.copy.code",()=>{});
                    button.HorizontalAlignment=HorizontalAlignment.Right;
                    button.Click+=(_,_)=>
                    {
                        try {Clipboard.SetText(text);button.Content="已复制";}
                        catch(System.Runtime.InteropServices.COMException){button.Content="重试复制";}
                    };
                    panel.Children.Add(button);
                }
                panel.Children.Add(code);
                var well=new Border{Child=panel,CornerRadius=new CornerRadius(6),Padding=new Thickness(10,8,10,9)};
                well.SetResourceReference(Border.BackgroundProperty,"ChatYou");
                return well;
            default:return DialogueLine(text);
        }
    }

    internal static FrameworkElement FormattedReply(string raw,string id,bool compact,bool pending=false)
    {
        var parts=ReplyText.Parts(raw);
        FrameworkElement message;
        if(parts.Count==0 || parts.Count>96) message=DialogueLine(raw);
        else if(parts.Count==1) message=DisplayBlock(parts[0],compact,pending);
        else
        {
            var body=Stack();
            foreach(var part in parts)
            {
                var block=DisplayBlock(part,compact,pending);
                if(body.Children.Count>0) block.Margin=new Thickness(0,part.Kind is "item" or "ordered"?2:7,0,0);
                body.Children.Add(block);
            }
            message=body;
        }
        Name(message,SpokenCaption(raw),"chat.answer."+id);
        return message;
    }
}
