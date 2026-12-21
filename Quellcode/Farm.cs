using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Haus mit grossem Baum auf der Wiese. Tiere gehen von selbst hinein (nachts, bei Regen oder einfach so)
// oder werden hineingesetzt und schauen dann aus den Fenstern. Je mehr Tiere, desto groesser das Haus:
// mehr Fenster, und automatisch wird ab 13 Tieren aus dem Bauernhaus eine Burg.
static class Farm
{
    public static bool On = true;
    public static int Style = -1;              // -1 automatisch, sonst Index in Styles
    public static readonly string[] Styles = { "Bauernhaus", "Blockhütte", "Burg" };
    public static readonly int[] Steps = { 4, 8, 13 };       // ab so vielen Tieren die naechste Groesse
    public static Rectangle Box;               // Bildschirmrechteck des Hauses ohne Baum, leer = nicht zu sehen
    public static int DoorX;                   // Bildschirm-x der Tuer
    public static Action<MouseButtons> Clicked = b => { };
    static Overlay win;
    static double time, doorT; static int clicks;
    const int TreeW = 14, Rows = 18;           // Baum links, Haus rechts daneben

    public static int Level(int animals) { int l = 0; while (l < Steps.Length && animals >= Steps[l]) l++; return l; }
    public static int StyleFor(int animals) { return Style >= 0 ? Style : Level(animals) >= 3 ? 2 : 0; }
    public static string Name(int animals) { return Styles[StyleFor(animals)]; }
    public static string SizeText(int animals)
    {
        int l = Level(animals);
        return (l + 1) + " von " + (Steps.Length + 1) + (l < Steps.Length ? " (wächst ab " + Steps[l] + " Tieren)" : " (größte Stufe)");
    }

    // ---------- Bauplaene ----------
    class Layout { public string[] Art; public int W, Door, Chimney = -1, Style; public List<Point> Glass = new List<Point>(); }
    static readonly Dictionary<int, Layout> layouts = new Dictionary<int, Layout>();
    const int GlassW = 8, GlassH = 6;

    static Layout Get(int style, int level)
    {
        Layout l;
        if (!layouts.TryGetValue(style * 10 + level, out l)) layouts[style * 10 + level] = l = style == 2 ? Castle(level) : House(level, style);
        return l;
    }

    // Fenster und Tuer als Bausteine, jeweils Zeilen 6 bis 17
    static readonly string[] WindowPart = { "WWWWWWWWWWWW", "gkkkkkkkkkkg", "gkcccccccckg", "gkcccccccckg", "gkcccccccckg", "gkcccccccckg", "gkcccccccckg", "gkcccccccckg", "gkkkkkkkkkkg", "WpqpypqpqypW", "WffffffffffW", "BBBBBBBBBBBB" };
    static readonly string[] DoorPart = { "WWWWWWWWWW", "WWWWWWWWWW", "WWNNNNNNWW", "WWNnnnnNWW", "WWNnnnnNWW", "WWNnnnyNWW", "WWNnnnnNWW", "WWNnnnnNWW", "WWNnnnnNWW", "WWNnnnnNWW", "WWNnnnnNWW", "BBNnnnnNBB" };

    static Layout House(int level, int style)
    {
        int n = level + 1, left = (n + 1) / 2, gaps = n - 1 - (left < n ? 1 : 0), w = 4 + 12 * n + gaps + 10;
        var l = new Layout { W = w, Style = style };
        var g = Grid(w);
        int col = 2;
        Action<string[]> place = part => { for (int r = 0; r < part.Length; r++) for (int q = 0; q < part[r].Length; q++) g[6 + r][col + q] = part[r][q]; col += part[0].Length; };
        for (int i = 0; i < n; i++)
        {
            if (i == left) { l.Door = col + 5; place(DoorPart); }
            else if (i > 0) { for (int r = 6; r < Rows; r++) g[r][col] = r == 17 ? 'B' : 'W'; col++; }
            l.Glass.Add(new Point(col + 2, 8)); place(WindowPart);
        }
        if (n == left) { l.Door = col + 5; place(DoorPart); }
        for (int r = 6; r < Rows; r++) g[r][1] = g[r][w - 2] = r == 17 ? 'B' : 'w';
        // Dach: unten volle Breite, nach oben immer schmaler
        for (int q = 0; q < w; q++) g[5][q] = 'S';
        for (int r = 1; r <= 4; r++)
        {
            int inset = (int)Math.Floor(1 + (4 - r) * (w / 2.0 - 3.5) / 3);
            for (int q = inset; q <= w - 1 - inset; q++) g[r][q] = 'R';
        }
        l.Chimney = w * 3 / 4 - 1;
        for (int r = 0; r <= 3; r++) { g[r][l.Chimney] = 'C'; g[r][l.Chimney + 1] = 'C'; }
        l.Art = Strings(g);
        return l;
    }

