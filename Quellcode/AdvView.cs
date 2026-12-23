using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

// Zeichnet das Abenteuer als durchlaufende Landschaft auf die freie Flaeche der Taskleiste.
static class AdvView
{
    class Biome { public int Sky, Hill, Top, Base, Light, Mid, Dark; public string[][] Plants; }

    static readonly string[] Cactus = { "...g...", "...l..g", "g..g..g", "g..gggg", "gg.l...", ".ggg...", "...l...", "...g..." };
    static readonly string[] Palm = { "..ggg.ggg..", ".gg.ggg.gg.", "gg..bgb..gg", "g...b.....g", "....bb.....", ".....b.....", ".....bb....", "......b....", "......b...." };
    static readonly string[] Crystal = { "...l...", "..lgl..", "..lgG..", "l.lgG.l", "gllgGlg", "gGlgGgG" };
    static readonly string[] Boulder = { "..ggg..", ".glggG.", "gggggGG", "ggGggGG" };
    static readonly string[] Cone = { "....r....", "...ryr...", "...ggG...", "..gryGG..", "..gryGG..", ".ggrgGGG.", "gggrrGGGG" };
    static readonly string[] DeadTree = { "b...b...b", ".b..b.bb.", "..bbb.b..", "....bb...", "....b....", "....bB...", "....bB..." };
    static readonly string[] Stone = { ".ggg.", "ggGgg", "gGGGg", "ggGgg", "ggGgg" };
    static readonly string[] Cane = { ".wrw.", "r...r", "w...w", "....r", "....w", "....r", "....w" };
    static readonly string[] Lolly = { ".ppp.", "pwppp", "ppwpp", ".ppp.", "..w..", "..w..", "..w.." };
    static readonly string[] Chest = { ".nnnnn.", "nnnnnnn", "yyykyyy", "nnnnnnn", "nnnnnnn" };
    static readonly string[] SignArt = { "wwwwwww..", "wkkkkkww.", "wkkkkkkww", "wkkkkkww.", "wwwwwww..", "...n.....", "...n.....", "...n.....", "...n....." };
    public static readonly string[] Gem = { ".www.", "wgggw", "wgggw", ".wgw.", "..w.." };

    static readonly Biome[] Biomes =
    {
        new Biome { Sky = 0x7EC4F2, Hill = 0x9AD6A0, Top = 0x62B850, Base = 0x3F8A3C, Light = 0x8BD66C, Mid = 0x4FA045, Dark = 0x35773A, Plants = new[] { Scene.Flower, Scene.Flower, Scene.Bush, Scene.Tree } },
        new Biome { Sky = 0x2F5E58, Hill = 0x264B46, Top = 0x3C7A3E, Base = 0x24522C, Light = 0x62A850, Mid = 0x3A7C3C, Dark = 0x265A30, Plants = new[] { Scene.Fir, Scene.Tree, Scene.Fir, Scene.Mushroom } },
        new Biome { Sky = 0xF5C77E, Hill = 0xE2A45C, Top = 0xEBCB82, Base = 0xC99A55, Light = 0x9AC76A, Mid = 0x5FA055, Dark = 0x3F7A44, Plants = new[] { Cactus, Cactus, Boulder } },
        new Biome { Sky = 0xA9CFEA, Hill = 0xDDEBF5, Top = 0xFFFFFF, Base = 0xB9D2E2, Light = 0xFFFFFF, Mid = 0xBBD5E0, Dark = 0x86AAB8, Plants = new[] { Scene.Fir, Scene.Fir, Boulder } },
        new Biome { Sky = 0x6AD0EE, Hill = 0x2F9CCB, Top = 0xF4DF9E, Base = 0xD8B76C, Light = 0x86D468, Mid = 0x4CAF50, Dark = 0x2F8040, Plants = new[] { Palm, Palm, Boulder } },
        new Biome { Sky = 0x241F3A, Hill = 0x352C55, Top = 0x4B4270, Base = 0x2E2848, Light = 0xC8FAFF, Mid = 0x58CFEA, Dark = 0x2C86B4, Plants = new[] { Crystal, Crystal, Scene.Mushroom } },
        new Biome { Sky = 0x4A1E22, Hill = 0x6E2A22, Top = 0x5A4440, Base = 0xD9541E, Light = 0x8A6A62, Mid = 0x5E4742, Dark = 0x3C2C2A, Plants = new[] { Cone, Boulder, DeadTree } },
        new Biome { Sky = 0x2A2444, Hill = 0x3A3160, Top = 0x4C5A48, Base = 0x2E3A30, Light = 0xA8ACB8, Mid = 0x80848E, Dark = 0x555964, Plants = new[] { DeadTree, Stone, DeadTree } },
        new Biome { Sky = 0xFFC9E4, Hill = 0xFFE6A8, Top = 0xFF9ACB, Base = 0x9C5A3C, Light = 0xFFFFFF, Mid = 0xFFB0D8, Dark = 0xE67FB6, Plants = new[] { Cane, Lolly, Lolly } },
    };

