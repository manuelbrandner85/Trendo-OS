using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Sys;

namespace Trendo.Core.Business.Termine;

// ===================== T-0820c STUDIO-BOOKING-01 „Terminbuchung“ (Etappe 0.9.138 Business & Geld) =====================
// Clean-Room nach der Arbeitsweise von Calendly, Microsoft Bookings, SimplyBook.me und Acuity (nur öffentlich beschrieben; Cal.com steht unter AGPL und wurde
// nur angesehen, nichts übernommen): Termintypen mit Dauer, Puffer und Raster, Wochen-Verfügbarkeit, Ausnahmen, freie Zeiten gegen den eigenen Kalender,
// Buchungen verwalten, Buchungsseite als eigenständiges HTML (Anfrage als ICS-Datei oder E-Mail-Entwurf), Export und Import ICS.
// Trendo veröffentlicht die Seite nicht: Kunden erreichen sie erst, wenn die Person sie selbst hochlädt. Der Testserver lauscht nur auf 127.0.0.1.

public sealed class TerminTyp
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Dauer { get; set; } = 30;
    public int PufferVor { get; set; }
    public int PufferNach { get; set; } = 10;
    /// <summary>Startzeiten im Abstand von so vielen Minuten (15, 20, 30, 60).</summary>
    public int Raster { get; set; } = 30;
    /// <summary>Frühestens so viele Stunden ab jetzt buchbar.</summary>
    public int VorlaufStunden { get; set; } = 12;
    /// <summary>Höchstens so viele Tage im Voraus buchbar.</summary>
    public int TageVoraus { get; set; } = 30;
    /// <summary>Höchstens so viele Termine dieses Typs am Tag (0 = ohne Grenze).</summary>
    public int MaxProTag { get; set; }
    public string Ort { get; set; } = "";
    public string Beschreibung { get; set; } = "";
    public bool Aktiv { get; set; } = true;
}

public sealed class Ausnahme
{
    public string Datum { get; set; } = "";
    /// <summary>Leer = ganzer Tag geschlossen, sonst eigene Zeiten „10:00-14:00“.</summary>
    public string Zeiten { get; set; } = "";
    public string Grund { get; set; } = "";
}

public sealed class Buchung
{
    public string Id { get; set; } = "";
    public string Typ { get; set; } = "";
    /// <summary>Beginn Ortszeit „yyyy-MM-ddTHH:mm“.</summary>
    public string Start { get; set; } = "";
    public int Dauer { get; set; } = 30;
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Notiz { get; set; } = "";
    /// <summary>angefragt, bestaetigt, abgesagt.</summary>
    public string Status { get; set; } = "angefragt";
    /// <summary>eigen, ics (Anfrage der Buchungsseite), ki.</summary>
    public string Herkunft { get; set; } = "eigen";
    public string KalenderUid { get; set; } = "";
}

public sealed class Belegt
{
    public string Start { get; set; } = "";
    public string Ende { get; set; } = "";
    public string Titel { get; set; } = "";
}

public sealed class BuchungsDaten
{
    /// <summary>Name, der auf der Buchungsseite steht (z. B. „Praxis Muster“).</summary>
    public string Anbieter { get; set; } = "";
    /// <summary>Adresse für Anfragen per E-Mail-Entwurf (mailto) auf der Seite.</summary>
    public string Email { get; set; } = "";
    public List<TerminTyp> Typen { get; set; } = [];
    /// <summary>Sieben Einträge Montag bis Sonntag, je „09:00-12:00, 13:00-17:00“ oder leer (geschlossen).</summary>
    public List<string> Woche { get; set; } = ["09:00-12:00, 13:00-17:00", "09:00-12:00, 13:00-17:00", "09:00-12:00, 13:00-17:00", "09:00-12:00, 13:00-17:00", "09:00-13:00", "", ""];
    public List<Ausnahme> Ausnahmen { get; set; } = [];
    public List<Buchung> Buchungen { get; set; } = [];
    /// <summary>Belegte Zeiten aus eingelesenen ICS-Dateien (z. B. aus einem anderen Kalender).</summary>
    public List<Belegt> Fremd { get; set; } = [];
    /// <summary>Den eigenen Trendo-Kalender als belegt mitrechnen.</summary>
    public bool EigenerKalender { get; set; } = true;
    /// <summary>Bestätigte Buchungen in den eigenen Kalender eintragen.</summary>
    public bool InKalender { get; set; } = true;
    public string Auswahl { get; set; } = "";
    /// <summary>Angezeigte Woche (ein Tag darin, ISO).</summary>
    public string WocheAb { get; set; } = "";
    /// <summary>Hinweis auf der Seite (Datenschutz, Absage).</summary>
    public string Hinweis { get; set; } = "Absagen bitte bis 24 Stunden vorher. Deine Angaben nutze ich nur für diesen Termin.";
}

