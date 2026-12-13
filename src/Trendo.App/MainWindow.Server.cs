using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0825c (Etappe 0.9.142 „Entwickeln“): Studio „Server &amp; Container“ (STUDIO-SERVER-01). Dienste als Plan und Liste, Compose-Datei und Dockerfile, Prüfung, Betrieb über Docker oder Podman.
/// Einen neuen oder geänderten Plan startet zuerst die Person mit Ja. Danach startet und stoppt Claude genau diesen Stand. Löschen kann nur die Person. Geheime Werte liegen im Geheimnis-Speicher, nie im Dokument.</summary>
public partial class MainWindow
{
    public const string ServerKey = "server-programm";
    public const string ServerStudio = "STUDIO-SERVER-01";
    private void InitServer() => RegisterProgram(FachTabs, SvSpec(), "server", "container", "docker", "podman", "compose", "docker compose", "dockerfile", "portainer", "dockge", "webserver", "selbst hosten", "self hosting");

    // ---------------- Zustand ----------------

    readonly Dictionary<string, (double, double, double)?> _svSicht = []; readonly HashSet<string> _svVerbinden = []; readonly Dictionary<string, (string Art, string Text, string Abdruck, List<string> Pc)> _svFrage = []; readonly Dictionary<string, (List<SvLauf> Stand, List<SvLast> Last, DateTime Zeit)> _svStand = []; readonly Dictionary<string, (string Dienst, string Text)> _svLog = [];
    /// <summary>Ersatz für Docker in Tests. Im abgeschotteten Testmodus sucht Trendo kein echtes Docker.</summary>
    internal SvMotorDa? SvMotorErsatz { get; set; }
    SvMotorDa? SvMotorFinden() => SvMotorErsatz ?? (_opt.Isolated ? null : ServerMotor.Suchen());
    public static SvBuch SvLies(ProgramDocument d) => ServerPlan.Lesen(d.Data);
    static T SvAendern<T>(ProgramDocument d, string label, Func<SvBuch, T> f) { var b = SvLies(d); var r = f(b); if (ServerPlan.Problem(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, ServerPlan.Json(b)); return r; }
    static void SvTun(ProgramDocument d, string label, Action<SvBuch> f) => SvAendern(d, label, b => { f(b); return 0; });
    static SvDienst SvDa(SvBuch b) => ServerPlan.Aktiv(b) ?? throw new InvalidOperationException("Wähl zuerst einen Dienst.");
    static void SvDienstTun(ProgramDocument d, string label, Action<SvDienst> f) => SvTun(d, label, b => f(SvDa(b)));
    static string SvKennung() => Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
    ServerBesitz? _svBesitz; ServerBesitz SvProjekte => _svBesitz ??= new(Path.Combine(_core.DataRoot, "entwickeln", "server-projekte.json"));
    /// <summary>Name in Docker. Er steht fest, sobald das Projekt einmal geschrieben wurde: Sonst fände „Stoppen“ nach dem Umbenennen die laufenden Dienste nicht mehr.</summary>
    string SvWirk(SvBuch b) => SvProjekte.Von(b.Kennung)?.Projekt is { Length: > 0 } p ? p : ServerPlan.Wirksam(b);
    string SvOrdnerVon(SvBuch b) => Path.Combine(WorkFolder("Server"), SvWirk(b));
    void SvSchreiben(SvBuch b) { var p = SvWirk(b); ServerMotor.Schreiben(SvOrdnerVon(b), b, p); if (SvProjekte.Von(b.Kennung)?.Projekt != p) SvProjekte.Aendern(b.Kennung, e => e.Projekt = p); }
    /// <summary>T-0825k: Plan lesen und vorher klären, ob die Kennung wirklich diesem Dokument gehört. Eine Kopie und eine fremde Datei bekommen eine eigene: Sonst träfen sie Container, Daten und Passwörter des Originals.</summary>
    SvBuch SvEigen(ProgramDocument d)
    {
        if (KennungEigen(d, ServerKey, SvProjekte, out var vorher)) { if (SvProjekte.Von(vorher)?.Lauf is { Length: > 0 }) _svAlt[d.Id] = vorher; _svFrage.Remove(d.Id); _svStand.Remove(d.Id); _svLog.Remove(d.Id); _progMsg[ServerKey] = "Dieser Plan ist eine Kopie. Er bekommt eigene Container, Daten und Passwörter, das Original bleibt unberührt."; }
        return SvLies(d);
    }
    /// <summary>T-0825n: Alte Kennung eines Dokuments, dessen Original Dienste gestartet hat. Die laufen weiter, bis jemand sie stoppt.</summary>
    readonly Dictionary<string, string> _svAlt = [];
    SvBuch SvAltBuch(ProgramDocument d) { var b = SvLies(d); b.Kennung = _svAlt.TryGetValue(d.Id, out var a) ? a : throw new InvalidOperationException("Hier läuft nichts vom Original."); return b; }
    /// <summary>Stoppt die Dienste des Originals mit dessen eigener Datei. Daten bleiben, gelöscht wird hier nichts.</summary>
    Task SvAltStoppen(ProgramDocument d)
    {
        if (NurPersonSperre(ServerKey, "Dienste des Originals stoppen")) return Task.CompletedTask; EwErwachsen(); var a = SvAltBuch(d); if (ServerMotor.Wirksam(SvOrdnerVon(a)) is not { } w) { _svAlt.Remove(d.Id); _progMsg[ServerKey] = "Vom Original läuft nichts mehr."; return Task.CompletedTask; }
        var m = SvMotor(a, w.Buch); return DdArbeit(d, ServerKey, "Docker hält die Dienste des Originals an …", async ct => { await m.Stoppen(null, ct); _svAlt.Remove(d.Id); return "Die Dienste des Originals sind angehalten. Ihre Daten bleiben."; });
    }
    static string SvSchluessel(SvBuch b, string name) => $"server-{b.Kennung}-{name}";
    static List<string> SvNamen(SvBuch b) => b.Dienste.Count == 0 ? [] : ServerGeheim.Namen(ServerCompose.Schreiben(b));

    // ---------------- Plan ----------------

    public void SvNeu(ProgramDocument d, string art) { var n = SvAendern(d, "Dienst angelegt", b => { if (b.Ansicht is not ("plan" or "liste")) b.Ansicht = "plan"; return ServerPlan.Neu(b, art).Name; }); _progMsg[ServerKey] = $"„{n}“ angelegt. Rechts stehen seine Einstellungen."; }
    void SvWeg(ProgramDocument d) { var n = SvAendern(d, "Dienst entfernt", b => { var s = SvDa(b); ServerPlan.Entfernen(b, s); return s.Name; }); _progMsg[ServerKey] = $"„{n}“ aus dem Plan entfernt. Strg+Z holt ihn zurück, gespeicherte Daten bleiben."; }
    void SvVerbindenStart(ProgramDocument d) { var n = SvAendern(d, "Ansicht", b => { b.Ansicht = "plan"; return SvDa(b).Name; }); _svVerbinden.Add(d.Id); _progMsg[ServerKey] = $"Klick den Dienst an, auf den „{n}“ warten soll. Eine vorhandene Verbindung wird gelöst."; HausFokus("sv-plan"); }
    void SvKlick(ProgramDocument d, string? ziel)
    {
        var b = SvLies(d); if (_svVerbinden.Remove(d.Id) && ziel is not null && b.Aktiv.Length > 0) { var an = SvAendern(d, "Verbindung", x => ServerPlan.Verbinden(x, x.Aktiv, ziel)); _progMsg[ServerKey] = an ? $"„{b.Aktiv}“ startet jetzt erst nach „{ziel}“." : "Verbindung gelöst."; return; }
        if (ziel is not null && ziel != b.Aktiv) SvTun(d, "Dienst gewählt", x => x.Aktiv = ziel);
    }
    void SvBeheben(ProgramDocument d) { var (n, rest) = SvAendern(d, "Funde behoben", b => { b.Ansicht = "pruefung"; var n = 0; for (; n < 200 && ServerPlan.Pruefen(b).FirstOrDefault(f => f.Behebung.Length > 0 && !(f.Behebung == "warten" && b.Dienste.First(x => x.Name == f.Dienst).Nach.Any(a => a.Roh.Length > 0))) is { } f; n++) ServerPlan.Beheben(b, f); return (n, ServerPlan.Pruefen(b).Count); }); _progMsg[ServerKey] = (n == 0 ? "Hier gibt es nichts, was Trendo allein beheben kann." : n == 1 ? "1 Fund behoben." : $"{n} Funde behoben.") + (rest == 0 ? "" : rest == 1 ? " 1 Fund bleibt für dich." : $" {rest} Funde bleiben für dich."); }

    // ---------------- Einlesen ----------------

    async Task SvPick(ProgramDocument d) { if (NurPersonSperre(ServerKey, "Datei einlesen")) return; if (await PickMediaFile("sv-datei", "Compose-Datei oder Dockerfile", ["*.yml", "*.yaml", "Dockerfile*", "*.dockerfile"]) is { } f) ProgramRun(ServerKey, () => SvEinlesen(d, f)); }
    /// <summary>Eine Compose-Datei ersetzt nie einen vorhandenen Plan: Sie öffnet dann ein neues Dokument.</summary>
    public void SvEinlesen(ProgramDocument d, string f)
    {
        if (NurPersonSperre(ServerKey, "Datei einlesen")) return; if (Path.GetExtension(f).ToLowerInvariant() is not (".yml" or ".yaml"))
        {
            if (new FileInfo(f).Length > 100_000) throw new InvalidDataException("Das Dockerfile ist zu groß."); var t = File.ReadAllText(f, new UTF8Encoding(false, true)).Replace("\r\n", "\n"); if (ServerDatei.DateiFehler(t) is { } e) throw new InvalidDataException(e);
            var n = SvAendern(d, "Dockerfile eingelesen", b => { var s = ServerPlan.Neu(b, "eigen"); ServerPlan.Umbenennen(b, s, ServerPlan.Frei(b.Dienste.Select(x => x.Name), "app")); s.Abbild = ""; s.Kontext = "./" + s.Name; s.DockerText = t; b.Fremd = true; b.Ansicht = "dateien"; return s.Name; }); d.NeueHerkunft(); _progMsg[ServerKey] = $"Dockerfile als Dienst „{n}“ eingelesen. Es wurde nichts gebaut oder gestartet."; return;
        }
        var r = ServerCompose.Lesen(GtTextDatei(f, [".yml", ".yaml"], 1_000_000)); var neu = SvLies(d).Dienste.Count == 0 ? d : ProgramNew(ServerKey, "leer"); r.Buch.Kennung = SvEigen(neu).Kennung; if (r.Buch.Projekt == new SvBuch().Projekt) r.Buch.Projekt = SvProjektname(Path.GetFileName(Path.GetDirectoryName(f)) ?? ""); foreach (var (k, v) in r.Geheim) _core.Secrets.Set(SvSchluessel(r.Buch, k), v);
        GeldSetzen(neu, "Compose-Datei eingelesen", ServerPlan.Json(r.Buch)); neu.NeueHerkunft(); _svHinweise[neu.Id] = r.Hinweise; _progMsg[ServerKey] = $"{(r.Buch.Dienste.Count == 1 ? "1 Dienst" : r.Buch.Dienste.Count + " Dienste")} eingelesen. Es wurde nichts gestartet.";
    }
    readonly Dictionary<string, List<string>> _svHinweise = [];
    static string SvProjektname(string t) { var n = new string([.. t.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '-')]).Trim('-', '_'); return n.Length == 0 ? "mein-server" : n.Length > 40 ? n[..40] : n; }

