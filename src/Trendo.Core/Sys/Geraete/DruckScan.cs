using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Geraete;

/// <summary>Ein Druckauftrag in der Warteschlange.</summary>
public sealed class DsAuftrag
{
    public int Id { get; set; }
    public string Dokument { get; set; } = "";
    /// <summary>Zustand als Text von Windows („Printing“, „Error“ …) – übersetzt über <see cref="DruckScan.AuftragZustand"/>.</summary>
    public string Zustand { get; set; } = "";
    /// <summary>Statusbits von Windows (JOB_STATUS_*: 1 Pause, 2 Fehler, 4 wird gelöscht, 8 wird gespoolt, 16 druckt, 32 offline, 64 Papier fehlt, 1024 Eingriff nötig).</summary>
    public int Bits { get; set; }
    public int Seiten { get; set; }
    public long Bytes { get; set; }
    /// <summary>Eingereicht (ISO mit Zeitzone).</summary>
    public string Zeit { get; set; } = "";
}

public sealed class DsDrucker
{
    public string Name { get; set; } = "";
    public string Treiber { get; set; } = "";
    public string Anschluss { get; set; } = "";
    public bool Standard { get; set; }
    public bool Offline { get; set; }
    /// <summary>Win32_Printer.PrinterStatus (1 sonstiges, 2 unbekannt, 3 bereit, 4 druckt, 5 wärmt auf, 6 angehalten, 7 offline).</summary>
    public int Status { get; set; }
    /// <summary>Win32_Printer.DetectedErrorState (3 wenig Papier, 4 kein Papier, 5 wenig Toner, 6 kein Toner, 7 Klappe offen, 8 Papierstau, 9 offline, 10 Wartung, 11 Ablage voll).</summary>
    public int Fehler { get; set; }
    public bool Netzwerk { get; set; }
    public bool Freigegeben { get; set; }
    public List<DsAuftrag> Auftraege { get; set; } = [];
    /// <summary>Eigene Notiz der Person (Standort, Patronen …).</summary>
    public string Notiz { get; set; } = "";
}

public sealed class DsScanner
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

/// <summary>Gescannte oder hinzugefügte Seite (Datei im Ordner „Scans“, nur der Dateiname steht im Dokument).</summary>
public sealed class DsSeite
{
    public string Datei { get; set; } = "";
    public string Modus { get; set; } = "dokument";
    public string Quelle { get; set; } = "";
    public string Zeit { get; set; } = "";
}

/// <summary>Einschätzung zu einem Drucker (von Trendos Prüfung oder der KI nach „Ja, behalten“).</summary>
public sealed class DsDiagnose
{
    public string Drucker { get; set; } = "";
    public string Ursache { get; set; } = "";
    public string Hinweis { get; set; } = "";
    public string Quelle { get; set; } = "";
    public string Zeit { get; set; } = "";
}

public sealed class DsBuch
{
    public List<DsDrucker> Drucker { get; set; } = [];
    public List<DsScanner> Scanner { get; set; } = [];
    public List<DsSeite> Seiten { get; set; } = [];
    public List<DsDiagnose> Diagnosen { get; set; } = [];
    public string Stand { get; set; } = "";
    /// <summary>Verwaltet Windows den Standarddrucker selbst (zuletzt benutzter)? Dann kann Windows eine Wahl wieder ändern.</summary>
    public bool WindowsVerwaltetStandard { get; set; }
    /// <summary>Für den Rückweg: welcher Drucker vor der letzten Änderung Standard war.</summary>
    public string StandardVorher { get; set; } = "";
    /// <summary>Scan-Einstellungen.</summary>
    public int Dpi { get; set; } = 300;
    public string Farbe { get; set; } = "farbe";
    public string Titel { get; set; } = "Scan";
    public List<GeraeteEintrag> Protokoll { get; set; } = [];
}

public sealed record DsLesung(IReadOnlyList<DsDrucker> Drucker, IReadOnlyList<DsScanner> Scanner, bool WindowsVerwaltetStandard, IReadOnlyList<string> Hinweise);

/// <summary>Ein Befund der Fehlersuche mit Windows-Weg.</summary>
public sealed record DsBefund(string Drucker, string Text, string NaechsterSchritt, string? WindowsWeg = null, bool BrauchtVerwalter = false, int? AuftragId = null);

/// <summary>Systemschicht Drucker &amp; Scanner. Lesen ist frei; alles andere erst nach Plan und Ja der Person.</summary>
public interface IDruckSystem
{
    Task<DsLesung> LesenAsync(CancellationToken ct = default);
    Task<SysErgebnis> StandardSetzenAsync(string drucker, CancellationToken ct = default);
    Task<SysErgebnis> TestseiteAsync(string drucker, CancellationToken ct = default);
    Task<SysErgebnis> AuftragAbbrechenAsync(string drucker, int auftrag, CancellationToken ct = default);
    /// <summary>Eine Seite über WIA scannen und als PNG nach <paramref name="zielPng"/> schreiben.</summary>
    Task<SysErgebnis> ScannenAsync(string scannerId, int dpi, string farbe, string zielPng, CancellationToken ct = default);
}

