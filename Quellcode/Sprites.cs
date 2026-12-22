using System;
using System.Collections.Generic;
using System.Drawing;

// Alle Figuren sind hier als Text gezeichnet (Blick nach rechts). Die Umrandung entsteht automatisch.
// a/b/c/d = Farben der Art, e = dunkles Auge, w = helles Auge, p = rosa, k = Nase
class Species
{
    public string Id, Title, DefaultName;
    public int Legs;              // 4, 2 oder 0 (huepft)
    public int Fly;               // 0 laeuft, 1 fliegt beim Rennen, 2 fliegt/schwimmt immer (landet nur zum Sitzen und Schlafen)
    public Color A, B, C, D, Leg;
    public string[] Art, Art2;    // Art2: zweites Bild fuer Fluegelschlag oder Schwanzflosse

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

    static Species Make(string id, string title, string name, int legs, int a, int b, int c, int d, int leg, string art, int fly = 0)
    {
        // nur den ersten Zeilenumbruch entfernen; eine Zeile "=" trennt das zweite Bild ab
        var parts = art.Replace("\r", "").Substring(1).Split(new[] { "\n=\n" }, StringSplitOptions.None);
        return new Species
        {
            Id = id, Title = title, DefaultName = name, Legs = legs, Fly = fly,
            A = H(a), B = H(b), C = H(c), D = H(d), Leg = H(leg),
            Art = parts[0].Split('\n'), Art2 = parts.Length > 1 ? parts[1].Split('\n') : null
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
        Make("frog", "Frosch", "Quak", 0, 0x72C24C, 0x3E8C3A, 0xE6F2A8, 0, 0, @"
..........aaa..aaa
.........aaeaaaaea
.........aaeaaaaea
....aaaaaaaaaaaaaa
...aabaabaaaaaaaaa
..abaaaaaakkkkkkka
.aaaabaaaacccccca
.abaaaaaccccccca
aaabbaaacccccca
.aaaaaa..aa.aa"),
        Make("koala", "Koala", "Eukalypta", 4, 0x9EA3AD, 0xF4F4F4, 0xC9CCD3, 0, 0x9EA3AD, @"
.......aaa......aaa
......abbba....abbba
......abbbaaaaaabbba
.......aaaaaaaaaaaa
.........aeakkaeaa
..aaa....aeakkaeaa
.aaaaaaaaaaakkkkaa
.aaaaaaaaaaaccccaa
.aaaaaaaaaaaaaaaa
..aaaaaaaaaaaa"),
        Make("bat", "Fledermaus", "Flatter", 0, 0x5C4A78, 0x8D73B5, 0x3E3152, 0, 0, @"


.........a..a
.........aaaa
.......aaeaaea
..cc..aaaeaaeaa..cc
.cbbccaaapkkpaaccbbc
cbbbbbcaaaaaaacbbbbbc
.......aaaaaaa
.........a..a
=
c...................c
cc.......a..a......cc
cbc......aaaa.....cbc
cbbc...aaeaaea...cbbc
.cbbc.aaaeaaeaa.cbbc
..cbbcaaapkkpaacbbc
...cbbcaaaaaaacbbc
....ccaaaaaaaaacc
.........aaaaa
.........a..a", 2),
        Make("fish", "Fisch", "Blubb", 0, 0xF7913A, 0xFFFFFF, 0xFFC27A, 0x3A2A30, 0, @"

.........cc
.......aabaaa
cc...aaaabaaaaa
ccc.aaaaabaaaaewa
.cccaaaaabaaaaeaa
ccc.aaaaabaaaaaak
cc...aaaabaaaaa
.......aabaaa
.........cc
=

.........cc
.......aabaaa
.....aaaabaaaaa
cc..aaaaabaaaaewa
ccccaaaaabaaaaeaa
cc..aaaaabaaaaaak
.....aaaabaaaaa
.......aabaaa
.........cc", 2),
        Make("butterfly", "Schmetterling", "Flora", 0, 0xF59B3C, 0xFFF4D6, 0x3A2A3E, 0x4A3A4E, 0, @"
........d...d........
.cccc....d.d....cccc.
caaaacc..ddd..ccaaaac
cabbaaaccwdwccaaabbac
cabbaaaaacdcaaaaabbac
.caaaaaaacdcaaaaaaac.
..cccaabcdddcbaaccc..
...cbbaacdddcaabbc...
...caaacc.d.ccaaac...
....ccc.......ccc....
=
........d...d........
.........d.d.........
....cc...ddd...cc....
...cabcccwdwcccbac...
...cabbaacdcaabbac...
...caaaaacdcaaaaac...
....caabcdddcbaac....
....cbbacdddcabbc....
.....cacc.d.ccac.....
......c.......c......", 2),
        Make("parrot", "Papagei", "Rio", 2, 0xE5383B, 0xFFD23F, 0x3C7FE0, 0, 0x56505A, @"
..........aaaa
.........aaaaaa
........aaaaaaaww
........aaaeaawkk
........aaaeaawkk
.......baaaaaa..k
......cbaaaaa
....ccccbaaaa
..cccccbbaaaa
cccc...aaaaa
=
...ccc....aaaa
..ccccc..aaaaaa
...ccccc.aaaaaaww
....ccccaaaeaawkk
.....ccbaaaeaawkk
......cbaaaaaa..k
......cbaaaaa
.....ccbaaaa
...ccccbbaaa
cccc..", 1),
        Make("pig", "Schwein", "Rosi", 4, 0xF5A9B8, 0xE0798F, 0xFFD0DA, 0, 0xF5A9B8, @"
.........bb....bb
.........abaaaaba
.........aaaaaaaa
.b.......aaaaaaaa
b.b......aaeaaeaa
.bb......aaeaaeaa
..aaaaaaaaabbbbaa
..aaaaaaaaabkkbaa
..aaaaaaaaaaaaaaa
..acccccccccc"),
        Make("cow", "Kuh", "Berta", 4, 0xF4F2EE, 0x3A3A44, 0xF2B7C2, 0xE8DDB5, 0xF4F2EE, @"
........d........d
........dd......dd
.........baaaaaab
b........aaaaaaaa
b........abeaaeaa
b........aaeaaeba
.aabbaaaaacccccca
..abbbaaaacpccpca
..aaaabbaaaccccaa
..aaaaaaaaaaa"),
        Make("sheep", "Schaf", "Wolke", 4, 0xF7F4EC, 0x4A3F3C, 0xE3DED2, 0, 0x4A3F3C, @"
..........cacaca
.........cacacaca
...cacacbbbbbbbbc
.cacacacbbwbbwbbc
cacacacabbwbbwbba
acacacacabbbbbbb
cacacacacbbppbb
acacacacacbbbb
.cacacacacaca
..acacacaca"),
        Make("mouse", "Maus", "Pieps", 4, 0xB4B0B8, 0xF4A6B8, 0xE8E4EA, 0, 0xB4B0B8, @"
.......aa....aa
......abba..abba
......abbaaaabba
.......aaaaaaaa
.......aeaaaaea
b......aeaaaaea
.b..aaaaaakkaaa
..baaaaaaaaaaaa
...aaaaaaaaaaa
...acccccccc"),
        Make("turtle", "Schildkröte", "Turbo", 4, 0x5E9E4A, 0x3E7A34, 0xA8D47A, 0, 0xA8D47A, @"



......aaaaaa
....aabaabaaa....ccc
...abaabaabaaba.ccecc
..aabaabaabaabaccccck
.aaaaaaaaaaaaaaacccc
cbbbbbbbbbbbbbbbbc
..cccccccccccccc"),
        Make("unicorn", "Einhorn", "Glitzer", 4, 0xFAF7FF, 0xD57BE8, 0xFFD23F, 0x7FC8F8, 0xFAF7FF, @"
............cc
.........a..cc..a
........baaaaaaaa
.bd.....bdaaaaaaa
bdb.....baaeaaeaa
db......bdaeaaeaa
bd.aaaaabaapaapaa
.daaaaaaaaaakkaaa
..aaaaaaaaaaaaaa
..aaaaaaaaaaa"),
        Make("owl", "Eule", "Uhu", 2, 0x9C6B45, 0xF2E2C4, 0x6E4A30, 0xF5B335, 0xF5B335, @"
......a......a
......aaaaaaaa
.....awwaaaawwa
.....aweaaaaewa
.....aweaddaewa
....caaaadaaaac
...ccabbbbbbbac
...ccabbbbbbbac
....cabbbbbbbac
.....aaaaaaaaa
=
......a......a
......aaaaaaaa
c....awwaaaawwa....c
cc...aweaaaaewa...cc
.cc..aweaddaewa..cc
..cccaaaadaaaaccc
....cabbbbbbbac
....cabbbbbbbac
....cabbbbbbbac
.....aaaaaaaaa", 1),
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
            case 'm': return Color.FromArgb(184, 192, 204);
        }
        return Color.Empty;
    }

    static Color Dim(Color c, double f) { return Color.FromArgb(255, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f)); }

    static void Put(Color[,] g, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < g.GetLength(0) && y < g.GetLength(1) && !c.IsEmpty) g[x, y] = c;
    }

    public static void Outline(Color[,] g)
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

    // frame: Laufphase 0-3 | lying: ohne Beine am Boden | lift: Einheiten ueber dem Boden | air: fliegt (Beine eingezogen, Fluegelschlag)
    // gear: getragene Teile (Kopf, Gesicht, Hals), null = keine
    public static Color[,] Pet(Species s, int rows, int dir, int frame, bool moving, bool lying, bool eyesShut, bool squash, int lift, char emote, bool air = false, string[] gear = null)
    {
        var g = new Color[W, rows];
        int legLen = s.Legs == 0 || lying || air ? 0 : 2;
        int ground = rows - 2 - lift;                  // unterste Fuellzeile, darunter Umrandung
        int top = ground - legLen - 9;
        int bob = moving && s.Legs > 0 && !air && frame % 2 == 1 ? 1 : 0;
        var art = air && s.Art2 != null && frame % 2 == 1 ? s.Art2 : s.Art;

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
        for (int r = 0; r < art.Length; r++)
        {
            string line = art[r];
            int y = top + r - bob;
            if (squash && r < 8) y++;                  // Atmen: alles ueber dem Bauch sinkt um 1
            for (int x = 0; x < line.Length; x++)
            {
                char ch = line[x];
                if (ch == '.') continue;
                Color c = s.Pick(ch);
                if (eyesShut && (ch == 'e' || ch == 'w'))
                {
                    bool lower = r > 0 && x < art[r - 1].Length && art[r - 1][x] == ch;
                    if (!lower) c = s.Pick(line[x - 1]);
                    else if (ch == 'w') c = Color.Silver;
                }
                Put(g, OX + x, y, c);
            }
        }
        GearDef.Draw((x, y, c) => Put(g, x, y, c), art, OX, r => top + r - bob + (squash && r < 8 ? 1 : 0), gear);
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

    // Eiskapsel um ein fertiges Bild. glint: Spalte des wandernden Glitzerns, -1 = keins
    public static Color[,] Freeze(Color[,] g, int glint)
    {
        int rows = g.GetLength(1), x0 = 5, x1 = W - 6, y0 = Math.Max(0, rows - 19), y1 = rows - 1;
        var o = (Color[,])g.Clone();
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                int dx = Math.Min(x - x0, x1 - x), dy = y - y0;
                if (dx + dy < 3) { if (y <= y1 - 2) o[x, y] = Color.Empty; continue; }              // oben abgerundet
                bool edge = dx == 0 || dy == 0 || dx + dy == 3, foot = y >= y1 - 1, shine = glint >= 0 && Math.Abs(x - x0 - glint + (y - y0) / 2) < 2;
                var c = g[x, y];
                if (foot) o[x, y] = y == y1 ? Line : dx % 4 == 1 ? Color.FromArgb(110, 224, 240) : Color.FromArgb(120, 130, 150);
                else if (edge) o[x, y] = Color.FromArgb(200, 240, 255);
                else if (shine) o[x, y] = c.IsEmpty ? Color.FromArgb(170, 235, 250, 255) : Mix(c, Color.White, .7);
                else o[x, y] = c.IsEmpty ? Color.FromArgb(120, 130, 205, 240) : Mix(c, Color.FromArgb(120, 200, 245), .38);
            }
        return o;
    }
    static Color Mix(Color a, Color b, double f) { return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * f), (int)(a.G + (b.G - a.G) * f), (int)(a.B + (b.B - a.B) * f)); }

    // Ausschnitt um den Kopf, zum Beispiel fuer das Hausfenster. Mit Hut etwas hoeher, damit er zu sehen ist.
    public static Color[,] Head(Species s, string[] gear, bool shut, int w, int h)
    {
        const int rows = 26;
        var full = Pet(s, rows, 1, 0, false, false, shut, false, 0, ' ', false, gear);
        var a = GearDef.AnchorOf(s.Art);
        int top = rows - 2 - (s.Legs == 0 ? 0 : 2) - 9;
        int x0 = OX + a.Hx - w / 2, y0 = top + a.EyeY - (gear != null && gear[0] != null ? h - 2 : h / 2);
        var g = new Color[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (x0 + x >= 0 && x0 + x < W && y0 + y >= 0 && y0 + y < rows) g[x, y] = full[x0 + x, y0 + y];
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
