using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Lernen;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0782 STUDIO-TUTOR-01 „Nachhilfe mit KI“ (Arbeitsfläche seit T-0829d in MainWindow.NachhilfeFlaeche.cs): Lernpfad je Fach und Klasse links, eine große Übung mit Eingabe, Hinweisen und Lösungsweg in der Mitte,
/// Fortschritt, Wiederholungsplan und eigene Übungen rechts. KI nur auf diesem PC (auch die KI-Kette), sokratisch, ohne Links und ohne Sendewege.
/// Kern: <see cref="Nachhilfe"/>. Vorbilder (nur Arbeitsweise): Khan Academy/Khanmigo, Duolingo, ANTON, simpleclub. Anforderungen: docs/nachbau/nachhilfe/anforderungen.md.</summary>
public partial class MainWindow
{
    public const string TutorKey = "nachhilfe-programm";
    const string TutorStudio = "STUDIO-TUTOR-01";
    /// <summary>Letzte Rückmeldung, Hinweise und KI-Antwort je Dokument (Anzeige).</summary>
    readonly Dictionary<string, (string Text, bool Ok)> _nhFeedback = [];
    readonly Dictionary<string, string> _nhKi = [];
    bool _nhBusy;
    /// <summary>Tests: Zufall der erzeugten Aufgaben festlegen.</summary>
    public static int? TutorSeed { get; set; }