/// <summary>STUDIO-PRINTSCAN-01 „Drucker &amp; Scanner“: Drucker und Warteschlangen, Standarddrucker und Testseite nach Ja, Aufträge abbrechen nach Ja,
/// Scannen über WIA nach Klick und Ja, Seiten aufbereiten mit dem vorhandenen <see cref="Office.DocScan"/> zur mehrseitigen PDF, Fehlersuche („Warteschlange hängt“,
/// offline, Papier, Toner). Vorbild der Bedienung (Clean-Room): Windows-Einstellungen „Drucker &amp; Scanner“, Scannen wie VueScan/NAPS2 (GPL – nur angesehen).</summary>
public static class DruckScan
{
    /// <summary>Ursachen, aus denen Trendos Prüfung und die KI wählen.</summary>
    public static readonly string[] Ursachen = ["Warteschlange hängt", "Drucker offline", "Papier fehlt oder Stau", "Toner oder Tinte leer", "Klappe offen", "Treiber oder Anschluss", "Kein Standarddrucker", "Keine Störung erkennbar"];
    public static readonly int[] DpiWerte = [150, 200, 300, 600];
    public static readonly (string Id, string Name)[] Farben = [("farbe", "Farbe"), ("grau", "Graustufen"), ("sw", "Schwarzweiß (Text)")];

    public static JsonObject Neu() => GeraeteJson.To(new DsBuch());
    public static DsBuch Lesen(JsonObject d) => GeraeteJson.From<DsBuch>(d);
    public static JsonObject Json(DsBuch b) => GeraeteJson.To(b);

    /// <summary>Druckernamen dürfen alles außer Steuerzeichen enthalten (Windows erlaubt Leerzeichen, Klammern, Komma, Backslash bei Netzdruckern).</summary>
    public static bool GueltigerName(string n) => n.Length is > 0 and <= 260 && !n.Any(char.IsControl);
    public static bool GueltigeScannerId(string id) => id.Length is > 3 and <= 200 && Regex.IsMatch(id, @"^[A-Za-z0-9{}\\\-_.#&]+\z");

    public static string StatusText(DsDrucker d) => d.Offline ? "offline gestellt" : d.Status switch { 3 => "bereit", 4 => "druckt", 5 => "wärmt auf", 6 => "angehalten", 7 => "offline", _ => d.Fehler == 9 ? "offline" : "unbekannt" };
    public static string FehlerText(int f) => f switch { 3 => "wenig Papier", 4 => "kein Papier", 5 => "wenig Toner/Tinte", 6 => "Toner/Tinte leer", 7 => "Klappe offen", 8 => "Papierstau", 9 => "offline", 10 => "Wartung nötig", 11 => "Ablage voll", _ => "" };
    public static string AuftragZustand(DsAuftrag a)
    {
        var t = new List<string>();
        if ((a.Bits & 2) != 0) t.Add("Fehler"); if ((a.Bits & 1) != 0) t.Add("angehalten"); if ((a.Bits & 32) != 0) t.Add("Drucker offline"); if ((a.Bits & 64) != 0) t.Add("Papier fehlt");
        if ((a.Bits & 1024) != 0) t.Add("Eingriff nötig"); if ((a.Bits & 512) != 0) t.Add("blockiert"); if ((a.Bits & 4) != 0) t.Add("wird gelöscht"); if ((a.Bits & 16) != 0) t.Add("druckt"); if ((a.Bits & 8) != 0) t.Add("wird vorbereitet");
        return t.Count > 0 ? string.Join(", ", t) : a.Zustand.Length > 0 ? GeraeteRechte.Einzeilig(a.Zustand, 40) : "wartet";
    }
    /// <summary>Virtueller Drucker (PDF, XPS, OneNote, Fax) – kein Papier, keine Testseite nötig.</summary>
    public static bool Virtuell(DsDrucker d) => d.Anschluss is "PORTPROMPT:" or "nul:" || Regex.IsMatch(d.Name + " " + d.Treiber, @"PDF|XPS|OneNote|Fax", RegexOptions.IgnoreCase);

