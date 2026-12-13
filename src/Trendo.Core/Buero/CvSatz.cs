using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Trendo.Core.Buero;

// T-0829a: ein Satz für Seite und PDF. Lebenslauf, Deckblatt und Anschreiben werden einmal in Millimetern gesetzt;
// die Arbeitsfläche zeigt genau diese Teile, das PDF zeichnet genau diese Teile – damit stimmen Umbruch und Seitenzahl überein.

/// <summary>Ein gesetztes Stück der Seite. <see cref="Art"/>: text, flaeche, linie (von X/Y um W/H), bild (füllt den Rahmen, Überstand wird beschnitten). Maße in mm.</summary>
public sealed record SatzTeil(string Art, double X, double Y, double W, double H)
{
    public string Text { get; init; } = "";
    public double Pt { get; init; }
    public bool Fett { get; init; }
    public bool Kursiv { get; init; }
    public string Farbe { get; init; } = "#222222";
    /// <summary>Deckkraft 0–1.</summary>
    public double Deckung { get; init; } = 1;
    public string Schrift { get; init; } = "Arial";
    /// <summary>Grundlinie der Schrift (mm vom oberen Blattrand).</summary>
    public double Basis { get; init; }
    /// <summary>Rechter Rand der Spalte – so breit darf ein Eingabefeld an dieser Stelle werden.</summary>
    public double Rand { get; init; }
    /// <summary>Zu welcher Angabe das Stück gehört, z. B. „person.name“ oder „st.s1.titel“; leer = nicht bearbeitbar.</summary>
    public string Feld { get; init; } = "";
    public string Datei { get; init; } = "";
    /// <summary>Linienstärke in mm.</summary>
    public double Dicke { get; init; }
}

/// <summary>Bearbeitbare Stelle einer Seite: alle Zeilen einer Angabe zusammen.</summary>
public sealed record SatzFeld(string Feld, double X, double Y, double W, double H, SatzTeil Erstes, string Text);

public sealed class SatzSeite
{
    public List<SatzTeil> Teile { get; } = [];

    public List<SatzFeld> Felder() =>
        [.. Teile.Where(t => t.Feld.Length > 0).GroupBy(t => t.Feld).Select(g =>
        {
            double x = g.Min(t => t.X), y = g.Min(t => t.Y);
            return new SatzFeld(g.Key, x, y, g.Max(t => t.X + t.W) - x, g.Max(t => t.Y + t.H) - y, g.First(), string.Join(" ", g.Select(t => t.Text)).Trim());
        })];
}

public sealed class Satz
{
    public string Titel { get; set; } = "";
    public string Autor { get; set; } = "";
    public List<SatzSeite> Seiten { get; } = [];
}

/// <summary>Zeichnet einen <see cref="Satz"/> als PDF (A4).</summary>
public static class SatzPdf
{
    const double Mm = 72 / 25.4;

    /// <summary>Schrift des Satzes; fehlt sie auf dem Gerät, gilt Arial – überall gleich, damit Messen, Anzeige und PDF zusammenpassen.</summary>
    public static XFont Font(string familie, double pt, bool fett = false, bool kursiv = false)
    {
        Sys.PdfTools.EnsureFonts();
        var st = (fett ? XFontStyleEx.Bold : XFontStyleEx.Regular) | (kursiv ? XFontStyleEx.Italic : XFontStyleEx.Regular);
        try { return new XFont(familie, pt, st); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException) { return new XFont("Arial", pt, st); }
    }

    /// <summary>Abstand Oberkante → Grundlinie in mm (wie <c>XStringFormats.TopLeft</c> rechnet).</summary>
    public static double Anstieg(XFont f)
    {
        var fam = f.FontFamily; var st = f.Style;
        return f.GetHeight() * fam.GetCellAscent(st) / Math.Max(1, fam.GetLineSpacing(st)) / Mm;
    }

    public static XColor Farbe(string hex, double deckung = 1)
    {
        var h = (hex ?? "").Trim().TrimStart('#');
        var v = h.Length == 6 && int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n) ? n : 0x1F5FA8;
        return XColor.FromArgb((int)Math.Round(Math.Clamp(deckung, 0, 1) * 255), (v >> 16) & 255, (v >> 8) & 255, v & 255);
    }

    public static int Write(Satz s, string path)
    {
        using var doc = new PdfDocument(); doc.Info.Title = s.Titel; doc.Info.Author = s.Autor;
        foreach (var seite in s.Seiten)
        {
            var p = doc.AddPage(); p.Width = XUnit.FromMillimeter(210); p.Height = XUnit.FromMillimeter(297);
            using var g = XGraphics.FromPdfPage(p);
            foreach (var t in seite.Teile)
                switch (t.Art)
                {
                    case "text" when t.Text.Length > 0: Sys.Schriftsatz.Zeichne(g, t.Text, Font(t.Schrift, t.Pt, t.Fett, t.Kursiv), new XSolidBrush(Farbe(t.Farbe, t.Deckung)), t.X * Mm, t.Basis * Mm); break;
                    case "flaeche": g.DrawRectangle(new XSolidBrush(Farbe(t.Farbe, t.Deckung)), t.X * Mm, t.Y * Mm, t.W * Mm, t.H * Mm); break;
                    case "linie": g.DrawLine(new XPen(Farbe(t.Farbe, t.Deckung), t.Dicke * Mm), t.X * Mm, t.Y * Mm, (t.X + t.W) * Mm, (t.Y + t.H) * Mm); break;
                    case "bild" when Dokumentdatei.Bild(t.Datei) is { } datei:
                        try
                        {
                            using var img = Sys.PdfOeffner.Bild(datei);
                            var k = Math.Max(t.W / img.PixelWidth, t.H / img.PixelHeight); double w = img.PixelWidth * k, h = img.PixelHeight * k;
                            var st = g.Save(); g.IntersectClip(new XRect(t.X * Mm, t.Y * Mm, t.W * Mm, t.H * Mm));
                            g.DrawImage(img, (t.X - (w - t.W) / 2) * Mm, (t.Y - (h - t.H) / 2) * Mm, w * Mm, h * Mm); g.Restore(st);
                        }
                        catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or NotSupportedException) { }
                        break;
                }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var rest = AtomicFile.Zwischen(path); doc.Save(rest.Path); SafeFile.Move(rest.Path, path);
        return s.Seiten.Count;
    }
}

/// <summary>Ein Abschnitt des Lebenslaufs: Reihenfolge = Platz in der Liste, <see cref="Aus"/> = steht nicht auf der Seite.
/// Feste Kennungen: profil, beruf, ausbildung, kenntnisse, sprachen, interessen; alles andere ist ein eigener Abschnitt mit <see cref="Text"/>.</summary>
public sealed class CvAbschnitt
{
    public string Id { get; set; } = "";
    /// <summary>Eigene Überschrift; leer = Standard in der Sprache des Lebenslaufs.</summary>
    public string Titel { get; set; } = "";
    public bool Aus { get; set; }
    /// <summary>Nur eigene Abschnitte: ein Absatz je Zeile, Zeilen mit „-“ werden Aufzählungen.</summary>
    public string Text { get; set; } = "";
}

