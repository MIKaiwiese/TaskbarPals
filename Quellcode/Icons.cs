using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// Pixel-Icons fuer Menue und Leisten-Knoepfe. Hoechstens 11 x 11 Pixel, die Umrandung kommt dazu.
static class Icons
{
    static readonly Dictionary<string, string> Arts = new Dictionary<string, string>
    {
        { "paw",     "...pp.pp.../...pp.pp.../pp.pp.pp.pp/pp.......pp/pp.ppppp.pp/..ppppppp../.ppppppppp./.ppppppppp./.pppp.pppp./..pp...pp.." },
        { "plus",    "....ggg..../....ggg..../....ggg..../....ggg..../ggggggggggg/ggggggggggg/ggggggggggg/....ggg..../....ggg..../....ggg..../....ggg...." },
        { "dice",    ".wwwwwwwww./wwwwwwwwwww/wwrwwwwwrww/wwwwwwwwwww/wwwwwwwwwww/wwwwwrwwwww/wwwwwwwwwww/wwwwwwwwwww/wwrwwwwwrww/wwwwwwwwwww/.mmmmmmmmm." },
        { "dice5",   ".yyyyyyyyy./yyyyyyyyyyy/yykyyyyykyy/yyyyyyyyyyy/yyyyyyyyyyy/yyyyykyyyyy/yyyyyyyyyyy/yyyyyyyyyyy/yykyyyyykyy/yyyyyyyyyyy/.ooooooooo." },
        { "bowl",    "....nn.nn../..nnnnnnnn./.nnonnnonnn/.nnnnnonnnn/rrrrrrrrrrr/rrrrrrrrrrr/.rrwwwwwrr./.rrrrrrrrr./..rrrrrrr.." },
        { "ball",    "...rrrrr.../.rrrrrrrww./.rrrrrrwww./rrrrrrwwwww/rrrrrwwwwbb/rrrrwwwwbbb/rrwwwwwbbbb/wwwwwwbbbbb/.wwwwbbbbb./.wwbbbbbbb./...bbbbb..." },
        { "sword",   ".........ww/........wwm/.......wwm./......wwm../.....wwm.../y...wwm..../yy.wwm...../.yywm....../..yyy....../.nnyyy...../nnn..yy...." },
        { "book",    "vvvvvvvvvv./vpvvvvvvvvv/vpvvyyyvvvv/vpvvyyyvvvv/vpvvvvvvvvv/vpvvvvvvvvv/vpvvvvvvvvv/vpvvvvvvvvv/vwwwwwwwwww/vwwwwwwwwww/.vvvvvvvvvv" },
        { "drop",    "...rrwrr.../.rrwwwwwrr./rrrwwwwwrrr/rrrwwwwwrrr/m..m...m..m/.m..m.m..m./..ooooooo../..onnynno../..oyyyyyo../..onnynno../..ooooooo.." },
        { "bomb",    "........yr./.......n.y./......n..../....mmm..../...mmmmm.../..mmwmmmm../..mwmmmmm../..mmmmmmm../..mmmmmmm../...mmmmm.../....mmm...." },
        { "plane",   "rr........./rrr..cc..../wwwwwwwwww./wrrrrrrrrww/.wwmmmmwww./...mmmm..../....mmm...." },
        { "snow",    ".....c...../..c..c..c../...c.c.c.../....ccc..../.c.c.w.c.c./ccccwwwcccc/.c.c.w.c.c./....ccc..../...c.c.c.../..c..c..c../.....c....." },
        { "tree",    "...ggggg.../..ggggggg../.ggrggggrg./.ggggggggg./ggggrgggggg/ggggggggrgg/.ggrgggggg./...ggngg.../....nnn..../....nnn..../...nnnnn..." },
        { "gear",    "....mmm..../.mm.mmm.mm./.mmmmmmmmm./..mmmmmmm../mmmm...mmmm/mmmm...mmmm/mmmm...mmmm/..mmmmmmm../.mmmmmmmmm./.mm.mmm.mm./....mmm...." },
        { "eye",     "...wwwww.../.wwwwwwwww./wwwwbbbwwww/wwwbbkbbwww/wwwbkkkbwww/wwwbbkbbwww/wwwwbbbwwww/.wwwwwwwww./...wwwww..." },
        { "exit",    "rrrrrrrrrrr/rrrrrrrrrrr/rrwrrrrrwrr/rrrwrrrwrrr/rrrrwrwrrrr/rrrrrwrrrrr/rrrrwrwrrrr/rrrwrrrwrrr/rrwrrrrrwrr/rrrrrrrrrrr/rrrrrrrrrrr" },
        { "house",   ".....r...../....rrr..../...rrrrr.../..rrrrrrr../.rrrrrrrrr./rrrrrrrrrrr/.wwwwwwwww./.wbbwwnnww./.wbbwwnnww./.wwwwwnnww./.wwwwwnnww." },
        { "heart",   ".rrr...rrr./rrrrr.rrrrr/rrwwrrrrrrr/rrwrrrrrrrr/rrrrrrrrrrr/.rrrrrrrrr./..rrrrrrr../...rrrrr.../....rrr..../.....r....." },
        { "candy",   "pp.......pp/ppp.ppp.ppp/.ppprrrppp./..prrwwrp../..rrwwrrr../..rwwrrrr../..prrrrrp../.ppprrrppp./ppp.ppp.ppp/pp.......pp" },
        { "moon",    "...yyyy..../..yyy....../.yyy......./yyyy......./yyyy......./yyyy......./yyyyy....../.yyyyy...y./..yyyyyyyy./....yyyyy.." },
        { "sun",     ".....y...../.y...y...y./..y.....y../....yyy..../...yyyyy.../yy.yyyyy.yy/...yyyyy.../....yyy..../..y.....y../.y...y...y./.....y....." },
        { "grave",   "...mmmmm.../..mmmmmmm../.mmmmkmmmm./.mmmkkkmmm./.mmmmkmmmm./.mmmmkmmmm./.mmmmmmmmm./.mmmmmmmmm./.mmmmmmmmm./ggggggggggg" },
        { "crown",   "y....y....y/yy..yyy..yy/yyy.yyy.yyy/yyyyyyyyyyy/yyyyyyyyyyy/yyryybyyryy/yyyyyyyyyyy/ooooooooooo" },
        { "bolt",    ".....yyyyy./....yyyyy../...yyyyy.../..yyyyy..../.yyyyyyyy../....yyyyy../....yyyy.../...yyy...../..yyy....../..yy......./.y........." },
        { "brush",   ".........nn/........nnn/.......nnn./......nnn../.....mmn.../....mmm..../..rrrm...../.rrrrr...../.rrrrr...../rrrrr....../rrr........" },
        { "dots",    ".rr..yy..../rrrryyyy.../rrrryyyy.../.rr..yy..../.........../.bb..gg..vv/bbbbgggvvvv/bbbbgggvvvv/.bb..gg..vv" },
        { "pencil",  "........rr./.......rrrr/......mmrrr/.....yymmr./....yyyym../...yyyyy.../..yyyyy..../.nyyyy...../nnnyy....../knnn......./kkn........" },
        { "trash",   "....mmm..../.mmmmmmmmm./.........../.wwwwwwwww./.wmwwmwwmw./.wmwwmwwmw./.wmwwmwwmw./.wmwwmwwmw./.wmwwmwwmw./..wwwwwww.." },
        { "sound",   "....w......./...ww...c../..www.c..c./wwwww..c..c/wwwww..c..c/wwwww..c..c/..www.c..c./...ww...c../....w......" },
        { "size",    "yyyy......./yyy......../yyyy......./y..yy....../....yy...../.....yy..../......yy..y/.......yyyy/........yyy/.......yyyy" },
        { "update",  "....bbb..../....bbb..../....bbb..../....bbb..../.bbbbbbbbb./..bbbbbbb../...bbbbb.../....bbb..../.....b...../wwwwwwwwwww/wwwwwwwwwww" },
        { "bars",    "wwwwwwwwwww/wwwwwwwwwww/.........../.........../wwwwwwwwwww/wwwwwwwwwww/.........../.........../wwwwwwwwwww/wwwwwwwwwww" },
        { "on",      ".ggggggggg./gggggggwwgg/ggggggwwwwg/ggggggwwwwg/gggggggwwgg/.ggggggggg." },
        { "off",     ".mmmmmmmmm./mmkkmmmmmmm/mkkkkmmmmmm/mkkkkmmmmmm/mmkkmmmmmmm/.mmmmmmmmm." },
        { "picked",  "..ggggg../.ggggggg./gggwwwggg/ggwwwwwgg/ggwwwwwgg/ggwwwwwgg/gggwwwggg/.ggggggg./..ggggg.." },
        { "free",    "..mmmmm../.mm...mm./mm.....mm/m.......m/m.......m/m.......m/mm.....mm/.mm...mm./..mmmmm.." },
        { "clock",   "...mmmmm.../.mmwwkwwmm./.mwwwkwwwm./mwwwwkwwwwm/mwwwwkwwwwm/mwwwwkkkwwm/mwwwwwwwwwm/mwwwwwwwwwm/.mwwwwwwwm./.mmwwwwwmm./...mmmmm..." },
        { "egg",     "....www..../...wwwww.../..wwwwpww../..wpwwwww../.wwwwwwwww./.wwwwpwwww./.wpwwwwwpw./.wwwwwwwww./..wwwpwww../...wwwww..." },
        { "skull",   "..wwwwwww../.wwwwwwwww./.wwwwwwwww./.wkkwwwkkw./.wkkwwwkkw./.wwwwkwwww./..wwwwwww../..wkwkwkw../..wwwwwww.." },
        { "rain",    "....www..../..wwwwwww../.wwwwwwwww./wwwwwwwwwww/.mmmmmmmmm./.........../.b...b...b./b...b...b../.........../..b...b...b/.b...b...b." },
        { "cloud",   "....www..../..wwwwwww../.wwwwwwwww./wwwwwwwwwww/wwwwwwwwwww/.mmmmmmmmm." },
        { "flower",  "....ppp..../....ppp..../.pppyyyppp./.pppyyyppp./....ppp..../....ppp..../.....g..g../..g..g.gg../..gg.gg..../....gg...../.....g....." },
        { "leaf",    ".......ooo./.....ooooo./...oooroo../..oooroooo./.ooorooooo./.oorooooo../.oroooooo../.rooooo..../rr........./r.........." },
        { "grass",   "..g.....g../g.g..g..g.g/ggg.gg.gggg/ggggggggggg/ggggggggggg/nnnnnnnnnnn/nnnnonnnnnn/nnnnnnnnonn" },
        { "flag",    "nrrrrrr..../nrrrrrrrrr./nrrrrrrrrrr/nrrrrrrrrr./nrrrrrr..../n........../n........../n........../n........../n........../n.........." },
        { "star",    ".....y...../....yyy..../....yyy..../yyyyyyyyyyy/.yyyyyyyyy./..yyyyyyy../..yyyyyyy../.yyyy.yyyy./.yyy...yyy./yy.......yy" },
        { "window",  "bbbbb.bbbbb/bbbbb.bbbbb/bbbbb.bbbbb/bbbbb.bbbbb/bbbbb.bbbbb/.........../bbbbb.bbbbb/bbbbb.bbbbb/bbbbb.bbbbb/bbbbb.bbbbb/bbbbb.bbbbb" },
        { "path",    "...mm....../..mmmm...../..mmmm...../...mm...mm./.......mmmm/.......mmmm/..mm....mm./.mmmm....../.mmmm....../..mm......." },
        { "gem",     "..ccccccc../.cwwccccbb./cwwccccccbb/ccccccccbbb/.cccccccbb./..cccccbb../...cccbb.../....cbb..../.....b....." },
        { "info",    "...bbbbb.../.bbbbwbbbb./.bbbbbbbbb./bbbbwwbbbbb/bbbbbwbbbbb/bbbbbwbbbbb/bbbbbwbbbbb/bbbbwwwbbbb/.bbbbbbbbb./...bbbbb..." },
    };
    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
    public static IEnumerable<string> Names { get { return Arts.Keys; } }

