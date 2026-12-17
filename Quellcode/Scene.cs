using System;
using System.Drawing;

// Landschaft hinter den Tieren. Liegt nur auf der groessten freien Flaeche der Leiste und laesst alle Klicks durch.
static class Scene
{
    public static bool Meadow = true, Plants = true, Clouds = true, Sky = true;
    public static int Weather;                 // 0 trocken, 1 Regen, 2 Schnee
    static Overlay win;
    static Bitmap ground; static string groundKey;
    static double time;

    public static readonly string[] Tree = { "...ggg...", "..glggg..", ".glgggGg.", ".gggggGG.", "ggggggGGg", "gglgggGGG", ".ggggGGG.", "..gGGGG..", "....bB...", "....bB...", "....bB..." };
    public static readonly string[] Fir = { "....g....", "...glG...", "...ggG...", "..glgGG..", "...ggG...", "..gggGG..", ".glgggGG.", "..gggGG..", ".ggggGGG.", "gglgggGGG", "....bB..." };
    public static readonly string[] Bush = { "..ggg..", ".glggG.", "gggrgGG", "grggGGG" };
    public static readonly string[] Mushroom = { ".rrr.", "rwrrw", "..w..", "..w.." };
    public static readonly string[] Flower = { ".p.", "pyp", ".p.", ".g.", ".g." };
    static readonly string[] CloudBig = { ".....wwww.....", "..wwwwwwwww...", ".wwwwwwwwwwww.", "wwwwwwwwwwwwww", ".ssssssssssss." };
    static readonly string[] CloudSmall = { "...www...", ".wwwwwww.", "wwwwwwwww", ".sssssss." };
    static readonly string[] Sun = { "...y...", ".y...y.", "..yyy..", "y.yyy.y", "..yyy..", ".y...y.", "...y..." };
    static readonly string[] Moon = { "..mmm..", ".mmm...", "mmm....", "mmm....", "mmm....", ".mmm..m", "..mmmm." };

    public static uint Hash(int n) { uint x = (uint)n * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return x; }
    public static Color C(int rgb) { return Color.FromArgb(255, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255); }

    static Color Pick(char ch, Color bloom)
    {
        bool snow = Weather == 2, rain = Weather == 1;
        switch (ch)
        {
            case 'g': return C(snow ? 0xC9DCE6 : 0x4FA045);
            case 'l': return C(snow ? 0xFFFFFF : 0x79C75F);
            case 'G': return C(snow ? 0x8FB0BC : 0x35773A);
            case 'b': return C(0x8A5A36);
            case 'B': return C(0x67412A);
            case 'r': return C(0xE04848);
            case 'w': return C(rain ? 0xA9B2C0 : 0xF4F8FF);
            case 's': return C(rain ? 0x7E889A : 0xC3D2E6);
            case 'y': return C(0xFFD23F);
            case 'm': return C(0xF5EDC4);
            case 'p': return bloom;
        }
        return Color.Empty;
    }

    public class Canvas
    {
        public Graphics G; public int S, H, Rows;
        public void Px(int x, int y, Color c)
        {
            if (y < 0 || y >= Rows || c.IsEmpty) return;
            using (var b = new SolidBrush(c)) G.FillRectangle(b, x * S, H - (Rows - y) * S, S, S);
        }
        public void Stamp(string[] art, int ox, int oy, Color bloom)
        {
            for (int y = 0; y < art.Length; y++)
                for (int x = 0; x < art[y].Length; x++) if (art[y][x] != '.') Px(ox + x, oy + y, Pick(art[y][x], bloom));
        }
    }

