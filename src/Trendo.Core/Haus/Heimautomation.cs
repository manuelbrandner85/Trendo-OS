using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Sys.Geraete;

namespace Trendo.Core.Haus;

public sealed class HsRaum { public string Id { get; set; } = ""; public string Name { get; set; } = ""; }

public sealed class HsGeraet
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Raum { get; set; } = "";
    /// <summary>Kennung wie in Home Assistant, z. B. light.flur.</summary>
    public string Entity { get; set; } = "";
    /// <summary>Zuletzt gelesener oder eingetragener Zustand; Startwert im Probelauf.</summary>
    public string Zustand { get; set; } = "";
    public string Einheit { get; set; } = "";
    public string ThemaLesen { get; set; } = "";
    public string ThemaSchalten { get; set; } = "";
    public string Bereich => Entity.Split('.')[0];
}

/// <summary>Ein Baustein eines Ablaufs. Wenn: zeit, sonne, zustand, zahl. Und: zustand, zahl, uhrzeit. Dann: schalten, wert, warten, melden.</summary>
public sealed class HsBaustein
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "";
    public string Entity { get; set; } = "";
    /// <summary>Zustand, sunrise/sunset oder ein/aus/um.</summary>
    public string Wert { get; set; } = "";
    public double? Ueber { get; set; }
    public double? Unter { get; set; }
    public string Zeit { get; set; } = "";
    public string Bis { get; set; } = "";
    /// <summary>Dauer („seit …“, warten) oder Abstand zur Sonne; darf dort negativ sein.</summary>
    public double Minuten { get; set; }
    public List<string> Tage { get; set; } = [];
    /// <summary>Auslöser „zustand“ ohne Zustand: auch reine Einzelwerte wie Helligkeit oder Lautstärke lösen aus (in Home Assistant: kein „to“).</summary>
    public bool AuchEinzelwerte { get; set; }
    public string Text { get; set; } = "";
}

public sealed class HsAblauf
{
    public string Id { get; set; } = "";
    public string HaId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Beschreibung { get; set; } = "";
    public bool Aktiv { get; set; } = true;
    public string Modus { get; set; } = "single";
    public List<HsBaustein> Wenn { get; set; } = [];
    public List<HsBaustein> Und { get; set; } = [];
    public List<HsBaustein> Dann { get; set; } = [];
}

public sealed class HsEreignis { public string Id { get; set; } = ""; public string Zeit { get; set; } = ""; public string Entity { get; set; } = ""; public string Zustand { get; set; } = ""; }

public sealed class HsBuch
{
    public string Titel { get; set; } = "";
    /// <summary>„ha“ oder „mqtt“.</summary>
    public string Verbindung { get; set; } = "ha";
    public string Adresse { get; set; } = "";
    public string Benutzer { get; set; } = "";
    public string Gelesen { get; set; } = "";
    public string Aufgang { get; set; } = "07:00";
    public string Untergang { get; set; } = "18:30";
    public string Wochentag { get; set; } = "mon";
    public List<HsRaum> Raeume { get; set; } = [];
    public List<HsGeraet> Geraete { get; set; } = [];
    public List<HsAblauf> Ablaeufe { get; set; } = [];
    public List<HsEreignis> Ereignisse { get; set; } = [];
}

public sealed record HsZustand(string Entity, string Zustand, string Name, string Einheit);
/// <summary>Ziel einer Anbindung, geprüft: Adresse nur verschlüsselt oder im eigenen Netz.</summary>
public sealed record HsZiel(string Art, Uri Adresse, string Benutzer);

