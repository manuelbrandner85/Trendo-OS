using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Geraete;

/// <summary>Ein Bluetooth-Gerät, wie Windows es meldet, plus eigene Angaben der Person (Name, Notiz).</summary>
public sealed class BtGeraet
{
    public string Id { get; set; } = "";
    /// <summary>Name, den das Gerät selbst meldet.</summary>
    public string Name { get; set; } = "";
    /// <summary>Eigener Name der Person (leer = Gerätename).</summary>
    public string EigenerName { get; set; } = "";
    /// <summary>Art (eine aus <see cref="BluetoothStudio.Arten"/>).</summary>
    public string Art { get; set; } = "Sonstiges";
    /// <summary>„Classic“ oder „LE“ (Bluetooth Low Energy).</summary>
    public string Funk { get; set; } = "Classic";
    public bool Gekoppelt { get; set; }
    public bool Verbunden { get; set; }
    /// <summary>Akkustand in Prozent, wenn Windows ihn meldet.</summary>
    public int? Akku { get; set; }
    /// <summary>Signalstärke in dBm (nur bei sichtbaren Geräten).</summary>
    public int? Signal { get; set; }
    public string ZuletztGesehen { get; set; } = "";
    public string Notiz { get; set; } = "";
    /// <summary>Hat Windows ein Problem mit dem Treiber gemeldet?</summary>
    public string Problem { get; set; } = "";
}

/// <summary>Ein Schritt der Fehlersuche: geprüft (automatisch oder von der Person), Ergebnis und nächster Schritt.</summary>
public sealed class BtSchritt
{
    public string Id { get; set; } = "";
    public string Frage { get; set; } = "";
    /// <summary>„offen“, „ok“, „problem“.</summary>
    public string Stand { get; set; } = "offen";
    public string Hinweis { get; set; } = "";
    /// <summary>Prüft Trendo selbst (true) oder fragt es die Person (false)?</summary>
    public bool Automatisch { get; set; }
    /// <summary>Windows-Seite für den nächsten Schritt (ms-settings:…), falls es eine gibt.</summary>
    public string WindowsWeg { get; set; } = "";
}

/// <summary>Das Dokument „Bluetooth-Geräte“: Liste mit Stand, Fehlersuche je Gerät, Protokoll der Eingriffe.</summary>
public sealed class BtBuch
{
    public List<BtGeraet> Geraete { get; set; } = [];
    /// <summary>Zeitpunkt der letzten Abfrage (mit Zeitzone).</summary>
    public string Stand { get; set; } = "";
    /// <summary>Funk am PC: „an“, „aus“, „fehlt“ oder „unbekannt“.</summary>
    public string Funk { get; set; } = "unbekannt";
    /// <summary>Windows-Dienst „Bluetooth-Unterstützung“: „läuft“, „gestoppt“, „unbekannt“.</summary>
    public string Dienst { get; set; } = "unbekannt";
    /// <summary>Gerät, für das die Fehlersuche läuft (Id), und ihre Schritte.</summary>
    public string FehlersucheFuer { get; set; } = "";
    public List<BtSchritt> Fehlersuche { get; set; } = [];
    public List<GeraeteEintrag> Protokoll { get; set; } = [];
}

/// <summary>Was die Systemschicht beim Lesen liefert.</summary>
public sealed record BtLesung(IReadOnlyList<BtGeraet> Geraete, string Funk, string Dienst, IReadOnlyList<string> Hinweise);

/// <summary>Systemschicht Bluetooth. Lesen ist frei; Koppeln und Entkoppeln nur über die Windows-Schnittstelle nach dem Ja der Person.</summary>
public interface IBluetoothSystem
{
    /// <summary>Gekoppelte Geräte lesen (schnell); mit <paramref name="suchen"/> auch sichtbare Geräte in der Nähe (dauert einige Sekunden).</summary>
    Task<BtLesung> LesenAsync(bool suchen, CancellationToken ct = default);
    Task<SysErgebnis> KoppelnAsync(string id, CancellationToken ct = default);
    Task<SysErgebnis> EntkoppelnAsync(string id, CancellationToken ct = default);
}

/// <summary>STUDIO-BLUETOOTH-01 „Bluetooth“: Geräte mit Art, Akku und Verbindung, Koppeln/Entkoppeln nach Plan und Ja, Fehlersuche-Assistent,
/// Geräteliste als CSV/JSON, Import einer Geräteliste aus Windows (PowerShell „Export-Csv“ von Get-PnpDevice) oder aus Trendo.
/// Vorbild der Bedienung (Clean-Room, nur Arbeitsweise): Windows-Einstellungen „Bluetooth &amp; Geräte“, ergänzt um Liste/Details wie Bluetooth-Manager.</summary>
public static class BluetoothStudio
{
    public static readonly string[] Arten = ["Kopfhörer", "Lautsprecher", "Maus", "Tastatur", "Controller", "Handy", "Computer", "Uhr & Fitness", "Drucker", "Auto", "Sonstiges"];

