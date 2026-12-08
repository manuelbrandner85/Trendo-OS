using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Sichern;

// ===================== T-0821c STUDIO-BACKUP-01 „Sicherung & Wiederherstellen“ (Etappe 0.9.139 System) =====================
// Clean-Room nach der Arbeitsweise von Duplicati (Hauptvorbild: Sicherungsaufträge mit Quellen, Ziel, Aufbewahrung, Verschlüsselung; Wiederherstellen
// einzelner Dateien mit Suche und Wahl „Original ersetzen oder anderer Ordner“), Veeam Agent (Datei-Sicherung, Prüfen), Macrium Reflect (Prüfen eines Stands)
// und restic (Aufbewahrung je Tag/Monat, Trockenlauf). Nur Vorbild – kein Code, keine Texte, keine Grafiken. Quellen in docs/claude/vorbilder/sicherung-duplicati-veeam.md.
//
// Abgrenzung: „Daten schützen“ (CORE-11) sichert mit restic entdoppelt und verschlüsselt (braucht das Werkzeug restic) und sichert Trendos eigene Daten.
// Dieses Studio verwaltet Sicherungsaufträge für eigene Ordner in einem OFFENEN Format, das sich auch ohne Trendo lesen lässt (Ordner oder ZIP mit
// Prüfsummen-Liste), prüft Stände und spielt einzelne Dateien oder ganze Stände zurück. Ehrlich: kein Systemabbild, keine Bare-Metal-Wiederherstellung.

public enum SicherFormat { Ordner, Zip }

public sealed class SicherAuftrag
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<string> Quellen { get; set; } = [];
    public string Ziel { get; set; } = "";
    public SicherFormat Format { get; set; } = SicherFormat.Zip;
    /// <summary>Nur mit ZIP: AES-256-GCM, Passwort wird nie gespeichert.</summary>
    public bool Verschluesselt { get; set; }
    /// <summary>T-0825d: Unverändertes aus dem letzten Stand mitnutzen statt neu schreiben (<c>SicherungSparsam.cs</c>). Jeder Stand bleibt für sich vollständig.</summary>
    public bool NurGeaendert { get; set; }
    public List<string> Ausschliessen { get; set; } = [.. Sicherung.StandardAusschluss];
    /// <summary>Aufbewahrung wie bei restic: die letzten N Stände, je Tag (letzte N Tage mit Stand) und je Monat den neuesten.</summary>
    public int BehaltenLetzte { get; set; } = 5;
    public int BehaltenTage { get; set; } = 7;
    public int BehaltenMonate { get; set; } = 6;
    public int ErinnernTage { get; set; } = 7;
    public string LetzterLauf { get; set; } = "";
}

public sealed class SicherEintrag
{
    public string Zeit { get; set; } = "";
    public string Auftrag { get; set; } = "";
    public string Was { get; set; } = "";
    public string Ergebnis { get; set; } = "";
}

/// <summary>Dokument des Programms (.tdoc): Aufträge, Auswahl, Protokoll. Passwörter stehen nie darin.</summary>
public sealed class SicherBuch
{
    public List<SicherAuftrag> Auftraege { get; set; } = [];
    public string Aktiv { get; set; } = "";
    public List<SicherEintrag> Protokoll { get; set; } = [];
}

