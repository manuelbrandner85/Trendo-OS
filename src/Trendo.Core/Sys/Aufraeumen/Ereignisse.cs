using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Aufraeumen;

// ===================== T-0821a „Systemprotokolle“ (STUDIO-EVENTLOG-01, Etappe 0.9.139 „System“) =====================
// Clean-Room nach der Arbeitsweise der Windows-Ereignisanzeige, des Zuverlässigkeitsverlaufs, von Event Log Explorer und FullEventLogView:
// Protokolle System, Anwendung und Setup lesen, filtern nach Ebene, Quelle, Zeit und ID, gruppiert nach „was ist passiert“ (Abstürze und Bluescreens zuerst),
// Export CSV oder EVTX-Kopie, Import gespeicherter .evtx/.csv. Nur lesen – Trendo leert und ändert keine Protokolle. Kein fremder Code.

public sealed class Ereignis
{
    public string Protokoll { get; set; } = "";
    /// <summary>Zeitpunkt, ISO 8601 mit Zeitzone.</summary>
    public string Zeit { get; set; } = "";
    public int Ebene { get; set; } = 4;
    public string Quelle { get; set; } = "";
    public int Id { get; set; }
    public string Aufgabe { get; set; } = "";
    public string Text { get; set; } = "";
    public long Datensatz { get; set; }
    public string Schluessel => $"{Protokoll}|{Datensatz}|{Zeit}|{Id}";
}

public sealed class EreignisFilter
{
    /// <summary>Ebenen 1 Kritisch, 2 Fehler, 3 Warnung, 4 Information, 5 Ausführlich; leer = alle.</summary>
    public List<int> Ebenen { get; set; } = [1, 2, 3];
    public List<string> Protokolle { get; set; } = [];
    public string Quelle { get; set; } = "";
    /// <summary>Kennungen, mit Komma getrennt (z. B. „41, 1001“).</summary>
    public string Ids { get; set; } = "";
    public string Von { get; set; } = "";
    public string Bis { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed class EreignisBuch
{
    public int Version { get; set; } = 1;
    public string Herkunft { get; set; } = "";
    public string Gelesen { get; set; } = "";
    public int Tage { get; set; } = 14;
    public List<Ereignis> Eintraege { get; set; } = [];
    public EreignisFilter Filter { get; set; } = new();
    public Dictionary<string, string> Erklaerungen { get; set; } = [];
    public List<string> Protokoll { get; set; } = [];
}

public sealed record EreignisGruppe(string Id, string Titel, int Rang, string Erklaerung, IReadOnlyList<Ereignis> Eintraege);

/// <summary>Systemschicht der Ereignisprotokolle. Echt: <see cref="WindowsEreignisse"/> (nur lesen). Tests: eigener Ersatz.</summary>
public interface IEreignisQuelle
{
    IReadOnlyList<Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max);
    IReadOnlyList<Ereignis> AusDatei(string evtx, int max);
    /// <summary>EVTX-Kopie eines Protokolls ab <paramref name="seit"/> schreiben (Windows-eigener Export, liest nur).
    /// Rückgabe: null = mit Meldungstexten (auf jedem PC lesbar), sonst ein Satz, warum die Texte fehlen (die Kopie selbst ist vollständig).</summary>
    string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel);
}

public static class Ereignisse
{
    public static JsonObject Neu() => BizJson.To(new EreignisBuch());
    public static EreignisBuch Lesen(JsonObject d) => BizJson.From<EreignisBuch>(d);
    public static JsonObject Json(EreignisBuch b) => BizJson.To(b);

    /// <summary>Protokolle mit deutschem Namen.</summary>
    public static readonly (string Name, string Text)[] Protokolle = [("System", "System"), ("Application", "Anwendung"), ("Setup", "Installation (Setup)")];
    public static string ProtokollText(string p) => Protokolle.FirstOrDefault(x => x.Name.Equals(p, StringComparison.OrdinalIgnoreCase)).Text ?? p;
    public static string EbeneText(int e) => e switch { 1 => "Kritisch", 2 => "Fehler", 3 => "Warnung", 5 => "Ausführlich", _ => "Information" };
    public const int Max = 5000;

