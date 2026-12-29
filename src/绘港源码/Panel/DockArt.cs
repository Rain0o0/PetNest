using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed class Landing(string cargo, int index, bool lifted) : FrameworkElement
{
    bool moving;
    internal void Carry(bool hide)
    {
        moving=hide;
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var d = new Drawing(dc);
        double scale = Math.Min(ActualHeight / 198, ActualWidth / 124);
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, (ActualWidth - 124 * scale) / 2, ActualHeight - 198 * scale));
        d.Landing(moving && cargo.Length>0?cargo[..^1]:cargo, index, !moving && lifted);
        dc.Pop();
    }
}

internal sealed class SeaFrame(int fish, int distance, bool full, bool silhouette = false) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var d = new Drawing(dc);
        double z = ActualHeight / (full ? 155 : 76);
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize), 10, 10));
        dc.PushTransform(new MatrixTransform(z, 0, 0, z, ActualWidth / 2, 0));
        if (full) d.Pool(fish, distance, (int)(ActualWidth / z / 2) + 1);
        else d.Under(0, 40, 0.88, () => d.Fish(fish, silhouette));
        dc.Pop();
        dc.Pop();
    }
}

internal sealed class ArcadeArt(string kind, int number = 0, string? place = null, bool tile = false,bool hide=false) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize), 7, 7));
        var d = new Drawing(dc);
        if (kind == "puzzle")
        {
            int parts = tile ? 3 : 1;
            double z = ActualHeight * parts / 144;
            double middle = ActualWidth * (parts * 0.5 - number % 3);
            dc.PushTransform(new MatrixTransform(z, 0, 0, z, middle, -(number / 3) * ActualHeight));
            d.Shoreline(place ?? "islet", (int)(ActualWidth * parts / z / 2 + 2), tile);
            dc.Pop();
            if (tile && !hide)
            {
                d.Box(5, 5, 25, 23, "#EE193A44", 6);
                d.Caption(17.5, 16, (number + 1).ToString(), 14, Drawing.Cream);
            }
        }
        else
        {
            double scale = Math.Min(ActualWidth / 112, ActualHeight / 74);
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, (ActualWidth - 112 * scale) / 2, (ActualHeight - 74 * scale) / 2));
            d.Festival(kind, number, tile);
            dc.Pop();
        }
        dc.Pop();
    }
}

internal sealed partial class Drawing
{
    static readonly string[] Crates = ["#F19759", "#75BCE9", "#95D3A4"];

    void Seal(int code)
    {
        switch (code)
        {
            case 0:
                Dot(0, 0, 7, "#FFCF58", Navy, 1.6);
                for (int i = 0; i < 8; i++)
                {
                    dc.PushTransform(new RotateTransform(45 * i));
                    Line(0, 10, 0, 13, Navy, 2);
                    End();
                }
                break;
            case 1:
                Path("M4,-11 A12,12 0 1 0 11,6 Q-6,8 4,-11 Z", "#FFEFAC", Navy, 1.8);
                Dot(8, -7, 1.6, Navy);
                break;
            case 2:
                Path("M0,-13 L4,-5 14,-4 7,3 9,13 0,8 -9,13 -7,3 -14,-4 -4,-5 Z", "#FFE28E", Navy, 1.7);
                break;
            default:
                Path("M-10,-4 L9,-4 3,-10 M9,4 L-10,4 -4,10", null, Navy, 3);
                break;
        }
    }

    internal void Crate(int type)
    {
        Box(-41, -18, 82, 36, Crates[type], 5, Navy, 2.5);
        Box(-36, -14, 72, 28, "#20FFFEFE", 3, "#573E4347", 1.3);
        foreach (int x in new[] { -29, 24 })
        {
            Box(x, -17, 6, 34, "#FFDC96", 0, Navy, 1.15);
            Dot(x + 3, -12, 1.3, Brown);
            Dot(x + 3, 12, 1.3, Brown);
        }
        Dot(0, 0, 15, Cream, Navy);
        Under(0, 0, 0.88, () => Seal(type));
    }

    internal void Landing(string cargo, int index, bool lifted)
    {
        Line(14, 18, 14, 170, "#527F80", 4);
        Path("M14,18 L60,18 51,27 14,27 Z", index == 3 ? "#DACDB2" : Crates[index], Navy, 1.8);
        Dot(14, 15, 4, Cream, Navy);
        for (int k = 0; k < 3; k++)
        {
            int y = 136 - k * 38;
            if (k >= cargo.Length) Box(24, y - 15, 76, 30, "#55BBCEBC", 4);
            else Under(62, y - (lifted && k == cargo.Length - 1 ? 13 : 0), 1, () => Crate(cargo[k] - 'A'));
        }
        if (lifted)
        {
            Line(62, 0, 62, 142 - cargo.Length * 38, Navy, 3);
            Box(55, 138 - cargo.Length * 38, 14, 8, Orange, 3, Navy, 1.7);
        }
        Box(5, 155, 114, 10, "#CD915B", 3, Navy, 2);
        Box(11, 165, 102, 22, "#AC6E4F", 3, Navy, 2);
        Box(13, 166, 98, 17, "#BE8152", 1);
        Dot(62, 174, 19, index == 3 ? "#DFD7C7" : Crates[index], Navy, 2.6);
        Dot(62, 174, 15, Cream);
        Under(62, 174, 0.94, () => Seal(index));
    }

