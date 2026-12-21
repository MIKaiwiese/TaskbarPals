using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

// Kachel mit Titel und Unterzeile, gezeichnet statt Windows-Knopf, damit sie zum Pixel-Look passt
class Tile : Control
{
    public string Title = "", Sub = ""; public Color Tone = Color.SlateGray; public bool Picked; public Image Pic; bool hover;
    public Font Big, Small;

    public Tile()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

    static Color Mix(Color a, Color b, double f) { return Color.FromArgb((int)(a.R + (b.R - a.R) * f), (int)(a.G + (b.G - a.G) * f), (int)(a.B + (b.B - a.B) * f)); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent.BackColor);
        var fill = !Enabled ? Color.FromArgb(58, 52, 66) : hover ? Mix(Tone, Color.White, .18) : Tone;
        int r = Math.Max(4, Height / 6);
        var box = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var path = Round(box, r))
        {
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            using (var shade = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillRectangle(shade, 1, Height - 4, Width - 3, 2);
            if (Picked) using (var p = new Pen(Color.White, 2)) g.DrawPath(p, path);
        }
        int x = 8 * DeviceDpi / 96;
        if (Pic != null) { g.InterpolationMode = InterpolationMode.NearestNeighbor; int ps = Height - 8; g.DrawImage(Pic, x - 2, 4, ps, ps); x += ps + 2; }
        var fore = Enabled ? Color.White : Color.FromArgb(150, 144, 158);
        float ty = string.IsNullOrEmpty(Sub) ? (Height - Big.Height) / 2f : Height / 2f - Big.Height + 2 * DeviceDpi / 96f;
        TextRenderer.DrawText(g, Title, Big, new Point(x, (int)ty), fore, TextFormatFlags.NoPrefix);
        if (!string.IsNullOrEmpty(Sub))
            TextRenderer.DrawText(g, Sub, Small, new Rectangle(x, (int)ty + Big.Height, Width - x - 4, Small.Height + 2), Color.FromArgb(Enabled ? 225 : 140, fore), TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }

    public static GraphicsPath Round(Rectangle b, int r)
    {
        var p = new GraphicsPath(); int d = r * 2;
        p.AddArc(b.X, b.Y, d, d, 180, 90); p.AddArc(b.Right - d, b.Y, d, d, 270, 90);
        p.AddArc(b.Right - d, b.Bottom - d, d, d, 0, 90); p.AddArc(b.X, b.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
}

// Auswahl der Attacke, wenn ein Tier im Rundenkampf am Zug ist. Erscheint ueber der Taskleiste neben der Gruppe.
class BattlePanel : Form
{
    static BattlePanel win;
    Adventure adv; int turn = -1; Foe target;
    Font big, small, head;

    BattlePanel()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true;
        BackColor = Color.FromArgb(34, 28, 44); AutoScaleMode = AutoScaleMode.None; KeyPreview = true; Text = "TaskbarPals – Kampf";
        KeyDown += (s, e) =>
        {
            if (adv == null) return;
            if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D5) { Pick(e.KeyCode - Keys.D1); e.Handled = true; }
            else if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad5) { Pick(e.KeyCode - Keys.NumPad1); e.Handled = true; }
        };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x8; return cp; } }   // TOOLWINDOW, TOPMOST
    protected override void OnPaint(PaintEventArgs e)
    {
        using (var p = new Pen(Color.FromArgb(120, 100, 150), 2)) e.Graphics.DrawRectangle(p, 1, 1, Width - 2, Height - 2);
    }

    // Jeden Takt aufgerufen. heroX: Bildschirmposition des ersten Tiers der Gruppe
    public static void Update(Adventure a, bool show, int heroX)
    {
        if (a == null || !a.Paused || !show) { if (win != null && win.Visible) win.Hide(); return; }
        if (win == null || win.IsDisposed) win = new BattlePanel();
        if (win.adv != a || win.turn != a.Turn) { win.adv = a; win.turn = a.Turn; win.target = null; win.Build(); }
        var work = Screen.FromRectangle(Taskbar.Bounds).Bounds;
        int x = Math.Max(work.Left + 4, Math.Min(work.Right - win.Width - 4, heroX - win.Width / 3));
        int y = Taskbar.Bounds.Top > work.Top + work.Height / 2 ? Taskbar.Bounds.Top - win.Height - 6 : Taskbar.Bounds.Bottom + 6;
        if (win.Left != x || win.Top != y) win.Location = new Point(x, y);
        if (!win.Visible) win.Show();
    }
    public static void HidePanel() { if (win != null && win.Visible) win.Hide(); }

    int K(int v) { return v * DeviceDpi / 96; }

    void Fonts()
    {
        if (big != null && big.Size == K(14)) return;
        foreach (var f in new[] { big, small, head }) if (f != null) f.Dispose();
        big = new Font("Segoe UI Semibold", K(14), GraphicsUnit.Pixel);
        small = new Font("Segoe UI", K(12), GraphicsUnit.Pixel);
        head = new Font("Segoe UI", K(17), FontStyle.Bold, GraphicsUnit.Pixel);
    }

    Tile Add(int x, int y, int w, int h, string title, string sub, Color tone, Action click, bool on = true)
    {
        var t = new Tile { Title = title, Sub = sub, Tone = tone, Big = big, Small = small, Enabled = on };
        t.SetBounds(x, y, w, h);
        if (click != null) t.Click += (s, e) => click();
        Controls.Add(t); return t;
    }

    void Label(int x, int y, string text, Font f, Color c)
    {
        var l = new Label { Text = text, Font = f, ForeColor = c, AutoSize = true, BackColor = Color.Transparent, UseMnemonic = false };
        l.Location = new Point(x, y); Controls.Add(l);
    }

    void Build()
    {
        SuspendLayout();
        foreach (Control c in Controls.Cast<Control>().ToList()) c.Dispose();
        Controls.Clear(); Fonts();
        var p = adv.Waiting; var moves = MoveDef.Of(p.Kind);
        int pad = K(12), w = K(470), y = pad, inner = w - 2 * pad;

        // Kopf: wer ist dran, wie geht es ihm
        var face = new PictureBox { Image = App.Portrait(p.Look, p.Gear), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(52, 44, 66) };
        face.SetBounds(pad, y, K(44), K(44)); Controls.Add(face);
        Label(pad + K(52), y - K(2), p.Name + " ist am Zug", head, Color.White);
        var st = new List<string> { "Stufe " + p.Level, "Leben " + (int)Math.Ceiling(p.Hp) + " / " + (int)Adventure.MaxHp(p) };
        if (p.St.Buff > 0) st.Add("Angriff +" + p.St.Buff + " %");
        if (p.St.Guard > 0) st.Add("Schutz " + p.St.Guard + " %");
        if (p.St.Weak > 0) st.Add("geschwächt");
        if (p.St.PoisonT > 0) st.Add("vergiftet");
        Label(pad + K(53), y + K(22), string.Join("  ·  ", st), small, Color.FromArgb(200, 190, 215));
        y += K(54);

        // Ziel, nur wenn es eine Wahl gibt
        var foes = adv.Targets;
        if (target == null || !foes.Contains(target)) target = foes.OrderBy(f => f.Hp).FirstOrDefault();
        if (foes.Count > 1)
        {
            Label(pad, y, "Ziel", small, Color.FromArgb(200, 190, 215)); y += K(18);
            int n = foes.Count, tw = (inner - (n - 1) * K(6)) / n;
            for (int i = 0; i < n; i++)
            {
                var f = foes[i];
                var t = Add(pad + i * (tw + K(6)), y, tw, K(40), f.Name.Replace("Räuber-", ""), "Leben " + (int)Math.Ceiling(f.Hp) + " / " + (int)f.Max + " · St. " + f.Level,
                    Color.FromArgb(78, 60, 70), null);
                t.Picked = f == target; t.Pic = App.Portrait(f.Look, f.Gear);
                t.Click += (s, e) => { target = f; foreach (var x in Controls.OfType<Tile>()) if (x.Tag is Foe) { x.Picked = x.Tag == target; x.Invalidate(); } };
                t.Tag = f;
            }
            y += K(48);
        }

        // Attacken: gelernte, abkuehlende und noch gesperrte
        int mw = (inner - K(8)) / 2, mh = K(50);
        for (int i = 0; i < moves.Length; i++)
        {
            var m = moves[i]; int idx = i; bool known = m.Level <= p.Level, ready = known && p.St.Cool[i] == 0;
            var arms = m.Arms;
            string sub = !known ? "lernt " + p.Name + " mit Stufe " + m.Level : !ready ? "wieder bereit in " + p.St.Cool[i] + (p.St.Cool[i] == 1 ? " Zug" : " Zügen") : m.Info;
            var t = Add(pad + (i % 2) * (mw + K(8)), y + (i / 2) * (mh + K(6)), mw, mh, (known ? (i + 1) + "  " : "") + (known ? m.Name : "???"), sub, m.Tone, () => Pick(idx), ready);
            if (known && arms != null) { t.Pic = arms.Icon(); t.Sub = arms.Title + " · " + sub; }
            if (i == moves.Length - 1 && moves.Length % 2 == 1) t.Width = inner;
        }
        y += (moves.Length + 1) / 2 * (mh + K(6)) + K(4);

        // Sonstiges
        int bw = (inner - 2 * K(6)) / 3, bh = K(40); var food = Adventure.SnackFood;
        Add(pad, y, bw, bh, "Snack" + (food != null ? " (" + Adventure.Snacks + ")" : ""), food != null ? food.Title + ", +" + food.Heal + " % Leben" : "kein Essen dabei",
            Color.FromArgb(60, 120, 80), () => { adv.EatNow(); HidePanel(); }, food != null && p.Hp < Adventure.MaxHp(p));
        Add(pad + bw + K(6), y, bw, bh, "Fliehen", adv.CanFlee ? "gelingt meistens" : "nicht vor dem Boss", Color.FromArgb(90, 90, 110), () => { adv.Flee(); HidePanel(); }, adv.CanFlee);
        Add(pad + 2 * (bw + K(6)), y, bw, bh, "Automatisch", "Rest des Kampfs", Color.FromArgb(60, 100, 160), () => { adv.AutoThis = true; HidePanel(); });
        y += bh + pad;

        ClientSize = new Size(w, y);
        ResumeLayout();
        Invalidate();
    }

#if SHEET
    public static Bitmap Preview(Adventure a)
    {
        var f = new BattlePanel { adv = a, turn = a.Turn, Location = new Point(-5000, -5000) }; f.Build(); f.Show(); Application.DoEvents();
        var b = new Bitmap(f.Width, f.Height); f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); f.Close(); return b;
    }
#endif

    void Pick(int move)
    {
        var p = adv.Waiting; if (p == null) return;
        var m = MoveDef.Of(p.Kind);
        if (move >= m.Length || m[move].Level > p.Level || p.St.Cool[move] > 0) return;
        adv.Choose(move, target); HidePanel();
    }
}