    public static JsonObject Neu() => GeraeteJson.To(new BtBuch());
    public static BtBuch Lesen(JsonObject d) => GeraeteJson.From<BtBuch>(d);
    public static JsonObject Json(BtBuch b) => GeraeteJson.To(b);

    public static string Anzeigename(BtGeraet g) => g.EigenerName.Trim().Length > 0 ? g.EigenerName.Trim() : g.Name.Trim().Length > 0 ? g.Name.Trim() : "Bluetooth-Gerät";

    /// <summary>Geräte-Kennung von Windows prüfen (AEP-Id „Bluetooth#Bluetooth…-…“, MAC-Adresse oder BTHENUM/BTHLE-Instanz) – nichts anderes geht an die Systemschicht.</summary>
    public static bool GueltigeId(string id) => id.Length is >= 8 and <= 220 && Regex.IsMatch(id, @"^[A-Za-z0-9:_\\.#&{}\-]+\z") && !id.StartsWith('-');

    /// <summary>Art aus der Geräteklasse (Classic: „Major Device Class“), dem Aussehen (LE: „Appearance Category“) und dem Namen.</summary>
    public static string ArtVon(string name, int? codMajor, int? leKategorie)
    {
        var n = (name ?? "").ToLowerInvariant();
        string? ausName = n switch
        {
            _ when Regex.IsMatch(n, @"buds|airpods|kopfh|headset|headphone|earbud|wh-|wf-|hörer") => "Kopfhörer",
            _ when Regex.IsMatch(n, @"speaker|lautspr|boombox|soundbar|jbl (flip|charge|go)") => "Lautsprecher",
            _ when Regex.IsMatch(n, @"\bmouse\b|\bmaus\b|mx (master|anywhere)") => "Maus",
            _ when Regex.IsMatch(n, @"keyboard|tastatur|keys\b") => "Tastatur",
            _ when Regex.IsMatch(n, @"controller|gamepad|xbox|dualsense|dualshock|joy-?con") => "Controller",
            _ when Regex.IsMatch(n, @"watch|band\b|fitbit|garmin|uhr") => "Uhr & Fitness",
            _ when Regex.IsMatch(n, @"iphone|galaxy|pixel|phone|handy|xperia|redmi") => "Handy",
            _ => null,
        };
        if (ausName is not null) return ausName;
        if (codMajor is { } m)
            return m switch { 1 => "Computer", 2 => "Handy", 4 => "Kopfhörer", 5 => "Maus", 6 => "Drucker", 7 => "Uhr & Fitness", 8 => "Controller", _ => "Sonstiges" };
        if (leKategorie is { } k) // Bluetooth Assigned Numbers, Appearance Category (Bits 15–6)
            return k switch { 1 => "Handy", 2 => "Computer", 3 => "Uhr & Fitness", 15 => "Tastatur", 37 => "Kopfhörer", 33 => "Lautsprecher", _ => "Sonstiges" };
        return "Sonstiges";
    }

    /// <summary>Lesung übernehmen: vorhandene Geräte aktualisieren (eigener Name, Notiz und Art der Person bleiben), neue anhängen,
    /// gekoppelte Geräte, die Windows nicht mehr meldet, als „nicht gekoppelt“ markieren (nicht löschen – die Person entscheidet).</summary>
    public static (int Neu, int Aktualisiert) Uebernehmen(BtBuch b, BtLesung l)
    {
        int neu = 0, akt = 0;
        var jetzt = GeraeteZeit.JetztIso();
        foreach (var g in l.Geraete)
        {
            if (!GueltigeId(g.Id)) continue;
            var x = b.Geraete.FirstOrDefault(y => y.Id == g.Id);
            if (x is null) { b.Geraete.Add(new BtGeraet { Id = g.Id, Name = GeraeteRechte.Einzeilig(g.Name, 120), Art = Arten.Contains(g.Art) ? g.Art : "Sonstiges", Funk = g.Funk, Gekoppelt = g.Gekoppelt, Verbunden = g.Verbunden, Akku = g.Akku, Signal = g.Signal, ZuletztGesehen = jetzt, Problem = g.Problem }); neu++; continue; }
            x.Name = GeraeteRechte.Einzeilig(g.Name, 120); x.Funk = g.Funk; x.Gekoppelt = g.Gekoppelt; x.Verbunden = g.Verbunden; x.Akku = g.Akku ?? x.Akku; x.Signal = g.Signal; x.ZuletztGesehen = jetzt; x.Problem = g.Problem;
            akt++;
        }
        var gemeldet = l.Geraete.Select(g => g.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var x in b.Geraete.Where(x => x.Gekoppelt && !gemeldet.Contains(x.Id))) { x.Gekoppelt = false; x.Verbunden = false; }
        b.Stand = jetzt; b.Funk = l.Funk; b.Dienst = l.Dienst;
        GeraeteJson.Protokoll(b.Protokoll, $"Geräte gelesen: {l.Geraete.Count} gemeldet, {neu} neu.");
        return (neu, akt);
    }

