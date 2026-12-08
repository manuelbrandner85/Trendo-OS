using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Sichern;

// ===================== T-0821c STUDIO-FILESYNC-01 „Dateien synchronisieren“ (Etappe 0.9.139 System) =====================
// Clean-Room nach der Arbeitsweise von FreeFileSync (Hauptvorbild: Ordnerpaar, Vergleich nach Zeit und Größe oder Inhalt, Varianten Zwei-Wege/Spiegeln/
// Aktualisieren, Gelöschtes in Papierkorb oder Versionsordner), SyncToy (Vorschau vor dem Lauf), GoodSync (Konflikte sichtbar) und Syncthing
// (Versionsordner mit Zeitstempel) – nur Vorbild, kein Code, keine Texte, keine Grafiken. Quellen in docs/claude/vorbilder/abgleich-freefilesync.md.

/// <summary>Wie ein Ordnerpaar abgeglichen wird.</summary>
public enum AbgleichArt
{
    /// <summary>Rechts wird zur genauen Kopie von links – auch Löschen (Gelöschtes in Papierkorb oder Versionsordner).</summary>
    Spiegeln,
    /// <summary>Neues und Geändertes von links nach rechts; rechts wird nichts gelöscht.</summary>
    Aktualisieren,
    /// <summary>Änderungen fließen in beide Richtungen; der letzte Stand merkt sich, was schon abgeglichen war (erkennt Löschen und Konflikte).</summary>
    Zweiseitig,
}

/// <summary>Was mit Dateien geschieht, die wegfallen oder überschrieben werden.</summary>
public enum AbgleichAblage { Papierkorb, Versionsordner }

public sealed class AbgleichPaar
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Links { get; set; } = "";
    public string Rechts { get; set; } = "";
    public AbgleichArt Art { get; set; } = AbgleichArt.Spiegeln;
    /// <summary>true = gleich ist nur, was den gleichen Inhalt hat (SHA-256); sonst gleich bei gleicher Größe und Änderungszeit (± Toleranz).</summary>
    public bool NachInhalt { get; set; }
    /// <summary>Änderungszeiten, die genau eine Stunde auseinanderliegen, gelten als gleich (USB-Sticks mit FAT nach der Zeitumstellung).
    /// T-0821k K4: standardmäßig aus; beim Wählen eines Ordners automatisch an, wenn eine Seite FAT/exFAT ist (<see cref="Abgleich.FatSeite"/>).</summary>
    public bool StundeIgnorieren { get; set; }
    /// <summary>T-0825d: verschobene oder umbenannte Dateien auf der anderen Seite nur verschieben statt entfernen und neu kopieren (Spiegeln und Zweiseitig).</summary>
    public bool VerschiebenErkennen { get; set; } = true;
    public AbgleichAblage Ablage { get; set; } = AbgleichAblage.Papierkorb;
    public List<string> Ausschliessen { get; set; } = [.. Abgleich.StandardAusschluss];
    public List<string> NurDiese { get; set; } = [];
    /// <summary>Erinnerung in Trendo: alle so viele Tage (0 = aus). Keine Windows-Aufgabe.</summary>
    public int ErinnernTage { get; set; }
    /// <summary>Letzter erfolgreicher Lauf (UTC, ISO mit „Z“), leer = noch nie.</summary>
    public string LetzterLauf { get; set; } = "";
}

public sealed class AbgleichEintrag
{
    public string Zeit { get; set; } = "";
    public string Paar { get; set; } = "";
    public string Art { get; set; } = "";
    public int Kopiert { get; set; }
    public int Geloescht { get; set; }
    /// <summary>T-0825d: auf der anderen Seite nur verschobene Dateien.</summary>
    public int Verschoben { get; set; }
    public int Uebersprungen { get; set; }
    public int Fehler { get; set; }
    public long Bytes { get; set; }
    public List<string> Meldungen { get; set; } = [];
}

/// <summary>Das Dokument des Programms (.tdoc): Ordnerpaare, Auswahl, Protokoll.</summary>
public sealed class AbgleichBuch
{
    public List<AbgleichPaar> Paare { get; set; } = [];
    public string Aktiv { get; set; } = "";
    public List<AbgleichEintrag> Protokoll { get; set; } = [];
}

/// <summary>Eine Datei auf einer Seite, wie sie beim Vergleich gesehen wurde.</summary>
public sealed record AbgleichDatei(long Groesse, DateTime GeaendertUtc);

public enum AbgleichKategorie { Gleich, NurLinks, NurRechts, LinksNeuer, RechtsNeuer, Verschieden, Konflikt, GeloeschtLinks, GeloeschtRechts, Verschoben }

public enum AbgleichAktion { Nichts, NachRechts, NachLinks, LoeschenRechts, LoeschenLinks, OrdnerRechts, OrdnerLinks, OrdnerWegRechts, OrdnerWegLinks, VerschiebenRechts, VerschiebenLinks }

/// <summary>Eine Zeile der Vorschau. <see cref="Aktion"/> kann die Person je Zeile ändern (z. B. Konflikt nach rechts oder links, oder überspringen).</summary>
public sealed class AbgleichZeile
{
    public required string Pfad { get; init; }
    public AbgleichDatei? L { get; init; }
    public AbgleichDatei? R { get; init; }
    public bool Ordner { get; init; }
    public AbgleichKategorie Kategorie { get; init; }
    public AbgleichAktion Vorschlag { get; init; }
    public AbgleichAktion Aktion { get; set; }
    public string Grund { get; init; } = "";
    /// <summary>T-0821k W2: liegt unter einem Ordner, der auf einer Seite nicht gelesen werden konnte – nichts tun, Stand bleibt.</summary>
    public bool Unlesbar { get; init; }
    /// <summary>T-0825d: bisheriger Ort der verschobenen Datei auf der Seite, die nachzieht (leer = keine Verschiebung). <see cref="Pfad"/> ist der neue Ort.</summary>
    public string Von { get; init; } = "";
    /// <summary>T-0825d: die Datei am bisherigen Ort, wie sie beim Vergleich gesehen wurde.</summary>
    public AbgleichDatei? VonDatei { get; init; }
}

public sealed record AbgleichPlan(AbgleichPaar Paar, string Links, string Rechts, IReadOnlyList<AbgleichZeile> Zeilen, IReadOnlyList<string> Hinweise, DateTimeOffset Erstellt)
{
    public IEnumerable<AbgleichZeile> Arbeit => Zeilen.Where(z => z.Aktion != AbgleichAktion.Nichts);
    public int Zahl(AbgleichKategorie k) => Zeilen.Count(z => z.Kategorie == k);
}

/// <summary>Ergebnis eines Laufs (wird ins Protokoll übernommen).</summary>
public sealed record AbgleichErgebnis(int Kopiert, int Geloescht, int Uebersprungen, int Fehler, long Bytes, IReadOnlyList<string> Meldungen, bool Abgebrochen)
{
    /// <summary>T-0821k W1: relative Pfade der Zeilen, die nicht erledigt wurden (Kopier- oder Löschfehler, übersprungen, nach Abbruch) – ihr alter Stand bleibt.</summary>
    public IReadOnlySet<string> Offen { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    /// <summary>T-0825d: was wirklich verschoben wurde (zum Zurücknehmen).</summary>
    public IReadOnlyList<AbgleichUmzug> Verschoben { get; init; } = [];
}

/// <summary>T-0825d: eine ausgeführte Verschiebung – Seite, alter und neuer Ort (relativ), Größe und beide Änderungszeiten (vorher und nachher).</summary>
public sealed record AbgleichUmzug(bool Rechts, string Von, string Nach, long Groesse, DateTime ZeitVorher, DateTime ZeitNachher, bool Ordner = false);

/// <summary>T-0825d: die Verschiebungen des letzten Laufs eines Ordnerpaars (Datei in Trendos Datenordner) – Grundlage für „Verschieben zurücknehmen“.</summary>
public sealed class AbgleichUmzuege
{
    public string Links { get; set; } = "";
    public string Rechts { get; set; } = "";
    public string Zeit { get; set; } = "";
    public List<AbgleichUmzug> Liste { get; set; } = [];
}

/// <summary>T-0821k W2: Ergebnis des Einlesens einer Seite – mit den Ordnern (relativ zur Wurzel, „“ = die Wurzel selbst), die nicht gelesen werden konnten.</summary>
public sealed record AbgleichEinlesung(Dictionary<string, AbgleichDatei> Dateien, HashSet<string> Ordner, HashSet<string> Unlesbar);

public static class Abgleich
{
    /// <summary>Übliche Ausschlüsse (wie in Profi-Programmen voreingestellt): Systemdateien und Zwischenstände, nie Inhalte der Person.</summary>
    public static readonly string[] StandardAusschluss = ["desktop.ini", "Thumbs.db", "~$*", "*.tmp", "$RECYCLE.BIN\\", "System Volume Information\\", Versionsordner + "\\"];
    /// <summary>Name des Versionsordners auf jeder Seite (wird nie mit abgeglichen).</summary>
    public const string Versionsordner = ".trendo-versionen";
    /// <summary>Toleranz für Änderungszeiten (FAT speichert nur auf 2 Sekunden genau).</summary>
    public static readonly TimeSpan Toleranz = TimeSpan.FromSeconds(2);
    public const int MaxPaare = 30;
    public const int MaxProtokoll = 200;