    const int Chunk = 64;
    static Overlay win, sign;
    static readonly Dictionary<int, Bitmap> chunks = new Dictionary<int, Bitmap>(); static string chunkKey;
    static readonly Dictionary<string, Bitmap> sprites = new Dictionary<string, Bitmap>();
    static Font font; static int fontFor; static int frameNo;
    public static string Note = "";       // hinter dem Titel, zum Beispiel " (2/3)"
    public static Action Home = () => { }, Away = () => { }, Menu = () => { };

    static Color PlantColor(char ch, Biome b, uint r)
    {
        switch (ch)
        {
            case 'l': return Scene.C(b.Light);
            case 'g': return Scene.C(b.Mid);
            case 'G': return Scene.C(b.Dark);
            case 'b': return Scene.C(0x7A5238);
            case 'B': return Scene.C(0x583824);
            case 'p': return Scene.C(new[] { 0xFF7FB0, 0xFFFFFF, 0x8FA8FF, 0xFF9A4A, 0xB57BFF }[r % 5]);
        }
        return Art.Extra(ch);
    }

    static Bitmap MakeChunk(int seed, int[] lands, int index, int s, int h, int rows)
    {
        var bmp = new Bitmap(Chunk * s, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        int first = index * Chunk;
        using (var g = Graphics.FromImage(bmp))
        {
            var c = new Scene.Canvas { G = g, S = s, H = h, Rows = rows };
            g.Clear(Scene.C(Biomes[Adventure.BiomeAt(seed, first, lands)].Sky));
            int[] near = { Adventure.BiomeAt(seed, first - 20, lands), Adventure.BiomeAt(seed, first + Chunk + 20, lands) };
            bool border = near[0] != near[1];
            for (int x = 0; x < Chunk; x++)
            {
                int col = first + x;
                double hill = 5 + 3 * Math.Sin(col * .045) + 2.2 * Math.Sin(col * .11 + 2);
                for (int y = 0; y < rows; y++)
                {
                    // Uebergang zwischen zwei Landschaften ausgefranst
                    int at = border ? col + (int)(Scene.Hash(col * 131 + y) % 25) - 12 : col;
                    var b = Biomes[Adventure.BiomeAt(seed, at, lands)]; int up = rows - 1 - y;
                    int color = up == 0 ? b.Base : up <= 1 ? b.Top : up == 2 && Scene.Hash(col + 9000) % 3 == 0 ? b.Top : up < 2 + hill ? b.Hill : b.Sky;
                    if (up > 9 && (b.Sky == 0x2A2444 || b.Sky == 0x241F3A) && Scene.Hash(col * 57 + y) % 90 == 0) color = 0xE8E6C8;
                    c.Px(x, y, Scene.C(color));
                }
            }
            for (int cell = first / 17 - 1; cell * 17 < first + Chunk; cell++)
            {
                uint r = Scene.Hash(cell + seed); if (r % 10 > 5) continue;
                var b = Biomes[Adventure.BiomeAt(seed, cell * 17 + 5, lands)]; var art = b.Plants[r / 10 % (uint)b.Plants.Length];
                for (int y = 0; y < art.Length; y++)
                    for (int x = 0; x < art[y].Length; x++)
                    {
                        int px = cell * 17 + (int)(r >> 9 & 3) + x - first;
                        if (art[y][x] != '.' && px >= 0 && px < Chunk) c.Px(px, rows - 2 - art.Length + y, PlantColor(art[y][x], b, r / 100));
                    }
            }
        }
        return bmp;
    }

    static Bitmap Sprite(Species k, int s, int h, int dir, int frame, bool moving, bool lying, bool shut, char emote, string[] gear, bool air = false, int lift = 0)
    {
        string key = string.Join(",", k.Id, s, h, dir, frame, moving, lying, shut, emote, air, lift, gear == null ? "" : string.Join("|", gear)); Bitmap b;
        if (sprites.TryGetValue(key, out b)) return b;
        if (sprites.Count > 600) { foreach (var x in sprites.Values) x.Dispose(); sprites.Clear(); }
        return sprites[key] = Art.ToBitmap(Art.Pet(k, h / s, dir, frame, moving, lying, shut, false, Math.Max(0, Math.Min(lift, h / s - 14)), emote, air, gear), s, h);
    }

    static void Text(Graphics g, string t, float x, float y, Color c)
    {
        using (var shade = new SolidBrush(Color.FromArgb(20, 16, 28))) using (var b = new SolidBrush(c))
        {
            g.DrawString(t, font, shade, x + 1, y + 1); g.DrawString(t, font, shade, x - 1, y + 1); g.DrawString(t, font, shade, x + 1, y - 1); g.DrawString(t, font, shade, x - 1, y - 1);
            g.DrawString(t, font, b, x, y);
        }
    }

    static void Bar(Graphics g, int x, int y, int w, int h, double f, Color c)
    {
        g.FillRectangle(Brushes.Black, x - 1, y - 1, w + 2, h + 2);
        using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, (int)(w * Math.Max(0, Math.Min(1, f))), h);
    }

