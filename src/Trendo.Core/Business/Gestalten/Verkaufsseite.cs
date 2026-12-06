using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Kreativ;
using static Trendo.Core.Business.Gestalten.GestaltenKit;

namespace Trendo.Core.Business.Gestalten;

/// <summary>T-0820b STUDIO-SALESPAGE-01 „Verkaufsseiten“ (Clean-Room; Vorbild in der Bedienung: Seitenbaukästen wie Webflow und Unbounce – Abschnitte, Geräte-Vorschau, Export).
/// Eine Seite = Abschnittsblöcke in Reihenfolge (Kopf, Vorteile, Preis, Stimmen, Fragen, Handlungsaufruf, Text), eigene Farben (auch aus dem Logo), Pflichtangaben
/// (Impressum, Datenschutz). Ausgabe als eigenständiges HTML mit eingebettetem CSS (eine Datei) oder als Ordner (index.html + style.css) – ohne Skripte, ohne Nachladen.</summary>
public static class Verkaufsseite
{
    public sealed record Art(string Id, string Name, string Eintraege);

    /// <summary>Abschnittsarten. <see cref="Art.Eintraege"/> erklärt, wie das Feld „Einträge“ zeilenweise gelesen wird (leer = keine Einträge).</summary>
    public static readonly IReadOnlyList<Art> Arten =
    [
        new("kopf", "Kopf mit Angebot", ""),
        new("vorteile", "Vorteile", "Ein Vorteil je Zeile: „Titel: Erklärung“"),
        new("preis", "Preise", "Ein Paket je Zeile: „Name | Preis | Merkmal; Merkmal; …“"),
        new("stimmen", "Kundenstimmen", "Eine Stimme je Zeile: „Zitat – Name“"),
        new("faq", "Häufige Fragen", "Eine Frage je Zeile: „Frage? | Antwort“"),
        new("aufruf", "Handlungsaufruf", ""),
        new("text", "Freier Text", ""),
    ];
    public static string ArtName(string id) => Arten.FirstOrDefault(a => a.Id == id)?.Name ?? id;
    public const int MaxBloecke = 40, MaxText = 4000;

    public sealed record Block(string Id, string Typ, string Titel, string Text, string Eintraege, string Knopf, string Link)
    {
        public string Bild { get; init; } = "";
        public string BildText { get; init; } = "";
    }

    public sealed record Farben(string Haupt, string Akzent, string Hintergrund, string Schrift);

    // ---------- Dokument ----------

    public static JsonObject Neu() => new()
    {
        ["titel"] = "", ["beschreibung"] = "", ["schrift"] = "modern",
        ["farben"] = new JsonObject { ["haupt"] = "#1E3A5F", ["akzent"] = "#C2410C", ["hintergrund"] = "#FFFFFF", ["schrift"] = "#1F2937" },
        ["pflicht"] = new JsonObject { ["anbieter"] = "", ["anschrift"] = "", ["email"] = "", ["telefon"] = "", ["datenschutz"] = "" },
        ["bloecke"] = new JsonArray(),
    };

    public static List<Block> Bloecke(JsonObject d) => (d["bloecke"] as JsonArray ?? []).OfType<JsonObject>().Select(o => new Block(Feld(o, "id"), Feld(o, "typ"), Feld(o, "titel"), Feld(o, "text"), Feld(o, "eintraege"), Feld(o, "knopf"), Feld(o, "link"))
        { Bild = Feld(o, "bild"), BildText = Feld(o, "bildtext") }).Where(b => b.Id.Length > 0 && Arten.Any(a => a.Id == b.Typ)).ToList();

    public static JsonArray BloeckeJson(IEnumerable<Block> l) => new([.. l.Select(b => (JsonNode)new JsonObject
    {
        ["id"] = b.Id, ["typ"] = b.Typ, ["titel"] = b.Titel, ["text"] = b.Text, ["eintraege"] = b.Eintraege, ["knopf"] = b.Knopf, ["link"] = b.Link, ["bild"] = b.Bild, ["bildtext"] = b.BildText,
    })]);

