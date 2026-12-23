using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

// Kleidung und Schmuck: wird auf Abenteuern gefunden, von genau einem Tier getragen
// und veraendert dessen Aussehen und Werte. Vier Plaetze: Kopf, Gesicht, Hals und Waffe.
class GearDef
{
    public static readonly string[] Slots = { "Kopf", "Gesicht", "Hals", "Waffe" };
    public string Id, Title; public int Slot, Rare, Value, Lift; public char Stat, Style, Color; public string[] Pic;
    public string Effect { get { return ItemDef.Describe(Stat, Value); } }

    // Kopf: Bild, das mit der untersten Zeile auf dem Scheitel sitzt
    static GearDef Hat(string id, string title, int rare, char stat, int value, string art)
    { return new GearDef { Id = id, Title = title, Slot = 0, Rare = rare, Stat = stat, Value = value, Style = 'A', Pic = art.Split('/') }; }
    // Gesicht und Hals: werden passend zu Augen und Kinn der Art gezeichnet
    static GearDef Face(string id, string title, int rare, char stat, int value, char style, char color)
    { return new GearDef { Id = id, Title = title, Slot = 1, Rare = rare, Stat = stat, Value = value, Style = style, Color = color }; }
    // Waffe: Bild von oben nach unten, Blick nach rechts; wird vor dem Tier gehalten, lift Einheiten ueber dem Boden
    static GearDef Weapon(string id, string title, int rare, char stat, int value, int lift, string art)
    { return new GearDef { Id = id, Title = title, Slot = 3, Rare = rare, Stat = stat, Value = value, Lift = lift, Pic = art.Split('/') }; }
    static GearDef Neck(string id, string title, int rare, char stat, int value, char style, char color)
    { return new GearDef { Id = id, Title = title, Slot = 2, Rare = rare, Stat = stat, Value = value, Style = style, Color = color }; }

    public static readonly List<GearDef> All = new List<GearDef>
    {
        Hat("straw",   "Strohhut",          0, 'h', 6,  "..yyy../.yrrry./yyyyyyy"),
        Hat("beanie",  "Bommelmütze",       0, 'd', 4,  "..w../.rrr./rrrrr/wwwww"),
        Hat("flowers", "Blumenkranz",       0, 'r', 15, "p.y.p/gpgpg"),
        Hat("party",   "Partyhut",          1, 'l', 10, "..y../..p../.pbp./pbpbp"),
        Hat("tophat",  "Zylinder",          1, 'x', 10, ".kkk./.kkk./.rrr./kkkkk"),
        Hat("pirate",  "Piratenhut",        2, 'a', 12, "..kkk../.kkwkk./kkkkkkk"),
        Hat("viking",  "Wikingerhelm",      2, 'd', 10, "w.....w/w.mmm.w/.mmmmm./yyyyyyy"),
        Hat("wizard",  "Zauberhut",         2, 'x', 20, "...v./..vv./.vyv./.vvv./vvvvv"),
        Hat("crown",   "Goldene Krone",     3, '*', 8,  "y.y.y/yyyyy/yrbry"),
        Hat("halo",    "Heiligenschein",    3, 'r', 50, ".yyy./y...y/.yyy./....."),

        Face("glasses",  "Runde Brille",    0, 'x', 8,  'G', 'k'),
        Face("shades",   "Sonnenbrille",    1, 's', 12, 'S', 'k'),
        Face("patch",    "Augenklappe",     1, 'a', 8,  'P', 'k'),
        Face("monocle",  "Monokel",         2, 'l', 15, 'M', 'y'),
        Face("mask",     "Heldenmaske",     2, 's', 20, 'H', 'r'),
        Face("hearts",   "Herzchenbrille",  3, '*', 6,  'S', 'p'),

        Neck("scarf",    "Wollschal",       0, 'd', 4,  'S', 'r'),
        Neck("bandana",  "Halstuch",        0, 'a', 4,  'B', 'b'),
        Neck("bowtie",   "Fliege",          1, 'h', 8,  'T', 'r'),
        Neck("bell",     "Glöckchen",       1, 'l', 8,  'L', 'r'),
        Neck("lei",      "Blumenkette",     1, 'r', 20, 'F', 'p'),
        Neck("chain",    "Goldkette",       2, 'x', 15, 'C', 'y'),
        Neck("medal",    "Siegermedaille",  3, 'a', 15, 'M', 'b'),

        // Ritterwaffen
        Weapon("sword",    "Ritterschwert",         0, 'a', 7,  0, ".m./.m./.m./.m./.m./yyy/.n./.y."),
        Weapon("axe",      "Streitaxt",             1, 'a', 14, 0, ".mm/nmm/nmm/n../n../n../n.."),
        Weapon("lance",    "Turnierlanze",          1, 's', 12, 0, ".m./mmm/.n./.n./.n./.n./.n./.n./.n."),
        Weapon("mace",     "Morgenstern",           2, 'a', 20, 0, "m.m.m/.kkk./mkkkm/.kkk./m.n.m/..n../..n../..n.."),
        Weapon("excalibur","Excalibur",             3, '*', 12, 0, ".c./.c./.c./.c./.c./.c./yyy/.v./.y."),
        // Schusswaffen
        Weapon("squirt",   "Wasserpistole",         0, 'a', 4,  3, "bbbbbc/byb.../bb...."),
        Weapon("pistol",   "Pistole",               1, 'a', 12, 3, "kkkkkk/kmk.../kk...."),
        Weapon("revolver", "Revolver",              2, 'a', 18, 3, ".kmmmmm/nkk..../nn....."),
        Weapon("shotgun",  "Schrotflinte",          2, 'a', 22, 3, "nnnmmmmm/nn..kk.."),
        Weapon("rifle",    "Sturmgewehr",           2, 'a', 25, 3, "nkkkkkkm/n..kk.../...k...."),
        Weapon("sniper",   "Scharfschützengewehr",  3, 'a', 40, 3, "..kkk.../nkkkkkkm/nn.k...."),
        // Aus dem Nachttisch
        Weapon("dildo",    "Rosa Gummidildo",       0, 'a', 6,  0, ".pp./pppp/pppp/.pp./.pp./.pp./pppp/pppp"),
        Weapon("cuffs",    "Plüsch-Handschellen",   0, 'd', 4,  3, ".p...p./p.pmp.p/.p...p."),
        Weapon("whip",     "Lederpeitsche",         1, 'a', 10, 0, "....k/...k./..k../.k.../n..../n..../n...."),
        Weapon("balls",    "Liebeskugeln",          1, 'r', 20, 0, "..k/.k./pp./pp./k../pp./pp."),
        Weapon("vibrator", "Vibrator",              2, 's', 25, 0, ".vv./vvvv/vvvv/vwvv/vvvv/vvvv/.kk."),
        Weapon("golddildo","Goldener Dildo",        3, '*', 15, 0, ".yy./yyyy/yoyy/.yy./.yy./.yo./yyyy/yyyy"),
    };

