using System.Text.RegularExpressions;
using Trendo.Core.Entwickeln.Geraete;

namespace Trendo.Core.Entwickeln.Browser;

/// <summary>T-0825b: Rechte-Ampel und grobe Prüfung von eigenem Code. Die Prüfung sucht bekannte Muster; sie ersetzt keinen Blick in den Code.</summary>
public static class ErwPruefung
{
    public const string Alle = "alle Seiten";
    /// <summary>Ampel: 0 grün, 1 gelb, 2 rot.</summary>
    public sealed record Recht(string Id, int Ampel, string Darf, string Warum);
    public static readonly string[] Ampel = ["grün", "gelb", "rot"];

    static readonly Dictionary<string, (int Ampel, string Darf)> Bekannt = new(StringComparer.OrdinalIgnoreCase)
    {
        ["activeTab"] = (0, "Sieht eine Seite erst, wenn du das Symbol, das Menü oder das Kürzel benutzt."), ["storage"] = (0, "Speichert Einstellungen in diesem Browser."), ["contextMenus"] = (0, "Fügt Einträge im Rechtsklick-Menü hinzu."), ["sidePanel"] = (0, "Zeigt eine Seitenleiste."),
        ["scripting"] = (0, "Führt das mitgelieferte Skript auf erlaubten Seiten aus."), ["alarms"] = (0, "Wird zu festen Zeiten aktiv."), ["notifications"] = (1, "Zeigt Meldungen auf dem Bildschirm."), ["downloads"] = (1, "Lädt Dateien herunter und sieht die Liste der Downloads."),
        ["tabs"] = (1, "Sieht Adresse und Titel aller offenen Seiten."), ["bookmarks"] = (1, "Liest und ändert alle Lesezeichen."), ["clipboardRead"] = (2, "Liest die Zwischenablage. Dort liegen oft Passwörter."), ["history"] = (2, "Liest den ganzen Verlauf."), ["cookies"] = (2, "Liest Anmeldungen auf den erlaubten Seiten."),
        ["webRequest"] = (2, "Sieht, welche Adressen der Browser abruft."), ["debugger"] = (2, "Kann jede Seite vollständig steuern."), ["nativeMessaging"] = (2, "Spricht mit Programmen auf dem PC."), ["<all_urls>"] = (2, "Liest und ändert alles auf jeder Seite, auch bei Bank und E-Mail."),
        [Alle] = (2, "Liest und ändert alles auf jeder Seite, auch bei Bank und E-Mail."),
    };
    /// <summary>Was ein Recht bedeutet. Ein Seitenname wie beispiel.de ist gelb, Unbekanntes auch.</summary>
    public static (int Ampel, string Darf) Erklaer(string recht) => Bekannt.TryGetValue(recht.Trim(), out var r) ? r : recht.Contains("://*/", StringComparison.Ordinal) ? Bekannt[Alle] : GanzeEndung(recht.Trim()) ? (2, $"Liest und ändert alles auf jeder Seite, die auf {recht.Trim()[1..]} endet, auch bei Bank und E-Mail.") : recht.Contains('.') ? (1, $"Liest und ändert alles auf {recht.Trim()}.") : (1, "Dieses Recht kennt Trendo nicht. Lies in der Anleitung des Browsers nach.");

    static readonly HashSet<string> Zweite = [.. "ac co com edu ed go gob gouv gov govt gv id info biz ltd me mil ne net nhs nom or org plc police sch school web k12 asso firm gen ind nic res adv eng art blog tm press name pro coop museum aero".Split(' ')];
    static readonly HashSet<string> Baukasten = [.. "github.io gitlab.io pages.dev workers.dev netlify.app vercel.app web.app firebaseapp.com blogspot.com herokuapp.com azurewebsites.net cloudfront.net amazonaws.com wordpress.com jimdofree.com wixsite.com".Split(' ')];
    /// <summary>T-0825k: „*.com“, „*.co.uk“ oder „*.github.io“ treffen unzählige fremde Seiten. So etwas trägt nur die Person ein.</summary>
    public static bool GanzeEndung(string seite) { if (!seite.StartsWith("*.", StringComparison.Ordinal)) return false; var t = seite[2..].ToLowerInvariant(); var l = t.Split('.'); return l.Length == 1 || Baukasten.Contains(t) || l.Length == 2 && (l[1].Length == 2 || l[1].StartsWith("xn--", StringComparison.Ordinal)) && Zweite.Contains(l[0]); }

