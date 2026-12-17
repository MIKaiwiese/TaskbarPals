using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

// Reine Spiellogik der Abenteuer, ohne Fenster. Laeuft dadurch auch im Hintergrund und im Zeitraffer.

class FoodDef
{
    public string Id, Title; public int Biome, Rare, Heal, Fill, Joy, Xp; public string[] Art;   // Biome -1 = ueberall, Rare 0-2
    static FoodDef F(string id, string title, int biome, int rare, string art)
    {
        return new FoodDef { Id = id, Title = title, Biome = biome, Rare = rare, Art = art.Split('/'),
            Heal = 35 + rare * 30, Fill = 35 + rare * 25, Joy = 8 + rare * 16, Xp = rare == 0 ? 5 : rare == 1 ? 40 : 250 };
    }
    public static readonly List<FoodDef> All = new List<FoodDef>
    {
        F("carrot",  "Karotte",           0, 0, "..g.g/...g./..oo./.oo../oo..."),
        F("cheese",  "Käse",              0, 1, "...yy/.yyyy/yyoyy/yoyyy/yyyyy"),
        F("berry",   "Waldbeeren",        1, 0, "..g../.gvg./vvvvv/.vvv./..v.."),
        F("honey",   "Honigtopf",         1, 1, ".nnn./.yyy./ooooo/ooyoo/.ooo."),
        F("fig",     "Kaktusfeige",       2, 0, "..g../.ppp./ppvpp/pvppp/.ppp."),
        F("date",    "Süße Datteln",      2, 1, "...g./.ngn./nn.nn/nn.nn/.n.n."),
        F("fish",    "Eisfisch",          3, 0, "...../b.bb./bbbkb/b.bb./....."),
        F("ice",     "Gletschereis",      3, 1, ".www./wwcww/ccccc/.nnn./..n.."),
        F("coconut", "Kokosnuss",         4, 0, ".nnn./nwwwn/nwwwn/nnwnn/.nnn."),
        F("sushi",   "Strand-Sushi",      4, 1, ".ooo./ooooo/wwkww/wwkww/wwkww"),
        F("glow",    "Leuchtpilz",        5, 0, ".ccc./cwccw/..w../..w../..w.."),
        F("crystal", "Kristallzucker",    5, 1, "..c../.cwc./ccwcc/.ccc./..c.."),
        F("chili",   "Feuerchili",        6, 0, "...g./..rr./..rr./.rr../rr..."),
        F("roast",   "Lava-Grillkeule",   6, 1, "..nnn/.nnnn/.nnn./.w.../ww..."),
        F("pumpkin", "Spukkürbis",        7, 0, "..g../.ooo./okoko/ooooo/.ooo."),
        F("moon",    "Mondkuchen",        7, 1, ".yyy./yywww/yww../yywww/.yyy."),
        F("cookie",  "Keks",              8, 0, ".ooo./okooo/oooko/ookoo/.ooo."),
        F("cake",    "Torte",             8, 1, "..r../.www./ppppp/wwwww/ppppp"),
        F("gold",    "Goldener Apfel",   -1, 2, "..gg./.ygy./yywyy/yyyyy/.yyy."),
        F("rainbow", "Regenbogenbonbon", -1, 2, "r...b/.rob./.oyg./.ygb./v...r"),
    };
}

class ItemDef
{
    public string Id, Title; public char Kind; public int Value, Rare;     // Rare 0 gewoehnlich .. 3 legendaer
    public static readonly string[] Ranks = { "Gewöhnlich", "Selten", "Episch", "Legendär" };
    public static readonly int[] Colors = { 0xB8C0CC, 0x4C9BFF, 0xB266FF, 0xFFB52E };
    static ItemDef I(string id, string title, char kind, int value, int rare) { return new ItemDef { Id = id, Title = title, Kind = kind, Value = value, Rare = rare }; }
    public string Effect
    {
        get
        {
            string p = "+" + Value + " % ";
            return Kind == 'a' ? p + "Angriff" : Kind == 'h' ? p + "Leben" : Kind == 'd' ? Value + " % weniger Schaden" : Kind == 'x' ? p + "Erfahrung" : Kind == 'l' ? p + "Finderglück" : Kind == 'r' ? p + "Erholung" : p + "auf alles";
        }
    }
    public static readonly List<ItemDef> All = new List<ItemDef>
    {
        I("stick", "Guter Stock", 'a', 3, 0), I("collar", "Lederhalsband", 'h', 4, 0), I("coin", "Alte Münze", 'l', 3, 0), I("herbs", "Kräuterbeutel", 'r', 10, 0),
        I("bell", "Silberglöckchen", 'x', 6, 1), I("clover", "Vierblättriges Kleeblatt", 'l', 8, 1), I("shell", "Schildkrötenpanzer", 'd', 4, 1), I("fang", "Wolfszahn", 'a', 7, 1), I("cape", "Roter Umhang", 'h', 8, 1),
        I("feather", "Feuerfeder", 'a', 14, 2), I("icegem", "Ewiger Eiskristall", 'd', 8, 2), I("lantern", "Geisterlaterne", 'r', 40, 2), I("map", "Schatzkarte", 'l', 18, 2),
        I("star", "Sternenstaub", 'x', 25, 3), I("dragon", "Drachenherz", 'h', 25, 3), I("crown", "Goldene Krone", '*', 12, 3),
    };
}