/// <summary>Reihenfolge, Überschriften und Wörter des Lebenslaufs (Deutsch oder Englisch).</summary>
public static class CvTeile
{
    public static readonly string[] Fest = ["profil", "beruf", "ausbildung", "kenntnisse", "sprachen", "interessen"];
    static readonly Dictionary<string, (string De, string En)> W = new()
    {
        ["profil"] = ("Profil", "Profile"), ["beruf"] = ("Berufserfahrung", "Work Experience"), ["ausbildung"] = ("Ausbildung", "Education"), ["kenntnisse"] = ("Kenntnisse", "Skills"),
        ["sprachen"] = ("Sprachen", "Languages"), ["interessen"] = ("Interessen", "Interests"), ["kontakt"] = ("Kontakt", "Contact"), ["heute"] = ("heute", "present"), ["geboren"] = ("Geboren am ", "Date of birth: "),
        ["note"] = ("Note", "Grade"), ["lebenslauf"] = ("Lebenslauf", "Curriculum Vitae"), ["seite"] = ("Seite {0} von {1}", "Page {0} of {1}"), ["frei"] = ("Eigener Abschnitt", "Section"),
        ["A1"] = ("Anfänger", "Beginner"), ["A2"] = ("Grundkenntnisse", "Elementary"), ["B1"] = ("Gute Kenntnisse", "Intermediate"), ["B2"] = ("Sehr gute Kenntnisse", "Upper intermediate"),
        ["C1"] = ("Fließend", "Fluent"), ["C2"] = ("Verhandlungssicher", "Proficient"), ["MUTTERSPRACHE"] = ("Muttersprache", "Native speaker"),
    };
    public static bool Englisch(Lebenslauf cv) => cv.Sprache is "en";
    public static string Wort(Lebenslauf cv, string id) => W.TryGetValue(id, out var w) ? Englisch(cv) ? w.En : w.De : id;

    /// <summary>Alle Abschnitte in ihrer Reihenfolge. Fehlende feste Abschnitte (alte Datei) hängen in der gewohnten Reihenfolge hinten an.</summary>
    public static List<CvAbschnitt> Alle(Lebenslauf cv)
    {
        var l = (cv.Abschnitte ?? []).Where(a => a.Id.Length > 0).DistinctBy(a => a.Id).ToList();
        l.AddRange(Fest.Where(f => l.All(a => a.Id != f)).Select(f => new CvAbschnitt { Id = f }));
        return l;
    }
    public static bool IstFrei(string id) => !Fest.Contains(id);
    public static string Titel(Lebenslauf cv, CvAbschnitt a) => a.Titel.Trim().Length > 0 ? a.Titel.Trim() : Wort(cv, IstFrei(a.Id) ? "frei" : a.Id);
    public static bool Leer(Lebenslauf cv, CvAbschnitt a) => a.Id switch
    {
        "profil" => cv.Person.Profil.Trim().Length == 0, "beruf" => cv.Stationen.Count == 0, "ausbildung" => cv.Ausbildung.Count == 0, "kenntnisse" => cv.Kenntnisse.All(k => k.Trim().Length == 0),
        "sprachen" => cv.Sprachen.Count == 0, "interessen" => cv.Interessen.All(k => k.Trim().Length == 0), _ => a.Text.Trim().Length == 0 && a.Titel.Trim().Length == 0,
    };
    /// <summary>Was auf der Seite steht: eingeblendet und nicht leer.</summary>
    public static IEnumerable<CvAbschnitt> Sichtbar(Lebenslauf cv) => Alle(cv).Where(a => !a.Aus && !Leer(cv, a));

    public static void Verschieben(Lebenslauf cv, int von, int nach)
    {
        var l = Alle(cv); if (von < 0 || von >= l.Count) return;
        var a = l[von]; l.RemoveAt(von); l.Insert(Math.Clamp(nach, 0, l.Count), a); cv.Abschnitte = l;
    }
    public static void Aendern(Lebenslauf cv, string id, Action<CvAbschnitt> tun) { var l = Alle(cv); if (l.FirstOrDefault(a => a.Id == id) is { } a) { tun(a); cv.Abschnitte = l; } }
    public static string Neu(Lebenslauf cv, string titel, string text = "")
    {
        var l = Alle(cv); var n = 1; while (l.Any(a => a.Id == "frei" + n)) n++;
        l.Add(new CvAbschnitt { Id = "frei" + n, Titel = titel, Text = text }); cv.Abschnitte = l; return "frei" + n;
    }
    public static void Loeschen(Lebenslauf cv, string id) { if (!IstFrei(id)) return; var l = Alle(cv); l.RemoveAll(a => a.Id == id); cv.Abschnitte = l; }

    /// <summary>Stationen, wie sie auf der Seite stehen: neueste zuerst oder in der von Hand gezogenen Reihenfolge.</summary>
    public static List<CvStation> Stationen(Lebenslauf cv) => cv.StationenVonHand ? cv.Stationen : [.. cv.Stationen.OrderByDescending(s => CvDate.SortKey(s.Von, s.Bis))];
    public static List<CvAusbildung> Ausbildung(Lebenslauf cv) => cv.AusbildungVonHand ? cv.Ausbildung : [.. cv.Ausbildung.OrderByDescending(a => CvDate.SortKey(a.Von, a.Bis))];
    public static void StationVerschieben(Lebenslauf cv, int von, int nach) { var l = Stationen(cv).ToList(); if (Schieben(l, von, nach)) { cv.Stationen = l; cv.StationenVonHand = true; } }
    public static void AusbildungVerschieben(Lebenslauf cv, int von, int nach) { var l = Ausbildung(cv).ToList(); if (Schieben(l, von, nach)) { cv.Ausbildung = l; cv.AusbildungVonHand = true; } }
    static bool Schieben<T>(List<T> l, int von, int nach) { if (von < 0 || von >= l.Count || (nach = Math.Clamp(nach, 0, l.Count - 1)) == von) return false; var x = l[von]; l.RemoveAt(von); l.Insert(nach, x); return true; }

    public static (string Von, string Bis) Zeitraum(Lebenslauf cv, string von, string bis)
    {
        var sep = Englisch(cv) ? '/' : '.';
        var v = CvDate.Parse(von) is { } a ? CvDate.Text(a).Replace('.', sep) : von.Trim();
        var b = CvDate.IsOpen(bis) ? Wort(cv, "heute") : CvDate.Parse(bis, true) is { } e ? CvDate.Text(e).Replace('.', sep) : bis.Trim();
        return (v, b);
    }
    public static string Stufe(Lebenslauf cv, string s)
    {
        var k = s.Trim().ToUpperInvariant(); var w = Wort(cv, k);
        return k == "MUTTERSPRACHE" || w == k ? w : $"{w} ({s.Trim()})";
    }
    public static IEnumerable<(string Text, bool Punkt)> Zeilen(string t) =>
        (t ?? "").Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Select(l => l[0] is '-' or '•' or '*' ? (l[1..].Trim(), true) : (l, false)).Where(l => l.Item1.Length > 0);
}

/// <summary>Setzt Lebenslauf, Deckblatt und Anschreiben.</summary>
public static class CvSatz
{
    const double Mm = 72 / 25.4;
    const string Dunkel = "#222222", Grau = "#5C6B7A", Weiss = "#FFFFFF";

    /// <summary>Schriften zur Auswahl (fehlt eine auf dem Gerät, gilt Arial).</summary>
    public static readonly string[] Schriften = ["Arial", "Calibri", "Segoe UI", "Verdana", "Georgia", "Cambria", "Times New Roman"];

