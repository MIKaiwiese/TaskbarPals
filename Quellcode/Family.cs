using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// Eintrag im Familienbuch. Bleibt erhalten, auch wenn das Tier nicht mehr da ist, damit der Stammbaum keine Luecken bekommt.
class Kin
{
    public int Id, Ma, Pa; public string Name = "", Kind = "", Gone = ""; public Color Main, Pattern; public DateTime Born;      // Ma/Pa 0 = unbekannt, Kind leer = Art unbekannt, Born leer = nicht hier geboren
    public Species Look { get { var k = Kind == "" ? null : Species.Find(Kind); return k == null ? null : k.Tinted(Main, Pattern); } }
    public string Title { get { return Kind == "" ? "Art unbekannt" : Species.Find(Kind).Title; } }
}

partial class App
{
    readonly Dictionary<int, Kin> kin = new Dictionary<int, Kin>();
    readonly Dictionary<long, int> flirts = new Dictionary<long, int>();      // Paar -> wie oft es gefunkt hat
    const int MaxKin = 400;
    public static long PairKey(int a, int b) { return Pair(a, b); }
    static long Pair(int a, int b) { return ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b); }
    int NextKin { get { return kin.Count == 0 ? 1 : kin.Keys.Max() + 1; } }

    // Eintrag zu einem Tier, wird bei Bedarf angelegt und auf den neuesten Stand gebracht
    Kin KinOf(Pet p)
    {
        Kin k; if (p.Id == 0 || !kin.TryGetValue(p.Id, out k)) { if (p.Id == 0) p.Id = NextKin; kin[p.Id] = k = new Kin { Id = p.Id }; }
        k.Name = p.Name; k.Kind = p.Kind.Id; k.Main = p.Main; k.Pattern = p.Pattern; k.Gone = p.Alive || p.Back > 0 ? "" : p.Dead;
        return k;
    }
    void Bear(Pet child, Pet a, Pet b) { var k = KinOf(child); k.Ma = KinOf(a).Id; k.Pa = KinOf(b).Id; k.Born = DateTime.Now; Flirt(a, b); }
    bool CloseKin(Kin a, Kin b)
    {
        Func<Kin, Kin, bool> parent = (x, y) => y.Ma == x.Id || y.Pa == x.Id;
        return parent(a, b) || parent(b, a) || new[] { a.Ma, a.Pa }.Any(i => i != 0 && (i == b.Ma || i == b.Pa));
    }
    void Flirt(Pet a, Pet b)
    {
        if (a.Baby || b.Baby) return;                 // nur unter Erwachsenen
        long key = Pair(KinOf(a).Id, KinOf(b).Id); int n; flirts.TryGetValue(key, out n); flirts[key] = n + 1;
    }

    bool Descends(int who, int from) { Kin k; return who == from || kin.TryGetValue(who, out k) && (k.Ma != 0 && Descends(k.Ma, from) || k.Pa != 0 && Descends(k.Pa, from)); }

    // Nach dem Laden: Spielstaende vor 1.7.0 kennen nur den Text "Bello und Minka". Wer noch da ist, wird verknuepft, die anderen bekommen einen Eintrag ohne Art
    void AdoptOldFamilies()
    {
        var fresh = Everyone.Where(p => p.Id == 0).ToList(); foreach (var p in Everyone) KinOf(p);
        foreach (var p in fresh)
        {
            var names = p.Parents.Split(new[] { " und " }, StringSplitOptions.None); if (names.Length != 2 || names.Any(n => n.Trim() == "")) continue;
            var ids = names.Select(n =>
            {
                var hit = kin.Values.FirstOrDefault(k => k.Name == n && !Descends(k.Id, p.Id));
                if (hit == null) { hit = new Kin { Id = NextKin, Name = n, Gone = "nicht mehr da" }; kin[hit.Id] = hit; }
                return hit.Id;
            }).ToArray();
            if (ids[0] == ids[1]) continue;
            var me = kin[p.Id]; me.Ma = ids[0]; me.Pa = ids[1]; long key = Pair(ids[0], ids[1]); int f; flirts.TryGetValue(key, out f); flirts[key] = f + 1;
        }
    }

    void PruneKin()
    {
        if (kin.Count <= MaxKin) return;
        var here = new HashSet<int>(Everyone.Select(p => p.Id));
        for (bool more = true; more && kin.Count > MaxKin;)
        {
            var parents = new HashSet<int>(kin.Values.SelectMany(k => new[] { k.Ma, k.Pa }));
            var old = kin.Values.Where(k => !here.Contains(k.Id) && !parents.Contains(k.Id)).OrderBy(k => k.Id).Take(kin.Count - MaxKin).ToList();
            more = old.Count > 0; foreach (var k in old) kin.Remove(k.Id);
        }
        foreach (var key in flirts.Keys.Where(x => !kin.ContainsKey((int)(x >> 32)) || !kin.ContainsKey((int)x)).ToList()) flirts.Remove(key);
    }

    void ShowFamily(Pet p = null)
    {
        foreach (var q in Everyone) KinOf(q);
        FamilyForm.Open(kin, flirts, p == null ? 0 : p.Id);
    }
}

