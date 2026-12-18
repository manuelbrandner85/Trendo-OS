using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0315: Programm, das der Assistent bedienen kann. <see cref="Begin"/> legt eine Arbeitskopie an – Vorschau und Plan laufen dort, erst „Übernehmen“ ändert das Original.</summary>
public interface IAssistTarget
{
    string Key { get; }
    string Title { get; }
    /// <summary>Fachrolle der KI für dieses Programm.</summary>
    string Role { get; }
    IReadOnlyList<AssistAction> Actions { get; }
    IAssistSession Begin();
    /// <summary>Hinweise aus dem Inhalt für Vorschläge („Spalte B hat Lücken – auffüllen?“).</summary>
    IEnumerable<AssistSuggestion> Hints();
    /// <summary>Letzten übernommenen Assistenten-Schritt zurücknehmen.</summary>
    bool Undo();
}

public interface IAssistSession
{
    void Run(AssistStep step);
    /// <summary>Wie die Arbeitskopie jetzt aussieht (null = keine Bildvorschau möglich).</summary>
    Control? Preview();
    bool Changed { get; }
    /// <summary>In das Original übernehmen – als ein rückgängig machbarer Schritt; Schritte mit Folgen laufen erst hier.</summary>
    void Apply(string label, IReadOnlyList<AssistStep> sideEffects);
    /// <summary>T-0774: Hinweis in der Vorschau, was erst bei „Ja, behalten“ entsteht (null = nichts).</summary>
    string? OnApply => null;
}

/// <summary>Programme der Programm-Hülle: Aktionen aus dem Menüband (ohne Ansicht, Abspielen, Bauen, Export), Arbeitskopie des Dokuments, Vorschau = echte Arbeitsfläche der Kopie.</summary>
public sealed partial class ProgramAssistTarget(ProgramSpec spec, ProgramDocument doc, Action<ProgramDocument, long, IReadOnlyList<string>>? produced = null, Func<string, string?>? setAside = null) : IAssistTarget
{
    static readonly string[] SkipGroups = ["Ansicht", "Datei", "Export", "Ausgabe", "Hilfe", "Werkzeug"];
    [GeneratedRegex(@"(play|run|export|build|zoom|fit|start$|end$|speed|reset|-v-|photo|2d3d|grid|dims|tiles|-100|open|save|print|import|close|share|send|claude)", RegexOptions.IgnoreCase)] private static partial Regex Risky(); // T-0707: KI-Befehle („… mit Claude“) sind Einstiege in die Kette, keine Schritte darin
    [GeneratedRegex(@"[^\p{L}\p{N} /-]")] private static partial Regex Symbols();

    public string Key => spec.Key;
    public string Title => spec.Title;
    public string Role => ($"Du bist erfahrene Fachkraft für „{spec.Title}“ in Trendo OS. {spec.Sentence} " + spec.KiHint).Trim();
    /// <summary>T-0774: zuerst die Fachaktionen des Programms (echte Datei), dann die Befehle des Menübands.</summary>
    public IReadOnlyList<AssistAction> Actions { get; } = [.. spec.KiActions.Select(k => k.Def), .. spec.Ribbon.Where(g => !SkipGroups.Contains(g.Group)).SelectMany(g => g.Cmds.Where(c => !Risky().IsMatch(c.Name) && !c.NoKi && !c.NurPerson)
        .Select(c => new AssistAction(c.Name, Symbols().Replace(c.Label, "").Trim() is { Length: > 0 } l ? l : c.Name, [.. Symbols().Replace(c.Label + " " + g.Group + " " + (c.Tip ?? ""), " ").Split(' ', StringSplitOptions.RemoveEmptyEntries)])))];

    public IAssistSession Begin() => new Session(spec, doc, produced, setAside);
    /// <summary>T-0774: Ist die Aktion eine Fachaktion, die erst bei „Ja, behalten“ eine Datei erzeugt?</summary>
    public bool Produces(string actionId) => spec.KiActions.Any(k => k.Def.Id == actionId);
    /// <summary>T-0774: Hat das Programm Fachaktionen, die Dateien erzeugen?</summary>
    public bool HasKiActions => spec.KiActions.Count > 0;
    /// <summary>T-0782: nur die KI auf diesem PC (siehe <see cref="ProgramSpec.KiLocalOnly"/>).</summary>
    public bool LocalOnly => spec.KiLocalOnly?.Invoke() == true;
    /// <summary>T-0782: Daten des Dokuments für die KI (<see cref="ProgramSpec.KiView"/>).</summary>
    public JsonObject KiData => spec.KiView?.Invoke(doc.Data) ?? doc.Data;
    /// <summary>T-0782: Text so, wie er angezeigt oder protokolliert werden darf (<see cref="ProgramSpec.KiShow"/>).</summary>
    public string Show(string text) => spec.KiShow is { } f ? f(doc, text) : text;
    /// <summary>T-0707: das offene Dokument (für den KI-Plan der einen Kette, <see cref="AssistChain"/>).</summary>
    public ProgramDocument Document => doc;
    public IEnumerable<AssistSuggestion> Hints() => [];
    /// <summary>T-0780 (Gegenprüfung H3): dieselbe Sperr-Prüfung für die Claude-Brücke – ein klar abgegrenzter Aufruf (Session.LockedField aus T-0779).</summary>
    internal static string? LockedFieldFor(IReadOnlyList<string> locked, string pfad, string wert) => Session.LockedField(locked, pfad, wert);
    public bool Undo() => doc.CanUndo && (doc.UndoLabel?.StartsWith("KI: ", StringComparison.Ordinal) ?? false) && doc.Undo();

