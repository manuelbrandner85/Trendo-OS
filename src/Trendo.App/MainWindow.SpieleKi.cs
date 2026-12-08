using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Brett;
using Trendo.Core.Spiele.Klang;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.App;

/// <summary>T-0824m: Was Claude in den sechs Spiele- und 3D-Studios ändern darf. Claude baut dort wie in „Spiele bauen“: anlegen, ändern, löschen, jeder Schritt ist rückgängig zu machen.
/// Nur die Person bestimmt Herkunft, Lizenz und Mixamo-Angaben, liest Dateien ein und schreibt die eigene Notiz. Lokale KIs bleiben bei ihrer einen Fachaktion mit Vorschau und Ja.</summary>
public partial class MainWindow
{
    /// <summary>Lokale KIs laufen immer in der Vorschau (<see cref="AssistQuiet"/>) und behalten ihre enge Prüfung. Für Claude gilt <paramref name="claude"/>.</summary>
    static Func<JsonObject, JsonObject, string?> KiOderClaude(Func<JsonObject, JsonObject, string?> lokal, Func<JsonObject, JsonObject, string?> claude) => (a, b) =>
    {
        if (AssistQuiet > 0) return lokal(a, b);
        try { return claude(a, b); } catch (Exception e) when (e is InvalidDataException or ArgumentException or InvalidOperationException or BizDatenException or System.Text.Json.JsonException) { return e.Message; } // das Ergebnis wäre kein gültiges Dokument
    };
    const string KiHerkunft = "Herkunft, Lizenz und eingelesene Dateien bestimmt nur die Person. Claude ändert das nicht.", KiNotiz = "Die Notiz schreibt nur die Person. Claude ändert sie nicht.";

