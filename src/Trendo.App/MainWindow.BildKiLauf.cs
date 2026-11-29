using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Kreativ;

namespace Trendo.App;

/// <summary>T-0790 (M2b): gemeinsamer Startweg für Bilder der Bild-KI (sd-cli). Liest die Ausgabe zeilenweise: findet sd-cli keine Grafikkarte,
/// meldet Trendo das sofort mit ehrlicher Dauer im jeweiligen Statusbereich. Abbrechen beendet nur den eigenen sd-cli-Prozess (samt Unterprozessen).
/// Trendo setzt dabei keine Treiber-Umgebungsvariablen und schreibt nichts in die Registry.</summary>
public partial class MainWindow
{
    /// <summary>sd-cli starten (über <see cref="SdRun"/>), bei „keine Grafikkarte“ einmal <paramref name="say"/> mit der Warnung rufen (auf dem UI-Faden).
    /// Liefert sd-cli kein Bild, folgt wie bisher ein zweiter Versuch mit <c>--offload-to-cpu</c> – nicht nach „Abbrechen“.</summary>
    async Task<Cli.Result> SdRunMitHinweis(KiLibraryModel m, string exe, IReadOnlyList<string> args, string output, int w, int h, int count, Action<string> say, CancellationToken ct)
    {
        var cpu = false;
        void Line(string l)
        {
            if (cpu || !ImageAiKit.RunsOnCpu(l)) return;
            cpu = true;
            _core.Audit.Append(Principal.LocalOwner.Name, "bild-ki.prozessor", m.Id);
            _ui.Post(() => say(ImageAiKit.CpuNotice(m, w, h, count)));
        }
        var r = await SdRun(exe, args, Line, ct);
        if (r.Exit != Cli.Cancelled && (!r.Ok || !File.Exists(output)) && !args.Contains("--offload-to-cpu"))
            r = await SdRun(exe, [.. args, "--offload-to-cpu"], Line, ct);
        return r;
    }

    // ---------- Laufende Bild-KI in einem Studio-Programm (Storyboard, Ideenskizze, Szenenbilder) ----------

    CancellationTokenSource? _bildKiCts;
    string? _bildKiKey;
    string _bildKiText = "";

    /// <summary>Ein Bild-KI-Lauf in Studio <paramref name="key"/> beginnt: über der Arbeitsfläche steht eine Karte mit „Abbrechen“.</summary>
    CancellationToken BildKiBegin(string key, string text)
    {
        _bildKiCts?.Dispose();
        _bildKiCts = new CancellationTokenSource(); _bildKiKey = key; _bildKiText = text;
        return _bildKiCts.Token;
    }

    void BildKiEnd() { _bildKiCts?.Dispose(); _bildKiCts = null; _bildKiKey = null; _bildKiText = ""; }

    /// <summary>Laufendes Malen im Studio abbrechen – beendet nur den eigenen sd-cli-Prozess.</summary>
    public void BildKiCancel() => _bildKiCts?.Cancel();

    /// <summary>Warnung „keine Grafikkarte“ im Studio zeigen (Karte und Statuszeile).</summary>
    void BildKiSay(string key, string text) { if (_bildKiKey != key) return; _bildKiText = text; _progMsg[key] = text; if (CurrentView == key) Show(key); }

    Control? BildKiCard(string key)
    {
        if (_bildKiCts is null || _bildKiKey != key) return null;
        var stop = new Button { Name = "bildki-cancel", Content = "Abbrechen", Padding = new Thickness(12, 4), VerticalAlignment = VerticalAlignment.Center };
        stop.Click += (_, _) => { BildKiCancel(); _progMsg[key] = "Wird abgebrochen …"; Show(key); };
        var warn = _bildKiText.StartsWith('⚠');
        var text = NieKuerzen(new TextBlock { Name = "bildki-text", Text = _bildKiText, Foreground = warn ? WarnBrush : Text /* T-0792: Warnfarbe aus dem Theme, wie beim Cover */, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        var row = new DockPanel { LastChildFill = true }; DockPanel.SetDock(stop, Avalonia.Controls.Dock.Right); row.Children.Add(stop); row.Children.Add(text);
        return new Border { Name = "bildki-card", Background = TileBg, BorderBrush = Accent, BorderThickness = new Thickness(4, 0, 0, 0), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10), Child = row };
    }
}
