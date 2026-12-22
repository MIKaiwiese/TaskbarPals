using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; public Rectangle ToRect() { return Rectangle.FromLTRB(L, T, R, B); } }
    [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string n);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern IntPtr BeginDeferWindowPos(int n);
    [DllImport("user32.dll")] static extern IntPtr DeferWindowPos(IntPtr d, IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool EndDeferWindowPos(IntPtr d);

    // Viele Fenster in einem Rutsch ganz nach oben, einzeln dauert das bei vielen Tieren zu lange. Das letzte liegt danach oben.
    public static void RaiseAll(List<IntPtr> list)
    {
        if (list.Count == 0) return;
        var d = noBatch ? IntPtr.Zero : BeginDeferWindowPos(list.Count); var after = new IntPtr(-1);
        for (int i = list.Count - 1; i >= 0 && d != IntPtr.Zero; i--) { d = DeferWindowPos(d, list[i], after, 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200); after = list[i]; }
        if (d != IntPtr.Zero) EndDeferWindowPos(d);
        else { noBatch = true; foreach (var h in list) SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200); }
    }
    static bool noBatch;                       // Buendeln ging schief, ab dann einzeln
    // Viele Fenster in einem Rutsch verschieben. Nur Flags aus der Doku zu DeferWindowPos: lehnt Windows ab, bleibt jedes Mal
    // ein Handle liegen, und bei 10000 davon stuerzt das Programm ab (so in 1.3.0 mit 0x400).
    public static readonly List<KeyValuePair<IntPtr, Point>> Moves = new List<KeyValuePair<IntPtr, Point>>();
    public static void FlushMoves()
    {
        if (Moves.Count == 0) return;
        var d = noBatch ? IntPtr.Zero : BeginDeferWindowPos(Moves.Count);
        foreach (var m in Moves) if (d != IntPtr.Zero) d = DeferWindowPos(d, m.Key, IntPtr.Zero, m.Value.X, m.Value.Y, 0, 0, 0x1 | 0x4 | 0x10 | 0x200);
        if (d != IntPtr.Zero) EndDeferWindowPos(d);
        else { noBatch = true; foreach (var m in Moves) SetWindowPos(m.Key, IntPtr.Zero, m.Value.X, m.Value.Y, 0, 0, 0x1 | 0x4 | 0x10 | 0x200); }
        Moves.Clear();
    }
    // Liegt eines dieser Fenster unter dem Fenster top?
    public static bool AnyBelow(IntPtr top, HashSet<IntPtr> set)
    {
        int n = 0;
        for (var h = GetWindow(top, 2); h != IntPtr.Zero && n < 5000; h = GetWindow(h, 2), n++) if (set.Contains(h)) return true;
        return false;
    }
    // Liegt eines unserer sichtbaren Fenster gerade hinter der Taskleiste? Wird jeden Takt gefragt, sieht deshalb nur die
    // wenigen Fenster an, die wie wir immer im Vordergrund sind.
    public static bool Covered()
    {
        int n = 0;
        for (var h = GetWindow(FindWindow("Shell_TrayWnd", null), 2); h != IntPtr.Zero && n < 500; h = GetWindow(h, 2), n++)
        {
            if (Overlay.All.Contains(h)) { if (IsWindowVisible(h)) return true; }
            else if ((GetWindowLong(h, -20) & 0x8) == 0) return false;
        }
        return false;
    }
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref Size size, IntPtr src, ref PT srcPos, int key, ref BLEND b, int flags);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);

    public static void Blit(IntPtr hwnd, Bitmap bmp, int x, int y)
    {
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            hb = bmp.GetHbitmap(Color.FromArgb(0));
            old = SelectObject(mem, hb);
            var pos = new PT(x, y); var zero = new PT(0, 0); var size = bmp.Size;
            var bl = new BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
            UpdateLayeredWindow(hwnd, screen, ref pos, ref size, mem, ref zero, 0, ref bl, 2);
        }
        finally
        {
            if (hb != IntPtr.Zero) { SelectObject(mem, old); DeleteObject(hb); }
            DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
        }
    }
}

// Rahmenloses, transparentes Fenster ohne Taskleisten-Knopf. Transparente Pixel lassen Klicks durch.
class Overlay : Form
{
    static readonly IntPtr TopMostHandle = new IntPtr(-1);
    string lastKey; Point lastPos; bool through, shown;
    public static readonly HashSet<IntPtr> All = new HashSet<IntPtr>();
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); All.Add(Handle); }
    protected override void OnHandleDestroyed(EventArgs e) { All.Remove(Handle); base.OnHandleDestroyed(e); }

    public Overlay()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; Text = "TaskbarPals";
    }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8;   // LAYERED, TOOLWINDOW, NOACTIVATE, TOPMOST
            return cp;
        }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }   // WM_MOUSEACTIVATE: nie den Fokus klauen
        if (m.Msg == 0x2E0) return;                            // WM_DPICHANGED: Groesse bestimmen wir selbst
        base.WndProc(ref m);
    }

    // keep: das Bild gehoert dem Aufrufer und wird nicht freigegeben. later: Verschieben erst mit Native.FlushMoves
    public void Draw(string key, Func<Bitmap> make, int x, int y, bool keep = false, bool later = false)
    {
        if (key != lastKey) { var b = make(); Native.Blit(Handle, b, x, y); if (!keep) b.Dispose(); lastKey = key; }
        else if (later && (lastPos.X != x || lastPos.Y != y)) Native.Moves.Add(new KeyValuePair<IntPtr, Point>(Handle, new Point(x, y)));
        else if (lastPos.X != x || lastPos.Y != y) Native.SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, 0x1 | 0x4 | 0x10);
        lastPos = new Point(x, y);
    }
    public void SetShown(bool on)
    {
        if (on == shown) return;
        shown = on;
        Native.SetWindowPos(Handle, TopMostHandle, 0, 0, 0, 0, (uint)(0x1 | 0x2 | 0x10 | (on ? 0x40 : 0x80)));
    }
    public bool Showing { get { return shown; } }
    public void Raise() { if (shown) Native.SetWindowPos(Handle, TopMostHandle, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }
    public void RaiseBelow(IntPtr other) { if (shown) Native.SetWindowPos(Handle, other == IntPtr.Zero ? TopMostHandle : other, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }
    public void ClickThrough(bool on)
    {
        if (on == through) return;
        through = on;
        int ex = Native.GetWindowLong(Handle, -20);
        Native.SetWindowLong(Handle, -20, on ? ex | 0x20 : ex & ~0x20);
    }
}

// Ohne TOOLWINDOW bekommt das Menue beim Oeffnen ein eigenes Symbol in der Taskleiste, und alles daneben verrutscht
class PetMenu : ContextMenuStrip
{
    protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle = (cp.ExStyle | 0x80) & ~0x40000; return cp; } }
}

