using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Ab und zu waechst auf der Leiste etwas zu essen. Hungrige Tiere holen es sich, ein Klick erntet es fuer den Vorrat.
class Plant
{
    public FoodDef Food; public double X, Age; public Pet Eater; public Overlay Win = new Overlay();
    public const double Ripe = 90;             // Sekunden bis zur Reife, bei Regen halb so lange
    public int Stage { get { return Age >= Ripe ? 3 : (int)(Age / Ripe * 3); } }
    public const int W = 9, H = 11;
    static readonly string[][] Young = { new[] { "..g..", ".gg.." }, new[] { ".g.g.", "..g..", ".ggg." }, new[] { "..g..", "g.g.g", ".ggg.", "..g..", ".ggg." } };
    static readonly string[] Leaves = { "g.g.g", ".ggg." };
    public static Bitmap Draw(FoodDef f, int stage, int s)
    {
        var art = stage < 3 ? Young[stage] : f.Art.Concat(Leaves).ToArray(); var pad = Enumerable.Repeat(".....", H - 2 - art.Length);      // unten buendig
        return Icons.Draw(pad.Concat(art).ToArray(), W, H, s);
    }
}

partial class App
{
    readonly List<Plant> plants = new List<Plant>(); bool grow = true; double growIn = 60;
    const int MaxPlants = 5;
    static readonly string[] Garden = { "carrot", "berry", "fig", "date", "coconut", "glow", "chili", "pumpkin" };

    void StepPlants(double dt, int s)
    {
        if (Cryo.On) return;
        if (grow && (growIn -= dt) <= 0) { growIn = 120 + rnd.Next(180); Sprout(s); }
        var area = Taskbar.Free.IsEmpty ? Taskbar.Walk : Taskbar.Free;
        foreach (var q in plants)
        {
            bool ripe = q.Stage == 3; q.Age += dt * (Scene.Weather == 1 ? 2 : 1);
            q.X = Math.Max(area.Left + 6 * s, Math.Min(area.Right - 6 * s, q.X));
            if (!ripe) continue;
            if (q.Eater != null && (!CanFetch(q.Eater) || q.Eater.Side > 0)) q.Eater = null;
            if (q.Eater == null) q.Eater = pets.Where(p => p.Food < 70 && p.Side == 0 && p.Act != Act.Sleep && CanFetch(p) && !Busy(p)).OrderBy(p => p.Food).FirstOrDefault();
        }
    }
    bool Busy(Pet p) { return crates.Exists(c => c.Finder == p) || plants.Exists(q => q.Eater == p); }

    Plant Sprout(int s, string id = null)
    {
        if (plants.Count >= MaxPlants) return null;
        var area = Taskbar.Free.IsEmpty ? Taskbar.Walk : Taskbar.Free; double left = Farm.Shown ? Math.Max(area.Left, Farm.Box.Right) : area.Left, right = area.Right - 32 * s;      // rechts steht der Wegweiser
        if (right - left < 60 * s) return null;
        if (id == null) id = rnd.Next(100) < 2 ? "gold" : Garden[rnd.Next(Garden.Length)];      // nur einmal wuerfeln, nicht bei jedem Vergleich
        for (int i = 0; i < 12; i++)
        {
            double x = left + 8 * s + (right - left - 16 * s) * rnd.NextDouble();
            if (plants.Exists(q => Math.Abs(q.X - x) < 14 * s)) continue;
            return Seed(FoodDef.All.Find(f => f.Id == id), x, 0);
        }
        return null;
    }
    Plant Seed(FoodDef f, double x, double age)
    {
        var q = new Plant { Food = f, X = x, Age = age }; q.Win.Cursor = Cursors.Hand; q.Win.ClickThrough(true);
        q.Win.MouseUp += (o, e) => Harvest(q);
        plants.Add(q); return q;
    }
    void Uproot(Plant q) { plants.Remove(q); q.Win.Dispose(); }

    void Harvest(Plant q)                       // vom Spieler
    {
        if (q.Stage < 3 || Cryo.On || !plants.Contains(q)) return;
        Bag.Foods[q.Food.Id] = Math.Min(99, Bag.Count(Bag.Foods, q.Food.Id) + 1); Sounds.Play("drop");
        Bubble(q.X, "Geerntet: " + q.Food.Title); Uproot(q); Save();
    }
    void Pluck(Plant q, Pet p)                  // von einem Tier, wird danach wie jede Mahlzeit gegessen
    {
        p.Meal = new Item { Treat = q.Food, X = q.X }; items.Add(p.Meal); Uproot(q);
    }

    void DrawPlants(int s, bool home, IntPtr below, bool raise)
    {
        foreach (var x in plants)
        {
            var q = x; int stage = q.Stage;
            if (home) { q.Win.Draw("g" + s + stage, () => Plant.Draw(q.Food, stage, s), (int)q.X - Plant.W * s / 2, Taskbar.Bounds.Bottom - Plant.H * s); q.Win.ClickThrough(stage < 3 || Cryo.On || Taskbar.OverButtons(q.X - 5 * s, q.X + 5 * s)); }
            q.Win.SetShown(home); if (raise && home) q.Win.RaiseBelow(below);
        }
    }
}
