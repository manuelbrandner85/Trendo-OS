using System.Text;

namespace Trendo.Core.Entwickeln.Konsole;

public static partial class Konsolenbuch
{
    static KbBefehl Neu(string id, string eltern, string name, string hilfe, KbTeil[] teile, params KbSchritt[] schritte) => new() { Id = id, Eltern = eltern, Name = name, Hilfe = hilfe, Teile = [.. teile], Schritte = [.. schritte] };
    static KbTeil T(string art, string name, string kurz, string typ, string hilfe, bool pflicht = false, string vorgabe = "", bool mehrfach = false, double? min = null, double? max = null, string[]? werte = null) => new() { Id = "t-" + name, Art = art, Name = name, Kurz = kurz, Typ = typ, Hilfe = hilfe, Pflicht = pflicht, Vorgabe = vorgabe, Mehrfach = mehrfach, Min = min, Max = max, Werte = [.. werte ?? []] };
    static KbSchritt S(string art, string ziel = "", string a = "", string b = "", bool an = false, string wer = "", string wenn = "", string wert = "") => new() { Art = art, Ziel = ziel, A = a, B = b, An = an, WennName = wer, Wenn = wenn, WennWert = wert };

    public static KbBuch Leer() => new() { Befehle = [Neu("b0", "", "", "", [])] };

    /// <summary>Notizen: schreibt, zeigt, sucht und löscht Einträge in einer Textdatei.</summary>
    public static KbBuch Notizen() => MitFaellen(new()
    {
        Name = "notizen", Hilfe = "Merkt sich kurze Notizen in einer Textdatei.", AktivBefehl = "b2", AktivAufruf = "neu \"Milch kaufen\"",
        Befehle =
        [
            Neu("b0", "", "", "", [T("option", "datei", "d", "pfad", "Datei mit den Notizen", vorgabe: "notizen.txt")]),
            Neu("b1", "b0", "neu", "Schreibt eine Notiz dazu", [T("argument", "text", "", "text", "Was du dir merken willst", true), T("schalter", "wichtig", "w", "text", "Setzt ein Ausrufezeichen davor")],
                S("lies", "notizen", "{datei}", an: true), S("haenge", "notizen", "! {text}", wer: "wichtig", wenn: "da"), S("haenge", "notizen", "{text}", wer: "wichtig", wenn: "leer"), S("schreibe", "notizen", "{datei}"), S("rechne", "stand", "anzahl(notizen)"), S("drucke", a: "Gemerkt. Notizen: {stand}")),
            Neu("b2", "b0", "liste", "Zeigt die Notizen", [T("option", "suche", "s", "text", "Nur Notizen mit diesem Text"), T("option", "anzahl", "n", "ganz", "Höchstens so viele", vorgabe: "20", min: 1, max: 1000), T("schalter", "sortiert", "", "text", "Nach dem Alphabet")],
                S("lies", "notizen", "{datei}", an: true), S("filtere", "notizen", "{suche}", wer: "suche", wenn: "da"), S("sortiere", "notizen", wer: "sortiert", wenn: "da"), S("kuerze", "notizen", "anzahl"), S("ende", a: "Keine Notiz gefunden.", b: "3", wer: "notizen", wenn: "leer"), S("jede", "notizen", "{nr}. {zeile}")),
            Neu("b3", "b0", "loeschen", "Löscht eine Notiz", [T("argument", "nummer", "", "ganz", "Nummer aus der Liste", true, min: 1)], S("lies", "notizen", "{datei}", an: true), S("entferne", "notizen", "nummer"), S("schreibe", "notizen", "{datei}"), S("drucke", a: "Notiz {nummer} gelöscht.")),
        ],
    }, ("Merken und zeigen", "neu \"Milch kaufen\" -w\nneu Brot\nliste\nliste -s MILCH", []), ("Löschen", "loeschen 2\nliste", [("notizen.txt", "eins\nzwei\ndrei\n")]), ("Nummer gibt es nicht", "loeschen 9", [("notizen.txt", "eins\n")]), ("Tippfehler", "lste", []));