    public static Bitmap Get(string name)
    {
        Bitmap b;
        if (!cache.TryGetValue(name, out b)) cache[name] = b = Draw(Arts[name].Split('/'), 13, 13, 2);
        return b;
    }

    // Mittig auf eine w x h grosse Flaeche, mit Umrandung
    public static Bitmap Draw(string[] art, int w, int h, int scale, bool flip = false, Func<char, Color> color = null)
    {
        return Art.ToBitmap(Cells(art, w, h, flip, color), scale, 0);
    }
    public static Color[,] Cells(string[] art, int w, int h, bool flip = false, Func<char, Color> color = null)
    {
        var g = new Color[w, h]; int wide = 0; foreach (var l in art) wide = Math.Max(wide, l.Length);
        int ox = (w - wide) / 2, oy = (h - art.Length) / 2;
        for (int y = 0; y < art.Length; y++)
            for (int x = 0; x < art[y].Length; x++)
            {
                int px = flip ? w - 1 - ox - x : ox + x, py = oy + y;
                if (art[y][x] == '.' || px < 0 || py < 0 || px >= w || py >= h) continue;
                g[px, py] = color == null ? Art.Extra(art[y][x]) : color(art[y][x]);
            }
        Art.Outline(g);
        return g;
    }
}

// Dunkles Menue im selben Look wie das Kampffenster, Icons bleiben beim Vergroessern pixelscharf
class MenuLook : ToolStripProfessionalRenderer
{
    static readonly Color Back = Color.FromArgb(34, 28, 44), Hover = Color.FromArgb(84, 66, 120), Edge = Color.FromArgb(120, 100, 150), Fore = Color.FromArgb(244, 240, 250), Dim = Color.FromArgb(158, 148, 174);
    public const string Head = "head", Danger = "danger", Good = "good";      // Tag eines Eintrags: besondere Farbe

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(Back)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { using (var p = new Pen(Edge)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using (var p = new Pen(Color.FromArgb(74, 62, 94))) e.Graphics.DrawLine(p, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
    }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected && !e.Item.Pressed || !e.Item.Enabled) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Tile.Round(new Rectangle(3, 1, e.Item.Width - 7, e.Item.Height - 3), 5)) using (var b = new SolidBrush(Hover)) e.Graphics.FillPath(b, path);
        e.Graphics.SmoothingMode = SmoothingMode.Default;
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        string tag = e.Item.Tag as string;
        var c = tag == Head ? Color.FromArgb(255, 214, 90) : !e.Item.Enabled ? Dim : tag == Danger ? Color.FromArgb(255, 130, 130) : tag == Good ? Color.FromArgb(130, 230, 140) : Fore;
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, c, e.TextFormat);
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = e.Item != null && !e.Item.Enabled ? Dim : Fore; base.OnRenderArrow(e); }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle; r.Inflate(1, 1);
        using (var b = new SolidBrush(Color.FromArgb(60, 120, 80))) e.Graphics.FillRectangle(b, r);
    }
    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        if (e.Image == null) return;
        var g = e.Graphics; var old = g.InterpolationMode; var half = g.PixelOffsetMode;
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
        using (var a = new ImageAttributes())
        {
            if (!e.Item.Enabled && !(e.Item.Tag is string)) a.SetColorMatrix(new ColorMatrix { Matrix33 = .4f });
            g.DrawImage(e.Image, e.ImageRectangle, 0, 0, e.Image.Width, e.Image.Height, GraphicsUnit.Pixel, a);
        }
        g.InterpolationMode = old; g.PixelOffsetMode = half;
    }
}

