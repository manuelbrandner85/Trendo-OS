using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Trendo.Api;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0821i (Sicherheitsprüfung von T-0821a, mittlere Befunde 1 und 2):
/// <list type="number">
/// <item><see cref="ProgramCmd.NurPerson"/> (bei T-0821a noch <c>NoKi</c>) und <see cref="ProgramSpec.KiNurSicht"/> galten bisher nur für die Werkzeuge „befehl“, „exportieren“ und „speichern“.
/// Klickt die Brücke denselben Befehl als Knopf, Menüeintrag, Menü-Spiegel (Windows-Stil), Überlauf-Kopie ohne Namen oder als Hauptschritt
/// <c>prog-next</c> (T-0822), führt <see cref="ClaudeNurPerson"/> das Element auf seinen Befehl zurück und lehnt ab – auch im Plan-Weg.</item>
/// <item>Seiteninhalt (Elemente, Texte, Meldung, Status) geben <see cref="BridgeDone"/> und <see cref="BridgePage"/> nur weiter, wenn die offene Seite
/// und das Programm, dessen Meldung zurückgeht, weder gesperrt noch ohne Zustimmung privat sind (<see cref="BridgeZurueckhalten"/>).</item>
/// </list></summary>
public partial class MainWindow
{
    /// <summary>T-0822: Der Hauptschritt <c>prog-next</c> löst einen Befehl oder Export aus – hier steht, welchen (Kennung wie im Menü).</summary>
    static readonly ConditionalWeakTable<Control, string> HauptschrittZiel = new();

    internal static void HauptschrittMerken(Control next, string kennung) => HauptschrittZiel.AddOrUpdate(next, kennung);

    /// <summary>Kennung des Befehls hinter einem Element: Knopf <c>prog-cmd-…</c>, Menüeintrag <c>menu-prog-cmd-…</c>, Überlauf-Kopie ohne Namen
    /// (<see cref="MenuTag"/>), Menü-Spiegel des Windows-Stils (<see cref="OsSpiegel"/>) und der Hauptschritt <c>prog-next</c>.</summary>
    static string? BefehlsKennung(Control? c, string? name)
    {
        var id = c switch
        {
            null => name,
            _ when HauptschrittZiel.TryGetValue(c, out var z) => z,
            MenuItem { Tag: OsSpiegel sp } => sp.Knopf.Name,
            MenuItem { Tag: MenuTag mt } => mt.Cmd.Id,
            { Name: { } n } when SeitenKnopfBefehl(n) is { } sk => "prog-cmd-" + sk, // T-0821i Nachtrag (Befund 4): Knopf in der Seite
            _ => c.Name ?? name,
        };
        if (id is null) return null;
        return id.StartsWith("menu-", StringComparison.Ordinal) ? id[5..] : id;
    }

    /// <summary>T-0821i Nachtrag (Befund 4): Knöpfe und Menüeinträge in der Seite, die dieselbe Aktion wie ein Befehl mit <see cref="ProgramCmd.NurPerson"/> starten.
    /// Die Brücke lehnt sie damit schon vor der Zustimmungskarte ab; durchgesetzt wird die Regel zusätzlich in den Aktionen selbst (<see cref="NurPersonSperre"/>).</summary>
    static readonly Dictionary<string, string> SeitenKnoepfe = new(StringComparer.Ordinal)
    {
        ["dc-ordner-knopf"] = "dc-ordner", ["dc-abbrechen-knopf"] = "dc-abbrechen", ["dc-kat-pruefen"] = "dc-kategorien", ["dc-plan-ausfuehren"] = "dc-ausfuehren",
        ["as-plan-ausfuehren"] = "as-ausfuehren",
        ["bt-hilfe-neu"] = "bt-lesen", ["bt-d-koppeln"] = "bt-koppeln", ["bt-m-koppeln"] = "bt-koppeln", ["bt-d-entkoppeln"] = "bt-entkoppeln", ["bt-m-entkoppeln"] = "bt-entkoppeln",
        ["bt-d-hilfe"] = "bt-v-hilfe", ["bt-m-hilfe"] = "bt-v-hilfe", ["bt-p-windows"] = "bt-windows",
        ["ds-hilfe-neu"] = "ds-lesen", ["ds-d-standard"] = "ds-standard", ["ds-m-standard"] = "ds-standard", ["ds-d-testseite"] = "ds-testseite", ["ds-m-testseite"] = "ds-testseite",
        ["ds-s-scan"] = "ds-scan", ["ds-s-bild"] = "ds-bild", ["ds-p-windows"] = "ds-windows", ["ds-m-windows"] = "ds-windows",
        ["fz-d-verbinden"] = "fz-verbinden", ["fz-m-verbinden"] = "fz-verbinden", ["fz-d-testen"] = "fz-testen", ["fz-m-testen"] = "fz-testen",
        ["fz-m-kopie"] = "fz-kopie", ["fz-m-del"] = "fz-del", ["fz-pc-neu"] = "fz-v-pc",
        ["hs-v-lesen"] = "hs-lesen", ["hs-g-ein"] = "hs-lesen", ["hs-g-aus"] = "hs-lesen", // T-0823a: Geräte lesen und schalten
        ["mc-b-suchen"] = "mc-suchen", ["mc-b-einrichten"] = "mc-einrichten", // T-0823b
        ["mt-b-foto"] = "mt-foto", ["mt-b-karten"] = "mt-karten", ["fg-b-figur"] = "fg-figur", ["fg-b-motion"] = "fg-motion", ["rg-b-plan"] = "rg-plan", ["rg-b-datei"] = "rg-datei", // T-0824b
        ["cite-doi-get"] = "cite-doi", ["cite-doi-fill"] = "cite-doi", ["cite-open"] = "cite-read", ["cite-empty-file"] = "cite-import", ["cite-new-file"] = "cite-import", ["cite-claude-now"] = "cite-claude", // T-0829f
    };

