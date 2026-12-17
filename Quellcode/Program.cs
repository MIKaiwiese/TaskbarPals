using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("TaskbarPals")]
[assembly: AssemblyProduct("TaskbarPals")]
[assembly: AssemblyVersion("1.0.0.0")]

enum Act { Idle, Walk, Run, Sit, Sleep, Eat, Happy }

class Pet
{
    public Species Kind; public string Name;
    public double X, Food = 80, Joy = 80;      // X = Mitte in Bildschirm-Pixeln
    public int Dir = 1; public Act Act = Act.Idle;
    public double Left = 1, Clock, Speed, EmoteLeft, Cool; public char Emote = ' ';
    public const double GrowTime = 30 * 60;
    public double Age = 99999, BreedCool;      // Alter in Sekunden, Babys wachsen 30 Minuten
    public string Parents = "";
    public int Level = 1; public double Xp, Hp, HitT, LungeT, AtkT;     // Abenteuerwerte
    public Color Main, Pattern; Species look; string lookKey;
    public bool Baby { get { return Age < GrowTime; } }
    public Species Look
    {
        get
        {
            string k = Main.ToArgb() + "," + Pattern.ToArgb();
            if (k != lookKey) { look = Kind.Tinted(Main, Pattern); lookKey = k; }
            return look;
        }
    }
    public string Dead = "";                   // Todesursache, leer = lebt
    public double Starve;                      // Sekunden mit leerem Magen
    public Pet Prey; public double HuntLeft;
    public bool Alive { get { return Dead == ""; } }
    public Overlay Win; public Item Meal; public bool Dragging, Moved; public int DownX;

    public void Do(Act a, double seconds) { Act = a; Left = seconds; Clock = 0; }
    public void Show(char e, double seconds) { Emote = e; EmoteLeft = seconds; }
    public string Mood { get { return Food < 25 ? "hungrig" : Act == Act.Sleep ? "schläft" : Joy < 25 ? "gelangweilt" : Joy > 75 ? "glücklich" : "zufrieden"; } }
}

class Item
{
    public bool Ball; public double X, H, VX, VY, Life; public int Kicks, Eaten; public FoodDef Treat; public Overlay Win = new Overlay();
}