    /// <summary>Stift mit Seitenumbruch: gleiche Maße wie der bisherige PDF-Satz.</summary>
    sealed class Stift(Satz satz, Lebenslauf cv, double links, double rechts, double oben, double unten, double groesse)
    {
        public double Y, Links = links, Rechts = rechts, Oben = oben, Unten = unten, Groesse = groesse;
        public readonly double Zeile = 1.3 * (cv.Abstand > 0 ? Math.Clamp(cv.Abstand, 0.7, 1.6) : 1), Luft = cv.Abstand > 0 ? Math.Clamp(cv.Abstand, 0.7, 1.6) : 1;
        public readonly string Schrift = cv.Schrift.Trim().Length > 0 ? cv.Schrift.Trim() : "Arial", Akzent = Hex(cv.Akzent);
        public Action<SatzSeite>? NeueSeite;
        public SatzSeite S = null!;
        readonly Dictionary<(double, bool, bool), XFont> _f = [];
        readonly XGraphics _m = XGraphics.CreateMeasureContext(new XSize(595, 842), XGraphicsUnit.Point, XPageDirection.Downwards);
        public XFont F(double pt, bool fett = false, bool kursiv = false) => _f.TryGetValue((pt, fett, kursiv), out var f) ? f : _f[(pt, fett, kursiv)] = SatzPdf.Font(Schrift, pt, fett, kursiv);
        double Breite(string t, XFont f) => Sys.Schriftsatz.Breite(_m, t, f) / Mm;

        public void Seite() { S = new SatzSeite(); satz.Seiten.Add(S); NeueSeite?.Invoke(S); if (satz.Seiten.Count > 1) Y = Oben; }
        public void Platz(double mm) { if (Y + mm > Unten) Seite(); }
        public double ZH(double pt) => pt * 0.3528 * Zeile;

        /// <summary>Umbruch über mehrere Angaben hinweg: Text aus Stücken mit Feldbezug; je Zeile die Stücke mit Abstand vom Zeilenanfang.</summary>
        public List<List<(string T, string Feld, double X, double W)>> Brechen(IReadOnlyList<(string T, string Feld)> stuecke, XFont f, double breite)
        {
            stuecke = [.. stuecke.Select(x => (Sys.Schriftsatz.Setzbar(x.T), x.Feld))]; var s = string.Concat(stuecke.Select(x => x.T)); var wer = stuecke.SelectMany(x => Enumerable.Repeat(x.Feld, x.T.Length)).ToArray();
            var zeilen = new List<(int A, int B)>(); var p0 = 0;
            while (p0 <= s.Length)
            {
                var p1 = s.IndexOf('\n', p0); if (p1 < 0) p1 = s.Length;
                int a = p0, b = p0, i = p0;
                while (i <= p1 && p1 > p0)
                {
                    var e = s.IndexOf(' ', i, p1 - i); if (e < 0) e = p1;
                    if (b > a && Breite(s[a..e], f) > breite) { zeilen.Add((a, b)); a = i; b = e; }
                    else { if (b == a) a = i; b = e; }
                    // ein einzelnes Wort, das breiter ist als die Spalte (lange Adresse), mitten im Wort trennen
                    if (s.IndexOf(' ', a, b - a) < 0)
                        while (b - a > 1 && Sys.Schriftsatz.Passt(s, a, b, breite, x => Breite(x, f)) is var n && n < b) { zeilen.Add((a, n)); a = n; }
                    i = e + 1;
                }
                zeilen.Add((a, b)); p0 = p1 + 1;
            }
            var res = new List<List<(string, string, double, double)>>();
            foreach (var (a, b) in zeilen)
            {
                var z = new List<(string, string, double, double)>();
                for (var i = a; i < b;)
                {
                    var j = i + 1; while (j < b && wer[j] == wer[i]) j++;
                    var x = Breite(s[a..i], f); z.Add((s[i..j], wer[i], x, Breite(s[a..j], f) - x)); i = j;
                }
                if (z.Count == 0) z.Add(("", stuecke.FirstOrDefault(x => x.Feld.Length > 0).Feld ?? "", 0, Math.Min(40, breite)));
                res.Add(z);
            }
            return res;
        }

        public void Zeichne(List<(string T, string Feld, double X, double W)> zeile, double x, double y, double breite, double pt, bool fett = false, string farbe = Dunkel, bool kursiv = false, double deckung = 1)
        {
            var basis = y + SatzPdf.Anstieg(F(pt, fett, kursiv));
            foreach (var (ganz, feld, dx0, w0) in zeile)
            {
                var dx = dx0; var stuecke = Sys.Schriftsatz.Stuecke(ganz, Schrift);
                foreach (var (t, schrift) in stuecke)
                {
                    var w = stuecke.Count == 1 ? w0 : Breite(t, F(pt, fett, kursiv)); // je Stück eine Schrift: Bildschirm und PDF nehmen dieselbe Ersatzschrift
                    S.Teile.Add(new SatzTeil("text", x + dx, y, w, ZH(pt)) { Text = t, Pt = pt, Fett = fett, Kursiv = kursiv, Farbe = farbe, Deckung = deckung, Schrift = schrift, Basis = basis, Feld = feld, Rand = x + breite }); dx += w;
                }
            }
        }
        /// <summary>Text umbrechen und mit Seitenumbruch schreiben.</summary>
        public void Schreibe(IReadOnlyList<(string, string)> t, double x, double breite, double pt, bool fett = false, string farbe = Dunkel, bool kursiv = false)
        { foreach (var z in Brechen(t, F(pt, fett, kursiv), breite)) { Platz(ZH(pt)); Zeichne(z, x, Y, breite, pt, fett, farbe, kursiv); Y += ZH(pt); } }
        public void Schreibe(string t, string feld, double x, double breite, double pt, bool fett = false, string farbe = Dunkel, bool kursiv = false) => Schreibe([(t, feld)], x, breite, pt, fett, farbe, kursiv);
        public double Hoehe(IReadOnlyList<(string, string)> t, double breite, double pt, bool fett = false) => Brechen(t, F(pt, fett), breite).Count * ZH(pt);

        public void Ueberschrift(string t, string feld, double x, double breite)
        {
            var zeilen = Brechen([(t.ToUpperInvariant(), feld)], F(Groesse + 1.5, true), breite);
            Platz(ZH(Groesse + 3) + 6 + (Math.Min(zeilen.Count, 8) - 1) * ZH(Groesse + 1.5)); Y += 2.5 * Luft;
            foreach (var z in zeilen) { Platz(ZH(Groesse + 1.5)); Zeichne(z, x, Y, breite, Groesse + 1.5, true, Akzent); Y += ZH(Groesse + 1.5); }
            Y += 0.6; S.Teile.Add(new SatzTeil("linie", x, Y, breite, 0) { Farbe = Akzent, Dicke = 0.35 }); Y += 2;
        }
    }

