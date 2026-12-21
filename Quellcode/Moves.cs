using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

// Attacken fuer die rundenbasierten Kaempfe. Jede Art hat fuenf eigene, die mit der Stufe freigeschaltet werden.
// Power 40 = normaler Treffer. Fx:
//   ' ' Schaden          'A' trifft alle Gegner      'M' Val Treffer hintereinander   'C' +Val % Volltrefferchance
//   'L' heilt Val % des Schadens                     'S' Val % Chance zu betaeuben    'P' Gift: Val % Leben je Zug, 3 Zuege
//   'W' Ziel macht 3 Zuege lang Val % weniger Schaden
//   'H' heilt sich um Val %    'T' heilt die Gruppe um Val %    'G' Gruppe nimmt 2 Runden Val % weniger Schaden
//   'B' eigener Angriff 3 Zuege lang +Val %
class MoveDef
{
    public static readonly int[] Unlock = { 1, 3, 7, 12, 20 };
    public string Name; public int Level, Power, Acc, Cool, Val; public char Fx;

    public bool Heals { get { return Fx == 'H' || Fx == 'T'; } }
    public bool Support { get { return Fx == 'H' || Fx == 'T' || Fx == 'G' || Fx == 'B' && Power == 0; } }

    public string Info
    {
        get
        {
            var t = new List<string>();
            if (Power > 0) t.Add("Stärke " + Power + (Fx == 'M' ? " × " + Val : ""));
            switch (Fx)
            {
                case 'A': t.Add("trifft alle Gegner"); break;
                case 'C': t.Add("+" + Val + " % Volltreffer"); break;
                case 'L': t.Add("heilt " + Val + " % des Schadens"); break;
                case 'S': t.Add(Val + " % betäubt"); break;
                case 'P': t.Add("Gift " + Val + " % je Zug"); break;
                case 'W': t.Add("Ziel −" + Val + " % Schaden"); break;
                case 'H': t.Add("heilt sich " + Val + " %"); break;
                case 'T': t.Add("heilt alle " + Val + " %"); break;
                case 'G': t.Add("Gruppe −" + Val + " % Schaden"); break;
                case 'B': t.Add("Angriff +" + Val + " %"); break;
            }
            if (Power > 0 && Acc < 100) t.Add(Acc + " % Treffsicherheit");
            if (Cool > 0) t.Add(Cool + " Züge Pause");
            return string.Join(" · ", t);
        }
    }

    public Color Tone
    {
        get
        {
            return Heals ? Color.FromArgb(70, 160, 90) : Fx == 'G' || Fx == 'B' ? Color.FromArgb(200, 150, 40) : Fx == 'S' || Fx == 'P' || Fx == 'W' ? Color.FromArgb(140, 90, 200)
                 : Fx == 'A' ? Color.FromArgb(220, 110, 40) : Color.FromArgb(200, 70, 80);
        }
    }

    static readonly Dictionary<string, MoveDef[]> table = new Dictionary<string, MoveDef[]>();

    // Name:Power:Treffsicherheit:Pause:Effekt:Wert, fuenf pro Art
    static void Set(string id, params string[] moves)
    {
        table[id] = moves.Select((m, i) =>
        {
            var f = m.Split(':');
            return new MoveDef { Name = f[0], Level = Unlock[i], Power = int.Parse(f[1]), Acc = int.Parse(f[2]), Cool = int.Parse(f[3]), Fx = f[4][0], Val = int.Parse(f[5]) };
        }).ToArray();
        Arm(table[id], table.Count - 1);
    }

    // Jede Attacke hat ihre eigene Waffe, bei keinem Tier doppelt. Schaden: von schwach nach stark,
    // je spaeter gelernt, desto groesser das Kaliber. Heilen und Schuetzen geht mit Spielzeug aus dem Nachttisch.
    static readonly string[] Hurt = { "squirt", "dildo", "sword", "whip", "pistol", "axe", "lance", "revolver", "mace", "shotgun", "rifle", "golddildo", "sniper", "excalibur" };
    static readonly string[] Tricks = { "whip", "cuffs", "vibrator", "squirt", "balls", "dildo" };
    static readonly string[] Comfort = { "vibrator", "balls", "cuffs", "golddildo", "dildo" };

    static void Arm(MoveDef[] moves, int n)
    {
        var used = new HashSet<string>();
        for (int i = 0; i < moves.Length; i++)
        {
            var m = moves[i];
            string[] pool = m.Support ? Comfort : m.Fx == 'S' || m.Fx == 'P' || m.Fx == 'W' ? Tricks : Hurt;
            int start = pool == Hurt ? Math.Min(pool.Length - 1, i * 2 + n * 7 % 6) : (n + i) % pool.Length;
            for (int k = 0; k < pool.Length * 2 && m.Weapon == null; k++)
            {
                string id = pool[(start + k) % pool.Length];
                if (used.Add(id)) m.Weapon = id;
            }
            if (m.Weapon == null) m.Weapon = Hurt.First(used.Add);       // Vorrat erschoepft: irgendeine freie Waffe
        }
    }

