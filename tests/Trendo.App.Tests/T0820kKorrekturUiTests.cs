using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using SkiaSharp;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0820k: Korrekturrunde der Business-Etappe – Oberfläche. Je Befund ein Test, der auf dem Stand 9aa5b574d rot war
/// (Rot-Protokolle unter reports/T-0820k/logs/). Erfundene Namen, eigener Datenordner je Test.</summary>
[Collection("Claude")]
public class T0820kKorrektur_Ui
{
    static readonly DateTime Jetzt = new(2027, 3, 1, 8, 0, 0); // Montag

    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }
    static async Task Until(Func<bool> ok, int ms = 15000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what); }
    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer")
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Profi);
        w.Show(key); Settle(); RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        return w.ProgramActive(key)!;
    }
    static string Png(string dir, string name, int wpx = 640, int hpx = 480)
    {
        Directory.CreateDirectory(dir);
        using var bmp = new SKBitmap(wpx, hpx);
        using (var c = new SKCanvas(bmp)) { c.Clear(new SKColor(236, 236, 232)); using var p = new SKPaint { Color = new SKColor(196, 32, 44) }; c.DrawCircle(wpx / 2f, hpx / 2f, hpx / 4f, p); }
        var f = Path.Combine(dir, name);
        using (var s = File.Create(f)) bmp.Encode(SKEncodedImageFormat.Png, 90).SaveTo(s);
        return f;
    }
    static void Run(MainWindow w, string key, Action a) =>
        typeof(MainWindow).GetMethod("ProgramRun", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(string), typeof(Action)])!.Invoke(w, [key, a]);

    // ---------------------------------------------------------------- W7: benannte Arbeitsflächen für die Katalog-Ampel

    [AvaloniaFact(DisplayName = "T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche")]
    public void W7_arbeitsflaechen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1100;
            foreach (var (key, erwartet) in new[] { (MainWindow.MahnKey, "Mahnliste"), (MainWindow.SpesenKey, "Belege und Reisen"), (MainWindow.PreisKey, "Preis-Rechner"),
                                                     (MainWindow.SocialKey, "Redaktionsplan"), (MainWindow.PhotoKey, "Foto-Stapel"), (MainWindow.BookingKey, "Wochenkalender") })
            {
                var (ui, _) = w.ProgramCatalogInspect(key);
                Assert.True(ui.Any(u => u.StartsWith(erwartet, StringComparison.Ordinal)), key + ": " + string.Join(" | ", ui));
            }
        }
        finally { w.Close(); }
    }

    // ---------------------------------------------------------------- W3: Social und Produktfotos nur mit lokalen Bildern

    [AvaloniaFact(DisplayName = "T-0820k W3 Social/Produktfotos (UI): Netzwerkpfad und .exe als Bild abgewiesen, Ausgabeordner nur lokal, nichts gestartet")]
    public void W3_ui_pfade()
    {
        var (w, l, root) = Ui.Open();
        MainWindow.SocialNowOverride = () => Jetzt;
        try
        {
            var d = Open(w, MainWindow.SocialKey);
            Tap(w, "prog-first-step");
            Tippe(w, "soc-f-text", "Neue Karte ab Montag.");
            var b = MainWindow.SocialSelected(d)!;
            Run(w, MainWindow.SocialKey, () => w.SocialSetImage(d, b.Id, @"\\server\freigabe\bild.png"));
            Assert.Contains("Netzwerk", w.ProgramMessage(MainWindow.SocialKey));
            Run(w, MainWindow.SocialKey, () => w.SocialSetImage(d, b.Id, Path.Combine(root, "start.exe")));
            Assert.Contains("kein Bild", w.ProgramMessage(MainWindow.SocialKey));
            Assert.Equal("", MainWindow.SocialSelected(d)!.Bild);
            // ein Dokument von außen mit fremdem Bildpfad: Kopieren lehnt ab, startet nichts
            var json = d.Data["beitraege"]![0]!.AsObject(); json["bild"] = Path.Combine(root, "virus.lnk"); d.Set("beitraege", d.Data["beitraege"]!.DeepClone(), "Test");

            var starts = l.Opened.Count;
            Run(w, MainWindow.SocialKey, () => w.SocialCopyOpen(d));
            Assert.Contains("öffnet Trendo nicht", w.ProgramMessage(MainWindow.SocialKey));
            Assert.Equal(starts, l.Opened.Count);

            var pf = Open(w, MainWindow.PhotoKey);
            Run(w, MainWindow.PhotoKey, () => w.PhotoSetOutDir(pf, @"\\server\freigabe\export"));
            Assert.Contains("Netzwerk", w.ProgramMessage(MainWindow.PhotoKey));
            var lokal = Path.Combine(root, "Export Ü");
            Run(w, MainWindow.PhotoKey, () => w.PhotoSetOutDir(pf, lokal));
            Assert.Equal(Path.GetFullPath(lokal), MainWindow.PhotoOf(pf).Ausgabe);
        }
        finally { MainWindow.SocialNowOverride = null; w.Close(); }
    }

    // ---------------------------------------------------------------- W4 + W5: Spesen (UI)

    [AvaloniaFact(DisplayName = "T-0820k W4/W5 Spesen (UI): „mit Übernachtung“ abwählen ergibt 14 €; DATEV ohne Berater/Mandant gesperrt, danach privat Ausgelegtes gegen 1755")]
    public void W4_W5_spesen_ui()
    {
        var (w, _, root) = Ui.Open(); MainWindow.GeldHeute = new DateOnly(2027, 3, 20);
        try
        {
            var d = Open(w, MainWindow.SpesenKey);
            Tap(w, "prog-cmd-sp-reise");
            Tippe(w, "sp-r-beginn", "10.03.2027 20:00"); Tippe(w, "sp-r-ende", "11.03.2027 06:00"); Tippe(w, "sp-r-km", "0");
            Assert.Contains("Verpflegung 28,00 €", w.Find<TextBlock>("sp-reise-summe").Text); // mit Übernachtung (alte Voreinstellung)
            var cb = w.Find<CheckBox>("sp-r-uebernachtung"); cb.BringIntoView(); Settle(); RealClick(w, cb); Settle();
            Assert.False(MainWindow.SpBuch(d).Reisen[0].MitUebernachtung);
            Assert.Contains("Verpflegung 14,00 €", w.Find<TextBlock>("sp-reise-summe").Text);
            // Beleg privat ausgelegt
            Tap(w, "prog-cmd-sp-hand"); Tippe(w, "sp-f-brutto", "23,80"); Tippe(w, "sp-f-datum", "05.03.2027");
            Tippe(w, "sp-datev-berater", "0"); Tippe(w, "sp-datev-mandant", "0");
            RealClick(w, w.Find<Button>("prog-export-datev")); Settle();
            Assert.Contains("Beraternummer", w.ProgramMessage(MainWindow.SpesenKey));
            Assert.Empty(Directory.GetFiles(root, "EXTF_*.csv", SearchOption.AllDirectories));
            Tippe(w, "sp-datev-berater", "1001"); Tippe(w, "sp-datev-mandant", "1");
            RealClick(w, w.Find<Button>("prog-export-datev")); Settle();
            var msg = w.ProgramMessage(MainWindow.SpesenKey);
            Assert.StartsWith("Exportiert: ", msg);
            var datei = msg["Exportiert: ".Length..].Trim();
            var zeilen = File.ReadAllLines(datei, Encoding.Latin1);
            Assert.Contains(zeilen, z => z.StartsWith("23,80;", StringComparison.Ordinal) && z.Contains(";1755;"));
            Assert.Contains(zeilen, z => z.StartsWith("14,00;", StringComparison.Ordinal) && z.Contains(";1755;"));
        }
        finally { MainWindow.GeldHeute = null; w.Close(); }
    }

    // ---------------------------------------------------------------- K5: unpassende Datei

    [AvaloniaFact(DisplayName = "T-0820k K5 (UI): Datei mit unpassenden Daten wird nicht still leer geöffnet und nicht überschrieben – Karte bietet eine Sicherungskopie an")]
    public void K5_unpassende_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MainWindow.SpesenKey);
            var f = Path.Combine(root, "Abrechnung Ä.tdoc");
            w.ProgramSave(MainWindow.SpesenKey, f);
            var j = JsonNode.Parse(File.ReadAllText(f))!.AsObject();
            j["data"]!["belege"] = new JsonArray(new JsonObject { ["brutto"] = "zwölf Euro" });
            File.WriteAllText(f, j.ToJsonString());
            var vorher = File.ReadAllText(f);
            w.ProgramClose(MainWindow.SpesenKey, 0); Settle();
            Run(w, MainWindow.SpesenKey, () => w.ProgramOpen(MainWindow.SpesenKey, f));
            Assert.Contains("passen nicht", w.ProgramMessage(MainWindow.SpesenKey));
            Assert.Null(w.ProgramActive(MainWindow.SpesenKey));
            w.Show(MainWindow.SpesenKey); Settle();
            Assert.Contains("unverändert", w.Find<TextBlock>("prog-mismatch-text").Text);
            Tap(w, "prog-mismatch-copy");
            var kopie = Assert.Single(Directory.GetFiles(root, "Abrechnung Ä (Sicherung *).tdoc"));
            Assert.Equal(vorher, File.ReadAllText(kopie));
            Assert.Equal(vorher, File.ReadAllText(f));
            Assert.Null(w.ProgramMismatch(MainWindow.SpesenKey));
        }
        finally { w.Close(); }
    }

    // ---------------------------------------------------------------- K6: Fehler fangen, Busy endet, Zwischenablage ehrlich

    [AvaloniaFact(DisplayName = "T-0820k K6: ProgramRun meldet OverflowException und JsonException als Satz statt abzustürzen")]
    public void K6_programrun()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Open(w, MainWindow.PreisKey);
            Run(w, MainWindow.PreisKey, () => throw new OverflowException("Der Wert ist zu groß."));
            Assert.NotEqual("", w.ProgramMessage(MainWindow.PreisKey));
            Run(w, MainWindow.PreisKey, () => throw new System.Text.Json.JsonException("kaputt"));
            Assert.NotEqual("", w.ProgramMessage(MainWindow.PreisKey));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820k K6 Produktfotos: Export rechnet im Hintergrund, „läuft“ endet auch bei einem Fehler (finally)")]
    public async Task K6_photo_export()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MainWindow.PhotoKey);
            var foto = Png(Path.Combine(root, "Fotos"), "Tasse.png");
            w.PickOverride = _ => Task.FromResult<string[]?>([foto]);
            Tap(w, "prog-first-step");
            await Until(() => MainWindow.PhotoOf(d).Bilder.Count == 1);
            Settle();
            File.Delete(foto); // Quelle verschwindet: der Export scheitert mitten im Lauf
            var busy = typeof(MainWindow).GetField("_photoBusy", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var t = w.PhotoExportAsync(d, Path.Combine(root, "aus.png"), "png");
            await Assert.ThrowsAnyAsync<Exception>(() => t);
            Assert.False((bool)busy.GetValue(w)!);
            // Knopf: Meldung „Wird exportiert …“, danach ein Satz statt Hängen
            RealClick(w, w.Find<Button>("prog-export-png")); Settle();
            await Until(() => !w.ProgramMessage(MainWindow.PhotoKey).StartsWith("Wird exportiert", StringComparison.Ordinal), 30000);
            Assert.False((bool)busy.GetValue(w)!);
            Assert.DoesNotContain("Exportiert:", w.ProgramMessage(MainWindow.PhotoKey));
        }
        finally { w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820k K6 Social: „Text kopiert“ erst nach der Zwischenablage, mit Zeichenzahl")]
    public async Task K6_clipboard()
    {
        var (w, _, _) = Ui.Open(); MainWindow.SocialNowOverride = () => Jetzt;
        try
        {
            var d = Open(w, MainWindow.SocialKey);
            Tap(w, "prog-first-step");
            Tippe(w, "soc-f-text", "Neue Karte ab Montag.");
            Run(w, MainWindow.SocialKey, () => w.SocialCopyOpen(d));
            Assert.NotNull(w.SocialClipboardRun);
            await w.SocialClipboardRun!;
            var m = w.ProgramMessage(MainWindow.SocialKey);
            Assert.True(m.StartsWith("Text kopiert (", StringComparison.Ordinal) || m.Contains("Zwischenablage", StringComparison.Ordinal) && !m.Contains("wird in die Zwischenablage gelegt"), m);
        }
        finally { MainWindow.SocialNowOverride = null; w.Close(); }
    }

    // ---------------------------------------------------------------- K7: Probe-Ansicht nur für diesen PC

    [Fact(DisplayName = "T-0820k K7 Buchungsseite: fremder Host-Kopf wird abgewiesen (DNS-Rebinding), hängende Anfrage endet nach der Lesefrist")]
    public async Task K7_server()
    {
        using var srv = new BuchungsServer(() => "<!DOCTYPE html><p>Seite</p>") { LeseZeit = TimeSpan.FromMilliseconds(400) };
        async Task<string> Roh(string anfrage)
        {
            using var c = new TcpClient(); await c.ConnectAsync(IPAddress.Loopback, srv.Port);
            var s = c.GetStream(); await s.WriteAsync(Encoding.ASCII.GetBytes(anfrage));
            using var r = new StreamReader(s, Encoding.ASCII); return await r.ReadToEndAsync();
        }
        Assert.StartsWith("HTTP/1.1 200", await Roh($"GET / HTTP/1.1\r\nHost: 127.0.0.1:{srv.Port}\r\n\r\n"));
        Assert.StartsWith("HTTP/1.1 200", await Roh($"GET / HTTP/1.1\r\nHost: localhost:{srv.Port}\r\n\r\n"));
        Assert.StartsWith("HTTP/1.1 421", await Roh("GET / HTTP/1.1\r\nHost: boese.example.org\r\n\r\n"));
        Assert.StartsWith("HTTP/1.1 421", await Roh("GET / HTTP/1.1\r\n\r\n"));
        Assert.StartsWith("HTTP/1.1 421", await Roh($"GET / HTTP/1.1\r\nHost: 127.0.0.1:{srv.Port}\r\nHost: boese.example.org\r\n\r\n"));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using (var c = new TcpClient())
        {
            await c.ConnectAsync(IPAddress.Loopback, srv.Port);
            var s = c.GetStream(); await s.WriteAsync(Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: 127.0.0.1\r\n")); // Kopf endet nie
            var buf = new byte[256]; var n = await s.ReadAsync(buf).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(n == 0 || Encoding.ASCII.GetString(buf, 0, n).StartsWith("HTTP/1.1 400", StringComparison.Ordinal));
        }
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(4), sw.Elapsed.ToString());
        Assert.Equal(2, srv.Abrufe);
    }

    // ---------------------------------------------------------------- K2, K9: Wörter und Beschriftungen

    [AvaloniaFact(DisplayName = "T-0820k K2/K9 (UI): X-Zähler sagt „gewichtet“, Terminbuchung spricht von „Probe-Ansicht“ und „Kalenderdatei“, Platzhalter widerspruchsfrei, Beschriftungen umbrechen")]
    public void K2_K9_woerter()
    {
        var (w, _, _) = Ui.Open(); MainWindow.SocialNowOverride = () => Jetzt; MainWindow.BookingNowOverride = () => Jetzt;
        try
        {
            var d = Open(w, MainWindow.SocialKey);
            Tap(w, "prog-first-step");
            var x = w.Find<CheckBox>("soc-ch-x"); x.IsChecked = true; Settle();
            Tippe(w, "soc-f-text", "日本 \U0001F600");
            var zaehler = w.Find<TextBlock>("soc-count-x");
            Assert.StartsWith("X: 7 / 280 Zeichen (gewichtet", zaehler.Text);
            Assert.Contains("docs.x.com", ToolTip.GetTip(zaehler)?.ToString());

            Open(w, MainWindow.BookingKey, "beispiel");
            var texte = w.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Concat(w.GetLogicalDescendants().OfType<Button>().Select(b => b.Content?.ToString() ?? "")).ToList();
            Assert.DoesNotContain(texte, t => t.Contains("Testserver") || t.Contains("ICS einlesen"));
            Assert.Contains(texte, t => t.Contains("Probe-Ansicht"));
            Assert.Equal("leer = geschlossen", w.Find<TextBox>("bk-f-day-5").PlaceholderText);
            Assert.DoesNotContain(texte, t => t.Contains("leer = frei"));
            // Benachrichtigung: bei Produktfotos unten links (rechts steht das Nachher-Bild), sonst wie überall unten rechts –
            // auch eine schon sichtbare Benachrichtigung rückt beim Wechsel nach links (Fotos fertig, während ein anderes Programm vorn war)
            var host = w.Find<StackPanel>("toast-host");
            w.Toast("Fertig: 2 von 2 Fotos"); Settle();
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Right, host.HorizontalAlignment);

            Open(w, MainWindow.PhotoKey);
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Left, host.HorizontalAlignment);
            var tol = w.GetLogicalDescendants().OfType<TextBlock>().First(t => (t.Text ?? "").StartsWith("Toleranz", StringComparison.Ordinal));
            Assert.Equal(TextWrapping.Wrap, tol.TextWrapping);
            w.Toast("Fertig: Produktfotos"); Settle();
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Left, host.HorizontalAlignment);
            var vergleich = w.Find<StackPanel>("pf-compare");
            Open(w, MainWindow.NlKey);
            w.Toast("Fertig: Newsletter"); Settle();
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Right, host.HorizontalAlignment);
            Assert.NotNull(vergleich);
            var imp = w.GetLogicalDescendants().OfType<TextBlock>().First(t => (t.Text ?? "").StartsWith("Impressum (", StringComparison.Ordinal));
            Assert.Equal(TextWrapping.Wrap, imp.TextWrapping);
        }
        finally { MainWindow.SocialNowOverride = null; MainWindow.BookingNowOverride = null; w.Close(); }
    }
}