public sealed record Slot(DateTime Start, DateTime Ende);

public static class Terminbuchung
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static readonly string[] Tage = ["Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag"];

    public static JsonObject Neu(DateOnly heute) => BizJson.To(new BuchungsDaten
    {
        WocheAb = BizJson.Iso(heute),
        Typen = [new TerminTyp { Id = "t1", Name = "Beratung (30 Minuten)", Dauer = 30, PufferNach = 10, Raster = 30, Beschreibung = "Kurzes Kennenlernen am Telefon." }],
    });

    public static JsonObject Beispiel(DateOnly heute) => BizJson.To(new BuchungsDaten
    {
        Anbieter = "Praxis Muster", Email = "termine@example.org", WocheAb = BizJson.Iso(heute),
        Typen =
        [
            new() { Id = "t1", Name = "Erstgespräch", Dauer = 30, PufferNach = 10, Raster = 30, Ort = "Telefon", Beschreibung = "Wir lernen uns kennen und klären dein Anliegen." },
            new() { Id = "t2", Name = "Behandlung", Dauer = 60, PufferVor = 10, PufferNach = 15, Raster = 30, Ort = "Musterstraße 1, Musterstadt", MaxProTag = 4 },
        ],
    });

    public static BuchungsDaten Lesen(JsonObject d) => BizJson.From<BuchungsDaten>(d);
    public static void Schreiben(JsonObject data, BuchungsDaten s)
    {
        var n = BizJson.To(s); data.Clear();
        foreach (var (k, v) in n.ToList()) { n.Remove(k); data[k] = v; }
    }

    public static string Iso(DateTime t) => t.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
    public static DateTime? Zeit(string s) => DateTime.TryParseExact(s, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    /// <summary>Zeitfenster lesen: „09:00-12:00, 13:00–17:00“ (auch „9-12“). Fehler = FormatException mit Satz.</summary>
    public static IReadOnlyList<(TimeOnly Von, TimeOnly Bis)> Fenster(string text)
    {
        var res = new List<(TimeOnly, TimeOnly)>();
        foreach (var part in Regex.Split(text ?? "", @"[,;]+").Select(p => p.Trim()).Where(p => p.Length > 0))
        {
            var m = Regex.Match(part, @"^(\d{1,2})(?::(\d{2}))?\s*(?:-|–|bis)\s*(\d{1,2})(?::(\d{2}))?$");
            if (!m.Success) throw new FormatException($"„{part}“ ist kein Zeitfenster. Bitte so: 09:00-12:00.");
            int h1 = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m1 = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
            int h2 = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture), m2 = m.Groups[4].Success ? int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : 0;
            if (h1 > 23 || h2 > 24 || m1 > 59 || m2 > 59 || h2 == 24 && m2 > 0) throw new FormatException($"„{part}“ enthält eine ungültige Uhrzeit.");
            var von = new TimeOnly(h1, m1); var bis = h2 == 24 ? new TimeOnly(23, 59) : new TimeOnly(h2, m2);
            if (bis <= von) throw new FormatException($"In „{part}“ liegt das Ende vor dem Beginn.");
            res.Add((von, bis));
        }
        var sorted = res.OrderBy(r => r.Item1).ToList();
        for (var i = 1; i < sorted.Count; i++) if (sorted[i].Item1 < sorted[i - 1].Item2) throw new FormatException("Die Zeitfenster überschneiden sich.");
        return sorted;
    }

    public static string FensterText(IEnumerable<(TimeOnly Von, TimeOnly Bis)> f) => string.Join(", ", f.Select(x => $"{x.Von:HH\\:mm}-{x.Bis:HH\\:mm}"));

    /// <summary>Öffnungszeiten eines Tages: Ausnahme vor Wochenplan.</summary>
    public static IReadOnlyList<(TimeOnly Von, TimeOnly Bis)> TagFenster(BuchungsDaten s, DateOnly tag)
    {
        if (s.Ausnahmen.FirstOrDefault(a => a.Datum == BizJson.Iso(tag)) is { } a) return a.Zeiten.Trim().Length == 0 ? [] : Fenster(a.Zeiten);
        var i = ((int)tag.DayOfWeek + 6) % 7;
        return i < s.Woche.Count ? Fenster(s.Woche[i]) : [];
    }

    public static TerminTyp Typ(BuchungsDaten s, string id) => s.Typen.FirstOrDefault(t => t.Id == id) ?? throw new InvalidOperationException("Diesen Termintyp gibt es nicht mehr.");

    /// <summary>Belegte Zeiten aus Buchungen (nicht abgesagt, mit den Puffern ihres Typs) und fremden Einträgen.</summary>
    public static List<(DateTime Von, DateTime Bis, string Was)> Belegungen(BuchungsDaten s, IEnumerable<(DateTime Von, DateTime Bis, string Was)>? kalender = null, string? ohneBuchung = null)
    {
        var l = new List<(DateTime, DateTime, string)>();
        foreach (var b in s.Buchungen.Where(b => b.Status != "abgesagt" && b.Id != ohneBuchung))
        {
            if (Zeit(b.Start) is not { } t) continue;
            var typ = s.Typen.FirstOrDefault(x => x.Id == b.Typ);
            l.Add((t.AddMinutes(-(typ?.PufferVor ?? 0)), t.AddMinutes(b.Dauer + (typ?.PufferNach ?? 0)), "Buchung " + b.Name));
        }
        foreach (var f in s.Fremd) if (Zeit(f.Start) is { } a && Zeit(f.Ende) is { } e) l.Add((a, e, f.Titel));
        if (kalender is not null) l.AddRange(kalender);
        return l;
    }

    /// <summary>Freie Startzeiten eines Termintyps von <paramref name="von"/> bis <paramref name="bis"/> (je einschließlich).
    /// Ein Termin passt, wenn er ganz in einem Zeitfenster liegt und der Termin samt Puffer vorher/nachher keine Belegung schneidet;
    /// dazu Vorlauf, Tage im Voraus und Tagesgrenze des Typs.</summary>
    public static List<Slot> FreieZeiten(BuchungsDaten s, string typId, DateOnly von, DateOnly bis, DateTime jetzt, IEnumerable<(DateTime Von, DateTime Bis, string Was)>? kalender = null, string? ohneBuchung = null, bool ohneVorlauf = false)
    {
        var t = Typ(s, typId); var res = new List<Slot>();
        if (!t.Aktiv || t.Dauer <= 0) return res;
        var busy = Belegungen(s, kalender, ohneBuchung);
        var frueh = ohneVorlauf ? DateTime.MinValue : jetzt.AddHours(Math.Max(0, t.VorlaufStunden));
        var spaet = ohneVorlauf ? DateOnly.MaxValue : DateOnly.FromDateTime(jetzt).AddDays(Math.Max(0, t.TageVoraus));
        var raster = Math.Clamp(t.Raster, 5, 240);
        for (var tag = von; tag <= bis && tag <= spaet; tag = tag.AddDays(1))
        {
            if (t.MaxProTag > 0 && s.Buchungen.Count(b => b.Typ == t.Id && b.Status != "abgesagt" && b.Id != ohneBuchung && Zeit(b.Start) is { } bt && DateOnly.FromDateTime(bt) == tag) >= t.MaxProTag) continue;
            foreach (var (fv, fb) in TagFenster(s, tag))
            {
                var start = tag.ToDateTime(fv); var ende = tag.ToDateTime(fb);
                for (var a = start; a.AddMinutes(t.Dauer) <= ende; a = a.AddMinutes(raster))
                {
                    if (a < frueh) continue;
                    var e = a.AddMinutes(t.Dauer);
                    if (!GibtEs(a, e)) continue; // T-0820k (W6): Tag der Zeitumstellung
                    DateTime bv = a.AddMinutes(-t.PufferVor), bn = e.AddMinutes(t.PufferNach);
                    if (busy.Any(x => x.Von < bn && x.Bis > bv)) continue;
                    res.Add(new Slot(a, e));
                }
            }
        }
        return res;
    }

    /// <summary>T-0820k (W6): Gibt es diese Zeitspanne in deutscher Zeit genau so? Nein, wenn Beginn oder Ende in der Sommerzeit-Lücke liegen (im März gibt es
    /// 02:00 bis 02:59 nicht), wenn eine der Uhrzeiten im Oktober doppelt vorkommt (02:00 bis 02:59 zweimal – die Kundin wüsste nicht, welche gemeint ist)
    /// oder wenn eine Umstellung mitten im Termin liegt (er wäre eine Stunde länger oder kürzer als angezeigt).</summary>
    public static bool GibtEs(DateTime a, DateTime e)
    {
        var z = Ics.Berlin;
        DateTime W(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Unspecified);
        if (z.IsInvalidTime(W(a)) || z.IsInvalidTime(W(e)) || z.IsAmbiguousTime(W(a)) || z.IsAmbiguousTime(W(e))) return false;
        return TimeZoneInfo.ConvertTimeToUtc(W(e), z) - TimeZoneInfo.ConvertTimeToUtc(W(a), z) == e - a;
    }

    /// <summary>Buchung anlegen – nur in eine freie Zeit (sonst Satz, warum nicht).</summary>
    public static Buchung Buchen(BuchungsDaten s, string typId, DateTime start, string name, string email, string telefon, string notiz, DateTime jetzt,
        IEnumerable<(DateTime Von, DateTime Bis, string Was)>? kalender = null, string status = "angefragt", string herkunft = "eigen", bool vorlaufPruefen = true)
    {
        var t = Typ(s, typId);
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Wer kommt? Bitte einen Namen eintragen.");
        if (email.Trim().Length > 0 && !MailCenter.ValidEmail(email)) throw new InvalidOperationException($"„{email}“ ist keine E-Mail-Adresse.");
        var tag = DateOnly.FromDateTime(start);
        var frei = FreieZeiten(s, typId, tag, tag, jetzt, kalender, ohneVorlauf: !vorlaufPruefen);
        if (!frei.Any(x => x.Start == start))
        {
            var naechste = FreieZeiten(s, typId, tag, tag.AddDays(14), jetzt, kalender).FirstOrDefault();
            throw new InvalidOperationException($"{start:dd.MM.yyyy HH:mm} ist für „{t.Name}“ nicht frei." + (naechste is null ? "" : $" Nächste freie Zeit: {naechste.Start:dd.MM.yyyy HH:mm}."));
        }
        var b = new Buchung { Id = BizJson.NewId("bu"), Typ = typId, Start = Iso(start), Dauer = t.Dauer, Name = name.Trim(), Email = email.Trim(), Telefon = telefon.Trim(), Notiz = notiz.Trim(), Status = status, Herkunft = herkunft };
        s.Buchungen.Add(b); s.Auswahl = b.Id;
        return b;
    }

    public static Buchung HoleBuchung(BuchungsDaten s, string id) => s.Buchungen.FirstOrDefault(b => b.Id == id) ?? throw new InvalidOperationException("Diese Buchung gibt es nicht mehr.");

    /// <summary>Bestätigen: die Zeit muss weiterhin frei sein (eigener Kalender hat sich vielleicht geändert).</summary>
    public static void Bestaetigen(BuchungsDaten s, string id, DateTime jetzt, IEnumerable<(DateTime Von, DateTime Bis, string Was)>? kalender = null)
    {
        var b = HoleBuchung(s, id);
        if (b.Status == "bestaetigt") return;
        if (Zeit(b.Start) is not { } t) throw new InvalidOperationException("Die Buchung hat keinen gültigen Beginn.");
        var frei = FreieZeiten(s, b.Typ, DateOnly.FromDateTime(t), DateOnly.FromDateTime(t), jetzt, kalender, ohneBuchung: b.Id, ohneVorlauf: true);
        if (!frei.Any(x => x.Start == t)) throw new InvalidOperationException($"{t:dd.MM.yyyy HH:mm} ist inzwischen belegt – bitte einen anderen Termin vorschlagen.");
        b.Status = "bestaetigt";
    }

    public static void Absagen(BuchungsDaten s, string id) => HoleBuchung(s, id).Status = "abgesagt";

    public static TerminTyp TypAnlegen(BuchungsDaten s, string name, int dauer, int pufferVor, int pufferNach, string ort, string beschreibung, int raster = 0)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new InvalidOperationException("Der Termintyp braucht einen Namen.");
        if (dauer is < 5 or > 600) throw new InvalidOperationException("Die Dauer muss zwischen 5 und 600 Minuten liegen.");
        if (pufferVor is < 0 or > 240 || pufferNach is < 0 or > 240) throw new InvalidOperationException("Puffer bitte zwischen 0 und 240 Minuten.");
        if (s.Typen.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException($"Einen Termintyp „{name}“ gibt es schon.");
        var typ = new TerminTyp { Id = BizJson.NewId("t"), Name = name, Dauer = dauer, PufferVor = pufferVor, PufferNach = pufferNach, Ort = (ort ?? "").Trim(), Beschreibung = (beschreibung ?? "").Trim(), Raster = raster > 0 ? raster : dauer <= 30 ? 15 : 30 };
        s.Typen.Add(typ); s.Auswahl = typ.Id;
        return typ;
    }

    public static string Zeitraum(DateTime a, int dauer) => $"{a.ToString("ddd dd.MM.yyyy", De)} {a:HH:mm}–{a.AddMinutes(dauer):HH:mm}";

    // ---------- ICS ----------

    /// <summary>Kalendereintrag einer Buchung (für den eigenen Kalender und den ICS-Export).</summary>
    public static CalEvent Eintrag(BuchungsDaten s, Buchung b)
    {
        var t = Zeit(b.Start) ?? throw new InvalidOperationException("Die Buchung hat keinen gültigen Beginn.");
        var typ = s.Typen.FirstOrDefault(x => x.Id == b.Typ);
        var notes = $"Name: {b.Name}\nE-Mail: {b.Email}\nTelefon: {b.Telefon}\nStatus: {StatusName(b.Status)}\nTyp: {b.Typ}" + (b.Notiz.Length > 0 ? "\nNotiz: " + b.Notiz : "");
        return new CalEvent(b.KalenderUid.Length > 0 ? b.KalenderUid : "trendo-buchung-" + b.Id, t, t.AddMinutes(b.Dauer), $"{typ?.Name ?? "Termin"}: {b.Name}", typ?.Ort ?? "", notes, false, 30);
    }

    public static string StatusName(string s) => s switch { "angefragt" => "angefragt", "bestaetigt" => "bestätigt", "abgesagt" => "abgesagt", _ => s };

    /// <summary>Alle Buchungen (nicht abgesagt) als ICS.</summary>
    public static string IcsExport(BuchungsDaten s) => Ics.Export(s.Buchungen.Where(b => b.Status != "abgesagt").Select(b => Eintrag(s, b)), null, Ics.Berlin); // T-0820k (W6): deutsche Zeit mit TZID

    /// <summary>ICS einlesen: Anfragen der Buchungsseite („Terminanfrage:“) werden Buchungen (angefragt), andere Termine belegte Zeiten.
    /// Doppelte (gleiche Zeit und Name bzw. gleicher Eintrag) werden übersprungen.</summary>
    public static (int Anfragen, int Belegt, List<string> Hinweise) IcsImport(BuchungsDaten s, string ics)
    {
        if (!ics.Contains("BEGIN:VCALENDAR", StringComparison.Ordinal)) throw new InvalidDataException("Das ist keine Kalenderdatei (ICS).");
        int a = 0, f = 0; var hint = new List<string>();
        foreach (var e in Ics.Import(ics, Ics.Berlin)) // T-0820k (W6): TZID und „Z“ werden in deutsche Zeit umgerechnet
        {
            if (e.Title.StartsWith("Terminanfrage", StringComparison.OrdinalIgnoreCase))
            {
                string V(string k) => Regex.Match(e.Notes, "^" + Regex.Escape(k) + @":\s*(.*)$", RegexOptions.Multiline) is { Success: true } m ? m.Groups[1].Value.Trim() : "";
                var typ = s.Typen.FirstOrDefault(t => t.Id == V("Typ")) ?? s.Typen.FirstOrDefault(t => e.Title.Contains(t.Name, StringComparison.OrdinalIgnoreCase));
                var name = V("Name");
                if (typ is null) { hint.Add($"Anfrage {e.Start:dd.MM. HH:mm}: Termintyp unbekannt – übersprungen."); continue; }
                if (name.Length == 0) { hint.Add($"Anfrage {e.Start:dd.MM. HH:mm}: ohne Namen – übersprungen."); continue; }
                if (s.Buchungen.Any(b => b.Start == Iso(e.Start) && b.Name == name && b.Status != "abgesagt")) { hint.Add($"Anfrage von {name} am {e.Start:dd.MM. HH:mm} ist schon da."); continue; }
                var free = FreieZeiten(s, typ.Id, DateOnly.FromDateTime(e.Start), DateOnly.FromDateTime(e.Start), e.Start, ohneVorlauf: true).Any(x => x.Start == e.Start);
                s.Buchungen.Add(new Buchung { Id = BizJson.NewId("bu"), Typ = typ.Id, Start = Iso(e.Start), Dauer = (int)(e.End - e.Start).TotalMinutes is > 0 and var d ? d : typ.Dauer, Name = name, Email = V("E-Mail"), Telefon = V("Telefon"), Notiz = V("Notiz"), Status = "angefragt", Herkunft = "ics" });
                if (!free) hint.Add($"Anfrage von {name} am {e.Start:dd.MM. HH:mm}: Zeit ist inzwischen belegt – vor dem Bestätigen klären.");
                a++;
            }
            else
            {
                if (e.AllDay) { s.Fremd.Add(new Belegt { Start = Iso(e.Start), Ende = Iso(e.End), Titel = e.Title }); f++; continue; }
                if (s.Fremd.Any(x => x.Start == Iso(e.Start) && x.Ende == Iso(e.End) && x.Titel == e.Title)) continue;
                if (e.Uid.StartsWith("trendo-buchung-", StringComparison.Ordinal) && s.Buchungen.Any(b => "trendo-buchung-" + b.Id == e.Uid)) continue; // eigener Export
                s.Fremd.Add(new Belegt { Start = Iso(e.Start), Ende = Iso(e.End), Titel = e.Title }); f++;
            }
        }
        return (a, f, hint);
    }
}
