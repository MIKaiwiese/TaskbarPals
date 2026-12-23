using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

// Ein Flugzeug zieht ueber die Taskleiste und wirft eine Kiste am Fallschirm ab.
// Das naechste Tier laeuft hin und packt sie aus, ein Klick auf die Kiste geht auch.
// Auf Wunsch wirft es auch Bomben: Die Tiere laufen weg. Wer es im Abenteuer gelernt hat, versucht sie zu entschaerfen, ein Klick geht immer.
class Crate
{
    public char Kind;                          // f Futter, s Schatz, g Ausruestung, w Waffe, b Spielzeug, x Erfahrung, p Tier, ! Bombe, " nur eine Sprechblase
    public BombDef Def = BombDef.All[0]; public double Work; public bool Tried;      // Bombe: Art, so lange wird schon entschaerft, missglueckt
    public const double WorkTime = 1.3;
    public double X, H, Age, Landed; public bool Opened; public Pet Finder; public string Text;
    public bool Boom; public bool Bomb { get { return Kind == '!'; } }
    public const double Flash = .6;                                               // Dauer des Knalls
    public readonly Overlay Win = new Overlay();

    static readonly string[] Box = { "ooooooooo", "onnnTnnno", "onnnTnnno", "oTTTTTTTo", "onnnTnnno", "onnnTnnno", "ooooooooo" };
    static readonly string[] Falling = { "....rrrwrrr....", "..rrrwwwwwrrr..", ".rrrrwwwwwrrrr.", "rrrrrwwwwwrrrrr", "m...m.....m...m", ".m..m.....m..m.", "..m..m...m..m..", "...ooooooooo...", "...onnnTnnno...", "...onnnTnnno...", "...oTTTTTTTo...", "...onnnTnnno...", "...onnnTnnno...", "...ooooooooo..." };
    static readonly string[] PlaneArt = { "rr.....................", "rrr.......cccc.........", "rrrr....wwccccww.......", "wwwwwwwwwwwwwwwwwwwww..", "wwrrrrrrrrrrrrrrrrrwwy.", ".wwwwwwmmmmmmmwwwwwww..", "...wwwwmmmmmmmwwwww....", "........mmmmm.........." };
    public const int PlaneW = 25, PlaneH = 11, ChuteW = 17, ChuteH = 16, BoxW = 11, BoxH = 9;