    /// <summary>Eine Haltung, die etwas zeigt. Damit fällt auf, wenn eine eingelesene Bewegung ohne ihre Herkunft abgeschrieben wird.</summary>
    static string? FgHaltungKey(FpBild k) => k.Q.Count < 3 ? null : string.Join(";", k.Q.OrderBy(q => q.Key, StringComparer.Ordinal).Select(q => q.Key + "=" + string.Join(",", q.Value))) + "|" + string.Join(",", k.Becken);
    public static string? FgClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = FigurPlan.Lesen(vorher); var b = FigurPlan.Lesen(nachher); if ((a.Figur, a.FigurName, a.FigurQuelle, a.Herkunft) != (b.Figur, b.FigurName, b.FigurQuelle, b.Herkunft)) return KiHerkunft;
        var fremd = a.Bewegungen.Where(x => x.Datei.Length > 0 || x.Herkunft.Length > 0).SelectMany(x => x.Bilder).Select(FgHaltungKey).OfType<string>().ToHashSet();
        foreach (var m in b.Bewegungen)
        {
            var alt = a.Bewegungen.FirstOrDefault(x => x.Id == m.Id); if (alt is not null && (alt.Datei, alt.Herkunft) != (m.Datei, m.Herkunft)) return KiHerkunft;
            if (alt is null && m.Datei.Length > 0 && a.Bewegungen.Where(x => x.Datei == m.Datei).ToList() is var q && (q.Count == 0 || m.Herkunft is not ("mixamo" or "offen") && q.Any(x => x.Herkunft != m.Herkunft))) return KiHerkunft; // Kopie oder Umwandlung: gleiche Angabe oder strenger
            if (alt is null && m.Datei.Length == 0 && m.Herkunft is not ("" or "mixamo" or "offen")) return KiHerkunft;
            if (m.Datei.Length == 0 && m.Herkunft.Length == 0 && m.Bilder.Select(FgHaltungKey).Any(k => k is not null && fremd.Contains(k) && alt?.Bilder.Any(x => FgHaltungKey(x) == k) != true)) return KiHerkunft;
        }
        return null;
    }

    public static string? MtClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = MaterialKern.Lesen(vorher); var b = MaterialKern.Lesen(nachher);
        return (a.Herkunft, a.Modell) == (b.Herkunft, b.Modell) && a.Bilder.Count == b.Bilder.Count && a.Bilder.All(x => b.Bilder.GetValueOrDefault(x.Key) == x.Value) ? null : KiHerkunft;
    }

    public static string? PgClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = PixelSpiel.Aus(vorher); var b = PixelSpiel.Aus(nachher); if (b.Problem() is { } p) return p; if ((a.V, a.Kennung) != (b.V, b.Kennung)) return "Die Kennung des Spiels bleibt, wie sie ist.";
        if (b.Ton.Klaenge.Any(k => a.Ton.Klaenge.FirstOrDefault(x => x.Id == k.Id) is not { } alt || alt.Lizenz != k.Lizenz || !alt.Daten.SequenceEqual(k.Daten))) return KiHerkunft;
        static string Punkte(PixelBild x) => $"{x.W}x{x.H}|" + string.Join("|", x.Bilder.Select(f => string.Join("/", f))); var fremd = a.Bilder.Where(x => x.Herkunft != "").ToLookup(Punkte, x => x.Herkunft);
        foreach (var x in b.Bilder)
        {
            var alt = a.Bilder.FirstOrDefault(y => y.Id == x.Id); if (alt is not null && alt.Herkunft != x.Herkunft) return KiHerkunft; if (alt is not null && Punkte(alt) == Punkte(x)) continue;
            var h = fremd[Punkte(x)].ToList(); if (h.Count > 0 ? !h.Contains(x.Herkunft) : alt is null && x.Herkunft != "") return KiHerkunft; // Kopien behalten ihre Herkunft, neue Bilder haben keine
        }
        return b.Arten.Any(x => a.ArtOf(x.Id) is { } alt ? alt.Fremd && !x.Fremd && alt.Name == x.Name : false) ? KiHerkunft : null;
    }

    public static string? BgClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Brettspiel.Lesen(vorher); var b = Brettspiel.Lesen(nachher); if (a.Notiz != b.Notiz) return KiNotiz;
        return b.Symbole.Any(y => a.Symbole.All(x => x.Id != y.Id || x.Pfad != y.Pfad)) || b.Serien.Any(s => a.Serien.Any(x => x.Id == s.Id && x.Fremd != s.Fremd)) ? KiHerkunft : null;
    }

    public static string? SkClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = SpielKlang.Lesen(vorher); var b = SpielKlang.Lesen(nachher); if (a.Notiz != b.Notiz) return KiNotiz;
        static (bool, string, string, string, string, string, string) Her(KlangDef k) => (k.Art == "datei", k.Datei, k.Sha, k.Lizenz, k.Urheber, k.Quelle, k.Abruf); var leer = (false, "", "", "", "", "", "");
        return b.Klaenge.Any(k => a.Klaenge.FirstOrDefault(x => x.Id == k.Id) is { } alt ? Her(alt) != Her(k) : Her(k) != leer && a.Klaenge.All(x => Her(x) != Her(k))) ? KiHerkunft : null;
    }

    /// <summary>Mods: Das Spiel darf Claude nur aus einem gerade offenen Dokument übernehmen, Inhalte mit Quelle oder Lizenz behalten beides.</summary>
    string? MoClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = ModWerk.Aus(vorher); var b = ModWerk.Aus(nachher); if (b.Problem() is { } p) return p; if (a.V != b.V) return KiHerkunft;
        static string J(object o) => BizJson.To(o).ToJsonString();
        if (J(a.Spiel) != J(b.Spiel) && !MoOffeneSpiele().Any(s => J(s) == J(b.Spiel))) return "Claude nimmt nur Spiele, die gerade in „Pixel-Spiele“ oder „Spiele bauen“ offen sind. Gespeicherte Spiele wählt die Person.";
        var fremd = a.Mods.SelectMany(m => m.Eintraege.Where(e => m.Fremd || e.Quelle != "" || e.Lizenz != "").Select(e => (Mod: m.Id, e.Quelle, e.Lizenz, m.Fremd, Inhalt: e.Inhalt.ToJsonString()))).ToLookup(x => x.Inhalt);
        foreach (var m in b.Mods)
        {
            var alt = a.ModOf(m.Id); var neu = new Mod(); if ((m.Autor, m.Lizenz, m.Fremd) != (alt is null ? (neu.Autor, neu.Lizenz, false) : (alt.Autor, alt.Lizenz, alt.Fremd))) return KiHerkunft;
            if (alt is not null && MoAusKopie(a, alt) is { } k && k == J(m.Eintraege)) continue; // genau das, was Trendo aus der Arbeitskopie übernimmt
            foreach (var e in m.Eintraege)
            {
                var w = alt?.Eintraege.FirstOrDefault(x => x.Schluessel == e.Schluessel); if (w is not null && (w.Quelle, w.Lizenz) != (e.Quelle, e.Lizenz)) return KiHerkunft; var t = e.Inhalt.ToJsonString(); if (w is not null && w.Inhalt.ToJsonString() == t) continue;
                if (w is null && (e.Lizenz != "" || e.Quelle is not ("" or "Bilddatei aus „Spiele bauen“"))) return KiHerkunft;
                if (fremd[t].Any(x => x.Mod != m.Id && (x.Fremd || (x.Quelle, x.Lizenz) != (e.Quelle, e.Lizenz)))) return KiHerkunft;
            }
        }
        return null;
    }
    List<ModSpiel> MoOffeneSpiele()
    {
        var l = new List<ModSpiel>(); foreach (var (key, studio) in new[] { (PixelKey, PixelStudio), (GK, "CORE-06") }) foreach (var q in ProgramDocs(key)) try { l.Add(MoLade(studio, q)); } catch (Exception e) when (e is ArgumentException or InvalidDataException or IOException or InvalidOperationException or BizDatenException) { /* Spiel ohne Mod-Möglichkeit */ }
        return l;
    }
    string? MoAusKopie(ModWerk w, Mod m)
    {
        if (m.Arbeit == "" || w.Spiel.Art != "pixel" || ProgramDocs(PixelKey).FirstOrDefault(x => x.Data["kennung"]?.ToString() == m.Arbeit) is not { } q) return null;
        try { var x = ModWerk.Aus(w.Json()); var z = x.ModOf(m.Id)!; x.Uebernehmen(z, q.Data); return BizJson.To(z.Eintraege).ToJsonString(); } catch (Exception e) when (e is ArgumentException or InvalidDataException or InvalidOperationException or BizDatenException) { return null; }
    }
}
