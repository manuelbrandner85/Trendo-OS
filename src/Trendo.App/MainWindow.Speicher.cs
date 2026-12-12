using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Shell;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821a (Etappe 0.9.139 „System“): Studio „Speicher aufräumen“ (STUDIO-DISKCLEAN-01) als Programm der Hülle.
/// Oben Laufwerke und Kennzahlen, links die Belegung als Kacheln (wie WinDirStat/TreeSize) mit Ordnerliste für die Tastatur, rechts die Listen
/// „Groß“, „Alt“, „Doppelt“, „Sicher“ und der Plan. Geändert wird nur nach Plan → Vorschau → „Ja“: alles wandert in den Papierkorb und lässt sich zurückholen.
/// System-, Programm- und Trendo-Ordner sind gesperrt; ein Kinderprofil ändert nichts. Kern: <see cref="Speicher"/>. Bericht als CSV und PDF.</summary>
public partial class MainWindow
{
    public const string SpeicherKey = "speicher-programm";
    public const string SpeicherStudio = "STUDIO-DISKCLEAN-01";

    /// <summary>Tests: eigene Orte (Testordner statt echter Laufwerke). null = echte Orte; im Testmodus (Isolated) immer ein Testordner.</summary>
    public static Func<SpeicherOrte>? SpeicherOrteOverride { get; set; }
    /// <summary>Tests: „jetzt“ der System-Studios festlegen (Alter von Dateien, Zeitstempel). null = Uhr des Rechners.</summary>
    public static Func<DateTimeOffset>? SysJetztOverride { get; set; }
    static DateTimeOffset SysJetzt => SysJetztOverride?.Invoke() ?? DateTimeOffset.Now;

    readonly Dictionary<string, DiskMap.Node> _dcNode = [];
    readonly Dictionary<string, string> _dcZoom = [];
    readonly Dictionary<string, string> _dcTab = [];
    readonly HashSet<string> _dcFrage = [];
    readonly Dictionary<string, CancellationTokenSource> _dcLauf = [];

    private void InitSpeicher() => RegisterProgram(FachTabs, DcSpec(), "speicher aufräumen", "speicherplatz", "festplatte voll", "platz schaffen", "aufräumen", "große dateien", "doppelte dateien", "duplikate", "temp", "temporäre dateien", "windirstat", "treesize", "wiztree", "speicheroptimierung");

    // ---------------- Orte und Zustand ----------------

    /// <summary>Wo darf Trendo lesen, was ist gesperrt? Im Testmodus nur ein Ordner im Testbereich – nie echte Laufwerke.</summary>
    public SpeicherOrte DcOrte()
    {
        if (SpeicherOrteOverride is { } o) return o();
        if (_opt.Isolated || !OperatingSystem.IsWindows())
        {
            var root = Path.Combine(Files.Root ?? Path.Combine(_core.DataRoot, "dateien-test"), "speicher");
            return new(Path.Combine(root, "temp"), Path.Combine(root, "downloads"), [Path.Combine(root, "gesperrt")], () => null, [root]);
        }
        return SpeicherOrte.Windows([_core.DataRoot], Trendo.Core.Sys.Aufraeumen.WindowsPapierkorb.Stand); // T-0821i: voll benannt, weil T-0821c eine gleichnamige App-Klasse (IPapierkorb) mitbringt
    }

    Action<string>? DcPapierkorb => _opt.Isolated || Files.Root is not null || !OperatingSystem.IsWindows() ? null : FileBrowser.SystemRecycle;

    public static SpeicherBuch DcBuch(ProgramDocument d) => Speicher.Lesen(d.Data);
    static void DcSpeichern(ProgramDocument d, SpeicherBuch b, string label) => GeldSetzen(d, label, Speicher.Json(b));
    public bool DcLaeuft(ProgramDocument d) => _dcLauf.ContainsKey(d.Id);

    /// <summary>T-0821a (Sicherheitsprüfung): Kinderprofil liest nur Ordner, die auch die Dateiauswahl im Kinderprofil zeigt.</summary>
    public const string DcKindNurFreigabe = "Im Kinderprofil liest „Speicher aufräumen“ nur freigegebene Ordner – keine Laufwerke, keine Systemordner. Es wurde nichts eingelesen.";

    /// <summary>T-0821a (Sicherheitsprüfung): Systemänderungen löst nur ein Mensch aus. Die KI darf sie vorschlagen, nie selbst klicken – auch nicht mit Zustimmungskarte.</summary>
    public const string SysNurMensch = "Das ändert dein System – das bestätigst du selbst mit einem Klick auf „Ja“. Die KI darf es nur vorschlagen. Es wurde nichts geändert.";

    /// <summary>Für Tests: einen Schritt so ausführen, als würde ihn die KI auslösen (<see cref="KiStepGuarded"/>).</summary>
    public Task<string?> KiSchrittAusfuehren(string page, Action schritt) => KiStepGuarded(page, () => { schritt(); return Task.CompletedTask; });

    // ---------------- Befehle ----------------