static class Taskbar
{
    public static Rectangle Bounds, Walk, Free, Gap;   // ganze Leiste / erlaubter Laufbereich / freie Flaeche ohne und mit Platz fuer unsere Knoepfe
    static volatile Rectangle[] buttons = new Rectangle[0];   // Start, App-Symbole, Wetter, Uhr ...

    // Die klassischen Fenster-Rechtecke stimmen unter Windows 11 nicht, deshalb UI-Automation (eigener Thread, da langsam).
    public static void WatchButtons()
    {
        var t = new Thread(() =>
        {
            var cond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            while (true)
            {
                try
                {
                    IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
                    if (tray != IntPtr.Zero)
                    {
                        var list = new List<Rectangle>();
                        var req = new CacheRequest(); req.Add(AutomationElement.BoundingRectangleProperty); req.AutomationElementMode = AutomationElementMode.None;
                        var root = AutomationElement.FromHandle(tray);      // vor Activate(), sonst ohne Handle
                        using (req.Activate())
                            foreach (AutomationElement e in root.FindAll(TreeScope.Descendants, cond))
                            {
                                var r = e.Cached.BoundingRectangle;
                                if (!r.IsEmpty && r.Width > 0 && r.Width < Bounds.Width / 2) list.Add(new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height));
                            }
                        // Solange das Kontextmenue der Leiste offen ist, meldet Windows gar keine Knoepfe: dann gilt der letzte Stand,
                        // sonst hielten wir die ganze Leiste fuer frei und legten uns ueber Start und App-Symbole
                        if (list.Count == 0 && buttons.Length > 1) { Thread.Sleep(500); continue; }
                        Native.RECT n;
                        IntPtr note = Native.FindWindowEx(tray, IntPtr.Zero, "TrayNotifyWnd", null);
                        if (note != IntPtr.Zero && Native.GetWindowRect(note, out n) && n.R > n.L) list.Add(n.ToRect());
                        list.Sort((x, y) => x.Left.CompareTo(y.Left));
                        buttons = list.ToArray();
                    }
                }
                catch (Exception) { /* Explorer startet gerade neu: gleich noch einmal */ }
                Thread.Sleep(2500);
            }
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.MTA); t.Start();
    }

    // false = Leiste gerade nicht sichtbar, dann verschwinden auch die Tiere
    public static bool Update(bool onlyFree, int side = 0, int reserve = 0)
    {
        IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
        Native.RECT r;
        if (tray == IntPtr.Zero || !Native.IsWindowVisible(tray) || !Native.GetWindowRect(tray, out r)) return false;
        Bounds = Walk = r.ToRect();
        var list = buttons; var gap = Rectangle.Empty;
        if (list.Length > 0)
        {
            int at = Bounds.Left, best = 200;           // groesste Luecke suchen
            foreach (var b in list)
            {
                if (b.Left - at > best) { best = b.Left - at; gap = Rectangle.FromLTRB(at, Bounds.Top, b.Left, Bounds.Bottom); }
                at = Math.Max(at, b.Right);
            }
            if (Bounds.Right - at > best) gap = Rectangle.FromLTRB(at, Bounds.Top, Bounds.Right, Bounds.Bottom);
        }
        Gap = gap;
        if (!gap.IsEmpty) { gap.Width -= reserve; if (side == 0) gap.X += reserve; }
        Free = gap;
        if (onlyFree && !gap.IsEmpty) Walk = gap;
        var screen = Screen.FromRectangle(Bounds).Bounds;
        if (Rectangle.Intersect(screen, Bounds).Height < Bounds.Height / 2) return false;   // automatisch ausgeblendet
        return !Fullscreen(screen);
    }

    // Ueber App-Symbolen und Uhr sollen Klicks immer bei Windows ankommen.
    public static bool OverButtons(double l, double r)
    {
        foreach (var b in buttons) if (b.Left < r && b.Right > l) return true;
        return false;
    }

    static bool Fullscreen(Rectangle screen)
    {
        IntPtr f = Native.GetForegroundWindow();
        Native.RECT r;
        if (f == IntPtr.Zero || !Native.GetWindowRect(f, out r) || !r.ToRect().Contains(screen)) return false;
        if ((Native.GetWindowLong(f, -16) & 0xC00000) == 0xC00000) return false;             // normales Fenster mit Titelleiste
        var sb = new StringBuilder(128); Native.GetClassName(f, sb, 128);
        string c = sb.ToString();
        return !(c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c.StartsWith("Windows.UI.") ||
                 c.StartsWith("XamlExplorerHost") || c.StartsWith("ForegroundStaging") || c.StartsWith("MultitaskingView"));
    }
}
