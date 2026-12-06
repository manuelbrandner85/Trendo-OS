using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.PromptAction;
using Trendo.Core.Sys.Geraete;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821b (Etappe 0.9.139 „System“): Fachkerne Bluetooth, Drucker &amp; Scanner, Fernzugriff. Keine Prüfung berührt das echte System:
/// Windows-Ausgaben sind feste Beispieltexte, Pfade liegen in eigenen Temp-Ordnern.</summary>
public class T0821b_Geraete
{
    static string Tmp() => Directory.CreateDirectory(Path.Combine(TempDir.SystemTemp, "trendo-t0821b-kern-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    static DateTimeOffset Zeit(int y, int mo, int d, int h, int mi, int offsetH) => new(y, mo, d, h, mi, 0, TimeSpan.FromHours(offsetH));

    // ================================================================ Gemeinsam: Rechte, Zeit

    [Fact(DisplayName = "T-0821b Rechte: Kinderprofil darf nichts am System ändern (Ausnahme mit Satz, Protokoll „rbac.denied“), Erwachsene schon")]
    public void Rechte_kind_und_erwachsen()
    {
        var root = Tmp();
        var core = new TrendoCore(root, new InMemorySecretStore(), offline: true);
        Assert.True(GeraeteRechte.DarfAendern(Principal.LocalOwner));
        GeraeteRechte.Pruefen(Principal.LocalOwner, "Testseite", core.Audit);
        var kind = Principal.ForProfile(true);
        Assert.False(GeraeteRechte.DarfAendern(kind));
        var e = Assert.Throws<UnauthorizedAccessException>(() => GeraeteRechte.Pruefen(kind, "„Kopfhörer“ koppeln\r\nzweite Zeile", core.Audit));
        Assert.Equal(GeraeteRechte.NurErwachseneSystem, e.Message);
        var a = Assert.Single(core.Audit.ReadAll(), x => x.Action == "rbac.denied");
        Assert.Contains("koppeln", a.Detail); Assert.DoesNotContain("\n", a.Detail);
    }

    [Fact(DisplayName = "T-0821b Zeit: Zeitangaben mit Zone – Winter +01:00 und Sommer +02:00 bleiben beim Speichern und Lesen eindeutig, „hängt seit 15 Minuten“ rechnet über die Zeitumstellung richtig")]
    public void Zeit_mit_zone_und_umstellung()
    {
        Assert.Equal("2026-12-06T14:05:00+01:00", GeraeteZeit.Iso(Zeit(2026, 12, 6, 14, 5, 1)));
        Assert.Equal("2026-07-01T09:00:00+02:00", GeraeteZeit.Iso(Zeit(2026, 7, 1, 9, 0, 2)));
        Assert.Equal(Zeit(2026, 7, 1, 9, 0, 2), GeraeteZeit.Lesen("2026-07-01T09:00:00+02:00"));
        // Umstellung 25.10.2026: 02:50 Sommerzeit (+02:00) → 02:10 Winterzeit (+01:00) sind 20 Minuten, nicht −40
        var b = new DsBuch();
        b.Drucker.Add(new DsDrucker { Name = "Tintenstrahl", Status = 3, Standard = true, Auftraege = [new DsAuftrag { Id = 4, Dokument = "Brief", Bits = 8, Zeit = "2026-10-25T02:50:00+02:00" }] });
        var f = DruckScan.Fehlersuche(b, Zeit(2026, 10, 25, 2, 10, 1));
        Assert.Contains(f, x => x.AuftragId == 4 && x.Text.Contains("über 15 Minuten"));
        Assert.Empty(DruckScan.Fehlersuche(b, Zeit(2026, 10, 25, 2, 0, 1))); // 10 Minuten → hängt noch nicht
    }

    // ================================================================ Bluetooth

    const string BtAusgabe = """
        {"art":"status","funk":"an","dienst":"läuft"}
        {"art":"geraet","id":"Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22","name":"Beispiel Buds Pro","le":false,"paired":true,"con":true,"major":4,"kat":null,"rssi":null,"akku":64,"problem":null}
        {"art":"geraet","id":"BluetoothLE#BluetoothLE00:1a:7d:da:71:13-e8:02:aa:33:44:55","name":"Ergo Mouse","le":true,"paired":true,"con":false,"major":null,"kat":null,"rssi":-60,"akku":null,"problem":"Error"}
        {"art":"geraet","id":"-boese","name":"x","le":false,"paired":true,"con":true}
        WARNUNG: irgendwas
        ERR Watcher: Zeitüberschreitung
        """;

    [Fact(DisplayName = "T-0821b Bluetooth: Windows-Ausgabe lesen (Art aus Name/Geräteklasse, Akku, Problem), ungültige Kennung verworfen, Fehlerzeile als Hinweis")]
    public void Bt_auswerten()
    {
        var l = WindowsBluetoothSystem.Auswerten(BtAusgabe);
        Assert.Equal(("an", "läuft"), (l.Funk, l.Dienst));
        Assert.Equal(2, l.Geraete.Count);
        var k = l.Geraete[0];
        Assert.Equal(("Kopfhörer", "Classic", true, true, (int?)64), (k.Art, k.Funk, k.Gekoppelt, k.Verbunden, k.Akku));
        var m = l.Geraete[1];
        Assert.Equal(("Maus", "LE", false, (int?)null, (int?)-60), (m.Art, m.Funk, m.Verbunden, m.Akku, m.Signal));
        Assert.Contains("Error", m.Problem);
        Assert.Contains(l.Hinweise, h => h.Contains("Zeitüberschreitung"));
        Assert.Equal(new BtSchritt().Stand, "offen");
    }

    [Fact(DisplayName = "T-0821b Bluetooth: Lesung übernehmen – eigener Name, Art und Notiz der Person bleiben, nicht mehr gemeldete Geräte werden „nicht gekoppelt“ statt gelöscht; Speichern und Laden ohne Verlust")]
    public void Bt_uebernehmen_speichern_laden()
    {
        var b = new BtBuch();
        BluetoothStudio.Uebernehmen(b, WindowsBluetoothSystem.Auswerten(BtAusgabe));
        b.Geraete[0].EigenerName = "Kopfhörer Büro"; b.Geraete[0].Notiz = "Etui im Rucksack"; b.Geraete[1].Art = "Controller";
        var zweite = WindowsBluetoothSystem.Auswerten("""{"art":"geraet","id":"BluetoothLE#BluetoothLE00:1a:7d:da:71:13-e8:02:aa:33:44:55","name":"Ergo Mouse","le":true,"paired":true,"con":true}""");
        var (neu, akt) = BluetoothStudio.Uebernehmen(b, zweite);
        Assert.Equal((0, 1), (neu, akt));
        Assert.Equal(("Kopfhörer Büro", "Etui im Rucksack", false), (b.Geraete[0].EigenerName, b.Geraete[0].Notiz, b.Geraete[0].Gekoppelt));
        Assert.Equal(("Controller", true), (b.Geraete[1].Art, b.Geraete[1].Verbunden));
        var json = BluetoothStudio.Json(b);
        var zurueck = BluetoothStudio.Lesen(System.Text.Json.Nodes.JsonNode.Parse(json.ToJsonString())!.AsObject());
        Assert.Equal(BluetoothStudio.Json(zurueck).ToJsonString(), json.ToJsonString());
        Assert.Equal("Kopfhörer Büro", BluetoothStudio.Anzeigename(zurueck.Geraete[0]));
    }

    [Fact(DisplayName = "T-0821b Bluetooth: Fehlersuche in fester Reihenfolge, Funk aus ist die erste Ursache, Antwort der Person nur auf Fragen, Fazit in einem Satz")]
    public void Bt_fehlersuche()
    {
        var b = new BtBuch { Funk = "aus", Dienst = "läuft" };
        var g = new BtGeraet { Id = "Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", Name = "Kopfhörer", Gekoppelt = true, Verbunden = false, Akku = 9 };
        b.Geraete.Add(g);
        b.Fehlersuche = BluetoothStudio.Fehlersuche(b, g);
        Assert.Equal(["funk", "dienst", "gekoppelt", "verbunden", "akku", "treiber", "abstand", "anderes"], b.Fehlersuche.Select(s => s.Id));
        Assert.StartsWith("Wahrscheinliche Ursache: Bluetooth ist aus", BluetoothStudio.Fazit(b.Fehlersuche));
        Assert.Equal("ms-settings:bluetooth", b.Fehlersuche[0].WindowsWeg);
        Assert.Throws<InvalidOperationException>(() => BluetoothStudio.Antwort(b, "akku", true)); // prüft Trendo selbst
        BluetoothStudio.Antwort(b, "abstand", true);
        Assert.Equal("ok", b.Fehlersuche.First(s => s.Id == "abstand").Stand);
        Assert.Throws<ArgumentException>(() => BluetoothStudio.Antwort(b, "gibtsnicht", true));
    }

    [Fact(DisplayName = "T-0821b Bluetooth: Geräteliste als CSV – Formeln aus Gerätenamen werden entschärft (ExportZelle), Trendo-CSV lässt sich wieder einlesen")]
    public void Bt_csv_rundweg()
    {
        var b = new BtBuch();
        b.Geraete.Add(new BtGeraet { Id = "Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", Name = "=HYPERLINK(\"http://x\")", EigenerName = "Kopfhörer; Büro", Art = "Kopfhörer", Gekoppelt = true, Notiz = "+49 Notiz", ZuletztGesehen = "2026-12-06T10:00:00+01:00" });
        var csv = BluetoothStudio.Csv(b);
        Assert.DoesNotContain(";=HYPERLINK", csv); Assert.DoesNotContain(";+49", csv);
        var neu = new BtBuch();
        var (n, weg, _) = BluetoothStudio.Importieren(neu, csv);
        Assert.Equal((1, 0), (n, weg));
        var g = neu.Geraete[0];
        Assert.Equal(("=HYPERLINK(\"http://x\")", "Kopfhörer; Büro", "Kopfhörer", "+49 Notiz", true), (g.Name, g.EigenerName, g.Art, g.Notiz, g.Gekoppelt));
    }

    [Fact(DisplayName = "T-0821b Bluetooth: Import aus Windows (Get-PnpDevice | Export-Csv) – nur echte Geräte mit Adresse; Dienste und der Funk-Baustein (USB\\VID…) werden übersprungen; falsches Format mit Satz")]
    public void Bt_import_windows()
    {
        var csv = "#TYPE Microsoft.Management.Infrastructure.CimInstance#ROOT/cimv2/Win32_PnPEntity\r\n"
                + "\"Class\",\"FriendlyName\",\"InstanceId\",\"Status\"\r\n"
                + "\"Bluetooth\",\"Kopfhörer Beispiel\",\"BTHENUM\\DEV_A4C138001122\\7&1A2B3C4D&0&BLUETOOTHDEVICE_A4C138001122\",\"OK\"\r\n"
                + "\"Bluetooth\",\"Maus Beispiel\",\"BTHLE\\DEV_E802AA334455\\7&2B3C4D5E&0&E802AA334455\",\"Error\"\r\n"
                + "\"Bluetooth\",\"Audio-Dienst\",\"BTHENUM\\{0000110B-0000-1000-8000-00805F9B34FB}_LOCALMFG&0002\\7&1A2B&0&A4C138001122_C00000000\",\"OK\"\r\n"
                + "\"Bluetooth\",\"Funk-Baustein Beispiel\",\"USB\\VID_8087&PID_0026\\5&1A2B3C4D&0&10\",\"OK\"\r\n"
                + "\"Bluetooth\",\"Aufzählung\",\"BTH\\MS_BTHBRB\\7&1A2B3C4D&0&1\",\"OK\"\r\n";
        var b = new BtBuch();
        var (neu, weg, _) = BluetoothStudio.Importieren(b, csv);
        Assert.Equal(["Kopfhörer Beispiel", "Maus Beispiel"], b.Geraete.Select(g => g.Name));
        Assert.Equal((2, 3), (neu, weg));
        Assert.Equal(("Kopfhörer", "Classic", true), (b.Geraete[0].Art, b.Geraete[0].Funk, b.Geraete[0].Gekoppelt));
        Assert.Contains("Error", b.Geraete[1].Problem);
        var e = Assert.Throws<InvalidDataException>(() => BluetoothStudio.Importieren(new BtBuch(), "Spalte1;Spalte2\r\na;b\r\n"));
        Assert.Contains("FriendlyName", e.Message);
        Assert.Throws<InvalidDataException>(() => BluetoothStudio.Importieren(new BtBuch(), new string('x', 2_000_001)));
    }

    [Fact(DisplayName = "T-0821b Bluetooth: Koppeln-Skript nimmt nur geprüfte Kennungen (Anführungszeichen verdoppelt, Steuerzeichen und „-“ am Anfang abgelehnt); Windows-Antworten werden zu Sätzen, „AccessDenied“ verweist auf den Windows-Weg")]
    public void Bt_skript_und_ergebnis()
    {
        var s = WindowsBluetoothSystem.KoppelSkript("Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", true);
        Assert.Contains(GeraetePs.Literal("Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22"), s); Assert.DoesNotContain("##ID##", s); Assert.Contains("PairAsync", s); Assert.Contains("Add-Type -AssemblyName System.Runtime.WindowsRuntime", s);
        Assert.Contains("UnpairAsync", WindowsBluetoothSystem.KoppelSkript("Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", false));
        Assert.Throws<ArgumentException>(() => WindowsBluetoothSystem.KoppelSkript("x'); Remove-Item C:\\ #", true));
        Assert.Throws<ArgumentException>(() => WindowsBluetoothSystem.KoppelSkript("-EncodedCommand abc", true));
        Assert.Throws<ArgumentException>(() => GeraetePs.Literal("a\nb"));
        Assert.Equal("([Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('aQB0ACcAcwA=')))", GeraetePs.Literal("it's"));
        Assert.True(WindowsBluetoothSystem.Ergebnis("STATUS Paired", true).Ok);
        Assert.True(WindowsBluetoothSystem.Ergebnis("STATUS AlreadyUnpaired", false).Ok);
        var nein = WindowsBluetoothSystem.Ergebnis("STATUS AccessDenied", true);
        Assert.False(nein.Ok); Assert.True(nein.VerwalterNoetig);
        Assert.Contains("PIN", WindowsBluetoothSystem.Ergebnis("STATUS RequiredHandlerNotRegistered", true).Meldung);
        Assert.Contains("Gerät nicht erreichbar", WindowsBluetoothSystem.Ergebnis("ERR Gerät nicht erreichbar", false).Meldung);
        var plan = BluetoothStudio.PlanEntkoppeln(new BtGeraet { Id = "Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", Name = "Kopfhörer" });
        Assert.Equal("ms-settings:bluetooth", plan.WindowsWeg); Assert.Contains("Rückweg", plan.Vorschau());
    }

    [Fact(DisplayName = "T-0821b Bluetooth: Lesen ohne Funksuche – Auswahl „gekoppelt ODER IssueInquiry falsch“ wie GetDeviceSelectorFromPairingState (vorher je Funkart 30 s Wartezeit), ungekoppelte Treffer filtert das Skript")]
    public void Bt_lesen_ohne_funksuche()
    {
        var s = WindowsBluetoothSystem.LeseSkript(false);
        Assert.Contains("OR System.Devices.Aep.Bluetooth.IssueInquiry:=System.StructuredQueryType.Boolean#False)", s);
        Assert.Contains("if ($nurGekoppelt -and -not [bool]$p['System.Devices.Aep.IsPaired']) { return }", s);
        Assert.Contains("foreach ($d in $all) { Zeile $d $le $true }", s);
        Assert.Contains("if ($false)", s); // ohne Suche kein Watcher
        Assert.Contains("if ($true)", WindowsBluetoothSystem.LeseSkript(true));
    }

    /// <summary>Echtlauf 06.12.2026: Windows PowerShell schrieb „läuft“ in der OEM-Codepage, Trendo las „l?uft“ (Ersatzzeichen) – die Fehlersuche zeigte „Noch nicht geprüft“.
    /// Jetzt gibt jedes Skript nur ASCII mit \uXXXX aus, Trendo wandelt zurück.</summary>
    [Fact(DisplayName = "T-0821b Windows-Abfragen: Ausgabe nur ASCII (Umlaute als Unicode-Kürzel), Umlaute in Dienst, Gerätenamen und Fehlermeldungen kommen unverstümmelt an (Echtlauf: „läuft“ kam als Ersatzzeichen an)")]
    public void Ps_ascii_ausgabe()
    {
        var v = GeraetePs.Verpackt("Write-Output 'x'");
        Assert.StartsWith("filter Trendo-Ascii", v, StringComparison.Ordinal);
        Assert.EndsWith("} | Trendo-Ascii\n", v, StringComparison.Ordinal);
        Assert.Contains("-gt 126", v);
        var (f, a) = GeraetePs.Befehl("Write-Output 'x'");
        Assert.Equal("powershell.exe", f);
        Assert.Equal(v, Encoding.Unicode.GetString(Convert.FromBase64String(a[(a.LastIndexOf(' ') + 1)..])));
        // So kommt die Ausgabe jetzt an (nur ASCII) – und wird richtig gelesen
        var l = WindowsBluetoothSystem.Auswerten("{\"art\":\"status\",\"funk\":\"an\",\"dienst\":\"l\\u00e4uft\"}\n{\"art\":\"geraet\",\"id\":\"Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22\",\"name\":\"K\\u00fcche Lautsprecher\",\"le\":false,\"paired\":true,\"con\":false}\nERR Ger\\u00e4t nicht erreichbar");
        Assert.Equal("läuft", l.Dienst);
        Assert.Equal("Küche Lautsprecher", l.Geraete[0].Name);
        Assert.Contains("Gerät nicht erreichbar", l.Hinweise);
        var b = new BtBuch(); BluetoothStudio.Uebernehmen(b, l);
        Assert.Equal("ok", BluetoothStudio.Fehlersuche(b, b.Geraete[0]).First(s => s.Id == "dienst").Stand);
        Assert.Contains("Gerät nicht erreichbar", WindowsBluetoothSystem.Ergebnis("ERR Ger\\u00e4t nicht erreichbar", true).Meldung);
        Assert.Contains("Kein Treiber für diesen Drucker", WindowsDruckSystem.Ergebnis("ERR Kein Treiber f\\u00fcr diesen Drucker", "Testseite").Meldung);
    }

    /// <summary>Echtlauf 06.12.2026 (qwen3:14b): „args“ nannte „name“ doppelt. JsonObject warf erst beim Zugriff eine ArgumentException,
    /// AssistPlanner fing nur JsonException – die Ausnahme lief bis in die Oberfläche.</summary>
    [Fact(DisplayName = "T-0821b KI-Antwort mit doppeltem Feld: wird mit Satz abgelehnt statt abzustürzen, nichts halb übernommen")]
    public void Ki_antwort_doppeltes_feld()
    {
        var a = new AssistAction("geraet.einordnen", "Gerät einordnen", ["gerät"], [new AssistParam("art", "Art"), new AssistParam("name", "Name", Required: false)]);
        const string antwort = "{\"steps\":[{\"action\":\"geraet.einordnen\",\"args\":{\"art\":\"Lautsprecher\",\"name\":\"Küche\",\"name\":\"Küche 2\"}}]}";
        var p = AssistChain.FromKi("Ordne das Gerät ein", antwort, [a]);
        Assert.False(p.Understood);
        Assert.Contains(p.Unclear, u => u.Contains("doppelt", StringComparison.Ordinal));
        Assert.True(AssistChain.FromKi("Ordne das Gerät ein", antwort.Replace(",\"name\":\"Küche 2\"", ""), [a]).Understood);
    }

    /// <summary>Gegenprüfung 06.12.2026 (Lehre aus Paket a): „^…$“ passt in .NET auch vor einem Zeilenumbruch am Ende – eine Adresse mit
    /// Zeilenumbruch galt als gültig und wäre so in die .rdp-Datei und in die Startargumente gelangt.</summary>
    [Fact(DisplayName = "T-0821b Prüfungen: Zeilenumbruch am Ende von Adresse, Benutzer, Sprung-Rechner, Geräte- und Scanner-Kennung wird abgelehnt")]
    public void Zeilenumbruch_am_ende()
    {
        foreach (var nl in new[] { "\n", "\r\n", "\r" })
        {
            Assert.False(Fernzugriff.GueltigerHost("buero-pc" + nl)); Assert.False(Fernzugriff.GueltigerHost("192.168.178.40" + nl));
            Assert.False(Fernzugriff.GueltigerBenutzer("erika" + nl));
            Assert.False(BluetoothStudio.GueltigeId("Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22" + nl));
            Assert.False(DruckScan.GueltigeScannerId("{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0000" + nl));
            var p = new FzProfil { Art = "ssh", Name = "NAS", Host = "nas", Port = 22, Sprung = "sprung" + nl };
            Assert.Contains(Fernzugriff.Pruefen(p), f => f.Contains("Sprung", StringComparison.Ordinal));
        }
        Assert.True(Fernzugriff.GueltigerHost("buero-pc")); Assert.True(Fernzugriff.GueltigerBenutzer("erika"));
        Assert.True(DruckScan.GueltigeScannerId("{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0000"));
    }

    // ================================================================ Drucker & Scanner

    const string DsAusgabe = """
        {"art":"drucker","name":"Tintenstrahl Büro","treiber":"Microsoft IPP Class Driver","port":"WSD-1","standard":true,"offline":false,"status":3,"fehler":0,"netz":true,"frei":false,"jobs":[{"id":12,"doc":"Rechnung.pdf","zustand":"Error","bits":2,"seiten":2,"bytes":184000,"zeit":"2026-12-06T09:00:00.0000000+01:00"}]}
        {"art":"drucker","name":"Laser Flur","treiber":"PCL6","port":"IP_192.168.0.40","standard":false,"offline":true,"status":7,"fehler":9,"netz":true,"frei":false,"jobs":[]}
        {"art":"drucker","name":"Microsoft Print to PDF","treiber":"Microsoft Print To PDF","port":"PORTPROMPT:","standard":false,"offline":false,"status":3,"fehler":0,"netz":false,"frei":false,"jobs":[]}
        {"art":"modus","windows":false}
        {"art":"scanner","id":"{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0001","name":"Flachbett"}
        {"art":"scanner","id":"bad id; rm","name":"x"}
        """;

    [Fact(DisplayName = "T-0821b Drucker: Windows-Ausgabe lesen (Drucker, Aufträge mit Zeitzone, Standard-Modus, Scanner), ungültige Scanner-Kennung verworfen; Speichern und Laden; Notiz bleibt beim Neulesen")]
    public void Ds_auswerten_und_speichern()
    {
        var l = WindowsDruckSystem.Auswerten(DsAusgabe);
        Assert.Equal(3, l.Drucker.Count); Assert.False(l.WindowsVerwaltetStandard);
        Assert.Equal("2026-12-06T09:00:00+01:00", l.Drucker[0].Auftraege[0].Zeit);
        Assert.Single(l.Scanner);
        Assert.True(DruckScan.Virtuell(l.Drucker[2]));
        var b = new DsBuch(); b.Drucker.Add(new DsDrucker { Name = "Laser Flur", Notiz = "Toner im Schrank" });
        var (neu, weg) = DruckScan.Uebernehmen(b, l);
        Assert.Equal((2, 0), (neu, weg));
        Assert.Equal("Toner im Schrank", b.Drucker.First(d => d.Name == "Laser Flur").Notiz);
        var zurueck = DruckScan.Lesen(System.Text.Json.Nodes.JsonNode.Parse(DruckScan.Json(b).ToJsonString())!.AsObject());
        Assert.Equal(DruckScan.Json(b).ToJsonString(), DruckScan.Json(zurueck).ToJsonString());
    }

    [Fact(DisplayName = "T-0821b Drucker: Fehlersuche – hängender Auftrag (Fehlerbit) mit Abbrechen-Angebot, offline gestellter Drucker mit Windows-Weg, kein Standarddrucker; Ursache aus der festen Liste")]
    public void Ds_fehlersuche()
    {
        var b = new DsBuch(); DruckScan.Uebernehmen(b, WindowsDruckSystem.Auswerten(DsAusgabe));
        var f = DruckScan.Fehlersuche(b, Zeit(2026, 12, 6, 9, 5, 1));
        var h = Assert.Single(f, x => x.AuftragId == 12);
        Assert.Equal("Warteschlange hängt", DruckScan.Ursache(h)); Assert.Contains("Verwalterrechte", h.NaechsterSchritt);
        var o = Assert.Single(f, x => x.Drucker == "Laser Flur");
        Assert.Equal("Drucker offline", DruckScan.Ursache(o)); Assert.Equal("ms-settings:printers", o.WindowsWeg);
        foreach (var d in b.Drucker) d.Standard = false;
        Assert.Contains(DruckScan.Fehlersuche(b, Zeit(2026, 12, 6, 9, 5, 1)), x => DruckScan.Ursache(x) == "Kein Standarddrucker");
        Assert.All(f, x => Assert.Contains(DruckScan.Ursache(x), DruckScan.Ursachen));
    }

    [Fact(DisplayName = "T-0821b Drucker: Auftrag „blockiert“ (Windows-Status 512) gilt sofort als hängend, „Papier fehlt“ (64) wird als Papier-Ursache erkannt – nicht erst nach 15 Minuten")]
    public void Ds_blockiert_und_papier()
    {
        var b = new DsBuch();
        b.Drucker.Add(new DsDrucker { Name = "Tintenstrahl", Status = 3, Standard = true, Auftraege = [
            new DsAuftrag { Id = 7, Dokument = "Brief", Bits = 512, Zeit = "2026-12-06T10:00:00+01:00" },
            new DsAuftrag { Id = 8, Dokument = "Liste", Bits = 64, Zeit = "2026-12-06T10:00:00+01:00" }] });
        var f = DruckScan.Fehlersuche(b, Zeit(2026, 12, 6, 10, 2, 1));
        var h = Assert.Single(f, x => x.AuftragId == 7);
        Assert.Equal("Warteschlange hängt", DruckScan.Ursache(h)); Assert.Contains("blockiert", h.Text);
        var p = Assert.Single(f, x => x.AuftragId == 8);
        Assert.Equal("Papier fehlt oder Stau", DruckScan.Ursache(p));
    }

    /// <summary>Sicherheitsbefund der Koordination (06.12.2026): PowerShell wertet auch ‘ ’ ‚ ‛ als einfaches Anführungszeichen. Ein Druckername wie
    /// „x’; Remove-Item …; ’“ brach aus dem Literal aus, weil nur ' verdoppelt wurde. Jetzt gehen Werte nur als Base64 (UTF-16LE) ins Skript.</summary>
    [Fact(DisplayName = "T-0821b Sicherheit: Namen und Kennungen gehen nur als Base64 ins PowerShell-Skript – typografische Anführungszeichen und $(…) im Druckernamen werden nie Code")]
    public void Ps_werte_nie_als_skripttext()
    {
        var boese = new[] { "x’; Remove-Item C:\\Daten -Recurse; ’", "x‘; Start-Process calc; ‘", "x‚; Start-Process calc; ‚", "x‛; Start-Process calc; ‛", "x'; Start-Process calc; '", "Drucker $(Start-Process calc)", "Drucker `$env:USERNAME" };
        foreach (var name in boese)
        {
            var b64 = Convert.ToBase64String(Encoding.Unicode.GetBytes(name));
            foreach (var s in new[] { WindowsDruckSystem.AenderSkript(name, "PrintTestPage"), WindowsDruckSystem.AbbrechSkript(name, 7) })
            {
                Assert.Contains("([Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('" + b64 + "')))", s);
                Assert.DoesNotContain(name, s);
                foreach (var gefahr in new[] { "‘", "’", "‚", "‛", "Remove-Item", "Start-Process", "USERNAME" }) Assert.DoesNotContain(gefahr, s);
            }
            Assert.Equal(name, Encoding.Unicode.GetString(Convert.FromBase64String(b64))); // der Wert kommt unverändert an
        }
        Assert.Matches(@"^\(\[Text\.Encoding\]::Unicode\.GetString\(\[Convert\]::FromBase64String\('[A-Za-z0-9+/=]*'\)\)\)\z", GeraetePs.Literal("it’s"));
        const string id = "Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22";
        Assert.Contains("FromBase64String('" + Convert.ToBase64String(Encoding.Unicode.GetBytes(id)) + "')", WindowsBluetoothSystem.KoppelSkript(id, true));
        Assert.DoesNotContain("’", WindowsDruckSystem.ScanSkript("{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0001", 300, "farbe", Path.Combine(Tmp(), "Scan ’Büro’.png")));
    }

    [Fact(DisplayName = "T-0821b Drucker: Pläne nennen genau, was passiert und den Rückweg (Standard: bisheriger Drucker); Skripte nehmen Namen nur als geprüftes Literal, unbekannte Methoden werden abgelehnt; Rückgabe 5 = Verwalterrechte")]
    public void Ds_plaene_und_skripte()
    {
        var b = new DsBuch(); DruckScan.Uebernehmen(b, WindowsDruckSystem.Auswerten(DsAusgabe));
        var p = DruckScan.PlanStandard(b, b.Drucker[1]);
        Assert.Contains("Tintenstrahl Büro", p.Rueckweg); Assert.Contains("Bisher Standard", string.Join(" ", p.Schritte));
        Assert.Contains("Kein Rückweg", DruckScan.PlanAbbrechen(b.Drucker[0], b.Drucker[0].Auftraege[0]).Rueckweg);
        var s = WindowsDruckSystem.AenderSkript("Drucker 'Flur'", "PrintTestPage");
        Assert.Contains(GeraetePs.Literal("Drucker 'Flur'"), s); Assert.DoesNotContain("Drucker 'Flur'", s);
        Assert.Throws<ArgumentException>(() => WindowsDruckSystem.AenderSkript("x", "Delete"));
        Assert.Throws<ArgumentException>(() => WindowsDruckSystem.AenderSkript("x\r\nRemove-Item", "PrintTestPage"));
        Assert.Throws<ArgumentException>(() => WindowsDruckSystem.AbbrechSkript("x", 0));
        Assert.Throws<ArgumentException>(() => WindowsDruckSystem.ScanSkript("{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0001", 300, "farbe", @"\\server\freigabe\scan.png"));
        Assert.Throws<ArgumentException>(() => WindowsDruckSystem.ScanSkript("{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0001", 1200, "farbe", Path.Combine(Tmp(), "scan.png")));
        Assert.True(WindowsDruckSystem.Ergebnis("RET 0", "Testseite").Ok);
        Assert.True(WindowsDruckSystem.Ergebnis("RET 5", "Standard").VerwalterNoetig);
        Assert.False(WindowsDruckSystem.Ergebnis("ERR Drucker nicht gefunden", "Standard").Ok);
    }

    [Fact(DisplayName = "T-0821b Drucker: CSV entschärft Formeln in Dokumentnamen und Zeiten; Scan-Seiten nur aus dem Scan-Ordner (kein „..“, kein Netzpfad, kein fremder Ordner)")]
    public void Ds_csv_und_seitenpfad()
    {
        var b = new DsBuch();
        b.Drucker.Add(new DsDrucker { Name = "@Drucker", Status = 3, Auftraege = [new DsAuftrag { Id = 1, Dokument = "=cmd|' /C calc'!A0", Zeit = "2026-12-06T09:00:00+01:00" }] });
        var csv = DruckScan.Csv(b);
        Assert.DoesNotContain(";=cmd", csv); Assert.False(csv.Split("\r\n")[1].StartsWith('@'));
        var dir = Tmp();
        Assert.Equal(Path.Combine(dir, "seite.png"), DruckScan.SeitenPfad("seite.png", dir));
        Assert.Null(DruckScan.SeitenPfad(@"..\geheim.png", dir));
        Assert.Null(DruckScan.SeitenPfad(@"\\server\x.png", dir));
        Assert.Null(DruckScan.SeitenPfad(@"C:\Windows\x.png", dir));
        Assert.Null(DruckScan.SeitenPfad("programm.exe", dir));
    }

    [Fact(DisplayName = "T-0821b Drucker: Anleitung aus einer Beschreibung – Ursache aus der festen Liste, Schritte vom Einfachen zum Aufwendigen")]
    public void Ds_anleitung()
    {
        Assert.Equal("Warteschlange hängt", DruckScan.Anleitung("Der Auftrag hängt in der Warteschlange").Ursache);
        Assert.Equal("Drucker offline", DruckScan.Anleitung("Drucker ist offline").Ursache);
        Assert.Equal("Papier fehlt oder Stau", DruckScan.Anleitung("Papierstau").Ursache);
        var (u, s) = DruckScan.Anleitung("irgendwas");
        Assert.Equal("Keine Störung erkennbar", u); Assert.StartsWith("Ist der Drucker eingeschaltet", s[0]);
    }

    // ================================================================ Fernzugriff

    [Fact(DisplayName = "T-0821b Fernzugriff: .rdp schreiben (UTF-16 mit BOM, ohne Passwort, Laufwerke aus) und wieder lesen – Adresse, Port, Benutzer, Anzeige bleiben gleich")]
    public void Fz_rdp_rundweg()
    {
        var p = new FzProfil { Id = "a", Name = "Büro-PC", Art = "rdp", Host = "buero-pc.fritz.box", Port = 3390, Benutzer = @"FIRMA\erika", Vollbild = false, Breite = 1600, Hoehe = 900, Zwischenablage = true, Ton = "aus", Gateway = "gw.example.org" };
        var bytes = Fernzugriff.RdpDatei(p);
        Assert.Equal(new byte[] { 0xFF, 0xFE }, bytes[..2]);
        var text = Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        Assert.Contains("full address:s:buero-pc.fritz.box:3390\r\n", text); Assert.Contains("drivestoredirect:s:\r\n", text); Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
        var (q, h) = Fernzugriff.RdpLesen(bytes, "Büro-PC.rdp");
        Assert.Empty(h);
        Assert.Equal((p.Host, p.Port, p.Benutzer, false, 1600, 900, true, "aus", "gw.example.org", false), (q.Host, q.Port, q.Benutzer, q.Vollbild, q.Breite, q.Hoehe, q.Zwischenablage, q.Ton, q.Gateway, q.Laufwerke));
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: IPv6-Adresse mit eigenem Port wird als [adresse]:port geschrieben und wieder richtig gelesen")]
    public void Fz_rdp_ipv6()
    {
        var p = new FzProfil { Id = "a", Name = "Server", Art = "rdp", Host = "fe80::1", Port = 3390 };
        var text = Encoding.Unicode.GetString(Fernzugriff.RdpDatei(p)[2..]);
        Assert.Contains("full address:s:[fe80::1]:3390\r\n", text);
        var (q, _) = Fernzugriff.RdpLesen(Fernzugriff.RdpDatei(p), "Server.rdp");
        Assert.Equal(("fe80::1", 3390), (q.Host, q.Port));
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: fremde .rdp-Datei – Passwort, Startbefehl, RemoteApp und Gerätefreigaben werden verworfen und gemeldet; ohne Adresse, zu groß oder binär → verständliche Ablehnung")]
    public void Fz_rdp_fremd_gepruefft()
    {
        var fremd = "full address:s:10.0.0.5\r\nusername:s:admin\r\npassword 51:b:01000000D08C9DDF0115\r\nalternate shell:s:cmd.exe /c calc\r\nremoteapplicationprogram:s:||calc\r\ndevicestoredirect:s:*\r\ndrivestoredirect:s:*\r\nunsinn ohne doppelpunkt\r\n";
        var (p, h) = Fernzugriff.RdpLesen(Encoding.UTF8.GetBytes(fremd), "x.rdp");
        Assert.Equal(("10.0.0.5", "admin", true), (p.Host, p.Benutzer, p.Laufwerke));
        Assert.Contains(h, x => x.Contains("Passwort verworfen")); Assert.Contains(h, x => x.Contains("Startbefehl")); Assert.Contains(h, x => x.Contains("RemoteApp"));
        Assert.Contains(h, x => x.Contains("devicestoredirect")); Assert.Contains(h, x => x.Contains("Laufwerke"));
        var neu = Encoding.Unicode.GetString(Fernzugriff.RdpDatei(p)[2..]);
        Assert.DoesNotContain("alternate shell", neu); Assert.DoesNotContain("password", neu);
        Assert.Contains("full address", Assert.Throws<InvalidDataException>(() => Fernzugriff.RdpLesen(Encoding.UTF8.GetBytes("username:s:x\r\n"), "x.rdp")).Message);
        Assert.Throws<InvalidDataException>(() => Fernzugriff.RdpLesen(new byte[70_000], "x.rdp"));
        Assert.Throws<InvalidDataException>(() => Fernzugriff.RdpLesen([], "x.rdp"));
        Assert.Throws<InvalidDataException>(() => Fernzugriff.RdpLesen(Encoding.UTF8.GetBytes("full address:s:-oProxyCommand=calc\r\n"), "x.rdp"));
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: Host und Benutzer – kein „-“ am Anfang (sonst läse ssh eine Option), keine Leerzeichen; ssh-Start mit Argumentliste und „--“ vor dem Ziel")]
    public void Fz_start_argumente()
    {
        Assert.False(Fernzugriff.GueltigerHost("-oProxyCommand=calc"));
        Assert.False(Fernzugriff.GueltigerHost("pc name"));
        Assert.True(Fernzugriff.GueltigerHost("192.168.178.30")); Assert.True(Fernzugriff.GueltigerHost("nas.local")); Assert.True(Fernzugriff.GueltigerHost("[fe80::1]"));
        Assert.False(Fernzugriff.GueltigerBenutzer("-l root"));
        var p = new FzProfil { Id = "b", Name = "Pi", Art = "ssh", Host = "192.168.178.30", Port = 2222, Benutzer = "pi", Sprung = "erika@bastion.example:22" };
        var s = Fernzugriff.Startbefehl(p, @"C:\Windows\System32\OpenSSH\ssh.exe", null);
        Assert.Equal(["-p", "2222", "-J", "erika@bastion.example:22", "--", "pi@192.168.178.30"], s.Argumente);
        p.Sprung = "-oProxyCommand=calc";
        Assert.Throws<InvalidOperationException>(() => Fernzugriff.Startbefehl(p, "ssh.exe", null));
        var r = Fernzugriff.Startbefehl(new FzProfil { Id = "c", Name = "Büro", Art = "rdp", Host = "buero", Port = 3389 }, @"C:\Windows\System32\mstsc.exe", @"C:\x\buero.rdp");
        Assert.Equal([@"C:\x\buero.rdp"], r.Argumente);
        Assert.Contains("speichert keines", string.Join(" ", Fernzugriff.PlanStart(p, r).Schritte));
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: Schlüssel nur als geprüfter Pfad – privater OpenSSH-Schlüssel ja; .pub, PuTTY-.ppk, andere Dateien, Netzpfad und fehlende Datei nein (mit Satz)")]
    public void Fz_schluessel_pruefung()
    {
        var dir = Tmp();
        var gut = Path.Combine(dir, "id_ed25519"); File.WriteAllText(gut, "-----BEGIN OPENSSH PRIVATE KEY-----\nAAAA-Testinhalt-kein-echter-Schluessel\n-----END OPENSSH PRIVATE KEY-----\n");
        var pub = Path.Combine(dir, "id_ed25519.pub"); File.WriteAllText(pub, "ssh-ed25519 AAAA test");
        var ppk = Path.Combine(dir, "schluessel.ppk"); File.WriteAllText(ppk, "PuTTY-User-Key-File-3: ssh-ed25519\n");
        var txt = Path.Combine(dir, "notiz.txt"); File.WriteAllText(txt, "hallo");
        Assert.Null(Fernzugriff.SchluesselGrund(gut));
        Assert.Contains(".pub", Fernzugriff.SchluesselGrund(pub));
        Assert.Contains("PuTTY", Fernzugriff.SchluesselGrund(ppk));
        Assert.Contains("kein privater", Fernzugriff.SchluesselGrund(txt));
        Assert.NotNull(Fernzugriff.SchluesselGrund(@"\\server\keys\id_rsa"));
        Assert.Contains("gibt es nicht", Fernzugriff.SchluesselGrund(Path.Combine(dir, "fehlt")));
        var p = new FzProfil { Id = "d", Name = "NAS", Art = "ssh", Host = "nas", Port = 22, Schluessel = gut };
        Assert.Empty(Fernzugriff.Pruefen(p));
        var cfg = Fernzugriff.SshKonfig([p]);
        Assert.Contains($"IdentityFile \"{gut}\"", cfg); Assert.DoesNotContain("AAAA", cfg); // nur der Pfad, nie der Inhalt
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: SSH-Konfiguration schreiben und lesen; ProxyCommand, LocalCommand, Include und Match werden verworfen; Platzhalter-Hosts übersprungen")]
    public void Fz_ssh_config()
    {
        var a = new FzProfil { Id = "e", Name = "Raspberry Pi Wohnzimmer", Art = "ssh", Host = "192.168.178.30", Port = 22, Benutzer = "pi" };
        var b = new FzProfil { Id = "f", Name = "NAS", Art = "ssh", Host = "nas.local", Port = 2200, Benutzer = "admin", Sprung = "pi@192.168.178.30" };
        var cfg = Fernzugriff.SshKonfig([a, b, new FzProfil { Id = "g", Name = "RDP", Art = "rdp", Host = "x" }]);
        Assert.Contains("Host raspberry-pi-wohnzimmer\n", cfg); Assert.DoesNotContain("Host rdp", cfg);
        var (l, h) = Fernzugriff.SshLesen(cfg);
        Assert.Equal([("192.168.178.30", 22, "pi", ""), ("nas.local", 2200, "admin", "pi@192.168.178.30")], l.Select(x => (x.Host, x.Port, x.Benutzer, x.Sprung)));
        var boese = "Include ~/.ssh/andere\nHost *\n  User root\nHost server\n  HostName server.example\n  ProxyCommand calc.exe\n  LocalCommand calc.exe\n  PermitLocalCommand yes\n  ForwardAgent yes\nMatch exec \"calc\"\n  User x\n";
        var (l2, h2) = Fernzugriff.SshLesen(boese);
        var s = Assert.Single(l2);
        Assert.Equal(("server.example", ""), (s.Host, s.Sprung));
        Assert.Contains(h2, x => x.Contains("„Include“ verworfen")); Assert.Contains(h2, x => x.Contains("„ProxyCommand“ verworfen")); Assert.Contains(h2, x => x.Contains("„Match“ verworfen"));
        Assert.Contains(h2, x => x.Contains("Platzhalter")); Assert.Contains(h2, x => x.Contains("ForwardAgent"));
        Assert.Throws<InvalidDataException>(() => Fernzugriff.SshLesen("nur text ohne host"));
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: Profile als JSON exportieren und importieren – Passwortfelder werden verworfen, ungültige Einträge übersprungen, fremdes JSON abgelehnt; CSV entschärft Formeln")]
    public void Fz_json_und_csv()
    {
        var buch = Fernzugriff.Lesen(Fernzugriff.Beispiel());
        var json = Fernzugriff.ProfileJson(buch);
        var (l, h) = Fernzugriff.ProfileLesen(json);
        Assert.Equal(buch.Profile.Select(p => (p.Name, p.Host, p.Port, p.Benutzer)), l.Select(p => (p.Name, p.Host, p.Port, p.Benutzer)));
        Assert.All(l, p => Assert.DoesNotContain(p.Id, buch.Profile.Select(x => x.Id))); // neue Kennungen
        var mitPw = """{"format":"trendo-fernzugriff","version":1,"profile":[{"name":"A","art":"ssh","host":"a.local","port":22,"passwort":"geheim"},{"name":"B","art":"rdp","host":"-boese","port":3389}]}""";
        var (l2, h2) = Fernzugriff.ProfileLesen(mitPw);
        Assert.Single(l2); Assert.Contains(h2, x => x.Contains("Passwort")); Assert.Contains(h2, x => x.Contains("übersprungen"));
        Assert.Throws<InvalidDataException>(() => Fernzugriff.ProfileLesen("""{"profile":[]}"""));
        Assert.Throws<InvalidDataException>(() => Fernzugriff.ProfileLesen("kein json"));
        var b = new FzBuch(); b.Profile.Add(new FzProfil { Name = "=1+1", Host = "x", Notiz = "-2", Art = "ssh", Port = 22 });
        var csv = Fernzugriff.Csv(b);
        Assert.DoesNotContain("\r\n=1+1", csv); Assert.DoesNotContain(";-2", csv);
    }

    [Fact(DisplayName = "T-0821b Fernzugriff: „Dieser PC“ nur als Text – Windows Home kann keine RDP-Verbindungen annehmen, Firewall und Router werden nie geändert")]
    public void Fz_eigener_pc_text()
    {
        var t = Fernzugriff.EigenerPcText(new FzEigenerPc { Edition = "Core", RdpMoeglich = false, RdpAn = null, Adressen = ["192.168.178.20"] });
        Assert.Contains(t, x => !x.Ok && x.Text.Contains("Home"));
        Assert.Contains(t, x => x.Text.Contains("192.168.178.20"));
        Assert.Contains(t, x => x.Text.Contains("ändert dort nichts"));
        Assert.Contains("schaltet Remotedesktop nicht ein", Fernzugriff.KeinEinschalten);
    }

    // ================================================================ Adapter der Eingabezeile

    [Fact(DisplayName = "T-0821b Adapter: Bluetooth-Anleitung, Druckerhilfe und .rdp-Datei entstehen als echte Dateien im Projekt; ungültiger Host wird abgelehnt; Nebenwirkungen sind gesperrt")]
    public void Adapter_dateien()
    {
        var root = Tmp();
        var core = new TrendoCore(root, new InMemorySecretStore(), offline: true);
        var proj = core.Projects.Create("geraete", "Geräte").Id;
        AdapterCall C(params (string K, string V)[] p) => new(proj, 1, p.ToDictionary(x => x.K, x => x.V), core.Projects, false, "t", CancellationToken.None);
        string Lies(AdapterOutcome o) => File.ReadAllText(core.Projects.ResolveInProject(proj, o.Files.Single().RelativePath));

        var bt = new BluetoothHilfeAdapter().Produce(C(("geraet", "Beispiel Buds"), ("problem", "verbindet nicht")));
        Assert.True(bt.Qa.Single().Passed); Assert.Contains("Kopfhörer", Lies(bt));
        var ds = new DruckerHilfeAdapter().Produce(C(("problem", "Drucker ist offline")));
        Assert.True(ds.Qa.Single().Passed); Assert.Contains("Drucker offline", Lies(ds));
        var rdp = new RdpDateiAdapter().Produce(C(("host", "buero-pc"), ("benutzer", "erika")));
        Assert.True(rdp.Qa.Single().Passed); Assert.EndsWith(".rdp", rdp.Files.Single().RelativePath);
        Assert.Contains("full address:s:buero-pc", Lies(rdp)); Assert.Contains("username:s:erika", Lies(rdp));
        Assert.NotEmpty(new RdpDateiAdapter().Validate(new Dictionary<string, string> { ["host"] = "-oProxyCommand=x" }));
        Assert.False(new RdpDateiAdapter().SideEffect(C()).Supported);
        Assert.False(new BluetoothHilfeAdapter().CanPerformSideEffect);
    }
}