// Ahnentafel: eine Zeile je Generation, Paare nebeneinander mit Herz, darunter die Kinder
class FamilyView : Panel
{
    public class Node { public Kin K; public int Gen; public double X; public Rectangle Box; }
    public readonly Dictionary<int, Node> Nodes = new Dictionary<int, Node>(); public int Picked; public event Action PickedChanged = () => { };
    readonly Dictionary<int, Kin> kin; float z = 1; static readonly Dictionary<string, Bitmap> faces = new Dictionary<string, Bitmap>();
    static readonly Color[] Tones = { Color.FromArgb(255, 140, 190), Color.FromArgb(120, 200, 255), Color.FromArgb(255, 205, 90), Color.FromArgb(140, 220, 130), Color.FromArgb(200, 160, 255), Color.FromArgb(255, 165, 100) };
    const int CardW = 124, CardH = 46, GapX = 26, RowH = 116;

    public FamilyView(Dictionary<int, Kin> all) { kin = all; DoubleBuffered = true; AutoScroll = true; BackColor = Color.FromArgb(34, 28, 44); ResizeRedraw = true; z = DeviceDpi / 96f; Arrange(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); z = DeviceDpi / 96f; Arrange(); }

    public IEnumerable<Kin> Children(int id) { return kin.Values.Where(k => k.Ma == id || k.Pa == id); }
    static string Key(Kin c) { return Math.Min(c.Ma, c.Pa) + "," + Math.Max(c.Ma, c.Pa); }

    void Arrange()
    {
        Nodes.Clear(); var parents = new HashSet<int>(kin.Values.SelectMany(k => new[] { k.Ma, k.Pa }));
        foreach (var k in kin.Values.Where(k => k.Ma != 0 || k.Pa != 0 || parents.Contains(k.Id)).OrderBy(k => k.Id)) Nodes[k.Id] = new Node { K = k };
        // Generation: eine unter dem juengeren Elternteil
        var born = Nodes.Values.Where(n => n.K.Ma != 0 && Nodes.ContainsKey(n.K.Ma) && Nodes.ContainsKey(n.K.Pa)).ToList(); bool more = true;
        for (int i = 0; i < Nodes.Count * 2 + 2 && more; i++)
        {
            more = false;
            foreach (var n in born)
            {
                Node a = Nodes[n.K.Ma], b = Nodes[n.K.Pa]; int g = Math.Max(a.Gen, b.Gen);
                if (n.Gen < g + 1) { n.Gen = g + 1; more = true; }
            }
        }
        // Wer keine bekannten Eltern hat, rutscht herunter bis direkt ueber sein aeltestes Kind und steht damit meist neben dem Partner
        foreach (var n in Nodes.Values.Where(n => n.K.Ma == 0)) { var kids = born.Where(c => c.K.Ma == n.K.Id || c.K.Pa == n.K.Id).ToList(); if (kids.Count > 0) n.Gen = kids.Min(c => c.Gen) - 1; }
        int width = 0;
        foreach (var row in Nodes.Values.GroupBy(n => n.Gen).OrderBy(g => g.Key))
        {
            foreach (var n in row) n.X = n.K.Ma != 0 && Nodes.ContainsKey(n.K.Ma) ? (Nodes[n.K.Ma].X + Nodes[n.K.Pa].X) / 2 : -1;
            var line = new List<Node>(); var wait = row.OrderBy(n => n.X < 0 ? 1e9 : n.X).ThenBy(n => n.K.Id).ToList();
            while (wait.Count > 0)
            {
                var n = wait[0]; wait.RemoveAt(0); line.Add(n);
                foreach (var m in Children(n.K.Id).Select(c => c.Ma == n.K.Id ? c.Pa : c.Ma).Distinct().ToList()) { var q = wait.Find(w => w.K.Id == m); if (q != null) { wait.Remove(q); line.Add(q); } }
            }
            double at = 0; foreach (var n in line) { n.X = Math.Max(at, n.X); at = n.X + CardW + GapX; }
            width = Math.Max(width, (int)at);
        }
        foreach (var n in Nodes.Values) n.Box = new Rectangle((int)((20 + n.X) * z), (int)((16 + n.Gen * RowH) * z), (int)(CardW * z), (int)(CardH * z));
        AutoScrollMinSize = new Size((int)((width + 20) * z), Nodes.Count == 0 ? 0 : (int)((Nodes.Values.Max(n => n.Gen) * RowH + CardH + 36) * z));
        Invalidate();
    }