    public static Bitmap Draw(char kind, bool down, int s)
    {
        var band = Scene.C(kind == 'f' ? 0xE8505C : kind == 's' ? 0xFFD23F : kind == 'g' ? 0x4C9BFF : kind == 'w' ? 0x3A3A46 : kind == 'b' ? 0x5CC86E : kind == 'x' ? 0xB266FF : 0xFF8CBE);
        return Icons.Draw(down ? Box : Falling, down ? BoxW : ChuteW, down ? BoxH : ChuteH, s, false, c => c == 'T' ? band : Art.Extra(c));
    }
    static readonly string[] BombDown = { ".......yr", "......n.y", ".....n...", "...kkk...", "..kkkkk..", ".kkwkkkk.", ".kwkkkkk.", ".kkkkkkk.", ".kkkkkkk.", "..kkkkk..", "...kkk..." };
    static readonly string[] BombFall = { ".rr...rr.", ".rrr.rrr.", "..rrkrr..", "...kkk...", "..kkkkk..", ".kkwkkkk.", ".kwkkkkk.", ".kkkkkkk.", ".kkkkkkk.", "..kkkkk..", "...kkk..." };
    static readonly string[] SticksDown = { "....y....", "...n.....", "....n....", ".kk.kk.kk", ".kk.kk.kk", ".kk.kk.kk", "mmmmmmmmm", ".kk.kk.kk", ".kk.kk.kk", ".kk.kk.kk", ".kk.kk.kk" };
    static readonly string[] SticksFall = { ".rr...rr.", ".rrr.rrr.", "..rrnrr..", ".kk.kk.kk", ".kk.kk.kk", ".kk.kk.kk", "mmmmmmmmm", ".kk.kk.kk", ".kk.kk.kk", ".kk.kk.kk", ".kk.kk.kk" };
    public const int BombW = 11, BombH = 13, BoomW = 33, BoomH = 21;
    public static Bitmap DrawBomb(BombDef d, bool down, bool blink, int s)
    {
        bool sticks = d.Id == "dynamite"; var body = blink ? sticks ? Color.FromArgb(255, 190, 90) : Color.FromArgb(232, 60, 60) : Scene.C(d.Body);
        return Icons.Draw(sticks ? down ? SticksDown : SticksFall : down ? BombDown : BombFall, BombW, BombH, s, false, c => c == 'k' ? body : Art.Extra(c));
    }
    // Knall in sechs Bildern: heller Ball, der groesser wird und zu Rauch zerfaellt
    static readonly int[][] Heat = { new[] { 0xFFFFFF, 0xFFDC50, 0xFA8C28, 0xD6422C, 0x76707A }, new[] { 0xFFFFFF, 0xDDF7FF, 0x9ADFF8, 0x58B4E4, 0x9CC4DC }, new[] { 0xE4EE9A, 0xBCD04C, 0x94AE34, 0x6E8A2C, 0x5A6A3A } };
    static readonly int[] Party = { 0xF04458, 0xFFD23C, 0x468CF0, 0x5CC86E, 0xFF8CBE, 0x9654D6 };
    public static Bitmap DrawBoom(BombDef def, int frame, int s)
    {
        var heat = Heat[def.Fx == 'i' ? 1 : def.Fx == 'g' ? 2 : 0]; bool party = def.Fx == 'k';
        var g = new Color[BoomW, BoomH]; double r = 5 + frame * 2.2;
        for (int y = 0; y < BoomH; y++)
            for (int x = 0; x < BoomW; x++)
            {
                double dx = x - BoomW / 2, dy = (BoomH - 1 - y) * .85, d = Math.Sqrt(dx * dx + dy * dy) + (x * 7 + y * 13 + x * y * 3) % 5 * .7;
                if (d > r || frame > 3 && (x * 5 + y * 11 + x * y) % 7 < (frame - 3) * 2) continue;
                double k = d / r + frame * .13;
                if (party) { if ((x * 7 + y * 5 + x * y) % 5 < 2) g[x, y] = Scene.C(Party[(x * 3 + y * 7 + x * y) % 6]); continue; }
                g[x, y] = Scene.C(heat[k < .4 ? 0 : k < .75 ? 1 : k < 1.05 ? 2 : k < 1.3 ? 3 : 4]);
            }
        return Art.ToBitmap(g, s, 0);
    }
    public static Bitmap Plane(int s, int dir, int frame)
    {
        var art = (string[])PlaneArt.Clone();      // Propeller dreht sich
        foreach (int r in frame == 0 ? new[] { 2, 3, 5, 6 } : new[] { 3, 5 }) art[r] = art[r].Substring(0, 22) + "m";
        return Icons.Draw(art, PlaneW, PlaneH, s, dir < 0);
    }
    public static Bitmap Note(string text, int px)
    {
        using (var f = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            var size = TextRenderer.MeasureText(text, f, new Size(4000, 100), TextFormatFlags.NoPrefix);
            var b = new Bitmap(size.Width + px, size.Height + px / 2, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var path = Tile.Round(new Rectangle(0, 0, b.Width - 1, b.Height - 1), px / 2))
                using (var fill = new SolidBrush(Color.FromArgb(235, 34, 28, 44))) using (var pen = new Pen(Color.FromArgb(150, 125, 190)))
                { g.FillPath(fill, path); g.DrawPath(pen, path); }
                using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(text, f, Brushes.White, new RectangleF(0, 0, b.Width, b.Height), mid);
            }
            return b;
        }
    }
}

partial class App
{
    readonly List<Crate> crates = new List<Crate>();
    int dropMinutes = 30; double dropIn = 60, callIn;        // Abstand (0 = aus), Sekunden bis zum naechsten, Sperre fuer "Jetzt rufen"
    Overlay plane; double planeX, dropX; int planeDir; bool loaded;
    const int MaxCrates = 3;
    int dropLoad;                              // Ladung: 0 Kisten, 1 Bomben, 2 zufaellig, 3 nur Waffenkisten

    // Flughoehe der Unterkante ueber dem unteren Rand der Leiste. Liegt die Leiste oben, bleibt alles darin.
    static double Altitude(int s)
    {
        var screen = Screen.FromRectangle(Taskbar.Bounds).Bounds; int inside = Taskbar.Bounds.Height - Crate.PlaneH * s;
        return Taskbar.Bounds.Top > screen.Top + screen.Height / 2 ? Taskbar.Bounds.Height + 60 * s : Math.Max(0, inside);
    }

