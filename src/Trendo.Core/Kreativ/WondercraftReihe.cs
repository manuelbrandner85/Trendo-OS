using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace Trendo.Core.Kreativ;

/// <summary>T-0834 (Entscheidung 19.12.2026): Studio „KI-Podcast (Wondercraft)“. Die Podcasts macht ausschließlich die kostenlose Seite von Wondercraft,
/// die Person bedient sie selbst (Trendo füllt, klickt und liest dort nichts). Trendo plant die Reihe, schreibt je Folge den Text zum Einfügen,
/// führt eine Checkliste und übernimmt fertige MP3-Dateien aus dem Download-Ordner – nur nach Zustimmung und nur Dateien, die nach dem Start der Folge
/// entstanden sind. Die Zuordnung bestätigt die Person.</summary>
public static class WondercraftReihe
{
    /// <summary>Die einzige Seite, die das Studio öffnet (kostenloser Podcast-Generator).</summary>
    public const string Url = "https://www.wondercraft.ai/tools/ai-podcast-generator";
    public const string Herkunft = "erzeugt mit Wondercraft";
    public const int MaxFolgen = 30, MaxLaenge = 30, MaxTitel = 120, MaxThema = 300, MaxText = 1500;
    /// <summary>Nutzungsbedingungen von Wondercraft (im Fuß ihrer Seiten verlinkt). Trendo verweist nur darauf und gibt sie nicht wieder.</summary>
    public const string BedingungenUrl = "https://support.wondercraft.ai/articles/3391606129-terms-of-service";
    /// <summary>Was unser Test auf der Gratisseite ergab (19.12.2026, Wunsch „etwa 5 Minuten lang“ → 1:24). Nur Erfahrungswert, keine Zusage von Wondercraft.</summary>
    public const string LaengeEhrlich = "Die Gratisseite macht nach unserem Test etwa 1 bis 1,5 Minuten pro Folge (Test mit „etwa 5 Minuten lang“ ergab 1:24). Längere Folgen gibt Wondercraft dort nicht her.";
    public const string KontoHinweis = "Zum Herunterladen verlangt Wondercraft ein kostenloses Konto. Das legst du selbst auf der Seite an – Trendo sieht und speichert keine Anmeldedaten.";
    public const string BedingungenHinweis = "Für eine Veröffentlichung gelten die Bedingungen von Wondercraft. Lies sie auf wondercraft.ai nach, bevor du eine Folge veröffentlichst.";

    /// <summary>Schritte je Folge (die Person hakt sie ab). Die Knöpfe heißen auf der Seite englisch, darum stehen ihre Namen in Anführungszeichen.</summary>
    public static readonly string[] Checkliste =
    [
        "Text kopieren (Knopf „Text kopieren“)",
        "Auf der Wondercraft-Seite in das Eingabefeld einfügen",
        "Sprache „German“ wählen",
        "„Generate“ klicken und warten, bis die Folge fertig ist",
        "Anhören und prüfen",
        "„Download“ klicken (kostenloses Konto nötig)",
        "In Trendo übernehmen bestätigen",
    ];

    // ───────────── Eingebauter Browser: was im Fenster bleiben darf ─────────────

    static bool Host(Uri u, string d) => u.Host.Equals(d, StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase);

    /// <summary>Seiten, die im Trendo-Fenster bleiben: Wondercraft selbst und die üblichen Anmeldeseiten (Google, Apple, Microsoft).
    /// Alles andere öffnet der normale Browser.</summary>
    public static bool Innen(Uri u) => u.Scheme == "https" && (Host(u, "wondercraft.ai") || u.Host is "accounts.google.com" or "appleid.apple.com"
        or "login.microsoftonline.com" or "login.live.com");

    /// <summary>Darf ein Seitenaufruf im eingebauten Browser weiterlaufen (Hauptseite und neue Fenster)? Nur Innen-Seiten (https), „about:blank“ und
    /// Speicheradressen („blob:“), deren Ursprung selbst eine Innen-Seite ist. Abgelehnt: „data:“, jedes andere „about:“, „blob:“ fremder Herkunft und
    /// Tondateien auf fremden Rechnern – sonst ließen sich Erlaubnisliste und Kinderprofil-Sperre umgehen (Sicherheitsprüfung T-0834). Eine Folge von
    /// einem fremden Speicherort lädt die Person im normalen Browser herunter; Trendo findet sie im Download-Ordner.</summary>
    public static bool Erlaubt(Uri u)
    {
        if (u.Scheme == "about") return u.AbsoluteUri.Equals("about:blank", StringComparison.OrdinalIgnoreCase);
        if (u.Scheme == "blob") return BlobUrsprung(u) is { } o && Innen(o);
        return Innen(u);
    }