    internal void Fish(int id, bool muted = false)
    {
        string tone = muted ? "#6F888C" : PierRod.Species[id].Color;
        string trim = muted ? "#607983" : id % 3 == 0 ? "#E8804C" : id % 3 == 1 ? "#328D91" : "#936092";
        string belly = muted ? "#879698" : Cream;
        if (id % 3 == 0)
            Path("M-21,0 Q-48,-24 -52,-15 Q-45,-1 -54,16 Q-46,23 -21,0 Z", trim, Navy, 2);
        else if (id % 3 == 1)
            Path("M-23,3 Q-43,-26 -54,-18 L-45,0 -58,18 Q-39,24 -23,3 Z", tone, Navy, 2);
        else
            Path("M-21,0 L-55,-26 Q-46,1 -53,26 Z", trim, Navy, 1.8);
        if (id == 7)
        {
            Path("M17,-17 Q19,-44 34,-33", null, Navy, 2.5);
            Dot(35, -32, 8, "#72FFE794");
            Dot(35, -32, 5, "#FFF08F", Navy);
        }
        else if (id % 3 == 2) Path("M-25,-7 L-29,-28 -18,-22 -13,-34 7,-19 Z", trim, Navy, 2);
        else Path("M-26,-12 Q-15,-43 16,-14 Z", trim, Navy, 2);
        Path("M-32,0 C-12,-39 40,-23 44,1 C38,28 -16,34 -32,0 Z", tone, Navy, 2.6);
        Path("M-22,8 Q9,21 40,5 Q30,26 1,21 Q-14,19 -22,8 Z", belly);
        switch (id % 3)
        {
            case 0:
                Path("M-16,-13 Q-6,-6 -11,12 M-6,-18 Q6,-8 2,2", null, trim, 4.8);
                break;
            case 1:
                for (int j = 0; j < 6; j++) Dot(-15 + j * 5, -10 + j % 2 * 7, 2.6, trim);
                break;
            default:
                Path("M-22,-3 Q-12,-15 -6,-4 Q2,3 9,-10", null, belly, 3.7);
                break;
        }
        Path("M-1,3 Q13,8 2,13 Q-13,15 -12,5 Z", trim, Navy);
        if (muted) { Caption(17, -1, "?", 19, Cream); return; }
        Dot(24, -5, 8, "#FFF9E6", Navy, 1.6);
        Dot(27, -5, 4, Navy);
        Dot(28, -7, 1.5, Cream);
        Oval(23, 6, 4, 2, "#FFA493");
        Path("M34,5 Q38,8 42,3", null, Navy, 1.9);
        if (id == 8)
            for (int j = 0; j < 4; j++) Dot(-21 + j * 9, -4 - j % 2 * 7, 2.6, Cream, Brown, 1.2);
    }

    internal void Pool(int fish, int distance, int w)
    {
        int depth = fish / 3;
        dc.DrawRectangle(Fade(new[] { "#80D9D3", "#54AF9A", "#35667C" }[depth],
            new[] { "#247D95", "#1B615F", "#243751" }[depth]), null, new Rect(-w, 0, w * 2, 155));
        Under(-w, 0, 1, () => WaterLines(2 * w, 145, 5, w / 4));
        for (int i = -w; i < w; i += 114)
            Under(i, 0, 1, () => Path("M0,0 L63,0 -12,155 -49,155 Z", "#16FFFFCB"));
        for (int x = -w; x <= w + 35; x += 49)
        {
            int height = Math.Abs(x % 33);
            Oval(x, 164, 48, 23 + height / 2, depth == 0 ? "#DEC389" : "#275660", Navy, 1.6);
            if (depth == 1 || Math.Abs(x) > w * 0.7)
                Under(x, 143, 0.65 + height / 54.0, () =>
                {
                    Path("M0,0 Q-2,-15 -12,-46 Q5,-36 6,-12 Q7,-45 23,-64 Q19,-17 11,-1 Z", depth == 2 ? "#A683AD" : "#67AD75", Navy, 2);
                    Path("M-3,0 Q-22,-7 -21,-28 Q-3,-21 6,0 Z", "#A6C875", Navy, 1.7);
                });
        }
        int xFish = (int)(Math.Clamp(distance / 12d, 0, 1) * (w * 0.9) - w * 0.38);
        if (distance >= 0)
        {
            Line(-w * 0.49, 0, -w * 0.49, 31, Cream, 2.2);
            Line(-w * 0.49, 31, xFish + 40, 77, "#BCFFF9D9", 1.8);
            Under(-w * 0.49 - 21, 11, 0.86, () => Symbol("buoy"));
        }
        else xFish = 0;
        Under(xFish, 80, 1.41, () => Fish(fish));
        for (int k = 0; k < 4; k++)
            Dot(xFish + 66 + 8 * (k % 2), 71 - k * 15, 3 + k, "#19EEFFFF", "#D7D9FFF8", 1.3);
    }