    static void StampArt(Graphics g, string[] art, int x, int bottom, int s, int tint)
    {
        for (int r = 0; r < art.Length; r++)
            for (int q = 0; q < art[r].Length; q++)
            {
                char ch = art[r][q]; if (ch == '.') continue;
                using (var b = new SolidBrush(tint != 0 && ch == 'g' ? Scene.C(tint) : Art.Extra(ch))) g.FillRectangle(b, x + q * s, bottom - (art.Length - r) * s, s, s);
            }
    }

    static int Lead(int w, int s) { return Math.Max(100 * s, (int)(w * .42)); }
    public static int HeroScreenX(int s) { var f = Taskbar.Free; return f.Left + Lead(f.Width, s); }

    static Bitmap Render(Adventure a, Rectangle free, int s)
    {
        int h = free.Height, rows = h / s, w = free.Width, lead = Lead(w, s);
        string ck = a.Quest.Id + a.Seed + "," + s + "," + h;
        if (ck != chunkKey) { foreach (var b in chunks.Values) b.Dispose(); chunks.Clear(); chunkKey = ck; }
        var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        int left = (int)Math.Floor(a.X * s) - lead;                        // Weltposition des linken Rands in Pixeln
        int cw = Chunk * s, from = (int)Math.Floor(left / (double)cw), to = (left + w) / cw;
        foreach (int old in chunks.Keys.Where(k => k < from - 1 || k > to + 1).ToList()) { chunks[old].Dispose(); chunks.Remove(old); }
        using (var g = Graphics.FromImage(bmp))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            for (int i = from; i <= to; i++)
            {
                Bitmap c; if (!chunks.TryGetValue(i, out c)) chunks[i] = c = MakeChunk(a.Seed, a.Quest.Lands, i, s, h, rows);
                g.DrawImage(c, i * cw - left, 0, cw, h);
            }
            foreach (var e in a.Road)
            {
                int ex = (int)(e.X * s) - left; if (ex < -60 * s || ex > w + 40 * s) continue;
                if (e.Kind == 'o' && !e.Over) StampArt(g, e.Food.Art, ex - 12 * s, h - s, s, 0);
                if (e.Kind == 'i') { if (!e.Over) StampArt(g, Chest, ex - 12 * s, h - s, s, 0); else if (a.Now == e) StampArt(g, Gem, ex - 11 * s, h - 3 * s, s, ItemDef.Colors[e.Rare]); }
                for (int i = 0; i < e.Who.Count; i++)
                {
                    var f = e.Who[i]; bool foe = e.Kind != 'f', down = foe && f.Hp <= 0;
                    if (down && f.HitT < -1) continue;
                    int fs = f.Boss && h / (s + 1) >= 14 ? s + 1 : s;
                    int x = ex + i * 20 * s - (f.LungeT > 0 ? (int)(Math.Sin(f.LungeT / .3 * Math.PI) * 7) * s : 0) + (f.HitT > 0 ? s : 0);
                    char em = e.Kind == 'f' ? (e.Met ? 'h' : ' ') : f.St.Stun > 0 ? 'z' : a.Now == e || down ? ' ' : '!';
                    bool fly = !down && f.Kind != null && f.Kind.Fly == 2;
                    g.DrawImage(Sprite(f.Look, fs, h, -1, (int)(a.T * (fly ? 8 : 2)) % 4, false, down, down || f.HitT > .1, em, GearDef.Holding(f.Gear, f.Wield, f.WieldT), fly, fly ? 3 : 0), x - Art.W * fs / 2, 0, Art.W * fs, h);
                    if (foe && !down && a.Now == e) Bar(g, x - 7 * s, 2, 14 * s, Math.Max(2, s), f.Hp / f.Max, Color.FromArgb(232, 70, 70));
                }
            }
            for (int i = a.Party.Count - 1; i >= 0; i--)
            {
                var p = a.Party[i]; bool walk = a.Now == null && a.Camp <= 0, down = p.Hp <= 0 || a.Camp > 0;
                int x = (int)(a.HeroX(i) * s) - left + (p.LungeT > 0 ? (int)(Math.Sin(p.LungeT / .3 * Math.PI) * 7) * s : 0) - (p.HitT > 0 ? s : 0);
                char em = a.Camp > 0 ? 'z' : p.St.Stun > 0 ? 'z' : p.Emote;
                bool fly = !down && (p.Kind.Fly == 2 || p.Kind.Fly == 1 && walk);
                int frame = (int)((a.T + i * .13) * (fly ? 9 : walk ? 7 : 2)) % 4;
                g.DrawImage(Sprite(p.Look, s, h, 1, frame, walk, down, down || p.HitT > .1, em, GearDef.Holding(p.Shown, p.Wield, p.WieldT), fly, fly ? 3 : 0), x - Art.W * s / 2, 0, Art.W * s, h);
                double hp = p.Hp / Adventure.MaxHp(p);
                Bar(g, x - 7 * s, 2, 14 * s, Math.Max(2, s), hp, hp > .5 ? Color.FromArgb(96, 210, 96) : hp > .25 ? Color.Gold : Color.OrangeRed);
                if (a.Waiting == p && (int)(a.T * 3) % 2 == 0)      // wer gerade am Zug ist
                    using (var b = new SolidBrush(Color.Gold)) g.FillPolygon(b, new[] { new Point(x - 9 * s - 3 * s, 1), new Point(x - 9 * s, 1 + Math.Max(2, s)), new Point(x - 9 * s - 3 * s, 1 + 2 * Math.Max(2, s)) });
            }
            foreach (var f in a.Fx) Text(g, f.Text, (float)(f.X * s) - left - f.Text.Length * font.Size * .28f, (float)(h * .42 - f.Age * h * .24), f.Color);

            // Anzeige links: Auftrag, Fortschritt, Landschaft
            string place = Adventure.BiomeNames[Adventure.BiomeAt(a.Seed, a.X, a.Quest.Lands)];
            Text(g, a.Quest.Title + Note, 6, 1, Color.White);
            if (a.Quest.Minutes > 0) Bar(g, 9, h / 2 - 1, 130, 4, a.Progress, Color.Gold); else Text(g, (int)(a.X / 10) + " m", 6, h * .33f, Color.Gold);
            Text(g, place, 6, h - font.Height - 2, Color.Gainsboro);
            if (w > 1100 && a.LastSay != null)
            {
                string last = a.LastSay;
                Text(g, last, w - g.MeasureString(last, font).Width - 6, 1, Color.White);
            }
        }
        return bmp;
    }

    public static void Draw(Adventure a, int s, bool raise)
    {
        var free = Taskbar.Free;
        if (win == null)
        {
            win = new Overlay();
            win.MouseUp += (x, e) => { if (e.Button == MouseButtons.Right) Menu(); else if (e.Button == MouseButtons.Left) Home(); };
        }
        if (font == null || fontFor != free.Height)
        {
            if (font != null) font.Dispose();
            font = new Font("Segoe UI", Math.Max(9, free.Height * .25f), FontStyle.Bold, GraphicsUnit.Pixel); fontFor = free.Height;
        }
        if (++frameNo % 2 == 0) win.Draw("f" + frameNo, () => Render(a, free, s), free.Left, free.Top);     // rund 15 Bilder pro Sekunde
        win.SetShown(true);
        if (raise) win.Raise();
    }
    public static void Hide() { if (win != null) win.SetShown(false); }

    // Wegweiser auf der Wiese: Klick wechselt zum Abenteuer. alert: ein Kampf wartet auf den Spieler, das Schild blinkt
    public static void DrawSign(int s, bool raise, bool alert)
    {
        bool blink = alert && DateTime.Now.Millisecond < 500;
        var free = Taskbar.Free; if (free.IsEmpty) { HideSign(); return; }
        if (sign == null)
        {
            sign = new Overlay { Cursor = Cursors.Hand };
            sign.MouseUp += (x, e) => { if (e.Button == MouseButtons.Right) Menu(); else Away(); };
        }
        sign.Draw("s" + s + blink, () =>
        {
            var b = new Bitmap(9 * s, 9 * s, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b)) StampArt(g, blink ? SignArt.Select(l => l.Replace('k', 'r')).ToArray() : SignArt, 0, 9 * s, s, 0);
            return b;
        }, free.Right - 28 * s, free.Bottom - 10 * s);
        sign.SetShown(true);
        if (raise) sign.Raise();
    }
    public static void HideSign() { if (sign != null) sign.SetShown(false); }

    public static Bitmap Icon(string[] art, int tint)
    {
        var b = new Bitmap(26, 26, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b)) StampArt(g, art, 3, 23, 4, tint);
        return b;
    }
}