// Gemeinsame Vorraete aller Tiere. Ein Eintrag mit 0 heisst: entdeckt, aber gerade keiner da.
static class Bag
{
    public static readonly Dictionary<string, int> Foods = new Dictionary<string, int>(), Items = new Dictionary<string, int>();
    public static int Count(Dictionary<string, int> d, string id) { int n; return d.TryGetValue(id, out n) ? n : 0; }
    public static double Bonus(char kind)
    {
        double sum = 0;
        foreach (var i in ItemDef.All) if (i.Kind == kind || i.Kind == '*') sum += i.Value * Math.Min(5, Count(Items, i.Id));
        return kind == 'd' ? Math.Min(60, sum) : sum;
    }
}

class QuestDef
{
    public string Id, Title, Text; public int Minutes, Diff, MinLevel;    // Minutes 0 = endlos
    public static readonly List<QuestDef> All = new List<QuestDef>
    {
        new QuestDef { Id = "berry", Title = "Die Beerensuche", Minutes = 10, Diff = 0, MinLevel = 1, Text = "Ein kurzer Ausflug für Einsteiger. Am Ende wartet ein frecher Beerendieb." },
        new QuestDef { Id = "collar", Title = "Das verlorene Halsband", Minutes = 30, Diff = 1, MinLevel = 3, Text = "Eine Räuberbande hat ein Halsband gestohlen. Belohnung: mindestens ein seltener Gegenstand." },
        new QuestDef { Id = "dragon", Title = "Der Schatz am Ende der Welt", Minutes = 120, Diff = 2, MinLevel = 8, Text = "Eine lange, gefährliche Reise. Belohnung: mindestens ein epischer Gegenstand." },
        new QuestDef { Id = "endless", Title = "Endlose Wanderung", Minutes = 0, Diff = 0, MinLevel = 1, Text = "Läuft, bis du die Tiere heimrufst. Die Gegner werden mit der Strecke stärker." },
    };
}

class Foe
{
    public Species Look; public string Name; public int Level; public double Hp, Max, HitT, AtkT, LungeT; public bool Boss;
}

class Encounter
{
    public double X; public char Kind;          // e Feind, b Boss, f Freund, o Essen, i Gegenstand
    public List<Foe> Who = new List<Foe>(); public FoodDef Food; public ItemDef Loot; public bool Met, Over;
}

class Floating { public string Text; public double X, Age; public Color Color; }

class Adventure
{
    public const int Segment = 500, Gap = 26, Ahead = 560;
    public static readonly string[] BiomeNames = { "Blumenwiese", "Tiefer Wald", "Wüste", "Schneeland", "Strand", "Kristallhöhle", "Vulkan", "Spukwald", "Zuckerland" };

    public QuestDef Quest; public int Seed; public double T, X, Camp, PhaseT; public DateTime Last = DateTime.UtcNow;
    public readonly List<Pet> Party = new List<Pet>();
    public readonly List<Encounter> Road = new List<Encounter>();
    public readonly List<Floating> Fx = new List<Floating>();
    public static readonly List<string> Log = new List<string>();
    public Encounter Now; public bool Done, Quiet, BossPlaced; public int Ups, Finds, Wins; public double Lag;      // Lag: so weit liegt die Simulation beim Nachholen zurueck
    public Action<string> Sound = s => { };
    double nextX = double.NaN, eatCool; bool rewarded;
    readonly Random rnd = new Random();

    public static int BiomeAt(int seed, double x)
    {
        int seg = (int)Math.Floor(x / Segment), n = BiomeNames.Length, b = 0, prev = -1;
        for (int i = seg - 1; i <= seg; i++) { b = (int)(Scene.Hash(seed + i * 7) % (uint)n); if (b == prev) b = (b + 1) % n; prev = b; }
        return b;
    }

