using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core.Business;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0820a (Etappe 0.9.138 „Business &amp; Geld“): gemeinsame, ruhige Bausteine der Studios Mahnungen, Belege &amp; Spesen und Preise kalkulieren –
/// Karte ohne Verlauf (Etappe C), Kennzahl, Eingabefeld mit Screenreader-Namen, „heute“ für Tests festlegbar.</summary>
public partial class MainWindow
{
    /// <summary>Tests: „heute“ der Geld-Studios festlegen (Mahnfristen, Verzugszinsen). null = Datum des Rechners.</summary>
    public static DateOnly? GeldHeute { get; set; }
    static DateOnly GeldTag => GeldHeute ?? DateOnly.FromDateTime(DateTime.Today);

    static readonly IBrush GeldWahl = new ImmutableSolidColorBrush(Color.Parse("#26C9A227"));
    static readonly IBrush GeldLinie = new ImmutableSolidColorBrush(Color.Parse("#2EFFFFFF"));

    /// <summary>Ganzes Buch zurück ins Dokument schreiben (ein Rückgängig-Schritt). Schlüssel, die das Buch nicht kennt, bleiben unberührt.</summary>
    static void GeldSetzen(ProgramDocument d, string label, JsonObject neu) => d.Edit(label, x => { foreach (var (k, v) in neu.ToList()) x[k] = v?.DeepClone(); });

    /// <summary>Ruhige Karte (Etappe C): Kachelfläche, feine Kante, keine Verläufe, kein Leuchten.</summary>
    static Border GeldKarte(Control child, string? name = null) => new()
    {
        Name = name, Padding = new Thickness(Raster.A16, Raster.A12), CornerRadius = new CornerRadius(Raster.Ecke), Child = child,
        Background = TileBg, BorderBrush = GeldLinie, BorderThickness = new Thickness(1),
    };

    /// <summary>Kennzahl im Kopf (Wort oben, Wert darunter).</summary>
    static Control GeldKennzahl(string name, string label, string value, IBrush? color = null) => new Border
    {
        Name = name, Padding = new Thickness(Raster.A12, Raster.A8), Margin = new Thickness(0, 0, Raster.A8, Raster.A8), CornerRadius = new CornerRadius(Raster.EckeKlein),
        BorderBrush = GeldLinie, BorderThickness = new Thickness(1), MinWidth = 130,
        Child = new StackPanel { Spacing = 2, Children = {
            new TextBlock { Text = label, Foreground = Muted, FontSize = Schrift.Hilfe },
            new TextBlock { Name = name + "-wert", Text = value, Foreground = color ?? Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold } } },
    };

    /// <summary>Eingabefeld, das beim Verlassen oder mit der Eingabetaste übernimmt – nur, wenn sich der Text geändert hat. Name für Screenreader = Beschriftung.</summary>
    TextBox GeldFeld(string key, string name, string value, string label, Action<string> commit, double width = double.NaN, bool multi = false)
    {
        var shown = value;
        var t = new TextBox { Name = name, Text = value, PlaceholderText = label, AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap, MinHeight = multi ? 64 : 0 };
        if (!double.IsNaN(width)) { t.Width = width; t.HorizontalAlignment = HorizontalAlignment.Left; }
        AutomationProperties.SetName(t, label);
        ToolTip.SetTip(t, label);
        void Commit() { var now = t.Text ?? ""; if (now == shown) return; shown = now; ProgramRun(key, () => commit(now)); }
        t.LostFocus += (_, _) => Commit(); OnEnter(t, Commit);
        return t;
    }

    /// <summary>Feld mit Beschriftung darüber (für Formulare in Zeilen).</summary>
    /// <summary>Feld mit sichtbarer Beschriftung. T-0825k: Dann wiederholt der Platzhalter sie nicht.</summary>
    static Control GeldBeschriftet(string label, Control c) { if (c is TextBox t && t.PlaceholderText == label) t.PlaceholderText = null; return GeldStapel(label, c); }
    static StackPanel GeldStapel(string label, Control c) => new() { Margin = new Thickness(0, 0, Raster.A12, Raster.A8), Spacing = 2, Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = Schrift.Hilfe }, c } };

    static Button GeldKnopf(string name, string label, Action click, string? tip = null)
    {
        var b = new Button { Name = name, Content = label, Padding = new Thickness(Raster.A12, 5), Margin = new Thickness(0, 0, Raster.A8, 0) };
        AutomationProperties.SetName(b, label);
        if (tip is not null) ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    static decimal GeldBetrag(string text, string was)
    {
        if (!BizJson.TryBetrag(text, out var v)) throw new ArgumentException($"{was}: bitte eine Zahl eintragen, z. B. „1.250,00“.");
        return v;
    }

    static DateOnly GeldDatum(string text, string was) => BizJson.Datum(text) ?? throw new ArgumentException($"{was}: bitte ein Datum wie „15.11.2026“ eintragen.");
}
