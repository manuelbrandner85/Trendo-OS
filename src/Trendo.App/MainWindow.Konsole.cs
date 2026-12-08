using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a (Etappe 0.9.142 „Entwickeln“): Studio „Kommandozeilen-Programme“ (STUDIO-CLI-01). Befehle, Angaben und Bausteine; Probelauf, Testfälle und Ausgabe als C#, Python oder Rust mit gleichem Verhalten.
/// Kern: <see cref="Konsolenbuch"/>, <see cref="KonsolenCode"/>, <see cref="KonsolenBau"/>.</summary>
public partial class MainWindow
{
    public const string KonsoleKey = "kommandozeile-programm";
    public const string KonsoleStudio = "STUDIO-CLI-01";

    private void InitKonsole() => RegisterProgram(FachTabs, KbSpec(), "kommandozeile", "kommandozeilen-programm", "cli", "terminal programm", "befehle bauen", "skript mit optionen", "clap", "click", "typer", "exitcode", "tab-vervollständigung");

    // ---------------- Zustand ----------------

    sealed record KbStand(string Fuer, List<Konsolenbuch.Probe> Proben);
    readonly Dictionary<string, KbStand> _kbProbe = []; readonly Dictionary<string, (string Fuer, string Sprache, Dictionary<string, (string? Fehler, Konsolenbuch.Probe P)> R)> _kbTest = []; readonly Dictionary<string, string> _kbDatei = [];
    static readonly TimeSpan KbZeit = TimeSpan.FromSeconds(15);
    static string KbStempel(KbBuch b) { var x = Konsolenbuch.Json(b); x.Remove("faelle"); return EwVertrauen.Stand("kb", x); }

