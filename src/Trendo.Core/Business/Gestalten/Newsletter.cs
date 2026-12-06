using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Kreativ;
using static Trendo.Core.Business.Gestalten.GestaltenKit;

namespace Trendo.Core.Business.Gestalten;

/// <summary>T-0820b STUDIO-NEWSLETTER-01 „Newsletter gestalten“ (Clean-Room; Vorbild in der Bedienung: E-Mail-Editoren wie Beefree – Zeilen und Blöcke, Handy- und Dunkel-Vorschau;
/// Aufbau der Ausgabe nach dem bewährten Muster für E-Mail-HTML: Tabellen, Inline-Stile, 600 px Breite).
/// Pflicht-Fußzeile mit Absender, Impressum und Abmeldelink lässt sich nicht entfernen. Ausgabe: .html (Bilder als Dateien daneben), Textfassung, .eml (multipart/alternative,
/// Bilder eingebettet per Content-ID) als Entwurf. Trendo verschickt selbst keine Serien – der Versand einer Einzelnachricht geht nur über „E-Mails &amp; Termine“ nach „Ja“.</summary>
public static partial class Newsletter
{
    public const int Breite = 600, MaxBloecke = 40, MaxText = 6000;
    /// <summary>Gmail kürzt Nachrichten über etwa 102 KB HTML („Nachricht gekürzt“).</summary>
    public const int GmailGrenze = 102 * 1024;

    public sealed record Art(string Id, string Name);
    public static readonly IReadOnlyList<Art> Arten =
    [
        new("kopf", "Kopf mit Titel"), new("text", "Text"), new("bild", "Bild"), new("knopf", "Knopf"),
        new("spalten", "Zwei Spalten"), new("trenner", "Trennlinie"), new("abstand", "Abstand"),
    ];
    public static string ArtName(string id) => Arten.FirstOrDefault(a => a.Id == id)?.Name ?? id;

    public sealed record Block(string Id, string Typ, string Titel, string Text, string Text2, string Knopf, string Link)
    {
        public string Bild { get; init; } = "";
        public string Alt { get; init; } = "";
    }

    public sealed record Farben(string Hintergrund, string Flaeche, string Schrift, string Akzent);

    public static JsonObject Neu() => new()
    {
        ["betreff"] = "", ["vorschau"] = "", ["absenderName"] = "", ["absenderEmail"] = "", ["abmeldung"] = "", ["impressum"] = "",
        ["farben"] = new JsonObject { ["hintergrund"] = "#F3F4F6", ["flaeche"] = "#FFFFFF", ["schrift"] = "#1F2937", ["akzent"] = "#1E3A5F" },
        ["bloecke"] = new JsonArray(), ["textEigen"] = false, ["textfassung"] = "",
    };

    /// <summary>T-0820k (W1): Block-Kennungen nur aus Buchstaben, Ziffern, „_“ und „-“ (1 bis 40 Zeichen). Sie stehen im Dateinamen der Bilder (Path.Combine),
    /// in der Content-ID und in „filename=“ der .eml – Pfadteile, Anführungszeichen oder Zeilenumbrüche aus einer fremden Datei kommen so nicht hinein.</summary>
    [GeneratedRegex(@"^[A-Za-z0-9_-]{1,40}$")] private static partial Regex IdRx();
    public static bool GueltigeId(string? id) => id is not null && IdRx().IsMatch(id);

    /// <summary>Blöcke mit gültiger Kennung und bekannter Art. Blöcke mit ungültiger Kennung fallen hier heraus und meldet <see cref="Pruefen"/> als Fehler.</summary>
    public static List<Block> Bloecke(JsonObject d) => (d["bloecke"] as JsonArray ?? []).OfType<JsonObject>()
        .Select(o => new Block(Feld(o, "id"), Feld(o, "typ"), Feld(o, "titel"), Feld(o, "text"), Feld(o, "text2"), Feld(o, "knopf"), Feld(o, "link")) { Bild = Feld(o, "bild"), Alt = Feld(o, "alt") })
        .Where(b => GueltigeId(b.Id) && Arten.Any(a => a.Id == b.Typ)).ToList();

