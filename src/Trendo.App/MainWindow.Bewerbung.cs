using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>Etappe „Arbeiten &amp; Büro“ Teil A (T-0671): Bewerbung &amp; Lebenslauf, Karten &amp; Einladungen, Verträge-Ordner.
/// Kerne in <c>Trendo.Core.Buero</c>; PDF über PDFsharp und den Brief-Kern, DOCX über „Trendo Text“, Kalenderdatei über den Kalender-Kern.
/// Anforderungen: docs/nachbau/bewerbung|karten|vertraege/anforderungen.md.</summary>
public partial class MainWindow
{
    public const string CvKey = "bewerbung-programm", CardKey = "karten-programm", ConKey = "vertraege-programm";

    private void InitBueroStudios() { InitBewerbung(); InitKarten(); InitVertraege(); }

    /// <summary>Feld, das Getipptes nach einer Sekunde Pause, beim Verlassen und beim Neuzeichnen übernimmt – ohne die Seite neu zu zeichnen (der Cursor bleibt).</summary>
    static TextBox BueroBox(string name, string value, string hint, Action<string> commit, bool multi = false, double width = double.NaN)
    {
        var t = new TextBox { Name = name, Text = value, PlaceholderText = hint, AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap, MinHeight = multi ? 64 : 0, FontSize = 12.5, Width = width,
            VerticalContentAlignment = multi ? VerticalAlignment.Top : VerticalAlignment.Center };
        ToolTip.SetTip(t, hint);
        FeldAnschluss(t, value, commit, pause: true);
        return t;
    }

    /// <summary>T-0830: der gemeinsame Anschluss eines Textfelds an <see cref="OffeneEingaben"/>. Übernimmt beim Verlassen, mit der Eingabetaste (einzeilig) und vor Speichern, Autosichern, Export, Rückgängig und Schließen;
    /// wirft <paramref name="commit"/>, kommt die Meldung, und der getippte Text bleibt zum Verbessern stehen. <paramref name="pause"/>: zusätzlich nach einer Sekunde ohne Tippen.</summary>
    static void FeldAnschluss(TextBox t, string value, Action<string> commit, bool pause = false)
    {
        var st = new OffeneEingaben.FeldStand { Gilt = value, Anfang = value }; OffeneEingaben.Staende.AddOrUpdate(t, st); var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        // T-0829a2: Was nicht übernommen wurde, gilt nicht als übernommen – sonst hieße es beim nächsten Strg+S „Gespeichert“. Gemeldetes meldet das Ablösen nicht noch einmal.
        MainWindow? w = null; string? dok = null, gemeldet = null; bool laeuft = false, fokus = false;
        void Commit()
        {
            timer.Stop(); var now = t.Text ?? ""; if (now == st.Gilt && !(st.Leer && !OffeneEingaben.Zwischen) || laeuft) return;
            var (alt, vorher) = (st.Gilt, st.Leer); st.Gilt = now; laeuft = true; var leer = OffeneEingaben.Zwischen && now.Trim().Length == 0;
            try { commit(now); (st.Gilt, st.Leer) = (now, leer); } catch { (st.Gilt, st.Leer) = (alt, vorher); throw; } finally { laeuft = false; }
        }
        if (pause) timer.Tick += (_, _) => { timer.Stop(); if (w is not null) w.EingabenFuersSichern(); else Commit(); }; // eine Pause beim Tippen ist kein Befehl: was nicht passt, bleibt still stehen
        t.AttachedToVisualTree += (_, _) => { w = TopLevel.GetTopLevel(t) as MainWindow; dok = w?.ProgramActive(w.CurrentView)?.Id; };
        t.GotFocus += (_, _) => { fokus = true; if (!OffeneEingaben.IstKurz) st.Anfang = st.Gilt; };
        t.TextChanged += (_, _) => { timer.Stop(); if (pause && (t.Text ?? "") != st.Gilt) timer.Start(); };
        t.LostFocus += (_, _) => { fokus = false; if (OffeneEingaben.FokusImMenue(t)) return; if (w is not null) w.EingabeVerlassen(t, Commit); else Commit(); };
        // T-0830d: Zeichnet die Hülle nach dem Autosichern neu, geht die Eingabe im neuen Feld weiter (OffeneEingaben.Weiter). Hier noch einmal zu übernehmen hieße: Cursor weg, Getipptes weg
        t.DetachedFromVisualTree += (_, _) => { timer.Stop(); if (w?.Traegt(t) != true) Zuletzt(); };
        st.Zuletzt = Zuletzt;
        void Zuletzt() { var now = t.Text ?? ""; if (now == st.Gilt && !st.Leer || now == gemeldet || laeuft) return; if (w is not null) w.EingabeAbloesen(t, dok, fokus, Commit); else Commit(); }
        OffeneEingaben.Anmelden(t, zu => { if (OffeneEingaben.Zwischen && w?.InSicherung(t) == true) return; try { Commit(); } catch { if (zu) gemeldet = t.Text ?? ""; throw; } }, () => t.Text = st.Gilt); BueroAnzeigen.Add(t, v => { st.Gilt = st.Anfang = v; t.Text = v; });
        if (!pause) OnEnter(t, () => { if (w is not null) w.EingabeVerlassen(t, Commit); else Commit(); });
    }

