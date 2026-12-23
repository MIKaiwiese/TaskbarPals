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
    // Den gibt es auch einfach so, deshalb kaum Erfahrung. Muss vor All stehen
    public static readonly FoodDef Doner = new FoodDef { Id = "doner", Title = "Döner", Biome = -1, Rare = 1, Heal = 65, Fill = 75, Joy = 20, Xp = 5, Art = ".g.r./rngnr/yyyyy/wyyyw/.www.".Split('/') };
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
        Doner,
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
    public string Effect { get { return Describe(Kind, Value); } }
    public static string Describe(char kind, int value)
    {
        string p = "+" + value + " % ";
        return kind == 'a' ? p + "Angriff" : kind == 'h' ? p + "Leben" : kind == 'd' ? value + " % weniger Schaden" : kind == 'x' ? p + "Erfahrung" : kind == 'l' ? p + "Finderglück" :
               kind == 'r' ? p + "Erholung" : kind == 's' ? p + "Tempo" : p + "auf alles";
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
    public static readonly Dictionary<string, int> Foods = new Dictionary<string, int>(), Items = new Dictionary<string, int>(), Gear = new Dictionary<string, int>(), Bombs = new Dictionary<string, int>();      // Bombs: entschaerfte, werden in Gefechten geworfen
    public static int Count(Dictionary<string, int> d, string id) { int n; return d.TryGetValue(id, out n) ? n : 0; }
    public static double Bonus(char kind)
    {
        double sum = 0;
        foreach (var i in ItemDef.All) if (i.Kind == kind || i.Kind == '*') sum += i.Value * Math.Min(5, Count(Items, i.Id));
        return kind == 'd' ? Math.Min(60, sum) : sum;
    }

    // Nur was dieses Tier selbst traegt
    public static double Worn(Pet p, char kind)
    {
        double sum = 0;
        foreach (var id in p.Gear) { var g = GearDef.Find(id); if (g != null && (g.Stat == kind || g.Stat == '*')) sum += g.Value; }
        return sum;
    }
    // Gemeinsame Schaetze plus das, was dieses Tier selbst traegt
    public static double Stat(Pet p, char kind)
    {
        double sum = Bonus(kind) + Worn(p, kind);
        return kind == 'd' ? Math.Min(60, sum) : sum;
    }
}

