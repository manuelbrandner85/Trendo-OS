using System.Globalization;
using System.Text;
using PdfSharp.Drawing;
using Trendo.Core.Business;

namespace Trendo.Core.Technik.Holz;

/// <summary>T-0823b: Ausgabe und Einlesen – Stückliste CSV (hin und zurück), Einkaufsliste CSV, Zuschnitt als DXF (R12, mm) und Werkstattmappe als PDF.</summary>
public static partial class Holz
{
    public static readonly string[] CsvKopf = ["Name", "Anzahl", "Länge", "Breite", "Dicke", "Material", "Art", "Maserung", "Kante lang 1", "Kante lang 2", "Kante kurz 1", "Kante kurz 2", "Gruppe"];

    public static string Csv(HolzProjekt p)
    {
        var sb = new StringBuilder(string.Join(';', CsvKopf.Select(BizJson.Csv))).Append("\r\n");
        string J(bool b) => b ? "ja" : "nein";
        foreach (var t in p.Teile)
            sb.AppendJoin(';', ExportZelle.Csv(t.Name), t.Anzahl, Mm2(t.L), Mm2(t.B), Mm2(t.D), ExportZelle.Csv(t.Material), t.Art == "leiste" ? "Leiste" : "Platte", FaserName(t.Faser), J(t.KanteL1), J(t.KanteL2), J(t.KanteB1), J(t.KanteB2), ExportZelle.Csv(t.Gruppe)).Append("\r\n");
        return sb.ToString();
    }
    static string Mm2(double v) => v.ToString("0.###", De);

    public static string EinkaufCsv(HolzProjekt p, ZuschnittPlan plan)
    {
        var sb = new StringBuilder("\"Was\";\"Menge\";\"Preis gesamt\";\"Art\"\r\n"); var e = Verbinden.Einkauf(p, plan);
        foreach (var z in e) sb.AppendJoin(';', ExportZelle.Csv(z.Was), ExportZelle.Csv(z.Menge), z.Preis.ToString("0.00", De), z.Art).Append("\r\n");
        return sb.Append("\"Summe\";\"\";").Append(e.Sum(z => z.Preis).ToString("0.00", De)).Append(";\r\n").ToString();
    }

    /// <summary>Stückliste aus CSV (Semikolon, Komma oder Tab; Kopfzeile nötig). Pflicht: Name, Länge, Breite, Dicke. Eine falsche Zeile bricht ab und nennt die Zeilennummer – nichts wird halb übernommen.</summary>
    public static List<HolzTeil> CsvLesen(string text)
    {
        var zeilen = Zeilen(text ?? "");
        if (zeilen.Count < 2) throw new InvalidDataException("Die Datei enthält keine Stückliste (Kopfzeile und mindestens ein Teil).");
        static string Norm(string s) => s.Trim().ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("(mm)", "").Trim();
        var kopf = zeilen[0].Felder.Select(Norm).ToList();
        int Sp(params string[] n) => kopf.FindIndex(n.Contains);
        int iN = Sp("name", "teil", "bezeichnung", "label"), iA = Sp("anzahl", "stueck", "menge", "quantity", "qty"), iL = Sp("laenge", "length"), iB = Sp("breite", "width"), iD = Sp("dicke", "staerke", "thickness"), iM = Sp("material"), iArt = Sp("art"), iF = Sp("maserung", "faser", "grain"),
            k1 = Sp("kante lang 1"), k2 = Sp("kante lang 2"), k3 = Sp("kante kurz 1"), k4 = Sp("kante kurz 2"), iG = Sp("gruppe");
        if (iN < 0 || iL < 0 || iB < 0 || iD < 0) throw new InvalidDataException("In der Kopfzeile fehlen Spalten. Nötig sind: Name, Länge, Breite, Dicke.");
        var r = new List<HolzTeil>();
        foreach (var (nr, f) in zeilen.Skip(1))
        {
            string F(int i) => i >= 0 && i < f.Count ? ExportZelle.Zurueck(f[i].Trim()) : "";
            double Z(int i, string was) { try { return Zahl(F(i), was); } catch (ArgumentException e) { throw new InvalidDataException($"Zeile {nr}: {e.Message}"); } }
            bool J(int i) => F(i).ToLowerInvariant() is "ja" or "x" or "1" or "yes";
            var anzahl = iA < 0 || F(iA).Length == 0 ? 1 : Z(iA, "Anzahl");
            if (anzahl != Math.Floor(anzahl) || anzahl is < 1 or > 500) throw new InvalidDataException($"Zeile {nr}: Anzahl muss eine ganze Zahl von 1 bis 500 sein.");
            var t = new HolzTeil
            {
                Id = BizJson.NewId("t"), Name = Kurz(F(iN)), Anzahl = (int)anzahl, L = Z(iL, "Länge"), B = Z(iB, "Breite"), D = Z(iD, "Dicke"), Material = Kurz(F(iM)), Gruppe = Kurz(F(iG)), Art = F(iArt).Equals("leiste", StringComparison.OrdinalIgnoreCase) ? "leiste" : "platte",
                Faser = Norm(F(iF)) switch { "egal" or "nein" or "none" or "no" => "egal", "quer" => "quer", _ => "laengs" }, KanteL1 = J(k1), KanteL2 = J(k2), KanteB1 = J(k3), KanteB2 = J(k4),
            };
            if (Problem(t) is { } g) throw new InvalidDataException($"Zeile {nr}: {g}");
            r.Add(t); if (r.Count > MaxTeile) throw new InvalidDataException($"Höchstens {MaxTeile} verschiedene Teile.");
        }
        return r;
    }
    static string Kurz(string s) => s.Length > 80 ? s[..80] : s;