    static readonly string[] Tower =
    {
        "....FPP.", "....F...", "UU.UU.UU", "TTTTTTTT", "tTTTTTTt", "TTTTTTTT", "TTtTTTTT", "TTTkkTTT", "TTTkkTTT",
        "TTTTTtTT", "TtTTTTTT", "TTTTTTTT", "TTTkkTTT", "TTTkkTTT", "TTTTtTTT", "TTtTTTTT", "TTTTTTTT", "tttttttt",
    };
    static readonly string[] CastleWall =
    {
        "UU.UU.UU.UU.", "TTTTTTTTTTTT", "TkkkkkkkkkkT", "TkcccccccckT", "TkcccccccckT", "TkcccccccckT", "TkcccccccckT",
        "TkcccccccckT", "TkcccccccckT", "TkkkkkkkkkkT", "TTtTTTTTtTTT", "tttttttttttt",
    };
    static readonly string[] Gate =
    {
        "UU.UU.UU.UU.", "TTTTTTTTTTTT", "TTTTTyyTTTTT", "TTTNNNNNNTTT", "TTNnNnnNnNTT", "TTNnNnnNnNTT", "TTNnNnnNnNTT",
        "TTNnNnnNnNTT", "TTNnNnnNnNTT", "TTNnNnnNnNTT", "TTNnNnnNnNTT", "ttNnNnnNnNtt",
    };

    static Layout Castle(int level)
    {
        string[] plan = { "TWGT", "TWGWT", "TWWGWWT", "TWWWTGTWWWT" };
        string p = plan[level];
        int w = 0; foreach (char ch in p) w += ch == 'T' ? 8 : 12;
        var l = new Layout { W = w, Style = 2 };
        var g = Grid(w);
        int col = 0;
        foreach (char ch in p)
        {
            var part = ch == 'T' ? Tower : ch == 'W' ? CastleWall : Gate;
            int top = Rows - part.Length;
            for (int r = 0; r < part.Length; r++) for (int q = 0; q < part[r].Length; q++) g[top + r][col + q] = part[r][q];
            if (ch == 'W') l.Glass.Add(new Point(col + 2, top + 3));
            if (ch == 'G') l.Door = col + 6;
            col += part[0].Length;
        }
        l.Art = Strings(g);
        return l;
    }

    static char[][] Grid(int w) { var g = new char[Rows][]; for (int r = 0; r < Rows; r++) { g[r] = new char[w]; for (int q = 0; q < w; q++) g[r][q] = '.'; } return g; }
    static string[] Strings(char[][] g) { var s = new string[g.Length]; for (int r = 0; r < g.Length; r++) s[r] = new string(g[r]); return s; }

    static readonly string[] BigTree =
    {
        "....gglgg....",
        "..gglggGgg...",
        ".glggggGGgg..",
        "gglgglggGGGg.",
        "gggggggGGGGgg",
        "glgglggggGGGg",
        "ggggggggGGGGg",
        ".gglgggggGGG.",
        "..ggggGGGGG..",
        "....gbBGg....",
        ".....bB......",
        ".....bB......",
        ".....bB......",
        ".....bB......",
        "....bbBB.....",
    };

    public static bool Shown { get { return !Box.IsEmpty; } }
    public static bool Over(double x) { return Shown && x >= Box.Left && x <= Box.Right; }
    public static void OpenDoor() { doorT = .7; }
    public static void NextFace() { clicks++; }
    public static bool Night { get { int h = DateTime.Now.Hour; return h < 7 || h >= 20; } }