class QuestDef
{
    public string Id, Title, Text, Gain, Boss = "Räuberboss"; public int Minutes, Diff, MinLevel;    // Minutes 0 = endlos
    public int Rare; public char Prize = ' ';  // Mindest-Seltenheit der Beute, Prize: d Entschaerfen lernen, w Waffe, b Bomben, f Leckerbissen, x mehr Erfahrung
    public int[] Lands;                        // nur diese Landschaften, null = alle
    public static readonly List<QuestDef> All = new List<QuestDef>
    {
        new QuestDef { Id = "berry", Title = "Die Beerensuche", Minutes = 10, Diff = 0, MinLevel = 1, Gain = "Schatz und Ausrüstung", Text = "Ein kurzer Ausflug für Einsteiger. Am Ende wartet ein frecher Beerendieb." },
        new QuestDef { Id = "collar", Title = "Das verlorene Halsband", Minutes = 30, Diff = 1, MinLevel = 3, Rare = 1, Gain = "Seltene Beute", Text = "Eine Räuberbande hat ein Halsband gestohlen. Belohnung: mindestens ein seltener Gegenstand." },
        new QuestDef { Id = "dragon", Title = "Der Schatz am Ende der Welt", Minutes = 120, Diff = 2, MinLevel = 8, Rare = 2, Gain = "Epische Beute", Text = "Eine lange, gefährliche Reise. Belohnung: mindestens ein epischer Gegenstand." },
        new QuestDef { Id = "endless", Title = "Endlose Wanderung", Minutes = 0, Diff = 0, MinLevel = 1, Gain = "Was unterwegs liegt", Text = "Läuft, bis du die Tiere heimrufst. Die Gegner werden mit der Strecke stärker." },
        new QuestDef { Id = "bombs", Title = "Die Bombenschule", Minutes = 15, Diff = 0, MinLevel = 1, Prize = 'd', Boss = "Sprengmeister", Lands = new[] { 0, 2 }, Gain = "Bomben entschärfen +1", Text = "Hier lernen die Tiere, Bomben zu entschärfen. Jeder Besuch macht alle in der Gruppe eine Stufe besser, bis Stufe 5." },
        new QuestDef { Id = "candy", Title = "Der große Zuckerraub", Minutes = 20, Diff = 0, MinLevel = 2, Prize = 'f', Boss = "Zuckerbaron", Lands = new[] { 8 }, Gain = "6 Leckerbissen", Text = "Der Zuckerbaron hortet alle Süßigkeiten. Holt sie zurück!" },
        new QuestDef { Id = "pirates", Title = "Die Piratenbucht", Minutes = 25, Diff = 1, MinLevel = 4, Rare = 1, Prize = 'w', Boss = "Piratenkapitän", Lands = new[] { 4 }, Gain = "Seltene Waffe", Text = "Am Strand liegt ein Piratenschiff vor Anker, bis oben hin voll mit Waffen." },
        new QuestDef { Id = "mine", Title = "Die Kristallmine", Minutes = 30, Diff = 1, MinLevel = 5, Rare = 1, Prize = 'x', Boss = "Minenkönig", Lands = new[] { 5 }, Gain = "Dreifache Erfahrung", Text = "Tief unter der Erde funkelt es. Wer hier durchkommt, ist danach deutlich stärker." },
        new QuestDef { Id = "arsenal", Title = "Das geheime Waffenlager", Minutes = 40, Diff = 1, MinLevel = 6, Rare = 1, Prize = 'b', Boss = "Waffenschieber", Lands = new[] { 1, 2 }, Gain = "Waffe und 5 Bomben", Text = "Irgendwo zwischen Wald und Wüste lagern Waffen und Bomben. Die Bomben werfen eure Tiere danach in Gefechten." },
        new QuestDef { Id = "ghosts", Title = "Die Geisternacht", Minutes = 45, Diff = 1, MinLevel = 7, Rare = 1, Prize = 'x', Boss = "Geisterfürst", Lands = new[] { 7 }, Gain = "Seltene Beute, viel Erfahrung", Text = "Im Spukwald ist seit Tagen niemand mehr gesehen worden. Traut ihr euch hinein?" },
        new QuestDef { Id = "summit", Title = "Expedition zum Eisgipfel", Minutes = 60, Diff = 2, MinLevel = 9, Rare = 2, Prize = 'f', Boss = "Frostriese", Lands = new[] { 3 }, Gain = "Epische Beute, 6 Leckerbissen", Text = "Eine Stunde durch Schnee und Eis. Oben wartet der Frostriese." },
        new QuestDef { Id = "volcano", Title = "Im Herzen des Vulkans", Minutes = 90, Diff = 2, MinLevel = 12, Rare = 2, Prize = 'w', Boss = "Lavafürst", Lands = new[] { 6 }, Gain = "Epische Beute und epische Waffe", Text = "Nur für erfahrene Gruppen. Der Lavafürst schmiedet die besten Waffen der Welt." },
        new QuestDef { Id = "worldtour", Title = "Die große Weltreise", Minutes = 240, Diff = 2, MinLevel = 15, Rare = 3, Prize = 'x', Boss = "Weltenwächter", Gain = "Legendäre Beute", Text = "Vier Stunden durch alle Länder. Am Ende wartet eine legendäre Belohnung." },
    };
}

class Foe
{
    public Species Look, Kind; public string Name; public int Level; public double Hp, Max, HitT, LungeT; public bool Boss;
    public string[] Gear; public readonly Status St = new Status();
    public string Wield; public double WieldT;
}

class Encounter
{
    public double X; public char Kind;          // e Feind, b Boss, f Freund, o Essen, i Gegenstand oder Ausruestung
    public List<Foe> Who = new List<Foe>(); public FoodDef Food; public ItemDef Loot; public GearDef Gear; public bool Met, Over;
    public int Rare { get { return Gear != null ? Gear.Rare : Loot != null ? Loot.Rare : 0; } }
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