    public static void Speichern(JsonObject d, IReadOnlyList<Block> l)
    {
        if (l.Count > MaxBloecke) throw new InvalidOperationException($"Höchstens {MaxBloecke} Abschnitte je Seite.");
        d["bloecke"] = BloeckeJson(l);
    }

    public static Block NeuerBlock(string typ) => typ switch
    {
        "kopf" => new(NeueId("b"), "kopf", "Dein Angebot in einem Satz", "Was du anbietest und wem es hilft – kurz und klar.", "", "Jetzt anfragen", "#kontakt"),
        "vorteile" => new(NeueId("b"), "vorteile", "Was du davon hast", "", "Schnell: In einer Woche fertig.\nPersönlich: Eine feste Ansprechperson.\nFair: Fester Preis ohne Überraschungen.", "", ""),
        "preis" => new(NeueId("b"), "preis", "Preise", "Alle Preise inkl. MwSt.", "Start | 49 € | Ein Termin; Kurzer Bericht\nPlus | 99 € | Drei Termine; Ausführlicher Bericht; Hilfe per E-Mail", "Paket wählen", "#kontakt"),
        "stimmen" => new(NeueId("b"), "stimmen", "Das sagen andere", "", "Unkompliziert und schnell erledigt. – Kundin aus Musterstadt", "", ""),
        "faq" => new(NeueId("b"), "faq", "Häufige Fragen", "", "Wie schnell geht es? | Meist innerhalb einer Woche.\nKann ich vorher fragen? | Ja, schreib einfach eine E-Mail.", "", ""),
        "aufruf" => new(NeueId("b"), "aufruf", "Bereit für den nächsten Schritt?", "Schreib uns – wir melden uns innerhalb eines Werktags.", "", "E-Mail schreiben", "mailto:info@example.org"),
        "text" => new(NeueId("b"), "text", "Über uns", "Ein paar Sätze über dich oder dein Unternehmen.", "", "", ""),
        _ => throw new ArgumentException("Diese Abschnittsart gibt es nicht."),
    };

    public static Farben FarbenVon(JsonObject d)
    {
        var f = d["farben"] as JsonObject ?? [];
        string F(string k, string def) => Feld(f, k) is { } v && IstFarbe(v) ? v.ToUpperInvariant() : def;
        return new(F("haupt", "#1E3A5F"), F("akzent", "#C2410C"), F("hintergrund", "#FFFFFF"), F("schrift", "#1F2937"));
    }

    public static void SetzeFarbe(JsonObject d, string rolle, string farbe)
    {
        if (rolle is not ("haupt" or "akzent" or "hintergrund" or "schrift")) throw new ArgumentException("Unbekannte Farbrolle.");
        if (!IstFarbe(farbe)) throw new ArgumentException("Farbe bitte als #RRGGBB eintragen, z. B. #1E3A5F.");
        if (d["farben"] is not JsonObject f) d["farben"] = f = [];
        f[rolle] = farbe.ToUpperInvariant();
    }

    public static string Pflicht(JsonObject d, string k) => d["pflicht"] is JsonObject p ? Feld(p, k) : "";

    public static void SetzePflicht(JsonObject d, string k, string v)
    {
        if (k is not ("anbieter" or "anschrift" or "email" or "telefon" or "datenschutz")) throw new ArgumentException("Unbekannte Pflichtangabe.");
        if (d["pflicht"] is not JsonObject p) d["pflicht"] = p = [];
        p[k] = (v ?? "").Trim() is { Length: > MaxText } t ? t[..MaxText] : (v ?? "").Trim();
    }

    // ---------- Prüfung ----------