class App : ApplicationContext
{
    readonly List<Pet> pets = new List<Pet>();
    readonly List<Item> items = new List<Item>();
    readonly Random rnd = new Random();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
    double last, saveIn = 60; int tick; bool hidden, onlyFree, visible; int size;   // size 0 = automatisch
    Pet menuFor;
    const double StarveTime = 30 * 60;         // so lange ueberlebt ein Tier mit 0 % Futter
    Adventure adv; bool viewAdv;
    const int MaxPets = 20;
    int Population { get { return Living.Count() + (adv == null ? 0 : adv.Party.Count); } }
    bool cannibal, breed = true; double huntIn = 30, birthIn = 90;
    IEnumerable<Pet> Living { get { return pets.Where(p => p.Alive); } }

    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TaskbarPals");
    static readonly string SaveFile = Path.Combine(Dir, "pals.txt");
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public App()
    {
        Taskbar.Update(false);
        Taskbar.WatchButtons();
        Load();
        if (!File.Exists(SaveFile)) { Add(Species.Find("cat"), null); Add(Species.Find("dog"), null); }
        tray.Text = "TaskbarPals"; tray.ContextMenuStrip = menu;
        SetIcon();
        tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Switch(!viewAdv); };
        AdvView.Home = () => Switch(false); AdvView.Away = () => Switch(true);
        AdvView.Menu = () => { Build(null); menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveRight); Native.SetForegroundWindow(menu.Handle); };
        tray.Visible = true;
        menu.Opening += (s, e) => { if (menuFor == null) Build(null); e.Cancel = false; };
        menu.Closed += (s, e) => menuFor = null;
        timer.Interval = 33; timer.Tick += (s, e) => Step(); timer.Start();
        SystemEvents.SessionEnding += (s, e) => Save();
    }

    int Scale()
    {
        int h = Math.Max(24, Taskbar.Bounds.Height);
        int max = Math.Max(1, h / 14);
        return Math.Max(1, Math.Min(max, size == 0 ? (int)Math.Round(h / 20.0) : size == 1 ? h / 24 : max));
    }

    // ---------- Simulation ----------
    void Step()
    {
        double now = watch.Elapsed.TotalSeconds, dt = Math.Min(.1, now - last); last = now; tick++;
        if (tick % 6 == 1) visible = Taskbar.Update(onlyFree) && !hidden;
        if ((saveIn -= dt) < 0) { saveIn = 60; Save(); }
        StepAdventure();
        bool home = visible && !viewAdv;
        if (visible)
        {
            int s = Scale();
            foreach (var i in items.ToList()) StepItem(i, dt, s);
            huntIn -= dt; birthIn -= dt;
            foreach (var p in pets.ToList()) StepPet(p, dt, s);
            Meet(s);
            if (home) { foreach (var p in pets) DrawPet(p, s); foreach (var i in items) DrawItem(i, s); }
        }
        if (!home) Scene.Hide();
        foreach (var p in pets) p.Win.SetShown(home);
        foreach (var i in items) i.Win.SetShown(home);
        if (visible && viewAdv) AdvView.Draw(adv, Scale(), tick % 6 == 0 && !menu.Visible); else AdvView.Hide();
        if (home && adv != null) AdvView.DrawSign(Scale(), false); else AdvView.HideSign();
        if (home && tick % 6 == 0 && !menu.Visible)      // Windows holt die Leiste beim Anklicken nach vorn
        {
            foreach (var p in pets) p.Win.Raise();
            foreach (var i in items) i.Win.Raise();
            if (adv != null) AdvView.DrawSign(Scale(), true);
        }
        if (home) Scene.Draw(dt, Scale(), pets.Count > 0 ? pets[0].Win.Handle : items.Count > 0 ? items[0].Win.Handle : IntPtr.Zero, tick % 6 == 0 && !menu.Visible);
    }

    // ---------- Abenteuer ----------
    void Switch(bool away)
    {
        if (away && (adv == null || Taskbar.Free.IsEmpty))
        {
            if (adv != null) tray.ShowBalloonTip(5000, "Zu wenig Platz", "Auf der Taskleiste ist nicht genug freie Fläche für das Abenteuer.", ToolTipIcon.Info);
            away = false;
        }
        viewAdv = away; tick = 5;      // Fensterreihenfolge sofort neu setzen
    }

    void StartAdventure()
    {
        List<Pet> team; QuestDef quest;
        var able = Living.Where(p => !p.Baby).ToList();
        if (adv != null || able.Count == 0 || !AdvForms.Choose(able, out team, out quest)) return;
        team.RemoveAll(p => !p.Alive || !pets.Contains(p));         // waehrend der Auswahl kann zu Hause etwas passiert sein
        if (adv != null || team.Count == 0) return;
        adv = new Adventure { Quest = quest, Seed = rnd.Next(1, 1000000) };
        foreach (var p in team) SendAway(p);
        foreach (var p in adv.Party) p.Hp = Adventure.MaxHp(p);
        adv.Say("Aufbruch: " + quest.Title + " mit " + string.Join(", ", team.Select(p => p.Name)));
        Switch(true); Save();
    }

    void SendAway(Pet p)
    {
        if (p.Meal != null) { Drop(p.Meal); p.Meal = null; }
        p.Prey = null; p.Dragging = false; foreach (var q in pets) if (q.Prey == p) q.Prey = null;
        pets.Remove(p); p.Win.SetShown(false); p.Emote = ' '; adv.Party.Add(p);
    }

    void StepAdventure()
    {
        if (adv == null) { viewAdv = false; return; }
        if (viewAdv && Taskbar.Free.IsEmpty) viewAdv = false;
        var now = DateTime.UtcNow; double el = Math.Min(8 * 3600, (now - adv.Last).TotalSeconds); adv.Last = now;
        bool rush = el > 5, longer = el > 120;                     // Rechner war aus oder im Standby: Zeit nachholen
        if (longer) adv.Ups = adv.Finds = adv.Wins = 0;
        adv.Quiet = rush || !viewAdv || !visible;
        adv.Sound = id => { if (!adv.Quiet && Sounds.Mode == 2) Sounds.Play(id); };
        while (el > 0 && !adv.Done) { double d = Math.Min(el, rush ? .25 : .05); el -= d; adv.Lag = el; adv.Step(d); }
        if (longer && !adv.Done) tray.ShowBalloonTip(8000, "Das Abenteuer ging weiter", adv.Wins + " Kämpfe gewonnen, " + adv.Finds + " Funde, " + adv.Ups + " Stufenaufstiege.", ToolTipIcon.Info);
        if (adv.Done) EndAdventure(true);
    }

    void EndAdventure(bool won)
    {
        var a = adv; adv = null; viewAdv = false; tick = 5;
        foreach (var p in a.Party)
        {
            p.Food = Math.Max(p.Food, 70); p.Joy = 100; p.Starve = 0; p.Cool = 5; p.HitT = p.LungeT = 0;
            p.X = Taskbar.Walk.Right - (30 + 20 * a.Party.IndexOf(p)) * Scale();
            p.Do(Act.Happy, 2); p.Show('h', 3); p.Dir = -1; pets.Add(p);
        }
        if (!won) a.Say("Die Gruppe wurde heimgerufen.");
        else tray.ShowBalloonTip(8000, "Abenteuer geschafft!", a.Quest.Title + ": " + string.Join(", ", a.Party.Select(p => p.Name + " (Stufe " + p.Level + ")")) + " sind zurück.", ToolTipIcon.Info);
        if (won) Sounds.Play("win");
        Save();
    }

    void StepPet(Pet p, double dt, int s)
    {
        if (!p.Alive) { if ((p.EmoteLeft -= dt) < 0) p.Emote = ' '; p.Clock += dt; Clamp(p, s); return; }
        p.Food = Math.Max(0, p.Food - dt * 100 / (5 * 3600));
        if (p.Food > 0) p.Starve = 0;
        else
        {
            if (p.Starve == 0) tray.ShowBalloonTip(8000, p.Name + " verhungert!", "Bitte in den nächsten 30 Minuten füttern.", ToolTipIcon.Warning);
            p.Starve += dt;
            if (p.Starve > StarveTime && p.Meal == null) { Die(p, "verhungert"); Sounds.Play("death"); return; }
        }
        p.Joy = Math.Max(0, p.Joy - dt * 100 / (7 * 3600));
        p.Clock += dt; p.Left -= dt; p.Cool -= dt; p.BreedCool -= dt;
        if (p.Baby && (p.Age += dt) >= Pet.GrowTime) { p.Show('n', 4); p.Do(Act.Happy, 2); Save(); }
        if ((p.EmoteLeft -= dt) < 0) p.Emote = ' ';
        double min = Taskbar.Walk.Left + 11 * s, max = Taskbar.Walk.Right - 11 * s;
        if (p.Dragging) { p.X = Math.Max(min, Math.Min(max, p.X)); return; }

        // Jagd zuerst, dann Futter und Ball
        var hunter = pets.Find(q => q.Prey == p);
        if (p.Prey != null) Hunt(p, dt, s);
        else if (hunter != null && p.Act != Act.Sleep && p.Act != Act.Eat) { Go(p, p.X < hunter.X ? -1 : 1, true); p.Left = 1; p.Speed = 36; p.Show('!', .3); }
        else if (p.Act != Act.Eat && p.Meal != null)
        {
            double gap = p.Meal.X - p.X;
            if (Math.Abs(gap) > 11 * s) { Go(p, Math.Sign(gap), true); p.Left = 1; }
            else if (p.Meal.H <= 0) { p.Dir = gap < 0 ? -1 : 1; p.Do(Act.Eat, 2.5); Sounds.Play("eat"); }
        }
        else if (p.Act != Act.Eat && p.Act != Act.Sleep)
        {
            var ball = items.Find(i => i.Ball);
            if (ball != null)
            {
                double gap = ball.X - p.X;
                if (Math.Abs(gap) > 9 * s) { Go(p, Math.Sign(gap), true); p.Left = .5; }
                else if (ball.H < 8 * s && p.Cool < 0) Kick(p, ball, s);
            }
        }

        if (p.Act == Act.Eat)
        {
            if (p.Meal != null) p.Meal.Eaten = Math.Min(4, (int)(p.Clock * 2));
            if (p.Left <= 0)
            {
                var treat = p.Meal == null ? null : p.Meal.Treat;
                if (p.Meal != null) { Drop(p.Meal); p.Meal = null; }
                p.Food = Math.Min(100, p.Food + (treat == null ? 35 : treat.Fill)); p.Joy = Math.Min(100, p.Joy + (treat == null ? 5 : treat.Joy));
                if (treat != null) Adventure.GainXp(p, treat.Xp);
                p.Show('h', 2); p.Do(Act.Happy, 1.2);
            }
        }
        else if (p.Left <= 0) Next(p);

        if (p.Act == Act.Walk || p.Act == Act.Run) p.X += p.Dir * p.Speed * s * dt;
        if (p.X < min) { p.X = min; p.Dir = 1; }
        if (p.X > max) { p.X = max; p.Dir = -1; }
        if (p.Act == Act.Sleep && p.Emote == ' ' && (int)p.Clock % 4 == 1) p.Show('z', 2);
    }

    void Clamp(Pet p, int s) { p.X = Math.Max(Taskbar.Walk.Left + 11 * s, Math.Min(Taskbar.Walk.Right - 11 * s, p.X)); }

    void Die(Pet p, string cause)
    {
        if (p.Meal != null) { Drop(p.Meal); p.Meal = null; }
        p.Prey = null; foreach (var q in pets) if (q.Prey == p) q.Prey = null;
        p.Dead = cause + " am " + DateTime.Now.ToString("dd.MM.yyyy");
        p.Dragging = false; p.Do(Act.Idle, 1); p.Show('g', 6);
        var graves = pets.Where(q => !q.Alive).ToList();
        if (graves.Count > 12) { var old = graves.First(q => q != p); pets.Remove(old); old.Win.Dispose(); }
        Save();
    }

    // Satte Tiere jagen hoechstens alle 5 Minuten, hungrige jede Minute
    bool StartHunt(Pet p)
    {
        if (!cannibal || huntIn > (p.Food < 50 ? 0 : -240) && !firstHunt || huntIn > 0 || items.Count > 0 || pets.Exists(q => q.Prey != null)) return false;
        var prey = Living.Where(q => q != p && !q.Dragging).OrderBy(q => Math.Abs(q.X - p.X)).FirstOrDefault();
        if (prey == null) return false;
        firstHunt = false; huntIn = 60; p.Prey = prey; p.HuntLeft = 40; Sounds.Play(p.Kind.Id);
        return true;
    }
    bool firstHunt = true;

    void Hunt(Pet p, double dt, int s)
    {
        var prey = p.Prey; double gap = prey.X - p.X;
        if (!cannibal || prey.Dragging || (p.HuntLeft -= dt) < 0) { p.Prey = null; p.Do(Act.Idle, 2); return; }
        if (Math.Abs(gap) > 9 * s) { Go(p, Math.Sign(gap), true); p.Left = 1; p.Speed = 70; return; }
        p.Prey = null;
        if (rnd.Next(100) < 65)
        {
            Die(prey, "gefressen von " + p.Name); Sounds.Play("devour");
            p.Food = Math.Min(100, p.Food + 30); p.Do(Act.Eat, 2.5);
        }
        else { p.Do(Act.Sit, 4); prey.Do(Act.Run, 3); Go(prey, prey.X < p.X ? -1 : 1, true); prey.Show('n', 3); }      // entwischt
    }

    void Kick(Pet p, Item ball, int s)
    {
        p.Cool = .8; p.Joy = Math.Min(100, p.Joy + 6);
        if (++ball.Kicks > 5)
        {
            Drop(ball); Sounds.Play("win");
            foreach (var q in Living) if (q.Act != Act.Sleep && q.Act != Act.Eat) { q.Do(Act.Happy, 1.5); q.Show('h', 2); }
        }
        else { ball.VX = p.Dir * (90 + rnd.Next(120)) * s; ball.VY = (60 + rnd.Next(40)) * s; Sounds.Play("ball"); }
    }

    void Go(Pet p, int dir, bool run)
    {
        var a = run ? Act.Run : Act.Walk;
        if (p.Act != a) { p.Act = a; p.Clock = 0; }
        if (dir != 0) p.Dir = dir;
        p.Speed = run ? 42 : p.Food < 25 ? 8 : 14;
    }

    void Next(Pet p)
    {
        if (StartHunt(p)) return;
        int r = rnd.Next(100);
        if (p.Food < 25 && rnd.Next(3) == 0) p.Show('f', 3);
        if (r < 52) { p.Do(Act.Walk, 3 + rnd.NextDouble() * 10); Go(p, rnd.Next(2) * 2 - 1, false); }
        else if (r < 60) { p.Do(Act.Run, 1 + rnd.NextDouble() * 3); Go(p, rnd.Next(2) * 2 - 1, true); }
        else if (r < 80) { p.Do(Act.Idle, 2 + rnd.NextDouble() * 4); if (rnd.Next(4) == 0) { p.Show('n', 2); Sounds.Ambient(p.Kind.Id); } }
        else if (r < 93) p.Do(Act.Sit, 4 + rnd.NextDouble() * 8);
        else p.Do(Act.Sleep, 20 + rnd.NextDouble() * 40);
    }

    static bool CanMeet(Pet p) { return p.Alive && p.Prey == null && p.Cool <= 0 && !p.Dragging && (p.Act == Act.Walk || p.Act == Act.Idle || p.Act == Act.Sit); }

    void Meet(int s)
    {
        if (items.Count > 0) return;
        for (int i = 0; i < pets.Count; i++)
            for (int j = i + 1; j < pets.Count; j++)
            {
                Pet a = pets[i], b = pets[j];
                if (!CanMeet(a) || !CanMeet(b)) continue;
                double gap = b.X - a.X;
                if (Math.Abs(gap) > 21 * s || Math.Abs(gap) < 16 * s) continue;
                a.Cool = b.Cool = 40;
                a.Dir = gap > 0 ? 1 : -1; b.Dir = -a.Dir;
                a.Do(Act.Happy, 2.5); b.Do(Act.Happy, 2.5);
                char e = "hn!"[rnd.Next(3)]; a.Show(e, 2.5); b.Show(e, 2.5); Sounds.Ambient(a.Kind.Id);
                a.Joy = Math.Min(100, a.Joy + 4); b.Joy = Math.Min(100, b.Joy + 4);
                if (TryBirth(a, b)) return;
            }
    }

    bool TryBirth(Pet a, Pet b)
    {
        if (!breed || birthIn > 0 || Population >= MaxPets) return false;
        foreach (var q in new[] { a, b }) if (q.Baby || q.BreedCool > 0 || q.Food < 50 || q.Joy < 50) return false;
        birthIn = 300; a.BreedCool = b.BreedCool = 900;
        Pet from = rnd.Next(2) == 0 ? a : b;                    // Art von einem Elternteil, Farbe gemischt von beiden
        string name = a.Name.Substring(0, (a.Name.Length + 1) / 2) + b.Name.Substring((b.Name.Length + 1) / 2).ToLower();
        var k = Add(from.Kind, name);
        k.X = (a.X + b.X) / 2; k.Age = 0; k.Parents = a.Name + " und " + b.Name; k.Cool = 40;
        k.Main = Mix(a.Look.A, b.Look.A);
        k.Pattern = a.Pattern.IsEmpty || b.Pattern.IsEmpty ? from.Pattern : Mix(a.Pattern, b.Pattern);
        a.Show('h', 3); b.Show('h', 3); k.Do(Act.Happy, 2.5); k.Show('h', 3);
        Sounds.Play("birth"); Save();
        return true;
    }

    Color Mix(Color a, Color b)
    {
        double f = .3 + rnd.NextDouble() * .4; int j = rnd.Next(-18, 19);
        Func<int, int, int> m = (x, y) => Math.Max(0, Math.Min(255, (int)(x * f + y * (1 - f)) + j));
        return Color.FromArgb(255, m(a.R, b.R), m(a.G, b.G), m(a.B, b.B));
    }

    void StepItem(Item i, double dt, int s)
    {
        i.Life += dt;
        var eater = pets.Find(p => p.Meal == i);
        if (i.Ball ? i.Life > 25 : eater == null) { Drop(i); return; }
        i.VY -= 260 * s * dt; i.H += i.VY * dt; i.X += i.VX * dt;
        if (i.H <= 0) { i.H = 0; i.VY = i.Ball && i.VY < -25 * s ? -i.VY * .65 : 0; i.VX *= .8; }
        double top = Math.Max(0, Taskbar.Bounds.Height - 7 * s);      // bleibt immer innerhalb der Leiste
        if (i.H > top) { i.H = top; i.VY = Math.Min(0, i.VY); }
        double min = Taskbar.Walk.Left + 4 * s, max = Taskbar.Walk.Right - 4 * s;
        if (i.X < min) { i.X = min; i.VX = Math.Abs(i.VX); }
        if (i.X > max) { i.X = max; i.VX = -Math.Abs(i.VX); }
    }

    void Drop(Item i) { items.Remove(i); i.Win.Dispose(); }

    // ---------- Zeichnen ----------
    void DrawPet(Pet p, int s)
    {
        if (p.Baby) s = Math.Max(1, s - 1);
        int h = Taskbar.Bounds.Height, rows = h / s, dir = p.Dir;
        bool moving = p.Act == Act.Walk || p.Act == Act.Run, lying = p.Act == Act.Sit || p.Act == Act.Sleep;
        int frame = (int)(p.Clock * (p.Act == Act.Run ? 12 : moving ? 6 : 2)) % 4;
        bool shut = p.Act == Act.Sleep || p.Act == Act.Happy && p.Emote == 'h' || !moving && p.Clock % 3.1 > 2.95;
        bool squash = !moving && (p.Act == Act.Eat ? (int)(p.Clock * 5) % 2 == 1 : p.Clock % 2 > 1);
        int lift = 0;
        var kind = p.Look;
        if (!p.Alive) { kind = Species.Grave; dir = 1; moving = lying = shut = squash = false; frame = (int)(p.Clock * 2) % 2; }
        else
            if (p.Dragging) lift = 2;
        else if (p.Act == Act.Happy) lift = (int)Math.Round(Math.Abs(Math.Sin(p.Clock * 7)) * 3);
        else if (moving && p.Kind.Legs == 0) lift = (int)Math.Round(Math.Abs(Math.Sin(p.Clock * (p.Act == Act.Run ? 11 : 6))) * 3);
        lift = Math.Max(0, Math.Min(lift, rows - 14));
        char emote = p.Emote;
        string key = string.Join(",", kind.Id, dir, frame, moving, lying, shut, squash, lift, emote, s, h);
        p.Win.Draw(key, () => Art.ToBitmap(Art.Pet(kind, rows, dir, frame, moving, lying, shut, squash, lift, emote), s, h),
            (int)p.X - Art.W * s / 2, Taskbar.Bounds.Top);
        p.Win.ClickThrough(!p.Dragging && Taskbar.OverButtons(p.X - 10 * s, p.X + 10 * s));
    }

    void DrawItem(Item i, int s)
    {
        i.Win.Draw(i.Eaten + "," + s + (i.Treat == null ? "" : i.Treat.Id), () => Art.ToBitmap(Art.Item(i.Ball ? Art.Ball : i.Treat != null ? i.Treat.Art : Art.Food, i.Eaten), s, 0),
            (int)i.X - 7 * s / 2, Taskbar.Bounds.Bottom - 7 * s - (int)i.H);
        i.Win.ClickThrough(true);
    }

    // ---------- Aktionen ----------
    Pet Add(Species k, string name)
    {
        var p = new Pet { Kind = k, Name = name ?? k.DefaultName, Win = new Overlay() };
        var w = Taskbar.Walk; p.X = w.Left + w.Width * (.2 + .6 * rnd.NextDouble()); p.Left = rnd.NextDouble() * 2;
        p.Win.MouseDown += (s, e) => { p.DownX = Cursor.Position.X; p.Moved = false; };
        p.Win.MouseMove += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            int x = Cursor.Position.X;
            if (!p.Moved && Math.Abs(x - p.DownX) > 5) { p.Moved = p.Dragging = true; p.Do(Act.Idle, 1); }
            if (p.Dragging) p.X = x;
        };
        p.Win.MouseUp += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                menuFor = p; Build(p);
                menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveRight);
                Native.SetForegroundWindow(menu.Handle);
            }
            else if (e.Button == MouseButtons.Left && !p.Moved) Stroke(p);
        };
        p.Win.MouseCaptureChanged += (s, e) => { if (p.Dragging) { p.Dragging = false; p.Do(Act.Idle, 1.5); } };
        pets.Add(p);
        return p;
    }

    void Stroke(Pet p) { if (!p.Alive) return; Sounds.Play(p.Kind.Id); p.Joy = Math.Min(100, p.Joy + 8); p.Show('h', 1.8); if (p.Act != Act.Eat) p.Do(Act.Happy, 1.3); }

    void Feed(Pet p) { Feed(p, null); }

    void Feed(Pet p, FoodDef treat)
    {
        if (p.Meal != null || !p.Alive || !pets.Contains(p)) return;
        if (treat != null) { if (Bag.Count(Bag.Foods, treat.Id) < 1) return; Bag.Foods[treat.Id]--; Save(); }
        int s = Scale();
        double off = (18 + rnd.Next(30)) * s * (rnd.Next(2) * 2 - 1), x = p.X + off;
        if (x < Taskbar.Walk.Left + 20 * s || x > Taskbar.Walk.Right - 20 * s) x = p.X - off;
        p.Meal = new Item { Treat = treat, X = x, H = Taskbar.Bounds.Height };
        items.Add(p.Meal); Sounds.Play("drop");
        p.Show('!', 1);
    }

    void Throw()
    {
        var live = Living.ToList();
        if (live.Count == 0 || items.Exists(i => i.Ball)) return;
        int s = Scale(); var p = live[rnd.Next(live.Count)];
        foreach (var q in live) if (q.Act == Act.Sleep) q.Do(Act.Idle, 1);
        items.Add(new Item { Ball = true, X = p.X, H = 10 * s, VX = p.Dir * 170 * s, VY = 70 * s }); Sounds.Play("ball");
    }

    void Remove(Pet p)
    {
        if (p.Meal != null) Drop(p.Meal);
        foreach (var q in pets) if (q.Prey == p) q.Prey = null;
        pets.Remove(p); p.Win.Dispose(); Save();
    }

    // ---------- Menue ----------
    static ToolStripMenuItem Mi(string text, Action go, bool check = false)
    {
        var m = new ToolStripMenuItem(text.Replace("&", "&&")) { Checked = check };
        if (go != null) m.Click += (s, e) => go();
        return m;
    }

    void PetItems(ToolStripItemCollection c, Pet p)
    {
        if (!p.Alive)
        {
            c.Add(new ToolStripMenuItem(p.Kind.Title + " – " + p.Dead.Replace("&", "&&")) { Enabled = false });
            c.Add(Mi("Grabstein entfernen", () => Remove(p)));
            return;
        }
        c.Add(new ToolStripMenuItem(p.Kind.Title + (p.Baby ? "-Baby" : "") + " – " + p.Mood) { Enabled = false });
        if (p.Parents != "") c.Add(new ToolStripMenuItem("Kind von " + p.Parents.Replace("&", "&&")) { Enabled = false });
        if (p.Baby) c.Add(new ToolStripMenuItem("Erwachsen in " + Math.Max(1, (int)Math.Ceiling((Pet.GrowTime - p.Age) / 60)) + " Min.") { Enabled = false });
        if (p.Food <= 0) c.Add(new ToolStripMenuItem("Verhungert in " + Math.Max(1, (int)Math.Ceiling((StarveTime - p.Starve) / 60)) + " Min.!") { Enabled = false });
        c.Add(new ToolStripMenuItem("Stufe " + p.Level + ", EP " + (int)p.Xp + " / " + (int)Adventure.Need(p.Level)) { Enabled = false });
        c.Add(new ToolStripMenuItem("Satt " + (int)p.Food + " %, Freude " + (int)p.Joy + " %") { Enabled = false });
        c.Add(new ToolStripSeparator());
        c.Add(Mi("Streicheln", () => Stroke(p)));
        c.Add(Mi("Füttern", () => Feed(p)));
        var treats = Mi("Leckerbissen", null);
        foreach (var d in FoodDef.All.Where(x => Bag.Count(Bag.Foods, x.Id) > 0))
        {
            var dd = d; var x = Mi(d.Title + " (" + Bag.Count(Bag.Foods, d.Id) + ")", () => Feed(p, dd)); x.Image = AdvView.Icon(d.Art, 0); treats.DropDownItems.Add(x);
        }
        treats.Enabled = treats.DropDownItems.Count > 0; c.Add(treats);
        c.Add(p.Act == Act.Sleep ? Mi("Aufwecken", () => { p.Do(Act.Idle, 1.5); p.Show('!', 1.5); Sounds.Play(p.Kind.Id); }) : Mi("Schlafen legen", () => p.Do(Act.Sleep, 120)));
        c.Add(ColorMenu("Farbe", p.Look.A, x => p.Main = x));
        c.Add(ColorMenu("Musterfarbe", p.Pattern.IsEmpty ? Color.Gray : p.Pattern, x => p.Pattern = x));
        c.Add(Mi("Umbenennen …", () => { string n = Ask(p.Name); if (n != null) { p.Name = n; Save(); } }));
        c.Add(Mi("Entfernen", () => Remove(p)));
    }

    static Bitmap Swatch(Color c)
    {
        var b = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(b)) using (var br = new SolidBrush(c)) { g.FillRectangle(br, 1, 1, 14, 14); g.DrawRectangle(Pens.DimGray, 1, 1, 13, 13); }
        return b;
    }

    ToolStripMenuItem ColorMenu(string title, Color now, Action<Color> set)
    {
        var m = Mi(title, null); m.Image = Swatch(now);
        string[] names = { "Rot", "Orange", "Gelb", "Grün", "Türkis", "Blau", "Lila", "Rosa", "Braun", "Weiß", "Grau", "Schwarz" };
        int[] rgb = { 0xE04A4A, 0xF2933C, 0xFFD84A, 0x62B854, 0x3CC0B4, 0x4C86E8, 0x9560DC, 0xF78FBE, 0x8E5E3C, 0xF6F6F2, 0x9A9DA6, 0x3A3A46 };
        for (int i = 0; i < names.Length; i++)
        {
            var c = Color.FromArgb(255, Color.FromArgb(rgb[i]));
            var x = Mi(names[i], () => { set(c); Save(); }); x.Image = Swatch(c); m.DropDownItems.Add(x);
        }
        m.DropDownItems.Add(new ToolStripSeparator());
        m.DropDownItems.Add(Mi("Eigene Farbe …", () =>
        {
            // unsichtbares Elternfenster, damit der Dialog vorne erscheint
            using (var owner = new Form { TopMost = true, ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.CenterScreen, Size = new Size(500, 350) })
            using (var d = new ColorDialog { FullOpen = true, Color = now })
            {
                owner.Show(); owner.Activate();
                if (d.ShowDialog(owner) == DialogResult.OK) { set(Color.FromArgb(255, d.Color)); Save(); }
            }
        }));
        m.DropDownItems.Add(Mi("Original", () => { set(Color.Empty); Save(); }));
        return m;
    }

    void Build(Pet p)
    {
        while (menu.Items.Count > 0) menu.Items[0].Dispose();
        if (p != null)
        {
            menu.Items.Add(new ToolStripMenuItem(p.Name.Replace("&", "&&"), Portrait(p.Alive ? p.Look : Species.Grave)) { Font = new Font(menu.Font, FontStyle.Bold) });
            PetItems(menu.Items, p);
        }
        else foreach (var q in pets) { var m = Mi(q.Name, null); m.Image = Portrait(q.Alive ? q.Look : Species.Grave); PetItems(m.DropDownItems, q); menu.Items.Add(m); }
        if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());

        if (adv != null)
        {
            menu.Items.Add(Mi(viewAdv ? "Nach Hause wechseln" : "Zum Abenteuer wechseln", () => Switch(!viewAdv)));
            var run = Mi(adv.Quest.Title + (adv.Quest.Minutes > 0 ? " – " + (int)(adv.Progress * 100) + " %" : " – " + (int)(adv.X / 10) + " m"), null);
            foreach (var q in adv.Party) run.DropDownItems.Add(new ToolStripMenuItem(q.Name.Replace("&", "&&") + " – Stufe " + q.Level + ", Leben " + (int)q.Hp + " / " + (int)Adventure.MaxHp(q), Portrait(q.Look)));
            run.DropDownItems.Add(new ToolStripSeparator());
            run.DropDownItems.Add(Mi("Heimrufen (Beute behalten)", () => { if (adv != null) EndAdventure(false); }));
            menu.Items.Add(run);
        }
        else { var start = Mi("Abenteuer starten …", StartAdventure); start.Enabled = Living.Any(q => !q.Baby); menu.Items.Add(start); }
        menu.Items.Add(Mi("Abenteuerbuch …", () => AdvForms.Book(pets, adv)));
        menu.Items.Add(new ToolStripSeparator());

        var add = Mi("Tier hinzufügen", null); add.Enabled = Population < MaxPets;
        foreach (var k in Species.All) { var kk = k; var m = Mi(k.Title, () => { Add(kk, null).Show('!', 2); Sounds.Play(kk.Id); Save(); }); m.Image = Portrait(k); add.DropDownItems.Add(m); }
        menu.Items.Add(add);
        menu.Items.Add(Mi("Ball werfen", Throw));
        menu.Items.Add(Mi("Alle füttern", () => Living.ToList().ForEach(Feed)));
        menu.Items.Add(new ToolStripSeparator());
        var sz = Mi("Größe", null);
        string[] names = { "Automatisch", "Klein", "Groß" };
        for (int i = 0; i < 3; i++) { int v = i; sz.DropDownItems.Add(Mi(names[i], () => { size = v; Save(); }, size == i)); }
        menu.Items.Add(sz);
        var snd = Mi("Sounds", null);
        string[] modes = { "Aus", "Bei Aktionen", "Auch zwischendurch" }, vols = { "Leise", "Normal", "Laut" };
        for (int i = 0; i < 3; i++) { int v = i; snd.DropDownItems.Add(Mi(modes[i], () => { Sounds.Mode = v; Save(); }, Sounds.Mode == i)); }
        snd.DropDownItems.Add(new ToolStripSeparator());
        for (int i = 0; i < 3; i++) { int v = i; snd.DropDownItems.Add(Mi(vols[i], () => { Sounds.Volume = v; Sounds.Play("ball"); Save(); }, Sounds.Volume == i)); }
        menu.Items.Add(snd);
        var land = Mi("Landschaft", null);
        land.DropDownItems.Add(Mi("Wiese", () => { Scene.Meadow = !Scene.Meadow; Save(); }, Scene.Meadow));
        land.DropDownItems.Add(Mi("Bäume und Blumen", () => { Scene.Plants = !Scene.Plants; Save(); }, Scene.Plants));
        land.DropDownItems.Add(Mi("Wolken", () => { Scene.Clouds = !Scene.Clouds; Save(); }, Scene.Clouds));
        land.DropDownItems.Add(Mi("Sonne und Mond", () => { Scene.Sky = !Scene.Sky; Save(); }, Scene.Sky));
        land.DropDownItems.Add(new ToolStripSeparator());
        string[] wx = { "Trocken", "Regen", "Schnee" };
        for (int i = 0; i < 3; i++) { int v = i; land.DropDownItems.Add(Mi(wx[i], () => { Scene.Weather = v; Save(); }, Scene.Weather == i)); }
        menu.Items.Add(land);
        menu.Items.Add(Mi("Vermehren", () => { breed = !breed; Save(); }, breed));
        menu.Items.Add(Mi("Gegenseitig fressen", () => { cannibal = !cannibal; firstHunt = true; huntIn = 20; Save(); }, cannibal));
        menu.Items.Add(Mi("Nur auf freier Fläche laufen", () => { onlyFree = !onlyFree; Save(); }, onlyFree));
        menu.Items.Add(Mi("Tiere verstecken", () => hidden = !hidden, hidden));
        menu.Items.Add(Mi("Mit Windows starten", ToggleAuto, Auto()));
        menu.Items.Add(Mi("Beenden", Quit));
    }

    static readonly Dictionary<string, Bitmap> portraits = new Dictionary<string, Bitmap>();
    public static Bitmap Portrait(Species k)
    {
        Bitmap b;
        if (!portraits.TryGetValue(k.Id, out b))
            using (var full = Art.ToBitmap(Art.Pet(k, 15, 1, 0, false, false, false, false, 0, ' '), 2, 0))
                portraits[k.Id] = b = full.Clone(new Rectangle(30, 0, 26, 26), full.PixelFormat);
        return b;
    }

    void SetIcon()
    {
        IntPtr h = Portrait(Species.Find("cat")).GetHicon();
        using (var i = Icon.FromHandle(h)) tray.Icon = (Icon)i.Clone();
        // Handle bleibt bis zum Programmende bestehen, Clone() teilt es sich
    }

    static string Ask(string old)
    {
        using (var f = new Form { Text = "Neuer Name", FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true, Font = SystemFonts.MessageBoxFont })
        {
            f.AutoScaleDimensions = new SizeF(96, 96); f.AutoScaleMode = AutoScaleMode.Dpi; f.ClientSize = new Size(280, 84);
            var t = new TextBox { Left = 12, Top = 12, Width = 256, Text = old, MaxLength = 24 };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 102, Top = 46, Width = 80, Height = 26 };
            var no = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, Left = 188, Top = 46, Width = 80, Height = 26 };
            f.Controls.AddRange(new Control[] { t, ok, no }); f.AcceptButton = ok; f.CancelButton = no;
            f.Shown += (s, e) => { f.Activate(); t.SelectAll(); };
            return f.ShowDialog() == DialogResult.OK && t.Text.Trim() != "" ? t.Text.Trim() : null;
        }
    }

    static bool Auto() { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("TaskbarPals") != null; }
    static void ToggleAuto()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            if (k.GetValue("TaskbarPals") != null) k.DeleteValue("TaskbarPals"); else k.SetValue("TaskbarPals", "\"" + Application.ExecutablePath + "\"");
    }

    // ---------- Speichern ----------
    void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var ci = CultureInfo.InvariantCulture;
            var lines = new List<string> { "v1\t" + size + "\t" + onlyFree + "\t" + DateTime.UtcNow.Ticks + "\t" + Sounds.Mode + "\t" + Sounds.Volume + "\t" + cannibal + "\t" + breed + "\t" + Scene.Meadow + "\t" + Scene.Plants + "\t" + Scene.Clouds + "\t" + Scene.Sky + "\t" + Scene.Weather };
            var away = adv == null ? new List<Pet>() : adv.Party;
            lines.AddRange(pets.Concat(away).Select(p => string.Join("\t", p.Kind.Id, p.Name.Replace('\t', ' '), p.Food.ToString("0.00", ci), p.Joy.ToString("0.00", ci), p.Starve.ToString("0", ci), p.Dead.Replace('\t', ' '), p.X.ToString("0", ci),
                p.Age.ToString("0", ci), p.Main.ToArgb(), p.Pattern.ToArgb(), p.Parents.Replace('\t', ' '), p.Level, p.Xp.ToString("0.0", ci), away.Contains(p), p.Hp.ToString("0.0", ci))));
            if (adv != null) lines.Add(string.Join("\t", "!adv", adv.Quest.Id, adv.Seed, adv.T.ToString("0.0", ci), adv.X.ToString("0.0", ci), adv.Last.Ticks));
            foreach (var x in Bag.Foods) lines.Add("!food\t" + x.Key + "\t" + x.Value);
            foreach (var x in Bag.Items) lines.Add("!item\t" + x.Key + "\t" + x.Value);
            foreach (var x in Adventure.Log) lines.Add("!log\t" + x.Replace('\t', ' '));
            string tmp = SaveFile + ".tmp";
            File.WriteAllLines(tmp, lines);
            if (File.Exists(SaveFile)) File.Replace(tmp, SaveFile, null); else File.Move(tmp, SaveFile);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    void Load()
    {
        var travellers = new List<Pet>();
        try
        {
            if (!File.Exists(SaveFile)) return;
            var ci = CultureInfo.InvariantCulture;
            var lines = File.ReadAllLines(SaveFile); var head = lines[0].Split('\t');
            size = int.Parse(head[1]); onlyFree = bool.Parse(head[2]);
            if (head.Length > 5) { Sounds.Mode = Math.Max(0, Math.Min(2, int.Parse(head[4]))); Sounds.Volume = Math.Max(0, Math.Min(2, int.Parse(head[5]))); }
            if (head.Length > 6) cannibal = bool.Parse(head[6]);
            if (head.Length > 12)
            {
                breed = bool.Parse(head[7]); Scene.Meadow = bool.Parse(head[8]); Scene.Plants = bool.Parse(head[9]);
                Scene.Clouds = bool.Parse(head[10]); Scene.Sky = bool.Parse(head[11]); Scene.Weather = Math.Max(0, Math.Min(2, int.Parse(head[12])));
            }
            double hours = Math.Max(0, (DateTime.UtcNow - new DateTime(long.Parse(head[3]), DateTimeKind.Utc)).TotalHours);
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t');
                if (c[0] == "!food") Bag.Foods[c[1]] = int.Parse(c[2]);
                else if (c[0] == "!item") Bag.Items[c[1]] = int.Parse(c[2]);
                else if (c[0] == "!log") Adventure.Log.Add(c[1]);
                else if (c[0] == "!adv")
                    adv = new Adventure { Quest = QuestDef.All.Find(x => x.Id == c[1]) ?? QuestDef.All[0], Seed = int.Parse(c[2]), T = double.Parse(c[3], ci), X = double.Parse(c[4], ci), Last = new DateTime(long.Parse(c[5]), DateTimeKind.Utc) };
                if (c[0].StartsWith("!") || c.Length < 4) continue;
                double food = double.Parse(c[2], ci), joy = double.Parse(c[3], ci);
                var p = Add(Species.Find(c[0]), c[1]);
                if (c.Length > 6) { p.Starve = double.Parse(c[4], ci); p.Dead = c[5]; p.X = double.Parse(c[6], ci); }
                if (c.Length > 10)
                {
                    p.Age = double.Parse(c[7], ci); p.Parents = c[10];
                    int m = int.Parse(c[8]), n = int.Parse(c[9]);
                    if (m != 0) p.Main = Color.FromArgb(m);
                    if (n != 0) p.Pattern = Color.FromArgb(n);
                }
                if (c.Length > 14) { p.Level = int.Parse(c[11]); p.Xp = double.Parse(c[12], ci); p.Hp = double.Parse(c[14], ci); if (c[13] == "True") travellers.Add(p); }
                // Abwesenheit zaehlt nur halb und faellt nie unter 15
                p.Food = Math.Max(Math.Min(15, food), food - hours * 10);
                p.Joy = Math.Max(Math.Min(15, joy), joy - hours * 7);
            }
        }
        catch (Exception) { /* beschaedigte Datei: mit dem weitermachen, was lesbar war */ }
        if (adv != null) foreach (var p in travellers) SendAway(p);
        if (adv != null && adv.Party.Count == 0) adv = null;
    }

    void Quit() { timer.Stop(); Save(); tray.Visible = false; tray.Dispose(); ExitThread(); }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