    public static KbBuch KbBuchVon(ProgramDocument d) => Konsolenbuch.Lesen(d.Data);
    static T KbAendern<T>(ProgramDocument d, string label, Func<KbBuch, T> f) { var b = KbBuchVon(d); var r = f(b); if (Konsolenbuch.Struktur(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, Konsolenbuch.Json(b)); return r; }
    static void KbTun(ProgramDocument d, string label, Action<KbBuch> f) => KbAendern(d, label, b => { f(b); return 0; });
    static void KbBefehlTun(ProgramDocument d, string label, Action<KbBefehl> f) => KbTun(d, label, b => f(Konsolenbuch.Befehl(b)));
    static KbTeil KbDa(KbTeil? t) => t ?? throw new InvalidOperationException("Wähl zuerst eine Angabe oder Option."); static KbFall KbDa(KbFall? f) => f ?? throw new InvalidOperationException("Leg zuerst einen Testfall an.");
    static KbSchritt KbSchrittVon(KbBuch b) => Konsolenbuch.Befehl(b).Schritte.ElementAtOrDefault(b.AktivSchritt) ?? throw new InvalidOperationException("Wähl zuerst einen Baustein.");
    public void KbZeige(ProgramDocument d, string a) => KbTun(d, "Ansicht", b => b.Ansicht = a);
    static string KbFrei(string n, IEnumerable<string> da) { var l = da.ToHashSet(); var r = n; for (var i = 2; l.Contains(r); i++) r = n + i; return r; }

    // ---------------- Befehle ----------------

    public void KbErster(ProgramDocument d)
    {
        KbTun(d, "Erster Befehl", b => { var x = new KbBefehl { Eltern = b.Befehle[0].Id, Name = KbFrei("hallo", b.Befehle.Where(y => y.Eltern == b.Befehle[0].Id).Select(y => y.Name)), Hilfe = "Begrüßt jemanden", Teile = [new() { Art = "argument", Name = "name", Hilfe = "Wer begrüßt wird", Pflicht = true }], Schritte = [new() { Art = "drucke", A = "Hallo {name}!" }] }; b.Befehle.Add(x); (b.Ansicht, b.AktivBefehl, b.AktivTeil, b.AktivSchritt, b.AktivAufruf) = ("befehle", x.Id, "", 0, x.Name + " Erika"); });
        _progMsg[KonsoleKey] = "Der erste Befehl ist da. Er begrüßt jemanden. Ändere ihn oder probier ihn aus."; HausFokus("kb-b-name");
    }
    public void KbNeuerBefehl(ProgramDocument d, bool darunter)
    {
        KbTun(d, "Befehl angelegt", b => { var a = Konsolenbuch.Befehl(b); var e = darunter ? a.Id : a.Eltern.Length == 0 ? a.Id : a.Eltern; if (darunter && a.Eltern.Length > 0 && a.Schritte.Count > 0) throw new InvalidOperationException($"„{a.Name}“ hat schon Bausteine. Ein Befehl macht entweder selbst etwas oder hat Unterbefehle."); var x = new KbBefehl { Eltern = e, Name = KbFrei("neu", b.Befehle.Where(y => y.Eltern == e).Select(y => y.Name)), Hilfe = "Neuer Befehl", Schritte = [new() { Art = "drucke", A = "Fertig." }] }; b.Befehle.Add(x); (b.Ansicht, b.AktivBefehl, b.AktivTeil, b.AktivSchritt) = ("befehle", x.Id, "", 0); }); _progMsg[KonsoleKey] = "Befehl angelegt. Gib ihm einen Namen und eine Erklärung."; HausFokus("kb-b-name");
    }
    void KbBefehlWeg(ProgramDocument d)
    {
        var (n, z) = KbAendern(d, "Befehl entfernt", b => { var a = Konsolenbuch.Befehl(b); if (a.Eltern.Length == 0) throw new InvalidOperationException("Wähl zuerst einen Befehl. Das Programm selbst bleibt."); var weg = new HashSet<string> { a.Id }; for (var i = 0; i < 5; i++) foreach (var x in b.Befehle) if (weg.Contains(x.Eltern)) weg.Add(x.Id); b.Befehle.RemoveAll(x => weg.Contains(x.Id)); (b.AktivBefehl, b.AktivTeil, b.AktivSchritt) = (a.Eltern, "", -1); return (a.Name, weg.Count - 1); }); _progMsg[KonsoleKey] = $"„{n}“ entfernt{(z == 0 ? "" : z == 1 ? ", samt einem Unterbefehl" : $", samt {z} Unterbefehlen")}. Strg+Z holt alles zurück.";
    }
    public void KbNeueAngabe(ProgramDocument d, string art)
    {
        KbTun(d, "Angabe angelegt", b => { var a = Konsolenbuch.Befehl(b); var da = b.Befehle.Where(x => Konsolenbuch.Kette(b, a).Contains(x) || Konsolenbuch.Kette(b, x).Contains(a)).SelectMany(x => x.Teile.Select(t => t.Name)).Concat(a.Schritte.Select(s => s.Ziel)).Concat(["help", "hilfe", "version"]); var t = new KbTeil { Art = art, Name = KbFrei(art switch { "argument" => "angabe", "schalter" => "schalter", "zaehler" => "stufe", _ => "option" }, da), Hilfe = "Neu", Pflicht = art == "argument" && a.Teile.All(x => x.Art != "argument" || x.Pflicht) }; a.Teile.Add(t); (b.Ansicht, b.AktivTeil) = ("befehle", t.Id); }); _progMsg[KonsoleKey] = art == "argument" ? "Angabe angelegt. In Texten holst du sie mit {name}." : "Option angelegt. In Texten holst du sie mit {name}."; HausFokus("kb-t-name");
    }
    void KbAngabeWeg(ProgramDocument d) { var n = KbAendern(d, "Angabe entfernt", b => { var t = KbDa(Konsolenbuch.Teil(b)); Konsolenbuch.Befehl(b).Teile.Remove(t); b.AktivTeil = ""; return t.Name; }); _progMsg[KonsoleKey] = $"„{n}“ entfernt. Strg+Z holt die Angabe zurück."; }
    public void KbNeuerBaustein(ProgramDocument d, string art = "drucke")
    {
        KbTun(d, "Baustein angelegt", b => { var a = Konsolenbuch.Befehl(b); if (Konsolenbuch.Unter(b, a.Id).Count > 0) throw new InvalidOperationException("Dieser Befehl hat Unterbefehle. Wähl einen davon und leg den Baustein dort an."); var i = b.AktivSchritt >= 0 && b.AktivSchritt < a.Schritte.Count ? b.AktivSchritt + 1 : a.Schritte.Count; a.Schritte.Insert(i, new() { Art = art, A = art == "drucke" ? "Text" : "" }); (b.Ansicht, b.AktivSchritt) = ("befehle", i); }); _progMsg[KonsoleKey] = "Baustein angelegt. Wähl, was er macht."; HausFokus("kb-s-art");
    }
    void KbBausteinWeg(ProgramDocument d) => KbTun(d, "Baustein entfernt", b => { var s = KbSchrittVon(b); Konsolenbuch.Befehl(b).Schritte.Remove(s); b.AktivSchritt = Math.Min(b.AktivSchritt, Konsolenbuch.Befehl(b).Schritte.Count - 1); });
    void KbSchieben(ProgramDocument d, int um) => KbTun(d, "Baustein verschoben", b => { var s = KbSchrittVon(b); var l = Konsolenbuch.Befehl(b).Schritte; var z = b.AktivSchritt + um; if (z < 0 || z >= l.Count) throw new InvalidOperationException(um < 0 ? "Der Baustein steht schon ganz oben." : "Der Baustein steht schon ganz unten."); l.RemoveAt(b.AktivSchritt); l.Insert(z, s); b.AktivSchritt = z; });
    public void KbPruefen(ProgramDocument d)
    {
        var l = Konsolenbuch.Pruefen(KbBuchVon(d)); if (l.Count == 0) { _progMsg[KonsoleKey] = "Geprüft: Es gibt nichts zu beanstanden."; return; } var f = l.FirstOrDefault(x => x.Fehler) ?? l[0]; KbSpringe(d, f); _progMsg[KonsoleKey] = f.Text;
    }
    void KbSpringe(ProgramDocument d, Konsolenbuch.Befund f) => KbTun(d, "Befund gezeigt", b => (b.Ansicht, b.AktivBefehl, b.AktivTeil, b.AktivSchritt) = ("befehle", f.Befehl, f.Teil, f.Schritt));

    // ---------------- Probelauf ----------------

    static string[] KbArgs(KbBuch b) => Konsolenbuch.Aufrufe(b, b.AktivAufruf).FirstOrDefault() ?? [];
    /// <summary>Sofort-Probe: rechnet in Trendo, sieht nur den Übungsordner. Deshalb geht sie auch bei fremden Projekten.</summary>
    public void KbProbe(ProgramDocument d)
    {
        KbZeige(d, "probe"); var b = KbBuchVon(d); var p = Konsolenbuch.Sofort(b, KbArgs(b), EwOrdner(d)); _kbProbe[d.Id] = new(KbStempel(b) + b.AktivAufruf, [p]); _progMsg[KonsoleKey] = KbSatz(p);
    }
    static string KbSatz(Konsolenbuch.Probe p) => p.ZeitUm ? $"{p.Womit}: nach {KbZeit.TotalSeconds:0} Sekunden beendet." : $"{p.Womit}: Exitcode {p.Exit}{(p.Exit == 0 ? ", alles gut." : p.Fehler.Split('\n')[0] is { Length: > 0 } f ? ". " + f : ".")}";
    /// <summary>Baut das Programm in der gewählten Sprache und startet denselben Aufruf wirklich. Startet Claude, sieht das Programm nur den Übungsordner: Das setzt seine Laufzeit bei jedem Dateizugriff durch. Die Sofort-Probe vorher dient nur der verständlichen Meldung.</summary>
    public Task KbEcht(ProgramDocument d)
    {
        EwPruefeVertrauen(d); KbZeige(d, "probe"); var b = KbBuchVon(d); Konsolenbuch.Bereit(b); var args = KbArgs(b); var v1 = DdZwischen(); Konsolenbuch.Probe soll; try { KbKopie(EwOrdner(d), v1); soll = Konsolenbuch.Sofort(b, args, v1); KbKiDraussen(soll); } finally { DdWeg(v1); }
        var o = EwOrdner(d); var sp = b.Sprache; var ki = KbKi; return DdArbeit(d, KonsoleKey, $"{Konsolenbuch.Sprachen.First(s => s.Id == sp).Name} baut das Programm …", async ct =>
        {
            var bau = DdZwischen(); try { var p = await Task.Run(async () => await KonsolenBau.Starten(await KonsolenBau.Bauen(b, sp, bau, ct), args, o, KbZeit, ct, sp, b, ki), ct); _kbProbe[d.Id] = new(KbStempel(b) + b.AktivAufruf, [p, soll]); return KbSatz(p); } catch (InvalidOperationException e) { throw new InvalidOperationException(EwOhnePfad(e.Message, bau), e); } finally { DdWeg(bau); }
        }, offen: true);
    }
    bool KbKi => KiActing || AssistQuiet > 0;
    static void KbKopie(string von, string nach) { foreach (var f in EwDateien.Liste(von, 500)) { var z = Path.Combine(nach, Path.GetRelativePath(von, f)); Directory.CreateDirectory(Path.GetDirectoryName(z)!); File.Copy(f, z, true); } }
    void KbKiDraussen(Konsolenbuch.Probe p) { if (p.Draussen && KbKi) throw new InvalidOperationException("Dieser Aufruf will Dateien außerhalb des Übungsordners. Das startet nur die Person."); }
    void KbLeeren(ProgramDocument d) { EwOrdnerWeg(d); _kbProbe.Remove(d.Id); KbZeige(d, "probe"); _progMsg[KonsoleKey] = "Der Übungsordner ist leer."; }

    // ---------------- Testfälle ----------------

    public void KbMerken(ProgramDocument d)
    {
        KbTun(d, "Testfall angelegt", b =>
        {
            if (b.AktivAufruf.Trim().Length == 0) throw new InvalidOperationException("Schreib zuerst einen Aufruf in das Feld „Aufruf“."); var f = new KbFall { Name = b.AktivAufruf.Trim() is var n && n.Length > 60 ? n[..60] : b.AktivAufruf.Trim(), Aufrufe = b.AktivAufruf.Trim() }; var o = EwOrdner(d); var groesse = 0L;
            // der Testfall startet mit denselben Dateien wie der Übungsordner
            foreach (var p in EwDateien.Liste(o, 500)) { var i = new FileInfo(p); if ((groesse += i.Length) > 100_000 || f.Dateien.Count == 20) throw new InvalidOperationException("Im Übungsordner liegt zu viel für einen Testfall. Leer ihn zuerst."); f.Dateien.Add(new() { Name = Path.GetRelativePath(o, p).Replace('\\', '/'), Inhalt = File.ReadAllText(p) }); }
            Konsolenbuch.Erwarten(b, f); b.Faelle.Add(f); (b.Ansicht, b.AktivFall) = ("faelle", f.Id);
        }); _progMsg[KonsoleKey] = "Testfall angelegt. Das heutige Ergebnis gilt jetzt als richtig.";
    }
    void KbFallWeg(ProgramDocument d) { KbTun(d, "Testfall entfernt", b => { b.Faelle.Remove(KbDa(Konsolenbuch.Fall(b))); b.AktivFall = ""; }); _progMsg[KonsoleKey] = "Testfall entfernt. Strg+Z holt ihn zurück."; }
    void KbUebernehmen(ProgramDocument d) { KbTun(d, "Ergebnis übernommen", b => Konsolenbuch.Erwarten(b, KbDa(Konsolenbuch.Fall(b)))); _progMsg[KonsoleKey] = "Das heutige Ergebnis gilt jetzt als richtig."; }
    async Task<Dictionary<string, (string?, Konsolenbuch.Probe)>> KbFaelle(KbBuch b, Func<string[], string, Task<Konsolenbuch.Probe>> lauf) { var r = new Dictionary<string, (string?, Konsolenbuch.Probe)>(); foreach (var f in b.Faelle) { var o = DdZwischen(); try { var p = await Konsolenbuch.FallLauf(b, f, o, lauf).ConfigureAwait(false); r[f.Id] = (Konsolenbuch.Abweichung(f, p), p); } finally { DdWeg(o); } } return r; }
    static string KbTestSatz(string womit, Dictionary<string, (string? F, Konsolenbuch.Probe P)> r) => r.Values.Count(x => x.F is not null) is var n && n == 0 ? $"{womit}: {(r.Count == 1 ? "Der Testfall stimmt." : $"Alle {r.Count} Testfälle stimmen.")}" : $"{womit}: {(n == 1 ? "1 Testfall weicht" : n + " Testfälle weichen")} ab.";
    static string KbTestStempel(KbBuch b) => EwVertrauen.Stand("kb", Konsolenbuch.Json(b));
    public void KbTests(ProgramDocument d)
    {
        KbZeige(d, "faelle"); var b = KbBuchVon(d); KbDa(Konsolenbuch.Fall(b)); Konsolenbuch.Bereit(b); var v = new Konsolenbuch.Vorrat(); var r = KbFaelle(b, (a, o) => Task.FromResult(Konsolenbuch.Sofort(b, a, o, v))).GetAwaiter().GetResult(); _kbTest[d.Id] = (KbTestStempel(b), "Sofort-Probe", r); _progMsg[KonsoleKey] = KbTestSatz("Sofort-Probe", r);
    }
    /// <summary>Alle Testfälle mit wirklich gebauten Programmen, in der gewählten Sprache oder in allen, deren Werkzeug da ist.</summary>
    public Task KbTestsEcht(ProgramDocument d, bool alle)
    {
        EwPruefeVertrauen(d); KbZeige(d, "faelle"); var b = KbBuchVon(d); KbDa(Konsolenbuch.Fall(b)); Konsolenbuch.Bereit(b); var v = new Konsolenbuch.Vorrat(); foreach (var (_, p) in KbFaelle(b, (a, o) => Task.FromResult(Konsolenbuch.Sofort(b, a, o, v))).GetAwaiter().GetResult().Values) KbKiDraussen(p);
        var l = alle ? Konsolenbuch.Sprachen.Select(s => s.Id).ToArray() : [b.Sprache]; return DdArbeit(d, KonsoleKey, "Trendo baut und testet …", async ct =>
        {
            var saetze = new List<string>(); (string, string, Dictionary<string, (string?, Konsolenbuch.Probe)>)? merk = null; foreach (var sp in l)
            {
                var name = Konsolenbuch.Sprachen.First(s => s.Id == sp).Name; if (KonsolenBau.Fehlt(sp) is { } fehlt) { if (!alle) throw new InvalidOperationException(fehlt); saetze.Add($"{name}: nicht geprüft, das Werkzeug fehlt."); continue; }
                var bau = DdZwischen(); try { var r = await Task.Run(async () => { var f = await KonsolenBau.Bauen(b, sp, bau, ct); return await KbFaelle(b, (a, o) => KonsolenBau.Starten(f, a, o, KbZeit, ct, sp, b, true)); }, ct); saetze.Add(KbTestSatz(name, r)); if (merk is null || r.Values.Any(x => x.Item1 is not null)) merk = (KbTestStempel(b), name, r); } catch (InvalidOperationException e) { throw new InvalidOperationException(EwOhnePfad(e.Message, bau), e); } finally { DdWeg(bau); }
            }
            if (merk is { } m) _kbTest[d.Id] = m; return string.Join(" ", saetze);
        }, offen: true);
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction KbKiBefehl => new(new AssistAction("befehl.anlegen", "Neuen Befehl anlegen", ["befehl", "kommando", "unterbefehl", "rechnet", "berechnet", "ausgibt", "anlegen", "bau", "mach"],
        [new AssistParam("name", "Name des Befehls, ein Wort in Kleinbuchstaben ohne Umlaute"), new AssistParam("hilfe", "Erklärung in einem Satz"), new AssistParam("angaben", "Was man eingibt, getrennt durch |, je Angabe „name: zahl: Erklärung“ oder „name: text: Erklärung“", Required: false, Max: 2000, Multiline: true), new AssistParam("rechnung", "Rechnungen, getrennt durch |, je „ergebnis = formel“. Erlaubt: " + KbFormel.Hilfe, Required: false, Max: 1000), new AssistParam("ausgabe", "Text, den der Befehl ausgibt, Werte in geschweiften Klammern", Max: 2000, Multiline: true)]),
        (d, a) => { var b = KbBuchVon(d); var x = KbAusKi(b, a); (b.Ansicht, b.AktivBefehl, b.AktivTeil, b.AktivSchritt) = ("befehle", x.Id, "", 0); GeldSetzen(d, "Befehl von der KI", Konsolenbuch.Json(b)); _progMsg[KonsoleKey] = $"KI: Befehl „{x.Name}“ angelegt. Probier ihn aus."; }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Befehl dazu. Ein Rückgängig-Schritt nimmt ihn wieder heraus." };

    [GeneratedRegex(@"[^a-z0-9]+")] private static partial Regex KbKeinName();
    static string KbName(string t) { var s = KbKeinName().Replace(t.Trim().Trim('{', '}').ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss"), "-").Trim('-'); s = Regex.Replace(s, "-(?=[0-9])", ""); return s.Length > 31 ? s[..31].TrimEnd('-') : s; }
    /// <summary>Macht aus der KI-Antwort genau einen gültigen Befehl. Namen werden überall gleich geschrieben (Breite, breite und {Breite} sind dasselbe). Was nicht passt, wird mit Grund abgelehnt.</summary>
    public static KbBefehl KbAusKi(KbBuch b, IReadOnlyDictionary<string, string> a)
    {
        string W(string k) => (a.GetValueOrDefault(k) ?? "").Trim(); static string[] Teile(string t) => t.Split(t.Contains('|') ? ['|'] : new[] { '\n', ';' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); Exception Nein(string t) => new InvalidOperationException(t + " Nichts übernommen.");
        var wurzel = b.Befehle[0]; if (wurzel.Schritte.Count > 0) throw Nein("Dieses Programm hat keine Befehle, es macht selbst etwas."); var name = KbName(W("name")); if (!Konsolenbuch.NameOk(name)) throw Nein("Die KI hat keinen brauchbaren Namen geliefert."); if (Konsolenbuch.Unter(b, wurzel.Id).Any(x => x.Name == name)) throw Nein($"Den Befehl „{name}“ gibt es schon."); if (W("ausgabe").Length == 0) throw Nein("Die KI hat keine Ausgabe geliefert.");
        var x = new KbBefehl { Eltern = wurzel.Id, Name = name, Hilfe = W("hilfe").TrimEnd('.') is { Length: > 0 } h ? h.Length > 200 ? h[..200] : h : "Neuer Befehl" }; var namen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var t in wurzel.Teile) namen[t.Name] = t.Name;
        foreach (var z in Teile(W("angaben"))) { var f = z.Split(':', 3, StringSplitOptions.TrimEntries); var roh = f[0].TrimStart('-'); var n = KbName(roh); if (n.Length == 0 || x.Teile.Any(t => t.Name == n)) continue; var typ = f.Length > 1 ? f[1].ToLowerInvariant() : "text"; x.Teile.Add(new() { Art = "argument", Name = n, Pflicht = true, Typ = typ.Contains("ganz") ? "ganz" : typ.Contains("zahl") ? "zahl" : "text", Hilfe = f.Length > 2 && f[2].Length > 0 ? f[2].TrimEnd('.') : roh }); namen[roh] = namen[n] = n; }
        string Formel(string t) => Regex.Replace(t.Replace('×', '*').Replace('·', '*').Replace("{", "").Replace("}", ""), @"[\p{L}_][\p{L}\p{Nd}_]*(-[\p{L}][\p{L}\p{Nd}_]*)*", m => namen.GetValueOrDefault(m.Value, m.Value));
        foreach (var z in Teile(W("rechnung"))) { var i = z.IndexOf('='); if (i < 1) throw Nein($"Die Rechnung „{z}“ ist unvollständig."); var roh = z[..i].Trim().Trim('{', '}'); var n = KbName(roh); if (n.Length == 0) throw Nein($"Die Rechnung „{z}“ hat keinen Namen."); x.Schritte.Add(new() { Art = "rechne", Ziel = n, A = Formel(z[(i + 1)..].Trim()) }); namen[roh] = namen[n] = n; }
        x.Schritte.Add(new() { Art = "drucke", A = Regex.Replace(W("ausgabe"), @"\{([^{}]+)\}", m => "{" + (namen.TryGetValue(m.Groups[1].Value.Trim(), out var n) ? n : KbName(m.Groups[1].Value)) + "}") }); b.Befehle.Add(x); if (Konsolenbuch.Struktur(b) is { } s) throw Nein(s); if (Konsolenbuch.Pruefen(b).FirstOrDefault(f => f.Fehler && f.Befehl == x.Id) is { } p) throw Nein(p.Text); return x;
    }
    /// <summary>Lokale KIs: Es darf nur genau ein neuer Befehl dazukommen.</summary>
    public static string? KbKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Konsolenbuch.Lesen(vorher); var b = Konsolenbuch.Lesen(nachher); var alt = a.Befehle.Select(x => x.Id).ToHashSet(); var neu = b.Befehle.RemoveAll(x => !alt.Contains(x.Id)); (b.Ansicht, b.AktivBefehl, b.AktivTeil, b.AktivSchritt) = (a.Ansicht, a.AktivBefehl, a.AktivTeil, a.AktivSchritt); return neu <= 1 && Konsolenbuch.Json(a).ToJsonString() == Konsolenbuch.Json(b).ToJsonString() ? null : "Die KI darf in „Kommandozeilen-Programme“ nur einen neuen Befehl anlegen. Vorhandenes bleibt.";
    }
    public static string? KbClaudeCheck(JsonObject vorher, JsonObject nachher) { var b = Konsolenbuch.Lesen(nachher); return Konsolenbuch.Lesen(vorher).V == b.V ? null : "Die Fassung des Dokuments bleibt, wie sie ist."; }

    // ---------------- Programm ----------------

    ProgramExport KbProjekt(string sp, string name) => new("projekt-" + sp, $"Projekt in {name} (ZIP)", ".zip", (d, f) => { EwErwachsen(); var b = KbBuchVon(d); Konsolenbuch.Bereit(b); return RzAtomic(f, t => File.WriteAllBytes(t, EwDateien.Zip(KonsolenCode.Projekt(b, sp), b.Name))); });
    ProgramExport KbTextExport(string id, string label, string ext, Func<KbBuch, string> f) => new(id, label, ext, (d, z) => { if (ext != ".md") EwErwachsen(); var b = KbBuchVon(d); Konsolenbuch.Bereit(b); AtomicFile.WriteAllText(z, f(b)); return z; });
    static async Task<byte[]> KbFertig(ProgramDocument d, string o, CancellationToken ct)
    {
        var b = KbBuchVon(d); Konsolenbuch.Bereit(b); var p = KonsolenCode.Projekt(b, b.Sprache); var l = p.Where(x => x.Key is "LIESMICH.md" || x.Key.StartsWith("vervollstaendigung/", StringComparison.Ordinal)).Select(x => (x.Key, Encoding.UTF8.GetBytes(x.Value))).ToList();
        if (b.Sprache == "python") { l.Add((b.Name + ".pyz", KonsolenCode.Pyz(b))); return EwDateien.Zip(l, b.Name); } var f = await KonsolenBau.Bauen(b, b.Sprache, o, ct, true).ConfigureAwait(false); l.Add((Path.GetFileName(f.Exe), await File.ReadAllBytesAsync(f.Exe, ct).ConfigureAwait(false))); return EwDateien.Zip(l, b.Name);
    }

    ProgramSpec KbSpec() => new(KonsoleKey, KonsoleStudio, "Kommandozeilen-Programme")
    {
        Sentence = "Programme für die Kommandozeile aus Befehlen und Bausteinen bauen, testen und als C#, Python oder Rust mitnehmen.", Folder = "Kommandozeilen-Programme", FillHeight = true, ScrollWorkspace = true,
        GroupLevels = new() { ["Befehle"] = 0, ["Bausteine"] = 0, ["Ausprobieren"] = 0, ["Testfälle"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["kb-befehl", "kb-angabe", "kb-baustein", "kb-probe", "kb-tests"],
        Templates = [new("leer", "Neues Programm", "Leer, mit Hilfe und Version", () => Konsolenbuch.Json(Konsolenbuch.Leer())), new("notizen", "Notizen", "Merkt sich Notizen in einer Textdatei", () => Konsolenbuch.Json(Konsolenbuch.Notizen())), new("umrechnen", "Umrechnen", "Temperatur, Strecke und Mehrwertsteuer", () => Konsolenbuch.Json(Konsolenbuch.Umrechnen())), new("textwerkzeug", "Textwerkzeug", "Zählt, ersetzt und sortiert in Dateien", () => Konsolenbuch.Json(Konsolenbuch.Textwerkzeug()))],
        Ribbon =
        [
            ("Befehle", [
                new ProgramCmd("kb-befehl", "Befehl anlegen", d => { var b = KbBuchVon(d); if (b.Befehle.Count == 1 && b.Befehle[0].Schritte.Count == 0) KbErster(d); else KbNeuerBefehl(d, false); }) { NoKi = true }, new ProgramCmd("kb-unterbefehl", "Unterbefehl anlegen", d => KbNeuerBefehl(d, true), Level: 1, Tip: "Unter dem gewählten Befehl") { NoKi = true },
                new ProgramCmd("kb-angabe", "Angabe anlegen", d => KbNeueAngabe(d, "argument"), Tip: "Wert ohne Namen, zum Beispiel eine Datei") { NoKi = true }, new ProgramCmd("kb-option", "Option anlegen", d => KbNeueAngabe(d, "option"), Tip: "Wert mit Namen, zum Beispiel --anzahl 5") { NoKi = true }, new ProgramCmd("kb-schalter", "Schalter anlegen", d => KbNeueAngabe(d, "schalter"), Level: 1, Tip: "An oder aus, zum Beispiel --sortiert") { NoKi = true },
                new ProgramCmd("kb-angabe-weg", "Angabe entfernen", d => KbAngabeWeg(d), Level: 1) { NoKi = true }, new ProgramCmd("kb-befehl-weg", "Befehl entfernen", d => KbBefehlWeg(d), Level: 1) { NoKi = true },
            ]),
            ("Bausteine", [new ProgramCmd("kb-baustein", "Baustein anlegen", d => KbNeuerBaustein(d), Tip: "Ein Schritt: ausgeben, rechnen, Datei lesen …") { NoKi = true }, new ProgramCmd("kb-hoch", "Baustein nach oben", d => KbSchieben(d, -1), Level: 1) { NoKi = true }, new ProgramCmd("kb-runter", "Baustein nach unten", d => KbSchieben(d, 1), Level: 1) { NoKi = true }, new ProgramCmd("kb-baustein-weg", "Baustein entfernen", d => KbBausteinWeg(d), Level: 1) { NoKi = true }]),
            ("Ausprobieren", [new ProgramCmd("kb-pruefen", "Prüfen", d => KbPruefen(d), Tip: "Springt zur ersten Lücke") { NoKi = true }, new ProgramCmd("kb-probe", "Sofort ausprobieren", d => KbProbe(d), Tip: "Ohne Bauen, im Übungsordner") { NoKi = true }, new ProgramCmd("kb-echt", "Bauen und starten", d => _ = KbEcht(d), Tip: "In der gewählten Sprache, höchstens 15 Sekunden") { NoKi = true }, new ProgramCmd("kb-leeren", "Übungsordner leeren", d => KbLeeren(d), Level: 1) { NoKi = true }, EwVertrauenCmd(KonsoleKey, "kb")]),
            ("Testfälle", [new ProgramCmd("kb-merken", "Aufruf als Testfall merken", d => KbMerken(d)) { NoKi = true }, new ProgramCmd("kb-tests", "Testfälle prüfen", d => KbTests(d), Tip: "Sofort, ohne Bauen") { NoKi = true }, new ProgramCmd("kb-tests-echt", "Gebaut prüfen", d => _ = KbTestsEcht(d, false), Level: 1, Tip: "In der gewählten Sprache") { NoKi = true }, new ProgramCmd("kb-tests-alle", "In allen Sprachen prüfen", d => _ = KbTestsEcht(d, true), Level: 1) { NoKi = true }, new ProgramCmd("kb-uebernehmen", "Heutiges Ergebnis übernehmen", d => KbUebernehmen(d), Level: 1) { NoKi = true }, new ProgramCmd("kb-fall-weg", "Testfall entfernen", d => KbFallWeg(d), Level: 1) { NoKi = true }]),
            ("Ansehen", [.. Konsolenbuch.Ansichten.Select(a => new ProgramCmd("kb-v-" + a.Id, a.Name, d => KbZeige(d, a.Id)) { NoKi = true })]),
        ],
        MainStep = d => { var b = KbBuchVon(d); return b.Befehle.Count == 1 && b.Befehle[0].Schritte.Count == 0 ? "kb-befehl" : Konsolenbuch.Pruefen(b).Any(p => p.Fehler) ? "kb-pruefen" : b.Ansicht == "befehle" || b.Ansicht == "probe" && !_kbProbe.ContainsKey(d.Id) ? "kb-probe" : b.Faelle.Count == 0 || b.Ansicht == "probe" ? "kb-merken" : "kb-tests"; },
        Exports = SkEigeneNamen([EwBauExport("fertig", "Fertiges Programm (ZIP)", ".zip", KonsoleKey, KbFertig), .. Konsolenbuch.Sprachen.Select(s => KbProjekt(s.Id, s.Name)), KbTextExport("liesmich", "Anleitung (Markdown)", ".md", b => KonsolenCode.Anleitung(b, b.Sprache)), KbTextExport("powershell", "Tab-Vervollständigung PowerShell (PS1)", ".ps1", KonsolenCode.PowerShell), KbTextExport("bash", "Tab-Vervollständigung Bash (SH)", ".sh", KonsolenCode.Bash)],
            (d, n) => n == "fertig" ? "Programm " + Konsolenbuch.Sprachen.First(s => s.Id == KbBuchVon(d).Sprache).Name.Replace("#", "Sharp") : n == "projekt-csharp" ? "Projekt in CSharp" : null),
        SimpleExports = 4, KiActions = [KbKiBefehl], KiCheck = KiOderClaude(KbKiCheck, KbClaudeCheck), KiLocked = ["v"], KiDarfSichern = true,
        KiHint = "In „Kommandozeilen-Programme“ legst du mit „befehl.anlegen“ genau einen neuen Befehl an. Dein Plan hat immer genau einen Schritt. Beispiel: name „flaeche“, hilfe „Berechnet eine Fläche“, angaben „breite: zahl: Breite in Metern|hoehe: zahl: Höhe in Metern“, rechnung „ergebnis = rund(breite * hoehe, 2)“, ausgabe „{ergebnis} Quadratmeter“. Namen immer klein und ohne Umlaute. Ohne Rechnung bleibt „rechnung“ leer. Nimm nie „dokument.setzen“. Vorhandenes änderst du nicht.",
        FirstStep = new("Ersten Befehl anlegen", "Trendo legt einen Befehl an, der schon läuft. Danach änderst du ihn.", d => KbErster(d), d => { var b = KbBuchVon(d); return b.Befehle.Count == 1 && b.Befehle[0].Schritte.Count == 0; }) { Befehl = "kb-befehl" }, FirstStepStreifen = true,
        Workspace = KbWorkspace, DataCheck = d => KbBuchVon(d),
        Status = d => { var b = KbBuchVon(d); var n = b.Befehle.Count - 1; var f = Konsolenbuch.Pruefen(b).Count(p => p.Fehler); return $"{b.Name} {b.Version} · {(n == 1 ? "1 Befehl" : n + " Befehle")} · {(b.Faelle.Count == 1 ? "1 Testfall" : b.Faelle.Count + " Testfälle")} · {(f == 0 ? "bereit" : f == 1 ? "1 Fehler" : f + " Fehler")}"; },
        Help = "Ein Programm besteht aus Befehlen. Jeder Befehl nimmt Angaben und Optionen entgegen und arbeitet seine Bausteine von oben nach unten ab. In Texten holt {name} einen Wert, {{ und }} sind echte Klammern. Formeln: " + KbFormel.Hilfe + ". "
             + "--help, --version, Fehlermeldungen und Exitcodes macht Trendo: 0 heißt gut, 2 falsch aufgerufen, 1 ein Fehler, andere vergibst du mit „Beenden“. Ergebnisse gehen in die Ausgabe, Hinweise und Fehler in den Fehlerkanal. "
             + "Die Sofort-Probe läuft in Trendo und sieht nur den Übungsordner. „Bauen und starten“ erzeugt das echte Programm. Zugangsschlüssel nimmt das Programm nur aus Umgebungsvariablen, nie als Option. Im Probelauf sind sie leer.",
    };
}
