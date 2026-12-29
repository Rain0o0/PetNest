using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void WhisperSurvey()
    {
        var rows=new List<string>{"theme\tpage\tcontrol\tcaption\tfill\tborder\tink\tcontrast\tissue"};
        int issues=0,scanned=0;
        double minimum=100;
        static double Light(Color c)
        {
            static double Linear(double b)=>b<=.04045?b/12.92:Math.Pow((b+.055)/1.055,2.4);
            return .2126*Linear(c.R/255d)+.7152*Linear(c.G/255d)+.0722*Linear(c.B/255d);
        }
        void Scan(string page)
        {
            Settle();
            foreach(var b in All<Button>(shell).Where(b=>(b.Content is string || Id(b) is "journal.album" or "journal.book" or "journal.passport" or "chat.pick" or "chat.paste") && b.IsEnabled && VisibleIn(b,shell) && b.ActualWidth>0 &&
                b.ActualHeight>0 && !Id(b).StartsWith("note.") && (body.IsAncestorOf(b) || Find<Panel>("Composer").IsAncestorOf(b) ||
                Find<WrapPanel>("SubPages").IsAncestorOf(b) || Id(b) is "chat.desk" or "chat.pat" || b.Name is "PauseRun" or "CancelRun" or "ReturnPet" or "ClearConversation")))
            {
                string label=Caption(b);
                if(label.Length<2) continue;
                var fill=b.Background as SolidColorBrush;
                var border=b.BorderBrush as SolidColorBrush;
                var ink=b.Foreground as SolidColorBrush;
                var problems=new List<string>();
                if(fill?.Color.A is not >=100 && !(b.BorderThickness.Left>0 && border?.Color.A>=90)) problems.Add("flat");
                double ratio=0;
                if(fill?.Color.A>=240 && ink?.Color.A>=240)
                {
                    double a=Light(fill.Color),z=Light(ink.Color);
                    ratio=(Math.Max(a,z)+.05)/(Math.Min(a,z)+.05);
                    minimum=Math.Min(minimum,ratio);
                    if(ratio<4.48) problems.Add("low-contrast");
                }
                if(problems.Count>0) issues++;
                scanned++;
                rows.Add(string.Join('\t',prefs.DarkMode?"dark":"light",page,Id(b),label.Replace('\t',' ').Replace('\n',' '),fill?.Color.ToString()??"-",
                    border?.Color.ToString()??"-",ink?.Color.ToString()??"-",ratio.ToString("F2",CultureInfo.InvariantCulture),string.Join(",",problems)));
            }
        }
        for(int theme=0;theme<2;theme++)
        {
            if(theme==1) Theme();
            foreach(int page in Enumerable.Range(0,17))
            {
                Go(page);
                Scan(page.ToString(CultureInfo.InvariantCulture));
            }
            Go(4);Settle();Hit("journal.study");Scan("journal");
            Go(9);External();Scan("resources");Hit("resources.presets");Scan("presets");
            Hit("preset.new");Scan("name");Hit("preset.cancel");
        }
        File.WriteAllLines(Path.Combine(folder,"buttons.tsv"),rows);
        Console.WriteLine($"buttons: pages=17 themes=2 states=42 measured={scanned} minimum={minimum:F2} issues={issues}");
        Require(scanned>=200 && issues==0,"button surface survey "+issues);
        CheckHidden();
    }
}
