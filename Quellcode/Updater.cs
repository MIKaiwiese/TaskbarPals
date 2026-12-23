using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

// Updates von GitHub. Eine neue Version ist ein Release mit Tag wie "v1.2.0" und dem Anhang "TaskbarPals.exe".
// Die laufende exe laesst sich nicht ueberschreiben, wohl aber umbenennen: alte zur Seite, neue an ihren Platz, neu starten.
static class Updater
{
    public static string Repo = "MIKaiwiese/TaskbarPals";   // "besitzer/projekt", im Menue aenderbar
    public static Version Latest;                        // neueste Version auf GitHub, null = unbekannt
    public static string Problem;                        // letzte Fehlermeldung fuer das Menue
    public static bool Busy;
    static string download;

#if SHEET
    public static Version Pretend; public static string Source { get { return download; } set { download = value; } }      // Tests: sich als alte Version ausgeben, andere Quelle
    public static Version Current { get { return Pretend ?? typeof(Updater).Assembly.GetName().Version; } }
#else
    public static Version Current { get { return typeof(Updater).Assembly.GetName().Version; } }
#endif
    public static string Show(Version v) { return v.Major + "." + v.Minor + "." + Math.Max(0, v.Build); }
    public static bool Ready { get { return Latest != null && download != null && Latest > Current; } }

    // Nimmt auch einen kompletten Link wie https://github.com/besitzer/projekt
    public static string Clean(string text)
    {
        if (text == null) return null;
        var m = Regex.Match(text.Trim(), @"(?:github\.com/)?([\w.-]+)/([\w.-]+?)(?:\.git)?/?$", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value + "/" + m.Groups[2].Value : null;
    }

    static WebClient Client()
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var w = new WebClient { Encoding = Encoding.UTF8 };
        w.Headers[HttpRequestHeader.UserAgent] = "TaskbarPals-Updater";
        return w;
    }

    // Fragt im Hintergrund nach dem neuesten Release. done laeuft danach im UI-Thread.
    public static void Check(Action done)
    {
        Cleanup();
        if (Busy) return;
        if (Clean(Repo) == null) { Problem = "Kein GitHub-Repository eingestellt"; done(); return; }
        Busy = true; Problem = null; string repo = Clean(Repo);
        Version found = null; string url = null, error = null;
        Task.Run(() =>
        {
            try
            {
                string json;
                using (var w = Client()) { w.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json"; json = w.DownloadString("https://api.github.com/repos/" + repo + "/releases/latest"); }
                var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"[vV]?([0-9]+(?:\\.[0-9]+){1,3})");
                var asset = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*/TaskbarPals\\.exe)\"", RegexOptions.IgnoreCase);
                if (!tag.Success) error = "Release ohne Versionsnummer (Tag z. B. v1.2.0)";
                else if (!asset.Success) error = "Im Release fehlt der Anhang TaskbarPals.exe";
                else { found = new Version(tag.Groups[1].Value); url = asset.Groups[1].Value; }
            }
            catch (WebException e)
            {
                var r = e.Response as HttpWebResponse;
                error = r == null ? "Keine Verbindung zu GitHub"
                      : r.StatusCode == HttpStatusCode.NotFound ? "Kein Release gefunden (oder Repository privat)"
                      : r.StatusCode == HttpStatusCode.Forbidden || (int)r.StatusCode == 429 ? "GitHub lässt gerade keine Anfrage zu – später nochmal versuchen"
                      : "GitHub antwortet mit Fehler " + (int)r.StatusCode;
            }
            catch (Exception e) { error = e.Message; }
            // Bei einem Fehler, zum Beispiel offline, ein schon gefundenes Update behalten
        }).ContinueWith(t => { Busy = false; if (error == null) { Latest = found; download = url; } Problem = error; done(); }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    // Laedt die neue exe, tauscht sie gegen die laufende und startet sie. quit beendet danach diese Instanz.
    public static void Install(Action<string> fail, Action quit)
    {
        if (!Ready || Busy) return;
        Busy = true;
        string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".old", url = download, error = null;
        Task.Run(() =>
        {
            try
            {
                using (var w = Client()) w.DownloadFile(url, fresh);
                var head = new byte[2];
                using (var f = File.OpenRead(fresh)) if (f.Length < 50000 || f.Read(head, 0, 2) < 2 || head[0] != 'M' || head[1] != 'Z') error = "Die heruntergeladene Datei ist kein Programm";
            }
            catch (Exception e) { error = "Download fehlgeschlagen: " + e.Message; }
        }).ContinueWith(t =>
        {
            Busy = false;
            if (error != null) { TryDelete(fresh); fail(error); return; }
            try
            {
                TryDelete(old);
                File.Move(exe, old);
                File.Move(fresh, exe);
                Process.Start(exe, "--updated");
                quit();
            }
            catch (Exception e)
            {
                if (!File.Exists(exe) && File.Exists(old)) File.Move(old, exe);     // alles zurueck wie vorher
                TryDelete(fresh);
                fail("Update konnte nicht installiert werden: " + e.Message);
            }
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    // Die alte Version raeumt sich weg, sobald sie nicht mehr laeuft
    public static void Cleanup() { TryDelete(Application.ExecutablePath + ".old"); }
    static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { } }
}