    /// <summary>Plan fürs Koppeln: genaue Liste, Rückweg (wieder entkoppeln) und Windows-Weg.</summary>
    public static SysPlan PlanKoppeln(BtGeraet g) => new("bt-koppeln", $"„{Anzeigename(g)}“ koppeln",
        [$"Windows fragt das Gerät „{Anzeigename(g)}“ ({g.Funk}) nach einer Kopplung.", "Falls das Gerät oder Windows eine Zahl oder PIN zeigt: dort bestätigen.", "Danach steht das Gerät unter „Gekoppelt“."],
        "Entkoppeln entfernt die Kopplung wieder.", false, "ms-settings:bluetooth", g.Id);

    /// <summary>Plan fürs Entkoppeln. Rückweg ehrlich: neu koppeln geht nur, wenn das Gerät in der Nähe und im Kopplungsmodus ist.</summary>
    public static SysPlan PlanEntkoppeln(BtGeraet g) => new("bt-entkoppeln", $"„{Anzeigename(g)}“ entkoppeln",
        [$"Windows entfernt die Kopplung mit „{Anzeigename(g)}“.", "Das Gerät verbindet sich danach nicht mehr von selbst mit diesem PC.", "Eigener Name und Notiz bleiben in dieser Liste."],
        "Wieder koppeln, wenn das Gerät in der Nähe und im Kopplungsmodus ist (Knopf „Koppeln“).", false, "ms-settings:bluetooth", g.Id);

    /// <summary>Fehlersuche-Assistent für ein Gerät: automatische Prüfungen aus der letzten Lesung, dann Fragen an die Person – in fester Reihenfolge
    /// wie bei der Windows-Problembehandlung (Funk, Dienst, Kopplung, Verbindung, Akku, Treiber, Abstand, Kopplungsmodus).</summary>
    public static List<BtSchritt> Fehlersuche(BtBuch b, BtGeraet? g)
    {
        BtSchritt S(string id, string frage, string stand, string hinweis, bool auto, string weg = "") => new() { Id = id, Frage = frage, Stand = stand, Hinweis = hinweis, Automatisch = auto, WindowsWeg = weg };
        var l = new List<BtSchritt>
        {
            b.Funk switch
            {
                "an" => S("funk", "Ist Bluetooth am PC eingeschaltet?", "ok", "Bluetooth ist an.", true),
                "aus" => S("funk", "Ist Bluetooth am PC eingeschaltet?", "problem", "Bluetooth ist aus. In den Windows-Einstellungen einschalten (Trendo schaltet den Funk nicht selbst).", true, "ms-settings:bluetooth"),
                "fehlt" => S("funk", "Ist Bluetooth am PC eingeschaltet?", "problem", "Windows findet keinen Bluetooth-Funk. Ist ein USB-Bluetooth-Stick eingesteckt? Sonst im Geräte-Manager den Treiber prüfen.", true, "ms-settings:bluetooth"),
                _ => S("funk", "Ist Bluetooth am PC eingeschaltet?", "offen", "Noch nicht geprüft – oben „Geräte lesen“.", true, "ms-settings:bluetooth"),
            },
            b.Dienst switch
            {
                "läuft" => S("dienst", "Läuft der Windows-Dienst „Bluetooth-Unterstützung“?", "ok", "Der Dienst läuft.", true),
                "gestoppt" => S("dienst", "Läuft der Windows-Dienst „Bluetooth-Unterstützung“?", "problem", "Der Dienst ist gestoppt. Ihn zu starten braucht Verwalterrechte – Trendo macht das nicht still. Ein Neustart des PCs startet ihn meist wieder.", true),
                _ => S("dienst", "Läuft der Windows-Dienst „Bluetooth-Unterstützung“?", "offen", "Noch nicht geprüft.", true),
            },
        };
        if (g is null) { l.Add(S("geraet", "Welches Gerät macht Probleme?", "offen", "Links ein Gerät wählen.", false)); return l; }
        l.Add(g.Gekoppelt ? S("gekoppelt", $"Ist „{Anzeigename(g)}“ gekoppelt?", "ok", "Ja, gekoppelt.", true)
                          : S("gekoppelt", $"Ist „{Anzeigename(g)}“ gekoppelt?", "problem", "Nicht gekoppelt. Gerät in den Kopplungsmodus bringen (oft Knopf lange drücken, bis ein Licht blinkt), dann „Koppeln“.", true, "ms-settings:bluetooth"));
        if (g.Gekoppelt)
            l.Add(g.Verbunden ? S("verbunden", "Ist das Gerät gerade verbunden?", "ok", "Ja, verbunden.", true)
                              : S("verbunden", "Ist das Gerät gerade verbunden?", "problem", "Gekoppelt, aber nicht verbunden. Gerät einschalten und näher an den PC bringen; bei Kopfhörern kurz aus dem Etui nehmen.", true));
        l.Add(g.Akku switch
        {
            null => S("akku", "Ist der Akku geladen?", "offen", "Windows meldet für dieses Gerät keinen Akkustand. Bitte selbst prüfen und ggf. laden.", false),
            < 15 => S("akku", "Ist der Akku geladen?", "problem", $"Nur noch {g.Akku} %. Bitte laden – mit wenig Akku bricht die Verbindung oft ab.", true),
            _ => S("akku", "Ist der Akku geladen?", "ok", $"{g.Akku} % – genug.", true),
        });
        l.Add(g.Problem.Length > 0 ? S("treiber", "Meldet Windows ein Treiberproblem?", "problem", "Windows meldet: " + g.Problem + " Gerät entkoppeln und neu koppeln; hilft das nicht, den Treiber beim Hersteller holen.", true, "ms-settings:bluetooth")
                                   : S("treiber", "Meldet Windows ein Treiberproblem?", "ok", "Kein Treiberproblem gemeldet.", true));
        l.Add(S("abstand", "Ist das Gerät näher als 10 m, ohne Wand oder Metall dazwischen?", "offen", "WLAN-Router und USB-3-Geräte direkt daneben stören Bluetooth. Probier es in 1 m Abstand.", false));
        l.Add(S("anderes", "Ist das Gerät noch mit einem anderen Gerät (Handy, Tablet) verbunden?", "offen", "Viele Kopfhörer verbinden sich nur mit einem Gerät gleichzeitig. Am anderen Gerät Bluetooth kurz ausschalten.", false));
        return l;
    }