    /// <summary>Die Protokolle dieses PCs einlesen (nur lesen), je Protokoll höchstens <see cref="Max"/> neueste Einträge.</summary>
    public static void Einlesen(EreignisBuch b, IEreignisQuelle q, DateTimeOffset jetzt, IEnumerable<string>? protokolle = null)
    {
        var seit = jetzt.AddDays(-Math.Clamp(b.Tage, 1, 365));
        var all = new List<Ereignis>(); var fehler = new List<string>();
        foreach (var p in protokolle ?? Protokolle.Select(x => x.Name))
        {
            try { all.AddRange(q.Lesen(p, seit, Max)); }
            catch (Exception e) when (e is UnauthorizedAccessException or EventLogException or IOException or InvalidOperationException or PlatformNotSupportedException)
            { fehler.Add($"{ProtokollText(p)}: {e.Message}"); }
        }
        b.Eintraege = [.. all.OrderByDescending(x => SysZeit.Lesen(x.Zeit))];
        b.Herkunft = "Dieser PC"; b.Gelesen = SysZeit.Iso(jetzt);
        b.Protokoll.Add($"{b.Gelesen} | Eingelesen: {b.Eintraege.Count} Einträge der letzten {b.Tage} Tage" + (fehler.Count > 0 ? " – nicht lesbar: " + string.Join("; ", fehler) : ""));
        if (fehler.Count > 0 && all.Count == 0) throw new InvalidOperationException("Die Protokolle ließen sich nicht lesen: " + string.Join("; ", fehler));
    }

    // ---------------- Gruppen ----------------

    sealed record Regel(string Id, string Titel, int Rang, string Erklaerung, Func<Ereignis, bool> Passt);

    static bool Q(Ereignis e, string quelle) => e.Quelle.Equals(quelle, StringComparison.OrdinalIgnoreCase);

    static readonly Regel[] Regeln =
    [
        new("bluescreen", "Bluescreen (Systemabsturz)", 0, "Windows ist mit einem blauen Fehlerbildschirm abgestürzt und hat neu gestartet. Häufige Ursachen sind Treiber, Arbeitsspeicher oder Überhitzung. Kommt es öfter vor, Treiber und Windows-Updates prüfen.",
            e => (Q(e, "Microsoft-Windows-WER-SystemErrorReporting") || Q(e, "BugCheck")) && e.Id == 1001),
        new("aus", "Unerwartet ausgeschaltet", 1, "Der PC ging aus, ohne richtig herunterzufahren – zum Beispiel durch Stromausfall, langes Drücken der Einschalttaste oder einen Absturz.",
            e => Q(e, "Microsoft-Windows-Kernel-Power") && e.Id == 41 || Q(e, "EventLog") && e.Id == 6008),
        new("absturz", "Programm abgestürzt", 2, "Ein Programm wurde unerwartet beendet. Einmal ist meist harmlos; passiert es oft, hilft ein Update oder eine Neuinstallation des Programms.",
            e => Q(e, "Application Error") && e.Id is 1000 or 1001 || Q(e, ".NET Runtime") && e.Id == 1026 || Q(e, "Windows Error Reporting") && e.Id == 1001 && e.Text.Contains("APPCRASH", StringComparison.OrdinalIgnoreCase)),
        new("haengt", "Programm reagierte nicht", 3, "Ein Programm hing und wurde geschlossen. Oft ist der PC dann gerade stark ausgelastet.",
            e => Q(e, "Application Hang") && e.Id == 1002),
        new("dienst", "Dienst oder Treiber startete nicht", 4, "Ein Hintergrunddienst oder Treiber ließ sich nicht starten oder brach ab. Viele davon sind unwichtig; bei Problemen mit einem Gerät lohnt ein Treiber-Update.",
            e => Q(e, "Service Control Manager") && e.Id is 7000 or 7001 or 7009 or 7011 or 7022 or 7023 or 7024 or 7026 or 7031 or 7034),
        new("datentraeger", "Probleme mit Festplatte oder SSD", 5, "Windows meldet Lese- oder Schreibfehler eines Datenträgers. Bitte bald eine Sicherung machen und den Datenträger prüfen lassen.",
            e => (Q(e, "disk") && e.Id is 7 or 11 or 51 or 153) || (Q(e, "Ntfs") || Q(e, "Microsoft-Windows-Ntfs")) && e.Id is 55 or 98 or 137 || Q(e, "volmgr") && e.Id == 161),
        new("update", "Update fehlgeschlagen", 6, "Ein Windows-Update ließ sich nicht installieren. Windows versucht es meist später selbst noch einmal.",
            e => Q(e, "Microsoft-Windows-WindowsUpdateClient") && e.Id is 20 or 31 or 34 or 35 || e.Protokoll.Equals("Setup", StringComparison.OrdinalIgnoreCase) && e.Ebene is 1 or 2),
        new("start", "Start und Herunterfahren", 8, "Normale Meldungen beim Einschalten, Ausschalten oder Neustarten.",
            e => Q(e, "Microsoft-Windows-Kernel-General") && e.Id is 12 or 13 || Q(e, "EventLog") && e.Id is 6005 or 6006 || Q(e, "User32") && e.Id == 1074),
        new("updateok", "Updates installiert", 9, "Windows hat Updates erfolgreich installiert.", e => Q(e, "Microsoft-Windows-WindowsUpdateClient") && e.Id == 19),
    ];

