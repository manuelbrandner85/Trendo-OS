using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Geraete;

/// <summary>Eine gespeicherte Verbindung zu einem eigenen Gerät. Passwörter gibt es hier nicht – weder Feld noch Datei; SSH-Schlüssel nur als geprüfter Pfad.</summary>
public sealed class FzProfil
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>„rdp“ (Remotedesktop) oder „ssh“.</summary>
    public string Art { get; set; } = "rdp";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 3389;
    public string Benutzer { get; set; } = "";
    public string Gruppe { get; set; } = "";
    public string Notiz { get; set; } = "";
    // RDP
    public bool Vollbild { get; set; } = true;
    public int Breite { get; set; } = 1920;
    public int Hoehe { get; set; } = 1080;
    public bool MehrereMonitore { get; set; }
    public bool Zwischenablage { get; set; } = true;
    /// <summary>Eigene Laufwerke im Fernrechner zeigen – aus Sicherheitsgründen standardmäßig aus.</summary>
    public bool Laufwerke { get; set; }
    public bool Drucker { get; set; }
    /// <summary>Ton: „hier“, „dort“, „aus“.</summary>
    public string Ton { get; set; } = "hier";
    public string Gateway { get; set; } = "";
    // SSH
    public string Schluessel { get; set; } = "";
    public string Sprung { get; set; } = "";
    // Prüfung
    public string Geprueft { get; set; } = "";
    public string Erreichbar { get; set; } = "";
}

public sealed class FzBuch
{
    public List<FzProfil> Profile { get; set; } = [];
    public List<GeraeteEintrag> Protokoll { get; set; } = [];
    /// <summary>Letzte Prüfung des eigenen PCs (nur Anzeige).</summary>
    public FzEigenerPc? EigenerPc { get; set; }
}

/// <summary>Was Trendo über die Erreichbarkeit dieses PCs liest – nur lesen, nie ändern.</summary>
public sealed class FzEigenerPc
{
    public string Zeit { get; set; } = "";
    /// <summary>Windows-Ausgabe („Professional“, „Core“ = Home …).</summary>
    public string Edition { get; set; } = "";
    /// <summary>Kann diese Windows-Ausgabe Remotedesktop-Verbindungen annehmen (nicht Home)?</summary>
    public bool RdpMoeglich { get; set; }
    /// <summary>Ist Remotedesktop in Windows eingeschaltet (fDenyTSConnections = 0)?</summary>
    public bool? RdpAn { get; set; }
    public bool RdpLauscht { get; set; }
    public bool SshDienst { get; set; }
    public bool SshLauscht { get; set; }
    public List<string> Adressen { get; set; } = [];
    public string RechnerName { get; set; } = "";
}

/// <summary>Ergebnis einer Verbindungsprobe (TCP auf Host und Port).</summary>
public sealed record FzTest(bool Erreichbar, string Meldung, int? Millisekunden);

/// <summary>Was gestartet werden soll: Programm (fester Windows-Pfad) und Argumente (einzeln, keine Kommandozeile).</summary>
public sealed record FzStart(string Programm, IReadOnlyList<string> Argumente, string Beschreibung);

/// <summary>Systemschicht Fernzugriff: lesen (eigener PC, Verbindungsprobe) und den Windows-eigenen Client starten. Keine Freigaben, keine Firewall.</summary>
public interface IFernSystem
{
    Task<FzEigenerPc> EigenerPcAsync(CancellationToken ct = default);
    Task<FzTest> TestenAsync(string host, int port, CancellationToken ct = default);
    /// <summary>Den Windows-Client starten (mstsc bzw. ssh) – nur nach Klick der Person.</summary>
    SysErgebnis Starten(FzStart start);
    /// <summary>Wo liegt der Windows-Client? null = nicht vorhanden.</summary>
    string? Client(string art);
}

/// <summary>STUDIO-REMOTE-01 „Fernzugriff“: Verbindungen zu eigenen Geräten verwalten – RDP-Profile als .rdp-Datei, SSH-Profile ohne Passwörter
/// (Schlüssel nur als Pfad mit Prüfung), Start mit dem Windows-eigenen Client nach Klick, Erreichbarkeit dieses PCs nur anzeigen, Import/Export
/// (.rdp, OpenSSH-Konfiguration, Trendo-JSON). Kein Einschalten von Remotedesktop, keine Portfreigabe, keine Firewall-Regel, keine Fremdsoftware.
/// Vorbild der Bedienung (Clean-Room): Remote Desktop Manager / Termius (Profil-Liste mit Gruppen, Detailbereich, Verbinden-Knopf).</summary>
public static class Fernzugriff
{
    public const string KeinEinschalten = "Trendo schaltet Remotedesktop nicht ein, gibt keine Ports frei und legt keine Firewall-Regeln an. Das geht nur in den Windows-Einstellungen unter „System ▸ Remotedesktop“ (Windows Pro) – dort siehst du auch, was es bedeutet.";
    public static readonly string[] Arten = ["rdp", "ssh"];
    public const int MaxRdpBytes = 64 * 1024, MaxSshBytes = 256 * 1024;

    public static JsonObject Neu() => GeraeteJson.To(new FzBuch());
    /// <summary>T-0821i Nachtrag (Befund 2, weitere Kennungen): ungültige Kennungen der Verbindungen werden beim Laden ersetzt (<see cref="DokumentIds.Sicher"/>).</summary>
    public static FzBuch Lesen(JsonObject d)
    {
        var b = GeraeteJson.From<FzBuch>(d);
        foreach (var p in b.Profile) p.Id = DokumentIds.Sicher(p.Id);
        return b;
    }
    public static JsonObject Json(FzBuch b) => GeraeteJson.To(b);

    public static int Standardport(string art) => art == "ssh" ? 22 : 3389;

