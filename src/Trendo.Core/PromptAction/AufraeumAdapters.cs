using System.Globalization;
using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;

namespace Trendo.Core.PromptAction;

/// <summary>T-0821a STUDIO-DISKCLEAN-01: Prüfliste „Darf das weg?“ als CSV aus „Pfade: C:\…; C:\…“ – je Pfad, ob Trendo ihn aufräumen dürfte
/// (System-, Programm- und Trendo-Ordner gesperrt) und warum. Nur lesen: es wird nichts verschoben oder gelöscht.</summary>
public sealed class SpeicherPruefAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-DISKCLEAN-01";
    public string ActionId => "speicher.pruefliste";
    public string Label => "Prüfliste: darf das weg?";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821a_Aufraeumen";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["pfade"];
    public IReadOnlyList<string> OutputKinds => ["csv"];

    /// <summary>Orte für die Prüfung (Tests setzen eigene ein).</summary>
    public static Func<SpeicherOrte>? OrteOverride { get; set; }

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "pfade") ? [] : [new("pfade", "pfade", "Welche Dateien oder Ordner? Schreib z. B. „Pfade: C:\\Users\\Beispiel\\Downloads\\setup.exe; D:\\Alt“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "pfade") && Teile(FieldKit.Text(p, "pfade")).Count > 200 ? [new("pfade", "Höchstens 200 Pfade auf einmal.", true)] : [];

    static List<string> Teile(string s) => [.. s.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => x.Length > 0)];

    public AdapterOutcome Produce(AdapterCall call)
    {
        var orte = OrteOverride?.Invoke() ?? SpeicherOrte.Windows([FieldKit.DataRoot(call)], () => null);
        var sb = new StringBuilder("Pfad;Ergebnis;Grund\r\n"); int frei = 0, gesperrt = 0;
        foreach (var pfad in Teile(FieldKit.Text(call.Parameters, "pfade")))
        {
            var g = Speicher.Gesperrt(pfad, orte);
            if (g is null) frei++; else gesperrt++;
            sb.Append(string.Join(';', ExportZelle.Csv(pfad), ExportZelle.Csv(g is null ? "darf in den Papierkorb (nach Plan und Ja)" : "gesperrt"), ExportZelle.Csv(g ?? ""))).Append("\r\n");
        }
        var qa = new QaResult(ActionId, true, $"{frei} erlaubt, {gesperrt} gesperrt.", null, "Prüfliste", "Speicher");
        return FieldKit.Save(call, FieldKit.Slot("speicher", call.Version, "pruefliste.csv"), sb.ToString(), $"Prüfliste: {frei} erlaubt, {gesperrt} gesperrt", qa,
            ["Nur geprüft – verschoben wird nur im Studio „Speicher aufräumen“ nach Plan, Vorschau und Ja, und immer in den Papierkorb."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Aufräumen geht nur im Studio „Speicher aufräumen“ nach Plan, Vorschau und deinem Ja.");
}

/// <summary>T-0821a STUDIO-AUTOSTART-01: Einschätzung eines Autostart-Eintrags aus „Befehl: …“ (optional „Ort: HKCU\…\Run“, „Name: …“) – welche Datei startet,
/// welcher Startort, ob Trendo ihn ausschalten darf und der Windows-Weg. Liest nichts vom System und ändert nichts.</summary>
public sealed class AutostartEinschaetzungAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-AUTOSTART-01";
    public string ActionId => "autostart.einschaetzen";
    public string Label => "Autostart-Eintrag einschätzen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821a_Aufraeumen";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["befehl"];
    public IReadOnlyList<string> OutputKinds => ["txt"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "befehl") ? [] : [new("befehl", "befehl", "Welcher Befehl startet? Schreib z. B. „Befehl: \"C:\\Programme\\Beispiel\\start.exe\" /minimiert“.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Text(p, "befehl").Length > 2000 ? [new("befehl", "Der Befehl ist zu lang (höchstens 2000 Zeichen).", true)] : [];

    public static string QuelleAusOrt(string ort) => Autostart.QuelleAusOrt(ort);

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters; var befehl = FieldKit.Text(p, "befehl"); var ort = FieldKit.Text(p, "ort"); var q = QuelleAusOrt(ort);
        var datei = SystemScan.FileFromCommand(befehl, _ => true);
        var sb = new StringBuilder();
        sb.Append($"Eintrag: {(FieldKit.Has(p, "name") ? FieldKit.Text(p, "name") : "(ohne Namen)")}\n");
        sb.Append($"Startet: {datei ?? "nicht bestimmbar (kein Programmpfad im Befehl)"}\n");
        sb.Append($"Startort: {(q.Length > 0 ? Autostart.QuelleText(q) : "nicht angegeben")}\n");
        sb.Append($"Trendo darf ausschalten: {(Autostart.Bereich(q) is not null ? "ja – nach Plan, Vorschau und Ja, mit Sicherung" : "nein")}\n");
        sb.Append(q.Length > 0 ? Autostart.WindowsWeg(q) : "Gib den Ort an (z. B. „Ort: HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run“), dann sagt Trendo, wer ihn ändern darf.").Append('\n');
        sb.Append("Signatur und Herausgeber prüft das Studio „Autostart aufräumen“ auf diesem PC (Authenticode, nur lesen).\n");
        var qa = new QaResult(ActionId, true, datei is null ? "Programmdatei nicht bestimmbar." : $"Startet {Path.GetFileName(datei)}.", null, "Autostart", "Autostart");
        return FieldKit.Save(call, FieldKit.Slot("autostart", call.Version, "einschaetzung.txt"), sb.ToString(), "Einschätzung " + (datei is null ? "" : Path.GetFileName(datei)), qa, ["Es wurde nichts geändert."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Aus- und einschalten geht nur im Studio „Autostart aufräumen“ nach Plan, Vorschau und deinem Ja.");
}

/// <summary>T-0821a STUDIO-EVENTLOG-01: Ein Ereignis in Alltagswörtern aus „Quelle: …“ und „ID: …“ (optional „Ebene“, „Protokoll“) – nach den festen Regeln
/// des Studios (Bluescreen, unerwartet aus, Absturz, Dienst, Datenträger, Update). Ohne KI, ohne Zugriff auf die Protokolle.</summary>
public sealed class EreignisErklaerAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-EVENTLOG-01";
    public string ActionId => "ereignis.erklaeren";
    public string Label => "Ereignis in Alltagswörtern";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821a_Aufraeumen";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["quelle", "id"];
    public IReadOnlyList<string> OutputKinds => ["txt"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(p, "quelle")) q.Add(new("quelle", "quelle", "Welche Quelle steht im Eintrag? Schreib z. B. „Quelle: Microsoft-Windows-Kernel-Power“.", true));
        if (!FieldKit.Has(p, "id")) q.Add(new("id", "id", "Welche Ereignis-ID? Schreib z. B. „ID: 41“.", true));
        return q;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "id") && !int.TryParse(FieldKit.Text(p, "id"), NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ? [new("id", "ID: bitte eine Zahl wie „41“.", true)] : [];

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        var e = new Ereignis { Quelle = FieldKit.Text(p, "quelle"), Id = int.Parse(FieldKit.Text(p, "id"), CultureInfo.InvariantCulture), Protokoll = FieldKit.Has(p, "protokoll") ? FieldKit.Text(p, "protokoll") : "System",
            Ebene = FieldKit.Text(p, "ebene").ToLowerInvariant() switch { "kritisch" => 1, "fehler" => 2, "warnung" => 3, _ => 4 } };
        var g = Ereignisse.Gruppe(e);
        var text = $"{e.Quelle}, Ereignis {e.Id}: {g.Titel}\n\n{g.Erklaerung}\n";
        var qa = new QaResult(ActionId, true, g.Titel, null, e.Quelle, "Ereignisse");
        return FieldKit.Save(call, FieldKit.Slot("ereignisse", call.Version, "erklaerung.txt"), text, g.Titel, qa, ["Erklärung nach festen Regeln – im Studio „Systemprotokolle“ siehst du die Einträge dieses PCs (nur lesen)."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Trendo ändert keine Protokolle.");
}
