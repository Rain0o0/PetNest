using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Contracts;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void CoveCompare()
    {
        prefs.Chat = prefs.Chat with { Provider = Backend.Ollama, Screen = true };
        Go(4); Settle();
        var levels = All<Button>(body).Where(b=>Id(b).StartsWith("journal.") && b.ActualWidth>1).ToArray();
        Console.WriteLine($"journal {levels.Length} groups={levels.Select(b=>b.Parent).Distinct().Count()}");
        Picture("journal");
        Go(5); Settle(); Picture("chat");
        Console.WriteLine("chat " + string.Join("|",All<Button>(Find<Panel>("Composer")).Where(b=>b.ActualWidth>0).Select(Caption)));
        Field("bankTab","credit"); Go(10); Settle(); Picture("credit");
        Console.WriteLine("bank " + string.Join("|",All<Button>(body).Where(b=>b.ActualWidth>0).Select(Caption)));
        Field("bankTab","renew"); Go(10); Settle(); Picture("renew");
        Go(11); Settle(); Picture("market");
        Console.WriteLine("market " + Find<TextBlock>("PageHint").Text);
        CheckHidden();
    }

    internal void CoveUI()
    {
        prefs.Chat = prefs.Chat with { Provider = Backend.Ollama, Screen = true };
        var file = new List<string>();
        var frames = new List<string>();
        void Capture(string id)
        {
            Settle(); Viewport.ScrollToTop(); Settle();
            string line = $"{id} {TitleNow} / {body.ActualHeight:0} / " + string.Join(" | ", All<Button>(shell).Where(b=>b.ActualHeight>1 && VisibleIn(b,shell) && (body.IsAncestorOf(b)||Find<Panel>("Composer").IsAncestorOf(b))).Select(b=>Caption(b).ReplaceLineEndings(" ")));
            file.Add(line);
            Picture(id);
            frames.Add(id);
            foreach(var (w,h) in new[]{(916,694),(670,530),(488,620),(1280,850)})
            {
                Settle(w,h);
                InspectSize(id,w,h,false);
                if (w==670) Picture(id+"-narrow",w,h);
            }
            Settle();
        }
        foreach(int index in Enumerable.Range(0,17)) { Go(index); Capture($"p{index:00}"); }
        foreach(string id in new[]{"term","goal","ledger","month","credit","renew"}) { Field("bankTab",id); Go(10); Capture(id); }
        foreach(string id in new[]{"ticket","open","fills"}) { Field("marketTab",id); Go(11); Capture(id); }
        Go(9); External(); Capture("external"); Hit("resources.presets"); Capture("presets");
        Go(4); Settle();
        var oldWallet = pet.Town.Wallet;
        var oldNotes = pet.Unread;
        Hit("goals.toggle"); Settle();
        Require(HasCaption("展开目标") && !Buttons.Any(b=>Id(b).StartsWith("step.")) &&
            Buttons.Count(b=>Id(b).StartsWith("journal."))==9,"collapse should hide only growth details");
        Picture("collapsed");
        foreach(string filter in new[]{"study","room","trade","travel","unread","recent"})
        {
            Hit("journal."+filter); Settle();
            Require(System.Windows.Automation.AutomationProperties.GetItemStatus(Button("journal."+filter))=="已选中","journal selection");
            Require(!Buttons.Any(b=>Id(b).StartsWith("step.")),"goal opened when filtering");
        }
        Hit("goals.toggle"); Settle();
        Require(HasCaption("收起目标") && Buttons.Count(b=>Id(b).StartsWith("step."))==3 &&
            pet.Town.Wallet==oldWallet && pet.Unread==oldNotes,"expand or side effect");
        Console.WriteLine("journal: collapse, 6 filters, expand; 3 step cards, wallet+unread unchanged");
        foreach(string id in new[]{"album","book","passport","unread"}) { if(id=="unread") Hit("journal.recent"); Hit("journal."+id); Capture(id); }
        File.WriteAllLines(Path.Combine(folder,"screens.txt"),file);
        foreach(string variant in new[]{"","-narrow"})
        {
            int index = 0;
            foreach(var pages in frames.Chunk(6))
            {
                int w=variant==""?552:472, h=variant==""?419:374;
                var sheet = new DrawingVisual();
                using(var dc=sheet.RenderOpen())
                {
                    for(int i=0;i<pages.Length;i++)
                    {
                        var photo=new BitmapImage(new Uri(Path.Combine(folder,pages[i]+variant+".png")));
                        dc.DrawImage(photo,new Rect(i%2*(w+6),i/2*(h+6),w,h));
                    }
                }
                var bitmap=new RenderTargetBitmap(2*w+6,(h+6)*((pages.Length+1)/2)-6,96,96,PixelFormats.Pbgra32);
                bitmap.Render(sheet);
                var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream=File.Create(Path.Combine(folder,$"sheet{index++}{variant}.png"));
                encoder.Save(stream);
            }
        }
        CheckHidden();
        File.WriteAllLines(Path.Combine(folder,"issues.txt"),layoutProblems);
        Console.WriteLine($"cove screens={frames.Count} sizes=4 issues={layoutProblems.Count} HWND=0");
        Require(layoutProblems.Count==0,string.Join("; ",layoutProblems.Take(6)));
    }
}
