using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

// Alle Menues. Untermenues werden erst beim Aufklappen gefuellt, damit es auch mit vielen Tieren sofort da ist.
partial class App
{
    DateTime menuClosed; bool skipOpen; static Size iconSize = new Size(26, 26); static Font bold;

    void InitMenu()
    {
        ToolStripManager.Renderer = new MenuLook();        // gilt damit auch fuer alle Untermenues
        iconSize = new Size(26 * menu.DeviceDpi / 96, 26 * menu.DeviceDpi / 96); menu.ImageScalingSize = iconSize;
        bold = new Font(menu.Font, FontStyle.Bold);
        BarButtons.Menu = box =>
        {
            if (menu.Visible) { menu.Close(); return; }
            if (skipOpen) return;                    // dieser Klick hat das offene Menue schon beim Druecken geschlossen
            menuFor = null; houseMenu = false; Build(null);
            bool low = Taskbar.Bounds.Top > Screen.FromRectangle(Taskbar.Bounds).Bounds.Top + 100;
            menu.Show(new Point(BarButtons.Side == 0 ? box.Left : box.Right, low ? Taskbar.Bounds.Top - 4 : Taskbar.Bounds.Bottom + 4),
                BarButtons.Side == 0 ? (low ? ToolStripDropDownDirection.AboveRight : ToolStripDropDownDirection.BelowRight) : low ? ToolStripDropDownDirection.AboveLeft : ToolStripDropDownDirection.BelowLeft);
            Native.SetForegroundWindow(menu.Handle);
        };
        BarButtons.Pressed = () => skipOpen = (DateTime.UtcNow - menuClosed).TotalMilliseconds < 200;
        BarButtons.Roll = () => AddRandom(1);
    }

    // ---------- Bausteine ----------
    static ToolStripMenuItem Mi(string text, Image icon, Action go)
    {
        var m = new ToolStripMenuItem(text.Replace("&", "&&"), icon);
        if (go != null) m.Click += (s, e) => go();
        return m;
    }
    static ToolStripMenuItem Mi(string text, string icon, Action go) { return Mi(text, icon == null ? null : Icons.Get(icon), go); }
    static ToolStripMenuItem Info(string text, Image icon = null) { var m = Mi(text, icon, null); m.Enabled = false; return m; }
    ToolStripMenuItem Toggle(string text, bool on, Action go) { return Mi(text, on ? "on" : "off", () => { go(); Save(); }); }          // an/aus
    ToolStripMenuItem Option(string text, bool on, Action go) { return Mi(text, on ? "picked" : "free", () => { go(); Save(); }); }     // eins von mehreren
    static ToolStripSeparator Line() { return new ToolStripSeparator(); }
    static ToolStripMenuItem Sub(string text, string icon, Action<ToolStripItemCollection> fill) { return Sub(text, Icons.Get(icon), fill); }
    static ToolStripMenuItem Sub(string text, Image icon, Action<ToolStripItemCollection> fill)
    {
        var m = Mi(text, icon, null); bool full = false;
        m.DropDown.ImageScalingSize = iconSize; m.DropDownItems.Add("…");
        m.DropDownOpening += (s, e) => { if (full) return; full = true; m.DropDownItems[0].Dispose(); fill(m.DropDownItems); };
        return m;
    }
    void Clear() { while (menu.Items.Count > 0) menu.Items[0].Dispose(); }
    static string Wait(double seconds) { int m = (int)Math.Ceiling(seconds / 60); return m <= 1 ? "gleich" : "in " + m + " Min."; }

    // Zahl abfragen, null = abgebrochen oder ungueltig
    static int? AskNumber(string title, int old, int min, int max)
    {
        int n; string t = Ask(old.ToString(), title + " (" + min + "–" + max + ")", 5);
        return t != null && int.TryParse(t, out n) ? Math.Max(min, Math.Min(max, n)) : (int?)null;
    }

    // ---------- Hauptmenue ----------
    void Build(Pet p)
    {
        Clear();
        if (p == null) { MainItems(menu.Items); return; }
        menu.Items.Add(new ToolStripMenuItem(p.Name.Replace("&", "&&"), Face(p)) { Font = bold, Tag = MenuLook.Head });
        PetItems(menu.Items, p);
        menu.Items.Add(Line());
        menu.Items.Add(Sub("Hauptmenü", "paw", MainItems));
    }

    static Bitmap Face(Pet p) { return p.Alive ? Portrait(p.Look, p.Gear) : Portrait(Species.Grave); }

    void MainItems(ToolStripItemCollection c)
    {
        int n = Population; string state = n + (n == 1 ? " Tier" : " Tiere");
        if (advs.Count > 0) state += "  ·  " + advs.Count + " Abenteuer";
        state += Cryo.On ? "  ·  Kryoschlaf" : dropMinutes > 0 ? "  ·  Airdrop " + Wait(dropIn) : "";
        c.Add(new ToolStripMenuItem("TaskbarPals  –  " + state, Icons.Get("paw")) { Font = bold, Enabled = false, Tag = MenuLook.Head });
        if (Updater.Ready) { var u = Mi("Update auf Version " + Updater.Show(Updater.Latest) + " installieren", "update", InstallUpdate); u.Tag = MenuLook.Good; c.Add(u); }
        c.Add(Line());

        var mine = Sub("Meine Tiere  (" + n + " von " + MaxPets + ")", "heart", AnimalItems); mine.Enabled = pets.Count > 0; c.Add(mine);
        bool room = n < MaxPets;
        var add = Sub("Tier hinzufügen", "plus", AddItems); add.Enabled = room; c.Add(add);
        var roll = Mi("Zufälliges Tier", "dice5", () => AddRandom(1)); roll.Enabled = room; c.Add(roll);
        var feed = Mi("Alle füttern", "bowl", () => Living.ToList().ForEach(Feed)); feed.Enabled = !Cryo.On && Living.Any(); c.Add(feed);
        var ball = Mi("Ball werfen", "ball", Throw); ball.Enabled = !Cryo.On && Living.Any(q => q.Home == 0); c.Add(ball);
        c.Add(Line());

        if (viewAdv) c.Add(Mi("Nach Hause wechseln", "house", () => Switch(null)));
        c.Add(Sub("Abenteuer" + (advs.Count > 0 ? "  (" + advs.Count + " unterwegs)" : ""), "sword", QuestItems));
        c.Add(Mi("Abenteuerbuch …", "book", () => AdvForms.Book(pets, advs)));
        c.Add(Line());

        c.Add(Sub("Airdrop", "drop", DropItems));
        c.Add(Sub("Kryoschlaf" + (Cryo.On ? "  (aktiv)" : ""), "snow", CryoItems));
        c.Add(Sub("Landschaft", "tree", LandItems));
        c.Add(Sub("Einstellungen", "gear", SettingItems));
        c.Add(Line());
        c.Add(Mi(hidden ? "Tiere wieder zeigen" : "Tiere verstecken", "eye", () => hidden = !hidden));
        c.Add(Mi("Beenden", "exit", Quit));
    }

