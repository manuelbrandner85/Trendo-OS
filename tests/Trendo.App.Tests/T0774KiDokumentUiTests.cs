using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Headless.XUnit;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0774 (Q1 „KI schreibt ins offene Dokument statt in TXT-Dateien“): PDF-Werkstatt und Dokumente scannen hängen an der einen Kette (<see cref="AssistChain"/>).
/// Vorher schrieb die KI nur <c>pdf-auftrag.txt</c> bzw. <c>scan-auftrag.txt</c>, und die Kette kannte nur Einstellungen („dokument.setzen“) – keine Fachaktion, keine PDF.
/// Jetzt: Klick in der Auftragszeile → KI-Plan → Vorschau (noch keine Datei) → „Ja, behalten“ → echte PDF + EIN Rückgängig-Schritt → Rückgängig legt die PDF beiseite.
/// In den ersten Tests ist die KI ersetzt (feste Antwort); <see cref="Real_local_ki"/> läuft mit dem Ollama-Modell dieses PCs (nur mit TRENDO_T0774_ECHT=&lt;Belegordner&gt;).
[Collection("Claude")]
public class T0774KiDokument_Ui
{
    const string Pw = MainWindow.PwKey, Scan = MainWindow.ScanKey;
    static readonly (double X, double Y)[] Quad = [(130, 45), (465, 75), (505, 410), (85, 380)];

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Systems = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Systems.Add(messages[0].Content); return Task.FromResult(reply(messages[^1].Content)); }
    }

    [AvaloniaTheory(DisplayName = "T-0830c KI-Leiste: „Schließen“ steht immer oben rechts im sichtbaren Teil, auch nach einem langen Plan in einem niedrigen Fenster, und schließt")]
    [InlineData(1080)] [InlineData(900)] [InlineData(820)] [InlineData(760)] [InlineData(700)]
    public async Task Schliessen_sichtbar(int hoehe)
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plans([.. Enumerable.Range(1, 8).Select(i => ("pdf.seiten_heraus", new JsonObject { ["seiten"] = $"1-{i % 5 + 1}" }))]))]; OpenPw(w, root); w.Height = hoehe; w.Width = 1366; Settle();
            Assert.Equal("fehler", await Send(w, "Zieh acht Mal Seiten als neue Dateien heraus und fang vorn an")); Settle();
            var zu = w.Find<Button>("assist-close"); var leiste = w.Find<StackPanel>("assist-panel"); Assert.InRange(Avalonia.VisualExtensions.TranslatePoint(zu, default, leiste)!.Value.Y, -2, 12);
            RealClick(w, zu); Settle(); Assert.Null(w.TryFind<Button>("assist-close")); // ohne vorher hinzurollen
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static string Plans(params (string Action, JsonObject Args)[] steps) => new JsonObject { ["steps"] = new JsonArray([.. steps.Select(x => (JsonNode)new JsonObject { ["action"] = x.Action, ["args"] = x.Args })]) }.ToJsonString();
    static JsonObject Set(string pfad, string wert) => new() { ["pfad"] = pfad, ["wert"] = wert };

    /// <summary>Auftrag schicken und warten, bis die Kette steht (Vorschau oder Fehler). Gibt die Phase zurück.</summary>
    static async Task<string> Send(MainWindow w, string prompt)
    {
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        await Until(() => w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen");
        return w.AssistLast!.Value.Phase;
    }

    /// <summary>Alle PDF-Dateien unter dem Ergebnis-Ordner der Werkstatt (ohne „.rueckgaengig“).</summary>
    static List<string> OutPdfs(string root) => Directory.Exists(root) ? [.. Directory.GetFiles(root, "*.pdf", SearchOption.AllDirectories).Where(f => !f.Contains(".rueckgaengig") && f.Contains("Ergebnisse"))] : [];
    static async Task Until(Func<bool> ok, int ms = 10000) { for (var i = 0; i < ms / 20 && !ok(); i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok()); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();
    static int Pages(string pdf) { using var d = PdfSharp.Pdf.IO.PdfReader.Open(pdf, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import); return d.PageCount; }
    static List<string> Results(ProgramDocument d) => [.. d.List("results").Select(r => r!["file"].AsText()!)];

    /// <summary>PDF-Werkstatt über die Oberfläche öffnen (Vorlage „Seiten ordnen“) und eine fünfseitige PDF mit „Dateien hinzufügen …“ in die Liste holen.</summary>
    static (ProgramDocument Doc, string Pdf) OpenPw(MainWindow w, string root)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Profi);
        w.Show(Pw); Settle(); RealClick(w, w.Find<Button>("prog-tpl-ordnen")); Settle();
        var d = w.ProgramActive(Pw)!;
        Directory.CreateDirectory(Path.Combine(root, "eingang"));
        var pdf = PdfWerkstatt_Ui.TextPdf(Path.Combine(root, "eingang", "vertrag.pdf"), "Seite eins", "Seite zwei", "Seite drei", "Seite vier", "Seite fuenf");
        w.PickOverride = _ => Task.FromResult<string[]?>([pdf]);
        Tap(w, "prog-cmd-pw-add");
        Assert.Single(d.List("files"));
        return (d, pdf);
    }

    /// <summary>„Dokumente scannen“ über die Oberfläche öffnen und zwei Fotos (schräges Blatt auf dunklem Tisch) mit „Fotos hinzufügen …“ holen.</summary>
    static (ProgramDocument Doc, string[] Photos) OpenScan(MainWindow w, string root)
    {
        w.Width = 1500; w.Height = 950; w.ProgramSetLevel(UserLevel.Profi);
        w.Show(Scan); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
        var d = w.ProgramActive(Scan)!;
        var dir = Path.Combine(root, "fotos"); Directory.CreateDirectory(dir);
        var photos = new[] { "seite1.png", "seite2.png" }.Select(n => { var f = Path.Combine(dir, n); File.WriteAllBytes(f, PngCodec.Encode(DocScan.TestPhoto(600, 450, Quad))); return f; }).ToArray();
        w.PickOverride = _ => Task.FromResult<string[]?>(photos);
        Tap(w, "prog-cmd-scan-add");
        Assert.Equal(2, w.ScanPages(d).Count);
        return (d, photos);
    }

    /// <summary>Auftrag in die Zeile, „Los“, warten bis zur Vorschau. Gibt die Plan-Quelle zurück.</summary>
    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        await Until(() => NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen", ms);
        Assert.False(NoPlan(), $"{key}: kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        Assert.True(w.AssistLast!.Value.Phase == "vorschau", $"{key}: {w.AssistLast.Value.Phase} – {w.AssistLast.Value.Message} | {string.Join(" | ", w.AssistLog)} | KI: {w.AssistLastKiAnswer}");
        return w.Find<TextBlock>("assist-source").Text ?? "";
    }

    [AvaloniaFact(DisplayName = "T-0774 PDF-Werkstatt: „Seiten 1–3 heraus“ – Klick → KI-Plan → Vorschau ohne Datei → Ja → neue PDF mit 3 Seiten, EIN Rückgängig-Schritt, Rückgängig/Wiederholen bringen die Datei mit (KI ersetzt)")]
    public async Task Pdf_pages_out_into_open_program()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var ki = new FixedKi(_ => Plan("pdf.seiten_heraus", new JsonObject { ["seiten"] = "1–3" }));
        try
        {
            w.KiBackendsOverride = () => [ki];
            var (d, pdf) = OpenPw(w, root);
            var original = Hash(pdf); var before = d.Data.ToJsonString(); var history = d.History.Count;
            Assert.Equal(AssistRoute.Dokument, w.AssistRouteFor(Pw));
            await Ask(w, Pw, "Zieh aus der PDF die Seiten 1 bis 3 als neue Datei heraus");
            Assert.Contains("pdf.seiten_heraus", ki.Systems[^1]); // die KI kennt die Fachaktion
            Assert.Contains("vertrag.pdf", ki.Systems[^1]); // und sieht das offene Dokument
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Equal(history, d.History.Count); // Vorschau ändert nichts
            Assert.Empty(Results(d));
            Assert.Contains("erst bei „Ja, behalten“", w.AssistLast!.Value.Message);
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var res = Results(d); Assert.Single(res);
            Assert.True(File.Exists(res[0]), res[0]);
            Assert.Equal(3, Pages(res[0]));
            Assert.Contains("Seite eins", PdfView.Text(res[0], 0)); Assert.Contains("Seite drei", PdfView.Text(res[0], 2));
            Assert.Equal(original, Hash(pdf)); // Original unverändert
            Assert.Equal(history + 1, d.History.Count); // genau EIN Rückgängig-Schritt
            Assert.StartsWith(AssistChain.UndoPrefix, d.UndoLabel);
            Assert.Equal("teilen", d.Text("tool")); Assert.Equal("1-3", d.Text("ranges"));
            Tap(w, "assist-undo");
            var doc = w.ProgramActive(Pw)!;
            Assert.Equal(before, doc.Data.ToJsonString());
            Assert.False(File.Exists(res[0])); // die neue PDF ist beiseitegelegt, nicht gelöscht
            Assert.True(w.KiUndoPlace(doc, res[0]) is { } away && File.Exists(away) && away.Contains(".rueckgaengig"));
            Assert.True(doc.CanRedo, "Wiederholen fehlt: " + string.Join(" | ", doc.History) + " / gleich=" + ReferenceEquals(doc, d));
            Assert.True(doc.Redo());
            Assert.True(File.Exists(res[0])); Assert.Equal(3, Pages(res[0]));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 PDF-Werkstatt: falsche Seiten („Seite 9“ bei 5 Seiten) – Fehler schon in der Vorschau, keine Datei, Dokument unverändert (KI ersetzt)")]
    public async Task Pdf_bad_pages_stop_in_preview()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.seiten_heraus", new JsonObject { ["seiten"] = "9" }))];
            var (d, _) = OpenPw(w, root);
            var before = d.Data.ToJsonString();
            w.Find<TextBox>("auftrag-prompt").Text = "Zieh aus der PDF die Seite 9 als neue Datei heraus bitte";
            Tap(w, "auftrag-pruefen");
            await Until(() => w.AssistLast?.Phase is "fehler" or "vorschau");
            Assert.Equal("fehler", w.AssistLast!.Value.Phase);
            Assert.Contains("Seite 9 gibt es nicht", w.AssistLast.Value.Message);
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Empty(Results(d));
            Assert.Equal("1-3", MainWindow.PwPageSpec("Seiten 1 bis 3"));
            Assert.Equal("2,5-z", MainWindow.PwPageSpec("Seite 2 und 5–z"));
            Assert.Throws<ArgumentException>(() => MainWindow.PwPageSpec("alle wichtigen"));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Dokumente scannen: KI-Aktion „Fotos → PDF“ – Klick → Vorschau → Ja → PDF „Datum Titel.pdf“ mit 2 Seiten, EIN Rückgängig-Schritt, Rückgängig legt die PDF beiseite (KI ersetzt)")]
    public async Task Scan_photos_to_pdf_into_open_document()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var ki = new FixedKi(_ => Plan("scan.pdf", new JsonObject { ["titel"] = "Rechnung Stadtwerke", ["modus"] = "dokument" }));
        try
        {
            w.KiBackendsOverride = () => [ki];
            var (d, photos) = OpenScan(w, root);
            d.Set("date", "2026-11-26", "Datum");
            var before = d.Data.ToJsonString(); var history = d.History.Count; var photoHash = Hash(photos[0]);
            await Ask(w, Scan, "Mach aus den beiden Fotos eine PDF mit dem Titel Rechnung Stadtwerke");
            Assert.Contains("scan.pdf", ki.Systems[^1]);
            var scans = Path.GetDirectoryName(w.ScanFolder(d))!;
            Assert.Empty(Directory.Exists(scans) ? Directory.GetFiles(scans, "*.pdf", SearchOption.AllDirectories) : []); Assert.Equal(before, d.Data.ToJsonString()); // Vorschau: noch keine Datei
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var pdf = Path.Combine(w.ScanFolder(d), "2026-11-26 Rechnung Stadtwerke.pdf");
            Assert.EndsWith(Path.Combine("Scans", "Rechnungen"), w.ScanFolder(d));
            Assert.True(File.Exists(pdf), pdf);
            Assert.Equal(2, Pages(pdf));
            Assert.Equal(pdf, d.Text("last")); Assert.Equal("Rechnung Stadtwerke", d.Text("title"));
            Assert.Equal(history + 1, d.History.Count); Assert.StartsWith(AssistChain.UndoPrefix, d.UndoLabel);
            Assert.Equal(photoHash, Hash(photos[0])); // Fotos unverändert
            Tap(w, "assist-undo");
            var doc = w.ProgramActive(Scan)!;
            Assert.Equal(before, doc.Data.ToJsonString());
            Assert.False(File.Exists(pdf)); Assert.True(w.KiUndoPlace(doc, pdf) is { } away && File.Exists(away));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Dokumente scannen: der Knopf heißt ehrlich „Hinweis: Papier-Scanner“ (kein Scanner angeschlossen) und gibt weiter den Weg über Fotos an")]
    public void Scanner_button_is_honest()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramSetLevel(UserLevel.Profi); w.Show(Scan); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
            var b = w.Find<Button>("prog-cmd-scan-scanner");
            var label = (b.Content as string ?? "") + " " + string.Join(" ", b.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
            Assert.Contains("Hinweis", label);
            Assert.DoesNotContain("Scanner …", label);
            Tap(w, "prog-cmd-scan-scanner");
            Assert.Contains("WIA/TWAIN", w.ProgramMessage(Scan));
        }
        finally { w.Close(); }
    }

    // ───────────── Gegenprüfung (Regressionen) ─────────────

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 1: zwei Fachaktionen („1-2“, dann „4-5“) oder „dokument.setzen“ danach – deutlicher Fehler, keine Datei, Dokument unverändert")]
    public async Task One_production_per_plan()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var answer = "";
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => answer)];
            var (d, _) = OpenPw(w, root);
            var before = d.Data.ToJsonString();
            answer = Plans(("pdf.seiten_heraus", new JsonObject { ["seiten"] = "1-2" }), ("pdf.seiten_heraus", new JsonObject { ["seiten"] = "4-5" }));
            Assert.Equal("fehler", await Send(w, "Zieh die Seiten 1 bis 2 und danach 4 bis 5 als neue Dateien heraus"));
            Assert.Contains("höchstens eine neue Datei", w.AssistLast!.Value.Message);
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Empty(OutPdfs(root)); Assert.Empty(Results(d));
            Tap(w, "assist-close");
            answer = Plans(("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "wasserzeichen" }), ("dokument.setzen", Set("tool", "passwort")));
            Assert.Equal("fehler", await Send(w, "Setz ein Wasserzeichen und stell danach das Werkzeug auf Passwort um bitte"));
            Assert.Contains("höchstens eine neue Datei", w.AssistLast!.Value.Message);
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Empty(OutPdfs(root));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 2: KI-Plan mit Werkzeug „Passwort“ (entfernen) – abgelehnt, keine entsperrte Kopie")]
    public async Task No_password_tools_from_ki()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plans(("dokument.setzen", Set("pwMode", "entfernen")), ("dokument.setzen", Set("tool", "passwort")), ("pdf.ausfuehren", new JsonObject())))];
            var (d, _) = OpenPw(w, root);
            w.PwPassword = "geheim";
            var before = d.Data.ToJsonString();
            Assert.Equal("fehler", await Send(w, "Entsperr die PDF mit dem bekannten Passwort und leg eine Kopie ab"));
            Assert.Contains("Passwörter", w.AssistLast!.Value.Message);
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Empty(OutPdfs(root));
            Tap(w, "assist-close");
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "passwort" }))];
            Assert.Equal("fehler", await Send(w, "Schütz die PDF mit dem Passwort aus dem Kasten Werkzeug"));
            Assert.Contains("Passwörter", w.AssistLast!.Value.Message); Assert.Empty(OutPdfs(root));
            Tap(w, "assist-close");
            // Umweg aus der Gegenprüfung: Vorschau zeigt „Wasserzeichen“, danach wird auf „Passwort entfernen“ umgestellt – vorher entstand eine entsperrte Kopie
            w.KiBackendsOverride = () => [new FixedKi(_ => Plans(("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "wasserzeichen" }), ("dokument.setzen", Set("pwMode", "entfernen")), ("dokument.setzen", Set("tool", "passwort"))))];
            var phase = await Send(w, "Setz ein Wasserzeichen und entsperr danach die PDF mit dem Passwort");
            if (phase == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); }
            Assert.DoesNotContain(OutPdfs(root), f => f.Contains("entsperrt"));
            Assert.Equal("fehler", w.AssistLast!.Value.Phase);
            Assert.Equal(before, w.ProgramActive(Pw)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.PwPassword = ""; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 3: Vorschau-Zurückrollen bewegt keine KI-Datei – nach „Ergebnisliste leeren“ und neuer Vorschau mit „Nein“ liegt die PDF noch da")]
    public async Task Preview_rollback_never_moves_files()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var answer = Plan("pdf.seiten_heraus", new JsonObject { ["seiten"] = "1-3" });
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => answer)];
            var (d, _) = OpenPw(w, root);
            Assert.Equal("vorschau", await Send(w, "Zieh aus der PDF die Seiten 1 bis 3 als neue Datei heraus"));
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase == "fertig");
            var made = Results(d).Single(); Assert.True(File.Exists(made));
            Tap(w, "assist-close");
            Tap(w, "prog-cmd-pw-results-clear"); // die Person leert die Liste – die Datei bleibt
            Assert.Empty(Results(w.ProgramActive(Pw)!)); Assert.True(File.Exists(made));
            answer = Plan("dokument.setzen", Set("wmText", "ENTWURF"));
            Assert.Equal("vorschau", await Send(w, "Stell den Text vom Wasserzeichen auf ENTWURF um bitte"));
            Assert.True(File.Exists(made), "Vorschau hat die KI-PDF verschoben");
            Tap(w, "assist-discard");
            Assert.True(File.Exists(made), "„Nein“ hat die KI-PDF verschoben");
            Assert.Null(w.KiUndoPlace(w.ProgramActive(Pw)!, made));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 4: KI setzt keinen Ablage-Ordner (absolut/UNC) für Scans – abgelehnt, keine PDF außerhalb")]
    public async Task Ki_cannot_set_scan_folder()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var outside = Path.Combine(root, "fremd"); Directory.CreateDirectory(outside);
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plans(("dokument.setzen", Set("folder", outside)), ("scan.pdf", new JsonObject { ["titel"] = "Brief" })))];
            var (d, _) = OpenScan(w, root);
            var before = d.Data.ToJsonString();
            Assert.Equal("fehler", await Send(w, "Leg die Fotos als PDF in meinem anderen Ordner ab bitte"));
            Assert.Contains("legst du selbst fest", w.AssistLast!.Value.Message);
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Empty(Directory.GetFiles(outside));
            Tap(w, "assist-close");
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("scan.pdf", new JsonObject { ["ordner"] = @"\\server\\fotos" }))];
            Assert.Equal("fehler", await Send(w, "Hol die Fotos vom Server und mach eine PDF daraus"));
            Assert.Contains("Netzwerk", w.AssistLast!.Value.Message);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 5: Fehler beim Übernehmen (zweite PDF kaputt) – schon geschriebene Dateien werden zurückgenommen, Dokument unverändert")]
    public async Task Failed_apply_leaves_no_files()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "wasserzeichen" }))];
            var (d, _) = OpenPw(w, root);
            var second = PdfWerkstatt_Ui.TextPdf(Path.Combine(root, "eingang", "zweite.pdf"), "Eins", "Zwei");
            w.PickOverride = _ => Task.FromResult<string[]?>([second]); Tap(w, "prog-cmd-pw-add");
            Assert.Equal(2, d.List("files").Count);
            var before = d.Data.ToJsonString(); var history = d.History.Count;
            Assert.Equal("vorschau", await Send(w, "Setz auf alle PDFs in der Liste ein Wasserzeichen VERTRAULICH"));
            File.WriteAllText(second, "kaputt – keine PDF mehr"); // nach der Vorschau beschädigt
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fehler", w.AssistLast!.Value.Phase);
            Assert.Empty(OutPdfs(root)); // die schon geschriebene Wasserzeichen-PDF der ersten Datei ist wieder weg …
            Assert.Contains(Directory.GetFiles(root, "*-wasserzeichen*.pdf", SearchOption.AllDirectories), f => f.Contains(".rueckgaengig")); // … beiseitegelegt, nicht gelöscht
            Assert.Equal(before, d.Data.ToJsonString()); Assert.Equal(history, d.History.Count);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 6: Wiederholen bei belegtem Namen trifft keine fremde Datei – Meldung, beiseitegelegte Fassung bleibt")]
    public async Task Redo_never_overwrites()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.seiten_heraus", new JsonObject { ["seiten"] = "1-3" }))];
            var (d, _) = OpenPw(w, root);
            Assert.Equal("vorschau", await Send(w, "Zieh aus der PDF die Seiten 1 bis 3 als neue Datei heraus"));
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase == "fertig");
            var made = Results(d).Single();
            Tap(w, "assist-undo");
            var doc = w.ProgramActive(Pw)!;
            var away = w.KiUndoPlace(doc, made); Assert.True(away is not null && File.Exists(away));
            File.WriteAllText(made, "fremde Datei mit gleichem Namen");
            Assert.True(doc.Redo());
            Assert.Equal("fremde Datei mit gleichem Namen", File.ReadAllText(made));
            Assert.True(File.Exists(away));
            Assert.Contains("gibt es inzwischen wieder", w.ProgramMessage(Pw));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 Gegenprüfung 8–10: „3 bis Ende“ → 3-z, Unbekanntes gemeldet; nach „Nein“ keine Meldung stehen; Regel-Planer setzt Modus „foto“ nicht ungefragt")]
    public async Task Small_fixes()
    {
        Assert.Equal("3-z", MainWindow.PwPageSpec("3 bis Ende"));
        Assert.Equal("3-z", MainWindow.PwPageSpec("3-"));
        Assert.Equal("1-3", MainWindow.PwPageSpec("Seiten 1 bis 3 als neue PDF heraus"));
        Assert.Contains("kaffee", Assert.Throws<ArgumentException>(() => MainWindow.PwPageSpec("1-3 und Kaffee")).Message, StringComparison.OrdinalIgnoreCase);
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("scan.pdf", new JsonObject { ["titel"] = "Brief", ["modus"] = "grau" }))];
            var (d, _) = OpenScan(w, root);
            var msg = w.ProgramMessage(Scan);
            Assert.Equal("vorschau", await Send(w, "Mach aus den Fotos eine PDF mit dem Titel Brief in Graustufen"));
            Tap(w, "assist-discard");
            Assert.Equal(msg, w.ProgramMessage(Scan));
            var actions = w.AssistTargetFor(Scan)!.Actions;
            var plain = AssistPlanner.Plan("Fotos als PDF ablegen", actions);
            Assert.Equal("scan.pdf", plain.Steps.Single().Action.Id); Assert.False(plain.Steps[0].Args.ContainsKey("modus"));
            var asked = AssistPlanner.Plan("Fotos als PDF ablegen im Modus Foto", actions);
            Assert.Equal("foto", asked.Steps.Single().Args["modus"]);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    // ───────────── 2. Gegenprüfung ─────────────

    [AvaloniaFact(DisplayName = "T-0774 2. Gegenprüfung H1: gesperrte Stelle „folder“ auch mit Leerzeichen, Tab und anderer Groß-/Kleinschreibung – abgelehnt, nichts geschrieben")]
    public async Task Locked_path_variants()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var outside = Path.Combine(root, "fremd"); Directory.CreateDirectory(outside);
        var pfad = "";
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plans(("dokument.setzen", Set(pfad, outside)), ("scan.pdf", new JsonObject { ["titel"] = "Brief" })))];
            var (d, _) = OpenScan(w, root);
            var before = d.Data.ToJsonString();
            foreach (var v in new[] { " folder", "folder ", "\tfolder", "Folder", "FOLDER", " fOlDeR\t", "/folder/" })
            {
                pfad = v;
                Assert.Equal("fehler", await Send(w, "Leg die Fotos als PDF in meinem anderen Ordner ab bitte jetzt"));
                Assert.Contains("legst du selbst fest", w.AssistLast!.Value.Message);
                Assert.Equal(before, d.Data.ToJsonString());
                Tap(w, "assist-close");
            }
            Assert.Empty(Directory.GetFiles(outside));
            Assert.Equal(["folder"], AssistChain.PathParts(AssistChain.NormalizePath(" folder\t")));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 2. Gegenprüfung M1: Fehler beim Übernehmen – eine fremde Datei, die währenddessen im Ergebnis-Ordner entsteht, bleibt liegen; nur eigene Dateien werden beiseitegelegt")]
    public async Task Foreign_file_survives_failed_apply()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        FileSystemWatcher? watch = null;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "wasserzeichen" }))];
            var (d, _) = OpenPw(w, root);
            var more = Enumerable.Range(2, 14).Select(i => PdfWerkstatt_Ui.TextPdf(Path.Combine(root, "eingang", $"datei{i:00}.pdf"), "Eins", "Zwei", "Drei")).ToList();
            var bad = PdfWerkstatt_Ui.TextPdf(Path.Combine(root, "eingang", "zz-kaputt.pdf"), "Eins");
            w.PickOverride = _ => Task.FromResult<string[]?>([.. more, bad]); Tap(w, "prog-cmd-pw-add");
            Assert.Equal("vorschau", await Send(w, "Setz auf alle PDFs in der Liste ein Wasserzeichen VERTRAULICH"));
            File.WriteAllText(bad, "kaputt");
            string? foreign = null;
            watch = new FileSystemWatcher(root) { IncludeSubdirectories = true, Filter = "*-wasserzeichen*.pdf", EnableRaisingEvents = true };
            void Dazwischen(object _, FileSystemEventArgs e) { if (foreign is null && !e.FullPath.Contains(".rueckgaengig")) { var f = Path.Combine(Path.GetDirectoryName(e.FullPath)!, "fremd-gleichzeitig.pdf"); try { File.WriteAllText(f, "fremd"); foreign = f; } catch (IOException) { } } }
            watch.Created += Dazwischen; watch.Renamed += Dazwischen; // T-0832: Ergebnisse entstehen als Zwischendatei und werden umbenannt
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            Assert.Equal("fehler", w.AssistLast!.Value.Phase);
            Assert.NotNull(foreign);
            Assert.True(File.Exists(foreign), "fremde Datei wurde mitgenommen"); Assert.Equal("fremd", File.ReadAllText(foreign!));
            Assert.Empty(OutPdfs(root).Where(f => !f.EndsWith("fremd-gleichzeitig.pdf")));
            Assert.NotEmpty(Directory.GetFiles(root, "*-wasserzeichen*.pdf", SearchOption.AllDirectories).Where(f => f.Contains(".rueckgaengig")));
        }
        finally { watch?.Dispose(); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 2. Gegenprüfung N1: Rückgängig mit gesperrter KI-Datei wirft nicht – Schritt zurückgenommen, Meldung im Programm")]
    public async Task Undo_with_locked_file_does_not_throw()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.seiten_heraus", new JsonObject { ["seiten"] = "1-3" }))];
            var (d, _) = OpenPw(w, root);
            var before = d.Data.ToJsonString();
            Assert.Equal("vorschau", await Send(w, "Zieh aus der PDF die Seiten 1 bis 3 als neue Datei heraus"));
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase == "fertig");
            var made = Results(d).Single();
            using (new FileStream(made, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.True(d.Undo());
                Assert.Equal(before, d.Data.ToJsonString());
                Assert.Contains("ließ sich nicht beiseitelegen", w.ProgramMessage(Pw));
            }
            Assert.True(File.Exists(made));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 2. Gegenprüfung N2: „pdf.ausfuehren“ ohne Werkzeug nach „tool=passwort“ fällt nicht still weg – deutlicher Fehler")]
    public async Task Run_without_tool_after_password_is_reported()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            var ki = new FixedKi(_ => "{\"steps\":[{\"action\":\"dokument.setzen\",\"args\":{\"pfad\":\"tool\",\"wert\":\"passwort\"}},{\"action\":\"pdf.ausfuehren\"}]}");
            w.KiBackendsOverride = () => [ki];
            var (d, _) = OpenPw(w, root);
            var phase = await Send(w, "Schütz die PDF mit einem Passwort und leg eine Kopie ab bitte");
            Assert.Equal("fehler", phase);
            Assert.Contains("Passwörter", w.AssistLast!.Value.Message);
            Assert.Equal(2, w.AssistLast.Value.Steps.Count); // beide Schritte stehen im Plan – nichts fällt still heraus
            Assert.Empty(OutPdfs(root));
            Tap(w, "assist-close");
            // unerlaubter Auswahlwert (kein Werkzeug dieses Namens): fiel vorher still weg, dann lief das gerade gewählte Werkzeug („ordnen“).
            // Groß/klein allein ist seit der 3. Gegenprüfung kein Fehler mehr („Wasserzeichen“ → „wasserzeichen“, siehe Choice_values_ignore_case)
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "Zauberstab" }))];
            Assert.Equal("fehler", await Send(w, "Setz auf die PDF ein Wasserzeichen und leg sie neu ab"));
            Assert.Contains("kein erlaubter Wert", w.AssistLast!.Value.Message);
            Assert.Empty(OutPdfs(root));
            Tap(w, "assist-close");
            // unbekannte Aktion („pdf.ausführen“ mit ü): fiel vorher still aus dem Plan, übrig blieb nur „tool=passwort“
            w.KiBackendsOverride = () => [new FixedKi(_ => "{\"steps\":[{\"action\":\"dokument.setzen\",\"args\":{\"pfad\":\"tool\",\"wert\":\"passwort\"}},{\"action\":\"pdf.ausführen\"}]}")];
            Assert.Equal("fehler", await Send(w, "Schütz die PDF mit einem Passwort und leg eine Kopie ab bitte"));
            Assert.Contains("gibt es in diesem Programm nicht", w.AssistLast!.Value.Message);
            Assert.Empty(OutPdfs(root));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    // ───────────── 3. Gegenprüfung ─────────────

    [AvaloniaFact(DisplayName = "T-0774 3. Gegenprüfung M-a: Regel-Plan ohne KI mit unverstandenem Teil – Hinweis „Nicht verstanden und ausgelassen“, Ausführung läuft weiter bis zur PDF")]
    public async Task Rule_plan_with_unclear_part_still_runs()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => []; // keine KI – der Regel-Planer arbeitet
            var (d, _) = OpenScan(w, root);
            Assert.Equal("vorschau", await Send(w, "Leg die Fotos als PDF ab und mach das schnell"));
            Assert.Contains("Regeln", w.Find<TextBlock>("assist-source").Text);
            Assert.Contains(w.GetLogicalTexts(), t => t.StartsWith("Nicht verstanden und ausgelassen"));
            Assert.DoesNotContain("Die KI hat", w.AssistLast!.Value.Message);
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fertig", w.AssistLast!.Value.Phase);
            Assert.True(File.Exists(d.Text("last")));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 3. Gegenprüfung M-b: Auswahlwerte ohne Rücksicht auf Groß-/Kleinschreibung („Komprimieren“, „Zusammenfügen“, „Dokument“) – zugeordnet statt Abbruch")]
    public async Task Choice_values_ignore_case()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var answer = "";
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => answer)];
            var (d, _) = OpenPw(w, root);
            answer = Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "Komprimieren" });
            Assert.Equal("vorschau", await Send(w, "Mach die PDF bitte kleiner für den Versand per Mail"));
            Assert.Contains("komprimieren", w.AssistLast!.Value.Steps[0]);
            Tap(w, "assist-discard"); Tap(w, "assist-close");
            var actions = w.AssistTargetFor(Pw)!.Actions;
            var plan = AssistChain.FromKi("x", Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "Zusammenfügen" }), actions);
            Assert.Equal("zusammenfuegen", plan.Steps.Single().Args["werkzeug"]); Assert.Empty(plan.Unclear);
            var scan = AssistChain.FromKi("x", Plan("scan.pdf", new JsonObject { ["modus"] = "Dokument" }), [.. w.AssistTargetFor(Pw)!.Actions.Take(0), new AssistAction("scan.pdf", "Fotos als PDF ablegen", ["pdf"], [new AssistParam("modus", "Modus", AssistKind.Choice, [.. DocScan.Modes.Select(m => m.Id)], Required: false)])]);
            Assert.Equal("dokument", scan.Steps.Single().Args["modus"]);
            var bad = AssistChain.FromKi("x", Plan("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "Zaubern" }), actions);
            Assert.Contains(bad.Unclear, u => u.Contains("kein erlaubter Wert"));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 3. Gegenprüfung N-a/N-b: Teilen meldet jedes Teil vor dem Schreiben; scheitert der Lauf, bleibt kein leerer, selbst angelegter „-teile“-Ordner zurück")]
    public async Task Split_parts_reported_and_empty_dirs_removed()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0774-teile-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        try
        {
            var src = PdfWerkstatt_Ui.TextPdf(Path.Combine(dir, "ab.pdf"), "1", "2", "3", "4");
            var seen = new List<(string F, bool Existed)>();
            var parts = PdfTools.SplitRanges(src, Path.Combine(dir, "teile"), "1-2; 3-z", created: f => seen.Add((f, File.Exists(f))));
            Assert.Equal(parts, seen.Select(x => x.F)); Assert.All(seen, x => Assert.False(x.Existed));
            seen.Clear();
            Assert.Equal(PdfTools.Split(src, Path.Combine(dir, "je1"), 1, created: f => seen.Add((f, File.Exists(f)))), seen.Select(x => x.F));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }

        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plan("pdf.seiten_heraus", new JsonObject { ["seiten"] = "1-3" }))];
            var (d, pdf) = OpenPw(w, root);
            Assert.Equal("vorschau", await Send(w, "Zieh aus der PDF die Seiten 1 bis 3 als neue Datei heraus"));
            File.WriteAllText(pdf, "kaputt"); // nach der Vorschau beschädigt – der „-teile“-Ordner entsteht, dann scheitert das Lesen
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fehler", w.AssistLast!.Value.Phase);
            Assert.Empty(Directory.GetDirectories(root, "*-teile", SearchOption.AllDirectories));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0774 (PW-12): zwei KI-Teilläufe „alle n Seiten“ nacheinander, dann Rückgängig des zweiten – die Dateien des ersten Laufs bleiben unverändert liegen")]
    public async Task Two_split_runs_undo_second_keeps_first()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => Plans(("dokument.setzen", Set("splitMode", "alle")), ("dokument.setzen", Set("every", "2")), ("pdf.ausfuehren", new JsonObject { ["werkzeug"] = "teilen" })))];
            var (d, _) = OpenPw(w, root);
            async Task<List<string>> Run()
            {
                Assert.Equal("vorschau", await Send(w, "Teil die PDF bitte in Stücke zu je zwei Seiten auf"));
                Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
                Assert.Equal("fertig", w.AssistLast!.Value.Phase);
                var files = Results(w.ProgramActive(Pw)!).ToList();
                Tap(w, "assist-close");
                return files;
            }
            var first = await Run();
            Assert.Equal(3, first.Count);
            var hashes = first.Select(Hash).ToList();
            var all = await Run();
            var second = all.Except(first).ToList();
            Assert.Equal(3, second.Count); // neue Namen, nichts überschrieben
            for (var i = 0; i < first.Count; i++) Assert.Equal(hashes[i], Hash(first[i]));
            var doc = w.ProgramActive(Pw)!;
            Assert.True(doc.Undo()); // Rückgängig des zweiten Laufs
            Assert.All(second, f => Assert.False(File.Exists(f)));
            for (var i = 0; i < first.Count; i++) { Assert.True(File.Exists(first[i]), first[i]); Assert.Equal(hashes[i], Hash(first[i])); }
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.PickOverride = null; w.Close(); }
    }

    // ───────────── Echtlauf mit der KI auf diesem PC ─────────────

    static string? Beleg() => Environment.GetEnvironmentVariable("TRENDO_T0774_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0774 ECHT: lokale KI (Ollama) – PDF-Werkstatt „Seiten 1–3 heraus“ und Scannen „Fotos → PDF“ im offenen Programm, echte PDFs, Rückgängig (nur mit TRENDO_T0774_ECHT)")]
    public async Task Real_local_ki()
    {
        if (Beleg() is not { } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0774_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var log = new StringBuilder();
        void L(string s) => log.AppendLine(s);
        var seen = 0;
        void KiAudit() { var all = w.Core.Audit.ReadAll(); foreach (var a in all.Skip(seen).Where(a => a.Action.StartsWith("ki.", StringComparison.Ordinal) || a.Action.StartsWith("assist.", StringComparison.Ordinal))) L($"  - Protokoll: {a.Action} {a.Detail}"); seen = all.Count; }
        string Keep(string file, string name) { var to = Path.Combine(beleg, name); File.Copy(file, to, true); L($"- Datei {name}: {new FileInfo(to).Length} Bytes, SHA-256 {Hash(to)}"); return to; }
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source); // läuft Ollama nicht, ist das kein Echtlauf
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L("# T-0774 ECHT: KI schreibt ins offene Dokument (PDF-Werkstatt, Dokumente scannen)"); L("");
            L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason})");
            L("Bedienung über die Oberfläche (Vorlage, „Dateien/Fotos hinzufügen …“, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt."); L("");

            // PDF-Werkstatt
            var (d, pdf) = OpenPw(w, root); seen = w.Core.Audit.ReadAll().Count;
            var original = Hash(pdf); var before = d.Data.ToJsonString(); var history = d.History.Count;
            const string p1 = "Zieh aus der PDF die Seiten 1 bis 3 heraus und mach daraus eine neue PDF.";
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var src = await Ask(w, Pw, p1, 600_000); sw.Stop();
            L("## PDF-Werkstatt (pdf-werkstatt-programm)"); L("");
            L($"- Eingang: vertrag.pdf, 5 Seiten, SHA-256 {original}"); L($"- Auftrag: {p1}");
            L($"- Plan ({src.Trim()}, {sw.Elapsed.TotalSeconds:F0} s): {string.Join(" → ", w.AssistLast!.Value.Steps)}");
            L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); KiAudit();
            Assert.Empty(Results(d));
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var res = Results(d); Assert.Single(res); Assert.Equal(3, Pages(res[0]));
            var t1 = PdfView.Text(res[0], 0); var t3 = PdfView.Text(res[0], 2);
            Assert.Contains("Seite eins", t1); Assert.Contains("Seite drei", t3);
            Assert.Equal(original, Hash(pdf)); Assert.Equal(history + 1, d.History.Count); Assert.StartsWith(AssistChain.UndoPrefix, d.UndoLabel);
            L($"- Nach „Ja, behalten“: neue PDF {Path.GetFileName(res[0])}, {Pages(res[0])} Seiten (PDFsharp), Text Seite 1 „{t1.Trim()}“, Seite 3 „{t3.Trim()}“ (PDFium)");
            L($"- Rückgängig-Liste: {history} → {d.History.Count} Schritte, oben „{d.UndoLabel}“; Original unverändert = {original == Hash(pdf)}");
            Keep(res[0], "pdf-werkstatt-seiten-1-3.pdf");
            Keep(pdf, "pdf-werkstatt-eingang.pdf");
            Tap(w, "assist-undo");
            var pd = w.ProgramActive(Pw)!;
            L($"- Rückgängig: Dokument wieder wie vorher = {before == pd.Data.ToJsonString()}, neue PDF beiseitegelegt = {!File.Exists(res[0]) && w.KiUndoPlace(pd, res[0]) is { } a1 && File.Exists(a1)}");
            Assert.Equal(before, pd.Data.ToJsonString()); Assert.False(File.Exists(res[0]));
            L("");

            // Dokumente scannen
            var (s, photos) = OpenScan(w, root);
            s.Set("date", "2026-11-26", "Datum");
            var sBefore = s.Data.ToJsonString(); var sHistory = s.History.Count;
            const string p2 = "Mach aus den beiden Fotos eine PDF mit dem Titel „Rechnung Stadtwerke“ im Modus Dokument.";
            sw.Restart();
            var src2 = await Ask(w, Scan, p2, 600_000); sw.Stop();
            L("## Dokumente scannen (scannen-programm)"); L("");
            L($"- Eingang: 2 Fotos (schräges Blatt auf dunklem Tisch, 600×450), SHA-256 {Hash(photos[0])} / {Hash(photos[1])}"); L($"- Auftrag: {p2}");
            L($"- Plan ({src2.Trim()}, {sw.Elapsed.TotalSeconds:F0} s): {string.Join(" → ", w.AssistLast!.Value.Steps)}");
            L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); KiAudit();
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var scanPdf = s.Text("last");
            Assert.True(File.Exists(scanPdf), scanPdf); Assert.Equal(2, Pages(scanPdf));
            Assert.Contains("Stadtwerke", Path.GetFileName(scanPdf));
            Assert.Equal(sHistory + 1, s.History.Count); Assert.StartsWith(AssistChain.UndoPrefix, s.UndoLabel);
            L($"- Nach „Ja, behalten“: {Path.GetFileName(scanPdf)} im Ordner Scans/{Path.GetFileName(Path.GetDirectoryName(scanPdf))}, {Pages(scanPdf)} Seiten; Titel im Dokument „{s.Text("title")}“");
            L($"- Rückgängig-Liste: {sHistory} → {s.History.Count} Schritte, oben „{s.UndoLabel}“");
            Keep(scanPdf, "scannen-fotos-zu-pdf.pdf");
            Tap(w, "assist-undo");
            var sd = w.ProgramActive(Scan)!;
            L($"- Rückgängig: Dokument wieder wie vorher = {sBefore == sd.Data.ToJsonString()}, PDF beiseitegelegt = {!File.Exists(scanPdf)}");
            Assert.Equal(sBefore, sd.Data.ToJsonString()); Assert.False(File.Exists(scanPdf));
            L(""); L("Ergebnis: beide Programme bestanden.");
        }
        catch (Exception e) { L(""); L("FEHLER: " + e.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.PickOverride = null; w.Close();
        }
    }
}