    void StepAirdrop(double dt, int s, bool home)
    {
        callIn -= dt;
        if (dropMinutes > 0 && !Cryo.On) dropIn -= dt;
        if (dropMinutes > 0 && dropIn <= 0 && home && !Cryo.On && plane == null && crates.Count(c => !c.Opened) < MaxCrates) Launch(s);
        if (plane != null)
        {
            planeX += planeDir * 120 * s * dt;
            if (loaded && (planeX - dropX) * planeDir >= 0)
            {
                loaded = false; var c = new Crate { X = dropX, H = Math.Max(0, Altitude(s) - Crate.ChuteH * s), Kind = dropLoad == 1 || dropLoad == 2 && rnd.Next(2) == 0 ? '!' : dropLoad == 3 ? 'w' : RollKind() };
                if (c.Bomb) c.Def = Pick(BombDef.All.Where(b => BombDef.Picked.Contains(b.Id)));
                c.Win.Cursor = Cursors.Hand; c.Win.MouseUp += (o, e) => { if (c.Landed > 0) Open(c, null); };
                c.Win.ClickThrough(true); crates.Add(c); Sounds.Play("drop");
            }
            var screen = Screen.FromRectangle(Taskbar.Bounds).Bounds; int half = Crate.PlaneW * s / 2;
            if (planeDir > 0 ? planeX > screen.Right + half : planeX < screen.Left - half) { plane.Dispose(); plane = null; }
        }
        foreach (var c in crates.ToList())
        {
            c.Age += dt;
            if (c.Opened) { if (c.Age > (c.Text == null ? Crate.Flash : 6)) { crates.Remove(c); c.Win.Dispose(); } continue; }
            if (c.Bomb && !Cryo.On) FindSapper(c, s);
            if (c.H > 0) { c.H -= (c.Bomb ? 55 : 30) * s * dt; if (c.H <= 0) { c.H = 0; c.Landed = .01; c.Win.ClickThrough(false); Sounds.Play("door"); } continue; }
            c.Landed += dt;
            c.X = Math.Max(Taskbar.Walk.Left + 6 * s, Math.Min(Taskbar.Walk.Right - 6 * s, c.X));
            if (Cryo.On || c.Landed < 1) continue;
            if (c.Bomb)
            {
                if (c.Work > 0 && (c.Work += dt) >= Crate.WorkTime) Defuse(c, c.Finder, s);
                else if (c.Work <= 0 && c.Landed > c.Def.Fuse) Explode(c, s);
                else if (c.Def.Fx != 'k') Flee(c, s);
                continue;
            }
            if (c.Finder != null && !CanFetch(c.Finder)) c.Finder = null;
            if (c.Finder == null)
            {
                c.Finder = pets.Where(p => CanFetch(p) && !crates.Exists(o => o.Finder == p)).OrderBy(p => (p.Act == Act.Sleep ? 100000 : 0) + Math.Abs(p.X - c.X)).FirstOrDefault();
                if (c.Finder != null) { if (c.Finder.Act == Act.Sleep) c.Finder.Do(Act.Idle, 1); c.Finder.Show('!', 1.5); }
            }
        }
    }

    void Flee(Crate c, int s)
    {
        foreach (var p in pets) if (p.GoingHome == 1 && Math.Abs(p.X - c.X) < (c.Def.Radius + 6) * s) p.GoingHome = 0;      // wer gerade heimgeht, dreht auch um
        foreach (var p in pets.Where(p => CanFetch(p) && c.Finder != p && Math.Abs(p.X - c.X) < (c.Def.Radius + 6) * s))
        {
            if (p.Act == Act.Sleep) p.Do(Act.Idle, 1);
            Go(p, p.X < c.X ? -1 : 1, true); p.Left = .4; p.Show('!', .5);
        }
    }

    // Das faehigste Tier, das es noch rechtzeitig schafft, laeuft schon los, waehrend die Bombe faellt
    void FindSapper(Crate c, int s)
    {
        if (c.Finder != null && !CanFetch(c.Finder)) { c.Finder = null; c.Work = 0; }
        if (c.Finder != null || c.Tried) return;
        double left = c.Def.Fuse - c.Landed + c.H / (55 * s) - .5;
        c.Finder = pets.Where(p => p.Defuse > 0 && !p.Baby && CanFetch(p) && !Busy(p) && Math.Abs(p.X - c.X) / (70 * s) < left).OrderByDescending(p => p.Defuse).ThenBy(p => Math.Abs(p.X - c.X)).FirstOrDefault();
        if (c.Finder == null) return;
        if (c.Finder.Act == Act.Sleep) c.Finder.Do(Act.Idle, 1); c.Finder.Show('!', 1.5);
    }