    /// <summary>Zahl aus einem Feld. Passt der Text nicht, sagt die Meldung, welches Feld gemeint ist – der Wert springt nicht mehr still zurück.</summary>
    static double FeldZahl(string text, string feld, double min = double.NegativeInfinity, double max = double.PositiveInfinity, bool ueber = false)
    {
        var name = feld.Trim().TrimEnd(':'); var gelesen = Trendo.Core.Buero.Zahltext.Lies(text, out var v);
        if (gelesen == Trendo.Core.Buero.Zahltext.Ergebnis.Mehrdeutig) throw new ArgumentException($"{name}: Bitte ohne Tausenderpunkt schreiben, zum Beispiel 1000 oder 1,5.");
        if (gelesen != Trendo.Core.Buero.Zahltext.Ergebnis.Zahl) throw new ArgumentException($"{name}: Bitte eine Zahl eintragen, zum Beispiel 3 oder 1,5.");
        if (v < min || v > max || ueber && v <= min) throw new ArgumentException(max < double.PositiveInfinity ? $"{name}: Möglich sind {min.ToString("0.##", De)} bis {max.ToString("0.##", De)}." : $"{name}: Die Zahl muss {(ueber ? "größer als" : "mindestens")} {min.ToString("0.##", De)} sein.");
        return v;
    }

    static int FeldGanz(string text, string feld, int min, int max) => FeldZahl(text, feld, min, max) is var v && v == Math.Floor(v) ? (int)v : throw new ArgumentException($"{feld}: Bitte eine ganze Zahl eintragen.");

    ComboBox BueroCombo(string key, string name, IEnumerable<(string Id, string Name)> items, string current, Action<string> set, double minWidth = 140)
    {
        var list = items.ToList();
        var c = new ComboBox { Name = name, ItemsSource = list.Select(i => i.Name).ToList(), SelectedIndex = Math.Max(0, list.FindIndex(i => i.Id == current)), MinWidth = minWidth, FontSize = 12 };
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0 && list[c.SelectedIndex].Id != current) { var v = list[c.SelectedIndex].Id; ProgramRun(key, () => set(v)); } };
        return c;
    }

    static StackPanel BueroLabeled(string label, Control c) => new() { Spacing = 2, Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap }, c } }; // T-0820k (K9): lange Beschriftungen umbrechen statt abschneiden

    static Border BueroChip(string text, IBrush bg, IBrush? fg = null) => new()
    {
        Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(9, 3), CornerRadius = new CornerRadius(12), Background = bg,
        Child = new TextBlock { Text = text, Foreground = fg ?? Text, FontSize = 12 },
    };

    /// <summary>T-0829a: Ampelfarben, die auch auf hellem Grund mindestens 4,5:1 haben.</summary>
    static IBrush BueroGut => ThemeIsLight ? Brush.Parse("#166534") : K4Good;
    static IBrush BueroWarn => ThemeIsLight ? Brush.Parse("#8A4B00") : K4Warn;
    static IBrush BueroRot => ThemeIsLight ? Brush.Parse("#B91C1C") : K4Bad;
    static Control BueroFindings(string name, IReadOnlyList<CvFinding> list, string ok)
    {
        var sp = new StackPanel { Name = name, Spacing = 3 };
        if (list.Count == 0) sp.Children.Add(new TextBlock { Text = "✓ " + ok, Foreground = BueroGut, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        foreach (var f in list.OrderByDescending(f => f.Fehler))
            sp.Children.Add(new TextBlock { Text = (f.Fehler ? "✗ " : "• ") + f.Feld + ": " + f.Text, Foreground = f.Fehler ? BueroRot : BueroWarn, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        return sp;
    }

    // ======================================================================
    // Bewerbung & Lebenslauf
    // ======================================================================

    /// <summary>Tests: Antwort der KI für das Anschreiben (Prompt → Text) statt des echten KI-Kerns.</summary>
    public static Func<string, Task<string?>>? CvAiOverride { get; set; }
    /// <summary>Tests: „heute“ für Prüfung und Fristen.</summary>
    public static Func<DateTime>? CvNowOverride { get; set; }
    static DateTime CvNow => CvNowOverride?.Invoke() ?? DateTime.Now;
    bool _cvAiBusy;

    public static BewerbungsAkte CvOf(ProgramDocument d) => BewerbungsAkte.FromJson(d.Roh("akte"));
    public void CvChange(ProgramDocument d, string label, Action<BewerbungsAkte> change)
    {
        var a = CvOf(d); change(a); var j = a.ToJson();
        d.Edit(label, x => x["akte"] = j);
    }
    long CvChangeWeiter(ProgramDocument d, string label, Action<BewerbungsAkte> change, long schritt) { var a = CvOf(d); change(a); var j = a.ToJson(); return d.EditWeiter(label, x => x["akte"] = j, schritt); }
    static JsonObject CvDoc(BewerbungsAkte a) => new() { ["akte"] = a.ToJson(), ["view"] = "lebenslauf" };

    static BewerbungsAkte CvAusbildungVorlage() => new()
    {
        Cv = new Lebenslauf
        {
            Person = new() { Name = "", Titel = "Schülerin / Schüler", Profil = "Ich suche einen Ausbildungsplatz und arbeite gern mit Menschen. In Praktika habe ich gelernt, zuverlässig und sorgfältig zu sein." },
            Stationen = [new() { Id = "s1", Art = "praktikum", Titel = "Schülerpraktikum", Firma = "", Von = "", Bis = "", Text = "" }],
            Ausbildung = [new() { Id = "a1", Abschluss = "Mittlerer Schulabschluss (voraussichtlich)", Einrichtung = "", Von = "", Bis = "" }],
            Sprachen = [new() { Name = "Deutsch", Stufe = "Muttersprache" }, new() { Name = "Englisch", Stufe = "B1" }],
            Layout = "modern",
        },
    };

    private void InitBewerbung() => RegisterProgram(FachTabs, new ProgramSpec(CvKey, "STUDIO-CV-01", "Bewerbung & Lebenslauf")
    {
        Sentence = "Lebenslauf eintragen, in drei Layouts als PDF oder Word, auf Lücken prüfen, Anschreiben zur Stelle und die ganze Bewerbungsmappe als eine PDF.",
        Folder = "Bewerbungen",
        FillHeight = true, BandAnteil = 0.14,
        GroupLevels = new() { ["Lebenslauf"] = 0, ["Anschreiben"] = 0, ["Mappe"] = 0, ["Übersicht"] = 0 },
        Templates =
        [
            new("leer", "Leerer Lebenslauf", "Alles selbst eintragen", () => CvDoc(new BewerbungsAkte())),
            new("beispiel", "Beispiel: Bürokauffrau", "Fertiger Lebenslauf mit Stelle zum Ausprobieren", () => CvDoc(CvBeispiel.Akte())),
            new("ausbildung", "Erste Bewerbung (Ausbildung)", "Schule, Praktikum, Sprachen – modernes Layout", () => CvDoc(CvAusbildungVorlage())),
        ],
        Ribbon =
        [
            ("Lebenslauf", [
                new ProgramCmd("cv-check", "Prüfen", d => CvCheckNow(d), Primary: true, Tip: "Kontaktdaten, Datumsformat, Lücken im Zeitverlauf, Länge, Sprachstufen."),
                new ProgramCmd("cv-add-station", "＋ Station", d => CvNeueStation(d)),
                new ProgramCmd("cv-add-edu", "＋ Ausbildung", d => CvNeueAusbildung(d)),
                new ProgramCmd("cv-add-lang", "＋ Sprache", d => CvNeueSprache(d)),
                new ProgramCmd("cv-photo", "Foto …", d => _ = CvPickPhoto(d), Tip: "Bewerbungsfoto (freiwillig)."),
                new ProgramCmd("cv-section", "＋ Abschnitt", d => CvNeuerAbschnitt(d, "Eigener Abschnitt", "Text"), Tip: "Eigener Abschnitt mit Überschrift und Text – links am Griff an die richtige Stelle ziehen."),
                new ProgramCmd("cv-import", "Lebenslauf einlesen …", d => _ = CvPickImport(d), Tip: "Datei im offenen Format „JSON Resume“ (.json)."),
            ]),
            ("Anschreiben", [
                new ProgramCmd("cv-letter-draft", "Entwurf schreiben", d => CvLetterDraft(d), Tip: "Aus Stelle und Lebenslauf – ohne KI, fehlende Angaben stehen in [Klammern]."),
                new ProgramCmd("cv-letter-ai", "Mit KI schreiben", d => _ = CvLetterAi(d), Tip: "Nutzt den eingestellten KI-Zugang. Erfindet nichts – nur Angaben aus Lebenslauf und Anzeige."),
                new ProgramCmd("cv-letter-open", "In „Briefe schreiben“ öffnen", d => CvToLetter(d), Tip: "Feinschliff, Designs und Unterschrift im Briefprogramm."),
            ]),
            ("Mappe", [
                new ProgramCmd("cv-attach", "Anlage …", d => _ = CvPickAttachment(d), Tip: "Zeugnis oder Zertifikat als PDF oder Bild."),
                new ProgramCmd("cv-mappe", "Mappe als PDF", d => CvMappeNow(d), Tip: "Deckblatt, Anschreiben, Lebenslauf und Anlagen in einer PDF."),
            ]),
            ("Übersicht", [
                new ProgramCmd("cv-track", "Bewerbung eintragen", d => CvTrackCurrent(d), Tip: "Die aktuelle Stelle in die Übersicht übernehmen (Status „Versendet“, heute)."),
            ]),
        ],
        Exports =
        [
            new("pdf", "Lebenslauf (PDF)", ".pdf", (d, f) => { CvFinding.NurDruckbar(CvCheck.Run(CvOf(d).Cv, CvNow.Date)); CvPdf.Write(CvOf(d).Cv, f); return f; }),
            new("docx", "Lebenslauf (Word)", ".docx", (d, f) => { Trendo.Core.Office.DocxFormat.Write(CvText.Doc(CvOf(d).Cv), f); return f; }),
            new("ats", "ATS-Textfassung (.txt)", ".txt", (d, f) => { File.WriteAllText(f, CvText.Ats(CvOf(d).Cv), new UTF8Encoding(false)); return f; }),
            new("anschreiben", "Anschreiben (PDF)", ".pdf", (d, f) => { CvFinding.NurDruckbar(CvCheck.Brief(CvOf(d))); LetterPdf.Write(CvLetterDraftOf(CvOf(d)), f); return f; }),
            new("mappe", "Bewerbungsmappe (PDF)", ".pdf", (d, f) => CvMappe(CvOf(d), f)),
            new("jsonresume", "Lebenslauf (JSON Resume)", ".json", (d, f) => { File.WriteAllText(f, JsonResume.Schreiben(CvOf(d).Cv), new UTF8Encoding(false)); return f; }),
            new("csv", "Bewerbungen (CSV)", ".csv", (d, f) => { File.WriteAllText(f, BewerbungsListe.Csv(CvOf(d).Bewerbungen), new UTF8Encoding(true)); return f; }),
        ],
        SimpleExports = 2,
        // T-0702 (V-02): leerer Lebenslauf – der erste Schritt holt das Namensfeld
        FirstStepStreifen = true, FirstStep = new("Namen eintragen", "Fang mit deinem Namen an – danach Stationen, Ausbildung und Sprachen. In der Mitte siehst du sofort die fertige Seite.",
            d => { d.Data["view"] = "lebenslauf"; d.Data["teil"] = "person"; ProgramFirstFocus(d, "cv-p-name"); },
            d => !ProgramFirstDone(d) && CvOf(d).Cv is { Stationen.Count: 0, Ausbildung.Count: 0 } cv && cv.Person.Name.Trim().Length == 0),
        Workspace = CvWorkspace,
        Properties = CvProperties,
        Status = d =>
        {
            var a = CvOf(d); var f = CvCheck.Run(a.Cv, CvNow); var n = CvCheck.Seiten(a.Cv);
            return $"{a.Cv.Stationen.Count} Stationen · {a.Cv.Ausbildung.Count} Ausbildungen · {(n == 1 ? "1 Seite" : n + " Seiten")} · {f.Count(x => x.Fehler)} Pflichtpunkte · {a.Bewerbungen.Count(BewerbungsListe.Offen)} offene Bewerbungen";
        },
        Help = "Oben zwischen Lebenslauf, Anschreiben, Mappe und Übersicht wechseln. In der Mitte liegt die echte Seite: Text anklicken und schreiben, Tab geht zur nächsten Angabe, Esc übernimmt. "
             + "Links die Abschnitte am Griff ziehen, mit dem Auge ausblenden oder neue anlegen; darunter stehen alle Angaben des gewählten Abschnitts. Datum als MM.JJJJ (z. B. 03.2019), Ende leer = bis heute. "
             + "Rechts Vorlage, Farbe, Schrift und Abstände. Das PDF sieht genauso aus wie die Seite, auch beim Seitenumbruch. Trendo versendet nichts.",
    }, "bewerbung", "lebenslauf", "cv", "anschreiben", "bewerbungsmappe", "resume", "europass", "ats", "jobsuche", "stellenanzeige", "zeugnisse");

    // ---------- Befehle ----------

    public List<CvFinding> CvCheckNow(ProgramDocument d)
    {
        var f = CvCheck.Run(CvOf(d).Cv, CvNow);
        var err = f.Count(x => x.Fehler);
        _progMsg[CvKey] = f.Count == 0 ? "✓ Der Lebenslauf ist vollständig – keine Lücken, Daten im richtigen Format." : $"Prüfung: {err} Pflichtpunkte, {f.Count - err} Hinweise – rechts unter „Prüfung“.";
        return f;
    }

    public void CvLetterDraft(ProgramDocument d)
    {
        var a = CvOf(d);
        if (a.Stelle.Position.Trim().Length == 0 && a.Stelle.Anzeige.Trim().Length == 0) throw new InvalidOperationException("Erst unter „Anschreiben“ die Stelle eintragen (Bezeichnung oder Anzeige).");
        var text = Anschreiben.Entwurf(a.Cv, a.Stelle);
        CvChange(d, "Anschreiben-Entwurf", x => x.Anschreiben = text); d.Data["view"] = "anschreiben";
        _progMsg[CvKey] = "Entwurf steht – bitte lesen und anpassen. Fehlende Angaben stehen in [Klammern].";
    }

    /// <summary>Anschreiben mit dem vorhandenen KI-Kern; ohne KI bleibt es beim eigenen Entwurf.</summary>
    public async Task CvLetterAi(ProgramDocument d)
    {
        if (_cvAiBusy) return;
        var a = CvOf(d);
        if (a.Stelle.Position.Trim().Length == 0 && a.Stelle.Anzeige.Trim().Length == 0) { _progMsg[CvKey] = "Erst unter „Anschreiben“ die Stelle eintragen (Bezeichnung oder Anzeige)."; Show(CvKey); return; }
        _cvAiBusy = true; _progMsg[CvKey] = "Die KI schreibt das Anschreiben …"; Show(CvKey);
        string? text = null;
        try
        {
            var prompt = Anschreiben.Prompt(a.Cv, a.Stelle);
            text = CvAiOverride is { } o ? await o(prompt)
                : _kiConnected || !_opt.Isolated ? (await Intel.AskAsync(new KiRequest(prompt, PreferredModel: KiModelName, UseKnowledge: false, AllowRemote: true)) is { Ok: true } r ? r.Text : null) : null;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or HttpRequestException or TaskCanceledException) { text = null; }
        finally { _cvAiBusy = false; }
        if (string.IsNullOrWhiteSpace(text))
        {
            CvChange(d, "Anschreiben-Entwurf", x => x.Anschreiben = Anschreiben.Entwurf(x.Cv, x.Stelle));
            _progMsg[CvKey] = "Keine KI erreichbar – stattdessen steht der eigene Entwurf da. KI einrichten unter „KI fragen“.";
        }
        else
        {
            var clean = Anschreiben.Clean(text, a.Stelle);
            CvChange(d, "Anschreiben (KI)", x => x.Anschreiben = clean);
            _progMsg[CvKey] = "Die KI hat das Anschreiben geschrieben – bitte prüfen: stimmt jede Angabe?";
        }
        d.Data["view"] = "anschreiben"; Show(CvKey);
    }

    static LetterDraft CvLetterDraftOf(BewerbungsAkte a) =>
        Anschreiben.AlsBrief(a.Cv, a.Stelle, a.Anschreiben.Trim().Length > 0 ? a.Anschreiben : Anschreiben.Entwurf(a.Cv, a.Stelle), CvNow.Date, a.EigeneAnrede);

    /// <summary>Anschreiben an „Briefe schreiben“ übergeben (Brief-Kern, gleiches Format wie dort).</summary>
    /// <remarks>T-0829e4: wie bei „Verträge“ wird ein offener, nicht gespeicherter Entwurf nie ohne Rückfrage ersetzt.</remarks>
    public void CvToLetter(ProgramDocument d) => CvToLetter(d, false);
    string? _cvBrief; ProgramDocument? _cvBriefFrage;

    void CvToLetter(ProgramDocument d, bool ersetzen)
    {
        var draft = CvLetterDraftOf(CvOf(d)); _cvBriefFrage = null;
        if (!ersetzen && BriefOffen(_cvBrief)) { _cvBriefFrage = d; _progMsg[CvKey] = "In „Briefe schreiben“ liegt noch ein Entwurf. Soll das Anschreiben ihn ersetzen?"; return; }
        LetterCommit("Text geschrieben"); // der bisherige Brief bleibt über Rückgängig erreichbar
        _letter = draft; _letterGallery = false; _letterSaved = false; _letterStep = 3;
        LetterCommit("Anschreiben übernommen"); _cvBrief = LetterState().ToJsonString();
        _letterMsg = "Anschreiben aus „Bewerbung & Lebenslauf“ übernommen – hier Design, Unterschrift und Feinschliff. Versendet wird nichts.";
        _progMsg[CvKey] = "Anschreiben an „Briefe schreiben“ übergeben.";
        Trendo.App.UiThread.Post(() => Show("brief")); // nach dem Neuzeichnen des Programms (ProgramRun) wechseln
    }

    async Task CvPickPhoto(ProgramDocument d)
    {
        var f = await PickMediaFile("cv-photo", "Bewerbungsfoto", ["*.jpg", "*.jpeg", "*.png"]);
        if (f is not null) await CvFotoEinfuegen(d, f);
    }

    /// <summary>Bewerbungsfoto setzen – nach Inhalt geprüft, große Fotos im Hintergrund auf Druckgröße gebracht (<see cref="BildEinsatz"/>).</summary>
    public Task CvFotoEinfuegen(ProgramDocument d, string file) => BilderEinfuegen(CvKey, d, [file], BildEinsatz.Foto, f =>
    {
        CvChange(d, "Foto", a => a.Cv.Person.Foto = f[0]);
        _progMsg[CvKey] = "Foto eingefügt: " + Path.GetFileName(file) + (f[0] == file ? "" : " (eine Kopie in Druckgröße auf diesem PC, dein Original bleibt unverändert)");
    });

    public async Task CvPickAttachment(ProgramDocument d)
    {
        var f = await PickMediaFile("cv-attach", "Anlage (Zeugnis, Zertifikat)", ["*.pdf", "*.png", "*.jpg", "*.jpeg"]);
        if (f is not null) await BilderEinfuegen(CvKey, d, [f], BildEinsatz.Seite, g => CvAddAttachment(d, g[0]));
    }

    public void CvAddAttachment(ProgramDocument d, string file)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Die Datei gibt es nicht.", file);
        if (!Mappe.AnlageEndungen.Contains(Path.GetExtension(file).ToLowerInvariant())) throw new InvalidDataException("Anlagen bitte als PDF, PNG oder JPG.");
        file = BildEinsatz.AufDiesemPc(file, BildOrdner(CvKey));
        CvChange(d, "Anlage", a => { if (!a.Anlagen.Contains(file)) a.Anlagen.Add(file); }); d.Data["view"] = "mappe";
        _progMsg[CvKey] = "Anlage hinzugefügt: " + Path.GetFileName(file);
    }

    /// <summary>Mappe in einen eigenen Arbeitsordner unter %TEMP%\trendo-…, der danach wieder gelöscht wird.</summary>
    static string CvMappe(BewerbungsAkte a, string output, List<string>? verlust = null)
    {
        var work = Path.Combine(Path.GetTempPath(), "trendo-mappe-" + Guid.NewGuid().ToString("N")[..8]);
        CvFinding.NurDruckbar([.. CvCheck.Run(a.Cv, DateTime.Today), .. CvCheck.Brief(a)]); Directory.CreateDirectory(work);
        try
        {
            var letter = Path.Combine(work, "01-anschreiben.pdf"); LetterPdf.Write(CvLetterDraftOf(a), letter);
            var cv = Path.Combine(work, "02-lebenslauf.pdf"); CvPdf.Write(a.Cv, cv);
            Mappe.Erstellen(a, letter, cv, output, work, verlust);
            return output;
        }
        finally { try { Directory.Delete(work, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    public string CvMappeNow(ProgramDocument d)
    {
        var a = CvOf(d);
        var stem = DevStudio.SafeName("Bewerbung " + (a.Stelle.Firma.Trim().Length > 0 ? a.Stelle.Firma.Trim() : a.Cv.Person.Name.Trim()));
        var dir = WorkFolder("Bewerbungen"); var f = Path.Combine(dir, stem + ".pdf");
        for (var n = 2; File.Exists(f); n++) f = Path.Combine(dir, $"{stem} ({n}).pdf");
        var verlust = new List<string>(); CvMappe(a, f, verlust);
        var pages = Trendo.Core.Sys.PdfTools.Read(f).Pages;
        _progMsg[CvKey] = $"Bewerbungsmappe fertig ({pages} Seiten): {f}{(verlust.Count > 0 ? $" – Nicht übernommen: {string.Join("; ", verlust)}." : "")}";
        NotifyFileResult(_progMsg[CvKey]);
        return f;
    }

    public void CvTrackCurrent(ProgramDocument d)
    {
        var a = CvOf(d);
        if (a.Stelle.Firma.Trim().Length == 0 && a.Stelle.Position.Trim().Length == 0) throw new InvalidOperationException("Erst unter „Anschreiben“ Firma und Stelle eintragen – oder in der Übersicht eine Zeile anlegen.");
        CvChange(d, "Bewerbung eingetragen", x => x.Bewerbungen.Insert(0, new BewerbungEintrag { Id = NewId("b"), Firma = x.Stelle.Firma.Trim(), Stelle = x.Stelle.Position.Trim(), Status = "versendet",
            Beworben = CvNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Frist = CvNow.AddDays(14).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Notiz = "Nachfassen, wenn keine Antwort" }));
        d.Data["view"] = "uebersicht";
        _progMsg[CvKey] = "In die Übersicht eingetragen – Frist zum Nachfassen in 14 Tagen.";
    }

    // ---------- Oberfläche ----------

    Control CvListView(ProgramDocument d, BewerbungsAkte a)
    {
        var sp = new StackPanel { Name = "cv-list", Spacing = 6 };
        var count = BewerbungsListe.Zaehlen(a.Bewerbungen);
        var tiles = new WrapPanel();
        foreach (var (id, name) in BewerbungsListe.Status) tiles.Children.Add(BueroChip($"{name}: {count[id]}", Brush.Parse(id switch { "zusage" => ThemeIsLight ? "#D5EFE0" : "#1F4D35", "absage" => ThemeIsLight ? "#F8D9D9" : "#4D1F1F", "gespraech" => ThemeIsLight ? "#D6E8F2" : "#1F3A4D", _ => ThemeIsLight ? "#DDE4F0" : "#2A3A55" })));
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { H($"Meine Bewerbungen ({a.Bewerbungen.Count})", 14),
            Pos(KrBtn("cv-list-add", "＋ Zeile", () => CvChange(d, "Bewerbung", x => x.Bewerbungen.Insert(0, new BewerbungEintrag { Id = NewId("b"), Beworben = CvNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) })), key: CvKey), 1) } });
        sp.Children.Add(tiles);
        foreach (var (e, days) in BewerbungsListe.Faellig(a.Bewerbungen, CvNow))
            sp.Children.Add(new TextBlock { Text = $"⚠ {e.Firma} – {e.Stelle}: Frist {(days < 0 ? $"seit {-days} Tagen vorbei" : days == 0 ? "heute" : $"in {days} Tagen")}" + (e.Notiz.Length > 0 ? $" ({e.Notiz})" : ""), Foreground = days < 0 ? BueroRot : BueroWarn, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,150,8,110,8,110,8,*,8,Auto"), Margin = new Thickness(0, 6, 0, 0), Children = {
            P("Firma", Muted, 11), Pos(P("Stelle", Muted, 11), 2), Pos(P("Status", Muted, 11), 4), Pos(P("Beworben am", Muted, 11), 6), Pos(P("Frist", Muted, 11), 8), Pos(P("Notiz", Muted, 11), 10) } });
        var i = 0;
        foreach (var e in a.Bewerbungen)
        {
            var id = e.Id; var n = i++;
            TextBox F(string key, string label, string value, Action<BewerbungEintrag, string> set) => BueroBox($"cv-b-{n}-{key}", value, label, v => CvChange(d, label, x => { if (x.Bewerbungen.FirstOrDefault(y => y.Id == id) is { } y) set(y, v); }));
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,150,8,110,8,110,8,*,8,Auto"), Children = {
                F("firma", "Firma", e.Firma, (y, v) => y.Firma = v), Pos(F("stelle", "Stelle", e.Stelle, (y, v) => y.Stelle = v), 2),
                Pos(BueroCombo(CvKey, $"cv-b-{n}-status", BewerbungsListe.Status, e.Status, v => CvChange(d, "Status", x => { if (x.Bewerbungen.FirstOrDefault(y => y.Id == id) is { } y) y.Status = v; }), 140), 4),
                Pos(F("beworben", "JJJJ-MM-TT", e.Beworben, (y, v) => y.Beworben = v), 6), Pos(F("frist", "JJJJ-MM-TT", e.Frist, (y, v) => y.Frist = v), 8),
                Pos(F("notiz", "Notiz", e.Notiz, (y, v) => y.Notiz = v), 10),
                Pos(KrBtn($"cv-b-{n}-del", "✕", () => CvChange(d, "Bewerbung gelöscht", x => x.Bewerbungen.RemoveAll(y => y.Id == id)), key: CvKey), 12) } });
        }
        if (a.Bewerbungen.Count == 0) sp.Children.Add(P("Noch keine Bewerbung. Unter „Anschreiben“ die Stelle eintragen und oben „Bewerbung eintragen“ – oder hier „＋ Zeile“.", Muted, 12));
        var follow = BewerbungsListe.Nachfassen(a.Bewerbungen, CvNow);
        if (follow.Count > 0) sp.Children.Add(P("Nachfassen? Seit zwei Wochen keine Antwort: " + string.Join(", ", follow.Select(f => f.Firma)), BueroWarn, 12));
        return new Border { Name = "cv-list-card", Padding = new Thickness(8, 6, 14, 10), Child = sp };
    }
}