    /// <summary>Was ist passiert? Gruppe eines Eintrags (Rang: kleiner = wichtiger).</summary>
    public static (string Id, string Titel, int Rang, string Erklaerung) Gruppe(Ereignis e)
    {
        foreach (var r in Regeln) if (r.Passt(e)) return (r.Id, r.Titel, r.Rang, r.Erklaerung);
        return e.Ebene switch
        {
            1 or 2 => ("fehler", "Sonstige Fehler", 7, "Ein Fehler, den Trendo keiner bekannten Art zuordnen kann. Die Quelle und die Kennung helfen bei der Suche nach der Ursache."),
            3 => ("warnung", "Warnungen", 10, "Hinweise, dass etwas nicht ganz rund lief. Meist ist nichts zu tun."),
            _ => ("info", "Information", 11, "Normale Meldungen – nichts zu tun."),
        };
    }

    public static IReadOnlyList<EreignisGruppe> Gruppen(IEnumerable<Ereignis> eintraege) =>
        [.. eintraege.GroupBy(e => Gruppe(e).Id).Select(g => { var x = Gruppe(g.First()); return new EreignisGruppe(x.Id, x.Titel, x.Rang, x.Erklaerung, [.. g]); }).OrderBy(g => g.Rang)];

    // ---------------- Filter ----------------