public sealed class SicherQuelle { public int Nr { get; set; } public string Pfad { get; set; } = ""; public string Name { get; set; } = ""; }
public sealed class SicherDatei { public int Q { get; set; } public string Pfad { get; set; } = ""; public long Groesse { get; set; } public string Geaendert { get; set; } = ""; public string Sha256 { get; set; } = "";
    // T-0825d, nur bei „Nur Geändertes neu speichern“: Kennung der Quelldatei, zuletzt ganz geprüft (UTC), ZIP-Teil und Name darin
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Kennung { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Geprueft { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Teil { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Eintrag { get; set; }
}

/// <summary>Inhaltsliste eines Stands (manifest.json) – liegt im Stand und beschreibt jede Datei mit Größe, Änderungszeit (UTC) und SHA-256.</summary>
public sealed class SicherManifest
{
    public string Format { get; set; } = Sicherung.ManifestFormat;
    public int Version { get; set; } = 1;
    public string Auftrag { get; set; } = "";
    public string Erstellt { get; set; } = "";
    public List<SicherQuelle> Quellen { get; set; } = [];
    public List<SicherDatei> Dateien { get; set; } = [];
    public List<string> NichtGesichert { get; set; } = [];
    public bool Vollstaendig { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<SicherTeil>? Teile { get; set; }
}

/// <summary>„Teile“ (T-0825d): Ordner „stand-….teile“ aus ZIP-Teilen und inhalt.zip.</summary>
public enum StandArt { Ordner, Zip, Tresor, Teile }

/// <summary>Ein Stand auf dem Sicherungslaufwerk.</summary>
public sealed record SicherStand(string Pfad, StandArt Art, DateTimeOffset Zeit, long Groesse)
{
    public string Name => Path.GetFileName(Pfad);
    public bool Verschluesselt => Art == StandArt.Tresor || Art == StandArt.Teile && File.Exists(System.IO.Path.Combine(Pfad, Sicherung.InhaltName + Tresor.Endung));
}

public sealed record SicherErgebnis(SicherStand Stand, int Dateien, long Bytes, IReadOnlyList<string> NichtGesichert)
{
    public bool Vollstaendig => NichtGesichert.Count == 0;
    /// <summary>T-0825d: davon wirklich neu geschrieben (null = alles, normaler Stand).</summary>
    public long? NeuBytes { get; init; }
    public IReadOnlyList<string> Hinweise { get; init; } = [];
}

public sealed record PruefBericht(int Ok, IReadOnlyList<string> Fehlend, IReadOnlyList<string> Veraendert, IReadOnlyList<string> Ungueltig, int Dateien)
{
    public bool Gut => Fehlend.Count == 0 && Veraendert.Count == 0 && Ungueltig.Count == 0;
    public string Satz => Gut ? $"Geprüft: alle {Ok} Dateien vollständig und unverändert (SHA-256 stimmt)."
        : $"Prüfung mit Befund: {Ok} von {Dateien} in Ordnung, {Fehlend.Count} fehlen, {Veraendert.Count} verändert, {Ungueltig.Count} ungültige Einträge.";
}

public enum RueckAktion { Anlegen, Ueberspringen, Ersetzen }

public sealed class RueckZeile
{
    public required SicherDatei Datei { get; init; }
    public required string Ziel { get; init; }
    /// <summary>Ordner, in dem <see cref="Ziel"/> liegen muss (Originalort der Quelle oder gewählter Zielordner) – auch beim Ausführen geprüft.</summary>
    public string Wurzel { get; init; } = "";
    public bool Vorhanden { get; init; }
    public RueckAktion Aktion { get; set; }
}

public sealed record RueckPlan(SicherStand Stand, IReadOnlyList<RueckZeile> Zeilen, string Wohin)
{
    public int Zahl(RueckAktion a) => Zeilen.Count(z => z.Aktion == a);
}

public sealed record RueckErgebnis(int Angelegt, int Ersetzt, int Uebersprungen, int Fehler, IReadOnlyList<string> Meldungen);

public static partial class Sicherung
{
    public const string ManifestFormat = "trendo-sicherung";
    public const string ManifestName = "manifest.json";
    public const string DatenOrdner = "daten";
    public const int MaxAuftraege = 30;
    public const int MaxProtokoll = 200;
    public static readonly string[] StandardAusschluss = ["desktop.ini", "Thumbs.db", "~$*", "*.tmp", "$RECYCLE.BIN\\", "System Volume Information\\", Abgleich.Versionsordner + "\\"];

    /// <summary>Ehrliche Grenze – steht im Programm, in der Hilfe und in der Doku.</summary>
    public const string Grenze = "Gesichert werden Dateien und Ordner. Ein Abbild von Windows (Systemabbild) oder eine Wiederherstellung auf einen leeren PC (Bare-Metal) macht dieses Programm nicht – dafür ist das Windows-eigene „Wiederherstellungslaufwerk“ da.";
    public const string Abgrenzung = "Unterschied zu „Daten schützen“: dort sichert restic entdoppelt und verschlüsselt (Werkzeug nötig). Hier entstehen Stände als Ordner oder ZIP mit Prüfsummen-Liste – lesbar auch ohne Trendo.";
    public const string NurErwachsene = "Sichern, Zurückspielen und Aufräumen ändern Dateien auf dem PC. Das darf nur ein Erwachsenen-Profil. Ansehen und Prüfen geht. Es wurde nichts geändert.";

    // ---------------- Dokument ----------------

    /// <summary>T-0821i Nachtrag (Befund 2): Kennungen aus dem Dokument sind fremde Daten – ungültige werden durch eine feste gültige ersetzt (<see cref="DokumentIds.Sicher"/>).</summary>
    public static SicherBuch Lesen(JsonObject d)
    {
        var b = BizJson.From<SicherBuch>(d);
        foreach (var a in b.Auftraege) a.Id = DokumentIds.Sicher(a.Id);
        if (b.Aktiv.Length > 0) b.Aktiv = DokumentIds.Sicher(b.Aktiv);
        return b;
    }
    public static JsonObject Json(SicherBuch b) => BizJson.To(b);
    public static JsonObject Neu() => Json(new SicherBuch());
    public static SicherAuftrag? Aktiver(SicherBuch b) => b.Auftraege.FirstOrDefault(a => a.Id == b.Aktiv) ?? b.Auftraege.FirstOrDefault();

    public static SicherAuftrag NeuerAuftrag(SicherBuch b, string name = "")
    {
        if (b.Auftraege.Count >= MaxAuftraege) throw new InvalidOperationException($"Höchstens {MaxAuftraege} Aufträge je Dokument.");
        var a = new SicherAuftrag { Id = BizJson.NewId("s"), Name = name.Length > 0 ? name : $"Sicherung {b.Auftraege.Count + 1}" };
        b.Auftraege.Add(a); b.Aktiv = a.Id; return a;
    }

    public static JsonObject Beispiel()
    {
        var b = new SicherBuch();
        var a = NeuerAuftrag(b, "Dokumente wöchentlich"); a.Format = SicherFormat.Zip; a.ErinnernTage = 7;
        var c = NeuerAuftrag(b, "Fotos verschlüsselt"); c.Format = SicherFormat.Zip; c.Verschluesselt = true; c.BehaltenLetzte = 3; c.ErinnernTage = 30;
        b.Aktiv = a.Id; return Json(b);
    }

    /// <summary>T-0821k W3: Was die KI von den Sicherungsaufträgen sieht – Quellen, Ziel, Namen und Protokoll durch <see cref="Trendo.Core.Sys.Aufraeumen.KiSchwaerzen"/>
    /// (Benutzerordner → „&lt;benutzer&gt;“). Die KI-Aktion arbeitet am echten Dokument; Änderungen aus dieser Sicht werden nie übernommen.</summary>
    public static SicherBuch KiSicht(SicherBuch b)
    {
        var v = BizJson.Clone(b);
        foreach (var a in v.Auftraege) { a.Quellen = [.. a.Quellen.Select(Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text)]; a.Ziel = Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text(a.Ziel); a.Name = Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text(a.Name); }
        foreach (var e in v.Protokoll) { e.Auftrag = Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text(e.Auftrag); e.Was = Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text(e.Was); e.Ergebnis = Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text(e.Ergebnis); }
        return v;
    }

    public static bool Faellig(SicherAuftrag a, DateTimeOffset jetzt) =>
        a.ErinnernTage > 0 && (Zeit.Lesen(a.LetzterLauf) is not { } t || jetzt - t >= TimeSpan.FromDays(a.ErinnernTage));

    /// <summary>Was an einem Auftrag fehlt – leer = bereit zum Sichern.</summary>
    public static List<string> Pruefen(SicherAuftrag a)
    {
        var e = new List<string>();
        if (a.Name.Trim().Length == 0) e.Add("Der Auftrag braucht einen Namen.");
        if (!DokumentIds.Gueltig(a.Id)) e.Add("Die Kennung des Auftrags ist ungültig – bitte den Auftrag neu anlegen."); // T-0821i Nachtrag (Befund 2)
        if (a.Quellen.Count == 0) e.Add("Es ist noch kein Ordner zum Sichern gewählt.");
        var zv = "";
        if (a.Ziel.Trim().Length == 0) e.Add("Es ist noch kein Sicherungsziel gewählt (z. B. ein Ordner auf einer USB-Platte).");
        else if (SicherPfade.OrdnerProblem(a.Ziel, true, out zv) is { } zp) e.Add("Ziel: " + zp);
        foreach (var q in a.Quellen)
        {
            if (SicherPfade.OrdnerProblem(q, false, out var qv) is { } qp) { e.Add($"Quelle „{q}“: {qp}"); continue; }
            if (!Directory.Exists(qv)) e.Add($"Quelle „{qv}“ gibt es nicht.");
            if (zv.Length > 0 && (SicherPfade.Innerhalb(zv, qv) || SicherPfade.Innerhalb(qv, zv))) e.Add($"Ziel und Quelle „{qv}“ liegen ineinander – die Sicherung würde sich selbst sichern. Bitte ein anderes Ziel wählen (z. B. USB-Platte).");
        }
        if (a.Verschluesselt && a.Format != SicherFormat.Zip) e.Add("Verschlüsseln geht nur mit dem Format ZIP.");
        if (a.BehaltenLetzte < 1) e.Add("Mindestens der letzte Stand bleibt immer (Behalten: mindestens 1).");
        foreach (var m in a.Ausschliessen) if (DateiFilter.MusterProblem(m) is { } mp) e.Add("Filter: " + mp);
        return e;
    }

    /// <summary>Ordner des Auftrags im Ziel: lesbarer Name + Kennung (zwei Aufträge mit gleichem Namen räumen sich nie gegenseitig auf).</summary>
    /// <remarks>T-0821i Nachtrag (Befund 2): Die Kennung kommt aus dem Dokument – nur gültige Kennungen (<see cref="DokumentIds"/>), und das Ergebnis
    /// muss im Ziel liegen. Alle Wege, die im Auftragsordner anlegen, auflisten oder löschen, holen ihn hier.</remarks>
    public static string AuftragsOrdner(SicherAuftrag a)
    {
        if (SicherPfade.OrdnerProblem(a.Ziel, true, out var z) is { } zp) throw new InvalidOperationException("Ziel: " + zp);
        var id = DokumentIds.Pruefen(a.Id);
        var name = new string(a.Name.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' ? c : '_').ToArray()).Trim();
        if (name.Length > 60) name = name[..60].Trim();
        return DokumentIds.Unter(z, (name.Length == 0 ? "Sicherung" : name) + " - " + id);
    }

    [GeneratedRegex(@"^stand-(\d{8})-(\d{6})Z(\.zip(\.tsich)?|\.teile)?$", RegexOptions.CultureInvariant)]
    private static partial Regex StandName();

    static string StandStempel(DateTimeOffset t) => "stand-" + t.ToUniversalTime().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "Z";

    /// <summary>Alle fertigen Stände eines Auftrags (neueste zuerst). Unfertige („.partial“) zählen nicht.</summary>
    public static List<SicherStand> Staende(SicherAuftrag a)
    {
        // T-0821i Nachtrag: ohne gültiges Ziel oder mit ungültiger Kennung gibt es keine Stände (Anzeige ohne Fehler; Sichern und Aufräumen lehnen ab)
        if (SicherPfade.OrdnerProblem(a.Ziel, true, out _) is not null || !DokumentIds.Gueltig(a.Id)) return [];
        var dir = AuftragsOrdner(a);
        return Directory.Exists(dir) ? StaendeIn(dir) : [];
    }

    /// <summary>Stände in einem beliebigen Ordner (auch einer fremden Sicherung, die die Person öffnet).</summary>
    public static List<SicherStand> StaendeIn(string dir)
    {
        var l = new List<SicherStand>();
        foreach (var p in Directory.EnumerateFileSystemEntries(dir))
        {
            var m = StandName().Match(Path.GetFileName(p));
            if (!m.Success || !DateTimeOffset.TryParseExact(m.Groups[1].Value + m.Groups[2].Value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t)) continue;
            var art = m.Groups[3].Value == ".teile" ? StandArt.Teile : m.Groups[4].Success ? StandArt.Tresor : m.Groups[3].Success ? StandArt.Zip : StandArt.Ordner;
            var istOrdner = art is StandArt.Ordner or StandArt.Teile;
            if (istOrdner ? !Directory.Exists(p) : !File.Exists(p)) continue;
            if (File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint)) continue;
            l.Add(new SicherStand(p, art, t, art switch { StandArt.Ordner => 0, StandArt.Teile => new DirectoryInfo(p).EnumerateFiles().Sum(f => f.Length), _ => new FileInfo(p).Length }));
        }
        return [.. l.OrderByDescending(s => s.Zeit)];
    }

    /// <summary>Einen Stand öffnen, den die Person selbst auswählt (Ordner „stand-…“ oder Datei „stand-….zip“/„.zip.tsich“) – fremde Herkunft möglich.</summary>
    public static SicherStand? StandAus(string pfad)
    {
        if (SichererPfad.Grund(pfad, null, out var voll) is not null) return null;
        if (Path.GetFileName(voll) is InhaltName or InhaltName + Tresor.Endung) voll = Path.GetDirectoryName(voll) ?? voll; // T-0825d: Inhalt eines „.teile“-Stands gewählt
        var m = StandName().Match(Path.GetFileName(voll.TrimEnd('\\')));
        if (!m.Success || Path.GetDirectoryName(voll.TrimEnd('\\')) is not { } eltern) return null;
        return StaendeIn(eltern).FirstOrDefault(s => string.Equals(s.Pfad, voll.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
    }

    // ---------------- Sichern ----------------

    /// <summary>Freier Platz auf dem Ziel; Tests ersetzen das.</summary>
    public static Func<string, long> FreierPlatz { get; set; } = ziel => new DriveInfo(Path.GetPathRoot(ziel)!).AvailableFreeSpace;

    /// <summary>Was gesichert würde (Trockenlauf, ändert nichts): Dateien je Quelle und Gesamtgröße.</summary>
    public static (List<(int Q, string Quelle, string Rel, FileInfo Info)> Dateien, List<string> Hinweise) Sammeln(SicherAuftrag a, CancellationToken ct = default)
    {
        var f = new DateiFilter(a.Ausschliessen.Append(Abgleich.Versionsordner + "\\"));
        var l = new List<(int, string, string, FileInfo)>(); var h = new List<string>();
        var zielOrdner = AuftragsOrdner(a);
        for (var i = 0; i < a.Quellen.Count; i++)
        {
            SicherPfade.OrdnerProblem(a.Quellen[i], false, out var q);
            var (dateien, _) = Abgleich.Einlesen(q, f, h, ct);
            foreach (var rel in dateien.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var voll = Path.Combine(q, rel);
                if (SicherPfade.Innerhalb(voll, zielOrdner)) continue; // nie die eigene Sicherung mitsichern
                l.Add((i + 1, q, rel, new FileInfo(voll)));
            }
        }
        return (l, h);
    }

    /// <summary>Neuen Stand anlegen. Nur Erwachsene. Entsteht erst unter einem Zwischennamen („.partial“) und bekommt den echten Namen erst, wenn alles
    /// und die Inhaltsliste geschrieben sind – ein abgebrochener Stand sieht nie fertig aus. Dateien, die gerade belegt sind, stehen in der Liste
    /// „nicht gesichert“ (der Stand gilt dann als unvollständig). <paramref name="passwort"/> nur bei verschlüsselten Aufträgen, wird nicht gespeichert.</summary>
    public static SicherErgebnis Sichern(Principal wer, SicherAuftrag a, string? passwort, DateTimeOffset jetzt, AuditLog? audit, Action<int, int, string>? fortschritt = null, CancellationToken ct = default, int wiederholungen = Tresor.Wiederholungen, bool allesPruefen = false)
    {
        Rbac.DemandSoftware(wer, "Sicherung anlegen: " + a.Name, audit, NurErwachsene);
        if (Pruefen(a) is { Count: > 0 } fehler) throw new InvalidOperationException(string.Join(" ", fehler));
        if (a.Verschluesselt && Tresor.PasswortProblem(passwort) is { } pp) throw new InvalidOperationException(pp);
        if (a.NurGeaendert) return SichernSparsam(wer, a, passwort, jetzt, audit, fortschritt, ct, wiederholungen, allesPruefen); // T-0825d
        var (dateien, hinweise) = Sammeln(a, ct);
        var dir = AuftragsOrdner(a); Directory.CreateDirectory(dir);
        var summe = dateien.Sum(d => d.Info.Length);
        var frei = FreierPlatz(dir);
        if (summe > frei) throw new IOException($"Auf dem Ziel ist zu wenig Platz: gebraucht etwa {Zeit.Groesse(summe)}, frei {Zeit.Groesse(frei)}. Es wurde nichts gesichert.");
        var name = StandStempel(jetzt);
        var m = new SicherManifest { Auftrag = a.Name, Erstellt = Zeit.Iso(jetzt) };
        for (var i = 0; i < a.Quellen.Count; i++) { SicherPfade.OrdnerProblem(a.Quellen[i], false, out var q); m.Quellen.Add(new SicherQuelle { Nr = i + 1, Pfad = q, Name = Path.GetFileName(q.TrimEnd('\\')) is { Length: > 0 } n ? n : "Laufwerk" }); }
        m.NichtGesichert.AddRange(hinweise.Where(x => x.StartsWith("Ordner nicht lesbar", StringComparison.Ordinal)));
        long bytes = 0; var nr = 0;
        string fertig;
        if (a.Format == SicherFormat.Ordner)
        {
            var tmp = Path.Combine(dir, name + ".partial");
            Directory.CreateDirectory(tmp);
            try
            {
                foreach (var (q, quelle, rel, info) in dateien)
                {
                    ct.ThrowIfCancellationRequested(); fortschritt?.Invoke(++nr, dateien.Count, rel);
                    var ziel = Path.Combine(tmp, DatenOrdner, q.ToString(CultureInfo.InvariantCulture), rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
                    try
                    {
                        SicherDatei sd;
                        using (var von = Oeffnen(info.FullName))
                        using (var nach = new FileStream(ziel, FileMode.CreateNew, FileAccess.Write))
                            sd = Kopieren(von, nach, q, rel, info);
                        File.SetLastWriteTimeUtc(ziel, info.LastWriteTimeUtc); // T-0821k K1: Zeit nach dem Lesen (Kopieren frischt info auf)
                        m.Dateien.Add(sd); bytes += sd.Groesse;
                    }
                    catch (IOException e) when (Abbruchgrund(e, tmp, quelle) is { } grund) { throw new IOException(grund, e); } // T-0825d: volles oder abgezogenes Ziel ist kein „nicht gesichert“
                    catch (IOException e) { m.NichtGesichert.Add($"{rel}: {e.Message}"); TeilWeg(ziel); }
                    catch (UnauthorizedAccessException e) { m.NichtGesichert.Add($"{rel}: {e.Message}"); TeilWeg(ziel); }
                }
                m.Vollstaendig = m.NichtGesichert.Count == 0;
                File.WriteAllText(Path.Combine(tmp, ManifestName), ManifestText(m), new UTF8Encoding(false));
                fertig = Path.Combine(dir, name);
                Directory.Move(tmp, fertig);
            }
            catch (Exception e) when (e is OperationCanceledException or IOException or UnauthorizedAccessException or CryptographicException) { Aufraeumen(tmp, audit, wer); throw; } // halber Stand bleibt nie liegen
        }
        else
        {
            fertig = Path.Combine(dir, name + ".zip" + (a.Verschluesselt ? Tresor.Endung : ""));
            var tmp = fertig + ".partial";
            try
            {
                using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
                using (var hinein = a.Verschluesselt ? new Tresor.Schreiber(fs, passwort!, wiederholungen, offenLassen: true) : (Stream)fs)
                {
                    using (var zip = new ZipArchive(hinein, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: Encoding.UTF8))
                    {
                        foreach (var (q, quelle, rel, info) in dateien)
                        {
                            ct.ThrowIfCancellationRequested(); fortschritt?.Invoke(++nr, dateien.Count, rel);
                            // T-0821k K2: erst ganz lesen (Zwischenspeicher), dann in die ZIP – ein Lesefehler mitten in der Datei verwirft nur diesen Eintrag
                            // (Liste „nicht gesichert“), die ZIP bekommt nie einen halben Eintrag. Schreibfehler am Ziel brechen weiter den ganzen Stand ab.
                            Stream puffer; SicherDatei sd;
                            try { (puffer, sd) = Zwischenspeichern(info, q, rel); }
                            catch (IOException e) when (!Directory.Exists(quelle)) { throw new IOException(Abbruchgrund(e, dir, quelle) ?? e.Message, e); } // T-0825d: Quelle abgezogen
                            catch (IOException e) { m.NichtGesichert.Add($"{rel}: {e.Message}"); continue; }
                            catch (UnauthorizedAccessException e) { m.NichtGesichert.Add($"{rel}: {e.Message}"); continue; }
                            using (puffer)
                            {
                                var entry = zip.CreateEntry(EintragName(q, rel), CompressionLevel.Optimal);
                                entry.LastWriteTime = info.LastWriteTimeUtc < new DateTime(1980, 1, 2) ? new DateTimeOffset(1980, 1, 2, 0, 0, 0, TimeSpan.Zero) : new DateTimeOffset(info.LastWriteTimeUtc);
                                using var nach = entry.Open();
                                puffer.Position = 0; puffer.CopyTo(nach, 1 << 16);
                                m.Dateien.Add(sd); bytes += sd.Groesse;
                            }
                        }
                        m.Vollstaendig = m.NichtGesichert.Count == 0;
                        using var mf = new StreamWriter(zip.CreateEntry(ManifestName, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
                        mf.Write(ManifestText(m));
                    }
                }
                File.Move(tmp, fertig);
            }
            catch (Exception e) when (e is OperationCanceledException or IOException or UnauthorizedAccessException or CryptographicException) { Aufraeumen(tmp, audit, wer); throw; } // halber Stand bleibt nie liegen
        }
        var stand = StaendeIn(dir).First(s => string.Equals(s.Pfad, fertig, StringComparison.OrdinalIgnoreCase));
        audit?.Append(wer.Name, "sicherung.lauf", $"{a.Name}: {m.Dateien.Count} Dateien, {m.NichtGesichert.Count} nicht gesichert → {stand.Name}");
        return new SicherErgebnis(stand, m.Dateien.Count, bytes, m.NichtGesichert);
    }

    /// <summary>Teil einer abgebrochenen Datei im eigenen „.partial“-Stand entfernen (gehört Trendo, keine Datei der Person).</summary>
    static void TeilWeg(string datei)
    {
        if (!File.Exists(datei)) return;
        File.Delete(datei);
    }

    /// <summary>Abgebrochenen eigenen Zwischenstand („.partial“) entfernen. Fehler werden protokolliert, der Abbruch wird trotzdem gemeldet.</summary>
    static void Aufraeumen(string tmp, AuditLog? audit, Principal wer)
    {
        try
        {
            if (!tmp.EndsWith(".partial", StringComparison.Ordinal)) return;
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true); else if (File.Exists(tmp)) File.Delete(tmp);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { audit?.Append(wer.Name, "sicherung.aufraeumen", $"Zwischenstand blieb liegen: {Path.GetFileName(tmp)} ({e.Message})"); }
    }

    static Stream Oeffnen(string datei) => new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16);

    /// <summary>Kopiert und berechnet dabei SHA-256. T-0821k K1: Größe = tatsächlich gelesene Bytes, Zeit = Änderungszeit nach dem Lesen
    /// (<paramref name="info"/> wird aufgefrischt) – eine Datei, die während der Sicherung wächst, passt so zu ihrer Prüfsumme.</summary>
    static SicherDatei Kopieren(Stream von, Stream nach, int q, string rel, FileInfo info)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buf = new byte[1 << 16]; int n; long gelesen = 0;
        while ((n = von.Read(buf, 0, buf.Length)) > 0) { h.AppendData(buf, 0, n); nach.Write(buf, 0, n); gelesen += n; }
        var vorher = info.LastWriteTimeUtc; info.Refresh();
        var zeit = info.Exists ? info.LastWriteTimeUtc : vorher;
        return new SicherDatei { Q = q, Pfad = rel.Replace('\\', '/'), Groesse = gelesen, Geaendert = Zeit.Iso(zeit), Sha256 = Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant() };
    }

    /// <summary>Bis zu dieser Größe liest der ZIP-Weg eine Datei in den Arbeitsspeicher, größere in eine Zwischendatei im Temp-Ordner des Kontos (sofort gelöscht).</summary>
    const long ZwischenImSpeicher = 32L * 1024 * 1024;
    /// <summary>T-0821k2 – nur Tests: kleinere Grenze für den Arbeitsspeicher, damit schon kleine Dateien den Weg über die Zwischendatei nehmen.</summary>
    public static long? ZwischenGrenzeTest { get => _grenze.Value; set => _grenze.Value = value; }
    static readonly AsyncLocal<long?> _grenze = new(); static readonly AsyncLocal<string?> _ordner = new(); static readonly AsyncLocal<Action<string>?> _beobachter = new(); // je Testablauf, nie global
    /// <summary>T-0821k2 – nur Tests: eigener Ordner statt %TEMP%\trendo-sicherung.</summary>
    public static string? ZwischenOrdnerTest { get => _ordner.Value; set => _ordner.Value = value; }
    /// <summary>T-0821k2 – nur Tests: wird mit dem Pfad einer Zwischendatei aufgerufen, solange sie noch offen ist (Prüfung, dass kein Klartext auf der Platte liegt).</summary>
    public static Action<string>? ZwischenBeobachterTest { get => _beobachter.Value; set => _beobachter.Value = value; }
    /// <summary>Ordner der Zwischendateien (eigener Unterordner im Temp-Ordner des Kontos).</summary>
    public static string ZwischenOrdner => ZwischenOrdnerTest ?? Path.Combine(Path.GetTempPath(), "trendo-sicherung");
    static readonly System.Text.RegularExpressions.Regex ZwischenName = new(@"^trendo-sicherung-[0-9a-f]{8}\.tmp$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>T-0821k2: verwaiste eigene Zwischendateien (nach Absturz oder Stromausfall) entfernen – nur „trendo-sicherung-xxxxxxxx.tmp“ im eigenen
    /// Unterordner und nur älter als 1 Tag, damit ein laufender Vorgang nie gestört wird. Die Dateien sind ohnehin verschlüsselt (Schlüssel nur im
    /// Arbeitsspeicher, nach dem Vorgang weg) – das Aufräumen gibt nur den Platz frei. Gibt die Zahl entfernter Dateien zurück.</summary>
    public static int ZwischendateienAufraeumen(DateTimeOffset jetzt)
    {
        var dir = ZwischenOrdner; var n = 0;
        if (!Directory.Exists(dir)) return 0;
        foreach (var f in Directory.EnumerateFiles(dir, "trendo-sicherung-*.tmp", SearchOption.TopDirectoryOnly))
        {
            if (!ZwischenName.IsMatch(Path.GetFileName(f))) continue;
            try
            {
                if (File.GetLastWriteTimeUtc(f) > jetzt.UtcDateTime.AddDays(-1)) continue;
                File.Delete(f); n++;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine($"T-0821k2: Zwischendatei bleibt liegen ({Path.GetFileName(f)}): {e.Message}"); }
        }
        return n;
    }

    /// <summary>Neue Zwischendatei im eigenen Ordner – immer mit zufälligem Schlüssel nur im Arbeitsspeicher verschlüsselt (<see cref="GeschuetzterPuffer"/>),
    /// beim Schließen sofort gelöscht. So liegt auch bei verschlüsselten Aufträgen nie Klartext auf der Platte, auch nicht nach einem Absturz.</summary>
    static GeschuetzterPuffer NeueZwischendatei(out string datei)
    {
        datei = Path.Combine(Directory.CreateDirectory(ZwischenOrdner).FullName, "trendo-sicherung-" + Guid.NewGuid().ToString("N")[..8] + ".tmp");
        return new GeschuetzterPuffer(new FileStream(datei, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read, 1 << 16, FileOptions.DeleteOnClose));
    }

    /// <summary>T-0821k K2: Datei vollständig lesen (Arbeitsspeicher oder verschlüsselte Zwischendatei mit DeleteOnClose, T-0821k2) und dabei prüfen. Wirft IOException bzw.
    /// UnauthorizedAccessException, wenn die Datei nicht ganz gelesen werden kann – dann wird nichts in die ZIP geschrieben.</summary>
    static (Stream Puffer, SicherDatei Datei) Zwischenspeichern(FileInfo info, int q, string rel)
    {
        using var von = Oeffnen(info.FullName);
        string? datei = null;
        Stream puffer = info.Length <= (ZwischenGrenzeTest ?? ZwischenImSpeicher) ? new MemoryStream() : NeueZwischendatei(out datei);
        try { var sd = Kopieren(von, puffer, q, rel, info); puffer.Flush(); if (datei is not null) ZwischenBeobachterTest?.Invoke(datei); return (puffer, sd); }
        catch { puffer.Dispose(); throw; }
    }

    static string EintragName(int q, string rel) => DatenOrdner + "/" + q.ToString(CultureInfo.InvariantCulture) + "/" + rel.Replace('\\', '/');

    static readonly JsonSerializerOptions MJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static string ManifestText(SicherManifest m) => JsonSerializer.Serialize(m, MJson);

    // ---------------- Lesen (Prüfen, Inhalt, Zurückspielen) ----------------

    /// <summary>Geöffneter Stand zum Lesen. Verschlüsselte Stände werden in eine Zwischendatei entschlüsselt, die beim Schließen sofort gelöscht wird
    /// (FileOptions.DeleteOnClose). T-0821k2: Die Zwischendatei ist mit einem zufälligen Schlüssel nur im Arbeitsspeicher verschlüsselt – kein Klartext auf der Platte.</summary>
    public sealed class Leser : IDisposable
    {
        readonly ZipArchive? _zip; readonly Stream? _strom; readonly string? _ordner;
        readonly string? _passwort; ZipArchive? _teil; string _teilName = ""; // T-0825d: der gerade offene ZIP-Teil
        public SicherStand Stand { get; }
        public SicherManifest Manifest { get; }
        /// <summary>Einträge, deren Pfad unzulässig ist (fremde oder veränderte Inhaltsliste) – werden nie zurückgespielt.</summary>
        public List<string> Ungueltig { get; } = [];

        public Leser(SicherStand s, string? passwort)
        {
            Stand = s;
            _passwort = passwort;
            if (s.Art == StandArt.Ordner) _ordner = s.Pfad;
            else if (s.Art == StandArt.Teile)
            {
                _ordner = s.Pfad; var inhalt = TeilDatei(s.Pfad, Path.GetFileNameWithoutExtension(InhaltName));
                if (!File.Exists(inhalt)) throw new InvalidDataException("Im Stand fehlt die Inhaltsliste (inhalt.zip) – er ist unvollständig oder keine Trendo-Sicherung.");
                (_strom, _zip) = ZipOeffnen(inhalt, s.Verschluesselt, passwort);
            }
            else (_strom, _zip) = ZipOeffnen(s.Pfad, s.Art == StandArt.Tresor, passwort);
            try { Manifest = LeseManifest(); } catch { Dispose(); throw; }
            if (s.Art == StandArt.Teile) // Namen aus der Inhaltsliste sind fremde Daten: nur „teil-…“ dieses Ordners, nie ein Pfad
            {
                Manifest.Teile = [.. (Manifest.Teile ?? []).Where(t => TeilName().IsMatch(t.Name ?? ""))];
                foreach (var d in Manifest.Dateien) if (d.Teil is null || d.Eintrag is null || !TeilName().IsMatch(d.Teil)) d.Sha256 = ""; // zählt unten als ungültig
            }
            var sauber = new List<SicherDatei>();
            foreach (var d in Manifest.Dateien)
                if (SicherPfade.Relativ(d.Pfad) is null || Manifest.Quellen.All(q => q.Nr != d.Q) || !Regex.IsMatch(d.Sha256 ?? "", "^[0-9a-f]{64}$")) Ungueltig.Add(d.Pfad ?? "(leer)");
                else sauber.Add(d);
            Manifest.Dateien = sauber;
        }

        static (Stream, ZipArchive) ZipOeffnen(string datei, bool verschluesselt, string? passwort)
        {
            Stream strom;
            if (verschluesselt)
            {
                if (string.IsNullOrEmpty(passwort)) throw new CryptographicException("Dieser Stand ist verschlüsselt – bitte das Passwort eingeben.");
                var tmp = NeueZwischendatei(out _); // T-0821k2: die entschlüsselte ZIP liegt nur verschlüsselt (Schlüssel im Arbeitsspeicher) auf der Platte
                try
                {
                    using (var v = File.OpenRead(datei)) Tresor.Entschluesseln(v, tmp, passwort);
                    tmp.Position = 0; strom = tmp;
                }
                catch { tmp.Dispose(); throw; }
            }
            else strom = File.OpenRead(datei);
            try { return (strom, new ZipArchive(strom, ZipArchiveMode.Read, leaveOpen: false)); }
            catch (InvalidDataException e) { strom.Dispose(); throw new InvalidDataException("Die ZIP-Datei des Stands ist beschädigt: " + e.Message, e); }
        }

        SicherManifest LeseManifest()
        {
            string text;
            if (_zip is null && _ordner is not null)
            {
                var f = Path.Combine(_ordner, ManifestName);
                if (!File.Exists(f)) throw new InvalidDataException("Im Stand fehlt die Inhaltsliste (manifest.json) – er ist unvollständig oder keine Trendo-Sicherung.");
                text = File.ReadAllText(f);
            }
            else
            {
                var e = _zip!.GetEntry(ManifestName) ?? throw new InvalidDataException("In der ZIP fehlt die Inhaltsliste (manifest.json) – das ist keine vollständige Trendo-Sicherung.");
                using var r = new StreamReader(e.Open(), Encoding.UTF8); text = r.ReadToEnd();
            }
            SicherManifest? m;
            try { m = JsonSerializer.Deserialize<SicherManifest>(text, MJson); }
            catch (JsonException ex) { throw new InvalidDataException("Die Inhaltsliste (manifest.json) ist beschädigt: " + ex.Message, ex); }
            if (m is null || m.Format != ManifestFormat || m.Version != 1) throw new InvalidDataException("Die Inhaltsliste gehört nicht zu einer Trendo-Sicherung (Format oder Version unbekannt).");
            if (m.Quellen is null || m.Dateien is null || m.NichtGesichert is null || m.Quellen.Any(q => q?.Pfad is null) || m.Dateien.Contains(null!) || m.Teile?.Contains(null!) == true) throw new InvalidDataException("Die Inhaltsliste (manifest.json) ist beschädigt: Angaben fehlen."); // T-0825k
            return m;
        }

        /// <summary>Inhalt einer Datei des Stands lesen. Null, wenn sie im Stand fehlt.</summary>
        public Stream? Oeffne(SicherDatei d)
        {
            if (Stand.Art == StandArt.Teile)
            {
                if (_teilName != d.Teil)
                {
                    _teil?.Dispose(); _teil = null; _teilName = d.Teil!;
                    var t = TeilDatei(Stand.Pfad, d.Teil!);
                    if (File.Exists(t) && !File.GetAttributes(t).HasFlag(FileAttributes.ReparsePoint))
                        try { _teil = ZipOeffnen(t, t.EndsWith(Tresor.Endung, StringComparison.Ordinal), _passwort).Item2; }
                        catch (Exception e) when (e is InvalidDataException or CryptographicException) { System.Diagnostics.Trace.WriteLine($"Sicherung: Teil {d.Teil} ist beschädigt – {e.Message}"); } // gilt als fehlend: Prüfen und Zurückspielen melden jede Datei daraus
                }
                return _teil?.GetEntry(d.Eintrag!)?.Open();
            }
            if (_ordner is not null)
            {
                var f = SicherPfade.Unter(Path.Combine(_ordner, DatenOrdner, d.Q.ToString(CultureInfo.InvariantCulture)), d.Pfad);
                return f is not null && File.Exists(f) && !File.GetAttributes(f).HasFlag(FileAttributes.ReparsePoint) ? File.OpenRead(f) : null;
            }
            return _zip!.GetEntry(EintragName(d.Q, d.Pfad))?.Open();
        }

        public void Dispose() { _teil?.Dispose(); _zip?.Dispose(); _strom?.Dispose(); }
    }

    /// <summary>Prüft einen Stand: jede Datei der Inhaltsliste vorhanden, Größe und SHA-256 gleich. Liest nur, ändert nichts.</summary>
    public static PruefBericht Pruefen(SicherStand s, string? passwort, Action<int, int, string>? fortschritt = null, CancellationToken ct = default)
    {
        using var l = new Leser(s, passwort);
        int ok = 0, i = 0; var fehlt = new List<string>(); var anders = new List<string>();
        foreach (var d in l.Manifest.Dateien.OrderBy(d => d.Teil, StringComparer.Ordinal)) // T-0825d: Teil für Teil, sonst würde jeder Teil oft geöffnet
        {
            ct.ThrowIfCancellationRequested(); fortschritt?.Invoke(++i, l.Manifest.Dateien.Count, d.Pfad);
            string hash; long len;
            try
            {
                using var st = l.Oeffne(d);
                if (st is null) { fehlt.Add(d.Pfad); continue; }
                (hash, len) = Hash(st);
            }
            catch (InvalidDataException) { anders.Add(d.Pfad); continue; } // T-0825d: beschädigte gepackte Daten sind ein Befund dieser Datei, kein Abbruch der Prüfung
            if (len != d.Groesse || hash != d.Sha256) anders.Add(d.Pfad); else ok++;
        }
        return new PruefBericht(ok, fehlt, anders, l.Ungueltig, l.Manifest.Dateien.Count + l.Ungueltig.Count);
    }

    static (string, long) Hash(Stream st)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buf = new byte[1 << 16]; int n; long len = 0;
        while ((n = st.Read(buf, 0, buf.Length)) > 0) { h.AppendData(buf, 0, n); len += n; }
        return (Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant(), len);
    }

    /// <summary>Plan zum Zurückspielen. <paramref name="auswahl"/> = null: ganzer Stand. <paramref name="ordner"/> = null: an den Originalort – nur erlaubt,
    /// wenn der Ort einer der <paramref name="erlaubteOriginale"/> ist (die Quellen des Auftrags im Dokument; eine fremde Inhaltsliste bestimmt nie,
    /// wohin geschrieben wird). Mit Ordner: „&lt;Ordner&gt;\&lt;Quellname&gt;\…“. Vorhandene Dateien werden standardmäßig übersprungen – ersetzen nur, wenn die Person es je Datei oder für alle wählt.</summary>
    public static RueckPlan Planen(Leser l, IEnumerable<SicherDatei>? auswahl, string? ordner, IReadOnlyCollection<string> erlaubteOriginale)
    {
        string wohin; Func<SicherDatei, string?> ziel; Func<SicherDatei, string> wurzelVon;
        if (ordner is null)
        {
            var erlaubt = erlaubteOriginale.Select(x => SicherPfade.OrdnerProblem(x, true, out var v) is null ? v : null).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            var wurzeln = new Dictionary<int, string>();
            foreach (var q in l.Manifest.Quellen)
                if (SicherPfade.OrdnerProblem(q.Pfad, true, out var v) is null && erlaubt.Contains(v)) wurzeln[q.Nr] = v;
            if (wurzeln.Count == 0) throw new InvalidOperationException("Der Originalort dieses Stands gehört nicht (mehr) zu diesem Auftrag. Bitte „In einen anderen Ordner“ wählen.");
            wohin = "an den Originalort (" + string.Join(", ", wurzeln.Values) + ")";
            ziel = d => wurzeln.TryGetValue(d.Q, out var w) ? SicherPfade.Unter(w, d.Pfad) : null;
            wurzelVon = d => wurzeln.GetValueOrDefault(d.Q, "");
        }
        else
        {
            if (SicherPfade.OrdnerProblem(ordner, true, out var o) is { } op) throw new InvalidOperationException("Zielordner: " + op);
            wohin = "in den Ordner " + o;
            ziel = d =>
            {
                var q = l.Manifest.Quellen.First(x => x.Nr == d.Q);
                var name = SicherPfade.Relativ(q.Name) is { } n && !n.Contains('\\') ? n : "Quelle " + q.Nr.ToString(CultureInfo.InvariantCulture);
                return SicherPfade.Unter(o, name + "\\" + d.Pfad);
            };
            wurzelVon = _ => o;
        }
        var zeilen = new List<RueckZeile>();
        foreach (var d in auswahl ?? l.Manifest.Dateien)
        {
            if (!l.Manifest.Dateien.Contains(d) || ziel(d) is not { } z) continue;
            var da = File.Exists(z) || Directory.Exists(z);
            zeilen.Add(new RueckZeile { Datei = d, Ziel = z, Wurzel = wurzelVon(d), Vorhanden = da, Aktion = da ? RueckAktion.Ueberspringen : RueckAktion.Anlegen });
        }
        return new RueckPlan(l.Stand, zeilen, wohin);
    }

    /// <summary>Spielt den Plan zurück – nur nach dem Ja der Person und nur für Erwachsene. „Anlegen“ schreibt nie über eine Datei, die inzwischen entstanden ist;
    /// „Ersetzen“ legt die heutige Fassung vorher in den Papierkorb (gibt es dort keinen: daneben als „… (vor Wiederherstellung …)“). Jede Datei entsteht
    /// über eine Zwischendatei und wird gegen die SHA-256 der Inhaltsliste geprüft, bevor sie ihren Namen bekommt.</summary>
    public static RueckErgebnis Zurueckspielen(Principal wer, Leser l, RueckPlan plan, IPapierkorb korb, DateTimeOffset jetzt, AuditLog? audit, Action<int, int, string>? fortschritt = null, CancellationToken ct = default)
    {
        Rbac.DemandSoftware(wer, "Sicherung zurückspielen: " + plan.Stand.Name, audit, NurErwachsene);
        if (!ReferenceEquals(l.Stand, plan.Stand) && l.Stand.Pfad != plan.Stand.Pfad) throw new InvalidOperationException("Plan und geöffneter Stand passen nicht zusammen.");
        int neu = 0, ers = 0, ueber = 0, fehler = 0, i = 0; var meld = new List<string>();
        var stempel = TimeZoneInfo.ConvertTime(jetzt, Zeit.Zone()).ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture);
        foreach (var z in plan.Zeilen.OrderBy(z => z.Datei.Teil, StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested(); fortschritt?.Invoke(++i, plan.Zeilen.Count, z.Datei.Pfad);
            if (z.Aktion == RueckAktion.Ueberspringen) { ueber++; continue; }
            try
            {
                // T-0821c (Lehre Paket a): nur innerhalb des gewählten Ordners, keine Verknüpfung auf dem Weg dorthin
                if (z.Wurzel.Length == 0 || SicherPfade.Unter(z.Wurzel, Path.GetRelativePath(z.Wurzel, z.Ziel)) is null) throw new IOException("liegt außerhalb des gewählten Ordners – übersprungen.");
                if (SicherPfade.VerknuepfungAufDemWeg(z.Wurzel, z.Ziel) is { } vk) throw new IOException($"„{vk}“ ist eine Verknüpfung (Junction/Symlink) – übersprungen, nichts geschrieben.");
                var da = File.Exists(z.Ziel);
                if (Directory.Exists(z.Ziel)) throw new IOException("an dieser Stelle liegt ein Ordner – übersprungen.");
                if (da && z.Aktion == RueckAktion.Anlegen) { ueber++; meld.Add($"{z.Datei.Pfad}: ist inzwischen vorhanden – nicht überschrieben."); continue; }
                if (da && File.GetAttributes(z.Ziel).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("ist eine Verknüpfung – übersprungen.");
                Directory.CreateDirectory(Path.GetDirectoryName(z.Ziel)!);
                using var zw = AtomicFile.Zwischen(z.Ziel);
                using (var st = l.Oeffne(z.Datei) ?? throw new IOException("fehlt im Stand."))
                using (var nach = new FileStream(zw.Path, FileMode.CreateNew, FileAccess.Write))
                {
                    using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buf = new byte[1 << 16]; int n;
                    while ((n = st.Read(buf, 0, buf.Length)) > 0) { h.AppendData(buf, 0, n); nach.Write(buf, 0, n); }
                    if (Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant() != z.Datei.Sha256) throw new IOException("Prüfsumme passt nicht – die Datei im Stand ist beschädigt, nichts geschrieben.");
                }
                if (Zeit.Lesen(z.Datei.Geaendert) is { } t) File.SetLastWriteTimeUtc(zw.Path, t.UtcDateTime);
                if (da)
                {
                    if (korb.Problem(z.Ziel) is null) korb.Wegwerfen(z.Ziel);
                    else
                    {
                        var alt = Path.Combine(Path.GetDirectoryName(z.Ziel)!, Path.GetFileNameWithoutExtension(z.Ziel) + $" (vor Wiederherstellung {stempel})" + Path.GetExtension(z.Ziel));
                        if (File.Exists(alt)) throw new IOException($"„{Path.GetFileName(alt)}“ gibt es schon – übersprungen.");
                        File.Move(z.Ziel, alt);
                    }
                    File.Move(zw.Path, z.Ziel); ers++;
                }
                else { File.Move(zw.Path, z.Ziel); neu++; }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { fehler++; meld.Add($"{z.Datei.Pfad}: {e.Message}"); }
        }
        audit?.Append(wer.Name, "sicherung.zurueck", $"{plan.Stand.Name} {plan.Wohin}: {neu} angelegt, {ers} ersetzt, {ueber} übersprungen, {fehler} Fehler");
        return new RueckErgebnis(neu, ers, ueber, fehler, meld);
    }

    // ---------------- Aufbewahrung ----------------

    /// <summary>Welche Stände nach den Regeln des Auftrags wegkönnen (Trockenlauf). Behalten wird, was eine Regel trifft: die letzten N, je Kalendertag der
    /// letzten N Tage mit Stand der neueste, je Kalendermonat der letzten N Monate der neueste. Der neueste Stand bleibt immer.</summary>
    public static List<SicherStand> Aussortieren(SicherAuftrag a, IReadOnlyList<SicherStand> staende)
    {
        var s = staende.OrderByDescending(x => x.Zeit).ToList();
        var behalten = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var x in s.Take(Math.Max(1, a.BehaltenLetzte))) behalten.Add(x.Pfad);
        void Je(Func<SicherStand, string> gruppe, int n)
        {
            foreach (var g in s.GroupBy(gruppe).Take(Math.Max(0, n))) behalten.Add(g.First().Pfad);
        }
        Je(x => Zeit.Tag(x.Zeit).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), a.BehaltenTage);
        Je(x => Zeit.Tag(x.Zeit).ToString("yyyy-MM", CultureInfo.InvariantCulture), a.BehaltenMonate);
        return [.. s.Where(x => !behalten.Contains(x.Pfad))];
    }

    /// <summary>Aussortierte Stände entfernen – nur nach Ja, nur Erwachsene, nur Stände dieses Auftrags. In den Papierkorb, wo es einen gibt;
    /// <paramref name="endgueltigErlaubt"/> muss die Person ausdrücklich bestätigt haben, wenn das Ziel keinen Papierkorb hat (z. B. USB-Platte).</summary>
    public static (int Weg, List<string> Meldungen) Aufraeumen(Principal wer, SicherAuftrag a, IReadOnlyList<SicherStand> weg, IPapierkorb korb, bool endgueltigErlaubt, AuditLog? audit)
    {
        Rbac.DemandSoftware(wer, "Alte Sicherungsstände entfernen: " + a.Name, audit, NurErwachsene);
        var dir = AuftragsOrdner(a); var n = 0; var meld = new List<string>();
        var echt = Staende(a).Select(x => x.Pfad).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (weg.Count >= echt.Count) throw new InvalidOperationException("Mindestens ein Stand bleibt immer – nichts entfernt.");
        foreach (var s in weg)
        {
            if (!echt.Contains(s.Pfad) || !SicherPfade.Innerhalb(s.Pfad, dir)) { meld.Add($"{s.Name}: gehört nicht zu diesem Auftrag – nicht angerührt."); continue; }
            try
            {
                if (korb.Problem(s.Pfad) is null) korb.Wegwerfen(s.Pfad);
                else if (endgueltigErlaubt) { if (s.Art is StandArt.Ordner or StandArt.Teile) Directory.Delete(s.Pfad, true); else File.Delete(s.Pfad); }
                else { meld.Add($"{s.Name}: kein Papierkorb auf diesem Laufwerk – bleibt, bis du endgültiges Löschen bestätigst."); continue; }
                n++;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { meld.Add($"{s.Name}: {e.Message}"); }
        }
        audit?.Append(wer.Name, "sicherung.aufbewahrung", $"{a.Name}: {n} alte Stände entfernt");
        return (n, meld);
    }

    // ---------------- Protokoll, Export ----------------

    public static void Protokollieren(SicherBuch b, SicherAuftrag a, string was, string ergebnis, DateTimeOffset jetzt)
    {
        b.Protokoll.Insert(0, new SicherEintrag { Zeit = Zeit.Iso(jetzt), Auftrag = a.Name, Was = was, Ergebnis = ergebnis });
        if (b.Protokoll.Count > MaxProtokoll) b.Protokoll.RemoveRange(MaxProtokoll, b.Protokoll.Count - MaxProtokoll);
    }

    public static string ProtokollCsv(SicherBuch b)
    {
        var sb = new StringBuilder("Zeit (UTC);Zeit (Ortszeit);Auftrag;Vorgang;Ergebnis\r\n");
        foreach (var e in b.Protokoll)
            sb.Append(string.Join(';', ExportZelle.Csv(e.Zeit), ExportZelle.Csv(Zeit.Lesen(e.Zeit) is { } t ? Zeit.Text(t) : ""), ExportZelle.Csv(e.Auftrag), ExportZelle.Csv(e.Was), ExportZelle.Csv(e.Ergebnis))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Inhaltsliste eines Stands als CSV (Pfad, Größe, Änderungszeit UTC, SHA-256) – zum Gegenprüfen mit anderen Werkzeugen.</summary>
    public static string InhaltCsv(SicherManifest m)
    {
        var sb = new StringBuilder("Quelle;Pfad;Größe;Geändert (UTC);SHA-256\r\n");
        foreach (var d in m.Dateien)
            sb.Append(string.Join(';', ExportZelle.Csv(m.Quellen.FirstOrDefault(q => q.Nr == d.Q)?.Name ?? ""), ExportZelle.Csv(d.Pfad), d.Groesse, ExportZelle.Csv(d.Geaendert), ExportZelle.Csv(d.Sha256))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Bekannte Ordner, die die KI vorschlagen darf (nie freie Pfade). Austauschbar für Tests.</summary>
    public static Func<string, string?> BekannterOrdner { get; set; } = name => name.Trim().ToLowerInvariant() switch
    {
        "dokumente" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "bilder" => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        "musik" => Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
        "videos" => Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
        "desktop" => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        "downloads" => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
        _ => null,
    };
    public static readonly string[] BekannteNamen = ["Dokumente", "Bilder", "Musik", "Videos", "Desktop", "Downloads"];
}

/// <summary>T-0821k2: Zwischendatei, die nur verschlüsselt auf die Platte kommt – AES-256 im Zählermodus (CTR) mit zufälligem Schlüssel und Startwert, die nur
/// im Arbeitsspeicher liegen und mit dem Puffer verworfen werden. Wahlfreier Zugriff (Lesen, Schreiben, Springen) wie bei einer normalen Datei, damit auch
/// <see cref="System.IO.Compression.ZipArchive"/> darin lesen kann. Schützt gegen liegengebliebene Dateien nach Absturz oder Stromausfall und gegen
/// Mitlesen im Temp-Ordner; Echtheit prüft der eigentliche Tresor bzw. die SHA-256 der Inhaltsliste.</summary>
public sealed class GeschuetzterPuffer : Stream
{
    readonly FileStream _f;
    readonly System.Security.Cryptography.Aes _aes;
    readonly byte[] _start = new byte[8];
    long _pos;

    public GeschuetzterPuffer(FileStream f)
    {
        _f = f;
        _aes = System.Security.Cryptography.Aes.Create();
        _aes.Key = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        System.Security.Cryptography.RandomNumberGenerator.Fill(_start);
    }

    /// <summary>Schlüsselstrom ab Byte <paramref name="pos"/> auf <paramref name="daten"/> anwenden (Verschlüsseln und Entschlüsseln sind dasselbe).</summary>
    void Mischen(Span<byte> daten, long pos)
    {
        var erster = pos / 16; var versatz = (int)(pos % 16);
        var bloecke = (versatz + daten.Length + 15) / 16;
        var zaehler = new byte[bloecke * 16];
        for (var i = 0; i < bloecke; i++)
        {
            _start.CopyTo(zaehler, i * 16);
            System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(zaehler.AsSpan(i * 16 + 8), erster + i);
        }
        var strom = _aes.EncryptEcb(zaehler, System.Security.Cryptography.PaddingMode.None);
        for (var i = 0; i < daten.Length; i++) daten[i] ^= strom[versatz + i];
        System.Security.Cryptography.CryptographicOperations.ZeroMemory(strom);
    }

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => true;
    public override long Length => _f.Length;
    public override long Position { get => _pos; set => _pos = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value)); }
    public override void Flush() => _f.Flush();
    public override long Seek(long offset, SeekOrigin origin) => Position = origin switch { SeekOrigin.Begin => offset, SeekOrigin.Current => _pos + offset, _ => _f.Length + offset };
    public override void SetLength(long value) => _f.SetLength(value);

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
    public override int Read(Span<byte> buffer)
    {
        _f.Position = _pos;
        var n = _f.Read(buffer);
        if (n > 0) { Mischen(buffer[..n], _pos); _pos += n; }
        return n;
    }

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        const int Stueck = 1 << 16;
        var tmp = new byte[Math.Min(buffer.Length, Stueck)];
        for (var i = 0; i < buffer.Length; i += Stueck)
        {
            var teil = buffer.Slice(i, Math.Min(Stueck, buffer.Length - i));
            var t = tmp.AsSpan(0, teil.Length); teil.CopyTo(t);
            Mischen(t, _pos);
            _f.Position = _pos; _f.Write(t); _pos += t.Length;
        }
        System.Security.Cryptography.CryptographicOperations.ZeroMemory(tmp);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _f.Dispose(); _aes.Dispose(); System.Security.Cryptography.CryptographicOperations.ZeroMemory(_start); }
        base.Dispose(disposing);
    }
}