    public void Pick(int id)
    {
        Picked = id; Node n;
        if (Nodes.TryGetValue(id, out n) && IsHandleCreated) AutoScrollPosition = new Point(Math.Max(0, n.Box.X - (ClientSize.Width - n.Box.Width) / 2), Math.Max(0, n.Box.Y - (ClientSize.Height - n.Box.Height) / 2));
        PickedChanged(); Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); var at = new Point(e.X - AutoScrollPosition.X, e.Y - AutoScrollPosition.Y);
        var hit = Nodes.Values.FirstOrDefault(n => n.Box.Contains(at)); Picked = hit == null ? 0 : hit.K.Id; PickedChanged(); Invalidate();
    }
    protected override void OnScroll(ScrollEventArgs e) { base.OnScroll(e); Invalidate(); }

    public static Bitmap Face(Kin k) { return k.Look == null ? Icons.Get("info") : App.Portrait(k.Look); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics; g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y); g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Nodes.Count == 0) { TextRenderer.DrawText(g, "Noch keine Familien. Zwei zufriedene, satte Tiere, die sich treffen, bekommen Nachwuchs\n(Einstellungen → Nachwuchs bekommen).", Font, new Rectangle(20, 20, Width - 40, 80), Color.Gainsboro, TextFormatFlags.WordBreak); return; }
        int no = 0;
        foreach (var couple in kin.Values.Where(c => c.Ma != 0 && Nodes.ContainsKey(c.Id) && Nodes.ContainsKey(c.Ma) && Nodes.ContainsKey(c.Pa)).GroupBy(Key))
        {
            var first = couple.First(); Rectangle a = Nodes[first.Ma].Box, b = Nodes[first.Pa].Box; bool own = Picked == 0 || Picked == first.Ma || Picked == first.Pa || couple.Any(c => c.Id == Picked);
            var tone = Tones[no % Tones.Length]; if (!own) tone = Color.FromArgb(60, tone);
            int y = Math.Max(a.Bottom, b.Bottom) + (int)((10 + no % 4 * 6) * z), shift = (int)((no % 5 - 2) * 9 * z), ax = a.X + a.Width / 2 + shift, bx = b.X + b.Width / 2 + shift, mx = (ax + bx) / 2; no++;
            using (var pen = new Pen(tone, 2 * z) { LineJoin = LineJoin.Round })
            {
                g.DrawLines(pen, new[] { new Point(ax, a.Bottom), new Point(ax, y), new Point(bx, y), new Point(bx, b.Bottom) });
                foreach (var c in couple) { var t = Nodes[c.Id].Box; int cx = t.X + t.Width / 2, low = t.Top - (int)((8 + no % 3 * 5) * z); g.DrawLines(pen, new[] { new Point(mx, y), new Point(mx, low), new Point(cx, low), new Point(cx, t.Top) }); }
            }
            int h = (int)(16 * z); if (own) g.DrawImage(Icons.Get("heart"), new Rectangle(mx - h / 2, y - h / 2, h, h));
        }
        using (var small = new Font(Font.FontFamily, Font.Size * .85f))
            foreach (var n in Nodes.Values)
            {
                bool gone = n.K.Gone != "", sel = n.K.Id == Picked; var r = n.Box; int f = (int)(26 * z);
                using (var path = Tile.Round(r, (int)(8 * z))) using (var fill = new SolidBrush(sel ? Color.FromArgb(96, 76, 138) : gone ? Color.FromArgb(44, 40, 52) : Color.FromArgb(62, 52, 80))) using (var pen = new Pen(sel ? Color.White : Color.FromArgb(gone ? 90 : 170, 170, 145, 210), sel ? 2 * z : 1)) { g.FillPath(fill, path); g.DrawPath(pen, path); }
                g.DrawImage(Face(n.K), new Rectangle(r.X + (int)(6 * z), r.Y + (r.Height - f) / 2, f, f));
                var text = new Rectangle(r.X + f + (int)(10 * z), r.Y + (int)(4 * z), r.Width - f - (int)(14 * z), r.Height / 2 - (int)(3 * z)); var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsTranslateTransform;
                TextRenderer.DrawText(g, (gone && !n.K.Gone.StartsWith("ausgezogen") && !n.K.Gone.StartsWith("nicht") ? "† " : "") + n.K.Name, Font, text, gone ? Color.Silver : Color.White, flags); text.Y += text.Height;
                TextRenderer.DrawText(g, n.K.Title, small, text, Color.FromArgb(180, 170, 200), flags);
            }
    }
}