    static int UngueltigeIds(JsonObject d) => (d["bloecke"] as JsonArray ?? []).OfType<JsonObject>().Count(o => !GueltigeId(Feld(o, "id")));

    public static void Speichern(JsonObject d, IReadOnlyList<Block> l)
    {
        if (l.Count > MaxBloecke) throw new InvalidOperationException($"Höchstens {MaxBloecke} Blöcke je Newsletter.");
        if (l.FirstOrDefault(b => !GueltigeId(b.Id)) is { } bad) throw new ArgumentException($"Die Block-Kennung „{bad.Id}“ ist ungültig – erlaubt sind Buchstaben, Ziffern, „_“ und „-“ (höchstens 40 Zeichen).");
        d["bloecke"] = new JsonArray([.. l.Select(b => (JsonNode)new JsonObject { ["id"] = b.Id, ["typ"] = b.Typ, ["titel"] = b.Titel, ["text"] = b.Text, ["text2"] = b.Text2, ["knopf"] = b.Knopf, ["link"] = b.Link, ["bild"] = b.Bild, ["alt"] = b.Alt })]);
    }

    public static Block NeuerBlock(string typ) => typ switch
    {
        "kopf" => new(NeueId("n"), "kopf", "Neuigkeiten aus dem Laden", "Ausgabe Dezember", "", "", ""),
        "text" => new(NeueId("n"), "text", "Überschrift", "Hallo,\n\nhier steht dein Text. Kurze Absätze lesen sich am Handy am besten.", "", "", ""),
        "bild" => new(NeueId("n"), "bild", "", "", "", "", ""),
        "knopf" => new(NeueId("n"), "knopf", "", "", "", "Mehr erfahren", "https://example.org"),
        "spalten" => new(NeueId("n"), "spalten", "", "Linke Spalte: ein kurzer Text.", "Rechte Spalte: noch ein kurzer Text.", "", ""),
        "trenner" => new(NeueId("n"), "trenner", "", "", "", "", ""),
        "abstand" => new(NeueId("n"), "abstand", "", "", "", "", ""),
        _ => throw new ArgumentException("Diese Blockart gibt es nicht."),
    };

    public static Farben FarbenVon(JsonObject d)
    {
        var f = d["farben"] as JsonObject ?? [];
        string F(string k, string def) => Feld(f, k) is { } v && IstFarbe(v) ? v.ToUpperInvariant() : def;
        return new(F("hintergrund", "#F3F4F6"), F("flaeche", "#FFFFFF"), F("schrift", "#1F2937"), F("akzent", "#1E3A5F"));
    }

    public static void SetzeFarbe(JsonObject d, string rolle, string farbe)
    {
        if (rolle is not ("hintergrund" or "flaeche" or "schrift" or "akzent")) throw new ArgumentException("Unbekannte Farbrolle.");
        if (!IstFarbe(farbe)) throw new ArgumentException("Farbe bitte als #RRGGBB eintragen, z. B. #1E3A5F.");
        if (d["farben"] is not JsonObject f) d["farben"] = f = [];
        f[rolle] = farbe.ToUpperInvariant();
    }

    /// <summary>Abmeldelink: https-Adresse oder mailto. null = fehlt oder ungültig.</summary>
    public static string? Abmeldelink(JsonObject d) => SafeLink(Feld(d, "abmeldung")) is { } l && (l.StartsWith("https://", StringComparison.Ordinal) || l.StartsWith("http://", StringComparison.Ordinal) || l.StartsWith("mailto:", StringComparison.Ordinal)) ? l : null;

    // ---------- Prüfung ----------