    static List<(int Nr, List<string> Felder)> Zeilen(string text)
    {
        text = text.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n');
        var erste = text.Split('\n', 2)[0]; var tr = new[] { ';', '\t', ',' }.MaxBy(c => erste.Count(x => x == c));
        var r = new List<(int, List<string>)>(); var f = new List<string>(); var sb = new StringBuilder(); var q = false; int nr = 1, start = 1;
        void Ende() { f.Add(sb.ToString()); sb.Clear(); if (f.Any(x => x.Trim().Length > 0)) r.Add((start, f)); f = []; }
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i]; if (c == '\n') nr++;
            if (q) { if (c != '"') sb.Append(c); else if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; } else q = false; }
            else if (c == '"') q = true;
            else if (c == tr) { f.Add(sb.ToString()); sb.Clear(); }
            else if (c == '\n') { Ende(); start = nr; }
            else sb.Append(c);
        }
        if (q) throw new InvalidDataException("Die Datei ist unvollständig: Ein Anführungszeichen wird nicht geschlossen.");
        Ende(); return r;
    }

    /// <summary>Zuschnittplan als DXF R12 in Millimetern: jede Tafel mit Umriss, Teilen, Namen und Schnittlinien auf eigenen Ebenen, Tafeln untereinander.</summary>
    public static string Dxf(HolzProjekt p, ZuschnittPlan plan)
    {
        if (plan.Tafeln.Count == 0) throw new InvalidOperationException("Es gibt noch keinen Zuschnittplan. Leg erst Teile und passende Lagerware an.");
        var sb = new StringBuilder(); void G(int c, object v) => sb.Append(c).Append("\r\n").Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append("\r\n");
        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string T(string s) => new([.. s.Select(c => char.IsControl(c) ? ' ' : c)]);
        G(999, Cad.CadDxf.OwnMarker); G(0, "SECTION"); G(2, "HEADER"); G(9, "$ACADVER"); G(1, "AC1009"); G(9, "$INSUNITS"); G(70, 4); G(0, "ENDSEC");
        (string, int)[] ebenen = [("TAFEL", 8), ("TEILE", 7), ("SCHNITTE", 1), ("TEXT", 3)];
        G(0, "SECTION"); G(2, "TABLES"); G(0, "TABLE"); G(2, "LAYER"); G(70, ebenen.Length); foreach (var (n, c) in ebenen) { G(0, "LAYER"); G(2, n); G(70, 0); G(62, c); G(6, "CONTINUOUS"); } G(0, "ENDTAB"); G(0, "ENDSEC");
        G(0, "SECTION"); G(2, "ENTITIES");
        void Linie(string e, double x1, double y1, double x2, double y2) { G(0, "LINE"); G(8, e); G(10, N(x1)); G(20, N(y1)); G(30, 0); G(11, N(x2)); G(21, N(y2)); G(31, 0); }
        void Rahmen(string e, double x, double y, double w, double h) { Linie(e, x, y, x + w, y); Linie(e, x + w, y, x + w, y + h); Linie(e, x + w, y + h, x, y + h); Linie(e, x, y + h, x, y); }
        void Text(string s, double x, double y, double h) { G(0, "TEXT"); G(8, "TEXT"); G(10, N(x)); G(20, N(y)); G(30, 0); G(40, N(h)); G(1, T(s)); }
        double y0 = 0; var nr = 0;
        foreach (var t in plan.Tafeln)
        {
            nr++; y0 -= t.Lager.B;
            Rahmen("TAFEL", 0, y0, t.Lager.L, t.Lager.B); Text($"Tafel {nr}: {t.Lager.Name}", 0, y0 + t.Lager.B + 15, 30);
            foreach (var s in t.Stuecke) { Rahmen("TEILE", s.X, y0 + s.Y, s.W, s.H); Text($"{s.Name} {Mm(s.W)} x {Mm(s.H)}", s.X + 8, y0 + s.Y + s.H / 2, Math.Clamp(Math.Min(s.W / 18, s.H / 2), 5, 25)); }
            foreach (var c in Saege.Schnitte(p, t) ?? []) if (c.Senkrecht) Linie("SCHNITTE", c.Pos, y0 + c.Von, c.Pos, y0 + c.Bis); else Linie("SCHNITTE", c.Von, y0 + c.Pos, c.Bis, y0 + c.Pos);
            y0 -= 120;
        }
        G(0, "ENDSEC"); G(0, "EOF"); return sb.ToString();
    }

    /// <summary>Werkstattmappe: Ansichten mit Maßen, Stückliste, Zuschnitt mit Schnittfolge, Bohrmaße, Einkaufsliste und Quellen.</summary>
    public static byte[] Pdf(HolzProjekt p, ZuschnittPlan plan)
    {
        if (p.Teile.Count == 0) throw new InvalidOperationException("Das Werkstück hat noch keine Teile.");
        using var d = new BizPdf(p.Name, "") /* T-0826a: Trendo ist nicht der Autor */ { Footer = Hinweis };
        const double mm = 72 / 25.4; var stift = new XPen(BizPdf.Dark, 0.3 * mm); var hell = XColor.FromArgb(0xF3, 0xE8, 0xD2);
        d.Write(p.Name, 18, true); var (b, t, h) = Aussen(p); d.Write(b > 0 ? $"Außenmaß: Breite {Mm(b)}, Tiefe {Mm(t)}, Höhe {Mm(h)} mm" : "Teile ohne Aufbau", 10, c: BizPdf.Grey); d.Y += 4;
        var auf = Aufbau(p).Where(a => !a.Frei).ToList();
        if (auf.Count > 0)
        {
            double x0 = auf.Min(a => a.X), y0 = auf.Min(a => a.Y), z0 = auf.Min(a => a.Z); var m = Math.Min(Math.Min(150 / (b + t), 85 / h), 85 / Math.Max(h, t)); double oben = d.Y + 6, unten = oben + h * m, x1 = d.Left + 6, x2 = x1 + b * m + 18;
            void R(double x, double y, double w, double hh) => d.G.DrawRectangle(stift, new XSolidBrush(hell), x * mm, y * mm, w * mm, hh * mm);
            foreach (var a in auf.OrderByDescending(a => a.Y)) R(x1 + (a.X - x0) * m, unten - (a.Z - z0 + a.Dz) * m, a.Dx * m, a.Dz * m);
            foreach (var a in auf.OrderBy(a => a.X)) R(x2 + (a.Y - y0) * m, unten - (a.Z - z0 + a.Dz) * m, a.Dy * m, a.Dz * m);
            void Waag(double x, double w, double y, string s) { d.G.DrawLine(stift, x * mm, y * mm, (x + w) * mm, y * mm); foreach (var e in new[] { x, x + w }) d.G.DrawLine(stift, e * mm, (y - 1) * mm, e * mm, (y + 1) * mm); d.At(s, x, y + 1, Math.Max(w, 14), 8); }
            d.At("Vorderansicht", x1, oben - 6, 60, 9, true); d.At("Seitenansicht", x2, oben - 6, 60, 9, true);
            Waag(x1, b * m, unten + 4, Mm(b)); Waag(x2, t * m, unten + 4, Mm(t));
            d.G.DrawLine(stift, (x1 - 4) * mm, oben * mm, (x1 - 4) * mm, unten * mm); d.At(Mm(h), x1 - 6, oben - 4.5, 12, 8); d.Y = unten + 14;
        }
        d.Write("Stückliste (Fertigmaß in mm)", 13, true); d.Y += 2;
        d.Table(["Teil", "St.", "Länge", "Breite", "Dicke", "Material", "Maserung", "Kanten"], [36, 10, 18, 18, 14, 34, 18, 22], "lrrrrlll", p.Teile.Select(x => new[] { x.Name, x.Anzahl.ToString(De), Mm(x.L), Mm(x.B), Mm(x.D), x.Material, FaserName(x.Faser), KantenText(x) }));
        d.NewPage(); d.Write("Zuschnitt", 13, true); d.Write($"Sägeblatt {Mm(p.Saegeblatt)} mm, Besäumschnitt {Mm(p.Besaeumen)} mm je Rand, Nutzung {plan.Nutzung * 100:0} %", 9, c: BizPdf.Grey);
        foreach (var f in plan.Fehlend) d.Write("Fehlt: " + f, 10, true);
        var nr = 0;
        foreach (var tf in plan.Tafeln)
        {
            nr++; var m = Math.Min(168 / tf.Lager.L, 90 / tf.Lager.B); var hh = Math.Max(tf.Lager.B * m, 5); d.Need(hh + 22); d.Y += 3;
            d.Write($"Tafel {nr}: {tf.Lager.Name}, {Mm(tf.Lager.L)} × {Mm(tf.Lager.B)} mm, Nutzung {tf.Nutzung * 100:0} %", 10, true); d.Y += 1; var o = d.Y;
            d.G.DrawRectangle(stift, XBrushes.White, d.Left * mm, o * mm, tf.Lager.L * m * mm, hh * mm);
            foreach (var (s, i) in tf.Stuecke.Select((s, i) => (s, i)))
            {
                double x = d.Left + s.X * m, y = o + (tf.Lager.B - s.Y - s.H) * m, w = s.W * m, sh = Math.Max(s.H * m, tf.Lager.Art == "leiste" ? hh : 0); if (tf.Lager.Art == "leiste") y = o;
                d.G.DrawRectangle(stift, new XSolidBrush(hell), x * mm, y * mm, w * mm, sh * mm); if (w > 5 && sh > 3.5) d.At((i + 1).ToString(De), x + 0.7, y + 0.4, w, 7, true);
            }
            d.Y = o + hh + 2;
            d.Write("Teile: " + string.Join(" · ", tf.Stuecke.Select((s, i) => $"{i + 1} {s.Name} {Mm(s.W)} × {Mm(s.H)}")), 8);
            d.Write("Schnitte: " + string.Join(" · ", (Saege.Schnitte(p, tf) ?? []).Select(c => $"{c.Nr} {(c.Senkrecht ? "quer" : "längs")} bei {Mm(c.Pos)}")), 8, c: BizPdf.Grey);
        }
        var verb = p.Verbindungen.Where(v => p.Teile.Any(x => x.Id == v.TeilA) && p.Teile.Any(x => x.Id == v.TeilB)).ToList();
        if (verb.Count > 0)
        {
            d.Y += 5; d.Need(30); d.Write("Verbindungen (Bohrmaße in mm)", 13, true); d.Y += 2;
            d.Table(["Stoß", "Mittel", "Fläche Ø × tief", "Stirn Ø × tief", "Lochmitten ab Stoßanfang"], [38, 42, 26, 26, 38], "lllll", verb.Select(v => { var x = Verbinden.Rechnen(p, v); return new[] { $"{v.Name} ({v.Stoesse}×)", x.Mittel, $"{Mm(x.BohrerFlaeche)} × {Mm(x.TiefeFlaeche)}", $"{Mm(x.BohrerStirn)} × {Mm(x.TiefeStirn)}", string.Join(" / ", x.Positionen.Select(Mm)) }; }));
        }
        d.Y += 5; d.Need(30); d.Write("Einkaufsliste", 13, true); d.Y += 2; var e = Verbinden.Einkauf(p, plan);
        d.Table(["Was", "Menge", "Preis"], [110, 30, 30], "lrr", e.Select(z => new[] { z.Was, z.Menge, z.Preis > 0 ? BizJson.Euro(z.Preis) : "–" }).Append(["Summe der eingetragenen Preise", "", BizJson.Euro(e.Sum(z => z.Preis))]), boldRow: i => i == e.Count);
        d.Y += 5; d.Need(24); d.Write("Regeln und Quellen", 10, true); foreach (var (r, q) in Verbinden.Quellen) d.Write($"{r} Quelle: {q}.", 7.5, c: BizPdf.Grey);
        return d.ToBytes();
    }
}
