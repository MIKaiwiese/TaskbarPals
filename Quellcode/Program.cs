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
[assembly: AssemblyVersion("1.7.0.0")]     // bei jedem GitHub-Release erhoehen, Tag dann z. B. v1.1.0

enum Act { Idle, Walk, Run, Sit, Sleep, Eat, Happy }

class Pet
{
    public Species Kind; public string Name;
    public double X, Food = 80, Joy = 80;      // X = Mitte in Bildschirm-Pixeln
    public int Dir = 1; public Act Act = Act.Idle;
    public double Left = 1, Clock, Speed, EmoteLeft, Cool; public char Emote = ' ';
    public const double GrowTime = 30 * 60;
    public double Age = 99999, BreedCool;      // Alter in Sekunden, Babys wachsen 30 Minuten
    public string Parents = ""; public int Id;                    // Id: Nummer im Familienbuch, 0 = noch keine
    public int Level = 1; public double Xp, Hp, HitT, LungeT;     // Abenteuerwerte
    public string Wield; public double WieldT;                     // Waffe der gerade benutzten Attacke, so lange noch zu sehen
    public readonly Status St = new Status();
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
    public string[] Gear = new string[4];     // Kopf, Gesicht, Hals, Waffe
    public string GearKey { get { return string.Join("|", Gear); } }
    public int Home, GoingHome;                // 0 draussen, 1 im Haus aus eigenem Antrieb, 2 vom Spieler hineingesetzt (bleibt)
    public int Defuse, Gang; public char Band = ' ';              // Bomben entschaerfen (0 = kann es nicht, bis 5); Nummer und Farbe der Gang
    public double Life = 100, Back, Ice, Air, VX, VY;             // Gefecht: Leben, Sekunden bis zur Rueckkehr, eingefroren, Hoehe und Schwung nach einem Treffer
    public int Side; public Pet Strike;                           // Seite im laufenden Gefecht (0 = nicht dabei), Ziel im Nahkampf
    public string[] Shown { get { if (Band == ' ' || Gear[2] != null) return Gear; var g = (string[])Gear.Clone(); g[2] = "band:" + Band; return g; } }      // Halstuch der Gang, wenn der Hals frei ist
    public double HomeLeft;                    // so lange bleibt es noch, wenn es selbst hineingegangen ist

    public void Do(Act a, double seconds) { Act = a; Left = seconds; Clock = 0; }
    public void Show(char e, double seconds) { Emote = e; EmoteLeft = seconds; }
    public string Mood { get { return Cryo.On ? "im Kryoschlaf" : Side > 0 ? "im Gefecht" : (Home > 0 ? "im Haus, " : "") + (Food < 25 ? "hungrig" : Act == Act.Sleep ? "schläft" : Joy < 25 ? "gelangweilt" : Joy > 75 ? "glücklich" : "zufrieden"); } }
}

class Item
{
    public bool Ball; public double X, H, VX, VY, Life; public int Kicks, Eaten; public FoodDef Treat; public ToyDef Toy = ToyDef.All[0]; public Overlay Win = new Overlay();
}