    public static List<GestaltBefund> Pruefen(JsonObject d, int? htmlBytes = null)
    {
        var r = new List<GestaltBefund>(); var bl = Bloecke(d); var f = FarbenVon(d);
        if (Feld(d, "betreff").Trim().Length == 0) r.Add(new("Fehler", "Der Betreff fehlt."));
        else if (Feld(d, "betreff").Length > 80) r.Add(new("Hinweis", "Der Betreff ist lang – am Handy sieht man meist nur die ersten 35 bis 45 Zeichen."));
        if (Feld(d, "vorschau").Trim().Length == 0) r.Add(new("Hinweis", "Die Vorschauzeile fehlt – viele Postfächer zeigen sonst den Anfang des Textes neben dem Betreff."));
        if (Feld(d, "absenderName").Trim().Length == 0) r.Add(new("Fehler", "Absender: Name fehlt. Empfänger müssen erkennen, von wem der Newsletter kommt."));
        if (!MailCenter.ValidEmail(Feld(d, "absenderEmail"))) r.Add(new("Fehler", "Absender: gültige E-Mail-Adresse fehlt."));
        if (Abmeldelink(d) is null) r.Add(new("Fehler", "Abmeldelink fehlt oder ist ungültig (https://… oder mailto:…). Jeder Newsletter braucht eine einfache Abmeldung (Widerruf so einfach wie die Einwilligung, Art. 7 Abs. 3 DSGVO; Hinweis auf Widerspruch nach § 7 Abs. 3 UWG)."));
        if (Zeilen(Feld(d, "impressum")).Count < 2) r.Add(new("Fehler", "Impressum fehlt (Anbieter und Anschrift, je eine Zeile) – geschäftliche Newsletter brauchen es (§ 5 Digitale-Dienste-Gesetz)."));
        if (bl.Count == 0) r.Add(new("Fehler", "Der Newsletter hat noch keinen Block."));
        if (UngueltigeIds(d) is > 0 and var n) r.Add(new("Fehler", $"{n} Block/Blöcke mit ungültiger Kennung (erlaubt: Buchstaben, Ziffern, „_“, „-“) – sie werden nicht ausgegeben. Bitte neu anlegen."));
        if (Kontrast(f.Schrift, f.Flaeche) < 4.5) r.Add(new("Fehler", $"Schrift auf der Fläche hat nur {Kontrast(f.Schrift, f.Flaeche):0.0}:1 Kontrast – mindestens 4,5:1 sind nötig."));
        foreach (var b in bl)
        {
            if (b.Typ == "bild" && b.Bild.Length == 0) r.Add(new("Hinweis", "Ein Bild-Block hat noch kein Bild.", b.Id));
            if (b.Typ == "bild" && b.Bild.Length > 0 && b.Alt.Trim().Length == 0) r.Add(new("Fehler", "Ein Bild hat keinen Alternativtext – viele Postfächer zeigen Bilder erst nach Klick, dann steht nur dieser Text da.", b.Id));
            if ((b.Typ == "knopf" || b.Knopf.Trim().Length > 0) && SafeLink(b.Link) is null) r.Add(new("Fehler", $"Der Knopf „{b.Knopf}“ hat kein gültiges Ziel (https://… oder mailto:…).", b.Id));
            if (SafeLink(b.Link) is { } l && l.StartsWith("http://", StringComparison.Ordinal)) r.Add(new("Hinweis", $"Der Link {l} ist nicht verschlüsselt (http) – besser https.", b.Id));
        }
        if (htmlBytes is > GmailGrenze) r.Add(new("Hinweis", $"Das HTML ist {htmlBytes / 1024} KB groß – Gmail kürzt Nachrichten ab etwa 102 KB."));
        return r;
    }

    public static bool Bereit(JsonObject d) => Pruefen(d).All(b => b.Stufe != "Fehler");

    // ---------- HTML ----------

