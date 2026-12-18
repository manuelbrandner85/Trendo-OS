using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.BueroAusbau_Ui;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829e: ältere Tests der PDF-Werkstatt klicken „Ausführen“ und prüfen sofort danach. Deshalb wartet die Oberfläche in Tests bis zu 20 Sekunden auf das Ergebnis;
/// die Hintergrund-Tests hier stellen die Wartezeit je Fenster auf 0 und warten auf den Zustand.</summary>
static class T0829ePwGeduld { [ModuleInitializer] internal static void Setzen() => MainWindow.PwGeduldStandard = PdfView.Geduld = TimeSpan.FromSeconds(20); }

/// <summary>T-0829e: PDF-Werkstatt als Arbeitsfläche wie PDF24/PDFsam – echte Maus und Tastatur, ohne Knopfleiste (Auslieferungszustand).</summary>
public class T0829ePdfWerkstatt_Ui
{
    const string K = MainWindow.PwKey;

    static (MainWindow W, ProgramDocument D, string Root) Auf(string tpl = "zusammenfuegen", params string[] dateien)
    {
        var (w, _, root) = Ui.Open(knopfleiste: false); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Einfach); w.ProgramNew(K, tpl); w.Show(K); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(K); Settle(); }
        var d = w.ProgramActive(K)!; if (d.Text("tool") != tpl) { d.Edit("Werkzeug", x => x["tool"] = tpl); w.Show(K); Settle(); } // nicht jedes Werkzeug hat eine Vorlage
        if (dateien.Length > 0) { w.PwAddFiles(d, dateien); w.Show(K); Settle(); } return (w, d, root);
    }
    static string Ordner() { var o = Path.Combine(Path.GetTempPath(), "trendo-ui-pw-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(o); return o; }
    static string Pdf(string ordner, string name, int seiten) => PdfWerkstatt_Ui.TextPdf(Path.Combine(ordner, name), [.. Enumerable.Range(1, seiten).Select(i => $"{Path.GetFileNameWithoutExtension(name)}{i}")]);
    static string Geschuetzt(string ordner, string name) { var a = Pdf(ordner, "offen-" + name, 2); var b = Path.Combine(ordner, name); PdfTools.Encrypt(a, b, "geheim123"); return b; }
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static List<string> Erg(ProgramDocument d) => [.. d.List("results").Select(r => r!["file"]!.GetValue<string>())];
    static List<string> Texte(string f) => [.. Enumerable.Range(0, PdfView.PageCount(f)).Select(i => PdfView.Text(f, i).Trim().Split('\n')[0].Trim())];
    static string Folge(ProgramDocument d) => string.Join(" ", d.List("pages").Select(p => $"{p!["f"]}/{p["p"]}" + ((int?)p["r"] is > 0 and var r ? $"r{r}" : "")));
    static string Txt(MainWindow w, string n) => V<TextBlock>(w, n).Text ?? "";
    /// <summary>Hintergrundarbeit anhalten, bis der Test sie laufen lässt – so ist „läuft gerade“ kein Zufall der Rechnergeschwindigkeit.</summary>
    sealed class Halt : IDisposable { bool _los; public Halt() => MainWindow.PwNacheinander.Wait(); public void Los() { if (_los) return; _los = true; MainWindow.PwNacheinander.Release(); } public void Dispose() => Los(); }
    static void Fertig(MainWindow w) => T0829b.Until(() => !w.PwArbeitet, "Arbeit fertig", 60000);
    static void Tippe(MainWindow w, string feld, string text) { Click(w, feld); var t = V<TextBox>(w, feld); Assert.True(t.IsFocused, feld); t.SelectAll(); w.KeyTextInput(text); Settle(); }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: ohne Datei Startseite mit Ablagefläche und allen Werkzeugen, meldet ihre Arbeitsfläche selbst; Kachel wählt das Werkzeug")]
    public void Leer()
    {
        var (w, d, root) = Auf();
        try
        {
            Assert.True(V<Control>(w, "pw-ablage").Bounds.Width > 300); Assert.Equal(12, w.Find<WrapPanel>("pw-start-tools").Children.Count);
            Assert.False(V<Button>(w, "pw-run-now").IsEffectivelyEnabled); // nichts auszuführen
            Assert.Contains(w.GetVisualDescendants().OfType<Control>(), c => c.Name == "pw-work" && WorkSurface.GetKind(c)?.StartsWith("PDF-Werkstatt", StringComparison.Ordinal) == true);
            Click(w, "pw-start-teilen"); Assert.Equal("teilen", d.Text("tool")); Assert.Contains("Teilen", Txt(w, "pw-tool-title"));
            var a = Pdf(root, "a.pdf", 3); Assert.Equal(DragDropEffects.Copy, Drop(w, "pw-ablage", a)); Fertig(w); Settle(); Assert.Single(d.List("files")); Assert.NotNull(V<Button>(w, "pw-page-2")); Assert.Contains("1 Datei hinzugefügt", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: Drehen, Löschen und Ziehen im Raster gelten für Zusammenfügen; Originale unverändert, neue Datei; Rückgängig und Wiederholen")]
    public void Raster_wirkt()
    {
        var o = Ordner(); var a = Pdf(o, "A.pdf", 3); var b = Pdf(o, "B.pdf", 2); var (ha, hb) = (Hash(a), Hash(b)); var (w, d, _) = Auf("zusammenfuegen", a, b);
        try
        {
            Assert.Equal("0/0 0/1 0/2 1/0 1/1", Folge(d)); Assert.False(V<Button>(w, "pw-g-links").IsEffectivelyEnabled);
            Drag(w, "pw-page-4", "pw-page-0"); Assert.Equal("1/1 0/0 0/1 0/2 1/0", Folge(d)); Assert.Equal([0], w.PwSelection);
            Menu(w, "pw-page-1", "pw-ctx-del"); Assert.Equal("1/1 0/1 0/2 1/0", Folge(d));
            Click(w, "pw-page-3"); Assert.Contains("1 gewählt", Txt(w, "pw-pages-title")); Click(w, "pw-g-rechts"); Assert.Equal("1/1 0/1 0/2 1/0r90", Folge(d));
            Taste(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal("1/1 0/1 0/2 1/0", Folge(d)); Taste(w, PhysicalKey.Y, RawInputModifiers.Control); Assert.Equal("1/1 0/1 0/2 1/0r90", Folge(d));
            Click(w, "pw-run-now"); Settle(); var f = Erg(d).Single(); Assert.Equal(["B2", "A2", "A3", "B1"], Texte(f)); Assert.Equal(842, PdfView.Sizes(f)[3].W, 0); Assert.Contains("Fertig", w.ProgramMessage(K));
            Assert.Equal(ha, Hash(a)); Assert.Equal(hb, Hash(b)); Assert.Equal(2, Directory.GetFiles(o).Length);
            Click(w, "pw-run-now"); Settle(); Assert.Equal(2, Erg(d).Distinct().Count()); Assert.True(File.Exists(f)); // nie über das erste Ergebnis
            Assert.DoesNotContain(Directory.GetFiles(Path.GetDirectoryName(f)!), x => !x.EndsWith(".pdf", StringComparison.Ordinal)); // kein Zwischenstand übrig
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: Umordnen der Dateien behält Drehungen und Löschungen; Entfernen nimmt nur die Seiten dieser Datei")]
    public void Dateiliste()
    {
        var o = Ordner(); var (w, d, _) = Auf("zusammenfuegen", Pdf(o, "A.pdf", 2), Pdf(o, "B.pdf", 2), Pdf(o, "C.pdf", 1));
        try
        {
            w.PwSelect(0); w.PwRotate(d, 90); w.PwSelect(3); w.PwDeletePages(d); w.Show(K); Settle(); Assert.Equal("0/0r90 0/1 1/0 2/0", Folge(d));
            Click(w, "pw-file-down-0"); Assert.Equal("0/0 1/0r90 1/1 2/0", Folge(d)); Assert.EndsWith("B.pdf", d.List("files")[0]!.GetValue<string>());
            Drag(w, "pw-file-2", "pw-file-0"); Assert.Equal("0/0 1/0 2/0r90 2/1", Folge(d));
            Click(w, "pw-file-del-1"); Assert.Equal("0/0 1/0r90 1/1", Folge(d)); Taste(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(3, d.List("files").Count); Assert.Equal("0/0 1/0 2/0r90 2/1", Folge(d));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: Teilen zeigt die Teile im Raster, „Hier trennen“ setzt den Schnitt; geteilt wird, was im Raster steht")]
    public void Teilen()
    {
        var o = Ordner(); var (w, d, _) = Auf("teilen", Pdf(o, "T.pdf", 5));
        try
        {
            Menu(w, "pw-page-0", "pw-ctx-del"); Menu(w, "pw-page-1", "pw-ctx-cut"); Assert.Equal("1-2; 3-z", d.Text("ranges"));
            string Kachel(int i) => string.Concat(V<Button>(w, "pw-page-" + i).GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)); Assert.Contains("Teil 1", Kachel(1)); Assert.Contains("Teil 2", Kachel(2));
            Click(w, "pw-run-now"); Settle(); Assert.Equal(["T2 T3", "T4 T5"], Erg(d).Select(f => string.Join(" ", Texte(f))));
            TypeInto(w, "pw-ranges", "9-12"); Settle(); Assert.NotEqual("", Txt(w, "pw-teil-fehler")); Click(w, "pw-run-now"); Settle(); Assert.Equal(2, Erg(d).Count); Assert.DoesNotContain("Fertig", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: 600 Seiten – nur der sichtbare Ausschnitt wird gebaut und gezeichnet, Rollen zeichnet nach, Ende ist erreichbar")]
    public void Viele_seiten()
    {
        var o = Ordner(); var (w, d, _) = Auf("ordnen", Pdf(o, "Gross.pdf", 600));
        try
        {
            var r = w.Find<SeitenRaster>("pw-page-grid"); Assert.Equal(600, r.Anzahl); Assert.InRange(r.Gebaut.Count, 6, 120); T0829b.Until(() => w.PwBilder.Leer, "Vorschauen"); Settle(); Assert.InRange(w.PwBilder.Gezeichnet, 1, 150);
            Assert.NotNull(V<Button>(w, "pw-page-0").GetVisualDescendants().OfType<Image>().Single().Source);
            V<Button>(w, "pw-page-0").Focus(NavigationMethod.Directional); Settle(); Taste(w, PhysicalKey.End); var letzte = V<Button>(w, "pw-page-599"); Assert.True(letzte.IsKeyboardFocusWithin); Assert.InRange(r.Gebaut.Count, 6, 140);
            T0829b.Until(() => letzte.GetVisualDescendants().OfType<Image>().Single().Source is not null, "Vorschau der letzten Seite"); Assert.InRange(w.PwBilder.Gezeichnet, 1, 300); Assert.True(w.PwBilder.Belegt <= 96L << 20);
            Taste(w, PhysicalKey.Space); Assert.Equal([599], w.PwSelection); Taste(w, PhysicalKey.Delete); Assert.Equal(599, d.List("pages").Count); Assert.Contains("Strg+Z", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: Tastatur – Pfeile, Leertaste, Umschalt, Strg+A, Entf; Fokus bleibt im Raster")]
    public void Tastatur()
    {
        var o = Ordner(); var (w, d, _) = Auf("ordnen", Pdf(o, "K.pdf", 6));
        try
        {
            V<Button>(w, "pw-page-0").Focus(NavigationMethod.Directional); Settle(); Taste(w, PhysicalKey.Space); Taste(w, PhysicalKey.ArrowRight, RawInputModifiers.Shift); Taste(w, PhysicalKey.ArrowRight, RawInputModifiers.Shift); Assert.Equal([0, 1, 2], w.PwSelection);
            Taste(w, PhysicalKey.Delete); Assert.Equal("0/3 0/4 0/5", Folge(d)); T0829b.Until(() => w.Find<SeitenRaster>("pw-page-grid").IsKeyboardFocusWithin, "Fokus im Raster");
            Taste(w, PhysicalKey.A, RawInputModifiers.Control); Assert.Equal(3, w.PwSelection.Count); Taste(w, PhysicalKey.Delete); Assert.Equal(3, d.List("pages").Count); Assert.Contains("mindestens eine Seite", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: geschützt, kaputt, leer und zu groß – verständlich gemeldet, nichts friert ein, der Rest geht weiter")]
    public void Problemdateien()
    {
        var o = Ordner(); var gut = Pdf(o, "gut.pdf", 2); var zu = Geschuetzt(o, "zu.pdf"); var kaputt = Path.Combine(o, "kaputt.pdf"); File.WriteAllText(kaputt, "%PDF-1.7 kaputt"); var leer = Path.Combine(o, "leer.pdf"); File.WriteAllBytes(leer, []);
        var gross = Path.Combine(o, "riesig.pdf"); using (var f = File.Create(gross)) { f.SetLength(1); } // Größe wird über die Prüfung im Kern-Test belegt; hier die leere Datei
        var (w, d, _) = Auf();
        try
        {
            w.PickOverride = _ => Task.FromResult<string[]?>([gut, zu, kaputt, leer]); Click(w, "prog-first-step"); /* leere Liste: „Dateien hinzufügen …“ ist der erste Schritt (und steht im Menüband) */ Fertig(w); Settle(); Assert.Equal(3, d.List("files").Count); var m = w.ProgramMessage(K);
            Assert.Contains("1 übersprungen („leer.pdf“)", m); Assert.Contains("Mit Passwort geschützt: „zu.pdf“", m); Assert.Contains("beschädigt): „kaputt.pdf“", m); Assert.Contains("Passwort", Txt(w, "pw-file-info-1")); Assert.Contains("Beschädigt", Txt(w, "pw-file-info-2"));
            Click(w, "pw-run-now"); Settle(); Assert.Empty(Erg(d)); Assert.Contains("„zu.pdf“ geht nicht", w.ProgramMessage(K)); // nie still Seiten weglassen
            Click(w, "pw-file-del-2"); Cmd(w, "prog-cmd-pw-tool-passwort"); d.Set("pwMode", "entfernen", "x"); w.Show(K); Settle(); TypeInto(w, "pw-password", "falsch"); Click(w, "pw-run-now"); Settle(); Assert.Empty(Erg(d)); Assert.DoesNotContain("falsch", d.Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: Arbeit im Hintergrund – Oberfläche bleibt bedienbar, Abbrechen wirkt sofort und lässt nichts liegen")]
    public void Abbrechen()
    {
        var o = Ordner(); var (w, d, _) = Auf("wasserzeichen", [.. Enumerable.Range(1, 12).Select(i => Pdf(o, $"d{i:00}.pdf", 12))]);
        try
        {
            w.PwGeduld = TimeSpan.Zero; using var halt = new Halt(); Click(w, "pw-run-now"); Assert.True(w.PwArbeitet); Assert.False(V<Button>(w, "pw-run-now").IsEffectivelyEnabled); Assert.Contains("läuft", Txt(w, "pw-stand"));
            Click(w, "pw-cancel"); Assert.False(w.PwArbeitet); Assert.Contains("Abgebrochen", w.ProgramMessage(K)); Assert.True(V<Button>(w, "pw-run-now").IsEffectivelyEnabled); Assert.Empty(Erg(d)); halt.Los();
            // mitten im Lauf abbrechen: was schon fertig war, verschwindet wieder. T-0829e6: die Arbeit hält nach der dritten Datei an, statt auf die Rechnergeschwindigkeit zu setzen
            var schon = new System.Collections.Concurrent.ConcurrentQueue<string>(); using var dritte = new ManualResetEventSlim(); using var weiter = new ManualResetEventSlim();
            w.PwNachDatei = f => { schon.Enqueue(f); if (schon.Count == 3) { dritte.Set(); weiter.Wait(TimeSpan.FromSeconds(60)); } };
            try
            {
                Click(w, "pw-run-now"); Assert.True(w.PwArbeitet); Assert.True(dritte.Wait(TimeSpan.FromSeconds(60)), "drei Dateien fertig"); Assert.All(schon, f => Assert.True(File.Exists(f), f));
                Click(w, "pw-cancel"); Assert.False(w.PwArbeitet); Assert.Empty(Erg(d));
            }
            finally { weiter.Set(); }
            w.PwNachDatei = null; Click(w, "pw-run-now"); Fertig(w); Settle(); Assert.Equal(12, Erg(d).Count); Assert.All(Erg(d), f => Assert.True(File.Exists(f)));
            Assert.All(schon.Where(f => !Erg(d).Contains(f)), f => Assert.False(File.Exists(f), f)); // der nächste Lauf wartet, bis der abgebrochene aufgeräumt hat
            Assert.Equal(12, Directory.GetFiles(Path.GetDirectoryName(Erg(d)[0])!).Length);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: zwei Dokumente – Ergebnis, Meldung, Auswahl und Passwort bleiben beim richtigen; Schließen während der Arbeit meldet keinen Erfolg")]
    public void Zwei_dokumente()
    {
        var o = Ordner(); var (w, eins, _) = Auf("wasserzeichen", [.. Enumerable.Range(1, 6).Select(i => Pdf(o, $"e{i}.pdf", 8))]);
        try
        {
            w.PwPassword = "nur-eins"; w.PwSelect(1); w.PwGeduld = TimeSpan.Zero; using var halt = new Halt(); Click(w, "pw-run-now"); Assert.True(w.PwArbeitet);
            var zwei = w.ProgramNew(K, "teilen"); w.Show(K); Settle(); Assert.Same(zwei, w.ProgramActive(K)); Assert.False(w.PwArbeitet); Assert.Equal("", w.PwPassword); Assert.Empty(w.PwSelection); var vorher = w.ProgramMessage(K); halt.Los();
            T0829b.Until(() => Erg(eins).Count == 6, "Ergebnis im ersten Dokument", 60000); Settle(); Assert.Empty(Erg(zwei)); Assert.DoesNotContain("Fertig", w.ProgramMessage(K)); Assert.Equal(vorher, w.ProgramMessage(K));
            Click(w, "prog-tab-0"); Assert.Same(eins, w.ProgramActive(K)); Assert.Equal("nur-eins", w.PwPassword); Assert.Equal([1], w.PwSelection);
            // schließen während der Arbeit
            var anzahl = Directory.GetFiles(Path.GetDirectoryName(Erg(eins)[0])!).Length; using var halt2 = new Halt(); Click(w, "pw-run-now"); Assert.True(w.PwArbeitet); w.ProgramClose(K, 0); Settle(); halt2.Los(); Assert.DoesNotContain(eins, w.ProgramDocs(K));
            w.Show(K); Settle(); w.PwAddFiles(zwei, [Pdf(o, "z.pdf", 2)]); w.Show(K); Settle(); Click(w, "pw-run-now"); Fertig(w); Settle(); Assert.Single(Erg(zwei)); Assert.Equal(6, Erg(eins).Count); Assert.Equal(anzahl, Directory.GetFiles(Path.GetDirectoryName(Erg(eins)[0])!).Length); // der Lauf danach wartet auf das Ende des abgebrochenen
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: offenes Feld geht auf keinem Weg verloren – Strg+S, Autosichern, Ausführen, Export, Werkzeugwechsel, Dokumentwechsel, Strg+W")]
    public void Offene_eingaben()
    {
        var o = Ordner(); var (w, d, root) = Auf("ordnen", Pdf(o, "F.pdf", 2)); var ziel = Path.Combine(root, "export.pdf");
        try
        {
            string Datei() => ProgramDocument.Load(d.Path!).Text("wmText"); Cmd(w, "prog-cmd-pw-tool-wasserzeichen");
            Tippe(w, "pw-wm-text", "Strg S"); Taste(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Equal("Strg S", Datei());
            w.AutoSaveDocs = true; Tippe(w, "pw-wm-text", "Autosichern"); w.ProgramAutosaveNow(); Settle(); Assert.Equal("Autosichern", Datei()); w.AutoSaveDocs = false;
            Tippe(w, "pw-wm-text", "Ausgeführt"); Click(w, "pw-run-now"); Settle(); Assert.Contains("Ausgeführt", PdfView.Text(Erg(d).Single(), 0)); // erster Klick nach dem Schreiben wirkt
            Tippe(w, "pw-wm-text", "Werkzeug"); Cmd(w, "prog-cmd-pw-tool-stempel"); Assert.Equal("stempel", d.Text("tool")); Assert.Equal("Werkzeug", d.Text("wmText"));
            Tippe(w, "pw-stamp-text", "Im ersten"); var zwei = w.ProgramNew(K, "komprimieren"); w.Show(K); Settle(); Assert.Equal("Im ersten", d.Text("stampText")); Assert.Equal("GEPRÜFT", zwei.Text("stampText"));
            Cmd(w, "prog-cmd-pw-tool-stempel"); Tippe(w, "pw-stamp-text", "Strg W"); Taste(w, PhysicalKey.W, RawInputModifiers.Control); Assert.DoesNotContain(zwei, w.ProgramDocs(K)); Assert.Equal("Strg W", zwei.Text("stampText")); Assert.Equal("Im ersten", d.Text("stampText"));
        }
        finally { w.AutoSaveDocs = false; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: trifft ein Ergebnis ein, während jemand schreibt, bleiben Feld, Text und Cursor stehen")]
    public void Schreiben_waehrend_der_arbeit()
    {
        var o = Ordner(); var (w, d, _) = Auf("wasserzeichen", [.. Enumerable.Range(1, 6).Select(i => Pdf(o, $"s{i}.pdf", 8))]);
        try
        {
            w.PwGeduld = TimeSpan.Zero; using var halt = new Halt(); Click(w, "pw-run-now"); Assert.True(w.PwArbeitet); Tippe(w, "pw-wm-text", "halb"); var t = V<TextBox>(w, "pw-wm-text"); halt.Los(); Fertig(w); Settle();
            Assert.Same(t, V<TextBox>(w, "pw-wm-text")); Assert.True(t.IsFocused); w.KeyTextInput(" fertig"); Settle(); Assert.Equal("halb fertig", t.Text); Assert.NotNull(V<Button>(w, "pw-res-open-0")); Assert.True(V<Button>(w, "pw-run-now").IsEffectivelyEnabled);
            Taste(w, PhysicalKey.Tab); Assert.Equal("halb fertig", d.Text("wmText")); Assert.DoesNotContain("halb", PdfView.Text(Erg(d)[0], 0)); // der Lauf nahm den Stand vom Start
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: Datei auf fremdem Netzrechner aus einem gespeicherten Dokument wird nicht angesprochen – Meldung in der Liste und bei „Ausführen“, nichts verschwindet")]
    public void Netzpfad()
    {
        var o = Ordner(); var (w, _, root) = Auf();
        try
        {
            const string Netz = @"\\127.0.0.1\trendo-gibt-es-nicht\x.pdf";
            var alt = new ProgramDocument("STUDIO-PDFTOOLS-01", "Fremd", new JsonObject { ["tool"] = "komprimieren", ["files"] = new JsonArray(Pdf(o, "eigen.pdf", 1), Netz, @"/\127.0.0.1\x\y.pdf"), ["pages"] = new JsonArray(new JsonObject { ["f"] = 1, ["p"] = 0 }), ["results"] = new JsonArray(new JsonObject { ["file"] = @"\\127.0.0.1\x\ergebnis.pdf", ["note"] = "n" }) });
            var p = Path.Combine(root, "fremd" + ProgramDocument.Extension); alt.Save(p); w.ProgramOpen(K, p); w.Show(K); Settle(); var d = w.ProgramActive(K)!; Assert.Equal(p, d.Path);
            Assert.False(w.PfadFrei(Netz)); Assert.Contains("auf einem anderen Rechner im Netz (127.0.0.1)", Txt(w, "pw-file-info-1")); Assert.Contains("im Netz (127.0.0.1)", Txt(w, "pw-file-info-2")); Assert.NotNull(V<Button>(w, "pw-file-frei-1"));
            Assert.False(V<Button>(w, "pw-res-open-0").IsEffectivelyEnabled); Click(w, "pw-run-now"); Settle(); Assert.Contains("anderen Rechner im Netz", w.ProgramMessage(K)); Assert.Single(Erg(d)); Assert.Equal(3, d.List("files").Count);
            foreach (var t in new[] { "vergleichen", "schwaerzen", "ordnen" }) { d.Set("tool", t, "x"); w.Show(K); Settle(); Assert.False(w.PfadFrei(Netz)); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Start: zuletzt geöffnete PDFs im Netz stehen mit Namen da, ohne angesprochen zu werden")]
    public void Zuletzt_im_netz()
    {
        var (w, _, root) = Auf();
        try
        {
            var da = Pdf(root, "lokal.pdf", 1); File.WriteAllText(Path.Combine(root, "pdf-zuletzt.json"), System.Text.Json.JsonSerializer.Serialize(new[] { @"\\127.0.0.1\x\netz.pdf", da, @"/\127.0.0.1\x\trick.pdf" }));
            Assert.Equal([da], w.PdfRecent()); Assert.Equal([@"\\127.0.0.1\x\netz.pdf"], w.PdfRecentNetz().Take(1)); w.Show("pdf"); Settle(); Assert.NotNull(V<Button>(w, "pdf-recent-netz-0")); Assert.Contains("netz.pdf", w.GetLogicalTexts());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: alte und beschädigte Dokumente öffnen; leere Seitenübersicht lässt sich aufbauen; unmögliche Seiten und Balken stören nicht")]
    public void Alte_daten()
    {
        var o = Ordner(); var a = Pdf(o, "Alt.pdf", 3); var (w, _, root) = Auf();
        try
        {
            ProgramDocument Oeffne(string name, JsonObject x) { var p = Path.Combine(root, name + ProgramDocument.Extension); new ProgramDocument("STUDIO-PDFTOOLS-01", name, x).Save(p); w.ProgramOpen(K, p); w.Show(K); Settle(); var d = w.ProgramActive(K)!; Assert.Equal(p, d.Path); return d; }
            var alt = Oeffne("alt", new() { ["tool"] = "ordnen", ["files"] = new JsonArray(a), ["pages"] = new JsonArray(new JsonObject { ["f"] = 0, ["p"] = 2, ["r"] = 90 }, new JsonObject { ["f"] = 0, ["p"] = 0, ["r"] = 0 }), ["results"] = new JsonArray(), ["boxes"] = new JsonArray() });
            Assert.NotNull(V<Button>(w, "pw-page-1")); Click(w, "pw-run-now"); Settle(); Assert.Equal(["Alt3", "Alt1"], Texte(Erg(alt).Single()));
            var leer = Oeffne("leer", new() { ["tool"] = "zusammenfuegen", ["files"] = new JsonArray(a) }); Click(w, "pw-seiten-zeigen"); Assert.Equal(3, leer.List("pages").Count);
            var kaputt = Oeffne("kaputt", new() { ["tool"] = "gibtesnicht", ["files"] = new JsonArray(a, 5, null), ["pages"] = new JsonArray("x", new JsonObject { ["f"] = 99, ["p"] = -4 }, new JsonObject { ["f"] = 0, ["p"] = 5000, ["r"] = 33 }), ["boxes"] = new JsonArray(new JsonObject { ["p"] = 0, ["x"] = 1e300, ["w"] = 1e300, ["h"] = double.MaxValue }), ["redactPage"] = 1e18, ["results"] = new JsonArray(new JsonObject { ["file"] = "\u0000?", ["note"] = null }) });
            foreach (var t in new[] { "schwaerzen", "teilen", "vergleichen", "bilder" }) { kaputt.Set("tool", t, "x"); w.Show(K); Settle(); Assert.NotNull(V<Control>(w, "pw-work")); Click(w, "pw-run-now"); Settle(); Assert.NotEqual("", w.ProgramMessage(K)); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e PDF-Werkstatt: große Vorschau blättert, Doppelklick öffnet die Seite groß, zurück zur Übersicht; Zoom ändert die Kacheln")]
    public void Vorschau()
    {
        var o = Ordner(); var (w, _, _) = Auf("ordnen", Pdf(o, "V.pdf", 4));
        try
        {
            Assert.Equal("Seite 1 von 4", Txt(w, "pw-preview-title")); Click(w, "pw-preview-next"); Assert.Equal("Seite 2 von 4", Txt(w, "pw-preview-title")); T0829b.Until(() => w.Find<Image>("pw-preview").Source is not null, "große Vorschau");
            Click(w, "pw-page-3"); Assert.Equal("Seite 4 von 4", Txt(w, "pw-preview-title")); Assert.False(V<Button>(w, "pw-preview-next").IsEffectivelyEnabled); Click(w, "pw-preview-gross"); Assert.Equal("Seite 4 von 4", Txt(w, "pw-gross-title"));
            Click(w, "pw-gross-prev"); Assert.Equal("Seite 3 von 4", Txt(w, "pw-gross-title")); T0829b.Until(() => w.Find<Image>("pw-gross").Source is not null, "Seite groß"); Click(w, "pw-gross-zu"); Assert.NotNull(V<Button>(w, "pw-page-0"));
            var b = V<Button>(w, "pw-page-0").Bounds.Width; Click(w, "pw-zoom-plus"); Assert.True(V<Button>(w, "pw-page-0").Bounds.Width > b + 20); Assert.False(V<Button>(w, "pw-zoom-plus").IsEffectivelyEnabled);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829e PDF-Werkstatt: Barrierefreiheit und Aussehen in jedem Bedienstil, dunkel und hell, groß und klein")]
    [InlineData("trendo", "dunkel")]
    [InlineData("trendo", "hell")]
    [InlineData("windows", "dunkel")]
    [InlineData("windows", "hell")]
    [InlineData("mac", "dunkel")]
    [InlineData("mac", "hell")]
    [InlineData("linux", "dunkel")]
    [InlineData("linux", "hell")]
    public void Stile(string stil, string design)
    {
        var o = Ordner(); var a = Pdf(o, "Rechnung November.pdf", 14); var b = Pdf(o, "Anlage.pdf", 3); var w = T0829e.Fenster(stil, design, out var ende);
        try
        {
            foreach (var (breit, tool, ansicht) in new[] { (1600, "", "seiten"), (1600, "zusammenfuegen", "seiten"), (1600, "teilen", "seiten"), (1600, "schwaerzen", "seiten"), (1600, "vergleichen", "seiten"), (900, "ordnen", "seiten"), (900, "stempel", "werkzeug"), (560, "", "seiten"), (560, "ordnen", "dateien"), (560, "ordnen", "seiten"), (560, "metadaten", "werkzeug") })
            {
                var d = w.ProgramNew(K, "zusammenfuegen"); w.Show(K); Settle();
                if (tool.Length > 0) { w.PwAddFiles(d, [a, b]); d.Set("tool", tool, "x"); if (tool == "schwaerzen") w.PwAddBox(d, 0, 60, 60, 180, 30); else w.PwSelect(1, 2); if (tool == "vergleichen") w.PwRun(d); }
                w.Show(K); Settle(); if (breit < 1600) { T0829e.Klein(w, K, breit, 700); Click(w, "pw-ansicht-" + ansicht); } else if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(K); Settle(); }
                T0829b.Until(() => w.PwBilder.Leer, "Vorschauen"); Settle(); var r = V<Control>(w, "pw-work");
                foreach (var c in r.GetVisualDescendants().OfType<Button>().Where(x => x.IsEffectivelyVisible && x.Name?.StartsWith("pw-") == true && !x.Name.StartsWith("pw-box"))) { var x = c.TranslatePoint(new Point(c.Bounds.Width, 0), r)!.Value.X; Assert.True(x <= r.Bounds.Width + 1, $"{breit}/{tool}/{ansicht}: {c.Name} ragt heraus: {x} > {r.Bounds.Width}"); }
                T0829b.Barrierefrei(w, "pw-work", $"{stil}/{design}/{breit}/{tool}/{ansicht}"); T0829b.Bild(w, $"pdf-{stil}-{design}-{breit}-{(tool.Length == 0 ? "leer" : tool)}-{ansicht}");
            }
        }
        finally { w.Close(); ende(); }
    }
}