    public string Weapon;
    public GearDef Arms { get { return GearDef.Find(Weapon); } }

    static MoveDef()
    {
        Set("cat",       "Kratzer:40:100:0: :0",        "Fauchen:0:100:3:W:30",          "Pfotenwirbel:22:95:2:M:3",      "Sprungangriff:80:85:2:C:30",   "Neun Leben:0:100:5:H:60");
        Set("dog",       "Biss:40:100:0: :0",           "Bellen:0:100:3:W:25",           "Schwanzwedeln:0:100:4:T:25",    "Zerren:70:95:2:L:40",          "Rudelruf:45:100:3:A:0");
        Set("fox",       "Biss:40:100:0: :0",           "Täuschung:30:100:2:S:40",       "Fuchsfeuer:30:95:2:P:6",        "Listiger Sprung:85:90:2:C:40", "Neunschwanz:40:100:3:A:0");
        Set("raccoon",   "Kratzer:40:100:0: :0",        "Mülltonnenwurf:60:85:1: :0",    "Stibitzen:45:100:2:L:60",       "Rauchbombe:25:100:3:S:50",     "Diebeszug:28:100:3:M:4");
        Set("redpanda",  "Pfotenhieb:40:100:0: :0",     "Aufrichten:0:100:3:B:40",       "Bambuspeitsche:60:95:1: :0",    "Schweifwirbel:40:100:3:A:0",   "Glutpfote:70:95:3:P:8");
        Set("bunny",     "Hoppelstoß:40:100:0: :0",     "Möhrenpause:0:100:3:H:35",      "Doppeltritt:35:100:1:M:2",      "Riesensprung:90:85:2: :0",     "Glücksklee:0:100:5:T:40");
        Set("panda",     "Tatzenhieb:45:95:0: :0",      "Bambusknabbern:0:100:3:H:40",   "Kugelrolle:65:90:1: :0",        "Bärenruhe:0:100:4:G:40",       "Pandabeben:55:95:3:A:0");
        Set("tiger",     "Krallenhieb:45:95:0: :0",     "Brüllen:0:100:3:W:35",          "Raubtiersprung:75:90:2: :0",    "Tigerfuror:30:95:3:M:3",       "Dschungelkönig:120:90:4:C:30");
        Set("hedgehog",  "Stachelstoß:40:100:0: :0",    "Einigeln:0:100:3:G:50",         "Stachelregen:30:100:2:A:0",     "Kullerangriff:75:90:2: :0",    "Giftstacheln:45:100:3:P:10");
        Set("axolotl",   "Wasserspritzer:40:100:0: :0", "Regeneration:0:100:3:H:50",     "Kiemenwelle:35:100:2:A:0",      "Bezauberndes Lächeln:20:100:3:S:60", "Tiefseestrudel:85:95:3:L:50");
        Set("penguin",   "Schnabelhieb:40:100:0: :0",   "Bauchrutscher:55:95:1: :0",     "Eisatem:40:95:2:S:35",          "Kolonie:0:100:4:G:40",         "Blizzard:60:90:3:A:0");
        Set("duck",      "Schnabelpick:35:100:0: :0",   "Quaken:0:100:3:W:30",           "Flügelschlag:30:100:2:M:2",     "Sturzflug:80:90:2: :0",        "Entenparade:40:100:3:A:0");
        Set("trex",      "Biss:50:90:0: :0",            "Brüllen:0:100:3:W:35",          "Schwanzfeger:45:95:2:A:0",      "Kieferkraft:95:85:2: :0",      "Urzeitgebrüll:70:100:4:S:50");
        Set("rock",      "Rollen:40:100:0: :0",         "Hart bleiben:0:100:3:G:50",     "Steinschlag:60:90:1: :0",       "Erdrutsch:45:90:3:A:0",        "Granitfaust:120:80:3: :0");
        Set("frog",      "Zungenschlag:40:100:0: :0",   "Froschsprung:50:95:1: :0",      "Giftschleim:25:100:2:P:8",      "Quakkonzert:28:100:3:A:0",     "Seerosenruhe:0:100:5:T:35");
        Set("koala",     "Umarmung:35:100:0:L:30",      "Eukalyptusduft:0:100:3:T:25",   "Nickerchen:0:100:4:H:60",       "Baumsturz:80:90:2: :0",        "Koalakraft:50:100:4:B:60");
        Set("bat",       "Biss:40:100:0: :0",           "Ultraschall:30:100:2:S:35",     "Blutsauger:50:100:2:L:60",      "Nachtflug:30:95:2:M:3",        "Kreischen:45:100:3:A:0");
        Set("fish",      "Flossenschlag:40:100:0: :0",  "Blubberblasen:25:100:2:A:0",    "Schuppenschild:0:100:4:G:45",   "Strömung:75:95:2: :0",         "Tsunami:65:90:4:A:0");
        Set("butterfly", "Flattern:35:100:0: :0",       "Glitzerstaub:20:100:2:S:50",    "Blütenheilung:0:100:3:T:30",    "Farbenrausch:35:100:3:A:0",    "Metamorphose:0:100:5:B:80");
        Set("parrot",    "Schnabelhieb:40:100:0: :0",   "Nachplappern:0:100:3:W:30",     "Federwirbel:25:100:2:M:3",      "Kreischen:40:100:3:A:0",       "Regenbogenflug:95:90:3:C:30");
        Set("pig",       "Rüsselstoß:40:100:0: :0",     "Schlammbad:0:100:3:H:45",       "Grunzen:0:100:3:W:30",          "Trüffelsuche:50:100:2:L:50",   "Schweinsgalopp:90:90:3:C:25");
        Set("cow",       "Kopfstoß:45:95:0: :0",        "Muhen:0:100:3:W:30",            "Frische Milch:0:100:4:T:35",    "Hornangriff:80:90:2: :0",      "Stampede:55:95:3:A:0");
        Set("sheep",     "Rammbock:40:100:0: :0",       "Wollpolster:0:100:3:G:45",      "Määähen:25:100:2:S:40",         "Schäfchenzählen:20:100:3:S:70", "Wollknäuelsturm:50:95:3:A:0");
        Set("mouse",     "Nagen:35:100:0: :0",          "Huschen:22:100:1:M:3",          "Käseklau:45:100:2:L:60",        "Mauseloch:0:100:4:G:40",       "Mäusearmee:30:100:3:M:5");
        Set("turtle",    "Schnappen:40:100:0: :0",      "Panzer einziehen:0:100:3:G:55", "Panzerrolle:70:90:2: :0",       "Uralte Weisheit:0:100:4:T:30", "Schildkrötenwelle:60:90:4:A:0");
        Set("unicorn",   "Hufschlag:40:100:0: :0",      "Regenbogen:0:100:3:T:30",       "Glitzerhorn:60:95:2:C:30",      "Sternenstaub:25:100:3:S:50",   "Einhornmagie:100:95:4:L:50");
        Set("owl",       "Krallengriff:40:100:0: :0",   "Nachtblick:0:100:3:B:40",       "Lautloser Flug:65:100:1: :0",   "Huhuu:25:100:3:S:45",          "Weisheit der Nacht:0:100:5:T:35");
    }

