using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Bombenarten. Die aus All kommen per Airdrop, Handgranate und Splitter gibt es nur in Gefechten und als Folge anderer Bomben.
class BombDef
{
    public string Id, Title, Info; public int Radius, Damage, Diff, Body; public double Fuse = 6; public char Fx = ' ';
    // Fx: ' ' Knall, 's' zerfaellt in Splitter, 'i' friert ein, 'g' stinkt, 'k' Konfetti. Diff: so viel schwerer zu entschaerfen
    public static readonly List<BombDef> All = new List<BombDef>
    {
        new BombDef { Id = "classic", Title = "Klassische Bombe", Info = "macht BUMM", Radius = 40, Damage = 45, Diff = 10, Body = 0x4E5064 },
        new BombDef { Id = "dynamite", Title = "Dynamit", Info = "riesiger Knall", Radius = 65, Damage = 70, Diff = 35, Body = 0xD8362E, Fuse = 7 },
        new BombDef { Id = "cluster", Title = "Splitterbombe", Info = "zerfällt in drei kleine", Radius = 28, Damage = 30, Diff = 25, Body = 0x3F7A44, Fx = 's' },
        new BombDef { Id = "ice", Title = "Eisbombe", Info = "friert kurz ein", Radius = 45, Damage = 15, Diff = 20, Body = 0x4AA8DC, Fx = 'i' },
        new BombDef { Id = "stink", Title = "Stinkbombe", Info = "stinkt, tut kaum weh", Radius = 55, Damage = 8, Diff = 10, Body = 0x86A02C, Fx = 'g' },
        new BombDef { Id = "confetti", Title = "Konfettibombe", Info = "macht gute Laune", Radius = 60, Damage = 0, Diff = 0, Body = 0xE464B4, Fx = 'k' },
    };
    public static readonly BombDef Grenade = new BombDef { Id = "grenade", Title = "Handgranate", Radius = 26, Damage = 36, Body = 0x4F7A3C };
    public static readonly BombDef Mini = new BombDef { Id = "mini", Title = "Splitter", Radius = 18, Damage = 20, Body = 0x3F7A44 };
    public static readonly HashSet<string> Picked = new HashSet<string>(All.Select(b => b.Id));      // diese Arten wirft das Flugzeug ab
    public static BombDef Find(string id) { return All.Find(b => b.Id == id); }

    // Chance in Prozent, dass ein Tier mit dieser Faehigkeit (1 bis 5) die Bombe entschaerft
    public int Chance(int skill) { return skill <= 0 ? 0 : Math.Max(5, Math.Min(95, 45 + 15 * skill - Diff)); }
}

class Gang { public int Id; public string Name; public char Color; }

// Etwas, das durch die Luft fliegt: Granate, Splitter oder Kugel
class Missile
{
    public Pet From, At; public BombDef Def; public GearDef Gun; public bool Hit; public double X, H, VX, VY, G, T, Damage; public readonly Overlay Win = new Overlay();
    static readonly string[] Small = { "..y", ".n.", "kkk", "kkk", "kkk" };
    public static Bitmap Draw(BombDef d, GearDef gun, int s)
    {
        if (gun != null) return Icons.Draw(new[] { gun.Id == "squirt" ? "ccc" : "yyo" }, 5, 3, s);
        return Icons.Draw(Small, 5, 7, s, false, c => c == 'k' ? Scene.C(d.Body) : Art.Extra(c));
    }
}

class War
{
    public readonly List<Pet>[] Team = { new List<Pet>(), new List<Pet>() }; public readonly string[] Name = new string[2]; public readonly Color[] Tone = new Color[2];
    public readonly int[] Next = new int[2]; public int Turn; public double T, Wait = 2.5;
    public readonly Dictionary<Pet, Overlay> Bars = new Dictionary<Pet, Overlay>();
    public const double Limit = 150;           // nach so vielen Sekunden endet es unentschieden
}