    private void InitTutor() => RegisterProgram(FachTabs, new ProgramSpec(TutorKey, TutorStudio, "Nachhilfe mit KI")
    {
        Sentence = "Üben nach Lernpfad je Fach und Klasse – mit Hinweisen statt fertiger Lösung, Fortschritt je Thema und Wiederholung zur rechten Zeit. Die KI läuft nur auf diesem PC.",
        Folder = "Nachhilfe",
        DataCheck = d => Nachhilfe.DatenPruefen(d.Data), // T-0829d2: beschädigte Daten melden statt mit halbem Lernstand öffnen
        FillHeight = true, // T-0829d: Lernpfad, Aufgabe und Einstellungen rollen je für sich
        GroupLevels = new() { ["Üben"] = 0, ["Lernpfad"] = 0, ["Einstellen"] = 1 },
        Templates =
        [
            new("leer", "Mathe, Klasse 5", "Lernpfad Mathe – Fach und Klasse jederzeit änderbar", () => Nachhilfe.Neu("mathe", 5)),
            new("deutsch", "Deutsch, Klasse 4", "Wortarten, Mehrzahl, das/dass", () => Nachhilfe.Neu("deutsch", 4)),
            new("englisch", "Englisch, Klasse 6", "Unregelmäßige Verben, Vokabeln", () => Nachhilfe.Neu("englisch", 6)),
            new("mathe8", "Mathe, Klasse 8", "Prozent, Gleichungen", () => Nachhilfe.Neu("mathe", 8)),
        ],
        Ribbon =
        [
            ("Üben", [
                new ProgramCmd("nh-next", "Nächste Übung", d => TutorNext(d), Primary: true, Tip: "Holt die nächste Übung im gewählten Thema."),
                new ProgramCmd("nh-check", "Prüfen", d => TutorCheck(d), Tip: "Deine Antwort prüfen (Eingabetaste)."),
                new ProgramCmd("nh-hint", "Hinweis", d => TutorHint(d), Tip: "Ein Denkanstoß – die Lösung verrät er nicht."),
                new ProgramCmd("nh-solution", "Lösungsweg zeigen", d => TutorSolution(d), Tip: "Erst nach einem eigenen Versuch (sokratischer Modus)."),
                new ProgramCmd("nh-ki-explain", "KI erklärt das Thema", d => _ = TutorAskAsync(d, "Erklär mir das Thema mit einem einfachen Beispiel, ohne die aktuelle Aufgabe zu lösen."), Tip: "Lokale KI, ohne Internet."),
            ]),
            ("Lernpfad", [
                new ProgramCmd("nh-retry", "Falsche nochmal üben", d => TutorRetry(d), Tip: "Aufgaben, die nicht auf Anhieb geklappt haben. Wer sie jetzt direkt löst, hat sie geschafft."),
                new ProgramCmd("nh-due", "Heute wiederholen", d => TutorDue(d), Tip: "Springt zum Thema, das als Nächstes wiederholt werden sollte."),
                new ProgramCmd("nh-import", "Übungen einlesen …", d => _ = TutorPickImport(d), Tip: "CSV aus LibreOffice Calc oder Excel: Thema;Frage;Antwort;Erklärung;Hinweise.", Level: 1),
                new ProgramCmd("nh-cards", "In Karteikarten übernehmen", d => TutorToCards(d), Tip: "Eigene Übungen des Themas als Karten in „Lernen mit Karteikarten“.", Level: 1),
            ]),
            ("Einstellen", [
                new ProgramCmd("nh-einstufung", "Einstufung starten", d => TutorEinstufung(d), Tip: "Je zwei Aufgaben aus bis zu sechs Themen. Danach schlägt Trendo einen Startpunkt vor.", Level: 1),
                new ProgramCmd("nh-vorlesen", "Aufgabe vorlesen", d => _ = TutorVorlesen(d), Tip: "Mit einer Stimme auf diesem PC.", Level: 1) { NoKi = true },
                new ProgramCmd("nh-socratic", "Sokratischer Modus an/aus", d => TutorToggleSocratic(d), Tip: "An: Lösungsweg erst nach einem Versuch. Im Kinderprofil immer an.", Level: 1),
            ]),
        ],
        // T-0782: KI-Fachaktion – eine Übung ins offene Dokument (Vorschau → „Ja, behalten“, ein Rückgängig-Schritt). Nur lokale KI.
        KiActions = [TutorKiExercise],
        KiHint = "Mit „uebung.erzeugen“ legst du GENAU EINE neue Übung zum aktuellen Thema an: frage, antwort (mehrere richtige Antworten mit | trennen), erklaerung (Lösungsweg) und hinweis (ein Denkanstoß, der die Lösung NICHT verrät). "
               + "Keine Links, keine Adressen. Fortschritt, Verlauf und Einstellungen änderst du nicht.",
        KiLocked = ["themen", "verlauf", "eigene", "uebung", "sokratisch", "zaehler", "nochmal", "einstufung"],
        KiLocalOnly = () => true,
        KiView = Nachhilfe.KiSicht, // M6: die KI sieht keine Antworten, Lösungswege, Hinweise und Eingaben
        KiShow = Nachhilfe.FuerAnzeige, // 2. Gegenprüfung M6: Plan, Vorschau und Protokoll ohne Lösungen
        KiAllowed = ["fach", "klasse", "thema"], // 2. Gegenprüfung M6: Positivliste für „dokument.setzen“
        KiAllowedValue = Nachhilfe.KiWertProblem, // 3. Gegenprüfung M6: nur gültige Themen, Fächer und Klassen
        Exports =
        [
            new("odt", "Arbeitsblatt (.odt)", ".odt", (d, f) => { Trendo.Core.Office.OdtFormat.Write(Nachhilfe.Arbeitsblatt(d, 8, TutorSeed ?? Environment.TickCount), f); return f; }),
            new("docx", "Arbeitsblatt (.docx)", ".docx", (d, f) => { Trendo.Core.Office.DocxFormat.Write(Nachhilfe.Arbeitsblatt(d, 8, TutorSeed ?? Environment.TickCount), f); return f; }),
            new("csv", "Eigene Übungen (.csv)", ".csv", (d, f) => { if (d.List("eigene").Count == 0) throw new InvalidOperationException("Es gibt noch keine eigenen Übungen."); File.WriteAllText(f, Nachhilfe.CsvExport(d), new UTF8Encoding(true)); return f; }),
            new("bericht-pdf", "Lernbericht (.pdf)", ".pdf", (d, f) => { Trendo.Core.Office.TextPdf.Export(Nachhilfe.Bericht(d), f); return f; }),
            new("bericht-docx", "Lernbericht (.docx)", ".docx", (d, f) => { Trendo.Core.Office.DocxFormat.Write(Nachhilfe.Bericht(d), f); return f; }),
            new("bericht-odt", "Lernbericht (.odt)", ".odt", (d, f) => { Trendo.Core.Office.OdtFormat.Write(Nachhilfe.Bericht(d), f); return f; }),
        ],
        SimpleExports = 1,
        Menus = d =>
        [
            new("Üben",
            [
                new("nh-key-check", "Antwort prüfen", () => ProgramRun(TutorKey, () => TutorCheck(d)), "Strg+Umschalt+P", Tip: "Oder Eingabetaste im Antwortfeld"),
                new("nh-key-hint", "Hinweis", () => ProgramRun(TutorKey, () => TutorHint(d)), "Strg+J"),
                new("nh-key-next", "Nächste Übung", () => ProgramRun(TutorKey, () => TutorNext(d)), "Strg+Umschalt+N"),
                new("nh-key-solution", "Lösungsweg zeigen", () => ProgramRun(TutorKey, () => TutorSolution(d)), "Strg+L"),
                new("nh-key-retry", "Falsche nochmal üben", () => ProgramRun(TutorKey, () => TutorRetry(d)), "", () => Nachhilfe.NochmalAnzahl(d) > 0),
                new("nh-key-einstufung", "Einstufung starten", () => ProgramRun(TutorKey, () => TutorEinstufung(d)), "", () => !Nachhilfe.EinstufungLaeuft(d)),
                new("nh-key-vorlesen", "Aufgabe vorlesen", () => _ = TutorVorlesen(d), "", () => (Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d)) is not null),
            ]),
        ],
        // solange eine Aufgabe zum Eintippen offen ist, ist „Prüfen“ der nächste Schritt, sonst die nächste Übung
        MainStep = d => (Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d)) is { } u && !u["geloest"].AsBool() && !u["loesungGezeigt"].AsBool() && Nachhilfe.Auswahl(u).Count == 0 ? "nh-check" : "nh-next",
        FirstStepStreifen = true, FirstStep = new("Erste Übung holen", "Wähle Fach und Klasse und ein Thema im Lernpfad. Dann geht es los – Hinweise gibt es jederzeit, den Lösungsweg nach deinem ersten Versuch.",
            d => TutorNext(d), d => Nachhilfe.Uebung(d) is null && d.List("verlauf").Count == 0 && d.Data["einstufung"] is null),
        Workspace = TutorWorkspace,
        Properties = TutorProperties,
        Status = d => { var t = Nachhilfe.AktuellesThema(d); var s = t is null ? null : Nachhilfe.Stand(d, t); var due = Nachhilfe.Wiederholungsplan(d).Count(x => x.Faellig <= DateTime.Today);
            return $"{Nachhilfe.Faecher.FirstOrDefault(f => f.Id == Nachhilfe.FachOf(d))?.Name} · Klasse {Nachhilfe.KlasseOf(d)} · {t?.Titel ?? "kein Thema"}" + (s is null ? "" : $" · {Nachhilfe.StufeName(s.Stufe)}") + $" · Fortschritt {Nachhilfe.Fortschritt(d)} %" + (due > 0 ? due == 1 ? " · 1 Thema heute wiederholen" : $" · {due} Themen heute wiederholen" : "") + (d.Flag("sokratisch") ? " · sokratisch" : ""); },
        Help = "Fach und Klasse wählen, dann links im Lernpfad ein Thema. „Nächste Übung“ holt eine Aufgabe; Antwort eintippen oder anklicken und mit der Eingabetaste prüfen und weitergehen. „Hinweis“ gibt Denkanstöße, "
             + "„Lösungsweg zeigen“ geht erst nach einem eigenen Versuch. Nach fünf Übungen bewertet Trendo die Runde und plant die nächste Wiederholung. Was nicht auf Anhieb klappt, wartet unter „nochmal üben“. Die Einstufung zeigt mit wenigen Aufgaben, wo man gut anfängt. „Vorlesen“ und „Sprechen“ laufen auf diesem PC. Der Lernbericht (PDF, DOCX, ODT) fasst den Stand für Eltern und Lehrkräfte zusammen. Die KI läuft nur auf diesem PC, "
             + "antwortet ohne Links und verrät keine Lösung einer offenen Übung. Eigene Übungen legst du unter „Eigenschaften“ an oder liest sie als CSV ein; das Arbeitsblatt gibt es als ODT oder DOCX.",
    }, "nachhilfe", "hausaufgaben", "üben", "lernpfad", "mathe üben", "einmaleins", "brüche", "prozent", "englisch vokabeln", "das dass", "khanmigo", "anton", "duolingo", "simpleclub");

    // ---------- Fachaktion für die KI ----------

    ProgramKiAction TutorKiExercise => new(new AssistAction("uebung.erzeugen", "Übung erzeugen", ["übung", "uebung", "aufgabe", "erzeug", "neue", "üben", "frage"],
        [new AssistParam("frage", "Frage"), new AssistParam("antwort", "Antwort"),
         new AssistParam("erklaerung", "Lösungsweg", Required: false), new AssistParam("hinweis", "Hinweis", Required: false)]),
        (d, a) =>
        {
            var t = Nachhilfe.AktuellesThema(d) ?? throw new InvalidOperationException("Wähle zuerst ein Thema im Lernpfad.");
            Nachhilfe.UebungAnlegen(d, t.Id, a.GetValueOrDefault("frage") ?? "", a.GetValueOrDefault("antwort") ?? "", a.GetValueOrDefault("erklaerung") ?? "",
                a.GetValueOrDefault("hinweis") is { Length: > 0 } h ? [h] : [], "ki");
            _nhFeedback.Remove(d.Id);
        },
        (_, _) => [])
    { OnApplyNote = "Die Übung steht erst nach „Ja, behalten“ im offenen Lernplan – „Rückgängig“ nimmt sie wieder heraus." };

    // ---------- Befehle ----------

    Random? TutorRng() => TutorSeed is { } s ? new Random(s + _nhFeedback.Count) : null;

    void TutorNext(ProgramDocument d)
    {
        Nachhilfe.NaechsteUebung(d, TutorRng());
        _nhFeedback.Remove(d.Id); _nhKi.Remove(d.Id); _nhFokus = d.Id;
        _progMsg[TutorKey] = "Neue Übung – viel Erfolg!";
    }

    void TutorCheck(ProgramDocument d)
    {
        var u = Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d);
        TutorAntwort(d, TutorEntwurf(d, Nachhilfe.AntwortFeld(u)));
    }

    void TutorHint(ProgramDocument d)
    {
        if (Nachhilfe.EinstufungLaeuft(d)) throw new InvalidOperationException("In der Einstufung gibt es keine Hinweise. „Weiß ich noch nicht“ ist völlig in Ordnung.");
        var h = Nachhilfe.Hinweis(d); _nhFokus = d.Id;
        _progMsg[TutorKey] = h is null ? "Alle Hinweise sind schon zu sehen." + (Nachhilfe.Uebung(d)?["versuche"].AsText() is "0" ? " Versuch es jetzt – danach gibt es den Lösungsweg." : "") : "Hinweis: " + h;
    }

    void TutorSolution(ProgramDocument d)
    {
        if (Nachhilfe.EinstufungLaeuft(d)) throw new InvalidOperationException("In der Einstufung gibt es keinen Lösungsweg. „Weiß ich noch nicht“ ist völlig in Ordnung.");
        var schon = Nachhilfe.Uebung(d)?["geloest"].AsBool() == true;
        var s = Nachhilfe.LoesungZeigen(d); _nhFokus = d.Id;
        _nhFeedback[d.Id] = (s, false);
        _progMsg[TutorKey] = schon ? "So kommt man auf die Lösung." : "Lösungsweg gezeigt – die Übung zählt als „noch üben“.";
    }

    void TutorDue(ProgramDocument d)
    {
        var plan = Nachhilfe.Wiederholungsplan(d);
        var first = plan.FirstOrDefault(p => p.Faellig <= DateTime.Today) ?? plan.FirstOrDefault();
        if (first is null) { _progMsg[TutorKey] = "Noch nichts zu wiederholen – übe zuerst eine Runde (5 Übungen)."; return; }
        Nachhilfe.ThemaWaehlen(d, first.Thema.Id);
        TutorNext(d);
        _progMsg[TutorKey] = first.Faellig <= DateTime.Today ? $"Wiederholung: {first.Thema.Titel}." : $"Heute ist nichts fällig. Als Nächstes: {first.Thema.Titel} am {first.Faellig:dd.MM.yyyy}.";
    }

    void TutorToggleSocratic(ProgramDocument d)
    {
        if (_roleChild && d.Flag("sokratisch")) throw new InvalidOperationException("Im Kinderprofil bleibt der sokratische Modus an – das ändert nur eine erwachsene Person.");
        d.Set("sokratisch", !d.Flag("sokratisch"), d.Flag("sokratisch") ? "Sokratisch aus" : "Sokratisch an");
        _progMsg[TutorKey] = d.Flag("sokratisch") ? "Sokratischer Modus an: Lösungsweg erst nach einem Versuch." : "Sokratischer Modus aus: Lösungsweg jederzeit.";
    }

    void TutorToCards(ProgramDocument d)
    {
        var t = Nachhilfe.AktuellesThema(d) ?? throw new InvalidOperationException("Wähle zuerst ein Thema.");
        var own = Nachhilfe.Eigene(d, t.Id);
        if (own.Count == 0) throw new InvalidOperationException("Dieses Thema hat noch keine eigenen Übungen – lege unter „Eigenschaften“ eine an oder lies eine CSV ein.");
        var box = new LearnBox(_core.DataRoot); var deck = $"{Nachhilfe.Faecher.First(f => f.Id == t.Fach).Name}: {t.Titel}";
        var have = box.Store.Cards.Where(c => c.Deck == deck).Select(c => c.Front).ToHashSet();
        var n = 0;
        foreach (var (_, item, _) in own.Where(o => !have.Contains(o.Item.Frage))) { box.Add(deck, item.Frage, Nachhilfe.Musterloesung(item) + (item.Erklaerung.Length > 0 ? " – " + item.Erklaerung : "")); n++; }
        _core.Audit.Append(CurrentPrincipal.Name, "nachhilfe.karteikarten", $"{t.Id} {n}");
        _progMsg[TutorKey] = n == 0 ? "Alle Übungen stehen schon als Karten im Stapel „" + deck + "“." : $"{n} Karte(n) im Stapel „{deck}“ – unter „Lernen mit Karteikarten“.";
    }

    async Task TutorPickImport(ProgramDocument d)
    {
        if (await PickMediaFile("nh-import", "Übungen (CSV)", ["*.csv", "*.txt", "*.tsv"]) is { } f) ProgramRun(TutorKey, () => TutorImport(d, f));
    }

    public void TutorImport(ProgramDocument d, string file)
    {
        if (new FileInfo(file).Length > 2_000_000) throw new InvalidDataException("Die Datei ist zu groß (höchstens 2 MB).");
        var (n, skip) = Nachhilfe.CsvImport(d, File.ReadAllText(file));
        _progMsg[TutorKey] = $"{n} Übung(en) aus „{Path.GetFileName(file)}“ übernommen" + (skip.Count > 0 ? $", {skip.Count} übersprungen: " + string.Join("; ", skip.Take(3)) : ".") + (n > 0 ? " Strg+Z nimmt sie wieder heraus." : "");
    }

    /// <summary>Frage an die KI auf diesem PC (nie Internet). Antwort ohne Links; verrät sie die Lösung einer offenen Übung, wird sie zurückgehalten.</summary>
    public async Task TutorAskAsync(ProgramDocument d, string frage)
    {
        if (_nhBusy) { _progMsg[TutorKey] = "Die KI denkt noch nach …"; Show(TutorKey); return; }
        if (Nachhilfe.EinstufungLaeuft(d)) { _progMsg[TutorKey] = "In der Einstufung hilft die KI nicht mit. Danach wieder gern."; Show(TutorKey); return; }
        if (string.IsNullOrWhiteSpace(frage)) { _progMsg[TutorKey] = "Schreib zuerst deine Frage an die KI."; Show(TutorKey); return; }
        _nhBusy = true; _nhKi[d.Id] = "Die KI auf diesem PC denkt nach …"; Show(TutorKey);
        try
        {
            var core = AgentKi("lokal", out var pref);
            var a = await core.AskAsync(new KiRequest(Nachhilfe.KiFrage(d, frage), Nachhilfe.KiRolle, pref, UseKnowledge: false));
            if (!a.Ok) { _nhKi[d.Id] = "Die KI auf diesem PC antwortet gerade nicht: " + a.Text + " (Einrichten unter „KI fragen“ → Modell.)"; return; }
            var (text, held) = Nachhilfe.KiAntwortFiltern(d, a.Text);
            _nhKi[d.Id] = text;
            _core.Audit.Append(CurrentPrincipal.Name, "nachhilfe.ki", $"{d.Text("thema")} zeichen={a.Text.Length} zurueckgehalten={held} quelle={a.Backend}");
        }
        finally { _nhBusy = false; Show(TutorKey); }
    }
}