partial class App : ApplicationContext
{
    readonly List<Pet> pets = new List<Pet>();
    readonly List<Item> items = new List<Item>();
    readonly Random rnd = new Random();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new PetMenu();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
    double last, saveIn = 60; int tick; bool hidden, onlyFree, visible; int size;   // size 0 = automatisch
    Pet menuFor; bool houseMenu;
    const double StarveTime = 30 * 60;         // so lange ueberlebt ein Tier mit 0 % Futter
    readonly List<Adventure> advs = new List<Adventure>();     // alle laufenden Abenteuer
    Adventure view, called;                    // view: gerade auf der Leiste zu sehen, null = zu Hause. called: hat zuletzt um einen Zug gebeten
    bool viewAdv { get { return view != null; } }
    const int MaxPets = 20, MaxQuests = 9;
    int breedMax = 20;                         // Nachwuchs nur bis zu dieser Zahl, von Hand geht es bis MaxPets
    int BreedLimit { get { return Math.Min(MaxPets, breedMax); } }
    int Population { get { return pets.Count(p => p.Alive || p.Back > 0) + advs.Sum(a => a.Party.Count); } }      // voruebergehend Ausgeschaltete zaehlen mit
    bool cannibal, breed = true; double huntIn = 30, birthIn = 90;
    bool manual, choosing, frozen;             // manual: Kaempfe selbst steuern, choosing: Auswahlfenster ist offen
    IEnumerable<Pet> Living { get { return pets.Where(p => p.Alive); } }

#if SHEET
    static string Dir = "test-save";           // Tests duerfen den echten Spielstand nie anfassen
#else
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TaskbarPals");
#endif
    static string SaveFile { get { return Path.Combine(Dir, "pals.txt"); } }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public App()
    {
        Taskbar.Update(false);
        Taskbar.WatchButtons();
        Load();
        if (!File.Exists(SaveFile)) { AddPet(Species.Find("cat"), null); AddPet(Species.Find("dog"), null); }
        tray.Text = "TaskbarPals"; tray.ContextMenuStrip = menu; InitMenu();
        SetIcon();
        tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) SwitchNext(); };
        tray.BalloonTipClicked += (s, e) => { if (called != null && called.Paused && advs.Contains(called)) Switch(called); };
        AdvView.Home = SwitchNext; AdvView.Away = SwitchNext;
        Farm.Clicked = b =>
        {
            if (b == MouseButtons.Right) { menuFor = null; houseMenu = true; BuildHouse(); menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveRight); Native.SetForegroundWindow(menu.Handle); }
            else { var inside = Inside; if (inside.Count > 0) { Farm.NextFace(); Sounds.Play("door"); } }
        };
        AdvView.Menu = () => { Build(null); menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveRight); Native.SetForegroundWindow(menu.Handle); };
        tray.Visible = true;
        menu.Opening += (s, e) => { if (menuFor == null && !houseMenu) Build(null); e.Cancel = false; };
        menu.Closed += (s, e) => { menuFor = null; houseMenu = false; menuClosed = DateTime.UtcNow; tick = 5; };      // tick 5: gleich im naechsten Takt alles wieder nach vorn
        timer.Interval = 33; timer.Tick += (s, e) => Step(); timer.Start();
        Updater.Cleanup();
        var soon = new System.Windows.Forms.Timer { Interval = 20000 };      // kurz nach dem Start still nach Updates schauen
        soon.Tick += (s, e) => { soon.Stop(); soon.Dispose(); if (Updater.Repo != "") CheckUpdate(false); };
        soon.Start();
        updateTimer.Tick += (s, e) => { if (Updater.Repo != "") CheckUpdate(false); }; updateTimer.Start();
        BarButtons.Update = InstallUpdate;
        SystemEvents.SessionEnding += (s, e) => Save();
    }

    int Scale()
    {
        int h = Math.Max(24, Taskbar.Bounds.Height);
        int max = Math.Max(1, h / 14);
        return Math.Max(1, Math.Min(max, size == 0 ? (int)Math.Round(h / 20.0) : size == 1 ? h / 24 : max));
    }

    // Offenes Menue samt aufgeklappter Untermenues wieder ganz nach oben, nachdem die Tiere hochgeholt wurden
    static void OnTop(ToolStripDropDown d)
    {
        if (d == null || !d.Visible) return;
        Native.SetWindowPos(d.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
        foreach (ToolStripItem i in d.Items)
        {
            var m = i as ToolStripDropDownItem;
            if (m != null && m.HasDropDownItems && m.DropDown.Visible) OnTop(m.DropDown);
        }
    }

    // ---------- Simulation ----------
    void Step()
    {
        double now = watch.Elapsed.TotalSeconds, dt = Math.Min(.1, now - last); last = now; tick++;
        if (tick % 6 == 1) { bar = Taskbar.Update(onlyFree, BarButtons.Side, BarButtons.Reserve); visible = bar && !hidden; }
        if ((saveIn -= dt) < 0) { saveIn = 60; Save(); }
        StepCryo();
        StepAdventures();
        bool home = visible && !viewAdv;
        // Regelmaessig wieder ueber die Taskleiste holen, auch waehrend ein Menue offen ist. Hat sie sich gerade davorgeschoben: sofort
        bool raise = tick % 6 == 0 || visible && Native.Covered();
        if (visible)
        {
            int s = Scale();
            foreach (var i in items.ToList()) StepItem(i, dt, s);
            if (!Cryo.On) { huntIn -= dt; birthIn -= dt; }
            foreach (var p in pets.ToList()) StepPet(p, dt, s);
            StepAirdrop(dt, s, home); StepWar(dt, s, home); StepPlants(dt, s); StepRoam(dt);
            if (!Cryo.On) Meet(s);
            if (home)
            {
                int part = pets.Count > 40 ? 2 : 1;      // sehr viele Tiere: jedes nur jeden zweiten Takt
                for (int i = tick % part; i < pets.Count; i += part) if (pets[i].Home == 0) DrawPet(pets[i], s);
                Native.FlushMoves();
                foreach (var i in items) DrawItem(i, s);
            }
        }
        if (!home) { Scene.Hide(); Farm.Hide(); }
        foreach (var p in pets) p.Win.SetShown(home && p.Home == 0);
        foreach (var i in items) i.Win.SetShown(home);
        if (visible && viewAdv) { AdvView.Note = advs.Count > 1 ? " (" + (advs.IndexOf(view) + 1) + "/" + advs.Count + ")" : ""; AdvView.Draw(view, Scale(), raise); } else AdvView.Hide();
        BattlePanel.Update(view, visible && viewAdv && !Cryo.On && !menu.Visible, AdvView.HeroScreenX(Scale()));
        bool alert = advs.Any(a => a.Paused);
        if (home && advs.Count > 0) AdvView.DrawSign(Scale(), false, alert); else AdvView.HideSign();
        if (home && raise)      // Windows holt die Leiste beim Anklicken nach vorn, auch bei jedem Rechtsklick
        {
            var mine = pets.Select(p => p.Win).Concat(items.Select(i => i.Win)).Where(w => w.Showing).Select(w => w.Handle).ToList();
            if (tick == 6 || Native.AnyBelow(Native.FindWindow("Shell_TrayWnd", null), new HashSet<IntPtr>(mine))) Native.RaiseAll(mine);
            if (advs.Count > 0) AdvView.DrawSign(Scale(), true, alert);
        }
        DrawAirdrop(Scale(), home, raise); DrawWar(Scale(), home, raise);
        if (!home) DrawPlants(Scale(), false, IntPtr.Zero, false);
        if (home)
        {
            // Haus und Landschaft liegen direkt unter dem untersten sichtbaren Tier. Ein Tier im Haus ist versteckt:
            // unter ein verstecktes Fenster gelegt, wuerden Haus und Wiese hinter der Taskleiste verschwinden.
            var anchor = pets.FirstOrDefault(p => p.Home == 0);
            var lowest = anchor != null ? anchor.Win.Handle : items.Count > 0 ? items[0].Win.Handle : IntPtr.Zero;
            Scene.Draw(dt, Scale(), lowest, raise);
            Farm.Draw(Scale(), Inside, Population, dt, lowest, raise);       // vor der Landschaft, hinter den Tieren
            DrawPlants(Scale(), true, lowest, raise);
        }
        BarButtons.Draw(bar, raise);         // auch bei versteckten Tieren da, sonst kaeme man nicht mehr ans Menue
        if (raise && menu.Visible) OnTop(menu);      // das Menue selbst bleibt ueber allem
    }
    bool bar;                                // die Taskleiste selbst ist zu sehen

    void StepCryo()
    {
        Cryo.On = Cryo.Active(DateTime.Now);
        if (Cryo.On == frozen) return;
        frozen = Cryo.On;
        if (frozen)
        {
            EndWar(-1, true);
            foreach (var p in pets) { p.Prey = null; p.Emote = ' '; }
            tray.ShowBalloonTip(6000, "Kryoschlaf", "Die Tiere schlafen eingefroren, " + Cryo.Until + ".", ToolTipIcon.Info);
        }
        else foreach (var p in Living) { p.Do(Act.Happy, 2); p.Show('!', 2); }
        Sounds.Play("ice"); Save();
    }

    // ---------- Abenteuer ----------
    void Switch(Adventure to)                // null = nach Hause
    {
        if (to != null && Taskbar.Free.IsEmpty)
        {
            tray.ShowBalloonTip(5000, "Zu wenig Platz", "Auf der Taskleiste ist nicht genug freie Fläche für das Abenteuer.", ToolTipIcon.Info);
            to = null;
        }
        view = to; tick = 5;      // Fensterreihenfolge sofort neu setzen
    }

    // Reihum: zu Hause, erstes Abenteuer, zweites ... Von zu Hause aus zuerst dorthin, wo ein Kampf wartet
    void SwitchNext()
    {
        if (view == null) Switch(advs.Find(a => a.Paused) ?? advs.FirstOrDefault());
        else { int i = advs.IndexOf(view) + 1; Switch(i < advs.Count ? advs[i] : null); }
    }

    void StartAdventure()
    {
        List<Pet> team; QuestDef quest;
        var able = Living.Where(p => !p.Baby).ToList();
        if (choosing || advs.Count >= MaxQuests || able.Count == 0) return;
        choosing = true;
        try { if (!AdvForms.Choose(able, ref manual, out team, out quest)) return; } finally { choosing = false; }
        team.RemoveAll(p => !p.Alive || !pets.Contains(p));         // waehrend der Auswahl kann zu Hause etwas passiert sein
        if (team.Count > 0) Begin(team, quest);
    }

    void Begin(List<Pet> team, QuestDef quest, bool own = false)      // own: die Tiere wollten selbst los
    {
        var a = new Adventure { Quest = quest, Seed = rnd.Next(1, 1000000), Own = own };
        foreach (var p in team) SendAway(p, a);
        foreach (var p in team) p.Hp = Adventure.MaxHp(p);
        advs.Add(a);
        a.Say((own ? "Auf eigene Faust: " : "Aufbruch: ") + quest.Title + " mit " + string.Join(", ", team.Select(p => p.Name)));
        if (own) tray.ShowBalloonTip(6000, "Auf eigene Faust!", string.Join(", ", team.Select(p => p.Name)) + (team.Count == 1 ? " zieht" : " ziehen") + " los: " + quest.Title, ToolTipIcon.Info);
        else Switch(a);
        Save();
    }

    void SendAway(Pet p, Adventure a)
    {
        if (p.Meal != null) { Drop(p.Meal); p.Meal = null; }
        p.Prey = null; p.Dragging = false; foreach (var q in pets) if (q.Prey == p) q.Prey = null;
        p.Home = p.GoingHome = 0; Retire(p); p.Ice = p.Air = p.VX = p.VY = 0;
        pets.Remove(p); p.Win.SetShown(false); p.Emote = ' '; a.Party.Add(p);
    }

    void StepAdventures()
    {
        if (view != null && (Taskbar.Free.IsEmpty || !advs.Contains(view))) view = null;
        if (advs.Count == 0) return;
        Adventure.Several = advs.Count > 1;
        var now = DateTime.UtcNow; var left = new double[advs.Count]; bool longer = false;
        for (int i = 0; i < advs.Count; i++)
        {
            var a = advs[i];
            // Kryoschlaf zaehlt nicht, auch wenn der Rechner dabei aus war
            double el = Cryo.On ? 0 : Math.Max(0, (now - a.Last - Cryo.Frozen(a.Last.ToLocalTime(), now.ToLocalTime())).TotalSeconds);
            left[i] = el = Math.Min(8 * 3600, el); a.Last = now;
            a.Rush = el > 5;                                         // Rechner war aus oder im Standby: Zeit nachholen
            if (el > 120) { longer = true; a.Ups = a.Finds = a.Wins = 0; }
            a.Quiet = a.Rush || a != view || !visible;
            a.Sound = id => { if (!a.Quiet && (Sounds.Mode == 2 || manual && Sounds.Mode == 1)) Sounds.Play(id); };
            a.Ask = manual && !a.Rush && !a.Own;
        }
        // Reihum in kleinen Schritten, damit das Tagebuch auch beim Nachholen in der richtigen Reihenfolge bleibt
        for (bool more = true; more;)
        {
            more = false;
            for (int i = 0; i < advs.Count; i++)
            {
                var a = advs[i]; if (left[i] <= 0 || a.Done) continue;
                double d = Math.Min(left[i], a.Rush ? .25 : .05); left[i] -= d; a.Lag = left[i]; a.Step(d); more = true;
            }
        }
        if (Cryo.On) return;
        foreach (var a in advs)
            if (a.Paused && a != view && a.Alerted != a.Turn)
            {
                a.Alerted = a.Turn; called = a; Sounds.Play("ball");
                tray.ShowBalloonTip(8000, "Kampf! " + a.Waiting.Name + " ist am Zug", a.Quest.Title + ": Klicke hier, um eine Attacke zu wählen.", ToolTipIcon.Info);
            }
        if (longer && advs.Any(a => !a.Done)) tray.ShowBalloonTip(8000, advs.Count == 1 ? "Das Abenteuer ging weiter" : "Die Abenteuer gingen weiter", advs.Sum(a => a.Wins) + " Kämpfe gewonnen, " + advs.Sum(a => a.Finds) + " Funde, " + advs.Sum(a => a.Ups) + " Stufenaufstiege.", ToolTipIcon.Info);
        foreach (var a in advs.Where(x => x.Done).ToList()) EndAdventure(a, true);
    }

    void EndAdventure(Adventure a, bool won)
    {
        advs.Remove(a); if (view == a) view = null;
        if (called == a) called = null;
        tick = 5;
        foreach (var p in a.Party)
        {
            p.Food = Math.Max(p.Food, 70); p.Joy = 100; p.Starve = 0; p.Cool = 5; p.HitT = p.LungeT = 0; p.Life = 100;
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
        if (Cryo.On) { p.Clock += dt; Clamp(p, s); return; }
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
        if (p.Home > 0)
        {
            p.Joy = Math.Min(100, p.Joy + dt * 100 / (3 * 3600));         // drinnen ist es gemuetlich
            if (!Farm.On || p.Home == 1 && ((p.HomeLeft -= dt) < 0 || p.Food < 20)) Leave(p);
            else if (p.Act != Act.Sleep && Farm.Night) p.Do(Act.Sleep, 600);
            else if (p.Act == Act.Sleep && !Farm.Night) p.Do(Act.Idle, 600);
            return;
        }
        double min = Taskbar.Walk.Left + 11 * s, max = Taskbar.Walk.Right - 11 * s;
        if (p.Dragging) { p.X = Math.Max(min, Math.Min(max, p.X)); p.Air = p.VX = p.VY = 0; return; }
        if (p.Air > 0 || p.VY > 0) { StepAir(p, dt, s, min, max); return; }
        if (p.Ice > 0) { if ((p.Ice -= dt) <= 0) p.Do(Act.Idle, 1); return; }
        if (p.Side > 0) { StepFighter(p, dt, s, min, max); return; }

        // Heimweg zuerst, dann Jagd, dann Futter und Ball
        var hunter = pets.Find(q => q.Prey == p);
        if (p.GoingHome > 0)
        {
            double gap = Farm.DoorX - p.X;
            if (!Farm.Shown || Math.Abs(gap) < 3 * s) { Enter(p, p.GoingHome == 2); return; }
            Go(p, Math.Sign(gap), p.GoingHome == 2 || Scene.Weather > 0); p.Left = 1;
        }
        else if (p.Prey != null) Hunt(p, dt, s);
        else if (hunter != null && p.Act != Act.Sleep && p.Act != Act.Eat) { Go(p, p.X < hunter.X ? -1 : 1, true); p.Left = 1; p.Speed = 36; p.Show('!', .3); }
        else if (p.Act != Act.Eat && p.Meal != null)
        {
            double gap = p.Meal.X - p.X;
            if (Math.Abs(gap) > 11 * s) { Go(p, Math.Sign(gap), true); p.Left = 1; }
            else if (p.Meal.H <= 0) { p.Dir = gap < 0 ? -1 : 1; p.Do(Act.Eat, 2.5); Sounds.Play("eat"); }
        }
        else if (p.Act != Act.Eat && p.Act != Act.Sleep)
        {
            var ball = items.Find(i => i.Ball); var box = crates.Find(c => c.Finder == p); var veg = plants.Find(q => q.Eater == p);
            if (box != null && box.Bomb)
            {
                double gap = box.X - p.X;
                if (Math.Abs(gap) > 11 * s) { Go(p, Math.Sign(gap), true); p.Left = 1; p.Speed = 70; }
                else { p.Dir = gap < 0 ? -1 : 1; if (box.H <= 0 && box.Work == 0) box.Work = .01; if (p.Act != Act.Sit) p.Do(Act.Sit, 3); }
            }
            else if (box != null)
            {
                double gap = box.X - p.X;
                if (Math.Abs(gap) > 10 * s) { Go(p, Math.Sign(gap), true); p.Left = 1; }
                else { p.Dir = gap < 0 ? -1 : 1; Open(box, p); }
            }
            else if (veg != null && ball == null)
            {
                double gap = veg.X - p.X;
                if (Math.Abs(gap) > 10 * s) { Go(p, Math.Sign(gap), p.Food < 25); p.Left = 1; } else { p.Dir = gap < 0 ? -1 : 1; Pluck(veg, p); }
            }
            else if (ball != null)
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
        if (p.Home > 0) { p.Home = 0; if (Farm.Shown) p.X = Farm.DoorX; }
        p.GoingHome = 0; Retire(p); p.Air = p.VX = p.VY = p.Ice = 0;
        p.Dead = cause + " am " + DateTime.Now.ToString("dd.MM.yyyy");
        p.Dragging = false; p.Do(Act.Idle, 1); p.Show('g', 6);
        var graves = pets.Where(q => !q.Alive && q.Back <= 0).ToList();
        if (graves.Count > 12) { var old = graves.First(q => q != p); pets.Remove(old); old.Win.Dispose(); }
        Save();
    }

    // Satte Tiere jagen hoechstens alle 5 Minuten, hungrige jede Minute
    bool StartHunt(Pet p)
    {
        if (!cannibal || huntIn > (p.Food < 50 ? 0 : -240) && !firstHunt || huntIn > 0 || items.Count > 0 || pets.Exists(q => q.Prey != null)) return false;
        var prey = Living.Where(q => q != p && !q.Dragging && q.Home == 0 && q.Side == 0 && (q.Gang == 0 || q.Gang != p.Gang)).OrderBy(q => Math.Abs(q.X - p.X)).FirstOrDefault();
        if (prey == null) return false;
        firstHunt = false; huntIn = 60; p.Prey = prey; p.HuntLeft = 40; Sounds.Play(p.Kind.Id);
        return true;
    }
    bool firstHunt = true;

    void Hunt(Pet p, double dt, int s)
    {
        var prey = p.Prey; double gap = prey.X - p.X;
        if (!cannibal || !prey.Alive || prey.Dragging || prey.Home > 0 || prey.Side > 0 || (p.HuntLeft -= dt) < 0) { p.Prey = null; p.Do(Act.Idle, 2); return; }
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
        bool fan = ball.Toy.Loves(p.Kind); p.Cool = .8; p.Joy = Math.Min(100, p.Joy + (fan ? 12 : 6)); if (fan) p.Show('h', 1);
        if (++ball.Kicks > 5)
        {
            Drop(ball); Sounds.Play(ball.Toy.Snack > 0 ? "eat" : "win");
            foreach (var q in Living) if (q.Act != Act.Sleep && q.Act != Act.Eat) { q.Do(Act.Happy, 1.5); q.Show('h', 2); }
            if (ball.Toy.Snack > 0) { p.Food = Math.Min(100, p.Food + ball.Toy.Snack); Bubble(p.X, p.Name + " frisst die Wurst auf!"); }
        }
        else { ball.VX = p.Dir * (90 + rnd.Next(120)) * s; ball.VY = (60 + rnd.Next(40)) * s * (ball.Toy.Weight < 1 ? .6 : 1); Sounds.Play(ball.Toy.Sound); }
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
        if (Farm.Shown && p.Food >= 25)
        {
            int chance = Farm.Night ? 22 : Scene.Weather > 0 ? 12 : 3;     // nachts zum Schlafen, bei Regen und Schnee ins Trockene, sonst ab und zu
            if (rnd.Next(100) < chance) { p.GoingHome = 1; p.Show(Farm.Night ? 'z' : 'n', 2); Go(p, Math.Sign(Farm.DoorX - p.X), false); p.Left = 1; return; }
        }
        int r = rnd.Next(100);
        if (p.Food < 25 && rnd.Next(3) == 0) p.Show('f', 3);
        if (r < 52) { p.Do(Act.Walk, 3 + rnd.NextDouble() * 10); Go(p, rnd.Next(2) * 2 - 1, false); }
        else if (r < 60) { p.Do(Act.Run, 1 + rnd.NextDouble() * 3); Go(p, rnd.Next(2) * 2 - 1, true); }
        else if (r < 80) { p.Do(Act.Idle, 2 + rnd.NextDouble() * 4); if (rnd.Next(4) == 0) { p.Show('n', 2); Sounds.Ambient(p.Kind.Id); } }
        else if (r < 93) p.Do(Act.Sit, 4 + rnd.NextDouble() * 8);
        else p.Do(Act.Sleep, 20 + rnd.NextDouble() * 40);
    }

    static bool CanMeet(Pet p) { return p.Alive && p.Home == 0 && p.GoingHome == 0 && p.Prey == null && p.Cool <= 0 && !p.Dragging && p.Side == 0 && p.Ice <= 0 && p.Air <= 0 && (p.Act == Act.Walk || p.Act == Act.Idle || p.Act == Act.Sit); }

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
                a.Joy = Math.Min(100, a.Joy + 4); b.Joy = Math.Min(100, b.Joy + 4); TryGang(a, b);
                if (e == 'h' && !CloseKin(KinOf(a), KinOf(b))) Flirt(a, b);
                if (TryBirth(a, b)) return;
            }
    }

    bool TryBirth(Pet a, Pet b)
    {
        if (!breed || birthIn > 0 || Population >= BreedLimit) return false;
        foreach (var q in new[] { a, b }) if (q.Baby || q.BreedCool > 0 || q.Food < 50 || q.Joy < 50) return false;
        birthIn = 300; a.BreedCool = b.BreedCool = 900;
        Pet from = rnd.Next(2) == 0 ? a : b;                    // Art von einem Elternteil, Farbe gemischt von beiden
        string name = a.Name.Substring(0, (a.Name.Length + 1) / 2) + b.Name.Substring((b.Name.Length + 1) / 2).ToLower();
        var taken = new HashSet<string>(Everyone.Select(q => q.Name)); string plain = name; for (int i = 2; taken.Contains(name); i++) name = plain + " " + i;      // Geschwister sollen verschieden heissen
        var k = AddPet(from.Kind, name);
        k.X = (a.X + b.X) / 2; k.Age = 0; k.Parents = a.Name + " und " + b.Name; k.Cool = 40;
        k.Main = Mix(a.Look.A, b.Look.A);
        k.Pattern = a.Pattern.IsEmpty || b.Pattern.IsEmpty ? from.Pattern : Mix(a.Pattern, b.Pattern);
        Bear(k, a, b);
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
        i.VY -= 260 * s * dt * (i.Ball ? i.Toy.Weight : 1); i.H += i.VY * dt; i.X += i.VX * dt;
        if (i.H <= 0) { i.H = 0; i.VY = i.Ball && i.VY < -25 * s ? -i.VY * i.Toy.Bounce : 0; i.VX *= .8; }
        double top = Math.Max(0, Taskbar.Bounds.Height - 7 * s);      // bleibt immer innerhalb der Leiste
        if (i.H > top) { i.H = top; i.VY = Math.Min(0, i.VY); }
        double min = Taskbar.Walk.Left + 4 * s, max = Taskbar.Walk.Right - 4 * s;
        if (i.X < min) { i.X = min; i.VX = Math.Abs(i.VX); }
        if (i.X > max) { i.X = max; i.VX = -Math.Abs(i.VX); }
    }

    void Drop(Item i) { items.Remove(i); i.Win.Dispose(); }

    // ---------- Zeichnen ----------
    static readonly Dictionary<string, Bitmap> sprites = new Dictionary<string, Bitmap>();      // fertige Bilder, sonst wird es mit vielen Tieren zaeh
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
        if ((Cryo.On || p.Ice > 0) && p.Alive) { DrawFrozen(p, s, h, rows); return; }
        bool air = p.Alive && !lying && !p.Dragging && p.Act != Act.Eat && (p.Kind.Fly == 2 || p.Kind.Fly == 1 && p.Act == Act.Run);
        if (!p.Alive) { kind = Species.Grave; dir = 1; moving = lying = shut = squash = false; frame = (int)(p.Clock * 2) % 2; }
        else
            if (p.Dragging) lift = 2;
        else if (air) { lift = 4 + (int)Math.Round(Math.Sin(p.Clock * 3.3) * 2); frame = (int)(p.Clock * (p.Kind.Id == "fish" ? 5 : 9)) % 4; squash = false; }
        else if (p.Act == Act.Happy) lift = (int)Math.Round(Math.Abs(Math.Sin(p.Clock * 7)) * 3);
        else if (moving && p.Kind.Legs == 0) lift = (int)Math.Round(Math.Abs(Math.Sin(p.Clock * (p.Act == Act.Run ? 11 : 6))) * 3);
        lift = Math.Max(0, Math.Min(lift, rows - 14));
        char emote = p.Emote;
        var gear = p.GearKey + p.Band;
        string key = string.Join(",", kind.Id, dir, frame, moving, lying, shut, squash, lift, emote, s, h, air, gear);
        p.Win.Draw(key, () => Sprite(key, () => Art.ToBitmap(Art.Pet(kind, rows, dir, frame, moving, lying, shut, squash, lift, emote, air, p.Alive ? p.Shown : null), s, h)),
            (int)p.X - Art.W * s / 2, Taskbar.Bounds.Top - (int)p.Air, true, true);
        p.Win.ClickThrough(!p.Dragging && Taskbar.OverButtons(p.X - 10 * s, p.X + 10 * s));
    }

    static Bitmap Sprite(string key, Func<Bitmap> make)
    {
        Bitmap b;
        if (sprites.TryGetValue(key, out b)) return b;
        if (sprites.Count > 1500) { foreach (var x in sprites.Values) x.Dispose(); sprites.Clear(); }
        return sprites[key] = make();
    }

    // Eingefroren in einer Eiskapsel, ab und zu wandert ein Glitzern darueber
    void DrawFrozen(Pet p, int s, int h, int rows)
    {
        int glint = (int)((p.Clock + p.X) * 5) % 60; if (glint > 22) glint = -1;
        string key = string.Join(",", "ice", p.Look.Id, p.Dir, s, h, glint, p.GearKey, p.Band);
        p.Win.Draw(key, () => Sprite(key, () => Art.ToBitmap(Art.Freeze(Art.Pet(p.Look, rows, p.Dir, 0, false, true, true, false, 1, ' ', false, p.Shown), glint), s, h)),
            (int)p.X - Art.W * s / 2, Taskbar.Bounds.Top - (int)p.Air, true, true);
        p.Win.ClickThrough(!p.Dragging && Taskbar.OverButtons(p.X - 10 * s, p.X + 10 * s));
    }

    void DrawItem(Item i, int s)
    {
        i.Win.Draw(i.Eaten + "," + s + (i.Ball ? i.Toy.Id : i.Treat == null ? "" : i.Treat.Id), () => Art.ToBitmap(Art.Item(i.Ball ? i.Toy.Art : i.Treat != null ? i.Treat.Art : Art.Food, i.Eaten), s, 0),
            (int)i.X - 7 * s / 2, Taskbar.Bounds.Bottom - 7 * s - (int)i.H);
        i.Win.ClickThrough(true);
    }

    // ---------- Aktionen ----------
    // Neues Tier mit einem Namen, den noch keines hat
    Pet NewPet(Species k)
    {
        string name = k.DefaultName; var taken = new HashSet<string>(Everyone.Select(q => q.Name));
        for (int i = 2; taken.Contains(name); i++) name = k.DefaultName + " " + i;
        return AddPet(k, name);
    }
    void AddOne(Species k)
    {
        if (Population >= MaxPets) return;
        NewPet(k).Show('!', 2); Sounds.Play(k.Id); Save();
    }
    void AddRandom(int count)
    {
        if (Population >= MaxPets) { tray.ShowBalloonTip(4000, "Volles Haus", "Mehr als " + MaxPets + " Tiere passen nicht auf die Leiste.", ToolTipIcon.Info); return; }
        for (int i = 0; i < count; i++) AddOne(Species.All[rnd.Next(Species.All.Count)]);
    }

    Pet AddPet(Species k, string name)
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
        p.Win.MouseCaptureChanged += (s, e) =>
        {
            if (!p.Dragging) return;
            p.Dragging = false; p.Do(Act.Idle, 1.5);
            if (p.Alive && Farm.Over(p.X)) Enter(p, true);          // aufs Haus gezogen: hinein damit
        };
        pets.Add(p);
        return p;
    }

    // ---------- Bauernhaus ----------
    List<Pet> Inside { get { return pets.Where(p => p.Alive && p.Home > 0).ToList(); } }

    void Enter(Pet p, bool keep)
    {
        if (p.Meal != null) { Drop(p.Meal); p.Meal = null; }
        p.Prey = null; foreach (var q in pets) if (q.Prey == p) q.Prey = null;
        p.Home = keep ? 2 : 1; p.GoingHome = 0; p.Emote = ' ';
        p.HomeLeft = 60 * (Farm.Night ? 20 + rnd.Next(25) : Scene.Weather > 0 ? 3 + rnd.Next(6) : 1 + rnd.Next(3));
        p.Do(Farm.Night ? Act.Sleep : Act.Idle, 600); p.Win.SetShown(false);
        Farm.OpenDoor(); if (Farm.Shown) Sounds.Play("door");
        Save();
    }

    void Leave(Pet p)
    {
        if (p.Home == 0) return;
        p.Home = p.GoingHome = 0; p.Cool = 10;
        if (Farm.Shown) { p.X = Farm.DoorX; Farm.OpenDoor(); }
        p.Do(Act.Walk, 2 + rnd.NextDouble() * 3); Go(p, 1, false); p.Show('n', 2);
        Save();
    }

    void SendHome(Pet p)
    {
        if (!p.Alive || p.Home > 0) return;
        if (!Farm.Shown) Enter(p, true); else { p.GoingHome = 2; p.Show('!', 1.5); }
    }


    void Stroke(Pet p) { if (!p.Alive || Cryo.On) return; Sounds.Play(p.Kind.Id); p.Joy = Math.Min(100, p.Joy + 8); p.Show('h', 1.8); if (p.Act != Act.Eat) p.Do(Act.Happy, 1.3); }

    void Feed(Pet p) { Feed(p, null); }

    void Feed(Pet p, FoodDef treat, bool free = false)      // free: nicht aus dem Vorrat
    {
        if (p.Meal != null || !p.Alive || Cryo.On || !pets.Contains(p)) return;
        if (treat != null && !free) { if (Bag.Count(Bag.Foods, treat.Id) < 1) return; Bag.Foods[treat.Id]--; Save(); }
        if (p.Home > 0)          // im Haus wird am Tisch gegessen
        {
            p.Food = Math.Min(100, p.Food + (treat == null ? 35 : treat.Fill)); p.Joy = Math.Min(100, p.Joy + (treat == null ? 5 : treat.Joy));
            if (treat != null) Adventure.GainXp(p, treat.Xp);
            Sounds.Play("eat"); return;
        }
        int s = Scale();
        double off = (18 + rnd.Next(30)) * s * (rnd.Next(2) * 2 - 1), x = p.X + off;
        if (x < Taskbar.Walk.Left + 20 * s || x > Taskbar.Walk.Right - 20 * s) x = p.X - off;
        p.Meal = new Item { Treat = treat, X = x, H = Taskbar.Bounds.Height };
        items.Add(p.Meal); Sounds.Play("drop");
        p.Show('!', 1);
    }

    void Throw(ToyDef toy = null)              // null = irgendetwas
    {
        var live = Living.Where(q => q.Home == 0).ToList();
        if (live.Count == 0 || items.Exists(i => i.Ball)) return;
        int s = Scale(); var p = live[rnd.Next(live.Count)];
        foreach (var q in live) if (q.Act == Act.Sleep) q.Do(Act.Idle, 1);
        toy = toy ?? Pick(ToyDef.All);
        items.Add(new Item { Ball = true, Toy = toy, X = p.X, H = 10 * s, VX = p.Dir * 170 * s, VY = 70 * s }); Sounds.Play(toy.Sound);
    }

    void Remove(Pet p)
    {
        if (p.Meal != null) Drop(p.Meal);
        foreach (var q in pets) if (q.Prey == p) q.Prey = null;
        var gone = KinOf(p); if (gone.Gone == "") gone.Gone = "ausgezogen am " + DateTime.Now.ToString("dd.MM.yyyy");
        Retire(p); pets.Remove(p); p.Win.Dispose(); CleanGangs(); Save();
    }

    static readonly Dictionary<string, Bitmap> portraits = new Dictionary<string, Bitmap>();
    public static Bitmap Portrait(Species k, string[] gear = null)
    {
        Bitmap b; string key = k.Id + (gear == null ? "" : "|" + string.Join("|", gear));
        if (!portraits.TryGetValue(key, out b))
        {
            int rows = gear != null && gear[0] != null ? 18 : 15;       // Platz fuer den Hut
            using (var full = Art.ToBitmap(Art.Pet(k, rows, 1, 0, false, false, false, false, 0, ' ', false, gear), 2, 0))
                portraits[key] = b = full.Clone(new Rectangle(30, 0, 26, 26), full.PixelFormat);
        }
        return b;
    }

    // ---------- Ausruestung ----------
    IEnumerable<Pet> Everyone { get { return pets.Concat(advs.SelectMany(a => a.Party)); } }
    int Spare(GearDef g, Pet except) { return Bag.Count(Bag.Gear, g.Id) - Everyone.Count(q => q != except && q.Gear.Contains(g.Id)); }

    void SetIcon()
    {
        IntPtr h = Portrait(Species.Find("cat")).GetHicon();
        using (var i = Icon.FromHandle(h)) tray.Icon = (Icon)i.Clone();
        // Handle bleibt bis zum Programmende bestehen, Clone() teilt es sich
    }

    static string Ask(string old, string title = "Neuer Name", int max = 24)
    {
        using (var f = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true, Font = SystemFonts.MessageBoxFont })
        {
            f.AutoScaleDimensions = new SizeF(96, 96); f.AutoScaleMode = AutoScaleMode.Dpi; f.ClientSize = new Size(280, 84);
            var t = new TextBox { Left = 12, Top = 12, Width = 256, Text = old, MaxLength = max };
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
            var ci = CultureInfo.InvariantCulture; foreach (var p in Everyone) KinOf(p); PruneKin();
            var lines = new List<string> { "v1\t" + size + "\t" + onlyFree + "\t" + DateTime.UtcNow.Ticks + "\t" + Sounds.Mode + "\t" + Sounds.Volume + "\t" + cannibal + "\t" + breed + "\t" + Scene.Meadow + "\t" + Scene.Plants + "\t" + Scene.Clouds + "\t" + Scene.Sky + "\t" + Scene.Weather + "\t" + manual + "\t" + Farm.On + "\t" + Scene.SeasonSetting + "\t" + Farm.Style + "\t" + Updater.Repo };
            lines[0] += "\t" + string.Join("\t", BarButtons.Side, BarButtons.Dice, dropMinutes, dropIn.ToString("0", ci), breedMax, Cryo.Auto, Cryo.Start, Cryo.Manual, Cryo.SkipUntil.Ticks, dropLoad, string.Join(",", BombDef.Picked), warMode, warMinutes, warIn.ToString("0", ci), gangAuto, roam, roamIn.ToString("0", ci), grow, growIn.ToString("0", ci));
            // letzte Spalte: Nummer des Abenteuers, -1 = zu Hause
            lines.AddRange(Everyone.Select(p => { int trip = advs.FindIndex(a => a.Party.Contains(p)); return string.Join("\t", p.Kind.Id, p.Name.Replace('\t', ' '), p.Food.ToString("0.00", ci), p.Joy.ToString("0.00", ci), p.Starve.ToString("0", ci), p.Dead.Replace('\t', ' '), p.X.ToString("0", ci),
                p.Age.ToString("0", ci), p.Main.ToArgb(), p.Pattern.ToArgb(), p.Parents.Replace('\t', ' '), p.Level, p.Xp.ToString("0.0", ci), trip >= 0, p.Hp.ToString("0.0", ci), p.GearKey, p.Home, trip, p.Defuse, p.Gang, p.Life.ToString("0", ci), p.Back.ToString("0", ci), p.Id); }));
            foreach (var k in kin.Values) lines.Add(string.Join("\t", "!kin", k.Id, k.Name.Replace('\t', ' '), k.Kind, k.Main.ToArgb(), k.Pattern.ToArgb(), k.Ma, k.Pa, k.Born.Ticks, k.Gone.Replace('\t', ' ')));
            foreach (var x in flirts) lines.Add(string.Join("\t", "!pair", (int)(x.Key >> 32), (int)x.Key, x.Value));
            foreach (var g in gangs) lines.Add(string.Join("\t", "!gang", g.Id, g.Name.Replace('\t', ' '), g.Color));
            foreach (var q in plants) lines.Add(string.Join("\t", "!plant", q.Food.Id, q.X.ToString("0", ci), q.Age.ToString("0", ci)));
            foreach (var x in Bag.Bombs) lines.Add("!bomb\t" + x.Key + "\t" + x.Value);
            foreach (var a in advs) lines.Add(string.Join("\t", "!adv", a.Quest.Id, a.Seed, a.T.ToString("0.0", ci), a.X.ToString("0.0", ci), a.Last.Ticks, a.Own));
            foreach (var x in Bag.Foods) lines.Add("!food\t" + x.Key + "\t" + x.Value);
            foreach (var x in Bag.Items) lines.Add("!item\t" + x.Key + "\t" + x.Value);
            foreach (var x in Bag.Gear) lines.Add("!gear\t" + x.Key + "\t" + x.Value);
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
        var travellers = new List<KeyValuePair<Pet, int>>();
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
            if (head.Length > 13) manual = bool.Parse(head[13]);
            if (head.Length > 15) { Farm.On = bool.Parse(head[14]); Scene.SeasonSetting = Math.Max(-1, Math.Min(3, int.Parse(head[15]))); }
            if (head.Length > 16) Farm.Style = Math.Max(-1, Math.Min(Farm.Styles.Length - 1, int.Parse(head[16])));
            if (head.Length > 17 && Updater.Clean(head[17]) != null) Updater.Repo = Updater.Clean(head[17]);
            if (head.Length > 26)
            {
                BarButtons.Side = Math.Max(0, Math.Min(2, int.Parse(head[18]))); BarButtons.Dice = bool.Parse(head[19]);
                dropMinutes = Math.Max(0, Math.Min(1440, int.Parse(head[20]))); dropIn = double.Parse(head[21], ci); breedMax = Math.Max(2, Math.Min(MaxPets, int.Parse(head[22])));
                Cryo.Auto = bool.Parse(head[23]); Cryo.Start = Math.Max(0, Math.Min(Cryo.Starts.Length - 1, int.Parse(head[24]))); Cryo.Manual = bool.Parse(head[25]); Cryo.SkipUntil = new DateTime(long.Parse(head[26]));
            }
            if (head.Length > 27) dropLoad = Math.Max(0, Math.Min(3, int.Parse(head[27])));
            if (head.Length > 36)
            {
                var kinds = head[28].Split(',').Where(x => BombDef.Find(x) != null).ToList(); if (kinds.Count > 0) { BombDef.Picked.Clear(); BombDef.Picked.UnionWith(kinds); }
                warMode = Math.Max(0, Math.Min(2, int.Parse(head[29]))); warMinutes = Math.Max(0, Math.Min(1440, int.Parse(head[30]))); warIn = Math.Max(60, double.Parse(head[31], ci));
                gangAuto = bool.Parse(head[32]); roam = bool.Parse(head[33]); roamIn = Math.Max(120, double.Parse(head[34], ci)); grow = bool.Parse(head[35]); growIn = double.Parse(head[36], ci);
            }
            var saved = new DateTime(long.Parse(head[3]), DateTimeKind.Utc);
            double hours = Math.Max(0, (DateTime.UtcNow - saved - Cryo.Frozen(saved.ToLocalTime(), DateTime.Now)).TotalHours);      // im Kryoschlaf wird niemand hungrig
            foreach (var l in lines.Skip(1))
            {
                var c = l.Split('\t');
                if (c[0] == "!food") Bag.Foods[c[1]] = int.Parse(c[2]);
                else if (c[0] == "!item") Bag.Items[c[1]] = int.Parse(c[2]);
                else if (c[0] == "!gear" && GearDef.Find(c[1]) != null) Bag.Gear[c[1]] = int.Parse(c[2]);
                else if (c[0] == "!bomb" && BombDef.Find(c[1]) != null) Bag.Bombs[c[1]] = int.Parse(c[2]);
                else if (c[0] == "!gang") { if (gangs.Count < MaxGangs) gangs.Add(new Gang { Id = int.Parse(c[1]), Name = c[2], Color = BandColors.Contains(c[3]) ? c[3][0] : 'r' }); }
                else if (c[0] == "!kin")
                {
                    int m = int.Parse(c[4]), n = int.Parse(c[5]);
                    kin[int.Parse(c[1])] = new Kin { Id = int.Parse(c[1]), Name = c[2], Kind = c[3], Main = m == 0 ? Color.Empty : Color.FromArgb(m), Pattern = n == 0 ? Color.Empty : Color.FromArgb(n), Ma = int.Parse(c[6]), Pa = int.Parse(c[7]), Born = new DateTime(long.Parse(c[8])), Gone = c[9] };
                }
                else if (c[0] == "!pair") flirts[Pair(int.Parse(c[1]), int.Parse(c[2]))] = int.Parse(c[3]);
                else if (c[0] == "!plant") { var f = FoodDef.All.Find(x => x.Id == c[1]); if (f != null && plants.Count < MaxPlants) Seed(f, double.Parse(c[2], ci), double.Parse(c[3], ci)); }
                else if (c[0] == "!log") Adventure.Log.Add(c[1]);
                else if (c[0] == "!adv")
                    advs.Add(new Adventure { Quest = QuestDef.All.Find(x => x.Id == c[1]) ?? QuestDef.All[0], Seed = int.Parse(c[2]), T = double.Parse(c[3], ci), X = double.Parse(c[4], ci), Last = new DateTime(long.Parse(c[5]), DateTimeKind.Utc), Own = c.Length > 6 && c[6] == "True" });
                if (c[0].StartsWith("!") || c.Length < 4) continue;
                double food = double.Parse(c[2], ci), joy = double.Parse(c[3], ci);
                var p = AddPet(Species.Find(c[0]), c[1]);
                if (c.Length > 6) { p.Starve = double.Parse(c[4], ci); p.Dead = c[5]; p.X = double.Parse(c[6], ci); }
                if (c.Length > 10)
                {
                    p.Age = double.Parse(c[7], ci); p.Parents = c[10];
                    int m = int.Parse(c[8]), n = int.Parse(c[9]);
                    if (m != 0) p.Main = Color.FromArgb(m);
                    if (n != 0) p.Pattern = Color.FromArgb(n);
                }
                if (c.Length > 14) { p.Level = int.Parse(c[11]); p.Xp = double.Parse(c[12], ci); p.Hp = double.Parse(c[14], ci); if (c[13] == "True") travellers.Add(new KeyValuePair<Pet, int>(p, c.Length > 17 ? int.Parse(c[17]) : 0)); }
                if (c.Length > 15)
                {
                    var g = c[15].Split('|');
                    for (int i = 0; i < p.Gear.Length && i < g.Length; i++) p.Gear[i] = GearDef.Find(g[i]) != null && GearDef.Find(g[i]).Slot == i ? g[i] : null;
                }
                if (c.Length > 16 && p.Alive) { p.Home = Math.Max(0, Math.Min(2, int.Parse(c[16]))); p.HomeLeft = 60 + rnd.Next(120); }
                if (c.Length > 21)
                {
                    p.Defuse = Math.Max(0, Math.Min(Adventure.MaxDefuse, int.Parse(c[18]))); p.Gang = int.Parse(c[19]); p.Life = Math.Max(1, Math.Min(100, double.Parse(c[20], ci)));
                    p.Back = double.Parse(c[21], ci); if (p.Back > 0) p.Back = Math.Max(.1, p.Back - hours * 3600);
                }
                if (c.Length > 22) p.Id = int.Parse(c[22]);
                // Abwesenheit zaehlt nur halb und faellt nie unter 15
                p.Food = Math.Max(Math.Min(15, food), food - hours * 10);
                p.Joy = Math.Max(Math.Min(15, joy), joy - hours * 7);
            }
        }
        catch (Exception) { /* beschaedigte Datei: mit dem weitermachen, was lesbar war */ }
        foreach (var t in travellers) if (advs.Count > 0) SendAway(t.Key, advs[Math.Max(0, Math.Min(advs.Count - 1, t.Value))]);
        advs.RemoveAll(a => a.Party.Count == 0);
        AdoptOldFamilies();
        foreach (var p in Everyone) { var g = GangOf(p); p.Gang = g == null ? 0 : g.Id; p.Band = g == null ? ' ' : g.Color; }
        frozen = Cryo.On = Cryo.Active(DateTime.Now);
    }

    void Quit()
    {
        timer.Stop(); EndWar(-1, true); foreach (var c in crates.ToList()) if (!c.Opened && !c.Bomb) Open(c, null);      // nichts geht verloren
        Save(); tray.Visible = false; tray.Dispose(); ExitThread();
    }

    // ---------- Updates ----------

    readonly System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer { Interval = 15 * 60 * 1000 };      // alle 15 Minuten nachsehen
    Version told;                              // diese Version wurde schon gemeldet, nicht alle 15 Minuten wieder
    void CheckUpdate(bool loud)
    {
        Updater.Check(() =>
        {
            if (Updater.Ready)
            {
                if (loud || told != Updater.Latest) tray.ShowBalloonTip(8000, "Update verfügbar", "TaskbarPals " + Updater.Show(Updater.Latest) + " ist da. Installieren: " + (BarButtons.Side == 2 ? "Menü → Update." : "Klick auf den Pfeil-Knopf in der Leiste."), ToolTipIcon.Info);
                told = Updater.Latest;
            }
            else if (loud) tray.ShowBalloonTip(5000, "Updates", Updater.Problem ?? "Du hast die neueste Version (" + Updater.Show(Updater.Current) + ").", Updater.Problem != null ? ToolTipIcon.Warning : ToolTipIcon.Info);
        });
    }

    void InstallUpdate()
    {
        if (!Updater.Ready || Updater.Busy) return;      // laedt schon oder sieht gerade nach
        tray.ShowBalloonTip(4000, "Update", "Version " + Updater.Show(Updater.Latest) + " wird geladen …", ToolTipIcon.Info);
        Updater.Install(msg => tray.ShowBalloonTip(8000, "Update fehlgeschlagen", msg, ToolTipIcon.Error), Quit);
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
#if SHEET
        if (args[0] == "app") { Application.EnableVisualStyles(); if (args.Length > 2) App.Part = int.Parse(args[2]); App.TestAll(args[1]); return; }
        if (args[0] == "--updated") { File.WriteAllText(Application.ExecutablePath + ".gestartet", "ok"); return; }      // Update-Test: die neue Version laeuft
        if (args[0] == "update") { Application.EnableVisualStyles(); App.TestUpdate(args[1], args[2]); return; }
        if (args[0] == "soak") { Application.EnableVisualStyles(); App.TestSoak(args[1]); return; }
        if (args[0] == "bar") { Application.EnableVisualStyles(); App.TestBar(args[1]); return; }
        if (args[0] == "leak") { Application.EnableVisualStyles(); App.TestLeak(args[1]); return; }
        if (args[0] == "speed") { Application.EnableVisualStyles(); App.TestSpeed(args[1]); return; }
        if (args[0] == "old") { Application.EnableVisualStyles(); App.TestOld(args[1]); return; }
        if (args[0] == "click") { Application.EnableVisualStyles(); App.TestClicks(args[1]); return; }
        if (args[0] == "test") { if (args.Length > 2) Tests.FleePct = int.Parse(args[2]); Tests.Run(args[1]); return; }
        // Entwicklungshilfe: Bogen mit allen Figuren und das Programmsymbol erzeugen
        var only = args.Length > 2 && args[2] != "all" ? Species.All.Where(k => args[2].Split(',').Contains(k.Id)).ToList() : Species.All;
        var sets = args.Length > 3 ? args[3].Split(';').Select(x => x.Split(',')).ToArray() : new[] { (string[])null };
        using (var sheet = new Bitmap(1020, 80 * only.Count))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.FromArgb(32, 32, 32)); g.FillRectangle(Brushes.Gainsboro, 510, 0, 9999, 9999);
            for (int i = 0; i < only.Count; i++)
                for (int c = 0; c < 6; c++)
                    g.DrawImageUnscaled(Art.ToBitmap(Art.Pet(only[i], 16, c == 4 ? -1 : 1, c == 2 ? 3 : c == 1 || c == 5 ? 1 : 0, c == 1 || c == 2 || c == 5, c == 3, c == 3, false, c == 5 ? 2 : 0, " nfzh "[c], c == 5, sets[(i + c) % sets.Length]), 5, 0), c * 170, i * 80);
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
        using (var mutex = new Mutex(true, "TaskbarPals_SingleInstance", out first))
        {
            if (!first && args.Contains("--updated"))      // nach einem Update: warten, bis sich die alte Version beendet hat
                try { first = mutex.WaitOne(20000); } catch (AbandonedMutexException) { first = true; }
            if (!first) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new App());
        }
