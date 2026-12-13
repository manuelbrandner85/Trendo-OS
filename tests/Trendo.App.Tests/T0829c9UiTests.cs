using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.App;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0829c9: Hinweis über der Tabelle, welche CSV-Spalten Text geworden sind, mit „Als Zahl“ und Rückgängig.</summary>
public class T0829c9UiTests
{
    static void Pump() { for (var i = 0; i < 5; i++) Avalonia.Threading.Dispatcher.UIThread.RunJobs(); }
    static MainWindow Oeffne(string text) { var (w, _, root) = Ui.Open(); var f = Path.Combine(root, "kunden.csv"); File.WriteAllText(f, text); w.SheetOpen(f); w.Show("tabelle"); Pump(); return w; }
    /// <summary>Mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER ein Bild zum Ansehen ablegen (nie im Repo).</summary>
    static void Bild(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1" || Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is not { Length: > 0 } dir) return;
        for (var i = 0; i < 60; i++) { Pump(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Thread.Sleep(30); }
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"));
    }
    static string? Hinweis(MainWindow w) => w.TryFind<TextBlock>("tabelle-csv-text")?.Text;

    [AvaloniaFact(DisplayName = "T-0829c9 Eine Spalte: Hinweis steht da, „Als Zahl“ rechnet sie mit, Strg+Z und Wiederholen stimmen")]
    public void EineSpalte()
    {
        var w = Oeffne("Ort;PLZ;Menge\nDresden;01067;05\nBerlin;10115;08"); const string soll = "Spalte B als Text übernommen, damit führende Nullen bleiben. Sie zählt in Summen nicht mit.";
        Assert.Equal(soll, Hinweis(w)); w.SheetSelect("C2:C3"); Assert.Equal(13, w.SheetSelectionStats().Sum); w.SheetSelect("B2:B3"); Assert.Equal((0, 0), (w.SheetSelectionStats().Sum, w.SheetSelectionStats().Numbers)); Assert.Equal("01067", w.SheetDisplay("B2"));
        var b = w.Find<Button>("tabelle-csv-zahl-B"); Assert.Equal("Als Zahl", b.Content); b.Press(); Pump();
        Assert.Null(Hinweis(w)); Assert.Equal("1067", w.SheetDisplay("B2")); Assert.Equal(11182, w.SheetSelectionStats().Sum);
        w.Find<Control>("tabelle-grid").RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Z, KeyModifiers = KeyModifiers.Control }); Pump();
        Assert.Equal(soll, Hinweis(w)); Assert.Equal("01067", w.SheetDisplay("B2")); w.SheetRedo(); Pump(); Assert.Null(Hinweis(w)); Assert.Equal("1067", w.SheetDisplay("B2")); w.Close();
    }

    [AvaloniaFact(DisplayName = "T-0829c9 Mehrere Spalten in einer Meldung, einzeln oder alle als Zahl; Ausblenden lässt sie Text; ohne Kennziffern kein Hinweis")]
    public void MehrereSpalten()
    {
        var w = Oeffne("Nr.;PLZ;Fax;Menge\n001;01067;0351 123456;05\n002;10115;030 123456;08"); Assert.StartsWith("Spalten A, B und C als Text", Hinweis(w)); Bild(w, "csv-hinweis");
        w.Find<Button>("tabelle-csv-zahl-B").Press(); Pump(); Assert.StartsWith("Spalten A und C als Text", Hinweis(w)); w.Find<Button>("tabelle-csv-zahl-alle").Press(); Pump(); Assert.Null(Hinweis(w));
        w.SheetUndo(); Pump(); Assert.StartsWith("Spalten A und C als Text", Hinweis(w)); w.SheetUndo(); Pump(); Assert.StartsWith("Spalten A, B und C als Text", Hinweis(w));
        w.Show("tabelle"); Pump(); w.Find<Button>("tabelle-csv-aus").Press(); Pump(); Assert.Null(Hinweis(w)); Assert.Equal("01067", w.SheetDisplay("B2")); w.Close();
        var z = Oeffne("Artikel;Menge\na;05\nb;08"); Assert.Null(Hinweis(z)); Bild(z, "csv-ohne-hinweis"); z.Close();
    }
}