    /// <summary>T-0829e2: Zugriff auf eine Datei im Netz erlauben (Verträge, PDF-Werkstatt) und einen offenen Briefentwurf ersetzen – entscheidet nur die Person.</summary>
    static bool FreigabeKnopf(string id) => id is "con-letter-ja" or "cv-letter-ja" || id.StartsWith("pw-file-frei-", StringComparison.Ordinal) || id.StartsWith("con-doc-", StringComparison.Ordinal) && id.EndsWith("-frei", StringComparison.Ordinal);

    static string? SeitenKnopfBefehl(string name) =>
        SeitenKnoepfe.TryGetValue(name, out var b) ? b : name.StartsWith("sb-stand-pruefen-", StringComparison.Ordinal) ? "sb-pruefen" : null;

    /// <summary>T-0821i Nachtrag (Befund 4): Grund der ersten Ablehnung durch <see cref="NurPersonSperre"/> im laufenden Claude-Schritt – <see cref="KiStepGuarded"/>
    /// meldet ihn als „zurückgenommen“, auch wenn die Aktion selbst keinen Fehler wirft.</summary>
    string? _nurPersonGestoppt;

    /// <summary>T-0821i Nachtrag (Befund 4): Steht am Anfang jeder Aktion hinter einem Befehl mit <see cref="ProgramCmd.NurPerson"/> in den acht System-Studios.
    /// Läuft gerade ein Claude-Schritt (<see cref="KiActing"/>), egal über welchen Weg (Befehl, Knopf, Menü, erster Schritt, Seitenknopf, Plan): Satz, Protokoll
    /// „claude.nur-person“, nichts passiert – Rückgabe true. Für die Person (kein Claude-Schritt) immer false.</summary>
    internal bool NurPersonSperre(string page, string was)
    {
        if (!KiActing) return false;
        var grund = $"„{was}“ startet nur die Person selbst – Claude führt das nicht aus. Es wurde nichts geändert.";
        _nurPersonGestoppt ??= grund;
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.nur-person", $"{page} {was}");
        _progMsg[page] = grund;
        return true;
    }

    /// <summary>T-0821i: Darf Claude dieses Element eines Programms auslösen? null = ja, sonst der Grund in Alltagswörtern.
    /// Nein bei Befehlen mit <see cref="ProgramCmd.NurPerson"/> (z. B. Systemdaten einlesen, Plan ausführen) und – bei Programmen mit
    /// <see cref="ProgramSpec.KiNurSicht"/> – bei Speichern, Speichern unter und jedem Export, weil diese die ungeschwärzten Daten schreiben.</summary>
    internal string? ClaudeNurPerson(string? page, Control? c, string? name = null)
    {
        if (page is null || !Programs.TryGetValue(page, out var spec)) return null;
        if (BefehlsKennung(c, name) is not { Length: > 0 } id) return null;
        if (FreigabeKnopf(id)) return "Diesen Knopf drückt nur die Person selbst – Claude führt das nicht aus. Es wurde nichts geändert."; // T-0829e2 (B4)
        if (id.StartsWith("prog-cmd-", StringComparison.Ordinal))
        {
            var cmdName = id["prog-cmd-".Length..];
            if (spec.Ribbon.SelectMany(g => g.Cmds).FirstOrDefault(x => x.Name == cmdName) is { NurPerson: true } cmd)
                return $"„{cmd.Label}“ startet nur die Person selbst – Claude führt diesen Befehl nicht aus.";
        }
        if (spec is { KiNurSicht: true, KiDarfSichern: false } && (id.StartsWith("prog-export", StringComparison.Ordinal) || id.StartsWith("prog-save", StringComparison.Ordinal)))
            return "Speichern und Exportieren schreiben hier die ungeschwärzten Daten – das macht nur die Person selbst. Claude nutzt dafür „exportieren“ oder „speichern“ (nur die Sicht).";
        return null;
    }

    /// <summary>T-0821i: Seite, deren Inhalt Claude ohne Zustimmung nicht sehen darf – die offene Seite oder das Programm, dessen Meldung und Status zurückgehen.
    /// null = alles frei.</summary>
    string? BridgeZurueckhalten(BridgeRun run)
    {
        foreach (var p in new[] { CurrentView, BridgeKey(run) })
        {
            if (p is not { Length: > 0 }) continue;
            if (ClaudeBlockedPages.Contains(p)) return p;
            if (ClaudeSensitivePages.Contains(p) && !run.Allowed.Contains(p)) return p;
        }
        return null;
    }

    McpResult BridgeZurueckgehalten(string page)
    {
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.bruecke.zurueckgehalten", page);
        return new McpResult(new JsonObject
        {
            ["ok"] = true,
            ["seite"] = page,
            ["hinweis"] = $"Die Seite „{page}“ hat private Inhalte. Ohne Zustimmung der Person gibt Trendo ihren Inhalt nicht weiter. Öffne sie mit „programm_oeffnen“ – dann fragt Trendo nach.",
        }.ToJsonString());
    }
}