    /// <summary>Prüfung vor Export und Übergabe: Pflichtangaben (Impressum nach § 5 DDG, Datenschutzerklärung), Kontrast nach WCAG AA, Links, Inhalte.</summary>
    public static List<GestaltBefund> Pruefen(JsonObject d)
    {
        var r = new List<GestaltBefund>(); var bl = Bloecke(d); var f = FarbenVon(d);
        if (Feld(d, "titel").Trim().Length == 0) r.Add(new("Hinweis", "Die Seite hat noch keinen Titel (erscheint im Browser-Reiter und bei Suchmaschinen)."));
        if (bl.Count == 0) r.Add(new("Fehler", "Die Seite hat noch keinen Abschnitt."));
        if (bl.Count > 0 && bl.All(b => b.Typ != "kopf")) r.Add(new("Hinweis", "Ein Kopf mit Angebot fehlt – er sagt Besuchern in einem Satz, worum es geht."));
        if (bl.Count > 0 && bl.All(b => b.Typ is not ("aufruf" or "kopf") || b.Knopf.Trim().Length == 0)) r.Add(new("Hinweis", "Kein Knopf zum Handeln (z. B. „Jetzt anfragen“) – Besucher wissen sonst nicht, was sie tun sollen."));
        foreach (var k in new[] { ("anbieter", "Name des Anbieters"), ("anschrift", "Anschrift"), ("email", "E-Mail-Adresse") })
            if (Pflicht(d, k.Item1).Trim().Length == 0) r.Add(new("Fehler", $"Impressum: {k.Item2} fehlt. Geschäftliche Seiten brauchen ein Impressum (§ 5 Digitale-Dienste-Gesetz)."));
        if (Pflicht(d, "email") is { Length: > 0 } em && !MailCenter.ValidEmail(em)) r.Add(new("Fehler", $"Impressum: „{em}“ ist keine gültige E-Mail-Adresse."));
        if (Pflicht(d, "datenschutz").Trim().Length < 40) r.Add(new("Fehler", "Datenschutzerklärung fehlt oder ist sehr kurz. Sie muss sagen, wer verantwortlich ist, welche Daten anfallen (z. B. Server-Protokolle beim Webhoster) und welche Rechte Besucher haben."));
        if (Kontrast(f.Schrift, f.Hintergrund) < 4.5) r.Add(new("Fehler", $"Schrift auf Hintergrund hat nur {Kontrast(f.Schrift, f.Hintergrund):0.0}:1 Kontrast – mindestens 4,5:1 sind nötig."));
        if (Kontrast(f.Haupt, f.Hintergrund) < 3) r.Add(new("Hinweis", $"Hauptfarbe auf Hintergrund hat nur {Kontrast(f.Haupt, f.Hintergrund):0.0}:1 Kontrast – Überschriften in dieser Farbe sind schwer lesbar."));
        foreach (var b in bl)
        {
            if (b.Knopf.Trim().Length > 0 && SafeLink(b.Link) is null) r.Add(new("Fehler", $"{ArtName(b.Typ)} „{b.Titel}“: Der Knopf „{b.Knopf}“ hat kein gültiges Ziel (https://…, mailto:… oder #abschnitt).", b.Id));
            if (b.Bild.Length > 0 && b.BildText.Trim().Length == 0) r.Add(new("Fehler", $"{ArtName(b.Typ)} „{b.Titel}“: Das Bild hat keine Beschreibung für Screenreader.", b.Id));
            if (b.Typ is "vorteile" or "preis" or "stimmen" or "faq" && Zeilen(b.Eintraege).Count == 0) r.Add(new("Hinweis", $"{ArtName(b.Typ)} „{b.Titel}“ hat noch keine Einträge.", b.Id));
            if (b.Titel.Trim().Length == 0) r.Add(new("Hinweis", $"Ein Abschnitt „{ArtName(b.Typ)}“ hat keine Überschrift.", b.Id));
        }
        return r;
    }

    /// <summary>Darf die Seite an „Webseite bauen“ zum Veröffentlichen gehen? Nur ohne Fehler (vor allem mit Impressum und Datenschutz).</summary>
    public static bool Bereit(JsonObject d) => Pruefen(d).All(b => b.Stufe != "Fehler");

    // ---------- HTML ----------