    public static MoveDef[] Of(Species k)
    {
        MoveDef[] m;
        return table.TryGetValue(k.Id.Split('#')[0], out m) ? m : table["cat"];
    }
}

// Zustand waehrend eines Kampfs; wird danach zurueckgesetzt
class Status
{
    public int Stun, PoisonT, BuffT, WeakT, GuardT; public double Poison, Buff, Weak, Guard;
    public readonly int[] Cool = new int[5];
    public void Clear() { Stun = PoisonT = BuffT = WeakT = GuardT = 0; Poison = Buff = Weak = Guard = 0; Array.Clear(Cool, 0, Cool.Length); }
}

// Gemeinsame Sicht auf ein eigenes Tier oder einen Gegner
class Fighter
{
    public Pet P; public Foe F;
    public bool Ours { get { return P != null; } }
    public string Name { get { return Ours ? P.Name : F.Name; } }
    public Species Kind { get { return Ours ? P.Kind : F.Kind; } }
    public int Level { get { return Ours ? P.Level : F.Level; } }
    public double Hp { get { return Ours ? P.Hp : F.Hp; } set { if (Ours) P.Hp = value; else F.Hp = value; } }
    public double Max { get { return Ours ? Adventure.MaxHp(P) : F.Max; } }
    public Status St { get { return Ours ? P.St : F.St; } }
    public bool Up { get { return Hp > 0; } }
    public void Hit() { if (Ours) P.HitT = .25; else F.HitT = .25; }
    public void Lunge() { if (Ours) P.LungeT = .3; else F.LungeT = .3; }
    public void Wield(string id) { if (Ours) { P.Wield = id; P.WieldT = 1.4; } else { F.Wield = id; F.WieldT = 1.4; } }
    public void Show(char e, double s) { if (Ours) P.Show(e, s); }
    public override bool Equals(object o) { var f = o as Fighter; return f != null && f.P == P && f.F == F; }
    public override int GetHashCode() { return P != null ? P.GetHashCode() : F.GetHashCode(); }
}
