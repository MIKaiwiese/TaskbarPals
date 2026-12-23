using System.Collections.Generic;
using System.Linq;

// Was man den Tieren zuwerfen kann. Nach ein paar Stoessen ist es kaputt gespielt, Wuerste werden am Ende gefressen.
class ToyDef
{
    public string Id, Title, Group, Sound = "ball", Fans = ""; public int Snack; public double Bounce = .65, Weight = 1; public string[] Art;
    // Fans: diese Arten freuen sich doppelt. Snack: so satt macht es das letzte Tier. Weight: unter 1 segelt es
    static ToyDef T(string id, string title, string group, string art) { return new ToyDef { Id = id, Title = title, Group = group, Art = art.Split('/') }; }
    const string Dogs = "dog fox raccoon", Cats = "cat tiger";
    public static readonly List<ToyDef> All = new List<ToyDef>
    {
        With(T("ball",    "Ball",               "Für alle",   ".rrr./rrrww/rrwwb/wwwbb/.bbb."), ""),
        With(T("dangle",  "Wurst-Bommel",       "Wurst",      "...m./..nr./.nrr./nrr../rr..."), Dogs + " " + Cats, .3, 1, 25),
        With(T("chain",   "Würstchenkette",     "Wurst",      "rr.../rrn../.nrr./..rrn/...rr"), Dogs + " " + Cats, .3, 1, 35),
        With(T("bone",    "Knochen",            "Für Hunde",  "...../w...w/wwwww/wwwww/w...w"), Dogs, .35),
        With(T("squeaky", "Quietscheente",      "Für Hunde",  ".yy../okyy./.yyyy/yyyyy/.yyy."), Dogs, .7, 1, 0, "squeak"),
        With(T("frisbee", "Frisbee",            "Für Hunde",  "...../...../...../.ccc./ccccc"), Dogs, .2, .3),
        With(T("wool",    "Wollknäuel",         "Für Katzen", ".ppp./pvppp/ppvpv/pvpvp/.ppp."), Cats, .45),
        With(T("toymouse","Spielmaus",          "Für Katzen", "...../...../..mp./.mmmm/pmmkm"), Cats, .4, 1, 0, "squeak"),
        With(T("feather", "Federspiel",         "Für Katzen", "..g../..gc./.bgc./.bg../..n.."), Cats, .3, .4),
    };
    static ToyDef With(ToyDef t, string fans, double bounce = .65, double weight = 1, int snack = 0, string sound = "ball") { t.Fans = fans; t.Bounce = bounce; t.Weight = weight; t.Snack = snack; t.Sound = sound; return t; }
    public bool Loves(Species k) { return Fans.Split(' ').Contains(k.Id.Split('#')[0]); }
}