    /// <summary>E-Mail-HTML: Tabellen mit role="presentation", Inline-Stile, 600 px Breite; Stilblock nur für Handy (Spalten untereinander) und Dunkelmodus.
    /// <paramref name="bildQuelle"/>: Adresse je Bild-Block (Datei neben der HTML oder cid:), null = Bild auslassen.</summary>
    public static string Html(JsonObject d, Func<Block, string?> bildQuelle)
    {
        var f = FarbenVon(d); var bl = Bloecke(d);
        var knopfSchrift = SchriftAuf(f.Akzent);
        const string font = "font-family:Arial,Helvetica,sans-serif;";
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html>\n<html lang=\"de\" xmlns=\"http://www.w3.org/1999/xhtml\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        sb.Append("<meta name=\"color-scheme\" content=\"light dark\">\n<meta name=\"supported-color-schemes\" content=\"light dark\">\n");
        sb.Append($"<title>{Esc(Feld(d, "betreff"))}</title>\n");
        sb.Append("<style>\n@media only screen and (max-width:620px){.nl-wrap{width:100%!important}.nl-col{display:block!important;width:100%!important;padding-left:0!important;padding-right:0!important}.nl-pad{padding-left:16px!important;padding-right:16px!important}}\n");
        sb.Append($"@media (prefers-color-scheme:dark){{.nl-body{{background:{Dunkel(f.Hintergrund)}!important}}.nl-flaeche{{background:{Dunkel(f.Flaeche)}!important}}.nl-text{{color:{Dunkel(f.Schrift)}!important}}}}\n</style>\n</head>\n");
        sb.Append($"<body class=\"nl-body\" style=\"margin:0;padding:0;background:{f.Hintergrund};\">\n");
        // Vorschauzeile: unsichtbar im Text, sichtbar in der Postfach-Liste
        if (Feld(d, "vorschau").Trim() is { Length: > 0 } pre)
            sb.Append($"<div style=\"display:none;max-height:0;overflow:hidden;mso-hide:all;\">{Esc(pre)}{string.Concat(Enumerable.Repeat("&#847;&zwnj;&nbsp;", 30))}</div>\n");
        sb.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"background:{f.Hintergrund};\"><tr><td align=\"center\" style=\"padding:24px 8px;\">\n");
        sb.Append($"<table role=\"presentation\" class=\"nl-wrap nl-flaeche\" width=\"{Breite}\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"width:{Breite}px;max-width:{Breite}px;background:{f.Flaeche};border-radius:8px;\">\n");
        foreach (var b in bl)
        {
            var td = $"<tr><td class=\"nl-pad nl-text\" style=\"padding:{{0}};{font}color:{f.Schrift};font-size:16px;line-height:1.55;\">";
            switch (b.Typ)
            {
                case "kopf":
                    sb.Append($"<tr><td class=\"nl-pad\" style=\"padding:32px 32px 24px;background:{f.Akzent};border-radius:8px 8px 0 0;{font}color:{knopfSchrift};\">");
                    sb.Append($"<h1 style=\"margin:0;font-size:26px;line-height:1.25;{font}color:{knopfSchrift};\">{Esc(b.Titel)}</h1>");
                    if (b.Text.Trim().Length > 0) sb.Append($"<p style=\"margin:8px 0 0;font-size:15px;{font}color:{knopfSchrift};\">{Esc(b.Text.Trim())}</p>");
                    sb.Append("</td></tr>\n");
                    break;
                case "text":
                    sb.Append(string.Format(td, "16px 32px"));
                    if (b.Titel.Trim().Length > 0) sb.Append($"<h2 style=\"margin:0 0 8px;font-size:20px;line-height:1.3;{font}color:{f.Schrift};\">{Esc(b.Titel.Trim())}</h2>");
                    sb.Append(Absaetze(b.Text, f.Schrift)).Append("</td></tr>\n");
                    break;
                case "bild":
                    if (b.Bild.Length > 0 && bildQuelle(b) is { } src)
                        sb.Append($"<tr><td class=\"nl-pad\" style=\"padding:8px 32px;\"><img src=\"{Esc(src)}\" alt=\"{Esc(b.Alt)}\" width=\"{Breite - 64}\" style=\"display:block;width:100%;max-width:{Breite - 64}px;height:auto;border:0;border-radius:6px;\"></td></tr>\n");
                    break;
                case "knopf":
                    if (SafeLink(b.Link) is { } l && b.Knopf.Trim().Length > 0)
                        sb.Append($"<tr><td class=\"nl-pad\" align=\"center\" style=\"padding:16px 32px;\"><table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"><tr><td style=\"background:{f.Akzent};border-radius:6px;\">"
                            + $"<a href=\"{Esc(l)}\" style=\"display:inline-block;padding:14px 28px;{font}font-size:16px;font-weight:bold;color:{knopfSchrift};text-decoration:none;\">{Esc(b.Knopf.Trim())}</a></td></tr></table></td></tr>\n");
                    break;
                case "spalten":
                    sb.Append($"<tr><td class=\"nl-pad\" style=\"padding:16px 32px;\"><table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"><tr>");
                    sb.Append($"<td class=\"nl-col nl-text\" width=\"50%\" valign=\"top\" style=\"width:50%;padding-right:12px;{font}color:{f.Schrift};font-size:15px;line-height:1.55;\">{Absaetze(b.Text, f.Schrift)}</td>");
                    sb.Append($"<td class=\"nl-col nl-text\" width=\"50%\" valign=\"top\" style=\"width:50%;padding-left:12px;{font}color:{f.Schrift};font-size:15px;line-height:1.55;\">{Absaetze(b.Text2, f.Schrift)}</td>");
                    sb.Append("</tr></table></td></tr>\n");
                    break;
                case "trenner":
                    sb.Append($"<tr><td class=\"nl-pad\" style=\"padding:16px 32px;\"><div style=\"border-top:1px solid {VectorKit.Mix(f.Schrift, f.Flaeche, 0.8)};font-size:0;line-height:0;\">&nbsp;</div></td></tr>\n");
                    break;
                case "abstand":
                    sb.Append("<tr><td style=\"height:24px;font-size:0;line-height:0;\">&nbsp;</td></tr>\n");
                    break;
            }
        }
        sb.Append(FussHtml(d, f)).Append("</table>\n</td></tr></table>\n</body>\n</html>\n");
        return sb.ToString();
    }