    void AnimalItems(ToolStripItemCollection c)
    {
        Func<Pet, ToolStripItem> one = q => Sub(q.Name, Face(q), x => PetItems(x, q));
        var live = Living.OrderBy(q => q.Name).ToList(); var dead = pets.Where(q => !q.Alive).ToList();
        if (live.Count <= 14) foreach (var q in live) c.Add(one(q));
        else foreach (var g in live.GroupBy(q => q.Kind.Id).OrderBy(g => g.First().Kind.Title))
        {
            var list = g.ToList(); var kind = list[0].Kind;
            c.Add(list.Count == 1 ? one(list[0]) : Sub(kind.Title + "  (" + list.Count + ")", Portrait(kind), x => { foreach (var q in list) x.Add(one(q)); }));
        }
        if (dead.Count == 0) return;
        if (live.Count > 0) c.Add(Line());
        c.Add(Sub("Friedhof  (" + dead.Count + ")", "grave", x =>
        {
            foreach (var q in dead) x.Add(one(q));
            x.Add(Line()); x.Add(Mi("Alle Grabsteine entfernen", "trash", () => dead.Where(pets.Contains).ToList().ForEach(Remove)));
        }));
    }

    static readonly string[][] Groups =
    {
        new[] { "Haus und Hof", "house", "cat dog bunny mouse parrot duck pig cow sheep" },
        new[] { "Wald und Wiese", "tree", "fox raccoon hedgehog owl bat butterfly frog turtle" },
        new[] { "Ferne Länder", "sun", "panda redpanda tiger koala penguin fish axolotl" },
        new[] { "Besondere", "star", "" },         // alles Uebrige
    };
    static List<Species> GroupOf(int i)
    {
        if (i < Groups.Length - 1) return Species.All.Where(k => Groups[i][2].Split(' ').Contains(k.Id)).ToList();
        return Species.All.Where(k => !Groups.Any(g => g[2].Split(' ').Contains(k.Id))).ToList();
    }

    void AddItems(ToolStripItemCollection c)
    {
        c.Add(Mi("Zufälliges Tier", "dice5", () => AddRandom(1)));
        c.Add(Mi("5 zufällige Tiere", "dice", () => AddRandom(5)));
        c.Add(Line());
        for (int i = 0; i < Groups.Length; i++)
        {
            var list = GroupOf(i); if (list.Count == 0) continue;
            c.Add(Sub(Groups[i][0], Groups[i][1], x => { foreach (var k in list) { var kk = k; x.Add(Mi(k.Title, Portrait(k), () => AddOne(kk))); } }));
        }
    }

    // ---------- Ein Tier ----------
    void PetItems(ToolStripItemCollection c, Pet p)
    {
        if (!p.Alive)
        {
            c.Add(Info(p.Kind.Title + " – " + p.Dead, Icons.Get("grave")));
            c.Add(Mi("Grabstein entfernen", "trash", () => Remove(p)));
            return;
        }
        c.Add(Info(p.Kind.Title + (p.Baby ? "-Baby" : "") + " – " + p.Mood, Icons.Get("info")));
        c.Add(Info("Stufe " + p.Level + "  ·  EP " + (int)p.Xp + " / " + (int)Adventure.Need(p.Level), Icons.Get("star")));
        c.Add(Info("Satt " + (int)p.Food + " %  ·  Freude " + (int)p.Joy + " %", Icons.Get("bowl")));
        if (p.Parents != "") c.Add(Info("Kind von " + p.Parents, Icons.Get("egg")));
        if (p.Baby) c.Add(Info("Erwachsen in " + Math.Max(1, (int)Math.Ceiling((Pet.GrowTime - p.Age) / 60)) + " Min.", Icons.Get("clock")));
        if (p.Food <= 0) c.Add(Info("Verhungert in " + Math.Max(1, (int)Math.Ceiling((StarveTime - p.Starve) / 60)) + " Min.!", Icons.Get("skull")));
        c.Add(Line());
        bool awake = !Cryo.On;
        var pat = Mi("Streicheln", "heart", () => Stroke(p)); pat.Enabled = awake; c.Add(pat);
        var feed = Mi("Füttern", "bowl", () => Feed(p)); feed.Enabled = awake; c.Add(feed);
        var treats = Sub("Leckerbissen", "candy", x =>
        {
            foreach (var d in FoodDef.All.Where(f => Bag.Count(Bag.Foods, f.Id) > 0)) { var dd = d; x.Add(Mi(d.Title + "  (" + Bag.Count(Bag.Foods, d.Id) + ")", AdvView.Icon(d.Art, 0), () => Feed(p, dd))); }
        });
        treats.Enabled = awake && FoodDef.All.Any(f => Bag.Count(Bag.Foods, f.Id) > 0); c.Add(treats);
        if (p.Home > 0) c.Add(Mi("Rauslassen", "house", () => Leave(p)));
        else
        {
            var nap = p.Act == Act.Sleep ? Mi("Aufwecken", "sun", () => { p.Do(Act.Idle, 1.5); p.Show('!', 1.5); Sounds.Play(p.Kind.Id); }) : Mi("Schlafen legen", "moon", () => p.Do(Act.Sleep, 120));
            nap.Enabled = awake; c.Add(nap);
            if (Farm.On) { var home = Mi("Ins Haus bringen", "house", () => SendHome(p)); home.Enabled = awake; c.Add(home); }
        }
        c.Add(Line());
        c.Add(GearMenu(p));
        c.Add(Sub("Attacken", "bolt", x => MoveItems(x, p)));
        c.Add(Sub("Aussehen", "brush", x =>
        {
            x.Add(ColorMenu("Farbe", p.Look.A, v => p.Main = v));
            x.Add(ColorMenu("Musterfarbe", p.Pattern.IsEmpty ? Color.Gray : p.Pattern, v => p.Pattern = v));
        }));
        c.Add(Mi("Umbenennen …", "pencil", () => { string n = Ask(p.Name); if (n != null) { p.Name = n; Save(); } }));
        var gone = Mi("Entfernen", "trash", () => Remove(p)); gone.Tag = MenuLook.Danger; c.Add(gone);
    }

    static Bitmap Swatch(Color c)
    {
        var b = new Bitmap(26, 26);
        using (var g = Graphics.FromImage(b)) using (var br = new SolidBrush(c)) { g.FillRectangle(br, 4, 4, 18, 18); g.DrawRectangle(Pens.White, 4, 4, 17, 17); }
        return b;
    }

    ToolStripMenuItem ColorMenu(string title, Color now, Action<Color> set)
    {
        return Sub(title, Swatch(now), c =>
        {
            string[] names = { "Rot", "Orange", "Gelb", "Grün", "Türkis", "Blau", "Lila", "Rosa", "Braun", "Weiß", "Grau", "Schwarz" };
            int[] rgb = { 0xE04A4A, 0xF2933C, 0xFFD84A, 0x62B854, 0x3CC0B4, 0x4C86E8, 0x9560DC, 0xF78FBE, 0x8E5E3C, 0xF6F6F2, 0x9A9DA6, 0x3A3A46 };
            for (int i = 0; i < names.Length; i++) { var col = Color.FromArgb(255, Color.FromArgb(rgb[i])); c.Add(Mi(names[i], Swatch(col), () => { set(col); Save(); })); }
            c.Add(Line());
            c.Add(Mi("Eigene Farbe …", "dots", () =>
            {
                // unsichtbares Elternfenster, damit der Dialog vorne erscheint
                using (var owner = new Form { TopMost = true, ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.CenterScreen, Size = new Size(500, 350) })
                using (var d = new ColorDialog { FullOpen = true, Color = now })
                {
                    owner.Show(); owner.Activate();
                    if (d.ShowDialog(owner) == DialogResult.OK) { set(Color.FromArgb(255, d.Color)); Save(); }
                }
            }));
            c.Add(Mi("Original", "exit", () => { set(Color.Empty); Save(); }));
        });
    }

