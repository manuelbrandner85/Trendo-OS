using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a (Etappe 0.9.142 „Entwickeln“): gemeinsame Teile der vier Programme-Studios. Vertrauen zu fremden Projekten, Übungsordner, Textfelder ohne Verlust, Exporte mit Abbruch.</summary>
public partial class MainWindow
{
    // ---------------- Fremde Projekte ----------------

    EwVertrauen? _ewBuch; readonly ConditionalWeakTable<ProgramDocument, HashSet<long>> _ewEigen = [];
    EwVertrauen EwBuch => _ewBuch ??= new(Path.Combine(_core.DataRoot, "entwickeln", "eigene-staende.txt"));
    static string EwStand(ProgramDocument d) => EwVertrauen.Stand(d.Studio, d.Data);
    /// <summary>Ist das Projekt auf diesem PC entstanden oder von der Person freigegeben? Nur dann baut und startet Trendo es. Eigen ist, was über <see cref="ProgramNew"/> entstand. Alles aus einer Datei (geöffnet, Version, Sicherung, neu geladen, abgekoppelt) gilt als fremd,
    /// bis sein Stand bekannt ist oder die Person zustimmt. Jeder gezeigte Stand eines eigenen Projekts wird gemerkt (nur Prüfsummen), damit es auch nach dem Schließen als eigenes gilt.</summary>
    public bool EwVertraut(ProgramDocument d)
    {
        var s = EwStand(d); if (!(_ewEigen.TryGetValue(d, out var h) && h.Contains(d.Herkunft))) { if (!EwBuch.Kennt(s)) return false; EwNeu(d); } EwBuch.Merken(s); return true;
    }
    /// <summary>Ab hier ist der Inhalt eigen. Die neue Herkunft sorgt dafür, dass Rückgängig keinen früheren fremden Stand mitnimmt.</summary>
    void EwNeu(ProgramDocument d) => _ewEigen.GetValue(d, _ => []).Add(d.NeueHerkunft());
    /// <summary>Programme bauen, starten und weitergeben darf nur ein Erwachsenen-Profil. Entwerfen und die Vorschau gehen immer.</summary>
    void EwErwachsen() { if (!DarfAusfuehrenStill("ausfuehren", out var warum)) throw new InvalidOperationException(warum); }
    void EwPruefeVertrauen(ProgramDocument d) { EwErwachsen(); if (!EwVertraut(d)) throw new InvalidOperationException("Dieses Projekt kommt nicht von diesem PC. Trendo baut und startet es erst, wenn du oben „Projekt vertrauen“ wählst."); }
    void EwVertrauenGeben(ProgramDocument d, string key) { EwErwachsen(); if (NurPersonSperre(key, "Projekt vertrauen")) return; EwNeu(d); EwVertraut(d); _progMsg[key] = "Trendo baut und startet dieses Projekt jetzt."; }
    Control? EwFremd(ProgramDocument d, string key, string pre, string wo) => EwVertraut(d) ? null : GeldKarte(BgS(HausZeile("Dieses Projekt kommt nicht von diesem PC", K4Warn, pre + "-fremd", true),
        P($"Beim Bauen und Starten läuft Code aus dieser Datei auf deinem PC. Sieh ihn dir zuerst {wo} an. Vertrau nur Projekten, deren Absender du kennst.", null, Schrift.Text), BgR(GeldKnopf(pre + "-b-vertrauen", "Projekt vertrauen", () => ProgramRun(key, () => EwVertrauenGeben(d, key))))));
    ProgramCmd EwVertrauenCmd(string key, string pre) => new(pre + "-vertrauen", "Projekt vertrauen", d => EwVertrauenGeben(d, key), Level: 1, Tip: "Erlaubt Bauen und Starten eines Projekts von einem anderen PC") { NurPerson = true };

    // ---------------- Übungsordner ----------------