    static string Absaetze(string t, string farbe) =>
        string.Concat((t ?? "").Replace("\r", "").Split("\n\n").Select(a => a.Trim()).Where(a => a.Length > 0)
            .Select(a => $"<p style=\"margin:0 0 12px;color:{farbe};\">{string.Join("<br>", a.Split('\n').Select(Esc))}</p>"));

    static string FussHtml(JsonObject d, Farben f)
    {
        var grau = VectorKit.Mix(f.Schrift, f.Flaeche, 0.25);
        var ab = Abmeldelink(d);
        var sb = new StringBuilder($"<tr><td class=\"nl-pad nl-text\" style=\"padding:24px 32px 32px;border-top:1px solid {VectorKit.Mix(f.Schrift, f.Flaeche, 0.85)};font-family:Arial,Helvetica,sans-serif;font-size:13px;line-height:1.5;color:{grau};\">");
        sb.Append($"<p style=\"margin:0 0 8px;color:{grau};\">Absender: {Esc(Feld(d, "absenderName"))} · {Esc(Feld(d, "absenderEmail"))}</p>");
        sb.Append($"<p style=\"margin:0 0 8px;color:{grau};\">{string.Join("<br>", Zeilen(Feld(d, "impressum")).Select(Esc))}</p>");
        sb.Append($"<p style=\"margin:0;color:{grau};\">Du bekommst diesen Newsletter, weil du ihn bestellt hast oder bei uns Kundin bzw. Kunde bist. Du kannst ihm jederzeit widersprechen: ");
        sb.Append(ab is null ? "<strong>Abmeldelink fehlt</strong>" : $"<a href=\"{Esc(ab)}\" style=\"color:{grau};text-decoration:underline;\">Newsletter abbestellen</a>");
        sb.Append(".</p></td></tr>\n");
        return sb.ToString();
    }

    // ---------- Textfassung ----------

    /// <summary>Textfassung (für Postfächer ohne HTML und als zweiter Teil der Nachricht): selbst bearbeitet oder aus den Blöcken erzeugt. Fußzeile immer dabei.</summary>
    public static string Textfassung(JsonObject d)
    {
        var eigen = d["textEigen"]?.GetValue<bool>() == true && Feld(d, "textfassung").Trim().Length > 0;
        var sb = new StringBuilder(eigen ? Feld(d, "textfassung").Trim() + "\n" : ErzeugeText(d));
        sb.Append("\n--\n");
        sb.Append($"Absender: {Feld(d, "absenderName")} · {Feld(d, "absenderEmail")}\n");
        foreach (var z in Zeilen(Feld(d, "impressum"))) sb.Append(z).Append('\n');
        sb.Append($"Newsletter abbestellen: {Abmeldelink(d) ?? "(Abmeldelink fehlt)"}\n");
        return sb.ToString().Replace("\r", "");
    }