    ToolStripMenuItem GearMenu(Pet p)
    {
        if (!GearDef.All.Any(g => Bag.Count(Bag.Gear, g.Id) > 0)) return Info("Ausrüstung (auf Abenteuern finden)", Icons.Get("crown"));
        return Sub("Ausrüstung", "crown", c =>
        {
            for (int slot = 0; slot < GearDef.Slots.Length; slot++)
            {
                int sl = slot; var now = GearDef.Find(p.Gear[slot]);
                c.Add(Sub(GearDef.Slots[slot] + ": " + (now == null ? "–" : now.Title), Portrait(p.Look, p.Gear), sub =>
                {
                    sub.Add(Option("Nichts", now == null, () => p.Gear[sl] = null));
                    foreach (var g in GearDef.All.Where(x => x.Slot == sl && Bag.Count(Bag.Gear, x.Id) > 0))
                    {
                        var gg = g; int spare = Spare(g, p); var test = (string[])p.Gear.Clone(); test[sl] = g.Id;
                        var x = Mi(g.Title + "  (" + g.Effect + ", " + ItemDef.Ranks[g.Rare] + ")" + (spare <= 0 && now != g ? "  – wird getragen" : ""), Portrait(p.Look, test), () => { if (Spare(gg, p) > 0) { p.Gear[sl] = gg.Id; Save(); p.Show('h', 2); } });
                        x.Checked = now == g; x.Enabled = spare > 0 || now == g;
                        sub.Add(x);
                    }
                }));
            }
        });
    }

    static void MoveItems(ToolStripItemCollection c, Pet p)
    {
        foreach (var x in MoveDef.Of(p.Kind))
        {
            bool known = x.Level <= p.Level; var arms = x.Arms;
            var i = Mi((known ? x.Name + (arms != null ? " mit " + arms.Title : "") : "??? (ab Stufe " + x.Level + ")") + (known ? "  –  " + x.Info : ""), known && arms != null ? arms.Icon() : Icons.Get("bolt"), null);
            i.Enabled = known; c.Add(i);
        }
    }

    void BuildHouse()
    {
        Clear();
        menu.Items.Add(new ToolStripMenuItem(Farm.Name(Population), Icons.Get("house")) { Font = bold, Enabled = false, Tag = MenuLook.Head });
        var inside = Inside;
        if (inside.Count == 0) menu.Items.Add(Info("Gerade ist niemand zu Hause."));
        Action<ToolStripItemCollection> list = c => { foreach (var q in inside) { var qq = q; c.Add(Sub(q.Name + (q.Home == 2 ? " (bleibt drinnen)" : ""), Face(q), x => PetItems(x, qq))); } };
        if (inside.Count <= 14) list(menu.Items); else menu.Items.Add(Sub("Bewohner  (" + inside.Count + ")", "heart", list));
        menu.Items.Add(Line());
        var all = Mi("Alle rauslassen", "sun", () => Inside.ForEach(Leave)); all.Enabled = inside.Count > 0; menu.Items.Add(all);
        var fetch = Mi("Alle ins Haus holen", "house", () => Living.Where(q => q.Home == 0).ToList().ForEach(SendHome)); fetch.Enabled = !Cryo.On && Living.Any(q => q.Home == 0); menu.Items.Add(fetch);
    }

    // ---------- Untermenues ----------
    void QuestItems(ToolStripItemCollection c)
    {
        foreach (var x in advs)
        {
            var a = x;
            c.Add(Sub(a.Quest.Title + (a.Quest.Minutes > 0 ? "  –  " + (int)(a.Progress * 100) + " %" : "  –  " + (int)(a.X / 10) + " m") + (a.Paused ? "  (du bist dran!)" : ""), a.Paused ? "sword" : "flag", s =>
            {
                if (a != view || !viewAdv) s.Add(Mi("Ansehen", "eye", () => { if (advs.Contains(a)) Switch(a); }));
                foreach (var q in a.Party) s.Add(Info(q.Name + "  –  Stufe " + q.Level + ", Leben " + (int)q.Hp + " / " + (int)Adventure.MaxHp(q), Portrait(q.Look, q.Gear)));
                s.Add(Line());
                s.Add(Mi("Heimrufen (Beute behalten)", "house", () => { if (advs.Contains(a)) EndAdventure(a, false); }));
            }));
        }
        if (advs.Count > 0) c.Add(Line());
        bool able = Living.Any(q => !q.Baby), room = advs.Count < MaxQuests;
        var start = Mi(!room ? "Mehr als " + MaxQuests + " Abenteuer gehen nicht" : !able ? "Kein erwachsenes Tier zu Hause" : advs.Count > 0 ? "Weiteres Abenteuer starten …" : "Abenteuer starten …", "plus", StartAdventure);
        start.Enabled = able && room && !Cryo.On; c.Add(start);
        if (advs.Count > 1) c.Add(Mi("Alle heimrufen", "house", () => advs.ToList().ForEach(a => EndAdventure(a, false))));
        c.Add(Toggle("Kämpfe selbst steuern", manual, () => manual = !manual));
    }

    void DropItems(ToolStripItemCollection c)
    {
        c.Add(Info(Cryo.On ? "Pause während des Kryoschlafs" : dropMinutes == 0 ? "Zurzeit fliegt kein Flugzeug" : "Nächstes Flugzeug: " + Wait(dropIn), Icons.Get(dropLoad == 1 ? "bomb" : "plane")));
        var now = Mi(callIn > 0 ? "Flugzeug rufen (wieder " + Wait(callIn) + ")" : "Flugzeug jetzt rufen", "plane", () => { if (callIn <= 0 && plane == null) { if (viewAdv) Switch(null); Launch(Scale()); } });
        now.Enabled = callIn <= 0 && plane == null && visible && !Cryo.On && crates.Count < MaxCrates; c.Add(now);
        c.Add(Line());
        c.Add(Info("Was wird abgeworfen?", Icons.Get("drop")));
        string[] loads = { "Kisten", "Bomben (Klick entschärft)", "Zufällig: Kisten oder Bomben" };
        for (int i = 0; i < 3; i++) { int v = i; c.Add(Option(loads[i], dropLoad == i, () => dropLoad = v)); }
        c.Add(Line());
        c.Add(Info("Wie oft?", Icons.Get("clock")));
        int[] steps = { 5, 10, 15, 30, 60, 120 };
        Action<int> set = m => { dropMinutes = m; dropIn = m * 60; };
        foreach (int m in steps) { int v = m; c.Add(Option(m < 60 ? "Alle " + m + " Minuten" : m == 60 ? "Jede Stunde" : "Alle " + m / 60 + " Stunden", dropMinutes == m, () => set(v))); }
        bool own = dropMinutes > 0 && !steps.Contains(dropMinutes);
        c.Add(Option(own ? "Eigener Abstand: " + dropMinutes + " Minuten …" : "Eigener Abstand …", own, () => { var m = AskNumber("Minuten zwischen zwei Airdrops", Math.Max(1, dropMinutes), 1, 1440); if (m != null) set(m.Value); }));
        c.Add(Option("Aus", dropMinutes == 0, () => set(0)));
    }