    public static double MaxHp(Pet p) { return (22 + 8 * p.Level) * (1 + Bag.Bonus('h') / 100); }
    static double Attack(Pet p) { return (4 + 2 * p.Level) * (1 + Bag.Bonus('a') / 100); }
    public static double Need(int level) { return 25 * Math.Pow(level, 1.6); }
    public double Progress { get { return Quest.Minutes == 0 ? 0 : Math.Min(Done ? 1 : .99, T / (Quest.Minutes * 60)); } }
    double Average { get { return Party.Average(p => (double)p.Level); } }

    public void Say(string text)
    {
        Log.Add(DateTime.Now.AddSeconds(-Lag).ToString("dd.MM. HH:mm") + "  " + text);
        if (Log.Count > 200) Log.RemoveRange(0, Log.Count - 200);
    }
    void Float(string text, double x, Color c) { if (!Quiet) Fx.Add(new Floating { Text = text, X = x, Color = c }); }
    public double HeroX(int i) { return X - i * 20; }

    // Liefert die Zahl der Stufenaufstiege
    public static int GainXp(Pet p, double xp)
    {
        int ups = 0; p.Xp += xp * (1 + Bag.Bonus('x') / 100);
        while (p.Level < 99 && p.Xp >= Need(p.Level)) { p.Xp -= Need(p.Level); p.Level++; ups++; }
        return ups;
    }

    void Reward(Pet p, double xp)
    {
        int ups = GainXp(p, xp);
        if (ups == 0) return;
        Ups += ups; p.Hp = MaxHp(p); p.Show('h', 2.5);
        Say(p.Name + " ist jetzt Stufe " + p.Level + "!");
        Float("Stufe " + p.Level + "!", HeroX(Party.IndexOf(p)), Color.Gold); Sound("win");
    }

    public void Step(double dt)
    {
        if (Done || Party.Count == 0) { Done = true; return; }
        T += dt; eatCool -= dt;
        for (int i = Fx.Count - 1; i >= 0; i--) if ((Fx[i].Age += dt) > 1.8) Fx.RemoveAt(i);
        foreach (var p in Party) { p.HitT -= dt; p.LungeT -= dt; p.Clock += dt; if ((p.EmoteLeft -= dt) < 0) p.Emote = ' '; }
        Plan();

        if (Camp > 0)
        {
            Camp -= dt; Heal(7 * dt);
            if (Camp <= 0) foreach (var p in Party) { p.Hp = Math.Max(1, p.Hp); p.Clock = 0; }
            return;
        }
        if (Now == null)
        {
            X += 14 * dt; Heal(1.2 * dt);
            var e = Road.Find(r => !r.Met && X >= r.X - Gap);
            if (e != null) { Now = e; e.Met = true; PhaseT = 0; Meet(e); }
            return;
        }
        PhaseT += dt;
        if (Now.Kind == 'e' || Now.Kind == 'b') Fight(dt); else Peace();
    }

    void Heal(double percent)
    {
        double f = percent / 100 * (1 + Bag.Bonus('r') / 100);
        foreach (var p in Party) p.Hp = Math.Min(MaxHp(p), p.Hp + MaxHp(p) * f);
    }

    // ---------- Was unterwegs auftaucht ----------
    void Plan()
    {
        if (double.IsNaN(nextX)) nextX = X + 110;
        while (!BossPlaced && nextX < X + Ahead)
        {
            Road.Add(Create(nextX)); nextX += 130 + rnd.Next(150);
        }
        if (!BossPlaced && Quest.Minutes > 0 && T > Quest.Minutes * 60 - 45)
        {
            BossPlaced = true;
            var boss = NewFoe(true); var e = new Encounter { Kind = 'b', X = nextX + 40 }; e.Who.Add(boss); Road.Add(e);
            Say("In der Ferne wartet " + boss.Name + " …");
        }
        Road.RemoveAll(r => r.X < X - 900);
    }

    Species Kin()      // meistens Artgenossen der Gruppe
    {
        return rnd.Next(100) < 65 ? Party[rnd.Next(Party.Count)].Kind : Species.All[rnd.Next(Species.All.Count)];
    }

    static readonly int[] Dark = { 0x6B2E3A, 0x4A3A5E, 0x3F4A3A, 0x7A3B22, 0x2F3B55, 0x55504A };
    static readonly int[] Light = { 0xFFD1E3, 0xC8F0D0, 0xCFE3FF, 0xFFF0B8, 0xE6D2FF, 0xFFFFFF };
    static readonly string[] FriendNames = { "Krümel", "Flocke", "Pünktchen", "Nugget", "Pepe", "Luna", "Keks", "Momo", "Wuschel", "Fips" };