// Knoepfe direkt in der Taskleiste: Menue und Zufallstier. Sie sitzen am linken oder rechten Rand der freien Flaeche;
// Taskbar.Free ist um ihren Platz kleiner, damit Haus, Wegweiser und Abenteuer daneben anfangen.
static class BarButtons
{
    public static int Side;                    // 0 links, 1 rechts, 2 aus
    public static bool Dice = true;
    public static Action<Rectangle> Menu = r => { }; public static Action Roll = () => { }, Pressed = () => { }, Update = () => { };
    class Knob { public Overlay Win; public bool Hot; public Rectangle Box; public string Icon; }
    static Knob menu, dice, update; static ToolTip tip;

    static int Size { get { return Math.Max(16, Taskbar.Bounds.Height * 5 / 6); } }
    const int Gap = 4;
    public static int Reserve { get { return Side == 2 ? 0 : (1 + (Dice ? 1 : 0) + (Updater.Ready ? 1 : 0)) * (Size + Gap) + Gap; } }

    static Knob Make(string icon, string text, Action<Knob> click)
    {
        var k = new Knob { Icon = icon, Win = new Overlay { Cursor = Cursors.Hand } };
        k.Win.MouseEnter += (s, e) => k.Hot = true; k.Win.MouseLeave += (s, e) => k.Hot = false;
        k.Win.MouseDown += (s, e) => Pressed();
        k.Win.MouseUp += (s, e) => click(k);
        if (tip == null) tip = new ToolTip { ShowAlways = true };
        tip.SetToolTip(k.Win, text);
        return k;
    }