    void CryoItems(ToolStripItemCollection c)
    {
        if (Cryo.On) { c.Add(Info("Alle schlafen, " + Cryo.Until, Icons.Get("snow"))); c.Add(Mi("Jetzt aufwecken", "sun", () => { Cryo.Wake(DateTime.Now); Save(); })); }
        else c.Add(Mi("Jetzt einfrieren (bis du sie weckst)", "snow", () => { Cryo.Manual = true; Save(); }));
        c.Add(Info("Im Kryoschlaf gibt es keinen Hunger, und Abenteuer pausieren."));
        c.Add(Line());
        c.Add(Toggle("Automatisch am Wochenende", Cryo.Auto, () => { Cryo.Auto = !Cryo.Auto; Cryo.SkipUntil = DateTime.MinValue; }));
        var from = Sub("Beginn: " + Cryo.Starts[Cryo.Start], "clock", x => { for (int i = 0; i < Cryo.Starts.Length; i++) { int v = i; x.Add(Option(Cryo.Starts[i], Cryo.Start == i, () => Cryo.Start = v)); } });
        from.Enabled = Cryo.Auto; c.Add(from);
        c.Add(Info("Ende: Montag 6 Uhr"));
    }

    void LandItems(ToolStripItemCollection c)
    {
        c.Add(Toggle("Wiese", Scene.Meadow, () => Scene.Meadow = !Scene.Meadow));
        c.Add(Toggle("Bäume und Blumen", Scene.Plants, () => Scene.Plants = !Scene.Plants));
        c.Add(Toggle("Wolken", Scene.Clouds, () => Scene.Clouds = !Scene.Clouds));
        c.Add(Toggle("Sonne und Mond", Scene.Sky, () => Scene.Sky = !Scene.Sky));
        c.Add(Line());
        c.Add(Sub("Haus", "house", x =>
        {
            x.Add(Toggle("Anzeigen", Farm.On, () => Farm.On = !Farm.On)); x.Add(Line());
            x.Add(Option("Automatisch (wächst mit den Tieren)", Farm.Style < 0, () => Farm.Style = -1));
            for (int i = 0; i < Farm.Styles.Length; i++) { int v = i; x.Add(Option(Farm.Styles[i], Farm.Style == i, () => Farm.Style = v)); }
            x.Add(Line()); x.Add(Info("Größe: " + Farm.SizeText(Population), Icons.Get("size")));
        }));
        string[] si = { "flower", "sun", "leaf", "snow" }, wx = { "Trocken", "Regen", "Schnee" }, wi = { "cloud", "rain", "snow" };
        c.Add(Sub("Jahreszeit: " + Scene.SeasonNames[Scene.Season], si[Scene.Season], x =>
        {
            x.Add(Option("Nach Kalender", Scene.SeasonSetting < 0, () => Scene.SeasonSetting = -1));
            for (int i = 0; i < 4; i++) { int v = i; x.Add(Option(Scene.SeasonNames[i], Scene.SeasonSetting == i, () => Scene.SeasonSetting = v)); }
        }));
        c.Add(Sub("Wetter: " + wx[Scene.Weather], wi[Scene.Weather], x => { for (int i = 0; i < 3; i++) { int v = i; x.Add(Option(wx[i], Scene.Weather == i, () => Scene.Weather = v)); } }));
    }

    void SettingItems(ToolStripItemCollection c)
    {
        string[] sides = { "Links", "Rechts", "Aus (nur Symbol neben der Uhr)" };
        c.Add(Sub("Menü-Knopf in der Leiste: " + sides[BarButtons.Side].Split(' ')[0], "bars", x =>
        {
            for (int i = 0; i < 3; i++) { int v = i; x.Add(Option(sides[i], BarButtons.Side == i, () => { BarButtons.Side = v; tick = 0; })); }
            x.Add(Line());
            var d = Toggle("Würfel-Knopf für Zufallstiere daneben", BarButtons.Dice, () => { BarButtons.Dice = !BarButtons.Dice; tick = 0; }); d.Enabled = BarButtons.Side != 2; x.Add(d);
        }));
        string[] names = { "Automatisch", "Klein", "Groß" }, modes = { "Aus", "Bei Aktionen", "Auch zwischendurch" }, vols = { "Leise", "Normal", "Laut" };
        c.Add(Sub("Größe: " + names[size], "size", x => { for (int i = 0; i < 3; i++) { int v = i; x.Add(Option(names[i], size == i, () => size = v)); } }));
        c.Add(Sub("Sounds: " + modes[Sounds.Mode], "sound", x =>
        {
            for (int i = 0; i < 3; i++) { int v = i; x.Add(Option(modes[i], Sounds.Mode == i, () => Sounds.Mode = v)); }
            x.Add(Line());
            for (int i = 0; i < 3; i++) { int v = i; x.Add(Option(vols[i], Sounds.Volume == i, () => { Sounds.Volume = v; Sounds.Play("ball"); })); }
        }));
        c.Add(Line());
        c.Add(Toggle("Nachwuchs bekommen", breed, () => breed = !breed));
        var most = Sub("Nachwuchs bis " + breedMax + " Tiere", "egg", x =>
        {
            int[] steps = { 5, 10, 15, MaxPets };
            foreach (int m in steps) { int v = m; x.Add(Option("Bis " + m + " Tiere", breedMax == m, () => breedMax = v)); }
            bool own = !steps.Contains(breedMax);
            x.Add(Option(own ? "Eigene Zahl: " + breedMax + " …" : "Eigene Zahl …", own, () => { var m = AskNumber("Nachwuchs bis zu wie vielen Tieren?", breedMax, 2, MaxPets); if (m != null) breedMax = m.Value; }));
            x.Add(Line()); x.Add(Info("Von Hand hinzufügen geht immer bis " + MaxPets + "."));
        });
        most.Enabled = breed; c.Add(most);
        c.Add(Toggle("Gegenseitig fressen", cannibal, () => { cannibal = !cannibal; firstHunt = true; huntIn = 20; }));
        c.Add(Toggle("Nur auf freier Fläche laufen", onlyFree, () => onlyFree = !onlyFree));
        c.Add(Line());
        c.Add(Toggle("Mit Windows starten", Auto(), ToggleAuto));
        c.Add(Sub(Updater.Ready ? "Updates – neue Version!" : "Updates", "update", UpdateItems));
    }

    void UpdateItems(ToolStripItemCollection c)
    {
        c.Add(Info("Installiert: Version " + Updater.Show(Updater.Current), Icons.Get("info")));
        if (Updater.Ready) { var u = Mi("Update auf Version " + Updater.Show(Updater.Latest) + " installieren", "update", InstallUpdate); u.Tag = MenuLook.Good; c.Add(u); }
        var check = Mi(Updater.Busy ? "Suche läuft …" : "Nach Updates suchen", "clock", () => CheckUpdate(true)); check.Enabled = !Updater.Busy; c.Add(check);
        if (Updater.Problem != null) c.Add(Info(Updater.Problem));
        else if (Updater.Latest != null && !Updater.Ready) c.Add(Info("Das ist die neueste Version."));
        c.Add(Line());
        c.Add(Mi("GitHub-Repository: " + (Updater.Repo == "" ? "nicht eingestellt" : Updater.Repo) + " …", "pencil", () =>
        {
            string text = Ask(Updater.Repo, "GitHub-Repository (besitzer/projekt)", 200);
            if (text == null) return;
            string repo = Updater.Clean(text);
            if (repo == null) { MessageBox.Show("Bitte so eingeben: besitzer/projekt\noder den Link https://github.com/besitzer/projekt", "TaskbarPals"); return; }
            Updater.Repo = repo; Save(); CheckUpdate(true);
        }));
    }
}

#if SHEET
// Entwicklungshilfe: die ganze App mit eigenem Spielstand durchspielen und Menue, Icons und Airdrop als Bild ablegen
partial class App
{
    static readonly List<string> report = new List<string>();
    static void Check(string what, bool ok) { report.Add((ok ? "ok      " : "FEHLER  ") + what); }

