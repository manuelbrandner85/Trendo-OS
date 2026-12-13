using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829a2: EIN Weg für Text, der noch in einem offenen Eingabefeld steht. Jede Fläche, die ein Feld öffnet, meldet es hier an, solange es sichtbar ist.
/// Die Programmhülle ruft <see cref="Uebernehmen"/> vor allem, was den Stand des Dokuments braucht: Speichern, Autosichern, Export, Rückgängig, Wiederholen, Dokumentwechsel, Schließen.</summary>
public static class OffeneEingaben
{
    sealed class Liste { public readonly List<(Control Feld, Action<bool> Tun)> Felder = []; public bool Laeuft; }
    static readonly ConditionalWeakTable<TopLevel, Liste> Fenster = [];

    /// <summary>Feld anmelden, solange es im Fenster hängt. <paramref name="uebernehmen"/> schreibt Getipptes ins Dokument; <c>true</c> = das Feld danach schließen, <c>false</c> = offen lassen, der Cursor bleibt.</summary>
    public static void Anmelden(Control feld, Action<bool> uebernehmen)
    {
        TopLevel? top = null;
        void An() { if (top is null && (top = TopLevel.GetTopLevel(feld)) is not null) Fenster.GetOrCreateValue(top).Felder.Add((feld, uebernehmen)); }
        feld.AttachedToVisualTree += (_, _) => An();
        feld.DetachedFromVisualTree += (_, _) => { if (top is not null && Fenster.TryGetValue(top, out var l)) l.Felder.RemoveAll(x => x.Feld == feld); top = null; };
        An();
    }

    /// <summary>Alles Getippte dieses Fensters übernehmen.</summary>
    public static void Uebernehmen(TopLevel fenster, bool schliessen)
    {
        if (!Fenster.TryGetValue(fenster, out var l) || l.Laeuft || l.Felder.Count == 0) return;
        l.Laeuft = true;
        try { foreach (var x in l.Felder.ToList()) if (l.Felder.Contains(x)) x.Tun(schliessen); } // ein Feld kann beim Übernehmen andere ablösen
        finally { l.Laeuft = false; }
    }

    /// <summary>Ist der Fokus nur kurz in einem Menü? Dann bleibt das Feld offen; der gewählte Befehl übernimmt selbst.</summary>
    public static bool FokusImMenue(Control feld) => TopLevel.GetTopLevel(feld)?.FocusManager?.GetFocusedElement() is ContextMenu or MenuItem or MenuFlyoutPresenter;
}

public partial class MainWindow
{
    /// <summary>Offene Eingaben dieses Fensters übernehmen – vor Speichern, Export, Rückgängig, Schließen … (<see cref="OffeneEingaben"/>).</summary>
    void EingabenUebernehmen(bool schliessen) => OffeneEingaben.Uebernehmen(this, schliessen);

    /// <summary>Wie oben für Autosichern und Schließen: Eine Angabe, die sich nicht übernehmen lässt, darf das Sichern der übrigen Dokumente nicht verhindern.</summary>
    void EingabenFuersSichern()
    {
        try { EingabenUebernehmen(false); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or InvalidDataException or FormatException or IOException) { if (Programs.ContainsKey(CurrentView)) _progMsg[CurrentView] = "Eine Eingabe ließ sich nicht übernehmen: " + Trendo.Core.FriendlyError.From(e).Sentence; }
    }

    /// <summary>Geändert, ohne die Seite neu zu zeichnen: Speicherstand anzeigen und bald von selbst speichern.</summary>
    void ProgramGeaendert(string key, ProgramDocument d)
    {
        if (!d.Dirty) return;
        if (CurrentView == key && ProgramActive(key) == d && ActivePageRoot is { } root) PaintSaveState(root, key, d);
        ProgramSaveSoon();
    }

    // Der erste Klick nach dem Schreiben: Das Drücken der Maus schließt das Feld. Würde dabei der gedrückte Knopf neu gebaut, ginge der Klick ins Leere – deshalb erst nach dem Loslassen neu bauen.
    bool _zeigerUnten; Action? _nachKlick;
    void InitEingaben()
    {
        AddHandler(PointerPressedEvent, (_, _) => _zeigerUnten = true, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, (_, _) =>
        {
            _zeigerUnten = false; if (_nachKlick is not { } a) return;
            _nachKlick = null; UiThread.Post(a);
        }, RoutingStrategies.Tunnel, true);
    }

    /// <summary>Sofort ausführen; ist gerade eine Maustaste gedrückt, erst nach dem Klick (nur der letzte Auftrag zählt).</summary>
    void NachKlick(Action a) { if (_zeigerUnten) _nachKlick = a; else a(); }

    static readonly ConditionalWeakTable<TextBox, Action<string>> BueroAnzeigen = [];
    /// <summary>Anzeige eines <see cref="BueroBox"/>-Felds nachziehen, wenn derselbe Wert woanders geändert wurde – zählt nicht als Eingabe.</summary>
    static void BueroSetzen(TextBox t, string wert) { if (!t.IsFocused && BueroAnzeigen.TryGetValue(t, out var f)) f(wert); }
}