    /// <summary>Antwort der Person auf eine Frage der Fehlersuche (nur Fragen, die Trendo nicht selbst prüft).</summary>
    public static void Antwort(BtBuch b, string schrittId, bool ok)
    {
        var s = b.Fehlersuche.FirstOrDefault(x => x.Id == schrittId) ?? throw new ArgumentException("Diesen Schritt gibt es nicht.");
        if (s.Automatisch) throw new InvalidOperationException("Diesen Schritt prüft Trendo selbst – bitte „Geräte lesen“.");
        s.Stand = ok ? "ok" : "problem";
        GeraeteJson.Protokoll(b.Protokoll, $"Fehlersuche: „{s.Frage}“ – {(ok ? "ja" : "nein")}.");
    }

    /// <summary>Ergebnis der Fehlersuche in einem Satz.</summary>
    public static string Fazit(IReadOnlyList<BtSchritt> s)
    {
        var p = s.FirstOrDefault(x => x.Stand == "problem");
        if (p is not null) return "Wahrscheinliche Ursache: " + p.Hinweis;
        return s.Any(x => x.Stand == "offen") ? "Noch offen: " + string.Join(", ", s.Where(x => x.Stand == "offen").Select(x => x.Frage)) : "Alles geprüft – kein Fehler gefunden. Gerät entkoppeln und neu koppeln hilft oft.";
    }

    // ---------------- Export / Import ----------------