    public static string Css(JsonObject d)
    {
        var f = FarbenVon(d); var knopf = SchriftAuf(f.Akzent); var kopfSchrift = SchriftAuf(f.Haupt);
        var font = Feld(d, "schrift") == "klassisch" ? "Georgia, 'Times New Roman', serif" : "'Segoe UI', system-ui, -apple-system, Roboto, Arial, sans-serif";
        return $$"""
            :root{--haupt:{{f.Haupt}};--akzent:{{f.Akzent}};--hg:{{f.Hintergrund}};--schrift:{{f.Schrift}};--knopf:{{knopf}};--kopf:{{kopfSchrift}}}
            *{box-sizing:border-box}
            body{margin:0;background:var(--hg);color:var(--schrift);font-family:{{font}};font-size:1.0625rem;line-height:1.6}
            a{color:inherit}
            .innen{max-width:1080px;margin:0 auto;padding:0 20px}
            section{padding:56px 0}
            h1,h2,h3{line-height:1.2;margin:0 0 16px}
            h1{font-size:2.1rem}
            h2{font-size:1.6rem;color:var(--haupt)}
            .kopf{background:var(--haupt);color:var(--kopf);padding:72px 0}
            .kopf h1{color:var(--kopf)}
            .kopf p{font-size:1.2rem;max-width:40em}
            .kopf img{max-width:100%;height:auto;border-radius:12px;margin-top:24px}
            .knopf{display:inline-block;background:var(--akzent);color:var(--knopf);text-decoration:none;font-weight:600;padding:14px 26px;border-radius:10px;margin-top:12px}
            .knopf:focus-visible,a:focus-visible,summary:focus-visible{outline:3px solid var(--schrift);outline-offset:3px}
            .raster{display:grid;gap:20px;grid-template-columns:1fr}
            .karte{border:1px solid color-mix(in srgb,var(--schrift) 18%,transparent);border-radius:12px;padding:20px}
            .karte h3{font-size:1.15rem}
            .preis{font-size:1.8rem;font-weight:700;color:var(--haupt);margin:4px 0 12px}
            .karte ul{margin:0;padding-left:20px}
            blockquote{margin:0;font-style:italic}
            blockquote footer{font-style:normal;margin-top:8px;font-weight:600}
            details{border-bottom:1px solid color-mix(in srgb,var(--schrift) 18%,transparent);padding:14px 0}
            summary{cursor:pointer;font-weight:600}
            .aufruf{background:color-mix(in srgb,var(--haupt) 8%,var(--hg));text-align:center}
            .fuss{border-top:1px solid color-mix(in srgb,var(--schrift) 18%,transparent);font-size:.95rem;padding:32px 0}
            .fuss h2{font-size:1.15rem}
            @media (min-width:768px){.raster{grid-template-columns:repeat(auto-fit,minmax(240px,1fr))}h1{font-size:2.8rem} }
            """;
    }

    /// <summary>Eigenständige Seite. <paramref name="cssDatei"/> = null: CSS steht in der Seite (eine Datei); sonst Verweis auf diese Datei im selben Ordner.</summary>
    public static string Html(JsonObject d, string? cssDatei = null)
    {
        var titel = Feld(d, "titel").Trim(); var bl = Bloecke(d);
        var h1 = bl.FirstOrDefault(b => b.Typ == "kopf")?.Id;
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html>\n<html lang=\"de\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        sb.Append($"<title>{Esc(titel.Length > 0 ? titel : "Angebot")}</title>\n");
        if (Feld(d, "beschreibung").Trim() is { Length: > 0 } desc) sb.Append($"<meta name=\"description\" content=\"{Esc(desc)}\">\n");
        sb.Append(cssDatei is null ? $"<style>\n{Css(d)}\n</style>\n" : $"<link rel=\"stylesheet\" href=\"{Esc(cssDatei)}\">\n");
        sb.Append("</head>\n<body>\n<main>\n");
        if (h1 is null) sb.Append($"<section><div class=\"innen\"><h1>{Esc(titel.Length > 0 ? titel : "Angebot")}</h1></div></section>\n");
        foreach (var b in bl) sb.Append(Abschnitt(b, b.Id == h1)).Append('\n');
        sb.Append("</main>\n");
        sb.Append(Fuss(d));
        sb.Append("</body>\n</html>\n");
        return sb.ToString();
    }

    static string Knopf(Block b) => b.Knopf.Trim().Length > 0 && SafeLink(b.Link) is { } l ? $"<p><a class=\"knopf\" href=\"{Esc(l)}\">{Esc(b.Knopf.Trim())}</a></p>" : "";
    static string Absaetze(string t) => string.Concat(Zeilen(t).Select(z => $"<p>{Esc(z)}</p>"));