    /// <summary>Umrechnen: Temperatur, Strecke und Preis mit Steuer.</summary>
    public static KbBuch Umrechnen() => MitFaellen(new()
    {
        Name = "umrechnen", Hilfe = "Rechnet Temperaturen, Strecken und Preise um.", AktivBefehl = "b1", AktivAufruf = "temperatur 21,5",
        Befehle =
        [
            Neu("b0", "", "", "", [T("option", "stellen", "s", "ganz", "Nachkommastellen", vorgabe: "2", min: 0, max: 6)]),
            Neu("b1", "b0", "temperatur", "Rechnet Grad Celsius und Fahrenheit um", [T("argument", "wert", "", "zahl", "Temperatur", true), T("option", "von", "v", "wahl", "Einheit des Werts", vorgabe: "celsius", werte: ["celsius", "fahrenheit"])],
                S("rechne", "f", "rund(wert * 9 / 5 + 32, stellen)", wer: "von", wenn: "gleich", wert: "celsius"), S("drucke", a: "{f} °F", wer: "von", wenn: "gleich", wert: "celsius"), S("rechne", "c", "rund((wert - 32) * 5 / 9, stellen)", wer: "von", wenn: "gleich", wert: "fahrenheit"), S("drucke", a: "{c} °C", wer: "von", wenn: "gleich", wert: "fahrenheit")),
            Neu("b2", "b0", "strecke", "Rechnet Kilometer in Meilen um", [T("argument", "kilometer", "", "zahl", "Strecke in Kilometern", true, min: 0)], S("rechne", "meilen", "rund(kilometer / 1.609344, stellen)"), S("drucke", a: "{meilen} Meilen")),
            Neu("b3", "b0", "preis", "Rechnet mit der Mehrwertsteuer", [], []),
            Neu("b4", "b3", "brutto", "Schlägt die Steuer auf", [T("argument", "netto", "", "zahl", "Preis ohne Steuer", true, min: 0), T("option", "satz", "p", "zahl", "Steuersatz in Prozent", vorgabe: "19", min: 0, max: 100)], S("rechne", "brutto", "rund(netto * (100 + satz) / 100, stellen)"), S("drucke", a: "{brutto}")),
            Neu("b5", "b3", "netto", "Rechnet die Steuer heraus", [T("argument", "brutto", "", "zahl", "Preis mit Steuer", true, min: 0), T("option", "satz", "p", "zahl", "Steuersatz in Prozent", vorgabe: "19", min: 0, max: 100)], S("rechne", "netto", "rund(brutto / (100 + satz) * 100, stellen)"), S("drucke", a: "{netto}")),
        ],
    }, ("Celsius", "temperatur 21,5\ntemperatur -40", []), ("Fahrenheit", "temperatur 100 --von=fahrenheit -s 1", []), ("Steuer", "preis brutto 100\npreis netto 119\npreis brutto 10 -p 7", []), ("Falsche Einheit", "temperatur 3 -v kelvin", []), ("Keine Zahl", "strecke viel", []));

    /// <summary>Textwerkzeug: zählt, ersetzt und sortiert in Textdateien.</summary>
    public static KbBuch Textwerkzeug() => MitFaellen(new()
    {
        Name = "textwerkzeug", Hilfe = "Zählt, ersetzt und sortiert in Textdateien.", AktivBefehl = "b1", AktivAufruf = "--help",
        Befehle =
        [
            Neu("b0", "", "", "", [T("zaehler", "mehr", "v", "text", "Mehr Hinweise im Fehlerkanal")]),
            Neu("b1", "b0", "zaehlen", "Zählt Zeilen, Wörter und Zeichen", [T("argument", "datei", "", "datei", "Textdatei", true)], S("melde", a: "Lese {datei}", wer: "mehr", wenn: "groesser", wert: "0"), S("lies", "text", "{datei}"), S("worte", "woerter", "text"), S("rechne", "z", "anzahl(text)"), S("rechne", "w", "anzahl(woerter)"), S("rechne", "n", "laenge(text)"), S("drucke", a: "Zeilen: {z}\nWörter: {w}\nZeichen: {n}")),
            Neu("b2", "b0", "ersetzen", "Ersetzt Text und speichert die Datei", [T("argument", "datei", "", "datei", "Textdatei", true), T("argument", "suchen", "", "text", "Alter Text", true), T("argument", "neu", "", "text", "Neuer Text", true), T("schalter", "zeigen", "z", "text", "Nur zeigen, nichts speichern")], S("lies", "text", "{datei}"), S("ersetze", "text", "{suchen}", "{neu}"), S("jede", "text", "{zeile}", wer: "zeigen", wenn: "da"), S("schreibe", "text", "{datei}", wer: "zeigen", wenn: "leer"), S("melde", a: "Gespeichert: {datei}", wer: "zeigen", wenn: "leer")),
            Neu("b3", "b0", "sortieren", "Zeigt die Zeilen sortiert", [T("argument", "datei", "", "datei", "Textdatei", true), T("schalter", "rueckwaerts", "r", "text", "Von Z nach A"), T("option", "ohne", "o", "text", "Zeilen mit diesem Text weglassen")], S("lies", "text", "{datei}"), S("filtere", "text", "{ohne}", an: true, wer: "ohne", wenn: "da"), S("sortiere", "text", wer: "rueckwaerts", wenn: "leer"), S("sortiere", "text", an: true, wer: "rueckwaerts", wenn: "da"), S("jede", "text", "{zeile}")),
        ],
    }, ("Zählen", "zaehlen liste.txt -v", [("liste.txt", "Äpfel und Birnen\n\nGrüße 🍐\n")]), ("Ersetzen", "ersetzen liste.txt Birnen Zitronen\nsortieren liste.txt", [("liste.txt", "Birnen\nÄpfel\nananas\nZimt\n")]), ("Datei fehlt", "zaehlen weg.txt", []));