/// <summary>T-0823a STUDIO-SMARTHOME-01 „Heimautomation“: Räume, Geräte und Abläufe „Wenn, Und, Dann“. Probelauf in <see cref="HeimProbelauf"/>, Home-Assistant-YAML in <see cref="HeimYaml"/>.
/// Abgrenzung: „Geräte überwachen“ (SPEC-10) sammelt Messwerte; hier geht es um Räume, Schalten und Abläufe. Der Kern selbst greift nie aufs Netz zu.</summary>
public static partial class Heimautomation
{
    public static readonly (string Bereich, string Name, string Start)[] Arten =
        [("light", "Licht", "off"), ("switch", "Steckdose", "off"), ("cover", "Rollladen", "open"), ("climate", "Heizung", "heat"), ("binary_sensor", "Melder", "off"), ("sensor", "Messwert", "20"), ("lock", "Türschloss", "locked"), ("fan", "Lüfter", "off"), ("media_player", "Fernseher oder Lautsprecher", "off"), ("input_boolean", "Schalter in Home Assistant", "off"), ("number", "Zahlenwert", "0")];
    public static readonly string[] Schaltbar = ["light", "switch", "cover", "lock", "fan", "media_player", "input_boolean", "climate", "humidifier", "siren", "scene", "script"];
    public static readonly string[] Wochentage = ["mon", "tue", "wed", "thu", "fri", "sat", "sun"];
    public static readonly string[] WochentageDe = ["Mo", "Di", "Mi", "Do", "Fr", "Sa", "So"];
    public static readonly (string Id, string Name)[] Modi = [("single", "Nicht doppelt starten"), ("restart", "Neu beginnen"), ("queued", "Danach noch einmal"), ("parallel", "Gleichzeitig")];
    public const string Hinweis = "Arbeiten an 230 Volt macht eine Elektrofachkraft.";

    public static readonly FachQuelle[] Quellen =
    [
        new("Abläufe", "triggers, conditions, actions", "home-assistant.io/docs/automation/yaml", "abgerufen 07.12.2026"),
        new("Verbindung", "GET /api/states, POST /api/services/…", "Home Assistant REST API, Entwicklerseiten", "abgerufen 07.12.2026"),
    ];

    [GeneratedRegex(@"^[a-z0-9_]{1,40}\.[a-z0-9_]{1,120}\z")] private static partial Regex EntityMuster();
    [GeneratedRegex(@"(^|\.)([0-9]+|0x[0-9a-f]*)\.?\z", RegexOptions.IgnoreCase)] private static partial Regex Zahlenadresse();
    public static bool GueltigeEntity(string? s) => EntityMuster().IsMatch(s ?? "");

    // ---------------- Dokument ----------------

    public static HsBuch Lesen(JsonObject o)
    {
        var b = BizJson.From<HsBuch>(o);
        static BizDatenException Kaputt(string was) => new(was + " Trendo hat nichts überschrieben.");
        if (b.Geraete.FirstOrDefault(g => !GueltigeEntity(g.Entity)) is { } x) throw Kaputt($"Gerät „{x.Name}“ hat eine ungültige Kennung.");
        if (b.Geraete.GroupBy(g => g.Entity).FirstOrDefault(g => g.Count() > 1) is { } d) throw Kaputt($"Die Kennung {d.Key} ist doppelt.");
        if (b.Verbindung is not ("ha" or "mqtt") || !Wochentage.Contains(b.Wochentag) || b.Ablaeufe.Any(a => Modi.All(m => m.Id != a.Modus)) || Bausteine(b).Any(x => x.Tage.Any(t => !Wochentage.Contains(t)))) throw Kaputt("Die Datei enthält ungültige Einstellungen.");
        return b;
    }
    public static JsonObject Json(HsBuch b) => BizJson.To(b);
    public static JsonObject Neu() => Json(new HsBuch { Titel = "Mein Zuhause" });

    public static HsRaum NeuerRaum(HsBuch b, string name)
    {
        name = GeraeteRechte.Einzeilig(name, 60); if (name.Length == 0) { var n = 1; while (b.Raeume.Any(r => r.Name == "Raum " + n)) n++; name = "Raum " + n; }
        if (b.Raeume.FirstOrDefault(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } da) return da;
        var r = new HsRaum { Id = BizJson.NewId("hr"), Name = name }; b.Raeume.Add(r); return r;
    }

    static string Slug(string s)
    {
        var t = s.ToLowerInvariant().Replace("ä", "a").Replace("ö", "o").Replace("ü", "u").Replace("ß", "ss");
        t = Regex.Replace(t, "[^a-z0-9]+", "_").Trim('_'); return t.Length == 0 ? "geraet" : t.Length > 60 ? t[..60] : t;
    }

