using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Business.Termine;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820c STUDIO-BOOKING-01 „Terminbuchung“: Termintypen, Wochen-Verfügbarkeit, Ausnahmen und freie Zeiten wie in einem Buchungsplaner
/// (Vorbilder nur Arbeitsweise: Calendly, Cal.com, SimplyBook.me, Microsoft Bookings). Die Buchungsseite ist eine eigenständige HTML-Datei,
/// die eine Anfrage als ICS-Datei oder E-Mail-Entwurf erzeugt – Kunden erreichen sie erst, wenn du sie selbst veröffentlichst.
/// Der Testserver lauscht nur auf 127.0.0.1 (dieser PC). Fachkern: <see cref="Terminbuchung"/>, <see cref="BuchungsSeite"/>.</summary>
public partial class MainWindow
{
    public const string BookingKey = "terminbuchung-programm";
    const string BookingStudio = "STUDIO-BOOKING-01";
    /// <summary>Tests: „jetzt“ für freie Zeiten.</summary>
    public static Func<DateTime>? BookingNowOverride { get; set; }
    static DateTime BookingNow => BookingNowOverride?.Invoke() ?? DateTime.Now;
    static readonly CultureInfo BookingDe = CultureInfo.GetCultureInfo("de-DE");
    BuchungsServer? _bkServer;
    string _bkHtml = "";
    /// <summary>Gewählte freie Zeit (für „Buchung eintragen“) – nur in der Oberfläche, nicht im Dokument.</summary>
    DateTime? _bkSlot;
    string _bkTyp = "";
    /// <summary>T-0823i: gewählter Tag der Woche – die Seite zeigt nur dessen freie Zeiten (vorher ein Knopf je freier Zeit der ganzen Woche, montags über 70 Knöpfe).</summary>
    DateOnly? _bkTag;
    /// <summary>Bis zu so viele freie Zeiten eines Tages stehen als Knöpfe da, mehr (feines Raster) in einer Auswahlliste.</summary>
    const int BookingMaxSlotButtons = 16;
    /// <summary>Tests: Adresse des laufenden Testservers (leer = aus).</summary>
    public string BookingServerAddress => _bkServer?.Adresse ?? "";
    public string BookingLastDraft { get; private set; } = "";

    static readonly IBrush BookingFlaeche = new ImmutableSolidColorBrush(Color.Parse("#14FFFFFF"));
    static readonly IBrush BookingGewaehlt = new ImmutableSolidColorBrush(Color.Parse("#33C9A227"));
    static readonly IBrush BookingBelegt = new ImmutableSolidColorBrush(Color.Parse("#22F87171"));

    public static BuchungsDaten BookingOf(ProgramDocument d) => Terminbuchung.Lesen(d.Data);
    public T BookingChange<T>(ProgramDocument d, string label, Func<BuchungsDaten, T> change)
    {
        var s = BookingOf(d); var r = change(s);
        d.Edit(label, x => Terminbuchung.Schreiben(x, s));
        return r;
    }
    void BookingChange(ProgramDocument d, string label, Action<BuchungsDaten> change) => BookingChange(d, label, s => { change(s); return 0; });

    /// <summary>Belegte Zeiten aus dem eigenen Kalender („E-Mails &amp; Termine“) – ohne die Einträge, die aus diesen Buchungen stammen.</summary>
    List<(DateTime Von, DateTime Bis, string Was)> BookingCalendar(BuchungsDaten s, DateOnly von, DateOnly bis)
    {
        if (!s.EigenerKalender) return [];
        return [.. Cal.Occurrences(von.ToDateTime(TimeOnly.MinValue), bis.AddDays(1).ToDateTime(TimeOnly.MinValue))
            .Where(o => !o.Event.Uid.StartsWith("trendo-buchung-", StringComparison.Ordinal))
            .Select(o => o.Event.AllDay ? (o.Start.Date, o.Start.Date.AddDays(1), o.Event.Title) : (o.Start, o.End, o.Event.Title))];
    }