    /// <summary>Legt Testfälle an und trägt das Ergebnis der Sofort-Probe als Erwartung ein.</summary>
    static KbBuch MitFaellen(KbBuch b, params (string Name, string Aufrufe, (string Name, string Inhalt)[] Dateien)[] faelle)
    {
        var i = 0; foreach (var (n, a, d) in faelle) { var f = new KbFall { Id = "f" + ++i, Name = n, Aufrufe = a, Dateien = [.. d.Select(x => new KbDatei { Name = x.Name, Inhalt = x.Inhalt })] }; Erwarten(b, f); b.Faelle.Add(f); } return b;
    }
    public static void Erwarten(KbBuch b, KbFall f)
    {
        var o = Directory.CreateTempSubdirectory("trendo-konsole-"); try { var v = new Vorrat(); var p = FallLauf(b, f, o.FullName, (w, x) => Task.FromResult(Sofort(b, w, x, v))).GetAwaiter().GetResult(); if (p.ZuViel) throw new InvalidOperationException("Der Aufruf bewegt zu viel Text für einen Testfall."); if (p.Draussen) throw new InvalidOperationException("Der Aufruf will Dateien außerhalb des Übungsordners. Das geht nicht als Testfall."); (f.Exit, f.Ausgabe, f.Fehler) = (p.Exit, p.Ausgabe, p.Fehler); } finally { o.Delete(true); }
    }
}