    public static Bitmap Paint(string icon, int size, bool hot)
    {
        var b = new Bitmap(size, size, PixelFormat.Format32bppPArgb); var pic = Icons.Get(icon);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Tile.Round(new Rectangle(0, 0, size - 1, size - 1), size / 5))
            using (var fill = new SolidBrush(hot ? Color.FromArgb(96, 76, 138) : Color.FromArgb(52, 44, 66)))
            using (var pen = new Pen(Color.FromArgb(hot ? 255 : 150, 170, 145, 210))) { g.FillPath(fill, path); g.DrawPath(pen, path); }
            int unit = Math.Max(1, (size - 4) / 13), w = 13 * unit;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.SmoothingMode = SmoothingMode.None;
            g.DrawImage(pic, new Rectangle((size - w) / 2, (size - w) / 2, w, w));
        }
        return b;
    }

#if SHEET
    static Knob At(int i) { return i == 0 ? menu : i == 1 ? dice : update; }
    public static Overlay WinOf(int i) { return At(i).Win; }
    public static bool Owns(IntPtr h) { return menu.Win.Handle == h || dice.Win.Handle == h || update != null && update.Win.Handle == h; }
    public static Rectangle BoxOf(int i) { return At(i).Box; }
    public static bool UpdateShown { get { return update != null && update.Win.Showing; } }
