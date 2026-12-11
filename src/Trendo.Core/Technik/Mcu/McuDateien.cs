using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using PdfSharp.Drawing;
using Trendo.Core.Business;

namespace Trendo.Core.Technik.Mcu;

public static partial class Mcu
{
    public const string ProjektDatei = "trendo-projekt.json";
    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.-]{0,60}\.(h|hpp|c|cpp|ino)\z", RegexOptions.CultureInvariant)] private static partial Regex NebenDatei();

    /// <summary>Name für Ordner und .ino: Arduino erlaubt nur Buchstaben, Ziffern, „_“, „-“ und „.“, beides muss gleich heißen.</summary>
    public static string SketchName(string? titel)
    {
        var s = (titel ?? "").Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss").Replace("Ä", "Ae").Replace("Ö", "Oe").Replace("Ü", "Ue");
        s = new string([.. s.Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_')]).Trim('_'); while (s.Contains("__", StringComparison.Ordinal)) s = s.Replace("__", "_");
        if (s.Length == 0) s = "Sketch"; if (char.IsDigit(s[0]) || Regex.IsMatch(s, @"^(con|prn|aux|nul|com\d|lpt\d)$", RegexOptions.IgnoreCase)) s = "Sketch_" + s; return s.Length > 50 ? s[..50] : s;
    }

    /// <summary>Dateien des Arduino-Ordners. Zugangsdaten bleiben leer, Notizen kommen nicht mit.</summary>
    public static List<(string Name, string Inhalt)> Ordner(McuProjekt p, string name)
    {
        var code = McuGeheim.Saeubern(p.Code.Length > 0 ? p.Code : Sketch(p)).Code;
        var o = Json(p); o.Remove("code"); o.Remove("notiz");
        var r = new List<(string, string)> { (name + ".ino", code), (ProjektDatei, o.ToJsonString(new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })) };
        if (McuGeheim.Braucht(code)) r.Add((McuGeheim.Datei, McuGeheim.Inhalt()));
        return r;
    }

    public static IReadOnlyList<string> OrdnerZiele(McuProjekt p, string inoDatei) { var (ordner, name) = OrdnerVon(inoDatei); return [.. Ordner(p, name).Where(x => !Bleibt(ordner, x.Name)).Select(x => Path.Combine(ordner, x.Name))]; }
    /// <summary>Eine vorhandene arduino_secrets.h gehört der Person: Der Export überschreibt sie nie.</summary>
    static bool Bleibt(string ordner, string name) => name == McuGeheim.Datei && File.Exists(Path.Combine(ordner, name));
    /// <summary>„…\Blinken.ino“ wird zu „…\Blinken\Blinken.ino“ – so verlangt es Arduino.</summary>
    static (string Ordner, string Name) OrdnerVon(string inoDatei) { var name = SketchName(Path.GetFileNameWithoutExtension(inoDatei)); if (Regex.Match(inoDatei, @" \((\d+)\)\.ino$") is { Success: true } m && !name.EndsWith("_" + m.Groups[1].Value, StringComparison.Ordinal)) name = name[..Math.Min(name.Length, 44)] + "_" + m.Groups[1].Value; /* T-0825d: die Nummer bleibt auch bei langen Titeln, Ordner und .ino heißen gleich */ return (Path.Combine(Path.GetDirectoryName(Path.GetFullPath(inoDatei))!, name), name); }

    public static string OrdnerSchreiben(McuProjekt p, string inoDatei)
    {
        var (ordner, name) = OrdnerVon(inoDatei); Directory.CreateDirectory(ordner);
        foreach (var (n, inhalt) in Ordner(p, name).Where(x => !Bleibt(ordner, x.Name))) AtomicFile.WriteAllText(Path.Combine(ordner, n), inhalt);
        return Path.Combine(ordner, name + ".ino");
    }

    public static void Zip(McuProjekt p, string name, string datei)
    {
        using var z = new ZipArchive(File.Create(datei), ZipArchiveMode.Create);
        foreach (var (n, inhalt) in Ordner(p, name)) { using var s = z.CreateEntry($"{name}/{n}").Open(); s.Write(new UTF8Encoding(false).GetBytes(inhalt)); }
    }

    /// <summary>Arduino-Ordner einlesen: die gewählte .ino, weitere .ino (wie in der Arduino IDE angehängt) und eigene .h/.cpp werden zu einem Sketch. arduino_secrets.h wird nie gelesen.
    /// Pinplan und Board kommen aus trendo-projekt.json, wenn vorhanden. Gibt das Projekt, die Zahl entfernter Zugangsdaten und Hinweise.</summary>
    public static (McuProjekt P, int Geheim, List<string> Hinweise) OrdnerLesen(string ino)
    {
        if (SichererPfad.Grund(ino, null, out var voll) is { } g) throw new InvalidOperationException(g);
        if (!voll.EndsWith(".ino", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Wähl die .ino-Datei des Projekts.");
        var hin = new List<string>(); var ordner = Path.GetDirectoryName(voll)!;
        string Text(string f) { var i = new FileInfo(f); if (!i.Exists) throw new FileNotFoundException("Die Datei gibt es nicht (mehr).", f); if (i.Length > MaxCode) throw new InvalidDataException($"„{i.Name}“ ist zu groß (höchstens 400 KB)."); if ((i.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException($"„{i.Name}“ ist eine Verknüpfung und wird nicht gelesen."); var t = File.ReadAllText(f); if (t.Contains('\0')) throw new InvalidDataException($"„{i.Name}“ ist keine Textdatei."); return t.Replace("\r\n", "\n"); }
        var code = Text(voll); var p = new McuProjekt();
        // nur im richtigen Projektordner (Ordner heißt wie der Sketch) gehören Nachbardateien dazu
        if (string.Equals(Path.GetFileName(ordner), Path.GetFileNameWithoutExtension(voll), StringComparison.OrdinalIgnoreCase))
        {
            foreach (var f in Directory.EnumerateFiles(ordner, "*.ino").Where(f => !string.Equals(f, voll, StringComparison.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase).Take(30)) code += $"\n// ---- {Path.GetFileName(f)} ----\n" + Text(f);
            var mehr = Directory.EnumerateFiles(ordner).Select(f => Path.GetFileName(f)!).Where(n => NebenDatei().IsMatch(n) && !n.EndsWith(".ino", StringComparison.OrdinalIgnoreCase) && !n.Equals(McuGeheim.Datei, StringComparison.OrdinalIgnoreCase)).Take(30).ToList();
            if (mehr.Count > 0) hin.Add("Nicht übernommen: " + string.Join(", ", mehr) + ". Trendo arbeitet mit einer .ino-Datei.");
            var pj = Path.Combine(ordner, ProjektDatei);
            if (File.Exists(pj))
                try { p = Lesen(JsonNode.Parse(Text(pj))); p.Notiz = ""; }
                catch (Exception e) when (e is System.Text.Json.JsonException or IOException or ArgumentException or InvalidDataException) { hin.Add("Der Pinplan in " + ProjektDatei + " ist beschädigt und wurde nicht übernommen."); p = new(); }
        }
        var (sauber, n) = McuGeheim.Saeubern(code); p.Code = sauber;
        if (Problem(p) is { } pr) throw new InvalidDataException(pr);
        return (p, n, hin);
    }

    public static string PinCsv(McuProjekt p)
    {
        var b = McuBoards.Von(p.Board); var sb = new StringBuilder("\"Bauteil\";\"Anschluss\";\"Pin\";\"Im Sketch\";\"Strom mA\"\r\n");
        foreach (var t in p.Teile) foreach (var (rolle, k) in ArtVon(t.Art).Rollen) { var id = t.Pins.GetValueOrDefault(rolle) ?? ""; sb.AppendJoin(';', ExportZelle.Csv(t.Name), BizJson.Csv(rolle), BizJson.Csv(id), BizJson.Csv(b.Pin(id)?.Code ?? ""), (k & PinKann.Aus) != 0 ? Strom(b, t).ToString("0.#", De) : "").Append("\r\n"); }
        return sb.ToString();
    }

    /// <summary>Anschlussplan als PDF: eigene Board-Zeichnung mit belegten Pins, Tabelle, Prüfergebnis und Quellen.</summary>
    public static byte[] PinPdf(McuProjekt p, string titel)
    {
        var b = McuBoards.Von(p.Board); const double mm = 72 / 25.4; using var d = new BizPdf(titel, "") /* T-0826a: Trendo ist nicht der Autor */ { Footer = "Vor dem Einschalten Verdrahtung und Datenblätter prüfen. 230 V nur durch eine Elektrofachkraft." };
        d.Write(titel, 18, true); d.Write($"{b.Name} · {b.Volt.ToString("0.#", De)} V · von oben, USB {(b.UsbUnten ? "unten" : "oben")}", 10, c: BizPdf.Grey); d.Y += 4;
        var n = Math.Max(b.Links.Length, b.Rechts.Length); const double z = 5.2; double o = d.Y, x1 = 82, x2 = 128; var gold = XColor.FromArgb(0x8A, 0x6A, 0x12); var stift = new XPen(BizPdf.Dark, 0.4 * mm);
        d.G.DrawRoundedRectangle(stift, new XSolidBrush(XColor.FromArgb(0xF2, 0xF4, 0xF7)), x1 * mm, o * mm, (x2 - x1) * mm, (n * z + 6) * mm, 8, 8); d.G.DrawRectangle(stift, XBrushes.White, 99 * mm, (b.UsbUnten ? o + n * z + 2 : o - 2) * mm, 12 * mm, 6 * mm);
        string Wer(McuPin pin) => string.Join(", ", p.Teile.SelectMany(t => t.Pins.Where(k => k.Value == pin.Id).Select(k => $"{t.Name} ({k.Key})")));
        void Seite(McuPin[] ps, bool links) { for (var i = 0; i < ps.Length; i++) { var y = o + 4 + (n - ps.Length) * z + i * z; var w = ps[i].IstGpio ? Wer(ps[i]) : ""; d.G.DrawEllipse(stift, new XSolidBrush(w.Length > 0 ? gold : XColors.White), ((links ? x1 + 1 : x2 - 3.4) * mm), (y + 0.5) * mm, 2.4 * mm, 2.4 * mm); d.At(ps[i].Id.Trim(), links ? x1 + 4.5 : x2 - 22.5, y, 18, 8, w.Length > 0, null, links ? XStringFormats.TopLeft : XStringFormats.TopRight); if (w.Length > 0) d.At(w.Length > 34 ? w[..33] + "…" : w, links ? 20 : x2 + 2, y, 60, 8, false, gold, links ? XStringFormats.TopRight : XStringFormats.TopLeft); } }
        Seite(b.Links, true); Seite(b.Rechts, false); d.Y = o + n * z + 12;
        d.Table(["Bauteil", "Anschluss", "Pin", "Im Sketch", "Strom"], [60, 35, 25, 25, 25], "llllr", p.Teile.SelectMany(t => ArtVon(t.Art).Rollen.Select(r => new[] { t.Name, r.Rolle, t.Pins.GetValueOrDefault(r.Rolle) ?? "", b.Pin(t.Pins.GetValueOrDefault(r.Rolle))?.Code ?? "", (r.Braucht & PinKann.Aus) != 0 ? Strom(b, t).ToString("0.#", De) + " mA" : "–" })));
        d.Y += 5; d.Write("Prüfung", 12, true); var bf = Pruefen(p); if (bf.Count == 0) d.Write("Keine Konflikte gefunden.", 9); foreach (var f in bf) d.Write((f.Fehler ? "Fehler: " : "Hinweis: ") + f.Text, 9);
        d.Y += 4; d.Write("Quellen (Abruf 07.12.2026)", 10, true); foreach (var (was, wo) in b.Quellen) d.Write($"{was}: {wo}", 8, c: BizPdf.Grey);
        return d.ToBytes();
    }
}