    // Halstuecher in der Farbe der Gang, keine Beute. "band:" + Farbe
    static readonly Dictionary<string, GearDef> bands = "rbyvgo".ToDictionary(c => "band:" + c, c => new GearDef { Id = "band:" + c, Title = "Gang-Halstuch", Slot = 2, Stat = '-', Style = 'B', Color = c });
    public static GearDef Find(string id) { GearDef b; return id == null ? null : id.StartsWith("band:") ? bands.TryGetValue(id, out b) ? b : null : All.Find(g => g.Id == id); }
    public bool Gun { get { return Slot == 3 && Lift > 0 && Id != "cuffs"; } }

    // Getragenes mit der Waffe der gerade benutzten Attacke statt der eigenen
    public static string[] Holding(string[] gear, string wield, double left)
    {
        if (wield == null || left <= 0) return gear;
        var g = new string[4];
        if (gear != null) Array.Copy(gear, g, Math.Min(4, gear.Length));
        g[3] = wield;
        return g;
    }

    // Kleines Bild nur der Waffe, fuer Knoepfe und Menues
    static readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>();
    public Bitmap Icon()
    {
        Bitmap b;
        if (icons.TryGetValue(Id, out b)) return b;
        int w = Pic.Max(r => r.Length), h = Pic.Length, n = Math.Max(w, h) + 2;
        var grid = new Color[n, n];
        int x0 = (n - w) / 2, y0 = (n - h) / 2;
        for (int r = 0; r < h; r++)
            for (int q = 0; q < Pic[r].Length; q++)
                if (Pic[r][q] != '.') grid[x0 + q, y0 + r] = Art.Extra(Pic[r][q]);
        Art.Outline(grid);
        return icons[Id] = Art.ToBitmap(grid, 2, 0);
    }

    // ---------- Ankerpunkte, aus der Figur selbst abgelesen ----------
    public class Anchor { public int Hx, HatY, EyeY, NeckY, NeckL, NeckR, Reach; public List<int> Eyes = new List<int>(); public bool Front; }
    static readonly Dictionary<string[], Anchor> anchors = new Dictionary<string[], Anchor>();

    static bool Filled(string[] art, int x, int y) { return y >= 0 && y < art.Length && x >= 0 && x < art[y].Length && art[y][x] != '.'; }