// Gefechte wie bei Worms: zwei Seiten, abwechselnd ein Zug, es wird geworfen, geschossen und zugeschlagen.
partial class App
{
    readonly List<Gang> gangs = new List<Gang>(); readonly List<Missile> shots = new List<Missile>(); War war;
    int warMode = 1;                           // 0 keine Gefechte, 1 Ausgeschaltete stehen wieder auf, 2 endgueltig
    int warMinutes = 15; double warIn = 180;   // Abstand (0 = nur von Hand), Sekunden bis zum naechsten
    bool gangAuto = true, roam = true; double roamIn = 300;
    const int MaxGangs = 4, GangSize = 6, MaxOwn = 2; const double BackTime = 600;
    const string BandColors = "rbyvgo";
    static readonly string[] GangNames = { "Krallenbande", "Pfotenmafia", "Knochenbande", "Schattengang", "Stachelbande", "Keksmafia", "Mondscheingang", "Matschbande", "Donnerbande", "Kissenmafia" };

    static bool Low { get { var r = Screen.FromRectangle(Taskbar.Bounds).Bounds; return Taskbar.Bounds.Top > r.Top + r.Height / 2; } }     // Leiste unten: darueber ist Platz zum Fliegen
    void Noise(string id) { if (view == null) Sounds.Play(id); }

    // Sprechblase ueber der Leiste. Es steht immer nur eine da
    void Bubble(double x, string text)
    {
        foreach (var old in crates.Where(k => k.Kind == '"').ToList()) { crates.Remove(old); old.Win.Dispose(); }
        var c = new Crate { Kind = '"', X = x, Opened = true, Text = text }; c.Win.ClickThrough(true); crates.Add(c);
    }

    // ---------- Gangs ----------
    Gang GangOf(Pet p) { return p.Gang == 0 ? null : gangs.Find(g => g.Id == p.Gang); }
    IEnumerable<Pet> Members(Gang g) { return Everyone.Where(p => p.Gang == g.Id && (p.Alive || p.Back > 0)); }

    Gang Found(string name = null)
    {
        if (gangs.Count >= MaxGangs) return null;
        var free = GangNames.Where(n => !gangs.Any(g => g.Name == n)).ToList();
        var x = new Gang { Id = gangs.Count == 0 ? 1 : gangs.Max(g => g.Id) + 1, Name = name ?? free[rnd.Next(free.Count)], Color = BandColors.First(c => !gangs.Any(g => g.Color == c)) };
        gangs.Add(x); return x;
    }
    void Join(Pet p, Gang g)
    {
        if (p.Side > 0) Retire(p);
        p.Gang = g == null ? 0 : g.Id; p.Band = g == null ? ' ' : g.Color; CleanGangs();
    }
    void CleanGangs()
    {
        foreach (var g in gangs.Where(x => !Members(x).Any()).ToList()) Dissolve(g);
    }
    void Dissolve(Gang g) { gangs.Remove(g); foreach (var p in Everyone) if (p.Gang == g.Id) { p.Gang = 0; p.Band = ' '; } }

    // Zwei treffen sich und verstehen sich: vielleicht wird eine Gang daraus
    void TryGang(Pet a, Pet b)
    {
        if (!gangAuto || a.Baby || b.Baby || (a.Gang == 0) == (b.Gang == 0) && a.Gang != 0) return;
        if (a.Gang == 0 && b.Gang == 0)
        {
            if (gangs.Count >= MaxGangs || rnd.Next(100) >= 25) return;
            var g = Found(); Join2(a, g); Join2(b, g);
            Bubble((a.X + b.X) / 2, a.Name + " und " + b.Name + " gründen eine Gang: " + g.Name + "!"); Adventure.Note("Gang gegründet: " + g.Name + " (" + a.Name + ", " + b.Name + ")");
        }
        else
        {
            var g = GangOf(a) ?? GangOf(b); var p = a.Gang == 0 ? a : b;
            if (g == null || Members(g).Count() >= GangSize || rnd.Next(100) >= 35) return;
            Join2(p, g); Bubble(p.X, p.Name + " gehört jetzt dazu: " + g.Name + "!"); Adventure.Note(p.Name + " tritt der Gang bei: " + g.Name);
        }
        Save();
    }
    void Join2(Pet p, Gang g) { p.Gang = g.Id; p.Band = g.Color; }

    // ---------- Gefecht ----------
    bool CanFight(Pet p) { return CanFetch(p) && !p.Baby && p.Act != Act.Eat && p.Ice <= 0 && p.Air <= 0 && p.Food > 0; }