    public static IReadOnlyList<int> IdsAus(string s)
    {
        var l = new List<int>();
        foreach (var t in (s ?? "").Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) && i is >= 0 and <= 65535) l.Add(i);
            else throw new ArgumentException($"Kennung „{t}“: bitte Zahlen wie „41, 1001“ eintragen.");
        return l;
    }

    public static IReadOnlyList<Ereignis> Gefiltert(EreignisBuch b)
    {
        var f = b.Filter; IEnumerable<Ereignis> q = b.Eintraege;
        if (f.Ebenen.Count > 0) q = q.Where(e => f.Ebenen.Contains(e.Ebene == 0 ? 4 : e.Ebene));
        if (f.Protokolle.Count > 0) q = q.Where(e => f.Protokolle.Contains(e.Protokoll, StringComparer.OrdinalIgnoreCase));
        if (f.Quelle.Trim().Length > 0) q = q.Where(e => e.Quelle.Contains(f.Quelle.Trim(), StringComparison.OrdinalIgnoreCase));
        if (f.Ids.Trim().Length > 0) { var ids = IdsAus(f.Ids); q = q.Where(e => ids.Contains(e.Id)); }
        if (SysZeit.Lesen(f.Von) is { } von) q = q.Where(e => SysZeit.Lesen(e.Zeit) >= von);
        if (SysZeit.Lesen(f.Bis) is { } bis) q = q.Where(e => SysZeit.Lesen(e.Zeit) <= bis);
        if (f.Text.Trim().Length > 0) q = q.Where(e => e.Text.Contains(f.Text.Trim(), StringComparison.OrdinalIgnoreCase) || e.Quelle.Contains(f.Text.Trim(), StringComparison.OrdinalIgnoreCase));
        return [.. q];
    }

    // ---------------- Export, Import ----------------

    /// <summary>CSV (Semikolon, UTF-8). Alle Freitexte und auch die Zeit laufen durch <see cref="ExportZelle"/>.</summary>
    public static string Csv(IEnumerable<Ereignis> eintraege)
    {
        var sb = new StringBuilder("Protokoll;Zeit;Ebene;Quelle;Ereignis-ID;Aufgabe;Was ist passiert;Beschreibung\r\n");
        foreach (var e in eintraege)
            sb.Append(string.Join(';', ExportZelle.Csv(e.Protokoll), ExportZelle.Csv(e.Zeit), ExportZelle.Csv(EbeneText(e.Ebene)), ExportZelle.Csv(e.Quelle), e.Id.ToString(CultureInfo.InvariantCulture),
                ExportZelle.Csv(e.Aufgabe), ExportZelle.Csv(Gruppe(e).Titel), ExportZelle.Csv(e.Text))).Append("\r\n");
        return sb.ToString();
    }

    static int EbeneAus(string s) => s.Trim().ToLowerInvariant() switch
    {
        "kritisch" or "critical" or "1" => 1, "fehler" or "error" or "2" => 2, "warnung" or "warning" or "3" => 3, "ausführlich" or "verbose" or "5" => 5, _ => 4,
    };

    /// <summary>CSV einlesen: eigene Trendo-CSV (Zeit mit Zeitzone) oder „Speichern unter … CSV“ der Ereignisanzeige (deutsch oder englisch;
    /// Zeit ohne Zone wird als Ortszeit dieses PCs gelesen – in der doppelten Stunde der Zeitumstellung gilt die frühere). Unbekannte Spalten → klarer Fehler.</summary>
    public static List<Ereignis> CsvLesen(string text, string protokollFallback = "Datei")
    {
        var z = Autostart.CsvZeilen(text);
        if (z.Count == 0) throw new InvalidDataException("Die Datei ist leer.");
        var kopf = z[0].Select(k => k.Trim().Trim('\uFEFF').ToLowerInvariant()).ToList();
        int S(params string[] n) => kopf.FindIndex(k => n.Contains(k));
        int iEbene = S("ebene", "level"), iZeit = S("zeit", "datum und uhrzeit", "date and time"), iQuelle = S("quelle", "source"), iId = S("ereignis-id", "event id"),
            iAufgabe = S("aufgabe", "aufgabenkategorie", "task category"), iText = S("beschreibung", "description"), iProt = S("protokoll", "log");
        if (iZeit < 0 || iQuelle < 0 || iId < 0) throw new InvalidDataException("Die CSV hat keine Spalten für Zeit, Quelle und Ereignis-ID – das ist kein gespeichertes Ereignisprotokoll.");
        if (iText < 0 && kopf.Count == 5) iText = 5; // Ereignisanzeige: Beschreibung steht ohne Überschrift in der sechsten Spalte
        var res = new List<Ereignis>(); var nr = 0;
        foreach (var r in z.Skip(1))
        {
            string F(int i) => i >= 0 && i < r.Count ? ExportZelle.Zurueck(r[i].Trim()) : "";
            if (!int.TryParse(F(iId), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)) throw new InvalidDataException($"Zeile {nr + 2}: „{F(iId)}“ ist keine Ereignis-ID.");
            var zeit = ZeitAus(F(iZeit)) ?? throw new InvalidDataException($"Zeile {nr + 2}: „{F(iZeit)}“ ist keine Zeitangabe.");
            var t = F(iText);
            res.Add(new Ereignis { Protokoll = F(iProt) is { Length: > 0 } p ? p : protokollFallback, Zeit = SysZeit.Iso(zeit), Ebene = EbeneAus(F(iEbene)), Quelle = F(iQuelle), Id = id,
                Aufgabe = F(iAufgabe), Text = t.Length > 4000 ? t[..4000] : t, Datensatz = ++nr });
            if (res.Count >= Max * 3) break;
        }
        return res;
    }

    /// <summary>T-0821k K3: Grenze eines Filter-Tags in Ortszeit mit dem Versatz, der zu GENAU diesem Zeitpunkt gilt („von“ = 00:00:00, „bis“ = 23:59:59) –
    /// am 25.10.2026 ist Mitternacht noch Sommerzeit (+02:00), 23:59:59 schon Winterzeit (+01:00). Eine Zeit in der übersprungenen Stunde rückt eine Stunde vor;
    /// in der doppelten Stunde nimmt „von“ die frühere, „bis“ die spätere, damit der ganze Tag drin ist.</summary>
    public static DateTimeOffset TagesGrenze(DateOnly tag, bool bis, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        var lokal = tag.ToDateTime(bis ? new TimeOnly(23, 59, 59) : TimeOnly.MinValue, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(lokal)) lokal = lokal.AddHours(1);
        var off = zone.IsAmbiguousTime(lokal) ? (bis ? zone.GetAmbiguousTimeOffsets(lokal).Min() : zone.GetAmbiguousTimeOffsets(lokal).Max()) : zone.GetUtcOffset(lokal);
        return new DateTimeOffset(lokal, off);
    }

    /// <summary>Zeit aus einer CSV: mit Zone (ISO) wie angegeben, ohne Zone als Ortszeit dieses PCs. In der doppelten Stunde (Oktober) gilt die frühere (Sommerzeit),
    /// eine Zeit in der übersprungenen Stunde (März) gibt es nicht – sie wird um eine Stunde verschoben.</summary>
    public static DateTimeOffset? ZeitAus(string s, TimeZoneInfo? zone = null)
    {
        s = (s ?? "").Trim(); if (s.Length == 0) return null;
        if ((s.Contains('+') || s.EndsWith('Z') || System.Text.RegularExpressions.Regex.IsMatch(s, @"T.*-\d\d:\d\d$")) &&
            DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var mitZone)) return mitZone;
        string[] f = ["dd.MM.yyyy HH:mm:ss", "d.M.yyyy HH:mm:ss", "dd.MM.yyyy H:mm:ss", "dd.MM.yyyy HH:mm", "M/d/yyyy h:mm:ss tt", "M/d/yyyy H:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"];
        if (!DateTime.TryParseExact(s, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out var lokal)) return null;
        zone ??= TimeZoneInfo.Local;
        if (zone.IsInvalidTime(lokal)) lokal = lokal.AddHours(1);
        var off = zone.IsAmbiguousTime(lokal) ? zone.GetAmbiguousTimeOffsets(lokal).Max() : zone.GetUtcOffset(lokal);
        return new DateTimeOffset(lokal, off);
    }

    /// <summary>Gespeicherte Datei einlesen: .evtx über die Windows-Schnittstelle, .csv über <see cref="CsvLesen"/>. Pfad vorher geprüft (<see cref="SichererPfad"/>);
    /// aus der Datei wird nichts gestartet. Das Dokument zeigt danach die Datei (Herkunft), nicht diesen PC.</summary>
    public static int DateiEinlesen(EreignisBuch b, string pfad, IEreignisQuelle q, DateTimeOffset jetzt)
    {
        if (SichererPfad.Grund(pfad, [".evtx", ".csv"], out var voll) is { } g) throw new ArgumentException(g.Replace("kein Bild", "keine Protokolldatei").Replace("öffnet hier nur Bilder", "liest hier nur .evtx und .csv"));
        if (!File.Exists(voll)) throw new FileNotFoundException("Die Datei gibt es nicht.", voll);
        if (new FileInfo(voll).Length > 512L * 1024 * 1024) throw new InvalidDataException("Die Datei ist größer als 512 MB.");
        var neu = Path.GetExtension(voll).Equals(".evtx", StringComparison.OrdinalIgnoreCase) ? [.. q.AusDatei(voll, Max * 3)]
            : CsvLesen(File.ReadAllText(voll), Path.GetFileNameWithoutExtension(voll));
        b.Eintraege = [.. neu.OrderByDescending(x => SysZeit.Lesen(x.Zeit))];
        b.Herkunft = "Datei: " + Path.GetFileName(voll); b.Gelesen = SysZeit.Iso(jetzt);
        b.Protokoll.Add($"{b.Gelesen} | Datei eingelesen: {Path.GetFileName(voll)} – {b.Eintraege.Count} Einträge");
        return b.Eintraege.Count;
    }

    // ---------------- KI ----------------

    /// <summary>Die KI darf nur Erklärungen zu vorhandenen Einträgen schreiben (kurz, ohne Befehle und Links).</summary>
    public static string? KiPruefen(EreignisBuch vorher, EreignisBuch nachher)
    {
        var keys = vorher.Eintraege.Select(e => e.Schluessel).ToHashSet();
        foreach (var (k, v) in nachher.Erklaerungen)
            if (!vorher.Erklaerungen.TryGetValue(k, out var alt) || alt != v)
            {
                if (!keys.Contains(k)) return "Die KI hat eine Erklärung zu einem Eintrag geschrieben, den es nicht gibt.";
                if (Autostart.KiTextProblem(v) is { } p) return p;
            }
        var a = BizJson.Clone(vorher); var c = BizJson.Clone(nachher); c.Erklaerungen = a.Erklaerungen;
        return Json(a).ToJsonString() == Json(c).ToJsonString() ? null : "Die KI darf in „Systemprotokolle“ nur Einträge erklären – die Protokolle selbst bleiben unverändert.";
    }
}