    public static (int Neu, int Weg) Uebernehmen(DsBuch b, DsLesung l)
    {
        var alt = b.Drucker.ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);
        var neu = 0;
        b.Drucker = [.. l.Drucker.Where(d => GueltigerName(d.Name)).Select(d =>
        {
            if (alt.TryGetValue(d.Name, out var a)) d.Notiz = a.Notiz; else neu++;
            return d;
        })];
        var weg = alt.Keys.Count(k => !b.Drucker.Any(d => string.Equals(d.Name, k, StringComparison.OrdinalIgnoreCase)));
        b.Scanner = [.. l.Scanner.Where(s => GueltigeScannerId(s.Id))];
        b.WindowsVerwaltetStandard = l.WindowsVerwaltetStandard;
        b.Stand = GeraeteZeit.JetztIso();
        GeraeteJson.Protokoll(b.Protokoll, $"Drucker gelesen: {b.Drucker.Count} Drucker, {b.Drucker.Sum(d => d.Auftraege.Count)} Aufträge, {b.Scanner.Count} Scanner.");
        return (neu, weg);
    }

    /// <summary>Fehlersuche ohne Raten: aus dem, was Windows meldet. „Hängt“ heißt: Fehlerbit, Eingriff nötig, oder seit mehr als 15 Minuten nicht weiter.</summary>
    public static List<DsBefund> Fehlersuche(DsBuch b, DateTimeOffset jetzt)
    {
        var l = new List<DsBefund>();
        if (b.Drucker.Count > 0 && !b.Drucker.Any(d => d.Standard))
            l.Add(new("", "Kein Standarddrucker gesetzt.", "Einen Drucker wählen und „Als Standard“.", "ms-settings:printers"));
        foreach (var d in b.Drucker)
        {
            if (d.Offline) l.Add(new(d.Name, "Der Drucker ist in Windows auf „offline verwenden“ gestellt.", "In den Windows-Einstellungen die Warteschlange öffnen und „Drucker offline verwenden“ ausschalten.", "ms-settings:printers"));
            else if (d.Status == 7 || d.Fehler == 9) l.Add(new(d.Name, "Der Drucker antwortet nicht (offline).", Virtuell(d) ? "Virtueller Drucker – meist hilft ein Neustart des PCs." : d.Netzwerk || d.Anschluss.StartsWith("WSD", StringComparison.OrdinalIgnoreCase) ? "Drucker einschalten und prüfen, ob er im selben WLAN ist. Notfalls in den Windows-Einstellungen entfernen und neu hinzufügen." : "Drucker einschalten und das USB-Kabel prüfen.", "ms-settings:printers"));
            if (FehlerText(d.Fehler) is { Length: > 0 } ft && d.Fehler != 9) l.Add(new(d.Name, "Der Drucker meldet: " + ft + ".", d.Fehler switch { 3 or 4 => "Papier nachlegen.", 5 or 6 => "Patrone oder Toner tauschen.", 7 => "Klappe schließen.", 8 => "Gestautes Papier vorsichtig herausziehen (Anleitung des Herstellers).", 11 => "Ausgabefach leeren.", _ => "Am Drucker nachsehen." }));
            foreach (var a in d.Auftraege)
            {
                // Windows-Status (Win32_PrintJob.StatusMask): 64 = Papier fehlt – eigene Ursache, sofort; 2 Fehler, 512 blockiert, 1024 Eingriff nötig = hängt sofort (Rot-Test T-0821b)
                if ((a.Bits & 64) != 0 && d.Fehler is not (3 or 4))
                    l.Add(new(d.Name, $"Papier fehlt für Auftrag „{GeraeteRechte.Einzeilig(a.Dokument, 60)}“.", "Papier nachlegen – der Auftrag druckt danach meist von selbst weiter.", "ms-settings:printers", false, a.Id));
                var alt = GeraeteZeit.Lesen(a.Zeit) is { } t && jetzt - t > TimeSpan.FromMinutes(15) && (a.Bits & 16) == 0;
                if ((a.Bits & (2 | 512 | 1024)) != 0 || alt)
                    l.Add(new(d.Name, $"Die Warteschlange hängt: Auftrag „{GeraeteRechte.Einzeilig(a.Dokument, 60)}“ ({AuftragZustand(a)}{(alt ? ", seit über 15 Minuten" : "")}).",
                        "Diesen Auftrag abbrechen (nach Ja) und das Dokument neu drucken. Hängt danach noch etwas, muss die Druckwarteschlange von Windows neu starten – das braucht Verwalterrechte; ein Neustart des PCs hilft auch.",
                        "ms-settings:printers", false, a.Id));
            }
        }
        return l;
    }

    /// <summary>Ursache für die Statuszeile aus den Befunden (erste passende aus <see cref="Ursachen"/>).</summary>
    public static string Ursache(DsBefund f) =>
        f.Text.StartsWith("Die Warteschlange", StringComparison.Ordinal) ? "Warteschlange hängt" : f.Text.Contains("offline", StringComparison.Ordinal) ? "Drucker offline" :
        f.Text.Contains("Papier", StringComparison.Ordinal) || f.Text.Contains("stau", StringComparison.OrdinalIgnoreCase) ? "Papier fehlt oder Stau" : f.Text.Contains("Toner", StringComparison.Ordinal) ? "Toner oder Tinte leer" :
        f.Text.Contains("Klappe", StringComparison.Ordinal) ? "Klappe offen" : f.Text.Contains("Standarddrucker", StringComparison.Ordinal) ? "Kein Standarddrucker" : "Treiber oder Anschluss";

    /// <summary>Anleitung aus einer Beschreibung des Problems (ohne Systemzugriff): passende Ursache aus <see cref="Ursachen"/> und Schritte in fester Reihenfolge –
    /// vom Einfachen (Strom, Papier) zum Aufwendigen (Warteschlange, Treiber). Für die Eingabezeile und als Hilfe, wenn Windows nichts meldet.</summary>
    public static (string Ursache, List<string> Schritte) Anleitung(string problem)
    {
        var t = (problem ?? "").ToLowerInvariant();
        var u = t switch
        {
            _ when Regex.IsMatch(t, "warteschlange|hängt|haengt|bleibt stehen|steckt|auftrag") => "Warteschlange hängt",
            _ when Regex.IsMatch(t, "offline|nicht erreichbar|nicht gefunden|wlan|verbindung") => "Drucker offline",
            _ when Regex.IsMatch(t, "papier|stau|einzug") => "Papier fehlt oder Stau",
            _ when Regex.IsMatch(t, "toner|tinte|patrone|blass|streifen") => "Toner oder Tinte leer",
            _ when Regex.IsMatch(t, "klappe|deckel|abdeckung") => "Klappe offen",
            _ when Regex.IsMatch(t, "standard|falsche[rn]? drucker") => "Kein Standarddrucker",
            _ when Regex.IsMatch(t, "treiber|usb|kabel|unbekannt") => "Treiber oder Anschluss",
            _ => "Keine Störung erkennbar",
        };
        var s = new List<string> { "Ist der Drucker eingeschaltet und zeigt kein Fehlerlicht?" };
        switch (u)
        {
            case "Warteschlange hängt": s.AddRange(["In „Drucker & Scanner“ → Fehlersuche den hängenden Auftrag ansehen.", "Nur diesen Auftrag abbrechen (Vorschau, dann „Ja“) und das Dokument neu drucken.", "Hängt es weiter: PC neu starten – den Dienst „Druckwarteschlange“ neu starten braucht Verwalterrechte."]); break;
            case "Drucker offline": s.AddRange(["Ist der Drucker im selben WLAN wie der PC (Anzeige am Drucker)?", "In den Windows-Einstellungen prüfen, ob „Drucker offline verwenden“ an ist, und ausschalten.", "Drucker und Router einmal aus- und einschalten.", "Hilft das nicht: Drucker in Windows entfernen und neu hinzufügen."]); break;
            case "Papier fehlt oder Stau": s.AddRange(["Papier nachlegen, Stapel gerade ausrichten.", "Gestautes Papier vorsichtig in Laufrichtung herausziehen (Anleitung des Herstellers).", "Klappen schließen und den Auftrag neu starten."]); break;
            case "Toner oder Tinte leer": s.AddRange(["Füllstand am Drucker oder in der Hersteller-App ansehen.", "Patrone bzw. Toner tauschen.", "Bei Streifen: Druckkopfreinigung über das Menü des Druckers."]); break;
            case "Klappe offen": s.AddRange(["Alle Klappen und Fächer fest schließen.", "Meldet der Drucker weiter „offen“: aus- und einschalten."]); break;
            case "Kein Standarddrucker": s.AddRange(["In „Drucker & Scanner“ den richtigen Drucker wählen und „Als Standard …“ (Vorschau, dann „Ja“).", "Windows wählt sonst den zuletzt benutzten – das lässt sich in den Windows-Einstellungen ausschalten."]); break;
            case "Treiber oder Anschluss": s.AddRange(["USB-Kabel an einem anderen Anschluss probieren.", "Den Treiber vom Hersteller holen – Trendo installiert keine Treiber.", "Drucker in Windows entfernen und neu hinzufügen."]); break;
            default: s.AddRange(["„Drucker lesen“ in Trendo – Windows meldet dann Zustand und Warteschlange.", "Testseite drucken (Vorschau, dann „Ja“)."]); break;
        }
        return (u, s);
    }

    // ---------------- Pläne ----------------

    public static SysPlan PlanStandard(DsBuch b, DsDrucker d)
    {
        var alt = b.Drucker.FirstOrDefault(x => x.Standard)?.Name ?? "";
        return new("ds-standard", $"„{d.Name}“ als Standarddrucker",
            [$"Windows setzt „{d.Name}“ als Standarddrucker für dein Konto.", alt.Length > 0 ? $"Bisher Standard: „{alt}“." : "Bisher ist kein Standarddrucker gesetzt.",
             b.WindowsVerwaltetStandard ? "Achtung: Windows verwaltet den Standarddrucker gerade selbst und kann ihn wieder ändern (Einstellung „Standarddrucker von Windows verwalten lassen“)." : "Programme drucken danach ohne Nachfrage auf diesen Drucker."],
            alt.Length > 0 ? $"„Zurück auf „{alt}““ stellt den bisherigen Standard wieder her." : "Wieder einen anderen Drucker als Standard wählen.", false, "ms-settings:printers", d.Name);
    }

    public static SysPlan PlanTestseite(DsDrucker d) => new("ds-testseite", $"Testseite auf „{d.Name}“",
        [$"Windows schickt eine Testseite an „{d.Name}“ (ein Blatt Papier, etwas Tinte/Toner).", "Die Seite zeigt Treiber, Anschluss und eine Farbprobe."],
        "Solange der Auftrag in der Warteschlange steht, lässt er sich abbrechen.", false, "ms-settings:printers", d.Name);

    public static SysPlan PlanAbbrechen(DsDrucker d, DsAuftrag a) => new("ds-abbrechen", $"Auftrag „{GeraeteRechte.Einzeilig(a.Dokument, 60)}“ abbrechen",
        [$"Windows entfernt Auftrag {a.Id} („{GeraeteRechte.Einzeilig(a.Dokument, 60)}“, {GeraeteText.Anzahl(a.Seiten, "Seite", "Seiten")}) aus der Warteschlange von „{d.Name}“.", "Andere Aufträge bleiben."],
        "Kein Rückweg: Das Dokument musst du danach neu drucken. Aufträge anderer Benutzer kann nur ein Verwalter abbrechen.", false, "ms-settings:printers", d.Name + "|" + a.Id.ToString(CultureInfo.InvariantCulture));

    public static SysPlan PlanScan(DsBuch b, DsScanner s) => new("ds-scan", $"Mit „{s.Name}“ scannen",
        [$"Der Scanner „{s.Name}“ zieht eine Seite ein bzw. scannt das Vorlagenglas.", $"Auflösung {b.Dpi} dpi, {Farben.FirstOrDefault(f => f.Id == b.Farbe).Name ?? "Farbe"}.", "Das Bild landet im Ordner „Scans“ und als Seite in diesem Dokument."],
        "Seite entfernen nimmt sie aus dem Dokument; die Bilddatei bleibt im Ordner „Scans“.", false, null, s.Id);

    // ---------------- Export ----------------

    /// <summary>Drucker und Warteschlangen als CSV (Semikolon) – jeder Freitext, auch die Zeit, über <see cref="ExportZelle"/>.</summary>
    public static string Csv(DsBuch b)
    {
        var sb = new StringBuilder("Drucker;Zustand;Störung;Standard;Treiber;Anschluss;Auftrag;Dokument;Auftragszustand;Seiten;Eingereicht;Notiz\r\n");
        foreach (var d in b.Drucker)
        {
            var kopf = string.Join(';', ExportZelle.Csv(d.Name), ExportZelle.Csv(StatusText(d)), ExportZelle.Csv(FehlerText(d.Fehler)), d.Standard ? "ja" : "nein", ExportZelle.Csv(d.Treiber), ExportZelle.Csv(d.Anschluss));
            if (d.Auftraege.Count == 0) sb.Append(kopf).Append(";;;;;;").Append(ExportZelle.Csv(d.Notiz)).Append("\r\n");
            foreach (var a in d.Auftraege)
                sb.Append(kopf).Append(';').Append(a.Id.ToString(CultureInfo.InvariantCulture)).Append(';').Append(ExportZelle.Csv(a.Dokument)).Append(';').Append(ExportZelle.Csv(AuftragZustand(a))).Append(';')
                  .Append(a.Seiten.ToString(CultureInfo.InvariantCulture)).Append(';').Append(ExportZelle.Csv(a.Zeit)).Append(';').Append(ExportZelle.Csv(d.Notiz)).Append("\r\n");
        }
        return sb.ToString();
    }

    /// <summary>Seitenpfad nur im Scan-Ordner (Dateiname aus dem Dokument, nie ein fremder Pfad) – Prüfung wie <see cref="SichererPfad"/>.</summary>
    public static string? SeitenPfad(string? datei, string? ordner)
    {
        var n = (datei ?? "").Trim();
        if (n.Length == 0 || string.IsNullOrWhiteSpace(ordner) || n != Path.GetFileName(n) || n.Contains(':') || n is "." or "..") return null;
        var p = Path.GetFullPath(Path.Combine(ordner, n));
        var o = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ordner)) + Path.DirectorySeparatorChar;
        if (!p.StartsWith(o, StringComparison.OrdinalIgnoreCase)) return null;
        return SichererPfad.LokalesBild(p, [".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".webp"]);
    }

    public static JsonObject Beispiel()
    {
        var jetzt = GeraeteZeit.Jetzt;
        var b = new DsBuch { Stand = GeraeteZeit.Iso(jetzt) };
        b.Drucker.Add(new DsDrucker { Name = "Tintenstrahl Büro", Treiber = "Microsoft IPP Class Driver", Anschluss = "WSD-Beispiel", Standard = true, Status = 3, Fehler = 0, Netzwerk = true,
            Auftraege = [new DsAuftrag { Id = 12, Dokument = "Rechnung November.pdf", Bits = 2, Seiten = 2, Bytes = 184_000, Zeit = GeraeteZeit.Iso(jetzt.AddMinutes(-42)) }, new DsAuftrag { Id = 13, Dokument = "Einkaufsliste.docx", Bits = 8, Seiten = 1, Bytes = 22_000, Zeit = GeraeteZeit.Iso(jetzt.AddMinutes(-3)) }] });
        b.Drucker.Add(new DsDrucker { Name = "Laserdrucker Flur", Treiber = "Beispiel PCL6", Anschluss = "IP_192.168.0.40", Status = 7, Fehler = 9, Netzwerk = true, Notiz = "Toner im Schrank links" });
        b.Drucker.Add(new DsDrucker { Name = "Microsoft Print to PDF", Treiber = "Microsoft Print To PDF", Anschluss = "PORTPROMPT:", Status = 3 });
        b.Scanner.Add(new DsScanner { Id = "{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0001", Name = "Flachbettscanner Büro" });
        GeraeteJson.Protokoll(b.Protokoll, "Beispiel angelegt.");
        return Json(b);
    }
}

