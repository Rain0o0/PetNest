using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed partial class Drawing
{
    void Cloud(double x, double y, double z) => Under(x, y, z, () =>
    {
        Path("M0,14 Q0,5 11,7 C16,-4 32,-2 35,6 Q45,3 48,12 Q56,11 58,15 L0,15 Z", "#D8FFFEF2");
        Line(8, 19, 22, 19, "#90FFFADE");
        Line(27, 19, 45, 19, "#90FFFADE");
    });

    void Gull(double x, double y, double z, string color) => Under(x, y, z,
        () => Path("M0,0 Q6,-1 10,5 Q13,-2 21,-3", null, color, 1.9));

    void Tree(double x, double y, double scale, bool light = false) => Under(x, y, scale, () =>
    {
        Oval(1, 0, 10, 2.6, "#34426756");
        Box(-2, -18, 4, 18, "#946347");
        Path("M-11,-15 C-12,-29 -5,-44 0,-44 C7,-44 14,-23 11,-14 Q9,-6 0,-6 Q-11,-6 -11,-15",
             light ? "#7DAF6D" : "#37877B");
        Path("M-9,-18 Q-5,-38 0,-38 Q-6,-19 -1,-8 Q-9,-10 -9,-18", light ? "#B4D57F" : "#5DB199");
        Path("M0,-3 L0,-27 M-5,-18 L0,-12 6,-20", null, "#335F53", 1.5);
    });

    void Bush(double x, double y, double size) => Under(x, y, size, () =>
    {
        Path("M-18,0 C-20,-8 -14,-12 -9,-10 Q-3,-24 6,-12 Q15,-16 17,-5 L18,0 Z", "#4B926F");
        Dot(-8, -5, 3, "#8EC26B");
        Dot(0, -9, 2.8, "#BED77A");
        Dot(7, -5, 2.2, "#94C376");
    });

    void Cottage(double x, double y, double z, string roof, bool lit) => Under(x, y, z, () =>
    {
        Box(-15, -18, 30, 18, "#FFE5BF");
        Box(4, -18, 11, 18, "#DBA787");
        Box(-11, -29, 4, 11, "#BB7660");
        Path("M-19,-17 L-11,-28 10,-28 19,-17 Z", roof);
        Path("M-18,-17 L-7,-29 4,-17 Z", "#FFF1CD");
        Path("M-19,-17 L-7,-30 5,-17", null, "#865550", 2.5);
        Box(-11, -12, 6, 12, "#3D7780", 1);
        Box(7, -12, 5, 6, lit ? "#FFF588" : "#608F96", 1);
        Box(-9, -23, 4, 4, lit ? "#FFDA6D" : "#477582");
    });

    void GlassPane(double x, double y, double w, double h, bool lit)
    {
        Box(x, y, w, h, lit ? "#FFE198" : "#75B8B9", 1.5, Navy, 1.8);
        Line(x + 2, y + 2, x + w - 2, y + 2, lit ? "#FFF4B1" : "#A9E0D4", 1.8);
        Line(x + w / 2, y + 1, x + w / 2, y + h - 1, "#385866", 1.3);
        Line(x + 1, y + h / 2, x + w - 1, y + h / 2, "#385866", 1.2);
    }

    void Lighthouse(bool lit)
    {
        Oval(0, -1, 58, 8, "#4E8276");
        Path("M-48,0 L-41,-10 -26,-14 -6,-11 13,-19 38,-9 48,0 Z", "#497172");
        Path("M-46,-3 L-41,-13 -26,-16 -6,-14 13,-20 36,-12 43,-5 Q-3,-12 -46,-3 Z", "#95B470");
        Path("M-12,-72 L11,-72 19,-10 -20,-10 Z", "#FFF3D4", Navy);
        Path("M-14,-58 L12,-66 14,-53 -16,-44 Z M-17,-32 L16,-42 17,-29 -19,-18 Z", "#E9674D");
        Path("M5,-71 L11,-71 18,-11 9,-11 Z", "#286B5262");
        Box(-4, -24, 8, 14, "#34576A", 3);
        Box(-3, -48, 6, 9, Navy, 2);
        Box(-12, -87, 24, 15, lit ? "#FFF9A4" : "#F9C66C", 2, Navy);
        if (lit)
        {
            Path("M5,-82 L115,-107 115,-55 5,-77 Z", "#39FFF6A0");
            Dot(0, -79, 22, "#26FFF79D");
            Dot(0, -79, 14, "#50FFF898");
        }
        Line(-6, -86, -6, -73, Navy, 1.6);
        Line(6, -86, 6, -73, Navy, 1.6);
        Path("M-16,-87 L0,-98 16,-87 Z", "#E36044", Navy);
        Line(0, -97, 0, -102, Navy);
        Dot(0, -102, 2, Orange);
        Box(-17, -73, 34, 4, Navy, 1);
        Path("M-16,-73 L-16,-79 16,-79 16,-73", null, Navy, 1.3);
        Line(-11, -35, -6, -36, "#FFF7DA", 1.4);
        Cottage(29, -6, 0.88, "#E36542", lit);
        Bush(-30, -7, 0.8);
    }

    void Greenhouse(bool lit)
    {
        Box(-54, -9, 108, 9, "#B96846", 2, Navy);
        Path("M-50,-9 L-50,-40 Q-48,-70 -21,-70 L19,-70 Q49,-70 50,-39 L50,-9 Z",
             lit ? "#F6D98A" : "#9DDDD1", Navy, 2);
        Path("M-45,-40 Q-40,-63 -24,-66 L-33,-39 Z M-17,-66 L-9,-66 -16,-39 -26,-39 Z M0,-66 L10,-66 4,-39 -9,-39 Z", "#8BFFFEE1");
        for (int i = -40; i <= 40; i += 20)
        {
            Bush(i, -10, 0.76);
            Line(i, -10, i, -34, "#376357");
            Oval(i - 4, -26, 4.5, 2.6, "#428658");
            Oval(i + 4, -20, 4.8, 3, "#83B856");
            Dot(i, -33 + i / 20 % 2 * 4, 4, i % 40 == 0 ? "#EC8869" : "#FFE28C");
        }
        foreach (int u in new[] { -30, -12, 12, 30 })
        {
            Line(u, -10, u, -39, "#366861", 2);
            Line(u, -39, u * 0.6, -68, "#43746B", 1.8);
        }
        Line(-51, -39, 51, -39, "#2C6860", 3);
        Box(-12, -33, 24, 33, "#458777", 2, Navy);
        GlassPane(-8, -28, 16, 19, lit);
        Line(-49, -8, 49, -8, "#835D43", 1.4);
        Under(-15, -84, 0.62, () => Symbol("green"));
    }

    void Station(bool lit)
    {
        Box(-49, -37, 98, 37, "#F6D397", 2, Navy, 2);
        Box(-48, -36, 96, 7, "#DD925D");
        Path("M-57,-35 L-45,-55 43,-55 56,-35 Z", "#398780", Navy, 2);
        for (int i = -36; i < 44; i += 9) Line(i, -53, i * 1.19, -37, "#70ADA1", 1.5);
        foreach (int x in new[] { -42, 23 }) GlassPane(x, -27, 19, 18, lit);
        Path("M-17,0 L-17,-49 0,-65 17,-49 17,0 Z", "#FFF4D8", Navy, 2);
        Path("M-21,-48 L0,-69 21,-48", null, "#A5543D", 5);
        Dot(0, -45, 10, "#FFFBE9", Navy, 2);
        Line(0, -45, -5, -47, Navy);
        Line(0, -45, 0, -51, Navy);
        Box(-11, -27, 22, 27, "#387C80", 2, Navy);
        GlassPane(-9, -24, 18, 16, lit);
        Line(0, -24, 0, -1, Navy, 1);
        Line(-55, 0, 55, 0, "#976346", 3);
        Line(0, -68, 0, -85, Navy);
        Path("M1,-85 L18,-81 1,-77 Z", "#F37554");
    }

    void Shop(string id, bool lit)
    {
        bool bakery = id == "kitchen";
        Box(-42, -55, 84, 55, bakery ? "#FFDAA4" : "#E1DAB6", 2, Navy, 2);
        Box(22, -76, 10, 26, "#B3634B", 2, Navy);
        Box(20, -77, 14, 4, "#D57956", 1, Navy);
        Path("M-51,-43 L-36,-71 35,-71 51,-43 Z", bakery ? "#E37B4F" : "#3E7E7C", Navy, 2);
        for (int j = -64; j <= -50; j += 7)
            Line(-37 - (j + 64) * 0.5, j, 37 + (j + 64) * 0.5, j, bakery ? "#C75F46" : "#256763", 1.2);
        Box(-35, -31, 20, 31, bakery ? "#9F604A" : "#96564E", 1, Navy);
        GlassPane(-32, -26, 14, 16, lit);
        Dot(-18, -7, 1.4, "#FFD391");
        Box(-9, -29, 44, 23, lit ? "#FFE6AB" : "#699D9F", 1.5, Navy);
        if (bakery)
        {
            for (int j = 0; j < 3; j++) Under(-8 + 14 * j, -20, 0.29, () => Symbol("kitchen"));
        }
        else
        {
            for (int j = 0; j < 7; j++)
                Box(-6 + 5.8 * j, -24 + (j % 3) * 3, 4.7, 15 - j % 3 * 3, new[] { "#FFE89D", "#EE9174", "#A2D1BA" }[j % 3]);
        }
        Box(-12, -7, 50, 3, Brown, 1);
        for (int j = 0; j < 9; j++)
        {
            string shade = j % 2 == 1 ? "#FFF3D2" : bakery ? "#E96347" : "#5FA796";
            Box(-45 + j * 10, -42, 10.1, 10, shade);
            Oval(-40 + j * 10, -32, 5.1, 3.5, shade);
        }
        Dot(0, -57, 16, "#FFF2CF", Navy, 2);
        Under(-13, -70, 0.54, () => Symbol(id));
        Bush(44, 0, 0.7);
    }

    void Bandstand(bool lit)
    {
        Path("M-44,-4 L-44,-40 0,-62 44,-40 44,-4 Z", lit ? "#FFDC88" : "#D8B685", Navy);
        Box(-35, -38, 70, 29, "#8B6469");
        Path("M-51,-37 Q-22,-48 0,-73 Q21,-48 51,-37 Z", "#776384", Navy, 2);
        Path("M-36,-41 Q-11,-54 0,-72 Q-3,-54 -19,-41 Z", "#A58BAB");
        Path("M19,-41 Q7,-54 0,-72 Q19,-49 37,-41 Z", "#594D73");
        Box(-52, -39, 104, 5, "#F7CCA1", 2, Navy);
        Line(0, -72, 0, -82, Navy);
        Dot(0, -82, 3, "#FFC965", Navy);
        foreach (int x in new[] { -42, -25, 20, 37 })
            Box(x, -34, 5, 29, "#FFF3D4", 1, Navy, 1);
        Box(-46, -8, 92, 8, "#C57251", 1, Navy);
        Box(-50, -3, 100, 4, "#DF9F63", 1, Navy);
        Dot(0, -23, 15, Cream);
        Under(-14, -37, 0.59, () => Symbol("sound"));
    }

    void House(string id, double x, double y, double zoom, bool lit) => Under(x, y, zoom, () =>
    {
        Oval(2, 0, 59, 7, "#38595A43");
        switch (id)
        {
            case "tower": Lighthouse(lit); break;
            case "ferry": Station(lit); break;
            case "green": Greenhouse(lit); break;
            case "sound": Bandstand(lit); break;
            default: Shop(id, lit); break;
        }
    });

    void WaterLines(int w, int h, int offset, int total)
    {
        for (int i = 0; i < total; i++)
        {
            double x = (i * 109 + (i * i * 7)) % w;
            double y = i * 31 % h + offset;
            Line(x, y, x + i % 16 + 5, y, i % 3 == 0 ? "#81FFFACA" : "#54548891", i % 2 == 0 ? 1.5 : 2.5);
        }
    }

    internal void ChatPortrait(double size,ImageSource? sprite,bool pleased)
    {
        double height=sprite==null?63:72;
        Under(size/2,size*.96,size/height,()=>CompanionFigure(pleased,sprite,1));
    }

    void CompanionFigure(bool pleased, ImageSource? sprite, double aspect)
    {
        if (sprite != null && sprite.Width > 0 && sprite.Height > 0)
        {
            double scale = Math.Min(72 * aspect / sprite.Width, 71 / sprite.Height);
            var w = sprite.Width * scale / aspect;
            var h = sprite.Height * scale;
            dc.DrawImage(sprite, new Rect(-w / 2, -h, w, h));
            return;
        }
        Path("M-22,-20 Q-24,-34 -9,-42 L4,-56 Q7,-48 16,-41 Q27,-32 23,-17 Q20,-2 0,-2 Q-20,-2 -22,-20 Z", "#A3E5D8", Navy, 2.4);
        Oval(0, -20, 18, 14, "#EFFFF0");
        Path("M-19,-15 Q0,-7 21,-16 L19,-9 Q1,-2 -18,-9 Z", Orange, Navy, 1.7);
        Path("M15,-11 L27,-16 27,-8 16,-9 22,-4 25,0 14,-1 Z", "#FCBF5E", Navy);
        Dot(-8, -38, 3, "#DDFFF1");
        if (pleased) Path("M-12,-23 Q-9,-28 -6,-23 M5,-23 Q8,-28 11,-23", null, Navy, 2);
        else { Oval(-8, -24, 1.8, 2.4, Navy); Oval(8, -24, 1.8, 2.4, Navy); }
        Path("M-3,-21 Q0,-17 3,-21", null, Navy, 1.8);
        Oval(-13, -20, 3, 1.65, "#FFB393");
        Oval(13, -20, 3, 1.65, "#FFB393");
    }

    void Valise()
    {
        Box(-10, -42, 20, 12, Cream, 4, Navy, 3);
        Box(-25, -36, 51, 34, "#CE7550", 5, Navy, 2.5);
        Box(-25, -36, 51, 13, "#FDA363", 5, Navy, 1.6);
        foreach (int x in new[] { -18, 13 })
        {
            Box(x, -35, 5, 32, "#8A4E3E", 1, Navy, 1.2);
            Box(x - 1, -22, 7, 6, "#FFDA88", 1, Navy, 1.2);
        }
        Dot(0, -18, 10, Cream, Navy);
        Under(-8, -26, 0.34, () => Symbol("boat"));
    }

    public void Panorama(string id, int hour, string weather, bool home, bool pleased, bool window = false, ImageSource? sprite = null, double aspect = 1)
    {
        if (PetNest.Tides.Voyage.Coasts.ContainsKey(id))
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, 390, 164)));
            dc.PushTransform(new MatrixTransform(1.14, 0, 0, 1.14, home ? 264 : 220, 0));
            Shoreline(id, 235, true,hour,weather);
            dc.Pop();
            dc.Pop();
        }
        else HarborSky(id, hour, weather);
        Deck(home, pleased, window, sprite, aspect);
    }

    void HarborSky(string id, int hour, string weather)
    {
        bool night = PetNest.Tides.Daylight.Night(hour);
        bool glow = PetNest.Tides.Daylight.Glow(hour);
        bool rain = weather is "海雾" or "阵雨";
        string sky = night ? "#193C59" : rain ? "#80ADB7" : glow ? "#E6896D" : "#79CACC";
        string sea = night ? "#20586C" : glow ? "#5BA3A2" : "#47A9AE";
        dc.DrawRectangle(Fade(sky, night ? "#7396A0" : rain ? "#CBDBD5" : glow ? "#FFE0A3" : "#FFEDC4"), null, new Rect(0, 0, 390, 163));
        if (!rain)
        {
            Dot(254, 40, 27, "#38FFED9C");
            Dot(254, 40, 21, night ? "#FFF2C4" : "#FFEB9F");
        }
        else Cloud(243, 27, 1.12);
        if (night && !rain)
        {
            Dot(246, 34, 17, "#2F5469");
            foreach (int i in Enumerable.Range(0, 24)) Dot((i * 97) % 380, (i * 53) % 65, i % 3 == 0 ? 1.6 : 0.9, "#F8F4D5");
        }
        if (!night || rain)
        {
            Cloud(88, 21, 0.97);
            Cloud(288, 16, 1.16);
            Cloud(186, 43, 0.64);
            if (weather is "多云" or "海雾") Cloud(45, 39, 1.35);
        }
        Path("M0,88 L0,70 Q36,40 64,56 Q92,44 142,79 Q165,55 192,73 Q211,68 249,84 Q300,54 324,67 L383,43 390,94 Z", night ? "#375D70" : "#79ADA2");
        Path("M0,92 Q38,56 98,76 Q154,52 224,94 L280,90 Q337,74 390,65 L390,109 0,110 Z", night ? "#20495D" : "#438F87");
        for (int i = 0; i < 5; i++) Cottage(40 + i * 16, 91 + i % 3 * 3, 0.48 + i % 2 * 0.19, i % 2 == 0 ? "#DC7B55" : "#456972", night);
        dc.DrawRectangle(Fade(sea, night ? "#123B50" : "#237B85"), null, new Rect(0, 95, 390, 69));
        WaterLines(380, 66, 96, 58);
        if(!rain) for (int i = 0; i < 9; i++) Line(233 + i % 3 * 6, 99 + i * 5, 267 - i % 5 * 6, 99 + i * 5, "#8FFCE2A0", 1.9);
        Path("M282,96 Q293,80 318,85 Q344,65 390,79 L390,107 Q336,96 282,102 Z", night ? "#2B5360" : "#4D8574");
        Tree(378, 81, 1.15);
        House(id, 328, 94, id == "tower" ? 0.82 : 0.87, glow || night);
        Under(219, 92, 0.48, () => Symbol("boat"));
        Gull(181, 27, 0.82, night ? Cream : Navy);
        Gull(158, 36, 0.55, night ? Cream : Navy);
        if (weather == "阵雨")
            for (int i = 1; i < 34; i++) Line(i * 29 % 380, i * 43 % 127, i * 29 % 380 - 2, i * 43 % 127 + 6, "#B4E3F4F5", 1);
        if (weather == "海雾") Box(0, 67, 390, 28, "#38FFFFFF");
    }

    void Deck(bool home, bool pleased, bool window, ImageSource? sprite, double aspect)
    {
        Path("M233,139 L390,128 390,164 206,164 Z", "#BA704F", Navy);
        Path("M232,139 L390,129 390,134 226,145 Z", "#EFAC76");
        for (int i = 0; i < 8; i++) Line(238 + i * 23, 140 - i * 1.5, 223 + i * 26, 164, "#844D3D", 1.4);
        Box(367, 111, 11, 32, "#8B5442", 2, Navy, 2);
        Oval(372.5, 111, 5.5, 2.5, "#E8B681", Navy);
        Path("M371,117 Q381,125 390,118", null, Cream, 3);
        if (!window)
        {
            Oval(300, 141, home ? 48 : 33, 4, "#67462D3B");
            if (home) Under(300, 143, 1.58, () => CompanionFigure(pleased, sprite, aspect));
            else Under(300, 143, 1.08, Valise);
        }
        Bush(384, 158, 1.36);
        if (home)
        {
            var fade = new LinearGradientBrush();
            fade.StartPoint = new Point(0, 0);
            fade.EndPoint = new Point(1, 0);
            fade.GradientStops.Add(new GradientStop(B("#174C50").Color, 0));
            fade.GradientStops.Add(new GradientStop(B("#174C50").Color, 0.12));
            fade.GradientStops.Add(new GradientStop(B("#C8174C50").Color, 0.26));
            fade.GradientStops.Add(new GradientStop(B("#00174C50").Color, 0.59));
            dc.DrawRectangle(fade, null, new Rect(-3, 0, 393, 164));
        }
    }

    public static readonly (string Id, int X, int Y, double Scale)[] Spots =
    [
        ("ferry", 102, 93, 0.9), ("green", 313, 93, 0.94), ("tower", 586, 103, 0.88),
        ("library", 160, 222, 0.98), ("kitchen", 378, 220, 0.97), ("sound", 560, 225, 0.91)
    ];

    public void Village(string weather, bool night, Func<string, bool> lit)
    {
        dc.DrawRectangle(Fade(night ? "#174C61" : "#72C1C6", night ? "#155366" : "#56AEB2"), null, new Rect(0, 0, 720, 280));
        WaterLines(715, 264, 5, 160);
        Path("M0,0 L385,0 Q421,13 433,43 Q452,71 411,99 Q407,124 458,128 Q523,130 587,164 Q663,190 617,247 Q590,282 520,281 L0,280 Z",
            night ? "#6F9280" : "#BDD891", night ? "#B7C4A4" : "#FCE3AE", 9);
        Path("M0,0 L77,0 Q97,18 163,19 Q244,25 250,0 M0,181 Q74,176 94,220 Q110,253 87,280 L0,280 Z",
            night ? "#5C8975" : "#8AC179");
        Path("M-10,115 Q124,82 225,112 Q309,140 363,118 Q427,94 490,151 Q542,174 673,153", null, "#608673", 24);
        Path("M-10,115 Q124,82 225,112 Q309,140 363,118 Q427,94 490,151 Q542,174 673,153", null, "#E2B87B", 18);
        for (int x = 438; x < 540; x += 9)
        {
            double y = 127 + (x - 438) * 0.34;
            Line(x - 4, y + 10, x + 3, y - 10, "#9A7449", 1.8);
        }
        string roads = "M204,-6 Q174,51 213,105 Q275,130 252,192 Q225,251 98,274 M257,173 Q275,241 396,237 Q447,235 482,182 Q493,169 554,230 M344,281 Q360,254 389,237";
        Path(roads, null, "#D6B977", 21);
        Path(roads, null, night ? "#EDC994" : "#F8DEA0", 17);
        Oval(586, 98, 89, 40, "#97D6C6");
        Oval(586, 95, 82, 35, "#FAD89B");
        Oval(586, 93, 76, 31, night ? "#739679" : "#8BBF81");
        for (int i = 0; i < 58; i++)
        {
            int x = (i * 61) % 399;
            int y = (i * 43) % 270;
            Dot(x, y, 1.7, i % 2 == 0 ? "#72A970" : "#88FFF4AE");
        }
        foreach (var (x, y) in new[] { (34, 78), (57, 158), (85, 181), (184, 76), (223, 56), (254, 93),
            (370, 78), (388, 91), (292, 169), (448, 204), (503, 213), (615, 218), (650, 95), (30, 248),
            (309, 249), (236, 278), (487, 267), (75, 241), (18, 123) })
        {
            Tree(x, y, x % 3 == 0 ? 1.22 : 0.85, x % 4 == 0);
            Bush(x - 10, y + 2, 0.68);
        }
        foreach (var p in Spots) House(p.Id, p.X, p.Y, p.Scale, lit(p.Id) || night);
        Under(446, 40, 0.93, () => Symbol("boat"));
        Under(648, 178, 1.05, () => Symbol("boat"));
        LightWaves(460, 83);
        LightWaves(658, 226);
        Gull(487, 33, 0.96, Cream);
        Gull(516, 22, 0.64, Cream);
        Gull(668, 50, 0.83, Cream);
        Gull(644, 31, 0.65, Cream);
        if (weather is "多云" or "海雾" or "阵雨")
        {
            Cloud(408, 5, 0.8);
            Cloud(631, 120, 1);
        }
        if (weather == "阵雨")
            for (int i = 0; i < 55; i++) Line(i * 83 % 714, i * 57 % 272, i * 83 % 714 - 3, i * 57 % 272 + 8, "#8CE6FDFC", 1.4);
        if (night) Box(0, 0, 720, 280, "#28284466");
        foreach (var p in Spots)
            if (lit(p.Id)) Under(p.X + 34, p.Y - 84, 0.63, () => Symbol("star"));
    }

    void LightWaves(double x, double y)
    {
        Line(x - 18, y, x + 24, y, "#D8FFF1CF", 2);
        Line(x, y + 5, x + 22, y + 5, "#AFFFF0D5");
    }
}

internal sealed class Scene(string id, int hour, string weather, bool home = false, bool pleased = false, bool away = false) : FrameworkElement
{
    internal int SceneHour=>hour;
    internal void Arrive(int local,string sky)
    {
        if(!home) return;
        hour=local; weather=sky; InvalidateVisual();
    }
    protected override void OnRender(DrawingContext context)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        context.PushClip(new RectangleGeometry(new Rect(RenderSize), 13, 13));
        double scale = ActualHeight / 163;
        double width = home ? Math.Min(ActualWidth * 0.71, scale * 425) : ActualWidth;
        context.DrawRectangle(Drawing.B("#174C50"), null, new Rect(RenderSize));
        context.PushTransform(new MatrixTransform(width / 390, 0, 0, scale, ActualWidth - width, 0));
        new Drawing(context).Panorama(id, hour, weather, home, pleased, away, PetFrame.Read(this), width / 390 / scale);
        context.Pop();
        context.Pop();
    }
}
