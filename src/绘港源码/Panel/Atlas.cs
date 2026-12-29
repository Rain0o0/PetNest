using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed class Coastline(string id, bool wide = false) : FrameworkElement
{
    int hour=DateTimeOffset.Now.Hour;
    string weather="晴";
    internal void Arrive(int local,string sky)
    {
        hour=local; weather=sky; InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualHeight <= 0 || ActualWidth <= 0) return;
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize), wide ? 12 : 9, wide ? 12 : 9));
        double z = ActualHeight / 144;
        dc.PushTransform(new MatrixTransform(z, 0, 0, z, ActualWidth * 0.5, 0));
        new Drawing(dc).Shoreline(id, (int)(ActualWidth / z / 2) + 1, wide, hour, weather);
        dc.Pop();
        dc.Pop();
    }
}

internal sealed partial class Drawing
{
    public void Shoreline(string id, int w, bool wide,int? hour=null,string weather="晴")
    {
        bool stars = hour is int h ? PetNest.Tides.Daylight.Night(h) : id is "peak" or "reef";
        bool rain = weather is "阵雨" or "海雾";
        bool sunset = hour is int lightHour ? PetNest.Tides.Daylight.Glow(lightHour) : id is "islet" or "loop" or "alley" or "bakery";
        string high = stars ? "#172C51" : rain ? "#7EACBD" : sunset ? "#EB947D" : "#61C0CD";
        string low = stars ? "#697FA2" : rain ? "#D6E0DC" : sunset ? "#FFEDB6" : "#FFF7C6";
        dc.DrawRectangle(Fade(high, low), null, new Rect(-w, 0, w * 2, 144));
        double sun = wide ? -w * 0.64 : -61;
        if (!rain)
        {
            Dot(sun, 36, 33, "#38FFF4BD");
            Dot(sun, 36, 22, stars ? "#FFF9D4" : "#FFECB1");
        }
        else Cloud(sun + 8, 28, 1.4);
        if (stars && !rain)
        {
            Dot(sun-7,30,18,"#31466B");
            for (int i = 0; i < 37; i++) Dot((i * 109) % (w * 2) - w, (i * 47) % 73 + 3, i % 3 == 0 ? 1.8 : 1.0, Cream);
        }
        else
        {
            Cloud(65, 25, 0.85);
            Cloud(sun - 18, 51, 0.6);
            Gull(-56, 18, 0.8, Navy);
            Gull(-40, 30, 0.47, Navy);
        }
        for (int i = -w; i < w; i += 95)
        {
            Oval(i + 43, 98, 94, 43 + i % 15, stars ? "#415C7C" : sunset ? "#AA8A83" : "#84B7A0");
            Oval(i + 14, 102, 63, 28 - i % 13, stars ? "#22485F" : "#467F7D");
        }
        dc.DrawRectangle(Fade(stars ? "#346883" : "#60B6BA", stars ? "#18364C" : "#177589"), null, new Rect(-w, 87, w * 2, 57));
        Under(-w, 0, 1, () => WaterLines(w * 2, 55, 89, w / 3));
        if(!rain) for (int i = 0; i < 7; i++)
            Line(sun - 21 + i * 2, 91 + 7 * i, sun + 16 - i, 91 + 7 * i, "#7CFFF4BB", 2);
        if (wide)
        {
            for (int k = 0; k < w / 23; k++)
            {
                int x = w - k * 15;
                if (x < 98) break;
                Cottage(x, 88 - k % 3 * 3, 0.7 + k % 4 / 6.0, k % 2 == 0 ? "#DA6543" : "#5B6784", sunset || stars);
                if (k % 4 == 1) Tree(x + 14, 89, 0.72);
            }
            Under(-w + 48, 86, 0.87, () => Symbol("boat"));
            Tree(w - 33, 141, 1.48);
            Bush(w - 73, 146, 1.7);
            Bush(-w + 5, 147, 2.2);
        }
        if (id is not ("paper" or "valley" or "pier" or "islet" or "reef"))
        {
            Oval(0, 119, 96, 20, "#476F62");
            Oval(1, 115, 88, 16, "#ADC079");
        }
        switch (id)
        {
            case "pier":
                Under(2, 44, 1.5, () => Symbol("boat"));
                Path("M-115,110 L65,103 104,123 -114,136 Z", "#CA8458", Navy, 2.5);
                for (int i = -3; i <= 1; i++) Line(i * 28, 109, i * 31 + 7, 128, Brown, 2);
                foreach (int x in new[] { -67, -18, 72 })
                {
                    Box(x, 87, 12, 52, "#975442", 2, Navy, 2);
                    Oval(x + 6, 87, 6, 3, "#FFC795", Navy);
                    Line(x - 1, 96, x + 13, 94, Cream, 4);
                }
                Path("M-61,97 Q-42,126 -12,95 Q35,127 78,95", null, Cream, 4);
                break;
            case "park":
                House("green", 0, 113, 1.12, false);
                Bush(-54, 122, 1.4);
                Under(32, 83, 0.92, () => Symbol("green"));
                break;
            case "alley":
                Cottage(0, 104, 2, "#BF5750", true);
                foreach (var pos in new[] { (-52, 34, "#FFDC74"), (35, 42, "#EB7656"), (-6, 72, "#52BBAC") })
                    Under(pos.Item1, pos.Item2, 1, () =>
                    {
                        Path("M0,0 L0,42 Q-3,55 -11,46", null, Navy, 3);
                        Path("M-37,12 Q0,-39 37,12 Q24,6 12,13 Q0,7 -13,13 Q-25,7 -37,12 Z", pos.Item3, Navy, 2.3);
                        Path("M-13,12 Q-11,-9 0,-14 Q11,-9 12,12", Cream, Navy, 1.5);
                        Line(0, -15, 0, -20, Navy, 3);
                    });
                break;
            case "bakery":
                House("kitchen", -7, 113, 1.04, true);
                Under(15, 64, 1.32, () => Symbol("kitchen"));
                break;
            case "valley":
                Path("M-110,141 L-111,28 -74,45 -54,78 -40,126 Z M110,30 L73,45 49,111 111,144 Z", "#368779", Navy);
                foreach (int x in new[] { -76, 74 }) { Tree(x, 75, 1.07); Line(x, 44, x, 126, Brown, 5); }
                Path("M-90,47 Q0,110 90,47", null, Navy, 3);
                Path("M-85,79 Q0,139 85,79", null, Brown, 10);
                for (int k = -5; k <= 5; k++)
                {
                    int x = k * 14;
                    Line(x, 78 - k * k, x, 108 - k * k, "#FFDCAB", 2.6);
                }
                break;
            case "islet":
                Path("M8,41 L104,10 107,72 Z", "#80FFF5AD");
                House("tower", 1, 121, 0.93, true);
                Under(-88, 76, 0.86, () => Symbol("boat"));
                break;
            case "paper":
                for (int i = 0; i < 4; i++)
                    Cottage(-63 + 44 * i, 93, 1.34, i % 2 == 0 ? "#C35D45" : "#556484", false);
                Under(-80, 70, 0.95, PaperBoat);
                Under(-10, 35, 1.46, PaperBoat);
                break;
            case "bazaar":
                Path("M-31,115 L-15,44 13,44 29,115 Z", "#FFDF9A", Navy, 3);
                GlassPane(-9, 86, 17, 20, false);
                for (int i = 0; i < 4; i++)
                {
                    dc.PushTransform(new RotateTransform(i * 90 + 24, 0, 58));
                    Path("M-3,59 L-11,16 7,5 3,58 Z", Cream, Navy, 2.5);
                    Line(-8, 30, 4, 21, Orange, 6);
                    End();
                }
                Dot(0, 58, 8, Orange, Navy, 2.5);
                Cottage(53, 116, 1.3, "#CC5F50", false);
                break;
            case "peak":
                Path("M-103,109 L-40,17 8,78 48,45 102,104 Z", "#586A87", Navy, 2);
                Path("M-68,57 L-40,17 -11,54 -32,42 -39,56 -51,46 Z", "#E9F2F9");
                Oval(23, 90, 37, 38, "#B5DBDD", Navy, 3);
                Box(-17, 86, 80, 34, "#FFE6C3", 2, Navy, 2);
                GlassPane(11, 94, 23, 24, true);
                Path("M16,66 L60,19 76,35 31,78 Z", "#388896", Navy, 2.4);
                Line(58, 14, 81, 36, Cream, 6);
                break;
            case "reef":
                Under(0, 0, 1, () =>
                {
                    Box(-72, 48, 144, 75, "#EFAD75", 3, Navy, 2.6);
                    Path("M-83,50 L0,12 83,50 Z", Cream, Navy, 3);
                    foreach (int x in new[] { -68, -39, 29, 55 }) Box(x, 56, 12, 64, "#FDE4B5", 1, Navy, 2);
                    GlassPane(-24, 62, 47, 61, true);
                    Under(-25, 15, 1, () => Symbol("shell"));
                });
                Under(-90, 90, 1, () => Symbol("shell"));
                break;
            case "station":
                House("library", 1, 116, 1.03, false);
                Box(-65, 62, 36, 62, "#DE6447", 8, Navy, 2.8);
                Box(-60, 70, 26, 7, Navy, 1);
                Under(-12, 64, 1.34, () => Symbol("mail"));
                break;
            case "loop":
                Box(-103, 121, 212, 9, "#654C43", 2, Navy, 2);
                Line(-110, 18, 110, 18, Navy, 2.3);
                Path("M-30,46 L-3,18 19,43", null, Navy, 3);
                Under(-53, 21, 2.17, () => Symbol("ferry"));
                break;
        }
        if (weather == "阵雨")
            for (int i=0;i<w/6;i++) Line(i*73%(2*w)-w,i*47%138,i*73%(2*w)-w-2,i*47%138+6,"#ABE3F4F5",1.1);
        if (weather == "海雾") Box(-w,64,w*2,32,"#45F4FBFC");
        if (wide)
        {
            for (int i = 0; i < 3; i++) Gull(w * 0.64 + i * 24, 29 + i % 2 * 15, 0.5 + i * 0.16, stars ? Cream : Navy);
        }
    }

    void PaperBoat()
    {
        Path("M0,33 L22,38 38,4 56,38 72,27 57,52 19,52 Z", Cream, Navy, 2);
        Path("M0,33 L39,42 72,27 60,51 17,52 Z", "#F99D75", Navy, 2);
        Line(39, 42, 38, 4, "#89575B", 1.6);
    }
}
