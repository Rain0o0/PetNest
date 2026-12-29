using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PetNest.Contracts;

namespace PetNest.Harbor;

internal record RoomView(Interior Room, string View, int Hour, string Weather, bool Night, bool Away,
    bool Happy, bool Books, bool Pencils, bool Flags, int Plant, int Gifts, int? FishSketch, bool DockFlag);

internal sealed partial class Drawing
{
    public static readonly (string Key, int X, int Y)[] Corners =
    [
        ("wall", 98, 82), ("sill", 279, 150), ("window", 463, 85), ("wall2", 609, 82),
        ("lamp", 71, 191), ("photo", 185, 191), ("buddy", 373, 254), ("floor", 596, 254)
    ];

    void Lamp(bool lit)
    {
        if (lit)
        {
            var light = new RadialGradientBrush(B("#E2FFCF67").Color, B("#00FFCC63").Color);
            dc.DrawEllipse(light, null, new Point(0, -20), 69, 57);
            Path("M-14,-39 L-48,-1 49,-1 14,-39 Z", "#5DFFEE9F");
        }
        Box(-3, -41, 6, 40, "#42736E", 1.4, Navy, 2);
        Path("M-17,-3 Q-16,-10 -4,-10 L5,-10 Q16,-10 17,-3 Z", "#468B84", Navy, 2);
        Dot(0, -31, 8, lit ? "#FFF8A1" : "#FFF1CB", Brown);
        Path("M-14,-57 L14,-57 23,-32 -23,-32 Z", lit ? "#FFCB59" : "#E97855", Brown, 2);
        Path("M-9,-54 L-13,-36 -17,-36 -12,-54 Z", "#FFE290");
        Line(15, -31, 15, -20, Brown);
        Dot(15, -18, 2.8, "#FAAD54", Brown);
        Line(-15, -7, 15, -7, "#66AAA1");
    }

    void WallArt(string? item, double x, bool night)
    {
        if(item is "starclock" or "prints" or "skymap")
        {
            Line(x,5,x,27,Brown,2);
            Under(x-35,8,1.46,()=>PierArt(item));
        }
        else if(item=="pennants")
        {
            Under(x-50,0,2.1,()=>PierArt(item));
        }
        else if (item == "lantern")
        {
            Line(x, 6, x, 26, Brown, 2.4);
            if (night) Dot(x, 51, 38, "#40FFDB77");
            Box(x - 9, 23, 18, 6, Navy, 2);
            Oval(x, 46, 24, 19, "#EF7655", "#804B47", 2);
            Oval(x, 46, 16, 19, "#F89059", "#B85341");
            Oval(x, 46, 8, 19, night ? "#FFE284" : "#FDB169", "#C3593E");
            Box(x - 10, 64, 20, 4, Navy, 1);
            Line(x, 69, x, 78, "#B64643", 4);
        }
        else if (item == "album")
        {
            Box(x - 61, 62, 122, 9, "#A4644A", 2, "#784A37");
            for (int i = 0; i < 3; i++)
            {
                double y = i == 1 ? 21 : 29;
                Box(x - 54 + 37 * i, y, 35, 62 - y, "#F9E4B2", 2, Brown);
                Under(x - 51 + 37 * i, y + 2, 0.59, () => Symbol(i switch { 0 => "boat", 1 => "tower", _ => "shell" }));
            }
        }
        else
        {
            Path(FormattableString.Invariant($"M{x - 27},53 L{x},30 {x + 27},53"), null, "#B38163", 1.8);
            Dot(x, 30, 2.7, Brown);
            Box(x - 32, 45, 64, 23, "#32FFF8D6", 4, "#B9977A");
            Line(x - 16, 56, x + 16, 56, "#AD8B73", 1.3);
        }
    }

    void Plant(int stage)
    {
        Oval(0, 0, 25, 4, "#42644032");
        Path("M-19,-24 L19,-24 14,-2 -14,-2 Z", "#DA7858", Brown, 2);
        Box(-22, -29, 44, 8, "#EA9261", 3, Brown, 2);
        Path("M-15,-14 L-10,-10 -5,-14 0,-10 5,-14 10,-10 15,-14", null, Cream, 1.7);
        if (stage == 0) return;
        Oval(0, -28, 18, 2.5, "#79523B");
        if (stage == 1)
        {
            Path("M0,-30 Q1,-39 -7,-39 Q-7,-32 0,-30", "#7EB35B", "#487459");
            return;
        }
        for (int i = -2; i <= 2; i++)
        {
            double x = i * 8;
            double y = -66 + Math.Abs(i) * 7;
            Line(0, -29, x, y, "#347360", 2);
            Oval(x - 6, y + 6, 7, 4, i % 2 == 0 ? "#559C63" : "#82B95B", "#458960", 1);
            Oval(x + 6, y + 13, 6.7, 4, "#91C574", "#4A935A", 1);
            if (stage == 3)
            {
                Dot(x, y, 5, "#FFF2C0");
                Dot(x, y, 2.4, "#E78F39");
            }
        }
    }