    static Bitmap New(int w, int h) { return new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); }

    static Bitmap Ground(Rectangle free, int s, int h, int rows)
    {
        var bmp = New(free.Width, h);
        int cols = free.Width / s + 1, first = (free.Left - Taskbar.Bounds.Left) / s;    // feste Orte, auch wenn die Flaeche waechst
        using (var g = Graphics.FromImage(bmp))
        {
            var c = new Canvas { G = g, S = s, H = h, Rows = rows };
            Color[] bloom = { C(0xFF7FB0), C(0xFFFFFF), C(0x8FA8FF), C(0xFF9A4A), C(0xD98BFF) };
            if (Plants)
                for (int cell = first / 15 + 1; cell * 15 + 10 < first + cols; cell++)
                {
                    uint r = Hash(cell); int x = cell * 15 - first + (int)(r >> 8 & 3);
                    string[] art = null;
                    switch (r % 10)
                    {
                        case 0: art = Tree; break;
                        case 1: art = Fir; break;
                        case 2: art = Bush; break;
                        case 3: art = Mushroom; break;
                        case 4: case 5: case 6: art = Flower; break;
                    }
                    if (art == null || Weather == 2 && (art == Flower || art == Mushroom)) continue;
                    c.Stamp(art, x, rows - (Meadow ? 2 : 0) - art.Length, bloom[r / 10 % 5]);
                }
            if (Meadow)
                for (int x = 0; x < cols; x++)
                {
                    uint r = Hash(x + first + 5000);
                    c.Px(x, rows - 1, Pick('G', Color.Empty)); c.Px(x, rows - 2, Pick('g', Color.Empty));
                    if (r % 3 == 0) c.Px(x, rows - 3, Pick(r % 2 == 0 ? 'g' : 'l', Color.Empty));
                    if (r % 11 == 0 && Weather != 2) c.Px(x, rows - 4, Pick('l', Color.Empty));
                }
        }
        return bmp;
    }

    public static void Draw(double dt, int s, IntPtr below, bool raise)
    {
        var free = Taskbar.Free;
        if (free.Width < 200 || !(Meadow || Plants || Clouds || Sky || Weather > 0)) { Hide(); return; }
        if (win == null) { win = new Overlay(); win.ClickThrough(true); }
        time += dt;
        int h = free.Height, rows = h / s, hour = DateTime.Now.Hour;
        bool night = hour < 7 || hour >= 20;
        string gk = string.Join(",", free, s, Meadow, Plants, Weather);
        if (gk != groundKey) { if (ground != null) ground.Dispose(); ground = Ground(free, s, h, rows); groundKey = gk; }
        int step = Weather > 0 ? (int)(time * 10) : Clouds ? (int)(time * 2) : 0;

        win.Draw(string.Join(",", gk, step, Clouds, Sky, night), () =>
        {
            var bmp = New(free.Width, h); int cols = free.Width / s;
            using (var g = Graphics.FromImage(bmp))
            {
                var c = new Canvas { G = g, S = s, H = h, Rows = rows };
                if (Sky && Weather == 0)
                {
                    c.Stamp(night ? Moon : Sun, cols - 14, 1, Color.Empty);
                    if (night) for (int i = 0; i < cols / 18; i++) c.Px((int)(Hash(i + 900) % (uint)cols), 1 + (int)(Hash(i + 70) % (uint)(rows / 2)), C(0xE8E6C8));
                }
                if (Clouds)
                {
                    int n = Math.Max(2, cols / 75), span = cols + 16;
                    for (int i = 0; i < n; i++)
                    {
                        double x = (i * span / (double)n + Hash(i + 1) % 30 + time * (1.2 + i % 3 * .4)) % span - 15;
                        c.Stamp(i % 2 == 0 ? CloudBig : CloudSmall, (int)x, 1 + (int)(Hash(i + 40) % 3), Color.Empty);
                    }
                }
                g.DrawImageUnscaled(ground, 0, 0);
                if (Weather > 0)
                    for (int i = 0; i < cols / 7; i++)
                    {
                        uint r = Hash(i + 300);
                        double y = (r % 97 + time * (Weather == 1 ? 34 : 5 + r % 3)) % (rows + 2);
                        int x = (int)((r >> 8) % (uint)cols) + (Weather == 2 ? (int)Math.Round(Math.Sin(time + r % 7)) : 0);
                        if (Weather == 1) { c.Px(x, (int)y, C(0x6FB4F0)); c.Px(x, (int)y - 1, C(0x4F8FD0)); }
                        else c.Px(x, (int)y, Color.White);
                    }
            }
            return bmp;
        }, free.Left, free.Top);
        win.SetShown(true);
        if (raise) win.RaiseBelow(below);      // ueber der Leiste, aber hinter allen Tieren
    }

    public static void Hide() { if (win != null) win.SetShown(false); }
}