    readonly Dictionary<string, string> _ewOrdner = [];
    /// <summary>Ein Ordner je offenem Dokument, in dem Probeläufe arbeiten. Er verschwindet beim Schließen.</summary>
    string EwOrdner(ProgramDocument d) { if (!_ewOrdner.TryGetValue(d.Id, out var o) || !Directory.Exists(o)) _ewOrdner[d.Id] = o = DdZwischen(); return o; }
    void EwOrdnerWeg(ProgramDocument d) { if (_ewOrdner.Remove(d.Id, out var o)) DdWeg(o); }
    void EwAllesWeg() { foreach (var o in _ewOrdner.Values) DdWeg(o); _ewOrdner.Clear(); }
    /// <summary>Meldungen von Werkzeugen ohne Benutzerpfade: kürzer zu lesen, und Claude sieht keine vollen Pfade.</summary>
    static string EwOhnePfad(string t, params string[] ordner) { foreach (var o in ordner.Append(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)).Where(o => o.Length > 3)) t = t.Replace(o + Path.DirectorySeparatorChar, "", StringComparison.OrdinalIgnoreCase).Replace(o, "…", StringComparison.OrdinalIgnoreCase); return t; }

    // ---------------- Felder ----------------

    /// <summary>Mehrzeiliges Feld, das jede Taste sofort ins Dokument schreibt. So geht beim Wechseln oder Schließen nichts verloren; das Tippen ist zusammen ein Rückgängig-Schritt.</summary>
    /// <summary>T-0825k: Plan in voller Höhe, darunter seine Knöpfe, rechts die Eigenschaften mit eigener Rollfläche.</summary>
    static Control EwPlanSeite(Control plan, Control unten, Control eigenschaften, string name)
    {
        var fuss = new ScrollViewer { Content = unten, MaxHeight = 150, Margin = new Thickness(0, Raster.A8, 0, 0) }; DockPanel.SetDock(fuss, Avalonia.Controls.Dock.Bottom); var rechts = GeldKarte(new ScrollViewer { Name = name + "-rollen", Content = eigenschaften }, name);
        return SkSpalten("*,12,330", GeldKarte(new DockPanel { Children = { fuss, plan } }), rechts);
    }
    Control EwText(ProgramDocument d, string name, string label, string wert, Action<JsonObject, string> setze, double hoehe = 90, int max = 4000, string platz = "", bool code = false, Action? danach = null)
    {
        var alt = wert; var erst = true; var t = new TextBox { Name = name, Text = wert, AcceptsReturn = true, AcceptsTab = false, TextWrapping = code ? TextWrapping.NoWrap : TextWrapping.Wrap, MinHeight = hoehe, MaxHeight = Math.Max(hoehe, 420), MaxLength = max, PlaceholderText = platz, HorizontalAlignment = HorizontalAlignment.Stretch }; if (code) t.FontFamily = EwMono; AutomationProperties.SetName(t, label);
        t.TextChanged += (_, _) => { var neu = (t.Text ?? "").ReplaceLineEndings("\n"); if (neu == alt) return; alt = neu; var eigen = EwVertraut(d); if (erst) { erst = false; d.Edit(label, x => setze(x, neu)); } else d.EditMeta(_ => setze(d.Data, neu)); if (eigen) EwVertraut(d); danach?.Invoke(); }; return GeldBeschriftet(label, t);
    }
    static readonly FontFamily EwMono = new("Cascadia Mono, Consolas, monospace");
    /// <summary>Ausgabe oder Code zum Lesen und Kopieren.</summary>
    static TextBox EwLesen(string name, string label, string text, double hoehe = 60, double max = 420) { if (text.Length > 100_000) text = text[..(char.IsHighSurrogate(text[99_999]) ? 99_999 : 100_000)] + "\n… Hier gekürzt."; var t = new TextBox { Name = name, Text = text, IsReadOnly = true, AcceptsReturn = true, FontFamily = EwMono, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.NoWrap, MinHeight = hoehe, MaxHeight = max, HorizontalAlignment = HorizontalAlignment.Stretch }; AutomationProperties.SetName(t, label); return t; }

    // ---------------- Exporte, die bauen ----------------

    /// <summary>Export, der erst etwas baut: eigener Ordner, Fortschritt und „Abbrechen“ wie bei jeder Hintergrundarbeit. Der Export liefert Bytes, die erst am Ende in einem Zug in die Datei kommen.</summary>
    ProgramExport EwBauExport(string id, string label, string ext, string key, Func<ProgramDocument, string, CancellationToken, Task<byte[]>> bauen)
    {
        async Task<string> Los(ProgramDocument d, string ziel)
        {
            EwPruefeVertrauen(d); if (DdLaeuft(key)) throw new InvalidOperationException("Es läuft gerade schon etwas. Warte kurz oder brich es ab."); using var cts = new CancellationTokenSource(); _ddLauf[key] = (cts, d.Id); _ddStand[key] = -1; var o = DdZwischen();
            try { if (CurrentView == key) _ui.Post(() => { if (DdLaeuft(key) && CurrentView == key && !_ddZu) Show(key); }); var b = await Task.Run(() => bauen(d, o, cts.Token), cts.Token); cts.Token.ThrowIfCancellationRequested(); return RzAtomic(ziel, t => File.WriteAllBytes(t, b)); }
            catch (OperationCanceledException e) { throw new InvalidOperationException("Abgebrochen. Es wurde nichts gespeichert.", e); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or TimeoutException) { throw new InvalidOperationException(GtFehler(e), e); }
            catch (InvalidOperationException e) { throw new InvalidOperationException(EwOhnePfad(e.Message, o), e); }
            finally { _ddLauf.Remove(key); _ddBalken.Remove(key); DdWeg(o); }
        }
        return new(id, label, ext, (d, f) => { EwPruefeVertrauen(d); var o = DdZwischen(); try { var b = Task.Run(() => bauen(d, o, CancellationToken.None)).GetAwaiter().GetResult(); return RzAtomic(f, t => File.WriteAllBytes(t, b)); } finally { DdWeg(o); } }) { WriteAsync = Los };
    }
}
