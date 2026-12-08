using System.Text;
using System.Text.Json.Nodes;
using Fensterlauf;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Desktop;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a (Etappe 0.9.142 „Entwickeln“): Studio „Desktop-Programme“ (STUDIO-DESKTOPAPP-01): Fenster zeichnen, Verhalten als Wenn/Dann, Vorschau, bauen, starten. Kern: <see cref="Desktopbuch"/>, <see cref="DesktopCode"/>, <see cref="DesktopBau"/>; Laufzeit Fensterlauf.cs.
/// Beim Bauen läuft nur der Compiler. Eigener C#-Code darf alles, was die Person darf. Claude startet darum nur Programme, die hier entstanden sind oder denen die Person vertraut; einem fremden Programm vertraut nur die Person.</summary>
public partial class MainWindow
{
    public const string DesktopappKey = "desktopapp-programm";
    public const string DesktopappStudio = "STUDIO-DESKTOPAPP-01";

    private void InitDesktopapp() => RegisterProgram(FachTabs, PaSpec(), "desktop-programme", "windows-programm bauen", "fenster-designer", "oberfläche zeichnen", "avalonia", "exe bauen", "programm mit fenster");

    // ---------------- Zustand ----------------

    readonly Dictionary<string, List<string>> _paWahl = []; readonly Dictionary<string, (string Fuer, PaBau B)> _paBau = []; readonly Dictionary<string, PaSchau> _paSchau = [];
    sealed class PaSchau { public required string Fuer; public required Programmlauf Lauf; public string Fenster = "", Meldung = "", Groesse = "entwurf"; }
    /// <summary>Tests setzen hier einen Ersatz ein, damit kein Fenster aufgeht.</summary>
    internal Func<string, string, CancellationToken, Task<EwProzess.Ergebnis>>? PaStartErsatz;
    static string PaStempel(PaBuch b) => EwVertrauen.Stand("pa", Desktopbuch.Json(b));
    public static PaBuch PaBuchVon(ProgramDocument d) => Desktopbuch.Lesen(d.Data);
    static void PaTun(ProgramDocument d, string label, Action<PaBuch> f) { var b = PaBuchVon(d); f(b); if (Desktopbuch.Struktur(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, Desktopbuch.Json(b)); }
    public void PaZeige(ProgramDocument d, string a) => PaTun(d, "Ansicht", b => b.Ansicht = a);
    /// <summary>Ab dem ersten Bau oder Export bleibt die Kennung, damit das Programm seine gemerkten Werte wiederfindet. Das gilt auch nach Rückgängig, deshalb steht es in den Begleitdaten.</summary>
    static bool PaKennungFest(ProgramDocument d) => d.Meta["kennungFest"].AsBool();
    static void PaKennungHalten(ProgramDocument d) { if (!PaKennungFest(d)) d.EditMeta(m => m["kennungFest"] = true); }
    readonly Dictionary<string, string> _paKennung = [];
    ProgramExport PaExport(ProgramExport e) => e with { WriteAsync = async (d, f) => { var r = await e.WriteAsync!(d, f); PaKennungHalten(d); return r; } };
    string? PaClaudeCheck(JsonObject a, JsonObject b) => ProgramActive(DesktopappKey) is { } d && PaKennungFest(d) && a["kennung"].AsText() != b["kennung"].AsText() ? "Das Programm ist schon gebaut oder exportiert. Die Kennung ändert jetzt nur die Person, sonst findet es seine gemerkten Werte nicht." : null;
    PaBau? PaErgebnis(ProgramDocument d, PaBuch b) => _paBau.TryGetValue(d.Id, out var p) && p.Fuer == PaStempel(b) ? p.B : null;
    /// <summary>Gewählte Elemente des gezeigten Fensters, das zuerst gewählte zuerst.</summary>
    List<string> PaWahl(ProgramDocument d, PaBuch b) { var da = Desktopbuch.F(b).Elemente.Select(e => e.Id).ToHashSet(); var l = _paWahl.TryGetValue(d.Id, out var w) ? w.Where(da.Contains).ToList() : []; if (b.AktivTeil.Length == 0 || !da.Contains(b.AktivTeil)) return []; return l.Contains(b.AktivTeil) ? l : [b.AktivTeil]; }
    void PaWaehle(ProgramDocument d, string id, bool dazu = false)
    {
        var l = PaWahl(d, PaBuchVon(d)); if (!dazu || id.Length == 0) l = id.Length == 0 ? [] : [id]; else if (!l.Remove(id)) l.Add(id); _paWahl[d.Id] = l; PaTun(d, "Auswahl", b => b.AktivTeil = l.Count > 0 ? l[^1] : "");
    }

    // ---------------- Bearbeiten ----------------

    static PaElement PaE(PaBuch b) => Desktopbuch.F(b).Elemente.FirstOrDefault(e => e.Id == b.AktivTeil) ?? throw new InvalidOperationException("Wähl zuerst ein Element im Fenster.");
    static PaMenue PaM(PaBuch b) => Desktopbuch.F(b).Menue.First(m => m.Id == b.AktivTeil);
    static PaRegel PaR(PaBuch b) => b.Regeln.FirstOrDefault(r => r.Id == b.AktivFall) ?? throw new InvalidOperationException("Wähl zuerst eine Regel in der Liste.");
    void PaNeu(ProgramDocument d, string art, int x = -1, int y = -1) { PaTun(d, Desktopbuch.Arten.First(a => a.Id == art).Name + " dazu", b => { Desktopbuch.Dazu(b, art, "", x, y); b.Ansicht = "entwurf"; }); _paWahl.Remove(d.Id); }
    void PaWeg(ProgramDocument d) { var b = PaBuchVon(d); var w = PaWahl(d, b); if (w.Count == 0 && Desktopbuch.F(b).Menue.Any(m => m.Id == b.AktivTeil)) w = [b.AktivTeil]; if (w.Count == 0) PaE(b); PaTun(d, "Entfernt", x => Desktopbuch.Weg(x, w)); _progMsg[DesktopappKey] = "Entfernt, zusammen mit den Regeln dazu. „Rückgängig“ holt alles zurück."; }
    void PaDoppelt(ProgramDocument d) => PaTun(d, "Verdoppelt", b => { var f = Desktopbuch.F(b); var a = PaE(b); if (f.Elemente.Count >= Desktopbuch.MaxElemente) throw new InvalidOperationException("Das Fenster ist voll."); var n = Desktopbuch.Lesen(Desktopbuch.Json(b)) is var k ? PaE(k) : a; n.Id = Desktopbuch.NeueId(b, a.Id, "element"); n.Taste = ""; n.X = Math.Min(n.X + 16, 1900); n.Y = Math.Min(n.Y + 16, 1180); f.Elemente.Insert(f.Elemente.IndexOf(a) + 1, n); b.AktivTeil = n.Id; });
    void PaFensterNeu(ProgramDocument d) => PaTun(d, "Fenster dazu", b => { if (b.Fenster.Count >= 12) throw new InvalidOperationException("Mehr als 12 Fenster passen nicht in ein Programm."); var t = "Fenster " + SkT(b.Fenster.Count + 1); var f = new PaFenster { Id = Desktopbuch.NeueId(b, t, "fenster"), Titel = t, B = 420, H = 280, MinB = 320, MinH = 200 }; b.Fenster.Add(f); (b.AktivSchritt, b.AktivTeil, b.Ansicht) = (f.Id, "", "entwurf"); });
    void PaMenueNeu(ProgramDocument d) => PaTun(d, "Menüpunkt dazu", b => { var f = Desktopbuch.F(b); if (f.Menue.Count >= 40) throw new InvalidOperationException("Mehr als 40 Menüpunkte passen nicht in ein Fenster."); var m = new PaMenue { Id = Desktopbuch.NeueId(b, "menue", "menue"), Gruppe = f.Menue.LastOrDefault()?.Gruppe ?? "Datei", Text = "Neuer Punkt" }; f.Menue.Add(m); (b.AktivTeil, b.Ansicht) = (m.Id, "entwurf"); });
    /// <summary>Neue Regel, am liebsten gleich für das gewählte Element oder einen Knopf, der noch nichts tut.</summary>
    void PaRegelNeu(ProgramDocument d) => PaTun(d, "Regel dazu", b =>
    {
        if (b.Regeln.Count >= 300) throw new InvalidOperationException("Mehr als 300 Regeln passen nicht in ein Programm."); var l = Desktopbuch.Ausloeser(b); var a = l.FirstOrDefault(x => x.Id == b.AktivTeil) is { Id: not null } g ? g : l.FirstOrDefault(x => x.Ereignisse[0] == "klick" && b.Regeln.All(r => r.Element != x.Id)) is { Id: not null } k ? k : l[0];
        var n = b.Regeln.Count + 1; while (b.Regeln.Any(r => r.Id == "regel" + SkT(n))) n++; var neu = new PaRegel { Id = "regel" + SkT(n), Element = a.Id, Ereignis = a.Ereignisse[0], Dann = [new() { Wert = "Hallo!" }] }; b.Regeln.Add(neu); (b.AktivFall, b.Ansicht) = (neu.Id, "regeln");
    });
    static void PaSpringe(ProgramDocument d, PaBefund f) => PaTun(d, "Befund gezeigt", b => { b.Ansicht = f.Ansicht; if (f.Fenster.Length > 0) (b.AktivSchritt, b.AktivTeil) = (f.Fenster, f.Teil); else if (f.Ansicht == "regeln") b.AktivFall = f.Teil; });
    void PaCodeNeu(ProgramDocument d) => PaTun(d, "Eigener Code", b => { if (!Desktopbuch.EigenerCode(b)) b.Code = DesktopCode.Muster; (b.Ansicht, b.AktivDatei) = ("code", DesktopCode.Eigenes); });

    // ---------------- Bauen und Starten ----------------

    public Task PaStarten(ProgramDocument d, bool nurBauen = false)
    {
        EwPruefeVertrauen(d); var b = PaBuchVon(d); if (Desktopbuch.Pruefen(b).FirstOrDefault(x => x.Fehler) is { } f) { PaSpringe(d, f); throw new InvalidOperationException(f.Text); } if (DesktopBau.Fehlt() is { } w) { PaZeige(d, "pruefung"); throw new InvalidOperationException(w); }
        var o = DdZwischen(); return DdArbeit(d, DesktopappKey, "Trendo baut dein Programm. Beim ersten Mal lädt .NET die Fensterbausteine …", async ct =>
        {
            try
            {
                var p = await Task.Run(() => DesktopBau.Bauen(b, Path.Combine(o, "projekt"), false, ct), ct); _paBau[d.Id] = (PaStempel(b), p with { Fehler = [.. p.Fehler.Select(x => x with { Text = EwOhnePfad(x.Text, o) })], Meldung = EwOhnePfad(p.Meldung, o) }); if (!p.Ok) { if (PaStempel(PaBuchVon(d)) == PaStempel(b)) PaZeige(d, "pruefung"); return "Das Bauen ist gescheitert. Die Stellen stehen unter „Prüfen“."; } PaKennungHalten(d); if (nurBauen) return "Gebaut ohne Fehler.";
                _progMsg[DesktopappKey] = "Dein Programm läuft. Was du darin speicherst, gilt nur für diesen Testlauf."; if (CurrentView == DesktopappKey && !_ddZu) Show(DesktopappKey); var daten = Path.Combine(o, "daten"); var r = PaStartErsatz is { } e ? await e(p.Exe, daten, ct) : await Task.Run(() => DesktopBau.Starten(p.Exe, daten, ct), ct);
                return r.Exit == 0 ? "Dein Programm lief und wurde geschlossen." : "Dein Programm ist abgestürzt: " + (EwOhnePfad(r.Fehler, o).Split('\n').FirstOrDefault(z => z.Trim().Length > 0)?.Trim() ?? "ohne Meldung");
            }
            finally { DdWeg(o); }
        }, offen: true);
    }
    static async Task<byte[]> PaExe(PaBuch b, string ordner, CancellationToken ct) { var p = await DesktopBau.Bauen(b, ordner, true, ct).ConfigureAwait(false); return p.Ok ? await File.ReadAllBytesAsync(p.Exe, ct).ConfigureAwait(false) : throw new InvalidOperationException(p.Meldung + (p.Fehler.Count > 0 ? $" {p.Fehler[0].Datei}, Zeile {p.Fehler[0].Zeile}: {p.Fehler[0].Text}" : "")); }

    // ---------------- KI ----------------

    /// <summary>„feld:Vorname|knopf:Speichern“: Art und Text. Unbekannte Arten lehnt Trendo ab.</summary>
    public static List<(string Art, string Text)> PaKiListe(string t)
    {
        var l = new List<(string, string)>(); foreach (var z in t.Split(['|', '\n', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Take(20)) { var i = z.IndexOfAny([':', '=']); var a = (i < 0 ? z : z[..i]).Trim(); var art = Desktopbuch.Arten.FirstOrDefault(x => x.Id.Equals(a, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(a, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"„{(a.Length > 40 ? a[..40] : a)}“ ist kein Element. Nichts übernommen."); var n = i < 0 ? "" : new string([.. z[(i + 1)..].Where(c => !char.IsControl(c))]).Trim(); l.Add((art.Id, n.Length > 60 ? n[..60] : n)); }
        return l.Count > 0 ? l : throw new InvalidOperationException("Die KI hat keine Elemente geliefert. Nichts übernommen.");
    }
    ProgramKiAction PaKiElemente => new(new AssistAction("elemente.anlegen", "Elemente anlegen", ["element", "elemente", "feld", "knopf", "formular", "leg"], [new AssistParam("elemente", "Elemente als art:Text, getrennt durch |", Max: 1500)]),
        (d, a) => { var l = PaKiListe(a.GetValueOrDefault("elemente") ?? ""); PaTun(d, "Elemente von der KI", b => { foreach (var (art, t) in l) Desktopbuch.Dazu(b, art, t); b.Ansicht = "entwurf"; }); _progMsg[DesktopappKey] = $"KI: {(l.Count == 1 ? "1 Element" : l.Count + " Elemente")} angelegt. Schieb sie zurecht und leg unter „Verhalten“ fest, was passiert."; }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Elemente dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus." };
    /// <summary>Lokale KIs: Im gezeigten Fenster dürfen nur Elemente dazukommen. Das Fenster darf dafür wachsen.</summary>
    public static string? PaKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Desktopbuch.Lesen(vorher); var b = Desktopbuch.Lesen(nachher); var (f, g) = (Desktopbuch.F(a), b.Fenster.FirstOrDefault(x => x.Id == Desktopbuch.F(a).Id)); if (g is null || g.Elemente.Count < f.Elemente.Count || g.B < f.B || g.H < f.H || g.MinB < f.MinB || g.MinH < f.MinH) return "Die KI darf hier nur Elemente dazulegen.";
        g.Elemente = [.. g.Elemente.Take(f.Elemente.Count)]; (g.B, g.H, g.MinB, g.MinH) = (f.B, f.H, f.MinB, f.MinH); (b.Ansicht, b.AktivSchritt, b.AktivTeil, b.AktivFall, b.AktivDatei) = (a.Ansicht, a.AktivSchritt, a.AktivTeil, a.AktivFall, a.AktivDatei); return Desktopbuch.Json(a).ToJsonString() == Desktopbuch.Json(b).ToJsonString() ? null : "Die KI darf hier nur Elemente dazulegen.";
    }

    // ---------------- Programm ----------------

    ProgramSpec PaSpec() => new(DesktopappKey, DesktopappStudio, "Desktop-Programme")
    {
        Sentence = "Fenster zeichnen, Verhalten als Wenn und Dann festlegen, sofort ausprobieren und als fertige EXE speichern.", Folder = "Desktop-Programme", FillHeight = true, ScrollWorkspace = true,
        GroupLevels = new() { ["Element"] = 0, ["Fenster"] = 0, ["Starten"] = 0, ["Ansehen"] = 0, ["Ausrichten"] = 1 }, SimplePrefer = ["pa-neu-knopf", "pa-regel", "pa-starten"],
        Templates = [new("leer", "Neues Programm", "Ein leeres Fenster", () => Desktopbuch.Json(DesktopVorlagen.Vorlage(""))), new("notizen", "Notizen", "Schreiben, öffnen, speichern, merken", () => Desktopbuch.Json(DesktopVorlagen.Vorlage("notizen"))), new("liste", "Liste mit Suche", "Eintragen, suchen, ändern, sortieren", () => Desktopbuch.Json(DesktopVorlagen.Vorlage("liste"))), new("rechner", "Rechner", "Mit Klammern, Prozent und Tastatur", () => Desktopbuch.Json(DesktopVorlagen.Vorlage("rechner"))), new("bilder", "Bildbetrachter", "Öffnen, blättern, Originalgröße", () => Desktopbuch.Json(DesktopVorlagen.Vorlage("bilder")))],
        Ribbon =
        [
            ("Element", [.. Desktopbuch.Arten.Select(a => new ProgramCmd("pa-neu-" + a.Id, a.Name + " dazu", d => PaNeu(d, a.Id), Level: a.Id is "knopf" or "feld" or "text" or "liste" ? 0 : 1) { NoKi = true }), new ProgramCmd("pa-doppelt", "Verdoppeln", d => PaDoppelt(d), Level: 1) { NoKi = true }, new ProgramCmd("pa-weg", "Element entfernen", d => PaWeg(d), Level: 1) { NoKi = true }]),
            ("Ausrichten", [.. Desktopbuch.Richten.Select(r => new ProgramCmd("pa-r-" + r.Id, r.Name, d => { var w = PaWahl(d, PaBuchVon(d)); PaTun(d, r.Name, b => Desktopbuch.Ausrichten(b, w, r.Id)); }, Level: 1, Tip: "Strg halten und mehrere Elemente anklicken") { NoKi = true })]),
            ("Fenster", [new ProgramCmd("pa-fenster", "Fenster dazu", d => PaFensterNeu(d)) { NoKi = true }, new ProgramCmd("pa-fenster-weg", "Fenster entfernen", d => PaTun(d, "Fenster entfernt", b => Desktopbuch.FensterWeg(b, Desktopbuch.F(b).Id)), Level: 1) { NoKi = true }, new ProgramCmd("pa-menue", "Menüpunkt dazu", d => PaMenueNeu(d)) { NoKi = true }, new ProgramCmd("pa-tab", "Tab-Reihenfolge ordnen", d => PaTun(d, "Tab-Reihenfolge", b => Desktopbuch.F(b).Elemente = Desktopbuch.TabVonSelbst(Desktopbuch.F(b))), Level: 1, Tip: "Von oben nach unten, von links nach rechts") { NoKi = true }, new ProgramCmd("pa-regel", "Regel dazu", d => PaRegelNeu(d), Tip: "Legt fest, was beim Klicken passiert") { NoKi = true }, new ProgramCmd("pa-code", "Eigener Code", d => PaCodeNeu(d), Level: 1, Tip: "C# für alles, was keine Regel kann") { NoKi = true }]),
            ("Starten", [new ProgramCmd("pa-starten", "Bauen und starten", d => _ = PaStarten(d), Tip: "Baut das Programm und öffnet es in einem eigenen Fenster") { NoKi = true }, new ProgramCmd("pa-bauen", "Nur bauen", d => _ = PaStarten(d, true), Level: 1, Tip: "Findet Fehler, ohne das Programm zu starten") { NoKi = true }, EwVertrauenCmd(DesktopappKey, "pa")]),
            ("Ansehen", [.. Desktopbuch.Ansichten.Select(a => new ProgramCmd("pa-v-" + a.Id, a.Name, d => PaZeige(d, a.Id)) { NoKi = true })]),
        ],
        MainStep = d => { var b = PaBuchVon(d); return b.Fenster.All(f => f.Elemente.Count == 0) ? "pa-neu-knopf" : Desktopbuch.Pruefen(b).Any(x => x.Fehler) ? "pa-v-pruefung" : b.Regeln.Count == 0 ? "pa-regel" : "pa-starten"; },
        Exports = SkEigeneNamen([PaExport(EwBauExport("programm", "Fertiges Programm (EXE)", ".exe", DesktopappKey, (d, o, ct) => PaExe(PaBuchVon(d), o, ct))), PaExport(EwBauExport("projekt", "C#-Projekt (ZIP)", ".zip", DesktopappKey, (d, _, _) => Task.FromResult(EwDateien.Zip(DesktopCode.Dateien(PaBuchVon(d)), PaBuchVon(d).Kennung)))), EwBauExport("liesmich", "Anleitung (Markdown)", ".md", DesktopappKey, (d, _, _) => Task.FromResult(Encoding.UTF8.GetBytes(DesktopCode.Dateien(PaBuchVon(d))["README.md"])))], (d, n) => n == "programm" ? "Programm " + PaBuchVon(d).Version : null),
        SimpleExports = 2, KiActions = [PaKiElemente], KiCheck = KiOderClaude(PaKiCheck, PaClaudeCheck), KiLocked = ["v", "autor"], KiDarfSichern = true,
        KiHint = "In „Desktop-Programme“ legst du mit „elemente.anlegen“ Elemente in das gezeigte Fenster. Dein Plan hat immer genau einen Schritt. Arten: " + string.Join(", ", Desktopbuch.Arten.Select(a => a.Id)) + ". Beispiel: elemente „feld:Vorname|feld:Nachname|knopf:Speichern“. Der Wert von „elemente“ ist immer ein einziger Text in dieser Form, keine Liste. Nimm nie „dokument.setzen“.",
        FirstStep = new("Ersten Knopf setzen", "Zieh ein Element aus der Liste links in das Fenster. Danach legst du unter „Verhalten“ fest, was passiert.", d => ProgramRun(DesktopappKey, () => PaNeu(d, "knopf")), d => PaBuchVon(d).Fenster.All(f => f.Elemente.Count == 0)) { Befehl = "pa-neu-knopf" }, FirstStepStreifen = true,
        Workspace = PaWorkspace, DataCheck = d => PaBuchVon(d),
        Status = d => { var b = PaBuchVon(d); var n = Desktopbuch.Alle(b).Count(); return $"{(b.Fenster.Count == 1 ? "1 Fenster" : b.Fenster.Count + " Fenster")} · {(n == 1 ? "1 Element" : n + " Elemente")} · {(b.Regeln.Count == 1 ? "1 Regel" : b.Regeln.Count + " Regeln")}{(PaErgebnis(d, b) is { Ok: true } ? " · gebaut" : "")}"; },
        Help = "Zieh Elemente aus der Liste in das Fenster. Beim Schieben rasten sie an Kanten ein. Pfeiltasten schieben um 8, mit Alt um 1, mit Umschalt ändern sie die Größe. Anker halten ein Element am Rand, zwei gegenüberliegende dehnen es mit dem Fenster. "
             + "Unter „Verhalten“ legst du fest, was passiert: Wenn der Knopf geklickt wird, dann trag den Text in die Liste ein. Mit {name} setzt du den Wert eines Elements ein, dazu gibt es {datum}, {uhrzeit} und {liste.anzahl}. Elemente mit „Wert merken“ behalten ihren Inhalt beim nächsten Start. "
             + "Die Vorschau läuft sofort. „Bauen und starten“ macht ein echtes Windows-Programm daraus, dafür braucht Trendo das kostenlose .NET SDK. Ein Setup baust du danach in „Installer bauen“. Programme ohne Fenster entstehen in „Kommandozeilen-Programme“, freie Code-Projekte im Code-Editor.",
    };
}