    /// <summary>Text aus den Blöcken: Überschriften, Absätze, Knöpfe als „Beschriftung: Adresse“, Bilder als [Bild: Beschreibung].</summary>
    public static string ErzeugeText(JsonObject d)
    {
        var sb = new StringBuilder();
        foreach (var b in Bloecke(d))
        {
            switch (b.Typ)
            {
                case "kopf": sb.Append(b.Titel.Trim().ToUpperInvariant()).Append('\n'); if (b.Text.Trim().Length > 0) sb.Append(b.Text.Trim()).Append('\n'); sb.Append('\n'); break;
                case "text": if (b.Titel.Trim().Length > 0) sb.Append(b.Titel.Trim()).Append('\n').Append(new string('-', Math.Min(60, b.Titel.Trim().Length))).Append('\n'); sb.Append(b.Text.Trim()).Append("\n\n"); break;
                case "bild": if (b.Bild.Length > 0) sb.Append($"[Bild: {(b.Alt.Trim().Length > 0 ? b.Alt.Trim() : "ohne Beschreibung")}]\n\n"); break;
                case "knopf": if (SafeLink(b.Link) is { } l) sb.Append($"{b.Knopf.Trim()}: {l}\n\n"); break;
                case "spalten": sb.Append(b.Text.Trim()).Append("\n\n").Append(b.Text2.Trim()).Append("\n\n"); break;
                case "trenner": sb.Append("----------\n\n"); break;
            }
        }
        return sb.ToString();
    }

    // ---------- Bilder und Dateien ----------

    /// <summary>Endung eines eingebetteten Bildes (data:image/png|jpeg).</summary>
    public static string BildEndung(string dataUri) => dataUri.StartsWith("data:image/png", StringComparison.Ordinal) ? ".png" : ".jpg";
    public static string BildDatei(Block b) => "bild-" + b.Id + BildEndung(b.Bild);
    public static string ContentId(Block b) => b.Id + "@newsletter.trendo";

    /// <summary>T-0820k (W2): Ausgabe als Datei (.html, .eml) nur ohne Fehler aus <see cref="Pruefen"/> – sonst entstünde ein sendefertiger Newsletter
    /// ohne Abmeldelink, Absender oder Impressum. Die Vorschau im Programm zeigt den Stand weiter.</summary>
    public static void PruefeAusgabe(JsonObject d)
    {
        var fehler = Pruefen(d).Where(b => b.Stufe == "Fehler").ToList();
        if (fehler.Count > 0)
            throw new InvalidOperationException($"Noch nicht bereit zur Ausgabe – {fehler.Count} Fehler: {fehler[0].Text}" + (fehler.Count > 1 ? " Die übrigen stehen rechts unter „Prüfen“." : ""));
    }

    /// <summary>.html-Datei mit Bildern im Unterordner „&lt;Name&gt;-bilder“. Liefert alle geschriebenen Dateien. Nur ohne Fehler (<see cref="PruefeAusgabe"/>).</summary>
    public static IReadOnlyList<string> SchreibeHtml(JsonObject d, string datei)
    {
        PruefeAusgabe(d);
        var name = Path.GetFileNameWithoutExtension(datei); var dir = Path.GetDirectoryName(Path.GetFullPath(datei))!;
        var bilder = Path.Combine(dir, name + "-bilder"); var res = new List<string>();
        var mitBild = Bloecke(d).Where(b => b.Typ == "bild" && VectorKit.DataUri(b.Bild) is not null).ToList();
        if (mitBild.Count > 0) Directory.CreateDirectory(bilder);
        foreach (var b in mitBild) { var f = Path.Combine(bilder, BildDatei(b)); AtomicFile.WriteAllBytes(f, VectorKit.DataUri(b.Bild)!); res.Add(f); }
        AtomicFile.WriteAllText(datei, Html(d, b => VectorKit.DataUri(b.Bild) is null ? null : Uri.EscapeDataString(name + "-bilder") + "/" + BildDatei(b)));
        res.Insert(0, datei);
        return res;
    }

