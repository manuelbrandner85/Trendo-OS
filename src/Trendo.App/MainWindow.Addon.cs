using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Bibliothek;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Addon;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a (Etappe 0.9.142 „Entwickeln“): Studio „Plugins &amp; Add-ons bauen“ (STUDIO-ADDON-01) für Blender, Godot, VS Code und Obsidian. Kern: <see cref="Addonbuch"/>, <see cref="AddonCode"/>, <see cref="AddonProbe"/>.
/// Ausprobiert wird in einem eigenen Fenster mit leerem Profil. Enthält das Add-on eigenen Code, startet es nur die Person: Solcher Code darf im Zielprogramm alles, was die Person darf.</summary>
public partial class MainWindow
{
    public const string AddonKey = "addon-programm";
    public const string AddonStudio = "STUDIO-ADDON-01";

    private void InitAddon() => RegisterProgram(FachTabs, AdSpec(), "add-on", "addon", "plugin", "plugins bauen", "blender-add-on", "godot-plugin", "vs code erweiterung", "vsix", "obsidian-plugin");

    // ---------------- Zustand ----------------

    readonly Dictionary<string, (string Fuer, AdProbe P)> _adProbe = [];
    /// <summary>Tests setzen hier einen Ersatz ein, damit kein fremdes Programm startet.</summary>
    internal Func<AdBuch, CancellationToken, Task<AdProbe>>? AdProbeErsatz;
    static string AdStempel(AdBuch b) => EwVertrauen.Stand("ad", Addonbuch.Json(b));
    public static AdBuch AdBuchVon(ProgramDocument d) => Addonbuch.Lesen(d.Data);
    static void AdTun(ProgramDocument d, string label, Action<AdBuch> f) { var b = AdBuchVon(d); f(b); if (Addonbuch.Struktur(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, Addonbuch.Json(b)); }
    public void AdZeige(ProgramDocument d, string a) => AdTun(d, "Ansicht", b => b.Ansicht = a);
    AdProbe? AdErgebnis(ProgramDocument d, AdBuch b) { lock (_adProbe) return _adProbe.TryGetValue(d.Id, out var p) && p.Fuer == AdStempel(b) ? p.P : null; }
    string? _adGodot; string? AdGodot => _adGodot ??= EngineTargets.FindGodot([Path.Combine(_deps.ToolsRoot, "godot"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Godot"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Godot"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Godot")], o => Directory.Exists(o) ? Directory.GetFiles(o, "Godot*.exe") : []).Select(g => g.Exe).FirstOrDefault();
    string? AdFehlt(AdBuch b) => AdProbeErsatz is not null ? null : AddonProbe.Fehlt(b, ModelConverter.FindBlender(), AdGodot);

    // ---------------- Bearbeiten ----------------

    void AdZiel(ProgramDocument d, string ziel) { List<string> weg = []; AdTun(d, "Programm gewechselt", b => weg = Addonbuch.Wechsel(b, ziel)); _progMsg[AddonKey] = weg.Count == 0 ? $"Das Add-on ist jetzt für {Addonbuch.Ziel(AdBuchVon(d)).Name}." : $"Diese Befehle gibt es dort nicht: {string.Join(", ", weg)}. „Rückgängig“ holt sie zurück."; }
    void AdNeuerBefehl(ProgramDocument d, string baustein = "") => AdTun(d, "Befehl dazu", b => { Addonbuch.Dazu(b, baustein.Length > 0 ? baustein : Addonbuch.Ziel(b).Bausteine.FirstOrDefault(x => b.Befehle.All(y => y.Baustein != x.Id))?.Id ?? Addonbuch.Ziel(b).Bausteine[0].Id); b.Ansicht = "befehle"; });
    static AdBefehl AdB(AdBuch b) => b.Befehle.FirstOrDefault(x => x.Id == b.AktivBefehl) ?? throw new InvalidOperationException("Wähl zuerst einen Befehl in der Liste.");
    static AdEinstellung AdE(AdBuch b) => b.Einstellungen.FirstOrDefault(x => x.Id == b.AktivTeil) ?? throw new InvalidOperationException("Wähl zuerst eine Einstellung in der Liste.");
    void AdBefehlWeg(ProgramDocument d) => AdTun(d, "Befehl entfernt", b => { b.Befehle.Remove(AdB(b)); b.AktivBefehl = b.Befehle.FirstOrDefault()?.Id ?? ""; });
    void AdNeueEinstellung(ProgramDocument d) => AdTun(d, "Einstellung dazu", b => { if (b.Einstellungen.Count >= 40) throw new InvalidOperationException("Mehr als 40 Einstellungen passen nicht in ein Add-on."); var n = "Einstellung " + SkT(b.Einstellungen.Count + 1); var e = new AdEinstellung { Id = Addonbuch.NeueId(n, b.Einstellungen.Select(x => x.Id), "wert"), Name = n }; b.Einstellungen.Add(e); (b.AktivTeil, b.Ansicht) = (e.Id, "einstellungen"); });
    void AdEinstellungWeg(ProgramDocument d) => AdTun(d, "Einstellung entfernt", b => { b.Einstellungen.Remove(AdE(b)); b.AktivTeil = b.Einstellungen.FirstOrDefault()?.Id ?? ""; });
    static void AdSpringe(ProgramDocument d, AdBefund f) => AdTun(d, "Befund gezeigt", b => { b.Ansicht = f.Ansicht; if (f.Ansicht == "befehle" && f.Teil.Length > 0) b.AktivBefehl = f.Teil; if (f.Ansicht == "einstellungen" && f.Teil.Length > 0) b.AktivTeil = f.Teil; });

    // ---------------- Ausprobieren ----------------

    public Task AdProbieren(ProgramDocument d)
    {
        EwPruefeVertrauen(d); var b = AdBuchVon(d); if (Addonbuch.EigenerCode(b) && NurPersonSperre(AddonKey, "Add-on mit eigenem Code ausprobieren")) return Task.CompletedTask; if (Addonbuch.Pruefen(b).FirstOrDefault(x => x.Fehler) is { } f) { AdSpringe(d, f); throw new InvalidOperationException(f.Text); } if (AdFehlt(b) is { } w) { AdZeige(d, "pruefung"); throw new InvalidOperationException(w); }
        AdZeige(d, "pruefung"); var z = Addonbuch.Ziel(b).Name; var o = DdZwischen(); var godot = AdProbeErsatz is null && b.Ziel == "godot" ? AdGodot : null; return DdArbeit(d, AddonKey, b.Ziel == "obsidian" ? "Trendo probiert jeden Befehl aus …" : $"{z} öffnet sich mit leerem Profil und probiert jeden Befehl aus …", async ct =>
        {
            try { var p = AdProbeErsatz is { } e ? await e(b, ct) : await Task.Run(() => AddonProbe.Starten(b, o, ModelConverter.FindBlender(), godot, ct), ct); lock (_adProbe) _adProbe[d.Id] = (AdStempel(b), p with { Fehler = EwOhnePfad(p.Fehler, o), Befehle = [.. p.Befehle.Select(x => x with { Text = EwOhnePfad(x.Text, o) })] }); var n = p.Befehle.Count(x => !x.Ok); return p.Ok ? $"Ausprobiert in {p.Wo}: Alle {p.Befehle.Count} Befehle laufen." : p.Fehler.Length > 0 ? "Die Probe ist gescheitert. Den Grund siehst du unter „Prüfen“." : n == 1 ? "Ein Befehl meldet einen Fehler." : $"{n} Befehle melden einen Fehler."; }
            finally { DdWeg(o); }
        }, offen: true);
    }

    // ---------------- KI ----------------

    /// <summary>„Auf den Boden=boden|treppe“: Name und Baustein. Unbekannte Bausteine lehnt Trendo ab, eigenen Code legt die lokale KI nie an.</summary>
    public static List<(string Name, string Baustein)> AdKiListe(AdBuch b, string t)
    {
        var l = new List<(string, string)>(); foreach (var z in t.Split(['|', '\n', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Take(12)) { var i = z.LastIndexOf('='); var bs = (i < 0 ? z : z[(i + 1)..]).Trim(); var v = Addonbuch.Ziel(b).Bausteine.FirstOrDefault(x => x.Id.Equals(bs, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(bs, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"„{(bs.Length > 40 ? bs[..40] : bs)}“ gibt es für {Addonbuch.Ziel(b).Name} nicht. Nichts übernommen."); var n = i < 0 ? "" : new string([.. z[..i].Where(c => !char.IsControl(c))]).Trim(); l.Add((n.Length > 60 ? n[..60] : n, v.Id)); }
        return l.Count > 0 ? l : throw new InvalidOperationException("Die KI hat keine Befehle geliefert. Nichts übernommen.");
    }
    ProgramKiAction AdKiBefehle => new(new AssistAction("befehle.anlegen", "Befehle anlegen", ["befehl", "befehle", "leg", "baustein", "knopf"], [new AssistParam("befehle", "Befehle als Name=baustein, getrennt durch |", Max: 1500)]),
        (d, a) => { var l = AdKiListe(AdBuchVon(d), a.GetValueOrDefault("befehle") ?? ""); AdTun(d, "Befehle von der KI", b => { foreach (var (n, bs) in l) Addonbuch.Dazu(b, bs, n); b.Ansicht = "befehle"; }); _progMsg[AddonKey] = $"KI: {(l.Count == 1 ? "1 Befehl" : l.Count + " Befehle")} angelegt. Probier das Add-on aus."; }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Befehle dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus." };
    /// <summary>Lokale KIs: Es dürfen nur Befehle aus Bausteinen dazukommen.</summary>
    public static string? AdKiCheck(JsonObject vorher, JsonObject nachher) { var a = Addonbuch.Lesen(vorher); var b = Addonbuch.Lesen(nachher); var gut = b.Befehle.Count >= a.Befehle.Count && b.Befehle.Skip(a.Befehle.Count).All(x => x.Baustein != Addonbuch.Code && x.Code.Length == 0); if (gut) b.Befehle = [.. b.Befehle.Take(a.Befehle.Count)]; (b.Ansicht, b.AktivBefehl, b.AktivTeil, b.AktivDatei) = (a.Ansicht, a.AktivBefehl, a.AktivTeil, a.AktivDatei); return gut && Addonbuch.Json(a).ToJsonString() == Addonbuch.Json(b).ToJsonString() ? null : "Die KI darf hier nur Befehle aus Bausteinen dazulegen."; }

    // ---------------- Programm ----------------

    ProgramSpec AdSpec() => new(AddonKey, AddonStudio, "Plugins & Add-ons bauen")
    {
        Sentence = "Add-ons für Blender, Godot, VS Code und Obsidian zusammenstellen, echt ausprobieren und als fertiges Paket speichern.", Folder = "Add-ons", ScrollWorkspace = true,
        GroupLevels = new() { ["Add-on"] = 0, ["Prüfen"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["ad-befehl", "ad-einstellung", "ad-probieren"],
        Templates = [new("leer", "Neues Add-on", "Leer, für das Programm deiner Wahl", () => Addonbuch.Json(Addonbuch.Vorlage(""))), new("blender", "Blender: Szenen-Helfer", "Auf den Boden stellen, Treppe, Reihe, Nummern", () => Addonbuch.Json(Addonbuch.Vorlage("blender"))), new("godot", "Godot: Raster-Helfer", "Ausrichten, anordnen, nummerieren, zählen", () => Addonbuch.Json(Addonbuch.Vorlage("godot"))), new("vscode", "VS Code: Text-Helfer", "Kopfzeile, sortieren, Schreibweise, zählen", () => Addonbuch.Json(Addonbuch.Vorlage("vscode"))), new("obsidian", "Obsidian: Notiz-Helfer", "Aufgaben, Datum, sortieren, zählen", () => Addonbuch.Json(Addonbuch.Vorlage("obsidian")))],
        Ribbon =
        [
            ("Add-on", [new ProgramCmd("ad-befehl", "Befehl dazu", d => AdNeuerBefehl(d), Tip: "Legt den nächsten passenden Baustein an") { NoKi = true }, new ProgramCmd("ad-code", "Eigener Code dazu", d => AdNeuerBefehl(d, Addonbuch.Code), Level: 1, Tip: "Für alles, was kein Baustein kann") { NoKi = true }, new ProgramCmd("ad-befehl-weg", "Befehl entfernen", d => AdBefehlWeg(d), Level: 1) { NoKi = true }, new ProgramCmd("ad-einstellung", "Einstellung dazu", d => AdNeueEinstellung(d), Tip: "Ein Wert, den Nutzer selbst ändern") { NoKi = true }, new ProgramCmd("ad-einstellung-weg", "Einstellung entfernen", d => AdEinstellungWeg(d), Level: 1) { NoKi = true }]),
            ("Prüfen", [new ProgramCmd("ad-probieren", "Echt ausprobieren", d => _ = AdProbieren(d), Tip: "Öffnet das Programm mit leerem Profil und führt jeden Befehl einmal aus") { NoKi = true }, EwVertrauenCmd(AddonKey, "ad")]),
            ("Ansehen", [.. Addonbuch.Ansichten.Select(a => new ProgramCmd("ad-v-" + a.Id, a.Name, d => AdZeige(d, a.Id)) { NoKi = true })]),
        ],
        MainStep = d => AdBuchVon(d).Befehle.Count == 0 ? "ad-befehl" : Addonbuch.Pruefen(AdBuchVon(d)).Any(x => x.Fehler) ? "ad-v-pruefung" : "ad-probieren",
        Exports = SkEigeneNamen([EwBauExport("paket", "Fertiges Paket (ZIP)", ".zip", AddonKey, (d, _, _) => Task.FromResult(AdPaket(d, false))), EwBauExport("vsix", "Paket für VS Code (VSIX)", ".vsix", AddonKey, (d, _, _) => Task.FromResult(AdPaket(d, true))), EwBauExport("quelle", "Quelltext (ZIP)", ".zip", AddonKey, (d, _, _) => Task.FromResult(EwDateien.Zip(AddonCode.Dateien(AdBuchVon(d)), AdBuchVon(d).Kennung))), EwBauExport("liesmich", "Anleitung (Markdown)", ".md", AddonKey, (d, _, _) => Task.FromResult(Encoding.UTF8.GetBytes(AddonCode.Dateien(AdBuchVon(d))["README.md"])))], (d, n) => n == "paket" ? "Paket " + AdBuchVon(d).Version : null),
        SimpleExports = 2, KiActions = [AdKiBefehle], KiCheck = KiOderClaude(AdKiCheck, (_, _) => null), KiLocked = ["v", "lizenz", "autor"], KiDarfSichern = true,
        KiHint = "In „Plugins & Add-ons bauen“ legst du mit „befehle.anlegen“ Befehle an. Dein Plan hat immer genau einen Schritt. Das Feld „ziel“ im Dokument nennt das Programm. Bausteine: " + string.Join("; ", Addonbuch.Ziele.Select(z => $"{z.Id}: {string.Join(", ", z.Bausteine.Select(x => x.Id))}")) + ". Beispiel für blender: befehle „Auf den Boden=boden|Treppe=treppe“. Der Wert von „befehle“ ist immer ein einziger Text in dieser Form, keine Liste. Nimm nie „dokument.setzen“.",
        FirstStep = new("Ersten Befehl anlegen", "Wähl unter „Add-on“ das Programm und leg dann fest, was dein Add-on kann.", d => ProgramRun(AddonKey, () => AdNeuerBefehl(d)), d => AdBuchVon(d).Befehle.Count == 0) { Befehl = "ad-befehl" }, FirstStepStreifen = true,
        Workspace = AdWorkspace, DataCheck = d => AdBuchVon(d),
        Status = d => { var b = AdBuchVon(d); return $"{Addonbuch.Ziel(b).Name} · {(b.Befehle.Count == 1 ? "1 Befehl" : b.Befehle.Count + " Befehle")}{(AdErgebnis(d, b) is { Ok: true } p ? " · läuft in " + p.Wo : "")}"; },
        Help = "Wähl das Programm, für das dein Add-on ist, und stell Befehle aus Bausteinen zusammen. Was kein Baustein kann, schreibst du als eigenen Code. Einstellungen ändern Nutzer später selbst; schreib {name} in ein Feld, um den Wert einer Einstellung zu nehmen. "
             + "Trendo prüft Name, Version und Angaben nach den Regeln des Programms. „Echt ausprobieren“ öffnet Blender, Godot oder VS Code in einem neuen Fenster mit leerem Profil, installiert das Paket dort und führt jeden Befehl einmal aus. Deine Einstellungen und offenen Fenster bleiben, wie sie sind. Für Obsidian läuft der Code gegen einen Nachbau der Schnittstelle. "
             + "Trendo veröffentlicht nichts. Erweiterungen für Trendo selbst baust du in „Trendo erweitern“, für Browser in „Browser-Erweiterungen“.",
    };
    static byte[] AdPaket(ProgramDocument d, bool vsix) { var b = AdBuchVon(d); return b.Ziel == "vscode" == vsix ? AddonCode.Paket(b) : throw new InvalidOperationException(vsix ? "VSIX gibt es nur für VS Code. Nimm „Fertiges Paket (ZIP)“." : "VS Code braucht „Paket für VS Code (VSIX)“."); }
}