    static Color HouseColor(char ch, int row, bool night, bool lit, int style)
    {
        bool snow = Scene.Weather == 2 || Scene.Season == 3 && Scene.Weather != 1;
        bool cabin = style == 1;
        switch (ch)
        {
            case 'R': return Scene.C(snow && row <= 3 ? 0xF4F8FF : cabin ? (row <= 1 ? 0x7C5646 : 0x6B4A3A) : row <= 1 ? 0xD45A4C : 0xC0483E);
            case 'S': return Scene.C(snow ? 0xDDE6F0 : cabin ? 0x4E3426 : 0x8E2F2C);
            case 'C': return Scene.C(cabin ? (row == 0 ? 0x5C5C64 : 0x7E7E88) : row == 0 ? 0x6E3F32 : 0x9A5C48);
            case 'w': return Scene.C(cabin ? 0x7E4E2A : 0xF4EFE6);
            case 'W': return Scene.C(cabin ? (row % 2 == 0 ? 0xA86E3E : 0x94603A) : 0xEBD9B4);
            case 'g': return Scene.C(cabin ? 0x5A3A22 : 0x4E8C4A);
            case 'q': return Scene.C(0x5FAE4E);
            case 'k': return Scene.C(0x3A3040);
            case 'c': return Scene.C(night ? (lit ? 0xFFD36B : 0x2C3A5C) : 0xA8D4F0);
            case 'n': return Scene.C(0x9A6238);
            case 'N': return Scene.C(style == 2 ? 0x4A3A30 : 0x6A4128);
            case 'y': return Scene.C(0xFFD23F);
            case 'p': return Scene.C(Scene.Season == 3 ? 0xE04848 : 0xFF7FB0);
            case 'f': return Scene.C(0x8A5A36);
            case 'B': return Scene.C(0x8E8A84);
            case 'T': return Scene.C(0xB9B4AA);
            case 't': return Scene.C(0x8F8A82);
            case 'U': return Scene.C(snow ? 0xF4F8FF : 0xC8C3B8);
            case 'F': return Scene.C(0x6A4128);
            case 'P': return Scene.C(0xE04848);
        }
        return Color.Empty;
    }

    public static void Draw(int s, List<Pet> inside, int animals, double dt, IntPtr below, bool raise)
    {
        time += dt; doorT -= dt;
        var free = Taskbar.Free; int h = Taskbar.Bounds.Height;
        int hs = s; while (hs > 1 && 23 * hs > h) hs--;          // bei schmaler Leiste etwas kleiner zeichnen
        int rows = h / hs, style = StyleFor(animals), level = Level(animals);
        while (level > 0 && free.Width < (TreeW + Get(style, level).W) * hs + 70 * s) level--;     // passt nicht: eine Nummer kleiner
        var lay = Get(style, level);
        int w = (TreeW + lay.W) * hs;
        if (!On || free.IsEmpty || free.Width < w + 70 * s || rows < 20) { Hide(); return; }
        if (win == null)
        {
            win = new Overlay { Cursor = Cursors.Hand };
            win.MouseUp += (o, e) => Clicked(e.Button);
        }
        int x = free.Left + 4 * s;
        Box = new Rectangle(x + TreeW * hs, Taskbar.Bounds.Top, lay.W * hs, h);
        DoorX = x + (TreeW + lay.Door) * hs;

        var faces = Faces(inside, lay.Glass.Count);
        bool night = Night, lit = inside.Count > 0;
        int smoke = lay.Chimney >= 0 && (inside.Count > 0 || Scene.Season == 3) ? (int)(time * 4) : -1;
        var fall = Scene.Weather == 0 ? Scene.Falling[Scene.Season] : null;
        int leaf = fall != null ? (int)(time * 6) : -1;
        var who = new List<string>();
        foreach (var f in faces) who.Add(f == null ? "" : f.Look.Id + f.GearKey + (night || f.Act == Act.Sleep));
        string key = string.Join(",", hs, h, style, level, Scene.Season, Scene.Weather, night, lit, string.Join(";", who), smoke, leaf, doorT > 0);
        win.Draw(key, () => Paint(hs, h, rows, lay, faces, night, lit, smoke >= 0, fall), x, Taskbar.Bounds.Top);
        win.SetShown(true);
        if (raise) win.RaiseBelow(below);
    }