    // ---------------- Betrieb ----------------

    /// <summary>Abdruck von allem, was beim Start wirkt: die verwalteten Dateien und die Kennung. Ansicht, Auswahl, Lage im Plan und Notiz stehen nicht darin.</summary>
    static string SvAbdruck(SvBuch b) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(b.Kennung + "\0" + b.Projekt + "\0" + string.Join('\0', ServerDatei.Dateien(b).Where(x => x.Verwaltet).Select(x => x.Pfad + "\0" + x.Text)))));
    /// <summary>T-0825k: Warum Claude diesen Plan nicht selbst startet, null = darf. Eigene Pläne startet Claude auch beim ersten Mal und nach Änderungen (Nutzerentscheidung vom 08.12.2026).
    /// Fremde Pläne, eigene YAML-Angaben, offene Ports, Ordner von außerhalb, Werte dieses PCs und jeder andere schwere Fund gehen als Frage an die Person.</summary>
    string? SvClaudeStart(ProgramDocument d, SvBuch b) => !EwVertraut(d) || b.Fremd ? "Dieser Plan kommt aus einer Datei. Ihn startet nur die Person selbst." : ServerCompose.HatRoh(b) ? "Der Plan enthält eigene YAML-Angaben. Ihn startet nur die Person selbst." : SvOffen(b).Any() ? "Der Plan öffnet Ports ins Netz. Ihn startet nur die Person selbst."
        : ServerCompose.Freigaben(b).Count > 0 ? "Der Plan benutzt Ordner, Dateien oder Speicher außerhalb seines Projektordners. Ihn startet nur die Person selbst." : ServerGeheim.VomPc(b).Count > 0 ? "Der Plan benutzt Werte dieses PCs. Ihn startet nur die Person selbst." : ServerPlan.Pruefen(b).FirstOrDefault(f => f.Schwer) is { } s ? $"Die Prüfung warnt: {(s.Dienst.Length > 0 ? s.Dienst + ": " : "")}{s.Text} Ihn startet nur die Person selbst." : null;

    /// <param name="wirksam">Der Plan im Projektordner, wenn er statt des Dokuments gilt (Stoppen, Entfernen).</param>
    ServerMotor SvMotor(SvBuch b, SvBuch? wirksam = null) => new(SvMotorFinden() ?? throw new InvalidOperationException("Auf diesem PC ist weder Docker noch Podman. Installiere Docker Desktop oder Podman und drück dann „Stand aktualisieren“."), SvOrdnerVon(b), SvWirk(b), SvNamen(wirksam ?? b).Select(n => (n, W: _core.Secrets.Get(SvSchluessel(b, n)))).Where(x => x.W is { Length: > 0 }).ToDictionary(x => x.n, x => x.W!), _core.Secrets.Get("serverwerte-" + b.Kennung)?.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    /// <summary>Fragt vor jedem Eingriff. Der Text nennt, was geladen, gebaut und geöffnet wird.</summary>
    public void SvFragen(ProgramDocument d, string art)
    {
        if (KiActing && art is ("start" or "stopp")) { _ = SvClaude(d, art); return; } if (NurPersonSperre(ServerKey, art switch { "start" => "Dienste starten", "daten" => "Daten löschen", _ => "Dienste stoppen" })) return; SvFrageStellen(d, art, null);
    }
    /// <param name="claude">Warum Claude nicht selbst starten darf. Dann steht die Karte für die Person da, und es passiert nichts, bis sie antwortet.</param>
    void SvFrageStellen(ProgramDocument d, string art, string? claude)
    {
        EwErwachsen(); var b = SvEigen(d); if (b.Dienste.Count == 0) throw new InvalidOperationException("Leg zuerst einen Dienst an."); SvTun(d, "Ansicht", x => x.Ansicht = "betrieb"); SvMotor(b); var t = new StringBuilder(); if (claude is not null) t.Append($"Claude möchte diesen Plan starten. {claude.Replace(" Ihn startet nur die Person selbst.", "")}\n"); List<string> pc = []; var o = SvOrdnerVon(b); if (art is "weg" or "daten" && ServerMotor.Wirksam(o) is null) SvSchreiben(b); var wirksam = art == "stopp" ? null : ServerMotor.Wirksam(o);
        if (art == "start")
        {
            var fehlt = SvNamen(b).Where(n => _core.Secrets.Get(SvSchluessel(b, n)) is not { Length: > 0 }).ToList(); if (fehlt.Count > 0) throw new InvalidOperationException(fehlt.Count == 1 ? "Rechts fehlt noch ein geheimer Wert. Trag ihn ein oder lass ein Passwort erzeugen." : $"Rechts fehlen noch {fehlt.Count} geheime Werte. Trag sie ein oder lass Passwörter erzeugen."); var schwer = ServerPlan.Pruefen(b).Where(f => f.Schwer).ToList(); var abbilder = b.Dienste.Where(x => x.Abbild.Length > 0 && x.Kontext.Length == 0 && x.BauRoh.Length == 0).Select(x => x.Abbild).Distinct().ToList(); var bau = b.Dienste.Where(x => x.Kontext.Length > 0 || x.BauRoh.Length > 0).Select(x => x.Name).ToList();
            if (!EwVertraut(d) || claude is not null && b.Fremd) t.Append("Dieser Plan kommt aus einer Datei. Beim Start laufen die Programme und Bau-Befehle daraus auf diesem PC. Starte ihn nur, wenn du der Quelle vertraust.\n"); pc = [.. ServerGeheim.VomPc(b).Where(n => Environment.GetEnvironmentVariable(n) is { Length: > 0 })]; if (ServerCompose.Freigaben(b) is { Count: > 0 } frei) t.Append($"Von außerhalb des Projektordners:\n{string.Concat(frei.Select(x => "• " + x.Text + "\n"))}"); if (pc.Count > 0) t.Append($"Diese Werte deines PCs gehen an die Dienste: {string.Join(", ", pc)}.\n"); if (abbilder.Count > 0) t.Append($"Fehlende Abbilder kommen aus dem Internet: {string.Join(", ", abbilder)}.\n"); if (bau.Count > 0) t.Append($"Gebaut wird: {string.Join(", ", bau)}.\n"); var offen = ServerCompose.Risiken(b).Where(r => r.Offen).ToList(); t.Append(offen.Any(r => r.Id == "port") ? "Achtung: Mindestens ein Port ist für andere Geräte im Netz offen.\n" : offen.Count > 0 ? "Achtung: Andere Geräte im Netz können die Dienste vielleicht erreichen.\n" : "Alle Ports sind nur auf diesem PC erreichbar.\n"); if (schwer.Count > 0) t.Append($"Die Prüfung warnt: {string.Join(" ", schwer.Take(4).Select(f => (f.Dienst.Length > 0 ? f.Dienst + ": " : "") + f.Text))}{(schwer.Count > 4 ? $" Dazu {schwer.Count - 4} weitere." : "")}\n"); t.Append("Die Dienste laufen weiter, wenn du Trendo schließt.");
        }
        else if (art == "daten")
        {
            var sp = ServerCompose.Speicher(wirksam!.Value.Buch, SvWirk(b)); var weg = sp.Where(s => s.Eigen).Select(s => s.Wirklich).ToList(); var bleibt = sp.Where(s => !s.Eigen).Select(s => ServerGeheim.OhneVorgabe(s.Wirklich)).ToList();
            t.Append($"Container, Netze und alle Daten in den Containern von „{SvWirk(b)}“ werden endgültig gelöscht. {(weg.Count > 0 ? $"Diese Speicher sind danach weg: {string.Join(", ", weg)}." : "Einen eigenen Speicher hat dieser Plan nicht.")}{(bleibt.Count > 0 ? $" Diese Speicher bleiben, weil auch andere Projekte sie benutzen können: {string.Join(", ", bleibt)}." : "")} Das lässt sich nicht rückgängig machen.");
        }
        else t.Append(art == "stopp" ? "Alle Dienste dieses Projekts werden angehalten. Daten bleiben." : $"Container und Netze von „{SvWirk(b)}“ werden entfernt. Daten in benannten Speichern bleiben.");
        _svFrage[d.Id] = (art, t.ToString(), SvFrageAbdruck(b, art), pc); if (claude is null) { _progMsg[ServerKey] = "Bitte bestätigen."; HausFokus("sv-nein"); } else _progMsg[ServerKey] = $"Noch nicht gestartet. {claude} Trendo fragt sie gerade.";
    }
    /// <summary>Beim Start zählt der Plan im Dokument, beim Entfernen die Datei, mit der Docker arbeitet.</summary>
    string SvFrageAbdruck(SvBuch b, string art) => art is "weg" or "daten" ? b.Kennung + SvWirk(b) + ServerBesitz.Sha(ServerMotor.Wirksam(SvOrdnerVon(b))?.Text ?? "") : SvAbdruck(b);
    /// <summary>Claude stoppt nur, was dieser Plan selbst gestartet hat.</summary>
    string? SvClaudeStopp(ProgramDocument d, SvBuch b) => !EwVertraut(d) ? "Diesen Plan stoppt nur die Person selbst." : ServerMotor.Wirksam(SvOrdnerVon(b)) is not { } w || SvProjekte.Von(b.Kennung)?.Lauf != ServerBesitz.Sha(w.Text) ? "Dieser Plan hat nichts gestartet. Claude stoppt nur, was er selbst gestartet hat." : null;
    Task SvClaude(ProgramDocument d, string art)
    {
        EwErwachsen(); var b = SvEigen(d); if (b.Dienste.Count == 0) throw new InvalidOperationException("Leg zuerst einen Dienst an."); if (_svFrage.ContainsKey(d.Id)) throw new InvalidOperationException("Trendo wartet noch auf eine Antwort der Person. Bis dahin startet und stoppt Claude hier nichts."); if (art == "stopp" && SvClaudeStopp(d, b) is { } g) throw new InvalidOperationException(g);
        if (SvNamen(b).Any(n => _core.Secrets.Get(SvSchluessel(b, n)) is not { Length: > 0 })) throw new InvalidOperationException("Es fehlt noch ein geheimer Wert. Den trägt nur die Person ein."); if (art == "start" && SvClaudeStart(d, b) is { } w) { SvFrageStellen(d, art, w); return Task.CompletedTask; } var m = SvMotor(b); SvTun(d, "Ansicht", x => x.Ansicht = "betrieb"); return SvLauf(d, b, m, art);
    }
    public Task SvJa(ProgramDocument d)
    {
        if (NurPersonSperre(ServerKey, "Bestätigen")) return Task.CompletedTask; EwErwachsen(); var b = SvEigen(d); if (!_svFrage.Remove(d.Id, out var f)) return Task.CompletedTask; if (SvFrageAbdruck(b, f.Art) != f.Abdruck) throw new InvalidOperationException("Der Plan hat sich seit der Frage geändert. Es ist nichts passiert, wähl den Befehl noch einmal."); if (f.Art == "start") { _core.Secrets.Set("serverwerte-" + b.Kennung, string.Join('\n', f.Pc) + "\n"); EwNeu(d); EwVertraut(d); } return SvLauf(d, b, SvMotor(b, f.Art is "weg" or "daten" ? ServerMotor.Wirksam(SvOrdnerVon(b))?.Buch : null), f.Art);
    }
    /// <summary>Führt genau den übergebenen, schon geprüften Plan aus.</summary>
    Task SvLauf(ProgramDocument d, SvBuch b, ServerMotor m, string art)
    {
        var o = SvOrdnerVon(b); if (art == "start" || !File.Exists(Path.Combine(o, "compose.yaml"))) SvSchreiben(b); if (art == "start") { var lauf = ServerBesitz.Sha(ServerMotor.Wirksam(o)!.Value.Text); SvProjekte.Aendern(b.Kennung, e => e.Lauf = lauf); } return DdArbeit(d, ServerKey, art == "start" ? SvLaedt(b) : "Docker arbeitet …", async ct =>
        {
            switch (art) { case "start": await m.Starten(DdZeilen(ServerKey, SvZeile), ct); break; case "stopp": await m.Stoppen(null, ct); break; case "weg": await m.Entfernen(false, ct); break; case "daten": await m.Entfernen(true, ct); break; }
            await SvHole(d, m, ct); return art switch { "start" => "Alle Dienste laufen.", "stopp" => "Alle Dienste sind angehalten.", "weg" => "Container entfernt, die Daten sind noch da.", _ => "Container und gespeicherte Daten sind gelöscht." };
        });
    }
    /// <summary>Was beim Start geladen und gebaut wird.</summary>
    static string SvLaedt(SvBuch b) { var l = b.Dienste.Where(x => x.Abbild.Length > 0 && x.Kontext.Length == 0 && x.BauRoh.Length == 0).Select(x => ServerGeheim.OhneVorgabe(x.Abbild)).Distinct().ToList(); return "Dienste werden gestartet." + (l.Count > 0 ? $" Was davon fehlt, lädt Docker aus dem Internet: {string.Join(", ", l.Take(5))}{(l.Count > 5 ? $" und {l.Count - 5} weitere" : "")}." : ""); }
    /// <summary>Aus der Ausgabe von Docker nur Zeilen über Laden, Bauen und Starten. Ausgaben der Dienste und Bau-Befehle zeigt Trendo hier nicht.</summary>
    static string? SvZeile(string z) { var m = System.Text.RegularExpressions.Regex.Match(z, @"^\W*(?:(?:Image|Container|Network|Volume|Service)\s+)?([A-Za-z0-9][\w./:@-]{0,120})\s+(Pulling|Pulled|Downloading|Extracting|Download complete|Pull complete|Building|Built|Creating|Created|Starting|Started|Waiting|Healthy)\b", System.Text.RegularExpressions.RegexOptions.NonBacktracking); return m.Success ? $"{m.Groups[1].Value}: {m.Groups[2].Value switch { "Pulling" or "Downloading" => "wird geladen", "Extracting" => "wird entpackt", "Pulled" or "Download complete" or "Pull complete" => "geladen", "Building" => "wird gebaut", "Built" => "gebaut", "Creating" => "wird angelegt", "Created" => "angelegt", "Starting" => "startet", "Started" => "gestartet", "Waiting" => "wird geprüft", _ => "läuft" }}" : null; }
    async Task SvHole(ProgramDocument d, ServerMotor m, CancellationToken ct) { var s = await m.Stand(ct); _svStand[d.Id] = (s, await m.Auslastung(s, ct), DateTime.Now); }
    public Task SvAktualisieren(ProgramDocument d) { EwErwachsen(); if (KiActing && !EwVertraut(d)) throw new InvalidOperationException("Dieser Plan kommt aus einer Datei. Seinen Stand fragt nur die Person ab."); SvTun(d, "Ansicht", x => x.Ansicht = "betrieb"); var b = SvEigen(d); var m = SvMotor(b); if (!File.Exists(Path.Combine(SvOrdnerVon(b), "compose.yaml"))) throw new InvalidOperationException("Dieses Projekt wurde noch nie gestartet."); return DdArbeit(d, ServerKey, "Stand wird abgefragt …", async ct => { await SvHole(d, m, ct); return "Stand aktualisiert."; }); }
    public Task SvProtokoll(ProgramDocument d, string dienst) { if (NurPersonSperre(ServerKey, "Protokoll lesen")) return Task.CompletedTask; EwErwachsen(); var m = SvMotor(SvEigen(d)); return DdArbeit(d, ServerKey, "Protokoll wird geladen …", async ct => { _svLog[d.Id] = (dienst, await m.Protokoll(dienst, ct)); return $"Protokoll von „{dienst}“ geladen."; }); }
    Task SvNeustart(ProgramDocument d, string dienst) { if (NurPersonSperre(ServerKey, "Dienst neu starten")) return Task.CompletedTask; EwErwachsen(); var m = SvMotor(SvEigen(d)); return DdArbeit(d, ServerKey, $"„{dienst}“ startet neu …", async ct => { await m.Neustart(dienst, ct); await SvHole(d, m, ct); return $"„{dienst}“ neu gestartet."; }); }
    void SvGeheimSetzen(ProgramDocument d, string name, string wert) { if (NurPersonSperre(ServerKey, "Geheimen Wert eintragen")) return; if (wert.Any(char.IsControl)) throw new ArgumentException("Der Wert darf keinen Zeilenumbruch enthalten."); _core.Secrets.Set(SvSchluessel(SvEigen(d), name), wert); _progMsg[ServerKey] = $"{name} ist im Geheimnis-Speicher."; }
    void SvOrdnerAuf(ProgramDocument d) { if (NurPersonSperre(ServerKey, "Projektordner öffnen")) return; EwErwachsen(); var b = SvEigen(d); SvSchreiben(b); var o = SvOrdnerVon(b); if (!_opt.Isolated) Launch(o); _progMsg[ServerKey] = "Der Projektordner ist geschrieben. Deine App-Dateien darin überschreibt Trendo nie."; }

    // ---------------- Ansichten ----------------

    Control SvF(string n, string label, string wert, Action<string> set, double w = 120, bool multi = false) => GeldBeschriftet(label, GeldFeld(ServerKey, n, wert, label, set, w, multi));
    Button SvK(string n, string label, Action a, string? tip = null) => GeldKnopf(n, label, () => ProgramRun(ServerKey, a), tip);
    Control SvWorkspace(ProgramDocument d)
    {
        EwVertraut(d); var b = SvEigen(d); var root = new FuellStapel { Fuellt = b.Ansicht is not ("liste" or "pruefung" or "dateien" or "betrieb") && b.Dienste.Count > 0, Name = "sv-work", [WorkSurface.KindProperty] = "Plan der Dienste mit Verbindungen, Prüfung, Compose-Datei und Betrieb (wie Portainer und Dockge)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(ServerKey, "sv", ServerPlan.Ansichten, b.Ansicht, a => SvTun(d, "Ansicht", x => x.Ansicht = a))); if (DdFortschritt(ServerKey, "sv") is { } lauf) root.Children.Add(lauf);
        if (_svAlt.TryGetValue(d.Id, out var altK)) root.Children.Add(GeldKarte(BgS(HausZeile("Die Dienste des Originals können noch laufen", K4Warn, "sv-alt", true), P($"Dieser Plan hat eine eigene Kennung bekommen, zum Beispiel durch „Speichern unter“. Die Dienste von „{SvWirk(SvAltBuch(d))}“ gehören zur anderen Datei. Entfernen und Daten löschen treffen hier nichts davon."), BgR(SvK("sv-alt-stopp", "Dienste des Originals stoppen", () => _ = SvAltStoppen(d))))));
        if (_svHinweise.TryGetValue(d.Id, out var hin) && hin.Count > 0) root.Children.Add(GeldKarte(BgS([HausZeile("Beim Einlesen", null, null, true), .. hin.Select(h => (Control)P(h)), SvK("sv-hinweis-zu", "Verstanden", () => _svHinweise.Remove(d.Id))]), "sv-hinweise"));
        try { root.Children.Add(b.Ansicht switch { "liste" => SvListe(d, b), "pruefung" => SvPruefen(d, b), "dateien" => SvDateien(d, b), "betrieb" => SvBetrieb(d, b), _ => SvPlanAnsicht(d, b) }); } catch (Exception e) when (e is InvalidOperationException or ArgumentException) { root.Children.Add(HausZeile(e.Message, K4Bad, "sv-fehler")); }
        BueroFileDrop(root, ServerKey, f => Path.GetExtension(f).ToLowerInvariant() is ".yml" or ".yaml" or ".dockerfile" || Path.GetFileName(f).StartsWith("Dockerfile", StringComparison.OrdinalIgnoreCase), "Compose-Dateien und Dockerfiles", (doc, files) => { foreach (var f in files) ProgramRun(ServerKey, () => SvEinlesen(doc, f)); }); return root;
    }
    Control SvPlanAnsicht(ProgramDocument d, SvBuch b)
    {
        if (b.Dienste.Count == 0) return P("Noch kein Dienst. Leg einen Baustein an oder zieh eine Compose-Datei hierher.", null, Schrift.Text); var stand = _svStand.TryGetValue(d.Id, out var s) ? s.Stand.GroupBy(x => x.Dienst).ToDictionary(g => g.Key, g => g.First().Text) : null;
        var c = new PlanFlaeche(ServerPlan.Szene(b, stand)) { Name = "sv-plan", Focusable = true, ClipToBounds = true, Gewaehlt = b.Aktiv, VerbindenVon = _svVerbinden.Contains(d.Id) ? b.Aktiv : null, Ansicht = _svSicht.GetValueOrDefault(d.Id), AnsichtNeu = v => _svSicht[d.Id] = v }; AutomationProperties.SetName(c, "Plan der Dienste, N und P wählen, Pfeile verschieben, Entf entfernt");
        void Tun(Action a) { var fokus = c.IsFocused; ProgramRun(ServerKey, a); if (fokus) HausFokus("sv-plan"); } c.Geklickt = z => Tun(() => SvKlick(d, z)); c.Verschoben = (n, x, y) => Tun(() => SvTun(d, "Dienst verschoben", q => { var e = q.Dienste.First(i => i.Name == n); (e.X, e.Y) = (x, y); q.Aktiv = n; })); c.Loeschen = () => Tun(() => SvWeg(d)); c.Abbrechen = () => Tun(() => _svVerbinden.Remove(d.Id));
        return EwPlanSeite(c, BgS(BgR(SvK("sv-p-verbinden", "Verbinden", () => SvVerbindenStart(d)), GeldKnopf("sv-p-alles", "Alles zeigen", () => c.Einpassen()), SvK("sv-p-ordnen", "Ordnen", () => { _svSicht.Remove(d.Id); SvTun(d, "Plan geordnet", ServerPlan.Ordnen); })), P("Ein Pfeil heißt: startet erst nach dem anderen Dienst.")), SvEigenschaften(d, b), "sv-eigenschaften");
    }
    Control SvEigenschaften(ProgramDocument d, SvBuch b)
    {
        if (ServerPlan.Aktiv(b) is not { } s) return P("Klick einen Dienst an, um ihn zu bearbeiten."); void E(string l, Action<SvDienst> f) => SvDienstTun(d, l, f); var r = BgS(H(s.Name), BgR(SvF("sv-name", "Name", s.Name, t => SvTun(d, "Name", x => ServerPlan.Umbenennen(x, SvDa(x), t.Trim())), 130), SvF("sv-nutzer", "Nutzer", s.Nutzer, t => E("Nutzer", x => x.Nutzer = t.Trim()), 110)));
        if (s.BauRoh.Length == 0 && s.Kontext.Length > 0) r.Children.Add(SvF("sv-kontext", "Dockerfile liegt in", s.Kontext, t => E("Ordner", x => x.Kontext = t.Trim()), 270)); else r.Children.Add(SvF("sv-abbild", "Abbild mit Version", s.Abbild, t => E("Abbild", x => x.Abbild = t.Trim()), 270));
        r.Children.Add(BgR(SvF("sv-cpu", "Prozessorkerne", s.Cpu, t => E("Prozessor", x => x.Cpu = t.Trim().Replace(',', '.')), 110), SvF("sv-ram", "Speicher", s.Ram, t => E("Speicher", x => x.Ram = t.Trim()), 110))); r.Children.Add(SkWahl(ServerKey, "sv-neustart", "Neu starten", ServerPlan.Neustarts.Any(n => n.Id == s.Neustart) ? ServerPlan.Neustarts : [.. ServerPlan.Neustarts, (s.Neustart, s.Neustart)], s.Neustart, t => E("Neustart", x => x.Neustart = t), 250));
        r.Children.Add(SvF("sv-ports", "Ports, je Zeile außen:innen", string.Join("\n", s.Ports.Where(p => p.Roh.Length == 0).Select(ServerCompose.PortText)), t => E("Ports", x => x.Ports = [.. SvZeilen(t).Select(SvPortAus), .. x.Ports.Where(p => p.Roh.Length > 0)]), 290, true)); r.Children.Add(P("127.0.0.1:8080:80 ist nur auf diesem PC erreichbar, 8080:80 im ganzen Netz."));
        r.Children.Add(SvF("sv-ordner", "Speicherorte, je Zeile Quelle:Ziel", string.Join("\n", s.Ordner.Where(o => o.Roh.Length == 0).Select(o => (o.Quelle.Length > 0 ? o.Quelle + ":" : "") + o.Ziel + (o.Modus.Length > 0 ? ":" + o.Modus : ""))), t => E("Ordner", x => x.Ordner = [.. ServerCompose.OrdnerAus(SvZeilen(t)), .. x.Ordner.Where(o => o.Roh.Length > 0)]), 290, true));
        r.Children.Add(SvF("sv-werte", "Werte, je Zeile NAME=Wert", string.Join("\n", s.Umgebung.Where(w => !w.Wert.Contains('\n')).Select(w => w.Durch ? w.Name : $"{w.Name}={w.Wert}")), t => E("Werte", x => x.Umgebung = [.. SvZeilen(t).Select(z => { var i = z.IndexOf('='); return i < 0 ? new SvWert { Name = z.Trim(), Durch = true } : new SvWert { Name = z[..i].Trim(), Wert = z[(i + 1)..] }; }), .. x.Umgebung.Where(w => w.Wert.Contains('\n'))]), 290, true));
        r.Children.Add(SvF("sv-netze", "Netze, mit Komma getrennt", string.Join(", ", s.Netze), t => { OffeneEingaben.VonVorn(); SvTun(d, "Netze", x => { var e = SvDa(x); if (e.NetzeRoh.Length > 0) throw new InvalidOperationException("Dieser Dienst hat eigene Netz-Angaben aus der Datei. Sie bleiben unverändert."); e.Netze = [.. t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct()]; foreach (var n in e.Netze.Where(n => x.Netze.All(y => y.Name != n))) x.Netze.Add(new() { Name = n }); }); }, 270)); // T-0830d: VonVorn, sonst bliebe nach dem Autosichern auch das halb getippte Netz
        r.Children.Add(SvF("sv-pruefung", "Zustandsprüfung (Befehl)", s.Pruefung is { } p ? p.Test is ["CMD-SHELL", var sh] ? sh : string.Join(" ", p.Test.Skip(1)) : "", t => E("Zustandsprüfung", x => { if (t.Trim().Length == 0) x.Pruefung = null; else { x.Pruefung ??= new() { Abstand = "10s", Zeit = "5s", Versuche = "5", Anlauf = "20s" }; x.Pruefung.Test = ["CMD-SHELL", t.Trim()]; } }), 290));
        foreach (var a in s.Nach) r.Children.Add(a.Roh.Length > 0 ? P($"Startet nach {a.Dienst}, mit eigener Angabe aus der Datei.") : SkWahl(ServerKey, "sv-nach-" + a.Dienst, $"Startet, wenn {a.Dienst}", ServerPlan.Bedingungen, a.Bedingung, t => E("Bedingung", x => x.Nach.First(y => y.Dienst == a.Dienst).Bedingung = t), 250)); if (s.Rest.Length > 0 || s.BauRoh.Length > 0 || s.Ports.Any(q => q.Roh.Length > 0) || s.Ordner.Any(q => q.Roh.Length > 0)) r.Children.Add(P("Weitere Angaben aus der Datei bleiben unverändert: " + string.Join(", ", ServerCompose.Karte(s.Rest).Keys.Concat(s.BauRoh.Length > 0 ? ["build"] : []).Concat(s.Ports.Any(q => q.Roh.Length > 0) ? ["ports"] : []).Concat(s.Ordner.Any(q => q.Roh.Length > 0) ? ["volumes"] : [])) + "."));
        r.Children.Add(SvK("sv-entfernen", "Dienst entfernen", () => SvWeg(d))); return r;
    }
    static IEnumerable<string> SvZeilen(string t) => t.Split('\n').Select(z => z.TrimEnd('\r')).Where(z => z.Trim().Length > 0);
    static SvPort SvPortAus(string z) => ServerCompose.PortAus(z.Trim()) is { Roh.Length: 0 } p ? p : throw new ArgumentException($"„{z.Trim()}“ ist keine Port-Angabe. Beispiel: 127.0.0.1:8080:80");
    Control SvListe(ProgramDocument d, SvBuch b)
    {
        if (b.Dienste.Count == 0) return P("Noch kein Dienst. Leg einen Baustein an oder zieh eine Compose-Datei hierher.", null, Schrift.Text); var l = BgS(SvF("sv-projekt", "Projektname", b.Projekt, t => SvTun(d, "Projektname", x => x.Projekt = t.Trim()), 220), H("Dienste"), SkListe(ServerKey, "sv-dienste", "Dienste", [.. b.Dienste.Select(s => (s.Name, s.Name, $"{(s.Abbild.Length > 0 ? s.Abbild : "eigener Bau")}{(s.Ports.Count > 0 ? ", Port " + string.Join(", ", s.Ports.Select(p => p.Aussen.Length > 0 ? p.Aussen : p.Innen)) : "")}{(s.Nach.Count > 0 ? ", nach " + string.Join(", ", s.Nach.Select(a => a.Dienst)) : "")}"))], b.Aktiv, n => SvTun(d, "Dienst gewählt", x => x.Aktiv = n), 340));
        l.Children.Add(H("Netze")); foreach (var n in b.Netze) l.Children.Add(BgR(SkHaken("sv-intern-" + n.Name, $"„{n.Name}“ ohne Internet", n.Intern, an => ProgramRun(ServerKey, () => SvTun(d, "Netz", x => x.Netze.First(y => y.Name == n.Name).Intern = an))))); if (b.Speicher.Count > 0) { l.Children.Add(H("Dauerhafter Speicher")); l.Children.Add(P(string.Join(", ", b.Speicher.Select(s => s.Name + (s.Extern ? " (schon vorhanden)" : ""))))); } return SkSpalten("*,12,330", GeldKarte(l), GeldKarte(SvEigenschaften(d, b), "sv-eigenschaften"));
    }
    Control SvPruefen(ProgramDocument d, SvBuch b)
    {
        var f = ServerPlan.Pruefen(b); if (b.Dienste.Count == 0) return P("Leg zuerst einen Dienst an.", null, Schrift.Text); var l = BgS(H(f.Count == 0 ? "Keine Funde" : f.Count == 1 ? "1 Fund" : f.Count + " Funde")); if (f.Count == 0) l.Children.Add(P("Die eingebauten Regeln finden nichts. Das ersetzt keine Sicherheitsprüfung der Programme selbst."));
        foreach (var (x, i) in f.Select((x, i) => (x, i)).Take(60)) { var g = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(0, 4) }; g.Children.Add(BgS(HausZeile((x.Schwer ? "Wichtig: " : "Hinweis: ") + (x.Dienst.Length > 0 ? x.Dienst + ". " : "") + x.Text, x.Schwer ? K4Bad : K4Warn, "sv-fund-" + i), P(x.Rat))); if (x.Behebung.Length > 0 && i < 12) { var k = SvK("sv-fix-" + i, "Beheben", () => SvTun(d, "Fund behoben", y => ServerPlan.Beheben(y, x))); k.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(k, 1); g.Children.Add(k); } l.Children.Add(g); } if (f.Count > 60) l.Children.Add(P($"Dazu {f.Count - 60} weitere. Behebe zuerst die oberen.")); return GeldKarte(l);
    }
    Control SvDateien(ProgramDocument d, SvBuch b)
    {
        if (b.Dienste.Count == 0) return P("Leg zuerst einen Dienst an.", null, Schrift.Text); TextBox Nur(string n, string label, string t) { var x = new TextBox { Name = n, Text = t, IsReadOnly = true, AcceptsReturn = true, FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"), FontSize = Schrift.Hilfe, MaxHeight = 520 }; AutomationProperties.SetName(x, label); return x; } var links = BgS(H("compose.yaml"), Nur("sv-yaml", "Compose-Datei", ServerCompose.Schreiben(b))); var r = BgS(H("Dockerfile")); var s = ServerPlan.Aktiv(b); if (s is { DockerText.Length: > 0 }) { var t = GeldFeld(ServerKey, "sv-docker", s.DockerText, "Dockerfile von " + s.Name, x => SvDienstTun(d, "Dockerfile", y => { var neu = x.ReplaceLineEndings("\n"); y.DockerText = ServerDatei.DateiFehler(neu) is { } e ? throw new ArgumentException(e) : neu; }), double.NaN, true); t.FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"); t.TextWrapping = TextWrapping.NoWrap; t.MinHeight = 260; r.Children.Add(GeldBeschriftet($"Für „{s.Name}“, Änderungen gelten beim Verlassen des Felds", t)); } else r.Children.Add(P("Wähl einen Dienst mit eigenem Dockerfile.")); if (b.Dienste.Where(x => x.DockerText.Length > 0).ToList() is { Count: > 0 } eigene) r.Children.Add(SkWahl(ServerKey, "sv-docker-wahl", "Dienst", [.. eigene.Select(x => (x.Name, x.Name))], s?.DockerText.Length > 0 ? s.Name : eigene[0].Name, n => SvTun(d, "Dienst gewählt", x => x.Aktiv = n), 200));
        r.Children.Add(H("Im Projektordner")); foreach (var (p, _, v) in ServerDatei.Dateien(b)) r.Children.Add(P(p + (v ? "" : " (gehört dir, wird nie überschrieben)"))); r.Children.Add(SvK("sv-ordner-auf", "Projektordner öffnen", () => SvOrdnerAuf(d))); return SkSpalten("*,12,*", GeldKarte(links), GeldKarte(r));
    }
    Control SvBetrieb(ProgramDocument d, SvBuch b)
    {
        var m = SvMotorFinden(); var l = BgS(); if (_svFrage.TryGetValue(d.Id, out var q)) l.Children.Add(GeldKarte(BgS(H(q.Art switch { "start" => "Dienste starten?", "stopp" => "Dienste stoppen?", "weg" => "Container entfernen?", _ => "Daten endgültig löschen?" }), HausZeile(q.Text, q.Art == "daten" ? K4Bad : null, "sv-frage-text"), BgR(GeldKnopf("sv-ja", q.Art switch { "start" => "Ja, starten", "stopp" => "Ja, stoppen", "weg" => "Ja, entfernen", _ => "Ja, Daten löschen" }, () => ProgramRun(ServerKey, () => _ = SvJa(d))), SvK("sv-nein", "Nein", () => { _svFrage.Remove(d.Id); _progMsg[ServerKey] = "Nichts geändert."; }))), "sv-frage"));
        if (m is null) l.Children.Add(GeldKarte(BgS(H("Docker fehlt"), P("Planen, prüfen und exportieren geht ohne. Zum Starten installiere Docker Desktop oder Podman, danach drück „Stand aktualisieren“.")), "sv-ohne"));
        else if (_svStand.TryGetValue(d.Id, out var s)) { var t = BgS(H($"Stand {s.Zeit:HH:mm:ss}, {m.Name}")); if (s.Stand.Count == 0) t.Children.Add(P("Kein Container vorhanden.")); foreach (var x in s.Stand.Take(12)) { var last = s.Last.FirstOrDefault(y => y.Behaelter == x.Behaelter); t.Children.Add(BgR(HausZeile($"{x.Dienst}: {x.Text}{(last is null ? "" : $", Prozessor {last.Cpu}, Speicher {last.Ram}")}", x.Zustand == "running" && x.Gesundheit != "unhealthy" ? null : K4Warn, "sv-stand-" + x.Dienst), new Border { Width = 12 }, GeldKnopf("sv-log-" + x.Dienst, "Protokoll", () => ProgramRun(ServerKey, () => _ = SvProtokoll(d, x.Dienst))), GeldKnopf("sv-neu-" + x.Dienst, "Neu starten", () => ProgramRun(ServerKey, () => _ = SvNeustart(d, x.Dienst))))); } l.Children.Add(GeldKarte(t)); } else l.Children.Add(P($"{m.Name} ist da. Der Stand ist noch nicht abgefragt."));
        if (_svLog.TryGetValue(d.Id, out var log)) { var t = new TextBox { Name = "sv-log", Text = log.Text.Length == 0 ? "Noch keine Einträge." : log.Text, IsReadOnly = true, AcceptsReturn = true, MaxHeight = 320, FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"), FontSize = Schrift.Hilfe }; AutomationProperties.SetName(t, "Protokoll von " + log.Dienst); l.Children.Add(GeldKarte(BgS(H("Protokoll von " + log.Dienst), t))); }
        var g = BgS(H("Geheime Werte"), P("Sie liegen verschlüsselt auf diesem PC, nicht im Dokument und nicht im Export.")); var namen = SvNamen(b); if (namen.Count == 0) g.Children.Add(P("Dieser Plan braucht keine.")); foreach (var n in namen.Take(20)) { var da = _core.Secrets.Get(SvSchluessel(b, n)) is { Length: > 0 }; var t = new TextBox { Name = "sv-g-" + n, PasswordChar = '•', PlaceholderText = da ? "gespeichert" : "fehlt noch", Width = 200 }; AutomationProperties.SetName(t, n); g.Children.Add(BgR(GeldBeschriftet(n, t), GeldKnopf("sv-gs-" + n, "Speichern", () => ProgramRun(ServerKey, () => { if (t.Text is { Length: > 0 } w) SvGeheimSetzen(d, n, w); })))); if (!da) g.Children.Add(SvK("sv-gz-" + n, "Sicheres Passwort erzeugen", () => SvGeheimSetzen(d, n, Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant()))); } return SkSpalten("*,12,330", l, GeldKarte(g));
    }

    // ---------------- KI ----------------

    ProgramKiAction SvKiDienst => new(new AssistAction("dienste.anlegen", "Dienste anlegen", ["dienst", "dienste", "server", "webserver", "datenbank", "container", "app", "anlegen", "plane", "baue"],
        [new AssistParam("bausteine", "Bausteine mit Komma getrennt, erlaubt: web, db, mariadb, speicher, node, python")]), (d, a) =>
        {
            var l = SvBausteine(a.GetValueOrDefault("bausteine") ?? ""); if (l.Count == 0) throw new InvalidOperationException("Die KI hat keinen bekannten Baustein genannt. Nichts übernommen."); if (l.Count > 12) throw new InvalidOperationException("Die KI wollte mehr als 12 Dienste anlegen. Nichts übernommen."); SvTun(d, "Dienste angelegt", b => { b.Ansicht = "plan"; foreach (var x in l.OrderBy(x => x is "db" or "mariadb" or "speicher" ? 0 : x is "web" ? 2 : 1)) ServerPlan.Neu(b, x); if (b.Dienste.Count == l.Count) ServerPlan.Ordnen(b); });
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Dienste in den Plan. Gestartet wird nichts." };
    /// <summary>Kleine Modelle schreiben auch „Webserver“ oder eine JSON-Liste statt der Kennung.</summary>
    public static List<string> SvBausteine(string t) => [.. t.ToLowerInvariant().Split([',', ';', '|', '\n', '[', ']', '"', '+'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim('-', '*', ' ', '.', '\'') switch { "web" or "webserver" or "nginx" => "web", "db" or "datenbank" or "postgres" or "postgresql" => "db", "mariadb" or "mysql" => "mariadb", "speicher" or "zwischenspeicher" or "cache" or "redis" or "valkey" => "speicher", "node" or "app" or "node.js" or "nodejs" => "node", "python" => "python", _ => "" }).Where(x => x.Length > 0)];
    public static string? SvKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = ServerPlan.Lesen(vorher); var b = ServerPlan.Lesen(nachher); var alt = a.Dienste.Select(x => x.Name).ToHashSet(); if (b.Dienste.Any(x => !alt.Contains(x.Name) && x.Ports.Any(p => p.Ip != "127.0.0.1"))) return "Die KI darf keine Ports ins Netz öffnen."; if (ServerCompose.Freigaben(b).Except(ServerCompose.Freigaben(a)).Any()) return SvNurPerson; b.Dienste.RemoveAll(x => !alt.Contains(x.Name)); b.Netze.RemoveAll(x => a.Netze.All(y => y.Name != x.Name)); b.Speicher.RemoveAll(x => a.Speicher.All(y => y.Name != x.Name)); (b.Ansicht, b.Aktiv) = (a.Ansicht, a.Aktiv); return ServerPlan.Json(a).ToJsonString() == ServerPlan.Json(b).ToJsonString() ? null : "Die KI darf in „Server & Container“ nur neue Dienste anlegen. Vorhandenes bleibt.";
    }
    const string SvNurPerson = "Ordner, Dateien und Speicher außerhalb des Projektordners trägt nur die Person ein. Nimm einen Ordner im Projekt, zum Beispiel ./daten.";
    public static string? SvClaudeCheck(JsonObject vorher, JsonObject nachher) { var a = ServerPlan.Lesen(vorher); var b = ServerPlan.Lesen(nachher); return a.Notiz != b.Notiz ? KiNotiz : (a.Fremd, a.Kennung) != (b.Fremd, b.Kennung) ? KiHerkunft : !ServerCompose.RohGleich(a, b) ? "Eigene YAML-Angaben ändert nur die Person." : SvOffen(b).Except(SvOffen(a)).Any() ? "Ports ins Netz öffnet nur die Person. Nimm 127.0.0.1." : ServerCompose.Freigaben(b).Except(ServerCompose.Freigaben(a)).Any() ? SvNurPerson : null; }
    static IEnumerable<(string, string, string)> SvOffen(SvBuch b) => ServerCompose.Risiken(b).Where(r => r.Offen).Select(r => (r.Dienst, r.Id, r.Text));
    /// <summary>Sicht für KI-Dienste, immer ohne Notiz. Aus eingelesenen Plänen geht nur diese Positivliste mit: bekannte Felder ohne Werte, Vorgabetexte, Befehle, Dockerfile und Zusatzangaben.</summary>
    public static JsonObject SvKiSicht(JsonObject d)
    {
        var b = ServerPlan.Lesen(d); if (!b.Fremd) { b.Notiz = ""; return ServerPlan.Json(b); } static string O(string s) => ServerGeheim.OhneVorgabe(s); static SvTeil Teil(SvTeil t) => new() { Name = t.Name, Intern = t.Intern, Extern = t.Extern };
        var j = ServerPlan.Json(new()
        {
            V = b.V, Projekt = b.Projekt, Kennung = b.Kennung, Fremd = true, Ansicht = b.Ansicht, Aktiv = b.Aktiv, Netze = [.. b.Netze.Select(Teil)], Speicher = [.. b.Speicher.Select(Teil)],
            Dienste = [.. b.Dienste.Select(s => new SvDienst
            {
                Name = s.Name, Art = s.Art, Abbild = O(s.Abbild), Kontext = O(s.Kontext), Dockerdatei = O(s.Dockerdatei), Neustart = O(s.Neustart), Nutzer = O(s.Nutzer), Cpu = O(s.Cpu), Ram = O(s.Ram), OhneNeueRechte = s.OhneNeueRechte, X = s.X, Y = s.Y, Netze = [.. s.Netze],
                Ports = [.. s.Ports.Select(p => new SvPort { Ip = O(p.Ip), Aussen = O(p.Aussen), Innen = O(p.Innen), Proto = O(p.Proto) })], Ordner = [.. s.Ordner.Select(o => new SvOrdner { Quelle = O(o.Quelle), Ziel = O(o.Ziel), Modus = O(o.Modus) })], Umgebung = [.. s.Umgebung.Select(w => new SvWert { Name = w.Name, Durch = w.Durch, Wert = ServerGeheim.NurPlatzhalter(w.Wert) })],
                Nach = [.. s.Nach.Select(a => new SvAb { Dienst = a.Dienst, Bedingung = ServerPlan.Bedingungen.Any(x => x.Id == a.Bedingung) ? a.Bedingung : "service_started" })], Pruefung = s.Pruefung is { } p ? new() { Abstand = O(p.Abstand), Zeit = O(p.Zeit), Versuche = O(p.Versuche), Anlauf = O(p.Anlauf) } : null,
            })],
        }); j["sicht"] = true; return j;
    }
    /// <summary>Aus der gekürzten Sicht eines eingelesenen Plans entstünde eine unvollständige Datei. Die macht nur die Person.</summary>
    static SvBuch SvGanz(ProgramDocument d) => d.Data["sicht"] is null ? SvLies(d) : throw new InvalidOperationException("Dieser Plan stammt aus einer eingelesenen Datei. Den Export macht nur die Person selbst.");

    // ---------------- Programm ----------------

    string SvZip(ProgramDocument d, string f) { EwErwachsen(); var l = ServerDatei.Dateien(SvGanz(d)); return RzAtomic(f, t => { using var z = ZipFile.Open(t, ZipArchiveMode.Create); foreach (var (p, text, _) in l) { using var w = new StreamWriter(z.CreateEntry(p).Open(), new UTF8Encoding(false)); w.Write(text); } }); }
    /// <summary>Dateien, die etwas starten können, gibt nur ein Erwachsenen-Profil weiter.</summary>
    string SvKind(string f, string t) { EwErwachsen(); return SvText(f, t); }
    static string SvText(string f, string t) { AtomicFile.WriteAllText(f, t); return f; }
    static string SvBericht(ProgramDocument d) { var b = SvGanz(d); var f = ServerPlan.Pruefen(b); return $"# Prüfung {b.Projekt}\n\nDienste: {string.Join(", ", b.Dienste.Select(x => x.Name + (x.Abbild.Length > 0 ? " (" + x.Abbild + ")" : " (eigener Bau)")))}\n\n{(f.Count == 0 ? "Keine Funde.\n" : string.Concat(f.Select(x => $"- **{(x.Schwer ? "Wichtig" : "Hinweis")}**{(x.Dienst.Length > 0 ? " " + x.Dienst : "")}: {x.Text} {x.Rat}\n")))}"; }
    ProgramSpec SvSpec() => new(ServerKey, ServerStudio, "Server & Container")
    {
        Sentence = "Dienste für Docker als Plan zusammenstellen, auf Fehler prüfen und starten.", Folder = "Server", FillHeight = true, ScrollWorkspace = true, GroupLevels = new() { ["Dienste"] = 0, ["Prüfen"] = 0, ["Betrieb"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["sv-neu-web", "sv-neu-db", "sv-neu-node", "sv-beheben", "sv-start"],
        Templates = [new("leer", "Neuer Server", "Leerer Plan", () => ServerPlan.Json(new SvBuch { Kennung = SvKennung() })), new("beispiel", "Beispiel: App mit Datenbank", "Webserver, App, Datenbank und Zwischenspeicher", () => { var b = ServerPlan.Beispiel(); b.Kennung = SvKennung(); return ServerPlan.Json(b); })],
        Ribbon =
        [
            ("Dienste", [.. ServerPlan.Arten.Select(a => new ProgramCmd("sv-neu-" + a.Id, a.Name, d => SvNeu(d, a.Id), Level: a.Id is "web" or "db" or "node" ? 0 : 1) { NoKi = true }), new ProgramCmd("sv-verbinden", "Verbinden", d => SvVerbindenStart(d), Tip: "Der gewählte Dienst startet erst nach dem nächsten Klick") { NoKi = true }, new ProgramCmd("sv-weg", "Dienst entfernen", d => SvWeg(d), Level: 1) { NoKi = true }, new ProgramCmd("sv-ordnen", "Plan ordnen", d => { _svSicht.Remove(d.Id); SvTun(d, "Plan geordnet", ServerPlan.Ordnen); }, Level: 1) { NoKi = true }, new ProgramCmd("sv-einlesen", "Datei einlesen …", d => _ = SvPick(d), Tip: "Compose-Datei oder Dockerfile. Es wird nichts gestartet.") { NurPerson = true }]),
            ("Prüfen", [new ProgramCmd("sv-beheben", "Funde beheben", d => SvBeheben(d), Tip: "Ändert nur, wofür es genau eine richtige Lösung gibt") { NoKi = true }]),
            ("Betrieb", [new ProgramCmd("sv-start", "Starten …", d => SvFragen(d, "start")) { NoKi = true }, new ProgramCmd("sv-stopp", "Stoppen …", d => SvFragen(d, "stopp")) { NoKi = true }, new ProgramCmd("sv-stand", "Stand aktualisieren", d => _ = SvAktualisieren(d)) { NoKi = true }, new ProgramCmd("sv-container-weg", "Container entfernen …", d => SvFragen(d, "weg"), Level: 1) { NurPerson = true }, new ProgramCmd("sv-daten-weg", "Daten löschen …", d => SvFragen(d, "daten"), Level: 1) { NurPerson = true }, new ProgramCmd("sv-ordner", "Projektordner öffnen", d => SvOrdnerAuf(d), Level: 1) { NurPerson = true }]),
            ("Ansehen", [.. ServerPlan.Ansichten.Select(a => new ProgramCmd("sv-v-" + a.Id, a.Name, d => SvTun(d, "Ansicht", x => x.Ansicht = a.Id)) { NoKi = true })]),
        ],
        MainStep = d => { var b = SvLies(d); return b.Dienste.Count == 0 ? "sv-neu-web" : ServerPlan.Pruefen(b).Any(f => f.Behebung.Length > 0) ? "sv-beheben" : SvMotorFinden() is null ? b.Ansicht == "dateien" ? "sv-v-plan" : "sv-v-dateien" : "sv-start"; },
        Exports = SkEigeneNamen([new("compose", "Compose-Datei (YAML)", ".yaml", (d, f) => SvKind(f, ServerCompose.Schreiben(SvGanz(d)))), SkSpaeter("projekt", "Projektordner (ZIP)", ".zip", SvZip), new("dockerfile", "Dockerfile (Text)", ".dockerfile", (d, f) => SvKind(f, SvLies(d) is var b && (ServerPlan.Aktiv(b) is { DockerText.Length: > 0 } a ? a : b.Dienste.FirstOrDefault(x => x.DockerText.Length > 0)) is { } s ? s.DockerText : throw new InvalidOperationException("Kein Dienst hat ein eigenes Dockerfile."))), new("plan", "Plan (SVG)", ".svg", (d, f) => SvText(f, TimelineKit.ToSvg(ServerPlan.Szene(SvLies(d)), d.Title))), new("plan-pdf", "Plan (PDF)", ".pdf", (d, f) => RzAtomic(f, t => TimelineKit.ToPdf(ServerPlan.Szene(SvLies(d)), t, d.Title))), new("bericht", "Prüfbericht (Markdown)", ".md", (d, f) => SvText(f, SvBericht(d)))], (_, _) => null),
        SimpleExports = 3, KiActions = [SvKiDienst], KiCheck = KiOderClaude(SvKiCheck, SvClaudeCheck), KiLocked = ["notiz", "kennung", "fremd"], KiView = SvKiSicht, KiNurSicht = true, KiDarfSichern = true, KiSichtExporte = ["compose", "projekt", "plan", "bericht"],
        KiHint = "In „Server & Container“ legst du mit „dienste.anlegen“ neue Dienste an. Dein Plan hat genau einen Schritt mit „bausteine“, zum Beispiel „web, node, db“. Erlaubt sind web (Webserver), db (PostgreSQL), mariadb, speicher (Zwischenspeicher), node (eigene App mit Node.js) und python (eigene App mit Python). Nimm nur, was verlangt ist. Passwörter, Ports ins Netz, Ordner außerhalb des Projekts und das Starten macht nur die Person.",
        FirstStep = new("Ersten Dienst anlegen", "Trendo legt einen Webserver an, der nur auf diesem PC erreichbar ist.", d => SvNeu(d, "web"), d => SvLies(d).Dienste.Count == 0) { Befehl = "sv-neu-web" }, FirstStepStreifen = true, Workspace = SvWorkspace, DataCheck = d => SvLies(d),
        Status = d => { var b = SvLies(d); var f = ServerPlan.Pruefen(b).Count; return $"{(b.Dienste.Count == 1 ? "1 Dienst" : b.Dienste.Count + " Dienste")} · {(f == 0 ? "keine Funde" : f == 1 ? "1 Fund" : f + " Funde")}"; },
        Help = "Ein Dienst ist ein Programm in einem abgeschlossenen Behälter (Container). Auf dem Plan verschiebst du Dienste mit der Maus oder den Pfeiltasten, N und P wechseln den Dienst. „Verbinden“ legt fest, wer auf wen wartet. Beim Einlesen einer Compose-Datei bleibt alles erhalten, was das Studio nicht als Feld kennt, nur Kommentare fallen weg. Vor dem Start zeigt Trendo, was geladen wird, und wartet auf dein Ja. Claude startet eigene Pläne selbst. Bei fremden Plänen und schweren Funden, zum Beispiel einem Port ins Netz oder einem Ordner außerhalb des Projekts, fragt Trendo dich. Passwörter stehen nie in der Datei, sondern als Platzhalter wie ${DATENBANK_PASSWORT}. " + $"Versionen der Bausteine: Stand {ServerPlan.Stand}.",
    };
}