    static string Hex(string h) { h = (h ?? "").Trim().TrimStart('#'); return h.Length == 6 && int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _) ? "#" + h.ToUpperInvariant() : "#1F5FA8"; }
    static List<(string, string)> Verbinden(string trenner, params (string T, string Feld)[] teile)
    {
        var l = new List<(string, string)>();
        foreach (var (t, f) in teile) { if (t.Trim().Length == 0) continue; if (l.Count > 0) l.Add((trenner, "")); l.Add((t.Trim(), f)); }
        return l;
    }
    /// <summary>Höhe zu Breite des Fotos; 0 = kein Foto auf der Seite. Wird der Pfad nicht geöffnet, bleibt der Platz frei: dort steht auf der Arbeitsfläche, warum (im PDF nie).</summary>
    static double Seitenverhaeltnis(string datei) => string.IsNullOrWhiteSpace(datei) ? 0 : Dokumentdatei.BildGrund(datei) is not null ? 4 / 3.0 : BildMass(datei) is { W: > 0 } m ? m.H / (double)m.W : 0;

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (DateTime Zeit, int W, int H)> Masse = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>T-0829a2: Pixelmaße eines Bildes, wie das PDF es liest; (0, 0) = fehlt oder nicht lesbar. Je Datei und Änderungszeit gemerkt, sonst würde jedes Neuzeichnen das ganze Foto lesen.</summary>
    public static (int W, int H) BildMass(string? pfad)
    {
        return Dokumentdatei.Bild(pfad) is { } datei ? BildMassGewaehlt(datei) : (0, 0);
    }

    /// <summary>Wie <see cref="BildMass"/> ohne Prüfung des Orts – nur für eine Datei, die die Person gerade selbst ausgewählt hat, nie für einen Pfad aus einem Dokument.</summary>
    public static (int W, int H) BildMassGewaehlt(string datei)
    {
        try
        {
            if (!File.Exists(datei)) return (0, 0);
            var zeit = File.GetLastWriteTimeUtc(datei); if (Masse.TryGetValue(datei, out var m) && m.Zeit == zeit) return (m.W, m.H);
            if (Masse.Count > 200) Masse.Clear();
            try { using var img = Sys.PdfOeffner.Bild(datei); m = (zeit, img.PixelWidth, img.PixelHeight); }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException or NotSupportedException or IndexOutOfRangeException) { m = (zeit, 0, 0); }
            Masse[datei] = m; return (m.W, m.H);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return (0, 0); }
    }

    /// <summary>Der ganze Lebenslauf, Seite für Seite.</summary>
    public static Satz Lebenslauf(Lebenslauf cv)
    {
        var p = cv.Person; var satz = new Satz { Titel = CvTeile.Wort(cv, "lebenslauf") + " " + p.Name.Trim(), Autor = p.Name.Trim() };
        var layout = CvPdf.Layouts.Any(l => l.Id == cv.Layout) ? cv.Layout : "klassisch";
        var eng = layout == "kompakt"; var modern = layout == "modern";
        var gr = (eng ? 9.0 : 10.0) + Math.Clamp(cv.Groesse, -2, 3);
        var s = modern ? new Stift(satz, cv, 78, 192, 16, 282, gr) : new Stift(satz, cv, 20, 190, eng ? 14 : 18, eng ? 284 : 280, gr);
        if (modern) s.NeueSeite = x => x.Teile.Add(new SatzTeil("flaeche", 0, 0, 64, 297) { Farbe = s.Akzent });
        s.Y = s.Oben; s.Seite();
        var sichtbar = CvTeile.Sichtbar(cv).ToList();

        // Kopf
        double fotoW = 0; var foto = Seitenverhaeltnis(p.Foto);
        if (foto > 0)
        {
            if (modern) s.S.Teile.Add(new SatzTeil("bild", 14, 14, 36, Math.Min(46, 36 * foto)) { Datei = p.Foto, Feld = "person.foto" });
            else { s.S.Teile.Add(new SatzTeil("bild", 158, s.Oben, 32, Math.Min(42, 32 * foto)) { Datei = p.Foto, Feld = "person.foto" }); fotoW = 36; }
        }
        var kopfW = s.Rechts - s.Links - fotoW;
        s.Schreibe(p.Name.Trim().Length > 0 ? p.Name.Trim() : CvTeile.Wort(cv, "lebenslauf"), "person.name", s.Links, kopfW, eng ? 20 : 24, true, modern ? "#1A1A1A" : s.Akzent);
        if (p.Titel.Trim().Length > 0) s.Schreibe(p.Titel.Trim(), "person.titel", s.Links, kopfW, gr + 3, false, Grau);
        (string T, string Feld)[] kontakt = [(p.Strasse, "person.strasse"), (p.Ort, "person.ort"), (p.Telefon, "person.telefon"), (p.Email, "person.email"), (p.Web, "person.web")];
        var geb = p.Geburtsdatum.Trim().Length > 0 ? new List<(string, string)> { (CvTeile.Wort(cv, "geboren"), ""), (p.Geburtsdatum.Trim(), "person.geb") } : null;
        if (!modern)
        {
            s.Y += 1; s.Schreibe(Verbinden("  ·  ", kontakt), s.Links, kopfW, gr - 0.5, false, Grau);
            if (geb is not null) s.Schreibe(geb, s.Links, kopfW, gr - 0.5, false, Grau);
            if (fotoW > 0) s.Y = Math.Max(s.Y, s.Oben + 44);
        }
        s.Y += eng ? 2 : 4;
        var breite = s.Rechts - s.Links; var datum = modern ? 0.0 : eng ? 30 : 36;

        void Eintrag(IReadOnlyList<(string, string)> zeit, IReadOnlyList<(string, string)> kopf, List<(string, string)> unter, string text, string textFeld)
        {
            var cx = s.Links + datum; var cw = breite - datum;
            var h = s.Hoehe(kopf, cw, gr, true) + (unter.Count > 0 ? s.Hoehe(unter, cw, gr - 0.5) : 0) + (modern && zeit.Count > 0 ? s.Hoehe(zeit, cw, gr - 1) : 0);
            var daten = !modern && zeit.Count > 0 ? s.Brechen(zeit, s.F(gr - 0.5), datum - 1) : []; var datenH = daten.Count * s.ZH(gr - 0.5);
            s.Platz(Math.Min(Math.Max(h, datenH) + 2, 200)); // höher als eine Seite: lieber hier anfangen als eine leere Seite lassen
            var blatt = s.S; var oberkante = s.Y;
            if (modern) { if (zeit.Count > 0) s.Schreibe(zeit, cx, cw, gr - 1, false, Grau); }
            else for (var i = 0; i < daten.Count && oberkante + (i + 1) * s.ZH(gr - 0.5) <= s.Unten; i++) s.Zeichne(daten[i], s.Links, oberkante + i * s.ZH(gr - 0.5), datum, gr - 0.5, false, Grau);
            s.Schreibe(kopf, cx, cw, gr, true);
            if (unter.Count > 0) s.Schreibe(unter, cx, cw, gr - 0.5, false, Grau, true);
            foreach (var (z, _) in CvTeile.Zeilen(text)) Punkt(z, textFeld, cx, cw);
            if (s.S == blatt) s.Y = Math.Max(s.Y, oberkante + datenH);
            s.Y += (eng ? 1.5 : 2.5) * s.Luft;
        }
        void Punkt(string z, string feld, double x, double w)
        {
            var zeilen = s.Brechen([(z, feld)], s.F(gr - 0.5), w - 3.5); var erste = true;
            foreach (var l in zeilen)
            {
                s.Platz(s.ZH(gr - 0.5));
                if (erste) s.Zeichne([("•", "", 0, 2)], x, s.Y, 3, gr - 0.5, false, s.Akzent);
                erste = false; s.Zeichne(l, x + 3.5, s.Y, w - 3.5, gr - 0.5); s.Y += s.ZH(gr - 0.5);
            }
        }

        foreach (var a in sichtbar)
        {
            if (modern && a.Id is "kenntnisse" or "sprachen" or "interessen" && modern) continue; // stehen in der Seitenleiste
            s.Ueberschrift(CvTeile.Titel(cv, a), "abschnitt." + a.Id, s.Links, breite);
            switch (a.Id)
            {
                case "profil": s.Schreibe(p.Profil.Trim().Replace("\r", ""), "person.profil", s.Links, breite, gr); break;
                case "beruf":
                    foreach (var x in CvTeile.Stationen(cv))
                    {
                        var (v, b) = CvTeile.Zeitraum(cv, x.Von, x.Bis); var f = "st." + x.Id + ".";
                        Eintrag(v.Length == 0 ? [(b, f + "bis")] : [(v, f + "von"), (" – ", ""), (b, f + "bis")], [(x.Titel.Trim(), f + "titel")], Verbinden(", ", (x.Firma, f + "firma"), (x.Ort, f + "ort")), x.Text, f + "text");
                    }
                    break;
                case "ausbildung":
                    foreach (var x in CvTeile.Ausbildung(cv))
                    {
                        var (v, b) = CvTeile.Zeitraum(cv, x.Von, x.Bis); var f = "ed." + x.Id + ".";
                        List<(string, string)> kopf = [(x.Abschluss.Trim(), f + "abschluss")];
                        if (x.Note.Trim().Length > 0) kopf.AddRange([($" ({CvTeile.Wort(cv, "note")} ", ""), (x.Note.Trim(), f + "note"), (")", "")]);
                        Eintrag(v.Length == 0 ? [(b, f + "bis")] : [(v, f + "von"), (" – ", ""), (b, f + "bis")], kopf, Verbinden(", ", (x.Einrichtung, f + "einrichtung"), (x.Ort, f + "ort")), x.Text, f + "text");
                    }
                    break;
                case "kenntnisse": s.Schreibe(string.Join("  ·  ", cv.Kenntnisse.Select(k => k.Trim()).Where(k => k.Length > 0)), "kenntnisse", s.Links, breite, gr); break;
                case "sprachen":
                    for (var i = 0; i < cv.Sprachen.Count; i++) Eintrag([(cv.Sprachen[i].Name.Trim(), $"lang.{i}.name")], [(CvTeile.Stufe(cv, cv.Sprachen[i].Stufe), $"lang.{i}.stufe")], [], "", "");
                    break;
                case "interessen": s.Schreibe(string.Join(", ", cv.Interessen.Select(k => k.Trim()).Where(k => k.Length > 0)), "interessen", s.Links, breite, gr); break;
                default:
                    foreach (var (z, punkt) in CvTeile.Zeilen(a.Text))
                        if (punkt) Punkt(z, "frei." + a.Id, s.Links, breite); else s.Schreibe(z, "frei." + a.Id, s.Links, breite, gr);
                    s.Y += 1;
                    break;
            }
        }
        if (cv.Unterschrift.Trim().Length > 0) { s.Y += 8; s.Platz(12); s.Schreibe(cv.Unterschrift.Trim(), "unterschrift", s.Links, breite, gr); }

        if (modern)
        {
            // Seitenleiste; was nicht passt, läuft auf der nächsten Seite weiter (früher wurde es abgeschnitten)
            var nr = 0; var y = foto > 0 ? 66.0 : 18.0;
            void Weiter(double h) { if (y + h <= 287) return; nr++; if (nr >= satz.Seiten.Count) s.Seite(); s.S = satz.Seiten[nr]; y = 18; }
            void Seite(string titel, string feld, IEnumerable<List<(string, string)>> zeilen)
            {
                var l = zeilen.Where(z => z.Any(t => t.Item1.Trim().Length > 0)).ToList(); if (l.Count == 0) return;
                s.S = satz.Seiten[nr]; Weiter(s.ZH(gr + 0.5) + 3 + s.ZH(gr - 1));
                foreach (var z in s.Brechen([(titel.ToUpperInvariant(), feld)], s.F(gr + 0.5, true), 44)) { Weiter(s.ZH(gr + 0.5)); s.Zeichne(z, 12, y, 44, gr + 0.5, true, Weiss); y += s.ZH(gr + 0.5); }
                y += 0.8; s.S.Teile.Add(new SatzTeil("linie", 12, y, 40, 0) { Farbe = Weiss, Deckung = 0.9, Dicke = 0.3 }); y += 2;
                foreach (var r in l) foreach (var z in s.Brechen(r, s.F(gr - 1), 42)) { Weiter(s.ZH(gr - 1)); s.Zeichne(z, 12, y, 46, gr - 1, false, Weiss, false, 0.94); y += s.ZH(gr - 1); }
                y += 4 * s.Luft;
            }
            Seite(CvTeile.Wort(cv, "kontakt"), "", [.. kontakt.Select(k => new List<(string, string)> { (k.T.Trim(), k.Feld) }), .. geb is null ? [] : new[] { geb }]);
            foreach (var a in sichtbar)
                switch (a.Id)
                {
                    case "kenntnisse": Seite(CvTeile.Titel(cv, a), "abschnitt.kenntnisse", cv.Kenntnisse.Select(k => new List<(string, string)> { (k.Trim(), "kenntnisse") })); break;
                    case "sprachen": Seite(CvTeile.Titel(cv, a), "abschnitt.sprachen", cv.Sprachen.Select((l, i) => new List<(string, string)> { (l.Name.Trim(), $"lang.{i}.name"), (" – ", ""), (CvTeile.Stufe(cv, l.Stufe), $"lang.{i}.stufe") })); break;
                    case "interessen": Seite(CvTeile.Titel(cv, a), "abschnitt.interessen", cv.Interessen.Select(k => new List<(string, string)> { (k.Trim(), "interessen") })); break;
                }
        }
        // Seitenzahlen ab zwei Seiten
        if (satz.Seiten.Count > 1)
            for (var i = 0; i < satz.Seiten.Count; i++)
            {
                s.S = satz.Seiten[i]; var t = string.Format(CultureInfo.InvariantCulture, CvTeile.Wort(cv, "seite"), i + 1, satz.Seiten.Count);
                var z = s.Brechen([(t, "")], s.F(8), 400)[0]; s.Zeichne(z, 200 - z[0].W, 289, 200, 8, false, Grau);
            }
        return satz;
    }

    /// <summary>Deckblatt der Mappe: „Bewerbung als …“, Firma, Foto, Name, Kontakt, Inhalt.</summary>
    public static Satz Deckblatt(Lebenslauf cv, CvStelle st, IReadOnlyList<string> inhalt)
    {
        var satz = new Satz { Titel = Anschreiben.Betreff(st), Autor = cv.Person.Name.Trim() }; var s = new Stift(satz, cv, 25, 185, 20, 280, 11); s.Seite(); var p = cv.Person;
        s.S.Teile.Add(new SatzTeil("flaeche", 0, 0, 210, 12) { Farbe = s.Akzent });
        void T(IReadOnlyList<(string, string)> t, double pt, bool fett, string farbe, double y) { s.Y = y; s.Schreibe(t, 25, 160, pt, fett, farbe); }
        T([("Bewerbung", "")], 30, true, s.Akzent, 70);
        T([("als ", ""), (st.Position.Trim().Length > 0 ? st.Position.Trim() : "[Stelle]", "job.position")], 18, false, Dunkel, 86);
        if (st.Firma.Trim().Length > 0) T([("bei ", ""), (st.Firma.Trim(), "job.firma")], 14, false, Grau, Math.Max(97, s.Y + 2));
        var foto = Seitenverhaeltnis(p.Foto);
        if (foto > 0) s.S.Teile.Add(new SatzTeil("bild", 25, 118, 50, Math.Min(65, 50 * foto)) { Datei = p.Foto, Feld = "person.foto" });
        var y = 200.0; T([(p.Name.Trim(), "person.name")], 14, true, Dunkel, y); y += 7;
        foreach (var (t, f) in new[] { (p.Strasse, "strasse"), (p.Ort, "ort"), (p.Telefon, "telefon"), (p.Email, "email") }) if (t.Trim().Length > 0) { T([(t.Trim(), "person." + f)], 10.5, false, Grau, y); y += 5.2; }
        y += 6; T([("Inhalt", "")], 11, true, Dunkel, y); y += 6;
        foreach (var l in inhalt) { T([("– " + l, "")], 10.5, false, Grau, y); y += 5.2; }
        return satz;
    }

    /// <summary>Das Anschreiben der Akte; ist noch keins geschrieben, der Entwurf.</summary>
    public static Satz Brief(BewerbungsAkte a, DateTime? datum = null) => Brief(a.Cv, a.Stelle, a.Anschreiben.Trim().Length > 0 ? a.Anschreiben : Anschreiben.Entwurf(a.Cv, a.Stelle), datum ?? DateTime.Today, a.EigeneAnrede);

    /// <summary>Das Anschreiben, gesetzt vom Brief-Kern (gleicher Code wie sein PDF), mit Feldbezug zu Person, Stelle und Brieftext.</summary>
    public static Satz Brief(Lebenslauf cv, CvStelle st, string text, DateTime datum, string? eigeneAnrede = null)
    {
        var d = Anschreiben.AlsBrief(cv, st, text, datum, eigeneAnrede); var satz = LetterPdf.Setzen(d); var p = cv.Person;
        var absender = new List<string>(); if (p.Name.Trim().Length > 0) absender.Add("person.name"); if (p.Strasse.Trim().Length > 0) absender.Add("person.strasse"); if (p.Ort.Trim().Length > 0) absender.Add("person.ort");
        var empf = new List<string>(); if (st.Firma.Trim().Length > 0) empf.Add("job.firma"); if (st.Ansprechpartner.Trim().Length > 0) empf.Add("job.kontakt"); if (st.Anschrift.Trim().Length > 0) empf.AddRange(Enumerable.Repeat("job.anschrift", st.Anschrift.Trim().Replace("\r", "").Split('\n').Length));
        foreach (var s in satz.Seiten)
            for (var i = 0; i < s.Teile.Count; i++)
            {
                var f = s.Teile[i].Feld; string N(List<string> l) => int.Parse(f[(f.IndexOf('.') + 1)..], CultureInfo.InvariantCulture) is var n && n < l.Count ? l[n] : "";
                s.Teile[i] = s.Teile[i] with { Feld = f.StartsWith("absender.", StringComparison.Ordinal) ? N(absender) : f.StartsWith("empfaenger.", StringComparison.Ordinal) ? N(empf) : f switch { "betreff" => "job.position", "anrede" => "brief.anrede", "text" => "brief.text", _ => "" } };
            }
        return satz;
    }
}

