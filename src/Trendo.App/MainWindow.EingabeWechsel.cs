using System.Runtime.ExceptionServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829f3: Text, der nicht ins Dokument passt (zu lang), darf beim Wechseln nicht verschwinden. Felder mit einer Grenze melden sich hier an.
/// Nähme ein Wechsel ein solches Feld weg, bleibt die Seite stehen und fragt einmal nach; dieselbe Wahl noch einmal geht ohne den Text weiter.</summary>
public partial class MainWindow
{
    /// <param name="Problem">Satz, warum der Text nicht passt; null = passt oder niemand braucht ihn mehr.</param>
    /// <param name="Sicht">Was gerade gewählt ist (Quelle, Reiter, Sammlung) und wie man dorthin zurückkommt. Ändert sich das, verschwindet das Feld.</param>
    sealed record EingabePruefung(TextBox Feld, string Key, string Dok, Func<string, string?> Problem, Func<(string Wo, Action Hin)> Sicht, (string Wo, Action Hin) Hier, Action Verwerfen);
    readonly List<EingabePruefung> _pruefFelder = [];
    readonly Dictionary<string, (string Wahl, string Dok, string Text, string Satz, Action Weiter)> _wechselFrage = [];
    bool _haelt;

    void EingabePruefen(TextBox t, string key, ProgramDocument d, Func<string, string?> problem, Func<(string Wo, Action Hin)> sicht, Action verwerfen)
    {
        var p = new EingabePruefung(t, key, d.Id, problem, sicht, sicht(), verwerfen);
        t.AttachedToVisualTree += (_, _) => { if (!_pruefFelder.Contains(p)) _pruefFelder.Add(p); };
        t.DetachedFromVisualTree += (_, _) => _pruefFelder.Remove(p);
    }

    /// <summary>Den Satz zu einer Ablehnung holen, ohne etwas zu ändern.</summary>
    static string? EingabeSatz(Action pruefen) { try { pruefen(); return null; } catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { return FriendlyError.From(e).Sentence; } }

    void MeldungWeg(string key, string? satz) { if (satz is not null && _progMsg.GetValueOrDefault(key)?.EndsWith(satz, StringComparison.Ordinal) == true) { _progMsg.Remove(key); _progErr.Remove(key); } }

    ProgramDocument? PruefDok(EingabePruefung p) => ProgramDocs(p.Key).FirstOrDefault(x => x.Id == p.Dok);
    static EingabeStand PruefStand(EingabePruefung p, bool fokus) => new(p.Feld, p.Feld.Text ?? "", p.Feld.CaretIndex, p.Feld.SelectionStart, p.Feld.SelectionEnd, fokus, p.Key, p.Dok);
    string? PruefSatz(EingabePruefung p) => PruefDok(p) is null ? null : p.Problem(p.Feld.Text ?? "");

    /// <summary>Vor jedem Wechsel: Verschwände dabei Text, der nicht ins Dokument passt? <c>true</c> = der Wechsel findet (noch) nicht statt; die Seite steht wieder wie vorher, der Text ist da, und oben steht die Frage.</summary>
    /// <param name="ziel">Seite, die gezeigt werden soll; bei einem Fenster, das schließt, leer.</param>
    bool EingabeHaeltWechsel(string ziel, string? fenster = null, bool nachKlick = false)
    {
        if (_pruefFelder.Count == 0 || _haelt || _eingabeAus || _eingabeLauf > 0) return false;
        var zurueck = _backWindow; var wo = fenster ?? (ziel == "start" ? null : zurueck ?? TargetWindow(ziel));
        bool Weg(EingabePruefung p) => ziel == p.Key ? ProgramActive(p.Key)?.Id != p.Dok || p.Sicht().Wo != p.Hier.Wo : wo is not null && _framePage.GetValueOrDefault(wo) == p.Key;
        var weg = _pruefFelder.Where(Weg).Select(p => (P: p, Satz: PruefSatz(p))).Where(x => x.Satz is not null).ToList();
        if (weg.Count == 0) return false;

        var key = weg[0].P.Key; weg.RemoveAll(x => x.P.Key != key);
        var neuDok = ziel == key ? ProgramActive(key) : null; var neu = weg.Select(x => x.P.Sicht()).ToList();
        var wahl = string.Join('\n', [ziel, fenster ?? "", neuDok?.Id ?? "", .. neu.Select(x => x.Wo)]); var text = string.Join('\n', weg.Select(x => x.P.Feld.Text));
        if (!KiActing && _wechselFrage.TryGetValue(key, out var f) && f.Wahl == wahl && f.Text == text)
        {
            _wechselFrage.Remove(key); foreach (var (p, s) in weg) { MeldungWeg(key, s); p.Verwerfen(); } // die Person hat es gelesen und noch einmal dasselbe gewählt
            return false;
        }

        // zurück auf Anfang: dasselbe Dokument, dieselbe Quelle, derselbe Reiter
        var staende = weg.Select(x => PruefStand(x.P, x.P == weg[0].P)).ToList();
        foreach (var (p, s) in weg) { p.Hier.Hin(); MeldungWeg(key, s); }
        _progActive[key] = ProgramDocs(key).FindIndex(x => x.Id == weg[0].P.Dok); _ciFokus = null; _eingabeFrage.Remove(key);
        if (zurueck is not null && Windows.Get(zurueck) is { } w && ziel.Length > 0) w.History.Add(ziel);
        var satz = string.Join(" ", weg.Select(x => x.Satz).Distinct());
        if (KiActing) { var grund = $"{satz} Das hat die Person geschrieben. Claude wechselt deshalb nicht und verwirft den Text nicht."; _nurPersonGestoppt ??= grund; _progMsg[key] = grund; }
        else _wechselFrage[key] = (wahl, weg[0].P.Dok, text, satz, Weiter);

        void Zeigen()
        {
            _haelt = true; _backWindow = null;
            try { Show(key); } finally { _haelt = false; _backWindow = zurueck; }
            foreach (var m in staende.AsEnumerable().Reverse()) EingabeZurueck(m, true);
        }
        if (nachKlick) NachKlick(Zeigen); else Zeigen();
        return true;

        void Weiter()
        {
            if (NurPersonSperre(key, "Ohne diesen Text weiter")) return;
            _wechselFrage.Remove(key); foreach (var p in _pruefFelder.Where(p => p.Key == key && PruefSatz(p) is not null).ToList()) { MeldungWeg(key, PruefSatz(p)); p.Verwerfen(); }
            if (fenster is not null) { CloseWindow(fenster); return; }
            if (neuDok is not null && ProgramDocs(key).IndexOf(neuDok) is >= 0 and var i) _progActive[key] = i;
            foreach (var s in neu) s.Hin();
            if (zurueck is not null && Windows.Get(zurueck) is not null) { GoBack(zurueck); return; }
            Show(ziel);
        }
    }