#if SHEET
        // Entwicklungshilfe: Bogen mit allen Figuren und das Programmsymbol erzeugen
        using (var sheet = new Bitmap(850, 80 * Species.All.Count))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.FromArgb(32, 32, 32)); g.FillRectangle(Brushes.Gainsboro, 510, 0, 9999, 9999);
            for (int i = 0; i < Species.All.Count; i++)
                for (int c = 0; c < 5; c++)
                    g.DrawImageUnscaled(Art.ToBitmap(Art.Pet(Species.All[i], 16, c == 4 ? -1 : 1, c == 2 ? 3 : c == 1 ? 1 : 0, c == 1 || c == 2, c == 3, c == 3, false, 0, " nfzh"[c]), 5, 0), c * 170, i * 80);
            sheet.Save(args[0]);
        }
        using (var big = new Bitmap(256, 256))
        using (var ms = new MemoryStream())
        {
            using (var g = Graphics.FromImage(big))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(App.Portrait(Species.Find("cat")), new Rectangle(11, 11, 234, 234));
            }
            big.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            using (var w = new BinaryWriter(File.Create(args[1])))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)1);
                w.Write(0); w.Write((short)1); w.Write((short)32); w.Write((int)ms.Length); w.Write(22);
                w.Write(ms.ToArray());
            }
        }
#else
        bool first;
        using (new Mutex(true, "TaskbarPals_SingleInstance", out first))
        {
            if (!first) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new App());
        }
#endif
    }
}