/// <summary>Angaben über ihren Feldnamen lesen und schreiben – für das Bearbeiten direkt auf der Seite.</summary>
public static class CvFeld
{
    static readonly Dictionary<string, (string Name, bool Mehrzeilig, Func<CvPerson, string> Lies, Action<CvPerson, string> Setz)> P = new()
    {
        ["name"] = ("Name", false, p => p.Name, (p, v) => p.Name = v), ["titel"] = ("Berufsbezeichnung", false, p => p.Titel, (p, v) => p.Titel = v), ["email"] = ("E-Mail", false, p => p.Email, (p, v) => p.Email = v),
        ["telefon"] = ("Telefon", false, p => p.Telefon, (p, v) => p.Telefon = v), ["strasse"] = ("Straße", false, p => p.Strasse, (p, v) => p.Strasse = v), ["ort"] = ("PLZ und Ort", false, p => p.Ort, (p, v) => p.Ort = v),
        ["web"] = ("Webseite", false, p => p.Web, (p, v) => p.Web = v), ["geb"] = ("Geburtsdatum", false, p => p.Geburtsdatum, (p, v) => p.Geburtsdatum = v), ["profil"] = ("Kurzprofil", true, p => p.Profil, (p, v) => p.Profil = v),
    };
    static readonly Dictionary<string, (string Name, bool Mehrzeilig, Func<CvStation, string> Lies, Action<CvStation, string> Setz)> S = new()
    {
        ["titel"] = ("Bezeichnung", false, x => x.Titel, (x, v) => x.Titel = v), ["firma"] = ("Firma", false, x => x.Firma, (x, v) => x.Firma = v), ["ort"] = ("Ort", false, x => x.Ort, (x, v) => x.Ort = v),
        ["von"] = ("Beginn (MM.JJJJ)", false, x => x.Von, (x, v) => x.Von = v), ["bis"] = ("Ende (MM.JJJJ, leer = heute)", false, x => x.Bis, (x, v) => x.Bis = v), ["text"] = ("Aufgaben, eine je Zeile", true, x => x.Text, (x, v) => x.Text = v),
    };
    static readonly Dictionary<string, (string Name, bool Mehrzeilig, Func<CvAusbildung, string> Lies, Action<CvAusbildung, string> Setz)> E = new()
    {
        ["abschluss"] = ("Abschluss", false, x => x.Abschluss, (x, v) => x.Abschluss = v), ["einrichtung"] = ("Einrichtung", false, x => x.Einrichtung, (x, v) => x.Einrichtung = v), ["ort"] = ("Ort", false, x => x.Ort, (x, v) => x.Ort = v),
        ["von"] = ("Beginn (MM.JJJJ)", false, x => x.Von, (x, v) => x.Von = v), ["bis"] = ("Ende (MM.JJJJ, leer = heute)", false, x => x.Bis, (x, v) => x.Bis = v), ["note"] = ("Note", false, x => x.Note, (x, v) => x.Note = v), ["text"] = ("Schwerpunkte, einer je Zeile", true, x => x.Text, (x, v) => x.Text = v),
    };
    static readonly Dictionary<string, (string Name, bool Mehrzeilig, Func<CvStelle, string> Lies, Action<CvStelle, string> Setz)> J = new()
    {
        ["position"] = ("Stelle", false, x => x.Position, (x, v) => x.Position = v), ["firma"] = ("Firma der Stelle", false, x => x.Firma, (x, v) => x.Firma = v), ["kontakt"] = ("Ansprechperson", false, x => x.Ansprechpartner, (x, v) => x.Ansprechpartner = v),
        ["anschrift"] = ("Anschrift der Firma", true, x => x.Anschrift, (x, v) => x.Anschrift = v),
    };
    /// <summary>Aufzählung trennen an Komma, Strichpunkt, Punkt in der Mitte und Zeilenende – aber nicht innerhalb von Klammern („Excel (VBA, Power Query)“). Eine Klammer, die in ihrer Zeile nicht schließt, zählt nicht.</summary>
    public static string[] Liste(string v)
    {
        var l = new List<string>(); var a = 0;
        for (var i = 0; i <= v.Length; i++)
        {
            if (i < v.Length && v[i] is '(' or '[' && Zu(v, i) is var z && z > 0) { i = z; continue; }
            if (i < v.Length && v[i] is not (',' or ';' or '\n' or '·')) continue;
            if (v[a..i].Trim() is { Length: > 0 } t) l.Add(t); a = i + 1;
        }
        return [.. l];
    }
    static int Zu(string v, int i)
    {
        char auf = v[i], zu = auf == '(' ? ')' : ']'; var tiefe = 0;
        for (; i < v.Length && v[i] != '\n'; i++) if (v[i] == auf) tiefe++; else if (v[i] == zu && --tiefe == 0) return i;
        return -1;
    }

