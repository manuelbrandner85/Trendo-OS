using System.Runtime.ExceptionServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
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

    void MeldungWeg(string key, string? satz) { if (satz is not null && _progMsg.GetValueOrDefault(key) is { Length: > 0 } m && (m.EndsWith(satz, StringComparison.Ordinal) || satz.Contains(m, StringComparison.Ordinal))) { _progMsg.Remove(key); _progErr.Remove(key); } }

    ProgramDocument? PruefDok(EingabePruefung p) => ProgramDocs(p.Key).FirstOrDefault(x => x.Id == p.Dok);
    static EingabeStand PruefStand(EingabePruefung p, bool fokus) => new(p.Feld, p.Feld.Text ?? "", p.Feld.CaretIndex, p.Feld.SelectionStart, p.Feld.SelectionEnd, fokus, p.Key, p.Dok);
    string? PruefSatz(EingabePruefung p) => PruefDok(p) is null ? null : p.Problem(p.Feld.Text ?? "");

    /// <summary>Vor jedem Wechsel: Verschwände dabei Text, der nicht ins Dokument passt? <c>true</c> = der Wechsel findet (noch) nicht statt; die Seite steht wieder wie vorher, der Text ist da, und oben steht die Frage.</summary>
    /// <param name="ziel">Seite, die gezeigt werden soll; bei einem Fenster, das schließt, leer.</param>
    bool EingabeHaeltWechsel(string ziel, string? fenster = null, bool nachKlick = false)
    {
        if (_designOffen) _ui.Post(DesignNachziehen, Avalonia.Threading.DispatcherPriority.Background); // erst, wenn die Seite wieder steht
        if (_pruefFelder.Count == 0 || _haelt || _eingabeAus || _eingabeLauf > 0) return false;
        var zurueck = _backWindow; var wo = fenster ?? (ziel == "start" ? null : zurueck ?? TargetWindow(ziel));
        bool Weg(EingabePruefung p) => ziel == p.Key ? ProgramActive(p.Key)?.Id != p.Dok || p.Sicht().Wo != p.Hier.Wo : wo is not null && _framePage.GetValueOrDefault(wo) == p.Key;
        var weg = _pruefFelder.Where(Weg).Select(p => (P: p, Satz: PruefSatz(p))).Where(x => x.Satz is not null).ToList();
        if (weg.Count == 0) return false;

        var key = weg[0].P.Key; weg.RemoveAll(x => x.P.Key != key);
        var neuDok = ziel == key ? ProgramActive(key) : null; var neu = weg.Select(x => x.P.Sicht()).ToList();
        var wahl = string.Join('\n', [ziel, fenster ?? "", neuDok?.Id ?? "", .. neu.Select(x => x.Wo)]); var text = string.Join('\n', weg.Select(x => x.P.Feld.Text));
        if (!KiActing && _wechselFrage.TryGetValue(key, out var f) && f.Wahl == wahl && f.Text == text && AntwortGilt())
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
        else { _wechselFrage[key] = (wahl, weg[0].P.Dok, text, satz, Weiter); FrageGestellt(); }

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
        if (_eingabeFrage.ContainsKey(key) || ProgramActive(key)?.Id != f.Dok || !_pruefFelder.Any(p => p.Key == key && p.Dok == f.Dok && PruefSatz(p) is not null)) { _wechselFrage.Remove(key); if (f.Wahl == Befehl) MeldungWeg(key, f.Satz); return null; }
        Button K(string name, string text, Action tun, bool haupt) { var b = new Button { Name = name, Content = text, Focusable = false, Padding = new Thickness(12, 4), Margin = new Thickness(0, 0, 6, 4) }; b.Background = haupt ? Accent : TileBg; b.Foreground = haupt ? OnAccent : Text; b.BorderBrush = haupt ? Accent : Edge; b.BorderThickness = new Thickness(1); b.BehaeltFarbe(); b.Focusable = f.Wahl == Befehl; b.Click += (_, _) => { if (haupt || KiActing || AntwortGilt()) tun(); }; return b; } // Claude bekommt immer den Grund, warum er nicht antworten darf
        var knoepfe = new WrapPanel { Children = { K("eingabe-frage-bleiben", "Text verbessern", Bleiben, true), K("eingabe-frage-weiter", "Ohne diesen Text weiter", f.Weiter, false) } };
        return new Border { Name = "eingabe-frage", Background = TileBg, BorderBrush = Accent, BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 8),
            Child = new StackPanel { Spacing = 6, Children = { new TextBlock { Name = "eingabe-frage-text", Text = f.Satz + (f.Wahl == Befehl ? " Der Text steht noch im Feld, und der Befehl ist noch nicht ausgeführt. „Ohne diesen Text weiter“ verwirft den Text und führt ihn aus." : " Der Text steht noch im Feld. Gehst du jetzt weiter, ist er weg. Dieselbe Wahl noch einmal geht ohne ihn weiter."), Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap }, knoepfe } } };

        void Bleiben()
        {
            _wechselFrage.Remove(key); if (f.Wahl == Befehl) MeldungWeg(key, f.Satz);
            var m = _pruefFelder.Where(p => p.Key == key && p.Dok == f.Dok && PruefSatz(p) is not null).Select(p => EingabeMerken(p.Feld)).ToList(); Show(key);
            for (var i = m.Count - 1; i >= 0; i--) EingabeZurueck(m[i] is { } x ? x with { Fokus = i == 0 } : null, true);
        }
    }

    // ---------------- T-0829f5: Befehle, Design und Stil ----------------

    const string Befehl = "\0befehl";

    /// <summary>Ein Befehl (Neues Dokument, Quelle entfernen, Speichern …) lief nicht, weil ein Text nicht passt: Die Person kann ihn verbessern oder ohne ihn weitermachen.</summary>
    void BefehlFragen(string key, EingabeStand schlecht, string satz, Action befehl)
    {
        if (KiActing || schlecht.Dokument is not { } dok || !_pruefFelder.Any(p => p.Key == key && p.Feld == schlecht.Feld && PruefSatz(p) is not null)) return;
        satz = string.Join(" ", _pruefFelder.Where(p => p.Key == key && p.Dok == dok).Select(PruefSatz).OfType<string>().Prepend(satz).Distinct()); // T-0829f6: alles nennen, was „Ohne diesen Text weiter“ verwirft
        _wechselFrage[key] = (Befehl, dok, schlecht.Text, satz, Weiter); FrageGestellt();
        void Weiter()
        {
            if (NurPersonSperre(key, "Ohne diesen Text weiter")) return;
            _wechselFrage.Remove(key); TextVerwerfen(key); ProgramRun(key, befehl);
        }
    }
    void TextVerwerfen(string key) { foreach (var p in _pruefFelder.Where(p => p.Key == key).ToList()) if (PruefSatz(p) is { } s) { MeldungWeg(key, s); p.Verwerfen(); } }

    /// <summary>Für Befehle, die dem offenen Feld seine Quelle wegnehmen. Steht darin Text, der nicht passt, läuft der Befehl nicht – auch nicht beim zweiten Versuch; die Person entscheidet über den Knopf.</summary>
    void EingabeMussPassen(string key, ProgramDocument d)
    {
        if (_befehl == 0 || _eingabeAus || _eingabeLauf > 0 || CurrentView != key) return;
        if (_pruefFelder.FirstOrDefault(p => p.Key == key && p.Dok == d.Id && PruefSatz(p) is not null) is not { } p) return;
        _eingabeSchlecht = PruefStand(p, p.Feld.IsFocused); throw new InvalidOperationException(PruefSatz(p));
    }

    /// <summary>Einstellung ändern, für die Trendo die Oberfläche neu aufbaut (Design, Stil, Farbe …). Ginge dabei Text verloren, fragt Trendo erst; bis dahin ist nichts umgestellt.</summary>
    /// <param name="wahl">Unterscheidet Knöpfe derselben Reihe (Design hell/dunkel …): Nur dieselbe Wahl noch einmal geht ohne den Text weiter.</param>
    void Umbau(string page, Action? aendern = null, string wahl = "", [System.Runtime.CompilerServices.CallerLineNumber] int zeile = 0)
    {
        var diese = (page, zeile, wahl); if (_umbauWahl != diese) foreach (var k in _eingabeFrage.Where(x => x.Value.Was == "umbau").Select(x => x.Key).ToList()) _eingabeFrage.Remove(k);
        _umbauWahl = diese; var von = CurrentView; if (UmbauHaelt(() => { if (CurrentView != von) Show(von); Umbau(page, aendern, wahl, zeile); })) return;
        aendern?.Invoke(); Reopen(page);
    }

    (string, int, string) _umbauWahl;
    readonly Dictionary<string, string> _umbauText = [];
    bool UmbauHaelt(Action weiter)
    {
        if (_haelt || _eingabeAus || _eingabeLauf > 0) return false;
        static string Texte(IEnumerable<Hindernis> l) => string.Join('\n', l.Select(h => h.Stand.Feld.Name + "=" + h.Stand.Text));
        bool Gefragt(IGrouping<string, Hindernis> g) => _eingabeFrage.TryGetValue(g.Key, out var f) && f.Was == "umbau" && _umbauText.GetValueOrDefault(g.Key) == Texte(g) && AntwortGilt();
        if (EingabeHindernisse(true).GroupBy(h => h.Key).FirstOrDefault(g => !Gefragt(g)) is not { } hier) return false;
        var key = hier.Key; var felder = hier.ToList(); var satz = string.Join(" ", felder.Select(h => h.Satz).Distinct());
        if (KiActing) { _nurPersonGestoppt ??= $"{satz} Das hat die Person geschrieben. Claude stellt deshalb nichts um und verwirft den Text nicht."; return true; }

        if (CurrentView != key && !Programs.ContainsKey(CurrentView)) Show(CurrentView); // Schalter und Häkchen zeigen wieder, was wirklich gilt
        MeldungWeg(key, satz); _wechselFrage.Remove(key); _umbauText[key] = Texte(felder); _eingabeFrage[key] = ("umbau", satz, Ja, felder[0].Stand); FrageGestellt();
        _progActive[key] = ProgramDocs(key).FindIndex(x => x.Id == felder[0].Stand.Dokument); Show(key); UpdateLayout();
        foreach (var h in felder.AsEnumerable().Reverse()) EingabeZurueck(h.Stand with { Fokus = h == felder[0] }, true);
        return true;

        void Ja()
        {
            if (NurPersonSperre(key, "Ohne diesen Text weiter")) return;
            TextVerwerfen(key); foreach (var h in felder) if (ActivePageRoot?.GetLogicalDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == h.Stand.Feld.Name) is { } t) OffeneEingaben.Verwerfen(this, t);
            weiter();
        }
    }

    /// <summary>T-0829f6: Ein Feld, dessen Text nicht ins Dokument passt und beim Neuaufbau verloren ginge.</summary>
    sealed record Hindernis(string Key, string Satz, EingabeStand Stand);
    /// <summary>Alle solchen Felder in allen Programmfenstern. Was passt, ist danach im Dokument.</summary>
    /// <param name="verlassen">Auch das Feld mit dem Cursor, das erst beim Verlassen übernimmt.</param>
    List<Hindernis> EingabeHindernisse(bool verlassen)
    {
        var r = _pruefFelder.Select(p => (P: p, Satz: PruefSatz(p))).Where(x => x.Satz is not null).Select(x => new Hindernis(x.P.Key, x.Satz!, PruefStand(x.P, false))).ToList();
        void Dazu(Control? feld, Exception fehler)
        {
            if (feld is not TextBox { Name.Length: > 0 } t || r.Any(h => h.Stand.Feld == t) || SeiteVon(t) is not { } seite || ProgramActive(seite) is not { } dok) return;
            r.Add(new(seite, FriendlyError.From(fehler).Sentence, new(t, t.Text ?? "", t.CaretIndex, t.SelectionStart, t.SelectionEnd, t.IsFocused, seite, dok.Id)));
        }
        _eingabeLauf++;
        try { foreach (var (feld, fehler) in OffeneEingaben.Unpassende(this)) Dazu(feld, fehler); if (verlassen && r.Count == 0 && FeldVerlassen() is { Item2: { } e, Item1: { } m }) Dazu(m.Feld, e); } finally { _eingabeLauf--; }
        return r;
    }
    /// <summary>Das Programm, zu dem ein Feld gehört – auch wenn sein Fenster gerade nicht vorn ist.</summary>
    string? SeiteVon(Control feld) => (_frames.FirstOrDefault(x => x.Value.Frame.IsVisualAncestorOf(feld)).Key is { } id ? _framePage.GetValueOrDefault(id) : ActivePageRoot?.IsVisualAncestorOf(feld) == true ? CurrentView : null) is { } s && Programs.ContainsKey(s) ? s : null;

    // ---------------- T-0829f6: Was als Antwort auf eine Frage zählt ----------------

    /// <summary>Uhr für die Sperre; Tests stellen sie vor, statt zu warten.</summary>
    internal static TimeProvider FrageUhr = TimeProvider.System;
    long _frageRuhe, _klickZuletzt, _tasteZuletzt; bool _frageFrisch, _nurMelden; int _zurueckOffen; Avalonia.Input.Key _tasteWar; readonly HashSet<Avalonia.Input.Key> _tastenUnten = [];
    TimeSpan FrageSperre => TimeSpan.FromMilliseconds(Math.Max(500, Application.Current?.PlatformSettings?.GetDoubleTapTime(Avalonia.Input.PointerType.Mouse).TotalMilliseconds ?? 0));
    bool FrageKurz(long seit) => FrageUhr.GetElapsedTime(seit) < FrageSperre;

    /// <summary>Eine Frage steht neu da. Die Sperre läuft erst, wenn die Seite gezeichnet ist: Klicks und Tasten, die währenddessen gewartet haben, galten noch der alten Seite.</summary>
    void FrageGestellt()
    {
        _frageFrisch = true; _frageRuhe = FrageUhr.GetTimestamp();
        _ui.Post(() => { _frageFrisch = false; _frageRuhe = FrageUhr.GetTimestamp(); }, Avalonia.Threading.DispatcherPriority.Background);
    }

    /// <summary>Darf dieselbe Wahl noch einmal (oder der Knopf „Ohne diesen Text weiter“) Text verwerfen? Nur als eigene Handlung nach der Frage: nicht der zweite Klick eines Doppelklicks, keine gehaltene Taste.
    /// Gilt für jede Frage, gleich auf welchem Weg sie kam. Sonst bleibt die Frage einfach stehen.</summary>
    bool AntwortGilt() => !_frageFrisch && !FrageKurz(_frageRuhe);

    /// <summary>Schnelle Folgeklicks und wiederholte Tasten verlängern die Sperre: Erst nach einer Pause zählt die nächste Handlung.</summary>
    void InitAntworten()
    {
        AddHandler(PointerPressedEvent, (_, _) => { if (FrageKurz(_klickZuletzt)) _frageRuhe = FrageUhr.GetTimestamp(); _klickZuletzt = FrageUhr.GetTimestamp(); }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key is Avalonia.Input.Key.LeftCtrl or Avalonia.Input.Key.RightCtrl or Avalonia.Input.Key.LeftShift or Avalonia.Input.Key.RightShift or Avalonia.Input.Key.LeftAlt or Avalonia.Input.Key.RightAlt or Avalonia.Input.Key.LWin or Avalonia.Input.Key.RWin) return;
            if (!_tastenUnten.Add(e.Key) || e.Key == _tasteWar && FrageKurz(_tasteZuletzt)) _frageRuhe = FrageUhr.GetTimestamp();
            _tasteWar = e.Key; _tasteZuletzt = FrageUhr.GetTimestamp();
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        AddHandler(KeyUpEvent, (_, e) => _tastenUnten.Remove(e.Key), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        Deactivated += (_, _) => _tastenUnten.Clear(); // das Loslassen kommt dann nicht mehr an
    }

    bool _designOffen;
    internal Func<bool>? DesignAndersOverride;
    /// <summary>Windows hat hell oder dunkel gewechselt. Das hat die Person nicht in Trendo gewählt, deshalb keine Frage: Solange ein Text nicht passt, wartet der Umbau; nach dem nächsten Seitenwechsel ohne solchen Text kommt er.</summary>
    internal void DesignNachziehen()
    {
        _designOffen = false; if (!IsVisible || !(DesignAndersOverride?.Invoke() ?? _settings.Theme == "system" && EffectiveTheme("system") != _theme)) return;
        if (_zurueckOffen > 0 || _frageFrisch) { _designOffen = true; _ui.Post(DesignNachziehen, Avalonia.Threading.DispatcherPriority.Background); return; } // T-0829f6: die Seite wurde eben neu gezeichnet, der Text ist noch nicht zurück im Feld
        if (_eingabeLauf > 0 || _befehl > 0 || EingabeHindernisse(true).Count > 0) { _designOffen = true; return; }
        Reopen(CurrentView);
    }

    /// <summary>Programmfenster schließen: erst fragen, wenn dabei Text verloren ginge.</summary>
    bool FensterHaelt(string id) => _framePage.ContainsKey(id) && EingabeHaeltWechsel("", id);

    /// <summary>Trendo schließen: wie <see cref="EingabeVorSchliessen"/>, aber auch für Text in einem Fenster, das gerade nicht vorn ist. Gefragt wird einmal je Programm.</summary>
    internal bool SchliessenHaelt(WindowCloseReason grund, bool programm)
    {
        if (programm || grund is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown) return EingabeVorSchliessen(grund, programm);
        if (_frageFrisch && _eingabeFrage.Values.Any(f => f.Was == "fenster")) return true; // T-0829f6: Die Frage ist noch nicht einmal gezeichnet, und ihr Feld hängt noch nicht im Fenster
        if (EingabeVorSchliessen(grund, programm)) return true;
        if (_pruefFelder.FirstOrDefault(p => p.Key != CurrentView && PruefSatz(p) is not null && !(_eingabeFrage.TryGetValue(p.Key, out var f) && f.Was == "fenster" && AntwortGilt())) is not { } hinten) return false;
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
