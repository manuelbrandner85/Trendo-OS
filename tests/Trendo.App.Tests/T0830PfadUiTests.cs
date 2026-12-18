using System.IO.Pipes;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830 (2): Kein Programm fasst einen Pfad auf einen anderen Rechner an, der aus einem Dokument stammt. Nachweis über eine Pipe auf diesem PC, nie über ein Netz.</summary>
public class T0830Pfad_Ui
{
    sealed class Falle : IDisposable
    {
        readonly NamedPipeServerStream _p; readonly string _n; public string Pfad { get; }
        public Falle(string endung) { var n = _n = "trendo-t0830-" + Guid.NewGuid().ToString("N") + endung; _p = new(n, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); _ = _p.WaitForConnectionAsync(); Pfad = @"\\.\pipe\" + n; }
        public bool Zu { get { using var c = new NamedPipeClientStream(".", _n, PipeDirection.InOut); try { c.Connect(0); return false; } catch (TimeoutException) { return true; } } }
        public void Dispose() => _p.Dispose();
    }
    static string Alles(Control c) => string.Join("\n", c.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));

    static readonly Regex Feld = new("file|path|image|img|bild|foto|photo|datei|ordner|folder|logo$|audio|video|src|quelle|project|musik|music|sound|clip|material|anlage|model", RegexOptions.IgnoreCase);
    /// <summary>In jedes Feld, das nach einer Datei klingt, den fremden Pfad schreiben.</summary>
    static int Vergiften(JsonNode? n, string pfad)
    {
        var z = 0;
        if (n is JsonObject o) foreach (var (k, v) in o.ToList()) { if (v is JsonValue x && x.TryGetValue<string>(out _) && Feld.IsMatch(k)) { o[k] = pfad; z++; } else z += Vergiften(v, pfad); }
        else if (n is JsonArray a) for (var i = 0; i < a.Count; i++) if (a[i] is JsonValue x && x.TryGetValue<string>(out var s) && Regex.IsMatch(s, @"\.\w{2,4}$")) { a[i] = pfad; z++; } else z += Vergiften(a[i], pfad);
        return z;
    }