    /// <summary>Anrede und Text des Anschreibens; steht noch keins da, gilt der Entwurf.</summary>
    public static (string Anrede, string Text) BriefTeile(BewerbungsAkte a)
    { var d = Anschreiben.AlsBrief(a.Cv, a.Stelle, a.Anschreiben.Trim().Length > 0 ? a.Anschreiben : Anschreiben.Entwurf(a.Cv, a.Stelle), DateTime.Today, a.EigeneAnrede); return (d.Salutation, d.Body); }

    /// <summary>Name für Anzeige und Vorlesen, ob mehrzeilig, aktueller Wert; null = Feld gibt es nicht (mehr).</summary>
    public static (string Name, bool Mehrzeilig, string Wert)? Lies(BewerbungsAkte a, string feld)
    {
        var t = feld.Split('.');
        switch (t[0])
        {
            case "person" when t.Length == 2 && P.TryGetValue(t[1], out var p): return (p.Name, p.Mehrzeilig, p.Lies(a.Cv.Person));
            case "job" when t.Length == 2 && J.TryGetValue(t[1], out var j): return (j.Name, j.Mehrzeilig, j.Lies(a.Stelle));
            case "st" when t.Length == 3 && S.TryGetValue(t[2], out var s) && a.Cv.Stationen.FirstOrDefault(x => x.Id == t[1]) is { } x: return (s.Name, s.Mehrzeilig, s.Lies(x));
            case "ed" when t.Length == 3 && E.TryGetValue(t[2], out var e) && a.Cv.Ausbildung.FirstOrDefault(y => y.Id == t[1]) is { } y: return (e.Name, e.Mehrzeilig, e.Lies(y));
            case "lang" when t.Length == 3 && int.TryParse(t[1], out var i) && i < a.Cv.Sprachen.Count: return t[2] == "name" ? ("Sprache", false, a.Cv.Sprachen[i].Name) : ("Sprachstufe", false, a.Cv.Sprachen[i].Stufe);
            case "kenntnisse": return ("Kenntnisse, durch Komma getrennt", true, string.Join(", ", a.Cv.Kenntnisse));
            case "interessen": return ("Interessen, durch Komma getrennt", true, string.Join(", ", a.Cv.Interessen));
            case "unterschrift": return ("Ort und Datum", false, a.Cv.Unterschrift);
            case "abschnitt" when t.Length == 2 && CvTeile.Alle(a.Cv).FirstOrDefault(z => z.Id == t[1]) is { } ab: return ("Überschrift", false, CvTeile.Titel(a.Cv, ab));
            case "frei" when t.Length == 2 && CvTeile.Alle(a.Cv).FirstOrDefault(z => z.Id == t[1]) is { } ab: return ("Text des Abschnitts", true, ab.Text);
            case "brief" when t.Length == 2: var (an, tx) = BriefTeile(a); return t[1] == "anrede" ? ("Anrede", false, an) : ("Brieftext", true, tx);
            default: return null;
        }
    }