    void Shot(ToolStripDropDown d, string file)
    {
        Application.DoEvents();
        using (var b = new Bitmap(d.Width, d.Height)) { d.DrawToBitmap(b, new Rectangle(0, 0, d.Width, d.Height)); b.Save(file); }
    }
    void Run(double seconds) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.Elapsed.TotalSeconds < seconds) { Application.DoEvents(); Step(); System.Threading.Thread.Sleep(15); } }

    public static void TestAll(string dir)
    {
        try { TestRun(dir); } catch (Exception e) { report.Add("ABBRUCH " + e); }
        File.WriteAllLines(Path.Combine(dir, "app.txt"), report);
    }

    static void TestRun(string dir)
    {
        Dir = Path.Combine(dir, "save"); if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        // Kryoschlaf: Zeitrechnung
        Cryo.Start = 2; var fr = new DateTime(2026, 12, 18, 17, 0, 0);
        Check("Freitag 16:59 wach", !Cryo.Active(fr.AddMinutes(-1))); Check("Freitag 17:00 eingefroren", Cryo.Active(fr));
        Check("Montag 5:59 eingefroren", Cryo.Active(new DateTime(2026, 12, 21, 5, 59, 0))); Check("Montag 6:00 wach", !Cryo.Active(new DateTime(2026, 12, 21, 6, 0, 0)));
        Check("Wochenende = 61 h", Cryo.Frozen(fr.AddHours(-5), fr.AddDays(4)).TotalHours == 61); Check("Zwei Wochenenden = 122 h", Cryo.Frozen(fr.AddHours(-5), fr.AddDays(11)).TotalHours == 122);
        Check("Mittendrin", Cryo.Frozen(fr.AddHours(2), fr.AddHours(5)).TotalHours == 3); Check("Unter der Woche 0", Cryo.Frozen(fr.AddDays(-3), fr.AddDays(-1)) == TimeSpan.Zero);
        Cryo.Wake(fr.AddHours(1)); Check("Vorzeitig geweckt bleibt wach", !Cryo.Active(fr.AddHours(2)) && Cryo.Active(fr.AddDays(7))); Cryo.SkipUntil = DateTime.MinValue;
        Cryo.Auto = false; Sounds.Mode = 0;

        using (var b = new Bitmap(10 * 60, 6 * 60)) using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.FromArgb(34, 28, 44)); int i = 0; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            foreach (var n in Icons.Names) { g.DrawImage(Icons.Get(n), new Rectangle(i % 10 * 60 + 4, i / 10 * 60 + 4, 52, 52)); i++; }
            b.Save(Path.Combine(dir, "icons.png"));
        }
        using (var b = new Bitmap(900, 335)) using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.FromArgb(120, 170, 220));
            using (var p = Crate.Plane(4, 1, 0)) g.DrawImageUnscaled(p, 10, 10); using (var p = Crate.Plane(4, -1, 1)) g.DrawImageUnscaled(p, 130, 10);
            int x = 10; foreach (char k in "fsgbxp") { using (var c = Crate.Draw(k, false, 4)) g.DrawImageUnscaled(c, x, 70); using (var c = Crate.Draw(k, true, 4)) g.DrawImageUnscaled(c, x + 70, 98); x += 145; }
            x = 0; foreach (var id in new[] { "cat", "trex", "rock", "unicorn", "bat" }) { using (var c = Art.ToBitmap(Art.Freeze(Art.Pet(Species.Find(id), 24, x % 2 == 0 ? 1 : -1, 0, false, true, true, false, 1, ' '), x == 136 ? 8 : -1), 4, 0)) g.DrawImageUnscaled(c, x, 150); x += 136; }
            using (var n = Crate.DrawBomb(false, false, 4)) g.DrawImageUnscaled(n, 700, 10); using (var n = Crate.DrawBomb(true, false, 4)) g.DrawImageUnscaled(n, 750, 10); using (var n = Crate.DrawBomb(true, true, 4)) g.DrawImageUnscaled(n, 800, 10);
            for (int f = 0; f < 6; f++) using (var n = Crate.DrawBoom(f, 4)) g.DrawImageUnscaled(n, f * 140, 245);
            using (var n = Crate.Note("Futterkiste: 2× Karotte, 1× Torte", 14)) g.DrawImageUnscaled(n, 260, 20);
            using (var n = BarButtons.Paint("paw", 40, false)) g.DrawImageUnscaled(n, 600, 15); using (var n = BarButtons.Paint("dice", 40, true)) g.DrawImageUnscaled(n, 645, 15);
            b.Save(Path.Combine(dir, "drop.png"));
        }

        var app = new App(); app.timer.Stop();
        Run2(app, dir);
    }

    static void Run2(App app, string dir)
    {
        app.Run(4);      // UI-Automation braucht einen Moment
        report.Add("Leiste " + Taskbar.Bounds + ", Lücke " + Taskbar.Gap + ", frei " + Taskbar.Free);
        Check("Platz für Knöpfe links reserviert", Taskbar.Gap.IsEmpty || Taskbar.Free.Left == Taskbar.Gap.Left + BarButtons.Reserve && Taskbar.Free.Right == Taskbar.Gap.Right);
        BarButtons.Side = 1; app.tick = 0; app.Run(.1);
        Check("Platz für Knöpfe rechts reserviert", Taskbar.Gap.IsEmpty || Taskbar.Free.Right == Taskbar.Gap.Right - BarButtons.Reserve && Taskbar.Free.Left == Taskbar.Gap.Left);
        BarButtons.Side = 0;

        // Airdrop: jede Sorte auspacken, dann ein echter Flug
        Bag.Foods.Clear();
        foreach (char k in "fsgbxp") { var c = new Crate { Kind = k, X = 500 }; app.crates.Add(c); int before = app.Population; app.Open(c, null); Check("Kiste " + k + ": " + c.Text, c.Opened && c.Text != "" && (k != 'p' || app.Population == before + 1)); }
        app.Run(.1); foreach (var c in app.crates) c.Age = 99; app.Run(.1); Check("Kisten räumen sich weg", app.crates.Count == 0 && app.notes.Count == 0);
        // Bomben: Flucht, Knall, Entschaerfen
        {
            int s = app.Scale(); Farm.On = false; foreach (var p in app.pets) app.Leave(p); app.visible = true; Bag.Foods.Clear();
            var brave = app.Living.First(); brave.X = (Taskbar.Walk.Left + Taskbar.Walk.Right) / 2 + 5; brave.Joy = 80; brave.Do(Act.Sleep, 60);
            var c = new Crate { Kind = '!', X = brave.X - 5, H = 5 }; app.crates.Add(c); int all0 = app.Population; double x0 = brave.X;
            for (int i = 0; i < 400 && !c.Opened; i++) { app.visible = true; app.StepAirdrop(.03, s, true); app.StepPet(brave, .03, s); }
            Check("Bombe: Tier wacht auf und läuft weg (" + (int)Math.Abs(brave.X - x0) + " px), Knall nach " + c.Landed.ToString("0.0") + " s, niemand fehlt: " + c.Text, c.Boom && brave.X - x0 > 30 && brave.Alive && app.Population == all0 && brave.Joy >= 69);
            var d = new Crate { Kind = '!', X = c.X, Landed = 1 }; app.crates.Add(d); app.Open(d, null); for (int i = 0; i < 200; i++) app.StepAirdrop(.03, s, true); Check("Bombe: Klick entschärft, danach kein Knall: " + d.Text, d.Opened && !d.Boom);
            foreach (var k in app.crates.ToList()) k.Age = 99; app.Run(.1);
            foreach (int load in new[] { 0, 1, 2 })
            {
                app.dropLoad = load; int bombs = 0, boxes = 0;
                for (int i = 0; i < 40; i++) { app.Launch(s); app.planeX = app.dropX; app.StepAirdrop(0, s, true); foreach (var k in app.crates.ToList()) { if (k.Bomb) bombs++; else boxes++; app.crates.Remove(k); k.Win.Dispose(); } app.plane.Dispose(); app.plane = null; }
                Check("Ladung " + load + ": " + boxes + " Kisten, " + bombs + " Bomben", load == 0 ? bombs == 0 && boxes == 40 : load == 1 ? boxes == 0 && bombs == 40 : boxes > 5 && bombs > 5);
            }
            app.dropLoad = 0; app.callIn = 0; Farm.On = true;
        }
        app.visible = true;
        if (app.bar)
        {
            app.dropIn = 0; bool flew = false, fell = false, fetched = false; var w = System.Diagnostics.Stopwatch.StartNew();
            Farm.On = false; foreach (var p in app.pets) app.Leave(p);
            while (w.Elapsed.TotalSeconds < 60 && !fetched) { app.Run(.1); flew |= app.plane != null; fell |= app.crates.Any(c => c.H > 0); fetched = app.crates.Any(c => c.Opened); }
            Check("Flug " + flew + ", Fallschirm " + fell + ", von Tier geholt " + fetched + " nach " + (int)w.Elapsed.TotalSeconds + " s", flew && fell && fetched);
            Check("Nächster Flug im eingestellten Abstand", app.dropIn > (app.dropMinutes - 2) * 60); Farm.On = true;
        }
        else report.Add("UEBERSPRUNGEN Flug: Taskleiste ist gerade nicht zu sehen");

        // Mehrere Abenteuer gleichzeitig
        while (app.Living.Count(p => !p.Baby) < 8) app.AddRandom(1);
        var pool = app.Living.Where(p => !p.Baby).ToList(); int all = app.Population;
        app.Begin(pool.Take(2).ToList(), QuestDef.All[0]); app.Begin(pool.Skip(2).Take(1).ToList(), QuestDef.All[3]); app.Begin(pool.Skip(3).Take(3).ToList(), QuestDef.All[0]);
        Check("Drei Abenteuer laufen, kein Tier verloren", app.advs.Count == 3 && app.Population == all);
        app.Run(1); Check("Alle drei kommen voran", app.advs.All(a => a.T > .5));
        app.SwitchNext(); Check("Weiterschalten 3 -> Haus", app.view == null); app.SwitchNext(); Check("Haus -> 1", app.view == app.advs[0]); app.SwitchNext(); Check("1 -> 2", app.view == app.advs[1]); app.Switch(null);
        app.Save(); var names = app.advs.Select(a => a.Quest.Id + ":" + string.Join(",", a.Party.Select(p => p.Name))).ToList(); int homeCount = app.pets.Count;

        // Menue mit laufenden Abenteuern
        app.dropIn = 14 * 60; app.Build(null); app.menu.Show(300, 60); Shot2(app, dir, "menu");
        // Kryoschlaf haelt alles an
        Cryo.Manual = true; app.Run(.1); var cat = app.Living.First(p => p.Home == 0); double food = cat.Food, t = app.advs[0].T, x = cat.X, wait = app.dropIn; app.Run(1);
        Check("Eingefroren: Futter, Ort, Abenteuer, Airdrop stehen", cat.Food == food && cat.X == x && app.advs[0].T == t && app.dropIn == wait);
        app.Feed(cat); Check("Eingefroren: Füttern geht nicht", cat.Meal == null);
        Cryo.Wake(DateTime.Now); app.Run(.5); Check("Geweckt: es geht weiter ohne Zeitsprung", !Cryo.On && app.advs[0].T > t && app.advs[0].T < t + 2);

        // Speichern und Laden
        dropSave(app); var b2 = new App(); b2.timer.Stop();
        Check("Laden: Abenteuer und Gruppen wie vorher", b2.advs.Select(a => a.Quest.Id + ":" + string.Join(",", a.Party.Select(p => p.Name))).SequenceEqual(names));
        Check("Laden: gleich viele Tiere", b2.Population == all && b2.pets.Count == homeCount);
        Check("Laden: Einstellungen", b2.dropMinutes == 45 && b2.breedMax == 13 && b2.dropLoad == 2 && BarButtons.Side == 1 && !BarButtons.Dice && Cryo.Start == 4 && !Cryo.Auto);
        b2.tray.Dispose(); foreach (var p in b2.pets) p.Win.Dispose();

        // Ein Abenteuer zu Ende bringen: 20 Minuten nachholen
        BarButtons.Side = 0; BarButtons.Dice = true;
        foreach (var a in app.advs) a.Last = a.Last.AddMinutes(-20); app.Run(.1);
        Check("Nachholen: kurze Abenteuer fertig, endloses läuft (" + app.advs.Count + ")", app.advs.All(a => a.Quest.Minutes == 0 || a.BossPlaced) && app.advs.Exists(a => a.Quest.Minutes == 0));
        foreach (var a in app.advs.ToList()) app.EndAdventure(a, false); Check("Alle wieder zu Hause", app.pets.Count(p => p.Alive) == all);

        app.tray.Dispose();
    }

    // Alter Spielstand (Version 1.2) liegt schon in dir/save-old: laden, laufen lassen, freie Flaeche der Leiste abbilden
    public static void TestOld(string dir)
    {
        Dir = Path.Combine(dir, "save-old"); int want = File.ReadAllLines(SaveFile).Skip(1).Count(l => !l.StartsWith("!"));
        var app = new App(); app.timer.Stop(); Sounds.Mode = 0;
        Check("Alter Spielstand: alle " + want + " Tiere da", app.Everyone.Count() == want); Check("Vorgaben: Airdrop 30, Nachwuchs 20, Kryo am Wochenende", app.dropMinutes == 30 && app.breedMax == 20 && Cryo.Auto);
        app.Run(4); Action<string> snap = n => { var r = Taskbar.Gap; if (r.IsEmpty) return; using (var b = new Bitmap(Math.Min(r.Width, 1000), r.Height)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, b.Size); b.Save(Path.Combine(dir, n)); } };
        snap("bar.png"); foreach (var p in app.pets) app.Leave(p); Cryo.Manual = true; app.Run(1.5); snap("bar-ice.png"); Cryo.Manual = false; app.tray.Dispose();
        File.WriteAllLines(Path.Combine(dir, "old.txt"), report);
    }

    // Echte Mausklicks auf die Knoepfe. Geklickt wird nur, wenn dort wirklich ein Fenster dieses Programms liegt
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    string Front(Point at)
    {
        var h = WindowFromPoint(at); int pid; GetWindowThreadProcessId(h, out pid); var sb = new System.Text.StringBuilder(99); Native.GetClassName(h, sb, 99);
        var pet = pets.Find(p => p.Win.Handle == h);
        return pid + (pid == System.Diagnostics.Process.GetCurrentProcess().Id ? " (wir)" : "") + " " + sb + (pet != null ? " Tier " + pet.Name : BarButtons.Owns(h) ? " Knopf" : h == menu.Handle ? " Menue" : "");
    }
    bool Click(Func<Rectangle> where, bool right = false)
    {
        var at = Point.Empty; var old = Cursor.Position;
        for (int i = 0; i < 30; i++)
        {
            Run(.05); var r = where(); at = new Point(r.Left + r.Width / 2, r.Top + r.Height / 2);      // die Leiste kann sich jederzeit verschieben
            Cursor.Position = at;
            int pid; GetWindowThreadProcessId(WindowFromPoint(at), out pid);
            if (Cursor.Position != at || pid != System.Diagnostics.Process.GetCurrentProcess().Id) continue;
            report.Add("          " + watch.ElapsedMilliseconds + " Klick bei " + Cursor.Position + " auf " + Front(at) + ", Menue offen: " + menu.Visible);
            mouse_event(right ? 8u : 2u, 0, 0, 0, IntPtr.Zero); mouse_event(right ? 16u : 4u, 0, 0, 0, IntPtr.Zero);
            Run(.4); Cursor.Position = old; return true;
        }
        Cursor.Position = old; report.Add("        nicht geklickt, anderes Fenster davor: " + Front(at)); return false;
    }
    public static void TestClicks(string dir)
    {
        Dir = Path.Combine(dir, "save-click"); if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        Cryo.Auto = false; Sounds.Mode = 0; var app = new App(); app.timer.Stop(); app.Run(4);
        Action<string> log = t => report.Add("          " + app.watch.ElapsedMilliseconds + " " + t);
        app.menu.Opened += (o, e) => log("Menue auf"); app.menu.Closed += (o, e) => log("Menue zu: " + e.CloseReason);
        for (int i = 0; i < 2; i++) { int k = i; var w = BarButtons.WinOf(i); w.MouseDown += (o, e) => log("Knopf " + k + " gedrueckt " + e.Button); w.MouseUp += (o, e) => log("Knopf " + k + " losgelassen, skip " + app.skipOpen); }
        for (int side = 0; side < 2; side++)
        {
            string n = side == 0 ? "Links: " : "Rechts: "; BarButtons.Side = side; app.tick = 0; app.Run(.5);
            Func<Rectangle> paw = () => BarButtons.BoxOf(0), dice = () => BarButtons.BoxOf(1);
            Action<bool> want = open => { if (app.menu.Visible && !open) app.menu.Close(); if (!app.menu.Visible && open) BarButtons.Menu(BarButtons.BoxOf(0)); app.Run(.4); }; var screen = Screen.FromRectangle(Taskbar.Bounds).Bounds;
            Check(n + "Pfote öffnet das Menü", app.Click(paw) && app.menu.Visible);
            Check(n + "Menü ganz auf dem Bildschirm, über der Leiste", screen.Contains(app.menu.Bounds) && app.menu.Bottom <= Taskbar.Bounds.Top);
            want(true); Check(n + "zweiter Klick schließt es", app.Click(paw) && !app.menu.Visible);
            want(false); app.Run(.5); Check(n + "Rechtsklick öffnet es auch", app.Click(paw, true) && app.menu.Visible);
            want(true); int before = app.Population; var item = app.menu.Items.OfType<ToolStripMenuItem>().First(m => m.Text == "Zufälliges Tier");
            Check(n + "Menüpunkt Zufälliges Tier", app.Click(() => app.menu.RectangleToScreen(item.Bounds)) && app.Population == before + 1 && !app.menu.Visible);
            want(false); before = app.Population; Check(n + "Würfel fügt genau ein Tier hinzu", app.Click(dice) && app.Population == before + 1);
        }
        BarButtons.Side = 0; app.tick = 0; app.Run(.3);
        foreach (var p in app.pets) app.Enter(p, true);          // niemand soll die Kiste vorher holen
        var c = new Crate { Kind = 'f', X = Taskbar.Free.Right - 200, Landed = .01 }; c.Win.MouseUp += (o, e) => app.Open(c, null); app.crates.Add(c); app.Run(.3);
        Check("Klick auf die Kiste packt sie aus", app.Click(() => c.Win.Bounds) && c.Opened);
        app.tray.Dispose(); File.WriteAllLines(Path.Combine(dir, "click.txt"), report);
    }

    // Getrennt aufrufbar, damit nichts anderes die Messung stoert
    public static void TestSpeed(string dir)
    {
        Dir = Path.Combine(dir, "save99"); if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        Cryo.Auto = false; Sounds.Mode = 0; var app = new App(); app.timer.Stop(); app.Run(3);
        // Volle Leiste
        app.AddRandom(200); Check("Nicht mehr als " + MaxPets + " Tiere: " + app.Population, app.Population == MaxPets);
        var clock = System.Diagnostics.Stopwatch.StartNew(); app.Run(2);
        foreach (var part in new Dictionary<string, Action> { { "Zeichnen", () => { foreach (var p in app.pets) { p.Clock += .033; app.DrawPet(p, app.Scale()); } } }, { "Hochholen", () => { Native.RaiseAll(app.pets.Where(p => p.Win.Showing).Select(p => p.Win.Handle).ToList()); } }, { "Logik", () => { foreach (var p in app.pets.ToList()) app.StepPet(p, .001, app.Scale()); } }, { "Treffen", () => app.Meet(app.Scale()) }, { "Haus", () => Farm.Draw(app.Scale(), app.Inside, app.Population, .033, IntPtr.Zero, false) }, { "Landschaft", () => Scene.Draw(.033, app.Scale(), IntPtr.Zero, false) }, { "Leiste", () => Taskbar.Update(false) } })
        { clock.Restart(); for (int i = 0; i < 15; i++) part.Value(); report.Add(part.Key + ": " + (clock.Elapsed.TotalMilliseconds / 15).ToString("0.0") + " ms"); }
        clock.Restart(); int n = 0; var own = new double[6]; var ev = new double[6]; var cnt = new int[6]; var lap = new System.Diagnostics.Stopwatch();
        while (clock.Elapsed.TotalSeconds < 5) { app.last = app.watch.Elapsed.TotalSeconds - .033; lap.Restart(); app.Step(); int k = app.tick % 6; own[k] += lap.Elapsed.TotalMilliseconds; lap.Restart(); Application.DoEvents(); ev[k] += lap.Elapsed.TotalMilliseconds; cnt[k]++; n++; }
        for (int k = 0; k < 6; k++) report.Add("Takt " + k + ": Step " + (own[k] / cnt[k]).ToString("0.0") + " ms, Nachrichten " + (ev[k] / cnt[k]).ToString("0.0") + " ms");
        report.Add(app.Population + " Tiere: " + (5000.0 / n).ToString("0.0") + " ms je Takt (33 ms verfügbar), Bilder im Speicher " + sprites.Count + ", Arbeitsspeicher " + System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576 + " MB");
        clock.Restart(); app.Build(null); app.menu.Show(300, 60); report.Add("Menü mit allen Tieren: " + clock.ElapsedMilliseconds + " ms"); app.menu.Close();
        app.menuFor = app.pets[0]; app.Build(app.pets[0]); app.menu.Show(300, 60); app.Shot(app.menu, Path.Combine(dir, "pet.png")); app.menu.Close();
        app.menu.Close(); app.tray.Dispose(); File.WriteAllLines(Path.Combine(dir, "speed.txt"), report);
    }
    static void dropSave(App a) { a.dropMinutes = 45; a.dropLoad = 2; a.breedMax = 13; BarButtons.Side = 1; BarButtons.Dice = false; Cryo.Start = 4; a.Save(); a.dropMinutes = 1; a.dropLoad = 0; a.breedMax = 20; BarButtons.Side = 0; BarButtons.Dice = true; Cryo.Start = 2; Bag.Foods.Clear(); }
    static void Shot2(App app, string dir, string name)
    {
        app.Shot(app.menu, Path.Combine(dir, name + ".png")); int i = 0;
        foreach (var m in app.menu.Items.OfType<ToolStripMenuItem>().Where(m => m.HasDropDownItems && m.Enabled).ToList()) { m.ShowDropDown(); app.Shot(m.DropDown, Path.Combine(dir, name + ++i + ".png")); m.HideDropDown(); }
        app.menu.Close();
    }
}
#endif

