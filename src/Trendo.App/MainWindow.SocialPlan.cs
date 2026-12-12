using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Business.Social;
using Trendo.Core.Business.Termine;

using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820c STUDIO-SOCIAL-01 „Social Media planen“: Redaktionskalender wie in einem Social-Media-Planer (Vorbilder nur Arbeitsweise:
/// Buffer, Later, Hootsuite, Planoly) – Ideen-Spalte links, Woche oder Monat in der Mitte, Beitrag mit Zählern je Kanal rechts.
/// Trendo veröffentlicht NICHTS: Es gibt nur „Text kopieren und Bild öffnen“, die Person stellt den Beitrag selbst ein.
/// Fachkern: <see cref="SocialPlan"/>. Anforderungen: docs/nachbau/social-media-planen/anforderungen.md.</summary>
public partial class MainWindow
{
    public const string SocialKey = "social-programm";
    const string SocialStudio = "STUDIO-SOCIAL-01";
    /// <summary>Tests: „jetzt“ für Kalender und Status.</summary>
    public static Func<DateTime>? SocialNowOverride { get; set; }
    static DateTime SocialNow => SocialNowOverride?.Invoke() ?? DateTime.Now;
    static readonly CultureInfo SocialDe = CultureInfo.GetCultureInfo("de-DE");
    /// <summary>Tests: zuletzt kopierter Beitragstext und zuletzt geöffnete Bilddatei.</summary>
    public string SocialLastCopy { get; private set; } = "";
    public string SocialLastOpened { get; private set; } = "";

    static readonly IBrush SocialIdee = new ImmutableSolidColorBrush(Color.Parse("#8B95A5"));
    static readonly IBrush SocialEntwurf = new ImmutableSolidColorBrush(Color.Parse("#9DB4D3"));
    static readonly IBrush SocialFlaeche = new ImmutableSolidColorBrush(Color.Parse("#14FFFFFF"));
    static readonly IBrush SocialGewaehlt = new ImmutableSolidColorBrush(Color.Parse("#33C9A227"));
    static readonly IBrush SocialHeute = new ImmutableSolidColorBrush(Color.Parse("#22C9A227"));

    static IBrush SocialStatusFarbe(string s) => s switch { "geplant" => Accent, "erledigt" => K4Good, "entwurf" => SocialEntwurf, _ => SocialIdee };

    public static SocialDaten SocialOf(ProgramDocument d) => SocialPlan.Lesen(d.Data);

    /// <summary>Änderung als EIN Rückgängig-Schritt: neuer Stand wird erst vollständig berechnet (Fehler = nichts geändert), dann geschrieben.</summary>
    public T SocialChange<T>(ProgramDocument d, string label, Func<SocialDaten, T> change)
    {
        var s = SocialOf(d); var r = change(s);
        d.Edit(label, x => SocialPlan.Schreiben(x, s));
        return r;
    }
    void SocialChange(ProgramDocument d, string label, Action<SocialDaten> change) => SocialChange(d, label, s => { change(s); return 0; });

    static DateOnly SocialTag(SocialDaten s) => BizJson.Datum(s.Datum) ?? DateOnly.FromDateTime(SocialNow);
    public static Beitrag? SocialSelected(ProgramDocument d) { var s = SocialOf(d); return s.Beitraege.FirstOrDefault(b => b.Id == s.Auswahl); }

    private void InitSocialPlan() => RegisterProgram(FachTabs, new ProgramSpec(SocialKey, SocialStudio, "Social Media planen")
    {
        Sentence = "Beiträge planen wie in einem Redaktionskalender: Ideen sammeln, Text je Kanal mit Zeichengrenze prüfen, Bild aufs Kanalformat zuschneiden, Termin mit Erinnerung. Trendo veröffentlicht nichts – du kopierst Text und Bild selbst.",
        Folder = "Social Media",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Beitrag"] = 0, ["Ansicht"] = 0, ["Selbst posten"] = 0, ["Austausch"] = 1 },
        Templates =
        [
            new("leer", "Leerer Plan", "Eigene Beiträge planen", () => SocialPlan.Neu(DateOnly.FromDateTime(SocialNow))),
            new("beispiel", "Beispiel: Café", "Drei Beiträge dieser Woche mit Hashtag-Gruppen", () => SocialPlan.Beispiel(DateOnly.FromDateTime(SocialNow))),
        ],
        Ribbon =
        [
            ("Beitrag", [
                new ProgramCmd("soc-add", "Neuer Beitrag", d => SocialAdd(d, null), Primary: true, Tip: "Neue Idee ohne Termin – rechts Text und Kanäle eintragen.") { NoKi = true },
                new ProgramCmd("soc-next", "Nächster Schritt", d => SocialNext(d), Tip: "Idee → Entwurf → geplant → erledigt. „Geplant“ prüft Grenzen und Termin und trägt eine Erinnerung in deinen Kalender ein.") { NoKi = true },
                new ProgramCmd("soc-del", "Löschen", d => SocialDelete(d), Level: 1) { NoKi = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("soc-week", "Woche", d => SocialView(d, "woche")),
                new ProgramCmd("soc-month", "Monat", d => SocialView(d, "monat")),
                new ProgramCmd("soc-today", "Heute", d => SocialGo(d, 0)),
            ]),
            ("Selbst posten", [
                new ProgramCmd("soc-copy", "Text kopieren und Bild öffnen", d => SocialCopyOpen(d), Tip: "Trendo veröffentlicht nichts. Text liegt danach in der Zwischenablage, das Bild öffnet sich – du stellst beides selbst beim Kanal ein.") { NoKi = true },
                new ProgramCmd("soc-crop", "Bild aufs Kanalformat zuschneiden", d => SocialCrop(d), Tip: "Ausschnitt aus der Mitte in der Größe des gewählten Formats – das Original bleibt unverändert.") { NoKi = true },
                new ProgramCmd("soc-edit-img", "In „Bilder bearbeiten“ öffnen", d => SocialImageEditor(d), Level: 1) { NoKi = true },
            ]),
            ("Austausch", [
                new ProgramCmd("soc-csv-in", "CSV einlesen …", d => _ = SocialPickCsv(d), Tip: "Tabelle mit Spalten Datum, Uhrzeit, Kanäle, Status, Titel, Text – z. B. aus LibreOffice Calc oder Excel.") { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("ics", "Termine mit Erinnerung (.ics)", ".ics", (d, f) => { AtomicFile.WriteAllText(f, SocialPlan.IcsExport(SocialOf(d))); return f; }),
            new("csv", "Redaktionsplan (CSV)", ".csv", (d, f) => { AtomicFile.WriteAllText(f, "﻿" + SocialPlan.CsvExport(SocialOf(d))); return f; }),
        ],
        SimpleExports = 2,
        Menus = d =>
        [
            new("Beitrag",
            [
                new("soc-key-add", "Neuer Beitrag", () => ProgramRun(SocialKey, () => SocialAdd(d, null)), "Strg+Umschalt+N"),
                new("soc-key-next", "Nächster Schritt", () => ProgramRun(SocialKey, () => SocialNext(d)), "Strg+Umschalt+E", () => SocialSelected(d) is { Status: not "erledigt" }),
                new("soc-key-copy", "Text kopieren und Bild öffnen", () => ProgramRun(SocialKey, () => SocialCopyOpen(d)), "Strg+Umschalt+C", () => SocialSelected(d) is not null),
            ]),
            new(ProgramMenu.Ansicht,
            [
                new("soc-key-prev", "Zeitraum zurück", () => ProgramRun(SocialKey, () => SocialGo(d, -1)), "Alt+Bild auf"),
                new("soc-key-fwd", "Zeitraum vor", () => ProgramRun(SocialKey, () => SocialGo(d, 1)), "Alt+Bild ab"),
            ]),
        ],
        KiActions = [SocialKiDraft],
        KiHint = "Mit „beitrag.entwerfen“ legst du GENAU EINEN Beitragsentwurf an: titel (kurz), text (fertiger Beitragstext ohne Platzhalter), kanaele (z. B. „instagram, linkedin“), "
               + "hashtags (höchstens 5, mit #), zeit (optional „TT.MM.JJJJ HH:MM“). Halte die Zeichengrenze jedes Kanals ein (X 280, Threads/Mastodon 500, Pinterest 800, Instagram/TikTok 2200, LinkedIn 3000). "
               + "Du veröffentlichst nie und versprichst das auch nicht – der Entwurf bleibt im Plan, die Person stellt ihn selbst ein. "
               + "„beitrag.entwerfen“ ist der einzige Schritt: danach plane nichts weiter (kein Planen, kein Status) – das entscheidet die Person.",
        KiLocked = ["beitraege", "hashtags", "auswahl"],
        KiAllowed = ["ansicht", "datum"],
        KiAllowedValue = (k, v) => k == "ansicht" && v is not ("woche" or "monat") ? "Ansicht ist „woche“ oder „monat“." : k == "datum" && BizJson.Datum(v) is null ? "Datum bitte als JJJJ-MM-TT." : null,
        FirstStepStreifen = true, FirstStep = new("Ersten Beitrag anlegen", "Leg eine Idee an – Text, Kanäle und Termin trägst du rechts ein. Die Zähler zeigen sofort, ob der Text für jeden Kanal passt.",
            d => { SocialAdd(d, null); ProgramShowProperties(SocialKey); }, d => SocialOf(d).Beitraege.Count == 0),
        Workspace = SocialWorkspace, DataCheck = d => SocialOf(d), // T-0820k (K5)
        Properties = SocialProperties,
        Status = d =>
        {
            var s = SocialOf(d);
            string N(string st) => s.Beitraege.Count(b => b.Status == st).ToString(CultureInfo.InvariantCulture);
            var fehler = s.Beitraege.Count(b => SocialPlan.Pruefen(b).Any(f => f.Fehler));
            return $"{s.Beitraege.Count} Beiträge · {N("idee")} Ideen · {N("entwurf")} Entwürfe · {N("geplant")} geplant · {N("erledigt")} erledigt" + (fehler > 0 ? $" · {fehler} über einer Grenze" : "") + " · Trendo veröffentlicht nichts";
        },
        Help = "Links stehen Ideen ohne Termin, in der Mitte der Kalender (Woche oder Monat). Ein Klick wählt einen Beitrag, rechts bearbeitest du Text, Kanäle, Termin und Bild. "
             + "Die Zähler je Kanal rechnen wie der Kanal (Emoji zählen als ein Zeichen, Links bei X und Mastodon pauschal 23). Grenzen mit Stand und Quelle stehen unter jedem Zähler. "
             + "„Nächster Schritt“: Idee → Entwurf → geplant → erledigt. „Geplant“ geht nur ohne Fehler und mit Termin; dann steht eine Erinnerung in „E-Mails & Termine“. "
             + "Trendo veröffentlicht nichts und meldet sich bei keinem Netzwerk an: „Text kopieren und Bild öffnen“ legt den Text in die Zwischenablage und öffnet das Bild – posten tust du selbst. "
             + "Export: Termine als .ics (mit Erinnerung) und der Plan als CSV für Tabellenprogramme.",
    }, "social media", "instagram", "facebook", "linkedin", "tiktok", "pinterest", "redaktionsplan", "redaktionskalender", "beiträge planen", "hashtags", "content planer", "buffer", "hootsuite", "later");

    ProgramKiAction SocialKiDraft => new(new AssistAction("beitrag.entwerfen", "Beitrag entwerfen", ["beitrag", "post", "posting", "entwurf", "instagram", "linkedin", "facebook", "tiktok", "pinterest", "hashtag", "caption", "bildunterschrift"],
        [new AssistParam("titel", "Titel", Required: false), new AssistParam("text", "Text"), new AssistParam("kanaele", "Kanäle"), new AssistParam("hashtags", "Hashtags", Required: false), new AssistParam("zeit", "Termin", Required: false)]),
        (d, a) => SocialChange(d, "KI-Entwurf", s => SocialPlan.KiEntwurf(s, a.GetValueOrDefault("titel") ?? "", a.GetValueOrDefault("text") ?? "", a.GetValueOrDefault("kanaele") ?? "", a.GetValueOrDefault("hashtags") ?? "", a.GetValueOrDefault("zeit") ?? "")),
        (_, _) => [])
    { OnApplyNote = "Der Entwurf steht nach „Ja, behalten“ im Plan (Status Entwurf) – „Rückgängig“ nimmt ihn heraus. Veröffentlicht wird nichts.", MakesFile = false };

    // ---------- Befehle ----------

    public Beitrag SocialAdd(ProgramDocument d, DateOnly? tag)
    {
        var b = SocialChange(d, "Neuer Beitrag", s => SocialPlan.Neuer(s, "", tag));
        ProgramShowProperties(SocialKey); // der neue Beitrag wird rechts bearbeitet – auch in „Einfach“
        _progMsg[SocialKey] = tag is { } t ? $"Neuer Entwurf am {t.ToString("ddd dd.MM.", SocialDe)} – rechts Text und Kanäle eintragen." : "Neue Idee – rechts Text und Kanäle eintragen, Termin später.";
        return b;
    }

    public void SocialSelect(ProgramDocument d, string id) { d.Data["auswahl"] = id; }

    public void SocialDelete(ProgramDocument d)
    {
        var b = SocialSelected(d) ?? throw new InvalidOperationException("Es ist kein Beitrag gewählt.");
        SocialChange(d, "Beitrag gelöscht", s => { s.Beitraege.RemoveAll(x => x.Id == b.Id); s.Auswahl = s.Beitraege.FirstOrDefault()?.Id ?? ""; });
        if (b.KalenderUid.Length > 0) Cal.Delete(b.KalenderUid);
        _progMsg[SocialKey] = $"„{SocialTitle(b)}“ gelöscht – Rückgängig holt ihn zurück." + (b.KalenderUid.Length > 0 ? " Die Erinnerung im Kalender ist entfernt." : "");
    }

    public string SocialNext(ProgramDocument d)
    {
        var b = SocialSelected(d) ?? throw new InvalidOperationException("Erst einen Beitrag wählen.");
        var neu = SocialChange(d, "Status", s => SocialPlan.Weiter(s, b.Id, SocialNow));
        var info = SocialSyncCalendar(d, b.Id);
        _progMsg[SocialKey] = $"„{SocialTitle(b)}“ ist jetzt „{SocialPlan.StatusName(neu)}“." + info;
        return neu;
    }

    /// <summary>Status direkt setzen (Auswahl rechts).</summary>
    public void SocialSetStatus(ProgramDocument d, string id, string status)
    {
        SocialChange(d, "Status", s => SocialPlan.StatusSetzen(s, id, status, SocialNow));
        _progMsg[SocialKey] = $"Status „{SocialPlan.StatusName(status)}“." + SocialSyncCalendar(d, id);
    }

    /// <summary>Kalender abgleichen: „geplant“ mit Termin = Erinnerung im Kalender (E-Mails &amp; Termine), sonst wird sie entfernt. Rückgabe: Satz für die Meldung.</summary>
    string SocialSyncCalendar(ProgramDocument d, string id)
    {
        var s = SocialOf(d); var b = s.Beitraege.FirstOrDefault(x => x.Id == id);
        if (b is null) return "";
        var cal = Cal;
        if (b.Status == "geplant" && SocialPlan.KalenderEintrag(b) is { } ev)
        {
            cal.Add(ev);
            if (b.KalenderUid != ev.Uid) { b.KalenderUid = ev.Uid; d.Track(x => SocialPlan.Schreiben(x, s)); }
            return $" Erinnerung {b.Erinnerung} Minuten vorher steht in „E-Mails & Termine“ ({ev.Start:dd.MM. HH:mm}).";
        }
        if (b.KalenderUid.Length > 0 && cal.Get(b.KalenderUid) is not null) { cal.Delete(b.KalenderUid); return " Die Erinnerung im Kalender ist entfernt."; }
        return "";
    }

    public void SocialView(ProgramDocument d, string view) { d.Set("ansicht", view, "Ansicht"); _progMsg[SocialKey] = view == "monat" ? "Monatsansicht." : "Wochenansicht."; }

    public void SocialGo(ProgramDocument d, int step)
    {
        var s = SocialOf(d); var t = SocialTag(s);
        var neu = step == 0 ? DateOnly.FromDateTime(SocialNow) : s.Ansicht == "monat" ? t.AddMonths(step) : t.AddDays(7 * step);
        d.Set("datum", BizJson.Iso(neu), "Zeitraum");
    }

    static string SocialTitle(Beitrag b) => b.Titel.Length > 0 ? b.Titel : b.Text.Length > 0 ? b.Text[..Math.Min(30, b.Text.Length)].ReplaceLineEndings(" ") + (b.Text.Length > 30 ? " …" : "") : "ohne Titel";

    /// <summary>„Text kopieren und Bild öffnen“ – Trendo veröffentlicht nichts. Text in die Zwischenablage, Bild im Bildbetrachter von Windows.</summary>
    public string SocialCopyOpen(ProgramDocument d)
    {
        var b = SocialSelected(d) ?? throw new InvalidOperationException("Erst einen Beitrag wählen.");
        if (string.IsNullOrWhiteSpace(b.Text) && b.Titel.Length == 0) throw new InvalidOperationException("Der Beitrag hat noch keinen Text zum Kopieren.");
        var text = SocialPlan.KopierText(b, b.Kanaele.FirstOrDefault());
        // T-0820k (W3): erst das Bild prüfen – nur ein lokales Bild, nie .exe, .lnk, .bat oder ein Netzwerkpfad aus Dokument oder CSV
        var bild = b.Bild.Length > 0 ? SocialBild(b) : null;
        if (bild is not null && !File.Exists(bild)) throw new FileNotFoundException("Das Bild des Beitrags gibt es nicht mehr – bitte neu wählen.", bild);
        SocialLastCopy = text;
        var rest = "";
        if (bild is not null)
        {
            SocialLastOpened = bild;
            if (!_opt.Isolated) Launch(bild);
            rest = $" Bild geöffnet: {Path.GetFileName(bild)}.";
        }
        rest += " Jetzt selbst beim Kanal einfügen – Trendo veröffentlicht nichts. Danach „Nächster Schritt“ → erledigt.";
        _core.Audit.Append(CurrentPrincipal.Name, "social.kopieren", $"{b.Id} zeichen={text.Length}");
        _progMsg[SocialKey] = "Text wird in die Zwischenablage gelegt …" + rest;
        SocialClipboardRun = SocialToClipboard(text, rest);
        return text;
    }

    /// <summary>Für Tests: der letzte Zwischenablage-Vorgang.</summary>
    public Task? SocialClipboardRun { get; private set; }

    /// <summary>T-0820k (K6): Zwischenablage abwarten und ehrlich melden – „Text kopiert“ erst, wenn er wirklich drin ist.</summary>
    async Task SocialToClipboard(string text, string rest)
    {
        string msg;
        try
        {
            if (Clipboard is not { } cb) throw new InvalidOperationException("keine Zwischenablage");
            await cb.SetTextAsync(text);
            msg = $"Text kopiert ({new StringInfo(text).LengthInTextElements} Zeichen).";
        }
        catch (Exception e) when (e is InvalidOperationException or System.Runtime.InteropServices.COMException or NotSupportedException or UnauthorizedAccessException or TimeoutException)
        {
            msg = "Der Text kam nicht in die Zwischenablage (Windows hat sie gerade gesperrt). Bitte noch einmal „Text kopieren“ – oder im Feld „Text“ markieren und Strg+C drücken.";
        }
        _progMsg[SocialKey] = msg + rest;
        if (IsShowing(SocialKey)) Show(SocialKey);
    }

    /// <summary>Bild auf das gewählte Kanalformat zuschneiden (Mitte) und auf dessen Pixelmaß bringen; Ergebnis im Ordner „Social Media“, Original bleibt.</summary>
    public string SocialCrop(ProgramDocument d)
    {
        var b = SocialSelected(d) ?? throw new InvalidOperationException("Erst einen Beitrag wählen.");
        if (b.Bild.Length == 0) throw new InvalidOperationException("Der Beitrag hat noch kein Bild – rechts „Bild wählen …“.");
        var quelle = SocialBild(b);
        if (!File.Exists(quelle)) throw new InvalidOperationException("Das Bild des Beitrags gibt es nicht mehr – rechts „Anderes Bild …“.");
        var f = SocialPlan.FormatOf(b.Format) ?? b.Kanaele.Select(SocialPlan.KanalOf).OfType<Kanal>().SelectMany(k => k.Formate).FirstOrDefault()
            ?? throw new InvalidOperationException("Erst einen Kanal wählen – das Format richtet sich nach dem Kanal.");
        using var src = SKBitmap.Decode(quelle) ?? throw new InvalidDataException("Das Bild lässt sich nicht öffnen.");
        var (x, y, w, h) = SocialPlan.Zuschnitt(src.Width, src.Height, f);
        using var dst = new SKBitmap(f.Breite, f.Hoehe, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (var c = new SKCanvas(dst))
        using (var img = SKImage.FromBitmap(src))
            c.DrawImage(img, new SKRect(x, y, x + w, y + h), new SKRect(0, 0, f.Breite, f.Hoehe), new SKSamplingOptions(SKCubicResampler.Mitchell), null);
        var png = Path.GetExtension(b.Bild).Equals(".png", StringComparison.OrdinalIgnoreCase);
        var dir = WorkFolder("Social Media"); var stem = DevStudio.SafeName($"{Path.GetFileNameWithoutExtension(b.Bild)} {f.Breite}x{f.Hoehe}");
        var file = Path.Combine(dir, stem + (png ? ".png" : ".jpg"));
        for (var n = 2; File.Exists(file); n++) file = Path.Combine(dir, $"{stem} ({n}){(png ? ".png" : ".jpg")}");
        using (var im = SKImage.FromBitmap(dst)) using (var data = im.Encode(png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg, 92))
            AtomicFile.WriteAllBytes(file, data.ToArray());
        SocialChange(d, "Bild zugeschnitten", s => { var x2 = SocialPlan.Hole(s, b.Id); x2.Bild = file; x2.Format = f.Id; });
        _progMsg[SocialKey] = $"Zugeschnitten auf {f.Name}: {file} – das Original bleibt unverändert.";
        NotifyFileResult(_progMsg[SocialKey]);
        return file;
    }

    /// <summary>Bild des Beitrags als neues Dokument in „Bilder bearbeiten“ (Text, Rahmen, Farben).</summary>
    public void SocialImageEditor(ProgramDocument d)
    {
        var b = SocialSelected(d) ?? throw new InvalidOperationException("Erst einen Beitrag wählen.");
        if (b.Bild.Length == 0) throw new InvalidOperationException("Der Beitrag hat noch kein Bild.");
        var bild = SocialBild(b);
        if (!File.Exists(bild)) throw new InvalidOperationException("Das Bild des Beitrags gibt es nicht mehr.");
        var doc = ProgramNew(BK, SocialPlan.FormatOf(b.Format) is { Hoehe: > 1500 } ? "hoch" : "quadrat");
        ImgAddDecoded(doc, bild, Path.GetFileName(bild));
        _progMsg[SocialKey] = "Bild in „Bilder bearbeiten“ geöffnet.";
        Trendo.App.UiThread.Post(() => Show(BK));
    }

    /// <summary>T-0820k (W3): Bildpfad eines Beitrags vor jedem Lesen, Zeichnen und Öffnen prüfen (Dokument und CSV können fremd sein).</summary>
    static string SocialBild(Beitrag b) =>
        SichererPfad.Grund(b.Bild, SichererPfad.BildEndungen, out var voll) is { } grund ? throw new InvalidOperationException("Dieses Bild öffnet Trendo nicht: " + grund) : voll;

    public void SocialSetImage(ProgramDocument d, string id, string file)
    {
        if (SichererPfad.Grund(file, SichererPfad.BildEndungen, out var voll) is { } grund) throw new InvalidOperationException(grund);
        file = voll;
        if (!File.Exists(file)) throw new FileNotFoundException("Die Datei gibt es nicht.", file);
        if (!Trendo.Core.Sys.MediaLibrary.Pictures.Contains(Path.GetExtension(file).ToLowerInvariant())) throw new InvalidOperationException("Das ist kein Bild (JPG, PNG, WebP).");
        SocialChange(d, "Bild", s => SocialPlan.Hole(s, id).Bild = file);
        var sz = SocialImageSize(file);
        _progMsg[SocialKey] = $"Bild gewählt: {Path.GetFileName(file)}" + (sz is { } z ? $" ({z.W} × {z.H})." : ".");
    }

    async Task SocialPickImage(ProgramDocument d, string id)
    {
        if (await PickMediaFile("soc-img", "Bild zum Beitrag", ["*.jpg", "*.jpeg", "*.png", "*.webp"]) is { } f) ProgramRun(SocialKey, () => SocialSetImage(d, id, f));
    }

    async Task SocialPickCsv(ProgramDocument d)
    {
        if (await PickMediaFile("soc-csv", "Redaktionsplan (CSV)", ["*.csv", "*.txt"]) is { } f) ProgramRun(SocialKey, () => SocialImportCsv(d, f));
    }

    public (int Neu, IReadOnlyList<string> Uebersprungen) SocialImportCsv(ProgramDocument d, string file)
    {
        var text = File.ReadAllText(file);
        var r = SocialChange(d, "CSV eingelesen", s => SocialPlan.CsvImport(s, text));
        _progMsg[SocialKey] = $"{r.Neu} Beiträge aus „{Path.GetFileName(file)}“ übernommen" + (r.Uebersprungen.Count > 0 ? $", {r.Uebersprungen.Count} Zeilen übersprungen ({string.Join("; ", r.Uebersprungen.Take(3))})." : ".");
        return (r.Neu, r.Uebersprungen);
    }

    static (int W, int H)? SocialImageSize(string file)
    {
        try { using var codec = SKCodec.Create(file); return codec is null ? null : (codec.Info.Width, codec.Info.Height); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    // ---------- Oberfläche ----------

    Control SocialWorkspace(ProgramDocument d)
    {
        var s = SocialOf(d); var tag = SocialTag(s); var heute = DateOnly.FromDateTime(SocialNow);
        var root = new StackPanel { Name = "soc-work", [WorkSurface.KindProperty] = "Redaktionsplan (Woche/Monat, Beiträge, Ideen – wie Buffer)", Spacing = Raster.A12, Margin = new Thickness(Raster.A4, 0, Raster.A8, Raster.A4) };

        // Kopfzeile: Zeitraum und Ansicht
        var monat = s.Ansicht == "monat";
        var range = monat ? tag.ToString("MMMM yyyy", SocialDe) : $"Woche {ISOWeek.GetWeekOfYear(tag.ToDateTime(TimeOnly.MinValue))} · {SocialPlan.Montag(tag):dd.MM.} – {SocialPlan.Montag(tag).AddDays(6):dd.MM.yyyy}";
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = {
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A4, Children = {
                KrBtn("soc-prev", "Zurück", () => SocialGo(d, -1), key: SocialKey), KrBtn("soc-go-today", "Heute", () => SocialGo(d, 0), key: SocialKey), KrBtn("soc-fwd", "Vor", () => SocialGo(d, 1), key: SocialKey) } },
            Pos(new TextBlock { Name = "soc-range", Text = range, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A12, 0) }, 1),
            Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A4, Children = {
                SocialToggle("soc-view-week", "Woche", !monat, () => SocialView(d, "woche")), SocialToggle("soc-view-month", "Monat", monat, () => SocialView(d, "monat")) } }, 2) } };
        root.Children.Add(head);
        root.Children.Add(P("Trendo veröffentlicht nichts und meldet sich bei keinem Netzwerk an. Zum Posten: Beitrag wählen → „Text kopieren und Bild öffnen“ → selbst beim Kanal einfügen.", Muted));

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("220,12,*") };
        // Ideen ohne Termin
        var ideas = new StackPanel { Name = "soc-ideas", Spacing = Raster.A4, Children = { H($"Ideen ohne Termin ({SocialPlan.OhneTermin(s).Count})", Schrift.Text) } };
        var n = 0;
        foreach (var b in SocialPlan.OhneTermin(s)) ideas.Children.Add(SocialCard(d, s, b, "soc-idea-" + n++, false));
        if (n == 0) ideas.Children.Add(P("Keine offenen Ideen.", Muted));
        ideas.Children.Add(KrBtn("soc-idea-add", "Idee hinzufügen", () => SocialAdd(d, null), key: SocialKey));
        grid.Children.Add(KrCard(ideas, "soc-ideas-card"));
        grid.Children.Add(Pos(KrCard(monat ? SocialMonth(d, s, tag, heute) : SocialWeek(d, s, tag, heute), "soc-cal-card"), 2));
        root.Children.Add(grid);

        // Hashtag-Sammlung (häufig benutzt)
        var oft = SocialPlan.Haeufig(s).Take(12).ToList();
        if (oft.Count > 0)
        {
            var wp = new WrapPanel { Name = "soc-tags-often" };
            foreach (var (t, c) in oft) wp.Children.Add(BueroChip($"{t} · {c}", SocialFlaeche));
            root.Children.Add(KrCard(new StackPanel { Spacing = Raster.A8, Children = { H("Am häufigsten benutzt", Schrift.Text), wp } }, "soc-tags-card"));
        }
        BueroFileDrop(root, SocialKey, BueroExt([".jpg", ".jpeg", ".png", ".webp", ".csv"]), "Bilder (JPG, PNG, WebP) oder einen Plan als CSV", (dd, files) =>
        {
            foreach (var f in files)
            {
                if (Path.GetExtension(f).Equals(".csv", StringComparison.OrdinalIgnoreCase)) { SocialImportCsv(dd, f); continue; }
                var b = SocialSelected(dd) ?? SocialAdd(dd, null);
                SocialSetImage(dd, b.Id, f);
            }
        });
        return root;
    }

    Button SocialToggle(string name, string label, bool on, Action run)
    {
        var b = KrBtn(name, label, run, key: SocialKey);
        if (on) { b.Background = SocialGewaehlt; b.FontWeight = FontWeight.SemiBold; }
        AutomationProperties.SetName(b, label + (on ? " (gewählt)" : ""));
        return b;
    }

    Control SocialWeek(ProgramDocument d, SocialDaten s, DateOnly tag, DateOnly heute)
    {
        var g = new Grid { Name = "soc-week", ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", 7))) };
        var i = 0;
        foreach (var day in SocialPlan.Woche(tag))
        {
            var col = new StackPanel { Spacing = Raster.A4, Margin = new Thickness(Raster.A4, 0) };
            col.Children.Add(new TextBlock { Text = day.ToString("ddd dd.MM.", SocialDe), Foreground = day == heute ? Accent : Muted, FontSize = Schrift.Hilfe, FontWeight = day == heute ? FontWeight.SemiBold : FontWeight.Normal });
            var k = 0; var dd = day;
            foreach (var b in SocialPlan.AmTag(s, day)) col.Children.Add(SocialCard(d, s, b, $"soc-day-{i}-{k++}", true));
            var add = KrBtn($"soc-day-{i}-add", "Hinzufügen", () => SocialAdd(d, dd), key: SocialKey);
            add.Opacity = 0.75; ToolTip.SetTip(add, $"Neuer Beitrag am {day.ToString("dddd, dd.MM.", SocialDe)}");
            col.Children.Add(add);
            var cell = new Border { Child = col, Padding = new Thickness(0, Raster.A4), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = day == heute ? SocialHeute : null, MinHeight = 220 };
            g.Children.Add(Pos(cell, i));
            // Idee auf einen Tag ziehen geht über das Kontextmenü „Auf Tag legen“ – hier: Bild auf den Tag ziehen = neuer Entwurf mit Bild
            BueroFileDrop(cell, SocialKey, BueroExt([".jpg", ".jpeg", ".png", ".webp"]), "Bilder (JPG, PNG, WebP)", (doc, files) => { foreach (var f in files) { var b = SocialAdd(doc, dd); SocialSetImage(doc, b.Id, f); } });
            i++;
        }
        return g;
    }

    Control SocialMonth(ProgramDocument d, SocialDaten s, DateOnly tag, DateOnly heute)
    {
        var days = SocialPlan.Monat(tag); var weeks = days.Count / 7;
        var g = new Grid { Name = "soc-month", ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", 7))), RowDefinitions = new RowDefinitions("Auto," + string.Join(",", Enumerable.Repeat("Auto", weeks))) };
        for (var c = 0; c < 7; c++) { var h = new TextBlock { Text = SocialPlan.Woche(tag)[c].ToString("ddd", SocialDe), Foreground = Muted, FontSize = Schrift.Hilfe, Margin = new Thickness(Raster.A4) }; g.Children.Add(Pos(h, c)); }
        for (var i = 0; i < days.Count; i++)
        {
            var day = days[i]; var dd = day;
            var sp = new StackPanel { Spacing = 2 };
            var num = new Button { Name = $"soc-mday-{i}", Content = day.Day.ToString(CultureInfo.InvariantCulture), Padding = new Thickness(Raster.A4, 0), Background = null, Foreground = day.Month == tag.Month ? (day == heute ? Accent : Text) : Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(num, $"Neuer Beitrag am {day.ToString("dddd, dd.MM.yyyy", SocialDe)}");
            ToolTip.SetTip(num, "Neuer Beitrag an diesem Tag");
            num.Click += (_, _) => ProgramRun(SocialKey, () => SocialAdd(d, dd));
            sp.Children.Add(num);
            var k = 0;
            foreach (var b in SocialPlan.AmTag(s, day).Take(3)) sp.Children.Add(SocialChip(d, s, b, $"soc-m-{i}-{k++}"));
            var more = SocialPlan.AmTag(s, day).Count - 3;
            if (more > 0) sp.Children.Add(new TextBlock { Text = $"+{more} weitere", Foreground = Muted, FontSize = Schrift.Hilfe });
            var cell = new Border { Child = sp, MinHeight = 86, Margin = new Thickness(1), Padding = new Thickness(2), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = day == heute ? SocialHeute : SocialFlaeche };
            Grid.SetRow(cell, 1 + i / 7); Grid.SetColumn(cell, i % 7);
            g.Children.Add(cell);
        }
        return g;
    }

    Control SocialChip(ProgramDocument d, SocialDaten s, Beitrag b, string name)
    {
        var id = b.Id; var t = SocialPlan.ZeitOf(b);
        var btn = new Button { Name = name, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(Raster.A4, 1),
            Background = id == s.Auswahl ? SocialGewaehlt : null, BorderBrush = SocialStatusFarbe(b.Status), BorderThickness = new Thickness(3, 0, 0, 0),
            Content = new TextBlock { Text = $"{t:HH:mm} {SocialTitle(b)}", Foreground = Text, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } };
        AutomationProperties.SetName(btn, $"{SocialTitle(b)}, {SocialPlan.StatusName(b.Status)}, {t:dd.MM. HH:mm}");
        btn.Click += (_, _) => { SocialSelect(d, id); ProgramShowProperties(SocialKey); Show(SocialKey); };
        btn.ContextMenu = SocialMenu(d, b, name);
        return btn;
    }

    Control SocialCard(ProgramDocument d, SocialDaten s, Beitrag b, string name, bool zeit)
    {
        var id = b.Id; var t = SocialPlan.ZeitOf(b);
        var fehler = SocialPlan.Pruefen(b).Count(f => f.Fehler);
        var kan = string.Join(" · ", b.Kanaele.Select(k => SocialPlan.KanalOf(k)?.Name ?? k));
        var lines = new StackPanel { Spacing = 1, Children = {
            new TextBlock { Text = (zeit && t is { } tt ? tt.ToString("HH:mm", CultureInfo.InvariantCulture) + "  " : "") + SocialTitle(b), Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
            new TextBlock { Text = SocialPlan.StatusName(b.Status) + (kan.Length > 0 ? " · " + kan : ""), Foreground = Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } };
        if (fehler > 0) lines.Children.Add(new TextBlock { Name = name + "-warn", Text = fehler == 1 ? "1 Grenze überschritten" : $"{fehler} Grenzen überschritten", Foreground = K4Bad, FontSize = Schrift.Hilfe });
        var btn = new Button { Name = name, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(Raster.A8, Raster.A4),
            Background = id == s.Auswahl ? SocialGewaehlt : SocialFlaeche, BorderBrush = SocialStatusFarbe(b.Status), BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(Raster.EckeKlein), Content = lines };
        AutomationProperties.SetName(btn, $"{SocialTitle(b)}, {SocialPlan.StatusName(b.Status)}" + (t is { } x ? $", {x:dd.MM. HH:mm}" : ", ohne Termin") + (fehler > 0 ? ", Grenze überschritten" : ""));
        btn.Click += (_, _) => { SocialSelect(d, id); ProgramShowProperties(SocialKey); Show(SocialKey); };
        btn.ContextMenu = SocialMenu(d, b, name);
        return btn;
    }

    ContextMenu SocialMenu(ProgramDocument d, Beitrag b, string name)
    {
        var id = b.Id; var tag = SocialTag(SocialOf(d));
        return BueroMenu(SocialKey, name + "-menu", () => SocialSelect(d, id),
            ("soc-ctx-next", "Nächster Schritt", () => SocialNext(d), b.Status != "erledigt"),
            ("soc-ctx-copy", "Text kopieren und Bild öffnen", () => SocialCopyOpen(d), b.Text.Length > 0 || b.Titel.Length > 0),
            ("soc-ctx-today", "Auf heute legen", () => SocialChange(d, "Auf Tag gelegt", s => SocialPlan.AufTag(s, id, DateOnly.FromDateTime(SocialNow))), true),
            ("soc-ctx-tomorrow", "Einen Tag später", () => SocialChange(d, "Auf Tag gelegt", s => SocialPlan.AufTag(s, id, (SocialPlan.ZeitOf(SocialPlan.Hole(s, id)) is { } t ? DateOnly.FromDateTime(t) : tag).AddDays(1))), true),
            ("soc-ctx-idea", "Termin entfernen (zurück zu den Ideen)", () => { SocialChange(d, "Termin entfernt", s => { var x = SocialPlan.Hole(s, id); x.Zeit = ""; if (x.Status == "geplant") x.Status = "entwurf"; }); SocialSyncCalendar(d, id); }, b.Zeit.Length > 0),
            ("-", "", () => { }, true),
            ("soc-ctx-del", "Löschen", () => SocialDelete(d), true));
    }

    Control SocialProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "soc-props", Spacing = Raster.A8 };
        var s = SocialOf(d); var b = s.Beitraege.FirstOrDefault(x => x.Id == s.Auswahl);
        if (b is null)
        {
            sp.Children.Add(P("Kein Beitrag gewählt. Links eine Idee oder im Kalender einen Beitrag anklicken.", Muted));
            sp.Children.Add(SocialHashtagPanel(d, s, null));
            return sp;
        }
        var id = b.Id;
        void Set(string label, Action<Beitrag> a) => SocialChange(d, label, x => a(SocialPlan.Hole(x, id)));

        sp.Children.Add(new Border { Name = "soc-status-line", Padding = new Thickness(Raster.A8, Raster.A4), CornerRadius = new CornerRadius(Raster.EckeKlein), BorderBrush = SocialStatusFarbe(b.Status), BorderThickness = new Thickness(3, 0, 0, 0), Background = SocialFlaeche,
            Child = new TextBlock { Text = $"{SocialPlan.StatusName(b.Status)}" + (b.Herkunft == "ki" ? " · Entwurf der KI" : b.Herkunft == "csv" ? " · aus CSV" : "") + (Terminbuchung.Zeit(b.ErledigtAm) is { } ea ? $" · erledigt am {ea:dd.MM.yyyy HH:mm}" : ""), Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold } });
        sp.Children.Add(BueroLabeled("Titel (für dich, bei Pinterest der Pin-Titel)", BueroBox("soc-f-titel", b.Titel, "z. B. Neue Herbstkarte", t => Set("Titel", x => x.Titel = t.Trim()))));

        // Text mit Zählern je Kanal (aktualisiert beim Tippen, ohne Neuzeichnen)
        var counters = new StackPanel { Name = "soc-counters", Spacing = 2 };
        void Count(string text)
        {
            counters.Children.Clear();
            var tags = SocialPlan.HashtagsIn(text).Count;
            foreach (var k in b.Kanaele.Select(SocialPlan.KanalOf).OfType<Kanal>())
            {
                var n = SocialPlan.Zeichen(text, k); var over = n > k.MaxZeichen; var tagOver = k.MaxHashtags > 0 && tags > k.MaxHashtags;
                counters.Children.Add(new TextBlock { Name = "soc-count-" + k.Id, Text = $"{k.Name}: {n.ToString("N0", SocialDe)} / {k.MaxZeichen.ToString("N0", SocialDe)} Zeichen" + (k.Id == "x" ? " (gewichtet: Emoji und CJK zählen 2)" : "") + (k.MaxHashtags > 0 ? $" · {tags} / {k.MaxHashtags} Hashtags" : ""),
                    Foreground = over || tagOver ? K4Bad : n > k.MaxZeichen * 0.9 ? K4Warn : Muted, FontSize = Schrift.Hilfe });
                if (k.Id == "x") ToolTip.SetTip(counters.Children[^1], $"Gewichtete Zählung wie bei X. Quelle: {SocialPlan.XZaehlungQuelle} (Stand {k.Stand})."); // T-0820k (K2)
            }
        }
        var textBox = BueroBox("soc-f-text", b.Text, "Beitragstext mit Hashtags", t => Set("Text", x => x.Text = t), true);
        textBox.MinHeight = 140;
        textBox.TextChanged += (_, _) => Count(textBox.Text ?? "");
        Count(b.Text);
        sp.Children.Add(BueroLabeled("Text", textBox));
        sp.Children.Add(counters);

        // Kanäle
        var kw = new WrapPanel { Name = "soc-channels" };
        foreach (var k in SocialPlan.Kanaele)
        {
            var kid = k.Id;
            var cb = new CheckBox { Name = "soc-ch-" + k.Id, Content = k.Name, IsChecked = b.Kanaele.Contains(k.Id), Foreground = Text, FontSize = Schrift.Hilfe, Margin = new Thickness(0, 0, Raster.A8, 0) };
            ToolTip.SetTip(cb, $"{k.Name}: höchstens {k.MaxZeichen.ToString("N0", SocialDe)} Zeichen" + (k.MaxHashtags > 0 ? $", {k.MaxHashtags} Hashtags" : "") + (k.MaxTitel > 0 ? $", Titel {k.MaxTitel}" : "") + $". Quelle: {k.Quelle} (Stand {k.Stand}).");
            cb.IsCheckedChanged += (_, _) => { var on = cb.IsChecked == true; if (on != b.Kanaele.Contains(kid)) ProgramRun(SocialKey, () => Set("Kanal", x => { x.Kanaele.Remove(kid); if (on) x.Kanaele.Add(kid); })); };
            kw.Children.Add(cb);
        }
        sp.Children.Add(BueroLabeled("Kanäle", kw));

        // Termin und Status
        var zeitText = SocialPlan.ZeitOf(b) is { } zt ? zt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : "";
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*"), Children = {
            BueroLabeled("Termin (TT.MM.JJJJ HH:MM)", BueroBox("soc-f-zeit", zeitText, "leer = Idee ohne Termin", t => ProgramRun(SocialKey, () => { Set("Termin", x => { x.Zeit = SocialPlan.ZeitLesen(t); if (x.Zeit.Length > 0 && x.Status == "idee") x.Status = "entwurf"; }); SocialSyncCalendar(d, id); }))),
            Pos(BueroLabeled("Erinnerung (Minuten vorher)", BueroBox("soc-f-remind", b.Erinnerung.ToString(CultureInfo.InvariantCulture), "30", t => ProgramRun(SocialKey, () =>
            {
                if (!int.TryParse(t.Trim(), out var m) || m is < 0 or > 10080) throw new FormatException("Erinnerung bitte in Minuten (0 bis 10080).");
                Set("Erinnerung", x => x.Erinnerung = m); SocialSyncCalendar(d, id);
            }))), 2) } });
        sp.Children.Add(BueroLabeled("Status", BueroCombo(SocialKey, "soc-f-status", SocialPlan.StatusFolge.Select(x => (x, SocialPlan.StatusName(x))), b.Status, v => SocialSetStatus(d, id, v), 160)));

        // Bild
        sp.Children.Add(H("Bild", Schrift.Text));
        var bildOk = SichererPfad.LokalesBild(b.Bild); // T-0820k (W3): Netzwerkpfade und fremde Endungen werden nicht gelesen
        var bildDa = bildOk is not null && File.Exists(bildOk);
        var size = bildDa ? SocialImageSize(bildOk!) : null;
        if (b.Bild.Length > 0)
            sp.Children.Add(new TextBlock { Name = "soc-img-name", Text = bildDa ? $"{Path.GetFileName(bildOk)}" + (size is { } z ? $" · {z.W} × {z.H}" : "") : (bildOk is null ? "Bild nicht erlaubt (kein lokales Bild): " : "Bild fehlt: ") + Path.GetFileName(b.Bild), Foreground = bildDa ? Text : K4Warn, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis });
        var formats = b.Kanaele.Select(SocialPlan.KanalOf).OfType<Kanal>().SelectMany(k => k.Formate.Select(f => (f.Id, $"{k.Name}: {f.Name}"))).DistinctBy(x => x.Id).ToList();
        if (formats.Count > 0) sp.Children.Add(BueroLabeled("Format zum Zuschneiden", BueroCombo(SocialKey, "soc-f-format", formats, b.Format.Length > 0 ? b.Format : formats[0].Id, v => Set("Format", x => x.Format = v), 220)));
        sp.Children.Add(new WrapPanel { Children = {
            KrBtn("soc-img-pick", b.Bild.Length > 0 ? "Anderes Bild …" : "Bild wählen …", () => _ = SocialPickImage(d, id), key: SocialKey).Also(x => x.Margin = new Thickness(0, 0, Raster.A8, Raster.A8)),
            KrBtn("soc-img-crop", "Zuschneiden", () => SocialCrop(d), key: SocialKey).Also(x => { x.Margin = new Thickness(0, 0, Raster.A8, Raster.A8); x.IsEnabled = size is not null && formats.Count > 0; }),
            KrBtn("soc-img-clear", "Bild entfernen", () => Set("Bild entfernt", x => x.Bild = ""), key: SocialKey).Also(x => { x.Margin = new Thickness(0, 0, 0, Raster.A8); x.IsEnabled = b.Bild.Length > 0; }) } });

        // Prüfung
        var befunde = SocialPlan.Pruefen(b, size, SocialNow);
        var fb = new StackPanel { Name = "soc-findings", Spacing = 2 };
        if (befunde.Count == 0) fb.Children.Add(new TextBlock { Text = "Passt für alle gewählten Kanäle.", Foreground = K4Good, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        foreach (var f in befunde.OrderByDescending(f => f.Fehler)) fb.Children.Add(new TextBlock { Text = f.Text, Foreground = f.Fehler ? K4Bad : K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(fb);

        sp.Children.Add(new WrapPanel { Children = {
            KrBtn("soc-copy-btn", "Text kopieren und Bild öffnen", () => SocialCopyOpen(d), key: SocialKey).Also(x => x.Margin = new Thickness(0, 0, Raster.A8, Raster.A8)),
            KrBtn("soc-next-btn", b.Status switch { "idee" => "Zum Entwurf machen", "entwurf" => "Planen", "geplant" => "Als erledigt markieren", _ => "Erledigt" }, () => SocialNext(d), key: SocialKey).Also(x => { x.Margin = new Thickness(0, 0, 0, Raster.A8); x.IsEnabled = b.Status != "erledigt"; }) } });
        sp.Children.Add(P("Trendo veröffentlicht nichts. „Als erledigt markieren“ erst, wenn du den Beitrag selbst eingestellt hast.", Muted));
        sp.Children.Add(BueroLabeled("Notiz", BueroBox("soc-f-notiz", b.Notiz, "z. B. Foto von Erika abwarten", t => Set("Notiz", x => x.Notiz = t), true)));
        sp.Children.Add(SocialHashtagPanel(d, s, b));
        return sp;
    }

    /// <summary>Hashtag-Sammlung: Gruppen anlegen, ändern und in den gewählten Beitrag einfügen.</summary>
    Control SocialHashtagPanel(ProgramDocument d, SocialDaten s, Beitrag? b)
    {
        var sp = new StackPanel { Name = "soc-hashtags", Spacing = Raster.A4, Children = { H("Hashtag-Sammlung", Schrift.Text) } };
        var i = 0;
        foreach (var g in s.Hashtags)
        {
            var name = g.Name; var n = i++;
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = {
                new StackPanel { Children = { new TextBlock { Text = g.Name, Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = g.Tags.Count > 0 ? string.Join(" ", g.Tags) : "noch leer", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap } } } } };
            if (b is not null)
            {
                var bid = b.Id;
                var ins = KrBtn($"soc-tags-{n}-insert", "Einfügen", () =>
                {
                    var c = SocialChange(d, "Hashtags", x => SocialPlan.TagsEinfuegen(SocialPlan.Hole(x, bid), x.Hashtags.First(y => y.Name == name).Tags));
                    _progMsg[SocialKey] = c == 0 ? "Alle Hashtags der Gruppe stehen schon im Text." : $"{c} Hashtags eingefügt.";
                }, key: SocialKey);
                ins.IsEnabled = g.Tags.Count > 0; AutomationProperties.SetName(ins, $"Hashtags der Gruppe {g.Name} einfügen");
                row.Children.Add(Pos(ins, 1));
            }
            sp.Children.Add(row);
        }
        var gName = BueroBox("soc-group-name", "", "Gruppe, z. B. Aktion", _ => { });
        var gTags = BueroBox("soc-group-tags", "", "#angebot #wochenende", _ => { });
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,4,2*,4,Auto"), Children = { gName, Pos(gTags, 2),
            Pos(KrBtn("soc-group-save", "Speichern", () =>
            {
                var nm = gName.Text ?? ""; var tg = gTags.Text ?? "";
                SocialChange(d, "Hashtag-Gruppe", x => SocialPlan.GruppeSetzen(x, nm, tg));
                _progMsg[SocialKey] = $"Hashtag-Gruppe „{nm.Trim()}“ gespeichert.";
            }, key: SocialKey), 4) } });
        sp.Children.Add(P("Gleicher Name ersetzt die Gruppe. Leerzeichen und Sonderzeichen fallen aus Hashtags heraus.", Muted));
        return sp;
    }
}