    public static IReadOnlyList<string> Ziele(JsonObject d, string datei)
    {
        var name = Path.GetFileNameWithoutExtension(datei); var dir = Path.GetDirectoryName(Path.GetFullPath(datei))!;
        return [datei, .. Bloecke(d).Where(b => b.Typ == "bild" && VectorKit.DataUri(b.Bild) is not null).Select(b => Path.Combine(dir, name + "-bilder", BildDatei(b)))];
    }

    // ---------- E-Mail (.eml) ----------

    /// <summary>T-0820k (W1): Kopfwerte immer einzeilig – CR und LF werden zu Leerzeichen, sonst ließen sich eigene Kopfzeilen (Bcc: …) einschleusen.</summary>
    public static string Einzeilig(string? s) => Regex.Replace(s ?? "", @"[\r\n]+", " ").Trim();
    /// <summary>Kopfwert nach RFC 2047 (K10): kodierte Wörter höchstens 75 Zeichen, gefaltet; ASCII bleibt lesbar. <paramref name="used"/> = Länge des Feldnamens.</summary>
    static string Kopf(string s, int used) => MailMime.EncodeWord(Einzeilig(s), used);
    static string B64(byte[] b) => Convert.ToBase64String(b, Base64FormattingOptions.InsertLineBreaks);

    /// <summary>Entwurf als .eml (RFC 5322/2045): multipart/alternative aus Textfassung und HTML; mit Bildern das HTML in multipart/related mit Content-ID.
    /// „X-Unsent: 1“ öffnet ihn in Outlook/Thunderbird als Entwurf. Ohne Empfänger – den trägt die Person im Mailprogramm ein. Mit List-Unsubscribe.</summary>
    public static string Eml(JsonObject d, DateTimeOffset jetzt, string empfaenger = "")
    {
        PruefeAusgabe(d); // W2: kein „X-Unsent“-Entwurf ohne Abmeldelink, Absender oder Impressum
        var mail = Einzeilig(Feld(d, "absenderEmail"));
        if (!MailCenter.ValidEmail(mail)) throw new InvalidOperationException("Absender: gültige E-Mail-Adresse fehlt."); // W1
        var an = Einzeilig(empfaenger);
        if (an.Length > 0 && an.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault(a => !MailCenter.ValidEmail(a)) is { } falsch)
            throw new ArgumentException($"„{falsch}“ ist keine gültige E-Mail-Adresse.");
        var b1 = "trendo-alt-" + Guid.NewGuid().ToString("N")[..16]; var b2 = "trendo-rel-" + Guid.NewGuid().ToString("N")[..16];
        var bilder = Bloecke(d).Where(b => b.Typ == "bild" && VectorKit.DataUri(b.Bild) is not null).ToList();
        var html = Html(d, b => VectorKit.DataUri(b.Bild) is null ? null : "cid:" + ContentId(b));
        var von = Einzeilig(Feld(d, "absenderName")).Replace("\"", "'").Replace("\\", "/");
        var sb = new StringBuilder();
        sb.Append("X-Unsent: 1\r\n");
        sb.Append($"From: {(von.Length > 0 ? $"{(von.Any(c => c < 32 || c >= 127) ? Kopf(von, 6) : $"\"{von}\"")} " : "")}<{mail}>\r\n");
        if (an.Length > 0) sb.Append($"To: {an}\r\n");
        sb.Append($"Subject: {Kopf(Feld(d, "betreff"), 9)}\r\n");
        sb.Append($"Date: {jetzt.ToString("ddd, dd MMM yyyy HH:mm:ss ", System.Globalization.CultureInfo.InvariantCulture)}{(jetzt.Offset < TimeSpan.Zero ? "-" : "+")}{jetzt.Offset:hhmm}\r\n");
        sb.Append($"Message-ID: <{Guid.NewGuid():N}@newsletter.trendo>\r\n");
        if (Abmeldelink(d) is { } ab)
        {
            sb.Append($"List-Unsubscribe: <{Einzeilig(ab)}>\r\n");
            // K10: Abmelden mit einem Klick (RFC 8058) – nur mit https-Adresse; die Gegenstelle muss einen POST mit „List-Unsubscribe=One-Click“ annehmen.
            if (ab.StartsWith("https://", StringComparison.Ordinal)) sb.Append("List-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n");
        }
        sb.Append("MIME-Version: 1.0\r\n");
        sb.Append($"Content-Type: multipart/alternative; boundary=\"{b1}\"\r\n\r\n");
        sb.Append($"--{b1}\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{B64(Encoding.UTF8.GetBytes(Textfassung(d).Replace("\n", "\r\n")))}\r\n");
        if (bilder.Count == 0)
            sb.Append($"--{b1}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{B64(Encoding.UTF8.GetBytes(html))}\r\n");
        else
        {
            sb.Append($"--{b1}\r\nContent-Type: multipart/related; boundary=\"{b2}\"; type=\"text/html\"\r\n\r\n");
            sb.Append($"--{b2}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{B64(Encoding.UTF8.GetBytes(html))}\r\n");
            foreach (var b in bilder)
            {
                var typ = BildEndung(b.Bild) == ".png" ? "image/png" : "image/jpeg";
                sb.Append($"--{b2}\r\nContent-Type: {typ}; name=\"{BildDatei(b)}\"\r\nContent-Transfer-Encoding: base64\r\nContent-ID: <{ContentId(b)}>\r\nContent-Disposition: inline; filename=\"{BildDatei(b)}\"\r\n\r\n");
                sb.Append(B64(VectorKit.DataUri(b.Bild)!)).Append("\r\n");
            }
            sb.Append($"--{b2}--\r\n");
        }
        sb.Append($"--{b1}--\r\n");
        return sb.ToString();
    }

