using System.Globalization;
using System.Text;
using Trendo.Core.Business;

namespace Trendo.Core.PromptAction;

/// <summary>T-0820a STUDIO-DUNNING-01: Mahnschreiben als Text aus „Rechnung: …“, „Kunde: …“, „Betrag: …“, „Fällig: …“ (optional „Art: Verbraucher“, „Stichtag: …“) –
/// mit Forderung, Verzugszinsen nach § 288 BGB und neuer Frist. Ohne KI, ohne Netz; gesendet wird nichts.</summary>
public sealed class MahnungTextAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-DUNNING-01";
    public string ActionId => "mahnung.text";
    public string Label => "Mahnschreiben mit Zinsrechnung";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820a_Geld";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["rechnung", "kunde", "betrag", "faellig"];
    public IReadOnlyList<string> OutputKinds => ["txt"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(p, "rechnung")) q.Add(new("rechnung", "rechnung", "Welche Rechnung? Schreib z. B. „Rechnung: RE-2026-014“.", true));
        if (!FieldKit.Has(p, "kunde")) q.Add(new("kunde", "kunde", "An wen geht die Mahnung? Schreib z. B. „Kunde: Beispiel GmbH“.", true));
        if (!FieldKit.Has(p, "betrag")) q.Add(new("betrag", "betrag", "Welcher Betrag ist offen? Schreib z. B. „Betrag: 1.428,00“.", true));
        if (!FieldKit.Has(p, "faellig")) q.Add(new("faellig", "faellig", "Wann war die Rechnung fällig? Schreib z. B. „Fällig: 15.10.2026“.", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        if (FieldKit.Has(p, "betrag") && !(BizJson.TryBetrag(FieldKit.Text(p, "betrag").Replace("€", ""), out var b) && b > 0)) f.Add(new("betrag", "Betrag: bitte eine Zahl größer als 0, z. B. „1.428,00“.", true));
        if (FieldKit.Has(p, "faellig") && BizJson.Datum(FieldKit.Text(p, "faellig")) is null) f.Add(new("faellig", "Fällig: bitte ein Datum wie „15.10.2026“.", true));
        if (FieldKit.Has(p, "stichtag") && BizJson.Datum(FieldKit.Text(p, "stichtag")) is null) f.Add(new("stichtag", "Stichtag: bitte ein Datum wie „20.11.2026“.", true));
        return f;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        try
        {
            var heute = BizJson.Datum(FieldKit.Text(p, "stichtag")) ?? DateOnly.FromDateTime(DateTime.Today);
            var b = new MahnBuch();
            BizJson.TryBetrag(FieldKit.Text(p, "betrag").Replace("€", ""), out var betrag);
            var art = FieldKit.Text(p, "art").ToLowerInvariant();
            var f = Mahnwesen.Anlegen(b, FieldKit.Text(p, "rechnung"), FieldKit.Text(p, "kunde"), betrag, BizJson.Datum(FieldKit.Text(p, "faellig"))!.Value, !(art.StartsWith("verbraucher") || art.StartsWith("privat")));
            var e = Mahnwesen.Mahnen(b, f, heute);
            var fo = Mahnwesen.Forderung(f, b.Einstellungen, heute);
            var stufe = b.Einstellungen.Stufen[e.Stufe].Name;
            var sb = new StringBuilder();
            sb.Append($"{stufe} zur Rechnung {f.Rechnung}\n\nSehr geehrte Damen und Herren,\n\n").Append(Mahnwesen.Brieftext(b, f, e)).Append("\n\nAufstellung:\n");
            sb.Append($"- Offener Rechnungsbetrag: {BizJson.Euro(fo.Haupt)}\n");
            if (fo.Gebuehren > 0) sb.Append($"- Mahngebühren: {BizJson.Euro(fo.Gebuehren)}\n");
            if (fo.Pauschale > 0) sb.Append($"- Pauschale § 288 Abs. 5 BGB: {BizJson.Euro(fo.Pauschale)}\n");
            foreach (var z in fo.Rechnung.Abschnitte) sb.Append($"- Verzugszinsen {BizJson.Text(z.Von)}–{BizJson.Text(z.Bis)} ({z.Tage} Tage, {z.Satz.ToString("0.00", CultureInfo.GetCultureInfo("de-DE"))} %): {BizJson.Euro(z.Zins)}\n");
            sb.Append($"- Gesamt: {BizJson.Euro(fo.Gesamt)}\n\n{fo.Rechnung.Grund}.\nBasiszins: Stand {b.Einstellungen.BasiszinsStand} ({b.Einstellungen.BasiszinsQuelle}).\n");
            var qa = new QaResult(ActionId, true, $"{stufe}, Forderung {BizJson.Euro(fo.Gesamt)}, Frist bis {BizJson.TextOf(e.FristBis)}.", null, f.Rechnung, "Mahnwesen");
            return FieldKit.Save(call, FieldKit.Slot("mahnungen", call.Version, "mahnung.txt"), sb.ToString(), $"{stufe} {f.Rechnung}", qa, ["Entwurf – geprüft wird von dir, gesendet wird nichts. Keine Rechtsberatung."]);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException) { return FieldKit.Fail(ex.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet. Den E-Mail-Entwurf öffnest du im Studio „Mahnungen“ nach deinem Ja.");
}

/// <summary>T-0820a STUDIO-EXPENSE-01: Reisekosten (Verpflegung je Tag und Kilometer) als CSV aus „Beginn: TT.MM.JJJJ HH:MM“, „Ende: …“, optional „Km: …“,
/// „Fahrzeug: Auto|Motorrad“, „Mahlzeiten: ;F;F“ (je Tag F/M/A) und „Zweck: …“. Pauschalen nach § 9 Abs. 4a EStG mit Stand.</summary>
public sealed class ReisekostenAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-EXPENSE-01";
    public string ActionId => "reisekosten.csv";
    public string Label => "Reisekosten mit Pauschalen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820a_Geld";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["beginn", "ende"];
    public IReadOnlyList<string> OutputKinds => ["csv"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(p, "beginn")) q.Add(new("beginn", "beginn", "Wann ging die Reise los? Schreib z. B. „Beginn: 10.11.2026 07:30“.", true));
        if (!FieldKit.Has(p, "ende")) q.Add(new("ende", "ende", "Wann warst du zurück? Schreib z. B. „Ende: 12.11.2026 18:15“.", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        if (FieldKit.Has(p, "beginn") && Spesen.ZeitLesen(FieldKit.Text(p, "beginn")) is null) f.Add(new("beginn", "Beginn: bitte Datum und Uhrzeit wie „10.11.2026 07:30“.", true));
        if (FieldKit.Has(p, "ende") && Spesen.ZeitLesen(FieldKit.Text(p, "ende")) is null) f.Add(new("ende", "Ende: bitte Datum und Uhrzeit wie „12.11.2026 18:15“.", true));
        if (FieldKit.Has(p, "km") && !(BizJson.TryBetrag(FieldKit.Text(p, "km"), out var km) && km >= 0)) f.Add(new("km", "Kilometer: bitte eine Zahl.", true));
        return f;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        try
        {
            var b = new SpesenBuch();
            BizJson.TryBetrag(FieldKit.Text(p, "km"), out var km);
            var r = Spesen.NeueReise(b, Spesen.ZeitLesen(FieldKit.Text(p, "beginn"))!.Value, Spesen.ZeitLesen(FieldKit.Text(p, "ende"))!.Value, FieldKit.Text(p, "zweck"), FieldKit.Text(p, "ziel"), km);
            var fz = FieldKit.Text(p, "fahrzeug").ToLowerInvariant();
            r.Fahrzeug = fz.Length == 0 || fz.StartsWith("auto") || fz.StartsWith("pkw") ? "pkw" : fz.StartsWith("kein") ? "keins" : "motor";
            if (FieldKit.Has(p, "mahlzeiten")) r.Mahlzeiten = [.. FieldKit.Text(p, "mahlzeiten").Split(';').Select(x => new string(x.ToUpperInvariant().Where(c => c is 'F' or 'M' or 'A').Distinct().ToArray()))];
            var s = Spesen.Reise(b, r);
            var de = CultureInfo.GetCultureInfo("de-DE");
            var sb = new StringBuilder("Tag;Stunden;Pauschale;Kürzung;Gestellt;Verpflegung\r\n");
            foreach (var t in s.Tage) sb.Append($"{BizJson.Text(t.Tag)};{t.Stunden.ToString("0.#", de)};{t.Pauschale.ToString("0.00", de)};{t.Kuerzung.ToString("0.00", de)};{t.Gestellt};{t.Betrag.ToString("0.00", de)}\r\n");
            sb.Append($"Verpflegung gesamt;;;;;{s.Verpflegung.ToString("0.00", de)}\r\nFahrt ({BizJson.Num(r.Km)} km);;;;;{s.Fahrt.ToString("0.00", de)}\r\nGesamt;;;;;{(s.Verpflegung + s.Fahrt).ToString("0.00", de)}\r\n");
            var qa = new QaResult(ActionId, true, $"{s.Tage.Count} Tag(e): Verpflegung {BizJson.Euro(s.Verpflegung)}, Fahrt {BizJson.Euro(s.Fahrt)}.", null, r.Zweck, "Spesen");
            return FieldKit.Save(call, FieldKit.Slot("spesen", call.Version, "reisekosten.csv"), sb.ToString(), $"Reisekosten {BizJson.Euro(s.Verpflegung + s.Fahrt)}", qa, [$"Pauschalen Stand {b.Saetze.Stand}: {b.Saetze.Quelle}"]);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException) { return FieldKit.Fail(ex.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet oder gebucht.");
}

/// <summary>T-0820a STUDIO-PRICING-01: Zuschlagskalkulation als CSV aus „Material: …“, „Stunden: …“, optional „Stundenlohn“, „Gewinn“, „Skonto“, „Rabatt“,
/// „Fixkosten“, „Menge“, „Name“. Schema, Deckungsbeitrag und Gewinnschwelle rechnet der Kern.</summary>
public sealed class KalkulationAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-PRICING-01";
    public string ActionId => "kalkulation.csv";
    public string Label => "Preis kalkulieren";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820a_Geld";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["material", "stunden"];
    public IReadOnlyList<string> OutputKinds => ["csv"];

    static readonly string[] Zahlen = ["material", "stunden", "stundenlohn", "gewinn", "wagnis", "skonto", "rabatt", "fixkosten", "menge", "marktpreis", "ust"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(p, "material")) q.Add(new("material", "material", "Wie hoch sind die Materialkosten je Stück? Schreib z. B. „Material: 100“.", true));
        if (!FieldKit.Has(p, "stunden")) q.Add(new("stunden", "stunden", "Wie viele Arbeitsstunden je Stück? Schreib z. B. „Stunden: 2“.", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        foreach (var k in Zahlen)
            if (FieldKit.Has(p, k) && !BizJson.TryBetrag(FieldKit.Text(p, k).Replace("%", "").Replace("€", ""), out _)) f.Add(new(k, $"„{k}“: bitte eine Zahl.", true));
        if (f.Count == 0 && Kalkulation.Problem(Variante(p)) is { } pr) f.Add(new("material", pr, true));
        return f;
    }

    static KalkVariante Variante(IReadOnlyDictionary<string, string> p)
    {
        var v = Kalkulation.Standard(FieldKit.Has(p, "name") ? FieldKit.Text(p, "name") : "Kalkulation");
        decimal Z(string k, decimal def) => FieldKit.Has(p, k) && BizJson.TryBetrag(FieldKit.Text(p, k).Replace("%", "").Replace("€", ""), out var x) ? x : def;
        v.Material = Z("material", 0); v.Stunden = Z("stunden", 0); v.Stundenlohn = Z("stundenlohn", v.Stundenlohn); v.Gewinn = Z("gewinn", v.Gewinn); v.Wagnis = Z("wagnis", v.Wagnis);
        v.Skonto = Z("skonto", v.Skonto); v.Rabatt = Z("rabatt", v.Rabatt); v.Fixkosten = Z("fixkosten", 0); v.Menge = Z("menge", v.Menge); v.Marktpreis = Z("marktpreis", 0); v.Ust = Z("ust", v.Ust);
        return v;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var v = Variante(call.Parameters);
            var b = new KalkBuch { Varianten = [v], Aktiv = v.Id };
            var e = Kalkulation.Vorwaerts(v); var be = Kalkulation.Gewinnschwelle(v);
            var qa = new QaResult(ActionId, true, $"Listenpreis {BizJson.Euro(e.ListeNetto)} netto, {BizJson.Euro(e.Brutto)} brutto, DB {BizJson.Euro(e.Db)} je Stück" + (be.Menge is { } m ? $", Gewinnschwelle {m:0} Stück." : "."), null, v.Name, "Kalkulation");
            return FieldKit.Save(call, FieldKit.Slot("kalkulation", call.Version, "kalkulation.csv"), Kalkulation.Csv(b), $"{v.Name}: {BizJson.Euro(e.ListeNetto)} netto", qa, [Kalkulation.Hinweis]);
        }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet oder veröffentlicht.");
}
