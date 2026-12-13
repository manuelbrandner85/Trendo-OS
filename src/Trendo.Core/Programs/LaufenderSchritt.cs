using System.Text.Json.Nodes;

namespace Trendo.Core.Programs;

/// <summary>T-0829c: Eingaben laufend ins Dokument schreiben (jeder Tastendruck, jede Mausbewegung) und trotzdem nur EINEN Rückgängig-Schritt anlegen.
/// Nichts bleibt in einem offenen Feld hängen: Speichern, Autosichern, Export, Schließen und Dokumentwechsel finden immer den letzten Stand im Dokument.
/// Kam inzwischen ein anderer Schritt, ein Rückgängig oder Wiederholen dazwischen, beginnt ein neuer Schritt.</summary>
public sealed class LaufenderSchritt(ProgramDocument d, string label)
{
    long _schritt;

    public bool Schreibe(Action<JsonObject> aendern)
    {
        if (d.ReadOnly) return false;
        if (_schritt != 0 && d.TopStep == _schritt && !d.CanRedo) { d.Track(aendern); return true; }
        var vorher = d.TopStep; d.Edit(label, aendern); if (d.TopStep == vorher) return false; // nichts geändert
        _schritt = d.TopStep; return true;
    }

    /// <summary>Geste oder Eingabe beendet: die nächste Änderung ist ein eigener Schritt.</summary>
    public void Beende() => _schritt = 0;
}
