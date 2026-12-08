using System.Text;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825a: Grundgerüst der vier Aufträge außerhalb der Studios. Alle rechnen nur und schreiben eine Textdatei; gebaut und gestartet wird hier nichts.</summary>
public abstract class EntwickelnAdapter(string studio, string action, string label, string beleg, string art, params (string Feld, string Frage)[] felder) : IStudioActionAdapter
{
    public string StudioId => studio;
    public string ActionId => action;
    public string Label => label;
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => beleg;
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => [.. felder.Select(f => f.Feld)];
    public IReadOnlyList<string> OutputKinds => [art];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => [.. felder.Where(f => !FieldKit.Has(parameters, f.Feld)).Select(f => new ClarificationQuestion(f.Feld, f.Feld, f.Frage, true))];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [.. felder.Where(f => FieldKit.Has(parameters, f.Feld)).Select(f => (f.Feld, P: Problem(f.Feld, W(parameters, f.Feld)))).Where(x => x.P is not null).Select(x => new ValidationFinding(x.Feld, x.P!, true))];
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier entsteht nur eine Datei. Gebaut und gestartet wird im Studio.");
    public abstract AdapterOutcome Produce(AdapterCall call);
    protected abstract string? Problem(string feld, string wert);
    protected static string W(IReadOnlyDictionary<string, string> p, string f) => FieldKit.Text(p, f).Trim();
}

/// <summary>STUDIO-CLI-01: eine Formel als Python-Programm in einer Datei, mit Hilfe, Prüfung der Angaben und Exitcodes.</summary>
public sealed class KonsoleAdapter() : EntwickelnAdapter("STUDIO-CLI-01", "cli.rechenprogramm", "Rechen-Programm für Python erzeugen", "T0825a_Konsole.Adapter", "py", ("name", "Wie soll das Programm heißen, zum Beispiel flaeche?"), ("formel", "Welche Formel, zum Beispiel breite * hoehe?"))
{
    static KbBuch Buch(string name, string formel)
    {
        var f = KbFormel.Lesen(formel); var b = Konsolenbuch.Leer(); var n = f.Namen().Distinct().ToList(); if (n.Count == 0) throw new FormatException("Die Formel braucht mindestens einen Wert, zum Beispiel breite * hoehe."); if (n.Contains("ergebnis")) throw new FormatException("„ergebnis“ ist der Name des Ergebnisses. Nimm einen anderen Wert.");
        b.Name = name; b.Hilfe = "Rechnet " + formel; b.Befehle[0].Teile = [.. n.Select(x => new KbTeil { Art = "argument", Name = x, Typ = "zahl", Pflicht = true, Hilfe = "Zahl" })]; b.Befehle[0].Schritte = [new() { Art = "rechne", Ziel = "ergebnis", A = formel }, new() { Art = "drucke", A = "{ergebnis}" }]; return b;
    }
    protected override string? Problem(string feld, string wert)
    {
        if (feld == "name") return Konsolenbuch.NameOk(wert) ? null : "Der Name besteht aus Kleinbuchstaben, Ziffern und Bindestrich.";
        try { return Konsolenbuch.Pruefen(Buch("rechner", wert)).FirstOrDefault(p => p.Fehler)?.Text; } catch (Exception e) when (e is FormatException or ArgumentException or InvalidOperationException) { return e.Message; }
    }
    public override AdapterOutcome Produce(AdapterCall call)
    {
        var name = W(call.Parameters, "name"); var b = Buch(name, W(call.Parameters, "formel")); Konsolenbuch.Bereit(b); var args = b.Befehle[0].Teile.Select((_, i) => (i + 2).ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var p = Konsolenbuch.Sofort(b, args, Path.GetTempPath());
        return FieldKit.Save(call, FieldKit.Slot("konsole", call.Version, name + ".py"), KonsolenCode.EineDatei(b), $"{name}.py", new QaResult(ActionId, true, "Probe in Trendo gerechnet.", null, $"{name} {string.Join(" ", args)} ergibt {(p.Exit == 0 ? p.Ausgabe : p.Fehler).Trim()}", "Konsolenbuch.Sofort"), [$"Starten: python {name}.py --help", "Befehle, Dateien, Testfälle, C# und Rust gibt es im Studio „Kommandozeilen-Programme“."]);
    }
}
