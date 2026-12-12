using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821b (Etappe 0.9.139 „System“): Studio „Fernzugriff“ (STUDIO-REMOTE-01) als Programm der Hülle.
/// Zwei Ansichten wie in Verbindungs-Managern (Remote Desktop Manager, Termius – nur Arbeitsweise): Verbindungen (Profilliste mit Gruppen, Details, „Verbinden“)
/// und Dieser PC (Erreichbarkeit, nur anzeigen). RDP-Profile werden als .rdp-Datei geschrieben und mit dem Windows-Programm mstsc geöffnet, SSH-Profile mit dem
/// Windows-ssh – beides erst nach Vorschau und „Ja“. Keine Passwörter, Schlüssel nur als geprüfter Pfad. Trendo schaltet Remotedesktop nicht ein, gibt keine Ports frei,
/// legt keine Firewall-Regel an und lädt keine Fremdsoftware. Kern: <see cref="Fernzugriff"/>.
/// Abgrenzung (geprüft): „Handy-Zugang“ (PhoneAccess) lässt das Handy Trendo bedienen, „Geräte verbinden“ (CORE-04) koppelt PC, Pi und Handy –
/// eine Fernverbindung zu anderen Rechnern per RDP oder SSH gab es bisher nicht.</summary>
public partial class MainWindow
{
    public const string FernKey = "fernzugriff-programm";
    public const string FernStudio = "STUDIO-REMOTE-01";
    public static readonly string[] FzModes = ["Verbindungen", "Dieser PC"];
    static readonly string[] FzImportExt = [".rdp", ".json", ".conf", ".config", ".txt", ""];
    readonly Dictionary<string, int> _fzMode = [];
    readonly Dictionary<string, string> _fzSel = [];
    /// <summary>Tests: Test-Ersatz der Systemschicht (eigener PC lesen, Probe, Start). Ohne Ersatz startet und liest Trendo im abgeschotteten Modus nichts.</summary>
    public static IFernSystem? FernSystemOverride { get; set; }

    private void InitFernzugriff() => RegisterProgram(FachTabs, FzSpec(), "fernzugriff", "remotedesktop", "rdp", "ssh", "fernwartung", "mstsc", "verbindung zu pc", "raspberry pi ssh", "remote", "fernsteuern");

    IFernSystem? FzSystem => FernSystemOverride ?? (_opt.Isolated ? null : new WindowsFernSystem(FernTcpProbe.TestenAsync));
    const string FzKeinSystem = "Im abgeschotteten Modus startet und prüft Trendo keine echten Verbindungen.";
    /// <summary>Ordner für die .rdp-Dateien, die Trendo zum Verbinden schreibt.</summary>
    string FzOrdner => WorkFolder(Path.Combine("Fernzugriff", "Verbindungen"));

    // ---------------- Zustand ----------------

    public static FzBuch FzBuchVon(ProgramDocument d) => Fernzugriff.Lesen(d.Data);
    static void FzSpeichern(ProgramDocument d, FzBuch b, string label) => GeldSetzen(d, label, Fernzugriff.Json(b));
    public int FzModeOf(ProgramDocument d) => _fzMode.GetValueOrDefault(d.Id);
    public void FzSetMode(ProgramDocument d, int m) => _fzMode[d.Id] = Math.Clamp(m, 0, FzModes.Length - 1);
    public FzProfil? FzGewaehlt(ProgramDocument d) { var b = FzBuchVon(d); return _fzSel.TryGetValue(d.Id, out var id) && b.Profile.FirstOrDefault(x => x.Id == id) is { } x ? x : b.Profile.FirstOrDefault(); }
    public void FzWaehlen(ProgramDocument d, string id) => _fzSel[d.Id] = id;

    void FzAendern(ProgramDocument d, string label, Action<FzBuch, FzProfil> change)
    {
        var b = FzBuchVon(d); var id = FzGewaehlt(d)?.Id ?? throw new InvalidOperationException("Leg zuerst eine Verbindung an („Neuer Remotedesktop“ oder „Neue SSH-Verbindung“).");
        change(b, b.Profile.First(x => x.Id == id)); FzSpeichern(d, b, label);
    }

    // ---------------- Profile ----------------

    public FzProfil FzNeu(ProgramDocument d, string art)
    {
        if (NurPersonSperre(FernKey, "Neue Verbindung")) throw new InvalidOperationException(_nurPersonGestoppt); // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = FzBuchVon(d); var p = Fernzugriff.NeuesProfil(b, art);
        GeraeteJson.Protokoll(b.Protokoll, $"Verbindung „{p.Name}“ angelegt.");
        FzSpeichern(d, b, "Verbindung angelegt"); _fzSel[d.Id] = p.Id; _fzMode[d.Id] = 0;
        _progMsg[FernKey] = "Verbindung angelegt – Adresse (Rechnername oder IP) und Benutzer eintragen. Passwörter fragt Windows beim Verbinden selbst.";
        return p;
    }