    bool StartWar(bool byHand)
    {
        if (war != null || warMode == 0 || Cryo.On) return false;
        if (byHand) foreach (var p in Inside.Where(p => p.Home == 1)) Leave(p);
        var fit = pets.Where(CanFight).OrderBy(p => rnd.Next()).ToList();
        var groups = fit.Where(p => GangOf(p) != null).GroupBy(p => p.Gang).Select(g => g.ToList()).OrderBy(g => rnd.Next()).ToList();
        var loners = fit.Where(p => GangOf(p) == null).ToList();
        List<Pet> a, b;
        if (groups.Count >= 2) { a = groups[0]; b = groups[1]; }
        else if (groups.Count == 1 && loners.Count > 0) { a = groups[0]; b = loners; }
        else if (loners.Count >= 2) { int half = Math.Min(3, loners.Count / 2); a = loners.Take(half).ToList(); b = loners.Skip(half).Take(half).ToList(); }
        else return false;
        int most = Math.Min(4, Math.Min(a.Count, b.Count) + 1);          // hoechstens einer mehr als auf der anderen Seite
        war = new War(); war.Team[0].AddRange(a.Take(most)); war.Team[1].AddRange(b.Take(most));
        for (int i = 0; i < 2; i++)
        {
            var t = war.Team[i]; var g = GangOf(t[0]);
            war.Name[i] = g != null ? g.Name : t.Count == 1 ? t[0].Name : "Team " + t[0].Name;
            war.Tone[i] = g != null ? Art.Extra(g.Color) : Color.FromArgb(200, 200, 210);
            foreach (var p in t) { p.Side = i + 1; p.Life = 100; p.Strike = null; p.Do(Act.Idle, 2); p.Show('!', 2); }
        }
        warIn = Math.Max(1, warMinutes) * 60;
        Bubble(war.Team.SelectMany(t => t).Average(p => p.X), "Gefecht! " + war.Name[0] + " gegen " + war.Name[1]);
        Adventure.Note("Gefecht: " + string.Join(" gegen ", war.Team.Select((t, i) => war.Name[i] + (t.Count > 1 ? " (" + string.Join(", ", t.Select(p => p.Name)) + ")" : "")))); Noise("win");
        return true;
    }

    // Scheidet aus dem Gefecht aus, ohne dass etwas passiert ist (ins Haus gebracht, auf Abenteuer geschickt, entfernt)
    void Retire(Pet p)
    {
        p.Side = 0; p.Strike = null;
        if (war == null) return;
        foreach (var t in war.Team) t.Remove(p);
        Overlay bar; if (war.Bars.TryGetValue(p, out bar)) { bar.Dispose(); war.Bars.Remove(p); }
    }

    // winner: 0 oder 1, -1 = unentschieden. quiet: ohne Ansage abbrechen
    void EndWar(int winner, bool quiet = false)
    {
        var w = war; if (w == null) return;
        var all = w.Team.SelectMany(t => t).ToList(); double x = all.Count > 0 ? all.Average(p => p.X) : Taskbar.Bounds.Left + Taskbar.Bounds.Width / 2;
        if (winner >= 0) foreach (var p in w.Team[winner]) { p.Joy = Math.Min(100, p.Joy + 20); Adventure.GainXp(p, 15); p.Do(Act.Happy, 3); p.Show('h', 3); }
        foreach (var p in all) Retire(p);
        foreach (var q in shots) q.Win.Dispose(); shots.Clear(); war = null; warIn = Math.Max(1, warMinutes) * 60;
        if (quiet) return;
        string text = winner < 0 ? "Unentschieden: " + w.Name[0] + " gegen " + w.Name[1] : "Sieg für " + w.Name[winner] + "!";
        Bubble(x, text); Adventure.Note("Gefecht: " + text); if (winner >= 0) Noise("win"); Save();
    }

    void StepWar(double dt, int s, bool home)
    {
        if (Cryo.On) return;
        foreach (var p in pets) if (!p.Alive && p.Back > 0 && (p.Back -= dt) <= 0) Revive(p);
        StepShots(dt, s);
        if (war == null)
        {
            foreach (var p in Living) p.Life = Math.Min(100, p.Life + dt / 3);
            if (warMode > 0 && warMinutes > 0 && home && !menu.Visible && (warIn -= dt) <= 0 && !StartWar(false)) warIn = 120;      // gerade keine Gegner da: spaeter noch einmal
            return;
        }
        war.T += dt;
        foreach (var p in war.Team.SelectMany(t => t).ToList()) if (!p.Alive || !pets.Contains(p) || p.Home > 0 || p.GoingHome > 0) Retire(p);
        if (shots.Count > 0 || war.Team.Any(t => t.Any(p => p.Air > 0 || p.VY > 0))) return;      // erst muss alles gelandet sein
        if (war.Team[0].Count == 0 || war.Team[1].Count == 0) { EndWar(war.Team[0].Count > 0 ? 0 : war.Team[1].Count > 0 ? 1 : -1); return; }
        if (war.T > War.Limit) { EndWar(-1); return; }
        if ((war.Wait -= dt) > 0) return;
        int side = war.Turn++ % 2; var team = war.Team[side]; var me = team[war.Next[side]++ % team.Count];
        if (me.Ice > 0 || me.Dragging) { war.Wait = .5; return; }
        Strike(me, war.Team[1 - side].OrderBy(q => Math.Abs(q.X - me.X) * (.6 + .8 * rnd.NextDouble())).First(), s);
    }