    public static bool Setz(BewerbungsAkte a, string feld, string wert)
    {
        if (Lies(a, feld) is not { } alt || alt.Wert == wert) return false;
        var t = feld.Split('.'); if (!alt.Mehrzeilig) wert = wert.Replace("\r", "").Replace('\n', ' ');
        switch (t[0])
        {
            case "person": P[t[1]].Setz(a.Cv.Person, wert); break;
            case "job": J[t[1]].Setz(a.Stelle, wert); break;
            case "st": S[t[2]].Setz(a.Cv.Stationen.First(x => x.Id == t[1]), wert); break;
            case "ed": E[t[2]].Setz(a.Cv.Ausbildung.First(x => x.Id == t[1]), wert); break;
            case "lang": var l = a.Cv.Sprachen[int.Parse(t[1], CultureInfo.InvariantCulture)]; if (t[2] == "name") l.Name = wert; else l.Stufe = wert; break;
            case "kenntnisse": a.Cv.Kenntnisse = [.. Liste(wert)]; break;
            case "interessen": a.Cv.Interessen = [.. Liste(wert)]; break;
            case "unterschrift": a.Cv.Unterschrift = wert; break;
            case "abschnitt": CvTeile.Aendern(a.Cv, t[1], x => { x.Titel = ""; if (wert.Trim() != CvTeile.Titel(a.Cv, x)) x.Titel = wert.Trim(); }); break;
            case "frei": CvTeile.Aendern(a.Cv, t[1], x => x.Text = wert); break;
            case "brief":
                var (an, tx) = BriefTeile(a); if (t[1] == "anrede") { an = Anschreiben.AlsAnrede(wert); a.EigeneAnrede = an.Length == 0 || Anschreiben.AnredeVon(an) is not null ? null : an; } else tx = wert.Trim();
                a.Anschreiben = an + "\n\n" + tx; break;
        }
        return true;
    }

    /// <summary>Zu welchem Abschnitt der linken Leiste ein Feld gehört.</summary>
    public static string Abschnitt(string feld) => feld.Split('.') switch
    {
        ["person", "profil"] => "profil", ["person", ..] => "person", ["st", ..] => "beruf", ["ed", ..] => "ausbildung", ["lang", ..] => "sprachen", ["kenntnisse"] => "kenntnisse", ["interessen"] => "interessen",
        ["abschnitt", var id] => id, ["frei", var id] => id, ["unterschrift"] => "person", _ => "",
    };
}

/// <summary>Lebenslauf im offenen Format „JSON Resume“ (jsonresume.org, Schema 1.0.0) lesen und schreiben.</summary>
public static class JsonResume
{
    static string T(JsonNode? n, string k) => n is JsonObject o && o[k] is JsonValue v ? v.ToString().Trim() : "";
    static IEnumerable<JsonObject> L(JsonNode? n, string k) => (n as JsonObject)?[k] is JsonArray a ? a.OfType<JsonObject>() : [];
    static string Datum(string s) => s.Length >= 7 && int.TryParse(s[..4], out _) && s[4] == '-' ? $"{s[5..7]}.{s[..4]}" : s;
    static string Iso(string s, bool ende = false) => CvDate.IsOpen(s) ? "" : CvDate.Parse(s, ende) is { } m ? $"{m / 12:0000}-{m % 12 + 1:00}" : "";
    static string Punkte(JsonObject o) => string.Join("\n", new[] { T(o, "summary") }.Concat(o["highlights"] is JsonArray h ? h.Select(x => x?.ToString() ?? "") : []).Concat(o["courses"] is JsonArray c ? c.Select(x => x?.ToString() ?? "") : []).Select(x => x.Trim()).Where(x => x.Length > 0));
    static string Stufe(string s) => CvCheck.Stufen.FirstOrDefault(x => s.Contains(x, StringComparison.OrdinalIgnoreCase)) ?? s.ToLowerInvariant() switch
    {
        var x when x.Contains("native") || x.Contains("mutter") => "Muttersprache", var x when x.Contains("fluent") || x.Contains("fließend") || x.Contains("full professional") => "C1",
        var x when x.Contains("professional") || x.Contains("advanced") => "B2", var x when x.Contains("intermediate") || x.Contains("limited") => "B1", var x when x.Contains("element") || x.Contains("basic") || x.Contains("grund") => "A2",
        var x when x.Contains("beginner") || x.Contains("anfänger") => "A1", _ => "B1",
    };

    /// <summary>Längste einzelne Angabe und längste Liste beim Einlesen – weit über jedem echten Lebenslauf, aber so, dass das Setzen der Seiten flüssig bleibt.</summary>
    public const int MaxText = 20_000, MaxEintraege = 500;
    static void Grenzen(JsonNode? n, string wo)
    {
        if (n is JsonArray a) { if (a.Count > MaxEintraege) throw new InvalidDataException($"„{wo}“ hat zu viele Einträge ({a.Count}, höchstens {MaxEintraege}) – das ist kein üblicher Lebenslauf. Es wurde nichts eingelesen."); foreach (var x in a) Grenzen(x, wo); }
        else if (n is JsonObject o) foreach (var (k, v) in o) { if (k != "image") Grenzen(v, k); } // ein eingebettetes Foto wird nicht gelesen und darf lang sein
        else if (n is JsonValue w && w.GetValueKind() == JsonValueKind.String && w.ToString().Length is > MaxText and var l) throw new InvalidDataException($"Der Text bei „{wo}“ ist zu lang ({l} Zeichen, höchstens {MaxText}). Es wurde nichts eingelesen.");
    }