    public void FzFeld(ProgramDocument d, string feld, string wert)
    {
        var v = (wert ?? "").Trim();
        FzAendern(d, "Verbindung geändert", (_, p) =>
        {
            int Zahl(int min, int max, string was) => int.TryParse(v, out var n) && n >= min && n <= max ? n : throw new ArgumentException($"{was}: {min} bis {max}.");
            switch (feld)
            {
                case "name": p.Name = v.Length > 0 ? GeraeteRechte.Einzeilig(v, 80) : throw new ArgumentException("Name fehlt."); break;
                case "host": p.Host = v.Length == 0 || Fernzugriff.GueltigerHost(v) ? v : throw new ArgumentException("Adresse ungültig – Rechnername oder IP-Adresse, ohne Leerzeichen und ohne „-“ am Anfang."); break;
                case "port": p.Port = Zahl(1, 65535, "Port"); break;
                case "benutzer": p.Benutzer = Fernzugriff.GueltigerBenutzer(v) ? v : throw new ArgumentException("Benutzername enthält ungültige Zeichen."); break;
                case "gruppe": p.Gruppe = GeraeteRechte.Einzeilig(v, 60); break;
                case "notiz": p.Notiz = v.Length > 500 ? v[..500] : v; break;
                case "gateway": p.Gateway = v.Length == 0 || Fernzugriff.GueltigerHost(v) ? v : throw new ArgumentException("Gateway-Adresse ungültig."); break;
                case "sprung": p.Sprung = v; if (Fernzugriff.Pruefen(p).FirstOrDefault(x => x.StartsWith("Sprung", StringComparison.Ordinal)) is { } f) throw new ArgumentException(f); break;
                case "breite": p.Breite = Zahl(640, 7680, "Breite"); break;
                case "hoehe": p.Hoehe = Zahl(480, 4320, "Höhe"); break;
                case "ton": p.Ton = v is "hier" or "dort" or "aus" ? v : throw new ArgumentException("Ton: hier, dort oder aus."); break;
                case "vollbild": p.Vollbild = v == "ja"; break;
                case "monitore": p.MehrereMonitore = v == "ja"; break;
                case "zwischenablage": p.Zwischenablage = v == "ja"; break;
                case "laufwerke": p.Laufwerke = v == "ja"; break;
                case "drucker": p.Drucker = v == "ja"; break;
                case "schluessel":
                    if (v.Length > 0 && Fernzugriff.SchluesselGrund(v) is { } g) throw new ArgumentException("Schlüssel: " + g);
                    p.Schluessel = v; break;
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
            p.Geprueft = ""; p.Erreichbar = "";
        });
    }

    public void FzLoeschen(ProgramDocument d, string id)
    {
        if (NurPersonSperre(FernKey, "Löschen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = FzBuchVon(d); var p = b.Profile.FirstOrDefault(x => x.Id == id); if (p is null) return;
        b.Profile.Remove(p); FzSpeichern(d, b, "Verbindung gelöscht"); _fzSel.Remove(d.Id);
        _progMsg[FernKey] = $"Verbindung „{p.Name}“ gelöscht – Strg+Z holt sie zurück.";
    }

    public FzProfil FzDuplizieren(ProgramDocument d)
    {
        if (NurPersonSperre(FernKey, "Duplizieren")) throw new InvalidOperationException(_nurPersonGestoppt); // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = FzBuchVon(d); var q = FzGewaehlt(d) ?? throw new InvalidOperationException("Wähle zuerst eine Verbindung.");
        var p = GeraeteJson.From<FzProfil>(GeraeteJson.To(q)); p.Id = Trendo.Core.Business.BizJson.NewId("fz"); p.Name = GeraeteRechte.Einzeilig(q.Name + " (Kopie)", 80); p.Geprueft = ""; p.Erreichbar = "";
        b.Profile.Add(p); FzSpeichern(d, b, "Verbindung kopiert"); _fzSel[d.Id] = p.Id;
        return p;
    }

    async Task FzSchluesselWaehlen(ProgramDocument d)
    {
        if (await PickMediaFile("fz-schluessel", "Privater SSH-Schlüssel (z. B. id_ed25519)", ["*"]) is not { } f) return;
        ProgramRun(FernKey, () => FzFeld(d, "schluessel", f));
    }

    // ---------------- Verbinden (Plan) und Probe ----------------

    /// <summary>„Verbinden …“: Vorschau mit genauer Liste; erst „Ja, ausführen“ schreibt (bei RDP) die .rdp-Datei und startet mstsc bzw. ssh.</summary>
    public bool FzVerbindenPlan(ProgramDocument d)
    {
        if (NurPersonSperre(FernKey, "Verbinden")) return false; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var p = FzGewaehlt(d) ?? throw new InvalidOperationException("Leg zuerst eine Verbindung an.");
        if (Fernzugriff.Pruefen(p) is { Count: > 0 } f) throw new InvalidOperationException("Noch nicht vollständig: " + string.Join(" ", f));
        if (FzSystem is not { } sys) { _progMsg[FernKey] = FzKeinSystem; Show(FernKey); return false; }
        var client = sys.Client(p.Art) ?? throw new InvalidOperationException(p.Art == "ssh"
            ? "Windows-ssh fehlt. Es ist ein Windows-Bestandteil: Einstellungen ▸ System ▸ Optionale Features ▸ „OpenSSH-Client“. Trendo installiert nichts selbst."
            : "Die Windows-Remotedesktopverbindung (mstsc) fehlt auf diesem PC.");
        var rdp = p.Art == "rdp" ? Trendo.Core.Sys.DokumentIds.Unter(FzOrdner, Fernzugriff.Alias(p) + ".rdp") /* T-0821i Nachtrag: bleibt im Verbindungsordner */ : null;
        var start = Fernzugriff.Startbefehl(p, client, rdp);
        var plan = Fernzugriff.PlanStart(p, start);
        if (rdp is not null) plan = plan with { Schritte = [.. plan.Schritte.Prepend($"Trendo schreibt die Verbindungsdatei „{Path.GetFileName(rdp)}“ (ohne Passwort).")] };
        var profil = p;
        return GtPlanZeigen(FernKey, plan, () =>
        {
            if (rdp is not null) { Directory.CreateDirectory(FzOrdner); var bytes = Fernzugriff.RdpDatei(profil); RzAtomic(UserFile(rdp), t => File.WriteAllBytes(t, bytes)); }
            var r = sys.Starten(start);
            if (ProgramDocs(FernKey).Contains(d)) { var b = FzBuchVon(d); GeraeteJson.Protokoll(b.Protokoll, (r.Ok ? "Verbunden: " : "Start ging nicht: ") + profil.Name); FzSpeichern(d, b, "Verbinden"); }
            return Task.FromResult(r);
        });
    }

    /// <summary>„Erreichbar?“: nur eine kurze TCP-Probe auf Adresse und Port (keine Anmeldung, nichts wird gesendet).</summary>
    public Task FzTesten(ProgramDocument d)
    {
        if (NurPersonSperre(FernKey, "Erreichbar?")) return Task.CompletedTask; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var p = FzGewaehlt(d) ?? throw new InvalidOperationException("Leg zuerst eine Verbindung an.");
        if (!Fernzugriff.GueltigerHost(p.Host)) throw new InvalidOperationException("Erst eine gültige Adresse eintragen.");
        if (FzSystem is not { } sys) { _progMsg[FernKey] = FzKeinSystem; Show(FernKey); return Task.CompletedTask; }
        var id = p.Id; var host = p.Host; var port = p.Port;
        return GtLetzterLauf = GtLauf(FernKey, $"Prüfe {host}:{port} …", async () =>
        {
            var t = await sys.TestenAsync(host, port);
            if (!ProgramDocs(FernKey).Contains(d)) return;
            var b = FzBuchVon(d);
            if (b.Profile.FirstOrDefault(x => x.Id == id) is { } q) { q.Geprueft = GeraeteZeit.JetztIso(); q.Erreichbar = t.Erreichbar ? "ja" : "nein"; }
            FzSpeichern(d, b, "Erreichbarkeit geprüft");
            _progMsg[FernKey] = t.Meldung;
        });
    }

    /// <summary>„Dieser PC“: Erreichbarkeit lesen – nur anzeigen, nichts einschalten.</summary>
    public Task FzPcLesen(ProgramDocument d)
    {
        if (NurPersonSperre(FernKey, "Dieser PC")) return Task.CompletedTask; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (FzSystem is not { } sys) { _progMsg[FernKey] = FzKeinSystem; Show(FernKey); return Task.CompletedTask; }
        return GtLetzterLauf = GtLauf(FernKey, "Lese, wie dieser PC erreichbar ist …", async () =>
        {
            var e = await sys.EigenerPcAsync();
            if (!ProgramDocs(FernKey).Contains(d)) return;
            var b = FzBuchVon(d); b.EigenerPc = e; FzSpeichern(d, b, "Dieser PC gelesen"); _fzMode[d.Id] = 1;
            _progMsg[FernKey] = "Gelesen – Trendo hat nichts geändert. " + Fernzugriff.KeinEinschalten;
        });
    }

    // ---------------- Import ----------------

    /// <summary>Importieren: .rdp (Remotedesktop), OpenSSH-Konfiguration (config, .conf, .txt) oder Trendo-Profile (.json). Alles wird geprüft; Passwörter, Startbefehle und
    /// Gerätefreigaben werden verworfen und gemeldet. Neue Verbindungen kommen ans Ende der Liste.</summary>
    public int FzImport(ProgramDocument d, string datei)
    {
        if (GtKiSperre(FernKey, "Verbindungen importieren")) return 0;
        var ext = Path.GetExtension(datei).ToLowerInvariant();
        if (!FzImportExt.Contains(ext)) throw new InvalidOperationException("Bitte eine .rdp-Datei, eine SSH-Konfiguration (config) oder eine Profil-Datei (.json) wählen.");
        List<FzProfil> neu; List<string> hinweise;
        if (ext == ".rdp") { var (p, h) = Fernzugriff.RdpLesen(GtBytesDatei(datei, [".rdp"], Fernzugriff.MaxRdpBytes), Path.GetFileName(datei)); neu = [p]; hinweise = h; }
        else if (ext == ".json") (neu, hinweise) = Fernzugriff.ProfileLesen(GtTextDatei(datei, [".json"], 2_000_000));
        else (neu, hinweise) = Fernzugriff.SshLesen(GtTextDatei(datei, [".conf", ".config", ".txt", ""], Fernzugriff.MaxSshBytes));
        var b = FzBuchVon(d);
        foreach (var p in neu) b.Profile.Add(p);
        GeraeteJson.Protokoll(b.Protokoll, $"Importiert aus „{GeraeteRechte.Einzeilig(Path.GetFileName(datei), 80)}“: {GeraeteText.Anzahl(neu.Count, "Verbindung", "Verbindungen")}, {GeraeteText.Anzahl(hinweise.Count, "Hinweis", "Hinweise")}.");
        FzSpeichern(d, b, "Verbindungen importiert");
        if (neu.Count > 0) _fzSel[d.Id] = neu[^1].Id;
        _progMsg[FernKey] = (neu.Count > 0 ? $"{GeraeteText.Anzahl(neu.Count, "Verbindung", "Verbindungen")} übernommen." : "Keine Verbindung übernommen.") + (hinweise.Count > 0 ? " " + string.Join(" ", hinweise.Take(3)) + (hinweise.Count > 3 ? $" (und {hinweise.Count - 3} weitere Hinweise)" : "") : "");
        return neu.Count;
    }

    async Task FzImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(FernKey, "Importieren")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (GtKiSperre(FernKey, "Verbindungen importieren")) return; // vor der Dateiauswahl: kein Dialog für einen KI-Klick
        if (await PickMediaFile("fz-import", "Verbindungen (.rdp, SSH-config, .json)", ["*.rdp", "*.json", "*.conf", "*.config", "*.txt", "config"]) is not { } f) return;
        ProgramRun(FernKey, () => FzImport(d, f));
    }

    string FzRdpExport(ProgramDocument d, string f)
    {
        var p = FzGewaehlt(d) ?? throw new InvalidOperationException("Leg zuerst eine Verbindung an.");
        if (p.Art != "rdp") throw new InvalidOperationException($"„{p.Name}“ ist eine SSH-Verbindung – dafür gibt es „SSH-Konfiguration“.");
        var bytes = Fernzugriff.RdpDatei(p);
        RzAtomic(f, t => File.WriteAllBytes(t, bytes));
        return f;
    }

    string FzSshExport(ProgramDocument d, string f)
    {
        var b = FzBuchVon(d);
        if (!b.Profile.Any(x => x.Art == "ssh")) throw new InvalidOperationException("Es gibt noch keine SSH-Verbindung.");
        var text = Fernzugriff.SshKonfig(b.Profile);
        RzAtomic(f, t => File.WriteAllText(t, text, new System.Text.UTF8Encoding(false)));
        return f;
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Verbindung anlegen“: Die KI legt aus der Beschreibung genau eine neue Verbindung an (Art, Name, Adresse, Port, Benutzer) – ohne Schlüssel,
    /// ohne Passwort, ohne zu verbinden. Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt.</summary>
    ProgramKiAction FzKiAnlegen => new(new AssistAction("profil.anlegen", "Eine neue Verbindung anlegen: art = rdp oder ssh, name, host = Rechnername oder IP, port (optional), benutzer (optional)",
        ["verbindung", "anlegen", "remotedesktop", "rdp", "ssh", "profil", "server", "raspberry", "rechner", "fernzugriff"],
        [new AssistParam("art", "rdp (Remotedesktop, Windows) oder ssh (Linux, Raspberry Pi, NAS)"), new AssistParam("name", "Name der Verbindung"), new AssistParam("host", "Rechnername oder IP-Adresse"),
         new AssistParam("port", "Port (leer = Standard 3389 bzw. 22)", Required: false), new AssistParam("benutzer", "Benutzername", Required: false)]),
        (d, a) =>
        {
            var art = (a.GetValueOrDefault("art") ?? "").Trim().ToLowerInvariant();
            if (art is not ("rdp" or "ssh")) throw new InvalidOperationException($"Art „{GeraeteRechte.Einzeilig(art, 20)}“ gibt es nicht (rdp oder ssh). Nichts übernommen.");
            var b = FzBuchVon(d); var p = Fernzugriff.NeuesProfil(b, art, GeraeteRechte.Einzeilig(a.GetValueOrDefault("name"), 80));
            p.Host = (a.GetValueOrDefault("host") ?? "").Trim(); p.Benutzer = (a.GetValueOrDefault("benutzer") ?? "").Trim();
            if ((a.GetValueOrDefault("port") ?? "").Trim() is { Length: > 0 } po) p.Port = int.TryParse(po, out var n) ? n : -1;
            if (Fernzugriff.Pruefen(p) is { Count: > 0 } f) throw new InvalidOperationException("Die Verbindung der KI ist ungültig: " + string.Join(" ", f) + " Nichts übernommen.");
            GeraeteJson.Protokoll(b.Protokoll, $"Verbindung „{p.Name}“ angelegt (KI).");
            FzSpeichern(d, b, "Verbindung angelegt (KI)"); _fzSel[d.Id] = p.Id; _fzMode[d.Id] = 0;
            _progMsg[FernKey] = $"KI: Verbindung „{p.Name}“ ({(p.Art == "ssh" ? "SSH" : "Remotedesktop")}, {p.Host}:{p.Port}) angelegt – verbunden wird erst mit „Verbinden …“.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ steht die neue Verbindung in der Liste – verbunden wird nicht, Passwörter und Schlüssel trägst du selbst ein; ein Rückgängig-Schritt nimmt sie zurück." };

    /// <summary>Nach jeder KI-Änderung: höchstens eine neue Verbindung, gültig, ohne Schlüssel; bestehende Verbindungen und alles andere bleiben unverändert.</summary>
    public static string? FzKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Fernzugriff.Lesen(vorher); var b = Fernzugriff.Lesen(nachher);
        if (b.Profile.Count < a.Profile.Count) return "Die KI darf keine Verbindungen löschen.";
        if (b.Profile.Count > a.Profile.Count + 1) return "Die KI darf je Auftrag nur eine Verbindung anlegen.";
        for (var i = 0; i < a.Profile.Count; i++)
            if (GeraeteJson.To(a.Profile[i]).ToJsonString() != GeraeteJson.To(b.Profile[i]).ToJsonString()) return "Die KI darf bestehende Verbindungen nicht ändern.";
        if (b.Profile.Count > a.Profile.Count)
        {
            var n = b.Profile[^1];
            if (n.Schluessel.Length > 0) return "Die KI darf keinen Schlüssel eintragen – den wählst du selbst.";
            if (n.Laufwerke) return "Die KI darf keine Laufwerke freigeben.";
            if (Fernzugriff.Pruefen(n) is { Count: > 0 } f) return "Die neue Verbindung ist ungültig: " + string.Join(" ", f);
        }
        a.Profile.Clear(); b.Profile.Clear(); a.Protokoll.Clear(); b.Protokoll.Clear();
        return Fernzugriff.Json(a).ToJsonString() == Fernzugriff.Json(b).ToJsonString() ? null : "Die KI darf in „Fernzugriff“ nur eine neue Verbindung anlegen – verbinden, Schlüssel und alles andere bleiben bei dir.";
    }

    ProgramSpec FzSpec() => new(FernKey, FernStudio, "Fernzugriff")
    {
        Sentence = "Verbindungen zu eigenen Rechnern per Remotedesktop oder SSH speichern und nach Vorschau mit dem Windows-Programm starten – ohne gespeicherte Passwörter.",
        Folder = "Fernzugriff",
        FillHeight = true,
        GroupLevels = new() { ["Verbindung"] = 0, ["Neu"] = 0, ["Ansicht"] = 0 },
        Templates =
        [
            new("leer", "Meine Verbindungen", "Mit der ersten Verbindung beginnen", Fernzugriff.Neu),
            new("beispiel", "Beispiel: Zuhause und Büro", "Büro-PC per Remotedesktop, Raspberry Pi per SSH", Fernzugriff.Beispiel),
        ],
        Ribbon =
        [
            ("Verbindung", [
                new ProgramCmd("fz-verbinden", "Verbinden …", d => FzVerbindenPlan(d), Primary: true, Tip: "Erst Vorschau, dann „Ja, ausführen“ – startet die Windows-Remotedesktopverbindung bzw. ssh (Strg+Eingabe)") { NurPerson = true },
                new ProgramCmd("fz-testen", "Erreichbar?", d => _ = FzTesten(d), Tip: "Kurz prüfen, ob Adresse und Port antworten – ohne Anmeldung") { NurPerson = true },
                new ProgramCmd("fz-import", "Importieren …", d => _ = FzImportWaehlen(d), Tip: ".rdp-Datei, SSH-Konfiguration (config) oder Profil-Datei (.json)", Level: 1) { NurPerson = true },
                new ProgramCmd("fz-kopie", "Duplizieren", d => FzDuplizieren(d), Level: 1) { NurPerson = true },
                new ProgramCmd("fz-del", "Löschen", d => { if (FzGewaehlt(d) is { } p) FzLoeschen(d, p.Id); }, Level: 1) { NurPerson = true },
            ]),
            ("Neu", [
                new ProgramCmd("fz-neu-rdp", "Neuer Remotedesktop", d => FzNeu(d, "rdp"), Tip: "Zu einem Windows-PC (Windows Pro am Ziel)") { NurPerson = true },
                new ProgramCmd("fz-neu-ssh", "Neue SSH-Verbindung", d => FzNeu(d, "ssh"), Tip: "Zu Linux, Raspberry Pi, NAS oder Server") { NurPerson = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("fz-v-liste", "Verbindungen", d => FzSetMode(d, 0)) { NurPerson = true },
                new ProgramCmd("fz-v-pc", "Dieser PC", d => { FzSetMode(d, 1); _ = FzPcLesen(d); }, Tip: "Ist dieser PC von anderen erreichbar? Nur anzeigen.") { NurPerson = true },
            ]),
        ],
        Exports =
        [
            new("rdp", "Gewählte Verbindung (.rdp)", ".rdp", (d, f) => FzRdpExport(d, f)),
            new("json", "Alle Verbindungen (JSON, ohne Passwörter)", ".json", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Fernzugriff.ProfileJson(FzBuchVon(d)), new System.Text.UTF8Encoding(false)))),
            new("ssh", "SSH-Konfiguration (für .ssh/config)", ".conf", (d, f) => FzSshExport(d, f)),
            new("csv", "Verbindungsliste (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Fernzugriff.Csv(FzBuchVon(d)), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2,
        SimplePrefer = ["fz-verbinden", "fz-neu-rdp", "fz-neu-ssh", "fz-testen"],
        KiActions = [FzKiAnlegen],
        KiCheck = FzKiCheck,
        KiLocked = ["profile", "eigenerPc"],
        KiView = d => Fernzugriff.Json(Fernzugriff.KiSicht(Fernzugriff.Lesen(d))), // T-0821k W3: Rechner, Adressen, Benutzer und Schlüsselpfade geschwärzt; T-0821k4: ohne Namen, Gruppen und Notizen
        KiNurSicht = true, KiSichtExporte = ["csv"],
        KiHint = "In „Fernzugriff“ legst du mit „profil.anlegen“ genau eine neue Verbindung an: art (rdp für Windows-PCs, ssh für Linux, Raspberry Pi, NAS), name, host (Rechnername oder IP), port (optional), benutzer (optional). "
               + "Du verbindest nie, trägst keine Schlüssel oder Passwörter ein und änderst bestehende Verbindungen nicht; du siehst sie nur als „Profil 1“, „Profil 2“ … ohne Adresse und Notiz. Schreib nicht mit „dokument.setzen“ in die Verbindungen. „profil.anlegen“ ist der einzige Schritt: danach plane nichts weiter.",
        Menus = d =>
        [
            new("Verbindung",
            [
                new("fz-key-verbinden", "Verbinden …", () => ProgramRun(FernKey, () => FzVerbindenPlan(d)), "Strg+Eingabe"),
                new("fz-key-testen", "Erreichbar?", () => ProgramRun(FernKey, () => _ = FzTesten(d)), "F5"),
                new("fz-key-pc", "Dieser PC", () => { FzSetMode(d, 1); _ = FzPcLesen(d); }, "Strg+Umschalt+P"),
                new("fz-key-windows", "Remotedesktop in Windows-Einstellungen", () => ProgramRun(FernKey, () => GtWindowsWeg(FernKey, "ms-settings:remotedesktop")), "Strg+Umschalt+W"),
            ]),
        ],
        FirstStep = new("Erste Verbindung anlegen", "Remotedesktop zu einem Windows-PC oder SSH zu einem Raspberry Pi, NAS oder Server. Passwörter speichert Trendo nicht – die fragt Windows beim Verbinden.",
            d => FzNeu(d, "rdp"), d => FzBuchVon(d).Profile.Count == 0) { Befehl = "fz-neu-rdp" },
        Workspace = FzWorkspace, DataCheck = d => FzBuchVon(d),
        Properties = FzProperties,
        Status = d =>
        {
            var b = FzBuchVon(d);
            return $"{b.Profile.Count(x => x.Art == "rdp")} Remotedesktop · {b.Profile.Count(x => x.Art == "ssh")} SSH · {b.Profile.Count(x => x.Erreichbar == "ja")} zuletzt erreichbar · keine Passwörter gespeichert";
        },
        Help = "Verbindung anlegen, Adresse und Benutzer eintragen, „Verbinden …“: Trendo zeigt, was es startet, und öffnet nach „Ja“ die Windows-Remotedesktopverbindung (mstsc) bzw. ssh in einem eigenen Fenster. "
             + "Passwörter fragt Windows bzw. ssh selbst – Trendo speichert keine. SSH-Schlüssel nur als Pfad zur Datei (Inhalt bleibt, wo er ist). Laufwerke im Fernrechner zeigen ist aus Sicherheitsgründen aus. "
             + "„Dieser PC“ zeigt nur, ob andere diesen PC erreichen könnten. " + Fernzugriff.KeinEinschalten + " Import: .rdp-Dateien, SSH-config und Trendo-JSON – Passwörter und Startbefehle darin werden verworfen.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control FzWorkspace(ProgramDocument d)
    {
        var b = FzBuchVon(d); var mode = FzModeOf(d);
        var kopf = GtAnsichten(FernKey, "fz", FzModes, mode, i => { _fzMode[d.Id] = i; if (i == 1 && b.EigenerPc is null) _ = FzPcLesen(d); }, i => i == 0 ? $"Verbindungen ({b.Profile.Count})" : "Dieser PC");
        Control body = mode == 1 ? FzPcView(d, b) : FzListeView(d, b);
        var grid = WorkSurface.Mark(GtRahmen("fz-work", FernKey, "fz", kopf, body), "Verbindungsliste mit Gruppen und Details (wie Remote Desktop Manager)");
        BueroFileDrop(grid, FernKey, f => FzImportExt.Contains(Path.GetExtension(f).ToLowerInvariant()), ".rdp-Dateien, SSH-config oder Profil-Dateien (.json)", (doc, files) => ProgramRun(FernKey, () => { foreach (var f in files) FzImport(doc, f); }));
        return grid;
    }

    Control FzListeView(ProgramDocument d, FzBuch b)
    {
        var sel = FzGewaehlt(d);
        var left = new StackPanel { Name = "fz-liste", Spacing = 2 };
        if (b.Profile.Count == 0) left.Children.Add(P("Noch keine Verbindung. Oben „Neuer Remotedesktop“ oder „Neue SSH-Verbindung“ – oder eine .rdp-Datei hierher ziehen.", Muted));
        foreach (var g in b.Profile.GroupBy(p => p.Gruppe.Length > 0 ? p.Gruppe : "Ohne Gruppe").OrderBy(g => g.Key == "Ohne Gruppe").ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
        {
            left.Children.Add(H($"{g.Key} ({g.Count()})", Schrift.Zwischentitel));
            foreach (var p in g)
            {
                var pid = p.Id; var idx = b.Profile.IndexOf(p);
                var unter = $"{(p.Art == "ssh" ? "SSH" : "Remotedesktop")} · {(p.Benutzer.Length > 0 ? p.Benutzer + "@" : "")}{(p.Host.Length > 0 ? p.Host : "(ohne Adresse)")}" + (p.Erreichbar switch { "ja" => " · erreichbar", "nein" => " · nicht erreichbar", _ => "" });
                var row = GtListenZeile("fz-item-" + idx, p.Name, unter, p.Id == sel?.Id, p.Erreichbar == "nein" || Fernzugriff.Pruefen(p).Count > 0, $"{p.Name}, {unter}", () => { _fzSel[d.Id] = pid; Show(FernKey); });
                row.DoubleTapped += (_, _) => { _fzSel[d.Id] = pid; ProgramRun(FernKey, () => FzVerbindenPlan(d)); };
                row.ContextMenu = BueroMenu(FernKey, "fz-item-menu-" + idx, () => _fzSel[d.Id] = pid,
                    ("fz-m-verbinden", "Verbinden …", () => FzVerbindenPlan(d), Fernzugriff.Pruefen(p).Count == 0),
                    ("fz-m-testen", "Erreichbar?", () => _ = FzTesten(d), Fernzugriff.GueltigerHost(p.Host)),
                    ("fz-m-kopie", "Duplizieren", () => FzDuplizieren(d), true),
                    ("-", "", () => { }, true),
                    ("fz-m-del", "Löschen", () => FzLoeschen(d, pid), true));
                left.Children.Add(row);
            }
        }
        Control right = sel is null ? P("Leg oben eine Verbindung an.", Muted) : FzDetail(d, sel);
        return GtZweiSpalten("fz", left, right);
    }

    Control FzDetail(ProgramDocument d, FzProfil p)
    {
        var sp = new StackPanel { Name = "fz-detail", Spacing = Raster.A8, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(H((p.Art == "ssh" ? "SSH: " : "Remotedesktop: ") + p.Name, Schrift.Zwischentitel));
        foreach (var f in Fernzugriff.Pruefen(p)) sp.Children.Add(new TextBlock { Text = f, Foreground = K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        var z1 = new WrapPanel();
        z1.Children.Add(GeldBeschriftet("Name", GeldFeld(FernKey, "fz-f-name", p.Name, "Name der Verbindung", v => FzFeld(d, "name", v), 220)));
        z1.Children.Add(GeldBeschriftet("Gruppe", GeldFeld(FernKey, "fz-f-gruppe", p.Gruppe, "Gruppe (z. B. Zuhause, Arbeit)", v => FzFeld(d, "gruppe", v), 150)));
        sp.Children.Add(z1);
        var z2 = new WrapPanel();
        z2.Children.Add(GeldBeschriftet("Adresse", GeldFeld(FernKey, "fz-f-host", p.Host, "Rechnername oder IP-Adresse", v => FzFeld(d, "host", v), 240)));
        z2.Children.Add(GeldBeschriftet("Port", GeldFeld(FernKey, "fz-f-port", p.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), "Port", v => FzFeld(d, "port", v), 80)));
        z2.Children.Add(GeldBeschriftet("Benutzer", GeldFeld(FernKey, "fz-f-benutzer", p.Benutzer, p.Art == "rdp" ? "Benutzer (auch DOMÄNE\\name)" : "Benutzer", v => FzFeld(d, "benutzer", v), 180)));
        sp.Children.Add(z2);
        CheckBox Haken(string name, string text, bool wert, string feld, string? tip = null)
        {
            var c = new CheckBox { Name = name, IsChecked = wert, Content = text, Margin = new Thickness(0, 0, Raster.A16, 0) };
            AutomationProperties.SetName(c, text); if (tip is not null) ToolTip.SetTip(c, tip);
            c.IsCheckedChanged += (_, _) => { if ((c.IsChecked == true) != wert) ProgramRun(FernKey, () => FzFeld(d, feld, c.IsChecked == true ? "ja" : "nein")); };
            return c;
        }
        if (p.Art == "rdp")
        {
            sp.Children.Add(H("Anzeige und Freigaben", Schrift.Zwischentitel));
            var z3 = new WrapPanel();
            z3.Children.Add(Haken("fz-f-vollbild", "Vollbild", p.Vollbild, "vollbild"));
            z3.Children.Add(Haken("fz-f-monitore", "Alle Monitore", p.MehrereMonitore, "monitore"));
            z3.Children.Add(Haken("fz-f-zwischenablage", "Zwischenablage teilen", p.Zwischenablage, "zwischenablage"));
            z3.Children.Add(Haken("fz-f-drucker", "Drucker mitnehmen", p.Drucker, "drucker"));
            z3.Children.Add(Haken("fz-f-laufwerke", "Laufwerke zeigen", p.Laufwerke, "laufwerke", "Deine Laufwerke sind dann im Fernrechner sichtbar – nur bei eigenen, vertrauenswürdigen Rechnern."));
            sp.Children.Add(z3);
            if (!p.Vollbild)
                sp.Children.Add(new WrapPanel { Children = {
                    GeldBeschriftet("Breite", GeldFeld(FernKey, "fz-f-breite", p.Breite.ToString(System.Globalization.CultureInfo.InvariantCulture), "Fensterbreite in Pixeln", v => FzFeld(d, "breite", v), 80)),
                    GeldBeschriftet("Höhe", GeldFeld(FernKey, "fz-f-hoehe", p.Hoehe.ToString(System.Globalization.CultureInfo.InvariantCulture), "Fensterhöhe in Pixeln", v => FzFeld(d, "hoehe", v), 80)) } });
            var ton = new ComboBox { Name = "fz-f-ton", ItemsSource = new[] { "Ton hier abspielen", "Ton am Fernrechner", "Kein Ton" }, SelectedIndex = p.Ton switch { "dort" => 1, "aus" => 2, _ => 0 }, MinWidth = 190 };
            AutomationProperties.SetName(ton, "Ton");
            ton.SelectionChanged += (_, _) => { var v = ton.SelectedIndex switch { 1 => "dort", 2 => "aus", _ => "hier" }; if (v != p.Ton) ProgramRun(FernKey, () => FzFeld(d, "ton", v)); };
            sp.Children.Add(new WrapPanel { Children = { GeldBeschriftet("Ton", ton), GeldBeschriftet("Remotedesktop-Gateway (optional)", GeldFeld(FernKey, "fz-f-gateway", p.Gateway, "Gateway-Adresse", v => FzFeld(d, "gateway", v), 220)) } });
        }
        else
        {
            sp.Children.Add(H("Anmeldung", Schrift.Zwischentitel));
            var zs = new WrapPanel();
            zs.Children.Add(GeldBeschriftet("Schlüsseldatei (optional)", GeldFeld(FernKey, "fz-f-schluessel", p.Schluessel, "Pfad zum privaten Schlüssel", v => FzFeld(d, "schluessel", v), 320)));
            zs.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, Raster.A8), Children = { GeldKnopf("fz-f-schluessel-waehlen", "Schlüssel wählen …", () => _ = FzSchluesselWaehlen(d), "Datei auswählen – Trendo prüft sie und merkt sich nur den Pfad") } });
            sp.Children.Add(zs);
            sp.Children.Add(P("Trendo merkt sich nur den Pfad und prüft, dass es ein privater OpenSSH-Schlüssel ist. Der Inhalt wird nie gespeichert oder angezeigt.", Muted));
            sp.Children.Add(GeldBeschriftet("Über Sprung-Rechner (optional)", GeldFeld(FernKey, "fz-f-sprung", p.Sprung, "Sprung-Rechner, z. B. benutzer@bastion.example", v => FzFeld(d, "sprung", v), 260)));
        }
        sp.Children.Add(GeldBeschriftet("Notiz", GeldFeld(FernKey, "fz-f-notiz", p.Notiz, "Notiz zur Verbindung", v => FzFeld(d, "notiz", v), 420, multi: true)));
        var k = new WrapPanel();
        k.Children.Add(GeldKnopf("fz-d-verbinden", "Verbinden …", () => ProgramRun(FernKey, () => FzVerbindenPlan(d)), "Erst Vorschau, dann „Ja, ausführen“"));
        k.Children.Add(GeldKnopf("fz-d-testen", "Erreichbar?", () => ProgramRun(FernKey, () => _ = FzTesten(d)), "Kurze Probe auf Adresse und Port"));
        sp.Children.Add(k);
        if (p.Geprueft.Length > 0) sp.Children.Add(GtZeile("fz-d-erreichbar", $"Zuletzt geprüft {GeraeteZeit.Text(p.Geprueft)}: {(p.Erreichbar == "ja" ? "erreichbar" : "nicht erreichbar")}", p.Erreichbar == "ja"));
        return sp;
    }

    Control FzPcView(ProgramDocument d, FzBuch b)
    {
        var sp = new StackPanel { Name = "fz-pc", Spacing = Raster.A8, MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(H("Ist dieser PC von anderen erreichbar?", Schrift.Zwischentitel));
        if (b.EigenerPc is not { } e) sp.Children.Add(P("Noch nicht gelesen – „Neu lesen“.", Muted));
        else
        {
            var i = 0;
            foreach (var (ok, text) in Fernzugriff.EigenerPcText(e)) sp.Children.Add(GtZeile("fz-pc-" + i++, text, ok));
            sp.Children.Add(P("Stand " + GeraeteZeit.Text(e.Zeit), Muted));
        }
        sp.Children.Add(new TextBlock { Name = "fz-pc-ehrlich", Text = Fernzugriff.KeinEinschalten, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, Raster.A8, 0, 0) });
        sp.Children.Add(P("Sicherer als eine Portfreigabe im Router: ein VPN (z. B. das der FRITZ!Box oder WireGuard). Trendo richtet beides nicht ein.", Muted));
        sp.Children.Add(new WrapPanel { Children = {
            GeldKnopf("fz-pc-neu", "Neu lesen", () => _ = FzPcLesen(d), "Nur lesen – ändert nichts"),
            GeldKnopf("fz-pc-windows", "Remotedesktop in Windows-Einstellungen", () => ProgramRun(FernKey, () => GtWindowsWeg(FernKey, "ms-settings:remotedesktop")), "Dort kann eine erwachsene Person Remotedesktop selbst einschalten") } });
        return GeldKarte(new ScrollViewer { Content = sp, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "fz-pc-karte");
    }

    Control FzProperties(ProgramDocument d)
    {
        var b = FzBuchVon(d);
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Sicherheit", Schrift.Zwischentitel));
        sp.Children.Add(GtZeile("fz-p-passwort", "Keine Passwörter gespeichert – Windows bzw. ssh fragt beim Verbinden.", true));
        sp.Children.Add(GtZeile("fz-p-laufwerke", b.Profile.Any(p => p.Laufwerke) ? (b.Profile.Count(p => p.Laufwerke) is var nl && nl == 1 ? "1 Verbindung zeigt" : $"{nl} Verbindungen zeigen") + " deine Laufwerke im Fernrechner." : "Keine Verbindung gibt Laufwerke frei.", !b.Profile.Any(p => p.Laufwerke)));
        sp.Children.Add(P("Trendo startet nur die Windows-Programme mstsc und ssh – keine Fremdsoftware, keine Portfreigabe, keine Firewall-Regel.", Muted));
        sp.Children.Add(H("Verlauf", Schrift.Zwischentitel));
        var log = new StackPanel { Name = "fz-protokoll", Spacing = 2 };
        foreach (var e in b.Protokoll.AsEnumerable().Reverse().Take(8)) log.Children.Add(new TextBlock { Text = $"{GeraeteZeit.Text(e.Zeit)}: {e.Text}", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (b.Protokoll.Count == 0) log.Children.Add(P("Noch nichts.", Muted));
        sp.Children.Add(log);
        return sp;
    }
}