    public static HsGeraet NeuesGeraet(HsBuch b, string bereich, string name, string raumId, string? entity = null)
    {
        if (b.Geraete.Count >= 2000) throw new InvalidOperationException("Mehr als 2000 Geräte gehen nicht.");
        var art = Arten.FirstOrDefault(a => a.Bereich == bereich);
        name = GeraeteRechte.Einzeilig(name, 80); if (name.Length == 0) { var n = 1; while (b.Geraete.Any(g => g.Name == $"{art.Name} {n}")) n++; name = $"{art.Name ?? "Gerät"} {n}"; }
        var basis = entity ?? bereich + "." + Slug(name); var e = basis; for (var i = 2; entity is null && b.Geraete.Any(g => g.Entity == e); i++) e = basis + "_" + i;
        if (!GueltigeEntity(e)) throw new ArgumentException($"„{GeraeteRechte.Einzeilig(e, 60)}“ ist keine gültige Kennung (Muster: light.flur).");
        if (b.Geraete.Any(g => g.Entity == e)) throw new ArgumentException($"Die Kennung {e} gibt es schon.");
        var neu = new HsGeraet { Id = BizJson.NewId("hg"), Name = name, Raum = raumId, Entity = e, Zustand = entity is null ? art.Start ?? "" : "", Einheit = bereich == "sensor" && entity is null ? "°C" : "" };
        b.Geraete.Add(neu); return neu;
    }

    /// <summary>Kennung ändern und in allen Abläufen mitziehen.</summary>
    public static void Umbenennen(HsBuch b, HsGeraet g, string neu)
    {
        if (!GueltigeEntity(neu)) throw new ArgumentException("Kennung wie in Home Assistant, z. B. light.flur – nur kleine Buchstaben, Ziffern und _.");
        if (b.Geraete.Any(x => x != g && x.Entity == neu)) throw new ArgumentException($"Die Kennung {neu} gibt es schon.");
        foreach (var x in Bausteine(b).Where(x => x.Entity == g.Entity)) x.Entity = neu;
        foreach (var x in b.Ereignisse.Where(x => x.Entity == g.Entity)) x.Entity = neu;
        g.Entity = neu;
    }
    static IEnumerable<HsBaustein> Bausteine(HsBuch b) => b.Ablaeufe.SelectMany(a => a.Wenn.Concat(a.Und).Concat(a.Dann));

    public static string NameVon(HsBuch b, string entity) => b.Geraete.FirstOrDefault(g => g.Entity == entity)?.Name ?? (entity.Length > 0 ? entity : "(Gerät wählen)");

    // ---------------- Texte ----------------

    public static string ZustandText(string z, string bereich = "", string einheit = "") => z switch
    {
        "" => "unbekannt", "on" => bereich == "binary_sensor" ? "ausgelöst" : "an", "off" => bereich == "binary_sensor" ? "ruhig" : "aus", "open" => "offen", "closed" => "geschlossen", "locked" => "abgeschlossen", "unlocked" => "aufgeschlossen",
        "heat" => "heizt", "home" => "zu Hause", "not_home" => "unterwegs", "unavailable" => "nicht erreichbar", "unknown" => "unbekannt", "playing" => "spielt", "idle" => "bereit", _ => z.Replace('.', ',') + (einheit.Length > 0 && double.TryParse(z, NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? " " + einheit : ""),
    };
    public static string SchaltText(string bereich, string wert) => (bereich, wert) switch { ("cover", "ein") => "öffnen", ("cover", "aus") => "schließen", ("lock", "ein") => "aufschließen", ("lock", "aus") => "abschließen", ("scene" or "script", _) => "starten", (_, "ein") => "einschalten", (_, "aus") => "ausschalten", _ => "umschalten" };

    static string Dauer(double min) => min == 1 ? "1 Minute" : min is > 0 and < 1 ? $"{HausZahl.Text(min * 60, 0)} Sekunden" : $"{HausZahl.Text(min)} Minuten";
    public static string Satz(HsBuch b, HsBaustein x, string teil)
    {
        var ber = x.Entity.Split('.')[0]; var n = NameVon(b, x.Entity); var einheit = b.Geraete.FirstOrDefault(g => g.Entity == x.Entity)?.Einheit ?? ""; einheit = einheit.Length > 0 ? " " + einheit : "";
        var seit = x.Minuten > 0 ? $" seit {Dauer(x.Minuten)}" : "";
        string Grenze() => (x.Ueber, x.Unter) switch { ({ } u, { } o) => $"zwischen {HausZahl.Text(u)} und {HausZahl.Text(o)}{einheit}", ({ } u, null) => $"über {HausZahl.Text(u)}{einheit}", (null, { } o) => $"unter {HausZahl.Text(o)}{einheit}", _ => "(Grenze fehlt)" };
        return x.Art switch
        {
            "zeit" => $"Um {x.Zeit} Uhr",
            "sonne" => (x.Minuten == 0 ? "Bei " : Dauer(Math.Abs(x.Minuten)) + (x.Minuten < 0 ? " vor " : " nach ")) + (x.Wert == "sunrise" ? "Sonnenaufgang" : "Sonnenuntergang"),
            "zustand" => teil == "wenn" && x.Wert.Length == 0 ? $"{n} ändert sich{(x.AuchEinzelwerte ? " (auch Einzelwerte wie Helligkeit)" : "")}" : $"{n}: {ZustandText(x.Wert, ber)}{seit}",
            "zahl" => $"{n} {Grenze()}{seit}",
            "uhrzeit" => (x.Zeit.Length > 0 && Sekunde(x.Zeit) == Sekunde(x.Bis) ? $"Rund um die Uhr ({x.Zeit} bis {x.Bis})" : x.Zeit.Length > 0 && x.Bis.Length > 0 ? $"Zwischen {x.Zeit} und {x.Bis} Uhr" : x.Zeit.Length > 0 ? $"Ab {x.Zeit} Uhr" : x.Bis.Length > 0 ? $"Vor {x.Bis} Uhr" : "Jede Uhrzeit") + (x.Tage.Count > 0 ? ", " + string.Join(" ", x.Tage.Select(t => WochentageDe[Math.Max(0, Array.IndexOf(Wochentage, t))])) : ""),
            "schalten" => $"{n} {SchaltText(ber, x.Wert)}",
            "wert" => $"{n} auf {(x.Ueber is { } w ? HausZahl.Text(w) : "?")}{(ber is "light" or "cover" ? " %" : ber == "climate" ? " °C" : "")}",
            "warten" => $"{Dauer(x.Minuten)} warten",
            "melden" => $"Meldung: {x.Text}",
            _ => "Unbekannter Baustein",
        };
    }

    /// <summary>Uhrzeit „7:30“ oder „07:30:15“ als Sekunde des Tages.</summary>
    public static int? Sekunde(string? s) => Regex.Match((s ?? "").Trim(), @"^([01]?[0-9]|2[0-3]):([0-5][0-9])(:([0-5][0-9]))?\z") is { Success: true } m ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 3600 + int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) * 60 + (m.Groups[4].Success ? int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : 0) : null;
    public static string Uhr(int sek) => $"{sek / 3600:00}:{sek / 60 % 60:00}" + (sek % 60 > 0 ? $":{sek % 60:00}" : "");