    /// <summary>Vorschau-Lauf am echten Dokument mit Merken/Zurückrollen – so greifen auch Befehle, die das aktive Dokument direkt bearbeiten.
    /// Nach jedem Lauf steht das Original wieder exakt wie vorher (Daten und Rückgängig-Liste); erst „Übernehmen“ setzt das Ergebnis als einen Schritt.</summary>
    sealed class Session(ProgramSpec spec, ProgramDocument doc, Action<ProgramDocument, long, IReadOnlyList<string>>? produced, Func<string, string?>? setAside) : IAssistSession
    {
        readonly ProgramDocument.Mark _start = doc.Remember();
        string _after = doc.Data.ToJsonString();
        long _von = doc.Herkunft; // T-0825a: Herkunft von _after; das Dokument kann bis „Ja, behalten“ einen anderen Inhalt bekommen
        Control? _preview;
        /// <summary>T-0774: Fachaktionen, deren Datei erst bei „Ja, behalten“ entsteht.</summary>
        readonly List<ProgramKiAction> _produce = [];
        public void Run(AssistStep step)
        {
            // T-0774: Fachaktion des Programms – in der Vorschau nur vorbereiten (Einstellungen, Prüfung), die Datei entsteht beim Übernehmen
            var ki = spec.KiActions.FirstOrDefault(k => k.Def.Id == step.Action.Id);
            // T-0707: „dokument.setzen“ aus dem KI-Plan schreibt geprüften Inhalt an eine Stelle (dieselbe Prüfung wie bei der Claude-Brücke); sonst ein Befehl des Menübands
            var cmd = step.Action.Id == AssistChain.EditAction || ki is not null ? null : spec.Ribbon.SelectMany(g => g.Cmds).First(c => c.Name == step.Action.Id);
            // T-0774 (Gegenprüfung 1/2): höchstens EINE Fachaktion je Auftrag und nur als letzter Schritt – sonst liefe die Fachaktion auf einem anderen Stand
            // als dem, den Vorschau und Prüfung gezeigt haben (z. B. „1-2“, dann „4-5“ → zweimal 4–5; Werkzeug danach auf „Passwort“ umgestellt)
            if (_produce.Count > 0)
                throw new InvalidOperationException($"Nach „{_produce[0].Def.Label}“ darf in einem Auftrag nichts mehr folgen – die KI erzeugt je Auftrag höchstens eine neue Datei, als letzten Schritt. Bitte den Auftrag aufteilen.");
            // 2. Gegenprüfung H1: dieselbe Zerlegung wie CheckEdit/DocPath (Rand-Leerzeichen, Tabs, Groß/klein) – „ folder“ ist „folder“
            // T-0779 (Gegenprüfung M2): gesperrt ist ein Feld an jeder Stelle des Pfads („kurs/…/bloecke/0/bild“) und auch, wenn der geschriebene Wert es enthält
            // (ganzes „kurs“-Objekt mit „lernende“) – vorher zählte nur das erste Segment
            if (ki is null && cmd is null && spec.KiLocked.Count > 0 && LockedField(spec.KiLocked, step.Args.GetValueOrDefault("pfad") ?? "", step.Args.GetValueOrDefault("wert") ?? "") is { } field)
                throw new InvalidOperationException($"„{field}“ legst du selbst fest – die KI ändert das nicht.");
            // T-0782 (2. Gegenprüfung M6): Positivliste – nur ausdrücklich erlaubte Felder
            if (ki is null && cmd is null && spec.KiAllowed is { } allowed
                && !allowed.Contains(AssistChain.PathParts(AssistChain.NormalizePath(step.Args.GetValueOrDefault("pfad") ?? "")).FirstOrDefault() ?? "", StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("Das ändert die KI hier nicht – erlaubt sind nur: " + string.Join(", ", allowed) + ".");
            if (ki is null && cmd is null && spec.KiAllowedValue is { } valueCheck
                && valueCheck(AssistChain.PathParts(AssistChain.NormalizePath(step.Args.GetValueOrDefault("pfad") ?? "")).FirstOrDefault() ?? "", step.Args.GetValueOrDefault("wert") ?? "") is { } bad)
                throw new InvalidOperationException(bad);
            var before = doc.Remember();
            MainWindow.AssistQuiet++;
            try
            {
                doc.Rollback(before with { Data = _after, Von = _von }); // auf den bisherigen Vorschau-Stand setzen
                if (ki is not null) { ki.Prepare(doc, step.Args); _produce.Add(ki); }
                else if (cmd is null) doc.Edit(AssistChain.UndoPrefix + "Inhalt", d => AssistChain.ApplyEdit(d, step.Args.GetValueOrDefault("pfad") ?? "", step.Args.GetValueOrDefault("wert") ?? "", step.Args.ContainsKey(AssistChain.WertIstText)));
                else for (var i = 0; i < step.Times; i++) cmd.Run(doc);
                if (spec.KiCheck is { } check && check(JsonNode.Parse(_start.Data)!.AsObject(), doc.Data) is { } why) throw new InvalidOperationException(why); // T-0780: gemeinsame Prüfung jeder KI-Änderung
                _after = doc.Data.ToJsonString(); _von = doc.Herkunft;
                _preview = null;
            }
            finally { doc.Rollback(_start); MainWindow.AssistQuiet--; }
        }
        /// <summary>T-0779 M2: erstes gesperrtes Feld im Pfad (jede Stelle) oder als Schlüssel im geschriebenen JSON-Wert (jede Tiefe) – null, wenn nichts gesperrt ist.</summary>
        internal static string? LockedField(IReadOnlyList<string> locked, string pfad, string wert)
        {
            bool Is(string k) => locked.Contains(k.Trim(), StringComparer.OrdinalIgnoreCase);
            if (AssistChain.PathParts(AssistChain.NormalizePath(pfad)).FirstOrDefault(Is) is { } p) return p.Trim();
            JsonNode? node = null;
            try { if (wert.TrimStart().StartsWith('{') || wert.TrimStart().StartsWith('[')) node = JsonNode.Parse(wert); } catch (System.Text.Json.JsonException) { }
            string? Walk(JsonNode? n) => n switch
            {
                JsonObject o => o.Select(kv => Is(kv.Key) ? kv.Key : Walk(kv.Value)).FirstOrDefault(x => x is not null),
                JsonArray a => a.Select(Walk).FirstOrDefault(x => x is not null),
                _ => null,
            };
            return Walk(node);
        }

        public Control? Preview()
        {
            if (_preview is not null) return _preview;
            MainWindow.AssistQuiet++;
            try { doc.Rollback(_start with { Data = _after, Von = _von }); return _preview = spec.Workspace(doc); } // Bild im Ergebnis-Stand aufbauen …
            finally { doc.Rollback(_start); MainWindow.AssistQuiet--; } // … und sofort zurück
        }
        public bool Changed => _after != _start.Data || _produce.Count > 0;
        public string? OnApply => _produce.Count == 0 ? null : _produce[0].OnApplyNote ?? (_produce[0].MakesFile ? "Die neue Datei entsteht erst bei „Ja, behalten“ – das Original bleibt unverändert." : null); // T-0784: T-0780 OnApplyNote + T-0779 MakesFile
        public void Apply(string label, IReadOnlyList<AssistStep> sideEffects)
        {
            var mark = doc.Remember();
            Replace(JsonNode.Parse(_after)!.AsObject(), label, _von);
            if (_produce.Count == 0) return;
            // T-0774: die echte Fachaktion am echten Dokument (genau der Stand der Vorschau, sie ist der letzte Schritt); was sie dabei im Dokument ändert
            // (Ergebnisliste …), gehört zum selben KI-Schritt
            var k = _produce[0];
            var mine = new List<string>(); // nur Dateien, die die Fachaktion selbst angelegt hat – kein Durchsuchen von Ordnern
            IReadOnlyList<string> files;
            MainWindow.AssistQuiet++;
            try { files = k.Produce(doc, f => { var full = Path.GetFullPath(f); if (!mine.Contains(full, StringComparer.OrdinalIgnoreCase)) mine.Add(full); }); }
            catch
            {
                doc.Rollback(mark); // nichts halb übernehmen …
                foreach (var f in mine) if (File.Exists(f)) setAside?.Invoke(f); // … und die eigenen, schon geschriebenen Dateien beiseitelegen (nicht löschen)
                // 3. Gegenprüfung N-b: Ordner, die dieser Lauf selbst angelegt hat und die jetzt leer sind, wieder entfernen (nur leere, nie rekursiv)
                foreach (var dir in mine.Where(Directory.Exists).OrderByDescending(x => x.Length))
                    try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                throw;
            }
            finally { MainWindow.AssistQuiet--; }
            var final = doc.Data.ToJsonString(); var von = doc.Herkunft;
            doc.Rollback(mark);
            Replace(JsonNode.Parse(final)!.AsObject(), label, von); // genau EIN Rückgängig-Schritt „KI: …“
            produced?.Invoke(doc, doc.TopStep, files);
        }
        void Replace(JsonObject after, string label, long von) => doc.Edit(AssistChain.UndoPrefix + label, d => { d.Clear(); foreach (var (k, v) in after.ToList()) { after.Remove(k); d[k] = v; } }, von);
    }
}

public partial class MainWindow
{
    /// <summary>&gt; 0 während der Assistent Befehle für Vorschau/Übernehmen ausführt: Programme zeichnen dann nicht neu.</summary>
    public static int AssistQuiet;
    /// <summary>Eigene Anbindungen von Programmen außerhalb der Programm-Hülle (Seite → Ziel).</summary>
    readonly Dictionary<string, Func<IAssistTarget?>> _assistAdapters = new(StringComparer.OrdinalIgnoreCase);