/// <summary>Echte Systemschicht unter Windows: CIM (Win32_Printer, Win32_PrintJob) über Windows PowerShell, WIA über das COM-Objekt „WIA.DeviceManager“.
/// Ohne Verwalterrechte: Standarddrucker des eigenen Kontos, Testseite, eigene Aufträge abbrechen, scannen. Die Druckwarteschlange neu starten braucht
/// Verwalterrechte – das bietet Trendo nicht an, sondern nennt den Windows-Weg.</summary>
public sealed class WindowsDruckSystem(IProcessRunner run) : IDruckSystem
{
    public const string LeseSkript =
        """
        $ErrorActionPreference = 'Stop'
        try {
          $jobs = @(Get-CimInstance Win32_PrintJob -ErrorAction SilentlyContinue)
          foreach ($p in @(Get-CimInstance Win32_Printer)) {
            $mine = @($jobs | Where-Object { $_.Name -like ($p.Name.Replace('[','`[').Replace(']','`]').Replace('*','`*').Replace('?','`?') + ', *') } | ForEach-Object {
              [ordered]@{ id = [int]$_.JobId; doc = [string]$_.Document; zustand = [string]$_.JobStatus; bits = [int]$_.StatusMask; seiten = [int]$_.TotalPages; bytes = [long]$_.Size; zeit = $(if ($_.TimeSubmitted) { $_.TimeSubmitted.ToString('o') } else { '' }) } })
            Write-Output ([ordered]@{ art = 'drucker'; name = [string]$p.Name; treiber = [string]$p.DriverName; port = [string]$p.PortName; standard = [bool]$p.Default; offline = [bool]$p.WorkOffline; status = [int]$p.PrinterStatus; fehler = [int]$p.DetectedErrorState; netz = [bool]$p.Network; frei = [bool]$p.Shared; jobs = $mine } | ConvertTo-Json -Compress -Depth 4)
          }
        } catch { Write-Output ('ERR Drucker: ' + $_.Exception.Message) }
        try { $m = (Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Windows' -Name LegacyDefaultPrinterMode -ErrorAction Stop).LegacyDefaultPrinterMode
              Write-Output ([ordered]@{ art = 'modus'; windows = ([int]$m -eq 0) } | ConvertTo-Json -Compress) } catch { Write-Output ([ordered]@{ art = 'modus'; windows = $true } | ConvertTo-Json -Compress) }
        try { $dm = New-Object -ComObject WIA.DeviceManager
              for ($i = 1; $i -le $dm.DeviceInfos.Count; $i++) { $di = $dm.DeviceInfos.Item($i)
                if ($di.Type -eq 1) { Write-Output ([ordered]@{ art = 'scanner'; id = [string]$di.DeviceID; name = [string]$di.Properties.Item('Name').Value } | ConvertTo-Json -Compress) } } }
        catch { Write-Output ('ERR Scanner: ' + $_.Exception.Message) }
        """;

