using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Trendo.Api;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>Freigabe 09.11.2026: Claude bedient jedes Programm selbst, während es arbeitet. Trendo stellt dafür Werkzeuge bereit (lesen, füllen, klicken, Befehle, Dokumentdaten, Bild ansehen).
/// Nachgefragt wird nur bei Wirkung nach außen oder wenn sich etwas nicht zurückholen lässt, und zwar im Chat.</summary>
public partial class MainWindow
{
    bool? _handsFree;
    /// <summary>Claude arbeitet ohne Klicks. Im Testmodus aus, damit die Prüfungen des Plan-Wegs (lokale KIs) weiter gelten; neue Tests schalten es ein.</summary>
    public bool ClaudeNoClicks { get => _handsFree ?? (!_opt.Isolated && KiSourceSettings.Load(_core.DataRoot).ClaudeNoClicks); set => _handsFree = value; }
    /// <summary>Für Tests: Zustimmung im Chat nachstellen.</summary>
    public Func<string, Task<bool>>? ClaudeConsentOverride { get; set; }
    /// <summary>Durchgänge, bis Claude fertig sein muss.</summary>
    int ClaudeRounds => ClaudeNoClicks ? 8 : ClaudeProbe.Rounds;

    sealed class BridgeRun { public ClaudeDock? Dock; public required string Folder; public string? Page; public string? ChatId; public readonly HashSet<string> Allowed = []; /* T-0824k: von Claude in diesem Lauf angelegte Dokumente */ public readonly HashSet<string> Angelegt = new(StringComparer.OrdinalIgnoreCase); }

    sealed class ClaudeBridgeSession(ClaudeBridgeHost host, string configFile) : IAsyncDisposable
    {
        public string ConfigFile => configFile;
        public async ValueTask DisposeAsync()
        {
            try { File.Delete(configFile); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            await host.DisposeAsync();
        }
    }

    /// <summary>Zugang für einen Claude-Lauf öffnen. null, wenn Claude nicht selbst arbeiten soll oder der Zugang nicht startet.</summary>
    async Task<ClaudeBridgeSession?> ClaudeBridgeOpen(ClaudeDock dock, string folder, string chatId)
    {
        if (!ClaudeNoClicks) return null;
        try
        {
            _claudeChanges.Clear(); // neuer Lauf: das Rückgängig bezieht sich auf diesen Lauf
            var host = await ClaudeBridgeHost.StartAsync(new TrendoMcp(BridgeTools(new BridgeRun { Dock = dock, Folder = folder, Page = dock.Page, ChatId = chatId })));
            var dir = Path.Combine(_core.DataRoot, "cache", "claude-bruecke"); Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".json");
            var access = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) access.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite; // das Kennzeichen geht nur den eigenen Nutzer an
            await using (var w = new StreamWriter(file, System.Text.Encoding.UTF8, access)) await w.WriteAsync(host.ConfigJson());
            return new ClaudeBridgeSession(host, file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { _core.Audit.Append(Principal.LocalOwner.Name, "claude.bruecke.fehler", e.Message); return null; }
    }

    /// <summary>Werkzeuge für Tests ohne Netz.</summary>
    /// <param name="withDock">T-0808: Rückfragen erscheinen als Zustimmungskarte im Claude-Bereich des aktiven Fensters (wie im echten Lauf), statt nur über <see cref="ClaudeConsentOverride"/>.</param>
    public TrendoMcp ClaudeBridgeForTest(string folder, string? page = null, string? chatId = null, bool withDock = false) => new(BridgeTools(new BridgeRun { Folder = folder, Page = page ?? CurrentView, ChatId = chatId,
        Dock = withDock && Windows.Active?.Id is { } id && _claudeDocks.TryGetValue(id, out var dock) ? dock : null }));

    /// <summary>T-0782 (2. Gegenprüfung H1b): Programme, die nur die KI auf diesem PC fragen dürfen (Nachhilfe, Kinderprofil), sind für Claude gesperrt –
    /// jedes Werkzeug außer der Programmliste wird abgelehnt, wenn das Ziel oder die offene Seite so ein Programm ist. Eine einzige Prüfung vor der Verteilung.</summary>
    McpResult? BridgeLocalOnlyRefusal(BridgeRun run, string tool, JsonObject a)
    {
        if (tool == "programme") return null;
        var target = a["programm"].AsText();
        var why = tool == "programm_oeffnen" ? (AssistLocalOnly(target) ? LocalOnlyRefusal(target) : null) : LocalOnlyRefusal(target) ?? LocalOnlyRefusal(run.Page);
        if (why is null) return null;
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.bruecke.lokal", $"{tool} {target ?? run.Page ?? CurrentView}");
        return McpResult.Fail(why);
    }