    public static List<Recht> Rechte(ErwPlan p)
    {
        var r = new List<Recht>(); void R(string id, string warum) { var (a, d) = Erklaer(id); r.Add(new(id, a, d, warum)); }
        if (p.Inhalt() && p.Wo == "alle") R(Alle, "Du hast „auf allen Seiten“ gewählt. Besser: nur auf bestimmten Seiten oder nach einem Klick.");
        if (p.Inhalt() && p.Wo == "liste") foreach (var s in p.Seiten) R(s, GanzeEndung(s) ? "Das sind fast alle Seiten einer ganzen Endung. Trag besser die einzelnen Seiten ein." : "Dort arbeiten die Bausteine von selbst.");
        foreach (var id in ErwExport.Rechte(p)) R(id, id switch
        {
            "storage" => p.Merken || p.Notiz ? "Für deine Notizen, gemerkten Seiten und Einstellungen." : "Damit sich Bausteine abschalten lassen.", "activeTab" => p.Inhalt() && p.Wo == "klick" ? "Damit die Bausteine nach deinem Klick wirken." : "Damit Notiz und Merkliste wissen, welche Seite offen ist.",
            "scripting" => "Startet die Bausteine nach deinem Klick.", "contextMenus" => "Für das Rechtsklick-Menü.", _ => "Für die Seitenleiste.",
        });
        return r;
    }

    /// <summary>Rot sperrt Test und Export, Gelb ist ein Hinweis. Claude darf keins von beiden einbauen.</summary>
    public sealed record Fund(bool Rot, bool Css, int Zeile, string Text);
    static readonly (bool Rot, Regex Muster, string Text)[] JsMuster =
    [
        (true, M(@"\beval\b|\bFunction\s*\(|\bimportScripts\b|\bimport\s*\(|set(Timeout|Interval)\s*\(\s*['""`]"), "Code aus Text ausführen ist in Erweiterungen verboten."),
        (true, M(@"password|passwort|credential|autocomplete|creditcard|cc-number"), "Der Code greift nach Zugangsdaten."),
        (true, M(@"\bcookie|\b(local|session)Storage\b|indexedDB|(chrome|browser)\s*\.\s*(history|webRequest|debugger|tabs)\b"), "Der Code liest Anmeldungen, gespeicherte Daten oder den Verlauf."),
        (true, M(@"key(down|up|press)|beforeinput|clipboard|['""`](input|change|paste|submit)['""`]|\bon(input|change|paste|submit)\b|FormData"), "Der Code liest mit, was jemand eintippt oder kopiert."),
        (true, M(@"createElement(NS)?\s*\([^)]*(script|iframe|object|embed)|<\s*(script|iframe)"), "Der Code lädt fremden Code oder fremde Seiten nach."),
        (false, M(@"\bfetch\b|XMLHttpRequest|WebSocket|WebTransport|EventSource|sendBeacon|\bImage\b|RTCPeer|https?:|wss?:|['""`]//|\.\s*(src|srcset|href|action|location)\s*=|\blocation\b|\bopen\s*\(|setAttribute|cssText|insertRule"), "Der Code kann etwas ins Internet schicken oder von dort laden."),
        (false, M(@"innerHTML|outerHTML|insertAdjacentHTML|srcdoc|DOMParser|createContextualFragment|document\s*\.\s*write"), "HTML aus Text kann fremden Code einschleusen. Nimm textContent."),
        (false, M(@"\.\s*value\b|\{[^}]*\bvalue\b"), "Der Code liest Felder aus. Nie auf Seiten mit Anmeldung benutzen."),
        (false, M(@"\\x[0-9a-f]|\\u|fromCharCode|fromCodePoint|\batob\b|\[\s*['""`]|\+\s*['""`]\s*\]|\bReflect\b|\bconstructor\b|\b(window|globalThis|self|document|chrome|browser|top|parent|frames)\s*(\?\.)?\s*\["), "Der Code ist verschleiert oder greift auf Umwegen zu. Schreib ihn direkt."),
    ];
    static readonly (bool Rot, Regex Muster, string Text)[] CssMuster = [(true, M(@"@import|url\s*\(|image-set\s*\(|\bsrc\s*\(|\\"), "CSS darf nichts aus dem Internet laden."), (true, M(@"\[\s*value"), "Der Code greift nach Eingaben.")];
    static Regex M(string s) => new(s, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking); // T-0825k: Zeit wächst nur mit der Länge, darum keine Zeitgrenze nötig
    public static List<Fund> Code(ErwPlan p) => [.. Such(p.Js, false, JsMuster), .. Such(p.Css, true, CssMuster)];
    static IEnumerable<Fund> Such(string code, bool css, (bool Rot, Regex Muster, string Text)[] l) => l.Select(m => (m, t: m.Muster.Match(code))).Where(x => x.t.Success).Select(x => new Fund(x.m.Rot, css, code.AsSpan(0, x.t.Index).Count('\n') + 1, x.m.Text));
}