    /// <summary>Skript für eine Änderung an einem Drucker (Name nur als geprüftes Literal).</summary>
    public static string AenderSkript(string drucker, string methode)
    {
        if (!DruckScan.GueltigerName(drucker)) throw new ArgumentException("Druckername ungültig.");
        if (methode is not ("SetDefaultPrinter" or "PrintTestPage")) throw new ArgumentException("Unbekannte Aktion.");
        return "$ErrorActionPreference = 'Stop'\ntry {\n  $n = " + GeraetePs.Literal(drucker) + "\n  $p = @(Get-CimInstance Win32_Printer | Where-Object { $_.Name -eq $n })\n  if ($p.Count -ne 1) { Write-Output 'ERR Drucker nicht gefunden'; return }\n"
             + "  $r = Invoke-CimMethod -InputObject $p[0] -MethodName " + methode + "\n  Write-Output ('RET ' + [string]$r.ReturnValue)\n} catch { Write-Output ('ERR ' + $_.Exception.Message) }\n";
    }

    public static string AbbrechSkript(string drucker, int auftrag)
    {
        if (!DruckScan.GueltigerName(drucker)) throw new ArgumentException("Druckername ungültig.");
        if (auftrag <= 0) throw new ArgumentException("Auftragsnummer ungültig.");
        return "$ErrorActionPreference = 'Stop'\ntry {\n  $n = " + GeraetePs.Literal(drucker) + "\n  $j = @(Get-CimInstance Win32_PrintJob | Where-Object { $_.Name -eq ($n + ', " + auftrag.ToString(CultureInfo.InvariantCulture) + "') })\n"
             + "  if ($j.Count -ne 1) { Write-Output 'ERR Auftrag nicht mehr da'; return }\n  Remove-CimInstance -InputObject $j[0]\n  Write-Output 'RET 0'\n} catch { Write-Output ('ERR ' + $_.Exception.Message) }\n";
    }

