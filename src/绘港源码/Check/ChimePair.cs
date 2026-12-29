using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using PetNest.Desktop;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 从本应用的托盘标记生成多尺寸 Windows 图标。
    internal static int ExportMark(App app,string output)
    {
        Directory.CreateDirectory(output);
        var slices=new List<byte[]>();
        int[] sizes=[16,20,24,32,40,48,64,96,128,256];
        foreach(int s in sizes)
        {
            var drawing=new DrawingVisual();
            using(var dc=drawing.RenderOpen()) dc.DrawImage((ImageSource)app.FindResource("Badge"),new Rect(0,0,s,s));
            var bmp=new RenderTargetBitmap(s,s,96,96,PixelFormats.Pbgra32);
            bmp.Render(drawing);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            using var ms=new MemoryStream();
            encoder.Save(ms);
            slices.Add(ms.ToArray());
            File.WriteAllBytes(Path.Combine(output,"badge-"+s+".png"),slices[^1]);
        }
        using var io=File.Create(Path.Combine(output,"PetNest.ico"));
        using var bw=new BinaryWriter(io);
        bw.Write((ushort)0);bw.Write((ushort)1);bw.Write((ushort)sizes.Length);
        int offset=6+16*sizes.Length;
        for(int i=0;i<sizes.Length;i++)
        {
            bw.Write((byte)sizes[i]);bw.Write((byte)sizes[i]);bw.Write((ushort)0);
            bw.Write((ushort)1);bw.Write((ushort)32);
            bw.Write(slices[i].Length);bw.Write(offset);
            offset+=slices[i].Length;
        }
        foreach(var part in slices) bw.Write(part);
        Console.WriteLine("PASS badge: "+string.Join(",",sizes));
        return 0;
    }

    internal void ChimePair()
    {
        Go(5);
        bool chat=All<Button>(Find<Panel>("Composer")).Any(x=>Id(x)=="chat.speech");
        Picture("chat",1014,814);
        Go(8);
        bool read=Has("speech.enabled"),pace=All<FrameworkElement>(body).Any(x=>Id(x)=="initiative.interval");
        Picture("voice",1014,814);
        Go(16);
        bool focus=All<TextBox>(body).Any(x=>Id(x)=="focus.goal");
        Picture("agenda",1014,814);
        Go(3);
        bool sort=Has("shelf.sort.food.satiety");
        Picture("shop",1014,814);
        Go(1);
        bool drills=Has("chalk.open");
        Picture("study",1014,814);
        Go(2);Picture("work",1014,814);
        Go(15);
        int open=Buttons.Count(b=>Id(b)?.StartsWith("free.",StringComparison.Ordinal)==true);
        bool races=Has("races.plus");
        Picture("games",1014,814);
        Go(13);
        bool craft=All<TextBox>(body).Any(x=>Id(x)=="craft.search");
        Picture("craft",1014,814);
        Go(6);External();Hit("resources.look");
        bool maker=Has("look.make");
        Picture("looks",1014,814);
        if(maker)Hit("look.make");
        bool sample=Has("press.sample") && Has("press.build");
        bool export=Has("press.export") && Has("press.model");
        Picture("studio",1014,814);
        Console.WriteLine($"folio: maker={maker} sample+build={sample} kit+model={export} replay={open} advanced={races} chalk={drills} shop.sort={sort} craft.search={craft}");
        Console.WriteLine($"speech: chat={chat} settings={read} interval={pace} focus.goal={focus}");
        Console.WriteLine($"catalog: stock={pet.Book.Stock.Count} goods={pet.Book.Goods.Count} courses={pet.Book.Courses.Count} jobs={pet.Book.Jobs.Count}");
    }
}