    static string Abschnitt(Block b, bool hauptTitel)
    {
        var id = $" id=\"{Esc(b.Id)}\" aria-labelledby=\"{Esc(b.Id)}-t\"";
        var h = hauptTitel ? "h1" : "h2";
        var kopf = b.Titel.Trim().Length > 0 ? $"<{h} id=\"{Esc(b.Id)}-t\">{Esc(b.Titel.Trim())}</{h}>" : $"<{h} id=\"{Esc(b.Id)}-t\">{Esc(ArtName(b.Typ))}</{h}>";
        var inner = b.Typ switch
        {
            "kopf" => kopf + Absaetze(b.Text) + Knopf(b) + (b.Bild.StartsWith("data:image/", StringComparison.Ordinal) ? $"<img src=\"{Esc(b.Bild)}\" alt=\"{Esc(b.BildText)}\">" : ""),
            "vorteile" => kopf + Absaetze(b.Text) + "<div class=\"raster\">" + string.Concat(Zeilen(b.Eintraege).Select(z =>
            { var i = z.IndexOf(':'); var (t, e) = i > 0 ? (z[..i].Trim(), z[(i + 1)..].Trim()) : (z, ""); return $"<div class=\"karte\"><h3>{Esc(t)}</h3>{(e.Length > 0 ? $"<p>{Esc(e)}</p>" : "")}</div>"; })) + "</div>",
            "preis" => kopf + Absaetze(b.Text) + "<div class=\"raster\">" + string.Concat(Zeilen(b.Eintraege).Select(z =>
            {
                var p = z.Split('|').Select(x => x.Trim()).ToArray();
                var merk = p.Length > 2 ? p[2].Split(';').Select(x => x.Trim()).Where(x => x.Length > 0).ToList() : [];
                return $"<div class=\"karte\"><h3>{Esc(p[0])}</h3>{(p.Length > 1 ? $"<p class=\"preis\">{Esc(p[1])}</p>" : "")}{(merk.Count > 0 ? "<ul>" + string.Concat(merk.Select(m => $"<li>{Esc(m)}</li>")) + "</ul>" : "")}</div>";
            })) + "</div>" + Knopf(b),
            "stimmen" => kopf + "<div class=\"raster\">" + string.Concat(Zeilen(b.Eintraege).Select(z =>
            { var i = z.LastIndexOfAny(['–', '—']); var (q, n) = i > 0 ? (z[..i].Trim(), z[(i + 1)..].Trim()) : (z, ""); return $"<figure class=\"karte\"><blockquote><p>„{Esc(q.Trim('"', '„', '“'))}“</p></blockquote>{(n.Length > 0 ? $"<figcaption>{Esc(n)}</figcaption>" : "")}</figure>"; })) + "</div>",
            "faq" => kopf + string.Concat(Zeilen(b.Eintraege).Select(z => { var p = z.Split('|', 2); return $"<details><summary>{Esc(p[0].Trim())}</summary>{(p.Length > 1 ? $"<p>{Esc(p[1].Trim())}</p>" : "")}</details>"; })),
            "aufruf" => kopf + Absaetze(b.Text) + Knopf(b),
            _ => kopf + Absaetze(b.Text) + Knopf(b),
        };
        var cls = b.Typ is "kopf" or "aufruf" ? $" class=\"{b.Typ}\"" : "";
        return $"<section{cls}{id}><div class=\"innen\">{inner}</div></section>";
    }

    static string Fuss(JsonObject d)
    {
        var sb = new StringBuilder("<footer class=\"fuss\" id=\"kontakt\"><div class=\"innen\">\n");
        sb.Append("<section id=\"impressum\" aria-labelledby=\"impressum-t\"><h2 id=\"impressum-t\">Impressum</h2>");
        sb.Append($"<p>{Esc(Pflicht(d, "anbieter"))}<br>{string.Join("<br>", Zeilen(Pflicht(d, "anschrift")).Select(Esc))}</p>");
        var em = Pflicht(d, "email"); var tel = Pflicht(d, "telefon");
        if (em.Length > 0) sb.Append($"<p>E-Mail: <a href=\"mailto:{Esc(em)}\">{Esc(em)}</a>{(tel.Length > 0 ? $"<br>Telefon: {Esc(tel)}" : "")}</p>");
        sb.Append("</section>\n<section id=\"datenschutz\" aria-labelledby=\"datenschutz-t\"><h2 id=\"datenschutz-t\">Datenschutz</h2>");
        sb.Append(Absaetze(Pflicht(d, "datenschutz")));
        sb.Append("</section>\n</div></footer>\n");
        return sb.ToString();
    }

    /// <summary>Ordner für den Webspace: index.html und style.css. Liefert die geschriebenen Dateien.</summary>
    public static IReadOnlyList<string> SchreibeOrdner(JsonObject d, string ordner)
    {
        Directory.CreateDirectory(ordner);
        var html = Path.Combine(ordner, "index.html"); var css = Path.Combine(ordner, "style.css");
        AtomicFile.WriteAllText(css, Css(d));
        AtomicFile.WriteAllText(html, Html(d, "style.css"));
        return [html, css];
    }

    // ---------- Beispiel und KI ----------

    public static JsonObject Beispiel()
    {
        var d = Neu();
        d["titel"] = "Fahrradwerkstatt Muster – Reparatur in 24 Stunden";
        d["beschreibung"] = "Fahrrad-Reparatur mit Festpreis und Abholung in Musterstadt.";
        var k = NeuerBlock("kopf") with { Titel = "Dein Fahrrad fährt morgen wieder", Text = "Reparatur zum Festpreis – wir holen ab und bringen zurück, in Musterstadt und Umgebung.", Knopf = "Termin anfragen", Link = "mailto:werkstatt@example.org" };
        var v = NeuerBlock("vorteile") with { Eintraege = "Schnell: Fertig innerhalb von 24 Stunden.\nFestpreis: Du weißt vorher, was es kostet.\nAbholung: Wir kommen zu dir." };
        var p = NeuerBlock("preis") with { Eintraege = "Inspektion | 59 € | Bremsen und Schaltung einstellen; Licht prüfen\nRundum | 109 € | Inspektion; Kette und Züge neu; Abholung inklusive", Knopf = "Termin anfragen", Link = "mailto:werkstatt@example.org" };
        var s = NeuerBlock("stimmen") with { Eintraege = "Am nächsten Morgen stand das Rad vor der Tür. – Kunde aus Musterstadt\nFairer Preis, freundlich erklärt. – Kundin aus dem Nachbarort" };
        var f = NeuerBlock("faq") with { Eintraege = "Was kostet die Abholung? | Im Paket „Rundum“ nichts, sonst 10 €.\nWelche Räder repariert ihr? | Alle Räder ohne Motor und Pedelecs bis 25 km/h." };
        var a = NeuerBlock("aufruf") with { Titel = "Termin in einer Minute anfragen", Text = "Schreib uns, welches Rad und was kaputt ist.", Knopf = "E-Mail schreiben", Link = "mailto:werkstatt@example.org" };
        Speichern(d, [k, v, p, s, f, a]);
        SetzePflicht(d, "anbieter", "Fahrradwerkstatt Muster, Inhaberin Erika Muster");
        SetzePflicht(d, "anschrift", "Musterstraße 1\n12345 Musterstadt");
        SetzePflicht(d, "email", "werkstatt@example.org");
        SetzePflicht(d, "datenschutz", "Verantwortlich ist die oben genannte Anbieterin. Beim Aufruf dieser Seite speichert der Webhoster technisch nötige Daten (IP-Adresse, Zeitpunkt, aufgerufene Seite) für höchstens sieben Tage. Wenn du uns schreibst, nutzen wir deine Angaben nur zur Antwort. Du hast das Recht auf Auskunft, Berichtigung und Löschung sowie auf Beschwerde bei einer Aufsichtsbehörde.");
        return d;
    }

    /// <summary>KI-Prüfung: Pflichtangaben und Farben ändert nur die Person.</summary>
    public static string? KiCheck(JsonObject vorher, JsonObject nachher)
    {
        foreach (var k in new[] { "pflicht", "farben" })
            if ((vorher[k]?.ToJsonString() ?? "") != (nachher[k]?.ToJsonString() ?? "")) return "Impressum, Datenschutz und Farben ändert nur die Person selbst.";
        return null;
    }
}
