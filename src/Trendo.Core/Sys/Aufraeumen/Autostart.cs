using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Aufraeumen;

// ===================== T-0821a „Autostart aufräumen“ (STUDIO-AUTOSTART-01, Etappe 0.9.139 „System“) =====================
// Clean-Room nach der Arbeitsweise von Sysinternals Autoruns und dem Task-Manager (Reiter „Autostart-Apps“) bzw. Einstellungen → Apps → Autostart:
// alle Startorte in einer Liste mit Herausgeber, Signatur und Pfad, Bewertung, Ein/Aus. Kein fremder Code.
// Gelesen werden Run-Schlüssel (HKCU und HKLM, nur lesend), Autostart-Ordner, geplante Aufgaben (lesen) und Dienste (lesen).
// Ausschalten geht nur für eigene Benutzereinträge (HKCU-Run, eigener Autostart-Ordner) – genau so, wie Windows es selbst macht:
// über den Eintrag in „StartupApproved“ des Benutzers. Der Run-Wert und die Verknüpfung bleiben unverändert; vorher wird der alte Zustand gesichert,
// „Wiederherstellen“ schreibt ihn zurück. HKLM, Aufgaben und Dienste ändert Trendo nie: ehrlicher Hinweis und der Windows-Weg.
// Abgrenzung: „System auf Gefahren prüfen“ (SPEC-12) bewertet Autostart und Programme nur lesend nach Gefahren; dieses Studio verwaltet den Autostart.

/// <summary>Ein Autostart-Eintrag, wie ihn die Systemschicht liest.</summary>
public sealed record AutostartRoh(string Quelle, string Name, string Ort, string Befehl, string? Datei, string? Herausgeber, bool Aktiv);

/// <summary>Systemschicht des Autostarts. Echt: <see cref="WindowsAutostart"/> (liest Registry, Ordner, Aufgaben, Dienste; schreibt nur „StartupApproved“ im HKCU).
/// Tests: eigener Ersatz im Speicher – kein Test berührt das echte System.</summary>
public interface IAutostartSystem
{
    IReadOnlyList<AutostartRoh> Lesen();
    SignatureInfo Signatur(string datei);
    bool Existiert(string datei);
    /// <summary>Wert unter HKCU\…\Explorer\StartupApproved\<paramref name="bereich"/> („Run“ oder „StartupFolder“); null = kein Wert.</summary>
    byte[]? Freigabe(string bereich, string name);
    /// <summary>Wert setzen; null entfernt ihn. Nur HKCU.</summary>
    void FreigabeSetzen(string bereich, string name, byte[]? wert);
}

public sealed class AutostartEintrag
{
    public string Id { get; set; } = "";
    public string Quelle { get; set; } = "";
    public string Name { get; set; } = "";
    public string Ort { get; set; } = "";
    public string Befehl { get; set; } = "";
    public string Datei { get; set; } = "";
    public string Herausgeber { get; set; } = "";
    public string Signatur { get; set; } = "";
    /// <summary>bekannt · unbekannt · fehlt</summary>
    public string Bewertung { get; set; } = "";
    public string Grund { get; set; } = "";
    public bool Aktiv { get; set; } = true;
    public bool Aenderbar { get; set; }
    public bool Microsoft { get; set; }
}

public sealed class AutostartSicherung
{
    public string Id { get; set; } = "";
    public string EintragId { get; set; } = "";
    public string Quelle { get; set; } = "";
    public string Bereich { get; set; } = "";
    public string Name { get; set; } = "";
    public string Befehl { get; set; } = "";
    /// <summary>Alter Wert in StartupApproved (Base64), leer = es gab keinen.</summary>
    public string Vorher { get; set; } = "";
    public string Aktion { get; set; } = "aus";
    public string Zeit { get; set; } = "";
    /// <summary>aktiv (Änderung wirkt) · zurueck (wiederhergestellt)</summary>
    public string Status { get; set; } = "aktiv";
}

public sealed class AutostartPlanSchritt
{
    public string EintragId { get; set; } = "";
    /// <summary>aus · an</summary>
    public string Aktion { get; set; } = "aus";
}

public sealed class AutostartBuch
{
    public int Version { get; set; } = 1;
    public string Gelesen { get; set; } = "";
    public List<AutostartEintrag> Eintraege { get; set; } = [];
    public List<AutostartPlanSchritt> Plan { get; set; } = [];
    public List<AutostartSicherung> Sicherungen { get; set; } = [];
    /// <summary>Erklärungen je Eintrag (von der Person oder der KI, nach „Ja, behalten“).</summary>
    public Dictionary<string, string> Notizen { get; set; } = [];
    /// <summary>Gespeicherter Vergleichsstand (Import einer CSV oder früherer Stand): Id → Befehl.</summary>
    public Dictionary<string, string> Vergleich { get; set; } = [];
    public string VergleichQuelle { get; set; } = "";
    public List<string> Protokoll { get; set; } = [];
}