    void Defuse(Crate c, Pet p, int s)
    {
        if (rnd.Next(100) >= c.Def.Chance(p.Defuse)) { c.Tried = true; c.Finder = null; Explode(c, s, p.Name + " hat den falschen Draht erwischt. BUMM!"); return; }
        Adventure.GainXp(p, 15 + c.Def.Diff); Open(c, p);
    }

    void Explode(Crate c, int s, string text = null)
    {
        c.Win.Dispose(); crates.Remove(c); int n = Blast(c.X, c.Def, null, s);
        Bubble(c.X, text ?? (c.Def.Fx == 'k' ? "Konfetti! " + (n == 0 ? "Schade, niemand war in der Nähe." : "Alle freuen sich.") : c.Def.Title + ": " + (n == 0 ? "Alle in Sicherheit." : n == 1 ? "Ein Tier hat etwas abbekommen." : n + " Tiere haben etwas abbekommen.")));
        Adventure.Note("Airdrop: " + crates[crates.Count - 1].Text); Save();
    }

    bool CanFetch(Pet p) { return p.Alive && p.Side == 0 && p.Ice <= 0 && p.Air <= 0 && p.VY <= 0 && pets.Contains(p) && p.Home == 0 && p.GoingHome == 0 && p.Prey == null && p.Meal == null && !p.Dragging; }

    void Launch(int s)
    {
        dropIn = Math.Max(1, dropMinutes) * 60; callIn = 300;
        var area = Taskbar.Free.IsEmpty ? Taskbar.Walk : Taskbar.Free; double left = Farm.Shown ? Math.Max(area.Left, Farm.Box.Right) : area.Left;
        if (area.Right - left < 40 * s) left = area.Left;
        dropX = left + (area.Right - left) * (.1 + .75 * rnd.NextDouble());
        planeDir = rnd.Next(2) * 2 - 1; loaded = true;
        var screen = Screen.FromRectangle(Taskbar.Bounds).Bounds;
        planeX = planeDir > 0 ? screen.Left - Crate.PlaneW * s / 2 : screen.Right + Crate.PlaneW * s / 2;
        plane = new Overlay(); plane.ClickThrough(true); Sounds.Play("plane");
    }

    void DrawAirdrop(int s, bool home, bool raise)
    {
        int bottom = Taskbar.Bounds.Bottom;
        if (plane != null)
        {
            int f = (int)(watch.Elapsed.TotalSeconds * 14) % 2;
            if (home) plane.Draw("p" + s + "," + planeDir + f, () => Crate.Plane(s, planeDir, f), (int)planeX - Crate.PlaneW * s / 2, bottom - (int)Altitude(s) - Crate.PlaneH * s);
            plane.SetShown(home); if (raise) plane.Raise();
        }
        foreach (var c in crates)
        {
            if (home && c.Boom && c.Age < Crate.Flash)
            {
                int f = (int)(c.Age / Crate.Flash * 6), z = Math.Max(1, (int)Math.Round(s * c.Def.Radius / 36.0));      // so gross, wie sie wirkt
                c.Win.Draw("b" + z + f, () => Crate.DrawBoom(c.Def, f, z), (int)c.X - Crate.BoomW * z / 2, bottom - Crate.BoomH * z);
            }
            else if (c.Opened && c.Text == null) { c.Win.SetShown(false); continue; }
            else if (home && c.Opened)
            {
                int px = Math.Max(13, 7 * s); var screen = Screen.FromRectangle(Taskbar.Bounds).Bounds;
                bool low = Taskbar.Bounds.Top > screen.Top + screen.Height / 2; Bitmap b;
                if (!notes.TryGetValue(c, out b)) notes[c] = b = Crate.Note(c.Text, px);
                c.Win.Draw("note", () => (Bitmap)b.Clone(), Math.Max(screen.Left + 4, Math.Min(screen.Right - b.Width - 4, (int)c.X - b.Width / 2)), low ? Taskbar.Bounds.Top - b.Height - 6 : bottom + 6);
            }
            else if (home && c.Bomb)
            {
                bool down = c.H <= 0, blink = down && c.Landed * (1 + c.Landed) % 1 > .5;      // blinkt immer schneller
                c.Win.Draw("!" + s + down + blink, () => Crate.DrawBomb(c.Def, down, blink, s), (int)c.X - Crate.BombW * s / 2, bottom - Crate.BombH * s - (int)c.H);
            }
            else if (home)
            {
                bool down = c.H <= 0; int w = down ? Crate.BoxW : Crate.ChuteW, h = down ? Crate.BoxH : Crate.ChuteH;
                int sway = down ? 0 : (int)Math.Round(Math.Sin(c.Age * 2.2) * 3 * s);
                c.Win.Draw("c" + s + down, () => Crate.Draw(c.Kind, down, s), (int)c.X - w * s / 2 + sway, bottom - h * s - (int)c.H);
            }
            c.Win.SetShown(home); if (raise) c.Win.Raise();
        }
        foreach (var old in notes.Keys.Where(k => !crates.Contains(k)).ToList()) { notes[old].Dispose(); notes.Remove(old); }
    }
    readonly Dictionary<Crate, Bitmap> notes = new Dictionary<Crate, Bitmap>();