    /// <summary>Geräteliste als CSV (Semikolon, UTF-8) – jeder Freitext läuft durch <see cref="ExportZelle"/>, auch die Zeit.</summary>
    public static string Csv(BtBuch b)
    {
        var sb = new StringBuilder("Name;Eigener Name;Art;Funk;Gekoppelt;Verbunden;Akku %;Zuletzt gesehen;Notiz;Kennung\r\n");
        foreach (var g in b.Geraete)
            sb.Append(string.Join(';', ExportZelle.Csv(g.Name), ExportZelle.Csv(g.EigenerName), ExportZelle.Csv(g.Art), ExportZelle.Csv(g.Funk), g.Gekoppelt ? "ja" : "nein", g.Verbunden ? "ja" : "nein",
                g.Akku?.ToString(CultureInfo.InvariantCulture) ?? "", ExportZelle.Csv(g.ZuletztGesehen), ExportZelle.Csv(g.Notiz), ExportZelle.Csv(g.Id))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Geräteliste importieren: (a) Windows PowerShell „Get-PnpDevice -Class Bluetooth | Export-Csv“ (Spalten FriendlyName/Name, InstanceId, Status),
    /// (b) eigene Trendo-CSV. Nur echte Bluetooth-Geräte (BTHENUM/BTHLE mit DEV_-Adresse) werden übernommen, Funk-Bausteine von Windows übersprungen.
    /// Geprüft: Kopfzeile, Größe (höchstens 2 MB, 5000 Zeilen), Kennung. Rückgabe: übernommen, übersprungen, Meldungen.</summary>
    public static (int Neu, int Uebersprungen, List<string> Hinweise) Importieren(BtBuch b, string text)
    {
        if (text.Length > 2_000_000) throw new InvalidDataException("Die Datei ist größer als 2 MB – das ist keine Geräteliste.");
        var zeilen = text.Replace("\r", "").Split('\n').Where(z => z.Length > 0 && !z.StartsWith("#TYPE", StringComparison.Ordinal)).ToList();
        if (zeilen.Count == 0) throw new InvalidDataException("Die Datei ist leer.");
        if (zeilen.Count > 5000) throw new InvalidDataException("Mehr als 5000 Zeilen – das ist keine Geräteliste.");
        var sep = GeraeteCsv.Trenner(zeilen[0]);
        var kopf = GeraeteCsv.Feld(zeilen[0].TrimStart('﻿'), sep).Select(k => k.Trim()).ToList();
        int Spalte(params string[] n) => kopf.FindIndex(k => n.Any(x => string.Equals(k, x, StringComparison.OrdinalIgnoreCase)));
        int iName = Spalte("FriendlyName", "Name"), iId = Spalte("InstanceId", "Kennung", "DeviceID"), iStatus = Spalte("Status"), iArt = Spalte("Art"), iEigen = Spalte("Eigener Name"), iNotiz = Spalte("Notiz"), iGek = Spalte("Gekoppelt");
        if (iName < 0 || iId < 0) throw new InvalidDataException("Unbekanntes Format: Es fehlen die Spalten „FriendlyName“ (oder „Name“) und „InstanceId“ (oder „Kennung“). Erwartet wird die Ausgabe von „Get-PnpDevice -Class Bluetooth | Export-Csv“ oder eine Geräteliste aus Trendo.");
        int neu = 0, weg = 0; var hinweise = new List<string>();
        foreach (var z in zeilen.Skip(1))
        {
            var f = GeraeteCsv.Feld(z, sep);
            string F(int i) => i >= 0 && i < f.Count ? ExportZelle.Zurueck(f[i].Trim()) : "";
            var id = F(iId); var name = F(iName);
            var pnp = Regex.IsMatch(id, @"^BTH(LE|ENUM)\\", RegexOptions.IgnoreCase);
            if (pnp && !Regex.IsMatch(id, @"DEV_[0-9A-F]{12}", RegexOptions.IgnoreCase)) { weg++; continue; } // Dienste von Windows, keine Geräte
            if (!pnp && !Regex.IsMatch(id, @"^Bluetooth(LE)?#", RegexOptions.IgnoreCase)) { weg++; continue; } // Funk-Baustein (USB\VID…), Aufzählung (BTH\MS_…): kein Gerät
            if (!GueltigeId(id) || name.Length == 0) { weg++; hinweise.Add($"Zeile übersprungen: Kennung „{GeraeteRechte.Einzeilig(id, 40)}“ ist keine Bluetooth-Kennung."); continue; }
            var art = F(iArt); var funk = id.StartsWith("BTHLE", StringComparison.OrdinalIgnoreCase) ? "LE" : "Classic";
            var x = b.Geraete.FirstOrDefault(g => g.Id == id);
            if (x is null) { x = new BtGeraet { Id = id }; b.Geraete.Add(x); neu++; }
            x.Name = GeraeteRechte.Einzeilig(name, 120); x.Funk = funk;
            x.Art = Arten.Contains(art) ? art : ArtVon(name, null, null);
            if (iEigen >= 0) x.EigenerName = GeraeteRechte.Einzeilig(F(iEigen), 80);
            if (iNotiz >= 0) x.Notiz = GeraeteRechte.Einzeilig(F(iNotiz), 500);
            x.Gekoppelt = iGek >= 0 ? F(iGek) == "ja" : pnp; // in der Windows-Liste stehen nur gekoppelte Geräte
            if (iStatus >= 0 && F(iStatus) is { Length: > 0 } st && st != "OK" && st != "Unknown") x.Problem = "Status „" + GeraeteRechte.Einzeilig(st, 30) + "“ laut Windows.";
        }
        if (neu == 0 && weg == 0 && zeilen.Count < 2) hinweise.Add("Die Datei hat nur eine Kopfzeile.");
        GeraeteJson.Protokoll(b.Protokoll, $"Geräteliste eingelesen: {neu} neu, {weg} übersprungen.");
        return (neu, weg, hinweise);
    }

    /// <summary>Beispiel für Vorlage und Bilder (neutrale Namen, erfundene Kennungen).</summary>
    public static JsonObject Beispiel()
    {
        var b = new BtBuch { Funk = "an", Dienst = "läuft", Stand = GeraeteZeit.JetztIso() };
        var t = GeraeteZeit.JetztIso();
        b.Geraete.Add(new BtGeraet { Id = "Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", Name = "Kopfhörer Beispiel", EigenerName = "Kopfhörer Arbeitszimmer", Art = "Kopfhörer", Funk = "Classic", Gekoppelt = true, Verbunden = true, Akku = 72, ZuletztGesehen = t });
        b.Geraete.Add(new BtGeraet { Id = "BluetoothLE#BluetoothLE00:1a:7d:da:71:13-e8:02:aa:33:44:55", Name = "Maus Beispiel", Art = "Maus", Funk = "LE", Gekoppelt = true, Verbunden = true, Akku = 9, ZuletztGesehen = t });
        b.Geraete.Add(new BtGeraet { Id = "BluetoothLE#BluetoothLE00:1a:7d:da:71:13-c2:10:bb:66:77:88", Name = "Tastatur Beispiel", Art = "Tastatur", Funk = "LE", Gekoppelt = true, Verbunden = false, ZuletztGesehen = t });
        b.Geraete.Add(new BtGeraet { Id = "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb", Name = "Lautsprecher Küche", Art = "Lautsprecher", Funk = "Classic", Gekoppelt = false, Verbunden = false, Signal = -71, ZuletztGesehen = t });
        GeraeteJson.Protokoll(b.Protokoll, "Beispiel angelegt.");
        return Json(b);
    }
}

/// <summary>Echte Systemschicht unter Windows: WinRT (Windows.Devices.Enumeration) über Windows PowerShell, ohne Verwalterrechte.
/// Lesen: gekoppelte Geräte (IsPaired), optional sichtbare Geräte (Watcher, wenige Sekunden), Funk (Windows.Devices.Radios), Dienst „bthserv“, Akku aus der
/// Geräte-Eigenschaft DEVPKEY_Bluetooth_Battery, falls Windows sie meldet. Koppeln/Entkoppeln: DeviceInformation.Pairing.PairAsync/UnpairAsync.</summary>
public sealed class WindowsBluetoothSystem(IProcessRunner run) : IBluetoothSystem
{
    const string Classic = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}", Le = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}";

    /// <summary>Leseskript (nur lesen). Ausgabe: eine JSON-Zeile je Gerät, dazu „funk“ und „dienst“.
    /// Auswahl wie BluetoothDevice.GetDeviceSelectorFromPairingState: „gekoppelt ODER IssueInquiry falsch“. Nur „gekoppelt“ ließ Windows
    /// je Funkart 30 Sekunden per Funk suchen (Echtlauf 06.12.2026: 65 s → gemessen 0,1 s); ungekoppelte Treffer filtert das Skript selbst.</summary>
    public static string LeseSkript(bool suchen) => GeraetePs.WinRtVorspann +
        """
        $null = [Windows.Devices.Enumeration.DeviceInformation, Windows.Devices.Enumeration, ContentType = WindowsRuntime]
        $null = [Windows.Devices.Enumeration.DeviceInformationKind, Windows.Devices.Enumeration, ContentType = WindowsRuntime]
        $null = [Windows.Devices.Radios.Radio, Windows.System.Devices, ContentType = WindowsRuntime]
        $funk = 'fehlt'
        try { $radios = Await ([Windows.Devices.Radios.Radio]::GetRadiosAsync()) ([System.Collections.Generic.IReadOnlyList[Windows.Devices.Radios.Radio]])
              foreach ($r in $radios) { if ([string]$r.Kind -eq 'Bluetooth') { $funk = $(if ([string]$r.State -eq 'On') { 'an' } else { 'aus' }) } } } catch { $funk = 'unbekannt' }
        $dienst = 'unbekannt'
        try { $s = Get-Service -Name bthserv -ErrorAction Stop; $dienst = $(if ([string]$s.Status -eq 'Running') { 'läuft' } else { 'gestoppt' }) } catch { }
        Write-Output (@{ art = 'status'; funk = $funk; dienst = $dienst } | ConvertTo-Json -Compress)
        $akku = @{}
        try { Get-PnpDevice -Class Bluetooth -PresentOnly -ErrorAction Stop | Where-Object { $_.InstanceId -match 'DEV_([0-9A-F]{12})' } | ForEach-Object {
                $adr = $Matches[1].ToLower(); $b = (Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName '{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2' -ErrorAction SilentlyContinue).Data
                if ($null -ne $b) { $akku[$adr] = [int]$b }
                if ([string]$_.Status -ne 'OK') { $akku['p' + $adr] = [string]$_.Status } } } catch { }
        $want = [System.Collections.Generic.List[string]]::new()
        foreach ($p in 'System.Devices.Aep.IsConnected','System.Devices.Aep.IsPaired','System.Devices.Aep.DeviceAddress','System.Devices.Aep.Bluetooth.Cod.Major','System.Devices.Aep.Bluetooth.Le.Appearance.Category','System.Devices.Aep.SignalStrength') { $want.Add($p) }
        function Zeile($d, $le, $nurGekoppelt) {
          $p = @{}; foreach ($kv in $d.Properties) { $p[$kv.Key] = $kv.Value }
          if ($nurGekoppelt -and -not [bool]$p['System.Devices.Aep.IsPaired']) { return }
          $adr = ([string]$p['System.Devices.Aep.DeviceAddress']).Replace(':','').ToLower()
          Write-Output ([ordered]@{ art = 'geraet'; id = $d.Id; name = $d.Name; le = $le; paired = [bool]$p['System.Devices.Aep.IsPaired']; con = [bool]$p['System.Devices.Aep.IsConnected']; major = $p['System.Devices.Aep.Bluetooth.Cod.Major']; kat = $p['System.Devices.Aep.Bluetooth.Le.Appearance.Category']; rssi = $p['System.Devices.Aep.SignalStrength']; akku = $akku[$adr]; problem = $akku['p' + $adr] } | ConvertTo-Json -Compress)
        }
        foreach ($proto in @('##C##','##L##')) {
          $le = ($proto -eq '##L##')
          try {
            $sel = 'System.Devices.Aep.ProtocolId:="' + $proto + '" AND (System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#True OR System.Devices.Aep.Bluetooth.IssueInquiry:=System.StructuredQueryType.Boolean#False)'
            $all = Await ([Windows.Devices.Enumeration.DeviceInformation]::FindAllAsync($sel, $want, [Windows.Devices.Enumeration.DeviceInformationKind]::AssociationEndpoint)) ([Windows.Devices.Enumeration.DeviceInformationCollection])
            foreach ($d in $all) { Zeile $d $le $true }
            if (##S##) {
              $seen = @{}
              $w = [Windows.Devices.Enumeration.DeviceInformation]::CreateWatcher('System.Devices.Aep.ProtocolId:="' + $proto + '"', $want, [Windows.Devices.Enumeration.DeviceInformationKind]::AssociationEndpoint)
              $found = [System.Collections.ArrayList]::new()
              $w.add_Added({ param($s, $d) [void]$found.Add($d) })
              $w.Start(); Start-Sleep -Seconds 6; $w.Stop()
              foreach ($d in $found) { if (-not $seen.ContainsKey($d.Id)) { $seen[$d.Id] = $true; Zeile $d $le $false } }
            }
          } catch { Write-Output ('ERR ' + $_.Exception.Message) }
        }
        """.Replace("##C##", Classic).Replace("##L##", Le).Replace("##S##", suchen ? "$true" : "$false");

    public static string KoppelSkript(string id, bool koppeln)
    {
        if (!BluetoothStudio.GueltigeId(id)) throw new ArgumentException("Gerät ungültig.");
        // Klammer um das ganze Skript: .Replace wirkt sonst nur auf das letzte Textstück und die Kennung käme nie an (Rot-Test T-0821b).
        return (GeraetePs.WinRtVorspann +
            """
            $null = [Windows.Devices.Enumeration.DeviceInformation, Windows.Devices.Enumeration, ContentType = WindowsRuntime]
            $null = [Windows.Devices.Enumeration.DevicePairingResult, Windows.Devices.Enumeration, ContentType = WindowsRuntime]
            $null = [Windows.Devices.Enumeration.DeviceUnpairingResult, Windows.Devices.Enumeration, ContentType = WindowsRuntime]
            try {
              $info = Await ([Windows.Devices.Enumeration.DeviceInformation]::CreateFromIdAsync(##ID##)) ([Windows.Devices.Enumeration.DeviceInformation])
            """ + (koppeln
                ? "\n  $r = Await ($info.Pairing.PairAsync()) ([Windows.Devices.Enumeration.DevicePairingResult])\n"
                : "\n  $r = Await ($info.Pairing.UnpairAsync()) ([Windows.Devices.Enumeration.DeviceUnpairingResult])\n") +
            """
              Write-Output ('STATUS ' + [string]$r.Status)
            } catch { Write-Output ('ERR ' + $_.Exception.Message) }
            """).Replace("##ID##", GeraetePs.Literal(id));
    }

    /// <summary>Ausgabe des Leseskripts in eine Lesung übersetzen.</summary>
    public static BtLesung Auswerten(string output)
    {
        var (zeilen, fehler) = GeraetePs.Zeilen(output);
        string funk = "unbekannt", dienst = "unbekannt"; var l = new List<BtGeraet>(); var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var z in zeilen)
        {
            if (GeraetePs.Str(z, "art") == "status") { funk = GeraetePs.Str(z, "funk") is { Length: > 0 } f ? f : funk; dienst = GeraetePs.Str(z, "dienst") is { Length: > 0 } d ? d : dienst; continue; }
            var id = GeraetePs.Str(z, "id");
            if (!BluetoothStudio.GueltigeId(id) || !seen.Add(id)) continue;
            var name = GeraeteRechte.Einzeilig(GeraetePs.Str(z, "name"), 120);
            var akku = GeraetePs.Int(z, "akku");
            l.Add(new BtGeraet
            {
                Id = id, Name = name.Length > 0 ? name : "Bluetooth-Gerät", Funk = GeraetePs.Bool(z, "le") ? "LE" : "Classic", Gekoppelt = GeraetePs.Bool(z, "paired"), Verbunden = GeraetePs.Bool(z, "con"),
                Art = BluetoothStudio.ArtVon(name, GeraetePs.Int(z, "major"), GeraetePs.Int(z, "kat")), Akku = akku is >= 0 and <= 100 ? akku : null, Signal = GeraetePs.Int(z, "rssi"),
                Problem = GeraetePs.Str(z, "problem") is { Length: > 0 } p ? "Status „" + GeraeteRechte.Einzeilig(p, 30) + "“." : "",
            });
        }
        return new(l, funk, dienst, fehler);
    }