public sealed record AutostartVergleich(IReadOnlyList<AutostartEintrag> Neu, IReadOnlyList<string> Weg, IReadOnlyList<AutostartEintrag> Geaendert);

public static class Autostart
{
    public static JsonObject Neu() => BizJson.To(new AutostartBuch());
    public static AutostartBuch Lesen(JsonObject d) => BizJson.From<AutostartBuch>(d);
    public static JsonObject Json(AutostartBuch b) => BizJson.To(b);

    public const string QHkcuRun = "HKCU-Run", QHkcuRunOnce = "HKCU-RunOnce", QHklmRun = "HKLM-Run", QHklmRunOnce = "HKLM-RunOnce", QHklm32Run = "HKLM32-Run",
        QStartordner = "Startordner", QStartordnerAlle = "Startordner-Alle", QAufgabe = "Aufgabe", QDienst = "Dienst";

    public static string QuelleText(string q) => q switch
    {
        QHkcuRun => "Registrierung (nur dieser Benutzer)", QHkcuRunOnce => "Registrierung, einmalig (dieser Benutzer)", QHklmRun or QHklm32Run => "Registrierung (alle Benutzer)",
        QHklmRunOnce => "Registrierung, einmalig (alle Benutzer)", QStartordner => "Autostart-Ordner (dieser Benutzer)", QStartordnerAlle => "Autostart-Ordner (alle Benutzer)",
        QAufgabe => "Geplante Aufgabe", QDienst => "Dienst", _ => q,
    };

    /// <summary>Bereich in StartupApproved, über den Windows (Task-Manager, Einstellungen) einen eigenen Eintrag aus- und einschaltet – oder null, wenn Trendo den Eintrag nicht ändert.</summary>
    public static string? Bereich(string quelle) => quelle switch { QHkcuRun => "Run", QStartordner => "StartupFolder", _ => null };

    /// <summary>Ehrlicher Hinweis und Windows-Weg für Einträge, die Trendo nicht ändert.</summary>
    public static string WindowsWeg(string quelle) => quelle switch
    {
        QHkcuRun or QStartordner => "Trendo kann diesen Eintrag ausschalten (mit Sicherung). Windows-Weg: Einstellungen → Apps → Autostart.",
        QHkcuRunOnce => "Läuft nur einmal beim nächsten Anmelden und löscht sich dann selbst – Trendo ändert ihn nicht.",
        QHklmRun or QHklm32Run or QHklmRunOnce or QStartordnerAlle => "Gilt für alle Benutzer – ändern geht nur mit Administratorrechten, Trendo tut das nicht. Windows-Weg: Einstellungen → Apps → Autostart oder Task-Manager → Autostart-Apps.",
        QAufgabe => "Geplante Aufgaben ändert Trendo nicht. Windows-Weg: Aufgabenplanung öffnen und die Aufgabe dort deaktivieren (oft mit Administratorrechten).",
        QDienst => "Dienste ändert Trendo nicht. Windows-Weg: „Dienste“ öffnen und den Starttyp dort ändern (mit Administratorrechten). Ausschalten kann Windows-Funktionen stören.",
        _ => "Trendo ändert diesen Eintrag nicht.",
    };