    // ---------------- Prüfung ----------------

    public static List<string> Pruefen(HsBuch b, HsAblauf a)
    {
        var l = new List<string>(); if (Modi.All(m => m.Id != a.Modus)) l.Add("Die Einstellung „Wenn er schon läuft“ ist ungültig.");
        if (a.Wenn.Count == 0) l.Add("Es fehlt ein Auslöser bei „Wenn“.");
        if (a.Dann.All(x => x.Art == "warten")) l.Add("Es fehlt eine Aktion bei „Dann“.");
        foreach (var (teil, x) in a.Wenn.Select(x => ("wenn", x)).Concat(a.Und.Select(x => ("und", x))).Concat(a.Dann.Select(x => ("dann", x))))
        {
            var t = Satz(b, x, teil); var ber = x.Entity.Split('.')[0];
            if (x.Art is "zustand" or "zahl" or "schalten" or "wert" && b.Geraete.All(g => g.Entity != x.Entity)) { l.Add($"„{t}“: Das Gerät fehlt."); continue; }
            if (x.Art is "zustand" or "zahl" or "schalten" or "wert" && !GueltigeEntity(x.Entity)) { l.Add($"„{t}“: Die Kennung ist ungültig."); continue; }
            if (x.Tage.Any(d => !Wochentage.Contains(d))) { l.Add($"„{t}“: Den Wochentag gibt es nicht."); continue; }
            if (x.Art is "zustand" or "zahl" && x.Minuten is < 0 or > MaxSeit) { l.Add($"„{t}“: „Seit“ geht von 0 bis {HausZahl.Text(MaxSeit / 60)} Stunden."); continue; }
            var f = (teil, x.Art) switch
            {
                ("wenn", "zeit") => Sekunde(x.Zeit) is null ? "Uhrzeit wie 07:30 eintragen." : null,
                ("wenn", "sonne") => x.Wert is "sunrise" or "sunset" && Math.Abs(x.Minuten) < 720 ? null : "Sonnenauf- oder -untergang wählen.",
                ("wenn", "zustand") => x.Minuten > 0 && x.Wert.Length == 0 ? "Für „seit“ braucht es einen Zustand." : null,
                ("und", "zustand") => x.Wert.Length == 0 ? "Zustand fehlt." : null,
                ("wenn" or "und", "zahl") => x.Ueber is null && x.Unter is null ? "Eine Grenze eintragen." : x.Ueber >= x.Unter ? "Die untere Grenze muss kleiner sein." : teil == "und" && x.Minuten != 0 ? "„Seit“ geht hier nicht." : null,
                ("und", "uhrzeit") => x.Zeit.Length > 0 && Sekunde(x.Zeit) is null || x.Bis.Length > 0 && Sekunde(x.Bis) is null ? "Uhrzeit wie 07:30 eintragen." : x.Zeit.Length + x.Bis.Length + x.Tage.Count == 0 ? "Uhrzeit oder Wochentag eintragen." : null,
                ("dann", "schalten") => !Schaltbar.Contains(ber) ? "Dieses Gerät lässt sich nicht schalten." : x.Wert is not ("ein" or "aus" or "um") || ber == "lock" && x.Wert == "um" || ber is "scene" or "script" && x.Wert != "ein" ? "Diese Schaltart geht hier nicht." : null,
                ("dann", "wert") => WertGrund(ber, x.Ueber),
                ("dann", "warten") => x.Minuten is > 0 and <= 1440 ? null : "1 Sekunde bis 24 Stunden.",
                ("dann", "melden") => x.Text.Trim().Length == 0 ? "Text fehlt." : null,
                _ => "Dieser Baustein passt hier nicht.",
            };
            if (f is not null) l.Add($"„{t}“: {f}");
        }
        return l;
    }
    const double MaxSeit = 999 * 60;
    static string? WertGrund(string bereich, double? w) => bereich switch { "light" or "cover" => w is >= 0 and <= 100 ? null : "0 bis 100 Prozent.", "climate" => w is >= 5 and <= 35 ? null : "5 bis 35 °C.", "number" => w is null ? "Wert fehlt." : null, _ => "Hier lässt sich kein Wert einstellen." };