    public static int BiomeAt(int seed, double x, int[] lands = null)
    {
        int seg = (int)Math.Floor(x / Segment), n = lands != null ? lands.Length : BiomeNames.Length, b = 0, prev = -1;
        for (int i = seg - 1; i <= seg; i++) { b = (int)(Scene.Hash(seed + i * 7) % (uint)n); if (b == prev) b = (b + 1) % n; prev = b; }
        return lands != null ? lands[b] : b;
    }
    public bool Own;                 // die Tiere sind selbst losgezogen: die Kaempfe laufen von allein
    public const int MaxDefuse = 5;

    public static double MaxHp(Pet p) { return (22 + 8 * p.Level) * (1 + Bag.Stat(p, 'h') / 100); }
    public static double Attack(Pet p) { return (4 + 2 * p.Level) * (1 + Bag.Stat(p, 'a') / 100); }
    public static double Need(int level) { return 25 * Math.Pow(level, 1.6); }
    public double Progress { get { return Quest.Minutes == 0 ? 0 : Math.Min(Done ? 1 : .99, T / (Quest.Minutes * 60)); } }
    double Average { get { return Party.Average(p => (double)p.Level); } }
    double Luck { get { return Bag.Bonus('l') + Party.Sum(p => Bag.Worn(p, 'l')); } }

    public static bool Several;      // mehrere Abenteuer laufen: im Tagebuch steht dabei, zu welchem ein Eintrag gehoert
    public string LastSay; public bool Rush; public int Alerted = -1;       // Rush: es wird Zeit nachgeholt, Alerted: fuer diesen Zug wurde der Spieler schon gerufen
    public void Say(string text)
    {
        LastSay = text; Note((Several ? "[" + Quest.Title + "] " : "") + text, Lag);
    }
    public static void Note(string text, double lag = 0)
    {
        Log.Add(DateTime.Now.AddSeconds(-lag).ToString("dd.MM. HH:mm") + "  " + text);
        if (Log.Count > 200) Log.RemoveRange(0, Log.Count - 200);
    }
    void Float(string text, double x, Color c) { if (!Quiet) Fx.Add(new Floating { Text = text, X = x, Color = c }); }
    public double HeroX(int i) { return X - i * 20; }

    // Liefert die Zahl der Stufenaufstiege
    public static int GainXp(Pet p, double xp)
    {
        int ups = 0; p.Xp += xp * (1 + Bag.Stat(p, 'x') / 100);
        while (p.Level < 99 && p.Xp >= Need(p.Level)) { p.Xp -= Need(p.Level); p.Level++; ups++; }
        return ups;
    }

    void Reward(Pet p, double xp)
    {
        int old = p.Level, ups = GainXp(p, xp);
        if (ups == 0) return;
        Ups += ups; p.Hp = MaxHp(p); p.Show('h', 2.5);
        Say(p.Name + " ist jetzt Stufe " + p.Level + "!");
        Float("Stufe " + p.Level + "!", HeroX(Party.IndexOf(p)), Color.Gold); Sound("win");
        foreach (var m in MoveDef.Of(p.Kind))
            if (m.Level > old && m.Level <= p.Level) { Say(p.Name + " lernt " + m.Name + "!"); Float(m.Name + " gelernt!", HeroX(Party.IndexOf(p)) + 8, Color.LightSkyBlue); }
    }