    public static Anchor AnchorOf(string[] art)
    {
        Anchor a;
        if (anchors.TryGetValue(art, out a)) return a;
        a = new Anchor { EyeY = 99 };
        foreach (char eye in "ew")
        {
            for (int y = 0; y < art.Length; y++)
                for (int x = 0; x < art[y].Length; x++)
                    if (art[y][x] == eye && (y == 0 || x >= art[y - 1].Length || art[y - 1][x] != eye)) { a.EyeY = Math.Min(a.EyeY, y); }
            if (a.EyeY < 99) break;
        }
        if (a.EyeY == 99) a.EyeY = 3;
        char used = art.Any(l => l.Contains('e')) ? 'e' : 'w';
        for (int x = 0; x < art[a.EyeY].Length; x++) if (art[a.EyeY][x] == used) a.Eyes.Add(x);
        if (a.Eyes.Count == 0) a.Eyes.Add(art[a.EyeY].Length - 3);
        a.Front = a.Eyes.Count > 1;
        int l = a.Eyes.Min(), r = a.Eyes.Max();
        a.Hx = a.Front ? (l + r + 1) / 2 : l - 1;
        a.HatY = a.EyeY;
        for (int y = 0; y < a.EyeY; y++)
            if (Filled(art, a.Hx - 1, y) || Filled(art, a.Hx, y) || Filled(art, a.Hx + 1, y)) { a.HatY = y; break; }
        a.NeckY = Math.Min(art.Length - 2, a.EyeY + 3);
        a.NeckL = a.Hx - 4; a.NeckR = a.Hx + 3;
        while (a.NeckL < a.NeckR && !Filled(art, a.NeckL, a.NeckY)) a.NeckL++;
        while (a.NeckR > a.NeckL && !Filled(art, a.NeckR, a.NeckY)) a.NeckR--;
        for (int y = Math.Max(0, art.Length - 5); y < art.Length; y++) a.Reach = Math.Max(a.Reach, art[y].TrimEnd('.').Length);     // vorderste Spalte unten: dort wird die Waffe gehalten
        anchors[art] = a;
        return a;
    }

    // Zeichnet alle getragenen Teile in das Raster. y(r) rechnet eine Zeile der Figur in eine Rasterzeile um.
    public static void Draw(Action<int, int, Color> put, string[] art, int ox, Func<int, int> y, string[] worn)
    {
        if (worn == null) return;
        var a = AnchorOf(art);
        // Hals zuerst, dann Gesicht, Hut zuletzt (liegt oben)
        for (int slot = 2; slot >= 0; slot--)
        {
            var g = slot < worn.Length ? Find(worn[slot]) : null;
            if (g == null) continue;
            Func<char, Color> c = Art.Extra;
            if (g.Slot == 0)
            {
                int w = g.Pic.Max(row => row.Length), x0 = ox + a.Hx - w / 2, bottom = g.Pic.Length - 1;
                for (int r = 0; r < g.Pic.Length; r++)
                    for (int q = 0; q < g.Pic[r].Length; q++)
                        if (g.Pic[r][q] != '.') put(x0 + q, y(a.HatY) - (bottom - r), c(g.Pic[r][q]));
            }
            else if (g.Slot == 1) DrawFace(put, a, ox, y, g.Style, c(g.Color));
            else DrawNeck(put, a, ox, y, g.Style, c(g.Color));
        }
        // Waffe zuletzt: steht vorne neben dem Tier, ragt nie aus der Zeichenflaeche
        var wpn = worn.Length > 3 ? Find(worn[3]) : null;
        if (wpn != null && wpn.Slot == 3)
        {
            int w = wpn.Pic.Max(row => row.Length), x0 = Math.Min(ox + a.Reach + 1, Art.W - 1 - w), bottom = y(art.Length - 1) - wpn.Lift;
            for (int r = 0; r < wpn.Pic.Length; r++)
                for (int q = 0; q < wpn.Pic[r].Length; q++)
                    if (wpn.Pic[r][q] != '.') put(x0 + q, bottom - (wpn.Pic.Length - 1 - r), Art.Extra(wpn.Pic[r][q]));
        }
    }