    IReadOnlyList<McpTool> BridgeTools(BridgeRun run)
    {
        McpTool T(string name, string text, JsonObject schema, Func<JsonObject, Task<McpResult>> body) => new(name, text, schema, a => BridgeUi(run, name, body, a));
        McpTool S(string name, string text, JsonObject schema, Func<JsonObject, McpResult> body) => T(name, text, schema, a => Task.FromResult(body(a)));
        var programArg = ("programm", "string", "Kennung des Programms; ohne Angabe das zuletzt benutzte", false);
        return
        [
            S("programme", "Alle Programme mit Dokumenten und alle Studio-Seiten mit Kennung und Name sowie die gerade offene Seite. Beides lässt sich mit programm_oeffnen öffnen.", TrendoMcp.Schema(), _ => new McpResult(new JsonObject
            {
                ["offen"] = CurrentView, ["aktuell"] = run.Page,
                ["seiten"] = new JsonArray(StudioPages.Where(p => !Programs.ContainsKey(p.Value)).OrderBy(p => p.Key).Select(p => (JsonNode)new JsonObject { ["programm"] = p.Value, ["name"] = StudioCatalog.NameOf(p.Key, p.Value), ["studio"] = p.Key }).ToArray()),
                ["programme"] = new JsonArray(Programs.Values.OrderBy(p => p.Title).Select(p => (JsonNode)new JsonObject { ["programm"] = p.Key, ["name"] = p.Title, ["studio"] = p.Studio, ["zweck"] = p.Sentence }).ToArray()),
            }.ToJsonString())),
            T("programm_oeffnen", "Öffnet ein Programm oder eine Seite. Ohne offenes Dokument oder mit neu=true entsteht ein neues, wahlweise aus einer Vorlage.", TrendoMcp.Schema(("programm", "string", "Kennung", true), ("vorlage", "string", "Kennung der Vorlage", false), ("neu", "boolean", "Neues Dokument anlegen", false)), async a =>
            {
                var key = Need(a, "programm");
                if (Programs.TryGetValue(key, out var spec))
                {
                    if (a["neu"].AsBool() || ProgramActive(key) is null)
                    {
                        var template = a["vorlage"].AsText();
                        if (template is { Length: > 0 } && spec.Templates.All(t => t.Id != template)) return McpResult.Fail("Diese Vorlage gibt es nicht. Vorhanden: " + string.Join(", ", spec.Templates.Select(t => t.Id)));
                        ProgramNew(key, template);
                    }
                    Show(key);
                }
                else if (_showMap.ContainsKey(key)) Show(key);
                else return McpResult.Fail("Diese Seite gibt es nicht. Liste mit „programme“ abrufen.");
                run.Page = key;
                await Pump();
                return BridgePage(run);
            }),
            S("seite_lesen", "Alles auf der offenen Seite: Texte, Felder, Auswahllisten, Schalter, Regler, Knöpfe. Ohne Geheimnisfelder.", TrendoMcp.Schema(), _ => BridgePage(run)),
            T("feld_setzen", "Trägt einen Wert in ein Feld, einen Regler oder einen Schalter ein. Ziel ist der Name oder die Beschriftung aus seite_lesen.", TrendoMcp.Schema(("ziel", "string", "Name oder Beschriftung", true), ("wert", "any", "Text, Zahl oder true/false", true)), async a =>
            {
                var c = BridgeZiel(Need(a, "ziel"), false) ?? throw new ArgumentException("Dieses Element gibt es auf der Seite nicht: " + Need(a, "ziel"));
                if (BridgeBestaetigt(BridgeVorfrage(run, "feld_setzen", a)) is { } refusedField) return refusedField;
                var value = a["wert"] is System.Text.Json.Nodes.JsonValue wv ? Trendo.Core.Finance.JsonText(wv) : a["wert"].AsText() ?? ""; // T-0830e: Zahl 1.250 kommt als „1,25“ ins Feld, nicht als „1.250“ (= 1250)
                switch (c)
                {
                    case TextBox tb when tb.PasswordChar != default || ClaudeActions.Secret(tb.PlaceholderText ?? "", tb.Name ?? ""): return McpResult.Fail("Geheimnisfelder füllt nur der Nutzer selbst aus.");
                    case TextBox tb when ClaudePfadfeld(tb): return McpResult.Fail("Den Ort wählt die Person selbst (Dateiauswahl) – Claude trägt keine Pfade ein."); // T-0813 Korrektur 4: auch wenn das Feld nicht in eine Zeile mit Auswahlknopf gesetzt werden konnte und darum beschreibbar blieb
                    case TextBox tb when tb.IsEffectivelyEnabled && !tb.IsReadOnly:
                    {
                        var feldKey = BridgeKey(run); var vorher = feldKey is not null && _progErr.TryGetValue(feldKey, out var alt) ? alt.Error : null;
                        tb.Focus(); tb.Text = value;
                        // T-0830f: gleich prüfen, ob das Programm den Wert nimmt – eine Ablehnung (geworfen oder als Meldung des Programms) geht mit ihrem Satz an Claude zurück,
                        // der Text gilt nicht als gesetzt
                        var abgelehnt = OffeneEingaben.Unpassende(this).FirstOrDefault(x => x.Feld == tb);
                        var grund = abgelehnt.Feld is not null ? Trendo.Core.FriendlyError.From(abgelehnt.Fehler) : feldKey is not null && ProgramError(feldKey) is { } neu && !ReferenceEquals(neu, vorher) ? neu : null;
                        if (grund is not null)
                        {
                            ClaudeFlash(c); await Pump();
                            return McpResult.Fail($"Das Programm hat „{value}“ nicht übernommen: {grund.Sentence} Der Text steht noch im Feld, gesetzt ist er nicht.");
                        }
                        break;
                    } // T-0780: wie getippt – beim Verlassen übernimmt das Programm den Wert (danach Prüfung des Schritts)
                    case Slider s when double.TryParse(value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture, out var v): s.Value = Math.Clamp(v, s.Minimum, s.Maximum); break;
                    case NumericUpDown n when decimal.TryParse(value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture, out var v): n.Value = v; break;
                    case ToggleButton t when bool.TryParse(value, out var v): t.IsChecked = v; break;
                    default: return McpResult.Fail("Dieses Element nimmt keinen Wert an.");
                }
                ClaudeFlash(c); await Pump();
                return BridgeDone(run);
            }),
            T("auswaehlen", "Wählt einen Eintrag in einer Auswahlliste, Liste oder einem Reiter.", TrendoMcp.Schema(("ziel", "string", "Name oder Beschriftung", true), ("eintrag", "string", "Text des Eintrags", true)), async a =>
            {
                var c = BridgeZiel(Need(a, "ziel"), false) as SelectingItemsControl ?? throw new ArgumentException("Hier gibt es keine Auswahl: " + Need(a, "ziel"));
                if (BridgeBestaetigt(BridgeVorfrage(run, "auswaehlen", a)) is { } refusedChoice) return refusedChoice;
                var wanted = Need(a, "eintrag");
                var item = c.Items.FirstOrDefault(i => ItemText(i).Equals(wanted, StringComparison.OrdinalIgnoreCase));
                if (item is null) return McpResult.Fail("Diesen Eintrag gibt es nicht. Vorhanden: " + string.Join(", ", c.Items.Select(ItemText).Take(60)));
                c.SelectedItem = item; ClaudeFlash(c); await Pump();
                return BridgeDone(run);
            }),
            T("klicken", "Drückt einen Knopf oder Menüeintrag der offenen Seite. Danach kommt der neue Stand zurück.", TrendoMcp.Schema(("ziel", "string", "Name oder Beschriftung", true)), async a =>
            {
                var c = BridgeZiel(Need(a, "ziel"), true) ?? throw new ArgumentException("Dieses Element gibt es auf der Seite nicht: " + Need(a, "ziel"));
                if (BridgeBestaetigt(BridgeVorfrage(run, "klicken", a)) is { } refused) return refused;
                var page = BridgeKey(run); var doc = page is null ? null : ProgramActive(page);
                var ohneDatei = Programs.TryGetValue(CurrentView, out var offen) && offen.KiDarfSichern && ProgramActive(CurrentView) is { Path: null } nd ? nd : null;
                if (doc is not null) ClaudeChangeBegin(page!, doc);
                ClaudeFlash(c);
                switch (c)
                {
                    case ToggleButton t when t.IsEffectivelyEnabled: t.IsChecked = t.IsChecked != true; break;
                    case Button b when b.IsEffectivelyEnabled: b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); break;
                    case MenuItem m when m.IsEffectivelyEnabled: m.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); break;
                    case Expander ex when ex.IsEffectivelyEnabled: ex.IsExpanded = !ex.IsExpanded; break; // T-0802 Korrekturrunde 1: Bereich auf-/zuklappen
                    default: return McpResult.Fail("Dieses Element lässt sich gerade nicht drücken.");
                }
                await Pump();
                if (doc is not null) ClaudeChangeAfter(page!, doc);
                if (ohneDatei?.Path is { } angelegt) run.Angelegt.Add(angelegt); // T-0824m: mit dem Knopf „Speichern“ angelegt, wie beim Werkzeug
                return BridgeDone(run);
            }),
            S("befehle", "Vollständige Liste eines Programms, unabhängig von der Bedienstufe: Befehle je Gruppe, Vorlagen, Exporte, Werkzeuge.", TrendoMcp.Schema(programArg), a =>
            {
                var spec = BridgeSpec(run, a);
                return new McpResult(new JsonObject
                {
                    ["programm"] = spec.Key, ["name"] = spec.Title, ["hilfe"] = spec.Help,
                    ["befehle"] = new JsonArray(spec.Ribbon.SelectMany(g => g.Cmds.Select(c => (JsonNode)new JsonObject { ["gruppe"] = g.Group, ["name"] = c.Name, ["text"] = c.Label, ["hinweis"] = c.Tip, ["stufe"] = c.Level })).ToArray()),
                    ["vorlagen"] = new JsonArray(spec.Templates.Select(t => (JsonNode)new JsonObject { ["vorlage"] = t.Id, ["name"] = t.Name }).ToArray()),
                    ["exporte"] = new JsonArray(spec.Exports.Select(x => (JsonNode)new JsonObject { ["format"] = x.Name, ["text"] = x.Label, ["endung"] = x.Extension }).ToArray()),
                    ["werkzeuge"] = new JsonArray(spec.Tools.Select(t => (JsonNode)new JsonObject { ["name"] = t.Name, ["text"] = t.Label, ["hinweis"] = t.Tip }).ToArray()),
                }.ToJsonString());
            }),
            T("befehl", "Führt einen Befehl des Programms aus, auch wenn er in der aktuellen Bedienstufe versteckt ist.", TrendoMcp.Schema(("name", "string", "Name oder Text aus befehle", true), programArg), async a =>
            {
                var spec = BridgeSpec(run, a);
                var wanted = Need(a, "name");
                var cmd = spec.Ribbon.SelectMany(g => g.Cmds).FirstOrDefault(c => c.Name == wanted || c.Label.Equals(wanted, StringComparison.OrdinalIgnoreCase));
                if (cmd is null) return McpResult.Fail("Diesen Befehl gibt es nicht. Liste mit „befehle“ abrufen.");
                // T-0821a Befund 7: Befehle nur für die Person (ProgramCmd.NurPerson – z. B. Systemdaten einlesen) startet Claude nicht.
                // T-0821i: nicht mehr NoKi – das heißt seit T-0780 nur „nicht als Schritt der lokalen KI“ (z. B. „Buch“, „Person“ anlegen).
                if (cmd.NurPerson) return McpResult.Fail($"„{cmd.Label}“ startet nur die Person selbst – Claude führt diesen Befehl nicht aus.");
                var doc = BridgeOpenDoc(spec);
                if (BridgeBestaetigt(BridgeVorfrage(run, "befehl", a)) is { } refusedCmd) return refusedCmd;
                run.Page = spec.Key; ClaudeChangeBegin(spec.Key, doc);
                cmd.Run(doc); await Pump();
                ClaudeChangeAfter(spec.Key, doc);
                return BridgeDone(run);
            }),
            T("werkzeug", "Wählt ein Werkzeug der Werkzeugleiste des Programms.", TrendoMcp.Schema(("name", "string", "Name aus befehle", true), programArg), async a =>
            {
                var spec = BridgeSpec(run, a); var doc = BridgeOpenDoc(spec);
                var tool = spec.Tools.FirstOrDefault(t => t.Name == Need(a, "name") || t.Label.Equals(Need(a, "name"), StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException("Dieses Werkzeug gibt es nicht.");
                tool.Select(doc); run.Page = spec.Key; await Pump();
                return BridgeDone(run);
            }),
            S("dokument_lesen", "Liest die Daten des offenen Dokuments als JSON, ganz oder ab einem Pfad wie „levels/0“.", TrendoMcp.Schema(("pfad", "string", "Pfad, leer für alles", false), programArg), a =>
            {
                var pageData = a["programm"] is null && BridgeKey(run) is null && CurrentView == "3d" ? JsonNode.Parse(_scene.ToJson())!.AsObject() : null;
                JsonObject Data() { var spec = BridgeSpec(run, a); var data = BridgeOpenDoc(spec).Data; return spec.KiView?.Invoke(data) ?? data; } // T-0788 (Gegenprüfung G1): dieselbe Sicht wie die KI-Kette
                var node = DocPath.Get(pageData ?? Data(), a["pfad"].AsText());
                if (node is null) return McpResult.Fail("An diesem Pfad steht nichts.");
                var json = node.ToJsonString();
                if (json.Length <= MaxToolText) return new McpResult(json);
                var keys = node is JsonObject o ? "Felder: " + string.Join(", ", o.Select(p => p.Key)) : node is JsonArray arr ? $"Liste mit {arr.Count} Einträgen" : "";
                return new McpResult($"Zu groß für eine Antwort ({json.Length} Zeichen). Bitte einen Teilpfad lesen. {keys}");
            }),
            T("dokument_setzen", "Ändert eine Stelle im Dokument und zeigt sie sofort im Programm. Pfad wie „levels/0/name“, Wert als JSON. Mit loeschen=true wird die Stelle entfernt.", TrendoMcp.Schema(("pfad", "string", "Pfad", true), ("wert", "any", "Neuer Wert", false), ("loeschen", "boolean", "Stelle entfernen", false), programArg), async a =>
            {
                if (a["programm"] is null && BridgeKey(run) is null && CurrentView == "3d")
                {
                    var scene = JsonNode.Parse(_scene.ToJson())!.AsObject();
                    if (a["loeschen"].AsBool()) DocPath.Remove(scene, Need(a, "pfad")); else DocPath.Set(scene, Need(a, "pfad"), DocPath.Unwrap(a["wert"]?.DeepClone()));
                    var changed = Scene3D.FromJson(scene.ToJsonString()); // erst prüfen, dann übernehmen
                    Push(); _scene = changed; // T-0691: wie jede Änderung – Wiederholen leeren, als ungespeichert sichern
                    Show("3d"); await Pump();
                    return BridgeDone(run);
                }
                var spec = BridgeSpec(run, a); var doc = BridgeOpenDoc(spec); var path = Need(a, "pfad");
                if (System.Text.RegularExpressions.Regex.IsMatch(path, "consent|einwillig|freigabe|approved", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return McpResult.Fail("Einwilligungen und Freigaben trägt nur der Nutzer selbst ein.");
                var remove = a["loeschen"].AsBool();
                var value = remove ? null : DocPath.Unwrap(a["wert"]?.DeepClone());
                if (!remove) try { AssistChain.CheckEdit(doc.Data, path, value); } catch (ArgumentException e) { return McpResult.Fail(e.Message); } // T-0707: dieselbe Prüfung wie der Assistent
                // T-0780 (Gegenprüfung H3): Felder, die nur die Person setzt (ProgramSpec.KiLocked), gelten auch für Claude – dieselbe Sperr-Prüfung wie im Assistenten
                // (jedes Pfadsegment und jeder Schlüssel im geschriebenen Wert; Session.LockedField aus T-0779)
                if (spec.KiLocked.Count > 0 && ProgramAssistTarget.LockedFieldFor(spec.KiLocked, path, value?.ToJsonString() ?? "") is { } field)
                    return McpResult.Fail($"„{field}“ legt die Person selbst fest – Claude ändert das nicht.");
                if (spec.KiCheck is { } check) // T-0780 (H1/H2): dieselbe Prüfung wie im Assistenten, am Ergebnis vor dem Übernehmen
                {
                    var probe = doc.Data.DeepClone().AsObject();
                    if (remove) DocPath.Remove(probe, path); else DocPath.Set(probe, path, value?.DeepClone());
                    if (check(doc.Data, probe) is { } why) return McpResult.Fail(why);
                }
                run.Page = spec.Key; ClaudeChangeBegin(spec.Key, doc);
                doc.Edit("Claude: " + path, d => { if (remove) DocPath.Remove(d, path); else DocPath.Set(d, path, value); });
                ClaudeChangeAfter(spec.Key, doc);
                if (CurrentView == spec.Key) Show(spec.Key);
                await Pump();
                return BridgeDone(run);
            }),
            S("rueckgaengig", "Nimmt den letzten Schritt im Dokument zurück.", TrendoMcp.Schema(programArg), a =>
            {
                if (a["programm"] is null && BridgeKey(run) is null && CurrentView == "3d")
                {
                    if (_undo3d.Count == 0) return McpResult.Fail("Es gibt nichts zum Zurücknehmen.");
                    UndoSceneSilent(); Show("3d"); return BridgeDone(run);
                }
                var spec = BridgeSpec(run, a); var doc = BridgeOpenDoc(spec);
                var davor = doc.Data.DeepClone().AsObject(); if (!doc.Undo()) return McpResult.Fail("Es gibt nichts zum Zurücknehmen.");
                // T-0829f6: Darf die KI das nicht zurücknehmen, steht der Schritt gleich wieder da – der Wächter danach stellte nur die Daten her, und der Person fehlte ihr Rückgängig
                if (KiDataProblem(spec, davor, doc.Data) is { } nein) { doc.Redo(); return McpResult.Fail(nein); }
                Show(spec.Key); return BridgeDone(run);
            }),
            T("speichern", "Speichert das Dokument im Projektordner; Dokumente der Spiele- und 3D-Studios im Ordner ihres Programms.", TrendoMcp.Schema(programArg), async a =>
            {
                var spec = BridgeSpec(run, a); var doc = BridgeOpenDoc(spec);
                if (spec.KiDarfSichern) // T-0824k: eigene Datei des Laufs ohne Frage, jede andere vorhandene nur mit Ja
                {
                    if (BridgeBestaetigt(BridgeVorfrage(run, "speichern", a)) is { } refusedSave) return refusedSave;
                    var neu = doc.Path is null || !File.Exists(doc.Path); ProgramSave(spec.Key); if (neu) run.Angelegt.Add(doc.Path!);
                    return new McpResult($"Gespeichert: „{Path.GetFileName(doc.Path)}“ im Ordner „{spec.Folder}“.");
                }
                if (BridgeSicht(spec, doc) is { } sicht)
                {
                    // T-0821a Befund 7: nur die geschwärzte Sicht als eigene Datei im Projektordner – das Original (Rohdaten) speichert nur die Person
                    var ziel = Trendo.Core.Sys.PdfTools.Free(BridgeInside(run, BridgeFileName(doc.Title) + " (Sicht für Claude)" + ProgramDocument.Extension));
                    Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
                    AtomicFile.WriteAllText(ziel, sicht.Serialize()); TrendoWrote(ziel);
                    return new McpResult($"Gespeichert: {ziel} – nur die Sicht für Claude (ohne Befehlszeilen, Benutzernamen und Geheimnisse). Das Original speichert die Person selbst.");
                }
                // T-0813 L3: ein neues Dokument ersetzt nie eine gleichnamige Datei im Projektordner – freier Name „Titel (2)“ (wie „exportieren“, T-0808 H1)
                ProgramSave(spec.Key, doc.Path is null ? Trendo.Core.Sys.PdfTools.Free(BridgeInside(run, BridgeFileName(doc.Title) + ProgramDocument.Extension)) : null);
                return new McpResult("Gespeichert: " + doc.Path);
            }),
            T("exportieren", "Exportiert das Dokument in eine Datei im Projektordner; Exporte der Spiele- und 3D-Studios im Ordner ihres Programms.", TrendoMcp.Schema(("format", "string", "Name aus befehle", true), ("datei", "string", "Dateiname im Projektordner", true), programArg), async a =>
            {
                var spec = BridgeSpec(run, a); var doc = BridgeOpenDoc(spec);
                var export = spec.Exports.FirstOrDefault(x => x.Name == Need(a, "format") || x.Label.Equals(Need(a, "format"), StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException("Dieses Format gibt es nicht.");
                if (spec.KiDarfSichern) // T-0824k: vollständiger Export, immer unter freiem Namen; Sperren des Formats (z. B. Mixamo, fehlende Lizenz) gelten unverändert
                {
                    var name = DevStudio.SafeName(Path.GetFileNameWithoutExtension(Need(a, "datei"))); var frei = Path.Combine(WorkFolder(spec.Folder), name + export.Extension);
                    string Fertig((string? Datei, string Text) e) { var z = e.Datei ?? e.Text; _core.Audit.Append(Principal.LocalOwner.Name, "program.export", $"{spec.Studio} {Path.GetFileName(z)} (Claude)"); BigExported(spec.Key, doc, z); return $"Exportiert: „{Path.GetFileName(z)}“ im Ordner „{spec.Folder}“."; }
                    async Task Nachreichen(Task<(string?, string)> l) { try { var t = await l; DdErgebnis(spec.Key, () => _progMsg[spec.Key] = Fertig(t)); } catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or InvalidDataException) { DdErgebnis(spec.Key, () => throw e); } }
                    try
                    {
                        if (export.WriteAsync is null) return new McpResult(Fertig(ExportSchreiben(export, doc, frei)));
                        var lauf = ExportSchreibenAsync(export, doc, frei, f => frei = f);
                        _bridgeAufruf.Value!.Danach = async () => // T-0824m: gewartet wird nach dem überwachten Schritt, die Person arbeitet inzwischen weiter
                        {
                            try { if (await Task.WhenAny(lauf, Task.Delay(ClaudeExportWarten)) == lauf) return new McpResult(Fertig(await lauf)); }
                            catch (InvalidDataException e) { return McpResult.Fail(e.Message); }
                            _ = Nachreichen(lauf); return new McpResult($"Der Export nach „{Path.GetFileName(frei)}“ läuft noch. Das Ergebnis steht danach in der Meldung des Programms.");
                        };
                        return new McpResult("");
                    }
                    catch (InvalidDataException e) { return McpResult.Fail(e.Message); }
                }
                // T-0821a Befund 7: bei Programmen mit Sicht nur erlaubte Formate, geschrieben aus der geschwärzten Sicht – nie die Rohdaten
                var quelle = doc;
                if (BridgeSicht(spec, doc) is { } sicht)
                {
                    if (!spec.KiSichtExporte.Contains(export.Name)) return McpResult.Fail($"„{export.Label}“ enthält die ungeschwärzten Daten – diesen Export macht nur die Person selbst.");
                    quelle = sicht;
                }
                // T-0808 Korrektur H1: vorhandene Datei nie überschreiben – „name (2).endung“; T-0813 Korrektur 1 (S1): frei sind ALLE Dateien, die der Export schreibt
                var (datei, note) = ExportSchreiben(export, quelle, BridgeInside(run, Need(a, "datei")));
                BigExported(spec.Key, doc, datei ?? note); // T-0743: Ergebnis zurück an die Karte eines Großprojekts
                return new McpResult(note is { Length: > 0 } ? note : "Exportiert: " + datei);
            }),
            S("bild_ansehen", "Bildschirmfoto der offenen Trendo-Seite.", TrendoMcp.Schema(), _ => BridgeShot()),
            .. StudioIntelTools(run),
            .. HandoffTools(run),
            .. KieTools(run),
        ];
    }

    const int MaxToolText = 90000;
    /// <summary>T-0824k: So lange wartet „exportieren“ auf einen Export im Hintergrund (Millisekunden).</summary>
    public int ClaudeExportWarten { get; set; } = 15000;

    static string Need(JsonObject a, string key) => a[key].AsText() is { Length: > 0 } s ? s : throw new ArgumentException($"Es fehlt „{key}“.");
    static string BridgeFileName(string title) => string.Concat(title.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim() is { Length: > 0 } s ? s : "Dokument";

    static string BridgeInside(BridgeRun run, string relative)
    {
        var root = Path.GetFullPath(run.Folder) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(root, relative));
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : throw new ArgumentException("Dateien entstehen nur im Projektordner.");
    }

    /// <summary>Seiten, die nur der Nutzer selbst bedient: Hier werden Freigaben erteilt.</summary>
    public static readonly IReadOnlySet<string> ClaudeBlockedPages = new HashSet<string> { "approvals" };
    /// <summary>Seiten mit privaten oder sicherheitsrelevanten Inhalten: Claude braucht je Lauf einmal die Zustimmung.</summary>
    public static readonly IReadOnlySet<string> ClaudeSensitivePages = new HashSet<string> { "schutz", "sicherung", "forensik", "keys", "claude-verbinden", "personen", "posteingang", "post", "kontakte", "finanzen", "appcenter", "hinzufuegen", "components", "prog-pflege", "updates", "teilen", "settings", "autostart-programm", "ereignisse-programm", "speicher-programm", "fernzugriff-programm", "abgleich-programm", "datensicherung-programm", "heimautomation-programm", "heizung-programm", "netzplan-programm", "mikrocontroller-programm", "rundgang-programm" }; // T-0824i: der Rundgang zeigt Wohnung und Standort; T-0821a (Sicherheitsprüfung): Befehlszeilen und Protokolle enthalten Namen, Pfade und mitunter Kennwörter; T-0821k W3: Dateipfade, Rechner, Benutzer und Sicherungsziele ebenso
    /// <summary>T-0821a Befund 7: Werkzeuge, die ein Programm über das Argument „programm“ (sonst das aktuelle) lesen, ändern oder in Dateien schreiben.
    /// Für private Seiten gilt dieselbe Zustimmung wie bei <see cref="PageTools"/> – sonst ginge „dokument_lesen“ von einer anderen Seite aus vorbei.</summary>
    static readonly HashSet<string> ProgramTools = ["befehl", "werkzeug", "dokument_lesen", "dokument_setzen", "exportieren", "speichern", "rueckgaengig"];

    /// <summary>T-0821a Befund 7: Darf der Claude-Chat das offene Dokument als Arbeitsdatei (.tdoc mit Rohdaten) in Claudes Ordner legen? Nein bei Programmen
    /// nur mit lokaler KI und bei Programmen, von denen Claude nur die geschwärzte Sicht bekommt (<see cref="ProgramSpec.KiNurSicht"/>).</summary>
    public bool ClaudeArbeitsdateiErlaubt(string page) => !AssistLocalOnly(page) && !(Programs.TryGetValue(page, out var s) && s.KiNurSicht);

    /// <summary>T-0821a Befund 7: Bei <see cref="ProgramSpec.KiNurSicht"/> ein Dokument nur mit der Sicht (für Export und Speichern über die Brücke), sonst null.</summary>
    static ProgramDocument? BridgeSicht(ProgramSpec spec, ProgramDocument doc) =>
        spec.KiNurSicht && spec.KiView is { } kv ? new ProgramDocument(doc.Studio, doc.Title, kv(doc.Data.DeepClone().AsObject())) : null;

    static readonly HashSet<string> PageTools = ["programm_oeffnen", "seite_lesen", "feld_setzen", "auswaehlen", "klicken", "bild_ansehen"];

    /// <summary>Darf Claude dieses Element bedienen? Rechte-Schalter nie. Bei offener Freigabe oder Wirkung nach außen fragt es den Nutzer, damit Claude keine Freigabe selbst erteilt.</summary>
    BridgeFrage BridgeControlGuard(BridgeRun run, Control c, string what)
    {
        static BridgeFrage Nein(string text) => new(McpResult.Fail(text));
        var name = c.Name ?? "";
        if (name.StartsWith("claude-", StringComparison.Ordinal) || name.StartsWith("ki-cloud-use-", StringComparison.Ordinal)) return Nein("Rechte von Claude ändert nur der Nutzer selbst.");
        // T-0821i (Befund 1): NoKi-Befehle und bei KiNurSicht Speichern/Exporte auch nicht als Knopf, Menüeintrag, Spiegel oder Hauptschritt
        if (ClaudeNurPerson(CurrentView, c) is { } nurPerson) { _core.Audit.Append(Principal.LocalOwner.Name, "claude.nur-person", $"{CurrentView} {c.Name}"); return Nein(nurPerson); }
        // T-0802: gesperrt oder ausgeblendet (auch über eine Elternfläche oder den gespiegelten Knopf) – nicht bedienbar, nichts passiert
        if (!ClaudeBedienbar(c)) return Nein("Dieses Element ist gerade gesperrt oder ausgeblendet – nicht bedienbar.");
        // T-0814 (Rest b aus T-0813): Knopf öffnet nur die eigene Rückfrage der Seite bzw. macht sich scharf (erst der zweite Klick wirkt) – keine Plattenwirkung,
        // keine eigene Karte. Gefragt wird genau einmal: vor dem Knopf, der wirklich löscht (er steht in der zentralen Liste und fragt immer).
        // T-0814 Korrektur 2 (M1): die Markierung zählt nur für Knöpfe aus der festen Liste ClaudeActions.VorfrageKnoepfe und nur in der passenden Art
        // (erster Klick eines Zwei-Klick-Knopfs bzw. Knopf, der nur die Rückfrage öffnet) – sonst wird wie immer gefragt
        var vorfrageKnopf = c is MenuItem { Tag: OsSpiegel vs } ? vs.Knopf : c;
        var vorfrage = PlattenZielVon(vorfrageKnopf) is { Vorfrage: true } vi && ClaudeActions.VorfrageErlaubt(vorfrageKnopf.Name, vi.ZweiKlick);
        // T-0808: Knopf mit Wirkung auf der Platte (zentrale Liste) – immer fragen, mit der Wirkung in Alltagswörtern („Claude möchte … löschen – erlauben?“)
        var sechs = Programs.TryGetValue(CurrentView, out var ks) && ks.KiDarfSichern; // T-0824m: dort zählt der Befehl hinter Spiegel, Überlauf-Kopie und Hauptschritt
        var platte = vorfrage ? null : PlatteJetzt(sechs ? BefehlsKennung(c, name) : name, run) // T-0813: Speichern unter / Export über eine vorhandene Datei – nennt Ort und Namen
            ?? (ClaudeActions.DiskEffectText(name) is not null ? CodeTreeConsentText(name) : null) // T-0810 Korrektur 1 (M1): Dateibaum nennt die tatsächliche Menge
            ?? ClaudeActions.DiskEffectText(name)
            ?? (c is MenuItem { Tag: OsSpiegel sp } ? ClaudeActions.DiskEffectText(sp.Knopf.Name) : null); // T-0808 Korrektur S4: Spiegel im Systemmenü wirkt wie sein Knopf
        if (platte is not null) what = $"{platte}{PlatteBetrifft(name, c)} (Knopf „{BridgeLabel(c)}“)";
        // T-0808 Korrektur M1: Menüeintrag ohne festen Namen – nicht prüfbar, ob er Dateien ändert, deshalb immer nachfragen
        var unbenannt = platte is null && c is MenuItem && string.IsNullOrEmpty(name); // T-0808 Korrektur M1: nicht prüfbar – immer fragen, allgemeiner Kartentext (H1, Runde 2)
        if (unbenannt) what = $"den Menüeintrag „{BridgeLabel(c)}“ drücken (er hat keine feste Kennung, Trendo kann seine Wirkung nicht prüfen)";
        if ((_core.Approvals.Pending().Count > 0 || platte is not null || unbenannt || (!vorfrage && ClaudeActions.NeedsConsent(BridgeLabel(c), name, BridgeDoc(run) is not null)))) return new(null, what, platte is not null);
        return default;
    }

    /// <summary>T-0824m: Ergebnis der Prüfung vor einem Werkzeug: abgelehnt, Frage an die Person (mit Plattenwirkung) oder nichts davon (frei).</summary>
    readonly record struct BridgeFrage(McpResult? Nein, string? Text = null, bool Platte = false);
    /// <summary>T-0824m: Was zu genau einem Werkzeugaufruf gehört: die Frage, zu der die Person Ja gesagt hat, das Element dazu und was nach dem überwachten Schritt noch kommt.</summary>
    sealed class BridgeAufruf { public string? Ja; public Control? Ziel; public Func<Task<McpResult>>? Danach; }
    readonly AsyncLocal<BridgeAufruf?> _bridgeAufruf = new();
    /// <summary>T-0824m: &gt; 0, solange eine Zustimmungskarte für ein Werkzeug offen ist. Fokuswechsel der Person zählen dann wie in einem Schritt.</summary>
    int _kiFrage;

    /// <summary>Das Element auf der Seite. Nach einem Ja gilt nur das Element, zu dem gefragt wurde, nie ein anderes gleichen Namens: „zt-del-0“ kann inzwischen eine andere Zeile sein.
    /// Wurde die Seite bei offener Karte neu aufgebaut, lehnt Trendo bei Feldern und bei Knöpfen mit Nummer oder ohne Namen ab.</summary>
    Control? BridgeZiel(string target, bool knopf)
    {
        var jetzt = BridgeFind(target); if (_bridgeAufruf.Value?.Ziel is not { } gefragt || ReferenceEquals(jetzt, gefragt)) return jetzt;
        if (!knopf || jetzt is not null && (gefragt.Name is not { Length: > 0 } n || n.Any(char.IsAsciiDigit))) throw new ArgumentException("Inzwischen hat sich die Seite geändert. Es wurde nichts ausgeführt. Lies die Seite neu.");
        return gefragt;
    }

    /// <summary>T-0824m: Muss die Person vor diesem Werkzeug gefragt werden? Ändert nichts. Läuft vor dem überwachten Schritt (dort wird gefragt) und im Schritt noch einmal.</summary>
    BridgeFrage BridgeVorfrage(BridgeRun run, string tool, JsonObject a)
    {
        switch (tool)
        {
            case "feld_setzen" or "auswaehlen" or "klicken" when BridgeZiel(Need(a, "ziel"), tool == "klicken") is { } c && (tool != "auswaehlen" || c is SelectingItemsControl):
                var label = c is Button bt ? ButtonText(bt) : c is MenuItem mi ? MenuLabel(mi) : ""; // T-0800 K1: saubere Beschriftung, sonst greift die Zustimmung nicht
                return BridgeControlGuard(run, c, tool == "klicken" ? $"„{label}“ im Programm drücken" : $"„{BridgeLabel(c)}“ {(tool == "feld_setzen" ? "ausfüllen" : "auswählen")}");
            case "befehl" when BridgeSpec(run, a).Ribbon.SelectMany(g => g.Cmds).FirstOrDefault(x => x.Name == Need(a, "name") || x.Label.Equals(Need(a, "name"), StringComparison.OrdinalIgnoreCase)) is { NurPerson: false } cmd:
                return _core.Approvals.Pending().Count > 0 || ClaudeActions.NeedsConsent(cmd.Label, cmd.Name, true) ? new(null, $"„{cmd.Label}“ ausführen") : default;
            case "speichern" when BridgeSpec(run, a) is { KiDarfSichern: true } spec && ProgramActive(spec.Key) is { } d:
                return new(null, SpeicherFrage(spec, d, run), true);
            default: return default;
        }
    }

    /// <summary>T-0824m: In den Studios mit <see cref="ProgramSpec.KiDarfSichern"/> fragt jedes Speichern durch Claude (Werkzeug, Knopf, Menü, Plan), wenn eine vorhandene Datei ersetzt würde.
    /// Ohne Frage: noch keine Datei da, von Claude in diesem Lauf angelegt oder von Trendo selbst für dieses Dokument angelegt (automatisches Speichern).</summary>
    string? SpeicherFrage(ProgramSpec spec, ProgramDocument d, BridgeRun? run) =>
        spec.KiDarfSichern && d.Path is { } da && File.Exists(da) && run?.Angelegt.Contains(da) != true && !_progAutoNamed.Contains(d.Id) ? $"„{Path.GetFileName(da)}“ speichern – die vorhandene Datei wird ersetzt" : null;

    /// <summary>Im überwachten Schritt: Gilt das Ja noch? Eine andere Frage als die bestätigte (Ziel, Titel oder Auswahl hat sich geändert) führt zur Ablehnung.</summary>
    McpResult? BridgeBestaetigt(BridgeFrage f) => f.Nein ?? (f.Text is null || f.Text == _bridgeAufruf.Value?.Ja ? null : McpResult.Fail("Inzwischen hat sich geändert, was betroffen ist. Es wurde nichts ausgeführt."));

    /// <summary>T-0824m: Rückfrage vor dem überwachten Schritt. Was die Person bei offener Karte tut, ist ihre Arbeit und wird nie mit Claudes Schritt zurückgenommen.</summary>
    async Task<McpResult?> BridgeVorher(BridgeRun run, string tool, JsonObject a)
    {
        var f = BridgeVorfrage(run, tool, a); if (f.Nein is not null || f.Text is null) return f.Nein;
        var ruf = _bridgeAufruf.Value!; if (a["ziel"].AsText() is { Length: > 0 } ziel) ruf.Ziel = BridgeFind(ziel);
        var seite = CurrentView; var key = ProgramTools.Contains(tool) ? BridgeSpec(run, a).Key : Programs.ContainsKey(seite) ? seite : null; var doc = key is null ? null : ProgramActive(key);
        var start = FocusMarkOf(FocusManager?.GetFocusedElement() as Control); if (!KiActing && _kiFrage == 0) _kiUserFocus = null; KiWatchFocus(); _kiFrage++; bool ja;
        try { ja = await BridgeConsent(run, f.Text, f.Platte); }
        finally { _kiFrage--; var mine = _kiUserFocus; if (!KiActing) _kiUserFocus = null; KiGiveBackFocus(mine, start); }
        if (!ja) return McpResult.Fail(tool == "speichern" ? "Nicht bestätigt: Die vorhandene Datei bleibt, wie sie ist." : "Nicht bestätigt: Der Nutzer möchte das nicht.");
        if (_core.Approvals.Halted) return McpResult.Fail("Nicht bestätigt: Der Not-Stopp ist aktiv. " + _core.Approvals.HaltReason);
        if (key is not null && ProgramActive(key) != doc) return McpResult.Fail("Inzwischen ist ein anderes Dokument offen. Es wurde nichts " + (tool == "speichern" ? "gespeichert." : "ausgeführt."));
        if (!ProgramTools.Contains(tool) && CurrentView != seite) return McpResult.Fail("Inzwischen ist eine andere Seite offen. Es wurde nichts ausgeführt.");
        if (ProgramTools.Contains(tool)) a["programm"] = key; // das Ja gilt für das Programm aus der Frage, auch wenn inzwischen ein anderes offen ist
        ruf.Ja = f.Text; return null;
    }

    /// <summary>T-0824m: Was die Person gerade tippt, gehört ihr. Vor Claudes Schritt übernimmt das Programm den Text, danach steht der Fokus wieder im Feld.</summary>
    async Task BridgeTextDerPerson()
    {
        if (FocusManager?.GetFocusedElement() is not TextBox tb || InsideClaude(tb) || !Programs.TryGetValue(CurrentView, out var s) || s.KiLocked.Count == 0 && s.KiCheck is null) return;
        var mark = FocusMarkOf(tb); await BridgeFlushFields(); KiGiveBackFocus(null, mark);
    }

    /// <summary>T-0824m: Antworten aus den Studios mit <see cref="ProgramSpec.KiDarfSichern"/> nennen Datei und Ordner, nie den vollen Pfad (Meldung, Status, Texte, Fehler; auch im JSON).</summary>
    McpResult BridgeOhnePfad(BridgeRun run, McpResult r)
    {
        var specs = new[] { BridgeKey(run), CurrentView }.OfType<string>().Distinct().Select(k => Programs.GetValueOrDefault(k)).OfType<ProgramSpec>().Where(s => s.KiDarfSichern).ToList(); if (specs.Count == 0) return r;
        var orte = specs.SelectMany(s => ProgramDocs(s.Key).Select(d => d.Path is { } p ? Path.GetDirectoryName(Path.GetFullPath(p)) : null).Append(WorkFolder(s.Folder))).Concat([run.Folder, _core.DataRoot, Path.GetTempPath(), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)]);
        var t = r.Text;
        foreach (var o in orte.OfType<string>().Where(o => o.Length > 0).Select(o => Path.TrimEndingDirectorySeparator(Path.GetFullPath(o))).Where(o => Path.GetFileName(o).Length > 0).Distinct().OrderByDescending(o => o.Length).ToList())
        {
            static string Json(string x) => System.Text.Json.JsonSerializer.Serialize(x)[1..^1];
            var kurz = string.Equals(o, Path.TrimEndingDirectorySeparator(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), StringComparison.OrdinalIgnoreCase) ? "…" : Path.GetFileName(o); // der Benutzername ist kein Ordnername für Claude
            t = t.Replace(Json(o), Json(kurz), StringComparison.OrdinalIgnoreCase).Replace(o, kurz, StringComparison.OrdinalIgnoreCase);
        }
        return t == r.Text ? r : r with { Text = t };
    }

    /// <summary>Darf ein Plan aus [[trendo:…]]-Zeilen ohne Klick laufen? Es gelten dieselben Regeln wie für die Werkzeuge.</summary>
    internal bool ClaudePlanSafe(string page, ClaudeActions.Page state, IReadOnlyList<ClaudeActions.Step> steps)
    {
        if (_core.Approvals.Halted || _core.Approvals.Pending().Count > 0 || ClaudeBlockedPages.Contains(page) || ClaudeSensitivePages.Contains(page)) return false;
        var undoable = Programs.ContainsKey(page) && ProgramActive(page) is not null;
        var root = ActivePageRoot;
        bool Spiegel(string target) => root is not null && PageControls(root).OfType<MenuItem>().Any(m => m.Name == target && m.Tag is OsSpiegel sp && ClaudeActions.DiskEffect(sp.Knopf.Name)); // T-0808 Korrektur S4
        Control? Ziel(string target) => root is null ? null : PageControls(root).FirstOrDefault(c => c.Name == target && !InsideClaude(c));
        return steps.All(s => ClaudeNurPerson(page, Ziel(s.Target), s.Target) is null // T-0821i (Befund 1)
            && !ClaudeActions.StepRisky(s, state) && !ClaudeActions.NeedsConsent(ClaudeActions.Describe(s, state), s.Target, undoable) && !Spiegel(s.Target) && PlatteJetzt(s.Target, page) is null // T-0813
            && !s.Target.StartsWith("claude-", StringComparison.Ordinal) && !s.Target.StartsWith("ki-cloud-use-", StringComparison.Ordinal));
    }

    /// <summary>T-0814: Was ein Knopf mit Plattenwirkung betrifft (Datei, Ordner, Fall, Stimme, Gerät …) in Alltagswörtern – beim Aufbau der Seite mitgegeben,
    /// gelesen erst beim Klick (Felder können sich bis dahin ändern). <c>Vorfrage</c>: der Knopf öffnet nur die eigene Rückfrage der Seite bzw. macht sich scharf.
    /// Das ist kein zweiter Zustimmungsweg: gefragt wird weiter über <see cref="ClaudeActions.PlattenKnoepfe"/> und die Zustimmungskarte.</summary>
    internal sealed record PlattenZielInfo(Func<string?>? Ziel, bool Vorfrage, bool ZweiKlick = false);
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, PlattenZielInfo> PlattenZiele = new();
    internal static T PlatteZiel<T>(T c, Func<string?> ziel) where T : Control { PlattenZiele.AddOrUpdate(c, new(ziel, false)); return c; }
    internal static T PlatteZiel<T>(T c, string? ziel) where T : Control => PlatteZiel(c, () => ziel);
    /// <summary>T-0814: Knopf ohne eigene Plattenwirkung – er öffnet nur die Rückfrage der Seite bzw. macht sich scharf; die Karte kommt beim wirkenden Knopf.</summary>
    internal static T PlatteVorfrage<T>(T c) where T : Control { PlattenZiele.AddOrUpdate(c, new(null, true, false)); return c; }
    /// <summary>T-0814: Knopf mit zwei Klicks (erster macht scharf, zweiter wirkt) – scharf: Ziel für die Karte; sonst Vorfrage ohne eigene Karte.</summary>
    internal static T PlatteScharf<T>(T c, bool scharf, string? ziel) where T : Control { if (scharf) PlatteZiel(c, ziel); else PlattenZiele.AddOrUpdate(c, new(null, true, true)); return c; }
    internal static PlattenZielInfo? PlattenZielVon(Control? c) => c is not null && PlattenZiele.TryGetValue(c, out var z) ? z : null;

    /// <summary>T-0813 Punkt 3: Die Zustimmungskarte nennt, welche Datei bzw. welcher Eintrag betroffen ist – für die Knöpfe, deren Ziel die Seite gerade zeigt
    /// (Auswahl, geöffnetes Foto, Seite, Lied, eingetragener Ort). Ohne erkennbares Ziel bleibt es bei der Wirkung aus der Liste.
    /// T-0814: Knöpfe, die ihr Ziel beim Aufbau mitbekommen (<see cref="PlatteZiel{T}"/>, z. B. Fall, Stimme, Gerät, TV-Quelle, Seite), nennen es zuerst.</summary>
    string PlatteBetrifft(string? name, Control? c = null)
    {
        if (PlattenZielVon(c is MenuItem { Tag: OsSpiegel sp } ? sp.Knopf : c)?.Ziel?.Invoke() is { Length: > 0 } z) return " – betrifft: " + z;
        var n = name is null ? "" : name.StartsWith("menu-", StringComparison.Ordinal) ? name[5..] : name;
        // Pfadfelder sind außerhalb von „Professionell“ ausgeblendet (die Person wählt per Dateiauswahl) – der gewählte Ort steht trotzdem im Feld
        string? Feld(string f) => (ActivePageRoot is { } r ? PageControls(r).OfType<TextBox>().FirstOrDefault(t => t.Name == f) : null)?.Text?.Trim().Trim('"') is { Length: > 0 } t ? t : null;
        var ziel = n switch
        {
            "disk-trash-yes" => _diskSel?.Path,
            "photo-trash-yes" => _photoOpen is { } p ? Path.GetFileName(p) : null,
            "nb-del" or "nb-rename" => _nbPage is { } pg ? $"{pg}“ im Abschnitt „{_nbSec}" : null,
            "wissen-del" => _wikiId is { } wid ? Wissen.Get(wid)?.Title : null,
            "backup-one-yes" => BackupFile,
            "ms-delete" => _msSel is { } sid ? Songs.Get(sid)?.Title : null,
            "q-add" => Feld("q-file"),
            "dlsort-apply" => Feld("dlsort-folder"),
            _ => null,
        };
        return ziel is { Length: > 0 } ? $" – betrifft „{ziel}“" : "";
    }

    /// <summary>T-0813: Plattenwirkung, die vom Zustand der Seite abhängt – dieselbe Zustimmung (Karte bzw. Plan-Karte), aber mit Ort und Namen in Alltagswörtern.
    /// <list type="bullet">
    /// <item>„Speichern unter“ der Programme mit eingetipptem Ort (<c>prog-saveas</c>, steht auch in der Liste): das Feld liegt im Aufklapp-Menü und ist kein
    /// schreibgeschütztes Pfadfeld. Pfadfelder auf den Seiten (z. B. Editor <c>ed-path</c>) sind schreibgeschützt – den Ort wählt dort die Person in der Dateiauswahl.</item>
    /// <item>„Exportieren“ (<c>prog-export-*</c>), schreibt immer unter freiem Namen (T-0825d), ersetzt also nichts und fragt nicht. Gefragt wird nur, falls eine der wirklichen Zieldateien doch schon da wäre.</item>
    /// </list>
    /// Bewusste Ausnahme: „Speichern“ der eigenen offenen Datei (Editor, Programme, Werkzeug „speichern“) fragt nicht – wie das Autospeichern.</summary>
    /// <summary>T-0813 Korrektur 4 (S1): dieselbe Datei nach echtem Endpfad (Junctions, Kurznamen, „..\“, Groß-/Kleinschreibung unter Windows).</summary>
    internal static bool EdGleicheDatei(string a, string b) => string.Equals(FinalPath(a), FinalPath(b), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    internal string? PlatteJetzt(string? name, string? page = null) => PlatteJetzt(name, null, page);
    string? PlatteJetzt(string? name, BridgeRun? run, string? page = null)
    {
        page ??= CurrentView; // T-0813 Korrektur 1 (S2): Plan-Weg übergibt seine Seite
        if (string.IsNullOrEmpty(name)) return null;
        var n = name.StartsWith("menu-", StringComparison.Ordinal) ? name[5..] : name;
        string Ort(string full, string what, string ersetzt)
        {
            var file = Path.GetFileName(full); var dir = Path.GetDirectoryName(full) ?? "";
            return File.Exists(full) ? $"{what} als „{file}“ im Ordner „{dir}“ speichern – die vorhandene Datei „{file}“ wird {ersetzt}"
                : $"{what} als neue Datei „{file}“ im Ordner „{dir}“ anlegen";
        }
        string? Typed(string field) => (BridgeFind(field) as TextBox)?.Text?.Trim().Trim('"') is { Length: > 0 } t ? t : null;
        try
        {
            string? EdPfad() => (ActivePageRoot is { } er ? PageControls(er).OfType<TextBox>().FirstOrDefault(t => t.Name == "ed-path") : null)?.Text?.Trim().Trim('"') is { Length: > 0 } et ? et : null; // Pfadfeld ist außerhalb von Profi ausgeblendet
            // T-0813 Korrektur 1 (M2): Editor – „Speichern“/„Speichern unter“ fragt, wenn Claude den Text geändert hat (keine Versionen, die alte Fassung wäre weg).
            // Speichern ohne Änderung durch Claude bleibt ohne Rückfrage (eigene offene Datei der Person, wie bisher).
            // T-0813 Korrektur 4 (S1): Schreibt der Editor an einen ANDEREN, vorhandenen Ort als seine offene Datei (Speichern unter, Speichern einer unbenannten Datei),
            // fragt die Karte immer – unabhängig davon, ob Claude den Text geändert hat. „Eigene Datei“ nur, wenn der echte Endpfad (Junction, Kurzname, Groß/klein, ..\) gleich ist.
            if (n is "ed-save" or "ed-saveas" && page == "editor" && EdCur is { } ed && (n == "ed-save" ? ed.Path ?? EdPfad() : EdPfad()) is { } edZiel)
            {
                var edFull = Path.GetFullPath(edZiel);
                var fremd = !(ed.Path is { } edEigen && EdGleicheDatei(edEigen, edFull)) && File.Exists(edFull);
                if (ed is { KiGeaendert: true, Ungespeichert: true })
                    return Ort(edFull, "den Text (Inhalt oder Format), den Claude geändert hat,", "ersetzt (der Editor hebt keine alte Fassung auf)");
                if (fremd) return Ort(edFull, "den Text aus dem Editor", "ersetzt (der Editor hebt keine alte Fassung auf)");
                return null;
            }
            if (!Programs.TryGetValue(page, out var spec) || ProgramActive(page) is not { } d) return null;
            if (n is "prog-save" or "prog-save-now") return SpeicherFrage(spec, d, run); // T-0824m
            if (n == "prog-saveas")
                return Typed("prog-saveas-path") is { } p ? Ort(ProgramDocument.TargetOf(Path.GetFullPath(ProgramSaveTargetOf(spec, d, p))), "das Dokument", "ersetzt (die alte Fassung wird aufgehoben)") : ClaudeActions.DiskEffectText(n);
            // T-0813 Korrektur 1 (S1): alle Dateien, die der Export wirklich schreibt (z. B. „Titel – Kochbuch.pdf“, OBJ mit .mtl), nicht nur Titel + Endung
            if (n.StartsWith("prog-export-", StringComparison.Ordinal) && spec.Exports.FirstOrDefault(x => "prog-export-" + x.Name == n) is { } x
                && ProgramExportZiele(spec, d, x).Where(File.Exists).ToList() is { Count: > 0 } da)
            {
                var namen = string.Join(", ", da.Select(f => $"„{Path.GetFileName(f)}“"));
                return da.Count == 1 ? $"die Exportdatei {namen} im Ordner „{Path.GetDirectoryName(da[0])}“ neu schreiben – die vorhandene Datei {namen} wird überschrieben"
                    : $"die Exportdateien {namen} im Ordner „{Path.GetDirectoryName(da[0])}“ neu schreiben – die vorhandenen Dateien {namen} werden überschrieben";
            }
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException or System.Security.SecurityException) { return ClaudeActions.DiskEffectText(n) ?? "eine Datei an einem eingetippten Ort speichern"; } // ungültiger Ort: lieber fragen
        return null;
    }

    /// <summary>Darf Claude diese Seite anfassen? null heißt ja, sonst der Grund.</summary>
    async Task<McpResult?> BridgeGuard(BridgeRun run, string name, JsonObject a)
    {
        string page;
        if (PageTools.Contains(name)) page = name == "programm_oeffnen" ? a["programm"].AsText() ?? "" : CurrentView;
        else if (ProgramTools.Contains(name)) page = a["programm"].AsText() ?? BridgeKey(run) ?? CurrentView; // T-0821a Befund 7: dasselbe Ziel wie BridgeSpec
        else return null;
        if (ClaudeBlockedPages.Contains(page)) return McpResult.Fail("Diese Seite bedient nur der Nutzer selbst. Dort werden Freigaben erteilt.");
        if (!ClaudeSensitivePages.Contains(page) || run.Allowed.Contains(page)) return null;
        if (!await BridgeConsent(run, $"die Seite „{page}“ mit privaten Inhalten öffnen und lesen")) return McpResult.Fail("Nicht bestätigt: Der Nutzer möchte das nicht.");
        run.Allowed.Add(page);
        return null;
    }

    async Task<McpResult> BridgeUi(BridgeRun run, string name, Func<JsonObject, Task<McpResult>> body, JsonObject a)
    {
        // T-0784: Reihenfolge LocalOnly-Ablehnung (T-0782, kennt das Argument „programm“) → BridgeGuard → Stand merken → Werkzeug → Felder verlassen → AfterStep (T-0780).
        // Die Ablehnung schreibt ihre eigene Protokollzeile („claude.bruecke.lokal“) – keine zweite Zeile „claude.werkzeug · abgelehnt“.
        if (await _ui.InvokeAsync(() => BridgeLocalOnlyRefusal(run, name, a)) is { } localOnly) return localOnly;
        var result = await _ui.InvokeAsync(async () =>
        {
            if (_core.Approvals.Halted) return McpResult.Fail("Nicht bestätigt: Der Not-Stopp ist aktiv. " + _core.Approvals.HaltReason);
            // T-0780 (2./3. Gegenprüfung): jeder Claude-Schritt läuft durch den gemeinsamen Wächter (auch der Plan-Weg im Chat) – Vorab-Ablehnung, Stand merken,
            // Schritt, Felder verlassen, prüfen, bei Verstoß zurückrollen; auch wenn der Schritt mit einem Fehler endet
            try
            {
                if (await BridgeGuard(run, name, a) is { } refused) return refused; // Rückfragen/Zustimmung vor dem Merken – Eingaben der Person währenddessen zählen nicht als Claudes Schritt
                McpResult? res = null; var ruf = new BridgeAufruf(); _bridgeAufruf.Value = ruf;
                if (name != "programme")
                {
                    if (KiStepPreReject(BridgeKey(run)) is { } vorab) return McpResult.Fail("Zurückgenommen: " + vorab);
                    if (await BridgeVorher(run, name, a) is { } nein) return BridgeOhnePfad(run, nein); // T-0824m: gefragt wird vor dem überwachten Schritt
                    await BridgeTextDerPerson();
                }
                // T-0784: „programme“ (nur die Liste lesen) ist auch in Programmen nur mit lokaler KI erlaubt (BridgeLocalOnlyRefusal) – ohne Vorab-Ablehnung, ändert nichts
                string? why = null;
                if (name == "programme") res = await body(a); else why = await KiStepGuarded(BridgeKey(run), async () => res = await body(a));
                if (why is not null) return McpResult.Fail("Zurückgenommen: " + why);
                return BridgeOhnePfad(run, ruf.Danach is { } danach ? await danach() : res!);
            }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or FormatException or KeyNotFoundException or NullReferenceException or IndexOutOfRangeException)
            { return BridgeOhnePfad(run, McpResult.Fail(e.Message)); }
        });
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.werkzeug", name + (result.Error ? " · abgelehnt" : ""));
        return result;
    }

    Task Pump() => _ui.InvokeAsync(() => { }, DispatcherPriority.Background).GetTask();

    /// <summary>T-0780 (2. Gegenprüfung H1): Dokumente der Programme mit <see cref="ProgramSpec.KiLocked"/> oder <see cref="ProgramSpec.KiCheck"/> – Stand vor dem Claude-Schritt.</summary>
    List<(ProgramSpec Spec, ProgramDocument Doc, ProgramDocument.Mark Before)> BridgeSnapshot() =>
        [.. _progDocs.Where(p => Programs.TryGetValue(p.Key, out var s) && (s.KiLocked.Count > 0 || s.KiCheck is not null))
            .SelectMany(p => p.Value.Select(d => (Programs[p.Key], d, d.Remember())))];

    /// <summary>Getipptes übernehmen: Felder übernehmen beim Verlassen – ein Feld, das Claude gerade gefüllt hat, verliert den Fokus, damit die Prüfung den echten Stand sieht.</summary>
    async Task BridgeFlushFields()
    {
        if (FocusManager?.GetFocusedElement() is not TextBox tb) return;
        // T-0812 (H-b): ein Feld, in das die Person während des Schritts selbst geklickt hat, bleibt fokussiert – es ist ihr Feld, nicht Claudes
        if (_kiUserFocus?.El.TryGetTarget(out var own) == true && ReferenceEquals(own, tb)) return;
        // Fokus auf einen Knopf der Seite (wie ein Klick daneben) – das Feld meldet „verlassen“ und übernimmt den Wert
        var other = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(ActivePageRoot ?? (Control)this).OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled && b.Focusable);
        if (other is not null) other.Focus(); else Focus();
        await Pump();
        if (FocusManager?.GetFocusedElement() == tb && CurrentView is { Length: > 0 } v) { Show(v); await Pump(); } // notfalls neu zeichnen: Felder übernehmen beim Ablösen
    }

    /// <summary>Werte aller Felder mit gesperrtem Namen (jede Tiefe) – zum Vergleich vorher/nachher.</summary>
    static string LockedValues(JsonNode? n, IReadOnlyList<string> locked)
    {
        var sb = new System.Text.StringBuilder();
        void Walk(JsonNode? x, string path)
        {
            switch (x)
            {
                case JsonObject o: foreach (var (k, v) in o) { if (locked.Contains(k, StringComparer.OrdinalIgnoreCase)) sb.Append(path).Append('/').Append(k).Append('=').Append(v?.ToJsonString()).Append('\n'); else Walk(v, path + "/" + k); } break;
                case JsonArray a: for (var i = 0; i < a.Count; i++) Walk(a[i], path + "/" + i); break;
            }
        }
        Walk(n, "");
        return sb.ToString();
    }

    /// <summary>Nach dem Claude-Schritt: gesperrtes Feld geändert oder KiCheck findet einen Fehler → Dokument auf den Stand davor zurück (samt Rückgängig-Liste) und Fehler an Claude.</summary>
    /// <summary>T-0780 (3. Gegenprüfung): Vorab-Ablehnung eines KI-Schritts, bevor er läuft – klar abgegrenzte Stelle für weitere Regeln
    /// (z. B. T-0782: Programme, die nur lokale KI zulassen). null = Schritt darf laufen, sonst der Grund für die Person/Claude.</summary>
    string? KiStepPreReject(string? page) => LocalOnlyRefusal(page); // T-0784: T-0782 eingehängt – Programme nur mit lokaler KI lehnen jeden KI-Schritt ab

    /// <summary>T-0780 (3. Gegenprüfung): gemeinsamer Wächter für jeden KI-Schritt (MCP-Brücke und Plan-Weg im Chat): Vorab-Ablehnung → Stand der Dokumente mit KiLocked/KiCheck merken →
    /// Schritt → Felder verlassen (übernehmen) → prüfen; bei Verstoß Daten und Rückgängig-Liste zurück. Auch wenn der Schritt mit einem Fehler endet, wird geprüft und zurückgerollt
    /// (dann geht der Fehler weiter). Rückgabe null = in Ordnung, sonst der Grund.</summary>
    async Task<string?> KiStepGuarded(string? page, Func<Task> step)
    {
        if (KiStepPreReject(page) is { } no) return no;
        // T-0811 Korrektur 3 (M): Claudes Schritt ist gekennzeichnet (KiActing) – Baum-Aktionen verschieben den Tastaturfokus dann nicht. Den Fokus der Person
        // (z. B. ein Feld, in dem sie gerade tippt, oder der Editor) gibt es nach dem Schritt zurück – auch wenn Claude ein Feld gefüllt oder „Felder verlassen“ ihn bewegt hat.
        var outer = _kiActing++ == 0;
        if (outer) { _nurPersonGestoppt = null; _ciEigene.Clear(); } // T-0821i Nachtrag (Befund 4); T-0829f2: frühere Abrufe zählen in diesem Schritt nicht
        // T-0813 Korrektur 1 (M2) / Korrektur 2 (N2): ändert Claude den Text einer Editor-Datei, fragt ihr Speichern danach. Nach Datei (Pfad) statt nach Objekt –
        // Rückgängig/Wiederholen bauen die Editor-Dokumente neu (EdApply), auch das zählt als Änderung durch Claude.
        var edVorher = EdDocs.Select(x => (Key: EdKey(x), x.Text, x.Info)).ToList(); // T-0813 Korrektur 3 (M1): auch Kodierung, BOM, Zeilenende
        var userFocus = outer ? FocusMarkOf(FocusManager?.GetFocusedElement() as Control) : null;
        if (outer) { _kiUserFocus = null; KiWatchFocus(); } // T-0812 (H-b): eigene Fokuswechsel der Person während des Schritts
        try
        {
            var guarded = BridgeSnapshot();
            try { await step(); }
            catch
            {
                try { await BridgeFlushFields(); } catch (Exception e) when (e is not OutOfMemoryException) { }
                BridgeAfterStep(guarded);
                throw;
            }
            await BridgeFlushFields();
            if (BridgeAfterStep(guarded) is { } fail) return fail.Text.Replace("Zurückgenommen: ", "");
            return outer ? _nurPersonGestoppt : null; // T-0821i Nachtrag (Befund 4): eine Aktion „nur für die Person“ hat abgelehnt
        }
        finally
        {
            foreach (var ed in EdDocs)
                if (edVorher.FindIndex(v => v.Key == EdKey(ed)) is var i && (i < 0 ? ed.Text.Length > 0 : edVorher[i].Text != ed.Text || edVorher[i].Info != ed.Info)) ed.KiGeaendert = true;
            _kiActing--;
            if (outer) { var mine = _kiUserFocus; _kiUserFocus = null; KiGiveBackFocus(mine, userFocus); }
        }
    }

    /// <summary>T-0812 (H-b): Fokus, den die Person während eines Claude-Schritts selbst gesetzt hat (Maus, Tab, Pfeil) – er gilt danach, nicht der von vorher.</summary>
    FocusMark? _kiUserFocus;
    bool _kiFocusWatch;

    /// <summary>T-0812 (H-b): Einmal je Fenster – merkt sich während eines Claude-Schritts jeden Fokuswechsel, den die Person selbst auslöst. Claudes Schritte
    /// (Klick über die Brücke, Feld setzen, Felder verlassen) setzen den Fokus nie per Maus oder Tab, sie zählen hier also nicht.
    /// T-0812 Korrektur 1: Es zählen nur Wechsel unter <see cref="ActivePageRoot"/>. Achtung: Bei offenem Claude-Bereich ist das das Raster „claude-split“ (Seite + Claude-Bereich),
    /// dann zählen Zustimmungskarte und Chat mit. Das ist gewollt und geprüft: Ein Fokus auf der danach verschwundenen Karte fällt in <see cref="KiGiveBackFocus"/> auf den Start-Fokus zurück,
    /// ein Fokus im Chat bleibt erhalten (Gegenprüfung T-0812 Runde 2). Liegt der Chat je außerhalb dieser Wurzel, ist der Chat-Fall neu zu prüfen.</summary>
    void KiWatchFocus()
    {
        if (_kiFocusWatch) return;
        _kiFocusWatch = true;
        AddHandler(GotFocusEvent, (_, e) =>
        {
            if ((KiActing || _kiFrage > 0) && e.NavigationMethod is Avalonia.Input.NavigationMethod.Pointer or Avalonia.Input.NavigationMethod.Tab or Avalonia.Input.NavigationMethod.Directional
                && e.Source is Control c && OnActivePage(c))
                _kiUserFocus = FocusMarkOf(c);
        }, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>T-0812 Korrektur 1: Liegt das Element unter <see cref="ActivePageRoot"/> (bei offenem Claude-Bereich inklusive Chat und Karte, siehe <see cref="KiWatchFocus"/>)?</summary>
    bool OnActivePage(Control c) => ActivePageRoot is { } root && (ReferenceEquals(c, root) || Avalonia.VisualTree.VisualExtensions.GetVisualAncestors(c).Contains(root));

    /// <summary>T-0812: Fokus der Person nach einem Claude-Schritt zurückgeben – als Kette (Korrektur 1): erst der Fokus, den die Person während des Schritts selbst gesetzt hat
    /// (falls er noch im Fenster sichtbar und fokussierbar ist), sonst der Fokus vom Beginn des Schritts. Geht beides nicht (anderes Dokument, Element weg), behält kein Element der Seite
    /// den Fokus, das Claudes Schritt dorthin gelegt hat – so landet keine Taste der Person auf einem Knopf oder Feld, das sie nicht gewählt hat. War vorher nichts fokussiert, bleibt alles, wie es ist.</summary>
    void KiGiveBackFocus(FocusMark? mine, FocusMark? start)
    {
        if (mine is not null && FocusMarkGive(mine)) return;
        var m = start ?? mine;
        if (m is null || !ReferenceEquals(m, mine) && FocusMarkGive(m)) return;
        if (FocusManager?.GetFocusedElement() is Visual fe && ActivePageRoot is { } root && (ReferenceEquals(fe, root) || Avalonia.VisualTree.VisualExtensions.GetVisualAncestors(fe).Contains(root)))
            Focus(); // wie beim Verlassen der Felder: das Fenster selbst – kein Knopf, kein Feld
    }

    int _kiActing; // T-0811 Korrektur 3: > 0, solange ein Claude-Schritt läuft
    /// <summary>T-0811 Korrektur 3: Läuft gerade ein Claude-Schritt (MCP-Brücke oder Plan im Chat)? Dann ändert keine Baum-Aktion den Tastaturfokus.</summary>
    bool KiActing => _kiActing > 0;

    /// <summary>T-0780 (4. Gegenprüfung): die eine Prüfung eines KI-Ergebnisses gegen den Stand davor – für jedes Programm mit KiLocked oder KiCheck und auf jedem Weg
    /// (MCP-Brücke, Plan im Chat, Claudes .tdoc im Projektordner; später auch Brief und Code). null = in Ordnung, sonst der Grund.</summary>
    static string? KiDataProblem(ProgramSpec spec, JsonObject before, JsonObject after)
    {
        if (spec.KiLocked.Count > 0 && LockedValues(before, spec.KiLocked) != LockedValues(after, spec.KiLocked))
            return $"„{string.Join("“, „", spec.KiLocked)}“ legt die Person selbst fest – Claude ändert das nicht.";
        return spec.KiCheck?.Invoke(before, after);
    }

    /// <summary>T-0780 (4. Gegenprüfung): Wächter für Daten, die nicht über einen Schritt in Trendo kommen (Claudes .tdoc): Vorab-Ablehnung, dann <see cref="KiDataProblem"/>.</summary>
    string? KiDataGuard(string page, JsonObject before, JsonObject after) =>
        !Programs.TryGetValue(page, out var spec) || spec.KiLocked.Count == 0 && spec.KiCheck is null && KiStepPreReject(page) is null ? null
        : KiStepPreReject(page) ?? KiDataProblem(spec, before, after);

    McpResult? BridgeAfterStep(List<(ProgramSpec Spec, ProgramDocument Doc, ProgramDocument.Mark Before)> guarded)
    {
        foreach (var (spec, doc, before) in guarded)
        {
            var now = doc.Data.ToJsonString();
            if (now == before.Data) continue;
            var why = KiDataProblem(spec, JsonNode.Parse(before.Data)!.AsObject(), doc.Data);
            if (why is null) continue;
            doc.Rollback(before);
            if (_claudeChanges.TryGetValue(spec.Key, out var c) && c.DocId == doc.Id && c.Before.Data == before.Data) _claudeChanges.Remove(spec.Key);
            _core.Audit.Append(Principal.LocalOwner.Name, "claude.zurueckgerollt", $"{spec.Key} {why}");
            if (CurrentView == spec.Key) Show(spec.Key);
            return McpResult.Fail("Zurückgenommen: " + why);
        }
        return null;
    }

    string? BridgeKey(BridgeRun run) => run.Page is { } p && Programs.ContainsKey(p) ? p : Programs.ContainsKey(CurrentView) ? CurrentView : null;
    ProgramDocument? BridgeDoc(BridgeRun run) => BridgeKey(run) is { } k ? ProgramActive(k) : null;

    ProgramSpec BridgeSpec(BridgeRun run, JsonObject a)
    {
        var key = a["programm"].AsText() ?? BridgeKey(run) ?? throw new ArgumentException("Diese Seite hat kein Dokumentprogramm und keine Befehlsliste. Bediene sie mit „seite_lesen“, „feld_setzen“, „auswaehlen“ und „klicken“.");
        return Programs.TryGetValue(key, out var spec) ? spec : throw new ArgumentException("Dieses Programm gibt es nicht. Liste mit „programme“ abrufen.");
    }

    ProgramDocument BridgeOpenDoc(ProgramSpec spec)
    {
        EingabenUebernehmen(true); // T-0829a2: Claude sieht und ändert den Stand mit dem Text aus einem offenen Feld
        var doc = ProgramActive(spec.Key) ?? ProgramNew(spec.Key);
        if (CurrentView != spec.Key) Show(spec.Key);
        return doc;
    }

    Control? BridgeFind(string target)
    {
        if (ActivePageRoot is not { } root) return null;
        var all = PageControls(root).Where(c => c.IsVisible && !InsideClaude(c)).ToList();
        return all.FirstOrDefault(c => c.Name == target) ?? all.FirstOrDefault(c => BridgeLabel(c).Equals(target, StringComparison.OrdinalIgnoreCase));
    }

    static string BridgeLabel(Control c) => c switch
    {
        Button b => ButtonText(b),
        MenuItem m => MenuLabel(m), // T-0800 K1: nicht Header.ToString() („Avalonia.Controls.Grid“, „Lö_schen“)
        Expander ex => ex.Header as string ?? (ex.Header as TextBlock)?.Text ?? "", // T-0802
        TextBox t => t.PlaceholderText ?? Avalonia.Automation.AutomationProperties.GetName(t) ?? "",
        ContentControl cc when cc.Content is string s => s,
        _ => Avalonia.Automation.AutomationProperties.GetName(c) ?? "",
    };

    McpResult BridgePage(BridgeRun run)
    {
        if (ActivePageRoot is not { } root) return McpResult.Fail("Es ist gerade keine Seite offen.");
        if (BridgeZurueckhalten(run) is { } privat) return BridgeZurueckgehalten(privat); // T-0821i (Befund 2)
        var texts = new List<string>(); var items = new JsonArray();
        JsonObject Item(string kind, Control c) => new() { ["art"] = kind, ["name"] = c.Name, ["text"] = BridgeLabel(c), ["aktiv"] = c.IsEffectivelyEnabled };
        foreach (var c in PageControls(root).Where(c => c.IsVisible && !InsideClaude(c)))
            switch (c)
            {
                case TextBox t when t.PasswordChar != default || ClaudeActions.Secret(BridgeLabel(t), t.Name ?? ""): break;
                case TextBox t: { var o = Item("feld", t); o["wert"] = t.Text ?? ""; items.Add(o); break; }
                case Slider s: { var o = Item("regler", s); o["wert"] = s.Value; o["min"] = s.Minimum; o["max"] = s.Maximum; items.Add(o); break; }
                case NumericUpDown n: { var o = Item("zahl", n); o["wert"] = n.Value?.ToString(System.Globalization.CultureInfo.InvariantCulture); items.Add(o); break; }
                case MenuItem m when BridgeLabel(m).Length > 0: items.Add(Item("menue", m)); break;
                case Expander ex when ex.Name is { Length: > 0 }: { var o = Item("bereich", ex); o["wert"] = ex.IsExpanded ? "aufgeklappt" : "eingeklappt"; items.Add(o); break; } // T-0802: mit „klicken“ auf-/zuklappen
                case SelectingItemsControl l: { var o = Item("auswahl", l); o["wert"] = l.SelectedItem is { } si ? ItemText(si) : null; o["eintraege"] = new JsonArray(l.Items.Select(ItemText).Where(x => x.Length > 0).Take(200).Select(x => (JsonNode)x).ToArray()); items.Add(o); break; }
                case ToggleButton t: { var o = Item("schalter", t); o["wert"] = t.IsChecked == true; items.Add(o); break; }
                case Button b when !(b.Name ?? "").StartsWith("claude-", StringComparison.Ordinal) && b.Name is not ("btn-help" or "ki-menu") && BridgeLabel(b).Length > 0: items.Add(Item("knopf", b)); break;
                case TextBlock t when t.Text is { Length: >= 2 } s && !texts.Contains(s) && texts.Count < 400: texts.Add(s.Length > 400 ? s[..400] + " …" : s); break;
            }
        var key = BridgeKey(run);
        var result = new JsonObject
        {
            ["seite"] = CurrentView,
            ["dokument"] = BridgeDoc(run)?.Title,
            ["meldung"] = key is not null && _progMsg.TryGetValue(key, out var msg) ? msg : null,
            ["dateibaum"] = BridgeTreeMsg(), // T-0812 (Punkt 3): vor den Elementen – bei 800 Einträgen wird die Liste gekürzt, die Meldung des Baums bleibt lesbar
            ["elemente"] = items,
            ["texte"] = new JsonArray(texts.Select(x => (JsonNode)x).ToArray()),
        }.ToJsonString();
        return new McpResult(result.Length <= MaxToolText ? result : result[..MaxToolText] + " … (gekürzt, einzelne Daten mit dokument_lesen holen)");
    }

    McpResult BridgeDone(BridgeRun run)
    {
        if (BridgeZurueckhalten(run) is { } privat) return BridgeZurueckgehalten(privat); // T-0821i (Befund 2): Zustand nur von Seiten, die Claude sehen darf
        var key = BridgeKey(run); var doc = BridgeDoc(run);
        return new McpResult(new JsonObject
        {
            ["ok"] = true, ["seite"] = CurrentView,
            ["meldung"] = key is not null && _progMsg.TryGetValue(key, out var msg) ? msg : null,
            ["dateibaum"] = BridgeTreeMsg(),
            ["status"] = key is not null && doc is not null ? Programs[key].Status?.Invoke(doc) : null,
        }.ToJsonString());
    }

    /// <summary>T-0812 (Punkt 3): Meldung des Dateibaums im Code-Editor (dieselbe Zeile, die unter dem Baum steht) – der Code-Editor ist kein Programm und hat
    /// sonst keine „meldung“ für Claude; null = keine.</summary>
    string? BridgeTreeMsg() => CurrentView == CEK && _ctState.TryGetValue("ce", out var s) && s.Msg.Length > 0 ? s.Msg : null;

    McpResult BridgeShot()
    {
        if (ActivePageRoot is not { } page) return McpResult.Fail("Es ist gerade keine Seite offen.");
        var (w, h) = ((int)page.Bounds.Width, (int)page.Bounds.Height); // nur die geprüfte Seite, keine anderen offenen Fenster
        if (w <= 0 || h <= 0) return McpResult.Fail("Die Seite ist gerade nicht sichtbar.");
        try
        {
            using var full = new RenderTargetBitmap(new PixelSize(w, h));
            full.Render(page);
            using var ms = new MemoryStream();
            full.Save(ms);
            if (w <= 1400) return new McpResult("Das ist die offene Seite.", ms.ToArray());
            ms.Position = 0;
            using var decoded = new Bitmap(ms); // verkleinern geht nur aus einem geladenen Bild
            using var small = decoded.CreateScaledBitmap(new PixelSize(1400, h * 1400 / w));
            using var scaled = new MemoryStream();
            small.Save(scaled);
            return new McpResult("Das ist die offene Seite.", scaled.ToArray());
        }
        catch (Exception e) when (e is InvalidOperationException or NullReferenceException or NotSupportedException or ArgumentException) { return McpResult.Fail("Bildschirmfoto nicht möglich: " + e.Message); }
    }

    // ───────────── Nachfrage im Chat, nur bei Wirkung nach außen ─────────────
    TaskCompletionSource<bool>? _claudeConsent;

    /// <summary>Über die Freigabe-Prüfung des Systems: gilt einmal, läuft ab, steht im Protokoll und endet beim Not-Stopp.</summary>
    async Task<bool> BridgeConsent(BridgeRun run, string what, bool platte = false)
    {
        // B4/T-0707: freigeben darf nur die angemeldete Person mit Freigaberecht – Kinderprofil: sofort Nein, keine Rückfrage
        if (!CanApprove) { _core.Audit.Append(CurrentPrincipal.Name, "freigabe.nicht.erlaubt", "claude.programm " + CurrentView); return false; }
        var target = CurrentView;
        if (!await BridgeAsk(run, what, platte)) { _core.Audit.Append(CurrentPrincipal.Name, "freigabe.nein", "claude.programm " + target); return false; }
        // „Ja“ auf der sichtbaren Zustimmungskarte im Claude-Bereich = Rückfrage-Karte: Anfrage im Kern und Freigabe durch die Person (CurrentPrincipal)
        if (FreigabeAusRueckfrage(new Wirkung("claude.programm", target, what, "Claude möchte: " + what, "Ja")) is not { } id) return false;
        return _core.Approvals.Execute(id, "claude.programm", target, () => true);
    }

    async Task<bool> BridgeAsk(BridgeRun run, string what, bool platte = false)
    {
        if (ClaudeConsentOverride is { } o) return await o(what);
        if (run.Dock is not { } dock || !_chatUis.TryGetValue(dock, out var ui)) return false;
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); _claudeConsent = tcs;
        var card = ConsentCard(what, tcs, platte);
        ui.Log.Children.Add(card); ui.Scroll.ScrollToEnd();
        var finished = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromMinutes(15)));
        ui.Log.Children.Remove(card); _claudeConsent = null;
        return finished == tcs.Task && tcs.Task.Result;
    }

    Control ConsentCard(string what, TaskCompletionSource<bool> tcs, bool platte = false)
    {
        Button B(string name, string text, bool yes)
        {
            var b = new Button { Name = name, Content = text, FontSize = 12.5, Padding = new Thickness(12, 4), Margin = new Thickness(0, 4, 6, 0), Background = yes ? ClaudeAccent : Brushes.Transparent, Foreground = yes ? Brushes.White : ClaudeFg };
            b.Click += (_, _) => tcs.TrySetResult(yes);
            return b;
        }
        return Appear(CGlass(new StackPanel { Spacing = 6, Children = {
            new TextBlock { Name = "claude-consent-text", Text = platte ? $"⚠ Claude möchte {what} – erlauben? Das ändert Dateien auf deinem PC." : $"⚠ Claude möchte {what}. Das wirkt nach außen oder lässt sich nicht zurückholen.", Foreground = ClaudeFg, FontSize = 13.5, TextWrapping = TextWrapping.Wrap },
            new StackPanel { Orientation = Orientation.Horizontal, Children = { B("claude-consent-yes", "Ja, machen", true), B("claude-consent-no", "Nein", false) } } } }, name: "claude-consent"));
    }
}
