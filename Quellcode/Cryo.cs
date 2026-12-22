using System;

// Kryoschlaf: solange er laeuft, steht fuer alle Tiere die Zeit still (kein Hunger, kein Altern, kein Abenteuer).
// Automatisch jedes Wochenende bis Montag 6 Uhr oder von Hand, zum Beispiel fuer den Urlaub.
static class Cryo
{
    public static bool Auto = true, Manual;
    public static int Start = 2;               // Index in Starts
    public static DateTime SkipUntil = DateTime.MinValue;      // vorzeitig geweckt: dieses Wochenende nicht noch einmal einfrieren
    public static readonly string[] Starts = { "Freitag 12 Uhr", "Freitag 15 Uhr", "Freitag 17 Uhr", "Freitag 20 Uhr", "Samstag 0 Uhr" };
    static readonly int[] Before = { 12, 9, 7, 4, 0 };         // Stunden vor Samstag 0 Uhr
    public static bool On;                     // Zustand in diesem Takt

    // Das Wochenende, in dem t liegt, sonst das naechste danach
    static void Weekend(DateTime t, out DateTime from, out DateTime to)
    {
        var monday = t.Date.AddDays(-(((int)t.DayOfWeek + 6) % 7)); to = monday.AddHours(6);
        if (t >= to) { monday = monday.AddDays(7); to = monday.AddHours(6); }
        from = monday.AddDays(-2).AddHours(-Before[Start]);
    }

    public static bool Active(DateTime t)
    {
        if (Manual) return true;
        if (!Auto || t < SkipUntil) return false;
        DateTime from, to; Weekend(t, out from, out to);
        return t >= from;
    }

    // Wie viel Zeit zwischen a und b (Ortszeit) im Kryoschlaf lag
    public static TimeSpan Frozen(DateTime a, DateTime b)
    {
        var sum = TimeSpan.Zero;
        if (b <= a) return sum;
        if (Manual) return b - a;
        if (!Auto) return sum;
        if (a < SkipUntil) a = SkipUntil;
        while (a < b)
        {
            DateTime from, to; Weekend(a, out from, out to);
            var f = from > a ? from : a; var e = to < b ? to : b;
            if (e > f) sum += e - f;
            a = to;
        }
        return sum;
    }

    public static void Wake(DateTime now)
    {
        Manual = false;
        if (!Active(now)) return;
        DateTime from, to; Weekend(now, out from, out to); SkipUntil = to;
    }
    public static string Until { get { return Manual ? "bis du sie weckst" : "bis Montag 6 Uhr"; } }
}