    void Strike(Pet p, Pet foe, int s)
    {
        double gap = foe.X - p.X, d = Math.Abs(gap); int dir = gap < 0 ? -1 : 1; var arms = GearDef.Find(p.Gear[3]); bool gun = arms != null && arms.Gun;
        p.Do(Act.Idle, 1.5); p.Dir = dir; war.Wait = 1.5; p.Strike = null;
        if (d > 170 * s) { Go(p, dir, true); p.Left = Math.Min(3, (d - 110 * s) / (42 * s)); war.Wait = p.Left * .6; return; }      // erst einmal naeher heran
        if (d < (arms != null && !gun ? 70 : 26) * s) { p.Strike = foe; p.Left = 2.5; war.Wait = 2.4; return; }                         // hinlaufen und zuschlagen
        if (gun && rnd.Next(100) < 65)
        {
            bool hit = rnd.Next(100) < 90 - d / s / 5;
            shots.Add(new Missile { From = p, At = foe, Gun = arms, Hit = hit, X = p.X + dir * 11 * s, H = 5 * s, VX = dir * 260 * s, T = 1, Damage = 16 + 8 * arms.Rare }); Noise("shot"); return;
        }
        var def = BombDef.Grenade; var stock = BombDef.All.Where(b => b.Fx != 'k' && Bag.Count(Bag.Bombs, b.Id) > 0).ToList();
        if (stock.Count > 0 && rnd.Next(100) < 35) { def = stock[rnd.Next(stock.Count)]; Bag.Bombs[def.Id]--; p.Show('!', 1); }
        double x = foe.X + (rnd.NextDouble() * 2 - 1) * (5 * s + .16 * d), time = Math.Max(.7, d / (110 * s));
        Lob(def, p, p.X, x, time, s); Noise("drop");
    }

    void Lob(BombDef def, Pet from, double x, double to, double time, int s)
    {
        double g = Low ? 260.0 * s : 0;          // Leiste oben: flach werfen, darueber ist kein Bildschirm mehr
        shots.Add(new Missile { From = from, Def = def, X = x, H = 6 * s, VX = (to - x) / time, VY = g * time / 2 - (g > 0 ? 6 * s / time : 0), G = g, T = time });
    }

    void StepShots(double dt, int s)
    {
        foreach (var q in shots.ToList())
        {
            q.X += q.VX * dt; q.VY -= q.G * dt; q.H += q.VY * dt; q.T -= dt; bool gone = false;
            if (q.Gun != null)
            {
                if (q.Hit && q.At.Alive && q.At.Side > 0 && (q.X - q.At.X) * q.VX >= 0) { Knock(q.At, q.VX, .35, s); Hurt(q.At, q.Damage, q.From); gone = true; }
                else gone = q.T <= 0 || q.X < Taskbar.Walk.Left || q.X > Taskbar.Walk.Right;
            }
            else if (q.G > 0 ? q.H <= 0 && q.VY < 0 : q.T <= 0) { gone = true; shots.Remove(q); q.Win.Dispose(); Blast(Math.Max(Taskbar.Walk.Left, Math.Min(Taskbar.Walk.Right, q.X)), q.Def, q.From, s); continue; }
            if (gone) { shots.Remove(q); q.Win.Dispose(); }
        }
    }

    void Knock(Pet p, double dir, double power, int s)
    {
        if (p.Dragging) return;
        p.VX = Math.Sign(dir) * 75 * s * power; p.VY = (55 + 60 * power) * s * (power < .3 ? .6 : 1); p.Strike = null; p.Do(Act.Idle, 1);
    }

