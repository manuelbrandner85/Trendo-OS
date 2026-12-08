using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Programs;
using Trendo.Core.Tests;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825c: gemeinsame Handgriffe der vier Studios.</summary>
static class T0825cHilfe
{
    /// <summary>Alle Exporte nacheinander: Jede Datei ist am Ende noch da.</summary>
    internal static async Task<Dictionary<string, string>> Alle(MainWindow w, string key, params string[] namen) { var r = new Dictionary<string, string>(); foreach (var n in namen) r[n] = await Exportiere(w, key, n); Assert.Equal(namen.Length, r.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count()); Assert.All(r.Values, f => Assert.True(File.Exists(f), f)); return r; }

    /// <summary>Claude baut über die echte Brücke: Befehl, Feld ändern, speichern, exportieren. Alles lässt sich rückgängig machen.</summary>
    internal static async Task ClaudeBaut(string key, string vorlage, string befehl, string liste, string pfad, string format, Action<string> datei)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, key, vorlage); var vorher = d.Data.ToJsonString(); int N() => d.Data[liste]!.AsArray().Count; var n = N(); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c"));
            async Task Ok(string tool, JsonObject a) { var r = await PlatteE2E.Rufe(w, m, tool, a, false); Assert.False(r.Failed, tool + ": " + r.Text); Assert.Equal("", r.Karte); Assert.DoesNotContain(root, r.Text); }
            await Ok("befehl", new() { ["name"] = befehl }); Assert.True(N() > n, "nichts angelegt"); await Ok("dokument_setzen", new() { ["pfad"] = pfad, ["wert"] = "von-claude" }); Assert.Contains("von-claude", d.Data.ToJsonString());
            await Ok("speichern", []); Assert.Equal(d.Data.ToJsonString(), ProgramDocument.Load(d.Path!, d.Studio).Data.ToJsonString()); await Ok("exportieren", new() { ["format"] = format, ["datei"] = "von-claude" }); datei(Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories)));
            for (var k = 0; k < 12 && d.Data.ToJsonString() != vorher; k++) Assert.True(d.Undo(), "Rückgängig endet zu früh"); Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    /// <summary>Gegenprobe: gesperrte Felder und Befehle nur für die Person ändern nichts, auch nicht mit Ja auf der Karte.</summary>
    internal static async Task ClaudeGrenzen(string key, string vorlage, (string Pfad, string Json)[] felder, string[] befehle)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, key, vorlage); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c")); var vorher = d.Data.ToJsonString();
            foreach (var (p, j) in felder) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = p, ["wert"] = JsonNode.Parse(j) }, true); Assert.True(r.Failed, p + ": " + r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
            foreach (var b in befehle) { var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); Assert.True(r.Failed, b + ": " + r.Text); Assert.Contains("nur die Person", r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    /// <summary>Echtlauf mit der lokalen KI, nur mit TRENDO_T0825C_ECHT=&lt;Belegordner&gt;.</summary>
    internal static Task Echt(string key, string titel, string datei, string prompt, Func<ProgramDocument, string> check) { if (Environment.GetEnvironmentVariable("TRENDO_T0825C_ECHT") is not { Length: > 0 } b) { Assert.Skip("Echtlauf nur mit TRENDO_T0825C_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return Task.CompletedTask; } Environment.SetEnvironmentVariable("TRENDO_T0824C_ECHT", b); return T0824cHilfe.Echt(key, titel, datei, prompt, check); }
}

/// <summary>T-0825c „Server &amp; Container“ vom Klick bis zur Datei, der Betrieb mit einem Ersatz für Docker.</summary>
[Collection("Claude")]
public class T0825cServer_Ui
{
    const string K = MainWindow.ServerKey;
    static SvBuch B(ProgramDocument d) => MainWindow.SvLies(d);

    [AvaloniaFact(DisplayName = "T-0825c Server: Über die Menüleiste anlegen, verbinden, bearbeiten, prüfen und beheben; die Tastatur bedient den Plan")]
    public void Bauen()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var d = Open(w, K); w.Show(K); Settle(); foreach (var a in new[] { "db", "node", "web" }) Menue(w, K, "sv-neu-" + a); Assert.Equal(3, B(d).Dienste.Count); var web = B(d).Aktiv;
            var plan = w.Find<PlanFlaeche>("sv-plan"); plan.Focus(); Settle(); Taste(w, Key.N, PhysicalKey.N); Assert.NotEqual(web, B(d).Aktiv); var x = ServerPlan.Aktiv(B(d))!.X; Taste(w, Key.Right, PhysicalKey.ArrowRight); Assert.True(ServerPlan.Aktiv(B(d))!.X > x); Assert.True(w.Find<PlanFlaeche>("sv-plan").IsFocused, "Fokus weg");
            Tippe(w, "sv-ports", "8099:80"); Assert.Equal("8099", ServerPlan.Aktiv(B(d))!.Ports.Single().Aussen); Assert.True(ServerPlan.Offen(B(d))); Tippe(w, "sv-ports", "kein Port"); Assert.Contains("keine Port-Angabe", w.ProgramMessage(K)); Assert.Equal("8099", ServerPlan.Aktiv(B(d))!.Ports.Single().Aussen);
            Menue(w, K, "sv-beheben"); Assert.False(ServerPlan.Offen(B(d))); Assert.DoesNotContain(ServerPlan.Pruefen(B(d)), f => f.Behebung.Length > 0); foreach (var a in ServerPlan.Ansichten) { Menue(w, K, "sv-v-" + a.Id); Assert.Null(w.TryFind<Control>("sv-fehler")); }
            Menue(w, K, "sv-v-betrieb"); Assert.NotNull(w.TryFind<Control>("sv-ohne")); var n = B(d).Dienste.Count; Menue(w, K, "sv-weg"); Assert.Equal(n - 1, B(d).Dienste.Count); d.Undo(); Assert.Equal(n, B(d).Dienste.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Server: Alle Exporte entstehen nacheinander, jede Datei bleibt, kein Passwort steht darin")]
    public async Task Exporte()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Open(w, K, "beispiel"); var r = await T0825cHilfe.Alle(w, K, "compose", "projekt", "dockerfile", "plan", "plan-pdf", "bericht"); var y = File.ReadAllText(r["compose"]); Assert.Contains("services:", y); Assert.Contains("${DATENBANK_PASSWORT:?", y);
            using var z = ZipFile.OpenRead(r["projekt"]); Assert.Contains(z.Entries, e => e.FullName == "compose.yaml"); Assert.Contains(z.Entries, e => e.FullName.EndsWith(".gitignore")); Assert.StartsWith("%PDF", File.ReadAllText(r["plan-pdf"], Encoding.Latin1)); Assert.StartsWith("<svg", File.ReadAllText(r["plan"]).TrimStart('﻿').Replace("<?xml version=\"1.0\" encoding=\"UTF-8\"?>", "").TrimStart()); Assert.Contains("FROM ", File.ReadAllText(r["dockerfile"]));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Server: Einlesen ersetzt keinen Plan, legt Passwörter getrennt ab und startet nichts; kaputte Dateien ändern nichts")]
    public void Einlesen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); var vor = d.Data.ToJsonString(); var f = Path.Combine(root, "compose.yml"); File.WriteAllText(f, "services:\n  db:\n    image: postgres:18\n    environment:\n      POSTGRES_PASSWORD: Streng-Geheim-88\n    sysctls: { net.core.somaxconn: 1024 }\n");
            w.SvEinlesen(d, f); var neu = w.ProgramActive(K)!; Assert.NotSame(d, neu); Assert.Equal(vor, d.Data.ToJsonString()); Assert.DoesNotContain("Streng-Geheim-88", neu.Data.ToJsonString()); Assert.True(B(neu).Fremd); Assert.Contains("net.core.somaxconn", ServerCompose.Schreiben(B(neu)));
            var name = ServerGeheim.Namen(ServerCompose.Schreiben(B(neu))).Single(); Assert.Equal("Streng-Geheim-88", w.Core.Secrets.Get($"server-{B(neu).Kennung}-{name}")); Assert.DoesNotContain("somaxconn", MainWindow.SvKiSicht(neu.Data).ToJsonString());
            foreach (var t in new[] { "services: [", "nur text", "services:\n  a: &a\n    x: *b\n", new string('x', 1_100_000) }) { File.WriteAllText(f, t); var s = neu.Data.ToJsonString(); Assert.ThrowsAny<Exception>(() => w.SvEinlesen(neu, f)); Assert.Equal(s, neu.Data.ToJsonString()); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Server: Starten, Protokoll, Stoppen und Löschen laufen erst nach Ja; Daten bleiben ohne eigenes Ja (Ersatz für Docker)")]
    public async Task Betrieb()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor; string Rufe() => File.Exists(Path.Combine(e.Ordner, "aufrufe.txt")) ? File.ReadAllText(Path.Combine(e.Ordner, "aufrufe.txt")) : "";
            var d = Open(w, K); w.SvNeu(d, "db"); w.Show(K); Settle(); Tap(w, "prog-cmd-sv-start"); Assert.Contains("fehlt noch ein geheimer Wert", w.ProgramMessage(K)); Assert.Equal("", Rufe()); Tap(w, "sv-gz-DATENBANK_PASSWORT"); Assert.DoesNotContain(w.Core.Secrets.Get($"server-{B(d).Kennung}-DATENBANK_PASSWORT")!, d.Data.ToJsonString());
            Tap(w, "prog-cmd-sv-start"); Assert.Equal("", Rufe()); Tap(w, "sv-nein"); Assert.Equal("", Rufe()); async Task Ja(string cmd, string meldung) { Tap(w, "prog-cmd-" + cmd); Tap(w, "sv-ja"); await Until(() => w.ProgramMessage(K).Contains(meldung), 30000, () => w.ProgramMessage(K)); w.Show(K); Settle(); }
            await Ja("sv-start", "Alle Dienste laufen"); Assert.Contains("\"up\"", Rufe()); Assert.NotNull(w.TryFind<Control>("sv-stand-datenbank")); Tap(w, "sv-log-datenbank"); await Until(() => w.ProgramMessage(K).Contains("Protokoll von"), 30000); w.Show(K); Settle(); var log = w.Find<TextBox>("sv-log").Text!; Assert.Contains("ready to accept", log); Assert.Contains("•••", log);
            await Ja("sv-stopp", "angehalten"); await Ja("sv-container-weg", "die Daten sind noch da"); Assert.DoesNotContain("--volumes", Rufe()); await Ja("sv-daten-weg", "gelöscht"); Assert.Contains("--volumes", Rufe());
            Assert.DoesNotContain(w.Core.Secrets.Get($"server-{B(d).Kennung}-DATENBANK_PASSWORT")!, Rufe());
        }
        finally { w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Server: fremde Pläne warnen bis zum ersten Start, eigene auch nach dem Wiederöffnen nicht; ein Ja gilt nur für den gezeigten Plan; Werte vom PC werden genannt")]
    public async Task Fremdes()
    {
        var (w, _, root) = Ui.Open(); Environment.SetEnvironmentVariable("T0825C_PROBE", "x");
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor; bool Rufe() => File.Exists(Path.Combine(e.Ordner, "aufrufe.txt")); const string Warnung = "kommt aus einer Datei"; string Text() => string.Concat(w.Find<Control>("sv-frage").GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
            var d = Open(w, K); w.SvNeu(d, "web"); w.SvFragen(d, "start"); w.Show(K); Settle(); Assert.DoesNotContain(Warnung, Text()); w.SvNeu(d, "web"); Assert.Throws<InvalidOperationException>(() => { w.SvJa(d).GetAwaiter().GetResult(); }); Assert.False(Rufe());
            d.Edit("Test", x => x["dienste"]![0]!["umgebung"] = new JsonArray(new JsonObject { ["name"] = "T0825C_PROBE", ["wert"] = "", ["durch"] = true })); var f = Path.Combine(root, "plan.tdoc"); w.Show(K); Settle(); d.Save(f); Assert.True(w.EwVertraut(ProgramDocument.Load(f))); Assert.True(w.EwVertraut(ProgramDocument.Restore(f))); var j = JsonNode.Parse(File.ReadAllText(f))!; j["data"]!["dienste"]![0]!["ram"] = "64m"; File.WriteAllText(f, j.ToJsonString()); Assert.False(w.EwVertraut(ProgramDocument.Load(f))); Assert.False(w.EwVertraut(ProgramDocument.Restore(f))); d.ReloadFromDisk(); Assert.False(w.EwVertraut(d));
            w.SvFragen(d, "start"); w.Show(K); Settle(); Assert.Contains(Warnung, Text()); Assert.Contains("T0825C_PROBE", Text()); Tap(w, "sv-ja"); await Until(() => w.ProgramMessage(K).Contains("Alle Dienste laufen"), 30000, () => w.ProgramMessage(K)); Assert.Contains("\"T0825C_PROBE\"", File.ReadAllText(Path.Combine(e.Ordner, "aufrufe.txt"))); d.Edit("Test", x => x["notiz"] = "nur Notiz"); w.SvFragen(d, "start"); w.Show(K); Settle(); Assert.DoesNotContain(Warnung, Text()); w.SvNeu(d, "web"); w.SvFragen(d, "start"); w.Show(K); Settle(); Assert.DoesNotContain(Warnung, Text()); var df = Path.Combine(root, "Dockerfile"); File.WriteAllText(df, "FROM scratch\n"); w.SvEinlesen(d, df); Assert.False(w.EwVertraut(d)); d.Undo(); Assert.True(w.EwVertraut(d)); d.Redo(); Assert.False(w.EwVertraut(d));
        }
        finally { Environment.SetEnvironmentVariable("T0825C_PROBE", null); w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Server: Claude legt über die echte Brücke einen Dienst an, ändert ihn, speichert und exportiert")]
    public Task Claude_baut() => T0825cHilfe.ClaudeBaut(K, "beispiel", "sv-neu-web", "dienste", "projekt", "compose", f => Assert.Contains("name: von-claude", File.ReadAllText(f)));

    [AvaloniaFact(DisplayName = "T-0825c Server Gegenprobe: Notiz, Herkunft, offene Ports, Einlesen, Starten und Löschen bleiben für Claude gesperrt")]
    public Task Claude_grenzen() => T0825cHilfe.ClaudeGrenzen(K, "beispiel", [("notiz", "\"x\""), ("fremd", "true"), ("kennung", "\"abcdef0123456789\""), ("dienste/0/ports", "[{\"aussen\":\"80\",\"innen\":\"80\"}]")], ["sv-einlesen", "sv-start", "sv-container-weg", "sv-daten-weg", "sv-ordner"]);

    [AvaloniaFact(DisplayName = "T-0825k Server: Claude startet eigene Pläne über die Brücke beim ersten Mal und nach Änderungen selbst; bei jedem schweren Fund und bei fremden Plänen fragt Trendo die Person mit Karte")]
    public async Task Claude_startet()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor; var f = Path.Combine(e.Ordner, "aufrufe.txt"); int Rufe() => File.Exists(f) ? File.ReadAllLines(f).Length : 0;
            var d = Open(w, K); w.SvNeu(d, "web"); w.Show(K); Settle(); var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); Task<PlatteE2E.Antwort> Ruf(string n) => PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = n }, true);
            async Task Geht(string b, string text) { var n = Rufe(); var r = await Ruf(b); Assert.False(r.Failed, b + r.Text); await Until(() => w.ProgramMessage(K).Contains(text), 30000, () => w.ProgramMessage(K)); Assert.True(Rufe() > n); Assert.Null(w.TryFind<Button>("sv-ja")); }
            await Geht("sv-start", "Alle Dienste laufen"); await Geht("sv-stopp", "angehalten"); await Geht("sv-start", "Alle Dienste laufen"); await Geht("sv-stand", "Stand aktualisiert"); d.Edit("x", x => x["dienste"]![0]!["abbild"] = "caddy:2.10-alpine"); await Geht("sv-start", "Alle Dienste laufen"); Assert.Contains("caddy:2.10-alpine", File.ReadAllText(Assert.Single(Directory.GetFiles(root, "compose.yaml", SearchOption.AllDirectories))));
            var gut = d.Data.ToJsonString(); void Setze(Action<JsonNode> a) { d.Edit("x", x => { x.Clear(); foreach (var (k, v) in JsonNode.Parse(gut)!.AsObject().ToList()) x[k] = v?.DeepClone(); a(x); }); } JsonObject Ordner(string q) => new() { ["quelle"] = q, ["ziel"] = "/x", ["modus"] = "", ["roh"] = "" };
            async Task Karte(string grund) { w.Show(K); Settle(); var n = Rufe(); var r = await Ruf("sv-start"); Assert.Contains(grund, w.ProgramMessage(K)); Assert.Contains("Noch nicht gestartet", r.Text); w.Show(K); Settle(); Assert.NotNull(w.TryFind<Button>("sv-ja")); if (Environment.GetEnvironmentVariable("TRENDO_T0825K_BELEG") is { Length: > 0 } bo) { using var bild = Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(w); bild?.Save(Path.Combine(bo, "server-claude-fragt.png")); } await PlatteE2E.Klick(w, m, "sv-ja", true); w.Show(K); Settle(); Assert.NotNull(w.TryFind<Button>("sv-ja")); var z = await Ruf("sv-start"); Assert.True(z.Failed, z.Text); Assert.Contains("wartet noch auf eine Antwort", z.Text); Assert.Equal(n, Rufe()); w.Show(K); Settle(); Tap(w, "sv-nein"); Settle(); Assert.Null(w.TryFind<Button>("sv-ja")); Assert.Equal(n, Rufe()); }
            Setze(x => x["dienste"]![0]!["ports"]![0]!["ip"] = "0.0.0.0"); await Karte("Ports ins Netz"); foreach (var roh in new[] { "privileged: true\n", "network_mode: host\n", "use_api_socket: true\n", "pid: host\n" }) { Setze(x => x["dienste"]![0]!["rest"] = roh); await Karte("YAML"); }
            foreach (var q in new[] { "/var/run/docker.sock", "C:/Daten", "../nebenan", "~/x", "${HOME}/x" }) { Setze(x => x["dienste"]![0]!["ordner"] = new JsonArray(Ordner(q))); await Karte("außerhalb seines Projektordners"); }
            Setze(x => { x["dienste"]![0]!["ordner"] = new JsonArray(Ordner("fremd")); x["speicher"] = new JsonArray(new JsonObject { ["name"] = "fremd", ["extern"] = true }); }); await Karte("außerhalb seines Projektordners"); Setze(x => x["dienste"]![0]!["umgebung"] = new JsonArray(new JsonObject { ["name"] = "COMPUTERNAME", ["wert"] = "", ["durch"] = true })); await Karte("Werte dieses PCs"); Setze(x => x["dienste"]![0]!["nutzer"] = "root"); await Karte("als root");
            Setze(_ => { }); d.NeueHerkunft(); Assert.True(w.EwVertraut(d)); d.Edit("x", x => x["fremd"] = true); await Karte("aus einer Datei"); Setze(_ => { }); w.SvFragen(d, "daten"); var vor = Rufe(); Assert.True((await Ruf("sv-start")).Failed); Assert.Equal(vor, Rufe());
        }
        finally { PlatteE2E.End(); w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Server sicher: Claude sieht aus eingelesenen Plänen nur bekannte Felder ohne Vorgabetexte und ändert keine Zusatzangaben")]
    public void Sicht()
    {
        var b = ServerCompose.Lesen("services:\n  a:\n    image: \"${BILD:-GEHEIM1}\"\n    build: {context: ., args: {A: GEHEIM2}}\n    ports: [{target: 80, published: \"80\", host_ip: 127.0.0.1, name: GEHEIM3}]\n    volumes: [{type: volume, source: v, target: /v, volume: {subpath: GEHEIM4}}]\n    networks: {n: {aliases: [GEHEIM5]}}\n    depends_on: {b: {condition: service_started, x-a: GEHEIM6}}\n    environment: {W: \"${A:-${B:-GEHEIM7}}GEHEIM8\", K: GEHEIM9}\n    labels: {l: GEHEIM10}\n  b: {image: y:1}\nnetworks: {n: }\nvolumes: {v: {labels: {a: GEHEIM11}}}\n").Buch;
        var j = ServerPlan.Json(b); Assert.Contains("GEHEIM3", j.ToJsonString()); var s = MainWindow.SvKiSicht(j).ToJsonString(); Assert.DoesNotContain("GEHEIM", s); foreach (var x in new[] { "${BILD}", "\"W\"", "\"127.0.0.1\"", "\"/v\"" }) Assert.Contains(x, s);
        foreach (var f in new Action<SvBuch>[] { x => x.Dienste[0].Rest = "cap_add: [ALL]", x => x.Dienste[0].Rest = "", x => x.Dienste[1].Rest = "labels: {a: b}", x => x.Dienste[0].BauRoh = "{context: ., args: {A: neu}}", x => x.Dienste[0].NetzeRoh = "{n: {aliases: [neu]}}", x => x.Rest = "x-a: 1", x => x.Speicher[0].Rest = "", x => x.Dienste[0].Ports.Clear(), x => x.Dienste.Add(new() { Name = "c", Abbild = "z:1", Rest = "labels: {a: b}" }) }) { var n = ServerPlan.Lesen(j); f(n); Assert.NotNull(MainWindow.SvClaudeCheck(j, ServerPlan.Json(n))); }
        var gut = ServerPlan.Lesen(j); gut.Dienste[1].Abbild = "y:2"; gut.Dienste.Add(new() { Name = "c", Abbild = "z:1" }); Assert.Null(MainWindow.SvClaudeCheck(j, ServerPlan.Json(gut)));
    }

    [AvaloniaFact(DisplayName = "T-0825c Server: Die lokale KI legt Dienste erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI")]
    public async Task Ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try { await KiLauf(w, K, Plan("dienste.anlegen", new() { ["bausteine"] = "[\"Webserver\", \"python\"]" }), "Leg bitte einen Webserver und eine Python-App im Plan an", x => x["notiz"] = "GEHEIM-77", d => Assert.Equal(ServerPlan.Beispiel().Dienste.Count + 2, B(d).Dienste.Count)); }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c ECHT: lokale KI in „Server & Container“")]
    public Task Echt_ki() => T0825cHilfe.Echt(K, "Server & Container", "ki-server.md", "Leg bitte eine Python-App mit einer Datenbank im Plan an", d => { var n = B(d).Dienste.Skip(ServerPlan.Beispiel().Dienste.Count).Select(x => x.Name + " (" + (x.Abbild.Length > 0 ? x.Abbild : "eigener Bau") + ")").ToList(); Assert.Contains(n, x => x.Contains("postgres") || x.Contains("mariadb")); Assert.Contains(n, x => x.Contains("eigener Bau")); return "Neu im Plan: " + string.Join(", ", n); });
}