    /// <summary>Ordner einlesen (im Hintergrund, abbrechbar). Ist das Dokument danach geschlossen, wird nichts übernommen.</summary>
    public async Task DcEinlesen(ProgramDocument d, string ordner)
    {
        if (_dcLauf.ContainsKey(d.Id)) { _progMsg[SpeicherKey] = "Es wird gerade schon eingelesen – bitte warten oder „Abbrechen“."; Show(SpeicherKey); return; }
        // T-0821a (Sicherheitsprüfung): Kinderprofile lesen nur freigegebene Ordner (wie die Dateiauswahl), keine Laufwerke, kein Temp
        var kind = !CanManageSoftware;
        if (kind && !KidPickAllowed(ordner))
        {
            _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "speicher.einlesen");
            _progMsg[SpeicherKey] = DcKindNurFreigabe; Show(SpeicherKey); return;
        }
        var b = DcBuch(d); var jetzt = SysJetzt; var orte = DcOrte();
        var cts = new CancellationTokenSource(); _dcLauf[d.Id] = cts;
        var letzte = DateTime.MinValue;
        var fortschritt = new Progress<ScanFortschritt>(f =>
        {
            if ((DateTime.UtcNow - letzte).TotalMilliseconds < 400) return; letzte = DateTime.UtcNow;
            _progMsg[SpeicherKey] = $"Lese ein … {f.Dateien:N0} Dateien – {f.Text}"; if (CurrentView == SpeicherKey) Show(SpeicherKey);
        });
        _progMsg[SpeicherKey] = $"Lese „{ordner}“ ein …"; Show(SpeicherKey);
        try
        {
            var node = await Task.Run(() => { var n = Speicher.Einlesen(b, ordner, jetzt, fortschritt, cts.Token); if (!kind) Speicher.KategorienLesen(b, orte, jetzt); return n; }, cts.Token);
            if (!ProgramDocs(SpeicherKey).Contains(d)) return;
            DcSpeichern(d, b, "Eingelesen"); _dcNode[d.Id] = node; _dcZoom.Remove(d.Id); _progErr.Remove(SpeicherKey);
            _progMsg[SpeicherKey] = $"Eingelesen: {Speicher.Groesse(b.Gesamt)} in {b.Dateien:N0} Dateien" + (b.Unlesbar > 0 ? $" – {b.Unlesbar} Ordner ließen sich nicht lesen (ohne Rechte), sie fehlen in der Summe." : ".")
                + $" {b.Gross.Count} große, {b.Alt.Count} alte Dateien, {b.Doppelt.Count} Gruppen doppelter Dateien.";
            _core.Audit.Append(CurrentPrincipal.Name, "speicher.einlesen", $"{b.Dateien} Dateien");
        }
        catch (OperationCanceledException) { _progMsg[SpeicherKey] = "Einlesen abgebrochen – nichts übernommen."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            var fe = FriendlyError.From(ex); _progMsg[SpeicherKey] = fe.Sentence; _progErr[SpeicherKey] = (fe, () => _ = DcEinlesen(d, ordner));
        }
        finally { _dcLauf.Remove(d.Id); cts.Dispose(); if (CurrentView == SpeicherKey) Show(SpeicherKey); }
    }

    public void DcAbbrechen(ProgramDocument d) { if (NurPersonSperre(SpeicherKey, "Abbrechen")) return; if (_dcLauf.TryGetValue(d.Id, out var c)) c.Cancel(); } // T-0821i Nachtrag (Befund 4)

    async Task DcOrdnerWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(SpeicherKey, "Ordner einlesen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (await PickFolderPath("Ordner zum Aufräumen einlesen") is { } f) await DcEinlesen(d, f);
    }

    /// <summary>Nur die sicheren Kategorien neu prüfen (Temp, Download-Altlasten, Papierkorb) – ohne einen Ordner einzulesen.</summary>
    public void DcKategorien(ProgramDocument d)
    {
        if (NurPersonSperre(SpeicherKey, "Sichere Kategorien prüfen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "speicher.kategorien"); throw new UnauthorizedAccessException(DcKindNurFreigabe); }
        var b = DcBuch(d); Speicher.KategorienLesen(b, DcOrte(), SysJetzt); DcSpeichern(d, b, "Kategorien geprüft");
        _dcTab[d.Id] = "sicher";
        _progMsg[SpeicherKey] = "Geprüft: " + string.Join(", ", b.Kategorien.Select(k => $"{k.Name} {Speicher.Groesse(k.Bytes)}")) + ". Nichts geändert.";
    }

    public PlanEintrag DcPlanen(ProgramDocument d, string pfad, string grund)
    {
        var b = DcBuch(d); var x = Speicher.Planen(b, pfad, grund, DcOrte()); DcSpeichern(d, b, "In den Plan");
        _dcFrage.Remove(d.Id);
        _progMsg[SpeicherKey] = $"„{Path.GetFileName(x.Pfad)}“ ({Speicher.Groesse(x.Bytes)}) steht im Plan – noch nichts verschoben.";
        return x;
    }

    /// <summary>Alle Einträge einer sicheren Kategorie in den Plan (übersprungen wird, was schon geplant oder inzwischen gesperrt ist).</summary>
    public int DcKategorieInPlan(ProgramDocument d, string id)
    {
        var b = DcBuch(d); var k = b.Kategorien.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException("Diese Kategorie gibt es nicht – bitte neu prüfen.");
        if (k.NurAnzeigen) throw new InvalidOperationException(k.Hinweis);
        var orte = DcOrte(); var n = 0; var nicht = 0;
        foreach (var e in k.Eintraege)
            try { Speicher.Planen(b, e.Pfad, k.Name, orte); n++; }
            catch (Exception ex) when (ex is ArgumentException or FileNotFoundException) { nicht++; }
        if (n == 0) throw new InvalidOperationException(nicht > 0 ? "Alles aus dieser Kategorie steht schon im Plan oder ist inzwischen weg." : "In dieser Kategorie ist nichts zu tun.");
        DcSpeichern(d, b, k.Name + " in den Plan"); _dcFrage.Remove(d.Id); _dcTab[d.Id] = "plan";
        _progMsg[SpeicherKey] = $"{n} Einträge aus „{k.Name}“ im Plan" + (nicht > 0 ? $" ({nicht} übersprungen)" : "") + " – noch nichts verschoben.";
        return n;
    }

    public void DcAusPlan(ProgramDocument d, string id)
    {
        var b = DcBuch(d); var x = b.Plan.FirstOrDefault(p => p.Id == id && p.Status == "geplant"); if (x is null) return;
        b.Plan.Remove(x); DcSpeichern(d, b, "Aus dem Plan"); _dcFrage.Remove(d.Id);
    }

    /// <summary>„Plan ausführen …“: zeigt die Vorschau mit Ja-Knopf. Ein Kinderprofil bekommt einen klaren Satz und keinen Ja-Knopf.</summary>
    public void DcFragen(ProgramDocument d)
    {
        if (NurPersonSperre(SpeicherKey, "Plan ausführen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = DcBuch(d);
        if (!b.Plan.Any(p => p.Status == "geplant")) throw new InvalidOperationException("Der Plan ist leer – erst Dateien mit „In den Plan“ vormerken.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "speicher.aufraeumen"); throw new UnauthorizedAccessException(SystemRechte.NurErwachseneSystem); }
        _dcFrage.Add(d.Id); _dcTab[d.Id] = "plan";
        _progMsg[SpeicherKey] = $"Bitte prüfen: {b.Plan.Count(p => p.Status == "geplant")} Einträge ({Speicher.Groesse(Speicher.Geplant(b))}) in den Papierkorb legen?";
    }

    /// <summary>Nach „Ja“: Plan ausführen (Papierkorb, nie endgültig). Ohne vorherige Frage passiert nichts.</summary>
    public AusfuehrErgebnis DcJa(ProgramDocument d)
    {
        if (KiActing) throw new UnauthorizedAccessException(SysNurMensch);
        if (!_dcFrage.Remove(d.Id)) throw new InvalidOperationException("Bitte zuerst „Plan ausführen …“ wählen und die Vorschau bestätigen.");
        var b = DcBuch(d);
        var r = Speicher.Ausfuehren(b, Files, DcPapierkorb, DcOrte(), CurrentPrincipal, SysJetzt, ja: true, _core.Audit);
        DcSpeichern(d, b, "Aufgeräumt");
        foreach (var p in b.Plan.Where(p => p.Status == "papierkorb")) DcAusBaum(d, p.Pfad);
        _progMsg[SpeicherKey] = $"{r.Verschoben} in den Papierkorb ({Speicher.Groesse(r.Bytes)})" + (r.Uebersprungen > 0 ? $", {r.Uebersprungen} übersprungen" : "") + (r.Fehler > 0 ? $", {r.Fehler} Fehler" : "")
            + ". Zurückholen geht in der Planliste." + (r.Meldungen.Count > 0 ? " " + string.Join(" · ", r.Meldungen.Take(3)) : "");
        return r;
    }

    public void DcZurueck(ProgramDocument d, string id)
    {
        if (KiActing) throw new UnauthorizedAccessException(SysNurMensch);
        var b = DcBuch(d); Speicher.Zurueckholen(b, id, Files, DcOrte(), CurrentPrincipal, SysJetzt, _core.Audit); DcSpeichern(d, b, "Zurückgeholt");
        _progMsg[SpeicherKey] = "Zurückgeholt: " + Path.GetFileName(b.Plan.First(p => p.Id == id).Pfad) + " – liegt wieder am alten Platz.";
    }

    void DcAusBaum(ProgramDocument d, string pfad)
    {
        if (!_dcNode.TryGetValue(d.Id, out var root)) return;
        var n = DcFinde(root, pfad); if (n?.Parent is not { } p) return;
        p.Children.Remove(n);
        for (var x = p; x is not null; x = x.Parent) { x.Bytes = Math.Max(0, x.Bytes - n.Bytes); x.Files = Math.Max(0, x.Files - (n.IsDir ? n.Files : 1)); }
    }

    static DiskMap.Node? DcFinde(DiskMap.Node n, string pfad)
    {
        if (n.Path.Equals(pfad, StringComparison.OrdinalIgnoreCase)) return n;
        foreach (var c in n.Children)
            if (pfad.StartsWith(c.Path, StringComparison.OrdinalIgnoreCase) && DcFinde(c, pfad) is { } f) return f;
        return null;
    }

    public void DcEinstellung(ProgramDocument d, string feld, string wert)
    {
        if (!int.TryParse((wert ?? "").Trim(), out var n)) throw new ArgumentException("Bitte eine ganze Zahl eintragen.");
        var b = DcBuch(d); var e = b.Einstellungen;
        (int min, int max) = feld switch { "gross" => (1, 1_000_000), "alt" => (30, 10_000), "download" => (1, 3650), "temp" => (1, 365), "doppelt" => (1, 10_000_000), _ => throw new ArgumentException("Unbekannte Einstellung.") };
        if (n < min || n > max) throw new ArgumentException($"Erlaubt sind {min} bis {max}.");
        switch (feld) { case "gross": e.GrossMb = n; break; case "alt": e.AltTage = n; break; case "download": e.DownloadTage = n; break; case "temp": e.TempTage = n; break; default: e.DoppeltMinKb = n; break; }
        DcSpeichern(d, b, "Einstellung");
        _progMsg[SpeicherKey] = "Gilt beim nächsten Einlesen.";
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Aufräumen vorschlagen“: Die KI merkt Dateien aus den gefundenen Listen für den Plan vor – sie verschiebt nichts.
    /// Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt. Ausführen tut nur die Person mit „Plan ausführen …“ und „Ja“.</summary>
    ProgramKiAction DcKiVorschlag => new(new AssistAction("aufraeumen.vorschlagen", "Dateien aus den gefundenen Listen für den Aufräum-Plan vormerken (es wird nichts verschoben)",
        ["aufräumen", "aufraeumen", "platz", "speicher", "vorschlagen", "vormerken", "plan", "groß", "alt", "doppelt", "weg", "löschen"],
        [new AssistParam("pfade", "Vollständige Pfade aus den Listen, mit Semikolon getrennt"), new AssistParam("grund", "Kurzer Grund in Alltagswörtern", Required: false, Default: "Vorschlag der KI")]),
        (d, a) =>
        {
            var pfade = (a.GetValueOrDefault("pfade") ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (pfade.Count == 0) throw new InvalidOperationException("Die KI hat keine Pfade genannt. Nichts übernommen.");
            if (pfade.Count > 200) throw new InvalidOperationException("Die KI hat mehr als 200 Pfade genannt. Nichts übernommen.");
            var grund = (a.GetValueOrDefault("grund") ?? "").Trim(); if (grund.Length == 0) grund = "Vorschlag der KI";
            var b = DcBuch(d); var vorher = BizJson.Clone(b); var orte = DcOrte();
            // T-0821k W3: Die KI sieht Pfade geschwärzt („<benutzer>“) und nennt sie so zurück – Trendo ordnet sie dem echten Eintrag zu (eindeutig, sonst bleibt der Text und Planen lehnt ab)
            pfade = [.. pfade.Select(p => Speicher.KiPfad(b, p) ?? p).Distinct(StringComparer.OrdinalIgnoreCase)];
            foreach (var p in pfade) Speicher.Planen(b, p, "KI: " + grund, orte);
            if (Speicher.KiPruefen(vorher, b) is { } why) throw new InvalidOperationException(why + " Nichts übernommen.");
            DcSpeichern(d, b, "Vorschlag der KI"); _dcTab[d.Id] = "plan";
            _progMsg[SpeicherKey] = $"KI: {pfade.Count} Einträge ({Speicher.Groesse(b.Plan.Where(x => pfade.Contains(x.Pfad, StringComparer.OrdinalIgnoreCase)).Sum(x => x.Bytes))}) vorgemerkt – verschoben wird erst nach „Plan ausführen …“ und deinem Ja.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Einträge in den Plan – verschoben wird dann noch nichts. Ein Rückgängig-Schritt nimmt sie wieder heraus." };

    /// <summary>Die KI sieht nur die gefundenen Listen (gekürzt), nicht den ganzen Baum.</summary>
    static JsonObject DcKiView(JsonObject data) => Speicher.Json(Speicher.KiSicht(Speicher.Lesen(data)));

    ProgramSpec DcSpec() => new(SpeicherKey, SpeicherStudio, "Speicher aufräumen")
    {
        Sentence = "Sehen, was den Platz belegt – als Kacheln und Liste; große, alte und doppelte Dateien finden; Temp und Download-Altlasten prüfen. Weg kommt nur, was du planst und mit Ja bestätigst – immer in den Papierkorb.",
        Folder = "Speicher",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Einlesen"] = 0, ["Aufräumen"] = 0 },
        Templates = [new("leer", "Neuer Aufräum-Bericht", "Ordner oder Laufwerk einlesen, dann planen", Speicher.Neu)],
        Ribbon =
        [
            ("Einlesen", [
                new ProgramCmd("dc-ordner", "Ordner einlesen …", d => _ = DcOrdnerWaehlen(d), Tip: "Ordner wählen – Trendo liest nur, es ändert nichts") { NurPerson = true },
                new ProgramCmd("dc-kategorien", "Sichere Kategorien prüfen", d => DcKategorien(d), Tip: "Temp-Dateien, Download-Altlasten und Papierkorb – nur lesen") { NurPerson = true },
                new ProgramCmd("dc-abbrechen", "Abbrechen", d => DcAbbrechen(d), Tip: "Laufendes Einlesen anhalten", Level: 1) { NurPerson = true },
            ]),
            ("Aufräumen", [
                new ProgramCmd("dc-ausfuehren", "Plan ausführen …", d => DcFragen(d), Tip: "Zeigt erst die Vorschau – verschoben wird nur nach deinem Ja, in den Papierkorb") { NurPerson = true },
            ]),
        ],
        PrimaryExport = "csv",
        MainStep = d => DcBuch(d) is var b && b.Plan.Any(p => p.Status == "geplant") && CanManageSoftware ? "dc-ausfuehren" : b.Ordner.Length > 0 && b.Kategorien.Count == 0 ? "dc-kategorien" : "dc-ordner", // T-0821k4
        Exports =
        [
            new("csv", "Bericht als Tabelle (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Speicher.Csv(DcBuch(d)), new System.Text.UTF8Encoding(true)))),
            new("pdf", "Bericht (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Speicher.Pdf(DcBuch(d), t))),
        ],
        SimpleExports = 2,
        KiActions = [DcKiVorschlag],
        KiCheck = (a, b) => Speicher.KiPruefen(Speicher.Lesen(a), Speicher.Lesen(b)),
        KiView = DcKiView,
        KiNurSicht = true, KiSichtExporte = ["csv", "pdf"], // T-0821a Befund 7: Claude bekommt nur die gekürzte Sicht, auch über Export und Speichern
        KiHint = "In „Speicher aufräumen“ merkst du mit „aufraeumen.vorschlagen“ Dateien für den Plan vor: pfade (vollständige Pfade genau so, wie sie in den Listen gross, alt, doppelt oder kategorien stehen, mit Semikolon getrennt) und grund. "
               + "Schlag nur vor, was wirklich entbehrlich wirkt (Installationsdateien, alte Temp-Dateien, die zweite Kopie doppelter Dateien) – keine Fotos oder Dokumente, nur weil sie alt sind. Du verschiebst und löschst nichts; das tut die Person mit Ja.",
        FirstStepStreifen = true, FirstStep = new("Ordner einlesen", "Wähle einen Ordner (z. B. Downloads oder ein Laufwerk). Trendo liest nur – danach siehst du, was den Platz belegt, und planst in Ruhe.",
            d => _ = DcOrdnerWaehlen(d), d => DcBuch(d) is { Ordner.Length: 0, Kategorien.Count: 0 }) { Befehl = "dc-ordner" },
        Workspace = DcWorkspace, DataCheck = d => DcBuch(d),
        Properties = DcProperties,
        Status = d =>
        {
            var b = DcBuch(d); var g = b.Plan.Count(p => p.Status == "geplant");
            return (b.Ordner.Length > 0 ? $"{b.Ordner} · {Speicher.Groesse(b.Gesamt)} in {b.Dateien:N0} Dateien" : "Noch nichts eingelesen") + $" · Plan: {g} ({Speicher.Groesse(Speicher.Geplant(b))})";
        },
        Help = "So gehst du vor: 1. Ordner oder Laufwerk einlesen – Trendo liest nur. 2. In den Kacheln siehst du, was am meisten Platz belegt (Klick wählt, zweiter Klick auf einen Ordner geht hinein); die Liste darunter geht auch mit der Tastatur. "
             + "3. Rechts findest du große, alte und doppelte Dateien (doppelt = gleiche Größe und gleicher Inhalt, per SHA-256 geprüft) und sichere Kategorien wie alte Temp-Dateien. 4. Mit „In den Plan“ merkst du vor; „Plan ausführen …“ zeigt die genaue Liste, erst „Ja“ legt alles in den Papierkorb. "
             + "Jeder Eintrag lässt sich in der Planliste zurückholen. Windows-, Programm- und Trendo-Ordner, ganze Laufwerke und Systemdateien sind gesperrt. Den Papierkorb leert Trendo nie – das machst du selbst. Ein Kinderprofil kann nur ansehen.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control DcWorkspace(ProgramDocument d)
    {
        var b = DcBuch(d); var orte = DcOrte();
        var root = new StackPanel { Name = "dc-work", [WorkSurface.KindProperty] = "Belegung als Kacheln mit Listen und Aufräum-Plan (wie WinDirStat)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) };

        // Kopf: Laufwerke, Kennzahlen
        var kopf = new WrapPanel { Name = "dc-kopf" };
        foreach (var (lw, i) in orte.Laufwerke.Select((x, i) => (x, i)))
        {
            var p = lw; string frei = "";
            try { if (Path.GetPathRoot(p) is { Length: > 0 } r && p.Equals(r, StringComparison.OrdinalIgnoreCase)) { var di = new DriveInfo(r); frei = $" – {Speicher.Groesse(di.AvailableFreeSpace)} frei von {Speicher.Groesse(di.TotalSize)}"; } }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { frei = " – Größe nicht lesbar"; }
            if (!CanManageSoftware) break; // T-0821a (Sicherheitsprüfung): Kinderprofile lesen keine ganzen Laufwerke
            var k = GeldKnopf("dc-lw-" + i, p + frei, () => _ = DcEinlesen(d, p), "Dieses Laufwerk einlesen (nur lesen)");
            k.IsEnabled = !DcLaeuft(d); kopf.Children.Add(k);
        }
        var ord = GeldKnopf("dc-ordner-knopf", "Ordner einlesen …", () => _ = DcOrdnerWaehlen(d)); ord.IsEnabled = !DcLaeuft(d); kopf.Children.Add(ord);
        if (DcLaeuft(d)) kopf.Children.Add(GeldKnopf("dc-abbrechen-knopf", "Abbrechen", () => DcAbbrechen(d)));
        root.Children.Add(kopf);
        var zahlen = new WrapPanel();
        zahlen.Children.Add(GeldKennzahl("dc-k-gesamt", "Eingelesen", b.Ordner.Length > 0 ? Speicher.Groesse(b.Gesamt) : "–"));
        zahlen.Children.Add(GeldKennzahl("dc-k-dateien", "Dateien", b.Dateien.ToString("N0", GeldDe)));
        zahlen.Children.Add(GeldKennzahl("dc-k-doppelt", "Doppelt belegt", Speicher.Groesse(b.Doppelt.Sum(g => g.Bytes * (g.Dateien.Count - 1)))));
        zahlen.Children.Add(GeldKennzahl("dc-k-plan", "Im Plan", Speicher.Groesse(Speicher.Geplant(b)), Speicher.Geplant(b) > 0 ? Accent : null));
        if (b.Unlesbar > 0) zahlen.Children.Add(GeldKennzahl("dc-k-unlesbar", "Nicht lesbar", $"{b.Unlesbar} Ordner", K4Warn));
        root.Children.Add(zahlen);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,12,2*") };
        grid.Children.Add(GeldKarte(DcKarte(d, b), "dc-karte"));
        var rechts = GeldKarte(DcListen(d, b), "dc-listen"); Grid.SetColumn(rechts, 2); grid.Children.Add(rechts);
        root.Children.Add(grid);
        return root;
    }

    Control DcKarte(ProgramDocument d, SpeicherBuch b)
    {
        var sp = new StackPanel { Spacing = Raster.A8 };
        if (!_dcNode.TryGetValue(d.Id, out var top) && Speicher.Knoten(b) is { } k) _dcNode[d.Id] = top = k;
        if (top is null) { sp.Children.Add(H("Belegung", Schrift.Zwischentitel)); sp.Children.Add(P("Noch nichts eingelesen – oben ein Laufwerk oder „Ordner einlesen …“ wählen.", Muted, Schrift.Text)); return sp; }
        var akt = _dcZoom.TryGetValue(d.Id, out var z) && DcFinde(top, z) is { IsDir: true } zn ? zn : top;
        var zeile = new DockPanel();
        if (akt.Parent is { } eltern)
        {
            var hoch = GeldKnopf("dc-hoch", "Eine Ebene hoch", () => { _dcZoom[d.Id] = eltern.Path; Show(SpeicherKey); });
            DockPanel.SetDock(hoch, Avalonia.Controls.Dock.Right); zeile.Children.Add(hoch);
        }
        zeile.Children.Add(new TextBlock { Name = "dc-pfad", Text = $"{akt.Path} – {Speicher.Groesse(akt.Bytes)}", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(zeile);
        var geplant = DcBuch(d).Plan.Where(p => p.Status == "geplant").Select(p => p.Pfad).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var map = new DiskMapView { Name = "dc-kacheln", Root = akt, Height = 340, Marked = geplant };
        map.Select = n => { map.Selected = n; map.InvalidateVisual(); _progMsg[SpeicherKey] = $"{n.Path} – {Speicher.Groesse(n.Bytes)}" + (n.IsDir ? $", {n.Files:N0} Dateien. Nochmal klicken: hinein." : "."); Show(SpeicherKey); };
        map.Open = n => { _dcZoom[d.Id] = n.Path; Show(SpeicherKey); };
        AutomationProperties.SetName(map, $"Kachelkarte von {akt.Name}: Fläche nach Größe. Die Liste darunter zeigt dieselben Einträge für die Tastatur.");
        sp.Children.Add(map);

        // Liste derselben Ebene – mit Tastatur und Screenreader bedienbar
        sp.Children.Add(H("Größte Einträge hier", Schrift.Text));
        var liste = new StackPanel { Name = "dc-ebene", Spacing = 2 };
        var i = 0;
        foreach (var c in akt.Children.OrderByDescending(c => c.Bytes).Take(25))
        {
            var n = c; var anteil = akt.Bytes > 0 ? (double)c.Bytes / akt.Bytes : 0;
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,90,Auto,Auto") };
            row.Children.Add(new TextBlock { Text = (c.IsDir ? "Ordner: " : "") + c.Name, Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
            var gr = new TextBlock { Text = Speicher.Groesse(c.Bytes) + $" ({anteil:P0})", Foreground = Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(gr, 1); row.Children.Add(gr);
            if (c.IsDir && c.Children.Count > 0)
            {
                var o = GeldKnopf($"dc-ebene-{i}-oeffnen", "Öffnen", () => { _dcZoom[d.Id] = n.Path; Show(SpeicherKey); }); AutomationProperties.SetName(o, "Ordner " + c.Name + " öffnen");
                o.Margin = new Thickness(Raster.A8, 0, 0, 0); Grid.SetColumn(o, 2); row.Children.Add(o);
            }
            var plan = GeldKnopf($"dc-ebene-{i}-plan", geplant.Contains(c.Path) ? "Im Plan" : "In den Plan", () => ProgramRun(SpeicherKey, () => DcPlanen(d, n.Path, "Aus der Kachelkarte")));
            plan.IsEnabled = !geplant.Contains(c.Path); AutomationProperties.SetName(plan, c.Name + " in den Plan"); plan.Margin = new Thickness(Raster.A8, 0, 0, 0);
            Grid.SetColumn(plan, 3); row.Children.Add(plan);
            liste.Children.Add(row); i++;
        }
        if (akt.Children.Count == 0) liste.Children.Add(P("Dieser Ordner ist leer.", Muted));
        sp.Children.Add(liste);
        return sp;
    }

    Control DcListen(ProgramDocument d, SpeicherBuch b)
    {
        var tab = _dcTab.GetValueOrDefault(d.Id, _dcFrage.Contains(d.Id) ? "plan" : "gross");
        var sp = new StackPanel { Spacing = Raster.A8 };
        var reiter = new WrapPanel { Name = "dc-reiter" };
        foreach (var (id, text) in new[] { ("gross", $"Groß ({b.Gross.Count})"), ("alt", $"Alt ({b.Alt.Count})"), ("doppelt", $"Doppelt ({b.Doppelt.Count})"), ("sicher", "Sicher"), ("plan", $"Plan ({b.Plan.Count(p => p.Status == "geplant")})") })
        {
            var t = id; var on = id == tab;
            var k = new Button { Name = "dc-tab-" + id, Content = text, Padding = new Thickness(12, 4), Margin = new Thickness(0, 0, 6, 6), Background = on ? GeldWahl : Brushes.Transparent,
                BorderBrush = on ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(k, text + (on ? " (gewählt)" : "")); k.Click += (_, _) => { _dcTab[d.Id] = t; Show(SpeicherKey); };
            reiter.Children.Add(k);
        }
        sp.Children.Add(reiter);
        var geplant = b.Plan.Where(p => p.Status == "geplant").Select(p => p.Pfad).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Control Zeile(string name, string text, string info, string pfad, string grund)
        {
            var row = new DockPanel { Margin = new Thickness(0, 2) };
            var k = GeldKnopf(name, geplant.Contains(pfad) ? "Im Plan" : "In den Plan", () => ProgramRun(SpeicherKey, () => DcPlanen(d, pfad, grund)));
            k.IsEnabled = !geplant.Contains(pfad); AutomationProperties.SetName(k, Path.GetFileName(pfad) + " in den Plan"); ToolTip.SetTip(k, pfad);
            DockPanel.SetDock(k, Avalonia.Controls.Dock.Right); row.Children.Add(k);
            row.Children.Add(new StackPanel { Children = {
                new TextBlock { Text = text, Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = info, Foreground = Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } });
            return row;
        }
        switch (tab)
        {
            case "gross":
                sp.Children.Add(P($"Dateien ab {b.Einstellungen.GrossMb} MB, größte zuerst.", Muted));
                foreach (var (f, i) in b.Gross.Take(40).Select((x, i) => (x, i))) sp.Children.Add(Zeile($"dc-gross-{i}", Path.GetFileName(f.Pfad), $"{Speicher.Groesse(f.Bytes)} · {SysZeit.TextOf(f.Geaendert)} · {Path.GetDirectoryName(f.Pfad)}", f.Pfad, "Große Datei"));
                if (b.Gross.Count == 0) sp.Children.Add(P(b.Ordner.Length == 0 ? "Erst einlesen." : "Keine großen Dateien gefunden.", Muted, Schrift.Text));
                break;
            case "alt":
                sp.Children.Add(P($"Seit {b.Einstellungen.AltTage} Tagen nicht geändert und mindestens {b.Einstellungen.AltMinMb} MB groß.", Muted));
                foreach (var (f, i) in b.Alt.Take(40).Select((x, i) => (x, i))) sp.Children.Add(Zeile($"dc-alt-{i}", Path.GetFileName(f.Pfad), $"{Speicher.Groesse(f.Bytes)} · zuletzt {SysZeit.TextOf(f.Geaendert)}", f.Pfad, "Lange nicht benutzt"));
                if (b.Alt.Count == 0) sp.Children.Add(P(b.Ordner.Length == 0 ? "Erst einlesen." : "Keine alten Dateien gefunden.", Muted, Schrift.Text));
                break;
            case "doppelt":
                sp.Children.Add(P("Gleiche Größe und gleicher Inhalt (SHA-256). Die erste Datei bleibt – vormerken lassen sich nur die Kopien.", Muted));
                foreach (var (g, gi) in b.Doppelt.Take(25).Select((x, i) => (x, i)))
                {
                    sp.Children.Add(new TextBlock { Text = $"{g.Dateien.Count} × {Speicher.Groesse(g.Bytes)} – {Path.GetFileName(g.Dateien[0])}", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, Raster.A8, 0, 0) });
                    sp.Children.Add(P("Bleibt: " + g.Dateien[0], Muted));
                    foreach (var (f, fi) in g.Dateien.Skip(1).Select((x, i) => (x, i))) sp.Children.Add(Zeile($"dc-doppelt-{gi}-{fi}", Path.GetFileName(f), Path.GetDirectoryName(f) ?? "", f, "Doppelte Kopie"));
                }
                if (b.Doppelt.Count == 0) sp.Children.Add(P(b.Ordner.Length == 0 ? "Erst einlesen." : "Keine doppelten Dateien gefunden.", Muted, Schrift.Text));
                break;
            case "sicher":
                if (b.Kategorien.Count == 0)
                {
                    var kp = GeldKnopf("dc-kat-pruefen", "Sichere Kategorien prüfen", () => ProgramRun(SpeicherKey, () => DcKategorien(d)));
                    if (!CanManageSoftware) { kp.IsEnabled = false; ToolTip.SetTip(kp, DcKindNurFreigabe); }
                    sp.Children.Add(kp);
                }
                foreach (var k in b.Kategorien)
                {
                    var kid = k.Id;
                    var kopf = new DockPanel { Margin = new Thickness(0, Raster.A8, 0, 0) };
                    if (!k.NurAnzeigen && k.Anzahl > 0)
                    {
                        var alle = GeldKnopf("dc-kat-" + k.Id, "Alle in den Plan", () => ProgramRun(SpeicherKey, () => DcKategorieInPlan(d, kid)));
                        AutomationProperties.SetName(alle, k.Name + ": alle in den Plan"); DockPanel.SetDock(alle, Avalonia.Controls.Dock.Right); kopf.Children.Add(alle);
                    }
                    kopf.Children.Add(new TextBlock { Name = "dc-kat-titel-" + k.Id, Text = $"{k.Name}: {Speicher.Groesse(k.Bytes)} in {k.Anzahl:N0} Einträgen", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
                    sp.Children.Add(kopf); sp.Children.Add(P(k.Hinweis, Muted));
                    foreach (var (f, i) in k.Eintraege.Take(8).Select((x, i) => (x, i))) sp.Children.Add(Zeile($"dc-kat-{k.Id}-{i}", Path.GetFileName(f.Pfad), $"{Speicher.Groesse(f.Bytes)} · {SysZeit.TextOf(f.Geaendert)}", f.Pfad, k.Name));
                }
                break;
            default:
                sp.Children.Add(DcPlan(d, b));
                break;
        }
        return sp;
    }

    Control DcPlan(ProgramDocument d, SpeicherBuch b)
    {
        var sp = new StackPanel { Name = "dc-plan", Spacing = 4 };
        var offen = b.Plan.Where(p => p.Status == "geplant").ToList();
        sp.Children.Add(P(offen.Count == 0 ? "Der Plan ist leer. Merke Dateien mit „In den Plan“ vor." : $"{offen.Count} Einträge, zusammen {Speicher.Groesse(Speicher.Geplant(b))}. Noch ist nichts verschoben.", Text, Schrift.Text));
        foreach (var (p, i) in b.Plan.Select((x, i) => (x, i)).Reverse().Take(60))
        {
            var pid = p.Id; var row = new DockPanel { Margin = new Thickness(0, 2) };
            Button? k = p.Status switch
            {
                "geplant" => GeldKnopf($"dc-plan-{i}-weg", "Aus dem Plan", () => ProgramRun(SpeicherKey, () => DcAusPlan(d, pid))),
                "papierkorb" when p.Ort.Length > 0 => PlatteZiel(GeldKnopf($"dc-plan-{i}-zurueck", "Zurückholen", () => ProgramRun(SpeicherKey, () => DcZurueck(d, pid))), p.Pfad),
                _ => null,
            };
            if (k is not null)
            {
                AutomationProperties.SetName(k, (string)k.Content! + ": " + Path.GetFileName(p.Pfad));
                if (p.Status == "papierkorb") k.IsEnabled = CanManageSoftware;
                DockPanel.SetDock(k, Avalonia.Controls.Dock.Right); row.Children.Add(k);
            }
            row.Children.Add(new StackPanel { Children = {
                new TextBlock { Text = $"{Path.GetFileName(p.Pfad)} – {Speicher.Groesse(p.Bytes)}", Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = $"{Speicher.StatusText(p.Status)} · {p.Grund}" + (p.Meldung.Length > 0 && p.Status != "papierkorb" ? " · " + p.Meldung : "") + " · " + Path.GetDirectoryName(p.Pfad), Foreground = p.Status is "fehler" ? K4Bad : p.Status is "uebersprungen" ? K4Warn : Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } });
            sp.Children.Add(row);
        }
        if (offen.Count > 0 && !_dcFrage.Contains(d.Id))
        {
            var los = GeldKnopf("dc-plan-ausfuehren", "Plan ausführen …", () => ProgramRun(SpeicherKey, () => DcFragen(d)), "Zeigt erst die genaue Liste");
            if (!CanManageSoftware) { los.IsEnabled = false; ToolTip.SetTip(los, SystemRechte.NurErwachseneSystem); sp.Children.Add(P(SystemRechte.NurErwachseneSystem, K4Warn)); }
            sp.Children.Add(los);
        }
        if (_dcFrage.Contains(d.Id))
        {
            var vorschau = new StackPanel { Name = "dc-vorschau", Spacing = 2 };
            foreach (var z in Speicher.Vorschau(b).Take(40)) vorschau.Children.Add(new TextBlock { Text = z, Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            if (offen.Count > 40) vorschau.Children.Add(P($"… und {offen.Count - 40} weitere (alle stehen im Bericht).", Muted));
            var ja = PlatteZiel(GeldKnopf("dc-ja", "Ja, in den Papierkorb", () => ProgramRun(SpeicherKey, () => DcJa(d))),
                $"{offen.Count} Einträge ({Speicher.Groesse(Speicher.Geplant(b))}): " + string.Join(", ", offen.Take(5).Select(x => Path.GetFileName(x.Pfad))) + (offen.Count > 5 ? " …" : ""));
            var nein = GeldKnopf("dc-nein", "Abbrechen", () => { _dcFrage.Remove(d.Id); _progMsg[SpeicherKey] = "Nichts verschoben."; Show(SpeicherKey); });
            sp.Children.Add(new Border { Name = "dc-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Margin = new Thickness(0, Raster.A8, 0, 0),
                Child = new StackPanel { Spacing = 6, Children = {
                    P($"Diese {offen.Count} Einträge ({Speicher.Groesse(Speicher.Geplant(b))}) kommen in den Papierkorb. Was sich seit dem Einlesen geändert hat, wird übersprungen. Zurückholen geht hier in der Liste.", Text, Schrift.Text),
                    vorschau, new WrapPanel { Children = { ja, nein } } } } });
        }
        return sp;
    }

    Control DcProperties(ProgramDocument d)
    {
        var b = DcBuch(d); var e = b.Einstellungen;
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Was gilt als …", Schrift.Zwischentitel));
        sp.Children.Add(GeldBeschriftet("Groß ab (MB)", GeldFeld(SpeicherKey, "dc-e-gross", e.GrossMb.ToString(), "Groß ab Megabyte", x => DcEinstellung(d, "gross", x), 90)));
        sp.Children.Add(GeldBeschriftet("Alt nach (Tagen)", GeldFeld(SpeicherKey, "dc-e-alt", e.AltTage.ToString(), "Alt nach Tagen", x => DcEinstellung(d, "alt", x), 90)));
        sp.Children.Add(GeldBeschriftet("Download-Altlast nach (Tagen)", GeldFeld(SpeicherKey, "dc-e-download", e.DownloadTage.ToString(), "Download-Altlast nach Tagen", x => DcEinstellung(d, "download", x), 90)));
        sp.Children.Add(GeldBeschriftet("Temp-Dateien älter als (Tage)", GeldFeld(SpeicherKey, "dc-e-temp", e.TempTage.ToString(), "Tage für alte Temp-Reste", x => DcEinstellung(d, "temp", x), 90)));
        sp.Children.Add(GeldBeschriftet("Duplikate ab (KB)", GeldFeld(SpeicherKey, "dc-e-doppelt", e.DoppeltMinKb.ToString(), "Duplikate ab Kilobyte", x => DcEinstellung(d, "doppelt", x), 90)));
        sp.Children.Add(H("Protokoll", Schrift.Zwischentitel));
        foreach (var z in b.Protokoll.TakeLast(8).Reverse()) sp.Children.Add(P(z, Muted));
        if (b.Protokoll.Count == 0) sp.Children.Add(P("Noch keine Einträge.", Muted));
        return sp;
    }
}