    /// <summary>Hostname, IPv4 oder IPv6 – kein Leerzeichen, kein führender Bindestrich (sonst läse ssh es als Option).</summary>
    public static bool GueltigerHost(string h) => h.Length is > 0 and <= 253 && !h.StartsWith('-') && !h.Any(char.IsControl) &&
        (Regex.IsMatch(h, @"^[A-Za-z0-9](?:[A-Za-z0-9\-_.]*[A-Za-z0-9])?\z") || IPAddress.TryParse(h.Trim('[', ']'), out _));
    /// <summary>Benutzername: Buchstaben, Ziffern, . _ - @ und \ (Domäne\Name bei RDP); kein führender Bindestrich.</summary>
    public static bool GueltigerBenutzer(string u) => u.Length == 0 || u.Length <= 104 && !u.StartsWith('-') && Regex.IsMatch(u, @"^[\p{L}0-9._@\\\- ]+\z") && !u.EndsWith(' ');

    /// <summary>Profil prüfen – Liste von Sätzen; leer = in Ordnung.</summary>
    public static List<string> Pruefen(FzProfil p)
    {
        var l = new List<string>();
        if (p.Name.Trim().Length == 0) l.Add("Name fehlt.");
        if (!Arten.Contains(p.Art)) l.Add("Art muss Remotedesktop oder SSH sein.");
        if (!GueltigerHost(p.Host)) l.Add("Adresse ungültig – Rechnername oder IP-Adresse, ohne Leerzeichen.");
        if (p.Port is < 1 or > 65535) l.Add("Port muss zwischen 1 und 65535 liegen.");
        if (!GueltigerBenutzer(p.Benutzer)) l.Add("Benutzername enthält ungültige Zeichen.");
        if (p.Art == "ssh" && p.Sprung.Length > 0 && !Regex.IsMatch(p.Sprung, @"^(?!-)[A-Za-z0-9._@\-]+(:\d{1,5})?\z")) l.Add("Sprung-Rechner ungültig (z. B. „benutzer@bastion.example:22“).");
        if (p.Art == "rdp" && p.Gateway.Length > 0 && !GueltigerHost(p.Gateway)) l.Add("Gateway-Adresse ungültig.");
        if (p.Art == "rdp" && !p.Vollbild && (p.Breite is < 640 or > 7680 || p.Hoehe is < 480 or > 4320)) l.Add("Fenstergröße: 640×480 bis 7680×4320.");
        if (p.Art == "ssh" && p.Schluessel.Length > 0 && SchluesselGrund(p.Schluessel) is { } g) l.Add("Schlüssel: " + g);
        return l;
    }

    /// <summary>Schlüsselpfad prüfen: lokale Datei (kein Netz-/Gerätepfad, kein „..“), existiert, kein öffentlicher Schlüssel (.pub), Kopfzeile eines privaten
    /// OpenSSH-/PEM-Schlüssels. Der Inhalt wird nie gespeichert oder angezeigt; gelesen werden nur die ersten Zeichen. null = in Ordnung.</summary>
    public static string? SchluesselGrund(string pfad)
    {
        var p = (pfad ?? "").Trim().Trim('"');
        if (p.StartsWith("~", StringComparison.Ordinal)) p = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + p[1..];
        if (SichererPfad.Grund(p, null, out var voll) is { } g) return g;
        if (voll.EndsWith(".pub", StringComparison.OrdinalIgnoreCase)) return "Das ist der öffentliche Schlüssel (.pub). Gebraucht wird die Datei ohne „.pub“.";
        if (!File.Exists(voll)) return "Die Datei gibt es nicht.";
        if (new FileInfo(voll).Length is 0 or > 64 * 1024) return "Das ist keine Schlüsseldatei (Größe passt nicht).";
        string kopf;
        try { using var r = new StreamReader(voll, Encoding.UTF8); var buf = new char[80]; var n = r.Read(buf, 0, buf.Length); kopf = new string(buf, 0, n); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "Die Datei lässt sich nicht lesen: " + e.Message; }
        if (kopf.StartsWith("PuTTY-User-Key-File", StringComparison.Ordinal)) return "Das ist ein PuTTY-Schlüssel (.ppk). Windows-ssh braucht das OpenSSH-Format – in PuTTYgen „Conversions ▸ Export OpenSSH key“.";
        if (!Regex.IsMatch(kopf, @"^-----BEGIN (OPENSSH|RSA|EC|DSA|ENCRYPTED)? ?PRIVATE KEY-----")) return "Das ist kein privater SSH-Schlüssel.";
        return null;
    }