    public async Task<BtLesung> LesenAsync(bool suchen, CancellationToken ct = default)
    {
        var (f, a) = GeraetePs.Befehl(LeseSkript(suchen));
        var (exit, o) = await run.RunAsync(f, a, null, ct);
        var l = Auswerten(o);
        return exit == 0 || l.Geraete.Count > 0 ? l : l with { Hinweise = [.. l.Hinweise, $"Die Windows-Abfrage meldet Fehler {exit}."] };
    }

    public Task<SysErgebnis> KoppelnAsync(string id, CancellationToken ct = default) => Lauf(id, true, ct);
    public Task<SysErgebnis> EntkoppelnAsync(string id, CancellationToken ct = default) => Lauf(id, false, ct);

    async Task<SysErgebnis> Lauf(string id, bool koppeln, CancellationToken ct)
    {
        var (f, a) = GeraetePs.Befehl(KoppelSkript(id, koppeln));
        var (_, o) = await run.RunAsync(f, a, null, ct);
        return Ergebnis(o, koppeln);
    }

    /// <summary>Statuszeile von PairAsync/UnpairAsync übersetzen (DevicePairingResultStatus / DeviceUnpairingResultStatus).</summary>
    public static SysErgebnis Ergebnis(string output, bool koppeln)
    {
        var st = Regex.Match(output ?? "", @"STATUS\s+(\w+)").Groups[1].Value;
        var err = GeraetePs.Entschluesselt(Regex.Match(output ?? "", @"ERR\s+(.+)").Groups[1].Value.Trim());
        return (koppeln, st) switch
        {
            (true, "Paired" or "AlreadyPaired") => new(true, "Gekoppelt. Falls Windows oder das Gerät fragt, dort bestätigen."),
            (false, "Unpaired" or "AlreadyUnpaired") => new(true, "Entkoppelt."),
            (_, "AccessDenied") => new(false, "Windows verweigert das ohne Verwalterrechte. Bitte über die Windows-Einstellungen „Bluetooth & Geräte“.", true),
            (true, "RequiredHandlerNotRegistered" or "AuthenticationNotAllowed" or "ProtectionLevelCouldNotBeMet") => new(false, "Dieses Gerät verlangt eine Bestätigung mit Zahl oder PIN. Das geht in den Windows-Einstellungen „Bluetooth & Geräte“ – dort „Gerät hinzufügen“."),
            (true, "AuthenticationTimeout" or "AuthenticationFailure" or "RejectedByHandler" or "PairingCanceled") => new(false, "Kopplung nicht bestätigt. Am Gerät und in Windows bestätigen und noch einmal versuchen."),
            (true, "NoSupportedProfiles" or "NotReadyToPair" or "ConnectionRejected" or "TooManyConnections" or "HardwareFailure" or "Failed") => new(false, $"Koppeln ging nicht ({st}). Gerät in den Kopplungsmodus bringen und näher an den PC legen."),
            _ when err.Length > 0 => new(false, (koppeln ? "Koppeln" : "Entkoppeln") + " ging nicht: " + GeraeteRechte.Einzeilig(err, 160)),
            _ => new(false, (koppeln ? "Koppeln" : "Entkoppeln") + $" ging nicht{(st.Length > 0 ? $" ({st})" : "")}."),
        };
    }
}