    /// <summary>Ursprung einer Speicheradresse: „blob:https://www.wondercraft.ai/1234“ → https://www.wondercraft.ai/1234; sonst null (z. B. „blob:null/…“).</summary>
    static Uri? BlobUrsprung(Uri u)
    {
        var s = u.OriginalString;
        if (!s.StartsWith("blob:", StringComparison.OrdinalIgnoreCase)) return null;
        return Uri.TryCreate(s[5..], UriKind.Absolute, out var o) && o.Scheme == "https" ? o : null;
    }

    /// <summary>Prüft den MP3-Pfad einer Folge, bevor Trendo ihn anfasst (auch nur „gibt es die Datei?“). Der Pfad steht im Dokument und ist damit nicht
    /// vertrauenswürdig. Erlaubt ist nur eine .mp3 innerhalb des Podcast-Ordners von Trendo (<paramref name="wurzel"/>), als lokaler Pfad mit Laufwerk
    /// (<see cref="SichererPfad.Grund"/>: kein Netz- oder Gerätepfad, kein „..“, kein Datenstrom), ohne Verknüpfung (Symlink, Junction) auf dem Weg ab
    /// der Wurzel. Liefert den Grund der Ablehnung oder null und dann den vollständigen Pfad. Die Datei muss nicht existieren.</summary>
    public static string? DateiGrund(string? datei, string wurzel, out string voll)
    {
        voll = "";
        if (Trendo.Core.Business.SichererPfad.Grund(datei, null, out var v) is { } grund) return grund;
        var name = Path.GetFileName(v);
        if (!Path.GetExtension(v).Equals(".mp3", StringComparison.OrdinalIgnoreCase)) return $"„{name}“ ist keine MP3 – Trendo spielt, prüft und übernimmt hier nur MP3-Dateien.";
        string w;
        try { w = Path.TrimEndingDirectorySeparator(Path.GetFullPath(wurzel)); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return "Der Podcast-Ordner ist ungültig."; }
        if (!v.StartsWith(w + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return $"„{name}“ liegt nicht im Podcast-Ordner von Trendo.";
        try
        {
            for (var p = v; p.Length > w.Length; p = Path.GetDirectoryName(p) ?? "")
            {
                FileSystemInfo fi = p == v ? new FileInfo(p) : new DirectoryInfo(p);
                if (fi.LinkTarget is not null) return $"„{Path.GetFileName(p)}“ ist eine Verknüpfung auf einen anderen Ort – die öffnet Trendo hier nicht.";
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return $"„{name}“ lässt sich nicht prüfen ({e.Message})."; }
        voll = v; return null;
    }

    // ───────────── Reihe ─────────────

    public sealed record Folge(int Nr, string Thema, int Minuten, DateTime? Gestartet, string Datei, IReadOnlyList<bool> Erledigt);

    public static JsonObject NeueReihe(string titel, int folgen, int minuten)
    {
        var r = new JsonObject { ["titel"] = titel, ["minuten"] = Math.Clamp(minuten, 1, MaxLaenge), ["folgen"] = new JsonArray(), ["gesehen"] = new JsonArray(), ["beobachten"] = false };
        Anzahl(r, folgen);
        return r;
    }

    static int Zahl(JsonNode? n, int fallback)
    {
        if (n is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.Number && double.TryParse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return (int)Math.Round(d);
        if (n is JsonValue s && s.GetValueKind() == System.Text.Json.JsonValueKind.String && int.TryParse(s.GetValue<string>(), out var i)) return i;
        return fallback;
    }

    static string Str(JsonNode? n) => n is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.String ? v.GetValue<string>() : "";

    public static string Titel(JsonObject r) => Str(r["titel"]).Trim();
    public static int Minuten(JsonObject r) => Math.Clamp(Zahl(r["minuten"], 5), 1, MaxLaenge);
    public static bool Beobachten(JsonObject r) => r["beobachten"] is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.True;

    static JsonArray Liste(JsonObject r)
    {
        if (r["folgen"] is JsonArray a) return a;
        var n = new JsonArray(); r["folgen"] = n; return n;
    }

    /// <summary>Folgen der Reihe, Nummern immer 1 … n in Listenreihenfolge.</summary>
    public static List<Folge> Folgen(JsonObject r)
    {
        var l = new List<Folge>(); var a = Liste(r); var standard = Minuten(r);
        for (var i = 0; i < a.Count; i++)
        {
            var f = a[i] as JsonObject ?? [];
            DateTime? start = DateTime.TryParse(Str(f["gestartet"]), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t) ? t : null;
            var erledigt = Enumerable.Range(0, Checkliste.Length).Select(k => (f["erledigt"] as JsonArray)?.ElementAtOrDefault(k) is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.True).ToList();
            l.Add(new(i + 1, Str(f["thema"]).Trim(), Math.Clamp(Zahl(f["minuten"], standard), 1, MaxLaenge), start, Str(f["datei"]), erledigt));
        }
        return l;
    }

    /// <summary>Anzahl der Folgen setzen (1 … 30). Vorhandene Themen bleiben, überzählige Folgen ohne übernommene Datei fallen weg;
    /// eine Folge mit übernommener MP3 wird nie still entfernt.</summary>
    public static void Anzahl(JsonObject r, int n)
    {
        if (n < 1 || n > MaxFolgen) throw new ArgumentOutOfRangeException(nameof(n), $"Eine Reihe hat 1 bis {MaxFolgen} Folgen.");
        var a = Liste(r);
        for (var i = a.Count - 1; i >= n; i--)
        {
            if (Str(a[i]?["datei"]).Length > 0) throw new InvalidOperationException($"Folge {i + 1} hat schon eine MP3. Entferne sie dort zuerst, dann geht weniger Folgen.");
        }
        while (a.Count > n) a.RemoveAt(a.Count - 1);
        while (a.Count < n) a.Add(new JsonObject { ["thema"] = "", ["minuten"] = Minuten(r) });
    }

    static JsonObject Eintrag(JsonObject r, int nr) =>
        nr >= 1 && nr <= Liste(r).Count && Liste(r)[nr - 1] is JsonObject f ? f : throw new ArgumentOutOfRangeException(nameof(nr), $"Folge {nr} gibt es nicht.");

    public static void Thema(JsonObject r, int nr, string thema)
    {
        thema = (thema ?? "").Trim();
        if (thema.Length > MaxThema) throw new ArgumentException($"Das Thema ist zu lang (höchstens {MaxThema} Zeichen).");
        Eintrag(r, nr)["thema"] = thema;
    }

    public static void FolgeMinuten(JsonObject r, int nr, int minuten) => Eintrag(r, nr)["minuten"] = Math.Clamp(minuten, 1, MaxLaenge);

    public static void Abhaken(JsonObject r, int nr, int schritt, bool ja)
    {
        if (schritt < 0 || schritt >= Checkliste.Length) throw new ArgumentOutOfRangeException(nameof(schritt));
        var f = Eintrag(r, nr);
        var a = f["erledigt"] as JsonArray ?? new JsonArray();
        while (a.Count < Checkliste.Length) a.Add(false);
        a[schritt] = ja; f["erledigt"] = a;
    }

    /// <summary>Folge starten: ab jetzt zählen neue MP3-Dateien im Download-Ordner für diese Folge.</summary>
    public static void Starten(JsonObject r, int nr, DateTime jetzt)
    {
        var f = Eintrag(r, nr);
        if (Str(f["thema"]).Trim().Length == 0) throw new InvalidOperationException($"Gib Folge {nr} zuerst ein Thema.");
        f["gestartet"] = jetzt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        r["aktiv"] = nr;
    }

    public static int Aktiv(JsonObject r) => Zahl(r["aktiv"], 0) is var n && n >= 1 && n <= Liste(r).Count ? n : 0;

    /// <summary>Ehrlicher Hinweis zur Wunschlänge: über 1,5 Minuten liefert die Gratisseite nach unserem Test nicht.</summary>
    public static string? LaengeHinweis(int minuten) => minuten > 1 ? LaengeEhrlich : null;

    /// <summary>Fertiger deutscher Text zum Einfügen auf der Wondercraft-Seite (höchstens 1500 Zeichen): Auftrag, Regieanweisung für lebendige Stimmen
    /// und die Aussprache der Begriffe aus der Begriffsliste, die in dieser Folge vorkommen. Eine Höchstlänge nennt Wondercraft nicht (offen, siehe Katalog).</summary>
    public static string Text(JsonObject r, int nr)
    {
        Eintrag(r, nr); var alle = Folgen(r); var f = alle[nr - 1];
        if (f.Thema.Length == 0) throw new InvalidOperationException($"Gib Folge {nr} zuerst ein Thema.");
        var titel = Titel(r); var n = alle.Count;
        var sb = new StringBuilder();
        sb.Append(n > 1 ? $"Deutschsprachiger Podcast, Folge {nr} von {n}" : "Deutschsprachiger Podcast");
        if (titel.Length > 0) sb.Append($" der Reihe „{titel}“");
        sb.Append($". Thema: {f.Thema}. ");
        sb.Append($"Sprache: Deutsch. Länge: etwa {f.Minuten} {(f.Minuten == 1 ? "Minute" : "Minuten")}. ");
        sb.Append("Zwei Stimmen im lockeren Gespräch, leicht verständlich, mit einem konkreten Beispiel. ");
        if (n > 1 && nr == 1) sb.Append("Stellt die Reihe am Anfang in einem Satz vor. ");
        if (nr > 1 && alle[nr - 2].Thema.Length > 0) sb.Append($"Knüpft kurz an die vorige Folge „{alle[nr - 2].Thema}“ an. ");
        if (nr < n && alle[nr].Thema.Length > 0) sb.Append($"Endet mit einem Satz Ausblick auf die nächste Folge „{alle[nr].Thema}“. ");
        else if (n > 1 && nr == n) sb.Append("Endet mit einer kurzen Zusammenfassung der ganzen Reihe. ");
        var regie = WondercraftKlang.Regie; var aussprache = WondercraftKlang.Aussprache(r, f.Thema);
        var t = (sb.ToString().TrimEnd() + "\n\n" + regie + (aussprache.Length > 0 ? "\n" + aussprache : "")).Trim();
        if (t.Length <= MaxText) return t;
        // zu lang (sehr lange Themen): Bezüge auf andere Folgen weglassen, das eigene Thema und die Regie bleiben vollständig, die Aussprache wird gekürzt
        var kurz = $"Deutschsprachiger Podcast{(titel.Length > 0 ? $" der Reihe „{titel}“" : "")}, Folge {nr}. Thema: {f.Thema}. Sprache: Deutsch. Länge: etwa {f.Minuten} Minuten. Zwei Stimmen im Gespräch, leicht verständlich.\n\n" + regie;
        for (var max = 8; max >= 1; max--)
        {
            var a = WondercraftKlang.Aussprache(r, f.Thema, max);
            if (a.Length > 0 && kurz.Length + 1 + a.Length <= MaxText) return kurz + "\n" + a;
        }
        return kurz.Length <= MaxText ? kurz : kurz[..MaxText];
    }

    // ───────────── Download-Ordner ─────────────

    static string Schluessel(FileInfo f) => f.Name.ToLowerInvariant() + "|" + f.Length;

    /// <summary>Neue MP3-Dateien im Download-Ordner, die nach <paramref name="seit"/> entstanden und noch nicht übernommen oder abgelehnt sind
    /// (neueste zuerst). Halb geladene Dateien (.crdownload, .part, Größe 0) zählen nicht.</summary>
    public static List<string> Kandidaten(string downloads, DateTime seit, JsonObject r)
    {
        if (!Directory.Exists(downloads)) return [];
        var gesehen = (r["gesehen"] as JsonArray ?? []).Select(Str).ToHashSet();
        var seitUtc = seit.ToUniversalTime();
        return [.. new DirectoryInfo(downloads).EnumerateFiles("*.mp3")
            .Where(f => f.Extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase) && f.Length > 0 && f.CreationTimeUtc >= seitUtc.AddSeconds(-2) && f.LastWriteTimeUtc >= seitUtc.AddSeconds(-2) && !gesehen.Contains(Schluessel(f)))
            .OrderByDescending(f => f.LastWriteTimeUtc).Select(f => f.FullName)];
    }

    /// <summary>Frühester Start einer Folge ohne Datei – nur danach entstandene MP3 kommen in Frage. Null: keine Folge läuft.</summary>
    public static DateTime? OffenSeit(JsonObject r) => Folgen(r).Where(f => f.Gestartet is not null && f.Datei.Length == 0).Select(f => f.Gestartet).Min();

    /// <summary>Die Person sagt „Nein“ zu einem Fund: er wird nicht wieder angeboten.</summary>
    public static void Ignorieren(JsonObject r, string datei)
    {
        var a = r["gesehen"] as JsonArray ?? new JsonArray();
        var k = Schluessel(new FileInfo(datei));
        if (!a.Any(x => Str(x) == k)) a.Add(k);
        r["gesehen"] = a;
    }

    /// <summary>Dateiname im Podcast-Ordner: „Folge 02 – Thema.mp3“, bei Gleichnamigen -2, -3 …</summary>
    public static string ZielDatei(string ordner, int nr, string thema)
    {
        var sicher = new string((thema.Length > 60 ? thema[..60] : thema).Select(c => Path.GetInvalidFileNameChars().Contains(c) || c < 32 ? ' ' : c).ToArray()).Trim().TrimEnd('.');
        var basis = $"Folge {nr:00}" + (sicher.Length > 0 ? " – " + sicher : "");
        var ziel = Path.Combine(ordner, basis + ".mp3");
        for (var i = 2; File.Exists(ziel); i++) ziel = Path.Combine(ordner, $"{basis}-{i}.mp3");
        return ziel;
    }

    /// <summary>Übernahme nach dem Ja der Person: Datei kopieren (das Original im Download-Ordner bleibt), der Folge zuordnen, als gesehen merken.
    /// Liefert den neuen Pfad. Eine Folge mit Datei bekommt keine zweite – erst die alte entfernen.</summary>
    public static string Uebernehmen(JsonObject r, int nr, string quelle, string ordner)
    {
        var f = Eintrag(r, nr);
        // alter Pfad stammt aus dem Dokument: erst prüfen, dann nachsehen (ein Netzpfad würde schon beim Nachsehen eine Verbindung aufbauen)
        if (Str(f["datei"]) is { Length: > 0 } alt && (DateiGrund(alt, Path.GetDirectoryName(Path.GetFullPath(ordner)) ?? ordner, out var altVoll) is not null || File.Exists(altVoll))) throw new InvalidOperationException($"Folge {nr} hat schon eine MP3. Entferne sie dort zuerst.");
        if (!File.Exists(quelle)) throw new FileNotFoundException("Die Datei im Download-Ordner ist nicht mehr da.", quelle);
        if (!Path.GetExtension(quelle).Equals(".mp3", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Übernommen werden nur MP3-Dateien.");
        Directory.CreateDirectory(ordner);
        var ziel = ZielDatei(ordner, nr, Str(f["thema"]));
        File.Copy(quelle, ziel);
        f["datei"] = ziel; f["herkunft"] = Herkunft; f["original"] = Path.GetFileName(quelle); f.Remove("pruefung");
        Ignorieren(r, quelle);
        if (Aktiv(r) == nr) r.Remove("aktiv");
        return ziel;
    }

    /// <summary>Datei von der Folge lösen (die Datei selbst bleibt im Ordner).</summary>
    public static void Loesen(JsonObject r, int nr) { var f = Eintrag(r, nr); f["datei"] = ""; f.Remove("herkunft"); f.Remove("original"); f.Remove("pruefung"); }

    /// <summary>Ergebnis der Aussprache- und Klangprüfung an der Folge (siehe <see cref="WondercraftKlang"/>).</summary>
    public static void PruefungSetzen(JsonObject r, int nr, JsonObject ergebnis) => Eintrag(r, nr)["pruefung"] = ergebnis;
    public static JsonObject? Pruefung(JsonObject r, int nr) => Eintrag(r, nr)["pruefung"] as JsonObject;

    /// <summary>Beschreibung für das Studio „Podcast aufnehmen“ – mit Herkunftsvermerk und Hinweis auf die Bedingungen.</summary>
    public static string Beschreibung(JsonObject r, int nr)
    {
        var f = Folgen(r)[nr - 1]; var titel = Titel(r);
        return $"{(titel.Length > 0 ? titel + ", " : "")}Folge {nr}: {f.Thema}.\n\nHerkunft: {Herkunft} (wondercraft.ai), übernommen in Trendo. {BedingungenHinweis}";
    }
}