    public void Inside(RoomView view, ImageSource? sprite, double aspect)
    {
        var slots = view.Room.Items;
        bool night = view.Night;
        string shade = night ? "#574A49" : "#AD6E50";
        string wood = night ? "#A56F57" : "#DA9264";
        dc.DrawRectangle(Fade(night ? "#405065" : "#F5D6A5", night ? "#617578" : "#FFF1CC"), null, new Rect(0, 0, 720, 222));
        for (int i = 0; i < 24; i++) Line(15 + i * 30, 0, 15 + i * 30, 208, night ? "#33788890" : "#3FFFECC8", 9);
        Box(0, 0, 720, 10, shade);
        Box(0, 10, 720, 4, wood);
        Box(0, 150, 720, 60, night ? "#3D5C64" : "#8DB9A0");
        for (int i = 0; i < 23; i++) Line(i * 33, 153, i * 33, 209, "#4D46786E", 1.5);
        Box(0, 144, 720, 8, shade);
        Box(0, 207, 720, 82, night ? "#986952" : "#D9A578");
        for (int i = 0; i < 12; i++) Line(70 * i, 212, 92 * i - 96, 290, "#55704B3D", 1.5);
        for (int i = 0; i < 3; i++) Line(0, 226 + i * 25, 720, 226 + i * 25, "#488C5E42", 1.8);
        Box(0, 203, 720, 10, shade);
        Box(206, 17, 302, 129, wood, 5, shade, 3);
        dc.PushTransform(new MatrixTransform(288 / 390.0, 0, 0, 115 / 163.0, 213, 23));
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, 390, 163)));
        Panorama(view.View, view.Hour, view.Weather, false, false, true);
        dc.Pop();
        dc.Pop();
        Line(352, 22, 352, 140, shade, 5);
        Line(209, 58, 501, 58, shade, 4);
        Box(196, 137, 320, 12, wood, 3, shade, 2);
        foreach (int direction in new[] { 1, -1 })
        {
            dc.PushTransform(new MatrixTransform(direction, 0, 0, 1, direction == 1 ? 195 : 519, 14));
            Path("M0,0 L62,0 Q55,44 25,72 L36,122 Q19,131 0,125 Q10,95 11,71 Q-4,42 0,0", night ? "#3B717B" : "#6FACA4", Navy, 1.6);
            Path("M16,0 Q19,38 16,70 L9,125 M34,0 Q30,49 17,70 L25,124", null, night ? "#599197" : "#B8DBBC", 3.7);
            Line(7, 71, 27, 71, "#EDB757", 7);
            dc.Pop();
        }
        if (view.Flags)
        {
            for (int j = 0; j < 7; j++)
            {
                int x = 222 + j * 40;
                int y = 11 + (3 - Math.Abs(j - 3)) * 5;
                Path(FormattableString.Invariant($"M{x},{y} l27,0 -14,20 Z"), new[] { "#F78764", "#F7D573", "#7ED6BC" }[j % 3], "#FFF1BF");
            }
        }
        WallArt(slots.GetValueOrDefault("wall"), 98, night);
        WallArt(slots.GetValueOrDefault("wall2"), 609, night);
        if (slots.ContainsKey("window"))
        {
            Line(463, 12, 463, 40, Navy, 1.6);
            Path("M447,55 Q448,36 463,36 Q478,36 479,55 Z", "#98D8CF", Navy, 1.6);
            Line(448, 55, 477, 55, "#F4F6BB", 2);
            Line(463, 55, 463, 73, Brown, 1.6);
            Dot(463, 62, 3.5, "#E87049", Brown);
            Box(459, 68, 8, 13, "#F3CD71", 1);
        }
        if (slots.ContainsKey("sill")) Under(278, 137, 0.96, () => Plant(view.Plant));
        if (view.FishSketch is int print)
        {
            Box(371, 93, 61, 44, "#B87754", 3, Navy, 2);
            Box(375, 97, 53, 36, Cream, 2);
            Under(404, 115, 0.46, () => Fish(print));
        }
        if (view.DockFlag)
        {
            Line(320, 96, 320, 137, Navy, 2.1);
            Dot(320, 95, 3, Cream, Navy);
            Path("M321,99 L349,99 342,109 349,119 321,119 Z", "#306F82", Navy);
            Under(332, 109, 0.57, () => Seal(2));
        }
        Oval(379, 247, 164, 35, "#3F616475");
        Oval(379, 244, 163, 34, "#4D9792", "#316C70", 2);
        Oval(379, 244, 151, 29, "#70AFA3", "#E6CD8F", 2);
        Box(27, 182, 16, 83, shade, 2, Brown, 1.5);
        Box(211, 182, 16, 83, shade, 2, Brown, 1.5);
        Box(32, 183, 189, 38, wood, 3, Brown, 1.6);
        Box(41, 187, 172, 28, "#9E674D", 3, Brown);
        Box(11, 171, 233, 14, wood, 3, Brown, 2.1);
        if (slots.ContainsKey("lamp")) Under(70, 173, 1.05, () => Lamp(night));
        if (slots.ContainsKey("photo"))
        {
            Box(158, 127, 52, 44, "#C07C4E", 2, "#784735", 2);
            Box(163, 132, 42, 34, "#FFE6BB", 1);
            if (view.Room.Photo != null) Under(169, 133, 0.63, () => Symbol("mail"));
            else Line(170, 157, 199, 157, "#EDBB89", 2);
        }
        if (view.Books)
        {
            Box(97, 163, 53, 8, "#497F77", 1, Navy);
            Box(101, 154, 46, 8, "#EF865C", 1, Brown);
            Line(102, 167, 144, 167, Cream, 2);
            Line(106, 158, 143, 158, Cream, 2);
        }
        if (view.Pencils)
        {
            Line(131, 140, 125, 119, Orange, 4);
            Line(133, 140, 134, 116, "#457E78", 4);
            Line(135, 140, 141, 122, "#E3AC52", 4);
            Box(122, view.Books ? 132 : 134, 21, view.Books ? 21 : 36, Cream, 3, Brown, 2);
            Dot(133, 143, 4, Orange);
        }
        Box(535, 162, 159, 63, wood, 2, Brown, 1.8);
        Box(542, 171, 145, 43, shade, 3, Brown, 1.8);
        Box(529, 156, 171, 10, wood, 3, Brown, 1.8);
        for (int k = 0; k < view.Gifts; k++) Under(549 + k * 47, 171, 0.85, () => Symbol(new[] { "shell", "boat", "star" }[k]));
        Oval(592, 242, 71, 11, "#314C3E36");
        if (slots.GetValueOrDefault("floor") is "greenbox" or "globe" or "jukebox")
        {
            Box(544,228,102,11,"#B36D47",4,Brown);
            Under(545,150,2.10,()=>PierArt(slots["floor"]));
            if(slots["floor"]=="greenbox" && night) Dot(597,198,40,"#23FFF8AF");
        }
        else if (slots.ContainsKey("floor"))
        {
            Box(538, 226, 126, 13, "#357976", 4, Navy);
            Under(560, 225, 0.57, () => Lighthouse(false));
            Cottage(604, 222, 0.9, "#C55A45", false);
            Tree(629, 222, 0.8);
            Under(620, 206, 0.55, () => Symbol("boat"));
        }
        Oval(374, 232, 73, 17, "#3B493B4B");
        Oval(374, 222, 67, 21, "#DA7959", Brown, 2);
        Oval(374, 216, 67, 19, "#F5B673", Brown, 2);
        if (!view.Away) Under(374, 222, 1.25, () => CompanionFigure(view.Happy, sprite, aspect));
        else Under(351, 175, 0.97, () => Symbol("mail"));
    }
}