    /// <summary>WIA-Scan: Auflösung (6147/6148), Farbart (6146: 1 Farbe, 2 Graustufen, 4 Text), Ausgabe als PNG (wiaFormatPNG).</summary>
    public static string ScanSkript(string scannerId, int dpi, string farbe, string zielPng)
    {
        if (!DruckScan.GueltigeScannerId(scannerId)) throw new ArgumentException("Scanner ungültig.");
        if (!DruckScan.DpiWerte.Contains(dpi)) throw new ArgumentException("Auflösung ungültig.");
        var intent = farbe switch { "farbe" => 1, "grau" => 2, "sw" => 4, _ => throw new ArgumentException("Farbart ungültig.") };
        if (SichererPfad.Grund(zielPng, [".png"], out var ziel) is { } g) throw new ArgumentException("Ziel: " + g);
        return "$ErrorActionPreference = 'Stop'\ntry {\n  $id = " + GeraetePs.Literal(scannerId) + "\n  $dm = New-Object -ComObject WIA.DeviceManager\n  $di = $null\n"
             + "  for ($i = 1; $i -le $dm.DeviceInfos.Count; $i++) { if ($dm.DeviceInfos.Item($i).DeviceID -eq $id) { $di = $dm.DeviceInfos.Item($i) } }\n"
             + "  if ($null -eq $di) { Write-Output 'ERR Scanner nicht gefunden'; return }\n  $item = $di.Connect().Items.Item(1)\n"
             + "  foreach ($p in $item.Properties) { if ($p.PropertyID -eq 6147 -or $p.PropertyID -eq 6148) { $p.Value = " + dpi.ToString(CultureInfo.InvariantCulture) + " }; if ($p.PropertyID -eq 6146) { $p.Value = " + intent.ToString(CultureInfo.InvariantCulture) + " } }\n"
             + "  $img = $item.Transfer('{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}')\n  $img.SaveFile(" + GeraetePs.Literal(ziel) + ")\n  Write-Output 'RET 0'\n} catch { Write-Output ('ERR ' + $_.Exception.Message) }\n";
    }

