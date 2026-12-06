using System.Text;
using Trendo.Core.Sys.Geraete;

namespace Trendo.Core.PromptAction;

/// <summary>T-0821b STUDIO-BLUETOOTH-01: Fehlersuche-Anleitung (Markdown) für ein Gerät aus „Gerät: …“ (optional „Problem: …“) – dieselben Schritte wie der
/// Assistent im Studio, ohne Systemzugriff. Koppeln oder Entkoppeln gibt es hier nicht; das geht nur im Studio nach Vorschau und „Ja“.</summary>
public sealed class BluetoothHilfeAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-BLUETOOTH-01";
    public string ActionId => "bluetooth.hilfe";
    public string Label => "Fehlersuche-Anleitung für ein Gerät";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821b_Geraete";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["geraet"];
    public IReadOnlyList<string> OutputKinds => ["md"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "geraet") ? [] : [new("geraet", "geraet", "Welches Gerät macht Probleme? Schreib z. B. „Gerät: Kopfhörer“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Text(p, "geraet").Length > 120 ? [new("geraet", "Gerät: bitte kurz (höchstens 120 Zeichen).", true)] : [];

    public AdapterOutcome Produce(AdapterCall call)
    {
        var name = GeraeteRechte.Einzeilig(FieldKit.Text(call.Parameters, "geraet"), 120);
        var problem = GeraeteRechte.Einzeilig(FieldKit.Text(call.Parameters, "problem"), 200).ToLowerInvariant();
        var g = new BtGeraet { Id = "anleitung-geraet", Name = name, Art = BluetoothStudio.ArtVon(name, null, null), Gekoppelt = !problem.Contains("koppel"), Verbunden = false };
        var schritte = BluetoothStudio.Fehlersuche(new BtBuch(), g);
        var sb = new StringBuilder($"# Bluetooth-Fehlersuche: {name}\n\nArt: {g.Art}\n\n");
        var i = 0;
        foreach (var s in schritte) sb.Append($"{++i}. **{s.Frage}** – {(s.Automatisch ? "Trendo prüft das im Studio „Bluetooth“ selbst (Geräte lesen)." : s.Hinweis)}\n");
        sb.Append("\nKoppeln und Entkoppeln: im Studio „Bluetooth“ – erst Vorschau, dann „Ja, ausführen“. Bluetooth ein- und ausschalten in den Windows-Einstellungen.\n");
        var qa = new QaResult(ActionId, schritte.Count >= 5, $"{schritte.Count} Schritte für „{name}“ ({g.Art}).", null, name, "BluetoothStudio");
        return FieldKit.Save(call, FieldKit.Slot("bluetooth", call.Version, "fehlersuche.md"), sb.ToString(), $"Fehlersuche {name}", qa, ["Anleitung ohne Systemzugriff – den echten Zustand liest das Studio."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Koppeln und Entkoppeln gehen nur im Studio „Bluetooth“ nach Vorschau und deinem Ja.");
}

/// <summary>T-0821b STUDIO-PRINTSCAN-01: Druckerhilfe (Markdown) aus „Problem: …“ (optional „Drucker: …“) – Ursache aus der festen Liste und Schritte vom Einfachen
/// zum Aufwendigen. Gedruckt, gescannt oder umgestellt wird nichts.</summary>
public sealed class DruckerHilfeAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-PRINTSCAN-01";
    public string ActionId => "drucker.hilfe";
    public string Label => "Druckerhilfe nach Problem";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821b_Geraete";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["problem"];
    public IReadOnlyList<string> OutputKinds => ["md"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "problem") ? [] : [new("problem", "problem", "Was passiert? Schreib z. B. „Problem: Drucker ist offline“ oder „Problem: Warteschlange hängt“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Text(p, "problem").Length > 300 ? [new("problem", "Problem: bitte kurz (höchstens 300 Zeichen).", true)] : [];

    public AdapterOutcome Produce(AdapterCall call)
    {
        var problem = GeraeteRechte.Einzeilig(FieldKit.Text(call.Parameters, "problem"), 300);
        var drucker = GeraeteRechte.Einzeilig(FieldKit.Text(call.Parameters, "drucker"), 120);
        var (ursache, schritte) = DruckScan.Anleitung(problem);
        var sb = new StringBuilder($"# Druckerhilfe{(drucker.Length > 0 ? ": " + drucker : "")}\n\nProblem: {problem}\n\nWahrscheinliche Ursache: **{ursache}**\n\n");
        for (var i = 0; i < schritte.Count; i++) sb.Append($"{i + 1}. {schritte[i]}\n");
        sb.Append("\nDruck, Testseite, Abbrechen und Scannen nur im Studio „Drucker & Scanner“ nach Vorschau und „Ja“.\n");
        var qa = new QaResult(ActionId, DruckScan.Ursachen.Contains(ursache), $"Ursache „{ursache}“, {schritte.Count} Schritte.", null, problem, "DruckScan");
        return FieldKit.Save(call, FieldKit.Slot("drucker", call.Version, "druckerhilfe.md"), sb.ToString(), $"Druckerhilfe: {ursache}", qa, ["Anleitung ohne Systemzugriff – den echten Zustand liest das Studio."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Gedruckt und gescannt wird nur im Studio „Drucker & Scanner“ nach Vorschau und deinem Ja.");
}

/// <summary>T-0821b STUDIO-REMOTE-01: Remotedesktop-Verbindungsdatei (.rdp) aus „Host: …“ (optional „Benutzer: …“, „Port: …“, „Name: …“) – geprüft, ohne Passwort,
/// Laufwerke nicht freigegeben. Verbunden wird nicht; das geht nur im Studio nach Vorschau und „Ja“.</summary>
public sealed class RdpDateiAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-REMOTE-01";
    public string ActionId => "verbindung.rdp";
    public string Label => "Remotedesktop-Datei (.rdp)";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821b_Geraete";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["host"];
    public IReadOnlyList<string> OutputKinds => ["rdp"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "host") ? [] : [new("host", "host", "Zu welchem Rechner? Schreib z. B. „Host: buero-pc“ oder „Host: 192.168.178.20“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        if (FieldKit.Has(p, "host") && !Fernzugriff.GueltigerHost(FieldKit.Text(p, "host"))) f.Add(new("host", "Host: Rechnername oder IP-Adresse, ohne Leerzeichen.", true));
        if (FieldKit.Has(p, "benutzer") && !Fernzugriff.GueltigerBenutzer(FieldKit.Text(p, "benutzer"))) f.Add(new("benutzer", "Benutzer enthält ungültige Zeichen.", true));
        if (FieldKit.Has(p, "port") && !(int.TryParse(FieldKit.Text(p, "port"), out var n) && n is > 0 and <= 65535)) f.Add(new("port", "Port: 1 bis 65535.", true));
        return f;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        try
        {
            var host = FieldKit.Text(p, "host");
            var prof = new FzProfil { Id = "fzadapter", Art = "rdp", Host = host, Benutzer = FieldKit.Text(p, "benutzer"), Name = FieldKit.Has(p, "name") ? GeraeteRechte.Einzeilig(FieldKit.Text(p, "name"), 80) : host,
                Port = int.TryParse(FieldKit.Text(p, "port"), out var n) ? n : 3389, Vollbild = true, Zwischenablage = true, Laufwerke = false };
            var text = Fernzugriff.RdpText(prof);
            var zurueck = Fernzugriff.RdpLesen(Encoding.UTF8.GetBytes(text), prof.Name + ".rdp").Profil;
            var ok = zurueck.Host == prof.Host && zurueck.Port == prof.Port && zurueck.Benutzer == prof.Benutzer && !zurueck.Laufwerke;
            var qa = new QaResult(ActionId, ok, $"{prof.Host}:{prof.Port}{(prof.Benutzer.Length > 0 ? ", Benutzer " + prof.Benutzer : "")} – ohne Passwort, Laufwerke nicht freigegeben.", null, host, "Fernzugriff");
            return FieldKit.Save(call, FieldKit.Slot("fernzugriff", call.Version, Fernzugriff.Alias(prof) + ".rdp"), text, $"Remotedesktop {prof.Name}", qa,
                ["Öffnen mit der Windows-Remotedesktopverbindung – das Passwort fragt Windows. Remotedesktop am Ziel einschalten kann nur jemand an diesem Rechner (Windows Pro)."]);
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or ArgumentException) { return FieldKit.Fail(ex.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Verbunden wird nur im Studio „Fernzugriff“ nach Vorschau und deinem Ja.");
}