    char RollKind()
    {
        int r = rnd.Next(100);
        return r < 46 ? 'f' : r < 58 ? 's' : r < 68 ? 'g' : r < 83 ? 'w' : r < 91 ? 'b' : r < 96 || !breed || Population >= BreedLimit ? 'x' : 'p';
    }

    void Open(Crate c, Pet p)
    {
        if (c.Opened) return;
        c.Text = Unpack(c, p); c.Opened = true; c.Age = 0; c.Finder = null; c.Win.ClickThrough(true);
        if (p != null) { p.Show('h', 3); p.Do(Act.Happy, 2); }
        Adventure.Note("Airdrop: " + c.Text); Sounds.Play(c.Kind == 'f' ? "eat" : "win"); Save();
    }

    int Rare(int min) { double r = rnd.NextDouble(); return Math.Max(min, r < .02 ? 3 : r < .10 ? 2 : r < .40 ? 1 : 0); }
    T Pick<T>(IEnumerable<T> all) { var l = all.ToList(); return l[rnd.Next(l.Count)]; }

    string Unpack(Crate c, Pet finder)
    {
        var home = Living.ToList();
        switch (c.Kind)
        {
            case '!':
                foreach (var p in home) p.Joy = Math.Min(100, p.Joy + 10);
                if (c.Def.Fx != 'k') Bag.Bombs[c.Def.Id] = Math.Min(99, Bag.Count(Bag.Bombs, c.Def.Id) + 1);
                return (finder != null ? finder.Name + " hat sie entschärft: " : "Entschärft: ") + c.Def.Title + (c.Def.Fx != 'k' ? " kommt ins Lager." : "");
            case 'w':
            {
                int r = Rare(0); var i = Pick(GearDef.All.Where(x => x.Rare == r && x.Slot == 3)); Bag.Gear[i.Id] = Bag.Count(Bag.Gear, i.Id) + 1; bool take = finder != null && finder.Gear[3] == null;
                if (take) finder.Gear[3] = i.Id;        // wer sie findet und noch keine hat, nimmt sie gleich
                return "Waffenkiste: " + i.Title + " (" + i.Effect + ")" + (take ? " für " + finder.Name : "");
            }
            case 's': { int r = Rare(1); var i = Pick(ItemDef.All.Where(x => x.Rare == r)); Bag.Items[i.Id] = Bag.Count(Bag.Items, i.Id) + 1; return "Schatz: " + i.Title + " (" + i.Effect + ")"; }
            case 'g': { int r = Rare(0); var i = Pick(GearDef.All.Where(x => x.Rare == r)); Bag.Gear[i.Id] = Bag.Count(Bag.Gear, i.Id) + 1; return "Ausrüstung: " + i.Title + " (" + i.Effect + ")"; }
            case 'b': foreach (var p in home) p.Joy = Math.Min(100, p.Joy + 40); Throw(); return "Spielzeugkiste! Alle haben Spaß.";
            case 'x': foreach (var p in home) Adventure.GainXp(p, 20 + Adventure.Need(p.Level) * .25); return "Zaubertrank! Erfahrung für alle.";
            case 'p': { var p = NewPet(Pick(Species.All)); p.X = c.X; p.Age = 0; p.Do(Act.Happy, 2); p.Show('h', 3); return "Überraschung! " + p.Name + " (" + p.Kind.Title + "-Baby) zieht ein."; }
        }
        var got = new List<FoodDef>();
        for (int n = 3 + rnd.Next(3); n > 0; n--) { int r = rnd.Next(100) < 3 ? 2 : rnd.Next(100) < 30 ? 1 : 0; got.Add(Pick(FoodDef.All.Where(x => x.Rare == r))); }
        foreach (var f in got) Bag.Foods[f.Id] = Math.Min(99, Bag.Count(Bag.Foods, f.Id) + 1);
        foreach (var p in home) p.Food = Math.Min(100, p.Food + 20);
        return "Futterkiste: " + string.Join(", ", got.GroupBy(f => f).Select(g => g.Count() + "× " + g.Key.Title));
    }
}