    Foe NewFoe(bool boss)
    {
        var k = Kin(); double avg = Average;
        int lv = Math.Max(1, (int)Math.Round(avg * (.75 + rnd.NextDouble() * .3)) + Quest.Diff + (Quest.Minutes == 0 ? (int)(X / 9000) : 0));
        double hp = (12 + 9 * lv) * (boss ? 1.8 * Party.Count : 1);
        return new Foe { Look = k.Tinted(Scene.C(Dark[rnd.Next(Dark.Length)]), Color.Empty), Boss = boss, Level = lv, Hp = hp, Max = hp, AtkT = 1, Name = (boss ? "Räuberboss " : "Räuber-") + k.Title };
    }

    Encounter Create(double x)
    {
        var e = new Encounter { X = x }; int r = rnd.Next(100); double luck = Bag.Bonus('l') / 100;
        if (r < 44)
        {
            e.Kind = 'e'; int n = 1 + rnd.Next(Party.Count);
            for (int i = 0; i < n; i++) e.Who.Add(NewFoe(false));
        }
        else if (r < 66)
        {
            var k = Kin(); e.Kind = 'f';
            e.Who.Add(new Foe { Look = k.Tinted(Scene.C(Light[rnd.Next(Light.Length)]), Color.Empty), Name = FriendNames[rnd.Next(FriendNames.Length)] + " (" + k.Title + ")" });
        }
        else if (r < 97 - (int)Math.Min(4, luck * 3)) { e.Kind = 'o'; e.Food = RandomFood(x); }
        else { e.Kind = 'i'; e.Loot = RandomItem(0); }
        return e;
    }

    FoodDef RandomFood(double x)
    {
        double luck = 1 + Bag.Bonus('l') / 100, r = rnd.NextDouble(); int b = BiomeAt(Seed, x);
        int rare = r < .008 * luck ? 2 : r < .16 * luck ? 1 : 0;
        var list = FoodDef.All.Where(f => f.Rare == rare && (rare == 2 || f.Biome == b)).ToList();
        return list[rnd.Next(list.Count)];
    }

    ItemDef RandomItem(int min)
    {
        double luck = 1 + Bag.Bonus('l') / 100, r = rnd.NextDouble();
        int rare = Math.Max(min, r < .005 * luck ? 3 : r < .04 * luck ? 2 : r < .25 * luck ? 1 : 0);
        var list = ItemDef.All.Where(i => i.Rare == rare).ToList();
        return list[rnd.Next(list.Count)];
    }

    void Take(FoodDef f)
    {
        bool fresh = !Bag.Foods.ContainsKey(f.Id); Bag.Foods[f.Id] = Math.Min(99, Bag.Count(Bag.Foods, f.Id) + 1); Finds++;
        Say((fresh ? "Neues Essen entdeckt: " : "Essen gefunden: ") + f.Title);
        Float((fresh ? "Neu: " : "+ ") + f.Title, X + 12, Color.LightGreen); if (fresh) Sound("birth");
    }
    void Take(ItemDef i)
    {
        Bag.Items[i.Id] = Bag.Count(Bag.Items, i.Id) + 1; Finds++;
        Say("Schatz gefunden: " + i.Title + " (" + ItemDef.Ranks[i.Rare] + ", " + i.Effect + ")");
        Float(i.Title + "!", X + 12, Scene.C(ItemDef.Colors[i.Rare])); Sound("birth");
    }

    // ---------- Begegnungen ----------
    void Meet(Encounter e)
    {
        if (e.Kind == 'e' || e.Kind == 'b')
        {
            Say((e.Kind == 'b' ? "Endkampf gegen " : "Überfall: ") + string.Join(", ", e.Who.Select(w => w.Name + " (St. " + w.Level + ")")));
            foreach (var p in Party) { p.Show('!', 1); p.AtkT = .4 + rnd.NextDouble(); }
        }
        else if (e.Kind == 'f') foreach (var p in Party) p.Show("hn"[rnd.Next(2)], 3);
    }

    void Peace()
    {
        if (PhaseT > .8 && !Now.Over)
        {
            Now.Over = true;
            if (Now.Kind == 'o') Take(Now.Food);
            else if (Now.Kind == 'i') Take(Now.Loot);
            else
            {
                string who = Now.Who[0].Name; int r = rnd.Next(100);
                if (r < 40) { Say(who + " schenkt euch etwas zu essen."); Take(RandomFood(X)); }
                else if (r < 44) { Say(who + " überlässt euch einen Schatz."); Take(RandomItem(0)); }
                else if (r < 75) { Say(who + " versorgt eure Wunden."); Heal(60); Float("Geheilt!", X, Color.LightGreen); }
                else { Say(who + " bringt euch einen Trick bei."); double xp = 8 + 4 * Average; Float("+" + (int)xp + " EP", X + 12, Color.LightSkyBlue); foreach (var p in Party) Reward(p, xp); }
            }
        }
        if (PhaseT > (Now.Kind == 'f' ? 4 : 2.2)) Now = null;
    }

