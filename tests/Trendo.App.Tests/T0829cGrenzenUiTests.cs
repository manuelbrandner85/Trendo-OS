using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c Sicherheitsprüfung: Dokumente, die präparierte Texte schon gespeichert enthalten, öffnen und zeigen eine Meldung; die CSV-Ausgabe enthält keine Formeln.
[Collection("Claude")]
public class T0829cGrenzen_Ui
{
    const string M = MainWindow.MatheKey, N = MainWindow.NaturKey;
    static string X(string s, int n) => string.Concat(Enumerable.Repeat(s, n));
    static void Bis(Func<bool> ok, int ms = 30000) { var sw = Stopwatch.StartNew(); while (!ok() && sw.ElapsedMilliseconds < ms) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Assert.True(ok(), "Zustand nicht erreicht"); }

    public static TheoryData<string> Boese => new() { X("(", 100_000), X("-", 100_000), "[1 2; 3 4]·" + X("(", 4900), "[1 2; 3 4]·" + X("-", 4900), X("(", 1900), X("-", 1900) };

    [AvaloniaTheory(DisplayName = "T-0829c Grenzen: Mathe-Helfer öffnet ein präpariertes Dokument, zeigt Meldungen, hängt nicht und rechnet danach normal weiter; der Text im Dokument bleibt"), MemberData(nameof(Boese))]
    public void Mathe_Dokument(string text)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(M, "leer"); var d = w.ProgramActive(M)!;
            JsonObject O(string n, string art, string def) => new() { ["name"] = n, ["art"] = art, ["def"] = def, ["farbe"] = 0, ["sichtbar"] = true };
            d.Edit("Probe", x =>
            {
                x["eingabe"] = text; x["graphVon"] = text; x["graphBis"] = text;
                x["rechnungen"] = new JsonArray([.. new[] { "auto", "matrix", "statistik", "gleichung", "ableiten" }.Select(a => (JsonNode)new JsonObject { ["art"] = a, ["eingabe"] = text, ["variable"] = "", ["von"] = text, ["bis"] = text })]);
                x["objekte"] = new JsonArray([O("f", "funktion", text), O("a", "regler", text), O("A", "punkt", text), O("u", "figur", $"Kreis(A; {text})"), O("g", "funktion", "x^2"),
                    .. Enumerable.Range(0, 40).Select(i => (JsonNode)O("k_" + i, "funktion", i == 39 ? "x" : $"k_{i + 1}(x)+k_{i + 1}(x)"))]);
            });
            var datei = Path.Combine(root, "boese" + ProgramDocument.Extension); d.Save(datei); w.ProgramNew(M, "leer");
            var f = ProgramDocument.Load(datei, d.Studio); Assert.Equal(text, f.Text("eingabe")); var kopie = Path.Combine(root, "boese2" + ProgramDocument.Extension); File.Copy(datei, kopie);
            var sw = Stopwatch.StartNew(); w.ProgramOpen(M, kopie); w.Show(M); Settle(); if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(M); } Settle(); var dauer = sw.Elapsed; Bis(() => !w.MhRechnetNoch); Settle(); Assert.True(dauer.TotalSeconds < 12, $"Öffnen dauerte {dauer.TotalSeconds:0.0} s");
            TestContext.Current.TestOutputHelper?.WriteLine($"geöffnet in {dauer.TotalMilliseconds:0} ms, Länge {text.Length}");
            var p = w.ProgramActive(M)!; Assert.Equal(text, p.Text("eingabe")); var welt = w.MhWelt(p); foreach (var n in new[] { "f", "u", "k_0" }) Assert.NotNull(welt[n].Fehler); Assert.Equal(9, welt["g"].F!(3));
            for (var i = 0; i < 5; i++) { var (l, fehler) = w.MhLoesung(p, i); Assert.Null(l); Assert.InRange(fehler!.Length, 10, 500); }
            var t = w.Find<TextBox>("mh-eingabe"); t.Focus(); t.Text = "3/4 + 5/6"; Settle(); t.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = t }); Settle(); Bis(() => !w.MhRechnetNoch); Settle();
            Assert.StartsWith("19/12", w.Find<TextBlock>("mh-ergebnis").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Grenzen: Naturwissenschaft öffnet ein präpariertes Dokument in jedem Bereich und zeigt Meldungen"), MemberData(nameof(Boese))]
    public void Natur_Dokument(string text)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(N, "leer"); var d = w.ProgramActive(N)!;
            d.Edit("Probe", x =>
            {
                foreach (var k in new[] { "molEingabe", "rxEingabe", "einEingabe", "phWerte", "phZiel" }) x[k] = text;
                x["eintraege"] = new JsonArray([.. new[] { "molmasse", "reaktion", "stoffmengen", "einheiten", "physik", "element" }.Select(a => (JsonNode)new JsonObject { ["art"] = a, ["eingabe"] = text, ["formel"] = "geschwindigkeit", ["gesucht"] = "v", ["ziel"] = text, ["mengen"] = new JsonObject { ["H2"] = text } })]);
            });
            var datei = Path.Combine(root, "boese" + ProgramDocument.Extension); d.Save(datei); var kopie = Path.Combine(root, "boese2" + ProgramDocument.Extension); File.Copy(datei, kopie);
            w.ProgramOpen(N, kopie); w.Show(N); Settle(); var p = w.ProgramActive(N)!; Assert.Equal(text, p.Text("rxEingabe"));
            foreach (var b in new[] { "molmasse", "reaktion", "stoffmengen", "einheiten", "physik", "pse" })
            {
                var sw = Stopwatch.StartNew(); Assert.NotNull(w.TryFind<Button>("nw-tab-" + b)); w.Find<Button>("nw-tab-" + b).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
                TestContext.Current.TestOutputHelper?.WriteLine($"{b} {sw.ElapsedMilliseconds} ms, Länge {text.Length}"); Assert.True(sw.Elapsed.TotalSeconds < 12, $"{b} dauerte {sw.Elapsed.TotalSeconds:0.0} s");
            }
            foreach (var k in new[] { "molEingabe", "rxEingabe", "einEingabe", "phWerte", "phZiel" }) Assert.Equal(text, p.Text(k)); // nur ansehen ändert nichts, auch wenn das Feld gekürzt zeigt
            w.Find<Button>("nw-tab-reaktion").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); var rx = w.Find<TextBox>("nw-rx"); rx.Focus(); rx.Text = "H2 + O2 -> H2O"; Settle(); Assert.Equal("H2 + O2 -> H2O", p.Text("rxEingabe")); Assert.Contains("2 H₂O", w.Find<TextBlock>("nw-rx-live-wert").Text); p.Undo(); Assert.Equal(text, p.Text("rxEingabe"));
            foreach (var e in p.List("eintraege").Select(MainWindow.NwRechne)) { Assert.InRange(e.Fehler!.Length, 10, 510); Assert.True(e.Aufgabe.Length < 400); }
            Assert.Equal(text, p.List("eintraege")[0]!["eingabe"]!.GetValue<string>());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Grenzen: CSV des Laborhefts – Notizen mit =, +, -, @, Tab und Zeilenumbruch werden Text, echte Zahlen bleiben Zahlen")]
    public void Csv_ohne_Formeln()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            w.ProgramNew(N, "leer"); var d = w.ProgramActive(N)!;
            string[] boese = ["=1+1", "+1+1", "-1+1", "@SUM(A1)", "=HYPERLINK(\"http://x\";\"y\")", "  =1+1", "＝1+1", "-", "Zeile\r=1+1"], gut = ["-12,5", "+3", "42", "Beobachtung: blau"];
            d.Edit("Probe", x => x["eintraege"] = new JsonArray([.. boese.Concat(gut).Append("\t=1+1").Append("\r=1+1").Append("\n=1+1").Select(t => (JsonNode)new JsonObject { ["art"] = "notiz", ["eingabe"] = t }), new JsonObject { ["art"] = "=cmd", ["eingabe"] = "=2+3" }]));
            var f = Path.Combine(root, "heft.csv"); MainWindow.Programs[N].Exports.Single(x => x.Name == "csv").Write(d, f); var csv = File.ReadAllText(f, Encoding.UTF8);
            foreach (var t in boese[..^1]) Assert.Contains(";\"'" + t.Replace("\"", "\"\"") + "\";", csv);
            foreach (var z in new[] { "\t", "\r", "\n" }) Assert.Contains(";\"'" + z + "=1+1\";", csv);
            Assert.Contains("\"Zeile\r=1+1\"", csv); // Zeilenumbruch im Feld steht in Anführungszeichen und beginnt keine neue Zelle
            foreach (var t in gut) Assert.Contains($";\"{t}\";", csv);
            Assert.Contains("\"'=cmd\";\"'=2+3\"", csv);
            // keine Zelle beginnt mit einem Formelzeichen
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(csv, "(?<=[;\\n])\"((?:[^\"]|\"\")*)\"")) Assert.False(Trendo.Core.Business.ExportZelle.Gefaehrlich(m.Groups[1].Value), m.Value);
        }
        finally { w.Close(); }
    }
}
