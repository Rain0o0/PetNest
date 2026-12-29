using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed class StockArt(string type) : FrameworkElement
{
    protected override Size MeasureOverride(Size constraint) => new(38, 38);

    protected override void OnRender(DrawingContext dc)
    {
        double w = Math.Min(ActualWidth, ActualHeight);
        var d = new Drawing(dc);
        d.Under((ActualWidth - w) / 2, (ActualHeight - w) / 2, w / 48, () => d.StockIcon(type));
    }
}

internal sealed partial class Drawing
{
    internal void StockIcon(string type)
    {
        const string gold = "#FFC765", leaf = "#72C389", sea = "#51B7B1", blue = "#90C8EC", red = "#F58068", ink = Navy;
        void Tile(string color) => Box(0, 0, 48, 48, color, 12);
        void Paper(int x, int y, string color)
        {
            Box(x, y, 21, 26, color, 2, ink, 1.8);
            Line(x + 5, y + 8, x + 16, y + 8, Brown);
            Line(x + 5, y + 13, x + 13, y + 13, Brown);
        }
        void Sprig()
        {
            Path("M 25,30 C 23,20 22,12 35,9 Q 37,22 25,23 M 23,27 Q 10,28 11,16 Q 22,15 23,27", leaf, ink, 1.8);
            Line(25, 21, 23, 35, ink);
        }
        void Flower(int x, int y, string color)
        {
            Dot(x, y - 4, 4, color, ink, 1);
            Dot(x - 4, y + 2, 4, color, ink, 1);
            Dot(x + 4, y + 2, 4, color, ink, 1);
            Dot(x, y, 2.4, gold);
        }

        Tile(type switch
        {
            "fruit" or "riceball" or "tea" or "bento" => "#FFEBD9",
            "ball" or "kite" => "#F2E6FA",
            "bag" or "lens" or "compass" or "book" or "blanket" => "#DFECF9",
            "postcard" or "boat" or "badge" or "bouquet" => "#FFE5E7",
            "rice" or "leaf" or "seed" or "herb" or "paper" or "thread" or "wood" or "glass" => "#DFF2E5",
            _ => "#FFF0C9"
        });
        switch (type)
        {
            case "fruit":
                Path("M24,16 C9,9 6,26 15,36 Q18,39 24,37 Q31,40 35,33 C43,14 30,12 24,16Z", red, ink, 2);
                Line(24, 17, 21, 9, Brown, 2.5);
                Path("M24,14 Q25,7 34,8 Q33,15 24,14Z", leaf, ink);
                Path("M15,24 Q14,21 18,20", null, Cream, 2.7);
                break;
            case "riceball": case "lamp": case "boat":
                Under(4, 4, .83, () => Symbol(type));
                break;
            case "tea":
                Oval(24, 36, 15, 3, Cream, ink);
                Oval(35, 24, 5, 6, Cream, ink, 2);
                Path("M10,19 L34,19 Q34,36 24,36 H20 Q10,36 10,19Z", "#FFFFFF", ink, 2);
                Oval(22, 19, 12, 3, leaf, ink);
                Path("M18,13 Q15,10 19,7 M26,13 Q23,10 27,7", null, Brown);
                break;
            case "bento":
                Box(7, 18, 34, 18, red, 4, ink, 2);
                Box(7, 11, 34, 19, Cream, 4, ink, 2);
                Box(10, 14, 14, 13, "#FFFFFF", 3); Dot(17, 20, 3, red);
                Box(27, 14, 10, 6, gold, 2, Brown); Dot(31, 24, 3, leaf, ink);
                break;
            case "rice":
                Path("M16,9 L32,9 29,15 Q37,19 37,35 Q35,40 24,39 Q10,40 11,34 Q11,21 19,15Z", "#F5D494", ink, 2);
                Line(17, 16, 31, 16, Brown, 2.8);
                Oval(24, 28, 8, 6, Cream); Line(22, 27, 26, 25, Brown); Line(24, 30, 27, 29, Brown);
                break;
            case "leaf":
                Box(11, 12, 26, 26, sea, 4, ink, 2);
                Box(11, 9, 26, 7, Cream, 3, ink, 2);
                Path("M17,32 Q16,20 30,20 Q31,33 17,32Z", "#C6ED95", ink);
                Line(18, 31, 25, 25, ink); break;
            case "seed":
                Box(12, 8, 24, 32, Cream, 3, ink, 2);
                Line(13, 15, 35, 15, Brown);
                Oval(20, 25, 3, 4, gold, ink); Oval(27, 30, 3, 4, Brown, ink); Dot(29, 22, 2, leaf, ink);
                break;
            case "herb":
                Sprig(); Path("M25,31 Q27,23 38,24 Q36,34 25,31", "#9BD66B", ink);
                Line(19, 35, 27, 36, Orange, 3); break;
            case "paper": Paper(10, 13, blue); Paper(16, 8, "#FFFFFF"); break;
            case "wood":
                Path("M7,24 L26,9 40,15 20,31 7,24 V31 L20,38 40,22 40,15", "#DDA374", ink, 2);
                Line(20, 31, 20, 38, ink); Line(15, 23, 27, 14, Brown); Line(22, 23, 30, 17, Brown);
                break;
            case "glass":
                Dot(25, 17, 9, sea, ink, 2); Dot(17, 29, 9, blue, ink, 2); Dot(31, 31, 8, Glass, ink, 2);
                foreach (var p in new[] { (22, 14), (14, 26), (28, 28) }) Dot(p.Item1, p.Item2, 2.4, Cream);
                break;
            case "thread":
                Box(14, 10, 20, 27, red, 2, ink);
                foreach (int y in new[] { 9, 33 }) Box(10, y, 28, 6, Cream, 2, ink, 2);
                for (int y = 20; y < 32; y += 5) Line(15, y, 33, y - 4, "#FFBE99", 2.4);
                Path("M33,21 Q41,19 39,32", null, Brown); break;
            case "ball":
                Path("M9,16 L24,8 39,16 39,32 24,40 9,32Z", gold, ink, 2);
                Path("M9,16 L24,24 24,40 9,32Z", red, ink);
                Path("M39,16 L24,24 24,40 39,32Z", sea, ink);
                Path("M9,24 L24,32 39,24 M16,36 V20 L31,12 M32,36 V20 L17,12", null, ink, 1.4);
                break;
            case "kite":
                Path("M23,32 C18,36 28,42 34,37", null, Brown, 2);
                Path("M9,17 L23,7 38,17 23,34Z", blue, ink, 2);
                Path("M9,17 H23 V7 M23,34 V17 H38", red, ink);
                break;
            case "pot":
                Sprig(); Path("M12,24 L36,24 32,39 16,39Z", Orange, ink, 2); Box(10, 23, 28, 6, "#F9AE70", 2, ink);
                break;
            case "album":
                Box(8, 10, 31, 26, "#AF7955", 3, ink, 2);
                foreach (int i in new[] { 12, 20, 28 }) Box(i, 14, 6, 16, i == 12 ? sea : i == 20 ? Cream : red, 1, ink);
                Line(10, 31, 38, 31, ink);
                break;
            case "house":
                Box(12, 19, 24, 17, Cream, 2, ink, 2); Box(20, 24, 8, 12, Glass, 1, ink);
                Path("M8,21 L24,8 40,21Z", red, ink, 2); Line(7, 37, 41, 37, sea, 3);
                break;
            case "bell":
                Path("M12,26 Q12,8 24,8 Q36,8 36,26Z", Glass, ink, 2);
                Line(24, 26, 24, 38, ink); Dot(24, 38, 3.2, red, ink); Line(17, 18, 20, 14, Cream, 3);
                break;
            case "frame":
                Box(7, 10, 34, 28, "#D68B58", 3, ink, 2); Box(11, 14, 26, 20, blue, 1, ink);
                Dot(29, 20, 4, Cream); Path("M11,33 L20,23 27,30 31,26 37,33Z", leaf, ink);
                break;
            case "lantern":
                Line(24, 6, 24, 42, ink); Box(17, 9, 14, 25, gold, 2, ink, 2);
                Oval(24, 22, 15, 12, red, ink, 2); Oval(24, 22, 6, 12, "#FFB465", Brown, 1.4);
                Line(20, 41, 28, 41, Brown, 2); break;
            case "bag":
                Box(19, 7, 10, 8, Cream, 2, ink, 2); Box(11, 11, 26, 29, sea, 7, ink, 2);
                Box(15, 24, 18, 11, Glass, 3, ink); Line(16, 18, 32, 18, Cream, 2.5);
                break;
            case "lens":
                Box(16, 9, 14, 8, "#8AA8BE", 2, ink, 2);
                Box(6, 14, 36, 23, sea, 4, ink, 2);
                Dot(24, 25, 9, Cream, ink, 2); Dot(24, 25, 6, "#43789B"); Dot(22, 22, 2, "#FFFFFF");
                Line(35, 18, 37, 18, Cream, 2.5); break;
            case "compass":
                Dot(24, 24, 16, gold, ink, 2); Dot(24, 24, 12, "#FFFFFF", ink);
                Path("M16,32 L20,20 32,16 28,28Z", sea, ink); Path("M20,20 L32,16 28,28Z", red, ink);
                break;
            case "book":
                Box(12, 8, 25, 32, Cream, 3, ink, 2); Box(12, 8, 25, 27, "#6B9AD7", 3, ink, 2);
                Box(18, 14, 13, 6, "#FFFFFF", 1); Line(30, 28, 30, 40, Orange, 3); break;
            case "blanket":
                Box(9, 12, 30, 24, "#AB8BCC", 4, ink, 2); Box(10, 20, 29, 7, "#EFCCFF", 2, ink);
                for (int x = 13; x < 38; x += 7) Line(x, 36, x, 39, Brown, 2);
                break;
            case "postcard":
                Box(6, 12, 36, 25, Cream, 2, ink, 2); Flower(17, 23, red); Line(17, 28, 17, 31, leaf, 2);
                Box(31, 15, 7, 7, sea, 1, ink); Line(26, 28, 37, 28, Brown); Line(26, 32, 33, 32, Brown);
                break;
            case "bouquet":
                Path("M9,21 H40 L26,40 H22Z", "#FFF8DE", ink, 2); Flower(24, 13, red); Flower(15, 20, leaf); Flower(33, 20, Orange);
                Line(19, 34, 29, 34, sea, 3); break;
            case "badge":
                Dot(24, 24, 16, gold, ink, 2); Dot(24, 24, 12, sea, ink); Path("M15,26 H33 L30,31 H19Z M23,14 V24 H16Z", Cream, ink);
                break;
            default: PierArt(type); break;
        }
    }
}