/// <summary>T-0825b: die Testseite im Studio. Dieselben Regeln wie inhalt.js; ein Test vergleicht beides im echten Browser.</summary>
public static class ErwTest
{
    /// <summary>Art: titel, text oder feld. Stellen: hervorgehobene Bereiche im Text.</summary>
    public sealed record Absatz(string Art, string Klasse, string Text, bool Weg, List<(int Von, int Lang)> Stellen);
    static (string Art, string Klasse, string Text) Lies(string z)
    {
        if (z.StartsWith("# ", StringComparison.Ordinal)) return ("titel", "", z[2..]); if (z.StartsWith("> ", StringComparison.Ordinal)) return ("feld", "", z[2..]);
        var m = Regex.Match(z, @"^\.([a-z][a-z0-9-]{0,40}) (.*)\z"); return m.Success ? ("text", m.Groups[1].Value, m.Groups[2].Value) : ("text", "", z);
    }
    static IEnumerable<(string Art, string Klasse, string Text)> Zeilen(ErwPlan p) => p.Test.Split('\n').Where(z => z.Trim() != "").Select(Lies);
    public static Regex Muster(ErwTeil t) { var s = Regex.Escape(t.Suche); return new(t.Ganz ? @"(?<![\p{L}\p{N}_])" + s + @"(?![\p{L}\p{N}_])" : s, RegexOptions.CultureInvariant | (t.Gross ? RegexOptions.None : RegexOptions.IgnoreCase), TimeSpan.FromSeconds(1)); }

    const string Auswahl = @"^(?=.)(h1|p|label)?(?:\.([a-z][a-z0-9-]*))?\z";
    static bool Trifft(string auswahl, string art, string klasse) => auswahl.Split(',').Any(a => Regex.Match(a.Trim(), Auswahl) is { Success: true } m && (m.Groups[1].Value is "" || m.Groups[1].Value == (art == "titel" ? "h1" : art == "feld" ? "label" : "p")) && (!m.Groups[2].Success || m.Groups[2].Value == klasse));
    /// <summary>Falsch, wenn eigener Code oder eine kompliziertere Auswahl dabei ist. Dann zeigt erst der echte Browser das ganze Ergebnis.</summary>
    public static bool Ganz(ErwPlan p) => p.Js.Trim() == "" && p.Css.Trim() == "" && p.Teile.Where(t => t.Art == "ausblenden").SelectMany(t => t.Suche.Split(',')).All(a => Regex.IsMatch(a.Trim(), Auswahl));

    public static List<Absatz> Bau(ErwPlan p, bool nachher) => [.. Zeilen(p).Select(z =>
    {
        var t = z.Text; var st = new List<(int, int)>(); if (!nachher) return new Absatz(z.Art, z.Klasse, t, false, st);
        if (z.Art != "feld") { foreach (var b in p.Teile.Where(b => b.Art == "ersetzen")) t = Muster(b).Replace(t, _ => b.Ersatz); foreach (var b in p.Teile.Where(b => b.Art == "hervorheben")) st.AddRange(Muster(b).Matches(t).Select(m => (m.Index, m.Length))); }
        return new Absatz(z.Art, z.Klasse, t, p.Teile.Any(b => b.Art == "ausblenden" && Trifft(b.Suche, z.Art, z.Klasse)), st);
    })];

    /// <summary>Dieselbe Testseite als HTML für den echten Browser.</summary>
    public static string Html(ErwPlan p) => "<!DOCTYPE html>\n<html lang=\"de\">\n<head><meta charset=\"utf-8\"><link rel=\"icon\" href=\"data:,\"><title>Testseite</title><style>body{font:18px/1.5 system-ui,sans-serif;max-width:760px;margin:40px auto;padding:0 20px}.hinweis,.werbung{background:#f4e3c1;padding:12px}</style></head>\n<body>\n"
        + string.Concat(Zeilen(p).Select(z => z.Art switch { "titel" => $"<h1 data-z>{AppExport.Xml(z.Text)}</h1>\n", "feld" => $"<label data-z><input aria-label=\"Feld\" value=\"{AppExport.Xml(z.Text)}\"></label>\n", _ => $"<p data-z{(z.Klasse == "" ? "" : $" class=\"{z.Klasse}\"")}>{AppExport.Xml(z.Text)}</p>\n" })) + "</body>\n</html>\n";
}