#if SHEET
// Wachsen Fenster- oder Grafik-Handles? Windows erlaubt je Programm nur 10000, danach stuerzt es ab.
// Der Spielstand liegt in dir/save-leak
partial class App
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetGuiResources(IntPtr p, int kind);
    public static void TestLeak(string dir)
    {
        Dir = Path.Combine(dir, "save-leak"); Sounds.Mode = 0;
        var app = new App(); app.timer.Stop(); Cryo.Auto = false; Cryo.Manual = false; Sounds.Mode = 0; app.dropMinutes = 0;
        var me = System.Diagnostics.Process.GetCurrentProcess();
        Action<string, int, Action> part = (name, n, go) =>
        {
            for (int i = 0; i < 3; i++) go();      // Zwischenspeicher fuellen
            GC.Collect(); GC.WaitForPendingFinalizers(); int g = GetGuiResources(me.Handle, 0), u = GetGuiResources(me.Handle, 1); me.Refresh(); int k = me.HandleCount;
            for (int i = 0; i < n; i++) go();
            int g1 = GetGuiResources(me.Handle, 0), u1 = GetGuiResources(me.Handle, 1);
            GC.Collect(); GC.WaitForPendingFinalizers(); me.Refresh(); int g2 = GetGuiResources(me.Handle, 0), u2 = GetGuiResources(me.Handle, 1);
            Check(string.Format("{0,-25} {1,4}x  GDI {2} -> {3} (aufgeräumt {4})  USER {5} -> {6} (aufgeräumt {7})  Kernel {8} -> {9}", name, n, g, g1, g2, u, u1, u2, k, me.HandleCount), g2 - g < Math.Max(20, n / 4) && u2 - u < Math.Max(20, n / 4));
            File.WriteAllLines(Path.Combine(dir, "leak.txt"), report);
        };
        Action step = () => { app.last = app.watch.Elapsed.TotalSeconds - .05; app.Step(); Application.DoEvents(); };
        app.Run(3); report.Add("Tiere " + app.Population + ", Leiste sichtbar " + app.visible + ", frei " + Taskbar.Free);
        part("Zu Hause", 300, step);
        part("Airdrop", 4, () => { app.Launch(app.Scale()); for (int i = 0; i < 40; i++) step(); foreach (var c in app.crates.ToList()) { c.H = 0; c.Landed = 1; app.Open(c, null); c.Age = 7; } if (app.plane != null) { app.plane.Dispose(); app.plane = null; } step(); });
        part("Bomben", 6, () => { var c = new Crate { Kind = '!', X = Taskbar.Walk.Left + 900, Landed = 3.8 }; app.crates.Add(c); for (int i = 0; i < 25; i++) step(); c.Age = 7; step(); });
        part("Ball", 20, () => { app.Throw(); step(); foreach (var i in app.items.ToList()) app.Drop(i); step(); });
        part("Tier dazu und weg", 20, () => { var p = app.NewPet(Species.All[0]); step(); app.Remove(p); });
        part("Hauptmenü", 40, () => { app.Build(null); app.menu.Show(300, 60); Application.DoEvents(); app.menu.Close(); });
        part("Tiermenü", 40, () => { app.menuFor = app.pets[0]; app.Build(app.pets[0]); app.menu.Show(300, 60); Application.DoEvents(); app.menu.Close(); });
        part("Untermenüs", 12, () => { app.Build(null); app.menu.Show(300, 60); foreach (var m in app.menu.Items.OfType<ToolStripMenuItem>().Where(m => m.HasDropDownItems && m.Enabled).ToList()) { m.ShowDropDown(); Application.DoEvents(); m.HideDropDown(); } app.menu.Close(); });
        part("Kryoschlaf", 10, () => { Cryo.Manual = !Cryo.Manual; for (int i = 0; i < 5; i++) step(); }); Cryo.Manual = false; step();
        part("Speichern", 20, () => app.Save());
        foreach (var a in app.advs.ToList()) app.EndAdventure(a, false);
        app.Begin(app.Living.Where(p => !p.Baby).Take(3).ToList(), QuestDef.All[0]);
        part("Abenteuer im Bild", 300, step); app.Switch(null); part("Abenteuer im Hintergrund", 200, step);
        app.tray.Dispose();
    }
}

