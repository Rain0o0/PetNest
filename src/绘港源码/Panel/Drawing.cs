using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed partial class Drawing(DrawingContext dc)
{
    internal const string Navy = "#214451", Cream = "#FFF4D6", Orange = "#EB8157", Brown = "#94563D", Glass = "#95D5D2";
    static readonly Dictionary<string, SolidColorBrush> colors = new();
    internal static SolidColorBrush B(string color)
    {
        if (colors.TryGetValue(color, out var b)) return b;
        b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        b.Freeze();
        colors[color] = b;
        return b;
    }
    internal static LinearGradientBrush Fade(string a, string b, bool horizontal = false) =>
        new(B(a).Color, B(b).Color, horizontal ? 0 : 90);
    static Pen? Stroke(string? color, double size) => color == null ? null : new Pen(B(color), size)
        { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
    internal void Box(double x, double y, double w, double h, string fill, double radius = 0, string? edge = null, double size = 1.5) =>
        dc.DrawRoundedRectangle(B(fill), Stroke(edge, size), new Rect(x, y, w, h), radius, radius);
    internal void Dot(double x, double y, double r, string fill, string? edge = null, double size = 1.5) =>
        dc.DrawEllipse(B(fill), Stroke(edge, size), new Point(x, y), r, r);
    internal void Oval(double x, double y, double rx, double ry, string fill, string? edge = null, double size = 1.5) =>
        dc.DrawEllipse(B(fill), Stroke(edge, size), new Point(x, y), rx, ry);
    internal void Line(double x, double y, double x2, double y2, string color, double size = 1.8) =>
        dc.DrawLine(Stroke(color, size), new Point(x, y), new Point(x2, y2));
    internal void Path(string data, string? fill, string? edge = null, double size = 1.6) =>
        dc.DrawGeometry(fill == null ? null : B(fill), Stroke(edge, size), Geometry.Parse(data));
    internal void Under(double x, double y, double zoom, Action paint)
    {
        dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, x, y));
        paint();
        dc.Pop();
    }
    internal void Fit(double x, double y) => dc.PushTransform(new ScaleTransform(x, y));
    internal void End() => dc.Pop();
    internal void Caption(double x, double y, string s, double fontSize, string color)
    {
        var txt = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            fontSize, B(color), 1.0);
        dc.DrawText(txt, new Point(x - txt.Width / 2, y - txt.Height / 2));
    }

    internal void Symbol(string kind, string ink = Navy)
    {
        switch (kind)
        {
            case "ferry":
                Box(9, 7, 30, 31, "#5EB6AE", 7, ink, 2.2);
                Box(13, 14, 22, 11, "#E6F8EB", 2, ink);
                Line(24, 14, 24, 25, ink);
                Dot(16, 31, 3, "#FFF5A9", ink);
                Dot(32, 31, 3, "#FFF5A9", ink);
                Line(20, 10.5, 28, 10.5, ink);
                Line(16, 38, 11, 44, ink, 2.5);
                Line(32, 38, 37, 44, ink, 2.5);
                Line(14, 42, 34, 42, ink, 2);
                break;
            case "green":
            case "soil":
                Box(11, 28, 26, 5, "#FFA06D", 2, ink, 2);
                Path("M13,33 L35,33 32,43 16,43 Z", "#DA805D", ink, 2);
                Path("M13,27 Q23,21 35,27 Z", Brown, ink);
                if (kind == "soil") break;
                Path("M24,26 Q23,17 30,13", null, ink, 2.4);
                Path("M25,19 Q23,5 41,6 Q40,22 25,19 Z", "#6FBD7C", ink, 2);
                Path("M22,22 Q9,25 7,11 Q22,10 22,22 Z", "#ABD87E", ink, 2);
                Line(25, 19, 33, 13, ink, 1.4);
                Line(22, 22, 15, 17, ink, 1.4);
                break;
            case "tower":
                Path("M4,42 Q15,39 24,41 T44,41", null, "#478895", 3);
                Path("M19,14 L29,14 34,39 14,39 Z", Cream, ink, 2);
                Path("M18,23 L29,19 30,25 17,30 Z", "#E96B4E");
                Box(18, 9, 12, 8, "#FFD05F", 1, ink, 2);
                Path("M15,10 L24,4 33,10 Z", "#ED7651", ink, 2);
                Line(14, 17, 34, 17, ink, 2.6);
                Box(22, 32, 4, 6, ink, 1);
                Line(8, 12, 12, 12, "#E79D32", 2.4);
                Line(36, 12, 40, 12, "#E79D32", 2.4);
                break;
            case "kitchen":
                Path("M5,30 C4,19 13,9 26,9 C39,9 45,20 43,31 Q42,39 26,39 Q6,39 5,30 Z", "#DC804C", ink, 2.1);
                Path("M6,26 C10,7 39,3 42,27 Q35,34 25,34 Q11,34 6,26 Z", "#F5B85B");
                Path("M13,16 Q18,17 19,24 M22,11 Q27,14 28,21 M31,12 Q35,15 36,20", null, "#FFF2BA", 3.4);
                break;
            case "lamp":
                Dot(24, 22, 18, "#FFF0B4");
                Box(21, 23, 6, 17, "#41A095", 1, ink, 2);
                Line(37, 20, 37, 29, ink, 1.6);
                Dot(37, 30, 2.4, "#EC9056", ink, 1.4);
                Path("M15,7 L32,7 40,23 8,23 Z", "#FFC760", ink, 2.1);
                Line(18, 10, 14, 20, "#FFF9BF", 3.6);
                Path("M10,42 Q10,37 15,37 L33,37 Q38,37 38,42 Z", "#62B9AC", ink, 2);
                break;
            case "riceball":
                Path("M6,34 Q5,30 16,12 Q24,0 32,12 L42,30 Q46,41 32,41 L16,41 Q7,41 6,34 Z", "#FFFBE6", ink, 2);
                Path("M8,35 Q19,38 40,34 Q39,40 33,40 L15,40 Q10,40 8,35 Z", "#EAC8A8");
                Box(17, 25, 14, 16, "#275757", 1.6, ink, 1.8);
                Line(19, 28, 24, 28, "#669681");
                Line(14, 25, 16, 22, "#DDAE81");
                Line(22, 14, 23, 17, "#DDAE81");
                Line(30, 18, 32, 20, "#DDAE81");
                break;
            case "list":
                Box(8, 7, 32, 36, "#70B1AF", 4, ink, 2);
                Box(12, 11, 24, 28, "#FFF4D5", 2, ink);
                Box(18, 5, 12, 8, "#F2AD65", 2, ink);
                foreach (int row in new[] { 19, 26, 33 })
                {
                    Dot(17, row, 1.6, "#D16E50");
                    Line(22, row, 31, row, "#366A73");
                }
                break;
            case "sound":
                Path("M17,32 L17,11 37,6 37,28", null, ink, 3.3);
                Path("M18,12 L36,8 36,14 18,19 Z", "#A59AD7", ink, 2);
                Oval(11, 34, 7, 5, "#ED8866", ink, 2);
                Oval(31, 30, 7, 5, "#ED8866", ink, 2);
                break;
            case "library":
                Path("M5,12 Q15,8 24,14 Q33,8 43,12 L43,39 Q33,35 24,41 Q15,35 5,39 Z", "#6CB7B1", ink, 2);
                Path("M7,9 Q16,5 24,11 Q32,5 41,9 L41,35 Q33,32 24,37 Q16,32 7,35 Z", "#FFF7DA", ink, 2);
                Line(24, 12, 24, 36, ink);
                Path("M31,8 L31,23 34,20 37,22 37,8", "#F48F61", ink);
                Line(12, 16, 19, 17, "#BE9471");
                Line(12, 21, 19, 22, "#BE9471");
                Line(12, 26, 17, 27, "#BE9471");
                break;
            case "mail":
                Box(4, 11, 40, 28, "#FFF0D5", 4, ink, 2.2);
                Path("M6,37 L22,22 Q24,20 26,22 L42,37", "#FDDBA8", ink, 1.7);
                Path("M5,13 L22,27 Q24,29 26,27 L43,13", "#FFF5D8", ink, 2);
                Dot(24, 26, 4, "#D45D45", ink);
                break;
            case "boat":
                Path("M5,29 L43,29 35,39 13,39 Z", "#D6744F", ink, 2.3);
                Path("M22,5 L22,26 7,26 Z", Cream, ink, 2);
                Path("M26,10 Q37,16 40,26 L26,26 Z", "#FFFDF1", ink, 2);
                Line(24, 5, 24, 29, ink, 2);
                Line(10, 43, 37, 43, "#388D9F", 2);
                break;
            case "buoy":
                Path("M12,37 L17,18 Q24,11 31,18 L36,37 Z", "#FFF3A8", ink, 2);
                Box(15, 23, 18, 6, "#FF8762", 1, ink, 1);
                Dot(24, 10, 4, "#FFD157", ink);
                Line(8, 39, 40, 39, ink, 2.8);
                break;
            case "rock":
                Path("M4,34 L12,21 21,17 25,10 37,18 43,34 Z", "#78949A", "#405A67", 2);
                Path("M12,21 L21,17 25,10 28,21 23,19 17,25 Z", "#AABDBC");
                Line(8, 38, 37, 38, "#5399A8", 2.5);
                break;
            case "shell":
                Path("M19,40 L5,22 Q4,15 11,15 Q11,8 19,10 Q24,3 29,10 Q37,8 37,15 Q45,15 43,22 L29,40 Z", "#FFB88A", ink, 2);
                Path("M11,16 L21,36 M20,11 L23,35 M28,11 L25,35 M37,16 L27,36", null, "#D87758", 1.7);
                Box(17, 36, 14, 5, Cream, 2, ink);
                break;
            case "star":
                Path("M24,4 L30,17 44,19 34,29 36,43 24,36 12,43 14,29 4,19 18,17 Z", "#FFD071", ink, 2.2);
                break;
            case "check":
                Dot(24, 24, 19, "#14796B", "#E5F6D3", 2);
                Path("M15,24 L21,30 33,17", null, "#FFF9E9", 3.2);
                break;
            case "closed":
                Box(8, 4, 32, 40, "#2F7779", 5, ink, 2);
                Box(12, 8, 24, 32, "#2F7779", 3, "#93CEBC");
                Path("M24,13 L31,24 24,35 17,24 Z", Cream);
                Dot(24, 24, 3.5, Orange);
                break;
            case "water":
                Path("M5,22 Q10,17 16,22 T28,22 T41,22 M11,29 Q16,25 22,29 T35,29", null, "#68B3C0", 2);
                break;
            default:
                Box(7, 10, 34, 28, "#6EB8B6", 4, ink, 2);
                Box(12, 7, 9, 4, "#FFD693", 1.5, ink, 1.5);
                Dot(26, 24, 9, "#FFF6D9", ink, 2);
                Dot(26, 24, 5, "#55858E");
                Dot(24, 22, 1.6, "White");
                break;
        }
    }

    internal void Tracks(int shape, bool lit, bool first, bool end)
    {
        if (shape == 0)
        {
            Under(9, 9, 0.64, () => Symbol("green"));
            return;
        }
        string edge = lit ? "#95502D" : "#416476";
        string core = lit ? "#FFC568" : "#C0DBD7";
        string d = shape switch
        {
            5 => "M24,0 L24,48", 10 => "M0,24 L48,24",
            3 => "M24,0 Q24,24 48,24", 6 => "M48,24 Q24,24 24,48",
            9 => "M0,24 Q24,24 24,0", _ => "M0,24 Q24,24 24,48"
        };
        var curve = Geometry.Parse(d);
        dc.DrawGeometry(null, new Pen(B(edge), 12), curve);
        dc.DrawGeometry(null, new Pen(B(core), 7), curve);
        dc.DrawGeometry(null, new Pen(B(edge), 7) { DashCap = PenLineCap.Flat, DashStyle = new DashStyle([0.25, 0.89], 0.4) }, curve);
        if (first || end)
        {
            double dx = first ? 1 : 33;
            Box(dx, 16.5, 14, 15, "#E56739", 4, "#FFF6DE", 1.2);
            Line(dx + 4, 20, dx + 10, 24, "White", 2.2);
            Line(dx + 10, 24, dx + 4, 28, "White", 2.2);
        }
    }
}

internal sealed class Motif(string name, double size = 42) : FrameworkElement
{
    protected override Size MeasureOverride(Size availableSize) => new(size, size);
    protected override void OnRender(DrawingContext context)
    {
        double side = Math.Min(ActualWidth, ActualHeight);
        var d = new Drawing(context);
        d.Under((ActualWidth - side) / 2, (ActualHeight - side) / 2, side / 48, () => d.Symbol(name));
    }
}
