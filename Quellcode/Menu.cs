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

    static Bitmap Face(Pet p) { return p.Alive ? Portrait(p.Look, p.Shown) : Portrait(Species.Grave); }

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
        var doner = Mi("Döner für alle", AdvView.Icon(FoodDef.Doner.Art, 0), () => Living.ToList().ForEach(q => Feed(q, FoodDef.Doner, true))); doner.Enabled = feed.Enabled; c.Add(doner);
        var ball = Sub("Spielzeug werfen", "ball", ToyItems); ball.Enabled = !Cryo.On && Living.Any(q => q.Home == 0); c.Add(ball);
        c.Add(Line());

        if (viewAdv) c.Add(Mi("Nach Hause wechseln", "house", () => Switch(null)));
        c.Add(Sub("Abenteuer" + (advs.Count > 0 ? "  (" + advs.Count + " unterwegs)" : ""), "sword", QuestItems));
        c.Add(Mi("Abenteuerbuch …", "book", () => AdvForms.Book(pets, advs, q => { var g = GangOf(q); return g == null ? "–" : g.Name; })));
        c.Add(Mi("Stammbaum …", "egg", () => ShowFamily()));
        c.Add(Sub("Gangs und Gefechte" + (war != null ? "  (läuft gerade)" : ""), "skull", WarItems));
        c.Add(Line());

        c.Add(Sub("Airdrop", "drop", DropItems));
        c.Add(Sub("Kryoschlaf" + (Cryo.On ? "  (aktiv)" : ""), "snow", CryoItems));
        c.Add(Sub("Landschaft", "tree", LandItems));
        c.Add(Sub("Einstellungen", "gear", SettingItems));
        c.Add(Line());
        c.Add(Mi(hidden ? "Tiere wieder zeigen" : "Tiere verstecken", "eye", () => hidden = !hidden));
        c.Add(Mi("Beenden", "exit", Quit));
    }

    void ToyItems(ToolStripItemCollection c)
    {
        c.Add(Mi("Zufällig", "dice5", () => Throw()));
        foreach (var g in ToyDef.All.GroupBy(t => t.Group))
        {
            c.Add(Line()); c.Add(Info(g.Key));
            foreach (var t in g) { var toy = t; c.Add(Mi(t.Title, AdvView.Icon(t.Art, 0), () => Throw(toy))); }
        }
    }

    void AnimalItems(ToolStripItemCollection c)
    {
        Func<Pet, ToolStripItem> one = q => Sub(q.Name, Face(q), x => PetItems(x, q));
        var live = Living.OrderBy(q => q.Name).ToList(); var dead = pets.Where(q => !q.Alive && q.Back <= 0).ToList(); var back = pets.Where(q => !q.Alive && q.Back > 0).ToList();
        if (live.Count <= 14) foreach (var q in live) c.Add(one(q));
        else foreach (var g in live.GroupBy(q => q.Kind.Id).OrderBy(g => g.First().Kind.Title))
        {
            var list = g.ToList(); var kind = list[0].Kind;
            c.Add(list.Count == 1 ? one(list[0]) : Sub(kind.Title + "  (" + list.Count + ")", Portrait(kind), x => { foreach (var q in list) x.Add(one(q)); }));
        }
        if (back.Count > 0) c.Add(Sub("Ausgeschaltet, kommen wieder  (" + back.Count + ")", "bolt", x =>
        {
            foreach (var q in back) x.Add(one(q));
            x.Add(Line()); x.Add(Mi("Alle sofort zurückholen", "heart", () => back.Where(pets.Contains).ToList().ForEach(Revive)));
        }));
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
            if (p.Back > 0) { c.Add(Info("Steht " + Wait(p.Back) + " wieder auf", Icons.Get("clock"))); c.Add(Mi("Sofort zurückholen", "heart", () => Revive(p))); }
            else c.Add(Mi("Grabstein entfernen", "trash", () => Remove(p)));
            return;
        }
        c.Add(Info(p.Kind.Title + (p.Baby ? "-Baby" : "") + " – " + p.Mood, Icons.Get("info")));
        c.Add(Info("Stufe " + p.Level + "  ·  EP " + (int)p.Xp + " / " + (int)Adventure.Need(p.Level), Icons.Get("star")));
        c.Add(Info("Satt " + (int)p.Food + " %  ·  Freude " + (int)p.Joy + " %", Icons.Get("bowl")));
        c.Add(Info(p.Defuse == 0 ? "Bomben entschärfen: noch nicht gelernt (Abenteuer „Die Bombenschule“)" : "Bomben entschärfen: Stufe " + p.Defuse + " von " + Adventure.MaxDefuse + "  (" + BombDef.All.Min(b => b.Chance(p.Defuse)) + "–" + BombDef.All.Max(b => b.Chance(p.Defuse)) + " %)", Icons.Get("bomb")));
        if (p.Life < 99 || p.Side > 0) c.Add(Info("Leben " + (int)p.Life + " %", Icons.Get("heart")));
        if (p.Parents != "") c.Add(Info("Kind von " + p.Parents, Icons.Get("egg")));
        if (p.Baby) c.Add(Info("Erwachsen in " + Math.Max(1, (int)Math.Ceiling((Pet.GrowTime - p.Age) / 60)) + " Min.", Icons.Get("clock")));
        if (p.Food <= 0) c.Add(Info("Verhungert in " + Math.Max(1, (int)Math.Ceiling((StarveTime - p.Starve) / 60)) + " Min.!", Icons.Get("skull")));
        c.Add(Line());
        bool awake = !Cryo.On;
        var pat = Mi("Streicheln", "heart", () => Stroke(p)); pat.Enabled = awake; c.Add(pat);
        var feed = Mi("Füttern", "bowl", () => Feed(p)); feed.Enabled = awake; c.Add(feed);
        var doner = Mi("Döner spendieren", AdvView.Icon(FoodDef.Doner.Art, 0), () => Feed(p, FoodDef.Doner, true)); doner.Enabled = awake; c.Add(doner);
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
        if (!p.Baby)
        {
            var mine = GangOf(p);
            c.Add(Sub("Gang: " + (mine == null ? "keine" : mine.Name), "flag", x =>
            {
                x.Add(Option("Keine", mine == null, () => Join(p, null)));
                foreach (var g in gangs) { var gg = g; var o = Option(g.Name + "  (" + Members(g).Count() + " von " + GangSize + ")", mine == g, () => { if (gangs.Contains(gg)) Join(p, gg); }); o.Enabled = mine == g || Members(g).Count() < GangSize; x.Add(o); }
                x.Add(Line());
                var make = Mi("Neue Gang gründen …", "plus", () => { string n = Ask("", "Name der Gang"); if (n == null) return; Join(p, null); var g = Found(n); if (g != null) { Join2(p, g); Save(); } }); make.Enabled = gangs.Count < MaxGangs; x.Add(make);
            }));
        }
        c.Add(Mi("Familie ansehen …", "egg", () => ShowFamily(p)));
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
                if (a.Own) { s.Add(Info("Auf eigene Faust losgezogen", Icons.Get("info"))); if (manual) s.Add(Mi("Kämpfe hier auch selbst steuern", "sword", () => a.Own = false)); }
                s.Add(Mi("Heimrufen (Beute behalten)", "house", () => { if (advs.Contains(a)) EndAdventure(a, false); }));
            }));
        }
        if (advs.Count > 0) c.Add(Line());
        bool able = Living.Any(q => !q.Baby), room = advs.Count < MaxQuests;
        var start = Mi(!room ? "Mehr als " + MaxQuests + " Abenteuer gehen nicht" : !able ? "Kein erwachsenes Tier zu Hause" : advs.Count > 0 ? "Weiteres Abenteuer starten …" : "Abenteuer starten …", "plus", StartAdventure);
        start.Enabled = able && room && !Cryo.On; c.Add(start);
        if (advs.Count > 1) c.Add(Mi("Alle heimrufen", "house", () => advs.ToList().ForEach(a => EndAdventure(a, false))));
        c.Add(Toggle("Kämpfe selbst steuern", manual, () => manual = !manual));
        c.Add(Toggle("Tiere ziehen auch selbst los", roam, () => roam = !roam));
    }

    void WarItems(ToolStripItemCollection c)
    {
        c.Add(Info(war != null ? war.Name[0] + " gegen " + war.Name[1] : warMode == 0 ? "Zurzeit herrscht Frieden" : warMinutes == 0 ? "Gefechte nur von Hand" : "Nächstes Gefecht: " + Wait(warIn), Icons.Get("info")));
        if (war != null) c.Add(Mi("Gefecht abbrechen", "exit", () => EndWar(-1, true)));
        else
        {
            var now = Mi("Gefecht jetzt starten", "bomb", () =>
            {
                if (viewAdv) Switch(null);
                if (!StartWar(true)) tray.ShowBalloonTip(6000, "Keine Gegner", "Draußen braucht es mindestens zwei erwachsene Tiere, die nicht zur selben Gang gehören.", ToolTipIcon.Info);
            });
            now.Enabled = warMode > 0 && visible && !Cryo.On; c.Add(now);
        }
        c.Add(Line());
        c.Add(Info("Wer ausgeschaltet wird …", Icons.Get("skull")));
        c.Add(Option("… steht nach 10 Minuten wieder auf", warMode == 1, () => warMode = 1));
        c.Add(Option("… ist endgültig weg (Grabstein)", warMode == 2, () => warMode = 2));
        c.Add(Option("Frieden: keine Gefechte", warMode == 0, () => { warMode = 0; EndWar(-1, true); }));
        var often = Sub("Wie oft: " + (warMinutes == 0 ? "nur von Hand" : "alle " + warMinutes + " Minuten"), "clock", x =>
        {
            int[] steps = { 5, 15, 30, 60 }; Action<int> set = m => { warMinutes = m; warIn = Math.Max(1, m) * 60; };
            foreach (int m in steps) { int v = m; x.Add(Option("Alle " + m + " Minuten", warMinutes == m, () => set(v))); }
            x.Add(Option("Nur von Hand", warMinutes == 0, () => set(0)));
        });
        often.Enabled = warMode > 0; c.Add(often);
        c.Add(Line());
        if (gangs.Count == 0) c.Add(Info("Noch keine Gang. Gründen: Rechtsklick auf ein Tier → Gang", Icons.Get("flag")));
        foreach (var g in gangs)
        {
            var gg = g; var all = Members(g).ToList();
            c.Add(Sub(g.Name + "  (" + all.Count + ")", Swatch(Art.Extra(g.Color)), x =>
            {
                foreach (var q in all) x.Add(Info(q.Name + "  –  Stufe " + q.Level + (q.Alive ? "" : ", ausgeschaltet"), Face(q)));
                x.Add(Line());
                x.Add(Mi("Umbenennen …", "pencil", () => { string n = Ask(gg.Name, "Name der Gang"); if (n != null) { gg.Name = n; Save(); } }));
                x.Add(Mi("Gang auflösen", "trash", () => { Dissolve(gg); Save(); }));
            }));
        }
        c.Add(Toggle("Gangs bilden sich von selbst", gangAuto, () => gangAuto = !gangAuto));
        c.Add(Line());
        var stock = BombDef.All.Where(b => Bag.Count(Bag.Bombs, b.Id) > 0).Select(b => Bag.Count(Bag.Bombs, b.Id) + "× " + b.Title).ToList();
        c.Add(Info("Bombenlager: " + (stock.Count == 0 ? "leer (entschärfte Bomben landen hier)" : string.Join(", ", stock)), Icons.Get("bomb")));
    }

    void DropItems(ToolStripItemCollection c)
    {
        c.Add(Info(Cryo.On ? "Pause während des Kryoschlafs" : dropMinutes == 0 ? "Zurzeit fliegt kein Flugzeug" : "Nächstes Flugzeug: " + Wait(dropIn), Icons.Get(dropLoad == 1 ? "bomb" : "plane")));
        var now = Mi(callIn > 0 ? "Flugzeug rufen (wieder " + Wait(callIn) + ")" : "Flugzeug jetzt rufen", "plane", () => { if (callIn <= 0 && plane == null) { if (viewAdv) Switch(null); Launch(Scale()); } });
        now.Enabled = callIn <= 0 && plane == null && visible && !Cryo.On && crates.Count(k => !k.Opened) < MaxCrates; c.Add(now);
        c.Add(Line());
        c.Add(Info("Was wird abgeworfen?", Icons.Get("drop")));
        string[] loads = { "Kisten", "Bomben (Klick entschärft)", "Zufällig: Kisten oder Bomben", "Nur Waffenkisten" };
        for (int i = 0; i < loads.Length; i++) { int v = i; c.Add(Option(loads[i], dropLoad == i, () => dropLoad = v)); }
        var sorts = Sub("Bombenarten  (" + BombDef.Picked.Count + " von " + BombDef.All.Count + ")", "bomb", x =>
        {
            foreach (var b in BombDef.All)
            {
                var d = b; bool on = BombDef.Picked.Contains(b.Id);
                var t = Toggle(b.Title + "  –  " + b.Info, on, () => { if (on) BombDef.Picked.Remove(d.Id); else BombDef.Picked.Add(d.Id); }); t.Enabled = !on || BombDef.Picked.Count > 1; x.Add(t);      // eine muss uebrig bleiben
            }
            x.Add(Line()); x.Add(Mi("Alle Arten", "bomb", () => { foreach (var b in BombDef.All) BombDef.Picked.Add(b.Id); Save(); }));
            foreach (var b in BombDef.All) { var d = b; x.Add(Mi("Nur " + b.Title, Crate.DrawBomb(b, true, false, 2), () => { BombDef.Picked.Clear(); BombDef.Picked.Add(d.Id); Save(); })); }
        });
        sorts.Enabled = dropLoad == 1 || dropLoad == 2; c.Add(sorts);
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
        c.Add(Toggle("Nahrung wächst  (Klick erntet Reifes)", grow, () => grow = !grow));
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
        Dir = Path.Combine(dir, "save"); if (Directory.Exists(Dir)) Directory.Delete(Dir, true); Directory.CreateDirectory(dir);
        if (Part > 0)          // die langsamen Teile einzeln, damit sie nebeneinander laufen koennen
        {
            Cryo.Auto = false; Sounds.Mode = 0; var one = new App(); one.timer.Stop(); one.warMinutes = 0; one.roam = one.grow = one.gangAuto = false; one.dropMinutes = 0; one.Run(4); Farm.On = false; foreach (var p in one.pets) one.Leave(p);
            TestNew(one, one.Scale(), dir); one.tray.Dispose(); return;
        }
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
            int x = 10; foreach (char k in "fsgwxp") { using (var c = Crate.Draw(k, false, 4)) g.DrawImageUnscaled(c, x, 70); using (var c = Crate.Draw(k, true, 4)) g.DrawImageUnscaled(c, x + 70, 98); x += 145; }
            x = 0; foreach (var id in new[] { "cat", "trex", "rock", "unicorn", "bat" }) { using (var c = Art.ToBitmap(Art.Freeze(Art.Pet(Species.Find(id), 24, x % 2 == 0 ? 1 : -1, 0, false, true, true, false, 1, ' '), x == 136 ? 8 : -1), 4, 0)) g.DrawImageUnscaled(c, x, 150); x += 136; }
            for (int f = 0; f < 6; f++) using (var n = Crate.DrawBoom(BombDef.All[f], 3, 4)) g.DrawImageUnscaled(n, f * 140, 245);
            using (var n = Crate.Note("Futterkiste: 2× Karotte, 1× Torte", 14)) g.DrawImageUnscaled(n, 260, 20);
            using (var n = BarButtons.Paint("paw", 40, false)) g.DrawImageUnscaled(n, 600, 15); using (var n = BarButtons.Paint("dice", 40, true)) g.DrawImageUnscaled(n, 645, 15);
            b.Save(Path.Combine(dir, "drop.png"));
        }
        using (var b = new Bitmap(900, 230)) using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.FromArgb(120, 170, 220)); int x = 10;
            foreach (var d in BombDef.All) { using (var n = Crate.DrawBomb(d, false, false, 4)) g.DrawImageUnscaled(n, x, 5); using (var n = Crate.DrawBomb(d, true, false, 4)) g.DrawImageUnscaled(n, x + 46, 5); using (var n = Crate.DrawBomb(d, true, true, 4)) g.DrawImageUnscaled(n, x + 92, 5); x += 146; }
            x = 10; foreach (var id in Garden.Concat(new[] { "gold" })) { using (var n = Plant.Draw(FoodDef.All.Find(q => q.Id == id), 3, 4)) g.DrawImageUnscaled(n, x, 65); x += 46; }
            for (int i = 0; i < 3; i++) { using (var n = Plant.Draw(FoodDef.All[0], i, 4)) g.DrawImageUnscaled(n, x, 65); x += 46; }
            using (var n = Missile.Draw(BombDef.Grenade, null, 4)) g.DrawImageUnscaled(n, x, 65); using (var n = Missile.Draw(null, GearDef.Find("rifle"), 4)) g.DrawImageUnscaled(n, x + 40, 65); using (var n = Missile.Draw(null, GearDef.Find("squirt"), 4)) g.DrawImageUnscaled(n, x + 80, 65);
            x = 0; foreach (char k in "rbyvgo") { var p = new Pet { Kind = Species.All[x / 136 * 3], Band = k }; using (var n = Art.ToBitmap(Art.Pet(p.Look, 24, 1, 0, false, false, false, false, 0, ' ', false, p.Shown), 4, 0)) g.DrawImageUnscaled(n, x, 125); x += 136; }
            b.Save(Path.Combine(dir, "new.png"));
        }

        var app = new App(); app.timer.Stop(); app.warMinutes = 0; app.roam = app.grow = app.gangAuto = false; app.dropMinutes = 30;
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
        foreach (char k in "fsgwbxp") { var c = new Crate { Kind = k, X = 500 }; app.crates.Add(c); int before = app.Population; app.Open(c, null); Check("Kiste " + k + ": " + c.Text, c.Opened && c.Text != "" && (k != 'p' || app.Population == before + 1)); }
        app.Run(.1); foreach (var c in app.crates) c.Age = 99; app.Run(.1); Check("Kisten räumen sich weg", app.crates.Count == 0 && app.notes.Count == 0);
        // Bomben: Flucht, Knall, Entschaerfen
        {
            int s = app.Scale(); Farm.On = false; foreach (var p in app.pets) app.Leave(p); app.visible = true; Bag.Foods.Clear(); foreach (var i in app.items.ToList()) app.Drop(i);      // der Ball aus der Spielzeugkiste wuerde ablenken
            var brave = app.Living.First(); brave.X = (Taskbar.Walk.Left + Taskbar.Walk.Right) / 2 + 5; brave.Joy = 80; brave.Do(Act.Sleep, 60);
            var c = new Crate { Kind = '!', X = brave.X - 5, H = 5 }; app.crates.Add(c); int all0 = app.Population; double x0 = brave.X;
            for (int i = 0; i < 400 && app.crates.Contains(c); i++) { app.visible = true; app.StepAirdrop(.03, s, true); app.StepPet(brave, .03, s); }
            Check("Bombe: Tier wacht auf und läuft weg (" + (int)Math.Abs(brave.X - x0) + " px), Knall nach " + c.Landed.ToString("0.0") + " s, niemand fehlt: " + app.crates.Last().Text, app.crates.Any(k => k.Boom) && brave.X - x0 > 30 && brave.Alive && app.Population == all0 && brave.Joy >= 69);
            var d = new Crate { Kind = '!', X = c.X, Landed = 1 }; app.crates.Add(d); app.Open(d, null); for (int i = 0; i < 200; i++) app.StepAirdrop(.03, s, true); Check("Bombe: Klick entschärft, danach kein Knall: " + d.Text, d.Opened && !d.Boom && Bag.Count(Bag.Bombs, "classic") == 1);
            TestNew(app, s, dir);
            foreach (var k in app.crates.ToList()) k.Age = 99; app.Run(.1);
            foreach (int load in new[] { 0, 1, 2, 3 })
            {
                app.dropLoad = load; int bombs = 0, boxes = 0;
                for (int i = 0; i < 40; i++) { app.Launch(s); app.planeX = app.dropX; app.StepAirdrop(0, s, true); foreach (var k in app.crates.ToList()) { if (k.Bomb) bombs++; else boxes++; app.crates.Remove(k); k.Win.Dispose(); } app.plane.Dispose(); app.plane = null; }
                Check("Ladung " + load + ": " + boxes + " Kisten, " + bombs + " Bomben", load == 0 || load == 3 ? bombs == 0 && boxes == 40 : load == 1 ? boxes == 0 && bombs == 40 : boxes > 5 && bombs > 5);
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
        var gang = app.Found("Testbande"); app.Join2(pool[0], gang); app.Join2(pool[7], gang); pool[7].Defuse = 3; pool[7].Life = 60; app.Seed(FoodDef.All[0], Taskbar.Free.Left + 500, 50); Bag.Bombs["ice"] = 4; app.advs.ForEach(a => a.Own = false);
        app.Begin(pool.Take(2).ToList(), QuestDef.All[0], true); app.Switch(app.advs[0]); app.Begin(pool.Skip(2).Take(1).ToList(), QuestDef.All[3]); app.Begin(pool.Skip(3).Take(3).ToList(), QuestDef.All[0]);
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
        var g7 = b2.pets.Find(p => p.Name == pool[7].Name); Check("Laden: Gang, Entschärfen, Leben, Bomben, Pflanze, eigenes Abenteuer", b2.gangs.Count == 1 && b2.gangs[0].Name == "Testbande" && b2.Members(b2.gangs[0]).Count() == 2 && g7.Defuse == 3 && g7.Band == b2.gangs[0].Color && g7.Life >= 60 && Bag.Bombs["ice"] == 4 && b2.plants.Count == 1 && b2.plants[0].Food.Id == "carrot" && b2.advs[0].Own && !b2.advs[1].Own);
        Check("Laden: neue Einstellungen", b2.warMode == 2 && b2.warMinutes == 30 && !b2.gangAuto && !b2.roam && !b2.grow && BombDef.Picked.SetEquals(new[] { "ice", "stink" })); app.warMode = 1; app.warMinutes = 0;
        Check("Laden: Einstellungen", b2.dropMinutes == 45 && b2.breedMax == 13 && b2.dropLoad == 2 && BarButtons.Side == 1 && !BarButtons.Dice && Cryo.Start == 4 && !Cryo.Auto);
        b2.tray.Dispose(); foreach (var p in b2.pets) p.Win.Dispose(); foreach (var q in b2.plants) q.Win.Dispose();

        // Ein Abenteuer zu Ende bringen: 20 Minuten nachholen
        BarButtons.Side = 0; BarButtons.Dice = true;
        foreach (var a in app.advs) a.Last = a.Last.AddMinutes(-20); app.Run(.1);
        Check("Nachholen: kurze Abenteuer fertig, endloses läuft (" + app.advs.Count + ")", app.advs.All(a => a.Quest.Minutes == 0 || a.BossPlaced) && app.advs.Exists(a => a.Quest.Minutes == 0));
        foreach (var a in app.advs.ToList()) app.EndAdventure(a, false); Check("Alle wieder zu Hause", app.pets.Count(p => p.Alive) == all);

        app.tray.Dispose();
    }

    // Alles aus 1.5.0: Entschaerfen, Bombenarten, Gangs, Gefechte, eigene Abenteuer, Pflanzen. In Schritten statt in Echtzeit
    public static int Part;                    // 0 = kurz im Gesamttest, 1 Entschaerfen und Bomben, 2 Gefechte, 3 der Rest
    static void TestNew(App app, int s, string dir)
    {
        if (Part == 0) return;
        Action clear = () => { foreach (var k in app.crates.ToList()) { app.crates.Remove(k); k.Win.Dispose(); } };
        Action tick = () => { app.visible = true; app.StepAirdrop(.03, s, true); app.StepWar(.03, s, true); app.StepPlants(.03, s); foreach (var p in app.pets.ToList()) app.StepPet(p, .03, s); };
        while (app.Living.Count(p => !p.Baby) < 8) app.AddRandom(1);
        double mid = (Taskbar.Walk.Left + Taskbar.Walk.Right) / 2.0; Action rest = () => { foreach (var p in app.Living) { p.Food = p.Joy = 90; p.Life = 100; p.Ice = p.Air = p.VX = p.VY = 0; p.Home = p.GoingHome = 0; p.Prey = null; p.Do(Act.Idle, 1); } };

        if (Part == 4) { TestFamily(app, s, dir, tick, rest); return; }
        // Entschaerfen: Quote je Stufe, ohne Faehigkeit nie
        if (Part == 1) foreach (int skill in new[] { 0, 1, 3, 5 })
        {
            int ok = 0, tries = 0, n = 150; var hero = app.Living.First(p => !p.Baby); foreach (var p in app.pets) p.Defuse = 0; hero.Defuse = skill;
            for (int i = 0; i < n; i++)
            {
                clear(); rest(); hero.X = mid - 100 * s; var c = new Crate { Kind = '!', Def = BombDef.All[1], X = mid, H = 40 * s }; app.crates.Add(c); bool ran = false;
                for (int k = 0; k < 500 && app.crates.Contains(c) && !c.Opened; k++) { tick(); ran |= c.Finder == hero; }
                if (ran) tries++; if (c.Opened) ok++;
            }
            int want = BombDef.All[1].Chance(skill); Check("Entschärfen Stufe " + skill + " bei Dynamit: " + tries + " Versuche, " + ok + " von " + n + " geschafft (soll " + want + " %)", skill == 0 ? ok == 0 && tries == 0 : tries == n && Math.Abs(ok * 100.0 / n - want) < 13);
        }
        foreach (var p in app.pets) p.Defuse = 0;
        if (Part == 1)          // Flucht: Tiere direkt neben der Bombe, eines davon gerade auf dem Heimweg
        {
            int hit = 0, homeward = 0; Farm.Box = new Rectangle(Taskbar.Walk.Left, Taskbar.Walk.Top, 60, 40);
            for (int i = 0; i < 40; i++)
            {
                clear(); rest(); var v = app.Living.First(p => !p.Baby); foreach (var p in app.pets) if (p != v) p.X = Taskbar.Walk.Right; v.X = mid + 5 * s; v.Do(Act.Idle, 1); if (i % 2 == 0) { v.GoingHome = 1; homeward++; }
                var c = new Crate { Kind = '!', X = mid, Landed = .01 }; app.crates.Add(c); for (int k = 0; k < 400 && app.crates.Contains(c); k++) { app.StepAirdrop(.03, s, true); app.StepPet(v, .03, s); } if (v.Life < 100) hit++;
            }
            Farm.Box = Rectangle.Empty; Check("Flucht vor 40 Bomben (" + homeward + " mal auf dem Heimweg): " + hit + " getroffen", hit == 0);
        }
        // Jede Bombenart: Wirkung auf ein Tier direkt daneben
        if (Part == 1) foreach (var d in BombDef.All)
        {
            clear(); rest(); var v = app.Living.First(p => !p.Baby); v.X = mid; app.Blast(mid + 8 * s, d, null, s); double top = 0, hurt = 100; bool ice = v.Ice > 0;
            double joy = v.Joy; for (int k = 0; k < 120; k++) { tick(); top = Math.Max(top, v.Air); hurt = Math.Min(hurt, v.Life); }
            Check(d.Title + ": Leben " + (int)hurt + ", Freude " + (int)joy + ", Flughöhe " + (int)top + (ice ? ", eingefroren" : ""), v.Alive && (d.Fx == 'k' ? joy == 100 && hurt == 100 : joy < 90 && hurt < 100) && ice == (d.Fx == 'i') && (top > 0) == (d.Fx == ' ' || d.Fx == 's') && app.shots.Count == 0);
        }
        if (Part == 1) { app.warMode = 0; rest(); var w0 = app.Living.First(p => !p.Baby); w0.X = mid; app.Blast(mid + 5, BombDef.All[1], null, s); Check("Frieden: Bomben verletzen niemanden", w0.Life == 100 && !app.StartWar(true)); app.warMode = 1; return; }
        if (Part == 2) {
        // Gefechte: lose Teams, Gang gegen Einzelne, Gang gegen Gang
        int done = 0, draws = 0, kills = 0, revived = 0, wrong = 0; double secs = 0; var people = app.Population;
        int Runs = 6; var clock = System.Diagnostics.Stopwatch.StartNew(); for (int run = 0; run < Runs; run++)
        {
            File.AppendAllText(Path.Combine(dir, "lauf.txt"), run + " bei " + clock.Elapsed.TotalSeconds.ToString("0.0") + " s\r\n");
            clear(); foreach (var p in app.pets.ToList()) { if (!p.Alive && p.Back > 0) { p.Back = .01; revived++; } } tick(); rest(); foreach (var g in app.gangs.ToList()) app.Dissolve(g);
            var grown = app.Living.Where(p => !p.Baby).ToList(); foreach (var p in grown) { p.Level = 1 + run % 3 * 4; p.Gear[3] = run % 2 == 0 ? null : GearDef.All.Where(g => g.Slot == 3).ElementAt(app.rnd.Next(17)).Id; }
            if (run % 3 > 0) { var g = app.Found(); foreach (var p in grown.Take(3)) app.Join2(p, g); }
            if (run % 3 > 1) { var g = app.Found(); foreach (var p in grown.Skip(3).Take(3)) app.Join2(p, g); }
            Bag.Bombs["ice"] = 5; Bag.Bombs["cluster"] = 5;
            if (!app.StartWar(true)) { report.Add("FEHLER  Gefecht startet nicht"); break; }
            var both = app.war.Team.SelectMany(t => t).ToList(); if (app.war.Team.Any(t => t.Select(p => p.Gang).Distinct().Count() > 1)) wrong++;
            int k = 0; for (; k < 6000 && app.war != null; k++)
            {
                tick(); if (k % 10 == 0) app.DrawWar(s, true, k % 60 == 0); if (both.Any(p => p.Alive && (p.X < Taskbar.Walk.Left || p.X > Taskbar.Walk.Right || p.Life > 100))) wrong++;
            }
            if (app.war == null) done++; secs += k * .03; int gone = both.Count(p => !p.Alive); kills += gone; if (gone == 0 || both.All(p => p.Alive) || app.crates.Any(c => c.Text != null && c.Text.StartsWith("Unent"))) draws++;
            if (both.Any(p => p.Side != 0) || app.shots.Count > 0) wrong++;
        }
        Check("Gefechte: " + done + " von " + Runs + " beendet, " + draws + " unentschieden, " + kills + " ausgeschaltet, im Schnitt " + (int)(secs / Runs) + " s, Regelverstöße " + wrong, done == Runs && draws <= 2 && kills >= Runs && wrong == 0);
        Check("Ausgeschaltete zählen weiter mit (" + app.Population + " von " + people + ")", app.Population == people);
        var lost = app.pets.Find(p => !p.Alive && p.Back > 0); if (lost != null) { lost.Back = 1; for (int k = 0; k < 40; k++) tick(); Check("Steht nach der Zeit wieder auf", lost.Alive && lost.Life > 90); }
        foreach (var p in app.pets.Where(p => !p.Alive && p.Back > 0).ToList()) app.Revive(p); rest();
        // Mittendrin eingreifen: ins Haus, entfernen, Kryoschlaf
        foreach (var g in app.gangs.ToList()) app.Dissolve(g); app.StartWar(true); var some = app.war.Team[0][0]; app.Enter(some, true); app.Remove(app.war.Team[1][0]); tick(); Check("Aus dem Gefecht geholt und entfernt", some.Side == 0 && (app.war == null || !app.war.Team[0].Contains(some))); app.EndWar(-1, true);
        app.Leave(some); rest(); app.StartWar(true); Cryo.Manual = true; app.StepCryo(); Check("Kryoschlaf beendet das Gefecht", app.war == null && app.Living.All(p => p.Side == 0)); Cryo.Manual = false; app.StepCryo();
        // endgueltig
        app.warMode = 2; rest(); var x1 = app.Living.First(p => !p.Baby); var y1 = app.Living.Last(p => !p.Baby); x1.Side = 1; y1.Side = 2; y1.Life = 1; int before = app.Population; app.Hurt(y1, 50, x1); x1.Side = 0; Check("Endgültig: Grabstein (" + y1.Dead + ")", !y1.Alive && y1.Back == 0 && app.Population == before - 1); app.Remove(y1); app.warMode = 1;

        clear(); return; }
        // Gangs von selbst
        while (app.Living.Count(p => !p.Baby) < 10) app.AddRandom(1);
        app.gangAuto = true; var pool = app.Living.Where(p => !p.Baby).ToList(); for (int i = 0; i < 600; i++) { var a = pool[app.rnd.Next(pool.Count)]; var b = pool[app.rnd.Next(pool.Count)]; if (a != b) app.TryGang(a, b); }
        Check("Gangs von selbst: " + string.Join(", ", app.gangs.Select(g => g.Name + " " + app.Members(g).Count())), app.gangs.Count >= 2 && app.gangs.Count <= MaxGangs && app.gangs.All(g => app.Members(g).Count() >= 2 && app.Members(g).Count() <= GangSize) && app.gangs.Select(g => g.Color).Distinct().Count() == app.gangs.Count);
        app.gangAuto = false; foreach (var g in app.gangs.ToList()) app.Dissolve(g); Check("Aufgelöst: keine Halstücher mehr", app.pets.All(p => p.Gang == 0 && p.Band == ' '));

        // Selbst losziehen
        rest(); int own = 0; for (int i = 0; i < 5; i++) if (app.StartOwn()) own++; Check("Eigene Abenteuer: " + string.Join("; ", app.advs.Select(a => a.Quest.Title + " mit " + a.Party.Count)) + ", zu Hause bleiben " + app.Living.Count(), own >= 1 && own <= MaxOwn && app.Living.Count() >= 2 && app.view == null && app.advs.All(a => a.Own));
        app.manual = true; app.StepAdventures(); Check("Eigene Abenteuer kämpfen allein", app.advs.All(a => !a.Ask)); app.manual = false; foreach (var a in app.advs.ToList()) app.EndAdventure(a, false);
        // Bombenschule bringt die Faehigkeit bei, jedes neue Abenteuer laesst sich beenden
        int all = 0; string missing = "";
        foreach (var q in QuestDef.All.Where(q => q.Minutes > 0))
        {
            var a = new Adventure { Quest = q, Seed = 7, Quiet = true }; for (int i = 0; i < 3; i++) { var p = new Pet { Kind = Species.All[i], Name = "T" + i, Level = q.MinLevel + 2 }; p.Hp = Adventure.MaxHp(p); a.Party.Add(p); }
            int bombs = Bag.Bombs.Values.Sum(); var lands = new HashSet<int>(); for (int k = 0; k < 4 * 3600 * 8 && !a.Done; k++) { a.Step(.25); lands.Add(Adventure.BiomeAt(a.Seed, a.X, q.Lands)); }
            if (a.Done && (q.Prize == 'd') == a.Party.All(p => p.Defuse == 1) && (q.Prize != 'b' || Bag.Bombs.Values.Sum() == bombs + 5) && (q.Lands == null || lands.IsSubsetOf(q.Lands))) all++; else missing += " " + q.Id;
        }
        Check("Abenteuer mit Ende: " + all + " von " + QuestDef.All.Count(q => q.Minutes > 0) + " geschafft, Belohnung und Landschaft stimmen" + missing, missing == "");
        AdvForms.Preview = f => { f.Show(); Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(dir, "choose.png")); } f.Hide(); };
        { List<Pet> t; QuestDef q; bool m = false; AdvForms.Choose(app.Living.Where(p => !p.Baby).ToList(), ref m, out t, out q); AdvForms.Preview = null; }

        // Pflanzen
        clear(); rest(); foreach (var i in app.items.ToList()) app.Drop(i); foreach (var q in app.plants.ToList()) app.Uproot(q); var h = app.Living.First(p => !p.Baby);
        var veg = app.Sprout(s); Check("Pflanze sprießt auf der freien Fläche", veg != null && veg.Stage == 0); veg.Age = 89; for (int k = 0; k < 60; k++) tick(); Check("Reif, satte Tiere lassen sie stehen", veg.Stage == 3 && app.plants.Contains(veg));
        h.Food = 40; for (int k = 0; k < 3000 && h.Food < 60; k++) { foreach (var p in app.Living) if (p != h) p.Food = 90; tick(); } Check("Hungriges Tier frisst sie: satt " + (int)h.Food, h.Food > 60 && !app.plants.Contains(veg));
        veg = app.Sprout(s, "berry"); veg.Age = 95; int had = Bag.Count(Bag.Foods, "berry"); app.Harvest(veg); Check("Klick erntet", Bag.Count(Bag.Foods, "berry") == had + 1 && app.plants.Count == 0);
        for (int i = 0; i < 20; i++) app.Sprout(s); Check("Höchstens " + MaxPlants + " Pflanzen: " + app.plants.Count, app.plants.Count >= 3 && app.plants.Count <= MaxPlants); foreach (var q in app.plants.ToList()) app.Uproot(q);

        // Spielzeug: jedes wird gejagt und verschwindet, Fans freuen sich mehr, Wurst macht satt
        foreach (var toy in ToyDef.All)
        {
            clear(); rest(); foreach (var i in app.items.ToList()) app.Drop(i); foreach (var p in app.Living) { p.Food = 50; p.Joy = 20; }
            app.Throw(toy); int k = 0; var it = app.items[0]; for (; k < 1200 && app.items.Count > 0; k++) { foreach (var i in app.items.ToList()) { app.StepItem(i, .03, s); if (app.items.Contains(i)) app.DrawItem(i, s); } tick(); }
            int kicks = it.Kicks; Check(toy.Title + ": " + kicks + " Stöße, weg nach " + (k * .03).ToString("0") + " s, sattestes Tier " + (int)app.Living.Max(p => p.Food), app.items.Count == 0 && kicks >= 3 && (toy.Snack == 0 ? app.Living.Max(p => p.Food) <= 50 : kicks < 6 || app.Living.Max(p => p.Food) > 60));
        }
        { var it = new Item { Ball = true, Toy = ToyDef.All.Find(t => t.Id == "bone") }; app.items.Add(it); var dog = new Pet { Kind = Species.Find("dog"), Name = "D", Joy = 10 }; var cat = new Pet { Kind = Species.Find("cat"), Name = "K", Joy = 10 }; app.Kick(dog, it, s); app.Kick(cat, it, s); app.Drop(it); Check("Knochen: Hund +" + (dog.Joy - 10) + ", Katze +" + (cat.Joy - 10), dog.Joy == 22 && cat.Joy == 16); }
        using (var b = new Bitmap(ToyDef.All.Count * 60, 60)) using (var g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(34, 28, 44)); int x = 5; foreach (var t in ToyDef.All) { using (var n = Art.ToBitmap(Art.Item(t.Art, 0), 7, 0)) g.DrawImageUnscaled(n, x, 5); x += 60; } b.Save(Path.Combine(dir, "toys.png")); }
        app.Build(null); app.menu.Show(300, 60); { var m = app.menu.Items.OfType<ToolStripMenuItem>().First(z => z.Text == "Spielzeug werfen"); m.ShowDropDown(); app.Shot(m.DropDown, Path.Combine(dir, "toymenu.png")); } app.menu.Close();

        int bare = 0; var seen = new HashSet<string>(); for (int i = 0; i < 400; i++) { var q = app.Sprout(s); if (q.Food == null) bare++; else seen.Add(q.Food.Id); app.Uproot(q); }
        Check("400 zufällige Pflanzen: " + bare + " ohne Sorte, " + seen.Count + " Sorten", bare == 0 && seen.Count >= Garden.Length);
        bool saved = true; for (int i = 0; i < 40 && saved; i++) { var q = app.Sprout(s); try { app.Save(); } catch (Exception e) { saved = false; report.Add("        " + e.Message + e.StackTrace.Split('\n')[0]); } app.Uproot(q); }
        Check("Speichern mit neuer Pflanze", saved);
        // Das echte Abenteuer-Fenster: Tier ankreuzen, Abenteuer waehlen, OK druecken
        {
            List<Pet> t; QuestDef q; bool m = false; var press = new System.Windows.Forms.Timer { Interval = 600 };
            press.Tick += (o, e) =>
            {
                var f = Application.OpenForms.Cast<Form>().FirstOrDefault(z => z.Text == "Auf ins Abenteuer"); if (f == null) return; press.Stop();
                var l = f.Controls.OfType<ListView>().ToList(); l[0].Items[1].Checked = true; l[1].SelectedItems.Clear(); l[1].Items[1].Selected = true; Application.DoEvents(); ((Button)f.AcceptButton).PerformClick();
            };
            press.Start(); bool ok = AdvForms.Choose(app.Living.Where(p => !p.Baby).ToList(), ref m, out t, out q); press.Dispose();
            Check("Abenteuer-Fenster: " + (q == null ? "nichts" : q.Title) + " mit " + (t == null ? 0 : t.Count), ok && q.Id == "bombs" && t.Count == 1);
        }
        // Echtes Bild von einem Gefecht
        rest(); clear(); if (app.bar)
        {
            var list = app.Living.Where(p => !p.Baby).Take(6).ToList(); var ga = app.Found("Krallenbande"); var gb = app.Found("Pfotenmafia"); for (int i = 0; i < 6; i++) { app.Join2(list[i], i < 3 ? ga : gb); list[i].X = Taskbar.Free.Left + (150 + i * 45) * s; list[i].Gear[3] = i % 2 == 0 ? "rifle" : null; }
            app.Sprout(s, "pumpkin").Age = 95; app.warMode = 1; if (app.StartWar(true)) for (int i = 0; i < 4; i++) { app.Run(i == 0 ? 1 : 1.7); var r = Taskbar.Bounds; using (var b = new Bitmap(1500, r.Height)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(Taskbar.Free.Left, r.Top, 0, 0, b.Size); b.Save(Path.Combine(dir, "war" + i + ".png")); } }
            app.EndWar(-1, true); foreach (var p in app.pets.Where(p => !p.Alive && p.Back > 0).ToList()) app.Revive(p); foreach (var q in app.plants.ToList()) app.Uproot(q); foreach (var g in app.gangs.ToList()) app.Dissolve(g); foreach (var p in app.pets) p.Gear[3] = null;
        }
        else report.Add("UEBERSPRUNGEN Bild vom Gefecht: Leiste nicht zu sehen");
        clear(); rest(); Bag.Bombs.Clear();
    }

    static void TestFamily(App app, int s, string dir, Action tick, Action rest)
    {
        // Doener
        var h = app.Living.First(); rest(); h.Food = 10; h.X = (Taskbar.Walk.Left + Taskbar.Walk.Right) / 2; int stock = Bag.Count(Bag.Foods, "doner"); app.Feed(h, FoodDef.Doner, true); for (int k = 0; k < 400 && h.Food < 50; k++) { foreach (var i in app.items.ToList()) { app.StepItem(i, .03, s); if (app.items.Contains(i)) app.DrawItem(i, s); } tick(); }
        Check("Döner: satt " + (int)h.Food + ", Vorrat unverändert", h.Food > 80 && Bag.Count(Bag.Foods, "doner") == stock);
        { int n = 0; var a = new Adventure { Quest = QuestDef.All[0], Seed = 1 }; for (int i = 0; i < 400; i++) { if (a.RandomFood(i * 300) == FoodDef.Doner) n++; } Check("Döner liegt auch auf Abenteuern: " + n + " von 400", n > 5 && n < 80); }
        // Familie ueber mehrere Generationen, wie im Spiel
        while (app.Living.Count(p => !p.Baby) < 6) app.AddRandom(1); app.breed = true; app.breedMax = 20; Func<Pet, Pet, Pet> birth = (a, b) => { foreach (var q in new[] { a, b }) { q.Age = 99999; q.BreedCool = 0; q.Food = q.Joy = 90; } app.birthIn = 0; var was = app.pets.ToList(); return app.TryBirth(a, b) ? app.pets.Except(was).Single() : null; };
        var o = app.Living.Take(6).ToList(); var k1 = birth(o[0], o[1]); var k2 = birth(o[0], o[1]); var k3 = birth(o[2], o[3]); var e1 = birth(k1, k3); var e2 = birth(k1, k3); var u = birth(e1, o[4]); var half = birth(o[0], o[4]);
        Check("Geschwister heißen verschieden: " + e1.Name + ", " + e2.Name, e1.Name != e2.Name && k1.Name != k2.Name);
        var me = app.kin[e1.Id]; Check("Enkel kennt Eltern und Großeltern", me.Ma == k1.Id && me.Pa == k3.Id && app.kin[k1.Id].Ma == o[0].Id && app.kin[k3.Id].Pa == o[3].Id && app.Descends(u.Id, o[0].Id) && !app.Descends(o[0].Id, u.Id));
        Check("Nahe Verwandte erkannt, Fremde nicht", app.CloseKin(app.kin[k1.Id], app.kin[k2.Id]) && app.CloseKin(app.kin[o[0].Id], app.kin[k1.Id]) && !app.CloseKin(app.kin[o[0].Id], app.kin[o[5].Id]));
        int before = app.flirts.Count; o[5].Age = 0; app.Flirt(o[5], o[2]); Check("Babys flirten nicht", app.flirts.Count == before); o[5].Age = 99999; app.Flirt(o[5], o[2]); app.Flirt(o[2], o[5]); Check("Flirts zählen je Paar", app.flirts[Pair(o[2].Id, o[5].Id)] == 2);
        // Echte Treffen auf der Leiste
        app.breed = false; int sum = app.flirts.Values.Sum(); for (int i = 0; i < 40; i++) { rest(); foreach (var p in app.Living) { p.Cool = 99; p.X = Taskbar.Walk.Right; } o[3].Cool = o[5].Cool = 0; o[3].X = 3000; o[5].X = 3000 + 18 * s; foreach (var it in app.items.ToList()) app.Drop(it); app.Meet(s); }
        Check("Treffen: es funkt in " + (app.flirts.Values.Sum() - sum) + " von 40", app.flirts.Values.Sum() - sum > 3 && app.flirts.Values.Sum() - sum < 28);
        // Umbenannt, gestorben, entfernt: der Stammbaum bleibt
        k1.Name = "Umbenannt"; app.Die(o[1], "verhungert"); app.Remove(o[0]); app.Save(); var b2 = new App(); b2.timer.Stop(); Func<App, string> sig = z => string.Join(";", z.kin.Values.OrderBy(k => k.Id).Select(k => k.Id + k.Name + k.Kind + k.Ma + "," + k.Pa + k.Gone + k.Main.ToArgb())) + string.Join(";", z.flirts.OrderBy(f => f.Key).Select(f => f.Key + "=" + f.Value));
        Check("Speichern und Laden: Familienbuch gleich, " + b2.kin.Count + " Einträge", sig(app) == sig(b2) && b2.kin[k1.Id].Name == "Umbenannt" && b2.kin[o[0].Id].Gone.StartsWith("ausgezogen") && b2.kin[o[1].Id].Gone.StartsWith("verhungert") && b2.Everyone.All(p => p.Id > 0) && b2.Everyone.Select(p => p.Id).Distinct().Count() == b2.Everyone.Count());
        b2.tray.Dispose(); foreach (var p in b2.pets) p.Win.Dispose();
        // Fenster
        Action<Form, string> snap = (f, n) => { Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(dir, n)); } };
        var form = FamilyForm.Open(app.kin, app.flirts, 0); snap(form, "family.png"); var tabs = form.Controls.OfType<TabControl>().First(); var view = tabs.TabPages[0].Controls.OfType<FamilyView>().First();
        Check("Ahnentafel: " + view.Nodes.Count + " Karten, keine überlappt, Kinder unter den Eltern", view.Nodes.Count == 12 && view.Nodes.Values.All(a => view.Nodes.Values.All(b => a == b || !a.Box.IntersectsWith(b.Box))) && view.Nodes.Values.All(n => n.K.Ma == 0 || n.Gen > view.Nodes[n.K.Ma].Gen && n.Gen > view.Nodes[n.K.Pa].Gen));
        view.Pick(e1.Id); snap(form, "family-pick.png"); tabs.SelectedIndex = 1; snap(form, "family-pairs.png"); form.Close(); app.ShowFamily(o[5]); Check("Tier ohne Familie öffnet ohne Fehler", Application.OpenForms.Cast<Form>().Any(f => f.Text == "Stammbaum")); Application.OpenForms.Cast<Form>().First(f => f.Text == "Stammbaum").Close();
        // Volles Buch: 400 Eintraege, schnell genug, alte ohne Nachkommen fallen weg
        for (int i = 0; i < 600; i++) { int id = app.NextKin; app.kin[id] = new Kin { Id = id, Name = "Ahne " + i, Kind = "cat", Gone = "weg", Ma = i > 20 && i % 2 == 0 ? id - 7 : 0, Pa = i > 20 && i % 2 == 0 ? id - 8 : 0 }; }
        app.PruneKin(); var clock = System.Diagnostics.Stopwatch.StartNew(); form = FamilyForm.Open(app.kin, app.flirts, 0); Application.DoEvents(); Check("Volles Familienbuch: " + app.kin.Count + " Einträge, Fenster nach " + clock.ElapsedMilliseconds + " ms", app.kin.Count == MaxKin && clock.ElapsedMilliseconds < 3000 && app.kin.ContainsKey(o[0].Id)); form.Close();
        // Spielstand von frueher: nur der Text
        app.kin.Clear(); app.flirts.Clear(); foreach (var p in app.Everyone) { p.Id = 0; p.Parents = ""; } k3.Parents = o[2].Name + " und Verschollen"; e1.Parents = e1.Name + " und " + k3.Name; app.AdoptOldFamilies(); var g = app.kin[k3.Id];
        Check("Alter Spielstand: bekannte Eltern verknüpft, fehlende ergänzt, niemand ist sein eigenes Kind", g.Ma == o[2].Id && app.kin[g.Pa].Name == "Verschollen" && app.kin[g.Pa].Look == null && app.kin[e1.Id].Ma != e1.Id && app.kin[e1.Id].Pa == k3.Id);
        form = FamilyForm.Open(app.kin, app.flirts, 0); Application.DoEvents(); form.Close(); app.kin.Clear(); foreach (var p in app.Everyone) p.Id = 0; form = FamilyForm.Open(app.kin, app.flirts, 0); snap(form, "family-empty.png"); form.Close(); Check("Leeres Familienbuch öffnet", true);
    }

    // Alter Spielstand (Version 1.2) liegt schon in dir/save-old: laden, laufen lassen, freie Flaeche der Leiste abbilden
    public static void TestOld(string dir)
    {
        Dir = Path.Combine(dir, "save-old"); int want = File.ReadAllLines(SaveFile).Skip(1).Count(l => !l.StartsWith("!"));
        var app = new App(); app.timer.Stop(); Sounds.Mode = 0;
        Check("Alter Spielstand: alle " + want + " Tiere da", app.Everyone.Count() == want); Check("Vorgaben: Airdrop 30, Nachwuchs 20, Kryo am Wochenende", app.dropMinutes == 30 && app.breedMax == 20 && Cryo.Auto);
        app.kin.Values.Where(k => k.Ma != 0).ToList().ForEach(k => report.Add("        " + k.Name + ": Kind von " + app.kin[k.Ma].Name + " und " + app.kin[k.Pa].Name)); app.ShowFamily(); { var f = Application.OpenForms.Cast<Form>().First(z => z.Text == "Stammbaum"); Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(dir, "family-old.png")); } f.Close(); }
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
        app.grow = false; var veg = app.Seed(FoodDef.All[0], Taskbar.Free.Right - 300, 95); int had = Bag.Count(Bag.Foods, "carrot"); app.Run(.3);
        Check("Klick auf die Pflanze erntet sie", app.Click(() => veg.Win.IsDisposed ? Rectangle.Empty : veg.Win.Bounds) && !app.plants.Contains(veg) && Bag.Count(Bag.Foods, "carrot") == had + 1);
        app.tray.Dispose(); File.WriteAllLines(Path.Combine(dir, "click.txt"), report);
    }

    // Dauerlauf im Zeitraffer mit dem Spielstand in dir/save-soak: alles Automatische an, viel haeufiger als sonst, laufend speichern
    public static void TestSoak(string dir)
    {
        Dir = Path.Combine(dir, "save-soak"); Sounds.Mode = 0; var app = new App(); app.timer.Stop(); Sounds.Mode = 0; Cryo.Auto = Cryo.Manual = false; app.Run(3);
        app.dropMinutes = 1; app.dropLoad = 2; app.warMode = 1; app.warMinutes = 5; app.gangAuto = app.roam = app.grow = true; app.breed = true; app.cannibal = true; int errors = 0, ticks = 0, wars = 0, trips = 0, veg = 0; War was = null; double sim = 0;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < 50)
        {
            try
            {
                app.last = app.watch.Elapsed.TotalSeconds - .1; app.Step(); ticks++; sim += .1; Application.DoEvents();
                app.growIn = Math.Min(app.growIn, 6); app.warIn = Math.Min(app.warIn, 8); app.dropIn = Math.Min(app.dropIn, 10); if (app.advs.Count(a => a.Own) == 0) app.roamIn = Math.Min(app.roamIn, 15);
                if (app.war != null && app.war != was) wars++; was = app.war; veg = Math.Max(veg, app.plants.Count); trips = Math.Max(trips, app.advs.Count);
                if (ticks % 30 == 0) app.Save(); if (ticks % 500 == 0) app.SwitchNext(); if (ticks % 700 == 0) { foreach (var p in app.pets.ToList()) { if (p.Back > 0) app.Revive(p); p.Food = app.rnd.Next(20, 100); } }
                if (ticks % 900 == 0) foreach (var a in app.advs.Where(a => a.Own).ToList()) app.EndAdventure(a, false);
            }
            catch (Exception e) { if (errors++ < 5) report.Add("        " + e.Message + e.StackTrace); }
        }
        Check("Dauerlauf: " + ticks + " Takte = " + (int)(sim / 60) + " Minuten, " + wars + " Gefechte, bis zu " + trips + " Abenteuer und " + veg + " Pflanzen, " + app.Population + " Tiere, " + errors + " Fehler", errors == 0 && wars > 3 && veg > 1);
        app.tray.Dispose(); File.WriteAllLines(Path.Combine(dir, "soak.txt"), report);
    }

    // Laeuft als Kopie namens TaskbarPals.exe: echte Abfrage bei GitHub, dann Klick auf den Knopf und Austausch gegen fresh
    public static void TestUpdate(string dir, string fresh)
    {
        Dir = Path.Combine(dir, "save-update"); if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        Cryo.Auto = false; Sounds.Mode = 0; var app = new App(); app.timer.Stop(); app.roam = false; app.warMinutes = app.dropMinutes = 0; app.Run(4); Action done = () => File.WriteAllLines(Path.Combine(dir, "update.txt"), report);
        Check("Prüfung alle 15 Minuten eingeschaltet", app.updateTimer.Enabled && app.updateTimer.Interval == 900000);
        Action wait = () => { app.Run(.2); for (int i = 0; i < 100 && Updater.Busy; i++) app.Run(.1); app.Run(.3); };
        app.updateTimer.Interval = 300; for (int i = 0; i < 30 && Updater.Latest == null; i++) app.Run(.3); app.updateTimer.Stop(); wait(); app.updateTimer.Interval = 900000;
        Check("Der Zeitgeber fragt GitHub: dort ist " + Updater.Latest + " (" + (Updater.Problem ?? "ohne Fehler") + "), kein Knopf ohne neuere Version", Updater.Latest != null && !Updater.Ready && !BarButtons.UpdateShown);
        int before = BarButtons.Reserve; Updater.Pretend = new Version(1, 0, 0, 0); app.CheckUpdate(false); wait(); app.tick = 0; app.Run(.5);
        Check("Neuere Version da: Knopf erscheint neben dem Würfel " + BarButtons.BoxOf(2), Updater.Ready && BarButtons.UpdateShown && BarButtons.BoxOf(2).Left > BarButtons.BoxOf(1).Right && BarButtons.BoxOf(2).Left - BarButtons.BoxOf(1).Right < 10 && Taskbar.Free.Left >= BarButtons.BoxOf(2).Right && BarButtons.Reserve > before);
        var r = Taskbar.Gap; using (var b = new Bitmap(500, r.Height)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, b.Size); b.Save(Path.Combine(dir, "update.png")); }
        BarButtons.Side = 1; app.tick = 0; app.Run(.3); Check("Rechts: Knopf links neben dem Würfel", BarButtons.UpdateShown && BarButtons.BoxOf(2).Right < BarButtons.BoxOf(1).Left && Taskbar.Free.Right <= BarButtons.BoxOf(2).Left); BarButtons.Side = 0;
        BarButtons.Dice = false; app.tick = 0; app.Run(.3); Check("Ohne Würfel: Knopf neben der Pfote", BarButtons.BoxOf(2).Left - BarButtons.BoxOf(0).Right < 10 && BarButtons.BoxOf(2).Left > BarButtons.BoxOf(0).Right); BarButtons.Dice = true;
        string url = Updater.Source, repo = Updater.Repo; Updater.Repo = "MIKaiwiese/gibt-es-nicht-xyz"; app.CheckUpdate(false); wait(); Check("Prüfung schlägt fehl (" + Updater.Problem + "): Knopf bleibt", Updater.Problem != null && Updater.Ready && Updater.Source == url); Updater.Repo = repo;
        Updater.Source = new Uri(fresh).AbsoluteUri; app.tick = 0; app.Run(.5); done();
        Check("Klick auf den Knopf", app.Click(() => BarButtons.BoxOf(2)));
        for (int i = 0; i < 80 && !File.Exists(Application.ExecutablePath + ".gestartet"); i++) { Application.DoEvents(); System.Threading.Thread.Sleep(100); }
        Check("Neue Version liegt an Ort und Stelle und wurde gestartet", File.Exists(Application.ExecutablePath + ".gestartet") && new FileInfo(Application.ExecutablePath).Length == new FileInfo(fresh).Length && File.Exists(Application.ExecutablePath + ".old"));
        done();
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
    static void dropSave(App a) { a.warMode = 2; a.warMinutes = 30; BombDef.Picked.Clear(); BombDef.Picked.Add("ice"); BombDef.Picked.Add("stink"); Bag.Bombs["ice"] = 4; a.dropMinutes = 45; a.dropLoad = 2; a.breedMax = 13; BarButtons.Side = 1; BarButtons.Dice = false; Cryo.Start = 4; a.Save(); a.dropMinutes = 1; a.dropLoad = 0; a.breedMax = 20; BarButtons.Side = 0; BarButtons.Dice = true; Cryo.Start = 2; Bag.Foods.Clear(); }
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
        var app = new App(); app.timer.Stop(); Cryo.Auto = false; Cryo.Manual = false; Sounds.Mode = 0; app.dropMinutes = 0; app.warMinutes = 0; app.roam = app.grow = false;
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
        part("Bomben", 6, () => { var c = new Crate { Kind = '!', X = Taskbar.Walk.Left + 900, Landed = 5.8, Def = BombDef.All[app.tick % 6] }; app.crates.Add(c); for (int i = 0; i < 25; i++) step(); foreach (var k in app.crates) k.Age = 7; step(); });
        part("Pflanzen", 20, () => { var q = app.Seed(FoodDef.All[0], Taskbar.Walk.Left + 900, 89.9); for (int i = 0; i < 4; i++) step(); if (app.plants.Contains(q)) app.Uproot(q); step(); });
        part("Gefecht", 6, () => { foreach (var p in app.pets) { p.Back = 0; app.Revive(p); p.Food = 90; p.Do(Act.Idle, 1); } app.StartWar(true); for (int i = 0; i < 120; i++) step(); app.EndWar(-1, true); foreach (var k in app.crates) k.Age = 7; step(); });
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