    // Eine Bombe geht hoch. by: wer sie geworfen hat, null = aus dem Flugzeug. Liefert, wie viele Tiere etwas abbekommen haben
    int Blast(double x, BombDef def, Pet by, int s)
    {
        var boom = new Crate { Kind = '!', Def = def, X = x, Opened = true, Boom = true }; boom.Win.ClickThrough(true); crates.Add(boom); Noise(def.Fx == 'k' ? "birth" : def.Fx == 'i' ? "ice" : "boom");
        double r = def.Radius * s; int n = 0;
        foreach (var p in pets.Where(p => p.Alive && p.Home == 0 && !p.Dragging && Math.Abs(p.X - x) < r && (by == null || p.Side > 0)).ToList())
        {
            double near = 1 - Math.Abs(p.X - x) / r; int away = p.X < x || p.X == x && rnd.Next(2) == 0 ? -1 : 1; n++;
            if (p.Act == Act.Sleep) p.Do(Act.Idle, 1);
            if (def.Fx == 'k') { p.Joy = Math.Min(100, p.Joy + 15); p.Show('h', 2.5); if (p.Meal == null) p.Do(Act.Happy, 2); continue; }
            p.Joy = Math.Max(0, p.Joy - (def.Fx == 'g' ? 15 : 10));
            if (def.Fx == 'i') p.Ice = 5;
            else if (def.Fx == 'g') { if (p.Side == 0) { Go(p, away, true); p.Left = 2; } }
            else Knock(p, away, .3 + .7 * near, s);
            p.Show('!', 2);
            if (warMode > 0 && !p.Baby) Hurt(p, def.Damage * (.4 + .6 * near), by);
        }
        if (def.Fx == 's') for (int i = -1; i <= 1; i++) Lob(BombDef.Mini, by, x, x + (i * 32 + rnd.Next(-8, 9)) * s, .8 + .1 * rnd.NextDouble(), s);
        return n;
    }

    // Schaden im Gefecht. Bomben aus dem Flugzeug (by = null) verletzen nur, ausgeschaltet wird man nur von anderen Tieren
    void Hurt(Pet v, double dmg, Pet by)
    {
        if (!v.Alive) return;
        if (by != null) dmg *= Math.Max(.65, Math.Min(1.6, Math.Sqrt(Adventure.Attack(by) / Adventure.Attack(v)))) * (by.Side == v.Side ? .5 : 1);
        v.Life -= dmg * (1 - Math.Min(.5, Bag.Worn(v, 'd') / 100)) * (.8 + .4 * rnd.NextDouble()); v.Show('!', .8);
        if (v.Life > 0) return;
        if (by == null || v.Side == 0) { v.Life = 5; return; }
        Retire(v); v.Life = 100; v.Back = warMode == 1 ? BackTime : 0; v.Air = v.VX = v.VY = v.Ice = 0;
        string text = v == by ? v.Name + " hat sich selbst ausgeschaltet!" : by.Name + " schaltet " + v.Name + " aus!";
        Die(v, v == by ? "hat sich selbst ausgeschaltet" : "ausgeschaltet von " + by.Name); Noise("death"); Bubble(v.X, text); Adventure.Note("Gefecht: " + text);
        if (v != by && by.Alive) { Adventure.GainXp(by, 10 + 4 * v.Level); by.Show('n', 2); }
    }

    void Revive(Pet p)
    {
        if (p.Alive) return;
        p.Dead = ""; p.Back = 0; p.Life = 100; p.Starve = 0; p.Food = Math.Max(50, p.Food); p.Joy = Math.Max(50, p.Joy); p.Cool = 10;
        p.Do(Act.Happy, 2); p.Show('h', 3); Save();
    }

    // Ein Tier im Gefecht zwischen und waehrend der Zuege
    void StepFighter(Pet p, double dt, int s, double min, double max)
    {
        if (p.Strike != null)
        {
            double gap = p.Strike.X - p.X;
            if (p.Left <= 0 || !p.Strike.Alive || p.Strike.Side == 0) { p.Strike = null; p.Do(Act.Idle, 1); }
            else if (Math.Abs(gap) > 14 * s) { Go(p, Math.Sign(gap), true); p.Speed = 80; }
            else
            {
                var foe = p.Strike; var arms = GearDef.Find(p.Gear[3]); p.Strike = null; p.Do(Act.Happy, .5); Noise("ball");
                Knock(foe, gap == 0 ? p.Dir : gap, .55, s); Hurt(foe, arms == null || arms.Gun ? 20 : 24 + 7 * arms.Rare, p);
            }
        }
        else if (p.Left <= 0)
        {
            if (rnd.Next(100) < 35) { Go(p, rnd.Next(2) * 2 - 1, false); p.Left = .5 + rnd.NextDouble(); } else p.Do(Act.Idle, 1 + rnd.NextDouble() * 2);
        }
        if (p.Act == Act.Walk || p.Act == Act.Run) p.X += p.Dir * p.Speed * s * dt;
        p.X = Math.Max(min, Math.Min(max, p.X));
    }