    // ---------- Beispiel und KI ----------

    public static JsonObject Beispiel()
    {
        var d = Neu();
        d["betreff"] = "Neu im Hofladen: Wintergemüse und Adventsmarkt";
        d["vorschau"] = "Was es jetzt frisch gibt – und unser Markt am 2. Advent.";
        d["absenderName"] = "Hofladen Muster"; d["absenderEmail"] = "post@example.org";
        d["abmeldung"] = "https://example.org/newsletter/abmelden";
        d["impressum"] = "Hofladen Muster, Inhaberin Erika Muster\nMusterweg 5, 12345 Musterstadt";
        Speichern(d, [
            NeuerBlock("kopf") with { Titel = "Neues aus dem Hofladen", Text = "Ausgabe Dezember" },
            NeuerBlock("text") with { Titel = "Frisch vom Feld", Text = "Hallo,\n\nab dieser Woche gibt es wieder Grünkohl, Pastinaken und Rote Bete aus eigenem Anbau.\nDie Äpfel lagern kühl und bleiben bis Februar knackig." },
            NeuerBlock("knopf") with { Knopf = "Zum Wochenangebot", Link = "https://example.org/angebot" },
            NeuerBlock("trenner"),
            NeuerBlock("spalten") with { Text = "Adventsmarkt\nSamstag, 14 bis 19 Uhr im Hof.", Text2 = "Öffnungszeiten\nDienstag bis Samstag, 9 bis 18 Uhr." },
        ]);
        return d;
    }

    /// <summary>KI-Prüfung: Absender, Abmeldelink, Impressum und Farben ändert nur die Person; Links der KI nur https/mailto.</summary>
    public static string? KiCheck(JsonObject vorher, JsonObject nachher)
    {
        foreach (var k in new[] { "absenderName", "absenderEmail", "abmeldung", "impressum", "farben" })
            if ((vorher[k]?.ToJsonString() ?? "") != (nachher[k]?.ToJsonString() ?? "")) return "Absender, Abmeldelink, Impressum und Farben ändert nur die Person selbst.";
        return null;
    }

    [GeneratedRegex(@"<script\b", RegexOptions.IgnoreCase)] private static partial Regex ScriptRx();
    /// <summary>Wächter für Tests: kein Skript, keine fremden Stylesheets.</summary>
    public static bool OhneSkript(string html) => !ScriptRx().IsMatch(html) && !html.Contains("<link", StringComparison.OrdinalIgnoreCase);
}