// Fehler aus dem Video vom 22.12.2026: Leiste mit offenem Windows-Kontextmenue, eigenes Menue und Taskleiste vor den Tieren
partial class App
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    public static void TestBar(string dir)
    {
        Dir = Path.Combine(dir, "save-bar"); if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        Cryo.Auto = false; Sounds.Mode = 0; var app = new App(); app.timer.Stop(); app.Run(4);
        var tray = Native.FindWindow("Shell_TrayWnd", null); var gap = Taskbar.Gap; report.Add("Lücke " + gap);
        var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 1000; i++) Native.Covered(); report.Add("Nachsehen, ob verdeckt: " + (clock.Elapsed.TotalMilliseconds / 1000).ToString("0.000") + " ms");

        // Taskleiste schiebt sich davor: nach einem Takt muessen wir wieder vorn sein, egal in welchem Takt
        int seen = 0, late = 0;
        for (int i = 0; i < 12; i++) { Native.SetWindowPos(tray, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10); if (Native.Covered()) seen++; app.Step(); if (Native.Covered()) late++; Application.DoEvents(); }
        Check("Taskleiste davor (" + seen + " von 12 mal): nach einem Takt noch verdeckt: " + late, seen > 6 && late == 0);

        // Eigenes Menue: kein Symbol in der Leiste, also bleibt die Luecke gleich
        app.Build(null); app.menu.Show(new Point(gap.Left + 300, gap.Top - 4), ToolStripDropDownDirection.AboveRight); Native.SetForegroundWindow(app.menu.Handle);
        bool same = true; clock.Restart(); while (clock.Elapsed.TotalSeconds < 6) { app.Run(.1); same &= Taskbar.Gap == gap; }
        Check("Eigenes Menü offen (" + app.menu.Visible + "): Lücke bleibt " + Taskbar.Gap, same && app.menu.Visible); app.menu.Close(); app.Run(.3);

        // Kontextmenue von Windows
        var old = Cursor.Position; int y = gap.Top + gap.Height / 4, x = gap.Right - 60;
        while (x > gap.Left + 400 && GetAncestor(WindowFromPoint(new Point(x, y)), 2) != tray) x -= 7;
        if (x <= gap.Left + 400) report.Add("UEBERSPRUNGEN: keine freie Stelle auf der Leiste gefunden");
        else
        {
            Cursor.Position = new Point(x, y); mouse_event(8, 0, 0, 0, IntPtr.Zero); mouse_event(16, 0, 0, 0, IntPtr.Zero);
            same = true; clock.Restart(); while (clock.Elapsed.TotalSeconds < 6) { app.Run(.1); same &= Taskbar.Gap == gap; }
            using (var b = new Bitmap(gap.Right, 160)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(0, gap.Bottom - 160, 0, 0, b.Size); b.Save(Path.Combine(dir, "context.png")); }
            SendKeys.SendWait("{ESC}"); Cursor.Position = old;
            Check("Windows-Kontextmenü offen: Lücke bleibt " + Taskbar.Gap, same);
        }
        app.tray.Dispose(); File.WriteAllLines(Path.Combine(dir, "bar.txt"), report);
    }
}
#endif