    TerminTyp? BookingType(BuchungsDaten s) => s.Typen.FirstOrDefault(t => t.Id == _bkTyp && t.Aktiv) ?? s.Typen.FirstOrDefault(t => t.Aktiv);
    static DateOnly BookingWeek(BuchungsDaten s) => SocialPlanMontag(BizJson.Datum(s.WocheAb) ?? DateOnly.FromDateTime(BookingNow));
    static DateOnly SocialPlanMontag(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    private void InitTerminbuchung()
    {
        Closed += (_, _) => { _bkServer?.Dispose(); _bkServer = null; }; // Testserver endet mit dem Fenster
        InitTerminbuchungSpec();
    }

    private void InitTerminbuchungSpec() => RegisterProgram(FachTabs, new ProgramSpec(BookingKey, BookingStudio, "Terminbuchung")
    {
        Sentence = "Termine buchen lassen wie mit einem Buchungsplaner: Termintypen mit Dauer und Puffer, deine Wochenzeiten, Ausnahmen, freie Zeiten neben deinem Kalender – und eine Buchungsseite, die Anfragen als Kalenderdatei oder E-Mail erzeugt.",
        Folder = "Terminbuchung",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Termine"] = 0, ["Buchung"] = 0, ["Buchungsseite"] = 0, ["Kalender"] = 1 },
        Templates =
        [
            new("leer", "Neuer Buchungsplan", "Ein Termintyp, Montag bis Freitag", () => Terminbuchung.Neu(DateOnly.FromDateTime(BookingNow))),
            new("beispiel", "Beispiel: Praxis", "Erstgespräch und Behandlung mit Puffern", () => Terminbuchung.Beispiel(DateOnly.FromDateTime(BookingNow))),
        ],
        Ribbon =
        [
            ("Termine", [
                new ProgramCmd("bk-type-add", "Termintyp hinzufügen", d => BookingAddType(d), Tip: "Neuer Typ mit 30 Minuten und 10 Minuten Puffer – rechts anpassen.") { NoKi = true },
                new ProgramCmd("bk-exc-add", "Ausnahme hinzufügen", d => BookingAddException(d), Tip: "Urlaub, Feiertag oder andere Zeiten an einem Tag.") { NoKi = true },
            ]),
            ("Buchung", [
                new ProgramCmd("bk-confirm", "Bestätigen", d => BookingConfirm(d), Tip: "Prüft, ob die Zeit noch frei ist, und trägt den Termin in deinen Kalender ein.") { NoKi = true },
                new ProgramCmd("bk-cancel", "Absagen", d => BookingCancel(d)) { NoKi = true },
                new ProgramCmd("bk-mail", "Antwort als E-Mail-Entwurf", d => BookingMailDraft(d), Tip: "Entwurf in „E-Mails & Termine“ – du schickst ihn selbst ab.") { NoKi = true },
            ]),
            ("Buchungsseite", [
                new ProgramCmd("bk-server", "Probe-Ansicht ein/aus", d => BookingServerToggle(d), Tip: "Zeigt die Buchungsseite nur auf diesem PC (127.0.0.1) im Browser – Kunden erreichen sie so nicht.") { NoKi = true },
            ]),
            ("Kalender", [
                new ProgramCmd("bk-ics-in", "Kalenderdatei einlesen …", d => _ = BookingPickIcs(d), Tip: "Anfragen von der Buchungsseite oder belegte Zeiten aus einem anderen Kalender.") { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("html", "Buchungsseite (HTML)", ".html", (d, f) => { BookingWritePage(d, f); return f; }),
            new("ics", "Buchungen (.ics)", ".ics", (d, f) => { AtomicFile.WriteAllText(f, Terminbuchung.IcsExport(BookingOf(d))); return f; }),
        ],
        SimpleExports = 2,
        PrimaryExport = "html",
        Menus = d =>
        [
            new("Buchung",
            [
                new("bk-key-confirm", "Bestätigen", () => ProgramRun(BookingKey, () => BookingConfirm(d)), "Strg+Umschalt+B", () => BookingSelected(d) is { Status: "angefragt" }),
                new("bk-key-mail", "Antwort als E-Mail-Entwurf", () => ProgramRun(BookingKey, () => BookingMailDraft(d)), "Strg+Umschalt+M", () => BookingSelected(d) is not null),
            ]),
            new(ProgramMenu.Ansicht,
            [
                new("bk-key-prev", "Woche zurück", () => ProgramRun(BookingKey, () => BookingGo(d, -1)), "Alt+Bild auf"),
                new("bk-key-next", "Woche vor", () => ProgramRun(BookingKey, () => BookingGo(d, 1)), "Alt+Bild ab"),
            ]),
        ],
        KiActions = [BookingKiType],
        KiHint = "Mit „termintyp.anlegen“ legst du GENAU EINEN Termintyp an: name, dauer (Minuten, 5–600), puffer_vor und puffer_nach (Minuten, 0–240), ort, beschreibung (ein Satz für die Kundschaft). "
               + "Buchungen legst du nie an und bestätigst nichts – das macht die Person selbst.",
        KiLocked = ["buchungen", "fremd", "typen", "woche", "ausnahmen", "email", "anbieter", "auswahl"],
        KiAllowed = ["hinweis"],
        FirstStepStreifen = true, FirstStep = new("Deinen Namen und die Zeiten eintragen", "Trag ein, wie du heißt (erscheint auf der Buchungsseite), an welchen Tagen du Zeit hast und welche Termine man buchen kann.",
            d => { ProgramShowProperties(BookingKey); _progMsg[BookingKey] = "Rechts „Name auf der Buchungsseite“ und die Wochenzeiten eintragen."; }, d => BookingOf(d).Anbieter.Length == 0),
        Workspace = BookingWorkspace, DataCheck = d => BookingOf(d), // T-0820k (K5)
        Properties = BookingProperties,
        Status = d =>
        {
            var s = BookingOf(d);
            int tn = s.Typen.Count(t => t.Aktiv), an = s.Buchungen.Count(b => b.Status == "angefragt");
            return $"{(tn == 1 ? "1 Termintyp" : tn + " Termintypen")} · {(an == 1 ? "1 Anfrage" : an + " Anfragen")} · {s.Buchungen.Count(b => b.Status == "bestaetigt")} bestätigt"
                + (_bkServer is { } sv ? $" · Probe-Ansicht auf diesem PC: {sv.Adresse}" : " · Buchungsseite noch nicht veröffentlicht");
        },
        Help = "Oben wählst du den Termintyp; die Woche zeigt je Tag, wie viele Zeiten frei sind, und darunter die freien Anfangszeiten des gewählten Tages – berechnet aus deinen Wochenzeiten, Ausnahmen, Puffern, schon gebuchten Terminen und (wenn eingeschaltet) deinem Kalender in „E-Mails & Termine“. "
             + "Nach einem Klick auf eine freie Zeit trägst du rechts die Buchung ein. „Bestätigen“ prüft die Zeit erneut und legt den Termin in deinen Kalender. "
             + "Die Buchungsseite (Export HTML) ist eine einzelne Datei ohne Server: Kundinnen und Kunden wählen eine Zeit und laden eine Kalenderdatei mit der Anfrage herunter oder öffnen einen E-Mail-Entwurf an dich. "
             + "Ehrlich: Erreichbar ist die Seite erst, wenn DU sie veröffentlichst (z. B. mit dem Webseiten-Studio) – Trendo lädt nichts hoch. Freie Zeiten auf der Seite sind ein Stand vom Export; nach neuen Buchungen neu exportieren. "
             + "Die Probe-Ansicht zeigt die Seite nur auf diesem PC (127.0.0.1). Anfragen kommen per „Kalenderdatei einlesen“ oder E-Mail zurück.",
    }, "terminbuchung", "termine buchen", "buchungsseite", "online terminbuchung", "calendly", "cal.com", "simplybook", "bookings", "sprechzeiten", "verfügbarkeit", "freie termine", "terminplaner");

    ProgramKiAction BookingKiType => new(new AssistAction("termintyp.anlegen", "Termintyp anlegen", ["termintyp", "terminart", "leistung", "termin", "dauer", "puffer", "angebot", "behandlung", "beratung"],
        [new AssistParam("name", "Name"), new AssistParam("dauer", "Dauer (Minuten)"), new AssistParam("puffer_vor", "Puffer vorher", Required: false), new AssistParam("puffer_nach", "Puffer nachher", Required: false),
         new AssistParam("ort", "Ort", Required: false), new AssistParam("beschreibung", "Beschreibung", Required: false)]),
        (d, a) => BookingChange(d, "KI-Termintyp", s =>
        {
            static int N(string? v, int fallback, string was) => string.IsNullOrWhiteSpace(v) ? fallback : int.TryParse(new string(v.Where(char.IsDigit).ToArray()), out var n) ? n : throw new InvalidOperationException($"{was}: „{v}“ ist keine Minutenzahl.");
            return Terminbuchung.TypAnlegen(s, a.GetValueOrDefault("name") ?? "", N(a.GetValueOrDefault("dauer"), 0, "Dauer"), N(a.GetValueOrDefault("puffer_vor"), 0, "Puffer vorher"), N(a.GetValueOrDefault("puffer_nach"), 10, "Puffer nachher"), a.GetValueOrDefault("ort") ?? "", a.GetValueOrDefault("beschreibung") ?? "");
        }),
        (_, _) => [])
    { OnApplyNote = "Der Termintyp steht nach „Ja, behalten“ in der Liste und auf der nächsten Buchungsseite – „Rückgängig“ nimmt ihn heraus.", MakesFile = false };

    // ---------- Befehle ----------

    public static Buchung? BookingSelected(ProgramDocument d) { var s = BookingOf(d); return s.Buchungen.FirstOrDefault(b => b.Id == s.Auswahl); }

    public TerminTyp BookingAddType(ProgramDocument d)
    {
        var t = BookingChange(d, "Termintyp", s => { var n = 1; while (s.Typen.Any(x => x.Name == $"Neuer Termin {n}")) n++; return Terminbuchung.TypAnlegen(s, $"Neuer Termin {n}", 30, 0, 10, "", ""); });
        _bkTyp = t.Id;
        _progMsg[BookingKey] = $"Termintyp „{t.Name}“ angelegt – rechts Name, Dauer und Puffer anpassen.";
        return t;
    }

    public void BookingAddException(ProgramDocument d)
    {
        var tag = BookingWeek(BookingOf(d));
        BookingChange(d, "Ausnahme", s => s.Ausnahmen.Add(new Ausnahme { Datum = BizJson.Iso(tag), Zeiten = "", Grund = "geschlossen" }));
        _progMsg[BookingKey] = $"Ausnahme am {tag:dd.MM.yyyy} (geschlossen) – rechts Datum und Zeiten anpassen.";
    }

    public void BookingGo(ProgramDocument d, int weeks)
    {
        var w = weeks == 0 ? SocialPlanMontag(DateOnly.FromDateTime(BookingNow)) : BookingWeek(BookingOf(d)).AddDays(7 * weeks);
        d.Set("wocheAb", BizJson.Iso(w), "Woche");
        _bkSlot = null;
    }

    public Buchung BookingBook(ProgramDocument d, string typId, DateTime start, string name, string email, string telefon, string notiz)
    {
        var s0 = BookingOf(d); var tag = DateOnly.FromDateTime(start);
        var cal = BookingCalendar(s0, tag, tag);
        var b = BookingChange(d, "Buchung", s => Terminbuchung.Buchen(s, typId, start, name, email, telefon, notiz, BookingNow, cal));
        _bkSlot = null;
        _progMsg[BookingKey] = $"Buchung für {b.Name} am {Terminbuchung.Zeitraum(start, b.Dauer)} eingetragen (angefragt) – „Bestätigen“ legt sie in deinen Kalender.";
        return b;
    }

    public void BookingConfirm(ProgramDocument d)
    {
        var b = BookingSelected(d) ?? throw new InvalidOperationException("Erst eine Buchung wählen.");
        var t = Terminbuchung.Zeit(b.Start) ?? throw new InvalidOperationException("Die Buchung hat keinen gültigen Beginn.");
        var s0 = BookingOf(d); var cal = BookingCalendar(s0, DateOnly.FromDateTime(t), DateOnly.FromDateTime(t));
        BookingChange(d, "Bestätigt", s => Terminbuchung.Bestaetigen(s, b.Id, BookingNow, cal));
        var info = "";
        if (BookingOf(d).InKalender)
        {
            var s = BookingOf(d); var bb = Terminbuchung.HoleBuchung(s, b.Id); var ev = Terminbuchung.Eintrag(s, bb);
            Cal.Add(ev); bb.KalenderUid = ev.Uid; d.Track(x => Terminbuchung.Schreiben(x, s));
            info = " Der Termin steht in „E-Mails & Termine“.";
        }
        _progMsg[BookingKey] = $"{b.Name} am {Terminbuchung.Zeitraum(t, b.Dauer)} bestätigt.{info} Die Antwort an {(b.Email.Length > 0 ? b.Email : "die Person")} schickst du selbst („Antwort als E-Mail-Entwurf“).";
    }

    public void BookingCancel(ProgramDocument d)
    {
        var b = BookingSelected(d) ?? throw new InvalidOperationException("Erst eine Buchung wählen.");
        BookingChange(d, "Abgesagt", s => Terminbuchung.Absagen(s, b.Id));
        var uid = b.KalenderUid.Length > 0 ? b.KalenderUid : "trendo-buchung-" + b.Id;
        var removed = Cal.Get(uid) is not null; if (removed) Cal.Delete(uid);
        _progMsg[BookingKey] = $"Termin von {b.Name} abgesagt" + (removed ? ", aus deinem Kalender entfernt." : ".") + " Die Absage schickst du selbst („Antwort als E-Mail-Entwurf“).";
    }

    /// <summary>Antwort als Entwurf in „E-Mails &amp; Termine“ und als .eml-Datei – Trendo verschickt nichts.</summary>
    public string BookingMailDraft(ProgramDocument d)
    {
        var s = BookingOf(d); var b = BookingSelected(d) ?? throw new InvalidOperationException("Erst eine Buchung wählen.");
        if (b.Email.Length == 0) throw new InvalidOperationException($"Für {b.Name} ist keine E-Mail-Adresse eingetragen.");
        var t = Terminbuchung.Zeit(b.Start) ?? throw new InvalidOperationException("Die Buchung hat keinen gültigen Beginn.");
        var typ = s.Typen.FirstOrDefault(x => x.Id == b.Typ);
        var von = s.Anbieter.Length > 0 ? s.Anbieter : "";
        var (subject, body) = b.Status switch
        {
            "bestaetigt" => ($"Terminbestätigung: {typ?.Name ?? "Termin"} am {t:dd.MM.yyyy}", $"Hallo {b.Name},\n\nhiermit bestätige ich deinen Termin „{typ?.Name ?? "Termin"}“ am {Terminbuchung.Zeitraum(t, b.Dauer)}" + (typ?.Ort is { Length: > 0 } o ? $"\nOrt: {o}" : "") + $".\n\n{s.Hinweis}\n\nViele Grüße\n{von}"),
            "abgesagt" => ($"Absage: Termin am {t:dd.MM.yyyy}", $"Hallo {b.Name},\n\nleider muss ich den Termin am {Terminbuchung.Zeitraum(t, b.Dauer)} absagen. Gern kannst du über die Buchungsseite eine neue Zeit wählen.\n\nViele Grüße\n{von}"),
            _ => ($"Deine Terminanfrage am {t:dd.MM.yyyy}", $"Hallo {b.Name},\n\ndanke für deine Anfrage für „{typ?.Name ?? "Termin"}“ am {Terminbuchung.Zeitraum(t, b.Dauer)}. Ich melde mich mit einer Bestätigung.\n\nViele Grüße\n{von}"),
        };
        var draft = new MailDraft(b.Email, subject, body.TrimEnd());
        MailBoxes.SaveDraft(draft);
        var dir = WorkFolder("Terminbuchung"); var stem = DevStudio.SafeName($"{subject}");
        var file = Path.Combine(dir, stem + ".eml"); for (var n = 2; File.Exists(file); n++) file = Path.Combine(dir, $"{stem} ({n}).eml");
        AtomicFile.WriteAllText(file, MailCenter.ToEml(draft, DateTimeOffset.Now));
        BookingLastDraft = file;
        _core.Audit.Append(CurrentPrincipal.Name, "termin.entwurf", $"{b.Id} {b.Status}");
        _progMsg[BookingKey] = $"Entwurf an {b.Email} liegt in „E-Mails & Termine“ unter Entwürfe und als Datei: {file}. Trendo verschickt nichts – prüfen und selbst senden.";
        return file;
    }

    /// <summary>Buchungsseite schreiben (eigenständiges HTML, freie Zeiten der nächsten 21 Tage).</summary>
    public string BookingWritePage(ProgramDocument d, string file)
    {
        var s = BookingOf(d);
        if (s.Typen.All(t => !t.Aktiv)) throw new InvalidOperationException("Es gibt keinen aktiven Termintyp – erst einen anlegen.");
        if (!MailCenter.ValidEmail(s.Email)) throw new InvalidOperationException("Rechts eine E-Mail-Adresse eintragen – an sie gehen die Anfragen der Buchungsseite.");
        var now = BookingNow; var today = DateOnly.FromDateTime(now);
        var html = BuchungsSeite.Html(s, now, 21, BookingCalendar(s, today, today.AddDays(22)));
        AtomicFile.WriteAllText(UserFile(file), html); // T-0764: Ort/Name bestimmt der Nutzer – Kinder nur Freigabe
        _core.Audit.Append(CurrentPrincipal.Name, "termin.seite", Path.GetFileName(file));
        return file;
    }

    public void BookingServerToggle(ProgramDocument d)
    {
        if (_bkServer is not null)
        {
            _bkServer.Dispose(); _bkServer = null;
            _progMsg[BookingKey] = "Probe-Ansicht beendet.";
            return;
        }
        var s = BookingOf(d);
        if (!MailCenter.ValidEmail(s.Email)) throw new InvalidOperationException("Rechts eine E-Mail-Adresse eintragen – an sie gehen die Anfragen der Buchungsseite.");
        BookingRefreshHtml(d);
        _bkServer = new BuchungsServer(() => Volatile.Read(ref _bkHtml));
        _core.Audit.Append(CurrentPrincipal.Name, "termin.testserver", _bkServer.Adresse);
        if (!_opt.Isolated) Launch(_bkServer.Adresse);
        _progMsg[BookingKey] = $"Probe-Ansicht läuft auf {_bkServer.Adresse} – nur auf diesem PC erreichbar. Kundinnen und Kunden erreichen die Seite erst, wenn du sie selbst veröffentlichst (Export „Buchungsseite“ und z. B. Webseiten-Studio).";
    }

    void BookingRefreshHtml(ProgramDocument d)
    {
        var s = BookingOf(d); var now = BookingNow; var today = DateOnly.FromDateTime(now);
        if (s.Typen.All(t => !t.Aktiv) || !MailCenter.ValidEmail(s.Email)) return;
        Volatile.Write(ref _bkHtml, BuchungsSeite.Html(s, now, 21, BookingCalendar(s, today, today.AddDays(22))));
    }

    async Task BookingPickIcs(ProgramDocument d)
    {
        if (await PickMediaFile("bk-ics", "Kalenderdatei (ICS)", ["*.ics"]) is { } f) ProgramRun(BookingKey, () => BookingImportIcs(d, f));
    }

    public (int Anfragen, int Belegt) BookingImportIcs(ProgramDocument d, string file)
    {
        var text = File.ReadAllText(file);
        var r = BookingChange(d, "Kalenderdatei eingelesen", s => Terminbuchung.IcsImport(s, text));
        _progMsg[BookingKey] = $"Aus „{Path.GetFileName(file)}“: {r.Anfragen} Anfragen, {r.Belegt} belegte Zeiten." + (r.Hinweise.Count > 0 ? " " + string.Join(" ", r.Hinweise.Take(3)) : "");
        return (r.Anfragen, r.Belegt);
    }

    // ---------- Oberfläche ----------

    Control BookingWorkspace(ProgramDocument d)
    {
        BookingRefreshHtml(d);
        var s = BookingOf(d); var week = BookingWeek(s); var now = BookingNow; var typ = BookingType(s);
        var root = new StackPanel { Name = "bk-work", [WorkSurface.KindProperty] = "Wochenkalender mit freien Zeiten und Buchungsseite (wie Calendly)", Spacing = Raster.A12, Margin = new Thickness(Raster.A4, 0, Raster.A8, Raster.A4) };

        // Kopf: Typ und Woche
        var types = s.Typen.Where(t => t.Aktiv).Select(t => (t.Id, $"{t.Name} ({t.Dauer} min)")).ToList();
        root.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = {
            types.Count > 0 ? BueroCombo(BookingKey, "bk-type", types, typ?.Id ?? "", v => { _bkTyp = v; _bkSlot = null; }, 240) : P("Kein aktiver Termintyp.", K4Warn),
            Pos(new TextBlock { Name = "bk-range", Text = $"Woche {ISOWeek.GetWeekOfYear(week.ToDateTime(TimeOnly.MinValue))} · {week:dd.MM.} – {week.AddDays(6):dd.MM.yyyy}", Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A12, 0) }, 1),
            Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A4, Children = {
                KrBtn("bk-prev", "Zurück", () => BookingGo(d, -1), key: BookingKey), KrBtn("bk-today", "Diese Woche", () => BookingGo(d, 0), key: BookingKey), KrBtn("bk-next", "Vor", () => BookingGo(d, 1), key: BookingKey) } }, 2) } });

