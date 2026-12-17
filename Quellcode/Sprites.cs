using System;
using System.Collections.Generic;
using System.Drawing;

// Alle Figuren sind hier als Text gezeichnet (Blick nach rechts). Die Umrandung entsteht automatisch.
// a/b/c/d = Farben der Art, e = dunkles Auge, w = helles Auge, p = rosa, k = Nase
class Species
{
    public string Id, Title, DefaultName;
    public int Legs;              // 4, 2 oder 0 (huepft)
    public Color A, B, C, D, Leg;
    public string[] Art;

    public Color Pick(char ch)
    {
        switch (ch)
        {
            case 'a': return A;
            case 'b': return B;
            case 'c': return C;
            case 'd': return D;
            case 'e': return Color.FromArgb(28, 24, 32);
            case 'w': return Color.White;
            case 'p': return Color.FromArgb(244, 143, 160);
            case 'k': return Color.FromArgb(50, 36, 42);
        }
        return Color.Empty;
    }

    static Color H(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

    static Species Make(string id, string title, string name, int legs, int a, int b, int c, int d, int leg, string art)
    {
        art = art.Replace("\r", "");
        return new Species
        {
            Id = id, Title = title, DefaultName = name, Legs = legs,
            A = H(a), B = H(b), C = H(c), D = H(d), Leg = H(leg),
            Art = art.Substring(1).Split('\n')     // nur den ersten Zeilenumbruch entfernen
        };
    }

    static Color Dark(Color c, double k) { return Color.FromArgb(255, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }

    // Eingefaerbte Kopie. Empty = Originalfarbe. Beine und Schattierungen ziehen mit.
    public Species Tinted(Color main, Color pattern)
    {
        if (main.IsEmpty && pattern.IsEmpty) return this;
        var s = (Species)MemberwiseClone();
        s.Id = Id + "#" + main.ToArgb() + "#" + pattern.ToArgb();
        char key = "fox raccoon panda tiger hedgehog".Contains(Id) ? 'd' : Id == "bunny" ? 'c' : 'b';
        Color old = Pick(key);
        if (!main.IsEmpty)
        {
            s.A = main;
            if (B == A) s.B = main;
            if (D == A) s.D = main;
            if (Leg == A) s.Leg = main;
            if (Id == "duck") s.C = Dark(main, .85);
            if (Id == "trex") s.Leg = Dark(main, .8);
            if (pattern.IsEmpty && "cat trex rock hedgehog axolotl".Contains(Id)) pattern = Dark(main, .68);
        }
        if (!pattern.IsEmpty)
        {
            if (key == 'b') s.B = pattern; else if (key == 'c') s.C = pattern; else s.D = pattern;
            if (Leg == old && Leg != A) s.Leg = pattern;
        }
        return s;
    }

    public static readonly Species Grave = Make("grave", "Grab", "", 0, 0xA9ADB5, 0x5C606A, 0x5FA34A, 0x80848E, 0, @"
......aaaaaa
.....aaaaaaaa
....aaaabbaaad
....aaaabbaaad
....aabbbbbbad
....aaaabbaaad
....aaaabbaaad
....aaaaaaaaad
..cc.acaaaaacd.c
.cccccccccccccccc");

    public static Species Find(string id) { return All.Find(s => s.Id == id) ?? All[0]; }

    public static readonly List<Species> All = new List<Species>
    {
        Make("cat", "Katze", "Minka", 4, 0xF2A950, 0xCC7A2C, 0xFFF0D8, 0, 0xF2A950, @"
.........a......a
.........aa....aa
.a.......aabaabaa
aa.......aaaaaaaa
a........aaeaaeaa
aa.......aaeaaeaa
.aabaabaapacppcap
..aabaabaaacccca
..aaaaaaaaaaaaa
..acccccccccc"),
        Make("dog", "Hund", "Bello", 4, 0xC98F58, 0x7C4F2E, 0xFFEBD0, 0, 0xC98F58, @"
..........aaaaaa
.........aaaaaaaa
........bbaaaaaabb
a.......bbaaaaaabb
aa......bbaeaaeabb
.a......bbaeaaeabb
.aaaaaaaabacckcab
..aaabbaaaaccccaa
..aabbbbaaaappaa
..aaccccccccc"),
        Make("fox", "Fuchs", "Foxi", 4, 0xF07A2B, 0xC85A18, 0xFFF6EA, 0x43302C, 0x43302C, @"
.........d......d
.........aa....aa
cc.......aaaaaaaa
ccaa.....aaaaaaaa
caaaa....aaeaaeaa
aaaaa....aaeaaeaa
.aaaaaaaaccakkacc
..aaaaaaaacccccc
...aaaaaaaacccc
...aaaaaaacc"),
        Make("raccoon", "Waschbär", "Oskar", 4, 0x9AA0AA, 0x7A808A, 0xF1F2F4, 0x3C3F4A, 0x3C3F4A, @"
.........d......d
.........aa....aa
dd.......aaaaaaaa
aad......accaacca
ddaa.....cdwddwdc
.ddaa....cdwddwdc
..aaaaaaaacckkcc
...aaaaaaaacccc
...aaaaaaaaaaaa
...aaaaaaaaaa"),
        Make("redpanda", "Roter Panda", "Bambus", 4, 0xC4532B, 0xEE9A58, 0xFFF1DE, 0x4A2A26, 0x4A2A26, @"
........cc......cc
........caaaaaaaac
bb.......aaaaaaaa
aabb.....accaacca
bbaab....aaeaaeaa
.aabba...cceaaecc
..aaaaaaaacckkcc
...aaaaaaaacccc
...aaaaaaaaaaaa
...dddddddddd"),
        Make("bunny", "Hase", "Hoppel", 4, 0xD9CBBD, 0xB9A898, 0xFFFFFF, 0, 0xD9CBBD, @"
..........aa..aa
..........ap..ap
..........ap..ap
..........aaaaaa
.........aaaaaaaa
...aaaa..aaeaaeaa
ccaaaaaaaaaeaaeaa
ccaaaaaaapacppcap
.aaaaaaaaaacccc
.aaaaaaaaaaa"),
        Make("panda", "Panda", "Bao", 4, 0xF7F7F4, 0xD8D8D8, 0xFFFFFF, 0x34343C, 0x34343C, @"
........dd......dd
........ddaaaaaadd
.........aaaaaaaa
...aaaa.aaaaaaaaaa
..aaaaaaaaddaaddaa
.aaaaaaaaadwaawdaa
.aaaaaaadadwaawdaa
.aaaaaaaddaaakkaa
.aaaaaaaddaaaaaa
.aaaaaaaddddd"),
        Make("tiger", "Tiger", "Tora", 4, 0xF59A32, 0, 0xFFF3DE, 0x3B2A2A, 0xF59A32, @"
.........cc....cc
.........aaaddaaa
d........aaaddaaa
aa.......daaaaaad
.d.......aaeaaeaa
.aa......daeaaead
..dadaadaaccppcca
...adaadaaacccca
...aaaadaaaaaaa
...cccccccccc"),
        Make("hedgehog", "Igel", "Pieks", 4, 0x8A6246, 0x8A6246, 0xF3D9B4, 0x5A3D2C, 0xD9B68C, @"
....b.b.b.b
...bbbbbbbbb
..bbdbbdbbbbb
.bbbbbbbbbbbccc
.bdbbdbbdbbccccc
bbbbbbbbbbbccecc
bbdbbdbbdbbccecccc
.bbbbbbbbbbccccckk
.bbdbbdbbbcpccc
..ccccccccccc"),
        Make("axolotl", "Axolotl", "Lotti", 4, 0xFBB4C6, 0xE2557F, 0xFFE0E8, 0, 0xFBB4C6, @"

........b.aaaaaa.b
........baaaaaaaab
aa.....b.aaaaaaaa.b
aaa.....baaeaaeaab
aaaa...b.aaeaaeaa.b
.aaaaaaabapakkapab
..aaaaaaaaaaaaaa
..aaaaaaaaaaaaa
...ccccccccc"),
        Make("penguin", "Pinguin", "Frosti", 2, 0x35425E, 0xF7A531, 0xFFFFFF, 0x35425E, 0xF7A531, @"
.......dddddd
......dddddddd
......ddccdccd
......ddcecced
......ddcecced
......ddccbbcd
.....dddccccccd
....dddcccccccd
.....ddcccccccd
......dccccccd"),
        Make("duck", "Ente", "Quaki", 2, 0xFFD84A, 0xF28A24, 0xF5BC2C, 0, 0xF28A24, @"
..........aaaaa
.........aaaaaaa
.........aaaaeaa
.........aaaaeabbb
..a......aaaaaabbb
..aa.....aaaaaaa
..aaaaaaaaaaaaa
...aaccccaaaaaa
...aaacccaaaaaa
....aaaaaaaaaa"),
        Make("trex", "T-Rex", "Rexi", 2, 0x6CB85A, 0x458A3C, 0xE4F0B8, 0, 0x57A047, @"
..........aaaaaaa
.........aabaaaaaa
.........aaaeaaaaa
.........aaaeaaaaa
........baaaaaaaaa
a.......aaaaaccccc
aa.....baaaccc
aaa...aaaaccaaa
.aaaabaaaaccc
..aaaaaaaaccc"),
        Make("rock", "Stein", "Kiesel", 0, 0x9B9DA3, 0x74767E, 0xC9CBD0, 0, 0, @"


.......aaaaa
.....aaaaaaaaa
....aaccaaaaaaa
....acaaaeaaeaab
...aaaaaaeaaeaab
...aaaaaaaaaaabb
...aabaaaakkaabb
...abbbaaaaabbbb"),
    };
}

static class Art
{
    public const int W = 34;           // Breite der Zeichenflaeche in Pixel-Art-Einheiten
    const int OX = 8;                  // linker Rand der Figur
    static readonly Color Line = Color.FromArgb(255, 34, 28, 38);

    static readonly string[] Heart = { "r.r", "rrr", "rrr", ".r." };
    static readonly string[] Zed = { "wwww", "..w.", ".w..", "wwww" };
    static readonly string[] Note = { ".gg", ".g.", "gg.", "gg." };
    static readonly string[] Bang = { "y", "y", ".", "y" };
    static readonly string[] Ghost = { ".www.", "wbwbw", "wwwww", "w.w.w" };
    static readonly string[] Bone = { "w..w", ".ww.", "w..w" };
    public static readonly string[] Food = { "..gg.", ".rgr.", "rrrrr", "rrrrr", ".rrr." };
    public static readonly string[] Ball = { ".rrr.", "rrrww", "rrwwb", "wwwbb", ".bbb." };

    public static Color Extra(char ch)
    {
        switch (ch)
        {
            case 'r': return Color.FromArgb(240, 68, 88);
            case 'w': return Color.White;
            case 'g': return Color.FromArgb(92, 200, 110);
            case 'y': return Color.FromArgb(255, 210, 60);
            case 'b': return Color.FromArgb(70, 140, 240);
            case 'o': return Color.FromArgb(244, 146, 48);
            case 'n': return Color.FromArgb(140, 88, 52);
            case 'v': return Color.FromArgb(150, 84, 214);
            case 'p': return Color.FromArgb(255, 140, 190);
            case 'c': return Color.FromArgb(110, 224, 240);
            case 'k': return Color.FromArgb(40, 34, 46);
        }
        return Color.Empty;
    }

    static Color Dim(Color c, double f) { return Color.FromArgb(255, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f)); }

    static void Put(Color[,] g, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < g.GetLength(0) && y < g.GetLength(1) && !c.IsEmpty) g[x, y] = c;
    }

    static void Outline(Color[,] g)
    {
        int w = g.GetLength(0), h = g.GetLength(1);
        var src = (Color[,])g.Clone();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                if (!src[x, y].IsEmpty) continue;
                if ((x > 0 && !src[x - 1, y].IsEmpty) || (x < w - 1 && !src[x + 1, y].IsEmpty) ||
                    (y > 0 && !src[x, y - 1].IsEmpty) || (y < h - 1 && !src[x, y + 1].IsEmpty)) g[x, y] = Line;
            }
    }

    static void LegsAt(Color[,] g, int[] xs, int ground, int len, Color c)
    {
        foreach (int lx in xs)
            for (int y = 0; y < len; y++)
                for (int x = 0; x < 2; x++) Put(g, OX + lx + x, ground - y, c);
    }

    // frame: Laufphase 0-3 | lying: ohne Beine am Boden | lift: Einheiten ueber dem Boden
    public static Color[,] Pet(Species s, int rows, int dir, int frame, bool moving, bool lying, bool eyesShut, bool squash, int lift, char emote)
    {
        var g = new Color[W, rows];
        int legLen = s.Legs == 0 || lying ? 0 : 2;
        int ground = rows - 2 - lift;                  // unterste Fuellzeile, darunter Umrandung
        int top = ground - legLen - 9;
        int bob = moving && s.Legs > 0 && frame % 2 == 1 ? 1 : 0;

        if (legLen > 0)
        {
            int[] swing = { 0, 1, 0, -1 };
            int o = moving ? swing[frame] : 0;
            if (s.Legs == 4)
            {
                LegsAt(g, new[] { 5 - o, 12 + o }, ground, 2 + bob, Dim(s.Leg, .78));
                LegsAt(g, new[] { 3 + o, 10 - o }, ground, 2 + bob, s.Leg);
            }
            else LegsAt(g, new[] { 7 - o, 10 + o }, ground, 2 + bob, s.Leg);
        }
        for (int r = 0; r < s.Art.Length; r++)
        {
            string line = s.Art[r];
            int y = top + r - bob;
            if (squash && r < 8) y++;                  // Atmen: alles ueber dem Bauch sinkt um 1
            for (int x = 0; x < line.Length; x++)
            {
                char ch = line[x];
                if (ch == '.') continue;
                Color c = s.Pick(ch);
                if (eyesShut && (ch == 'e' || ch == 'w'))
                {
                    bool lower = r > 0 && x < s.Art[r - 1].Length && s.Art[r - 1][x] == ch;
                    if (!lower) c = s.Pick(line[x - 1]);
                    else if (ch == 'w') c = Color.Silver;
                }
                Put(g, OX + x, y, c);
            }
        }
        Outline(g);
        if (dir < 0)
        {
            var m = new Color[W, rows];
            for (int x = 0; x < W; x++) for (int y = 0; y < rows; y++) m[W - 1 - x, y] = g[x, y];
            g = m;
        }
        string[] e = emote == 'h' ? Heart : emote == 'z' ? Zed : emote == 'n' ? Note : emote == '!' ? Bang : emote == 'f' ? Bone : emote == 'g' ? Ghost : null;
        if (e != null)
        {
            var layer = new Color[W, rows];
            int ex = dir > 0 ? OX + 20 : W - OX - 20 - e[0].Length;
            int ey = Math.Max(1, top - (frame % 2));
            for (int y = 0; y < e.Length; y++)
                for (int x = 0; x < e[y].Length; x++) Put(layer, ex + x, ey + y, Extra(e[y][x]));
            Outline(layer);
            for (int x = 0; x < W; x++) for (int y = 0; y < rows; y++) if (!layer[x, y].IsEmpty) g[x, y] = layer[x, y];
        }
        return g;
    }

    public static Color[,] Item(string[] art, int eatenRows)
    {
        var g = new Color[7, 7];
        for (int y = eatenRows; y < art.Length; y++)
            for (int x = 0; x < art[y].Length; x++) Put(g, 1 + x, 1 + y, Extra(art[y][x]));
        Outline(g);
        return g;
    }

    public static Bitmap ToBitmap(Color[,] g, int scale, int height)
    {
        int w = g.GetLength(0), h = g.GetLength(1);
        if (height <= 0) height = h * scale;
        var bmp = new Bitmap(w * scale, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var gr = Graphics.FromImage(bmp))
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (!g[x, y].IsEmpty)
                        using (var b = new SolidBrush(g[x, y]))
                            gr.FillRectangle(b, x * scale, height - (h - y) * scale, scale, scale);
        return bmp;
    }
}