    // Durch die Luft geschleudert
    void StepAir(Pet p, double dt, int s, double min, double max)
    {
        p.VY -= 260 * s * dt; p.Air = Math.Max(0, p.Air + p.VY * dt); p.X = Math.Max(min, Math.Min(max, p.X + p.VX * dt));
        if (!Low) p.Air = Math.Min(p.Air, .5);
        if (p.VY < 0 && p.Air <= .5) { p.Air = p.VX = p.VY = 0; p.Do(Act.Sit, .7); }
    }

    void DrawWar(int s, bool home, bool raise)
    {
        int bottom = Taskbar.Bounds.Bottom;
        foreach (var x in shots)
        {
            var q = x; int w = 5 * s, h = (q.Gun != null ? 3 : 7) * s;
            if (home) q.Win.Draw("q" + s, () => Missile.Draw(q.Def, q.Gun, s), (int)q.X - w / 2, bottom - h - (int)Math.Max(0, q.H));
            q.Win.ClickThrough(true); q.Win.SetShown(home); if (raise) q.Win.Raise();
        }
        if (war == null) return;
        for (int i = 0; i < 2; i++)
            foreach (var p in war.Team[i])
            {
                Overlay bar; if (!war.Bars.TryGetValue(p, out bar)) { war.Bars[p] = bar = new Overlay(); bar.ClickThrough(true); }
                int full = 14 * s, life = Math.Max(1, (int)(full * p.Life / 100)); var tone = war.Tone[i];
                if (home) bar.Draw(s + "," + life, () =>
                {
                    var b = new Bitmap(16 * s, 3 * s + 2, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(b)) using (var back = new SolidBrush(Color.FromArgb(230, 34, 28, 38))) using (var fill = new SolidBrush(tone)) using (var red = new SolidBrush(Color.FromArgb(120, 40, 46)))
                    { g.FillRectangle(back, 0, 0, b.Width, b.Height); g.FillRectangle(red, s, s, full, s + 2); g.FillRectangle(fill, s, s, life, s + 2); }
                    return b;
                }, (int)p.X - 8 * s, Math.Max(Low ? 0 : Taskbar.Bounds.Top, bottom - 24 * s - (int)p.Air));
                bar.SetShown(home); if (raise) bar.Raise();
            }
    }

    // ---------- Eigener Wille: Tiere starten selbst ein Abenteuer ----------
    void StepRoam(double dt)
    {
        if (!roam || Cryo.On || choosing || (roamIn -= dt) > 0) return;
        roamIn = (10 + rnd.Next(16)) * 60; StartOwn();
    }

    bool StartOwn()
    {
        if (advs.Count >= MaxQuests || advs.Count(a => a.Own) >= MaxOwn) return false;
        var able = Living.Where(p => !p.Baby && p.Side == 0 && p.Food >= 40 && p.Air <= 0 && !p.Dragging && p.Meal == null).ToList(); int home = Living.Count();
        if (home < 3 || able.Count == 0) return false;                    // es bleiben immer mindestens zwei zu Hause
        var lead = able[rnd.Next(able.Count)]; int size = Math.Min(home - 2, 1 + rnd.Next(4));
        var team = able.OrderBy(p => p == lead ? -1 : p.Gang != 0 && p.Gang == lead.Gang ? rnd.NextDouble() : 1 + rnd.NextDouble()).Take(size).ToList();
        int best = team.Max(p => p.Level); var list = QuestDef.All.Where(q => q.Minutes > 0 && q.Minutes <= 90 && q.MinLevel <= best).ToList();
        var school = list.Find(q => q.Prize == 'd');
        var quest = school != null && lead.Defuse == 0 && rnd.Next(100) < 35 ? school : list[rnd.Next(list.Count)];
        Begin(team, quest, true); return true;
    }
}