    public static string SchluesselVoll(string pfad)
    {
        var p = pfad.Trim().Trim('"');
        return p.StartsWith("~", StringComparison.Ordinal) ? Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + p[1..]) : Path.GetFullPath(p);
    }

    public static FzProfil NeuesProfil(FzBuch b, string art, string name = "")
    {
        var p = new FzProfil { Id = BizJson.NewId("fz"), Art = art == "ssh" ? "ssh" : "rdp", Port = Standardport(art), Name = name.Length > 0 ? name : art == "ssh" ? "Neue SSH-Verbindung" : "Neuer Remotedesktop" };
        b.Profile.Add(p);
        return p;
    }

    /// <summary>Plan fürs Verbinden – zeigt genau, was gestartet wird. Rückweg: Fenster schließen trennt die Verbindung.</summary>
    public static SysPlan PlanStart(FzProfil p, FzStart s) => new("fz-start", $"„{p.Name}“ verbinden",
        [$"Trendo startet das Windows-Programm {s.Beschreibung}.", $"Ziel: {(p.Benutzer.Length > 0 ? p.Benutzer + " @ " : "")}{p.Host}:{p.Port}.",
         p.Art == "rdp" ? "Das Passwort fragt Windows selbst ab – Trendo speichert keines." : p.Schluessel.Length > 0 ? "Anmeldung mit deinem Schlüssel; eine Passphrase fragt ssh selbst ab." : "Das Passwort fragt ssh selbst ab – Trendo speichert keines.",
         p.Art == "rdp" && p.Laufwerke ? "Achtung: Deine Laufwerke sind im Fernrechner sichtbar." : "Deine Laufwerke bleiben verborgen."],
        "Fenster schließen trennt die Verbindung. Am Fernrechner ändert Trendo nichts.", false, null, p.Id);

    // ---------------- RDP ----------------

    /// <summary>.rdp-Datei schreiben (Format von mstsc: „schlüssel:typ:wert“, UTF-16 mit BOM). Nur bekannte, harmlose Schlüssel; kein Passwort.</summary>
    public static byte[] RdpDatei(FzProfil p) => [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(RdpText(p))];

    /// <summary>Inhalt der .rdp-Datei als Text (Zeilen „schlüssel:typ:wert“, CRLF).</summary>
    public static string RdpText(FzProfil p)
    {
        if (p.Art != "rdp") throw new InvalidOperationException("Nur Remotedesktop-Profile werden als .rdp gespeichert.");
        if (Pruefen(p) is { Count: > 0 } f) throw new InvalidOperationException("Profil unvollständig: " + string.Join(" ", f));
        var sb = new StringBuilder();
        void S(string k, string v) => sb.Append(k).Append(":s:").Append(GeraeteRechte.Einzeilig(v, 300)).Append("\r\n");
        void I(string k, int v) => sb.Append(k).Append(":i:").Append(v.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        S("full address", p.Port == 3389 ? p.Host : p.Host.Contains(':') && !p.Host.StartsWith('[') ? $"[{p.Host}]:{p.Port}" : $"{p.Host}:{p.Port}"); // IPv6 mit Port nur in Klammern eindeutig
        if (p.Benutzer.Length > 0) S("username", p.Benutzer);
        I("screen mode id", p.Vollbild ? 2 : 1);
        if (!p.Vollbild) { I("desktopwidth", p.Breite); I("desktopheight", p.Hoehe); }
        I("use multimon", p.MehrereMonitore ? 1 : 0);
        I("session bpp", 32);
        I("redirectclipboard", p.Zwischenablage ? 1 : 0);
        I("redirectprinters", p.Drucker ? 1 : 0);
        S("drivestoredirect", p.Laufwerke ? "*" : "");
        I("redirectsmartcards", 0);
        I("audiomode", p.Ton switch { "dort" => 1, "aus" => 2, _ => 0 });
        I("authentication level", 2);
        I("prompt for credentials", 1);
        if (p.Gateway.Length > 0) { S("gatewayhostname", p.Gateway); I("gatewayusagemethod", 1); }
        return sb.ToString();
    }

    /// <summary>Schlüssel, die aus fremden .rdp-Dateien nicht übernommen werden (startet Programme, gibt Geräte frei oder enthält ein Passwort).</summary>
    static readonly string[] RdpGefaehrlich = ["password 51", "alternate shell", "shell working directory", "remoteapplicationprogram", "remoteapplicationmode", "remoteapplicationcmdline", "remoteapplicationfile",
        "devicestoredirect", "usbdevicestoredirect", "camerastoredirect", "redirectcomports", "redirectposdevices", "redirectdirectx", "kdcproxyname", "signature", "signscope"];

    /// <summary>Fremde .rdp-Datei lesen und prüfen. Übernommen werden nur Adresse, Benutzer, Anzeige, Zwischenablage, Drucker, Ton und Gateway; Laufwerke nur mit Hinweis.
    /// Passwörter, Startbefehle („alternate shell“), RemoteApp und Gerätefreigaben werden verworfen und gemeldet. Rückgabe: Profil (nicht gespeichert) und Hinweise.</summary>
    public static (FzProfil Profil, List<string> Hinweise) RdpLesen(byte[] daten, string dateiname)
    {
        if (daten.Length == 0) throw new InvalidDataException("Die .rdp-Datei ist leer.");
        if (daten.Length > MaxRdpBytes) throw new InvalidDataException("Die .rdp-Datei ist größer als 64 KB – das ist keine Verbindungsdatei.");
        string text = daten.Length >= 2 && daten[0] == 0xFF && daten[1] == 0xFE ? Encoding.Unicode.GetString(daten, 2, daten.Length - 2)
            : daten.Length >= 3 && daten[0] == 0xEF && daten[1] == 0xBB && daten[2] == 0xBF ? Encoding.UTF8.GetString(daten, 3, daten.Length - 3) : Encoding.UTF8.GetString(daten);
        if (text.Contains('\0')) throw new InvalidDataException("Die Datei ist keine Textdatei im .rdp-Format.");
        var p = new FzProfil { Id = BizJson.NewId("fz"), Art = "rdp", Name = GeraeteRechte.Einzeilig(Path.GetFileNameWithoutExtension(dateiname), 80), Vollbild = true, Zwischenablage = false };
        var hinweise = new List<string>(); var adresse = false; var zeilen = 0;
        foreach (var raw in text.Split('\n'))
        {
            var z = raw.TrimEnd('\r').Trim();
            if (z.Length == 0) continue;
            var m = Regex.Match(z, @"^([A-Za-z0-9 _]+):([sib]):(.*)$");
            if (!m.Success) { hinweise.Add($"Zeile „{GeraeteRechte.Einzeilig(z, 40)}“ ist kein .rdp-Eintrag – übersprungen."); continue; }
            zeilen++;
            var k = m.Groups[1].Value.Trim().ToLowerInvariant(); var v = m.Groups[3].Value.Trim();
            int Zahl() => int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : -1;
            if (RdpGefaehrlich.Contains(k))
            {
                hinweise.Add(k switch
                {
                    "password 51" => "Gespeichertes Passwort verworfen – Trendo speichert keine Passwörter, Windows fragt beim Verbinden.",
                    "alternate shell" or "shell working directory" => "Startbefehl („alternate shell“) verworfen – Trendo startet nichts aus fremden Dateien.",
                    "signature" or "signscope" => "Signatur der Datei entfernt (Trendo schreibt die Datei neu).",
                    _ when k.StartsWith("remoteapplication", StringComparison.Ordinal) => "RemoteApp-Angaben verworfen – Trendo verbindet immer den ganzen Desktop.",
                    _ => $"Gerätefreigabe „{k}“ verworfen.",
                });
                continue;
            }
            switch (k)
            {
                case "full address":
                    var hp = v; var port = 3389;
                    var pm = Regex.Match(v, @"^(.*?)(?::(\d{1,5}))?$");
                    if (v.StartsWith('[')) { var e = v.IndexOf(']'); hp = e > 0 ? v[1..e] : v; if (e > 0 && v.Length > e + 2 && v[e + 1] == ':') int.TryParse(v[(e + 2)..], out port); }
                    else if (pm.Success && pm.Groups[2].Success && v.Count(c => c == ':') == 1) { hp = pm.Groups[1].Value; port = int.Parse(pm.Groups[2].Value, CultureInfo.InvariantCulture); }
                    p.Host = hp; p.Port = port; adresse = true; break;
                case "server port": if (Zahl() is > 0 and <= 65535 and var sp) p.Port = sp; break;
                case "username": p.Benutzer = GeraeteRechte.Einzeilig(v, 104); break;
                case "screen mode id": p.Vollbild = Zahl() != 1; break;
                case "desktopwidth": if (Zahl() > 0) p.Breite = Zahl(); break;
                case "desktopheight": if (Zahl() > 0) p.Hoehe = Zahl(); break;
                case "use multimon": p.MehrereMonitore = Zahl() == 1; break;
                case "redirectclipboard": p.Zwischenablage = Zahl() == 1; break;
                case "redirectprinters": p.Drucker = Zahl() == 1; break;
                case "drivestoredirect": p.Laufwerke = v.Length > 0; if (p.Laufwerke) hinweise.Add("Die Datei gibt deine Laufwerke im Fernrechner frei – übernommen, bitte prüfen („Laufwerke zeigen“)."); break;
                case "audiomode": p.Ton = Zahl() switch { 1 => "dort", 2 => "aus", _ => "hier" }; break;
                case "gatewayhostname": p.Gateway = v; break;
                default: break; // weitere Anzeige-Schlüssel (Farbtiefe, Kompression …) braucht Trendo nicht
            }
        }
        if (zeilen == 0 || !adresse) throw new InvalidDataException("Die Datei enthält keine Adresse („full address“) – das ist keine Remotedesktop-Verbindung.");
        var f = Pruefen(p);
        if (f.Count > 0) throw new InvalidDataException("Die Verbindung in der Datei ist ungültig: " + string.Join(" ", f));
        return (p, hinweise);
    }

    /// <summary>T-0821k W3: Was die KI vom Fernzugriff sieht: Art, Port und Einstellungen jeder Verbindung, aber keine Rechnernamen, Adressen, Benutzernamen
    /// oder Schlüsselpfade – Hosts werden zu „&lt;rechner-1&gt;“ …, Benutzer zu „&lt;benutzer&gt;“. Die KI-Aktion legt nur
    /// neue Verbindungen an und braucht die alten Werte nicht; Änderungen aus dieser Sicht werden nie übernommen.
    /// T-0821k2: kein Protokoll (es nennt auch Rechner gelöschter Profile), „Erreichbar“ nur als ja/nein/unbekannt.
    /// T-0821k4: keine Freitexte – Name wird „Profil 1“ …, Gruppe „Gruppe 1“ …, von der Notiz bleibt nur die Länge; Art, Ton und Zeiten nur mit gültigen Werten.
    /// Die Windows-Ausgabe läuft als einziger übriger Text durch die bekannten Werte und <see cref="Muster"/>.</summary>
    public static FzBuch KiSicht(FzBuch b)
    {
        var v = BizJson.Clone(b);
        var ersatz = new List<(string Wert, string Platzhalter)>();
        void Merke(string wert, string platz) { var w = wert.Trim().Trim('[', ']'); if (w.Length >= 3 && !ersatz.Any(e => e.Wert.Equals(w, StringComparison.OrdinalIgnoreCase))) ersatz.Add((w, platz)); }
        var nr = 0;
        foreach (var p in v.Profile)
        {
            nr++;
            Merke(p.Host, $"<rechner-{nr}>"); Merke(p.Benutzer, "<benutzer>"); Merke(p.Gateway, $"<gateway-{nr}>");
            foreach (var teil in p.Sprung.Split('@', ':')) Merke(teil, $"<sprung-{nr}>");
        }
        if (v.EigenerPc is { } pc) { Merke(pc.RechnerName, "<dieser-pc>"); foreach (var a in pc.Adressen) Merke(a, "<adresse>"); }
        Merke(Environment.MachineName, "<dieser-pc>");
        string S(string t)
        {
            foreach (var (w, platz) in ersatz.OrderByDescending(e => e.Wert.Length)) t = t.Replace(w, platz, StringComparison.OrdinalIgnoreCase);
            return Muster(Trendo.Core.Sys.Aufraeumen.KiSchwaerzen.Text(t));
        }
        static string Zeit(string t) => DateTimeOffset.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _) ? t : "";
        var gruppen = new List<string>();
        string Gruppe(string g)
        {
            if (g.Length == 0) return "";
            if (!gruppen.Contains(g)) gruppen.Add(g);
            return $"Gruppe {gruppen.IndexOf(g) + 1}";
        }
        nr = 0;
        foreach (var p in v.Profile)
        {
            nr++;
            p.Host = p.Host.Length > 0 ? $"<rechner-{nr}>" : ""; p.Benutzer = p.Benutzer.Length > 0 ? "<benutzer>" : "";
            p.Gateway = p.Gateway.Length > 0 ? $"<gateway-{nr}>" : ""; p.Sprung = p.Sprung.Length > 0 ? $"<sprung-{nr}>" : "";
            p.Schluessel = p.Schluessel.Length > 0 ? "<schlüssel>" : "";
            p.Name = $"Profil {nr}"; p.Gruppe = Gruppe(p.Gruppe); p.Notiz = p.Notiz.Length > 0 ? $"<notiz: {p.Notiz.Length} Zeichen>" : "";
            p.Art = p.Art == "ssh" ? "ssh" : "rdp"; p.Ton = p.Ton is "dort" or "aus" ? p.Ton : "hier"; p.Geprueft = Zeit(p.Geprueft);
            p.Erreichbar = p.Erreichbar is "ja" or "nein" ? p.Erreichbar : "unbekannt";
        }
        if (v.EigenerPc is { } e2) { e2.RechnerName = e2.RechnerName.Length > 0 ? "<dieser-pc>" : ""; e2.Adressen = [.. e2.Adressen.Select(_ => "<adresse>")]; e2.Edition = S(e2.Edition); e2.Zeit = Zeit(e2.Zeit); }
        v.Protokoll = []; // T-0821k2: die KI braucht es nicht, und es nennt auch Rechner und Adressen längst gelöschter Verbindungen
        return v;
    }

    // T-0821k2: Muster für Adressen in Freitexten – IPv6 (mit mindestens zwei „:“ und Hex-Gruppen), IPv4, Rechnernamen mit Punkt (auch mit Umlauten), optional :port
    // T-0821k3: Ein Satzpunkt („.“, „…“, „...“) direkt nach der Adresse verhindert den Treffer nicht mehr – nur ein Punkt mit Ziffer bzw. Buchstabe danach
    // gehört noch zur Adresse. IPv6 nimmt eine eingebettete IPv4 (::ffff:1.2.3.4) mit, sonst bliebe deren Rest stehen.
    // T-0821k4: auch mit „.port“ am Ende (fe80::1.22, 10.0.0.5.22) und mit „_“ im Rechnernamen, den GueltigerHost erlaubt.
    static readonly Regex MusterIpv6 = new(@"(?<![\w:]|\w\.)(?:[0-9a-f]{0,4}:){2,}(?:(?:\d{1,3}\.){3}\d{1,3}|[0-9a-f]{0,5})(?:%\w+)?(?:\.\d+)*(?![\w:])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex MusterIpv4 = new(@"(?<!\w|\d\.)(?:\d{1,3}\.){3}\d{1,3}(?:[.:]\d{1,5})?(?!\w|\.\d)", RegexOptions.CultureInvariant);
    static readonly Regex MusterHost = new(@"(?<![\w-]|[\p{L}\d]\.)(?:[\p{L}\d_](?:[\p{L}\d_-]{0,61}[\p{L}\d_])?\.)+\p{L}{2,63}(?::\d{1,5})?(?![\w-]|\.[\p{L}\d])", RegexOptions.CultureInvariant);
    // T-0821k3: benutzer@rechner als Ganzes – Rechnername (auch ohne Punkt), IPv4, IPv6 oder [IPv6], jeweils mit Port
    // T-0821k4: „<…>“ zählt als Teil von Benutzer und Rechner – sonst bliebe nach dem Ersetzen bekannter Werte die andere Hälfte stehen (fremd@<rechner-1>)
    static readonly Regex MusterBenutzer = new(@"(?<![\p{L}\d._%+\\>-])(?:(?:<[^<>\s]+>|[\p{L}\d._%+\\-])+@)+(\[[^\]\s]+\](?::\d{1,5})?|(?:<[^<>\s]+>|[\p{L}\d_])(?:<[^<>\s]+>|[\p{L}\d_.:%-])*)", RegexOptions.CultureInvariant);
    static readonly Regex Platzhalter = new(@"^<[^<>\s]+>\z", RegexOptions.CultureInvariant);
    static readonly Regex MusterHostPort = new(@"(?<![\w.-])(?=[\p{L}\d_-]*\p{L})[\p{L}\d_][\p{L}\d_-]{0,62}:\d{2,5}(?!\d)", RegexOptions.CultureInvariant); // mit mindestens einem Buchstaben – „10:30“ bleibt

    /// <summary>IPv6 statt Uhrzeit („10:00:00“): „::“, ein Hex-Buchstabe oder mindestens fünf Doppelpunkte.</summary>
    static bool IstIpv6(string s) => s.Count(c => c == ':') >= 2
        && (s.Contains("::", StringComparison.Ordinal) || s.Any(c => c is >= 'a' and <= 'f' or >= 'A' and <= 'F') || s.Count(c => c == ':') >= 5);

    /// <summary>Adressen in einem Freitext durch Platzhalter ersetzen (IPv6, IPv4, Rechnernamen mit Punkt, host:port).</summary>
    public static string Muster(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var t = MusterBenutzer.Replace(text, m =>
        {
            var host = m.Groups[1].Value;
            var kern = host.StartsWith('[') ? host : host.TrimEnd('.', ':', '-', '%'); // Satzzeichen am Ende gehören nicht zum Rechner
            var ip = kern.StartsWith('[') || (kern.Any(c => char.IsAsciiDigit(c) || c == ':') && kern.All(c => char.IsAsciiHexDigit(c) || c is '.' or ':' or '%'));
            return "<benutzer>@" + (Platzhalter.IsMatch(kern) ? kern : ip ? "<adresse>" : "<rechner>") + host[kern.Length..];
        });
        t = MusterIpv6.Replace(t, m => IstIpv6(m.Value) ? "<adresse>" : m.Value);
        t = MusterIpv4.Replace(t, "<adresse>");
        t = MusterHost.Replace(t, "<rechner>");
        return MusterHostPort.Replace(t, "<rechner>");
    }

    // ---------------- SSH ----------------

    /// <summary>Kurzname für „Host …“ in der OpenSSH-Konfiguration (nur a–z, 0–9, . _ -).</summary>
    public static string Alias(FzProfil p)
    {
        var s = p.Name.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        s = Regex.Replace(s, @"[^a-z0-9._-]+", "-").Trim('-', '.');
        return s.Length == 0 ? "trendo-" + DokumentIds.Sicher(p.Id) : s.Length > 60 ? s[..60] : s;
    }

    /// <summary>OpenSSH-Konfiguration (Format von ~/.ssh/config) für alle SSH-Profile – ohne Passwörter, nur geprüfte Werte, Pfade in Anführungszeichen.</summary>
    public static string SshKonfig(IEnumerable<FzProfil> profile)
    {
        var sb = new StringBuilder("# Erzeugt von Trendo OS (Fernzugriff) – ohne Passwörter.\n");
        foreach (var p in profile.Where(p => p.Art == "ssh"))
        {
            if (Pruefen(p) is { Count: > 0 } f) throw new InvalidOperationException($"Profil „{p.Name}“ unvollständig: " + string.Join(" ", f));
            sb.Append("\nHost ").Append(Alias(p)).Append('\n');
            sb.Append("    HostName ").Append(p.Host.Trim('[', ']')).Append('\n'); // T-0821k K6: IPv6 ohne Klammern – so erwartet es OpenSSH
            if (p.Benutzer.Length > 0) sb.Append("    User ").Append(p.Benutzer.Contains(' ') ? "\"" + p.Benutzer + "\"" : p.Benutzer).Append('\n'); // K6: mit Leerzeichen in Anführungszeichen
            if (p.Port != 22) sb.Append("    Port ").Append(p.Port.ToString(CultureInfo.InvariantCulture)).Append('\n');
            if (p.Schluessel.Length > 0) sb.Append("    IdentityFile \"").Append(p.Schluessel.Replace("\"", "")).Append("\"\n    IdentitiesOnly yes\n");
            if (p.Sprung.Length > 0) sb.Append("    ProxyJump ").Append(p.Sprung).Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>Schlüsselwörter, die Befehle ausführen oder andere Dateien nachladen – werden nie übernommen.</summary>
    static readonly string[] SshGefaehrlich = ["proxycommand", "localcommand", "permitlocalcommand", "remotecommand", "match", "include", "knownhostscommand", "pkcs11provider", "securitykeyprovider", "sshaskpass"];

    /// <summary>OpenSSH-Konfiguration lesen und prüfen. Übernommen werden je „Host“ (ohne Platzhalter) HostName, User, Port, IdentityFile (nur Pfad, wird geprüft) und ProxyJump.
    /// Befehle (ProxyCommand, LocalCommand, RemoteCommand …), Include und Match werden verworfen und gemeldet.</summary>
    public static (List<FzProfil> Profile, List<string> Hinweise) SshLesen(string text)
    {
        if (text.Length > MaxSshBytes) throw new InvalidDataException("Die Datei ist größer als 256 KB – das ist keine SSH-Konfiguration.");
        var l = new List<FzProfil>(); var h = new List<string>(); FzProfil? cur = null; var aktiv = false;
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            var z = raw.Trim();
            if (z.Length == 0 || z.StartsWith('#')) continue;
            var m = Regex.Match(z, @"^([A-Za-z]+)\s*(?:=\s*|\s+)(.*)$");
            if (!m.Success) { h.Add($"Zeile „{GeraeteRechte.Einzeilig(z, 40)}“ nicht verstanden – übersprungen."); continue; }
            var k = m.Groups[1].Value.ToLowerInvariant(); var v = m.Groups[2].Value.Trim();
            if (SshGefaehrlich.Contains(k)) { h.Add($"„{m.Groups[1].Value}“ verworfen – Trendo führt keine Befehle aus fremden Dateien aus und lädt keine weiteren Dateien nach."); if (k == "match") aktiv = false; continue; }
            if (k == "host")
            {
                aktiv = !Regex.IsMatch(v, @"[*?!\s]");
                if (!aktiv) { h.Add($"„Host {GeraeteRechte.Einzeilig(v, 40)}“ mit Platzhalter oder mehreren Namen übersprungen."); cur = null; continue; }
                cur = new FzProfil { Id = BizJson.NewId("fz"), Art = "ssh", Port = 22, Name = GeraeteRechte.Einzeilig(v, 80), Host = v, Vollbild = false };
                l.Add(cur); continue;
            }
            if (!aktiv || cur is null) continue;
            var wert = v.Trim('"');
            switch (k)
            {
                case "hostname": cur.Host = wert; break;
                case "user": cur.Benutzer = wert; break;
                case "port": cur.Port = int.TryParse(wert, NumberStyles.Integer, CultureInfo.InvariantCulture, out var po) ? po : -1; break;
                case "identityfile":
                    if (SchluesselGrund(wert) is { } g) h.Add($"„{cur.Name}“: Schlüssel nicht übernommen – {g}");
                    else cur.Schluessel = wert;
                    break;
                case "proxyjump": cur.Sprung = wert; break;
                default: h.Add($"„{cur.Name}“: Einstellung „{m.Groups[1].Value}“ nicht übernommen (Trendo nutzt sie nicht)."); break;
            }
        }
        var gut = new List<FzProfil>();
        foreach (var p in l)
        {
            var f = Pruefen(p);
            if (f.Count == 0) gut.Add(p); else h.Add($"„{p.Name}“ übersprungen: " + string.Join(" ", f));
        }
        if (gut.Count == 0 && l.Count == 0) throw new InvalidDataException("Die Datei enthält keinen „Host“-Eintrag – das ist keine SSH-Konfiguration.");
        return (gut, h);
    }

    // ---------------- Start ----------------

    /// <summary>Was gestartet wird – mstsc mit einer von Trendo geschriebenen .rdp-Datei, ssh mit einzeln geprüften Argumenten (Ziel nach „--“).
    /// <paramref name="rdpDatei"/>: Pfad der .rdp-Datei im eigenen Ordner; <paramref name="client"/>: Pfad des Windows-Programms.</summary>
    public static FzStart Startbefehl(FzProfil p, string client, string? rdpDatei)
    {
        if (Pruefen(p) is { Count: > 0 } f) throw new InvalidOperationException("Profil unvollständig: " + string.Join(" ", f));
        if (p.Art == "rdp") return new(client, [rdpDatei ?? throw new ArgumentNullException(nameof(rdpDatei))], "Remotedesktopverbindung (mstsc)");
        var a = new List<string>();
        if (p.Port != 22) { a.Add("-p"); a.Add(p.Port.ToString(CultureInfo.InvariantCulture)); }
        if (p.Schluessel.Length > 0) { a.Add("-i"); a.Add(SchluesselVoll(p.Schluessel)); a.Add("-o"); a.Add("IdentitiesOnly=yes"); }
        if (p.Sprung.Length > 0) { a.Add("-J"); a.Add(p.Sprung); }
        a.Add("--");
        var host = p.Host.Trim('[', ']'); // T-0821k K6: ssh kennt „[fe80::1]“ nicht als Ziel – IPv6 ohne Klammern („pi@fe80::1“ trennt OpenSSH am letzten „@“)
        a.Add(p.Benutzer.Length > 0 ? p.Benutzer + "@" + host : host);
        return new(client, a, "OpenSSH (ssh) in einem eigenen Fenster");
    }

    // ---------------- Export / Import Trendo ----------------

    /// <summary>Alle Profile als JSON (für Sicherung oder einen anderen PC) – ohne Prüfergebnisse, ohne Passwörter (es gibt keine).</summary>
    public static string ProfileJson(FzBuch b)
    {
        var a = new JsonArray();
        foreach (var p in b.Profile) { var o = GeraeteJson.To(p); o.Remove("geprueft"); o.Remove("erreichbar"); a.Add(o); }
        return new JsonObject { ["format"] = "trendo-fernzugriff", ["version"] = 1, ["profile"] = a }.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public static (List<FzProfil> Profile, List<string> Hinweise) ProfileLesen(string json)
    {
        if (json.Length > 2_000_000) throw new InvalidDataException("Die Datei ist größer als 2 MB.");
        JsonNode? n;
        try { n = JsonNode.Parse(json); } catch (System.Text.Json.JsonException e) { throw new InvalidDataException("Keine gültige JSON-Datei: " + e.Message); }
        if (n?["format"]?.GetValue<string>() != "trendo-fernzugriff" || n["profile"] is not JsonArray arr) throw new InvalidDataException("Das ist keine Profil-Datei von Trendo (Feld „format“ fehlt).");
        var l = new List<FzProfil>(); var h = new List<string>();
        foreach (var e in arr)
        {
            if (e is not JsonObject o) continue;
            if (o.ContainsKey("passwort") || o.ContainsKey("password")) { h.Add("Ein Passwort in der Datei wurde verworfen."); o.Remove("passwort"); o.Remove("password"); }
            FzProfil p;
            try { p = GeraeteJson.From<FzProfil>(o); } catch (IOException ex) { h.Add("Eintrag übersprungen: " + ex.Message); continue; }
            p.Id = BizJson.NewId("fz"); p.Geprueft = ""; p.Erreichbar = "";
            p.Name = GeraeteRechte.Einzeilig(p.Name, 80); p.Notiz = GeraeteRechte.Einzeilig(p.Notiz, 500); p.Gruppe = GeraeteRechte.Einzeilig(p.Gruppe, 60);
            if (p.Schluessel.Length > 0 && SchluesselGrund(p.Schluessel) is { } g) { h.Add($"„{p.Name}“: Schlüssel nicht übernommen – {g}"); p.Schluessel = ""; }
            var f = Pruefen(p);
            if (f.Count > 0) { h.Add($"„{p.Name}“ übersprungen: " + string.Join(" ", f)); continue; }
            l.Add(p);
        }
        return (l, h);
    }

    /// <summary>Profilliste als CSV (Übersicht für Calc/Excel) – Freitexte über <see cref="ExportZelle"/>.</summary>
    public static string Csv(FzBuch b)
    {
        var sb = new StringBuilder("Name;Art;Adresse;Port;Benutzer;Gruppe;Zuletzt geprüft;Erreichbar;Notiz\r\n");
        foreach (var p in b.Profile)
            sb.Append(string.Join(';', ExportZelle.Csv(p.Name), p.Art == "ssh" ? "SSH" : "Remotedesktop", ExportZelle.Csv(p.Host), p.Port.ToString(CultureInfo.InvariantCulture), ExportZelle.Csv(p.Benutzer),
                ExportZelle.Csv(p.Gruppe), ExportZelle.Csv(p.Geprueft), ExportZelle.Csv(p.Erreichbar), ExportZelle.Csv(p.Notiz))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Erreichbarkeit dieses PCs in Sätzen (nur Anzeige).</summary>
    public static List<(bool Ok, string Text)> EigenerPcText(FzEigenerPc e)
    {
        var l = new List<(bool, string)>
        {
            (e.RdpMoeglich, e.RdpMoeglich ? $"Windows-Ausgabe „{e.Edition}“ kann Remotedesktop-Verbindungen annehmen." : $"Windows-Ausgabe „{e.Edition}“ (Home) kann keine Remotedesktop-Verbindungen annehmen – nur selbst verbinden."),
            (e.RdpAn == true, e.RdpAn switch { true => "Remotedesktop ist in Windows eingeschaltet.", false => "Remotedesktop ist in Windows ausgeschaltet.", _ => "Ob Remotedesktop eingeschaltet ist, ließ sich nicht lesen." }),
            (e.RdpLauscht, e.RdpLauscht ? "Port 3389 wartet auf Verbindungen." : "Port 3389 wartet nicht auf Verbindungen."),
            (e.SshLauscht, e.SshDienst ? (e.SshLauscht ? "OpenSSH-Server ist eingerichtet und wartet auf Port 22." : "OpenSSH-Server ist eingerichtet, wartet aber gerade nicht.") : "Kein OpenSSH-Server eingerichtet."),
        };
        if (e.Adressen.Count > 0) l.Add((true, "Adressen dieses PCs im Netz: " + string.Join(", ", e.Adressen)));
        l.Add((true, "Ob die Windows-Firewall oder der Router Verbindungen durchlässt, prüft Trendo nicht – und ändert dort nichts."));
        return l;
    }

    public static JsonObject Beispiel()
    {
        var b = new FzBuch();
        b.Profile.Add(new FzProfil { Id = "fzbeisp01", Name = "Büro-PC", Art = "rdp", Host = "buero-pc.fritz.box", Port = 3389, Benutzer = "erika", Gruppe = "Arbeit", Vollbild = true, Zwischenablage = true, Notiz = "Nur im Heimnetz oder über VPN." });
        b.Profile.Add(new FzProfil { Id = "fzbeisp02", Name = "Raspberry Pi Wohnzimmer", Art = "ssh", Host = "192.168.178.30", Port = 22, Benutzer = "pi", Gruppe = "Zuhause", Vollbild = false });
        b.Profile.Add(new FzProfil { Id = "fzbeisp03", Name = "Werkstatt-Laptop", Art = "rdp", Host = "werkstatt", Port = 3390, Benutzer = "WERKSTATT\\erika", Gruppe = "Zuhause", Vollbild = false, Breite = 1600, Hoehe = 900, Ton = "aus" });
        GeraeteJson.Protokoll(b.Protokoll, "Beispiel angelegt.");
        return Json(b);
    }
}

/// <summary>Echte Systemschicht unter Windows – liest nur: Windows-Ausgabe und Remotedesktop-Schalter (Registry, lesend), offene Ports (Liste der lauschenden
/// TCP-Ports), OpenSSH-Server (Dienst-Eintrag, lesend), Netzadressen. Verbindungsprobe: TCP-Verbindungsaufbau mit Zeitlimit, sofort wieder geschlossen.
/// Starten: mstsc bzw. ssh aus dem Windows-Ordner, mit einzeln übergebenen Argumenten (keine Kommandozeile, keine Shell).</summary>
public sealed class WindowsFernSystem(Func<string, int, CancellationToken, Task<FzTest>>? probe = null) : IFernSystem
{
    public async Task<FzEigenerPc> EigenerPcAsync(CancellationToken ct = default) => await Task.Run(() =>
    {
        var e = new FzEigenerPc { Zeit = GeraeteZeit.JetztIso(), RechnerName = Environment.MachineName };
        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var cv = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false);
                e.Edition = cv?.GetValue("EditionID") as string ?? "";
                using var ts = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Terminal Server", false);
                e.RdpAn = ts?.GetValue("fDenyTSConnections") is int deny ? deny == 0 : null;
                using var sshd = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\sshd", false);
                e.SshDienst = sshd is not null;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { e.Edition = e.Edition.Length > 0 ? e.Edition : "unbekannt"; }
        }
        e.RdpMoeglich = e.Edition.Length > 0 && !e.Edition.StartsWith("Core", StringComparison.OrdinalIgnoreCase) && e.Edition != "unbekannt";
        try
        {
            var ports = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(x => x.Port).ToHashSet();
            e.RdpLauscht = ports.Contains(3389); e.SshLauscht = ports.Contains(22);
        }
        catch (NetworkInformationException) { }
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is not NetworkInterfaceType.Loopback and not NetworkInterfaceType.Tunnel))
            {
                if (Regex.IsMatch(ni.Description + " " + ni.Name, "Hyper-V|vEthernet|Virtual|VMware|VirtualBox|WSL|Loopback|Bluetooth", RegexOptions.IgnoreCase)) continue;
                foreach (var a in ni.GetIPProperties().UnicastAddresses.Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)))
                    e.Adressen.Add(a.Address.ToString());
            }
        }
        catch (NetworkInformationException) { }
        return e;
    }, ct);

    /// <summary>Die TCP-Probe selbst liegt in der App (FernTcpProbe): der Kern bleibt ohne Netz-Bibliothek (QA-019).</summary>
    public async Task<FzTest> TestenAsync(string host, int port, CancellationToken ct = default)
    {
        if (!Fernzugriff.GueltigerHost(host) || port is < 1 or > 65535) return new(false, "Adresse oder Port ungültig.", null);
        if (probe is null) return new(false, "Erreichbarkeit prüfen ist hier nicht verfügbar.", null);
        return await probe(host.Trim('[', ']'), port, ct);
    }

    public string? Client(string art)
    {
        var sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
        var p = art == "ssh" ? Path.Combine(sys, "OpenSSH", "ssh.exe") : Path.Combine(sys, "mstsc.exe");
        return File.Exists(p) ? p : null;
    }

    public SysErgebnis Starten(FzStart s)
    {
        var sys = Path.TrimEndingDirectorySeparator(Environment.GetFolderPath(Environment.SpecialFolder.System)) + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(s.Programm).StartsWith(sys, StringComparison.OrdinalIgnoreCase)) return new(false, "Trendo startet nur die Windows-eigenen Programme mstsc und ssh.");
        var psi = new System.Diagnostics.ProcessStartInfo(s.Programm) { UseShellExecute = false, CreateNoWindow = false, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) };
        foreach (var a in s.Argumente) psi.ArgumentList.Add(a);
        try { using var p = System.Diagnostics.Process.Start(psi); return p is null ? new(false, "Windows hat das Programm nicht gestartet.") : new(true, s.Beschreibung + " gestartet."); }
        catch (System.ComponentModel.Win32Exception e) { return new(false, "Start ging nicht: " + e.Message); }
    }
}