    /// <summary>Die Frage über der Arbeitsfläche. Sie verschwindet von selbst, sobald der Text passt oder weg ist.</summary>
    Control? WechselKarte(string key)
    {
        if (!_wechselFrage.TryGetValue(key, out var f)) return null;
        if (_eingabeFrage.ContainsKey(key) || ProgramActive(key)?.Id != f.Dok || !_pruefFelder.Any(p => p.Key == key && p.Dok == f.Dok && PruefSatz(p) is not null)) { _wechselFrage.Remove(key); return null; }
        Button K(string name, string text, Action tun, bool haupt) { var b = new Button { Name = name, Content = text, Focusable = false, Padding = new Thickness(12, 4), Margin = new Thickness(0, 0, 6, 4) }; b.Background = haupt ? Accent : TileBg; b.Foreground = haupt ? OnAccent : Text; b.BorderBrush = haupt ? Accent : Edge; b.BorderThickness = new Thickness(1); b.BehaeltFarbe(); b.Click += (_, _) => tun(); return b; }
        var knoepfe = new WrapPanel { Children = { K("eingabe-frage-bleiben", "Text verbessern", Bleiben, true), K("eingabe-frage-weiter", "Ohne diesen Text weiter", f.Weiter, false) } };
        return new Border { Name = "eingabe-frage", Background = TileBg, BorderBrush = Accent, BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 8),
            Child = new StackPanel { Spacing = 6, Children = { new TextBlock { Name = "eingabe-frage-text", Text = $"{f.Satz} Der Text steht noch im Feld. Gehst du jetzt weiter, ist er weg. Dieselbe Wahl noch einmal geht ohne ihn weiter.", Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap }, knoepfe } } };

        void Bleiben()
        {
            _wechselFrage.Remove(key);
            var m = _pruefFelder.Where(p => p.Key == key && p.Dok == f.Dok && PruefSatz(p) is not null).Select(p => EingabeMerken(p.Feld)).ToList(); Show(key);
            for (var i = m.Count - 1; i >= 0; i--) EingabeZurueck(m[i] is { } x ? x with { Fokus = i == 0 } : null, true);
        }
    }

    /// <summary>Programmfenster schließen: erst fragen, wenn dabei Text verloren ginge.</summary>
    bool FensterHaelt(string id) => _framePage.ContainsKey(id) && EingabeHaeltWechsel("", id);

    /// <summary>Trendo schließen: wie <see cref="EingabeVorSchliessen"/>, aber auch für Text in einem Fenster, das gerade nicht vorn ist. Gefragt wird einmal je Programm.</summary>
    internal bool SchliessenHaelt(WindowCloseReason grund, bool programm)
    {
        if (EingabeVorSchliessen(grund, programm)) return true;
        if (programm || grund is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown) return false;
        if (_pruefFelder.FirstOrDefault(p => p.Key != CurrentView && PruefSatz(p) is not null && !(_eingabeFrage.TryGetValue(p.Key, out var f) && f.Was == "fenster")) is not { } hinten) return false;
        var stand = PruefStand(hinten, true); _progActive[hinten.Key] = ProgramDocs(hinten.Key).FindIndex(x => x.Id == hinten.Dok); Show(hinten.Key); UpdateLayout(); EingabeZurueck(stand, true); // war das Fenster minimiert, hängt die Seite erst nach dem Anordnen darin
        return EingabeVorSchliessen(grund, programm);
    }

    /// <summary>Ein Feld schreibt ins Dokument. Wird es gerade abgelöst, geht eine Ablehnung über den Weg der Befehle: Meldung, und der Text steht danach wieder im neuen Feld.</summary>
    void DokNimm(string key, Action schreiben)
    {
        if (!_abloesen) { schreiben(); return; }
        try { schreiben(); } catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { ProgramRun(key, () => ExceptionDispatchInfo.Throw(e)); }
    }
}