    static void DrawFace(Action<int, int, Color> put, Anchor a, int ox, Func<int, int> y, char style, Color col)
    {
        int ey = y(a.EyeY), l = a.Eyes.Min(), r = a.Eyes.Max(), front = a.Eyes.Max();
        Color frame = Art.Extra('k');
        switch (style)
        {
            case 'S':          // dunkle Glaeser ueber beiden Augen, Buegel nach hinten
                foreach (int e in a.Eyes) for (int dx = -1; dx <= 1; dx++) { put(ox + e + dx, ey, col); put(ox + e + dx, ey + 1, col); }
                for (int x = l - 1; x <= r + 1; x++) put(ox + x, ey, frame);
                if (!a.Front) for (int x = l - 4; x < l - 1; x++) put(ox + x, ey, frame);
                if (col != frame) foreach (int e in a.Eyes) put(ox + e, ey + 1, Art.Extra('w'));
                break;
            case 'G':          // runde Brille: Ring um jedes Auge
                foreach (int e in a.Eyes)
                {
                    put(ox + e - 1, ey, col); put(ox + e - 1, ey + 1, col); put(ox + e + 1, ey, col); put(ox + e + 1, ey + 1, col);
                    put(ox + e, ey - 1, col); put(ox + e, ey + 2, col);
                }
                if (!a.Front) for (int x = l - 4; x < l - 1; x++) put(ox + x, ey, col);
                break;
            case 'M':          // Monokel vor dem vorderen Auge, Kettchen nach unten
                put(ox + front - 1, ey, col); put(ox + front - 1, ey + 1, col); put(ox + front + 1, ey, col); put(ox + front + 1, ey + 1, col);
                put(ox + front, ey - 1, col); put(ox + front, ey + 2, col);
                put(ox + front - 1, ey + 3, col); put(ox + front - 2, ey + 4, col);
                break;
            case 'P':          // Augenklappe mit Band schraeg ueber den Kopf
                for (int dx = -1; dx <= 1; dx++) { put(ox + front + dx, ey, frame); put(ox + front + dx, ey + 1, frame); }
                for (int i = 1; i <= 4; i++) put(ox + front - 1 - i, ey - (i + 1) / 2, frame);
                break;
            case 'H':          // Heldenmaske: Band quer ueber die Augen, Augen bleiben frei
                for (int x = l - 2; x <= r + 2; x++)
                    if (!a.Eyes.Contains(x)) { put(ox + x, ey, col); put(ox + x, ey + 1, col); }
                if (!a.Front) { put(ox + l - 3, ey + 1, col); put(ox + l - 4, ey + 2, col); }
                break;
        }
    }

    static void DrawNeck(Action<int, int, Color> put, Anchor a, int ox, Func<int, int> y, char style, Color col)
    {
        int ny = y(a.NeckY), l = a.NeckL, r = a.NeckR, mid = a.Front ? a.Hx : Math.Min(r, a.Hx + 1);
        Color w = Art.Extra('w'), yel = Art.Extra('y');
        switch (style)
        {
            case 'S':          // Schal mit Streifen und haengendem Ende
                for (int x = l; x <= r; x++) put(ox + x, ny, (x - l) % 3 == 2 ? w : col);
                put(ox + l, ny + 1, col); put(ox + l, ny + 2, w); put(ox + l + 1, ny + 1, col);
                break;
            case 'B':          // Halstuch mit Zipfel vorne
                for (int x = l; x <= r; x++) put(ox + x, ny, col);
                put(ox + mid - 1, ny + 1, col); put(ox + mid, ny + 1, col); put(ox + mid + 1, ny + 1, col); put(ox + mid, ny + 2, col);
                break;
            case 'T':          // Fliege
                put(ox + mid - 2, ny - 1, col); put(ox + mid + 2, ny - 1, col);
                for (int dx = -2; dx <= 2; dx++) put(ox + mid + dx, ny, dx == 0 ? Art.Extra('k') : col);
                put(ox + mid - 2, ny + 1, col); put(ox + mid + 2, ny + 1, col);
                break;
            case 'L':          // Halsband mit Gloeckchen
                for (int x = l; x <= r; x++) put(ox + x, ny, col);
                put(ox + mid, ny + 1, yel); put(ox + mid + 1, ny + 1, yel); put(ox + mid, ny + 2, yel); put(ox + mid + 1, ny + 2, Art.Extra('o'));
                break;
            case 'F':          // Blumenkette, bunt
                for (int x = l; x <= r; x++) put(ox + x, ny, Art.Extra("pywv"[(x - l) % 4]));
                break;
            case 'C':          // Goldkette, haengt vorne etwas durch
                for (int x = l; x <= r; x++) put(ox + x, ny + (Math.Abs(x - mid) <= 1 ? 1 : 0), (x + ny) % 2 == 0 ? col : Art.Extra('o'));
                break;
            case 'M':          // Band mit Medaille
                for (int x = l; x <= r; x++) put(ox + x, ny, col);
                put(ox + mid, ny + 1, col); put(ox + mid, ny + 2, yel); put(ox + mid + 1, ny + 2, yel); put(ox + mid, ny + 3, yel); put(ox + mid + 1, ny + 3, Art.Extra('o'));
                break;
        }
    }
}