    public static DsLesung Auswerten(string output)
    {
        var (zeilen, fehler) = GeraetePs.Zeilen(output);
        var dr = new List<DsDrucker>(); var sc = new List<DsScanner>(); var windows = true;
        foreach (var z in zeilen)
        {
            switch (GeraetePs.Str(z, "art"))
            {
                case "drucker":
                    var d = new DsDrucker
                    {
                        Name = GeraetePs.Str(z, "name"), Treiber = GeraeteRechte.Einzeilig(GeraetePs.Str(z, "treiber"), 120), Anschluss = GeraeteRechte.Einzeilig(GeraetePs.Str(z, "port"), 120),
                        Standard = GeraetePs.Bool(z, "standard"), Offline = GeraetePs.Bool(z, "offline"), Status = GeraetePs.Int(z, "status") ?? 2, Fehler = GeraetePs.Int(z, "fehler") ?? 0,
                        Netzwerk = GeraetePs.Bool(z, "netz"), Freigegeben = GeraetePs.Bool(z, "frei"),
                    };
                    if (!DruckScan.GueltigerName(d.Name)) continue;
                    if (z.TryGetProperty("jobs", out var jobs) && jobs.ValueKind == System.Text.Json.JsonValueKind.Array)
                        foreach (var j in jobs.EnumerateArray())
                            d.Auftraege.Add(new DsAuftrag { Id = GeraetePs.Int(j, "id") ?? 0, Dokument = GeraeteRechte.Einzeilig(GeraetePs.Str(j, "doc"), 200), Zustand = GeraeteRechte.Einzeilig(GeraetePs.Str(j, "zustand"), 60),
                                Bits = GeraetePs.Int(j, "bits") ?? 0, Seiten = GeraetePs.Int(j, "seiten") ?? 0, Bytes = GeraetePs.Long(j, "bytes") ?? 0, Zeit = GeraeteZeit.Lesen(GeraetePs.Str(j, "zeit")) is { } t ? GeraeteZeit.Iso(t) : "" });
                    dr.Add(d); break;
                case "scanner":
                    var s = new DsScanner { Id = GeraetePs.Str(z, "id"), Name = GeraeteRechte.Einzeilig(GeraetePs.Str(z, "name"), 120) };
                    if (DruckScan.GueltigeScannerId(s.Id)) sc.Add(s);
                    break;
                case "modus": windows = GeraetePs.Bool(z, "windows"); break;
            }
        }
        return new(dr, sc, windows, fehler);
    }