#endif
    static void Show(Knob k, int index, bool raise)
    {
        int size = Size; var gap = Taskbar.Gap;
        int x = Side == 0 ? gap.Left + Gap + index * (size + Gap) : gap.Right - (index + 1) * (size + Gap);
        k.Box = new Rectangle(x, gap.Top + (gap.Height - size) / 2, size, size);
        bool lit = k.Hot || k == update && (Updater.Busy || DateTime.Now.Second % 4 == 0);      // der Update-Knopf blinkt ab und zu
        k.Win.Draw(k.Icon + size + lit, () => Paint(k.Icon, size, lit), k.Box.X, k.Box.Y);
        k.Win.SetShown(true);
        if (raise) k.Win.Raise();
    }

    public static void Draw(bool show, bool raise)
    {
        show &= Side != 2 && !Taskbar.Gap.IsEmpty;
        if (show && menu == null)
        {
            menu = Make("paw", "TaskbarPals-Menü", k => Menu(k.Box));
            dice = Make("dice", "Zufälliges Tier hinzufügen", k => Roll());
        }
        if (menu == null) return;
        if (show) Show(menu, 0, raise); else menu.Win.SetShown(false);
        if (show && Dice) Show(dice, 1, raise); else dice.Win.SetShown(false);
        if (Updater.Ready && show)
        {
            if (update == null) update = Make("update", "", k => Update());
            string text = "Update auf Version " + Updater.Show(Updater.Latest) + " installieren";
            if (tip.GetToolTip(update.Win) != text) tip.SetToolTip(update.Win, text);
            Show(update, Dice ? 2 : 1, raise);
        }
        else if (update != null) update.Win.SetShown(false);
    }
}