#endif
    }
}

#if SHEET
// Entwicklungshilfe: Kaempfe im Zeitraffer durchspielen und Haus und Kampfanzeige als Bild ablegen
static class Tests
{
    public static int FleePct = 3;
    public static void Run(string dir)
    {
        var rnd = new Random(1); var out_ = new List<string>();
        foreach (bool manual in new[] { false, true })
            foreach (int lv in new[] { 1, 4, 10, 20, 35 })
            {
                int done = 0, wins = 0, retreats = 0, ups = 0, flees = 0, runs = 40, downs = 0; double minutes = 0;
                for (int run = 0; run < runs; run++)
                {
                    Adventure.Log.Clear(); Bag.Foods.Clear(); Bag.Items.Clear(); Bag.Gear.Clear(); Bag.Foods["carrot"] = 3;
                    var a = new Adventure { Quest = QuestDef.All[run % 2 == 0 ? 0 : 1], Seed = rnd.Next(1, 999999), Quiet = true, Ask = manual };
                    int n = 1 + run % 4;
                    for (int i = 0; i < n; i++)
                    {
                        var k = Species.All[rnd.Next(Species.All.Count)];
                        var p = new Pet { Kind = k, Name = k.DefaultName + i, Level = lv };
                        if (rnd.Next(2) == 0) p.Gear = GearDef.All.GroupBy(g => g.Slot).Select(g => g.ElementAt(rnd.Next(g.Count())).Id).ToArray();
                        p.Hp = Adventure.MaxHp(p); a.Party.Add(p);
                    }
                    int steps = 0;
                    while (!a.Done && steps < 4 * 60 * 60)
                    {
                        a.Step(.25); steps++;
                        if (a.Paused)
                        {
                            int r = rnd.Next(100); var w = a.Waiting; var moves = MoveDef.Of(w.Kind);
                            if (r < FleePct && a.CanFlee) { a.Flee(); if (a.Now == null) flees++; }
                            else if (r < 8) a.EatNow();
                            if (a.Paused)
                            {
                                var ok = Enumerable.Range(0, moves.Length).Where(i => moves[i].Level <= w.Level && w.St.Cool[i] == 0).ToList();
                                var t = a.Targets; a.Choose(ok[rnd.Next(ok.Count)], t.Count == 0 ? null : t[rnd.Next(t.Count)]);
                            }
                            if (a.Paused) throw new Exception("Wahl wurde nicht angenommen");
                        }
                    }
                    if (a.Done) done++;
                    wins += a.Wins; ups += a.Ups; minutes += steps * .25 / 60;
                    retreats += Adventure.Log.Count(l => l.Contains("zurückziehen")); downs += Adventure.Log.Count(l => l.Contains("erschöpft"));
                }
                out_.Add(string.Format("{0,-6} Stufe {1,2}: geschafft {2}/{3}, Siege {4,5:0.0}, Rückzüge {5,4:0.0}, Fluchten {6}, Aufstiege {7,4:0.0}, Dauer {8,5:0.0} min, erschöpft {9,4:0.0}",
                    manual ? "selbst" : "auto", lv, done, runs, wins / (double)runs, retreats / (double)runs, flees, ups / (double)runs, minutes / runs, downs / (double)runs));
            }
        File.WriteAllLines(Path.Combine(dir, "battles.txt"), out_);
        File.WriteAllLines(Path.Combine(dir, "moves.txt"), Species.All.Select(k => k.Title + ": " + string.Join(", ", MoveDef.Of(k).Select(m => m.Name + " = " + m.Arms.Title))));

        // Haus in allen Jahreszeiten, mit und ohne Gast am Fenster
        var cat = new Pet { Kind = Species.Find("cat"), Name = "Minka" };
        var frog = new Pet { Kind = Species.Find("frog"), Name = "Quak" }; frog.Gear[0] = "crown"; frog.Gear[1] = "shades";
        var guests = new List<Pet> { cat, frog, new Pet { Kind = Species.Find("pig"), Name = "Rosi" }, new Pet { Kind = Species.Find("owl"), Name = "Uhu" }, new Pet { Kind = Species.Find("unicorn"), Name = "Glitzer" } };
        guests[2].Gear[3] = "sword";
        using (var sheet = new Bitmap(Farm.WidthOf(2, 3) * 3 * 2 + 40, 24 * 3 * 13 + 140))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.FromArgb(120, 170, 220));
            for (int i = 0; i < 12; i++)
            {
                int style = i / 4, level = i % 4;
                Scene.SeasonSetting = i % 4; Scene.Weather = i == 7 ? 2 : 0;
                var inside = guests.Take(level % 2 == 0 ? level + 1 : level).ToList();
                using (var b = Farm.Render(3, 72, 24, inside, i % 3 == 2, inside.Count > 0, true, Scene.Falling[i % 4], style, level))
                    g.DrawImageUnscaled(b, 10 + (level % 2) * (Farm.WidthOf(2, 3) * 3 + 10), 10 + (i / 2) * 82);
            }
            sheet.Save(Path.Combine(dir, "farm.png"));
        }
        Scene.SeasonSetting = -1; Scene.Weather = 0;

        // Kampfanzeige
        Bag.Foods["carrot"] = 4;
        var adv = new Adventure { Quest = QuestDef.All[0], Seed = 5, Ask = true };
        var hero = new Pet { Kind = Species.Find("cat"), Name = "Minka", Level = 9 }; hero.Gear[0] = "pirate"; hero.Gear[2] = "scarf";
        hero.Hp = Adventure.MaxHp(hero) * .6; hero.St.Cool[2] = 2; hero.St.Buff = 30; hero.St.BuffT = 2;
        adv.Party.Add(hero);
        adv.Now = new Encounter { Kind = 'e', X = 100 };
        foreach (var id in new[] { "fox", "bat" })
        {
            var k = Species.Find(id);
            adv.Now.Who.Add(new Foe { Kind = k, Look = k.Tinted(Scene.C(0x4A3A5E), Color.Empty), Name = "Räuber-" + k.Title, Level = 8, Hp = 50, Max = 84, Gear = new[] { null, "patch", "bandana" } });
        }
        adv.Waiting = hero;
        using (var b = BattlePanel.Preview(adv)) b.Save(Path.Combine(dir, "panel.png"));
    }
}
#endif
