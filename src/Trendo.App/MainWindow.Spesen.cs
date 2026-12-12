using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Path = System.IO.Path;
using PngCodec = Trendo.Core.Kreativ.PngCodec;

namespace Trendo.App;

/// <summary>T-0820a (Etappe 0.9.138 „Business &amp; Geld“): Studio „Belege &amp; Spesen“ (STUDIO-EXPENSE-01) als Programm der Hülle.
/// Drei Ansichten wie in Spesen-Programmen: Belege (Liste, Belegbild, Felder), Reisen (Verpflegung je Tag, Kilometer) und Abrechnung (Summen, Prüfungen).
/// Belege kommen aus Foto, Scan oder PDF: Fotos richtet <see cref="DocScan"/> aus, den Text liest das vorhandene Tesseract (lokal), PDFs geben ihren Text her;
/// ohne Texterkennung trägt die Person die Werte von Hand ein. Kern: <see cref="Spesen"/>; Ausgabe PDF, CSV und DATEV über den vorhandenen Weg (<see cref="Datev"/>).
/// Vorbilder (nur Arbeitsweise): Circula, Expensify, SAP Concur.</summary>
public partial class MainWindow
{
    public const string SpesenKey = "spesen-programm";
    public const string SpesenStudio = "STUDIO-EXPENSE-01";
    public static readonly string[] SpModes = ["Belege", "Reisen", "Abrechnung"];
    static readonly string[] SpBildExt = [".jpg", ".jpeg", ".png", ".webp", ".bmp", ".tif", ".tiff"];
    readonly Dictionary<string, int> _spMode = [];
    readonly Dictionary<string, string> _spSel = [];
    readonly Dictionary<string, string> _spReise = [];
    /// <summary>Läuft gerade eine Texterkennung? (für Tests und gegen doppelte Läufe)</summary>
    public int SpBusy { get; private set; }
    /// <summary>Tests: Werkzeug für Belege festlegen („tesseract“) – im abgeschotteten Modus gibt es sonst keine.</summary>
    public static Func<string, string?>? SpesenWerkzeugOverride { get; set; }

    private void InitSpesen() => RegisterProgram(FachTabs, SpSpec(), "spesen", "belege", "beleg", "quittung", "kassenbon", "auslagen", "reisekosten", "verpflegungspauschale", "kilometerpauschale", "bewirtung", "spesenabrechnung", "circula", "expensify");

    string? SpWerkzeug(string name) => SpesenWerkzeugOverride is { } o ? o(name) : _opt.Isolated ? null : Tool(name);

    // ---------------- Zustand ----------------

    public static SpesenBuch SpBuch(ProgramDocument d) => Spesen.Lesen(d.Data);
    static void SpSpeichern(ProgramDocument d, SpesenBuch b, string label) => GeldSetzen(d, label, Spesen.Json(b));
    public int SpModeOf(ProgramDocument d) => _spMode.GetValueOrDefault(d.Id);
    public void SpSetMode(ProgramDocument d, int m) => _spMode[d.Id] = Math.Clamp(m, 0, SpModes.Length - 1);
    public SpesenBeleg? SpBeleg(ProgramDocument d) { var b = SpBuch(d); return _spSel.TryGetValue(d.Id, out var id) && b.Belege.FirstOrDefault(x => x.Id == id) is { } x ? x : b.Belege.LastOrDefault(); }
    public SpesenReise? SpReise(ProgramDocument d) { var b = SpBuch(d); return _spReise.TryGetValue(d.Id, out var id) && b.Reisen.FirstOrDefault(x => x.Id == id) is { } x ? x : b.Reisen.LastOrDefault(); }

    void SpBelegAendern(ProgramDocument d, string label, Action<SpesenBuch, SpesenBeleg> change)
    {
        var b = SpBuch(d); var id = SpBeleg(d)?.Id ?? throw new InvalidOperationException("Leg zuerst einen Beleg an – Foto, Scan oder PDF hierher ziehen oder „Beleg von Hand“.");
        change(b, b.Belege.First(x => x.Id == id)); SpSpeichern(d, b, label);
    }

    void SpReiseAendern(ProgramDocument d, string label, Action<SpesenBuch, SpesenReise> change)
    {
        var b = SpBuch(d); var id = SpReise(d)?.Id ?? throw new InvalidOperationException("Leg zuerst eine Reise an („Neue Reise“).");
        change(b, b.Reisen.First(x => x.Id == id)); SpSpeichern(d, b, label);
    }

    // ---------------- Belege ----------------

    public SpesenBeleg SpNeuerBeleg(ProgramDocument d)
    {
        var b = SpBuch(d); var x = Spesen.NeuerBeleg(b, GeldTag);
        SpSpeichern(d, b, "Beleg angelegt"); _spSel[d.Id] = x.Id; _spMode[d.Id] = 0;
        _progMsg[SpesenKey] = "Beleg angelegt – Händler, Betrag und Kategorie eintragen. Das Belegbild lässt sich jederzeit hierher ziehen.";
        return x;
    }