    /// <summary>Feste Kennung je Quelle und Name (bleibt bei jedem Einlesen gleich).</summary>
    public static string IdVon(string quelle, string name) => "as" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(quelle + "|" + name.ToLowerInvariant())))[..12];

    /// <summary>Ist dieser StartupApproved-Wert „aus“? Windows schreibt 12 Byte: das erste ungerade (03, 07) = ausgeschaltet, gerade (02, 06) = eingeschaltet.</summary>
    public static bool IstAus(byte[]? wert) => wert is { Length: > 0 } && (wert[0] & 1) == 1;

    /// <summary>Wert „aus“ wie beim Task-Manager: 03 00 00 00 und der Zeitpunkt (FILETIME, UTC).</summary>
    public static byte[] AusWert(DateTimeOffset jetzt) { var b = new byte[12]; b[0] = 3; BitConverter.GetBytes(jetzt.UtcDateTime.ToFileTimeUtc()).CopyTo(b, 4); return b; }
    public static byte[] AnWert() { var b = new byte[12]; b[0] = 2; return b; }

    /// <summary>Bewertung eines Eintrags: fehlende Datei, bekannt (gültig signiert) oder unbekannt.</summary>
    public static (string Bewertung, string Grund, string Signatur, string Herausgeber) Bewerten(AutostartRoh r, IAutostartSystem sys)
    {
        if (r.Datei is not { Length: > 0 } f) return ("unbekannt", "Die Programmdatei lässt sich aus dem Befehl nicht bestimmen.", "nicht prüfbar", r.Herausgeber ?? "");
        if (!sys.Existiert(f)) return ("fehlt", "Die Programmdatei gibt es nicht mehr – der Eintrag startet nichts und kann meist weg.", "Datei fehlt", r.Herausgeber ?? "");
        var s = sys.Signatur(f);
        var her = s.Publisher ?? r.Herausgeber ?? "";
        return s.State switch
        {
            SigState.Gueltig => ("bekannt", $"Gültig signiert von {s.Publisher ?? "bekanntem Herausgeber"}.", "gültig" + (s.ViaCatalog ? " (Windows-Katalog)" : ""), her),
            SigState.Ungueltig => ("unbekannt", "Die Signatur ist ungültig – die Datei wurde nach dem Signieren verändert oder das Zertifikat passt nicht.", "ungültig", her),
            SigState.Unsigniert => ("unbekannt", "Nicht signiert – Herausgeber unbekannt. Viele kleine Programme sind unsigniert; prüfe, ob du es kennst.", "nicht signiert", her),
            SigState.Fehlt => ("fehlt", "Die Programmdatei gibt es nicht mehr.", "Datei fehlt", her),
            _ => ("unbekannt", "Die Signatur ließ sich nicht prüfen: " + s.Detail, "nicht prüfbar", her),
        };
    }

    /// <summary>Alles einlesen und bewerten (nur lesen). Gesicherte Änderungen und Notizen bleiben erhalten; der Plan wird verworfen, wenn sein Eintrag fehlt.</summary>
    public static void Einlesen(AutostartBuch b, IAutostartSystem sys, DateTimeOffset jetzt)
    {
        var neu = new List<AutostartEintrag>(); var cache = new Dictionary<string, (string, string, string, string)>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in sys.Lesen())
        {
            var key = (r.Datei ?? "") + "|" + r.Herausgeber;
            var (bew, grund, sig, her) = cache.TryGetValue(key, out var c) ? c : cache[key] = Bewerten(r, sys);
            var aktiv = r.Aktiv;
            if (Bereich(r.Quelle) is { } ber) aktiv = !IstAus(sys.Freigabe(ber, FreigabeName(r)));
            neu.Add(new AutostartEintrag
            {
                Id = IdVon(r.Quelle, r.Name), Quelle = r.Quelle, Name = r.Name, Ort = r.Ort, Befehl = r.Befehl, Datei = r.Datei ?? "", Herausgeber = her, Signatur = sig,
                Bewertung = bew, Grund = grund, Aktiv = aktiv, Aenderbar = Bereich(r.Quelle) is not null, Microsoft = her.Contains("Microsoft", StringComparison.OrdinalIgnoreCase),
            });
        }
        b.Eintraege = [.. neu.GroupBy(e => e.Id).Select(g => g.First()).OrderBy(e => e.Bewertung switch { "fehlt" => 0, "unbekannt" => 1, _ => 2 }).ThenBy(e => e.Quelle).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)];
        b.Plan = [.. b.Plan.Where(p => b.Eintraege.Any(e => e.Id == p.EintragId))];
        b.Gelesen = SysZeit.Iso(jetzt);
        b.Protokoll.Add($"{b.Gelesen} | Eingelesen: {b.Eintraege.Count} Einträge, {b.Eintraege.Count(e => e.Bewertung == "fehlt")} mit fehlender Datei, {b.Eintraege.Count(e => e.Bewertung == "unbekannt")} unbekannt");
    }

    /// <summary>Name des Werts in StartupApproved: bei Run der Wertname, im Autostart-Ordner der Dateiname mit Endung.</summary>
    const string Beschaedigt = "Die Sicherung ist beschädigt – es wurde nichts geändert. Windows-Weg: Einstellungen → Apps → Autostart.";

    /// <summary>Meldet Windows gerade einen Eintrag dieser Quelle mit diesem Schalternamen?</summary>
    static bool Bekannt(IReadOnlyList<AutostartRoh> echt, string quelle, string name) =>
        echt.Any(r => r.Quelle == quelle && FreigabeName(r).Equals(name, StringComparison.OrdinalIgnoreCase));

    public static string FreigabeName(AutostartRoh r) => r.Quelle == QStartordner ? Path.GetFileName(r.Ort) : r.Name;
    static string FreigabeName(AutostartEintrag e) => e.Quelle == QStartordner ? Path.GetFileName(e.Ort) : e.Name;

    /// <summary>Einen Schritt planen (aus- oder einschalten). Nicht änderbare Einträge werden mit dem Windows-Weg abgelehnt. Ändert nichts am System.</summary>
    public static void Planen(AutostartBuch b, string id, bool aus)
    {
        var e = b.Eintraege.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException("Diesen Eintrag gibt es nicht (mehr) – bitte neu einlesen.");
        if (!e.Aenderbar) throw new InvalidOperationException($"„{e.Name}“: {WindowsWeg(e.Quelle)}");
        if (e.Aktiv != aus) throw new InvalidOperationException($"„{e.Name}“ ist schon {(aus ? "aus" : "an")}.");
        b.Plan.RemoveAll(p => p.EintragId == id);
        b.Plan.Add(new AutostartPlanSchritt { EintragId = id, Aktion = aus ? "aus" : "an" });
    }

    public static IReadOnlyList<string> Vorschau(AutostartBuch b) =>
        [.. b.Plan.Select(p => (p, e: b.Eintraege.First(x => x.Id == p.EintragId))).Select(x => $"{(x.p.Aktion == "aus" ? "Ausschalten" : "Einschalten")}: {x.e.Name} – {QuelleText(x.e.Quelle)} – {x.e.Befehl}")];

    /// <summary>Plan ausführen – nur mit <paramref name="ja"/> und in einem Erwachsenen-Profil. Je Schritt wird der alte Zustand gesichert (im Dokument und als Datei in
    /// <paramref name="sicherungsOrdner"/>), dann der StartupApproved-Wert gesetzt und nachgelesen. Run-Wert und Verknüpfung bleiben unverändert.</summary>
    public static int Ausfuehren(AutostartBuch b, IAutostartSystem sys, Principal by, DateTimeOffset jetzt, bool ja, string? sicherungsOrdner = null, AuditLog? audit = null)
    {
        if (!ja) throw new InvalidOperationException("Ändern geht erst nach deinem „Ja“ in der Vorschau. Es wurde nichts geändert.");
        SystemRechte.Pruefen(by, "autostart.aendern", audit);
        // T-0821a (Sicherheitsprüfung): das Dokument ist nur ein Plan – geändert wird nur, was Windows gerade wirklich als eigenen Eintrag meldet
        var echt = sys.Lesen();
        foreach (var p in b.Plan)
            if (b.Eintraege.FirstOrDefault(x => x.Id == p.EintragId) is { } e && Bereich(e.Quelle) is not null && !Bekannt(echt, e.Quelle, FreigabeName(e)))
                throw new InvalidOperationException($"„{e.Name}“ gibt es so in Windows nicht (mehr) – bitte neu einlesen. Es wurde nichts geändert.");
        var n = 0;
        foreach (var p in b.Plan.ToList())
        {
            var e = b.Eintraege.FirstOrDefault(x => x.Id == p.EintragId);
            if (e is null || Bereich(e.Quelle) is not { } ber) { b.Plan.Remove(p); continue; }
            var name = FreigabeName(e); var vorher = sys.Freigabe(ber, name);
            var s = new AutostartSicherung { Id = BizJson.NewId("sich"), EintragId = e.Id, Quelle = e.Quelle, Bereich = ber, Name = name, Befehl = e.Befehl,
                Vorher = vorher is null ? "" : Convert.ToBase64String(vorher), Aktion = p.Aktion, Zeit = SysZeit.Iso(jetzt) };
            if (sicherungsOrdner is not null)
            {
                Directory.CreateDirectory(sicherungsOrdner);
                AtomicFile.WriteAllText(Path.Combine(sicherungsOrdner, $"autostart-{jetzt.UtcDateTime:yyyyMMdd-HHmmss}-{s.Id}.json"), BizJson.To(s).ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            }
            b.Sicherungen.Add(s); // erst sichern, dann ändern
            sys.FreigabeSetzen(ber, name, p.Aktion == "aus" ? AusWert(jetzt) : AnWert());
            var jetztAus = IstAus(sys.Freigabe(ber, name));
            if (jetztAus != (p.Aktion == "aus")) throw new IOException($"„{e.Name}“: Windows hat die Änderung nicht übernommen. Die Sicherung steht in der Liste.");
            e.Aktiv = !jetztAus; b.Plan.Remove(p); n++;
            b.Protokoll.Add($"{SysZeit.Iso(jetzt)} | {(p.Aktion == "aus" ? "Ausgeschaltet" : "Eingeschaltet")}: {e.Name} ({QuelleText(e.Quelle)}), Sicherung {s.Id}");
            audit?.Append(by.Name, "autostart." + p.Aktion, e.Name);
        }
        return n;
    }

    /// <summary>Gesicherten Zustand zurückschreiben (Rückweg). Gab es vorher keinen Wert, wird er entfernt.
    /// T-0821k K7: Gibt es für denselben Eintrag eine neuere Sicherung, kommt ein Hinweis zurück (sonst null) – zurückgespielt wird trotzdem der gewählte, ältere Stand.</summary>
    public static string? Wiederherstellen(AutostartBuch b, string sicherungId, IAutostartSystem sys, Principal by, DateTimeOffset jetzt, AuditLog? audit = null)
    {
        SystemRechte.Pruefen(by, "autostart.wiederherstellen", audit);
        var s = b.Sicherungen.FirstOrDefault(x => x.Id == sicherungId) ?? throw new ArgumentException("Diese Sicherung gibt es nicht.");
        if (s.Status != "aktiv") throw new InvalidOperationException("Diese Sicherung ist schon zurückgespielt.");
        if (s.Quelle is not (QHkcuRun or QStartordner) || s.Bereich is not ("Run" or "StartupFolder") || Bereich(s.Quelle) != s.Bereich) throw new InvalidOperationException("Diese Sicherung gehört zu keinem Eintrag, den Trendo ändern darf.");
        byte[]? alt;
        try { alt = s.Vorher.Length == 0 ? null : Convert.FromBase64String(s.Vorher); }
        catch (FormatException) { throw new InvalidOperationException(Beschaedigt); }
        // T-0821a (Sicherheitsprüfung): die Sicherung steht im Dokument und kann verändert sein – nur ein Schalter im Windows-Format (12 Byte)
        // und nur für einen Eintrag, den Windows gerade wirklich meldet
        if (alt is not null && alt.Length != 12) throw new InvalidOperationException(Beschaedigt);
        if (!Bekannt(sys.Lesen(), s.Quelle, s.Name)) throw new InvalidOperationException($"„{s.Name}“ gibt es so in Windows nicht (mehr) – zurückschreiben geht nicht. Es wurde nichts geändert.");
        sys.FreigabeSetzen(s.Bereich, s.Name, alt);
        s.Status = "zurueck";
        if (b.Eintraege.FirstOrDefault(x => x.Id == s.EintragId) is { } e) e.Aktiv = !IstAus(alt);
        b.Protokoll.Add($"{SysZeit.Iso(jetzt)} | Wiederhergestellt: {s.Name} (Sicherung {s.Id})");
        audit?.Append(by.Name, "autostart.wiederherstellen", s.Name);
        var neuere = b.Sicherungen.Where(x => x.Id != s.Id && x.Bereich == s.Bereich && x.Name.Equals(s.Name, StringComparison.OrdinalIgnoreCase)
                && SysZeit.Lesen(x.Zeit) is { } tx && SysZeit.Lesen(s.Zeit) is { } ts && tx > ts)
            .OrderByDescending(x => SysZeit.Lesen(x.Zeit)).FirstOrDefault();
        return neuere is null ? null
            : $"Hinweis: Für „{s.Name}“ gibt es eine neuere Sicherung vom {SysZeit.TextOf(neuere.Zeit)}. Zurückgespielt wurde der ältere Stand vom {SysZeit.TextOf(s.Zeit)} – prüfe, ob das so gewollt war.";
    }

    // ---------------- Export, Vergleich ----------------

    static readonly string[] Kopf = ["Quelle", "Name", "Ort", "Befehl", "Datei", "Herausgeber", "Signatur", "Bewertung", "Aktiv", "Kennung"];

    /// <summary>Liste als CSV (Semikolon, UTF-8). Jeder Freitext läuft durch <see cref="ExportZelle"/>.</summary>
    public static string Csv(AutostartBuch b)
    {
        var sb = new StringBuilder(string.Join(';', Kopf) + "\r\n");
        foreach (var e in b.Eintraege)
            sb.Append(string.Join(';', new[] { QuelleText(e.Quelle), e.Name, e.Ort, e.Befehl, e.Datei, e.Herausgeber, e.Signatur, e.Bewertung, e.Aktiv ? "ja" : "nein", e.Id }.Select(ExportZelle.Csv))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Gespeicherten Stand einlesen (eigene CSV oder CSV im Stil von Autoruns mit Spalten wie „Entry“, „Image Path“, „Launch String“) – als Vergleichsstand.
    /// Pfade aus der Datei werden nie geöffnet oder gestartet; nur Text verglichen. Fehlende Pflichtspalten werden klar gemeldet.</summary>
    public static int VergleichEinlesen(AutostartBuch b, string csvText, string quelleName)
    {
        var zeilen = CsvZeilen(csvText);
        if (zeilen.Count == 0) throw new InvalidDataException("Die Datei ist leer.");
        var kopf = zeilen[0].Select(k => k.Trim().Trim('﻿').ToLowerInvariant()).ToList();
        int Spalte(params string[] namen) => namen.Select(n => kopf.IndexOf(n)).FirstOrDefault(i => i >= 0, -1); // Reihenfolge der Namen gilt (Launch String vor Image Path), nicht die der Kopfzeile
        int iName = Spalte("name", "entry", "eintrag"), iBefehl = Spalte("befehl", "launch string", "image path", "datei"), iQuelle = Spalte("quelle", "entry location", "ort"), iId = Spalte("kennung");
        if (iName < 0 || iBefehl < 0) throw new InvalidDataException("Die CSV hat keine Spalten „Name“/„Entry“ und „Befehl“/„Launch String“ – das ist keine Autostart-Liste.");
        var map = new Dictionary<string, string>();
        foreach (var z in zeilen.Skip(1))
        {
            string F(int i) => i >= 0 && i < z.Count ? ExportZelle.Zurueck(z[i].Trim()) : "";
            var name = F(iName); if (name.Length == 0) continue;
            var id = F(iId) is { Length: > 0 } k && Regex.IsMatch(k, "^as[0-9a-f]{12}$") ? k : IdAusText(F(iQuelle), name);
            map[id] = F(iBefehl).Length > 2000 ? F(iBefehl)[..2000] : F(iBefehl);
        }
        b.Vergleich = map; b.VergleichQuelle = quelleName.Length > 200 ? quelleName[..200] : quelleName;
        return map.Count;
    }

    static string IdAusText(string quelle, string name)
    {
        var q = new[] { QHkcuRun, QHkcuRunOnce, QHklmRun, QHklmRunOnce, QHklm32Run, QStartordner, QStartordnerAlle, QAufgabe, QDienst }.FirstOrDefault(x => QuelleText(x) == quelle || x == quelle);
        return IdVon(q ?? (QuelleAusOrt(quelle) is { Length: > 0 } o ? o : quelle), name);
    }

    /// <summary>Startort als Text (Registrierungspfad wie „HKCU\…\Run“, Autostart-Ordner, „Task Scheduler“, Dienste-Schlüssel – so steht er z. B. in Autoruns unter
    /// „Entry Location“) → Quelle von Trendo; leer, wenn unbekannt. Nur Textvergleich, es wird nichts gelesen.</summary>
    public static string QuelleAusOrt(string ort)
    {
        var o = (ort ?? "").Trim().ToUpperInvariant();
        if (o.Length == 0) return "";
        if (o.Contains(@"\STARTUP") || o.Contains("AUTOSTART-ORDNER") || o.EndsWith("STARTUP", StringComparison.Ordinal) || o.Contains(@"\AUTOSTART"))
            return o.Contains("PROGRAMDATA") || o.Contains("ALLE BENUTZER") || o.Contains("ALL USERS") ? QStartordnerAlle : QStartordner;
        if (o.Contains("TASK SCHEDULER") || o.Contains("AUFGABE") || o.Contains(@"\TASKS")) return QAufgabe;
        if (o.Contains(@"\SERVICES") || o.Contains("DIENST")) return QDienst;
        var lm = o.StartsWith("HKLM", StringComparison.Ordinal) || o.StartsWith("HKEY_LOCAL_MACHINE", StringComparison.Ordinal);
        var cu = o.StartsWith("HKCU", StringComparison.Ordinal) || o.StartsWith("HKEY_CURRENT_USER", StringComparison.Ordinal);
        var once = o.EndsWith("RUNONCE", StringComparison.Ordinal);
        if (lm) return o.Contains("WOW6432NODE") ? QHklm32Run : once ? QHklmRunOnce : QHklmRun;
        if (cu) return once ? QHkcuRunOnce : QHkcuRun;
        return "";
    }

    public static AutostartVergleich Vergleichen(AutostartBuch b)
    {
        var neu = b.Eintraege.Where(e => !b.Vergleich.ContainsKey(e.Id)).ToList();
        var weg = b.Vergleich.Keys.Where(k => b.Eintraege.All(e => e.Id != k)).Select(k => b.Vergleich[k]).ToList();
        var anders = b.Eintraege.Where(e => b.Vergleich.TryGetValue(e.Id, out var c) && !string.Equals(c, e.Befehl, StringComparison.OrdinalIgnoreCase)).ToList();
        return new(neu, weg, anders);
    }

    /// <summary>Kleiner CSV-Leser (Semikolon oder Komma, Anführungszeichen, Zeilenumbrüche in Feldern).</summary>
    public static List<List<string>> CsvZeilen(string text)
    {
        var res = new List<List<string>>(); if (string.IsNullOrEmpty(text)) return res;
        var ersteZeile = text.Split('\n')[0];
        var trenner = ersteZeile.Count(c => c == ';') >= ersteZeile.Count(c => c == ',') ? ';' : ',';
        var zeile = new List<string>(); var feld = new StringBuilder(); var inQ = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQ) { if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { feld.Append('"'); i++; } else inQ = false; } else feld.Append(c); continue; }
            if (c == '"') inQ = true;
            else if (c == trenner) { zeile.Add(feld.ToString()); feld.Clear(); }
            else if (c == '\n') { zeile.Add(feld.ToString().TrimEnd('\r')); feld.Clear(); if (zeile.Any(x => x.Length > 0)) res.Add(zeile); zeile = []; }
            else feld.Append(c);
        }
        zeile.Add(feld.ToString().TrimEnd('\r')); if (zeile.Any(x => x.Length > 0)) res.Add(zeile);
        return res;
    }

    // ---------------- KI ----------------

    static readonly Regex Befehle = new(@"\b(reg(edit)?\s|regedit|del\s|erase\s|rmdir|rd\s|format\s|schtasks|sc(\.exe)?\s+(config|delete|stop)|bcdedit|powershell|cmd(\.exe)?\s*/c|taskkill|curl\s|wget\s)", RegexOptions.IgnoreCase);

    /// <summary>Ist ein Erklärtext der KI in Ordnung? Kurz, ohne Befehle zum Abtippen, ohne Links.</summary>
    public static string? KiTextProblem(string text)
    {
        var t = (text ?? "").Trim();
        if (t.Length < 20) return "Die Erklärung ist zu kurz.";
        if (t.Length > 900) return "Die Erklärung ist zu lang (höchstens 900 Zeichen).";
        if (Befehle.IsMatch(t)) return "Die Erklärung enthält Befehle zum Abtippen – Trendo übernimmt nur Erklärungen in Alltagswörtern.";
        if (t.Contains("http://", StringComparison.OrdinalIgnoreCase) || t.Contains("https://", StringComparison.OrdinalIgnoreCase) || t.Contains("www.", StringComparison.OrdinalIgnoreCase)) return "Die Erklärung enthält Links – Trendo übernimmt keine Links aus einer KI-Antwort.";
        return null;
    }

    /// <summary>T-0821a (Sicherheitsprüfung): Was die KI vom Autostart sieht. Statt der Befehlszeile nur die Programmdatei (Argumente enthalten oft Token,
    /// Passwörter oder Schlüssel), alle Texte durch <see cref="KiSchwaerzen"/>; keine Sicherungen, kein Vergleichsstand, kein Protokoll. Die Kennungen bleiben,
    /// damit „autostart.erklaeren“ den Eintrag findet. Änderungen aus dieser Sicht werden nie übernommen – <see cref="KiPruefen"/> vergleicht mit dem vollen Stand.</summary>
    public static AutostartBuch KiSicht(AutostartBuch b)
    {
        var v = BizJson.Clone(b); v.Protokoll = []; v.Sicherungen = []; v.Vergleich = []; v.VergleichQuelle = KiSchwaerzen.Text(v.VergleichQuelle);
        foreach (var e in v.Eintraege)
        {
            e.Datei = KiSchwaerzen.Text(e.Datei); e.Befehl = e.Datei; e.Name = KiSchwaerzen.Text(e.Name); e.Ort = KiSchwaerzen.Text(e.Ort);
            e.Grund = KiSchwaerzen.Text(e.Grund); e.Herausgeber = KiSchwaerzen.Text(e.Herausgeber);
        }
        foreach (var k in v.Notizen.Keys.ToList()) v.Notizen[k] = KiSchwaerzen.Text(v.Notizen[k]);
        return v;
    }

    /// <summary>Die KI darf nur Notizen (Erklärungen) setzen – nie Einträge, Plan, Sicherungen oder den Zustand.</summary>
    public static string? KiPruefen(AutostartBuch vorher, AutostartBuch nachher)
    {
        foreach (var (k, v) in nachher.Notizen)
            if (!vorher.Notizen.TryGetValue(k, out var alt) || alt != v)
            {
                if (vorher.Eintraege.All(e => e.Id != k)) return "Die KI hat eine Notiz zu einem unbekannten Eintrag geschrieben.";
                if (KiTextProblem(v) is { } p) return p;
            }
        var a = BizJson.Clone(vorher); var c = BizJson.Clone(nachher); c.Notizen = a.Notizen;
        return Json(a).ToJsonString() == Json(c).ToJsonString() ? null : "Die KI darf in „Autostart aufräumen“ nur Erklärungen schreiben – aus- und einschalten tust du selbst mit „Ja“.";
    }
}

