using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed class StudySketch(string subject, int lesson, int variant) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize), 11, 11));
        var pen = new Drawing(dc);
        pen.Fit(ActualWidth / 156, ActualHeight / 108);
        pen.Sheet(subject, lesson, variant);
        pen.End();
        dc.Pop();
    }
}

internal sealed partial class Drawing
{
    internal void Sheet(string subject, int lesson, int turn)
    {
        bool night = subject is "astro" or "music" or "photo";
        string ink = night ? Cream : Navy;
        Box(0, 0, 156, 108, night ? "#204154" : "#F5EAD1");
        for (int y = 0; y <= 108; y += 12)
            for (int x = 6; x < 156; x += 12)
                Dot(x, y, 1, night ? "#395569" : "#DACDAB");
        void Wheel(int x, int y, string mark)
        {
            Dot(x, y, 15, "#F6C567", Brown, 2);
            Dot(x, y, 11, "#FFDE93", Brown, 1);
            Caption(x, y, mark, 13, Navy);
        }
        void Leaf(int x, int y, string label, string tone = "#FBFFED")
        {
            Box(x, y, 53, 31, tone, 4, Navy, 1.6);
            Caption(x + 26, y + 15, label, 13, Navy);
        }
        switch (subject)
        {
            case "code":
                if (lesson == 2)
                {
                    Line(13, 33, 143, 33, Navy, 2);
                    Line(13, 64, 143, 64, Navy, 2);
                    for (int k = 1; k <= 6; k++)
                    {
                        Box(k * 22 - 9, 37, 19, 23, k == 6 ? Orange : k <= 2 + turn ? "#C7BFAF" : Glass, 4, Navy, 1);
                        Caption(k * 22, 49, k.ToString(), 12, Navy);
                    }
                    Path("M136,79 L17,79 M27,72 L16,79 27,86", null, Brown, 2.5);
                }
                else if (lesson == 3)
                {
                    int steps = turn + 2;
                    for (int k = 0; k < steps; k++)
                    {
                        int y = 54 + (k * 2 - steps + 1) * 13;
                        Box(12, y - 10, 56, 21, k == 0 ? Glass : Cream, 4, Navy, 1.4);
                        Caption(40, y, "ID: 7", 12, Navy);
                        Line(68, y, 93, 54, Navy, 1.5);
                    }
                    Under(83, 26, 1.27, () => Symbol("mail"));
                }
                else
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Leaf(12, 8 + k * 31, lesson == 4 ? $"#{k + 1}" : $"ID: {k + 1}", k == turn ? Glass : Cream);
                        Line(67, 23 + k * 31, 90, 46 + k * 6, Navy, 1.6);
                    }
                    Under(83, 26, 1.27, () => Symbol("library"));
                }
                break;
            case "cook":
                Oval(79, 88, 64, 9, "#DBC9A1");
                Under(12, 20, 1.5, () => Symbol(lesson == 2 ? "riceball" : "kitchen"));
                Box(93, 21, 43, 66, "#FCFAE3", 7, Navy, 2);
                Box(95, 30 + turn * 5, 39, 53 - turn * 5, Glass, 3);
                for (int k = 0; k < 5; k++) Line(95, 32 + k * 10, k % 2 == 0 ? 111 : 104, 32 + k * 10, Navy, 1.6);
                Line(88, 19, 137, 19, Brown, 4);
                break;
            case "art":
                if (lesson == 2)
                {
                    Line(9, 45, 149, 45, Brown);
                    Path("M16,100 L138,45 16,6", null, "#789473", 1.1);
                    Dot(138, 45, 3, Orange);
                    foreach (int x in new[] { 27, 70, 98 })
                    {
                        Line(x, 45 + (138 - x) * 0.45, x, 45 - (138 - x) * 0.32, Navy, 3.2);
                        Dot(x, 45 - (138 - x) * 0.32, (138 - x) * 0.066, "#FFCC70", Navy);
                    }
                }
                else
                {
                    Dot(56, 50, 34, "#80BAB2", Navy, 2);
                    Dot(99, 50, 34, new[] { "#60E36C4F", "#99E36C4F", "#CCE36C4F" }[turn], Navy, 2);
                    Line(20, 91, 65, 91, Navy, 3);
                    for (int k = 0; k < 4; k++) Line(89 + 12 * k, 91, 96 + 12 * k, 91, Navy, 3);
                }
                break;
            case "music":
                for (int k = 0; k < 5; k++) Line(12, 36 + k * 10, 144, 36 + k * 10, "#8BB8B6", 1.2);
                for (int k = 0; k < 4; k++)
                {
                    int x = k * 31 + 23, y = 72 - (k + turn) % 3 * 10;
                    Oval(x, y, 8, 5.5, k == turn ? Orange : Cream);
                    Line(x + 7, y, x + 7, y - 31, k == turn ? Orange : Cream, 3);
                }
                break;
            case "garden":
                if (lesson == 1)
                {
                    int a = 20 + turn * 10, b = 60 + turn * 20;
                    Under(9, 6, 1.2, () => Symbol("green"));
                    Under(86, 6, 1.2, () => Symbol("green"));
                    Leaf(12, 67, $"{a * 9 / 10}/{a}");
                    Leaf(89, 67, $"{b * 8 / 10}/{b}");
                }
                else
                {
                    for (int k = 0; k < 5; k++)
                    {
                        int h = lesson == 3 ? new[] { 8 + 2 * turn, 6 + 2 * turn, 7 + 2 * turn, 1, 9 + 2 * turn }[k] * 4 : 15 + ((k + turn) % 3) * 14;
                        int x = 24 + k * 27;
                        Line(x, 77, x, 77 - h, "#206D63", 2.5);
                        Oval(x - 5, 74 - h, 6, 4, "#7FAD63", "#25635A");
                        Oval(x + 5, 68 - h, 6, 4, "#C3CF73", "#25635A");
                        Box(x - 10, 79, 20, 14, Orange, 3, Navy);
                    }
                    Line(9, 77, 147, 77, Brown, 3);
                }
                break;
            case "photo":
                Box(18, 9, 120, 90, "#6CAEB4", 3, Cream);
                Dot(42, 38, 15, "#FFDC86");
                Path("M18,71 L68,39 85,60 107,49 138,73 138,98 18,98 Z", "#356475");
                if (lesson == 1)
                {
                    Box(18, 9, 120, 11, "#99121B20");
                    Box(18, 88, 120, 11, "#99121B20");
                    Line(18, 20, 138, 20, Cream, 1.5);
                    Line(18, 88, 138, 88, Cream, 1.5);
                }
                else if (lesson == 3)
                {
                    Gull(58 + turn * 11, 39, 1.8, Navy);
                    Line(108, 39, 128, 39, ink, 2.4);
                }
                else Under(52, 29, 1.1, () => Symbol("camera"));
                break;
            case "words":
                Box(13, 12, 130, 84, "#FFF9E5", 6, Navy, 2);
                Box(104, 20, 29, 31, Glass, 3, Brown);
                Under(105, 21, 0.56, () => Symbol("boat"));
                for (int k = 0; k < 4; k++) Line(27, 31 + k * 14, k < 2 ? 83 : 124, 31 + k * 14, "#87A8AD", 1.6);
                Line(35, 30 + turn * 14, 75, 30 + turn * 14, Orange, 5);
                break;
            case "astro":
                for (int k = 0; k < 19; k++) Dot(k * 53 % 146 + 5, k * 37 % 94 + 6, 1.6, "#B9DCDC");
                Dot(78, 54, 37, "#284C5A", "#96CBCE");
                Dot(78, 54, 13, "#58A996", Glass, 2);
                foreach (var (x, y) in new[] { (41,54), (78,17), (115,54), (78,91) }) Dot(x, y, 7, "#93A6AA", Cream, 1.4);
                Line(78, 54, 115, 54, "#A5D3D7");
                Dot(115, 54, 7, "#FFE69E");
                Under(7, 8, 0.54, () => Symbol("star"));
                break;
            case "craft":
                Box(17, 15, 122, 78, "#F4B876", 1, Brown);
                Box(32, 30, 92, 48, Cream, 1, Navy);
                for (int x = 22; x <= 138; x += 8) { Line(x, 30, x + 3, 30, Brown, 2); Line(x, 78, x + 3, 78, Brown, 2); }
                for (int y = 21; y <= 90; y += 8) { Line(32, y, 32, y + 3, Brown, 2); Line(124, y, 124, y + 3, Brown, 2); }
                Under(57, 33, 0.87, () => Symbol("boat"));
                break;
            case "money":
                Box(16, 30, 83, 58, "#589E93", 9, Navy, 2.3);
                Box(68, 47, 37, 22, Glass, 4, Navy, 2);
                Dot(78, 58, 4, "#F9C276", Navy);
                Wheel(37, 30, "1");
                Wheel(62, 21, "2");
                Wheel(116, 77, "?");
                break;
            case "map":
                Path("M16,21 L57,10 98,22 140,10 140,89 99,99 57,89 16,99 Z", "#ABCE93", Navy, 2);
                Path("M16,80 Q55,70 78,89 L106,44 Q115,24 140,25 L140,88 99,99 57,89 16,99 Z", "#77BDCB");
                Line(57, 10, 57, 88, Cream);
                Line(98, 22, 98, 99, Cream);
                Path("M34,68 L47,52 73,60 85,31 119,39", null, "#BF593D", 3);
                Dot(34, 68, 5, Cream, Navy);
                Dot(119, 39, 5, Orange, Navy);
                break;
            default:
                if (lesson == 3)
                {
                    Box(16, 16, 124, 25, "#F6E5B8", 0, Brown);
                    Box(16, 41, 124, 25, "#EAC179", 0, Brown);
                    Box(16, 66, 124, 25, "#7A9D9B", 0, Brown);
                    Path("M81,16 L69,48 78,59 67,91", null, Navy, 3);
                }
                else
                {
                    Under(17, 22, 1.3, () => Symbol("shell"));
                    Under(78, 20, 1.3, () => Symbol(lesson == 2 ? "sound" : "library"));
                }
                break;
        }
    }
}