        // Ehrlicher Stand der Buchungsseite
        root.Children.Add(new Border { Name = "bk-publish", Padding = new Thickness(Raster.A12, Raster.A8), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = BookingFlaeche, BorderBrush = _bkServer is null ? K4Warn : K4Good, BorderThickness = new Thickness(3, 0, 0, 0),
            Child = new StackPanel { Spacing = Raster.A4, Children = {
                new TextBlock { Text = _bkServer is { } sv ? $"Probe-Ansicht läuft: {sv.Adresse} – nur auf diesem PC." : "Die Buchungsseite ist noch nirgends veröffentlicht.", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = "Kundinnen und Kunden erreichen sie erst, wenn du die exportierte HTML-Datei selbst veröffentlichst (z. B. mit dem Webseiten-Studio, nach deinem Ja). Trendo lädt nichts hoch.", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap },
                new WrapPanel { Children = {
                    KrBtn("bk-server-btn", _bkServer is null ? "Probe-Ansicht auf diesem PC starten" : "Probe-Ansicht beenden", () => BookingServerToggle(d), key: BookingKey).Also(b => b.Margin = new Thickness(0, 0, Raster.A8, 0)),
                    KrBtn("bk-server-open", "Im Browser öffnen", () => { if (_bkServer is null) throw new InvalidOperationException("Die Probe-Ansicht läuft nicht."); if (!_opt.Isolated) Launch(_bkServer.Adresse); }, key: BookingKey).Also(b => b.IsEnabled = _bkServer is not null) } } } } });