/// <summary>Die echte Systemschicht unter Windows: liest über die vorhandenen Leser von „System auf Gefahren prüfen“ (<see cref="SystemScan"/>) und die Dienste
/// aus der Registrierung (nur lesend). Schreibt ausschließlich Werte unter HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\{Run,StartupFolder}.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsAutostart : IAutostartSystem
{
    const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public IReadOnlyList<AutostartRoh> Lesen()
    {
        var l = new List<AutostartRoh>();
        foreach (var e in SystemScan.FromRunKeys())
        {
            var q = e.Where.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase) ? (e.Where.EndsWith("RunOnce", StringComparison.OrdinalIgnoreCase) ? Autostart.QHkcuRunOnce : Autostart.QHkcuRun)
                : e.Where.Contains("WOW6432Node", StringComparison.OrdinalIgnoreCase) ? Autostart.QHklm32Run : e.Where.EndsWith("RunOnce", StringComparison.OrdinalIgnoreCase) ? Autostart.QHklmRunOnce : Autostart.QHklmRun;
            var aktiv = true;
            if (q is Autostart.QHklmRun or Autostart.QHklm32Run) aktiv = !Autostart.IstAus(LmFreigabe(q == Autostart.QHklm32Run ? "Run32" : "Run", e.Name));
            l.Add(new(q, e.Name, e.Where, e.Command, e.File, null, aktiv));
        }
        var user = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        foreach (var e in SystemScan.FromStartupFolders([user])) l.Add(new(Autostart.QStartordner, e.Name, e.Where, e.Command, e.File, null, true));
        foreach (var e in SystemScan.FromStartupFolders([Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup)]))
            l.Add(new(Autostart.QStartordnerAlle, e.Name, e.Where, e.Command, e.File, null, !Autostart.IstAus(LmFreigabe("StartupFolder", Path.GetFileName(e.Where)))));
        foreach (var e in SystemScan.FromScheduledTasks(out _))
        {
            var aus = e.Name.EndsWith(" (ausgeschaltet)", StringComparison.Ordinal);
            l.Add(new(Autostart.QAufgabe, aus ? e.Name[..^" (ausgeschaltet)".Length] : e.Name, e.Where, e.Command, e.File, e.DeclaredPublisher, !aus));
        }
        l.AddRange(Dienste());
        return l;
    }

    static byte[]? LmFreigabe(string bereich, string name)
    {
        try { using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(Approved + bereich, writable: false); return k?.GetValue(name) as byte[]; }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return null; }
    }

    /// <summary>Automatisch startende Dienste (Start = 2) mit eigenem Prozess – nur gelesen.</summary>
    static IEnumerable<AutostartRoh> Dienste()
    {
        var l = new List<AutostartRoh>();
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services", writable: false);
            if (k is null) return l;
            foreach (var n in k.GetSubKeyNames())
            {
                try
                {
                    using var s = k.OpenSubKey(n, writable: false); if (s is null) continue;
                    if (s.GetValue("Start") is not int start || start != 2) continue;
                    if (s.GetValue("Type") is not int typ || (typ & 0x30) == 0) continue; // nur Dienste mit Prozess, keine Treiber
                    var bild = Environment.ExpandEnvironmentVariables(s.GetValue("ImagePath") as string ?? "");
                    if (bild.Length == 0) continue;
                    var anzeige = s.GetValue("DisplayName") as string ?? n;
                    if (anzeige.StartsWith('@')) anzeige = n;
                    l.Add(new(Autostart.QDienst, anzeige, @"HKLM\SYSTEM\CurrentControlSet\Services\" + n, bild, SystemScan.FileFromCommand(bild), null, true));
                }
                catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { /* einzelner Dienst nicht lesbar – wird nicht angezeigt */ }
            }
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { /* Diensteliste nicht lesbar */ }
        return l;
    }

    public SignatureInfo Signatur(string datei) => Authenticode.Check(datei);
    public bool Existiert(string datei) => File.Exists(datei);

    public byte[]? Freigabe(string bereich, string name)
    {
        Bereich(bereich);
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Approved + bereich, writable: false);
        return k?.GetValue(name) as byte[];
    }

    public void FreigabeSetzen(string bereich, string name, byte[]? wert)
    {
        Bereich(bereich);
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Approved + bereich, writable: true);
        if (wert is null) k.DeleteValue(name, throwOnMissingValue: false);
        else k.SetValue(name, wert, Microsoft.Win32.RegistryValueKind.Binary);
    }

    static void Bereich(string b) { if (b is not ("Run" or "StartupFolder")) throw new ArgumentException("Trendo ändert nur eigene Autostart-Einträge."); }
}