    public IAssistTarget? AssistTargetFor(string? key)
    {
        if (key is null) return null;
        if (_assistAdapters.TryGetValue(key, out var f)) return f();
        if (Programs.TryGetValue(key, out var spec) && ProgramActive(key) is { } doc) return new ProgramAssistTarget(spec, doc, KiTrackFiles, KiSetAside); // T-0707: jedes Programm der Hülle – auch ohne passende Menüband-Befehle schreibt die KI über „dokument.setzen“
        return null;
    }

    /// <summary>Zustand eines laufenden Assistenten-Auftrags (je Fenster/Leiste einer).</summary>
    sealed class AssistRun(IAssistTarget target, AssistPlan plan, AssistPrefs prefs)
    {
        public IAssistTarget Target = target; public AssistPlan Plan = plan; public AssistPrefs Prefs = prefs;
        public IAssistSession? Session; public Control? Preview;
        public string Phase = "plan"; // plan → fragen → läuft → vorschau → fertig | fehler | verworfen
        public readonly List<string> StepState = []; public readonly List<string> Log = [];
        public bool Stop; public string Message = ""; public List<AssistSuggestion> Suggestions = [];
        public readonly HashSet<string> Remember = [];
        public ContentControl Host = new();
    }

    /// <summary>Neue Leiste einer Seite: laufenden Auftrag wieder anzeigen.</summary>
    void AssistAttach(string? key, ContentControl host)
    {
        if (key is null || !_assistByKey.TryGetValue(key, out var r) || r.Phase is "verworfen" && r.Message.Length == 0) return;
        _assistRuns.Remove(r.Host); r.Host = host; _assistRuns[host] = r;
        AssistRender(r, host);
    }

    readonly Dictionary<ContentControl, AssistRun> _assistRuns = [];
    /// <summary>Laufender Auftrag je Seite – überlebt das Neuzeichnen der Seite (neue Leiste übernimmt ihn).</summary>
    readonly Dictionary<string, AssistRun> _assistByKey = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Eingetippter Auftrag und Live-Zeile je Seite (überleben das Neuzeichnen).</summary>
    readonly Dictionary<string, (string Prompt, string Live)> _assistTyped = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Für Tests: Verzögerung zwischen den Schritten (sichtbares Abhaken).</summary>
    public static int AssistStepDelayMs { get; set; } = 140;
    /// <summary>Pause nach dem letzten Tastendruck bis zur Live-Vorschau.</summary>
    public static int AssistLiveDelayMs { get; set; } = 450;
    /// <summary>Für Tests: letzter Assistent-Lauf (Phase, Schritte, Meldung).</summary>
    public IReadOnlyList<string> AssistLog => _assistRuns.Values.LastOrDefault()?.Log ?? [];
    /// <summary>Für Tests und Fehlersuche: letzte Antwort der KI an den Assistenten (nur im Speicher, nie im Protokoll).</summary>
    public string? AssistLastKiAnswer { get; private set; }
    /// <summary>Für Tests: Programm des letzten Assistent-Laufs.</summary>
    public string? AssistLastKey => _assistRuns.Values.LastOrDefault()?.Target.Key;
    public (string Phase, IReadOnlyList<string> Steps, string Message)? AssistLast => _assistRuns.Values.LastOrDefault() is { } r ? (r.Phase, r.Plan.Steps.Select(s => s.Text).ToList(), r.Message) : null;