    void Fight(double dt)
    {
        var foes = Now.Who.FindAll(f => f.Hp > 0); var ours = Party.FindAll(p => p.Hp > 0);
        foreach (var f in Now.Who) { f.HitT -= dt; f.LungeT -= dt; }
        if (foes.Count == 0) { Victory(); return; }
        if (ours.Count == 0)
        {
            Say("Die Gruppe muss sich zurückziehen und rastet."); Camp = 16;
            if (Now.Kind == 'b') Now.Met = false; else { Now.Who.Clear(); Now.Over = true; }     // der Boss wartet angeschlagen weiter
            Now = null; return;
        }
        foreach (var p in ours)
        {
            if (p.Hp < MaxHp(p) * .4 && eatCool <= 0) Snack(p);
            if ((p.AtkT -= dt) > 0) continue;
            p.AtkT = .9 + rnd.NextDouble() * .4; p.LungeT = .3;
            var f = foes[rnd.Next(foes.Count)]; bool crit = rnd.Next(12) == 0;
            double d = Attack(p) * (.8 + rnd.NextDouble() * .4) * (crit ? 2 : 1); bool was = f.Hp > 0;
            f.Hp -= d; f.HitT = .25;
            Float("-" + (int)Math.Ceiling(d) + (crit ? "!" : ""), Now.X + Now.Who.IndexOf(f) * 20, crit ? Color.Gold : Color.White);
            if (f.Hp <= 0 && was) { double xp = (4 + 2.5 * f.Level) * (f.Boss ? 6 : 1); foreach (var q in ours) Reward(q, xp); }
        }
        foreach (var f in foes)
        {
            if (f.Hp <= 0 || (f.AtkT -= dt) > 0) continue;
            f.AtkT = 1.1 + rnd.NextDouble() * .5; f.LungeT = .3;
            var p = ours[rnd.Next(ours.Count)];
            double d = (2 + 1.7 * f.Level) * (f.Boss ? 1.3 : 1) * (.8 + rnd.NextDouble() * .4) * (1 - Bag.Bonus('d') / 100);
            bool was = p.Hp > 0; p.Hp -= d; p.HitT = .25;
            Float("-" + (int)Math.Ceiling(d), HeroX(Party.IndexOf(p)), Color.Salmon);
            if (p.Hp <= 0) { p.Hp = 0; if (was) Say(p.Name + " ist erschöpft."); }
        }
    }

    // Einfaches Essen wird bei Bedarf verbraucht, Leckerbissen bleiben fuer zu Hause
    void Snack(Pet p)
    {
        var f = FoodDef.All.Find(x => x.Rare == 0 && Bag.Count(Bag.Foods, x.Id) > 0);
        if (f == null) return;
        eatCool = 3; Bag.Foods[f.Id]--; p.Hp = Math.Min(MaxHp(p), p.Hp + MaxHp(p) * f.Heal / 100);
        Float(f.Title, HeroX(Party.IndexOf(p)), Color.LightGreen);
    }

    void Victory()
    {
        if (!Now.Over)
        {
            Now.Over = true; PhaseT = 0; Wins++;
            foreach (var p in Party) if (p.Hp > 0) p.Show('n', 2);
            if (Now.Kind == 'b') Say(Now.Who[0].Name + " ist besiegt!");
            else if (rnd.Next(100) < 45) Take(RandomFood(X));
            else if (rnd.NextDouble() < .03 * (1 + Bag.Bonus('l') / 100)) Take(RandomItem(0));
        }
        if (Now.Kind == 'b')
        {
            if (PhaseT > 1.5 && !rewarded)
            {
                rewarded = true;
                Take(RandomItem(Quest.Id == "dragon" ? 2 : Quest.Id == "collar" ? 1 : 0));
                Take(RandomFood(X)); foreach (var p in Party) Reward(p, Quest.Minutes * 2);
            }
            if (PhaseT > 5) { Say("Abenteuer geschafft: " + Quest.Title); Done = true; }
            return;
        }
        if (PhaseT < 1.5) return;
        Now = null;
        if (Party.Average(p => p.Hp / MaxHp(p)) < .35) { Camp = 12; Say("Die Gruppe schlägt ein Lager auf."); }
    }
}
