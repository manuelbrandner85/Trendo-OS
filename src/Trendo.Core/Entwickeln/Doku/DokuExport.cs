using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;
using PdfSharp.Drawing;
using Trendo.Core.Business;

namespace Trendo.Core.Entwickeln.Doku;

/// <summary>T-0825c: Webseite mit Suche ohne Internet und PDF.</summary>
public static class DokuExport
{
    static readonly JsonSerializerOptions Sicher = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
    static string E(string t) => DokuMarkdown.E(t);
    static string Quelle(string n) { using var s = typeof(DokuExport).Assembly.GetManifestResourceStream("Trendo.Core.Doku." + n) ?? throw new InvalidOperationException($"Der Baustein {n} fehlt."); using var r = new StreamReader(s); return r.ReadToEnd().Replace("\r\n", "\n"); }
    static string Adresse(string p) => string.Join('/', p.Split('/').Select(x => x == ".." ? x : Uri.EscapeDataString(x)));
    static double Hell(string f) { double K(int i) { var c = Convert.ToInt32(f.Substring(i, 2), 16) / 255.0; return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4); } return .2126 * K(1) + .7152 * K(3) + .0722 * K(5); }
    /// <summary>Hellt oder dunkelt die Farbe, bis Text darin auf dem Grund mindestens 4,6 zu 1 Kontrast hat.</summary>
    public static string Lesbar(string farbe, string grund) { var g = Hell(grund); for (var k = 0; k <= 20; k++) { var ziel = g > .4 ? 0 : 255; var f = "#" + string.Concat(new[] { 1, 3, 5 }.Select(i => { var c = Convert.ToInt32(farbe.Substring(i, 2), 16); return ((int)Math.Round(c + (ziel - c) * k / 20.0)).ToString("X2"); })); var h = Hell(f); if ((Math.Max(h, g) + .05) / (Math.Min(h, g) + .05) >= 4.6) return f; } return g > .4 ? "#000000" : "#FFFFFF"; }

    /// <summary>Alle Dateien der Webseite. Nichts lädt aus dem Netz, HTML aus den Texten bleibt Text.</summary>
    public static List<(string Pfad, byte[] Daten)> Web(DkBuch b)
    {
        if (b.Seiten.Count == 0) throw new InvalidOperationException("Leg zuerst eine Seite an."); byte[] U(string t) => new UTF8Encoding(false).GetBytes(t); var r = new List<(string, byte[])>(); r.AddRange(b.Bilder.Select(x => (x.Datei, Convert.FromBase64String(x.Daten))));
        r.Add(("_doku/doku.css", U(Quelle("doku.css").Replace("__HELL__", Lesbar(b.Farbe, "#F4F3EF")).Replace("__DUNKEL__", Lesbar(b.Farbe, "#22242A"))))); r.Add(("_doku/doku.js", U(Quelle("doku.js")))); var staende = b.Versionen.Select(v => (v.Name, Ort: "versionen/" + DokuPlan.Slug(v.Name) + "/", v.Seiten)).Prepend((Name: b.Version, Ort: "", b.Seiten)).ToList(); var bilder = b.Bilder.Select(x => x.Datei).ToDictionary(x => x, StringComparer.OrdinalIgnoreCase);
        foreach (var st in staende)
        {
            var baum = DokuPlan.Baum(st.Seiten); if (baum.Count == 0) continue; var da = st.Seiten.ToDictionary(s => s.Datei, s => s.Datei, StringComparer.OrdinalIgnoreCase); var index = new JsonArray(); string Nach(string von, string datei) => Adresse(DokuPlan.Weg(st.Ort + von, st.Ort + DokuPlan.Html(datei)));
            foreach (var ((s, _), i) in baum.Select((x, i) => (x, i)))
            {
                var bl = DokuMarkdown.Lesen(s.Text); string? Ziel(DkSpan z) { if (DokuPlan.Aussen(z.Url)) return z.Art == "link" ? z.Url : null; if (DokuPlan.Ziel(s.Datei, z.Url) is not { } q) return null; if (z.Art == "bild") return bilder.TryGetValue(q.Datei, out var bi) ? Adresse(DokuPlan.Weg(st.Ort + s.Datei, bi)) : null; return da.TryGetValue(q.Datei, out var d) ? (d == s.Datei && q.Anker.Length > 0 ? "" : Nach(s.Datei, d)) + (q.Anker.Length > 0 ? "#" + Uri.EscapeDataString(q.Anker) : "") : null; }
                var wurzel = string.Concat(Enumerable.Repeat("../", (st.Ort + s.Datei).Count(c => c == '/'))); var hier = st.Ort.Length == 0 ? wurzel : wurzel + st.Ort; var nav = new StringBuilder(); var tief = -1; foreach (var (x, e) in baum) { if (e > tief) nav.Append("<ul>"); else { nav.Append("</li>"); for (; tief > e; tief--) nav.Append("</ul></li>"); } tief = e; nav.Append($"<li><a href=\"{E(Nach(s.Datei, x.Datei))}\"{(x == s ? " aria-current=\"page\"" : "")}>{E(x.Titel)}</a>"); } for (; tief >= 0; tief--) nav.Append("</li></ul>");
                var kopf = DokuMarkdown.Alle(bl).OfType<DkKopf>().Where(k => k.Ebene is 2 or 3).ToList(); var h1 = bl.OfType<DkKopf>().Any(k => k.Ebene == 1) ? "" : $"<h1>{E(s.Titel)}</h1>\n"; var version = staende.Count < 2 ? $"<p class=\"version\">Version {E(b.Version)}</p>" : $"<nav class=\"version\" aria-label=\"Versionen\">{string.Concat(staende.Select(v => $"<a href=\"{E(wurzel + v.Ort)}index.html\"{(v.Ort == st.Ort ? " aria-current=\"true\"" : "")}>Version {E(v.Name)}</a>"))}</nav>";
                var html = $"<!DOCTYPE html>\n<html lang=\"de\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'self' file:; style-src 'self' file:; img-src 'self' file: data:; base-uri 'none'; form-action 'none'\">\n<title>{E(s.Titel)} – {E(b.Name)}</title>\n<link rel=\"icon\" href=\"data:,\">\n<link rel=\"stylesheet\" href=\"{wurzel}_doku/doku.css\">\n</head>\n<body data-ort=\"{E(hier)}\">\n<a class=\"sprung\" href=\"#inhalt\">Zum Inhalt</a>\n<header><a class=\"name\" href=\"{E(hier)}index.html\">{E(b.Name)}</a><div class=\"suche\" hidden><label for=\"suche\">Suchen</label><input id=\"suche\" type=\"search\" autocomplete=\"off\" aria-describedby=\"stand\"><p id=\"stand\" role=\"status\"></p><ul id=\"treffer\"></ul></div></header>\n<div class=\"seite\">\n<details class=\"menue\" open><summary>Inhalt</summary>{version}<nav aria-label=\"Seiten\">{nav}</nav></details>\n<main id=\"inhalt\" tabindex=\"-1\">\n{(st.Ort.Length > 0 ? $"<p class=\"alt\">Das ist die ältere Version {E(st.Name)}.</p>\n" : "")}{h1}{DokuMarkdown.Html(bl, Ziel)}<nav class=\"weiter\" aria-label=\"Blättern\">{(i > 0 ? $"<a href=\"{E(Nach(s.Datei, baum[i - 1].Seite.Datei))}\">Zurück: {E(baum[i - 1].Seite.Titel)}</a>" : "<span></span>")}{(i < baum.Count - 1 ? $"<a href=\"{E(Nach(s.Datei, baum[i + 1].Seite.Datei))}\">Weiter: {E(baum[i + 1].Seite.Titel)}</a>" : "")}</nav>\n</main>\n{(kopf.Count > 1 ? $"<nav class=\"auf\" aria-label=\"Auf dieser Seite\"><p>Auf dieser Seite</p><ul>{string.Concat(kopf.Select(k => $"<li class=\"e{k.Ebene}\"><a href=\"#{E(Uri.EscapeDataString(k.Anker))}\">{E(DokuMarkdown.Nur(k.Text))}</a></li>"))}</ul></nav>\n" : "")}</div>\n<script src=\"{E(hier)}suche.js\"></script>\n<script src=\"{wurzel}_doku/doku.js\"></script>\n</body>\n</html>\n";
                r.Add((st.Ort + DokuPlan.Html(s.Datei), U(html))); var text = DokuMarkdown.Klartext(bl).Replace('\n', ' '); index.Add((JsonNode)new JsonObject { ["t"] = s.Titel, ["u"] = Adresse(DokuPlan.Html(s.Datei)), ["k"] = string.Join(" ", kopf.Select(k => DokuMarkdown.Nur(k.Text))), ["x"] = text.Length > 60_000 ? text[..(char.IsHighSurrogate(text[59_999]) ? 59_999 : 60_000)] : text });
            }
            r.Add((st.Ort + "suche.js", U("window.DOKU = " + index.ToJsonString(Sicher) + ";\n"))); if (!da.ContainsKey("index.md")) { var erste = E(Adresse(DokuPlan.Html(baum[0].Seite.Datei))); r.Add((st.Ort + "index.html", U($"<!DOCTYPE html>\n<html lang=\"de\"><head><meta charset=\"utf-8\"><meta http-equiv=\"refresh\" content=\"0; url={erste}\"><title>{E(b.Name)}</title></head><body><a href=\"{erste}\">Zur Dokumentation</a></body></html>\n"))); }
        }
        return r.GroupBy(x => x.Item1.ToLowerInvariant()).FirstOrDefault(g => g.Count() > 1) is { } d ? throw new InvalidOperationException($"„{d.First().Item1}“ entsteht doppelt. Benenn eine Seite um.") : r;
    }

    // ---------------- PDF ----------------

    const double Mm = 72 / 25.4;
    sealed record Stueck(string Text, XFont Schrift, XColor Farbe, double Breite);
    /// <summary>A4 mit Deckblatt, Inhalt mit Seitenzahlen, Code und Tabellen. Bilder: PNG und JPG.</summary>
    public static byte[] Pdf(DkBuch b)
    {
        if (b.Seiten.Count == 0) throw new InvalidOperationException("Leg zuerst eine Seite an."); var baum = DokuPlan.Baum(b.Seiten); var start = new int[baum.Count]; Satz(b, baum, start).ToBytes(); return Satz(b, baum, start).ToBytes(); // erster Durchgang misst die Seitenzahlen
    }
    static BizPdf Satz(DkBuch b, List<(DkSeite Seite, int Ebene)> baum, int[] start)
    {
        var p = new BizPdf(b.Name, "") { Footer = b.Name + ", Version " + b.Version }; var nr = 1; p.OnNewPage = _ => nr++; var farbe = Lesbar(b.Farbe, "#FFFFFF"); p.Accent = XColor.FromArgb(Convert.ToInt32(farbe[1..], 16) | unchecked((int)0xFF000000)); p.Y = 90; p.Write(b.Name, 28, true); p.Y += 4; p.Write("Version " + b.Version, 13, false, BizPdf.Grey); p.NewPage(); p.Write("Inhalt", 18, true); p.Y += 4;
        foreach (var ((s, e), i) in baum.Select((x, i) => (x, i))) { p.Need(6); var x = p.Left + e * 5; var t = s.Titel; while (t.Length > 4 && p.Wrap(t, BizPdf.F(10.5), p.Right - x - 16).Count > 1) t = t[..^2].TrimEnd('…') + "…"; p.At(t, x, p.Y, p.Right - x - 14, 10.5); p.At(start[i].ToString(System.Globalization.CultureInfo.InvariantCulture), p.Right - 12, p.Y, 12, 10.5, false, BizPdf.Grey, XStringFormats.TopRight); p.Y += 6; }
        var bilder = b.Bilder.ToDictionary(x => x.Datei, StringComparer.OrdinalIgnoreCase); foreach (var ((s, _), i) in baum.Select((x, i) => (x, i))) { p.NewPage(); start[i] = nr; var l = DokuMarkdown.Lesen(s.Text); if (!l.OfType<DkKopf>().Any(k => k.Ebene == 1)) { p.Write(s.Titel, 20, true, p.Accent); p.Y += 3; } Setzen(p, l, s.Datei, bilder, p.Left); } return p;
    }
    /// <summary>T-0825i: Zeichen, für die im PDF nur ein leeres Kästchen stünde, zum Beispiel Emoji. Text steht in Arial, Code in Consolas.</summary>
    public static List<string> OhneZeichen(DkBuch b)
    {
        var r = new List<string>(); void Pruef(string schrift, string t)
        {
            foreach (var z in t.EnumerateRunes()) if (z.Value > 126 && Rune.GetUnicodeCategory(z) is not (System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.Control or System.Globalization.UnicodeCategory.SpaceSeparator) && z.Value is not (>= 0xFE00 and <= 0xFE0F) && !Sys.PdfTools.HatZeichen(schrift, z.Value) && !r.Contains(z.ToString())) r.Add(z.ToString());
        }
        Pruef("Arial", b.Name + b.Version); foreach (var s in b.Seiten)
        {
            Pruef("Arial", s.Titel); if (System.Text.Ascii.IsValid(s.Text)) continue;
            foreach (var x in DokuMarkdown.Alle(DokuMarkdown.Lesen(s.Text))) if (x is DkCode c) Pruef("Consolas", c.Text); else if (x is DkHinweis h) Pruef("Arial", h.Titel); else if (x is DkAbsatz a) foreach (var t in DokuMarkdown.Tief(DokuMarkdown.Innen(a.Text)).Where(t => t.Art is "text" or "code")) Pruef(t.Art == "code" ? "Consolas" : "Arial", t.Text); else foreach (var t in DokuMarkdown.Texte(x)) Pruef("Arial", DokuMarkdown.Nur(t));
        }
        return r;
    }
    static XFont Fest(double pt) => new("Consolas", pt);
    static XFont Schnitt(double pt, bool fett, bool kursiv) => new("Arial", pt, (fett ? XFontStyleEx.Bold : 0) | (kursiv ? XFontStyleEx.Italic : 0));
    static void Setzen(BizPdf p, IEnumerable<DkBlock> l, string datei, Dictionary<string, DkBild> bilder, double x)
    {
        void Rein(IEnumerable<DkBlock> innen, double ein) => Setzen(p, innen, datei, bilder, Math.Min(x + ein, p.Right - 60)); foreach (var b in l) switch (b)
            {
                case DkKopf k: var pt = k.Ebene switch { 1 => 20.0, 2 => 15, 3 => 12.5, _ => 11 }; p.Y += k.Ebene == 1 ? 0 : 3; p.Need(18); p.Write(DokuMarkdown.Nur(k.Text), pt, true, k.Ebene == 1 ? p.Accent : BizPdf.Dark, x, p.Right - x); p.Y += 2; break;
                case DkAbsatz a: Fluss(p, a.Text, x, datei, bilder); p.Y += 2.2; break;
                case DkListe li: foreach (var (q, i) in li.Punkte.Select((q, i) => (q, i))) { p.Need(6); p.At(li.Geordnet ? $"{li.Start + i}." : "•", x, p.Y, 8); var y = p.Y; Rein(q, li.Geordnet ? 7 : 5); if (p.Y <= y && q.Count == 0) p.Y += 5; p.Y -= q.Count > 0 ? 1 : 0; } p.Y += 1.6; break;
                case DkTabelle t: var n = t.Kopf.Count; var alt = p.Left; p.Left = x; p.Need(16); p.Table([.. t.Kopf.Select(Umbruch)], [.. Enumerable.Repeat((p.Right - x) / n, n)], new string('l', n), t.Zeilen.Select(z => z.Select(Umbruch).ToArray()), n > 6 ? 7 : 9); p.Left = alt; p.Y += 3; string Umbruch(string c) => Brechen(DokuMarkdown.Nur(c), Math.Max(6, (int)(90 / n))); break;
                case DkCode c: p.Y += 1; foreach (var z in c.Text.Split('\n')) foreach (var teil in z.Length == 0 ? [""] : Stuecke(z, Math.Max(20, (int)((p.Right - x - 4) / 1.65)))) { p.Need(4.4); p.Box(x, p.Y, p.Right - x, 4.45, XColor.FromArgb(0xF2, 0xF2, 0xEF)); var cx = x + 2; foreach (var tk in CodeColors.Tokens(c.Sprache, teil)) { p.G.DrawString(tk.Text, Fest(8.5), new XSolidBrush(tk.Kind switch { CodeColors.Kind.Keyword or CodeColors.Kind.Tag => XColor.FromArgb(0x7A, 0x3E, 0x9D), CodeColors.Kind.String => XColor.FromArgb(0x2E, 0x6B, 0x34), CodeColors.Kind.Comment => XColor.FromArgb(0x5F, 0x64, 0x6B), CodeColors.Kind.Number => XColor.FromArgb(0x9A, 0x48, 0x00), _ => BizPdf.Dark }), cx * Mm, (p.Y + 0.4) * Mm, XStringFormats.TopLeft); cx += tk.Text.Length * 8.5 * 0.55 / Mm; } p.Y += 4.4; } p.Y += 3; break;
                case DkHinweis h: p.Need(14); p.Box(x, p.Y, 1.2, 5, p.Accent); p.Write(h.Titel, 10, true, p.Accent, x + 4, p.Right - x - 4); p.Y += 0.8; Rein(h.Inhalt, 4); p.Y += 1; break;
                case DkZitat z2: Rein(z2.Inhalt, 6); break;
                case DkLinie: p.Need(6); p.Y += 2; p.Rule(); p.Y += 3; break;
            }
    }
    static IEnumerable<string> Stuecke(string z, int n) { for (var i = 0; i < z.Length;) { var k = Math.Min(n, z.Length - i); if (i + k < z.Length && char.IsHighSurrogate(z[i + k - 1])) k--; yield return z.Substring(i, k); i += k; } }
    static string Brechen(string t, int n) => string.Join(' ', t.Split(' ').SelectMany(w => w.Length > n ? Stuecke(w, n) : [w]));
    /// <summary>Fließtext mit fett, kursiv und Code in einer Zeile; Bilder stehen allein.</summary>
    static void Fluss(BizPdf p, string text, double x, string datei, Dictionary<string, DkBild> bilder)
    {
        var zeile = new List<Stueck>(); double b = 0, w = (p.Right - x) * Mm; void Raus() { if (zeile.Count == 0) return; p.Need(5.2); var cx = x * Mm; foreach (var s in zeile) { p.G.DrawString(s.Text, s.Schrift, new XSolidBrush(s.Farbe), cx, p.Y * Mm, XStringFormats.TopLeft); cx += s.Breite; } zeile.Clear(); b = 0; p.Y += 5; }
        void Wort(string t, XFont f, XColor c) { foreach (var (q, i) in t.Split('\v').Select((q, i) => (q, i))) { if (i > 0) Raus(); foreach (var r in System.Text.RegularExpressions.Regex.Matches(q, @" +|[^ ]+").SelectMany(m => Stuecke(m.Value, 60))) { var br = p.G.MeasureString(r, f, XStringFormats.TopLeft).Width; if (r.Trim().Length == 0 && br < 0.1) br = f.Size * .28 * r.Length; if (b + br > w && zeile.Count > 0) Raus(); if (zeile.Count == 0 && r.Trim().Length == 0) continue; zeile.Add(new(r, f, c, br)); b += br; } } }
        void Geh(IEnumerable<DkSpan> l, bool fett, bool kursiv, bool link)
        {
            foreach (var s in l) if (s.Art == "bild") { Raus(); Bild(s); } else if (s.Art == "code") Wort(s.Text, Fest(9.5), XColor.FromArgb(0x6A, 0x35, 0x12)); else if (s.Art == "text") Wort(s.Text, Schnitt(10.5, fett, kursiv), link ? p.Accent : BizPdf.Dark); else { Geh(s.Kinder, fett || s.Art == "fett", kursiv || s.Art == "kursiv", link || s.Art == "link"); if (s.Art == "link" && DokuPlan.Aussen(s.Url) && s.Text != s.Url) Wort($" ({s.Url})", Schnitt(8.5, false, false), BizPdf.Grey); }
        }
        void Bild(DkSpan s)
        {
            if (DokuPlan.Ziel(datei, s.Url) is { } z && bilder.TryGetValue(z.Datei, out var d) && Path.GetExtension(d.Datei).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" && Convert.FromBase64String(d.Daten) is var roh && DokuPlan.BildZeigbar(roh))
                try { using var m = new MemoryStream(roh); using var i = Sys.PdfOeffner.Bild(m); double br = Math.Min(p.Right - x, i.PixelWidth * 25.4 / 120), h = br * i.PixelHeight / i.PixelWidth; if (h > 200) (br, h) = (br * 200 / h, 200); p.Need(h + 2); p.G.DrawImage(i, x * Mm, p.Y * Mm, br * Mm, h * Mm); p.Y += h + 2; return; } catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException or NotSupportedException or IndexOutOfRangeException) { Wort($"[Bild nicht lesbar: {s.Text}]", Schnitt(10, false, true), BizPdf.Grey); Raus(); return; }
            Wort($"[Bild: {(s.Text.Length > 0 ? s.Text : s.Url)}]", Schnitt(10, false, true), BizPdf.Grey); Raus();
        }
        Geh(DokuMarkdown.Innen(text), false, false, false); Raus();
    }
}