    public void SpBelegFeld(ProgramDocument d, string feld, string wert)
    {
        var v = (wert ?? "").Trim();
        SpBelegAendern(d, "Beleg geändert", (b, x) =>
        {
            switch (feld)
            {
                case "datum": x.Datum = BizJson.Iso(GeldDatum(v, "Belegdatum")); break;
                case "haendler": x.Haendler = v.Length > 120 ? v[..120] : v; break;
                case "brutto": var n = GeldBetrag(v, "Betrag"); if (n is < 0 or > 1_000_000) throw new ArgumentException("Betrag: 0 bis 1.000.000 €."); x.Brutto = Math.Round(n, 2); break;
                case "satz": x.Satz = v switch { "0" or "7" or "19" => decimal.Parse(v), _ => throw new ArgumentException("Steuersatz: 0, 7 oder 19 %.") }; break;
                case "kategorie": x.Kategorie = Spesen.Kategorien.Contains(v) ? v : throw new ArgumentException("Unbekannte Kategorie."); break;
                case "zahlart": x.Zahlart = Spesen.Zahlarten.Contains(v) ? v : throw new ArgumentException("Unbekannte Zahlart."); break;
                case "notiz": x.Notiz = v.Length > 1000 ? v[..1000] : v; break;
                case "anlass": x.Anlass = v.Length > 300 ? v[..300] : v; break;
                case "teilnehmer": x.Teilnehmer = v.Length > 600 ? v[..600] : v; break;
                case "reise": x.Reise = v.Length == 0 || b.Reisen.Any(r => r.Id == v) ? v : throw new ArgumentException("Diese Reise gibt es nicht."); break;
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
        });
    }

    public void SpBelegLoeschen(ProgramDocument d, string id)
    {
        var b = SpBuch(d); var x = b.Belege.FirstOrDefault(y => y.Id == id); if (x is null) return;
        b.Belege.Remove(x); SpSpeichern(d, b, "Beleg gelöscht"); _spSel.Remove(d.Id);
        _progMsg[SpesenKey] = $"Beleg „{x.Haendler}“ gelöscht – Strg+Z holt ihn zurück. Die Belegdatei bleibt im Ordner „Spesen“.";
    }

    /// <summary>Beleg aus Foto, Scan oder PDF: Datei in den Ordner „Spesen/Belege“ kopieren (das Original bleibt), Text lokal erkennen (Tesseract bzw. Text im PDF)
    /// und Datum, Betrag, Steuersatz, Händler und Kategorie vorschlagen. Ohne Texterkennung entsteht der Beleg mit der Datei, die Werte trägt die Person ein.
    /// Erkennen läuft im Hintergrund; ist das Dokument danach geschlossen, wird nichts übernommen.</summary>
    public async Task<SpesenBeleg?> SpAusDatei(ProgramDocument d, string file)
    {
        var ext = Path.GetExtension(file).ToLowerInvariant();
        if (!SpBildExt.Contains(ext) && ext != ".pdf") throw new InvalidOperationException("Bitte ein Foto (JPG, PNG, WEBP, TIFF) oder ein PDF wählen.");
        if (!File.Exists(file)) throw new FileNotFoundException("Die Datei gibt es nicht (mehr).", file);
        if (new FileInfo(file).Length > 80L * 1024 * 1024) throw new InvalidOperationException("Die Datei ist größer als 80 MB.");
        if (SpBusy > 0) { _progMsg[SpesenKey] = "Es wird gerade schon ein Beleg gelesen – bitte kurz warten."; Show(SpesenKey); return null; }
        SpBusy++;
        _progMsg[SpesenKey] = $"Lese „{Path.GetFileName(file)}“ …"; Show(SpesenKey);
        try
        {
            var ablage = Path.Combine(WorkFolder(Path.Combine("Spesen", "Belege")), $"{GeldTag:yyyy-MM-dd}-{Guid.NewGuid().ToString("N")[..6]}{ext}");
            File.Copy(file, UserFile(ablage)); // Rechte des Profils (Kinderprofil: nur freigegebene Ordner)
            var tess = SpWerkzeug("tesseract");
            var (text, wie) = await Task.Run(() => SpErkennen(ablage, ext, tess));
            if (!ProgramDocs(SpesenKey).Contains(d)) { _progMsg[SpesenKey] = $"Die Abrechnung „{d.Title}“ wurde geschlossen, während „{Path.GetFileName(file)}“ gelesen wurde – nichts übernommen."; Show(SpesenKey); return null; }
            var v = Spesen.AusText(text);
            var b = SpBuch(d); var x = Spesen.NeuerBeleg(b, v.Datum ?? GeldTag);
            x.Datei = Path.GetFileName(ablage); x.Erkannt = text.Length > 4000 ? text[..4000] : text; x.Quelle = text.Length > 0 ? wie : "hand";
            if (v.Betrag is { } bt) x.Brutto = bt; if (v.Satz is { } s) x.Satz = s; if (v.Haendler is { } h) x.Haendler = h; if (v.Kategorie is { } k) x.Kategorie = k;
            SpSpeichern(d, b, "Beleg aus " + Path.GetFileName(file)); _spSel[d.Id] = x.Id; _spMode[d.Id] = 0;
            var fehlt = new List<string>(); if (v.Datum is null) fehlt.Add("Datum"); if (v.Betrag is null) fehlt.Add("Betrag"); if (v.Haendler is null) fehlt.Add("Händler");
            _progMsg[SpesenKey] = text.Length == 0
                ? $"Beleg mit Datei angelegt. {wie} Bitte Datum, Betrag und Händler von Hand eintragen."
                : $"Beleg erkannt ({wie}): " + string.Join(", ", new[] { v.Datum is { } dd ? BizJson.Text(dd) : null, v.Betrag is { } bb ? BizJson.Euro(bb) : null, v.Haendler, v.Kategorie }.OfType<string>())
                  + (fehlt.Count > 0 ? $" – bitte prüfen und ergänzen: {string.Join(", ", fehlt)}." : " – bitte kurz prüfen.");
            _core.Audit.Append(Principal.LocalOwner.Name, "spesen.beleg", $"{ext} {x.Quelle}");
            return x;
        }
        finally { SpBusy--; Show(SpesenKey); }
    }

    /// <summary>Text eines Belegs lesen – nur lokal. Bild: Blatt finden und entzerren (<see cref="DocScan"/>), dann Tesseract. PDF: eingebetteter Text über das eingebaute PDFium,
    /// bei Scans die ersten Seiten als Bild und Tesseract. Rückgabe: Text (leer = nichts erkannt) und ein Satz, wie.</summary>
    static (string Text, string Wie) SpErkennen(string file, string ext, string? tess)
    {
        const string KeinTess = "Texterkennung (Tesseract) ist nicht eingerichtet – unter „Programme“ → „Tesseract OCR“ (kostenlos, offline).";
        var work = Path.Combine(Path.GetTempPath(), "trendo-spesen-ocr-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(work);
        try
        {
            if (ext == ".pdf")
            {
                int seiten;
                try { seiten = PdfView.PageCount(file); }
                catch (Exception ex) when (ex is not OutOfMemoryException) { return ("", "Das PDF lässt sich nicht öffnen: " + ex.Message); }
                var n = Math.Min(seiten, 3);
                var t = string.Join('\n', Enumerable.Range(0, n).Select(i => PdfView.Text(file, i))).Trim();
                if (t.Length >= 20) return (t, "Text aus dem PDF");
                if (tess is null) return ("", "Das PDF ist ein Scan ohne Text. " + KeinTess);
                var sb = new System.Text.StringBuilder(); var wie = "";
                for (var i = 0; i < n; i++)
                {
                    var png = Path.Combine(work, $"seite{i}.png"); PdfView.SavePng(file, i, 300, png);
                    var (st, sw) = SpOcr(tess, png); if (st.Length > 0) { sb.AppendLine(st); wie = sw; }
                }
                return sb.Length > 0 ? (sb.ToString().Trim(), wie + ", Scan im PDF") : ("", "Im PDF wurde kein Text erkannt.");
            }
            if (tess is null) return ("", KeinTess);
            var src = ScanDecode(file);
            var corners = DocScan.FindPage(src, out var conf);
            var page = DocScan.Process(src, conf >= 0.5 ? corners : null, 0, "dokument");
            var bild = Path.Combine(work, "beleg.png"); File.WriteAllBytes(bild, PngCodec.Encode(page, fast: false, dpi: 300));
            var (text, how) = SpOcr(tess, bild);
            return (text, how + (text.Length > 0 && conf >= 0.5 ? ", Blatt ausgerichtet" : ""));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException) { return ("", "Texterkennung ging nicht: " + ex.Message); }
        finally { try { Directory.Delete(work, true); } catch (IOException) { } }
    }

    static (string Text, string Wie) SpOcr(string tess, string png)
    {
        var run = new RealProcessRunner();
        var langs = Ocr.LanguagesAsync(run, tess).GetAwaiter().GetResult();
        var lang = langs.Contains("deu") ? "deu" : "eng";
        var r = Ocr.RunAsync(run, tess, png, default, null, lang).GetAwaiter().GetResult();
        return r.Ok ? (r.Text.Trim(), $"Texterkennung {(lang == "deu" ? "Deutsch" : "Englisch")}, {r.Confidence:0} % sicher") : ("", r.Message);
    }

    async Task SpDateiWaehlen(ProgramDocument d)
    {
        if (await PickMediaFile("sp-beleg", "Beleg (Foto, Scan oder PDF)", ["*.jpg", "*.jpeg", "*.png", "*.webp", "*.bmp", "*.tif", "*.tiff", "*.pdf"]) is not { } f) return;
        await SpDateien(d, [f]);
    }

    async Task SpDateien(ProgramDocument d, IReadOnlyList<string> files)
    {
        var fehler = new List<string>(); var n = 0;
        foreach (var f in files)
        {
            try { if (await SpAusDatei(d, f) is not null) n++; }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException) { fehler.Add($"„{Path.GetFileName(f)}“: {ex.Message}"); }
        }
        if (fehler.Count > 0) { _progMsg[SpesenKey] = (n > 0 ? $"{n} Beleg(e) übernommen. " : "") + string.Join(" · ", fehler.Take(3)); Show(SpesenKey); }
    }

    // ---------------- Reisen ----------------

    public SpesenReise SpNeueReise(ProgramDocument d)
    {
        var b = SpBuch(d); var t = GeldTag.ToDateTime(new TimeOnly(8, 0));
        var r = Spesen.NeueReise(b, t, t.AddHours(10), "Dienstreise");
        SpSpeichern(d, b, "Reise angelegt"); _spReise[d.Id] = r.Id; _spMode[d.Id] = 1;
        _progMsg[SpesenKey] = "Reise angelegt – Beginn, Ende, Ziel und gefahrene Kilometer eintragen. Gestellte Mahlzeiten je Tag ankreuzen.";
        return r;
    }

    public void SpReiseFeld(ProgramDocument d, string feld, string wert)
    {
        var v = (wert ?? "").Trim();
        SpReiseAendern(d, "Reise geändert", (_, r) =>
        {
            switch (feld)
            {
                case "zweck": r.Zweck = v.Length > 200 ? v[..200] : v; break;
                case "ziel": r.Ziel = v.Length > 200 ? v[..200] : v; break;
                case "beginn": r.Beginn = Spesen.ZeitIso(Spesen.ZeitLesen(v) ?? throw new ArgumentException("Beginn: bitte Datum und Uhrzeit wie „10.11.2026 07:30“.")); break;
                case "ende": r.Ende = Spesen.ZeitIso(Spesen.ZeitLesen(v) ?? throw new ArgumentException("Ende: bitte Datum und Uhrzeit wie „12.11.2026 18:15“.")); break;
                case "km": var k = GeldBetrag(v.Length == 0 ? "0" : v, "Kilometer"); if (k is < 0 or > 100_000) throw new ArgumentException("Kilometer: 0 bis 100.000."); r.Km = k; break;
                case "fahrzeug": r.Fahrzeug = v is "pkw" or "motor" or "keins" ? v : throw new ArgumentException("Unbekanntes Fahrzeug."); break;
                case "uebernachtung": r.MitUebernachtung = v is "ja" or "true" ? true : v is "nein" or "false" ? false : throw new ArgumentException("Übernachtung: ja oder nein."); break; // T-0820k (W4)
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
        });
    }

    /// <summary>Gestellte Mahlzeit an einem Reisetag an- oder abhaken (F = Frühstück, M = Mittag, A = Abend).</summary>
    public void SpMahlzeit(ProgramDocument d, int tag, char was, bool an)
    {
        if (was is not ('F' or 'M' or 'A')) throw new ArgumentException("Mahlzeit: F, M oder A.");
        SpReiseAendern(d, "Mahlzeiten", (_, r) =>
        {
            while (r.Mahlzeiten.Count <= tag) r.Mahlzeiten.Add("");
            var s = r.Mahlzeiten[tag].Replace(was.ToString(), "");
            r.Mahlzeiten[tag] = new string("FMA".Where(c => c == was ? an : s.Contains(c)).ToArray());
        });
    }

    public void SpReiseLoeschen(ProgramDocument d, string id)
    {
        var b = SpBuch(d); var r = b.Reisen.FirstOrDefault(x => x.Id == id); if (r is null) return;
        b.Reisen.Remove(r); foreach (var x in b.Belege.Where(x => x.Reise == id)) x.Reise = "";
        SpSpeichern(d, b, "Reise gelöscht"); _spReise.Remove(d.Id);
        _progMsg[SpesenKey] = $"Reise „{r.Zweck}“ gelöscht – Strg+Z holt sie zurück.";
    }

    public void SpEinstellung(ProgramDocument d, string feld, string wert)
    {
        var b = SpBuch(d); var v = (wert ?? "").Trim(); var s = b.Saetze;
        decimal Z(decimal max) { var n = GeldBetrag(v, "Wert"); return n >= 0 && n <= max ? n : throw new ArgumentException($"Bitte einen Wert zwischen 0 und {max}."); }
        switch (feld)
        {
            case "person": b.Person = v; break;
            case "zeitraum": b.Zeitraum = v; break;
            case "tag24": s.Tag24 = Z(200); break;
            case "tag8": s.Tag8 = Z(200); break;
            case "kmpkw": s.KmPkw = Z(5); break;
            case "kmmotor": s.KmMotor = Z(5); break;
            case "stand": s.Stand = v.Length > 0 ? v : Spesen.StandVorgabe; break;
            // T-0820k (W5): Gegenkonto für privat Ausgelegtes und Pauschalen
            case "auslage": b.Auslage = Spesen.AuslageArten.Any(a => a.Id == v) ? v : throw new ArgumentException("Unbekannte Art."); break;
            case "auslagekonto": b.AuslageKonto = v.Length == 0 || System.Text.RegularExpressions.Regex.IsMatch(v, @"^\d{4,8}$") ? v : throw new ArgumentException("Konto bitte als Zahl mit 4 bis 8 Stellen (leer = Vorschlag)."); break;
            case "berater" or "mandant":
                if (v.Length > 0 && !v.All(char.IsAsciiDigit)) throw new ArgumentException((feld == "berater" ? "Beraternummer" : "Mandantennummer") + ": nur Ziffern.");
                var k = DatevKonten.Laden(_core.DataRoot); if (feld == "berater") k.Berater = v; else k.Mandant = v; k.Speichern(_core.DataRoot); // gilt wie in „Geld“ für alle DATEV-Stapel
                _progMsg[SpesenKey] = (feld == "berater" ? "Beraternummer" : "Mandantennummer") + " gespeichert – sie gilt auch in „Geld“.";
                return;
            default: throw new ArgumentException("Unbekannte Einstellung.");
        }
        SpSpeichern(d, b, "Einstellung geändert");
    }

    // ---------------- Ausgabe ----------------

    /// <summary>DATEV-Buchungsstapel. T-0820k (W5): Berater- und Mandantennummer nötig; „Bezahlt“ zählt – vom Firmenkonto gegen die Bank, privat Ausgelegtes und
    /// Pauschalen gegen das Konto für Auslagen; Reisen oder Belege, die sich nicht buchen lassen, werden genannt statt still weggelassen.</summary>
    string SpDatev(ProgramDocument d, string f)
    {
        var k = DatevKonten.Laden(_core.DataRoot);
        if (Datev.KopfFehler(k) is { } kopf) throw new InvalidOperationException("Noch kein DATEV-Export: " + kopf + " Eintragen geht rechts unter „DATEV“.");
        var b = SpBuch(d);
        var (zeilen, fehler) = Spesen.DatevZeilen(b, k);
        if (fehler.Count > 0) throw new InvalidOperationException($"Noch kein DATEV-Export – {fehler.Count} Eintrag/Einträge lassen sich nicht buchen: {string.Join(" ", fehler.Take(3))}" + (fehler.Count > 3 ? $" (und {fehler.Count - 3} weitere)" : "") + " Bitte korrigieren – sonst fehlten sie im Stapel.");
        if (zeilen.Count == 0) throw new InvalidOperationException("Es gibt noch keine Belege oder Reisen mit Betrag und Datum.");
        var jahre = zeilen.Select(z => z.Buchung.Date.Year).Distinct().ToList();
        if (jahre.Count > 1) throw new InvalidOperationException($"Die Abrechnung enthält Belege aus {string.Join(" und ", jahre.Order())} – DATEV braucht je Jahr einen eigenen Buchungsstapel. Bitte je Jahr eine Abrechnung führen.");
        var ziel = Datev.Schreiben(zeilen, jahre[0], k, Path.GetDirectoryName(Path.GetFullPath(f))!);
        var privat = zeilen.Count(z => z.Geldkonto != k.Bank);
        _progMsg[SpesenKey] = $"DATEV-Buchungsstapel mit {zeilen.Count} Buchungen ({privat} gegen Konto {Spesen.AuslageKontoVon(b, k)} für privat Ausgelegtes und Pauschalen): {Path.GetFileName(ziel)}. {Datev.Kennzeichnung}";
        return ziel;
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Beleg zuordnen“: Die KI wählt für den offenen Beleg Kategorie, Steuersatz und Händler aus dem erkannten Text. Beträge und Datum bleiben unberührt.
    /// Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt.</summary>
    ProgramKiAction SpKiZuordnen => new(new AssistAction("beleg.zuordnen", "Kategorie, Steuersatz und Händler des offenen Belegs aus dem erkannten Text bestimmen (kategorie = eine der Kategorien, satz = 0, 7 oder 19)",
        ["beleg", "kategorie", "zuordnen", "einordnen", "steuersatz", "händler", "quittung", "kassenbon", "spesen", "buchen"],
        [new AssistParam("kategorie", "Kategorie: " + string.Join(", ", Spesen.Kategorien)), new AssistParam("satz", "Steuersatz (0, 7 oder 19)", Required: false, Default: "19"),
         new AssistParam("haendler", "Händler (kurz)", Required: false)]),
        (d, a) =>
        {
            var k = (a.GetValueOrDefault("kategorie") ?? "").Trim();
            var kat = Spesen.Kategorien.FirstOrDefault(x => string.Equals(x, k, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"Die KI hat keine gültige Kategorie gewählt („{k}“). Nichts übernommen.");
            var sz = (a.GetValueOrDefault("satz") ?? "19").Replace("%", "").Trim();
            if (sz is not ("0" or "7" or "19")) throw new InvalidOperationException($"Steuersatz „{sz}“ gibt es nicht (0, 7 oder 19 %). Nichts übernommen.");
            var h = (a.GetValueOrDefault("haendler") ?? "").Trim();
            string alt = "";
            SpBelegAendern(d, "Beleg zugeordnet (KI)", (_, x) => { alt = x.Kategorie; x.Kategorie = kat; x.Satz = decimal.Parse(sz); if (h.Length > 0) x.Haendler = h.Length > 120 ? h[..120] : h; });
            _progMsg[SpesenKey] = $"KI: Beleg als „{kat}“ mit {sz} % eingeordnet" + (alt != kat ? $" (vorher „{alt}“)" : "") + (kat == "Bewirtung" ? " – Anlass und Teilnehmer bitte selbst eintragen." : ".");
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ ändern sich Kategorie, Steuersatz und Händler dieses Belegs – Betrag und Datum bleiben, ein Rückgängig-Schritt nimmt es zurück." };

    /// <summary>Nach jeder KI-Änderung: nur Kategorie, Steuersatz und Händler eines Belegs dürfen sich ändern; Kategorie und Satz müssen gültig sein.</summary>
    public static string? SpKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Spesen.Lesen(vorher); var b = Spesen.Lesen(nachher);
        foreach (var x in b.Belege)
        {
            if (!Spesen.Kategorien.Contains(x.Kategorie)) return $"Kategorie „{x.Kategorie}“ gibt es nicht.";
            if (x.Satz is not (0 or 7 or 19)) return $"Steuersatz {x.Satz} % gibt es nicht.";
        }
        static void Ohne(SpesenBuch s) { foreach (var x in s.Belege) { x.Kategorie = ""; x.Satz = 0; x.Haendler = ""; } }
        Ohne(a); Ohne(b);
        return Spesen.Json(a).ToJsonString() == Spesen.Json(b).ToJsonString() ? null : "Die KI darf in „Belege & Spesen“ nur Kategorie, Steuersatz und Händler eines Belegs setzen – Beträge, Daten, Reisen und Sätze bleiben bei dir.";
    }

    ProgramSpec SpSpec() => new(SpesenKey, SpesenStudio, "Belege & Spesen")
    {
        Sentence = "Belege aus Foto, Scan oder PDF erfassen (Text wird lokal erkannt), Kategorie und Steuersatz zuordnen, Reisen mit Verpflegungs- und Kilometerpauschale abrechnen – als PDF, CSV oder DATEV-Stapel.",
        Folder = "Spesen",
        FillHeight = true,
        GroupLevels = new() { ["Erfassen"] = 0, ["Reise"] = 0, ["Ansicht"] = 0 },
        Templates =
        [
            new("leer", "Neue Abrechnung", "Mit dem ersten Beleg beginnen", Spesen.Neu),
            new("beispiel", "Beispiel: Dienstreise", "Drei Tage mit Hotel, Bewirtung und Tankbeleg", () => Spesen.Beispiel(GeldTag)),
        ],
        Ribbon =
        [
            ("Erfassen", [
                new ProgramCmd("sp-datei", "Beleg hinzufügen …", d => _ = SpDateiWaehlen(d), Primary: true, Tip: "Foto, Scan oder PDF – der Text wird auf diesem PC erkannt (Strg+Umschalt+B). Auch per Ziehen.") { NoKi = true },
                new ProgramCmd("sp-hand", "Beleg von Hand", d => SpNeuerBeleg(d), Tip: "Ohne Datei – Werte selbst eintragen") { NoKi = true },
                new ProgramCmd("sp-del", "Beleg löschen", d => { if (SpBeleg(d) is { } x) SpBelegLoeschen(d, x.Id); }, Level: 1) { NoKi = true },
            ]),
            ("Reise", [
                new ProgramCmd("sp-reise", "Neue Reise", d => SpNeueReise(d), Tip: "Verpflegungspauschale und Kilometer (Strg+Umschalt+R)") { NoKi = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("sp-v-belege", "Belege", d => SpSetMode(d, 0)) { NoKi = true },
                new ProgramCmd("sp-v-reisen", "Reisen", d => SpSetMode(d, 1)) { NoKi = true },
                new ProgramCmd("sp-v-abrechnung", "Abrechnung", d => SpSetMode(d, 2)) { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("pdf", "Spesenabrechnung (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Spesen.Pdf(SpBuch(d), t))),
            new("csv", "Belegliste (CSV für Calc/Excel)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Spesen.Csv(SpBuch(d)), new System.Text.UTF8Encoding(true)))),
            new("datev", "DATEV-Buchungsstapel (EXTF, CSV)", ".csv", (d, f) => SpDatev(d, f))
            {
                Targets = (d, f) => [.. Spesen.Buchungen(SpBuch(d)).Select(e => e.Date.Year).Distinct().Take(1).Select(j => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(f))!, $"EXTF_Buchungsstapel_{j}.csv"))],
            },
        ],
        SimpleExports = 2,
        SimplePrefer = ["sp-datei", "sp-hand", "sp-reise", "sp-v-abrechnung"],
        KiActions = [SpKiZuordnen],
        KiCheck = SpKiCheck,
        KiHint = "In „Belege & Spesen“ ordnest du mit „beleg.zuordnen“ den offenen Beleg ein: kategorie (genau eine von: " + string.Join(", ", Spesen.Kategorien) + "), satz (0, 7 oder 19) und haendler (kurz, aus dem erkannten Text). "
               + "Beträge, Datum, Reisen und Pauschalen änderst du nie. Je Auftrag genau diese eine Aktion.",
        Menus = d =>
        [
            new("Erfassen",
            [
                new("sp-key-datei", "Beleg hinzufügen …", () => _ = SpDateiWaehlen(d), "Strg+Umschalt+B"),
                new("sp-key-reise", "Neue Reise", () => ProgramRun(SpesenKey, () => SpNeueReise(d)), "Strg+Umschalt+R"),
                new("sp-key-abrechnung", "Abrechnung zeigen", () => { SpSetMode(d, 2); Show(SpesenKey); }, "Strg+Umschalt+U"),
            ]),
        ],
        FirstStep = new("Ersten Beleg hinzufügen", "Wähle ein Foto, einen Scan oder ein PDF – oder zieh die Datei hierher. Trendo liest Datum, Betrag und Händler auf diesem PC; du prüfst nur noch.",
            d => _ = SpDateiWaehlen(d), d => SpBuch(d).Belege.Count == 0 && SpBuch(d).Reisen.Count == 0),
        Workspace = SpWorkspace, DataCheck = d => SpBuch(d), // T-0820k (K5)
        Properties = SpProperties,
        Status = d =>
        {
            var b = SpBuch(d); var s = Spesen.Summe(b); var p = Spesen.Pruefen(b, SpBelegOrdner).Count;
            return $"{b.Belege.Count} Belege · {b.Reisen.Count} Reisen · zu erstatten {BizJson.Euro(s.Erstattung)} · Vorsteuer {BizJson.Euro(s.Vorsteuer)}" + (p > 0 ? $" · {p} Hinweis(e)" : " · alles geprüft");
        },
        Help = "Belege: Foto, Scan oder PDF hinzufügen oder hierher ziehen. Trendo kopiert die Datei in den Ordner „Spesen/Belege“, richtet Fotos aus und liest den Text mit Tesseract auf diesem PC (ohne Internet). "
             + "Erkannt werden Datum, Summe, Steuersatz und Händler – prüfe die Werte immer. Ohne Tesseract trägst du sie von Hand ein. "
             + "Reisen: Beginn und Ende mit Uhrzeit, gestellte Mahlzeiten je Tag ankreuzen. Verpflegung: 14 € für An- und Abreisetag und für eintägige Reisen über 8 Stunden, 28 € für volle Tage; "
             + "gestelltes Frühstück kürzt um 20 %, Mittag- oder Abendessen um je 40 % der 28 € (§ 9 Abs. 4a EStG). Kilometer: 0,30 € mit dem Auto, 0,20 € mit anderen Fahrzeugen. Die Sätze stehen mit Stand unter „Eigenschaften“. "
             + "Bewirtung braucht Anlass und Teilnehmer. Ausgabe: Abrechnung als PDF mit Unterschriftszeilen, Belegliste als CSV und DATEV-Buchungsstapel über die Konten aus „Geld“. Keine Steuerberatung.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control SpWorkspace(ProgramDocument d)
    {
        var b = SpBuch(d); var mode = SpModeOf(d);
        var bar = new WrapPanel { Name = "sp-modes", Margin = new Thickness(0, 0, 0, Raster.A8) };
        for (var i = 0; i < SpModes.Length; i++)
        {
            var ii = i; var count = i switch { 0 => b.Belege.Count, 1 => b.Reisen.Count, _ => Spesen.Pruefen(b, SpBelegOrdner).Count };
            var btn = new Button { Name = "sp-mode-" + i, Content = i == 2 ? (count > 0 ? $"Abrechnung · {count} Hinweis(e)" : "Abrechnung") : $"{SpModes[i]} ({count})", Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 0),
                Background = i == mode ? GeldWahl : Brushes.Transparent, BorderBrush = i == mode ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(btn, SpModes[i]);
            btn.Click += (_, _) => { _spMode[d.Id] = ii; Show(SpesenKey); };
            bar.Children.Add(btn);
        }
        if (SpBusy > 0) bar.Children.Add(new TextBlock { Name = "sp-busy", Text = "Beleg wird gelesen …", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A8, 0) });
        var body = mode switch { 1 => SpReisenView(d, b), 2 => SpAbrechnungView(d, b), _ => SpBelegeView(d, b) };
        var grid = new Grid { Name = "sp-work", [WorkSurface.KindProperty] = "Belege und Reisen mit Beleg-Vorschau und Abrechnung (wie Candis)", RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(4, 0, 10, 4) };
        grid.Children.Add(bar); Grid.SetRow(body, 1); grid.Children.Add(body);
        BueroFileDrop(grid, SpesenKey, BueroExt([.. SpBildExt, ".pdf"]), "Belege als Foto, Scan oder PDF", (doc, files) => _ = SpDateien(doc, files));
        return grid;
    }

    Control SpBelegeView(ProgramDocument d, SpesenBuch b)
    {
        var sel = SpBeleg(d); var hinweise = Spesen.Pruefen(b, SpBelegOrdner);
        var left = new StackPanel { Name = "sp-liste", Spacing = 2 };
        left.Children.Add(H("Belege", Schrift.Zwischentitel));
        if (b.Belege.Count == 0) left.Children.Add(P("Noch kein Beleg. Oben „Beleg hinzufügen“ – oder Fotos und PDFs hierher ziehen.", Muted));
        var i = 0;
        foreach (var x in b.Belege.OrderByDescending(x => x.Datum, StringComparer.Ordinal))
        {
            var xid = x.Id; var idx = i++; var warn = hinweise.Any(h => h.Id == x.Id);
            var row = new Button
            {
                Name = "sp-item-" + idx, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(Raster.A8, 5),
                Background = x.Id == sel?.Id ? GeldWahl : Brushes.Transparent, BorderBrush = x.Id == sel?.Id ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein),
                Content = new StackPanel { Spacing = 1, Children = {
                    new DockPanel { Children = {
                        new TextBlock { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Right, Text = BizJson.Euro(x.Brutto), Foreground = Text, FontSize = Schrift.Text, Margin = new Thickness(Raster.A12, 0, 0, 0) },
                        new TextBlock { Text = x.Haendler.Length > 0 ? x.Haendler : "(ohne Händler)", Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis } } },
                    new TextBlock { Text = $"{BizJson.TextOf(x.Datum)} · {x.Kategorie}" + (warn ? " · bitte prüfen" : ""), Foreground = warn ? K4Warn : Muted, FontSize = Schrift.Hilfe } } },
            };
            AutomationProperties.SetName(row, $"{x.Haendler}, {BizJson.Euro(x.Brutto)}, {BizJson.TextOf(x.Datum)}, {x.Kategorie}" + (warn ? ", bitte prüfen" : ""));
            row.Click += (_, _) => { _spSel[d.Id] = xid; Show(SpesenKey); };
            row.ContextMenu = BueroMenu(SpesenKey, "sp-item-menu-" + idx, () => _spSel[d.Id] = xid,
                ("sp-m-oeffnen", "Belegdatei öffnen", () => SpOeffnen(x), SpBelegDatei(x) is { } dx && File.Exists(dx)),
                ("sp-m-firma", x.Zahlart == "Firmenkonto" ? "Privat ausgelegt" : "Vom Firmenkonto bezahlt", () => SpBelegFeld(d, "zahlart", x.Zahlart == "Firmenkonto" ? "privat ausgelegt" : "Firmenkonto"), true),
                ("-", "", () => { }, true),
                ("sp-m-del", "Beleg löschen", () => SpBelegLoeschen(d, xid), true));
            left.Children.Add(row);
        }
        var right = sel is null ? (Control)P("Wähle links einen Beleg.", Muted) : SpBelegDetail(d, b, sel, hinweise.Where(h => h.Id == sel.Id).Select(h => h.Text).ToList());
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("300,12,*") };
        grid.Children.Add(GeldKarte(new ScrollViewer { Content = left, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "sp-liste-karte"));
        var rc = GeldKarte(new ScrollViewer { Content = right, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "sp-detail-karte");
        Grid.SetColumn(rc, 2); grid.Children.Add(rc);
        return grid;
    }

    /// <summary>Ordner der Belegkopien (Datenordner des Profils).</summary>
    string SpBelegOrdner => WorkFolder(Path.Combine("Spesen", "Belege"));

    /// <summary>Sicherheitsprüfung T-0820a: Pfad der Belegdatei nur über <see cref="Spesen.BelegPfad"/> – nie ein Netz-, Geräte- oder fremder Pfad aus dem Dokument.
    /// Null, wenn keine Datei eingetragen ist oder der Eintrag abgelehnt wird; vor jedem Dateizugriff aufrufen.</summary>
    public string? SpBelegDatei(SpesenBeleg x) => Spesen.BelegPfad(x.Datei, SpBelegOrdner);

    void SpOeffnen(SpesenBeleg x)
    {
        if (x.Datei.Length > 0 && SpBelegDatei(x) is null) throw new InvalidOperationException("Die Belegdatei liegt nicht im Ordner „Spesen/Belege“ – Trendo öffnet sie aus Sicherheitsgründen nicht. Bitte den Beleg neu hinzufügen.");
        if (SpBelegDatei(x) is not { } pfad || !File.Exists(pfad)) throw new InvalidOperationException("Die Belegdatei ist nicht mehr da.");
        if (Path.GetExtension(pfad).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) { OpenPdf(pfad); Show("pdf"); }
        else _progMsg[SpesenKey] = "Belegbild: " + pfad;
    }

    Control SpBelegDetail(ProgramDocument d, SpesenBuch b, SpesenBeleg x, List<string> hinweise)
    {
        var sp = new StackPanel { Name = "sp-detail", Spacing = Raster.A8, MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };
        var cols = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,16,*") };
        // Belegbild
        Control bild;
        var pfad = SpBelegDatei(x); var da = pfad is not null && File.Exists(pfad);
        if (da && SpBildExt.Contains(Path.GetExtension(pfad!).ToLowerInvariant()))
        {
            try
            {
                using var fs = File.OpenRead(pfad!);
                var bmp = Avalonia.Media.Imaging.Bitmap.DecodeToWidth(fs, 560);
                bild = new Border { Name = "sp-bild", Width = 280, MaxHeight = 420, BorderBrush = GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), ClipToBounds = true,
                    Child = new Image { Source = bmp, Stretch = Stretch.Uniform } };
                AutomationProperties.SetName(bild, "Belegbild " + Path.GetFileName(pfad));
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException) { bild = P("Das Belegbild lässt sich nicht anzeigen: " + ex.Message, K4Warn); }
        }
        else bild = new Border { Name = "sp-bild-leer", Width = 280, Height = 200, BorderBrush = GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein),
            Child = new TextBlock { Text = x.Datei.Length > 0 ? (pfad is null ? "Belegdatei liegt nicht im Belege-Ordner – nicht geöffnet" : da ? "PDF-Beleg – Rechtsklick links: öffnen" : "Belegdatei fehlt") : "Kein Belegbild.\nFoto, Scan oder PDF hierher ziehen.", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(Raster.A12) } };
        cols.Children.Add(bild);

        var form = new StackPanel { Spacing = 4 };
        foreach (var h in hinweise) form.Children.Add(new TextBlock { Text = h, Foreground = K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        var z1 = new WrapPanel();
        z1.Children.Add(GeldBeschriftet("Datum", GeldFeld(SpesenKey, "sp-f-datum", BizJson.TextOf(x.Datum), "Belegdatum", v => SpBelegFeld(d, "datum", v), 110)));
        z1.Children.Add(GeldBeschriftet("Händler", GeldFeld(SpesenKey, "sp-f-haendler", x.Haendler, "Händler", v => SpBelegFeld(d, "haendler", v), 220)));
        z1.Children.Add(GeldBeschriftet("Betrag brutto (€)", GeldFeld(SpesenKey, "sp-f-brutto", x.Brutto.ToString("N2", GeldDe), "Betrag brutto", v => SpBelegFeld(d, "brutto", v), 110)));
        form.Children.Add(z1);
        ComboBox Auswahl(string name, string label, string[] items, string value, string feld)
        {
            var cb = new ComboBox { Name = name, ItemsSource = items, SelectedItem = items.Contains(value) ? value : null, MinWidth = 160 };
            AutomationProperties.SetName(cb, label);
            cb.SelectionChanged += (_, _) => { if (cb.SelectedItem is string s && s != value) ProgramRun(SpesenKey, () => SpBelegFeld(d, feld, s)); };
            return cb;
        }
        var z2 = new WrapPanel();
        z2.Children.Add(GeldBeschriftet("Kategorie", Auswahl("sp-f-kategorie", "Kategorie", Spesen.Kategorien, x.Kategorie, "kategorie")));
        z2.Children.Add(GeldBeschriftet("Steuersatz", Auswahl("sp-f-satz", "Steuersatz in Prozent", ["19", "7", "0"], BizJson.Num(x.Satz), "satz")));
        z2.Children.Add(GeldBeschriftet("Bezahlt", Auswahl("sp-f-zahlart", "Bezahlt", Spesen.Zahlarten, x.Zahlart, "zahlart")));
        if (b.Reisen.Count > 0)
        {
            var namen = new[] { "(keine Reise)" }.Concat(b.Reisen.Select(r => r.Zweck.Length > 0 ? r.Zweck : r.Id)).ToArray();
            var cb = new ComboBox { Name = "sp-f-reise", ItemsSource = namen, SelectedIndex = Math.Max(0, b.Reisen.FindIndex(r => r.Id == x.Reise) + 1), MinWidth = 160 };
            AutomationProperties.SetName(cb, "Gehört zur Reise");
            cb.SelectionChanged += (_, _) => { var id = cb.SelectedIndex <= 0 ? "" : b.Reisen[cb.SelectedIndex - 1].Id; if (id != x.Reise) ProgramRun(SpesenKey, () => SpBelegFeld(d, "reise", id)); };
            z2.Children.Add(GeldBeschriftet("Reise", cb));
        }
        form.Children.Add(z2);
        form.Children.Add(P($"Netto {BizJson.Euro(Spesen.Netto(x))} · Vorsteuer {BizJson.Euro(Spesen.Vorsteuer(x))}" + (x.Kategorie == "Bewirtung" ? $" · steuerlich abziehbar {Spesen.BewirtungAbziehbar:0} % ({BizJson.Euro(Math.Round(Spesen.Netto(x) * Spesen.BewirtungAbziehbar / 100m, 2))})" : ""), Muted));
        if (x.Kategorie == "Bewirtung")
        {
            form.Children.Add(GeldBeschriftet("Anlass der Bewirtung", GeldFeld(SpesenKey, "sp-f-anlass", x.Anlass, "Anlass der Bewirtung", v => SpBelegFeld(d, "anlass", v), 360)));
            form.Children.Add(GeldBeschriftet("Teilnehmer", GeldFeld(SpesenKey, "sp-f-teilnehmer", x.Teilnehmer, "Bewirtete Personen", v => SpBelegFeld(d, "teilnehmer", v), 360)));
        }
        form.Children.Add(GeldBeschriftet("Notiz", GeldFeld(SpesenKey, "sp-f-notiz", x.Notiz, "Notiz", v => SpBelegFeld(d, "notiz", v), 360, multi: true)));
        form.Children.Add(P(x.Quelle switch { "hand" => "Von Hand erfasst.", _ => "Werte aus dem Belegtext vorgeschlagen (" + x.Quelle + ") – bitte prüfen." }, Muted));
        Grid.SetColumn(form, 2); cols.Children.Add(form);
        sp.Children.Add(cols);
        if (x.Erkannt.Length > 0)
            sp.Children.Add(new Expander { Name = "sp-erkannt", Header = "Erkannter Text", HorizontalAlignment = HorizontalAlignment.Stretch,
                Content = new SelectableTextBlock { Text = x.Erkannt, Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Cascadia Code, Consolas, monospace") } });
        return sp;
    }

    Control SpReisenView(ProgramDocument d, SpesenBuch b)
    {
        var sel = SpReise(d);
        var left = new StackPanel { Name = "sp-reisen", Spacing = 2 };
        left.Children.Add(H("Reisen", Schrift.Zwischentitel));
        if (b.Reisen.Count == 0) left.Children.Add(P("Noch keine Reise. Oben „Neue Reise“.", Muted));
        var i = 0;
        foreach (var r in b.Reisen)
        {
            var rid = r.Id; var idx = i++;
            decimal? sum = null; try { sum = Spesen.Reise(b, r).Gesamt; } catch (Exception e) when (e is FormatException or ArgumentException) { }
            var row = new Button
            {
                Name = "sp-reise-" + idx, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(Raster.A8, 5),
                Background = r.Id == sel?.Id ? GeldWahl : Brushes.Transparent, BorderBrush = r.Id == sel?.Id ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein),
                Content = new StackPanel { Spacing = 1, Children = {
                    new TextBlock { Text = r.Zweck.Length > 0 ? r.Zweck : "(ohne Zweck)", Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = $"{Spesen.ZeitText(r.Beginn)} · " + (sum is { } s ? BizJson.Euro(s) : "Zeiten prüfen"), Foreground = sum is null ? K4Warn : Muted, FontSize = Schrift.Hilfe } } },
            };
            row.Click += (_, _) => { _spReise[d.Id] = rid; Show(SpesenKey); };
            row.ContextMenu = BueroMenu(SpesenKey, "sp-reise-menu-" + idx, () => _spReise[d.Id] = rid, ("sp-r-del", "Reise löschen", () => SpReiseLoeschen(d, rid), true));
            left.Children.Add(row);
        }
        Control right = sel is null ? P("Wähle links eine Reise – oder leg oben eine an.", Muted) : SpReiseDetail(d, b, sel);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("300,12,*") };
        grid.Children.Add(GeldKarte(new ScrollViewer { Content = left }, "sp-reisen-karte"));
        var rc = GeldKarte(new ScrollViewer { Content = right, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "sp-reise-karte");
        Grid.SetColumn(rc, 2); grid.Children.Add(rc);
        return grid;
    }

    Control SpReiseDetail(ProgramDocument d, SpesenBuch b, SpesenReise r)
    {
        var sp = new StackPanel { Name = "sp-reise-detail", Spacing = Raster.A8, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        var z1 = new WrapPanel();
        z1.Children.Add(GeldBeschriftet("Zweck", GeldFeld(SpesenKey, "sp-r-zweck", r.Zweck, "Zweck der Reise", v => SpReiseFeld(d, "zweck", v), 240)));
        z1.Children.Add(GeldBeschriftet("Ziel", GeldFeld(SpesenKey, "sp-r-ziel", r.Ziel, "Reiseziel", v => SpReiseFeld(d, "ziel", v), 180)));
        sp.Children.Add(z1);
        var z2 = new WrapPanel();
        z2.Children.Add(GeldBeschriftet("Beginn", GeldFeld(SpesenKey, "sp-r-beginn", Spesen.ZeitText(r.Beginn), "Beginn (TT.MM.JJJJ HH:MM)", v => SpReiseFeld(d, "beginn", v), 150)));
        z2.Children.Add(GeldBeschriftet("Ende", GeldFeld(SpesenKey, "sp-r-ende", Spesen.ZeitText(r.Ende), "Ende (TT.MM.JJJJ HH:MM)", v => SpReiseFeld(d, "ende", v), 150)));
        z2.Children.Add(GeldBeschriftet("Kilometer", GeldFeld(SpesenKey, "sp-r-km", BizJson.Num(r.Km), "Gefahrene Kilometer", v => SpReiseFeld(d, "km", v), 90)));
        var fz = new ComboBox { Name = "sp-r-fahrzeug", ItemsSource = new[] { "Auto (0,30 €/km)", "Motorrad, Roller, E-Bike (0,20 €/km)", "Kein eigenes Fahrzeug" }, SelectedIndex = r.Fahrzeug switch { "motor" => 1, "keins" => 2, _ => 0 }, MinWidth = 200 };
        AutomationProperties.SetName(fz, "Fahrzeug");
        fz.SelectionChanged += (_, _) => { var v = fz.SelectedIndex switch { 1 => "motor", 2 => "keins", _ => "pkw" }; if (v != r.Fahrzeug) ProgramRun(SpesenKey, () => SpReiseFeld(d, "fahrzeug", v)); };
        z2.Children.Add(GeldBeschriftet("Fahrzeug", fz));
        sp.Children.Add(z2);
        // T-0820k (W4): mit oder ohne Übernachtung – über Mitternacht ohne Übernachtung gibt es nur einmal 14 €
        var nacht = new CheckBox { Name = "sp-r-uebernachtung", IsChecked = r.MitUebernachtung, Content = "Mit Übernachtung (Hotel, Pension, Schlafwagen)" };
        AutomationProperties.SetName(nacht, "Reise mit Übernachtung");
        ToolTip.SetTip(nacht, "Ohne Übernachtung über Mitternacht: nur einmal die kleine Pauschale, wenn du insgesamt mehr als 8 Stunden weg warst (§ 9 Abs. 4a Satz 3 Nr. 3 EStG).");
        nacht.IsCheckedChanged += (_, _) => { if ((nacht.IsChecked == true) != r.MitUebernachtung) ProgramRun(SpesenKey, () => SpReiseFeld(d, "uebernachtung", nacht.IsChecked == true ? "ja" : "nein")); };
        sp.Children.Add(nacht);
        try
        {
            var s = Spesen.Reise(b, r);
            sp.Children.Add(H("Verpflegung je Tag", Schrift.Zwischentitel));
            sp.Children.Add(P("Gestellte Mahlzeiten ankreuzen (z. B. Frühstück im Hotel) – sie kürzen die Pauschale.", Muted));
            var tab = new Grid { Name = "sp-tage", ColumnDefinitions = new ColumnDefinitions("110,70,110,110,110,*"), MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left };
            var row = 0;
            void Cell(Control c, int col) { Grid.SetRow(c, row); Grid.SetColumn(c, col); tab.Children.Add(c); }
            tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            foreach (var (t, c) in new[] { ("Tag", 0), ("Stunden", 1), ("Frühstück", 2), ("Mittag", 3), ("Abend", 4), ("Pauschale", 5) }) Cell(new TextBlock { Text = t, Foreground = Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = c == 5 ? HorizontalAlignment.Right : HorizontalAlignment.Left }, c);
            for (var i = 0; i < s.Tage.Count; i++)
            {
                var t = s.Tage[i]; var ii = i; row++; tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Cell(new TextBlock { Text = BizJson.Text(t.Tag), Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center }, 0);
                Cell(new TextBlock { Text = t.Stunden >= 24 ? "24" : t.Stunden.ToString("0.#", GeldDe), Foreground = Muted, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center }, 1);
                foreach (var (ch, col) in new[] { ('F', 2), ('M', 3), ('A', 4) })
                {
                    var cc = ch;
                    var cb = new CheckBox { Name = $"sp-mz-{i}-{ch}", IsChecked = t.Gestellt.Contains(ch) };
                    AutomationProperties.SetName(cb, $"{BizJson.Text(t.Tag)}: {(ch == 'F' ? "Frühstück" : ch == 'M' ? "Mittagessen" : "Abendessen")} gestellt");
                    cb.IsCheckedChanged += (_, _) => ProgramRun(SpesenKey, () => SpMahlzeit(d, ii, cc, cb.IsChecked == true));
                    Cell(cb, col);
                }
                Cell(new TextBlock { Text = BizJson.Euro(t.Betrag) + (t.Kuerzung > 0 ? $"  (−{BizJson.Euro(t.Kuerzung)})" : ""), Foreground = Text, FontSize = Schrift.Text, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }, 5);
            }
            sp.Children.Add(tab);
            sp.Children.Add(new TextBlock { Name = "sp-reise-summe", Text = $"Verpflegung {BizJson.Euro(s.Verpflegung)} · Fahrt {BizJson.Euro(s.Fahrt)} · Belege der Reise {BizJson.Euro(s.Belege)} · gesamt {BizJson.Euro(s.Gesamt)}", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException) { sp.Children.Add(new TextBlock { Name = "sp-reise-fehler", Text = ex.Message, Foreground = K4Warn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }); }
        return sp;
    }

    Control SpAbrechnungView(ProgramDocument d, SpesenBuch b)
    {
        var s = Spesen.Summe(b); var p = Spesen.Pruefen(b, SpBelegOrdner);
        var sp = new StackPanel { Name = "sp-abrechnung", Spacing = Raster.A8, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        var kopf = new WrapPanel();
        kopf.Children.Add(GeldKennzahl("sp-k-erstattung", "Zu erstatten", BizJson.Euro(s.Erstattung)));
        kopf.Children.Add(GeldKennzahl("sp-k-belege", "Belege gesamt", BizJson.Euro(s.Belege)));
        kopf.Children.Add(GeldKennzahl("sp-k-verpflegung", "Verpflegung", BizJson.Euro(s.Verpflegung)));
        kopf.Children.Add(GeldKennzahl("sp-k-fahrt", "Kilometer", BizJson.Euro(s.Fahrt)));
        kopf.Children.Add(GeldKennzahl("sp-k-vorsteuer", "Vorsteuer", BizJson.Euro(s.Vorsteuer)));
        sp.Children.Add(kopf);
        sp.Children.Add(H("Nach Kategorie", Schrift.Zwischentitel));
        var tab = new Grid { Name = "sp-kategorien", ColumnDefinitions = new ColumnDefinitions("*,60,110,110,110"), MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left };
        var row = 0;
        void Z(string[] t, bool kopfzeile = false)
        {
            tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < t.Length; c++)
            {
                var tb = new TextBlock { Text = t[c], Foreground = kopfzeile ? Muted : Text, FontSize = kopfzeile ? Schrift.Hilfe : Schrift.Text, HorizontalAlignment = c == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right, Margin = new Thickness(0, 2) };
                Grid.SetRow(tb, row); Grid.SetColumn(tb, c); tab.Children.Add(tb);
            }
            row++;
        }
        Z(["Kategorie", "Anzahl", "Netto", "Vorsteuer", "Brutto"], true);
        foreach (var k in s.Kategorien) Z([k.Kategorie, k.Anzahl.ToString(), BizJson.Euro(k.Netto), BizJson.Euro(k.Vorsteuer), BizJson.Euro(k.Brutto)]);
        sp.Children.Add(tab);
        if (s.FirmaBezahlt > 0) sp.Children.Add(P($"Vom Firmenkonto bezahlt (nicht zu erstatten): {BizJson.Euro(s.FirmaBezahlt)}", Muted));
        sp.Children.Add(H(p.Count == 0 ? "Prüfung: alles in Ordnung" : $"Prüfung: {p.Count} Hinweis(e)", Schrift.Zwischentitel));
        var hi = 0;
        foreach (var (id, text) in p)
        {
            var b2 = new Button { Name = "sp-hinweis-" + hi++, Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = K4Warn, FontSize = Schrift.Text }, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0, 2), HorizontalContentAlignment = HorizontalAlignment.Left };
            ToolTip.SetTip(b2, "Zum Beleg bzw. zur Reise springen");
            b2.Click += (_, _) => { if (b.Belege.Any(x => x.Id == id)) { _spSel[d.Id] = id; _spMode[d.Id] = 0; } else { _spReise[d.Id] = id; _spMode[d.Id] = 1; } Show(SpesenKey); };
            sp.Children.Add(b2);
        }
        sp.Children.Add(P($"Pauschalen: {b.Saetze.Quelle} Stand {b.Saetze.Stand}.", Muted));
        return sp;
    }

    Control SpProperties(ProgramDocument d)
    {
        var b = SpBuch(d); var s = b.Saetze;
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Abrechnung", Schrift.Zwischentitel));
        sp.Children.Add(GeldBeschriftet("Person", GeldFeld(SpesenKey, "sp-person", b.Person, "Name der Person", v => SpEinstellung(d, "person", v))));
        sp.Children.Add(GeldBeschriftet("Zeitraum", GeldFeld(SpesenKey, "sp-zeitraum", b.Zeitraum, "Zeitraum, z. B. November 2026", v => SpEinstellung(d, "zeitraum", v))));
        sp.Children.Add(H("Pauschalen", Schrift.Zwischentitel));
        sp.Children.Add(P($"Stand {s.Stand}. Quelle: {s.Quelle}", Muted));
        sp.Children.Add(new WrapPanel { Children = {
            GeldBeschriftet("Voller Tag (€)", GeldFeld(SpesenKey, "sp-tag24", s.Tag24.ToString("0.00", GeldDe), "Verpflegung voller Tag", v => SpEinstellung(d, "tag24", v), 80)),
            GeldBeschriftet("An-/Abreise (€)", GeldFeld(SpesenKey, "sp-tag8", s.Tag8.ToString("0.00", GeldDe), "Verpflegung An- und Abreisetag", v => SpEinstellung(d, "tag8", v), 80)) } });
        sp.Children.Add(new WrapPanel { Children = {
            GeldBeschriftet("Auto (€/km)", GeldFeld(SpesenKey, "sp-kmpkw", s.KmPkw.ToString("0.00", GeldDe), "Kilometerpauschale Auto", v => SpEinstellung(d, "kmpkw", v), 80)),
            GeldBeschriftet("Andere (€/km)", GeldFeld(SpesenKey, "sp-kmmotor", s.KmMotor.ToString("0.00", GeldDe), "Kilometerpauschale andere Fahrzeuge", v => SpEinstellung(d, "kmmotor", v), 80)) } });
        sp.Children.Add(GeldBeschriftet("Stand der Werte", GeldFeld(SpesenKey, "sp-stand", s.Stand, "Stand der Pauschalen", v => SpEinstellung(d, "stand", v), 120)));
        sp.Children.Add(P("Nur Inland. Auslandspauschalen (BMF-Schreiben je Land) trägt Trendo nicht ein. Keine Steuerberatung.", Muted));
        // T-0820k (W5): DATEV – Nummern der Steuerberatung und Konto für privat Ausgelegtes
        var k = DatevKonten.Laden(_core.DataRoot);
        sp.Children.Add(H("DATEV", Schrift.Zwischentitel));
        sp.Children.Add(new WrapPanel { Children = {
            GeldBeschriftet("Beraternummer", GeldFeld(SpesenKey, "sp-datev-berater", k.Berater, "Beraternummer (von der Steuerberatung)", v => SpEinstellung(d, "berater", v), 110)),
            GeldBeschriftet("Mandantennummer", GeldFeld(SpesenKey, "sp-datev-mandant", k.Mandant, "Mandantennummer (von der Steuerberatung)", v => SpEinstellung(d, "mandant", v), 110)) } });
        var art = new ComboBox { Name = "sp-auslage-art", ItemsSource = Spesen.AuslageArten.Select(a => a.Name).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(Spesen.AuslageArten, a => a.Id == b.Auslage)), MinWidth = 260 };
        AutomationProperties.SetName(art, "Privat Ausgelegtes buchen als");
        art.SelectionChanged += (_, _) => { if (art.SelectedIndex >= 0 && Spesen.AuslageArten[art.SelectedIndex].Id != b.Auslage) ProgramRun(SpesenKey, () => SpEinstellung(d, "auslage", Spesen.AuslageArten[art.SelectedIndex].Id)); };
        sp.Children.Add(GeldBeschriftet("Privat Ausgelegtes und Pauschalen buchen als", art));
        sp.Children.Add(GeldBeschriftet("Konto dafür", GeldFeld(SpesenKey, "sp-auslage-konto", b.AuslageKonto, $"leer = Vorschlag {Spesen.AuslageVorschlag(b.Auslage, k.Kontenrahmen)}", v => SpEinstellung(d, "auslagekonto", v), 110)));
        sp.Children.Add(P($"Vorschlag nach {k.Kontenrahmen}: {Spesen.AuslageVorschlag(b.Auslage, k.Kontenrahmen)} (Stand {Spesen.AuslageStand}). Vom Firmenkonto Bezahltes läuft über das Bankkonto {k.Bank}. Konten mit der Steuerberatung abstimmen.", Muted));
        sp.Children.Add(P(SpWerkzeug("tesseract") is null ? "Texterkennung: Tesseract ist nicht eingerichtet – Werte von Hand eintragen oder unter „Programme“ → „Tesseract OCR“ einrichten (kostenlos, offline)." : "Texterkennung: Tesseract gefunden – Belege werden auf diesem PC gelesen.", Muted));
        return sp;
    }
}