/// <summary>Echte Systemschicht: Windows-Ereignisprotokolle über System.Diagnostics.Eventing.Reader – nur lesen.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsEreignisse : IEreignisQuelle
{
    static string Abfrage(DateTimeOffset seit) => "*[System[TimeCreated[@SystemTime>='" + seit.UtcDateTime.ToString("yyyy-MM-dd'T'HH':'mm':'ss.fff'Z'", CultureInfo.InvariantCulture) + "']]]"; // Doppelpunkt fest, nicht der Zeittrenner der Kultur

    public IReadOnlyList<Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max)
    {
        if (Ereignisse.Protokolle.All(p => !p.Name.Equals(protokoll, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Trendo liest nur System, Anwendung und Setup.");
        return Holen(new EventLogQuery(protokoll, PathType.LogName, Abfrage(seit)) { ReverseDirection = true }, protokoll, max);
    }

    public IReadOnlyList<Ereignis> AusDatei(string evtx, int max) => Holen(new EventLogQuery(evtx, PathType.FilePath) { ReverseDirection = true }, null, max);

    static List<Ereignis> Holen(EventLogQuery q, string? protokoll, int max)
    {
        var l = new List<Ereignis>();
        using var r = new EventLogReader(q);
        for (var rec = r.ReadEvent(); rec is not null && l.Count < max; rec = r.ReadEvent())
        {
            using (rec)
            {
                string text;
                try { text = rec.FormatDescription() ?? ""; }
                catch (EventLogException) { text = ""; }
                if (text.Length == 0) text = "(Keine Beschreibung – die Nachrichtendatei der Quelle fehlt auf diesem PC.)";
                string aufgabe; try { aufgabe = rec.TaskDisplayName ?? ""; } catch (EventLogException) { aufgabe = ""; }
                var zeit = rec.TimeCreated is { } t ? new DateTimeOffset(t.ToUniversalTime(), TimeSpan.Zero).ToLocalTime() : DateTimeOffset.MinValue;
                l.Add(new Ereignis { Protokoll = protokoll ?? rec.LogName ?? "", Zeit = SysZeit.Iso(zeit), Ebene = rec.Level is byte b ? (b == 0 ? 4 : b) : 4, Quelle = rec.ProviderName ?? "",
                    Id = rec.Id, Aufgabe = aufgabe, Text = text.Length > 4000 ? text[..4000] : text, Datensatz = rec.RecordId ?? 0 });
            }
        }
        return l;
    }

    /// <summary>Hinweis zur EVTX-Kopie: Sie enthält alle Einträge; die Meldungstexte stellt die Ereignisanzeige aus den Programmen dieses PCs dar.</summary>
    public const string OhneTexte = "Die Kopie enthält alle Einträge, aber keine eingebetteten Meldungstexte – die Ereignisanzeige zeigt die Texte auf diesem PC; auf einem anderen PC fehlen sie teils. Für überall lesbare Texte die CSV nehmen.";

    /// <summary>EVTX-Kopie über den Windows-Export (EvtExportLog, liest nur). Echtlauf T-0821a: Das zusätzliche Archivieren der Meldungstexte („LocaleMetaData“,
    /// auch <c>wevtutil al</c>) scheitert auf Windows 11 mit „Der Verzeichnisname ist ungültig“ – deshalb nur die Kopie und ein ehrlicher Hinweis.
    /// Erst in einen eigenen Arbeitsordner, dann an das Ziel kopieren: ein abgebrochener Export hinterlässt am Ziel keine halbe Datei.</summary>
    public string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel)
    {
        if (Ereignisse.Protokolle.All(p => !p.Name.Equals(protokoll, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Trendo exportiert nur System, Anwendung und Setup.");
        var work = Path.Combine(Path.GetTempPath(), "trendo-evtx-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(work);
        try
        {
            var tmp = Path.Combine(work, "export.evtx");
            using var s = new EventLogSession();
            s.ExportLog(protokoll, PathType.LogName, Abfrage(seit), tmp, false);
            File.Copy(tmp, ziel, overwrite: true);
            return OhneTexte;
        }
        finally
        {
            try { Directory.Delete(work, true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine("Arbeitsordner des EVTX-Exports nicht entfernt: " + e.Message); }
        }
    }
}