    public static readonly (AbgleichArt Art, string Name, string Satz)[] Arten =
    [
        (AbgleichArt.Spiegeln, "Spiegeln", "Rechts wird genau wie links – Neues und Geändertes wird kopiert, was links fehlt, kommt rechts weg (in den Papierkorb oder Versionsordner)."),
        (AbgleichArt.Aktualisieren, "Aktualisieren", "Neues und Geändertes von links nach rechts; rechts wird nichts gelöscht."),
        (AbgleichArt.Zweiseitig, "Zweiseitig", "Änderungen auf beiden Seiten werden übernommen. Wurde eine Datei auf beiden Seiten geändert, entscheidest du (Konflikt)."),
    ];
    public static string ArtName(AbgleichArt a) => Arten.First(x => x.Art == a).Name;

    // ---------------- Dokument ----------------

    /// <summary>T-0821i Nachtrag (Befund 1): Kennungen aus dem Dokument sind fremde Daten – ungültige werden durch eine feste gültige ersetzt (<see cref="DokumentIds.Sicher"/>).</summary>
    public static AbgleichBuch Lesen(JsonObject d)
    {
        var b = BizJson.From<AbgleichBuch>(d);
        foreach (var p in b.Paare) p.Id = DokumentIds.Sicher(p.Id);
        if (b.Aktiv.Length > 0) b.Aktiv = DokumentIds.Sicher(b.Aktiv);
        return b;
    }
    public static JsonObject Json(AbgleichBuch b) => BizJson.To(b);
    public static JsonObject Neu() => Json(new AbgleichBuch());
    public static AbgleichPaar? Aktives(AbgleichBuch b) => b.Paare.FirstOrDefault(p => p.Id == b.Aktiv) ?? b.Paare.FirstOrDefault();

    public static AbgleichPaar NeuesPaar(AbgleichBuch b, string name = "")
    {
        if (b.Paare.Count >= MaxPaare) throw new InvalidOperationException($"Höchstens {MaxPaare} Ordnerpaare je Dokument.");
        var p = new AbgleichPaar { Id = BizJson.NewId("p"), Name = name.Length > 0 ? name : $"Ordnerpaar {b.Paare.Count + 1}" };
        b.Paare.Add(p); b.Aktiv = p.Id; return p;
    }

    /// <summary>Beispiel-Dokument (Vorlage): ein Ordnerpaar ohne Pfade mit üblichen Ausschlüssen – Ordner wählt die Person.</summary>
    public static JsonObject Beispiel()
    {
        var b = new AbgleichBuch();
        var p = NeuesPaar(b, "Dokumente → USB-Stick"); p.Art = AbgleichArt.Spiegeln; p.ErinnernTage = 7;
        p.Ausschliessen.AddRange(["*.bak", "node_modules\\"]);
        var q = NeuesPaar(b, "Laptop ⇄ Arbeits-PC"); q.Art = AbgleichArt.Zweiseitig; q.Ablage = AbgleichAblage.Versionsordner;
        b.Aktiv = p.Id;
        return Json(b);
    }

    /// <summary>Was an einem Paar fehlt oder nicht geht – leere Liste = bereit zum Vergleichen.</summary>
    public static List<string> Pruefen(AbgleichPaar p)
    {
        var e = new List<string>();
        var l = SicherPfade.OrdnerProblem(p.Links, p.Art == AbgleichArt.Zweiseitig, out var lv);
        var r = SicherPfade.OrdnerProblem(p.Rechts, true, out var rv);
        if (p.Links.Trim().Length == 0) e.Add("Links fehlt der Ordner.");
        else if (l is not null) e.Add("Links: " + l);
        else if (!Directory.Exists(lv)) e.Add($"Links: „{lv}“ gibt es nicht (Laufwerk nicht angesteckt?).");
        if (p.Rechts.Trim().Length == 0) e.Add("Rechts fehlt der Ordner.");
        else if (r is not null) e.Add("Rechts: " + r);
        else if (!Directory.Exists(rv)) e.Add($"Rechts: „{rv}“ gibt es nicht (Laufwerk nicht angesteckt?).");
        if (l is null && r is null && lv.Length > 0 && rv.Length > 0)
        {
            if (string.Equals(lv, rv, StringComparison.OrdinalIgnoreCase)) e.Add("Links und rechts ist derselbe Ordner.");
            else if (SicherPfade.Innerhalb(lv, rv) || SicherPfade.Innerhalb(rv, lv)) e.Add("Ein Ordner liegt im anderen – das würde sich selbst abgleichen. Bitte getrennte Ordner wählen.");
        }
        foreach (var m in p.Ausschliessen.Concat(p.NurDiese)) if (DateiFilter.MusterProblem(m) is { } mp) e.Add("Filter: " + mp);
        return e;
    }

    /// <summary>Erinnerung fällig? (nur Anzeige in Trendo – keine Windows-Aufgabe)</summary>
    public static bool Faellig(AbgleichPaar p, DateTimeOffset jetzt) =>
        p.ErinnernTage > 0 && (Zeit.Lesen(p.LetzterLauf) is not { } t || jetzt - t >= TimeSpan.FromDays(p.ErinnernTage));

    // ---------------- Einlesen ----------------

    /// <summary>Liest einen Ordner rekursiv: Dateien und Ordner relativ zur Wurzel. Verknüpfungen (Junctions, symbolische Links) werden nicht verfolgt
    /// und gemeldet; ausgeschlossene Ordner werden gar nicht betreten. Unlesbare Ordner stehen in <paramref name="hinweise"/>.</summary>
    public static (Dictionary<string, AbgleichDatei> Dateien, HashSet<string> Ordner) Einlesen(string wurzel, DateiFilter f, List<string> hinweise, CancellationToken ct = default)
    {
        var e = EinlesenMitFehlern(wurzel, f, hinweise, ct);
        return (e.Dateien, e.Ordner);
    }

    /// <summary>T-0821k W2: wie <see cref="Einlesen"/>, nennt zusätzlich die Ordner, die nicht gelesen werden konnten (relativ, „“ = Wurzel).</summary>
    public static AbgleichEinlesung EinlesenMitFehlern(string wurzel, DateiFilter f, List<string> hinweise, CancellationToken ct = default)
    {
        var unlesbar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dateien = new Dictionary<string, AbgleichDatei>(StringComparer.OrdinalIgnoreCase);
        var ordner = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stapel = new Stack<string>(); stapel.Push(wurzel);
        while (stapel.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var dir = stapel.Pop();
            IEnumerable<FileSystemInfo> inhalt;
            try { inhalt = new DirectoryInfo(dir).EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = false }).ToList(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                hinweise.Add($"Ordner nicht lesbar, übersprungen: {dir} ({e.Message})");
                var r = Path.GetRelativePath(wurzel, dir); unlesbar.Add(r == "." ? "" : r); continue;
            }
            foreach (var x in inhalt)
            {
                var rel = Path.GetRelativePath(wurzel, x.FullName);
                if (x.Attributes.HasFlag(FileAttributes.ReparsePoint)) { hinweise.Add($"Verknüpfung nicht verfolgt: {rel}"); continue; }
                if (x is DirectoryInfo)
                {
                    if (f.OrdnerAus(rel)) continue;
                    ordner.Add(rel); stapel.Push(x.FullName);
                }
                else if (x is FileInfo fi && f.DateiDabei(rel)) dateien[rel] = new AbgleichDatei(fi.Length, fi.LastWriteTimeUtc);
            }
        }
        return new AbgleichEinlesung(dateien, ordner, unlesbar);
    }

    /// <summary>Gleiche Änderungszeit? ± 2 s; auf Wunsch auch genau eine Stunde Unterschied (FAT nach der Zeitumstellung).</summary>
    public static bool ZeitGleich(DateTime a, DateTime b, bool stundeIgnorieren)
    {
        var d = (a - b).Duration();
        return d <= Toleranz || stundeIgnorieren && (d - TimeSpan.FromHours(1)).Duration() <= Toleranz;
    }

    static string Hash(string datei)
    {
        using var s = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
        return Convert.ToHexString(SHA256.HashData(s));
    }

    // ---------------- Vergleichen ----------------