internal sealed class InteriorMap(RoomView view) : Panel
{
    internal RoomView CurrentLight=>view;
    internal void Arrive(int local,string sky)
    {
        view=view with {Hour=local,Weather=sky,Night=PetNest.Tides.Daylight.Night(local)};
        InvalidateVisual();
    }
    protected override Size MeasureOverride(Size available)
    {
        foreach (UIElement child in Children) child.Measure(new Size(96, 31));
        double w = Math.Min(1100, available.Width);
        return new(w, Math.Clamp(w * 0.399, 219, 365));
    }

    protected override Size ArrangeOverride(Size size)
    {
        for (int i = 0; i < Children.Count; i++)
        {
            var slot = Drawing.Corners[i];
            var b = Children[i];
            double width = Math.Max(b.DesiredSize.Width, slot.Key switch
            {
                "floor" or "wall" or "wall2" or "buddy" => size.Width * 0.17,
                _ => size.Width * 0.102
            });
            double x = Math.Clamp(slot.X * size.Width / 720 - width / 2, 1, Math.Max(1, size.Width - width - 1));
            double bottom = slot.Y * size.Height / 288 + b.DesiredSize.Height / 2;
            double anchor = slot.Key switch
            {
                "wall" or "wall2" or "window" => 12, "lamp" or "photo" => 106, "sill" => 66, "buddy" => 142, _ => 166
            };
            double top = anchor * size.Height / 288;
            b.Arrange(new Rect(x, top, width, bottom - top));
        }
        return size;
    }

    protected override void OnRender(DrawingContext context)
    {
        context.PushClip(new RectangleGeometry(new Rect(RenderSize), 14, 14));
        var draw = new Drawing(context);
        draw.Fit(ActualWidth / 720, ActualHeight / 288);
        draw.Inside(view, PetFrame.Read(this), ActualHeight > 0 ? ActualWidth / ActualHeight * 0.4 : 1);
        draw.End();
        context.Pop();
    }
}