    /// <summary>Dienst in Home Assistant und Zusatzdaten für einen Schalt- oder Wert-Baustein.</summary>
    public static (string Dienst, string? Feld, double? Wert) Dienst(HsBaustein x)
    {
        var b = x.Entity.Split('.')[0];
        if (x.Art == "wert") return b switch { "light" => ("light.turn_on", "brightness_pct", x.Ueber), "cover" => ("cover.set_cover_position", "position", x.Ueber), "climate" => ("climate.set_temperature", "temperature", x.Ueber), "number" => ("number.set_value", "value", x.Ueber), _ => throw new ArgumentException("Hier lässt sich kein Wert einstellen.") };
        return (b switch { "cover" => x.Wert switch { "ein" => "cover.open_cover", "aus" => "cover.close_cover", _ => "cover.toggle" }, "lock" => x.Wert switch { "ein" => "lock.unlock", "aus" => "lock.lock", _ => throw new ArgumentException("Ein Schloss lässt sich nicht umschalten.") },
            _ => b + (x.Wert switch { "ein" => ".turn_on", "aus" => ".turn_off", _ => ".toggle" }) }, null, null);
    }

    // ---------------- Verbindung ----------------

    /// <summary>Adresse prüfen: http(s) für Home Assistant, mqtt(s) für MQTT. Unverschlüsselt nur im eigenen Netz, damit der Zugang nicht lesbar durchs Internet geht.</summary>
    public static HsZiel Ziel(HsBuch b)
    {
        var t = b.Adresse.Trim(); var mqtt = b.Verbindung == "mqtt"; if (t.Length == 0) throw new ArgumentException("Trag zuerst die Adresse ein.");
        if (!t.Contains("://")) t = (mqtt ? "mqtt://" : "http://") + t;
        if (!Uri.TryCreate(t, UriKind.Absolute, out var u) || u.Host.Length == 0 || u.UserInfo.Length > 0 || u.Query.Length > 0 || u.Fragment.Length > 0 || u.AbsolutePath.Trim('/').Length > 0 || !(mqtt ? u.Scheme is "mqtt" or "mqtts" : u.Scheme is "http" or "https"))
            throw new ArgumentException(mqtt ? "Adresse wie 192.168.178.20 oder mqtt://nas.local:1883." : "Adresse wie http://homeassistant.local:8123.");
        if (u.Scheme is "http" or "mqtt" && !EigenesNetz(u.Host)) throw new ArgumentException($"{u.Host} liegt nicht im eigenen Netz. Dafür nur {(mqtt ? "mqtts" : "https")}://, sonst wäre dein Zugang mitlesbar.");
        return new(b.Verbindung, u.Port > 0 ? u : new UriBuilder(u) { Port = u.Scheme == "mqtts" ? 8883 : 1883 }.Uri, GeraeteRechte.Einzeilig(b.Benutzer, 100));
    }
    static readonly string[] Privat = ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "169.254.0.0/16", "fc00::/7", "fe80::/10", "::1/128"];
    public static bool EigenesNetz(string host)
    {
        host = host.Trim('[', ']').ToLowerInvariant();
        if (IpNetz.Adresse(host, out var v6, out var ip)) return Privat.Select(IpNetz.Lesen).Any(n => n.V6 == v6 && n.Enthaelt(ip));
        if (Zahlenadresse().IsMatch(host)) return false; // 134744072 und 0x08080808 sind andere Schreibweisen für 8.8.8.8
        return !host.Contains(':') && (!host.Contains('.') || new[] { ".local", ".fritz.box", ".home.arpa", ".lan", ".internal" }.Any(e => host.EndsWith(e, StringComparison.Ordinal)));
    }

    /// <summary>Gelesene Zustände übernehmen. Neue Geräte nur aus Bereichen, die das Studio kennt; sie stehen zuerst ohne Raum.</summary>
    public static (int Neu, int Aktuell) Uebernehmen(HsBuch b, IEnumerable<HsZustand> l)
    {
        int neu = 0, akt = 0;
        foreach (var z in l.Where(z => GueltigeEntity(z.Entity)))
        {
            var g = b.Geraete.FirstOrDefault(x => x.Entity == z.Entity);
            if (g is null) { if (b.Geraete.Count >= 2000 || Arten.All(a => a.Bereich != z.Entity.Split('.')[0])) continue; g = NeuesGeraet(b, z.Entity.Split('.')[0], z.Name.Length > 0 ? z.Name : z.Entity, "", z.Entity); neu++; } else akt++;
            g.Zustand = GeraeteRechte.Einzeilig(z.Zustand, 100); if (z.Einheit.Length > 0) g.Einheit = GeraeteRechte.Einzeilig(z.Einheit, 12);
        }
        b.Gelesen = GeraeteZeit.JetztIso(); return (neu, akt);
    }

    public static string NormZustand(string s) => s.Trim() switch { "ON" or "On" or "true" or "1" => "on", "OFF" or "Off" or "false" => "off", var x => GeraeteRechte.Einzeilig(x, 100) };

    public static string Csv(HsBuch b)
    {
        var sb = new StringBuilder("Gerät;Raum;Kennung;Zustand;Abläufe\r\n");
        foreach (var g in b.Geraete) sb.Append($"{ExportZelle.Csv(g.Name)};{ExportZelle.Csv(b.Raeume.FirstOrDefault(r => r.Id == g.Raum)?.Name ?? "")};{ExportZelle.Csv(g.Entity)};{ExportZelle.Csv(ZustandText(g.Zustand, g.Bereich, g.Einheit))};{b.Ablaeufe.Count(a => a.Wenn.Concat(a.Und).Concat(a.Dann).Any(x => x.Entity == g.Entity))}\r\n");
        return sb.ToString();
    }

    // ---------------- KI ----------------

    /// <summary>Die KI sieht nur Gerätearten – keine Namen, Räume, Kennungen, Zustände, Adresse oder Abläufe.</summary>
    public static HsBuch KiSicht(HsBuch b) => new() { Geraete = b.Geraete.Select((g, i) => new HsGeraet { Id = "geraet-" + (i + 1), Name = $"{Arten.FirstOrDefault(a => a.Bereich == g.Bereich).Name ?? "Gerät"} {i + 1}", Entity = $"{g.Bereich}.geraet_{i + 1}" }).ToList() };

    static HsGeraet Finde(HsBuch b, string wort, Func<HsGeraet, bool> passt)
    {
        wort = wort.Trim(); var l = b.Geraete.Where(passt).ToList();
        var g = l.FirstOrDefault(x => x.Name.Equals(wort, StringComparison.OrdinalIgnoreCase) || x.Entity == wort);
        if (g is null && Regex.Match(wort, @"(?:_| )([0-9]{1,4})\z") is { Success: true } m && int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) is var n && n >= 1 && n <= b.Geraete.Count && passt(b.Geraete[n - 1]) && KiSicht(b).Geraete[n - 1] is var k && (k.Name.Equals(wort, StringComparison.OrdinalIgnoreCase) || k.Entity == wort)) g = b.Geraete[n - 1];
        if (g is not null) return g;
        var worte = Regex.Split(wort.ToLowerInvariant(), @"[^\p{L}0-9]+").Where(w => w.Length > 2 && w is not ("das" or "der" or "die" or "den" or "dem" or "vom" or "zum" or "und")).ToList();
        var treffer = l.Where(x => worte.Count > 0 && worte.All(w => $"{x.Name} {b.Raeume.FirstOrDefault(r => r.Id == x.Raum)?.Name}".Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        return treffer.Count == 1 ? treffer[0] : throw new ArgumentException(treffer.Count == 0 ? $"Ein passendes Gerät „{GeraeteRechte.Einzeilig(wort, 60)}“ gibt es nicht." : $"„{GeraeteRechte.Einzeilig(wort, 60)}“ passt zu mehreren Geräten: {string.Join(", ", treffer.Take(4).Select(x => x.Name))}.");
    }

    /// <summary>KI-Fachaktion „ablauf.anlegen“: ein neuer, ausgeschalteter Ablauf mit einem Auslöser und einer Schaltaktion.</summary>
    public static HsAblauf KiAblauf(HsBuch b, IReadOnlyDictionary<string, string> a)
    {
        string T(string k) => GeraeteRechte.Einzeilig(a.GetValueOrDefault(k), 100);
        var aus = T("ausloeser").ToLowerInvariant(); var w = new HsBaustein { Id = BizJson.NewId("hb") }; var wert = T("wert");
        switch (aus)
        {
            case "zeit": w.Art = "zeit"; w.Zeit = Sekunde(wert.Replace("Uhr", "").Trim()) is { } s ? Uhr(s) : throw new ArgumentException($"„{wert}“ ist keine Uhrzeit wie 22:00."); break;
            case "sonnenuntergang" or "sonnenaufgang": w.Art = "sonne"; w.Wert = aus == "sonnenaufgang" ? "sunrise" : "sunset"; w.Minuten = wert.Length == 0 ? 0 : HausZahl.Lesen(Regex.Replace(wert, @"\s*(Minuten|min)\z", "", RegexOptions.IgnoreCase), "Minuten", -719, 719); break;
            case "geraet": w.Art = "zustand"; w.Entity = Finde(b, T("wenn_geraet"), _ => true).Entity; w.Wert = wert.ToLowerInvariant() switch { "an" or "ein" or "ausgelöst" or "bewegung" or "on" => "on", "aus" or "ruhig" or "off" => "off", "offen" or "auf" => w.Entity.StartsWith("binary_sensor", StringComparison.Ordinal) ? "on" : "open", "geschlossen" or "zu" => w.Entity.StartsWith("binary_sensor", StringComparison.Ordinal) ? "off" : "closed", var x => throw new ArgumentException($"Den Zustand „{x}“ kennt das Studio hier nicht.") }; break;
            default: throw new ArgumentException($"Den Auslöser „{aus}“ gibt es nicht (zeit, sonnenuntergang, sonnenaufgang, geraet).");
        }
        var akt = T("aktion").ToLowerInvariant() switch { "ein" or "an" or "einschalten" or "öffnen" or "auf" => "ein", "aus" or "ausschalten" or "schließen" or "zu" => "aus", var x => throw new ArgumentException($"Die Aktion „{x}“ gibt es nicht (ein, aus).") };
        var ziel = Finde(b, T("dann_geraet"), g => Schaltbar.Contains(g.Bereich)); if (ziel.Bereich == "lock") throw new ArgumentException("Abläufe für Türschlösser legst du selbst an.");
        var neu = new HsAblauf { Id = BizJson.NewId("ab"), Name = T("name") is { Length: > 0 } n ? n : $"{ziel.Name} {SchaltText(ziel.Bereich, akt)}", Aktiv = false, Wenn = [w], Dann = [new() { Id = BizJson.NewId("hb"), Art = "schalten", Entity = ziel.Entity, Wert = akt }] };
        b.Ablaeufe.Add(neu); return neu;
    }

    public static string? KiPruefen(HsBuch a, HsBuch b)
    {
        if (b.Ablaeufe.Count != a.Ablaeufe.Count && b.Ablaeufe.Count != a.Ablaeufe.Count + 1) return "Die KI darf je Auftrag genau einen Ablauf anlegen.";
        if (b.Ablaeufe.Count > a.Ablaeufe.Count)
        {
            var n = b.Ablaeufe[^1]; if (n.Aktiv) return "Ein Ablauf der KI beginnt ausgeschaltet."; if (n.Dann.Any(x => x.Entity.StartsWith("lock.", StringComparison.Ordinal))) return "Abläufe für Türschlösser legst du selbst an.";
            if (Pruefen(b, n) is { Count: > 0 } f) return f[0]; b.Ablaeufe.Remove(n);
        }
        return Json(a).ToJsonString() == Json(b).ToJsonString() ? null : "Die KI darf hier nur einen neuen Ablauf anlegen – Geräte, Räume und Verbindung bleiben.";
    }

    // ---------------- Beispiel ----------------

    /// <summary>Erfundenes Zuhause mit vier Räumen, vier Abläufen und einem Probetag.</summary>
    public static JsonObject Beispiel()
    {
        var b = new HsBuch { Titel = "Beispiel: Wohnung", Aufgang = "07:50", Untergang = "16:25" };
        string G(string raum, string ber, string name) => NeuesGeraet(b, ber, name, NeuerRaum(b, raum).Id).Entity;
        string flur = G("Flur", "light", "Licht Flur"), bew = G("Flur", "binary_sensor", "Bewegung Flur"), tuer = G("Flur", "binary_sensor", "Haustür"), wohn = G("Wohnzimmer", "light", "Stehlampe"), roll = G("Wohnzimmer", "cover", "Rollladen Wohnzimmer"), temp = G("Wohnzimmer", "sensor", "Temperatur Wohnzimmer");
        G("Wohnzimmer", "climate", "Heizung Wohnzimmer"); var kaffee = G("Küche", "switch", "Kaffeemaschine"); G("Küche", "light", "Licht Küche"); var luft = G("Bad", "fan", "Lüfter Bad"); var feucht = G("Bad", "sensor", "Feuchte Bad");
        b.Geraete[^1].Zustand = "55"; b.Geraete[^1].Einheit = "%"; b.Geraete.First(g => g.Entity == temp).Zustand = "20.5";
        static HsBaustein X(string art, string e = "", string w = "", double min = 0, string zeit = "", string bis = "", double? ueber = null, double? unter = null) => new() { Id = BizJson.NewId("hb"), Art = art, Entity = e, Wert = w, Minuten = min, Zeit = zeit, Bis = bis, Ueber = ueber, Unter = unter };
        void A(string n, HsBaustein[] wenn, HsBaustein[] und, HsBaustein[] dann, string modus = "single") => b.Ablaeufe.Add(new() { Id = BizJson.NewId("ab"), Name = n, Wenn = [.. wenn], Und = [.. und], Dann = [.. dann], Modus = modus });
        A("Flurlicht bei Bewegung", [X("zustand", bew, "on")], [X("uhrzeit", zeit: "16:00", bis: "08:00")], [X("schalten", flur, "ein"), X("warten", min: 5), X("schalten", flur, "aus")], "restart");
        A("Abend im Wohnzimmer", [X("sonne", w: "sunset", min: 15)], [], [X("schalten", roll, "aus"), X("wert", wohn, ueber: 60)]);
        var morgen = X("uhrzeit"); morgen.Tage = ["mon", "tue", "wed", "thu", "fri"]; A("Kaffee am Werktag", [X("zeit", zeit: "06:30")], [morgen], [X("schalten", kaffee, "ein"), X("warten", min: 45), X("schalten", kaffee, "aus")]);
        A("Bad lüften", [X("zahl", feucht, ueber: 70)], [], [X("schalten", luft, "ein"), X("warten", min: 20), X("schalten", luft, "aus")]);
        void E(string z, string e, string w) => b.Ereignisse.Add(new() { Id = BizJson.NewId("he"), Zeit = z, Entity = e, Zustand = w });
        E("07:05", bew, "on"); E("07:06", bew, "off"); E("07:15", feucht, "78"); E("07:40", feucht, "58"); E("12:30", bew, "on"); E("12:31", bew, "off"); E("17:45", tuer, "on"); E("17:46", bew, "on"); E("17:47", tuer, "off"); E("17:48", bew, "off");
        return Json(b);
    }
}