    /// <summary>Auftrag an das offene Programm: Plan ohne KI, sonst KI (Claude, wenn verbunden – sonst lokal) mit Rolle des Programms. False = nicht verstanden (dann übernimmt der Studio-Ablauf).</summary>
    async Task<bool> AssistStart(IAssistTarget t, string prompt, ContentControl host, AssistEntry entry = AssistEntry.Auftragszeile)
    {
        // T-0707: Kette – Auftrag prüfen, Rechte prüfen (Rbac, Not-Stopp), dann Plan
        AssistOrder order;
        try { order = AssistChain.Validate(t.Key, prompt, entry); }
        catch (ArgumentException e) { AssistNote(host, e.Message); return true; }
        if (AssistChain.RightsBlock(CurrentPrincipal, _core.Approvals) is { } denied) { AssistNote(host, denied); _core.Audit.Append(Principal.LocalOwner.Name, "assist.rechte", $"{t.Key} {denied}"); return true; }
        prompt = order.Prompt;
        var prefs = new AssistPrefs(_core.DataRoot, t.Key);
        var rules = AssistPlanner.Plan(prompt, t.Actions, prefs.Values);
        // T-0707: Fachaufgaben („Schreib den Anfang von Kapitel 1 …“) gehen zuerst an die KI – sonst greift der Regel-Planer ein einzelnes Wort („Kapitel“ → „Neues Kapitel“).
        // Kurze Befehle („Füge 3 Zeilen hinzu“) bleiben ohne KI; KI-Befehle aus dem Menüband sind immer Fachaufgaben. Antwortet keine KI, gilt der Regel-Plan wie bisher.
        var kiFirst = t is ProgramAssistTarget && (entry == AssistEntry.Programmbefehl || prompt.Split((char[])[' ', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Length >= AssistChain.KiFirstWords);
        var plan = kiFirst ? new AssistPlan { Prompt = prompt } : rules;
        var kiAnswered = false;
        if (!plan.Understood && !_core.Offline && prompt.Trim().Length > 3)
        {
            var role = t.Role + StudioTeams.Brief(ClaudeBelongs(t.Key) ? ClaudeStudioOf(t.Key) : null, prompt); // T-0630: das Team des Studios arbeitet ohne Auswahl mit
            // T-0707: eine KI für alle Einstiege – IntelligenceCore (Claude über das eigene Abo, wenn als Haupt-KI verbunden, sonst das beste Modell auf diesem PC aus T-0703).
            // Programme der Hülle bekommen die Daten des offenen Dokuments und die Aktion „dokument.setzen“: so landet eine Fachaufgabe direkt im Dokument.
            var system = t is ProgramAssistTarget pt ? AssistChain.KiPrompt(t.Title, t.Actions, role, SkillsFor(t.Key), pt.KiData) : AssistPlanner.KiPrompt(t.Title, t.Actions, role, SkillsFor(t.Key));
            AssistBusy(host, t.Title);
            // T-0782: Programme, die nur die KI auf diesem PC fragen dürfen (Nachhilfe, Kinderprofil) – derselbe Kern, auf lokale Quellen beschränkt
            var intel = t is ProgramAssistTarget { LocalOnly: true } ? AgentKi("lokal", out _) : Intel;
            var ki = await intel.AskAsync(new KiRequest(prompt, system, PreferredModel: KiModelName, UseKnowledge: false));
            kiAnswered = ki.Ok; AssistLastKiAnswer = ki.Text;
            // T-0707: kaputtes JSON (echter Fall mit qwen3:14b: eine schließende Klammer fehlte) – genau einmal nachfragen statt raten
            if (ki.Ok && t is ProgramAssistTarget && !AssistChain.FromKi(prompt, ki.Text, t.Actions).Understood && AssistChain.LooksLikePlan(ki.Text))
            {
                _core.Audit.Append(Principal.LocalOwner.Name, "assist.ki.nachfrage", t.Key);
                var again = await intel.AskAsync(new KiRequest(AssistChain.RepairPrompt, system, PreferredModel: KiModelName, History: [new KiMessage("user", prompt), new KiMessage("assistant", AssistChain.CleanAnswer(ki.Text))], UseKnowledge: false));
                if (again.Ok) { ki = again; AssistLastKiAnswer = ki.Text; }
            }
            if (ki.Ok) { var kp = t is ProgramAssistTarget ? AssistChain.FromKi(prompt, ki.Text, t.Actions) : AssistPlanner.FromKi(prompt, ki.Text, t.Actions); kp.Source = $"KI ({ki.Backend}{(ki.Model is { Length: > 0 } km ? ", " + km : "")})"; if (kp.Understood) plan = kp; }
            else { _assistKiError = AssistShow(t, ki.Text); _core.Audit.Append(Principal.LocalOwner.Name, "assist.ki.fehler", $"{t.Key} {AssistShow(t, ki.Text)}"); }
            if (!plan.Understood && ki.Ok) _core.Audit.Append(Principal.LocalOwner.Name, "assist.ki.ohneplan", $"{t.Key} antwort={ki.Text.Length} Zeichen");
            if (!plan.Understood) host.Content = null;
        }
        if (!plan.Understood && kiFirst && entry != AssistEntry.Programmbefehl && !kiAnswered) plan = rules; // nur ohne KI-Antwort – hat die KI geantwortet, aber nichts Brauchbares, rät der Regel-Planer nicht
        if (!plan.Understood) return false;
        var run = new AssistRun(t, plan, prefs) { Host = host };
        _assistRuns[host] = run; _assistByKey[t.Key] = run;
        _core.Audit.Append(Principal.LocalOwner.Name, "assist.plan", $"{t.Key} schritte={plan.Steps.Count} fragen={plan.Questions.Count} quelle={plan.Source} einstieg={entry}");
        await AssistAdvance(run, host);
        return true;
    }

    /// <summary>Hinweis auf Fachregeln (Skills, T-0317) – bis dahin leer.</summary>
    string? SkillsFor(string key) => SkillTextFor?.Invoke(key);
    public Func<string, string?>? SkillTextFor { get; set; }

    async Task AssistAdvance(AssistRun r, ContentControl host)
    {
        if (r.Plan.Questions.Count > 0) { r.Phase = "fragen"; AssistRender(r, host); return; }
        if (r.Plan.Steps.Count == 0) { r.Phase = "verworfen"; r.Message = "Nichts mehr zu tun."; AssistRender(r, host); return; }
        // T-0774 (2. Gegenprüfung N2): Bei Programmen mit Fachaktion (neue Datei) läuft ein Plan mit ausgelassenen oder unerlaubten Teilen gar nicht erst –
        // sonst entstünde z. B. eine Datei mit dem falschen Werkzeug, weil das genannte still weggefallen ist
        // 3. Gegenprüfung M-a: nur KI-Pläne – beim Regel-Planer (ohne KI) bleibt „Nicht verstanden und ausgelassen“ ein Hinweis, die Ausführung läuft weiter
        if (r.Plan.Unclear.Count > 0 && r.Plan.Source.StartsWith("KI", StringComparison.Ordinal) && r.Target is ProgramAssistTarget { HasKiActions: true })
        {
            r.Phase = "fehler"; r.Message = "Die KI hat etwas geplant, das es hier so nicht gibt: " + string.Join(" · ", r.Plan.Unclear) + ". Es wurde nichts ausgeführt – bitte den Auftrag genauer formulieren.";
            _core.Audit.Append(Principal.LocalOwner.Name, "assist.ki.unklar", $"{r.Target.Key} {r.Plan.Unclear.Count}");
            AssistRender(r, host); return;
        }
        r.Phase = "läuft"; r.StepState.Clear(); r.StepState.AddRange(r.Plan.Steps.Select(_ => "offen")); r.Log.Clear();
        r.Session = r.Target.Begin();
        AssistRender(r, host);
        for (var i = 0; i < r.Plan.Steps.Count; i++)
        {
            if (r.Stop) { r.Phase = "verworfen"; r.Message = "Gestoppt – nichts übernommen."; AssistRender(r, host); return; }
            var s = r.Plan.Steps[i];
            if (s.Action.SideEffect) { r.StepState[i] = "folgt"; r.Log.Add($"„{s.Text}“ wird erst beim Übernehmen ausgeführt."); continue; }
            r.StepState[i] = "läuft"; r.Log.Add($"Ich führe aus: {StepShown(r.Target, s)} …"); AssistRender(r, host);
            if (AssistStepDelayMs > 0) await Task.Delay(AssistStepDelayMs);
            try { r.Session.Run(s); r.StepState[i] = "fertig"; }
            catch (Exception ex) when (ex is not OutOfMemoryException) { r.StepState[i] = "fehler"; r.Phase = "fehler"; r.Message = $"„{StepShown(r.Target, s)}“ hat nicht geklappt: {ex.Message}"; AssistRender(r, host); return; }
        }
        try { r.Preview = r.Session.Preview(); } catch (Exception ex) when (ex is not OutOfMemoryException) { r.Preview = null; r.Log.Add("Keine Bildvorschau möglich: " + Trendo.Core.FriendlyError.Say(ex)); }
        r.Phase = "vorschau";
        r.Message = r.Session.Changed || r.Plan.HasSideEffects ? "So sieht es aus. Behalten?" + (r.Session.OnApply is { } later ? " " + later : "") : "Das ändert nichts am Dokument.";
        AssistRender(r, host);
    }

    static string AssistVerb(AssistStep s) => "führe aus: " + s.Text;
    /// <summary>T-0779 (M4): Fachaktion mit Dokument-Vorschau und langem Wert – Kurzform in Protokoll und Meldung (die volle Fassung steht aufklappbar beim Schritt); sonst der volle Text.</summary>
    static string StepShown(IAssistTarget t, AssistStep s) => t is ProgramAssistTarget pt && pt.Produces(s.Action.Id) && s.IsLong ? s.ShortText : s.Text;

    void AssistApply(AssistRun r, ContentControl host)
    {
        if (r.Session is null) return;
        var label = r.Plan.Prompt.Length > 48 ? r.Plan.Prompt[..48] + "…" : r.Plan.Prompt;
        try { r.Session.Apply(label, r.Plan.Steps.Where(s => s.Action.SideEffect).ToList()); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { r.Phase = "fehler"; r.Message = "Übernehmen hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex); AssistRender(r, host); return; }
        _core.Audit.Append(Principal.LocalOwner.Name, "assist.apply", $"{r.Target.Key} „{label}“");
        r.Phase = "fertig"; r.Message = "✓ Behalten. Rückgängig geht hier oder mit Strg+Z.";
        // T-0707: letzter Schritt der Kette – das Ergebnis steht in einer echten Datei (Speichern der Programm-Hülle; ohne automatisches Speichern und ohne Dateinamen: Notsicherung)
        if (r.Target is ProgramAssistTarget && Programs.ContainsKey(r.Target.Key) && ProgramActive(r.Target.Key) is { } saved)
            try
            {
                if (saved.Path is not null || AutoSaveDocs) r.Message = $"✓ Behalten und gespeichert: {Path.GetFileName(ProgramSave(r.Target.Key))}. Rückgängig geht hier oder mit Strg+Z.";
                else { DocBackup(saved); r.Message = "✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z."; }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { r.Message = "✓ Behalten – aber Speichern hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex); }
        r.Suggestions = AssistPlanner.Suggest(r.Plan.Steps.Select(s => s.Action), r.Target.Actions, r.Target.Hints()).ToList();
        var page = CurrentView; Show(page); // neue Leiste übernimmt das Panel (AssistAttach)
    }

    /// <summary>Panel wie in Claude Code: Plan mit Live-Haken, Protokoll, Rückfragen als Knöpfe, Vorschau, Übernehmen/Verwerfen, Vorschläge, gemerkte Vorlieben.</summary>
    /// <summary>T-0782: Text der Kette für Anzeige und Protokoll (Filter des Programms, z. B. Lösungen der Nachhilfe verdecken).</summary>
    static string AssistShow(IAssistTarget t, string text) => t is ProgramAssistTarget pt ? pt.Show(text) : text;

    void AssistRender(AssistRun r, ContentControl host)
    {
        host = r.Host;
        string F(string s) => AssistShow(r.Target, s);
        var sp = new StackPanel { Name = "assist-panel", Spacing = 6 };
        var head = new WrapPanel { Children = {
            new TextBlock { Text = $"Assistent · {r.Target.Title}", Foreground = Text, FontWeight = FontWeight.SemiBold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center },
            new TextBlock { Name = "assist-source", Text = $"   verstanden über: {r.Plan.Source}" + (r.Plan.Source == "Regeln" ? " (ohne KI)" : ""), Foreground = Muted, FontSize = 11, VerticalAlignment = VerticalAlignment.Center } } };
        // T-0830c: „Schließen“ steht oben rechts – unten fiel es bei langen Plänen und niedrigen Fenstern aus dem Bild
        if (r.Phase is "fertig" or "verworfen" or "fehler" or "fragen")
        {
            var zu = Act("assist-close", "Schließen", () => { _assistRuns.Remove(r.Host); _assistByKey.Remove(r.Target.Key); r.Host.Content = null; }); zu.VerticalAlignment = VerticalAlignment.Top; zu.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(zu, Avalonia.Controls.Dock.Right); sp.Children.Add(new DockPanel { Children = { zu, head } });
        }
        else sp.Children.Add(head);
        if (r.Plan.Note is { Length: > 0 } note) // T-0775: was die KI dazu schreibt (z. B. die Ideen mit Begründung) bleibt sichtbar
            sp.Children.Add(new TextBlock { Name = "assist-ki-note", Text = F(note), Foreground = Text, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) });
        for (var i = 0; i < r.Plan.Steps.Count; i++)
        {
            var st = i < r.StepState.Count ? r.StepState[i] : "offen";
            var (icon, col) = st switch { "fertig" => ("✓", "#4ADE80"), "läuft" => ("◐", "#60A5FA"), "fehler" => ("✗", "#F87171"), "folgt" => ("›", "#FACC15"), _ => ("○", "#94A3B8") };
            var s = r.Plan.Steps[i];
            // T-0779 (M4): Fachaktion mit Dokument-Vorschau und langem Wert (z. B. zwölf Fragen) – Kurzform, volle Fassung aufklappbar; sonst wie bisher der volle Text
            var shortOnly = StepShown(r.Target, s) != s.Text;
            Control line = new TextBlock { Name = $"assist-step-{i}-text", Text = F(shortOnly ? s.ShortText : s.Text) + (s.FromMemory.Count > 0 ? "  (gemerkt)" : "") + (s.Action.SideEffect ? "  – wirkt nach außen" : ""), Foreground = Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
            if (shortOnly)
                line = new StackPanel { Spacing = 2, Children = { line, new Expander { Name = $"assist-step-{i}-full", Header = "Ganz anzeigen", FontSize = 11.5,
                    Content = new ScrollViewer { MaxHeight = 220, Content = new SelectableTextBlock { Text = F(s.Text), Foreground = Text, FontSize = 12, TextWrapping = TextWrapping.Wrap } } } } };
            sp.Children.Add(new StackPanel { Name = $"assist-step-{i}", Orientation = Orientation.Horizontal, Spacing = 8, Children = {
                new TextBlock { Text = icon, Foreground = SchriftFarbe(col), FontSize = 14, Width = 16 }, line } });
        }
        if (r.Plan.Unclear.Count > 0) sp.Children.Add(P(F("Nicht verstanden und ausgelassen: " + string.Join(" · ", r.Plan.Unclear.Select(u => $"„{u}“"))), SchriftFarbe("#FACC15"), 11.5));
        if (r.Log.Count > 0) sp.Children.Add(new TextBlock { Name = "assist-log", Text = F(string.Join("\n", r.Log.TakeLast(3))), Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });

        // Rückfragen als Knöpfe
        var qi = 0;
        foreach (var q in r.Plan.Questions)
        {
            var qq = q; var idx = qi++;
            var row = new WrapPanel();
            var order = q.Options.Select((o, n) => (o, n)).OrderBy(x => x.n == q.Recommended ? 0 : 1).ThenBy(x => x.n).ToList();
            foreach (var (o, n) in order)
            {
                var opt = o;
                var b = Act($"assist-q-{idx}-{n}", n == q.Recommended && q.Options.Count > 1 ? opt + " (Empfohlen)" : opt, () => AssistAnswer(r, host, qq, opt), n == q.Recommended);
                b.Margin = new Thickness(0, 0, 6, 4); row.Children.Add(b);
            }
            if (q.AllowOther)
            {
                var other = new TextBox { Name = $"assist-q-{idx}-text", PlaceholderText = q.Options.Count == 0 ? "Deine Antwort …" : "Andere …", Width = 200, Margin = new Thickness(0, 0, 6, 4) };
                other.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) AssistAnswer(r, host, qq, other.Text ?? ""); };
                row.Children.Add(other);
                var ok = Act($"assist-q-{idx}-ok", "OK", () => AssistAnswer(r, host, qq, other.Text ?? "")); ok.Margin = new Thickness(0, 0, 6, 4); row.Children.Add(ok);
            }
            if (!q.Confirm && q.Param is not null)
            {
                var rem = new CheckBox { Name = $"assist-q-{idx}-remember", Content = "Immer so", Foreground = Muted, IsChecked = r.Remember.Contains(q.Id), Margin = new Thickness(4, 0, 0, 4) };
                rem.IsCheckedChanged += (_, _) => { if (rem.IsChecked == true) r.Remember.Add(qq.Id); else r.Remember.Remove(qq.Id); };
                row.Children.Add(rem);
            }
            sp.Children.Add(new Border { Name = $"assist-q-{idx}", Background = Brush.Parse(q.Confirm ? "#1AF5A524" : "#1AC9A227"), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8),
                Child = new StackPanel { Spacing = 6, Children = { new TextBlock { Text = F(q.Text), Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap }, row } } });
        }

        // Vorschau und Entscheidung
        if (r.Phase == "vorschau" && r.Preview is { } pv && (pv.Parent is not Decorator old || (old.Child = null) is null))
            sp.Children.Add(new Border { Name = "assist-preview", Height = 260, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), ClipToBounds = true, Background = TileBg,
                Child = new Viewbox { Stretch = Stretch.Uniform, Child = new Border { Width = 1100, Height = 650, Child = pv } } });
        var bar = new WrapPanel();
        void B(Control c) { c.Margin = new Thickness(0, 0, 6, 0); bar.Children.Add(c); }
        if (r.Phase == "läuft") B(Act("assist-stop", "Stopp", () => r.Stop = true));
        if (r.Phase == "vorschau")
        {
            var apply = Act("assist-apply", "Ja, behalten", () => AssistApply(r, host), true); apply.IsEnabled = r.Session?.Changed == true || r.Plan.HasSideEffects; B(apply);
            B(Act("assist-discard", "Nein", () => { r.Phase = "verworfen"; r.Message = "Verworfen – nichts geändert."; _core.Audit.Append(Principal.LocalOwner.Name, "assist.discard", r.Target.Key); AssistRender(r, host); }));
        }
        if (r.Phase == "fertig") B(Act("assist-undo", "Rückgängig", () => { if (r.Target.Undo()) { r.Message = "Zurückgenommen."; r.Phase = "verworfen"; var p = CurrentView; Show(p); } else { r.Message = "Nichts zum Zurücknehmen."; AssistRender(r, host); } }));
        if (bar.Children.Count > 0) sp.Children.Add(bar);
        if (r.Message.Length > 0) sp.Children.Add(new TextBlock { Name = "assist-msg", Text = F(r.Message), Foreground = r.Phase == "fehler" ? SchriftFarbe("#F87171") : Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap });

        // T-0317: Prüfung nach Skill – Checkliste der passenden Fachregeln vor dem Übernehmen
        if (r.Phase is "vorschau" or "fertig" && SkillChecklist(r.Target.Key) is { Count: > 0 } checks)
        {
            var list = new StackPanel { Spacing = 2 };
            foreach (var (skill, item) in checks) list.Children.Add(new CheckBox { Content = $"{item}  ({skill})", Foreground = Text, FontSize = 11.5 });
            sp.Children.Add(new Expander { Name = "assist-checklist", Header = $"Prüfen nach Skill ({checks.Count} Punkte)", Content = list, IsExpanded = r.Phase == "vorschau" });
        }

        // Vorschläge
        if (r.Suggestions.Count > 0)
        {
            var row = new WrapPanel(); var k = 0;
            row.Children.Add(new TextBlock { Text = "Als Nächstes:", Foreground = Muted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            foreach (var s in r.Suggestions) { var ss = s; var c = Act($"assist-sug-{k++}", ss.Text, () => _ = AssistStart(r.Target, ss.Prompt, host, AssistEntry.Vorschlag)); c.Margin = new Thickness(0, 0, 6, 0); row.Children.Add(c); }
            sp.Children.Add(row);
        }

        // Gemerkte Vorlieben
        if (r.Prefs.All.Count > 0)
        {
            var list = new StackPanel { Spacing = 3 }; var n = 0;
            foreach (var it in r.Prefs.All) { var key = it.Key; list.Children.Add(new WrapPanel { Children = { P(it.Text, Text, 11.5), Act($"assist-pref-del-{n++}", "✕", () => { r.Prefs.Forget(key); AssistRender(r, host); }) } }); }
            sp.Children.Add(new Expander { Name = "assist-prefs", Header = $"Gemerkt ({r.Prefs.All.Count})", Content = list });
        }
        host.Content = new Border { Background = Brush.Parse("#0F3F3F3F"), BorderBrush = GoldEdge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10), Margin = new Thickness(0, 4, 0, 4), Child = sp };
    }

    void AssistAnswer(AssistRun r, ContentControl host, AssistQuestion q, string value)
    {
        try { AssistPlanner.Answer(r.Plan, q.Id, value, r.Prefs, r.Remember.Contains(q.Id)); r.Message = ""; }
        catch (ArgumentException e) { r.Message = e.Message; AssistRender(r, host); return; }
        _ = AssistAdvance(r, host);
    }

    /// <summary>Echtzeit-Vorschau beim Tippen: was der Assistent tun würde (ohne KI, ohne etwas zu ändern), dazu ein kleines Bild der Arbeitskopie.</summary>
    (string Text, Control? Thumb) AssistLive(IAssistTarget t, string prompt)
    {
        if (prompt.Trim().Length < 3) return ("", null);
        var plan = AssistPlanner.Plan(prompt, t.Actions, new AssistPrefs(_core.DataRoot, t.Key).Values);
        if (!plan.Understood) return ("Noch nicht verstanden – „Plan erstellen“ fragt die KI.", null);
        var text = AssistShow(t, "Ich würde: " + string.Join(" → ", plan.Steps.Select(s => t is ProgramAssistTarget pt0 && pt0.Produces(s.Action.Id) ? s.ShortText : s.Text)) + (plan.Questions.Count > 0 ? $"  ·  {plan.Questions.Count} Rückfrage(n)" : "")); // T-0784: T-0779 Kurzform + T-0782 AssistShow
        // T-0774: Fachaktionen (neue Datei) nicht beim Tippen vorbereiten – der Probelauf würde Einstellungen setzen und damit „Wiederholen“ leeren
        if (!plan.Ready || plan.HasSideEffects || t is ProgramAssistTarget pt && plan.Steps.Any(s => pt.Produces(s.Action.Id))) return (text, null);
        try
        {
            var s = t.Begin(); foreach (var st in plan.Steps) s.Run(st);
            return (text, s.Changed && s.Preview() is { } c ? new Border { Name = "assist-live-thumb", Width = 240, Height = 140, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), ClipToBounds = true,
                Child = new Viewbox { Stretch = Stretch.Uniform, Child = new Border { Width = 1100, Height = 650, Child = c } } } : null);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return (text, null); }
    }
}

public partial class MainWindow
{
    /// <summary>T-0774: Dateien, die eine KI-Fachaktion erzeugt hat – je Dokument und je Rückgängig-Schritt. Nur echtes Rückgängig legt sie in den Ordner
    /// „.rueckgaengig“ daneben, nur echtes Wiederholen holt sie zurück (<see cref="ProgramDocument.Stepped"/>); Vorschau-Läufe (Zurückrollen) bewegen nie eine Datei.
    /// Gelöscht und überschrieben wird nichts.</summary>
    sealed class KiFileStep(string program, List<string> files)
    {
        public string Program = program; public readonly List<string> Files = files; public readonly Dictionary<string, string> Away = new(StringComparer.OrdinalIgnoreCase);
    }
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProgramDocument, Dictionary<long, KiFileStep>> _kiFiles = [];

    /// <summary>Wohin eine zurückgenommene KI-Datei gelegt wurde (null = sie liegt an ihrem Platz oder ist unbekannt).</summary>
    public string? KiUndoPlace(ProgramDocument doc, string file) =>
        _kiFiles.TryGetValue(doc, out var m) ? m.Values.Select(st => st.Away.GetValueOrDefault(Path.GetFullPath(file))).FirstOrDefault(a => a is not null) : null;

    void KiTrackFiles(ProgramDocument doc, long step, IReadOnlyList<string> files)
    {
        if (files.Count == 0 || step == 0) return;
        if (!_kiFiles.TryGetValue(doc, out var map)) { map = []; _kiFiles.Add(doc, map); doc.Stepped += KiFilesStepped; }
        map[step] = new KiFileStep(Programs.Values.FirstOrDefault(p => ProgramActive(p.Key) == doc)?.Key ?? "", [.. files.Select(Path.GetFullPath)]);
    }

    void KiFilesStepped(ProgramDocument doc, (long From, long To, bool Undo) e)
    {
        if (!_kiFiles.TryGetValue(doc, out var map) || !map.TryGetValue(e.From, out var st)) return;
        if (!e.Undo) { map.Remove(e.From); map[e.To] = st; }
        foreach (var f in st.Files)
            try
            {
                if (e.Undo && File.Exists(f))
                {
                    if (KiMoveAside(f) is { } to) st.Away[f] = to;
                    else KiFileSay(st.Program, $"„{Path.GetFileName(f)}“ ließ sich nicht beiseitelegen – der Schritt im Dokument ist trotzdem zurückgenommen.");
                }
                else if (!e.Undo && st.Away.TryGetValue(f, out var away) && File.Exists(away))
                {
                    if (File.Exists(f)) // Name inzwischen belegt: nichts Fremdes treffen – melden statt verschieben
                    {
                        KiFileSay(st.Program, $"„{Path.GetFileName(f)}“ gibt es inzwischen wieder – die zurückgenommene Fassung bleibt in „.rueckgaengig“.");
                        _core.Audit.Append(Principal.LocalOwner.Name, "assist.datei.belegt", Path.GetFileName(f));
                        continue;
                    }
                    Trendo.Core.Sys.ChildWrite.DemandMove(CurrentPrincipal, away, f, _core.Audit);
                    File.Move(away, f); st.Away.Remove(f);
                    _core.Audit.Append(Principal.LocalOwner.Name, "assist.datei.wieder", Path.GetFileName(f));
                }
            }
            catch (Exception x) when (x is not OutOfMemoryException) // 2. Gegenprüfung N1: nie aus Rückgängig/Wiederholen heraus werfen (auch ChildWrite.DemandMove)
            {
                KiFileSay(st.Program, $"„{Path.GetFileName(f)}“ ließ sich nicht verschieben: {Trendo.Core.FriendlyError.Say(x)}");
                _core.Audit.Append(Principal.LocalOwner.Name, "assist.datei.fehler", $"{Path.GetFileName(f)} {x.Message}");
            }
    }

    void KiFileSay(string program, string text) { if (program.Length > 0) _progMsg[program] = text; }

    /// <summary>Eigene Datei in „.rueckgaengig“ daneben legen (nie überschreiben, Rechte wie beim Verschieben im Kern). Gibt das Ziel zurück, null bei Fehler –
    /// der Fehler steht im Protokoll, geworfen wird nicht.</summary>
    string? KiMoveAside(string f)
    {
        try
        {
            var to = Trendo.Core.Sys.PdfTools.Free(Path.Combine(Path.GetDirectoryName(f)!, ".rueckgaengig", Path.GetFileName(f)));
            Trendo.Core.Sys.ChildWrite.DemandMove(CurrentPrincipal, f, to, _core.Audit);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!); File.Move(f, to);
            _core.Audit.Append(Principal.LocalOwner.Name, "assist.datei.zurueck", Path.GetFileName(f));
            return to;
        }
        catch (Exception x) when (x is not OutOfMemoryException)
        {
            _core.Audit.Append(Principal.LocalOwner.Name, "assist.datei.fehler", $"{Path.GetFileName(f)} {x.Message}");
            return null;
        }
    }

    /// <summary>T-0774 (2. Gegenprüfung M1): Übernehmen ist gescheitert – eigene, schon geschriebene Datei beiseitelegen.</summary>
    string? KiSetAside(string f) => KiMoveAside(f);

    /// <summary>Eigene Anbindung eines Programms außerhalb der Programm-Hülle anmelden (Seite → Ziel).</summary>
    public void RegisterAssistAdapter(string key, Func<IAssistTarget?> target) => _assistAdapters[key] = target;
}

public partial class MainWindow
{
    ContentControl AssistAttached(string? key, ContentControl host) { AssistAttach(key, host); return host; }
}