    /// <summary>Rückgabe von Invoke-CimMethod/Remove-CimInstance übersetzen (0 = geklappt, 5 = Zugriff verweigert).</summary>
    public static SysErgebnis Ergebnis(string output, string was)
    {
        var ret = Regex.Match(output ?? "", @"RET\s+(\d+)").Groups[1].Value;
        var err = GeraetePs.Entschluesselt(Regex.Match(output ?? "", @"ERR\s+(.+)").Groups[1].Value.Trim());
        if (ret == "0") return new(true, was + ": erledigt.");
        if (ret == "5" || err.Contains("Zugriff verweigert", StringComparison.OrdinalIgnoreCase) || err.Contains("Access denied", StringComparison.OrdinalIgnoreCase) || err.Contains("Access is denied", StringComparison.OrdinalIgnoreCase))
            return new(false, was + ": Windows verweigert das ohne Verwalterrechte. Bitte über die Windows-Einstellungen „Drucker & Scanner“.", true);
        if (err.Length > 0) return new(false, was + " ging nicht: " + GeraeteRechte.Einzeilig(err, 160));
        return new(false, was + $" ging nicht{(ret.Length > 0 ? $" (Rückgabe {ret})" : "")}.");
    }

    public async Task<DsLesung> LesenAsync(CancellationToken ct = default)
    {
        var (f, a) = GeraetePs.Befehl(LeseSkript);
        var (_, o) = await run.RunAsync(f, a, null, ct);
        return Auswerten(o);
    }

    async Task<SysErgebnis> Lauf(string script, string was, CancellationToken ct)
    {
        var (f, a) = GeraetePs.Befehl(script);
        var (_, o) = await run.RunAsync(f, a, null, ct);
        return Ergebnis(o, was);
    }

    public Task<SysErgebnis> StandardSetzenAsync(string drucker, CancellationToken ct = default) => Lauf(AenderSkript(drucker, "SetDefaultPrinter"), $"Standarddrucker „{drucker}“", ct);
    public Task<SysErgebnis> TestseiteAsync(string drucker, CancellationToken ct = default) => Lauf(AenderSkript(drucker, "PrintTestPage"), $"Testseite an „{drucker}“", ct);
    public Task<SysErgebnis> AuftragAbbrechenAsync(string drucker, int auftrag, CancellationToken ct = default) => Lauf(AbbrechSkript(drucker, auftrag), $"Auftrag {auftrag} abbrechen", ct);
    public async Task<SysErgebnis> ScannenAsync(string scannerId, int dpi, string farbe, string zielPng, CancellationToken ct = default)
    {
        var r = await Lauf(ScanSkript(scannerId, dpi, farbe, zielPng), "Scan", ct);
        return r.Ok && !File.Exists(zielPng) ? new(false, "Der Scanner hat kein Bild geliefert.") : r;
    }
}