    /// <summary>Vergleicht beide Seiten und schlägt je Datei eine Aktion vor. Ändert nichts. <paramref name="stand"/>: letzter abgeglichener Stand
    /// (nur für „Zweiseitig“; null = erster Lauf – dann wird nichts gelöscht, Unterschiede ohne klare Richtung sind Konflikte).</summary>
    public static AbgleichPlan Vergleichen(AbgleichPaar p, AbgleichStand? stand, IPapierkorb korb, DateTimeOffset jetzt, CancellationToken ct = default, Func<string, DateiFilter, List<string>, CancellationToken, AbgleichEinlesung>? leser = null)
    {
        leser ??= EinlesenMitFehlern;
        if (Pruefen(p) is { Count: > 0 } fehler) throw new InvalidOperationException(string.Join(" ", fehler));
        SicherPfade.OrdnerProblem(p.Links, false, out var lw); SicherPfade.OrdnerProblem(p.Rechts, false, out var rw);
        var hinweise = new List<string>();
        var f = new DateiFilter(p.Ausschliessen.Append(Versionsordner + "\\"), p.NurDiese);
        var le = leser(lw, f, hinweise, ct); var re = leser(rw, f, hinweise, ct);
        var (ld, lo, rd, ro) = (le.Dateien, le.Ordner, re.Dateien, re.Ordner);
        // T-0821k W2: was unter einem nicht lesbaren Ordner liegt, fehlt nicht wirklich – dort weder löschen noch kopieren
        var unlesbar = le.Unlesbar.Concat(re.Unlesbar).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (seite, u) in le.Unlesbar.Select(u => ("Links", u)).Concat(re.Unlesbar.Select(u => ("Rechts", u))))
            hinweise.Add($"{seite}: {(u.Length == 0 ? "der Ordner selbst" : $"„{u}“")} nicht lesbar – übersprungen. Darunter schlägt Trendo nichts zum Löschen oder Kopieren vor; der gemerkte Stand bleibt.");
        const string UnlesbarGrund = "Ordner nicht lesbar – übersprungen (nichts gelöscht, nichts kopiert)";
        var zeilen = new List<AbgleichZeile>();
        // T-0825k B12: nur die Groß- und Kleinschreibung eines Namens ist anders
        var (ln, rn, sn) = (Namen(ld.Keys.Concat(lo)), Namen(rd.Keys.Concat(ro)), Namen(stand?.Dateien.Keys.Concat(stand.Ordner) ?? []));
        AbgleichZeile? Schreibweise(string rel, AbgleichDatei? a, AbgleichDatei? b)
        {
            if (!p.VerschiebenErkennen || p.Art == AbgleichArt.Aktualisieren || !ln.TryGetValue(rel, out var l) || !rn.TryGetValue(rel, out var r)) return null;
            string nl = Path.GetFileName(l), nr = Path.GetFileName(r); if (nl == nr) return null;
            var rechts = true; // die rechte Seite zieht nach
            if (p.Art == AbgleichArt.Zweiseitig)
            {
                if (stand?.NameAnders is not { } anders || anders.Contains(rel) || !sn.TryGetValue(rel, out var s)) return null; // ohne gemeinsamen alten Namen ist nicht klar, wer umbenannt hat
                var ns = Path.GetFileName(s); if (ns == nl) rechts = false; else if (ns != nr) return null;
            }
            var andere = Path.Combine(Path.GetDirectoryName(l) ?? "", nr); var (von, nach) = rechts ? (andere, l) : (l, andere); var akt = rechts ? AbgleichAktion.VerschiebenRechts : AbgleichAktion.VerschiebenLinks;
            return new AbgleichZeile { Pfad = nach, L = a, R = b, Ordner = a is null, Von = von, VonDatei = rechts ? b : a, Kategorie = AbgleichKategorie.Verschoben, Vorschlag = akt, Aktion = akt, Grund = $"{(rechts ? "links" : "rechts")} umbenannt von „{von}“ nach „{nach}“, {(rechts ? "rechts" : "links")} wird nur umbenannt" };
        }
        bool Gleich(string rel, AbgleichDatei a, AbgleichDatei b)
        {
            if (a.Groesse != b.Groesse) return false;
            if (!p.NachInhalt) return ZeitGleich(a.GeaendertUtc, b.GeaendertUtc, p.StundeIgnorieren);
            if (ZeitGleich(a.GeaendertUtc, b.GeaendertUtc, false)) return true; // gleiche Größe und Zeit: Inhalt nur prüfen, wenn die Zeit abweicht
            ct.ThrowIfCancellationRequested();
            try { return Hash(Path.Combine(lw, rel)) == Hash(Path.Combine(rw, rel)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { hinweise.Add($"Inhalt nicht lesbar, als verschieden gewertet: {rel} ({e.Message})"); return false; }
        }
        bool Unveraendert(AbgleichDatei jetztDatei, AbgleichDatei? vorher) => vorher is not null && vorher.Groesse == jetztDatei.Groesse && ZeitGleich(vorher.GeaendertUtc, jetztDatei.GeaendertUtc, p.StundeIgnorieren);

        foreach (var rel in ld.Keys.Union(rd.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            ld.TryGetValue(rel, out var a); rd.TryGetValue(rel, out var b);
            AbgleichDatei? sl = null, sr = null;
            if (stand is not null && stand.Dateien.TryGetValue(rel, out var sd)) { sl = sd.L; sr = sd.R; }
            var bekannt = sl is not null || sr is not null;
            AbgleichKategorie k; AbgleichAktion v; string grund;
            if (UnterUnlesbar(rel, unlesbar))
            {
                zeilen.Add(new AbgleichZeile { Pfad = rel, L = a, R = b, Kategorie = AbgleichKategorie.Konflikt, Vorschlag = AbgleichAktion.Nichts, Aktion = AbgleichAktion.Nichts, Grund = UnlesbarGrund, Unlesbar = true });
                continue;
            }
            if (a is not null && b is not null)
            {
                if (Gleich(rel, a, b))
                {
                    if (Schreibweise(rel, a, b) is { } um) { zeilen.Add(um); continue; } 
                    k = AbgleichKategorie.Gleich; v = AbgleichAktion.Nichts; grund = "gleich";
                }
                else
                {
                    var linksNeuer = a.GeaendertUtc > b.GeaendertUtc + Toleranz; var rechtsNeuer = b.GeaendertUtc > a.GeaendertUtc + Toleranz;
                    switch (p.Art)
                    {
                        case AbgleichArt.Spiegeln:
                            k = linksNeuer ? AbgleichKategorie.LinksNeuer : rechtsNeuer ? AbgleichKategorie.RechtsNeuer : AbgleichKategorie.Verschieden;
                            v = AbgleichAktion.NachRechts; grund = rechtsNeuer ? "rechts neuer – Spiegeln ersetzt trotzdem (alte Fassung in die Ablage)" : "geändert";
                            break;
                        case AbgleichArt.Aktualisieren:
                            if (linksNeuer) { k = AbgleichKategorie.LinksNeuer; v = AbgleichAktion.NachRechts; grund = "links neuer"; }
                            else { k = AbgleichKategorie.Konflikt; v = AbgleichAktion.Nichts; grund = rechtsNeuer ? "rechts neuer – Aktualisieren überschreibt nichts Neueres" : "gleich alt, aber verschieden"; }
                            break;
                        default:
                            var lAlt = Unveraendert(a, sl); var rAlt = Unveraendert(b, sr);
                            if (bekannt && rAlt && !lAlt) { k = AbgleichKategorie.LinksNeuer; v = AbgleichAktion.NachRechts; grund = "links geändert"; }
                            else if (bekannt && lAlt && !rAlt) { k = AbgleichKategorie.RechtsNeuer; v = AbgleichAktion.NachLinks; grund = "rechts geändert"; }
                            else { k = AbgleichKategorie.Konflikt; v = AbgleichAktion.Nichts; grund = bekannt ? "auf beiden Seiten geändert – bitte entscheiden" : "erster Lauf, beide verschieden – bitte entscheiden"; }
                            break;
                    }
                }
            }
            else if (a is not null)
            {
                if (p.Art == AbgleichArt.Zweiseitig && sr is not null && Unveraendert(a, sl)) { k = AbgleichKategorie.GeloeschtRechts; v = AbgleichAktion.LoeschenLinks; grund = "rechts gelöscht – links auch weg (in die Ablage)"; }
                else if (p.Art == AbgleichArt.Zweiseitig && sr is not null) { k = AbgleichKategorie.Konflikt; v = AbgleichAktion.Nichts; grund = "rechts gelöscht, links geändert – bitte entscheiden"; }
                else { k = AbgleichKategorie.NurLinks; v = AbgleichAktion.NachRechts; grund = "neu links"; }
            }
            else
            {
                if (p.Art == AbgleichArt.Spiegeln) { k = AbgleichKategorie.NurRechts; v = AbgleichAktion.LoeschenRechts; grund = "fehlt links – Spiegeln entfernt rechts (in die Ablage)"; }
                else if (p.Art == AbgleichArt.Aktualisieren) { k = AbgleichKategorie.NurRechts; v = AbgleichAktion.Nichts; grund = "nur rechts – Aktualisieren löscht nichts"; }
                else if (sl is not null && Unveraendert(b!, sr)) { k = AbgleichKategorie.GeloeschtLinks; v = AbgleichAktion.LoeschenRechts; grund = "links gelöscht – rechts auch weg (in die Ablage)"; }
                else if (sl is not null) { k = AbgleichKategorie.Konflikt; v = AbgleichAktion.Nichts; grund = "links gelöscht, rechts geändert – bitte entscheiden"; }
                else { k = AbgleichKategorie.NurRechts; v = AbgleichAktion.NachLinks; grund = "neu rechts"; }
            }
            zeilen.Add(new AbgleichZeile { Pfad = rel, L = a, R = b, Kategorie = k, Vorschlag = v, Aktion = v, Grund = grund });
        }
        if (p.VerschiebenErkennen) VerschobenErkennen(zeilen, lw, rw, hinweise, ct);
        foreach (var o in lo) if (ro.Contains(o) && !UnterUnlesbar(o, unlesbar) && Schreibweise(o, null, null) is { } um) zeilen.Add(um);
        // Ordner: leere neue Ordner anlegen; Ordner, die nach dem Abgleich leer wären, wegräumen (nur wenn wirklich leer – nie mit ausgeschlossenem Inhalt)
        foreach (var o in lo.Except(ro, StringComparer.OrdinalIgnoreCase).OrderBy(x => x.Length))
        {
            if (UnterUnlesbar(o, unlesbar)) { zeilen.Add(new AbgleichZeile { Pfad = o, Ordner = true, Kategorie = AbgleichKategorie.Konflikt, Vorschlag = AbgleichAktion.Nichts, Aktion = AbgleichAktion.Nichts, Grund = UnlesbarGrund, Unlesbar = true }); continue; }
            var weg = p.Art == AbgleichArt.Zweiseitig && stand?.Ordner.Contains(o) == true;
            zeilen.Add(new AbgleichZeile { Pfad = o, Ordner = true, Kategorie = weg ? AbgleichKategorie.GeloeschtRechts : AbgleichKategorie.NurLinks, Vorschlag = weg ? AbgleichAktion.OrdnerWegLinks : AbgleichAktion.OrdnerRechts, Aktion = weg ? AbgleichAktion.OrdnerWegLinks : AbgleichAktion.OrdnerRechts, Grund = weg ? "Ordner rechts gelöscht" : "Ordner neu links" });
        }
        foreach (var o in ro.Except(lo, StringComparer.OrdinalIgnoreCase).OrderByDescending(x => x.Length))
        {
            if (UnterUnlesbar(o, unlesbar)) { zeilen.Add(new AbgleichZeile { Pfad = o, Ordner = true, Kategorie = AbgleichKategorie.Konflikt, Vorschlag = AbgleichAktion.Nichts, Aktion = AbgleichAktion.Nichts, Grund = UnlesbarGrund, Unlesbar = true }); continue; }
            var v = p.Art switch
            {
                AbgleichArt.Spiegeln => AbgleichAktion.OrdnerWegRechts,
                AbgleichArt.Aktualisieren => AbgleichAktion.Nichts,
                _ => stand?.Ordner.Contains(o) == true ? AbgleichAktion.OrdnerWegRechts : AbgleichAktion.OrdnerLinks,
            };
            zeilen.Add(new AbgleichZeile { Pfad = o, Ordner = true, Kategorie = v == AbgleichAktion.OrdnerWegRechts && p.Art == AbgleichArt.Zweiseitig ? AbgleichKategorie.GeloeschtLinks : AbgleichKategorie.NurRechts, Vorschlag = v, Aktion = v, Grund = v switch { AbgleichAktion.OrdnerWegRechts => "Ordner fehlt links – rechts weg, wenn er leer ist", AbgleichAktion.OrdnerLinks => "Ordner neu rechts", _ => "nur rechts" } });
        }
        if (p.Ablage == AbgleichAblage.Papierkorb)
            foreach (var (seite, w) in new[] { ("Links", lw), ("Rechts", rw) })
                if (korb.Problem(w) is { } pr) hinweise.Add($"{seite}: {pr} – Gelöschtes und Überschriebenes kommt dort in den Versionsordner „{Versionsordner}“, nicht in den Papierkorb.");
        return new AbgleichPlan(p, lw, rw, zeilen, hinweise, jetzt);
    }

    /// <summary>T-0825d: Aus „hier neu“ und „dort entfernen“ wird eine Verschiebung, wenn es genau ein Gegenstück gibt: gleiche Größe und gleiche SHA-256, beide Dateien
    /// werden dafür ganz gelesen. Gibt es mehrere gleiche Dateien, ist die Datei leer, nicht lesbar oder inzwischen geändert, bleibt alles wie ohne Erkennung.
    /// Grundlage sind nur Zeilen, die ohnehin zum Entfernen vorgeschlagen sind – bei „Aktualisieren“, beim ersten zweiseitigen Lauf und bei Konflikten gibt es keine.</summary>
    static void VerschobenErkennen(List<AbgleichZeile> zeilen, string lw, string rw, List<string> hinweise, CancellationToken ct)
    {
        foreach (var rechts in new[] { true, false }) // rechts = die rechte Seite zieht nach
        {
            var (neuW, altW) = rechts ? (lw, rw) : (rw, lw);
            var neu = zeilen.Where(z => z.Vorschlag == (rechts ? AbgleichAktion.NachRechts : AbgleichAktion.NachLinks) && (rechts ? z.R : z.L) is null).ToLookup(z => (rechts ? z.L : z.R)!.Groesse);
            var alt = zeilen.Where(z => z.Vorschlag == (rechts ? AbgleichAktion.LoeschenRechts : AbgleichAktion.LoeschenLinks)).ToLookup(z => (rechts ? z.R : z.L)!.Groesse);
            foreach (var g in alt.Where(g => g.Key > 0 && neu.Contains(g.Key)).ToList())
            {
                var unklar = false; // eine nicht lesbare Datei gleicher Größe könnte ein zweites Gegenstück sein
                List<(string Hash, AbgleichZeile Z)> Mit(IEnumerable<AbgleichZeile> zs, string w)
                {
                    var l = new List<(string, AbgleichZeile)>();
                    foreach (var z in zs)
                    {
                        ct.ThrowIfCancellationRequested();
                        try { l.Add((Hash(Path.Combine(w, z.Pfad)), z)); }
                        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { unklar = true; hinweise.Add($"Nicht auf Verschieben geprüft (nicht lesbar): {z.Pfad} ({e.Message})"); }
                    }
                    return l;
                }
                var n = Mit(neu[g.Key], neuW).ToLookup(x => x.Hash, x => x.Z); var a = Mit(g, altW).ToLookup(x => x.Hash, x => x.Z);
                if (unklar) continue;
                foreach (var h in a)
                {
                    if (h.Count() != 1 || n[h.Key].Count() != 1) continue; // mehrdeutig
                    var von = h.First(); var nach = n[h.Key].First();
                    if (nach.Pfad.StartsWith(von.Pfad + "\\", StringComparison.OrdinalIgnoreCase) || von.Pfad.StartsWith(nach.Pfad + "\\", StringComparison.OrdinalIgnoreCase)) continue; // aus einer Datei wurde ein Ordner gleichen Namens (oder umgekehrt)
                    var akt = rechts ? AbgleichAktion.VerschiebenRechts : AbgleichAktion.VerschiebenLinks;
                    zeilen[zeilen.IndexOf(nach)] = new AbgleichZeile
                    {
                        Pfad = nach.Pfad, L = nach.L, R = nach.R, Von = von.Pfad, VonDatei = rechts ? von.R : von.L, Kategorie = AbgleichKategorie.Verschoben, Vorschlag = akt, Aktion = akt,
                        Grund = $"{(rechts ? "links" : "rechts")} verschoben von „{von.Pfad}“ nach „{nach.Pfad}“ – gleicher Inhalt, {(rechts ? "rechts" : "links")} wird nur verschoben",
                    };
                    zeilen.Remove(von);
                }
            }
        }
    }

    /// <summary>T-0821k W2: liegt <paramref name="rel"/> in (oder ist) einem nicht lesbaren Ordner? „“ steht für die ganze Seite.</summary>
    static bool UnterUnlesbar(string rel, IReadOnlySet<string> unlesbar) =>
        unlesbar.Count > 0 && unlesbar.Any(u => u.Length == 0 || rel.Equals(u, StringComparison.OrdinalIgnoreCase) || rel.StartsWith(u.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));

    /// <summary>Wer darf eine Aktion für eine Zeile wählen? Konflikte: nach rechts, nach links oder nichts; sonst Vorschlag oder nichts.
    /// T-0821k W2: unter einem nicht lesbaren Ordner nur „nichts tun“.</summary>
    public static IReadOnlyList<AbgleichAktion> Wahl(AbgleichZeile z) => z.Unlesbar ? [AbgleichAktion.Nichts] : z.Ordner ? [z.Vorschlag, AbgleichAktion.Nichts]
        : NurSchreibweise(z.Von, z.Pfad) ? [z.Vorschlag, AbgleichAktion.Nichts]
        : z.Von.Length > 0 ? [z.Vorschlag, z.Vorschlag == AbgleichAktion.VerschiebenRechts ? AbgleichAktion.NachRechts : AbgleichAktion.NachLinks, AbgleichAktion.Nichts] // T-0825d: verschieben, zusätzlich kopieren (alter Ort bleibt) oder nichts
        : z.L is not null && z.R is not null ? [AbgleichAktion.NachRechts, AbgleichAktion.NachLinks, AbgleichAktion.Nichts]
        : z.L is not null ? [AbgleichAktion.NachRechts, AbgleichAktion.LoeschenLinks, AbgleichAktion.Nichts]
        : [AbgleichAktion.NachLinks, AbgleichAktion.LoeschenRechts, AbgleichAktion.Nichts];

    public static string AktionText(AbgleichAktion a) => a switch
    {
        AbgleichAktion.NachRechts => "nach rechts kopieren",
        AbgleichAktion.NachLinks => "nach links kopieren",
        AbgleichAktion.LoeschenRechts => "rechts entfernen",
        AbgleichAktion.LoeschenLinks => "links entfernen",
        AbgleichAktion.VerschiebenRechts => "rechts verschieben",
        AbgleichAktion.VerschiebenLinks => "links verschieben",
        AbgleichAktion.OrdnerRechts => "Ordner rechts anlegen",
        AbgleichAktion.OrdnerLinks => "Ordner links anlegen",
        AbgleichAktion.OrdnerWegRechts => "leeren Ordner rechts entfernen",
        AbgleichAktion.OrdnerWegLinks => "leeren Ordner links entfernen",
        _ => "nichts tun",
    };

    public static string KategorieText(AbgleichKategorie k) => k switch
    {
        AbgleichKategorie.Gleich => "Gleich",
        AbgleichKategorie.NurLinks => "Neu links",
        AbgleichKategorie.NurRechts => "Nur rechts",
        AbgleichKategorie.LinksNeuer => "Links neuer",
        AbgleichKategorie.RechtsNeuer => "Rechts neuer",
        AbgleichKategorie.Verschieden => "Verschieden",
        AbgleichKategorie.GeloeschtLinks => "Links gelöscht",
        AbgleichKategorie.GeloeschtRechts => "Rechts gelöscht",
        AbgleichKategorie.Verschoben => "Verschoben",
        _ => "Konflikt",
    };

    /// <summary>Kurzfassung des Plans für die Ja-Karte: „12 Dateien nach rechts (34 MB), 3 entfernen (Papierkorb), 2 Konflikte übersprungen“.</summary>
    public static string Zusammenfassung(AbgleichPlan plan)
    {
        var w = plan.Arbeit.ToList();
        long Bytes(IEnumerable<AbgleichZeile> zs, bool rechts) => zs.Sum(z => (rechts ? z.L : z.R)?.Groesse ?? 0);
        var teile = new List<string>();
        var nr = w.Where(z => z.Aktion == AbgleichAktion.NachRechts).ToList(); var nl = w.Where(z => z.Aktion == AbgleichAktion.NachLinks).ToList();
        var weg = w.Count(z => z.Aktion is AbgleichAktion.LoeschenRechts or AbgleichAktion.LoeschenLinks or AbgleichAktion.OrdnerWegLinks or AbgleichAktion.OrdnerWegRechts);
        if (nr.Count > 0) teile.Add($"{nr.Count} nach rechts ({Zeit.Groesse(Bytes(nr, true))})");
        if (nl.Count > 0) teile.Add($"{nl.Count} nach links ({Zeit.Groesse(Bytes(nl, false))})");
        var name = w.Count(z => NurSchreibweise(z.Von, z.Pfad)); var um = w.Count(z => z.Aktion is AbgleichAktion.VerschiebenRechts or AbgleichAktion.VerschiebenLinks) - name;
        if (um > 0) teile.Add($"{um} nur verschieben");
        if (name > 0) teile.Add($"{name} nur umbenennen");
        if (weg > 0) teile.Add($"{weg} entfernen ({(plan.Paar.Ablage == AbgleichAblage.Papierkorb ? "in den Papierkorb" : "in den Versionsordner")})");
        var ers = w.Count(z => z.L is not null && z.R is not null && z.Aktion is AbgleichAktion.NachRechts or AbgleichAktion.NachLinks);
        if (ers > 0) teile.Add(ers == 1 ? "davon 1 ersetzt eine vorhandene Datei (die alte Fassung kommt in die Ablage)" : $"davon {ers} ersetzen vorhandene Dateien (die alten Fassungen kommen in die Ablage)");
        var offen = plan.Zeilen.Count(z => z.Kategorie == AbgleichKategorie.Konflikt && z.Aktion == AbgleichAktion.Nichts);
        if (offen > 0) teile.Add($"{offen} Konflikt(e) bleiben unberührt");
        return teile.Count == 0 ? "Beide Seiten sind gleich – nichts zu tun." : string.Join(", ", teile) + ".";
    }

    // ---------------- Ausführen ----------------

    /// <summary>Meldung, wenn ein Kinder- oder Nicht-Verwalter-Profil abgleichen möchte.</summary>
    public const string NurErwachsene = "Abgleichen ändert Dateien auf dem PC. Das darf nur ein Erwachsenen-Profil. Vergleichen und die Vorschau ansehen geht. Es wurde nichts geändert.";

    /// <summary>Führt den Plan aus – erst nach dem Ja der Person (Seite). Nur Erwachsene (Rechte-Kern). Vor jeder Aktion wird geprüft, dass die Datei noch so ist
    /// wie in der Vorschau; sonst wird sie übersprungen. Überschriebenes und Gelöschtes geht nie verloren: Papierkorb oder Versionsordner
    /// „.trendo-versionen\&lt;Zeitpunkt&gt;\…“ auf der jeweiligen Seite. Kopiert wird über eine Zwischendatei (kein halber Stand unter dem echten Namen).</summary>
    public static AbgleichErgebnis Ausfuehren(Principal wer, AbgleichPlan plan, IPapierkorb korb, AuditLog? audit, Action<int, int, string>? fortschritt = null, CancellationToken ct = default)
    {
        Rbac.DemandSoftware(wer, "Abgleich ausführen: " + plan.Paar.Name, audit, NurErwachsene);
        // Ziele erneut prüfen (Dokument kann seit der Vorschau geändert sein)
        if (SicherPfade.OrdnerProblem(plan.Links, plan.Arbeit.Any(z => z.Aktion is AbgleichAktion.NachLinks or AbgleichAktion.LoeschenLinks or AbgleichAktion.OrdnerLinks or AbgleichAktion.OrdnerWegLinks or AbgleichAktion.VerschiebenLinks), out _) is { } pl) throw new InvalidOperationException("Links: " + pl);
        if (SicherPfade.OrdnerProblem(plan.Rechts, true, out _) is { } pr) throw new InvalidOperationException("Rechts: " + pr);
        var jetzt = DateTimeOffset.Now; // Ordnername in Ortszeit MIT Abstand zu UTC – eindeutig auch in der doppelten Oktober-Stunde
        var stempel = jetzt.ToString("yyyy-MM-dd HHmmss", System.Globalization.CultureInfo.InvariantCulture) + (jetzt.Offset < TimeSpan.Zero ? " -" : " +") + jetzt.Offset.ToString("hhmm", System.Globalization.CultureInfo.InvariantCulture);
        int kopiert = 0, geloescht = 0, ueber = 0, fehler = 0; long bytes = 0; var meld = new List<string>(); var umzuege = new List<AbgleichUmzug>();
        var offen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // T-0821k W1: nicht erledigte Zeilen behalten ihren alten Stand
        var arbeit = plan.Arbeit.OrderBy(z => z.Ordner && z.Aktion is AbgleichAktion.OrdnerWegLinks or AbgleichAktion.OrdnerWegRechts ? 2 : z.Ordner ? 0 : 1).ThenByDescending(z => z.Aktion is AbgleichAktion.OrdnerWegLinks or AbgleichAktion.OrdnerWegRechts ? z.Pfad.Length : 0).ToList();
        var i = 0; var abgebrochen = false;
        void Bleibt(AbgleichZeile z) { offen.Add(z.Pfad); if (z.Von.Length > 0) offen.Add(z.Von); } // T-0825d: bei einer Verschiebung bleiben beide Orte offen
        foreach (var z in arbeit)
        {
            if (ct.IsCancellationRequested) { abgebrochen = true; meld.Add("Abgebrochen – Erledigtes bleibt, der Rest blieb unverändert."); foreach (var rest in arbeit.Skip(i)) Bleibt(rest); break; }
            fortschritt?.Invoke(++i, arbeit.Count, z.Pfad);
            try
            {
                // T-0821c (Lehre Paket a): nur zulässige relative Pfade und keine Verknüpfung auf dem Weg der Seite, die geschrieben oder geleert wird
                if (SicherPfade.Relativ(z.Pfad) is null) throw new UebersprungenException("unzulässiger Pfad – übersprungen.");
                var seite = z.Aktion is AbgleichAktion.NachLinks or AbgleichAktion.LoeschenLinks or AbgleichAktion.OrdnerLinks or AbgleichAktion.OrdnerWegLinks or AbgleichAktion.VerschiebenLinks ? plan.Links : plan.Rechts;
                if (SicherPfade.VerknuepfungAufDemWeg(seite, Path.Combine(seite, z.Pfad)) is { } vk) throw new UebersprungenException($"„{vk}“ ist eine Verknüpfung (Junction/Symlink) – übersprungen, nichts geändert.");
                switch (z.Aktion)
                {
                    case AbgleichAktion.VerschiebenRechts or AbgleichAktion.VerschiebenLinks:
                        var um = Verschiebe(plan, z, seite); umzuege.Add(um);
                        if (umzuege.Count <= 40) meld.Add($"{(um.Rechts ? "Rechts" : "Links")} verschoben von „{um.Von}“ nach „{um.Nach}“.");
                        else if (umzuege.Count == 41) meld.Add("Weitere verschobene Dateien stehen nicht einzeln hier.");
                        break;
                    case AbgleichAktion.NachRechts: bytes += Kopiere(plan, z, true, korb, stempel); kopiert++; break;
                    case AbgleichAktion.NachLinks: bytes += Kopiere(plan, z, false, korb, stempel); kopiert++; break;
                    case AbgleichAktion.LoeschenRechts: Ablegen(plan, Path.Combine(plan.Rechts, z.Pfad), plan.Rechts, z.Pfad, z.R, korb, stempel); geloescht++; break;
                    case AbgleichAktion.LoeschenLinks: Ablegen(plan, Path.Combine(plan.Links, z.Pfad), plan.Links, z.Pfad, z.L, korb, stempel); geloescht++; break;
                    case AbgleichAktion.OrdnerRechts: Directory.CreateDirectory(Path.Combine(plan.Rechts, z.Pfad)); break;
                    case AbgleichAktion.OrdnerLinks: Directory.CreateDirectory(Path.Combine(plan.Links, z.Pfad)); break;
                    case AbgleichAktion.OrdnerWegRechts or AbgleichAktion.OrdnerWegLinks:
                        var d = Path.Combine(z.Aktion == AbgleichAktion.OrdnerWegRechts ? plan.Rechts : plan.Links, z.Pfad);
                        if (!Directory.Exists(d)) break;
                        if (Directory.EnumerateFileSystemEntries(d).Any()) { ueber++; offen.Add(z.Pfad); meld.Add($"Ordner nicht leer, bleibt: {z.Pfad}"); break; }
                        Directory.Delete(d); geloescht++; // nur ein LEERER Ordner – es geht nichts verloren
                        break;
                }
            }
            catch (UebersprungenException e) { ueber++; Bleibt(z); meld.Add($"{z.Pfad}: {e.Message}"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { fehler++; Bleibt(z); meld.Add($"{z.Pfad}: {e.Message}"); }
        }
        audit?.Append(wer.Name, "abgleich.lauf", $"{plan.Paar.Name}: {kopiert} kopiert, {umzuege.Count} verschoben, {geloescht} entfernt, {ueber} übersprungen, {fehler} Fehler");
        return new AbgleichErgebnis(kopiert, geloescht, ueber, fehler, bytes, meld, abgebrochen) { Offen = offen, Verschoben = umzuege };
    }

    sealed class UebersprungenException(string m) : Exception(m);

    static void PruefeUnveraendert(string datei, AbgleichDatei? erwartet)
    {
        if (erwartet is null) { if (File.Exists(datei)) throw new UebersprungenException("ist seit der Vorschau neu entstanden – übersprungen, bitte neu vergleichen."); return; }
        var fi = new FileInfo(datei);
        if (!fi.Exists) throw new UebersprungenException("gibt es seit der Vorschau nicht mehr – übersprungen.");
        if (fi.Length != erwartet.Groesse || (fi.LastWriteTimeUtc - erwartet.GeaendertUtc).Duration() > TimeSpan.FromSeconds(1)) throw new UebersprungenException("wurde seit der Vorschau geändert – übersprungen, bitte neu vergleichen.");
    }

    static long Kopiere(AbgleichPlan plan, AbgleichZeile z, bool nachRechts, IPapierkorb korb, string stempel)
    {
        var (vonW, zuW, von, zu) = nachRechts ? (plan.Links, plan.Rechts, z.L, z.R) : (plan.Rechts, plan.Links, z.R, z.L);
        var quelle = Path.Combine(vonW, z.Pfad); var ziel = Path.Combine(zuW, z.Pfad);
        if (!SicherPfade.Innerhalb(ziel, zuW)) throw new UebersprungenException("liegt außerhalb des Ordners – übersprungen.");
        if (von is null) throw new UebersprungenException("ohne Quelle – übersprungen.");
        PruefeUnveraendert(quelle, von); PruefeUnveraendert(ziel, zu);
        Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
        using var zw = AtomicFile.Zwischen(ziel);
        File.Copy(quelle, zw.Path); // Zeitstempel bleiben erhalten
        File.SetLastWriteTimeUtc(zw.Path, File.GetLastWriteTimeUtc(quelle));
        if (zu is not null) Ablegen(plan, ziel, zuW, z.Pfad, zu, korb, stempel);
        File.Move(zw.Path, ziel);
        return von.Groesse;
    }

    /// <summary>T-0825d: verschiebt die Datei auf der nachziehenden Seite an ihren neuen Ort. Vorher muss die Datei am alten Ort und die Vorlage auf der anderen Seite noch
    /// so sein wie in der Vorschau, der neue Ort muss frei sein. Überschreibt nie. Danach trägt sie die Änderungszeit der Vorlage (der Inhalt ist gleich).</summary>
    static AbgleichUmzug Verschiebe(AbgleichPlan plan, AbgleichZeile z, string seite)
    {
        var rechts = z.Aktion == AbgleichAktion.VerschiebenRechts;
        if (NurSchreibweise(z.Von, z.Pfad))
        {
            var (v, n, andere) = (Path.Combine(seite, z.Von), Path.Combine(seite, z.Pfad), Path.Combine(rechts ? plan.Links : plan.Rechts, z.Pfad));
            if (!HeisstSo(andere)) throw new UebersprungenException("wurde seit der Vorschau umbenannt – übersprungen, bitte neu vergleichen.");
            if (!z.Ordner) { PruefeUnveraendert(andere, rechts ? z.L : z.R); PruefeUnveraendert(v, z.VonDatei); }
            Umbenennen(v, n, z.Ordner); var zeit = File.GetLastWriteTimeUtc(n); return new AbgleichUmzug(rechts, z.Von, z.Pfad, z.VonDatei?.Groesse ?? 0, zeit, zeit, z.Ordner);
        }
        if (SicherPfade.Relativ(z.Von) is null || z.VonDatei is not { } alt || (rechts ? z.L : z.R) is not { } vorlage) throw new UebersprungenException("unzulässiger Pfad – übersprungen.");
        var von = Path.Combine(seite, z.Von); var nach = Path.Combine(seite, z.Pfad);
        if (SicherPfade.VerknuepfungAufDemWeg(seite, von) is { } vk) throw new UebersprungenException($"„{vk}“ ist eine Verknüpfung (Junction/Symlink) – übersprungen, nichts geändert.");
        PruefeUnveraendert(Path.Combine(rechts ? plan.Links : plan.Rechts, z.Pfad), vorlage); PruefeUnveraendert(von, alt); PruefeUnveraendert(nach, null);
        var vorher = File.GetLastWriteTimeUtc(von);
        Directory.CreateDirectory(Path.GetDirectoryName(nach)!);
        File.Move(von, nach);
        ZeitSetzen(nach, vorlage.GeaendertUtc);
        return new AbgleichUmzug(rechts, z.Von, z.Pfad, alt.Groesse, vorher, File.GetLastWriteTimeUtc(nach));
    }

    /// <summary>T-0825k B12: Unterscheiden sich zwei Pfade nur in Groß- und Kleinschreibung?</summary>
    public static bool NurSchreibweise(string von, string nach) => von.Length > 0 && von != nach && von.Equals(nach, StringComparison.OrdinalIgnoreCase);
    static Dictionary<string, string> Namen(IEnumerable<string> pfade) { var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var x in pfade) d.TryAdd(x, x); return d; }
    /// <summary>Liegt dort etwas mit genau dieser Schreibweise?</summary>
    static bool HeisstSo(string pfad) => Path.GetDirectoryName(pfad) is { } o && Directory.Exists(o) && new DirectoryInfo(o).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0 }).Any(x => x.Name == Path.GetFileName(pfad));
    /// <summary>Ändert nur die Schreibweise eines Namens, über einen freien Zwischennamen im selben Ordner. Geht der zweite Schritt nicht, kommt der alte Name zurück.</summary>
    static void Umbenennen(string von, string nach, bool ordner)
    {
        if (!HeisstSo(von)) throw new UebersprungenException("heißt inzwischen anders – übersprungen, bitte neu vergleichen.");
        void Zieh(string a, string b) { if (ordner) Directory.Move(a, b); else File.Move(a, b); }
        var mitte = Path.Combine(Path.GetDirectoryName(von)!, ".trendo-name-" + Guid.NewGuid().ToString("N")[..8]); Zieh(von, mitte);
        try { Zieh(mitte, nach); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Zieh(mitte, von); throw; }
    }

    /// <summary>Änderungszeit setzen, auch bei schreibgeschützten Dateien (der Schreibschutz bleibt).</summary>
    static void ZeitSetzen(string datei, DateTime utc)
    {
        var at = File.GetAttributes(datei); var schutz = at.HasFlag(FileAttributes.ReadOnly);
        if (schutz) File.SetAttributes(datei, at & ~FileAttributes.ReadOnly);
        try { File.SetLastWriteTimeUtc(datei, utc); }
        finally { if (schutz) File.SetAttributes(datei, at); }
    }

    /// <summary>T-0825d: nimmt die Verschiebungen des letzten Laufs zurück – nur nach Ja, nur Erwachsene. Jede Datei kommt an ihren alten Ort, aber nur, wenn sie noch
    /// so ist wie nach dem Verschieben und der alte Ort frei ist; sonst bleibt sie, wo sie ist. Nichts wird überschrieben oder gelöscht.</summary>
    public static (int Zurueck, List<string> Meldungen) VerschiebenZuruecknehmen(Principal wer, AbgleichPaar p, AbgleichUmzuege u, AuditLog? audit) { var (n, meld, _) = VerschiebenZuruecknehmen(wer, p, u, audit, null, default); return (n, meld); }
    /// <summary>T-0825k B14: mit Fortschritt und Abbruch. <c>Offen</c> ist, was nach einem Abbruch noch nicht an der Reihe war.</summary>
    public static (int Zurueck, List<string> Meldungen, List<AbgleichUmzug> Offen) VerschiebenZuruecknehmen(Principal wer, AbgleichPaar p, AbgleichUmzuege u, AuditLog? audit, Action<int, int, string>? fortschritt, CancellationToken ct)
    {
        Rbac.DemandSoftware(wer, "Verschieben zurücknehmen: " + p.Name, audit, NurErwachsene);
        var n = 0; var meld = new List<string>(); var dran = 0;
        foreach (var x in Enumerable.Reverse(u.Liste))
        {
            if (ct.IsCancellationRequested) break;
            fortschritt?.Invoke(++dran, u.Liste.Count, x.Nach);
            try
            {
                if (SicherPfade.OrdnerProblem(x.Rechts ? p.Rechts : p.Links, true, out var seite) is { } op) throw new UebersprungenException(op);
                if (!string.Equals(seite, x.Rechts ? u.Rechts : u.Links, StringComparison.OrdinalIgnoreCase)) throw new UebersprungenException("gehört zu einem anderen Ordner – übersprungen.");
                if (SicherPfade.Unter(seite, x.Von) is not { } alt || SicherPfade.Unter(seite, x.Nach) is not { } jetzt) throw new UebersprungenException("unzulässiger Pfad – übersprungen.");
                if ((SicherPfade.VerknuepfungAufDemWeg(seite, alt) ?? SicherPfade.VerknuepfungAufDemWeg(seite, jetzt)) is { } vk) throw new UebersprungenException($"„{vk}“ ist eine Verknüpfung (Junction/Symlink) – übersprungen, nichts geändert.");
                var name = NurSchreibweise(x.Von, x.Nach);
                if (name && x.Ordner) { if (!Directory.Exists(jetzt)) throw new UebersprungenException("ist nicht mehr da."); Umbenennen(jetzt, alt, true); n++; continue; }
                var fi = new FileInfo(jetzt);
                if (!fi.Exists || fi.Length != x.Groesse || (fi.LastWriteTimeUtc - x.ZeitNachher).Duration() > TimeSpan.FromSeconds(1)) throw new UebersprungenException("ist nicht mehr da oder wurde seitdem geändert – bleibt, wie sie ist.");
                if (name) { Umbenennen(jetzt, alt, false); n++; continue; }
                if (File.Exists(alt) || Directory.Exists(alt)) throw new UebersprungenException($"am alten Ort „{x.Von}“ liegt schon etwas – bleibt, wo sie ist.");
                Directory.CreateDirectory(Path.GetDirectoryName(alt)!);
                File.Move(jetzt, alt); n++;
                ZeitSetzen(alt, x.ZeitVorher);
            }
            catch (Exception e) when (e is UebersprungenException or IOException or UnauthorizedAccessException) { meld.Add($"{x.Nach}: {e.Message}"); }
        }
        audit?.Append(wer.Name, "abgleich.verschieben-zurueck", $"{p.Name}: {n} zurück, {meld.Count} nicht");
        return (n, meld, u.Liste[..(u.Liste.Count - dran)]);
    }

    public static AbgleichUmzuege Umzuege(AbgleichPlan plan, AbgleichErgebnis e, DateTimeOffset jetzt) => new() { Links = plan.Links, Rechts = plan.Rechts, Zeit = Sichern.Zeit.Iso(jetzt), Liste = [.. e.Verschoben] };
    public static void UmzuegeSpeichern(string datei, AbgleichUmzuege u) => AtomicFile.WriteAllText(datei, JsonSerializer.Serialize(u, StandJson));
    /// <summary>Verschiebungen des letzten Laufs laden; null, wenn es keine gibt, die Datei unlesbar ist oder sie zu anderen Ordnern gehört.</summary>
    public static AbgleichUmzuege? UmzuegeLaden(string datei, AbgleichPaar p)
    {
        if (!File.Exists(datei)) return null;
        AbgleichUmzuege? u;
        try { u = JsonSerializer.Deserialize<AbgleichUmzuege>(File.ReadAllText(datei), StandJson); }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine("Abgleich: letzte Verschiebungen nicht lesbar – " + e.Message); return null; }
        SicherPfade.OrdnerProblem(p.Links, false, out var lw); SicherPfade.OrdnerProblem(p.Rechts, false, out var rw);
        return u is { Liste.Count: > 0 } && string.Equals(u.Links, lw, StringComparison.OrdinalIgnoreCase) && string.Equals(u.Rechts, rw, StringComparison.OrdinalIgnoreCase) ? u : null;
    }

