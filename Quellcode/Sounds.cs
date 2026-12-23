using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Media;

// Alle Klaenge werden berechnet, es gibt keine Audiodateien.
// Ein Klang besteht aus Abschnitten "Welle Startfrequenz Endfrequenz Millisekunden Lautstaerke% [Flattern Hz]".
// Wellen: s = Sinus, t = Dreieck, q = Rechteck, n = Rauschen, - = Pause
static class Sounds
{
    public static int Mode = 1;      // 0 aus, 1 bei Aktionen, 2 auch zwischendurch
    public static int Volume = 1;    // 0 leise, 1 normal, 2 laut
    static readonly double[] Gain = { .10, .25, .55 };
    const int Rate = 22050;

    static readonly Dictionary<string, string> Recipes = new Dictionary<string, string>
    {
        { "cat",      "t 520 880 130 80; t 880 820 130 100; t 820 430 230 75" },
        { "dog",      "q 420 210 90 80 45; - 0 0 70 0; q 460 220 110 90 45" },
        { "fox",      "t 900 1300 70 80; t 1300 700 90 90; - 0 0 50 0; t 950 1400 70 80; t 1400 700 110 90" },
        { "raccoon",  "q 620 760 60 50 28; q 760 600 60 50 28; q 640 800 60 50 28; q 800 560 90 50 28" },
        { "redpanda", "s 1100 1500 80 80; - 0 0 30 0; s 1150 1550 80 80; - 0 0 30 0; s 1200 1700 110 90" },
        { "bunny",    "s 1300 1700 50 70; - 0 0 50 0; s 1400 1900 60 70" },
        { "panda",    "t 260 380 160 100 18; t 380 240 220 100 18" },
        { "tiger",    "q 120 190 180 70 32; q 190 85 420 85 26" },
        { "hedgehog", "n 5000 5000 45 35; - 0 0 45 0; n 6000 6000 45 40; - 0 0 45 0; s 1500 1900 60 60" },
        { "axolotl",  "s 350 900 70 90; - 0 0 40 0; s 450 1100 70 90; - 0 0 40 0; s 550 1400 80 90" },
        { "penguin",  "q 480 620 110 55 38; - 0 0 30 0; q 600 420 200 60 38" },
        { "duck",     "q 560 400 110 65 60; - 0 0 60 0; q 560 380 130 70 60" },
        { "trex",     "q 300 420 120 60 40; q 420 90 450 90 34" },
        { "rock",     "t 170 110 70 100; - 0 0 60 0; t 130 80 100 100" },
        { "frog",     "q 190 150 90 70 30; - 0 0 70 0; q 210 140 130 80 30" },
        { "koala",    "q 110 90 260 60 22; q 90 140 220 55 18" },
        { "bat",      "s 2600 3200 40 45; - 0 0 50 0; s 2800 3400 40 45; - 0 0 50 0; s 3000 3600 40 40" },
        { "fish",     "s 300 900 50 60; - 0 0 60 0; s 400 1100 50 60; - 0 0 60 0; s 500 1300 60 60" },
        { "butterfly","s 1800 2400 70 35; s 2400 2100 70 30; - 0 0 40 0; s 2000 2700 80 30" },
        { "parrot",   "q 900 1400 90 60 50; q 1400 700 160 70 45; - 0 0 50 0; q 1000 1500 90 60 50" },
        { "pig",      "q 220 180 90 70 40; q 260 160 120 80 40; - 0 0 60 0; q 240 170 110 75 40" },
        { "cow",      "q 180 200 200 70 20; q 200 150 500 80 18" },
        { "sheep",    "q 520 500 400 60 28" },
        { "mouse",    "s 3200 3600 40 40; - 0 0 40 0; s 3300 3800 40 40; - 0 0 40 0; s 3400 3900 50 40" },
        { "turtle",   "t 140 110 120 80; - 0 0 120 0; n 1500 1200 80 30" },
        { "unicorn",  "s 1047 1047 90 60; s 1319 1319 90 60; s 1568 1568 90 60; s 2093 2400 220 60 8" },
        { "owl",      "s 420 400 200 80; - 0 0 140 0; s 440 380 260 80; s 380 360 140 60" },
        { "plane",    "q 70 95 500 0 26; q 80 110 700 28 26; q 110 85 900 28 24; q 85 65 700 14 22" },
        { "ice",      "s 2100 2100 70 40; s 2600 2600 70 40; s 3100 3100 90 40; - 0 0 40 0; s 2400 3600 200 30" },
        { "door",     "t 190 150 50 80; - 0 0 90 0; t 180 140 60 80" },
        { "eat",      "n 2200 1500 60 50; - 0 0 110 0; n 2600 1600 60 50; - 0 0 110 0; n 2200 1400 60 50; - 0 0 130 0; n 2500 1500 60 50; - 0 0 110 0; n 2100 1300 70 50" },
        { "drop",     "s 1200 500 120 60; t 260 160 60 80" },
        { "boom",     "n 900 300 90 100; n 420 120 260 90; n 200 60 380 55" },
        { "shot",     "n 5000 900 50 90; n 900 300 70 45" },
        { "squeak",   "s 900 1900 80 60; s 1900 1200 90 55" },
        { "ball",     "s 260 620 90 90; s 620 480 60 50" },
        { "death",    "t 392 392 220 80; t 370 370 220 80; t 349 349 220 80; t 330 310 600 85 6" },
        { "devour",   "n 2200 1500 60 60; - 0 0 80 0; n 2600 1600 60 60; - 0 0 80 0; n 2200 1300 70 60; - 0 0 200 0; q 150 85 320 80 28" },
        { "birth",    "s 660 660 90 70; s 880 880 90 70; s 1100 1100 90 70; - 0 0 60 0; s 1300 1900 110 80" },
        { "win",      "q 523 523 80 40; q 659 659 80 40; q 784 784 80 40; q 1047 1047 190 45" },
    };