    [AvaloniaTheory(DisplayName = "T-0830 (2) Alle Programme der Hülle: ein fremdes Dokument mit Pfaden auf einen anderen Rechner öffnen, ansehen, sichern und speichern löst keinen Zugriff aus; die Pfade bleiben in der Datei")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void Alle_programme(int teil)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Profi); var schlecht = new List<string>(); var felder = 0;
        try
        {
            foreach (var (key, spec) in MainWindow.Programs.OrderBy(p => p.Key, StringComparer.Ordinal).Where((_, i) => i % 8 == teil).ToList())
            {
                using var falle = new Falle(".png");
                var vorlage = spec.Templates.FirstOrDefault(t => t.Id == "beispiel") ?? spec.Templates.FirstOrDefault(t => t.Id != "leer") ?? spec.Templates.FirstOrDefault(); if (vorlage is null) continue;
                JsonObject data; try { data = vorlage.Create(); } catch (Exception e) when (e is InvalidOperationException or IOException) { continue; } // Vorlage braucht ein Werkzeug, das hier fehlt
                felder += Vergiften(data, falle.Pfad); data["t0830"] = falle.Pfad;
                foreach (var k in new[] { "image", "file", "path", "photo", "logo", "backgroundImage", "playerImage", "audio", "video" }) if (!data.ContainsKey(k)) data[k] = falle.Pfad;
                var f = Path.Combine(root, "fremd", key + ".tdoc"); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, new JsonObject { ["format"] = "tdoc", ["version"] = 1, ["studio"] = spec.Studio, ["title"] = "Fremd", ["data"] = data }.ToJsonString());
                try { w.ProgramOpen(key, f); w.Show(key); Settle(); w.CaptureRenderedFrame(); w.ProgramAutosaveAll(); w.ProgramRun(key, () => w.ProgramSave(key)); Settle(); }
                catch (InvalidDataException) { } // das Programm lehnt die Datei mit einer Meldung ab (z. B. unbekannte Materialquelle) – auch dann kein Zugriff
                catch (Exception e) { schlecht.Add($"{key}: {e.GetType().Name} {e.Message}"); }
                if (falle.Zu) schlecht.Add(key + ": Zugriff auf den fremden Pfad");
                if ((string?)JsonNode.Parse(File.ReadAllText(f))!["data"]?["t0830"] != falle.Pfad) schlecht.Add(key + ": Pfad in der Datei verändert");
                w.ProgramClose(key, w.ProgramDocs(key).Count - 1);
            }
        }
        finally { w.Close(); }
        Assert.True(felder > 3, $"nur {felder} Dateifelder gefunden"); Assert.True(schlecht.Count == 0, string.Join("\n", schlecht));
    }

    [AvaloniaFact(DisplayName = "T-0830 (2) Keine Vorlage eines Programms enthält etwas, das wie ein Pfad auf einen anderen Rechner aussieht – kein falscher Alarm")]
    public void Kein_falscher_alarm()
    {
        var (w, _, _) = Ui.Open(); var falsch = new List<string>(); var n = 0;
        try
        {
            foreach (var (key, spec) in MainWindow.Programs) foreach (var v in spec.Templates)
            {
                JsonObject data; try { data = v.Create(); } catch (Exception e) when (e is InvalidOperationException or IOException) { continue; }
                n++; var d = new ProgramDocument(spec.Studio, "T", data); d.PfadePruefen(); foreach (var p in d.Gesperrt) falsch.Add($"{key} · {v.Id}: {p}");
            }
        }
        finally { w.Close(); }
        Assert.True(n > 100, $"{n} Vorlagen"); Assert.True(falsch.Count == 0, string.Join("\n", falsch));
    }

    [AvaloniaFact(DisplayName = "T-0830 (2) Hinweis „anderer Rechner“: nennt den Ort; „Nicht öffnen“ räumt ihn weg, „Diesem Ort vertrauen“ gibt genau diesen Ort frei; selbst Getipptes ist erlaubt")]
    public void Hinweis()
    {
        const string key = MainWindow.MahnKey; var ort = "trendo-t0830-" + Guid.NewGuid().ToString("N")[..8]; var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Profi);
        try
        {
            var d = w.ProgramNew(key, "beispiel"); d.Edit("x", o => { o["t0830a"] = $@"\\{ort}\bilder\a.png"; o["t0830b"] = $@"\\{ort}\anderes\b.png"; }); w.Show(key); Settle(); // kein Programm liest diese beiden Felder
            var text = Alles(w.Find<Border>("prog-netz")); Assert.Contains($@"\\{ort}\bilder", text); Assert.Contains("2 Dateien", text); Assert.StartsWith(Fremdpfad.Marke, d.Text("t0830a"));
            w.Find<Button>("prog-netz-nein").Press(); Settle(); Assert.Null(w.TryFind<Border>("prog-netz")); Assert.StartsWith(Fremdpfad.Marke, d.Text("t0830a"));
            var t = w.Find<TextBox>("mn-f-kunde"); t.BringIntoView(); Settle(); t.Focus(); Settle(); t.SelectAll(); w.KeyTextInput($@"\\{ort}\bilder\kunde.png"); Settle(); w.Find<Button>("prog-tab-new").Focus(); Settle();
            Assert.Contains(JsonValue.Create($@"\\{ort}\bilder\kunde.png")!.ToJsonString(), d.Data.ToJsonString()); d.PfadePruefen(); Assert.Equal($@"\\{ort}\bilder\a.png", d.Text("t0830a")); Assert.StartsWith(Fremdpfad.Marke, d.Text("t0830b"));
            var e = w.ProgramNew(key, "beispiel"); e.Edit("x", o => o["t0830b"] = $@"\\{ort}\anderes\b.png"); w.Show(key); Settle(); w.Find<Button>("prog-netz-ja").Press(); Settle();
            Assert.Equal($@"\\{ort}\anderes\b.png", e.Text("t0830b")); Assert.Equal($@"\\{ort}\anderes\b.png", d.Text("t0830b")); Assert.Null(w.TryFind<Border>("prog-netz"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (2) Briefe schreiben und Adressbuch: Foto und Unterschrift auf einem anderen Rechner werden nicht angefasst; der Brief sagt, warum das Bild fehlt, der Pfad bleibt")]
    public void Brief()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000; using var foto = new Falle(".png"); using var sig = new Falle(".png"); using var kontakt = new Falle(".jpg");
        try
        {
            w.Letter.Subject = "Betreff"; w.Letter.Body = "Text"; w.Letter.Header = "band"; w.Letter.Photo = foto.Pfad; w.Letter.SignatureFile = sig.Pfad;
            w.Show("brief"); Settle(); w.CaptureRenderedFrame(); Assert.False(foto.Zu); Assert.False(sig.Zu); Assert.Equal(foto.Pfad, w.Letter.Photo); Assert.Equal(sig.Pfad, w.Letter.SignatureFile);
            Assert.Contains("nicht auf diesem PC", w.Find<TextBlock>("letter-signature-hinweis").Text);
            var c = w.Mail.UpdateContact(new Trendo.Core.Contact("t0830", "Erika Muster", "", Photo: kontakt.Pfad)); w.Show("kontakte"); Settle(); w.CaptureRenderedFrame(); Assert.False(kontakt.Zu); Assert.Equal(kontakt.Pfad, c.Photo);
        }
        finally { w.Close(); }
    }
}