    /// <summary>Datei aus dem Weg räumen, ohne sie zu verlieren: Papierkorb (wenn es dort einen gibt und so eingestellt) oder Versionsordner der Seite.</summary>
    static void Ablegen(AbgleichPlan plan, string datei, string wurzel, string rel, AbgleichDatei? erwartet, IPapierkorb korb, string stempel)
    {
        PruefeUnveraendert(datei, erwartet);
        if (plan.Paar.Ablage == AbgleichAblage.Papierkorb && korb.Problem(datei) is null) { korb.Wegwerfen(datei); return; }
        var ziel = Path.Combine(wurzel, Versionsordner, stempel, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
        File.Move(datei, ziel);
    }

    // ---------------- Stand (für „Zweiseitig“) ----------------

    /// <summary>Nach einem Lauf: was auf beiden Seiten liegt, wird der neue Stand. Danach kann der nächste Lauf erkennen, wo gelöscht oder geändert wurde.</summary>
    public static AbgleichStand NeuerStand(AbgleichPaar p, CancellationToken ct = default)
    {
        SicherPfade.OrdnerProblem(p.Links, false, out var lw); SicherPfade.OrdnerProblem(p.Rechts, false, out var rw);
        var f = new DateiFilter(p.Ausschliessen.Append(Versionsordner + "\\"), p.NurDiese); var h = new List<string>();
        var (ld, lo) = Einlesen(lw, f, h, ct); var (rd, ro) = Einlesen(rw, f, h, ct);
        var s = new AbgleichStand { Links = lw, Rechts = rw };
        foreach (var rel in ld.Keys.Union(rd.Keys, StringComparer.OrdinalIgnoreCase))
        {
            ld.TryGetValue(rel, out var a); rd.TryGetValue(rel, out var b);
            s.Dateien[rel] = new AbgleichStandDatei(a, b);
        }
        foreach (var o in lo.Intersect(ro, StringComparer.OrdinalIgnoreCase)) s.Ordner.Add(o);
        return s;
    }

    /// <summary>T-0821k W1/W2: Stand nach einem Lauf. Erledigtes und Gleiches bekommt den heutigen Stand beider Seiten. Zeilen, die offen blieben – nicht entschiedene
    /// Konflikte, „nichts tun“, Kopier- oder Löschfehler, Übersprungenes und alles unter einem nicht lesbaren Ordner – behalten ihren alten Eintrag aus
    /// <paramref name="alt"/>; hatten sie keinen, bekommen sie keinen. Sonst sähe der nächste Lauf eine offene Änderung als „schon abgeglichen“ und überschriebe still.</summary>
    public static AbgleichStand StandNachLauf(AbgleichPaar p, AbgleichPlan plan, AbgleichErgebnis e, AbgleichStand? alt, CancellationToken ct = default, Func<string, DateiFilter, List<string>, CancellationToken, AbgleichEinlesung>? leser = null)
    {
        leser ??= EinlesenMitFehlern;
        SicherPfade.OrdnerProblem(p.Links, false, out var lw); SicherPfade.OrdnerProblem(p.Rechts, false, out var rw);
        var f = new DateiFilter(p.Ausschliessen.Append(Versionsordner + "\\"), p.NurDiese); var h = new List<string>();
        var le = leser(lw, f, h, ct); var re = leser(rw, f, h, ct);
        var unlesbar = le.Unlesbar.Concat(re.Unlesbar).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var offen = new HashSet<string>(e.Offen, StringComparer.OrdinalIgnoreCase);
        foreach (var z in plan.Zeilen) if (z.Unlesbar || z.Aktion == AbgleichAktion.Nichts && z.Kategorie != AbgleichKategorie.Gleich) offen.Add(z.Pfad);
        foreach (var z in plan.Zeilen) if (z.Von.Length > 0 && z.Aktion is not (AbgleichAktion.VerschiebenRechts or AbgleichAktion.VerschiebenLinks)) offen.Add(z.Von); // T-0825d: alter Ort blieb liegen
        bool Behalten(string rel) => offen.Contains(rel) || UnterUnlesbar(rel, unlesbar);
        var s = new AbgleichStand { Links = lw, Rechts = rw, NameAnders = new(StringComparer.OrdinalIgnoreCase) };
        var (ln, rn, an) = (Namen(le.Dateien.Keys.Concat(le.Ordner)), Namen(re.Dateien.Keys.Concat(re.Ordner)), Namen(alt?.Dateien.Keys.Concat(alt.Ordner) ?? []));
        void Merke(string rel) { if (ln.TryGetValue(rel, out var l) && rn.TryGetValue(rel, out var r) && Path.GetFileName(l) != Path.GetFileName(r)) s.NameAnders.Add(rel); }
        void Halte(string rel) { if (alt?.NameAnders is not { } x || x.Contains(rel)) s.NameAnders.Add(rel); }
        var alleDateien = le.Dateien.Keys.Union(re.Dateien.Keys, StringComparer.OrdinalIgnoreCase).Union(alt?.Dateien.Keys.Where(Behalten) ?? [], StringComparer.OrdinalIgnoreCase);
        foreach (var rel in alleDateien)
        {
            if (Behalten(rel)) { if (alt is not null && alt.Dateien.TryGetValue(rel, out var vorher)) { s.Dateien[an[rel]] = vorher; Halte(rel); } continue; }
            le.Dateien.TryGetValue(rel, out var a); re.Dateien.TryGetValue(rel, out var b);
            s.Dateien[rel] = new AbgleichStandDatei(a, b); Merke(rel);
        }
        foreach (var o in le.Ordner.Intersect(re.Ordner, StringComparer.OrdinalIgnoreCase)) if (!Behalten(o)) { s.Ordner.Add(o); Merke(o); }
        if (alt is not null) foreach (var o in alt.Ordner) if (Behalten(o)) { s.Ordner.Add(o); Halte(o); }
        return s;
    }

    /// <summary>Stand speichern (atomar) in Trendos Datenordner – je Ordnerpaar eine Datei.</summary>
    public static void StandSpeichern(string datei, AbgleichStand s) => AtomicFile.WriteAllText(datei, JsonSerializer.Serialize(s, StandJson));

    /// <summary>Stand laden. Fehlt die Datei: null (erster Lauf). Gehört der Stand zu anderen Ordnern: null (sonst würde falsch gelöscht).
    /// Ist sie kaputt: Fehler mit Satz – nie still leer, sonst würde ein zweiseitiger Lauf Löschungen falsch deuten.</summary>
    public static AbgleichStand? StandLaden(string datei, AbgleichPaar p)
    {
        if (!File.Exists(datei)) return null;
        AbgleichStand? s;
        try { s = JsonSerializer.Deserialize<AbgleichStand>(File.ReadAllText(datei), StandJson); }
        catch (JsonException e) { throw new InvalidDataException($"Der gemerkte Stand dieses Ordnerpaars ist beschädigt ({Path.GetFileName(datei)}). Trendo gleicht deshalb wie beim ersten Mal ab: ohne zu löschen. ({e.Message})", e); }
        if (s is null) return null;
        SicherPfade.OrdnerProblem(p.Links, false, out var lw); SicherPfade.OrdnerProblem(p.Rechts, false, out var rw);
        if (!string.Equals(s.Links, lw, StringComparison.OrdinalIgnoreCase) || !string.Equals(s.Rechts, rw, StringComparison.OrdinalIgnoreCase)) return null;
        // nur gültige relative Pfade übernehmen (fremde Datei)
        var sauber = new AbgleichStand { Links = s.Links, Rechts = s.Rechts };
        foreach (var (k, v) in s.Dateien) if (SicherPfade.Relativ(k) is { } r) sauber.Dateien[r] = v;
        foreach (var o in s.Ordner) if (SicherPfade.Relativ(o) is { } r) sauber.Ordner.Add(r);
        if (s.NameAnders is not null) sauber.NameAnders = new(s.NameAnders.Where(x => x is not null), StringComparer.OrdinalIgnoreCase);
        return sauber;
    }

    /// <summary>T-0821k W3: Was die KI vom Abgleich sieht – Ordner, Namen und Meldungen durch <see cref="Aufraeumen.KiSchwaerzen"/> (Benutzerordner → „&lt;benutzer&gt;“).
    /// Änderungen aus dieser Sicht werden nie übernommen: die KI-Aktion arbeitet am echten Dokument, die Prüfung vergleicht mit dem vollen Stand.</summary>
    public static AbgleichBuch KiSicht(AbgleichBuch b)
    {
        var v = BizJson.Clone(b);
        foreach (var p in v.Paare) { p.Links = Aufraeumen.KiSchwaerzen.Text(p.Links); p.Rechts = Aufraeumen.KiSchwaerzen.Text(p.Rechts); p.Name = Aufraeumen.KiSchwaerzen.Text(p.Name); }
        foreach (var e in v.Protokoll) { e.Paar = Aufraeumen.KiSchwaerzen.Text(e.Paar); e.Meldungen = [.. e.Meldungen.Select(Aufraeumen.KiSchwaerzen.Text)]; }
        return v;
    }

    /// <summary>T-0821k K4: Liegt eine Seite auf einem FAT- oder exFAT-Laufwerk? <paramref name="format"/>: Dateisystem eines Pfads (Tests ersetzen das), sonst DriveInfo.</summary>
    public static bool FatSeite(AbgleichPaar p, Func<string, string?>? format = null)
    {
        format ??= LaufwerksFormat;
        foreach (var s in new[] { p.Links, p.Rechts })
        {
            if (s.Trim().Length == 0 || SicherPfade.OrdnerProblem(s, false, out var voll) is not null) continue;
            if (format(voll) is { } f && (f.StartsWith("FAT", StringComparison.OrdinalIgnoreCase) || f.Equals("exFAT", StringComparison.OrdinalIgnoreCase))) return true;
        }
        return false;
    }

    /// <summary>Dateisystem des Laufwerks („NTFS“, „FAT32“, „exFAT“ …) oder null, wenn Windows es nicht nennt (Netzpfad, Laufwerk nicht bereit).</summary>
    public static string? LaufwerksFormat(string pfad)
    {
        try { return Path.GetPathRoot(pfad) is { Length: > 0 } w && !w.StartsWith(@"\\", StringComparison.Ordinal) ? new DriveInfo(w).DriveFormat : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { System.Diagnostics.Trace.WriteLine("Abgleich: Laufwerksformat unbekannt – " + e.Message); return null; }
    }

    static readonly JsonSerializerOptions StandJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // ---------------- Protokoll, Export, Profil teilen ----------------

    public static AbgleichEintrag Eintrag(AbgleichPaar p, AbgleichErgebnis e, DateTimeOffset jetzt) => new()
    {
        Zeit = Zeit.Iso(jetzt), Paar = p.Name, Art = ArtName(p.Art), Kopiert = e.Kopiert, Geloescht = e.Geloescht, Verschoben = e.Verschoben.Count, Uebersprungen = e.Uebersprungen, Fehler = e.Fehler, Bytes = e.Bytes,
        Meldungen = [.. e.Meldungen.Take(50)],
    };

    public static void Protokollieren(AbgleichBuch b, AbgleichEintrag e)
    {
        b.Protokoll.Insert(0, e);
        if (b.Protokoll.Count > MaxProtokoll) b.Protokoll.RemoveRange(MaxProtokoll, b.Protokoll.Count - MaxProtokoll);
    }

    /// <summary>Vorschau als CSV (Semikolon, UTF-8 mit BOM – öffnet in Calc/Excel). Jeder Freitext über <see cref="ExportZelle"/>.</summary>
    public static string PlanCsv(AbgleichPlan plan)
    {
        var sb = new StringBuilder("Pfad;Kategorie;Aktion;Grund;Größe links;Geändert links;Größe rechts;Geändert rechts;Verschoben von\r\n");
        foreach (var z in plan.Zeilen)
            sb.Append(string.Join(';', ExportZelle.Csv(z.Pfad), ExportZelle.Csv(KategorieText(z.Kategorie)), ExportZelle.Csv(AktionText(z.Aktion)), ExportZelle.Csv(z.Grund),
                z.L?.Groesse.ToString() ?? "", ExportZelle.Csv(z.L is { } a ? Zeit.Iso(a.GeaendertUtc) : ""), z.R?.Groesse.ToString() ?? "", ExportZelle.Csv(z.R is { } b ? Zeit.Iso(b.GeaendertUtc) : ""), ExportZelle.Csv(z.Von))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Protokoll als CSV. Zeit mit Zeitzone (UTC „Z“ und Ortszeit mit Abstand).</summary>
    public static string ProtokollCsv(AbgleichBuch b)
    {
        var sb = new StringBuilder("Zeit (UTC);Zeit (Ortszeit);Ordnerpaar;Art;Kopiert;Entfernt;Übersprungen;Fehler;Bytes;Meldungen;Verschoben\r\n");
        foreach (var e in b.Protokoll)
            sb.Append(string.Join(';', ExportZelle.Csv(e.Zeit), ExportZelle.Csv(Zeit.Lesen(e.Zeit) is { } t ? Zeit.Text(t) : ""), ExportZelle.Csv(e.Paar), ExportZelle.Csv(e.Art),
                e.Kopiert, e.Geloescht, e.Uebersprungen, e.Fehler, e.Bytes, ExportZelle.Csv(string.Join(" | ", e.Meldungen)), e.Verschoben)).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Ordnerpaare als JSON zum Weitergeben (ohne Protokoll).</summary>
    public static string ProfileJson(AbgleichBuch b) => new JsonObject { ["format"] = "trendo-abgleich", ["version"] = 1, ["paare"] = BizJson.To(new AbgleichBuch { Paare = b.Paare })["paare"]!.DeepClone() }.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    /// <summary>Profile aus einer fremden JSON-Datei übernehmen: jede Angabe wird geprüft (Pfade über <see cref="SicherPfade"/>, Muster, Art).
    /// Ungültige Paare werden mit Grund gemeldet und nicht übernommen. Liefert die übernommenen Paare (neue Kennungen).</summary>
    public static (List<AbgleichPaar> Neu, List<string> Abgelehnt) ProfileEinlesen(string json)
    {
        JsonNode? n;
        try { n = JsonNode.Parse(json); }
        catch (JsonException e) { throw new InvalidDataException("Die Datei ist kein gültiges JSON: " + e.Message, e); }
        if (n?["format"]?.GetValue<string>() != "trendo-abgleich" || n["paare"] is not JsonArray arr) throw new InvalidDataException("Das ist keine Profildatei von „Dateien synchronisieren“ (format „trendo-abgleich“ fehlt).");
        var neu = new List<AbgleichPaar>(); var ab = new List<string>();
        foreach (var x in arr.Take(MaxPaare))
        {
            AbgleichPaar p;
            try { p = BizJson.From<AbgleichPaar>(x); }
            catch (BizDatenException e) { ab.Add(e.Message); continue; }
            var name = (p.Name ?? "").Trim(); if (name.Length is 0 or > 80) { ab.Add("Ein Paar ohne gültigen Namen wurde nicht übernommen."); continue; }
            var probleme = new List<string>();
            foreach (var (seite, pfad) in new[] { ("links", p.Links), ("rechts", p.Rechts) })
                if ((pfad ?? "").Trim().Length > 0 && SicherPfade.OrdnerProblem(pfad, true, out _) is { } g) probleme.Add($"{seite}: {g}");
            foreach (var m in p.Ausschliessen.Concat(p.NurDiese)) if (DateiFilter.MusterProblem(m) is { } mp) probleme.Add(mp);
            if (!Enum.IsDefined(p.Art) || !Enum.IsDefined(p.Ablage)) probleme.Add("unbekannte Art oder Ablage");
            if (p.ErinnernTage is < 0 or > 365) probleme.Add("Erinnerung außerhalb 0–365 Tage");
            if (probleme.Count > 0) { ab.Add($"„{name}“ nicht übernommen: {string.Join("; ", probleme)}"); continue; }
            p.Id = BizJson.NewId("p"); p.Name = name; p.LetzterLauf = "";
            if (p.Ausschliessen.Count > DateiFilter.MaxMuster) p.Ausschliessen = p.Ausschliessen.Take(DateiFilter.MaxMuster).ToList();
            neu.Add(p);
        }
        return (neu, ab);
    }
}

/// <summary>Gemerkter Stand nach dem letzten Lauf (Datei in Trendos Datenordner, je Ordnerpaar).</summary>
public sealed class AbgleichStand
{
    public string Links { get; set; } = "";
    public string Rechts { get; set; } = "";
    public Dictionary<string, AbgleichStandDatei> Dateien { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Ordner { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>T-0825k B12: Einträge, deren Schreibweise links und rechts schon damals verschieden war. null = älterer Stand, dann ist nicht bekannt, wer umbenannt hat.</summary>
    public HashSet<string>? NameAnders { get; set; }
}

public sealed record AbgleichStandDatei(AbgleichDatei? L, AbgleichDatei? R);