static class FamilyForm
{
    static Form open;
    public static Form Open(Dictionary<int, Kin> kin, Dictionary<long, int> flirts, int pick)
    {
        if (open != null) open.Close();
        var f = open = AdvForms.Window("Stammbaum", 860, 540); f.FormBorderStyle = FormBorderStyle.Sizable; f.MaximizeBox = true; f.TopMost = false; f.MinimumSize = new Size(480, 320);
        f.FormClosed += (s, e) => { if (open == f) open = null; f.Dispose(); };
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var tree = new FamilyView(kin) { Dock = DockStyle.Fill }; var info = new Label { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(8, 6, 8, 4), AutoEllipsis = true, UseMnemonic = false };
        Func<int, string> name = id => { Kin k; return kin.TryGetValue(id, out k) ? k.Name : "?"; };
        Action tell = () =>
        {
            Kin k; if (!kin.TryGetValue(tree.Picked, out k)) { int alone = kin.Values.Count(x => !tree.Nodes.ContainsKey(x.Id)); info.Text = "Klicke auf ein Tier, um seine Familie zu sehen." + (alone > 0 ? "\n" + alone + (alone == 1 ? " Tier hat" : " Tiere haben") + " noch keine Familie." : ""); return; }
            var kids = tree.Children(k.Id).ToList(); var mates = kids.Select(c => c.Ma == k.Id ? c.Pa : c.Ma).Distinct().Select(name).ToList(); var sibs = k.Ma == 0 ? new List<string>() : kin.Values.Where(c => c.Id != k.Id && c.Ma != 0 && new[] { c.Ma, c.Pa }.Any(i => i == k.Ma || i == k.Pa)).Select(c => c.Name).ToList();
            var parts = new List<string>(); if (mates.Count > 0) parts.Add("Nachwuchs mit: " + string.Join(", ", mates)); if (kids.Count > 0) parts.Add("Kinder: " + string.Join(", ", kids.Select(c => c.Name))); if (sibs.Count > 0) parts.Add("Geschwister: " + string.Join(", ", sibs));
            info.Text = k.Name + " (" + k.Title + ")" + (k.Ma != 0 ? ", Kind von " + name(k.Ma) + " und " + name(k.Pa) : "") + (k.Born != DateTime.MinValue ? ", geboren am " + k.Born.ToString("dd.MM.yyyy") : "") + (k.Gone != "" ? ", " + k.Gone : "") + "\n" + (tree.Nodes.ContainsKey(k.Id) ? string.Join("   ·   ", parts) : "Hat noch keine Familie.");
        };
        tree.PickedChanged += tell;
        var page = new TabPage("Stammbaum"); page.Controls.Add(tree); page.Controls.Add(info); tabs.TabPages.Add(page);

        var list = AdvForms.List("Tier", 170, "mit", 170, "Geflirtet", 80, "Kinder", 60, "Namen der Kinder", 330); list.Dock = DockStyle.Fill;
        var kidsOf = kin.Values.Where(k => k.Ma != 0 && k.Pa != 0).GroupBy(k => App.PairKey(k.Ma, k.Pa)).ToDictionary(g => g.Key, g => g.ToList()); int couples = 0;
        foreach (var key in flirts.Keys.Union(kidsOf.Keys).OrderByDescending(x => kidsOf.ContainsKey(x) ? kidsOf[x].Count : 0).ThenByDescending(x => flirts.ContainsKey(x) ? flirts[x] : 0))
        {
            int a = (int)(key >> 32), b = (int)key, n; if (!kin.ContainsKey(a) || !kin.ContainsKey(b)) continue; flirts.TryGetValue(key, out n); List<Kin> kids; kidsOf.TryGetValue(key, out kids); couples++;
            AdvForms.Row(list, FamilyView.Face(kin[a]), kin[a].Name, "♥ " + kin[b].Name, n + "×", kids == null ? "–" : kids.Count.ToString(), kids == null ? "" : string.Join(", ", kids.Select(k => k.Name)));
        }
        if (couples == 0) AdvForms.Row(list, null, "Noch hat es nirgends gefunkt.");
        var second = new TabPage("Wer mit wem  (" + couples + ")"); second.Controls.Add(list); tabs.TabPages.Add(second);
        f.Controls.Add(tabs); tell(); f.Show(); if (pick != 0) tree.Pick(pick);
        return f;
    }
}