    // Jedes Fenster zeigt ein anderes Tier; die Reihe wechselt alle paar Sekunden und per Klick
    static List<Pet> Faces(List<Pet> inside, int windows)
    {
        var list = new List<Pet>();
        int first = (int)(time / 6) + clicks;
        for (int i = 0; i < windows; i++) list.Add(i < inside.Count ? inside[(first + i) % inside.Count] : null);
        return list;
    }

    public static Bitmap Render(int hs, int h, int rows, List<Pet> inside, bool night, bool lit, bool smoking, int[] fall, int style, int level)
    {
        var lay = Get(style, level);
        return Paint(hs, h, rows, lay, Faces(inside, lay.Glass.Count), night, lit, smoking, fall);
    }

    public static int WidthOf(int style, int level) { return TreeW + Get(style, level).W; }

    static Bitmap Paint(int hs, int h, int rows, Layout lay, List<Pet> faces, bool night, bool lit, bool smoking, int[] fall)
    {
        int w = (TreeW + lay.W) * hs;
        var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            var c = new Scene.Canvas { G = g, S = hs, H = h, Rows = rows };
            int baseY = rows - 2, ty = baseY - BigTree.Length + 1, hy = baseY - lay.Art.Length + 1;
            for (int r = 0; r < BigTree.Length; r++)
                for (int q = 0; q < BigTree[r].Length; q++)
                    if (BigTree[r][q] != '.') c.Px(q, ty + r, Scene.Pick(BigTree[r][q], Color.Empty, Scene.Foliage));
            for (int r = 0; r < lay.Art.Length; r++)
                for (int q = 0; q < lay.Art[r].Length; q++)
                {
                    char ch = lay.Art[r][q]; if (ch == '.') continue;
                    var col = HouseColor(ch, r, night, lit, lay.Style);
                    if (doorT > 0 && ch == 'n') col = Scene.C(0x2A2230);          // Tuer steht offen
                    c.Px(TreeW + q, hy + r, col);
                }
            var curtain = Scene.C(lay.Style == 2 ? 0xB03A48 : 0xF27A9C);
            for (int i = 0; i < lay.Glass.Count; i++)
            {
                int gx = TreeW + lay.Glass[i].X, gy = hy + lay.Glass[i].Y;
                var face = i < faces.Count ? faces[i] : null;
                if (face != null)
                {
                    var head = Art.Head(face.Look, face.Gear, night || face.Act == Act.Sleep, GlassW, GlassH);
                    for (int q = 0; q < GlassW; q++) for (int r = 0; r < GlassH; r++) c.Px(gx + q, gy + r, head[q, r]);
                }
                else if (!night) { c.Px(gx + 5, gy + 1, Color.White); c.Px(gx + 4, gy + 2, Color.White); c.Px(gx + 6, gy + 1, Color.White); }    // Spiegelung
                for (int r = 0; r < 3; r++) { c.Px(gx, gy + r, curtain); c.Px(gx + GlassW - 1, gy + r, curtain); }       // Vorhaenge
                c.Px(gx + 1, gy, curtain); c.Px(gx + GlassW - 2, gy, curtain);
            }
            if (smoking && lay.Chimney >= 0)
                for (int k = 0; k < 3; k++)
                {
                    double ph = (time * .7 + k / 3.0) % 1;
                    int sy = hy - 1 - (int)(ph * 5), sx = TreeW + lay.Chimney + 1 + (int)Math.Round(Math.Sin(ph * 5 + k) * .8 + ph * 1.5);
                    var sc = Scene.C(ph < .5 ? 0xC8C8D0 : 0xE6E8EE);
                    c.Px(sx, sy, sc); if (ph < .7) c.Px(sx + 1, sy, sc);
                }
            if (fall != null)
                for (int k = 0; k < 4; k++)
                {
                    double ph = (time * .22 + k * .27) % 1;
                    int ly = ty + 3 + (int)(ph * (BigTree.Length - 1)), lx = 1 + (int)(Scene.Hash(k + 40) % 10) + (int)Math.Round(Math.Sin(time * 2 + k) * 1.5);
                    c.Px(lx, ly, Scene.C(fall[k % 3]));
                }
        }
        return bmp;
    }

    public static void Hide() { Box = Rectangle.Empty; if (win != null) win.SetShown(false); }
}