    static readonly Dictionary<string, byte[]> cache = new Dictionary<string, byte[]>();
    static SoundPlayer current;      // Referenz halten, solange abgespielt wird
    static DateTime nextAmbient = DateTime.UtcNow.AddSeconds(20);

    public static void Play(string id)
    {
        if (Mode == 0) return;
        try
        {
            string key = id + Volume; byte[] wav;
            if (!cache.TryGetValue(key, out wav)) cache[key] = wav = Render(id, Gain[Volume]);
            var p = new SoundPlayer(new MemoryStream(wav));
            p.Play();
            if (current != null) current.Dispose();
            current = p;
        }
        catch (Exception) { /* kein Audiogeraet: dann eben stumm */ }
    }

    // Zwischendurch-Laute hoechstens alle 20 Sekunden, egal wie viele Tiere da sind
    public static void Ambient(string id)
    {
        if (Mode != 2 || DateTime.UtcNow < nextAmbient) return;
        nextAmbient = DateTime.UtcNow.AddSeconds(20);
        Play(id);
    }

    public static IEnumerable<string> Ids { get { return Recipes.Keys; } }

    public static byte[] Render(string id, double gain)
    {
        var data = new List<short>();
        var noise = new Random(7); double phase = 0, held = 0, low = 0, time = 0;
        foreach (string part in Recipes[id].Split(';'))
        {
            var f = part.Trim().Split(' '); char wave = f[0][0];
            double a = Num(f[1]), b = Num(f[2]), vol = Num(f[4]) / 100, flutter = f.Length > 5 ? Num(f[5]) : 0;
            int n = (int)(Num(f[3]) / 1000 * Rate);
            for (int i = 0; i < n; i++)
            {
                double k = (double)i / n;
                phase += (a + (b - a) * k) / Rate; time += 1.0 / Rate;
                if (phase >= 1) { phase -= Math.Floor(phase); held = noise.NextDouble() * 2 - 1; }
                double v = wave == 's' ? Math.Sin(phase * 2 * Math.PI)
                         : wave == 't' ? 1 - 4 * Math.Abs(phase - .5)
                         : wave == 'q' ? (phase < .5 ? .6 : -.6)
                         : wave == 'n' ? held : 0;
                if (flutter > 0) v *= .7 + .3 * Math.Sin(time * flutter * 2 * Math.PI);
                double edge = Math.Min(1, Math.Min(i, n - i) / (Rate * .006));     // kein Knacken an den Raendern
                low += (v * vol * edge - low) * .55;                               // Hoehen etwas abrunden
                data.Add((short)(low * gain * 32000));
            }
        }
        for (int i = 0; i < Rate / 20; i++) { low *= .9; data.Add((short)(low * gain * 32000)); }

        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            int bytes = data.Count * 2;
            w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray());
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(bytes);
            foreach (short s in data) w.Write(s);
            w.Flush();
            return ms.ToArray();
        }
    }

    static double Num(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
}