    public void Step(double dt)
    {
        if (Done || Party.Count == 0) { Done = true; return; }
        if (!Paused) T += dt;
        eatCool -= dt;
        for (int i = Fx.Count - 1; i >= 0; i--) if ((Fx[i].Age += dt) > 1.8) Fx.RemoveAt(i);
        foreach (var p in Party) { p.HitT -= dt; p.LungeT -= dt; p.WieldT -= dt; p.Clock += dt; if ((p.EmoteLeft -= dt) < 0) p.Emote = ' '; }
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
        foreach (var p in Party) p.Hp = Math.Min(MaxHp(p), p.Hp + MaxHp(p) * percent / 100 * (1 + Bag.Stat(p, 'r') / 100));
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

    static readonly string[] FoeWeapons = { "sword", "squirt", "pistol", "axe", "whip", "dildo" }, BossWeapons = { "mace", "shotgun", "rifle", "revolver" };

    Foe NewFoe(bool boss)
    {
        var k = Kin(); double avg = Average;
        int lv = Math.Max(1, (int)Math.Round(avg * (.75 + rnd.NextDouble() * .3)) + Quest.Diff + (Quest.Minutes == 0 ? (int)(X / 9000) : 0));
        double hp = (12 + 9 * lv) * (boss ? 1.8 * Party.Count : 1);
        var f = new Foe { Kind = k, Look = k.Tinted(Scene.C(Dark[rnd.Next(Dark.Length)]), Color.Empty), Boss = boss, Level = lv, Hp = hp, Max = hp, Name = (boss ? Quest.Boss + " " : "Räuber-") + k.Title };
        if (boss) f.Gear = new[] { rnd.Next(2) == 0 ? "pirate" : "crown", null, "chain", BossWeapons[rnd.Next(BossWeapons.Length)] };      // Raeuber tragen, was sie erbeutet haben
        else if (rnd.Next(100) < 40) f.Gear = new[] { null, rnd.Next(2) == 0 ? "patch" : "mask", rnd.Next(2) == 0 ? "bandana" : null, rnd.Next(100) < 50 ? FoeWeapons[rnd.Next(FoeWeapons.Length)] : null };
        else if (rnd.Next(100) < 30) f.Gear = new[] { null, null, null, FoeWeapons[rnd.Next(FoeWeapons.Length)] };
        return f;
    }

    Encounter Create(double x)
    {
        var e = new Encounter { X = x }; int r = rnd.Next(100); double luck = Luck / 100;
        if (r < 44)
        {
            e.Kind = 'e'; int n = 1 + rnd.Next(Party.Count);
            for (int i = 0; i < n; i++) e.Who.Add(NewFoe(false));
        }
        else if (r < 66)
        {
            var k = Kin(); e.Kind = 'f';
            e.Who.Add(new Foe { Kind = k, Look = k.Tinted(Scene.C(Light[rnd.Next(Light.Length)]), Color.Empty), Name = FriendNames[rnd.Next(FriendNames.Length)] + " (" + k.Title + ")" });
        }
        else if (r < 95 - (int)Math.Min(4, luck * 3)) { e.Kind = 'o'; e.Food = RandomFood(x); }
        else { e.Kind = 'i'; if (rnd.Next(2) == 0) e.Gear = RandomGear(0); else e.Loot = RandomItem(0); }
        return e;
    }

    public FoodDef RandomFood(double x)
    {
        double luck = 1 + Luck / 100, r = rnd.NextDouble(); int b = BiomeAt(Seed, x, Quest.Lands);
        int rare = r < .008 * luck ? 2 : r < .16 * luck ? 1 : 0;
        var list = FoodDef.All.Where(f => f.Rare == rare && (f.Biome < 0 || f.Biome == b)).ToList();
        return list[rnd.Next(list.Count)];
    }

    int RandomRare(int min)
    {
        double luck = 1 + Luck / 100, r = rnd.NextDouble();
        return Math.Max(min, r < .005 * luck ? 3 : r < .04 * luck ? 2 : r < .25 * luck ? 1 : 0);
    }
    ItemDef RandomItem(int min) { int rare = RandomRare(min); var list = ItemDef.All.Where(i => i.Rare == rare).ToList(); return list[rnd.Next(list.Count)]; }
    GearDef RandomGear(int min, bool weapon = false) { int rare = RandomRare(min); var list = GearDef.All.Where(i => i.Rare == rare && (!weapon || i.Slot == 3)).ToList(); return list[rnd.Next(list.Count)]; }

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
    void Take(GearDef g)
    {
        bool fresh = Bag.Count(Bag.Gear, g.Id) == 0; Bag.Gear[g.Id] = Bag.Count(Bag.Gear, g.Id) + 1; Finds++;
        Say((fresh ? "Neue Ausrüstung: " : "Ausrüstung gefunden: ") + g.Title + " (" + GearDef.Slots[g.Slot] + ", " + ItemDef.Ranks[g.Rare] + ", " + g.Effect + ")");
        Float(g.Title + "!", X + 12, Scene.C(ItemDef.Colors[g.Rare])); Sound("birth");
    }

    // ---------- Begegnungen ----------
    void Meet(Encounter e)
    {
        if (e.Kind == 'e' || e.Kind == 'b')
        {
            Say((e.Kind == 'b' ? "Endkampf gegen " : "Überfall: ") + string.Join(", ", e.Who.Select(w => w.Name + " (St. " + w.Level + ")")));
            foreach (var p in Party) p.Show('!', 1);
            StartBattle();
        }
        else if (e.Kind == 'f') foreach (var p in Party) p.Show("hn"[rnd.Next(2)], 3);
    }

    void Peace()
    {
        if (PhaseT > .8 && !Now.Over)
        {
            Now.Over = true;
            if (Now.Kind == 'o') Take(Now.Food);
            else if (Now.Kind == 'i') { if (Now.Gear != null) Take(Now.Gear); else Take(Now.Loot); }
            else
            {
                string who = Now.Who[0].Name; int r = rnd.Next(100);
                if (r < 40) { Say(who + " schenkt euch etwas zu essen."); Take(RandomFood(X)); }
                else if (r < 44) { Say(who + " überlässt euch einen Schatz."); Take(RandomItem(0)); }
                else if (r < 48) { Say(who + " schenkt euch etwas zum Anziehen."); Take(RandomGear(0)); }
                else if (r < 75) { Say(who + " versorgt eure Wunden."); Heal(60); Float("Geheilt!", X, Color.LightGreen); }
                else { Say(who + " bringt euch einen Trick bei."); double xp = 8 + 4 * Average; Float("+" + (int)xp + " EP", X + 12, Color.LightSkyBlue); foreach (var p in Party) Reward(p, xp); }
            }
        }
        if (PhaseT > (Now.Kind == 'f' ? 4 : 2.2)) Now = null;
    }

    // ---------- Rundenkampf ----------
    // Alle Beteiligten handeln reihum, die Schnellsten zuerst. Automatisch waehlt eine einfache KI die Attacke;
    // mit Ask wartet der Kampf, bis der Spieler fuer das Tier am Zug eine Attacke gewaehlt hat.
    public bool Ask;                 // von der App gesetzt: selbst kaempfen ist an und es wird keine Zeit nachgeholt
    public bool AutoThis;            // Spieler hat diesen Kampf an die KI abgegeben
    public Pet Waiting;              // dieses Tier wartet auf die Wahl des Spielers
    public int Turn;                 // zaehlt Zuege, damit die Anzeige weiss, wann sie neu aufbauen muss
    public bool Paused { get { return Waiting != null && Ask && !AutoThis; } }
    readonly List<Fighter> queue = new List<Fighter>(); double wait;

    List<Fighter> Ours() { return Party.Where(p => p.Hp > 0).Select(p => new Fighter { P = p }).ToList(); }
    List<Fighter> Theirs() { return Now.Who.Where(f => f.Hp > 0).Select(f => new Fighter { F = f }).ToList(); }
    double PosOf(Fighter f) { return f.Ours ? HeroX(Party.IndexOf(f.P)) : Now.X + Now.Who.IndexOf(f.F) * 20; }
    double Speed(Fighter f) { return f.Level + (f.Ours ? Bag.Stat(f.P, 's') / 5 : 0); }
    double Strength(Fighter f) { return f.Ours ? Attack(f.P) : (2 + 1.7 * f.Level) * (f.F.Boss ? 1.3 : 1) * .8; }      // * .8: frueher griffen die Tiere oefter an als die Gegner
    double Armor(Fighter f) { return Math.Min(.75, ((f.Ours ? Bag.Stat(f.P, 'd') : 0) + f.St.Guard) / 100); }
    double Dodge(Fighter f) { return f.Ours ? Math.Min(25, Bag.Stat(f.P, 's') / 3) : 0; }

    void StartBattle() { queue.Clear(); wait = .8; AutoThis = false; Waiting = null; foreach (var p in Party) p.St.Clear(); }
    void EndBattle() { queue.Clear(); Waiting = null; foreach (var p in Party) p.St.Clear(); }

    void Fight(double dt)
    {
        foreach (var f in Now.Who) { f.HitT -= dt; f.LungeT -= dt; f.WieldT -= dt; }
        var foes = Theirs(); var ours = Ours();
        if (foes.Count == 0) { EndBattle(); Victory(); return; }
        if (ours.Count == 0)
        {
            EndBattle();
            Say("Die Gruppe muss sich zurückziehen und rastet."); Camp = 16;
            if (Now.Kind == 'b') { Now.Met = false; foreach (var f in Now.Who) f.St.Clear(); }     // der Boss wartet angeschlagen weiter
            else { Now.Who.Clear(); Now.Over = true; }
            Now = null; return;
        }
        if (Waiting != null)
        {
            if (Paused) return;
            var w = new Fighter { P = Waiting }; Waiting = null; wait = .9; Auto(w); return;
        }
        if ((wait -= dt) > 0) return;
        queue.RemoveAll(f => !f.Up);
        if (queue.Count == 0) queue.AddRange(ours.Concat(foes).OrderByDescending(f => Speed(f) + rnd.NextDouble() * 3));
        var a = queue[0]; queue.RemoveAt(0);
        wait = .9;
        if (!BeginTurn(a)) return;
        if (a.Ours && Ask && !AutoThis) { Waiting = a.P; Turn++; a.Show('!', 1.5); Sound(a.Kind.Id); return; }
        Auto(a);
    }

    // Gift wirkt, Effekte laufen ab, Pausen werden kuerzer. false = der Zug faellt aus
    bool BeginTurn(Fighter a)
    {
        var st = a.St;
        for (int i = 0; i < st.Cool.Length; i++) if (st.Cool[i] > 0) st.Cool[i]--;
        if (st.BuffT > 0 && --st.BuffT == 0) st.Buff = 0;
        if (st.WeakT > 0 && --st.WeakT == 0) st.Weak = 0;
        if (st.GuardT > 0 && --st.GuardT == 0) st.Guard = 0;
        if (st.PoisonT > 0)
        {
            st.PoisonT--; double d = Math.Max(1, a.Max * st.Poison / 100);
            a.Hp -= d; a.Hit(); Float("-" + (int)Math.Ceiling(d) + " Gift", PosOf(a), Color.YellowGreen);
            if (!a.Up) { Down(a); return false; }
        }
        if (st.Stun > 0) { st.Stun--; Float("betäubt", PosOf(a), Color.Plum); wait = .6; return false; }
        return true;
    }

    void Auto(Fighter a)
    {
        var allies = a.Ours ? Ours() : Theirs(); var enemies = a.Ours ? Theirs() : Ours();
        if (enemies.Count == 0) return;
        if (a.Ours && a.Hp < a.Max * .35 && rnd.Next(100) < 70 && Snack(a.P)) return;
        var moves = MoveDef.Of(a.Kind); int best = 0; double top = double.MinValue;
        for (int i = 0; i < moves.Length; i++)
        {
            if (moves[i].Level > a.Level || a.St.Cool[i] > 0) continue;
            double v = Value(a, moves[i], allies, enemies) + rnd.NextDouble() * 15;
            if (v > top) { top = v; best = i; }
        }
        Use(a, best, enemies.OrderBy(e => a.Ours ? e.Hp : rnd.NextDouble()).First());
    }

    // Wie nuetzlich eine Attacke gerade ist (fuer die KI)
    double Value(Fighter a, MoveDef m, List<Fighter> allies, List<Fighter> enemies)
    {
        double low = allies.Min(x => x.Hp / x.Max), self = a.Hp / a.Max, hit = m.Power * m.Acc / 100.0;
        switch (m.Fx)
        {
            case 'H': return self < .45 ? 100 : -1;
            case 'T': return low < .5 ? 90 : allies.Average(x => x.Hp / x.Max) < .75 ? 30 : -1;
            case 'G': return allies.Any(x => x.St.GuardT > 0) ? -1 : enemies.Count > 1 || low < .6 ? 45 : 15;
            case 'B': return a.St.BuffT > 0 ? hit * .5 : 35 + hit;
            case 'W': case 'S': case 'P': return 28 + hit;
            case 'A': return hit * (enemies.Count > 1 ? enemies.Count * .8 : .9);
            case 'M': return hit * m.Val * .95;
            case 'L': return hit * (self < .6 ? 1.4 : 1.05);
            case 'C': return hit * (1 + m.Val / 100.0);
        }
        return hit;
    }

    void Use(Fighter a, int index, Fighter target)
    {
        var m = MoveDef.Of(a.Kind)[index]; var st = a.St;
        st.Cool[index] = m.Cool > 0 ? m.Cool + 1 : 0;       // +1, weil der eigene naechste Zug gleich wieder einen abzieht
        var allies = a.Ours ? Ours() : Theirs(); var enemies = a.Ours ? Theirs() : Ours();
        var arms = m.Arms; a.Wield(m.Weapon);
        Float(arms == null ? m.Name : m.Name + " (" + arms.Title + ")", PosOf(a), a.Ours ? Color.FromArgb(255, 240, 180) : Color.MistyRose);
        if (m.Cool > 0) Sound(a.Kind.Id);
        switch (m.Fx)
        {
            case 'H': Mend(a, a.Max * m.Val / 100); return;
            case 'T': foreach (var x in allies) Mend(x, x.Max * m.Val / 100); return;
            case 'G': foreach (var x in allies) { x.St.Guard = m.Val; x.St.GuardT = 2; } return;
            case 'B': st.Buff = m.Val; st.BuffT = 3; if (m.Power == 0) return; break;
        }
        if (enemies.Count == 0) return;
        a.Lunge();
        var targets = m.Fx == 'A' ? enemies : new List<Fighter> { target != null && target.Up ? target : enemies[0] };
        int hits = m.Fx == 'M' ? m.Val : 1;
        foreach (var t in targets)
            for (int h = 0; h < hits && t.Up; h++)
            {
                if (rnd.Next(100) >= m.Acc - Dodge(t)) { Float("daneben", PosOf(t), Color.LightGray); continue; }
                bool crit = rnd.NextDouble() < 1 / 12.0 + (m.Fx == 'C' ? m.Val / 100.0 : 0);
                double d = Strength(a) * m.Power / 40 * (.85 + rnd.NextDouble() * .3) * (crit ? 1.8 : 1) * (1 + st.Buff / 100) * (1 - st.Weak / 100) * (1 - Armor(t));
                d = Math.Max(1, d); t.Hp -= d; t.Hit();
                Float("-" + (int)Math.Ceiling(d) + (crit ? "!" : ""), PosOf(t) + h * 4, crit ? Color.Gold : a.Ours ? Color.White : Color.Salmon);
                if (m.Fx == 'L') Mend(a, d * m.Val / 100);
                if (!t.Up) { Down(t); break; }
                if (m.Fx == 'S' && rnd.Next(100) < m.Val) { t.St.Stun = 1; Float("betäubt!", PosOf(t) + 6, Color.Plum); }
                if (m.Fx == 'P' && t.St.PoisonT == 0) { t.St.Poison = m.Val; t.St.PoisonT = 3; }
                if (m.Fx == 'W') { t.St.Weak = m.Val; t.St.WeakT = 3; }
            }
    }

    void Mend(Fighter f, double hp)
    {
        if (!f.Up || hp <= 0) return;
        hp = Math.Min(hp, f.Max - f.Hp); f.Hp += hp;
        if (hp >= 1) Float("+" + (int)hp, PosOf(f) + 4, Color.LightGreen);
    }

    void Down(Fighter t)
    {
        t.Hp = 0; t.St.Clear();
        if (t.Ours) Say(t.Name + " ist erschöpft.");
        else
        {
            double xp = (4 + 2.5 * t.Level) * (t.F.Boss ? 6 : 1); foreach (var q in Party.Where(q => q.Hp > 0).ToList()) Reward(q, xp);
        }
    }

    // ---------- Befehle des Spielers ----------
    public List<Foe> Targets { get { return Now == null ? new List<Foe>() : Now.Who.Where(f => f.Hp > 0).ToList(); } }
    public bool CanFlee { get { return Now != null && Now.Kind == 'e'; } }
    public static FoodDef SnackFood { get { return FoodDef.All.Find(x => x.Rare == 0 && Bag.Count(Bag.Foods, x.Id) > 0); } }
    public static int Snacks { get { return FoodDef.All.Where(x => x.Rare == 0).Sum(x => Bag.Count(Bag.Foods, x.Id)); } }

    public void Choose(int move, Foe target)
    {
        if (!Paused || Now == null) return;
        var a = new Fighter { P = Waiting }; var m = MoveDef.Of(a.Kind);
        if (move < 0 || move >= m.Length || m[move].Level > a.Level || a.St.Cool[move] > 0) return;
        Waiting = null; wait = .9;
        Use(a, move, target != null && target.Hp > 0 ? new Fighter { F = target } : null);
    }
    public void EatNow() { if (Paused && Snack(Waiting, true)) { Waiting = null; wait = .9; } }
    public void Flee()
    {
        if (!Paused || !CanFlee) return;
        Waiting = null; wait = .9;
        if (rnd.Next(100) < 65) { Say("Die Gruppe ist entkommen."); Float("Entkommen!", X, Color.White); EndBattle(); Now.Who.Clear(); Now.Over = true; Now = null; }
        else Float("Flucht misslungen!", X, Color.LightGray);
    }

    // Einfaches Essen wird bei Bedarf verbraucht, Leckerbissen bleiben fuer zu Hause
    bool Snack(Pet p, bool asked = false)
    {
        var f = SnackFood;
        if (f == null || eatCool > 0 && !asked) return false;
        eatCool = 2; Bag.Foods[f.Id]--; p.Hp = Math.Min(MaxHp(p), p.Hp + MaxHp(p) * f.Heal / 100);
        Float(f.Title, HeroX(Party.IndexOf(p)), Color.LightGreen); Sound("eat");
        return true;
    }

    void Victory()
    {
        if (!Now.Over)
        {
            Now.Over = true; PhaseT = 0; Wins++;
            foreach (var p in Party) if (p.Hp > 0) p.Show('n', 2);
            if (Now.Kind == 'b') Say(Now.Who[0].Name + " ist besiegt!");
            else if (rnd.Next(100) < 45) Take(RandomFood(X));
            else if (rnd.NextDouble() < .03 * (1 + Luck / 100)) Take(RandomItem(0));
            else if (rnd.NextDouble() < .05 * (1 + Luck / 100)) Take(RandomGear(0));
        }
        if (Now.Kind == 'b')
        {
            if (PhaseT > 1.5 && !rewarded)
            {
                rewarded = true; int min = Quest.Rare;
                Take(RandomItem(min)); Take(RandomGear(min, Quest.Prize == 'w' || Quest.Prize == 'b'));
                Take(RandomFood(X)); foreach (var p in Party) Reward(p, Quest.Minutes * (Quest.Prize == 'x' ? 6 : 2));
                if (Quest.Prize == 'f') for (int i = 0; i < 6; i++) { var list = FoodDef.All.Where(f => f.Rare == 1).ToList(); Take(list[rnd.Next(list.Count)]); }
                if (Quest.Prize == 'b')
                {
                    var got = Enumerable.Range(0, 5).Select(i => BombDef.All[rnd.Next(BombDef.All.Count - 1)]).ToList();      // die letzte, Konfetti, taugt nicht zum Kaempfen
                    foreach (var b in got) Bag.Bombs[b.Id] = Math.Min(99, Bag.Count(Bag.Bombs, b.Id) + 1);
                    Say("Bomben erbeutet: " + string.Join(", ", got.GroupBy(b => b).Select(g => g.Count() + "× " + g.Key.Title)));
                }
                if (Quest.Prize == 'd') foreach (var p in Party.Where(p => p.Defuse < MaxDefuse))
                {
                    p.Defuse++; p.Show('h', 3); Say(p.Name + (p.Defuse == 1 ? " kann jetzt Bomben entschärfen!" : " entschärft Bomben jetzt auf Stufe " + p.Defuse + "."));
                    Float("Entschärfen " + p.Defuse + "!", HeroX(Party.IndexOf(p)), Color.LightSkyBlue);
                }
            }
            if (PhaseT > 5) { Say("Abenteuer geschafft: " + Quest.Title); Done = true; }
            return;
        }
        if (PhaseT < 1.5) return;
        Now = null;
        if (Party.Average(p => p.Hp / MaxHp(p)) < .35) { Camp = 12; Say("Die Gruppe schlägt ein Lager auf."); }
    }
}