/// <summary>T-0825a: baut das Programm in einem eigenen Arbeitsordner und startet es dort. Keine fremden Pakete, kein Netz, keine Shell.</summary>
public static class KonsolenBau
{
    static readonly Dictionary<string, string?> Netz = new() { ["DOTNET_CLI_UI_LANGUAGE"] = "de", ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1", ["MSBUILDDISABLENODEREUSE"] = "1" };

    /// <summary>Fehlt das Werkzeug, steht hier der eine nächste Schritt. Null heißt vorhanden.</summary>
    public static string? Fehlt(string sprache) => sprache switch
    {
        "csharp" => DevBuild.HasDotNetSdk() ? null : "Zum Bauen fehlt das .NET SDK. Installiere es kostenlos von dotnet.microsoft.com/download und starte Trendo neu. Die Sofort-Probe geht ohne.",
        "python" => DevBuild.Missing("python") is null ? null : "Zum Starten fehlt Python. Installiere es kostenlos von python.org und starte Trendo neu. Die Sofort-Probe geht ohne.",
        _ => DevBuild.Missing("cargo") is null ? null : "Zum Bauen fehlt Rust. Installiere es kostenlos von rustup.rs und starte Trendo neu. Die Sofort-Probe geht ohne.",
    };

    public sealed record Fertig(string Exe, string[] Vor, string Ordner);

    /// <summary>Schreibt das Projekt in <paramref name="ordner"/> und baut es. Fehler tragen die Meldung des Werkzeugs.</summary>
    public static async Task<Fertig> Bauen(KbBuch b, string sprache, string ordner, CancellationToken ct, bool paket = false)
    {
        if (Fehlt(sprache) is { } f) throw new InvalidOperationException(f); var dateien = KonsolenCode.Projekt(b, sprache); EwDateien.Ordner(ordner, dateien);
        if (sprache == "python")
        {
            var py = Cli.Find("python") ?? Cli.Find("python3")!; var r = await EwProzess.Lauf(py, ["-I", "-B", "-c", "import ast,sys\nfor f in sys.argv[1:]: ast.parse(open(f,encoding='utf-8').read(), f)", Path.Combine(ordner, "__main__.py"), Path.Combine(ordner, "werkzeug.py")], ordner, TimeSpan.FromMinutes(1), ct).ConfigureAwait(false);
            return r.Ok ? new(py, ["-I", "-B", "-X", "utf8", ordner], ordner) : throw new InvalidOperationException("Python meldet einen Fehler:\n" + Kurz(r.Alles));
        }
        if (sprache == "rust")
        {
            var r = await EwProzess.Lauf(Cli.Find("cargo")!, paket ? ["build", "--release", "--offline", "--quiet"] : ["build", "--offline", "--quiet"], ordner, TimeSpan.FromMinutes(10), ct, new Dictionary<string, string?> { ["CARGO_TERM_COLOR"] = "never", ["CARGO_TARGET_DIR"] = Path.Combine(ordner, "target"), ["RUSTFLAGS"] = null }).ConfigureAwait(false);
            return r.Ok ? new(Path.Combine(ordner, "target", paket ? "release" : "debug", b.Name + (OperatingSystem.IsWindows() ? ".exe" : "")), [], ordner) : throw new InvalidOperationException((r.ZeitUm ? "Rust hat zu lange gebraucht." : "Rust meldet einen Fehler:") + "\n" + Kurz(r.Alles));
        }
        var aus = Path.Combine(ordner, "ausgabe"); string[] a = paket ? ["publish", b.Name + ".csproj", "-c", "Release", "-r", DevBuild.Rid(), "--self-contained", "true", "-p:PublishSingleFile=true", "-p:EnableCompressionInSingleFile=true", "-p:DebugType=none"] : ["build", b.Name + ".csproj", "-c", "Release"];
        var n = await EwProzess.Lauf(Cli.Find("dotnet")!, [.. a, "-o", aus, "--nologo", "-v", "q", "-nodeReuse:false", "-p:UseSharedCompilation=false"], ordner, TimeSpan.FromMinutes(10), ct, Netz).ConfigureAwait(false);
        return n.Ok ? new(Path.Combine(aus, b.Name + (OperatingSystem.IsWindows() ? ".exe" : "")), [], ordner) : throw new InvalidOperationException((n.ZeitUm ? ".NET hat zu lange gebraucht." : ".NET meldet einen Fehler:") + "\n" + Kurz(n.Alles));
    }
    static string Kurz(string t) => t.Length > 1500 ? t[..1500] + " …" : t;

    /// <param name="grenze">Das gestartete Programm sieht nur Dateien in <paramref name="ordner"/>. Das setzt seine eigene Laufzeit bei jedem Dateizugriff durch, auch gegen Verknüpfungen.</param>
    public static async Task<Konsolenbuch.Probe> Starten(Fertig f, string[] args, string ordner, TimeSpan zeit, CancellationToken ct, string sprache = "", KbBuch? b = null, bool grenze = false)
    {
        // Umgebungsvariablen des Programms (zum Beispiel ein Zugangsschlüssel) sind im Probelauf leer
        var u = (b?.Befehle ?? []).SelectMany(x => x.Teile).Where(t => t.Umgebung.Length > 0).Select(t => t.Umgebung).Distinct().ToDictionary(n => n, _ => (string?)null); u[Laufzeit.Grenze.Name] = grenze ? Path.GetFullPath(ordner) : null; var r = await EwProzess.Lauf(f.Exe, [.. f.Vor, .. args], ordner, zeit, ct, u).ConfigureAwait(false); return new(r.Exit, r.Aus, r.Fehler, Konsolenbuch.Sprachen.FirstOrDefault(s => s.Id == sprache).Name ?? "Gebautes Programm", r.ZeitUm);
    }
}