        // Woche als Tagesauswahl (Zeiten, Belegtes, Zahl der freien Zeiten), darunter die freien Anfangszeiten des gewählten Tages
        var grid = new ListBox { Name = "bk-week", SelectionMode = SelectionMode.Single, Background = Brushes.Transparent, Padding = new Thickness(0), ItemsPanel = new FuncTemplate<Panel?>(() => new UniformGrid { Rows = 1 }) };
        ScrollViewer.SetHorizontalScrollBarVisibility(grid, ScrollBarVisibility.Disabled);
        AutomationProperties.SetName(grid, "Tag wählen");
        foreach (var r in new[] { "SystemControlHighlightListAccentLowBrush", "SystemControlHighlightListAccentMediumBrush", "SystemControlHighlightListAccentHighBrush" }) grid.Resources[r] = BookingFlaeche; // gewählt: goldener Rand statt Goldfläche (Schrift bleibt lesbar)
        var cal = BookingCalendar(s, week, week.AddDays(6));
        List<Slot> frei = typ is null ? [] : Terminbuchung.FreieZeiten(s, typ.Id, week, week.AddDays(6), now, cal);
        var busy = Terminbuchung.Belegungen(s, cal);
        List<string> Belegt(DateOnly tag) => [.. busy.Where(x => DateOnly.FromDateTime(x.Von) == tag).OrderBy(x => x.Von).Select(x => $"{x.Von:HH:mm}–{x.Bis:HH:mm} {x.Was}")];
        static string FreieZeitenText(int n) => n == 1 ? "1 freie Zeit" : $"{n} freie Zeiten";
        for (var i = 0; i < 7; i++)
        {
            var day = week.AddDays(i); var col = new StackPanel { Spacing = 2, Margin = new Thickness(0) };
            var exc = s.Ausnahmen.FirstOrDefault(a => a.Datum == BizJson.Iso(day));
            col.Children.Add(new TextBlock { Text = day.ToString("ddd dd.MM.", BookingDe), Foreground = day == DateOnly.FromDateTime(now) ? Accent : Muted, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold });
            col.Children.Add(new TextBlock { Text = exc is not null ? (exc.Zeiten.Length == 0 ? "geschlossen" : exc.Zeiten) + (exc.Grund.Length > 0 ? $" ({exc.Grund})" : "") : Terminbuchung.FensterText(Terminbuchung.TagFenster(s, day)) is { Length: > 0 } ft ? ft : "keine Zeiten", Foreground = exc is not null ? K4Warn : Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            var k = 0;
            foreach (var b in busy.Where(x => DateOnly.FromDateTime(x.Von) == day).OrderBy(x => x.Von))
                col.Children.Add(new Border { Background = BookingBelegt, CornerRadius = new CornerRadius(4), Padding = new Thickness(Raster.A4, 1), Child = new TextBlock { Name = $"bk-busy-{i}-{k++}", Text = $"{b.Von:HH:mm}–{b.Bis:HH:mm} {b.Was}", Foreground = Text, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } });
            var anzahl = frei.Count(x => DateOnly.FromDateTime(x.Start) == day);
            col.Children.Add(new TextBlock { Name = $"bk-day-{i}-free", Text = anzahl == 0 ? "nichts frei" : $"{anzahl} frei", Foreground = anzahl == 0 ? Muted : Text, FontSize = Schrift.Text, FontWeight = anzahl == 0 ? FontWeight.Normal : FontWeight.SemiBold });
            var belegt = Belegt(day); // volle Tage bleiben wählbar: So kommen Tastatur und Vorleser an das Belegte
            var item = new ListBoxItem { Name = $"bk-day-{i}", Tag = day, Content = col, IsEnabled = anzahl > 0 || belegt.Count > 0, Padding = new Thickness(Raster.A8), BorderThickness = new Thickness(1), VerticalContentAlignment = VerticalAlignment.Top, CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(item, $"{day.ToString("dddd dd.MM.", BookingDe)}: {(anzahl == 0 ? "nichts frei" : FreieZeitenText(anzahl))}{(belegt.Count == 0 ? "" : ". Belegt: " + string.Join(", ", belegt))}");
            grid.Items.Add(item);
        }
        var tage = grid.Items.OfType<ListBoxItem>().Where(x => x.IsEnabled).ToList();
        var slots = new StackPanel { Name = "bk-slots", Spacing = Raster.A8 };
        void Waehlen(DateTime st) { _bkSlot = st; _bkTyp = typ!.Id; _bkTag = DateOnly.FromDateTime(st); Show(BookingKey); ProgramShowProperties(BookingKey); }
        void Zeiten()
        {
            slots.Children.Clear();
            foreach (var x in grid.Items.OfType<ListBoxItem>()) x.BorderBrush = x == grid.SelectedItem ? Accent : Brushes.Transparent;
            if (grid.SelectedItem is not ListBoxItem { Tag: DateOnly tag }) return;
            var i = tag.DayNumber - week.DayNumber; var am = frei.Where(x => DateOnly.FromDateTime(x.Start) == tag).Select(x => x.Start).ToList();
            slots.Children.Add(new TextBlock { Name = "bk-slots-title", Text = $"{tag.ToString("dddd, d. MMMM", BookingDe)}: {(am.Count == 0 ? "nichts frei" : "Anfangszeit wählen")}", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold });
            if (am.Count == 0) { slots.Children.Add(new TextBlock { Name = "bk-slots-belegt", Text = "Belegt: " + string.Join(", ", Belegt(tag)), Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }); return; }
            if (am.Count > BookingMaxSlotButtons)
            {
                var liste = new ComboBox { Name = "bk-slot-list", PlaceholderText = FreieZeitenText(am.Count) + " …", ItemsSource = am.Select(x => x.ToString("HH:mm", CultureInfo.InvariantCulture)).ToList(), SelectedIndex = _bkSlot is { } g ? am.IndexOf(g) : -1, MinWidth = 180 };
                AutomationProperties.SetName(liste, $"Freie Zeiten am {tag.ToString("dddd dd.MM.", BookingDe)}");
                AutomationProperties.SetHelpText(liste, "Mit den Pfeiltasten wählen, Enter übernimmt.");
                // Pfeiltasten wandern nur; übernommen wird mit Enter oder per Klick (Liste schließt sich). Esc und Weggehen stellen den alten Stand wieder her.
                var alt = liste.SelectedIndex; void Zurueck() => liste.SelectedIndex = alt;
                bool Uebernehmen() { if (liste.SelectedIndex < 0 || liste.SelectedIndex == alt) return false; Waehlen(am[liste.SelectedIndex]); return true; }
                liste.DropDownClosed += (_, _) => Uebernehmen();
                liste.AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Escape) Zurueck(); else if (e.Key == Key.Enter && !liste.IsDropDownOpen && Uebernehmen()) e.Handled = true; }, RoutingStrategies.Tunnel);
                liste.LostFocus += (_, _) => { if (!liste.IsDropDownOpen) Zurueck(); };
                slots.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A8, Children = { liste, P("Pfeiltasten wählen, Enter übernimmt.").Also(t => t.VerticalAlignment = VerticalAlignment.Center) } });
                return;
            }
            var reihe = new WrapPanel();
            for (var j = 0; j < am.Count; j++)
            {
                var st = am[j];
                var btn = new Button { Name = $"bk-slot-{i}-{j}", Content = st.ToString("HH:mm", CultureInfo.InvariantCulture), MinWidth = 72, HorizontalContentAlignment = HorizontalAlignment.Center, Padding = new Thickness(Raster.A8, Raster.A4), Margin = new Thickness(0, 0, Raster.A8, Raster.A8),
                    Background = _bkSlot == st ? BookingGewaehlt : BookingFlaeche, FontSize = Schrift.Text };
                AutomationProperties.SetName(btn, $"Frei: {st.ToString("dddd dd.MM. HH:mm", BookingDe)} für {typ!.Name}");
                btn.Click += (_, _) => Waehlen(st);
                reihe.Children.Add(btn);
            }
            slots.Children.Add(reihe);
        }
        grid.SelectedItem = tage.FirstOrDefault(x => x.Tag is DateOnly t && t == _bkTag) ?? tage.FirstOrDefault(x => frei.Any(f => DateOnly.FromDateTime(f.Start) == (DateOnly)x.Tag!)) ?? tage.FirstOrDefault();
        Zeiten();
        grid.SelectionChanged += (_, _) => { if (grid.SelectedItem is ListBoxItem { Tag: DateOnly t }) { _bkTag = t; Zeiten(); } }; // ohne Neuaufbau: der Tastaturfokus bleibt in der Woche
        // Pfeil links/rechts, Pos1 und Ende gehen durch die wählbaren Tage (ein UniformGrid kann das nicht von selbst)
        grid.AddHandler(KeyDownEvent, (_, e) =>
        {
            var i = grid.SelectedItem is ListBoxItem x ? tage.IndexOf(x) : -1; var ziel = e.Key switch { Key.Left => i - 1, Key.Right => i + 1, Key.Home => 0, Key.End => tage.Count - 1, _ => -2 };
            if (ziel == -2 || tage.Count == 0) return;
            e.Handled = true; if (ziel < 0 || ziel >= tage.Count) return;
            grid.SelectedItem = tage[ziel]; tage[ziel].Focus(NavigationMethod.Directional);
        }, RoutingStrategies.Tunnel);
        // Woche ohne freie Zeit (z. B. Sonntagabend): wie bei Buchungsplanern die nächste freie Zeit nennen und hinspringen lassen
        var bisVoraus = typ is null ? week : DateOnly.FromDateTime(now).AddDays(Math.Max(0, typ.TageVoraus));
        if (typ is not null && frei.Count == 0 && week.AddDays(7) <= bisVoraus)
        {
            var ab = week.AddDays(7);
            var naechste = Terminbuchung.FreieZeiten(s, typ.Id, ab, bisVoraus, now, BookingCalendar(s, ab, bisVoraus)).FirstOrDefault();
            var hint = new WrapPanel { Name = "bk-next-free", Children = {
                new TextBlock { Name = "bk-next-free-text", Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A8, 0),
                    Text = naechste is null ? $"In dieser Woche ist nichts frei – und bis {bisVoraus:dd.MM.} auch nicht (Tage im Voraus: {typ.TageVoraus})."
                        : $"In dieser Woche ist nichts frei. Nächste freie Zeit: {naechste.Start.ToString("dddd dd.MM. HH:mm", BookingDe)}." } } };
            if (naechste is not null)
            {
                var ziel = SocialPlanMontag(DateOnly.FromDateTime(naechste.Start));
                hint.Children.Add(KrBtn("bk-next-free-go", "Zur Woche mit freier Zeit", () => { d.Set("wocheAb", BizJson.Iso(ziel), "Woche"); _bkSlot = null; }, key: BookingKey));
            }
            root.Children.Add(hint);
        }
        root.Children.Add(KrCard(new StackPanel { Spacing = Raster.A8, Children = { H(typ is null ? "Freie Zeiten" : $"Freie Zeiten für „{typ.Name}“ ({frei.Count})", Schrift.Text),
            P(s.EigenerKalender ? "Belegt (rot): Buchungen und Termine aus deinem Kalender in „E-Mails & Termine“, jeweils mit Puffer." : "Belegt (rot): nur Buchungen – dein Kalender wird nicht berücksichtigt (rechts einschaltbar).", Muted), grid, slots } }, "bk-week-card"));

        // Buchungen
        var list = new StackPanel { Name = "bk-list", Spacing = Raster.A4, Children = { H($"Buchungen ({s.Buchungen.Count(b => b.Status != "abgesagt")})", Schrift.Text) } };
        var n = 0;
        foreach (var b in s.Buchungen.OrderBy(b => b.Status switch { "angefragt" => 0, "bestaetigt" => 1, _ => 2 }).ThenBy(b => b.Start, StringComparer.Ordinal))
        {
            var id = b.Id; var t = Terminbuchung.Zeit(b.Start); var typName = s.Typen.FirstOrDefault(x => x.Id == b.Typ)?.Name ?? "Termin"; var idx = n++;
            var row = new Button { Name = "bk-row-" + idx, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(Raster.A8, Raster.A4),
                Background = s.Auswahl == id ? BookingGewaehlt : BookingFlaeche, BorderBrush = b.Status switch { "bestaetigt" => K4Good, "angefragt" => Accent, _ => Muted }, BorderThickness = new Thickness(3, 0, 0, 0),
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = {
                    new StackPanel { Children = {
                        new TextBlock { Text = $"{b.Name} · {typName}", Foreground = b.Status == "abgesagt" ? Muted : Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                        new TextBlock { Text = (t is { } tt ? Terminbuchung.Zeitraum(tt, b.Dauer) : b.Start) + (b.Email.Length > 0 ? " · " + b.Email : "") + (b.Herkunft == "ics" ? " · aus ICS" : ""), Foreground = Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } },
                    Pos(new TextBlock { Name = $"bk-row-{idx}-status", Text = Terminbuchung.StatusName(b.Status), Foreground = b.Status switch { "bestaetigt" => K4Good, "angefragt" => Accent, _ => Muted }, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center }, 1) } } };
            AutomationProperties.SetName(row, $"{b.Name}, {typName}, {(t is { } t2 ? t2.ToString("dd.MM. HH:mm", CultureInfo.InvariantCulture) : "")}, {Terminbuchung.StatusName(b.Status)}");
            row.Click += (_, _) => { d.Data["auswahl"] = id; ProgramShowProperties(BookingKey); Show(BookingKey); };
            row.ContextMenu = BueroMenu(BookingKey, $"bk-row-{idx}-menu", () => d.Data["auswahl"] = id,
                ("bk-ctx-confirm", "Bestätigen", () => BookingConfirm(d), b.Status == "angefragt"),
                ("bk-ctx-cancel", "Absagen", () => BookingCancel(d), b.Status != "abgesagt"),
                ("bk-ctx-mail", "Antwort als E-Mail-Entwurf", () => BookingMailDraft(d), b.Email.Length > 0),
                ("-", "", () => { }, true),
                ("bk-ctx-del", "Löschen", () => BookingChange(d, "Buchung gelöscht", x => x.Buchungen.RemoveAll(y => y.Id == id)), b.Status != "bestaetigt"));
            list.Children.Add(row);
        }
        if (n == 0) list.Children.Add(P("Noch keine Buchungen. Einen Tag und eine freie Zeit anklicken, um selbst eine einzutragen – oder Anfragen von der Buchungsseite per „Kalenderdatei einlesen“ übernehmen.", Muted));
        root.Children.Add(KrCard(list, "bk-list-card"));
        BueroFileDrop(root, BookingKey, BueroExt([".ics"]), "Kalenderdateien (ICS)", (dd, files) => { foreach (var f in files) BookingImportIcs(dd, f); });
        return root;
    }

    Control BookingProperties(ProgramDocument d)
    {
        var s = BookingOf(d); var sp = new StackPanel { Name = "bk-props", Spacing = Raster.A8 };
        void Set(string label, Action<BuchungsDaten> a) => BookingChange(d, label, a);

        // Neue Buchung in die gewählte freie Zeit
        if (_bkSlot is { } slot && BookingType(s) is { } typ)
        {
            var name = BueroBox("bk-new-name", "", "Vor- und Nachname", _ => { });
            var mail = BueroBox("bk-new-mail", "", "name@example.org", _ => { });
            var tel = BueroBox("bk-new-tel", "", "optional", _ => { });
            var note = BueroBox("bk-new-note", "", "optional", _ => { }, true);
            sp.Children.Add(KrCard(new StackPanel { Spacing = Raster.A8, Children = {
                H($"Buchung: {typ.Name}", Schrift.Text),
                new TextBlock { Name = "bk-new-time", Text = Terminbuchung.Zeitraum(slot, typ.Dauer), Foreground = Accent, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold },
                BueroLabeled("Name", name), BueroLabeled("E-Mail", mail), BueroLabeled("Telefon", tel), BueroLabeled("Notiz", note),
                new WrapPanel { Children = {
                    KrBtn("bk-new-save", "Eintragen", () => BookingBook(d, typ.Id, slot, name.Text ?? "", mail.Text ?? "", tel.Text ?? "", note.Text ?? ""), key: BookingKey).Also(b => b.Margin = new Thickness(0, 0, Raster.A8, 0)),
                    KrBtn("bk-new-cancel", "Abbrechen", () => _bkSlot = null, key: BookingKey) } } } }, "bk-new-card"));
        }

        // Gewählte Buchung
        if (BookingSelected(d) is { } sel)
        {
            var id = sel.Id;
            sp.Children.Add(H($"Buchung von {sel.Name}", Schrift.Text));
            sp.Children.Add(new TextBlock { Text = (Terminbuchung.Zeit(sel.Start) is { } t ? Terminbuchung.Zeitraum(t, sel.Dauer) : sel.Start) + " · " + Terminbuchung.StatusName(sel.Status), Foreground = Text, FontSize = Schrift.Hilfe });
            sp.Children.Add(BueroLabeled("E-Mail", BueroBox("bk-sel-mail", sel.Email, "name@example.org", v => ProgramRun(BookingKey, () =>
            {
                if (v.Trim().Length > 0 && !MailCenter.ValidEmail(v)) throw new FormatException($"„{v}“ ist keine E-Mail-Adresse.");
                Set("E-Mail", x => Terminbuchung.HoleBuchung(x, id).Email = v.Trim());
            }))));
            sp.Children.Add(BueroLabeled("Notiz", BueroBox("bk-sel-note", sel.Notiz, "", v => Set("Notiz", x => Terminbuchung.HoleBuchung(x, id).Notiz = v), true)));
            sp.Children.Add(new WrapPanel { Children = {
                KrBtn("bk-sel-confirm", "Bestätigen", () => BookingConfirm(d), key: BookingKey).Also(b => { b.Margin = new Thickness(0, 0, Raster.A8, Raster.A8); b.IsEnabled = sel.Status == "angefragt"; }),
                KrBtn("bk-sel-cancel", "Absagen", () => BookingCancel(d), key: BookingKey).Also(b => { b.Margin = new Thickness(0, 0, Raster.A8, Raster.A8); b.IsEnabled = sel.Status != "abgesagt"; }),
                KrBtn("bk-sel-mail", "E-Mail-Entwurf", () => BookingMailDraft(d), key: BookingKey).Also(b => { b.Margin = new Thickness(0, 0, 0, Raster.A8); b.IsEnabled = sel.Email.Length > 0; }) } });
        }

        // Anbieter
        sp.Children.Add(H("Auf der Buchungsseite", Schrift.Text));
        sp.Children.Add(BueroLabeled("Name auf der Buchungsseite", BueroBox("bk-f-anbieter", s.Anbieter, "z. B. Praxis Muster", v => Set("Name", x => x.Anbieter = v.Trim()))));
        sp.Children.Add(BueroLabeled("E-Mail für Anfragen", BueroBox("bk-f-email", s.Email, "termine@example.org", v => ProgramRun(BookingKey, () =>
        {
            if (v.Trim().Length > 0 && !MailCenter.ValidEmail(v)) throw new FormatException($"„{v}“ ist keine E-Mail-Adresse.");
            Set("E-Mail", x => x.Email = v.Trim());
        }))));
        sp.Children.Add(BueroLabeled("Hinweis (Absage, Datenschutz)", BueroBox("bk-f-hinweis", s.Hinweis, "", v => Set("Hinweis", x => x.Hinweis = v.Trim()), true)));
        var own = new CheckBox { Name = "bk-f-own", Content = "Meinen Kalender berücksichtigen (E-Mails & Termine)", IsChecked = s.EigenerKalender, Foreground = Text, FontSize = Schrift.Hilfe };
        own.IsCheckedChanged += (_, _) => { if ((own.IsChecked == true) != s.EigenerKalender) ProgramRun(BookingKey, () => Set("Kalender", x => x.EigenerKalender = own.IsChecked == true)); };
        var inCal = new CheckBox { Name = "bk-f-incal", Content = "Bestätigte Termine in meinen Kalender eintragen", IsChecked = s.InKalender, Foreground = Text, FontSize = Schrift.Hilfe };
        inCal.IsCheckedChanged += (_, _) => { if ((inCal.IsChecked == true) != s.InKalender) ProgramRun(BookingKey, () => Set("Kalender", x => x.InKalender = inCal.IsChecked == true)); };
        sp.Children.Add(own); sp.Children.Add(inCal);

        // Wochenzeiten
        sp.Children.Add(H("Wochenzeiten", Schrift.Text));
        sp.Children.Add(P("Je Tag Zeitfenster wie „09:00-12:00, 13:00-17:00“; leer = an diesem Tag keine Termine (geschlossen).", Muted));
        for (var i = 0; i < 7; i++)
        {
            var day = i;
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("90,*"), Children = {
                new TextBlock { Text = Terminbuchung.Tage[i], Foreground = Text, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center },
                Pos(BueroBox("bk-f-day-" + i, s.Woche.ElementAtOrDefault(i) ?? "", "leer = geschlossen", v => ProgramRun(BookingKey, () =>
                {
                    var text = Terminbuchung.FensterText(Terminbuchung.Fenster(v)); // wirft mit Satz bei falscher Zeit
                    Set("Wochenzeiten", x => { while (x.Woche.Count < 7) x.Woche.Add(""); x.Woche[day] = text; });
                })), 1) } });
        }

        // Ausnahmen
        sp.Children.Add(H("Ausnahmen", Schrift.Text));
        var ai = 0;
        foreach (var a in s.Ausnahmen.OrderBy(a => a.Datum, StringComparer.Ordinal).ToList())
        {
            var n = ai++; var datum = a.Datum;
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("100,4,*,4,*,4,Auto"), Children = {
                BueroBox($"bk-exc-{n}-date", BizJson.TextOf(a.Datum), "TT.MM.JJJJ", v => ProgramRun(BookingKey, () =>
                {
                    var dt = BizJson.Datum(v) ?? throw new FormatException($"„{v}“ ist kein Datum (TT.MM.JJJJ).");
                    Set("Ausnahme", x => { var e = x.Ausnahmen.First(y => y.Datum == datum); e.Datum = BizJson.Iso(dt); });
                })),
                Pos(BueroBox($"bk-exc-{n}-times", a.Zeiten, "leer = geschlossen", v => ProgramRun(BookingKey, () =>
                {
                    var text = v.Trim().Length == 0 ? "" : Terminbuchung.FensterText(Terminbuchung.Fenster(v));
                    Set("Ausnahme", x => x.Ausnahmen.First(y => y.Datum == datum).Zeiten = text);
                })), 2),
                Pos(BueroBox($"bk-exc-{n}-reason", a.Grund, "Grund", v => Set("Ausnahme", x => x.Ausnahmen.First(y => y.Datum == datum).Grund = v.Trim())), 4),
                Pos(KrBtn($"bk-exc-{n}-del", "Entfernen", () => Set("Ausnahme entfernt", x => x.Ausnahmen.RemoveAll(y => y.Datum == datum)), key: BookingKey), 6) } });
        }
        sp.Children.Add(KrBtn("bk-exc-add-btn", "Ausnahme hinzufügen", () => BookingAddException(d), key: BookingKey));

        // Termintypen
        sp.Children.Add(H("Termintypen", Schrift.Text));
        var ti = 0;
        foreach (var t in s.Typen.ToList())
        {
            var n = ti++; var tid = t.Id;
            void SetT(string label, Action<TerminTyp> a) => Set(label, x => a(Terminbuchung.Typ(x, tid)));
            int Num(string v, int min, int max, string was) => int.TryParse(v.Trim(), out var r) && r >= min && r <= max ? r : throw new FormatException($"{was}: bitte eine Zahl von {min} bis {max}.");
            var active = new CheckBox { Name = $"bk-type-{n}-active", Content = "buchbar", IsChecked = t.Aktiv, Foreground = Text, FontSize = Schrift.Hilfe };
            active.IsCheckedChanged += (_, _) => { if ((active.IsChecked == true) != t.Aktiv) ProgramRun(BookingKey, () => SetT("Termintyp", x => x.Aktiv = active.IsChecked == true)); };
            sp.Children.Add(KrCard(new StackPanel { Spacing = Raster.A4, Children = {
                new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { BueroBox($"bk-type-{n}-name", t.Name, "Name", v => ProgramRun(BookingKey, () => { if (v.Trim().Length == 0) throw new FormatException("Der Termintyp braucht einen Namen."); SetT("Termintyp", x => x.Name = v.Trim()); })), Pos(active, 1) } },
                new Grid { ColumnDefinitions = new ColumnDefinitions("*,4,*,4,*,4,*"), Children = {
                    BueroLabeled("Dauer", BueroBox($"bk-type-{n}-dauer", t.Dauer.ToString(CultureInfo.InvariantCulture), "min", v => ProgramRun(BookingKey, () => SetT("Dauer", x => x.Dauer = Num(v, 5, 600, "Dauer"))))),
                    Pos(BueroLabeled("Puffer vor", BueroBox($"bk-type-{n}-pv", t.PufferVor.ToString(CultureInfo.InvariantCulture), "min", v => ProgramRun(BookingKey, () => SetT("Puffer", x => x.PufferVor = Num(v, 0, 240, "Puffer"))))), 2),
                    Pos(BueroLabeled("Puffer nach", BueroBox($"bk-type-{n}-pn", t.PufferNach.ToString(CultureInfo.InvariantCulture), "min", v => ProgramRun(BookingKey, () => SetT("Puffer", x => x.PufferNach = Num(v, 0, 240, "Puffer"))))), 4),
                    Pos(BueroLabeled("Raster", BueroBox($"bk-type-{n}-raster", t.Raster.ToString(CultureInfo.InvariantCulture), "min", v => ProgramRun(BookingKey, () => SetT("Raster", x => x.Raster = Num(v, 5, 240, "Raster"))))), 6) } },
                new Grid { ColumnDefinitions = new ColumnDefinitions("*,4,*,4,*"), Children = {
                    BueroLabeled("Vorlauf (Std.)", BueroBox($"bk-type-{n}-vorlauf", t.VorlaufStunden.ToString(CultureInfo.InvariantCulture), "12", v => ProgramRun(BookingKey, () => SetT("Vorlauf", x => x.VorlaufStunden = Num(v, 0, 720, "Vorlauf"))))),
                    Pos(BueroLabeled("Tage im Voraus", BueroBox($"bk-type-{n}-tage", t.TageVoraus.ToString(CultureInfo.InvariantCulture), "30", v => ProgramRun(BookingKey, () => SetT("Tage", x => x.TageVoraus = Num(v, 1, 365, "Tage im Voraus"))))), 2),
                    Pos(BueroLabeled("Höchstens je Tag", BueroBox($"bk-type-{n}-max", t.MaxProTag.ToString(CultureInfo.InvariantCulture), "0 = egal", v => ProgramRun(BookingKey, () => SetT("Höchstzahl", x => x.MaxProTag = Num(v, 0, 100, "Höchstzahl"))))), 4) } },
                BueroLabeled("Ort", BueroBox($"bk-type-{n}-ort", t.Ort, "z. B. Telefon oder Anschrift", v => SetT("Ort", x => x.Ort = v.Trim()))),
                BueroLabeled("Beschreibung", BueroBox($"bk-type-{n}-desc", t.Beschreibung, "ein Satz für die Kundschaft", v => SetT("Beschreibung", x => x.Beschreibung = v.Trim()), true)),
                KrBtn($"bk-type-{n}-del", "Termintyp löschen", () =>
                {
                    if (BookingOf(d).Buchungen.Any(b => b.Typ == tid && b.Status != "abgesagt")) throw new InvalidOperationException("Für diesen Termintyp gibt es noch Buchungen – stattdessen „buchbar“ ausschalten.");
                    Set("Termintyp gelöscht", x => x.Typen.RemoveAll(y => y.Id == tid));
                }, key: BookingKey) } }, $"bk-type-{n}-card"));
        }
        sp.Children.Add(KrBtn("bk-type-add-btn", "Termintyp hinzufügen", () => BookingAddType(d), key: BookingKey));
        return sp;
    }
}