    public static Lebenslauf Lesen(string json)
    {
        JsonNode? n;
        try { n = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }); }
        catch (JsonException e)
        {
            var doppelt = false; try { using var _ = JsonDocument.Parse(json); doppelt = true; } catch (JsonException) { }
            throw new InvalidDataException(doppelt ? "In der Datei steht dieselbe Angabe doppelt" + (e.LineNumber is { } z ? $" (Zeile {z + 1})" : "") + " – Trendo weiß nicht, welche gilt. Bitte eine davon löschen und neu einlesen." : "Die Datei ist kein lesbares JSON. Erwartet wird ein Lebenslauf im Format „JSON Resume“.", e);
        }
        Grenzen(n, "");
        if (n is not JsonObject o || !new[] { "basics", "work", "education", "skills" }.Any(o.ContainsKey)) throw new InvalidDataException("Das ist kein Lebenslauf im Format „JSON Resume“ – „basics“, „work“ oder „education“ fehlen.");
        var b = o["basics"]; var ort = (b as JsonObject)?["location"];
        var cv = new Lebenslauf
        {
            Person = new() { Name = T(b, "name"), Titel = T(b, "label"), Email = T(b, "email"), Telefon = T(b, "phone"), Web = T(b, "url").Length > 0 ? T(b, "url") : T(b, "website"), Profil = T(b, "summary"),
                Strasse = T(ort, "address"), Ort = (T(ort, "postalCode") + " " + T(ort, "city")).Trim() },
            Interessen = [.. L(o, "interests").Select(x => T(x, "name")).Where(x => x.Length > 0)],
            Sprachen = [.. L(o, "languages").Select(x => new CvSprache { Name = T(x, "language"), Stufe = Stufe(T(x, "fluency")) })],
        };
        foreach (var x in L(o, "skills"))
        {
            var kw = x["keywords"] is JsonArray a ? a.Select(k => k?.ToString().Trim() ?? "").Where(k => k.Length > 0).ToList() : [];
            cv.Kenntnisse.AddRange(kw.Count > 0 ? kw : T(x, "name") is { Length: > 0 } nm ? [nm] : []);
        }
        cv.Kenntnisse = [.. cv.Kenntnisse.Distinct(StringComparer.OrdinalIgnoreCase)];
        void St(string art, string titel, string firma, JsonObject x) => cv.Stationen.Add(new() { Id = "s" + (cv.Stationen.Count + 1), Art = art, Titel = T(x, titel), Firma = T(x, firma).Length > 0 ? T(x, firma) : T(x, "company"), Ort = T(x, "location"), Von = Datum(T(x, "startDate")), Bis = Datum(T(x, "endDate")), Text = Punkte(x) });
        foreach (var x in L(o, "work")) St("beruf", "position", "name", x);
        foreach (var x in L(o, "volunteer")) St("ehrenamt", "position", "organization", x);
        foreach (var x in L(o, "education"))
            cv.Ausbildung.Add(new() { Id = "a" + (cv.Ausbildung.Count + 1), Abschluss = string.Join(" ", new[] { T(x, "studyType"), T(x, "area") }.Where(s => s.Length > 0)), Einrichtung = T(x, "institution"), Von = Datum(T(x, "startDate")), Bis = Datum(T(x, "endDate")), Note = T(x, "score").Length > 0 ? T(x, "score") : T(x, "gpa"), Text = Punkte(x) });
        void Frei(string titel, string art, Func<JsonObject, string> zeile) { var z = L(o, art).Select(zeile).Where(s => s.Trim(' ', ',').Length > 0).ToList(); if (z.Count > 0) CvTeile.Neu(cv, titel, string.Join("\n", z.Select(s => "- " + s))); }
        static string V(params string[] t) => string.Join(", ", t.Where(x => x.Length > 0));
        // Projekte mit „type“ (so schreibt Trendo eigene Abschnitte) kommen wieder unter ihre Überschrift
        foreach (var g in L(o, "projects").GroupBy(x => T(x, "type") is { Length: > 0 } t ? t : "Projekte"))
            if (string.Join("\n", g.Select(x => V(T(x, "name"), T(x, "description"))).Where(s => s.Length > 0).Select(s => "- " + s)) is { Length: > 0 } z) CvTeile.Neu(cv, g.Key, z);
        Frei("Auszeichnungen", "awards", x => V(T(x, "title"), T(x, "awarder"), Datum(T(x, "date"))));
        Frei("Zertifikate", "certificates", x => V(T(x, "name"), T(x, "issuer"), Datum(T(x, "date")))); Frei("Veröffentlichungen", "publications", x => V(T(x, "name"), T(x, "publisher"), Datum(T(x, "releaseDate")))); Frei("Referenzen", "references", x => V(T(x, "name"), T(x, "reference")));
        return cv;
    }

    public static string Schreiben(Lebenslauf cv)
    {
        var p = cv.Person; var plz = p.Ort.Trim().Split(' ', 2) is [var z, var c] && z.All(char.IsDigit) ? (z, c) : ("", p.Ort.Trim());
        JsonArray A(string t) => [.. CvTeile.Zeilen(t).Select(x => (JsonNode)x.Text)];
        JsonObject St(CvStation x, string firma) => new() { [firma] = x.Firma.Trim(), ["position"] = x.Titel.Trim(), ["location"] = x.Ort.Trim(), ["startDate"] = Iso(x.Von), ["endDate"] = Iso(x.Bis, true), ["highlights"] = A(x.Text) };
        var o = new JsonObject
        {
            ["$schema"] = "https://raw.githubusercontent.com/jsonresume/resume-schema/v1.0.0/schema.json",
            ["basics"] = new JsonObject { ["name"] = p.Name.Trim(), ["label"] = p.Titel.Trim(), ["email"] = p.Email.Trim(), ["phone"] = p.Telefon.Trim(), ["url"] = p.Web.Trim(), ["summary"] = p.Profil.Trim(), ["location"] = new JsonObject { ["address"] = p.Strasse.Trim(), ["postalCode"] = plz.Item1, ["city"] = plz.Item2 } },
            ["work"] = new JsonArray([.. cv.Stationen.Where(x => x.Art != "ehrenamt").Select(x => (JsonNode)St(x, "name"))]),
            ["volunteer"] = new JsonArray([.. cv.Stationen.Where(x => x.Art == "ehrenamt").Select(x => (JsonNode)St(x, "organization"))]),
            ["education"] = new JsonArray([.. cv.Ausbildung.Select(x => (JsonNode)new JsonObject { ["institution"] = x.Einrichtung.Trim(), ["area"] = x.Abschluss.Trim(), ["startDate"] = Iso(x.Von), ["endDate"] = Iso(x.Bis, true), ["score"] = x.Note.Trim(), ["courses"] = A(x.Text) })]),
            ["skills"] = new JsonArray([.. cv.Kenntnisse.Where(k => k.Trim().Length > 0).Select(k => (JsonNode)new JsonObject { ["name"] = k.Trim() })]),
            ["languages"] = new JsonArray([.. cv.Sprachen.Select(l => (JsonNode)new JsonObject { ["language"] = l.Name.Trim(), ["fluency"] = l.Stufe.Trim() })]),
            ["interests"] = new JsonArray([.. cv.Interessen.Select(i => (JsonNode)new JsonObject { ["name"] = i.Trim() })]),
            ["projects"] = new JsonArray([.. CvTeile.Alle(cv).Where(a => CvTeile.IstFrei(a.Id)).SelectMany(a => CvTeile.Zeilen(a.Text).Select(z => (JsonNode)new JsonObject { ["name"] = z.Text, ["type"] = CvTeile.Titel(cv, a) }))]),
        };
        // fehlende Daten gar nicht schreiben (leere Datumswerte sind im Schema ungültig)
        foreach (var x in new[] { "work", "volunteer", "education" }.SelectMany(k => o[k]!.AsArray())) foreach (var k in new[] { "startDate", "endDate" }) if (T(x, k).Length == 0) x!.AsObject().Remove(k);
        return o.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }
}