    internal void Festival(string kind, int id, bool tile)
    {
        if (!tile) Box(0, 0, 112, 74, kind switch { "sky" => "#224C61", "shelf" or "cargo" => "#FBE3B6", "rod" => "#A0E1DF", _ => "#C8E6D8" }, 10);
        switch (kind)
        {
            case "cargo":
                Under(32, 52, 0.61, () => Crate(1));
                Under(82, 52, 0.61, () => Crate(0));
                Under(32, 29, 0.61, () => Crate(2));
                Line(82, 0, 82, 27, Navy, 2.5);
                Box(76, 22, 12, 7, "#F9BB4B", 2, Navy);
                Line(0, 65, 112, 65, Brown, 3.5);
                break;
            case "rod":
                Under(64, 41, 0.83, () => Fish(2));
                Line(7, 61, 102, 61, "#69B7C0", 2);
                Dot(95, 14, 5, "#93DDE3", Cream, 2);
                Dot(86, 21, 2.5, "#93DDE3", Cream, 2);
                break;
            case "palette":
                if (!tile)
                {
                    Oval(56, 39, 42, 25, Cream, Navy, 2.3);
                    Dot(53, 42, 6, Glass, Navy);
                    Dot(34, 30, 7, Orange, Navy);
                    Dot(53, 23, 6, "#DA5657", Navy);
                    Dot(73, 30, 6, "#5CA6D7", Navy);
                    Line(60, 49, 96, 10, Navy, 9);
                    Line(60, 49, 96, 10, Orange, 5);
                    Path("M50,62 Q48,44 60,46 Q67,54 50,62", "#3C8C76", Navy, 2);
                }
                else
                {
                    string tone = new[] { "#D43A3A", "#2F69BE", "#FFCD36", "#27B3A9", "#9F5ABE", "#F3873F" }[id];
                    Dot(55, 36, 34, Cream);
                    if (id == 0) Dot(55, 36, 25, tone, Navy, 2.7);
                    else if (id == 4) Box(31, 12, 48, 48, tone, 4, Navy, 2.7);
                    else Path(id switch
                    {
                        1 => "M55,8 L83,57 27,57 Z",
                        2 => "M55,7 L83,36 55,65 27,36 Z",
                        3 => "M55,7 L64,27 85,28 69,42 74,64 55,53 36,64 41,42 25,28 46,27 Z",
                        _ => "M46,9 H64 V27 H82 V45 H64 V63 H46 V45 H28 V27 H46 Z"
                    }, tone, Navy, 2.6);
                }
                break;
            case "beats":
                if (tile)
                {
                    Box(24, 25, 64, 35, new[] { "#F78758", "#E8C658", "#5CC1B6", "#BC9CDD" }[id], 8, Navy, 3);
                    Path("M29,32 L39,54 54,31 69,54 83,30", null, Cream, 3);
                    Oval(56, 25, 32, 12, Cream, Navy, 3);
                    Dot(55, 25, 6, Orange);
                    Line(65, 20, 87, 3, Brown, 5);
                }
                else Under(20, 0, 1.53, () => Symbol("sound"));
                break;
            case "shelf":
                for (int i = 0; i < (tile ? 1 : 5); i++)
                {
                    int x = tile ? 32 : 11 + i * 18, y = 14 + (i + id) % 2 * 5, w = tile ? 48 : 16;
                    Box(x, y, w, 64 - y, new[] { "#D77361", "#EAB064", "#57A798", "#6E93CC", "#A585C0" }[(i + id) % 5], 3, Navy, 2.4);
                    Box(x + 3, y + 8, w - 6, 7, Cream, 1);
                    Line(x + 4, 56, x + w - 4, 56, Navy);
                }
                Line(8, 65, 104, 65, Navy, 3);
                break;
            case "sky":
                if (tile) Dot(55, 36, 34, "#1D445D");
                else
                {
                    Path("M10,48 L35,19 55,47 96,22", null, Glass);
                    Dot(10, 48, 3, Cream);
                    Dot(35, 19, 5, Cream);
                    Dot(96, 22, 4, Cream);
                }
                Under(tile ? 28 : 30, tile ? 9 : 16, 1.14, () => Symbol("star"));
                break;
        }
    }
}
