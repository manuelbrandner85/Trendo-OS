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

/// <summary>STUDIO-INSTALLER-01: ein Inno-Setup-Skript für den Ordner „programm“ neben der Datei.</summary>
public sealed class SetupAdapter() : EntwickelnAdapter("STUDIO-INSTALLER-01", "setup.inno", "Inno-Setup-Skript erzeugen", "T0825a_Setup.Adapter", "iss", ("name", "Wie heißt dein Programm?"), ("version", "Welche Version, zum Beispiel 1.0.0?"), ("exe", "Wie heißt die EXE, zum Beispiel notizen.exe?"), ("herausgeber", "Wer gibt das Programm heraus?"))
{
    protected override string? Problem(string feld, string wert) => feld switch
    {
        "version" => EwText.Version(wert) ? null : "Die Version braucht drei Zahlen, zum Beispiel 1.0.0.",
        "exe" => System.Text.RegularExpressions.Regex.IsMatch(wert, @"^[\p{L}\p{Nd} _.()+-]{1,80}\.exe\z", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? null : "Schreib nur den Dateinamen, zum Beispiel notizen.exe.",
        _ => wert.Length is 0 or > 60 || wert.Any(char.IsControl) || wert.IndexOfAny(['<', '>', ':', '"', '/', '\\', '|', '?', '*', '{', '}']) >= 0 ? "Höchstens 60 Zeichen, ohne < > : \" / \\ | ? * { }." : null,
    };
    public override AdapterOutcome Produce(AdapterCall call)
    {
        var b = new Entwickeln.Setup.IbBuch { Name = W(call.Parameters, "name"), Version = W(call.Parameters, "version"), Haupt = W(call.Parameters, "exe"), Herausgeber = W(call.Parameters, "herausgeber") }; b.Kennung = Entwickeln.Setup.Setupbuch.KennungAus(b);
        return FieldKit.Save(call, FieldKit.Slot("setup", call.Version, EwText.Kennung(b.Name) + ".iss"), "\ufeff" + Entwickeln.Setup.SetupBau.Inno(b, "x64"), "setup.iss", new QaResult(ActionId, true, "Angaben geprüft, Skript nicht kompiliert.", null, $"{b.Name} {b.Version}, Installation ohne Administrator", "SetupBau.Inno"), ["Leg dein Programm in den Ordner „programm“ neben das Skript und öffne es in Inno Setup.", "Ein fertiges Setup ohne Inno Setup baut das Studio „Installer bauen“."]);
    }
}

/// <summary>STUDIO-ADDON-01: der Quelltext eines Godot-Add-ons, das ausgewählte Knoten am Raster ausrichtet.</summary>
public sealed class AddonAdapter() : EntwickelnAdapter("STUDIO-ADDON-01", "addon.godotraster", "Godot-Skript für ein Raster-Add-on erzeugen", "T0825a_Addon.Adapter", "gd", ("name", "Wie soll das Add-on heißen?"), ("raster", "Welche Rasterweite, zum Beispiel 16?"))
{
    static Entwickeln.Addon.AdBuch Buch(string name, string raster) { var b = Entwickeln.Addon.Addonbuch.Vorlage("godot"); b.Befehle.RemoveRange(1, b.Befehle.Count - 1); b.Name = name; b.Kennung = Entwickeln.Addon.Addonbuch.KennungAus(b); b.Einstellungen[0].Wert = raster; return b; }
    protected override string? Problem(string feld, string wert) { var b = Buch(feld == "name" ? wert : "Raster", feld == "raster" ? wert : "16"); return Entwickeln.Addon.Addonbuch.Struktur(b) ?? Entwickeln.Addon.Addonbuch.Pruefen(b).FirstOrDefault(x => x.Fehler)?.Text; }
    public override AdapterOutcome Produce(AdapterCall call)
    {
        var b = Buch(W(call.Parameters, "name"), W(call.Parameters, "raster")); return FieldKit.Save(call, FieldKit.Slot("addon", call.Version, b.Kennung + ".gd"), Entwickeln.Addon.AddonCode.Dateien(b)["plugin.gd"], "plugin.gd", new QaResult(ActionId, true, "Angaben nach den Regeln von Godot geprüft, nicht gestartet.", null, $"{b.Name}, Raster {b.Einstellungen[0].Wert}", "Addonbuch.Pruefen"), ["Das Skript gehört als plugin.gd in addons/" + b.Kennung + " und braucht eine plugin.cfg daneben.", "Das fertige Paket und eine echte Probe gibt es im Studio „Plugins & Add-ons bauen“."]);
    }
}

public sealed class DesktopappAdapter() : EntwickelnAdapter("STUDIO-DESKTOPAPP-01", "desktopapp.formular", "C#-Fenster für ein kleines Formular erzeugen", "T0825a_Desktop.Adapter", "cs", ("name", "Wie soll das Programm heißen?"), ("felder", "Welche Felder, zum Beispiel Vorname, Nachname?"))
{
    static Entwickeln.Desktop.PaBuch Buch(string name, string felder)
    {
        var b = Entwickeln.Desktop.DesktopVorlagen.Vorlage(""); b.Name = b.Fenster[0].Titel = name; b.Kennung = Entwickeln.EwText.Kennung(name); foreach (var f in felder.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Take(12)) { Entwickeln.Desktop.Desktopbuch.Dazu(b, "text", f); Entwickeln.Desktop.Desktopbuch.Dazu(b, "feld", f).Merken = true; } return b;
    }
    protected override string? Problem(string feld, string wert) { var b = Buch(feld == "name" ? wert : "Formular", feld == "felder" ? wert : "Name"); return Entwickeln.Desktop.Desktopbuch.Struktur(b) ?? Entwickeln.Desktop.Desktopbuch.Pruefen(b).FirstOrDefault(x => x.Fehler)?.Text; }
    public override AdapterOutcome Produce(AdapterCall call)
    {
        var b = Buch(W(call.Parameters, "name"), W(call.Parameters, "felder")); var n = b.Fenster[0].Elemente.Count / 2; return FieldKit.Save(call, FieldKit.Slot("desktop", call.Version, b.Kennung + ".cs"), Entwickeln.Desktop.DesktopCode.Dateien(b)["Fenster_haupt.cs"], b.Kennung + ".cs", new QaResult(ActionId, true, "Fenster, Beschriftung und Kontrast geprüft, nicht gebaut.", null, $"{b.Name}, {(n == 1 ? "1 Feld" : n + " Felder")}", "Desktopbuch.Pruefen"), ["Der Code gehört in ein Projekt aus „Desktop-Programme“.", "Knöpfe, Regeln, das ganze Projekt und die fertige EXE gibt es im Studio „Desktop-Programme“."]);
    }
}
