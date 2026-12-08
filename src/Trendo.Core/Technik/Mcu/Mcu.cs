using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Sys;

namespace Trendo.Core.Technik.Mcu;

public sealed class McuTeil
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Rolle (z. B. „Signal“, „SDA“) → Pin des Boards.</summary>
    public Dictionary<string, string> Pins { get; set; } = [];
    /// <summary>Strom am Pin in mA; 0 = Vorgabe des Bauteils (bei LEDs aus dem Widerstand gerechnet).</summary>
    public double Ma { get; set; }
    public double Ohm { get; set; } = 220;
    /// <summary>Flussspannung der LED in Volt.</summary>
    public double Uf { get; set; } = 2;
    /// <summary>I2C-Adresse, z. B. „0x3C“.</summary>
    public string Adresse { get; set; } = "";
}

public sealed class McuProjekt
{
    public string Board { get; set; } = "uno";
    public List<McuTeil> Teile { get; set; } = [];
    public string Code { get; set; } = "";
    public List<string> Bibliotheken { get; set; } = [];
    public int Baud { get; set; } = 9600;
    public bool Wlan { get; set; }
    public string Notiz { get; set; } = "";
}

/// <param name="Volt">Signalpegel des Bauteils; 0 = passt sich dem Board an.</param>
public sealed record McuArt(string Id, string Name, (string Rolle, PinKann Braucht)[] Rollen, double Ma, double Volt, string Hinweis);
public sealed record McuBefund(bool Fehler, string Text, string Pin = "", string TeilId = "");

/// <summary>T-0823b: Mikrocontroller-Projekt – Bauteile auf Pins verteilen, Konflikte finden, Sketch erzeugen. Vorbilder nur nach Arbeitsweise: Arduino IDE, PlatformIO, Wokwi.
/// Abgrenzung: Schaltungen berechnen macht SPEC-02.</summary>
public static partial class Mcu
{
    public const int MaxTeile = 40, MaxCode = 400_000;
    public static readonly int[] Bauds = [300, 1200, 2400, 4800, 9600, 19200, 38400, 57600, 74880, 115200, 230400];
    const PinKann Aus = PinKann.Aus, Ein = PinKann.Ein;

    public static readonly McuArt[] Arten =
    [
        new("led", "LED mit Widerstand", [("Signal", Aus)], 0, 0, "Strom = (Boardspannung − Flussspannung) ÷ Widerstand."),
        new("led-dimmbar", "LED dimmbar", [("Signal", Aus | PinKann.Pwm)], 0, 0, "Braucht einen PWM-Pin."),
        new("taster", "Taster", [("Signal", Ein | PinKann.PullUp)], 0, 0, "Zwischen Pin und GND, der interne Pull-up hält den Pin auf High."),
        new("poti", "Drehregler (Poti)", [("Signal", PinKann.Analog)], 0, 0, "Außen an Boardspannung und GND, Mitte an den Pin."),
        new("analog", "Analoger Sensor", [("Signal", PinKann.Analog)], 0, 0, "Die Ausgangsspannung darf nicht über der Boardspannung liegen."),
        new("servo", "Servo", [("Signal", Aus)], 1, 0, "Jeder digitale Pin passt, PWM-Pins bleiben so frei. Strom für den Motor aus eigener 5-V-Quelle, GND verbinden."),
        new("summer", "Summer", [("Signal", Aus)], 10, 0, "Kleiner passiver Summer mit Widerstand. Strom im Datenblatt nachsehen."),
        new("relais", "Relaismodul", [("Signal", Aus)], 5, 0, "Nur Module mit Treiberstufe. 230 V anschließen darf nur eine Elektrofachkraft."),
        new("ultraschall", "Ultraschall-Sensor (5 V)", [("Trigger", Aus), ("Echo", Ein)], 1, 5, "Der Echo-Ausgang liefert 5 V."),
        new("i2c", "I2C-Modul (Display, Sensor)", [("SDA", PinKann.Sda), ("SCL", PinKann.Scl)], 3, 0, "Mehrere Module teilen sich SDA und SCL, jedes mit eigener Adresse."),
        new("sd", "SD-Karte (3,3 V)", [("CS", Aus), ("MOSI", PinKann.Mosi), ("MISO", PinKann.Miso), ("SCK", PinKann.Sck)], 1, 3.3, "Karten vertragen nur 3,3 V an den Signalen."),
        new("ausgang", "Eigener Ausgang", [("Signal", Aus)], 5, 0, "Strom aus dem Datenblatt eintragen. Motoren und Spulen nur über einen Treiber."),
        new("eingang", "Eigener Eingang", [("Signal", Ein)], 0, 0, "Signal darf nicht über der Boardspannung liegen."),
    ];
    public static McuArt ArtVon(string id) => Arten.FirstOrDefault(a => a.Id == id) ?? throw new ArgumentException("Dieses Bauteil kennt Trendo nicht. Möglich sind: " + string.Join(", ", Arten.Select(a => a.Id)) + ".");

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 ._+-]{0,62}\z", RegexOptions.CultureInvariant)] private static partial Regex BibMuster();
    [GeneratedRegex(@"^0x[0-7][0-9A-Fa-f]\z", RegexOptions.CultureInvariant)] private static partial Regex AdrMuster();
    public static bool BibliothekOk(string? s) => s is not null && BibMuster().IsMatch(s);

    public static JsonObject Json(McuProjekt p) => BizJson.To(p);

    public static McuProjekt Lesen(JsonNode? n)
    {
        var p = BizJson.From<McuProjekt>(n);
        if (p.Teile is null || p.Code is null || p.Bibliotheken is null || p.Notiz is null || p.Teile.Any(t => t?.Pins is null || t.Name is null || t.Adresse is null)) throw new BizDatenException("Im gespeicherten Projekt fehlen Angaben. Trendo hat nichts überschrieben.");
        foreach (var t in p.Teile) t.Id = DokumentIds.Sicher(t.Id);
        if (Problem(p) is { } g) throw new BizDatenException(g);
        return p;
    }

    public static string? Problem(McuProjekt p)
    {
        if (McuBoards.Alle.All(b => b.Id != p.Board)) return "Dieses Board kennt Trendo nicht.";
        if (p.Teile.Count > MaxTeile) return $"Höchstens {MaxTeile} Bauteile.";
        if (p.Code.Length > MaxCode) return "Der Sketch ist zu lang (höchstens 400.000 Zeichen).";
        if (!Bauds.Contains(p.Baud)) return "Diese Geschwindigkeit des seriellen Monitors gibt es nicht.";
        if (p.Bibliotheken.Count > 40 || p.Bibliotheken.Any(b => !BibliothekOk(b))) return "Bibliotheken: höchstens 40, nur Buchstaben, Ziffern, Leerzeichen und . _ + -";
        foreach (var t in p.Teile)
        {
            if (Arten.FirstOrDefault(a => a.Id == t.Art) is not { } a) return "Ein Bauteil ist unbekannt.";
            if (t.Pins.Keys.Any(k => a.Rollen.All(r => r.Rolle != k)) || t.Pins.Values.Any(v => v is null || v.Length > 12)) return $"„{t.Name}“: Die Pin-Angaben passen nicht.";
            if (!double.IsFinite(t.Ma + t.Ohm + t.Uf) || t.Ma is < 0 or > 5000 || t.Ohm is < 1 or > 1e7 || t.Uf is < 0.5 or > 5) return $"„{t.Name}“: Strom 0 bis 5000 mA, Widerstand ab 1 Ω, Flussspannung 0,5 bis 5 V.";
            if (t.Adresse.Length > 0 && !AdrMuster().IsMatch(t.Adresse)) return $"„{t.Name}“: Die I2C-Adresse sieht aus wie 0x3C (0x00 bis 0x7F).";
        }
        return null;
    }

    /// <summary>Strom am Ausgangspin in mA. LED: I = (U − Uf) ÷ R.</summary>
    public static double Strom(McuBoard b, McuTeil t) => t.Ma > 0 ? t.Ma : t.Art is "led" or "led-dimmbar" ? Math.Max(0, (b.Volt - t.Uf) / t.Ohm * 1000) : ArtVon(t.Art).Ma;

    // ---------------- Pins prüfen ----------------

    static readonly PinKann Bus = PinKann.Sda | PinKann.Scl | PinKann.Mosi | PinKann.Miso | PinKann.Sck;
    static bool Treibt(PinKann k) => (k & (PinKann.Aus | PinKann.Mosi | PinKann.Sck)) != 0;

    public static List<McuBefund> Pruefen(McuProjekt p)
    {
        var b = McuBoards.Von(p.Board); var r = new List<McuBefund>(); var belegt = new Dictionary<string, List<(McuTeil T, string Rolle, PinKann K)>>(); double summe = 0;
        foreach (var t in p.Teile)
        {
            var a = ArtVon(t.Art); var ma = Strom(b, t);
            foreach (var (rolle, k) in a.Rollen)
            {
                void F(string s, string pin = "") => r.Add(new(true, $"{t.Name}: {s}", pin, t.Id));
                void W(string s, string pin = "") => r.Add(new(false, $"{t.Name}: {s}", pin, t.Id));
                if (t.Pins.GetValueOrDefault(rolle) is not { Length: > 0 } id) { F($"„{rolle}“ hat noch keinen Pin."); continue; }
                if (b.Pin(id) is not { } pin) { F($"Pin {id} gibt es auf dem {b.Name} nicht.", id); continue; }
                (belegt.TryGetValue(id, out var l) ? l : belegt[id] = []).Add((t, rolle, k));
                if (pin.Sperre.Length > 0) { F($"{id} – {pin.Sperre}", id); continue; }
                if ((k & PinKann.Aus) != 0 && (pin.Kann & PinKann.Aus) == 0) F((pin.Kann & Ein) != 0 ? $"{id} ist nur ein Eingang." : $"{id} ist nur ein analoger Eingang.", id);
                else if ((k & PinKann.Pwm) != 0 && (pin.Kann & PinKann.Pwm) == 0) F($"{id} kann kein PWM.", id);
                else if ((k & PinKann.Analog) != 0 && (pin.Kann & PinKann.Analog) == 0) F($"{id} kann keine analogen Werte lesen.", id);
                else if ((k & Ein) != 0 && (pin.Kann & Ein) == 0) F($"{id} ist nur ein analoger Eingang.", id);
                else if ((k & PinKann.PullUp) != 0 && (pin.Kann & PinKann.PullUp) == 0) F($"{id} hat keinen internen Pull-up. Nimm einen anderen Pin oder einen Widerstand von 10 kΩ nach {b.Volt.ToString("0.#", De)} V mit „Eigener Eingang“.", id);
                else if ((k & Bus) != 0 && (pin.Kann & k) == 0) F($"{id} ist nicht der {rolle}-Pin. Das ist {b.Pins.First(x => (x.Kann & k) != 0).Id}.", id);
                if (pin.Warnung.Length > 0) W($"{id} – {pin.Warnung}", id);
                if ((k & PinKann.Analog) != 0 && pin.Adc2 && p.Wlan) F($"{id} misst nicht, solange WLAN an ist (ADC2). Nimm GPIO32 bis GPIO39.", id);
                if (a.Volt > b.Volt + 0.01 && !Treibt(k)) F($"liefert {a.Volt.ToString("0.#", De)} V an {id}, das {b.Name} verträgt {b.Volt.ToString("0.#", De)} V. Setz einen Spannungsteiler oder Pegelwandler dazwischen.", id);
                if (a.Volt > 0 && a.Volt < b.Volt - 0.01 && Treibt(k)) F($"verträgt {a.Volt.ToString("0.#", De)} V, {id} gibt {b.Volt.ToString("0.#", De)} V aus. Setz einen Pegelwandler dazwischen.", id);
                if ((k & PinKann.Aus) != 0)
                {
                    summe += ma;
                    if (ma > b.MaxMa + 0.05) F($"{ma.ToString("0.#", De)} mA an {id} sind zu viel. Grenze: {b.MaxMaText}. Nimm einen größeren Widerstand oder einen Treiber.", id);
                }
            }
        }
        foreach (var (id, l) in belegt.Where(x => x.Value.Count > 1))
            if (l.Any(x => (x.K & Bus) == 0) || l.Select(x => x.K).Distinct().Count() > 1) r.Add(new(true, $"{id} ist doppelt belegt: {string.Join(" und ", l.Select(x => $"{x.T.Name} ({x.Rolle})"))}.", id, l[0].T.Id));
        foreach (var g in p.Teile.Where(t => t.Art == "i2c" && t.Adresse.Length > 0).GroupBy(t => t.Adresse.ToLowerInvariant()).Where(g => g.Count() > 1)) r.Add(new(true, $"Gleiche I2C-Adresse {g.Key}: {string.Join(" und ", g.Select(t => t.Name))}."));
        if (summe > b.SummeMa + 0.05) r.Add(new(true, $"Zusammen {summe.ToString("0.#", De)} mA. {b.SummeText}."));
        if (ServoStoert(p)) foreach (var t in p.Teile.Where(t => t.Art == "led-dimmbar" && t.Pins.GetValueOrDefault("Signal") is "D9" or "D10")) r.Add(new(false, $"{t.Name}: Die Servo-Bibliothek schaltet PWM an D9 und D10 ab, dimmen geht dort nicht. Nimm {(TonStoert(p) ? "D5 oder D6" : "D3, D5, D6 oder D11")}.", t.Pins["Signal"], t.Id));
        if (TonStoert(p)) foreach (var t in p.Teile.Where(t => t.Art == "led-dimmbar" && t.Pins.GetValueOrDefault("Signal") is "D3" or "D11")) r.Add(new(false, $"{t.Name}: tone() für den Summer stört PWM an D3 und D11, das Dimmen flackert oder setzt aus. Nimm {(ServoStoert(p) ? "D5 oder D6" : "D5, D6, D9 oder D10")}.", t.Pins["Signal"], t.Id));
        if (p.Wlan && !b.Wlan) r.Add(new(true, $"Das {b.Name} hat kein WLAN."));
        return [.. r.OrderByDescending(x => x.Fehler)];
    }
    /// <summary>Servo.h belegt auf ATmega328P-Boards Timer 1, damit fällt PWM an D9 und D10 aus, egal an welchem Pin der Servo hängt (Arduino-Doku „Servo“).</summary>
    static bool ServoStoert(McuProjekt p) => p.Board is "uno" or "nano" && p.Teile.Any(t => t.Art == "servo");
    /// <summary>tone() belegt auf ATmega328P-Boards Timer 2 und stört damit PWM an D3 und D11 (Arduino-Doku „tone()“). Zählt auch, wenn tone() nur im Sketch steht.</summary>
    static bool TonStoert(McuProjekt p) => p.Board is "uno" or "nano" && (p.Teile.Any(t => t.Art == "summer") || RuftTone(p.Code));
    /// <summary>Ein echter Aufruf. Kommentare, Texte in Anführungszeichen und einzelne Zeichen überspringt das Muster.</summary>
    static bool RuftTone(string code) { for (var m = ToneAufruf().Match(code); m.Success; m = m.NextMatch()) if (m.Groups["t"].Success) return true; return false; }
    [System.Text.RegularExpressions.GeneratedRegex("""//[^\n]*|/\*[\s\S]*?(?:\*/|\z)|\bR"(?<e>[^(\s"]{0,16})\([\s\S]*?(?:\)\k<e>"|\z)|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n]){1,4}'|(?<t>\btone\s{0,5}\()""")] private static partial System.Text.RegularExpressions.Regex ToneAufruf();
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Passenden freien Pin suchen: erst ohne Warnung, dann mit. Bus-Pins bleiben frei, solange es andere gibt. null = keiner frei.</summary>
    public static string? FreierPin(McuProjekt p, PinKann k)
    {
        var b = McuBoards.Von(p.Board);
        if ((k & Bus) != 0) return b.Pins.First(x => (x.Kann & k) != 0).Id;
        var weg = p.Teile.SelectMany(t => t.Pins.Values).ToHashSet();
        return b.Pins.Where(x => x.Sperre.Length == 0 && (x.Kann & k) == k && !weg.Contains(x.Id))
            .OrderBy(x => (k & PinKann.Pwm) != 0 && (x.Id is "D9" or "D10" && ServoStoert(p) || x.Id is "D3" or "D11" && TonStoert(p)) ? 1 : 0).ThenBy(x => (k & PinKann.Pwm) != 0 && p.Board is "uno" or "nano" && !ServoStoert(p) && x.Id is not ("D5" or "D6") ? 1 : 0 /* D5 und D6 dimmen auch noch, wenn später Servo oder Summer dazukommen */).ThenBy(x => x.Warnung.Length > 0 ? 1 : 0).ThenBy(x => (x.Kann & Bus) != 0 ? 1 : 0).ThenBy(x => (k & PinKann.Analog) != 0 ? x.Adc2 ? 1 : 0 : (x.Kann & PinKann.Analog) != 0 && b.Volt > 4 ? 1 : 0).ThenBy(x => (k & PinKann.Pwm) == 0 && (x.Kann & PinKann.Pwm) != 0 ? 1 : 0)
            .ThenBy(x => int.TryParse(x.Code, out var n) ? n : 100).FirstOrDefault()?.Id;
    }

    public static McuTeil Hinzu(McuProjekt p, string art, string name = "")
    {
        var a = ArtVon(art); if (p.Teile.Count >= MaxTeile) throw new InvalidOperationException($"Höchstens {MaxTeile} Bauteile.");
        name = Einzeilig(name, 40); if (name.Length == 0) name = $"{a.Name.Split(" (")[0]} {p.Teile.Count(t => t.Art == art) + 1}";
        var t = new McuTeil { Id = BizJson.NewId("b"), Art = art, Name = name }; p.Teile.Add(t);
        if (p.Board is "pico" && art is "led" or "led-dimmbar") t.Ohm = p.Board == "pico" ? 330 : 220;
        foreach (var (rolle, k) in a.Rollen) t.Pins[rolle] = FreierPin(p, k) ?? "";
        return t;
    }

    /// <summary>Board wechseln: Alle Pins werden neu verteilt, weil jedes Board eigene Pin-Namen hat.</summary>
    public static void BoardWechseln(McuProjekt p, string board)
    {
        var b = McuBoards.Von(board); p.Board = b.Id; if (!b.Wlan) p.Wlan = false;
        foreach (var t in p.Teile) t.Pins.Clear();
        // erst die Bauteile mit den strengsten Wünschen (Busse, analog, PWM), dann der Rest
        foreach (var (t, rolle, k) in p.Teile.SelectMany(t => ArtVon(t.Art).Rollen.Select(r => (t, r.Rolle, r.Braucht))).OrderBy(x => (x.Braucht & Bus) != 0 ? 0 : (x.Braucht & PinKann.Analog) != 0 ? 1 : (x.Braucht & PinKann.Pwm) != 0 ? 2 : 3)) t.Pins[rolle] = FreierPin(p, k) ?? "";
    }

    public static string Einzeilig(string? s, int max) { var t = new string([.. (s ?? "").Select(c => char.IsControl(c) || c == '\\' ? ' ' : c)]).Trim(); return t.Length > max ? t[..max].Trim() : t; }

    // ---------------- Sketch ----------------

    /// <summary>Sketch aus dem Pinplan: Pins als Konstanten, setup() und ein kleines Testprogramm je Bauteil. Kompiliert ohne weitere Angaben; Servos brauchen die genannte Bibliothek.</summary>
    public static string Sketch(McuProjekt p)
    {
        var b = McuBoards.Von(p.Board); var kopf = new StringBuilder(); var inc = new SortedSet<string>(StringComparer.Ordinal); var setup = new StringBuilder(); var loop = new StringBuilder(); var i = 0; var i2c = false;
        kopf.Append("// Erzeugt aus dem Pinplan für ").Append(b.Name).Append('\n');
        foreach (var t in p.Teile)
        {
            i++; var v = t.Art.Replace("-", "") + i; string C(string rolle) => b.Pin(t.Pins.GetValueOrDefault(rolle)) is { Sperre: "" } x ? x.Code : throw new InvalidOperationException($"„{t.Name}“ hat noch keinen gültigen Pin. Prüf erst den Pinplan.");
            void K(string rolle, string endung = "Pin") => kopf.Append("const int ").Append(v).Append(endung).Append(" = ").Append(C(rolle)).Append(";  // ").Append(Einzeilig(t.Name, 40)).Append('\n');
            void S(string s) => setup.Append("  ").Append(s.Replace("$", v)).Append('\n'); void L(string s) => loop.Append("  ").Append(s.Replace("$", v)).Append('\n');
            switch (t.Art)
            {
                case "led" or "relais" or "ausgang": K("Signal"); S("pinMode($Pin, OUTPUT);"); L("digitalWrite($Pin, (millis() / 1000) % 2 ? HIGH : LOW);"); break;
                case "led-dimmbar": K("Signal"); S("pinMode($Pin, OUTPUT);"); L("analogWrite($Pin, (millis() / 10) % 256);"); break;
                case "summer": K("Signal"); S("pinMode($Pin, OUTPUT);"); S("tone($Pin, 1000, 200);"); break;
                case "taster": K("Signal"); S("pinMode($Pin, INPUT_PULLUP);"); L("if (digitalRead($Pin) == LOW) Serial.println(\"$ gedrueckt\");"); break;
                case "eingang": K("Signal"); S("pinMode($Pin, INPUT);"); L("Serial.print(\"$: \"); Serial.println(digitalRead($Pin));"); break;
                case "poti" or "analog": K("Signal"); L("Serial.print(\"$: \"); Serial.println(analogRead($Pin));"); break;
                case "servo": K("Signal"); inc.Add(b.Id == "esp32" ? "ESP32Servo.h" : "Servo.h"); kopf.Append("Servo ").Append(v).Append(";\n"); S("$.attach($Pin);"); L("$.write((millis() / 2000) % 2 ? 120 : 60);"); break;
                case "ultraschall":
                    K("Trigger", "Trigger"); K("Echo", "Echo"); S("pinMode($Trigger, OUTPUT);"); S("pinMode($Echo, INPUT);");
                    L("digitalWrite($Trigger, LOW); delayMicroseconds(2);"); L("digitalWrite($Trigger, HIGH); delayMicroseconds(10); digitalWrite($Trigger, LOW);");
                    L("Serial.print(\"$ cm: \"); Serial.println(pulseIn($Echo, HIGH, 30000) / 58);"); break;
                case "sd": K("CS", "Cs"); S("pinMode($Cs, OUTPUT);"); S("digitalWrite($Cs, HIGH);  // Karte abgewaehlt"); break;
                case "i2c":
                    inc.Add("Wire.h"); if (!i2c) { S("Wire.begin();"); i2c = true; }
                    if (t.Adresse.Length > 0) { S($"Wire.beginTransmission({t.Adresse});"); S("Serial.println(Wire.endTransmission() == 0 ? \"$ gefunden\" : \"$ antwortet nicht\");"); }
                    break;
            }
        }
        return string.Concat(inc.Select(x => $"#include <{x}>\n")) + (inc.Count > 0 ? "\n" : "") + kopf + $"\nvoid setup() {{\n  Serial.begin({p.Baud.ToString(CultureInfo.InvariantCulture)});\n{setup}}}\n\nvoid loop() {{\n{loop}  delay(100);\n}}\n";
    }

    /// <summary>Bibliotheken, die der erzeugte Sketch zusätzlich braucht (Servo liegt keinem der Board-Pakete bei, auch nicht dem Pico-Paket arduino:mbed_rp2040; das Arduino-Verzeichnis nennt „Servo“ 1.3.0 auch dafür).</summary>
    public static IEnumerable<string> Noetig(McuProjekt p) => p.Teile.Any(t => t.Art == "servo") ? p.Board switch { "esp32" => ["ESP32Servo"], _ => ["Servo"] } : [];

    public static readonly (string Name, string Wozu)[] BibliothekListe =
    [
        ("Servo", "Servos am Uno, Nano und Pico"), ("ESP32Servo", "Servos am ESP32"), ("Adafruit NeoPixel", "Farb-LED-Streifen"), ("DHT sensor library", "Temperatur und Feuchte (DHT11, DHT22)"),
        ("LiquidCrystal I2C", "Textdisplay über I2C"), ("Adafruit SSD1306", "Kleines OLED-Display"), ("OneWire", "Sensoren mit einer Datenleitung"), ("DallasTemperature", "Temperatur (DS18B20)"), ("PubSubClient", "MQTT-Nachrichten"),
    ];

    public static readonly (string Id, string Name, string Code)[] Beispiele =
    [
        ("blinken", "Eingebaute LED blinkt", "void setup() {\n  pinMode(LED_BUILTIN, OUTPUT);\n}\n\nvoid loop() {\n  digitalWrite(LED_BUILTIN, HIGH);\n  delay(500);\n  digitalWrite(LED_BUILTIN, LOW);\n  delay(500);\n}\n"),
        ("seriell", "Text an den Monitor", "unsigned long zaehler = 0;\n\nvoid setup() {\n  Serial.begin(9600);\n}\n\nvoid loop() {\n  Serial.print(\"Sekunde \");\n  Serial.println(zaehler++);\n  delay(1000);\n}\n"),
        ("takt", "Zwei Aufgaben ohne delay", "unsigned long letzteLed = 0;\nunsigned long letzterText = 0;\nbool an = false;\n\nvoid setup() {\n  pinMode(LED_BUILTIN, OUTPUT);\n  Serial.begin(9600);\n}\n\nvoid loop() {\n  unsigned long jetzt = millis();\n  if (jetzt - letzteLed >= 250) {\n    letzteLed = jetzt;\n    an = !an;\n    digitalWrite(LED_BUILTIN, an ? HIGH : LOW);\n  }\n  if (jetzt - letzterText >= 1000) {\n    letzterText = jetzt;\n    Serial.println(jetzt / 1000);\n  }\n}\n"),
        ("i2c", "I2C-Adressen suchen", "#include <Wire.h>\n\nvoid setup() {\n  Wire.begin();\n  Serial.begin(9600);\n}\n\nvoid loop() {\n  for (byte adresse = 8; adresse < 120; adresse++) {\n    Wire.beginTransmission(adresse);\n    if (Wire.endTransmission() == 0) {\n      Serial.print(\"Gefunden: 0x\");\n      Serial.println(adresse, HEX);\n    }\n  }\n  delay(3000);\n}\n"),
        ("wlan", "ESP32 ins WLAN", "#include <WiFi.h>\n#include \"arduino_secrets.h\"\n\nvoid setup() {\n  Serial.begin(115200);\n  WiFi.begin(SECRET_SSID, SECRET_PASS);\n  while (WiFi.status() != WL_CONNECTED) {\n    delay(500);\n    Serial.print(\".\");\n  }\n  Serial.println(\" verbunden\");\n}\n\nvoid loop() {\n}\n"),
    ];

    public static JsonObject Neu() => Json(new McuProjekt());
    public static JsonObject Beispiel()
    {
        var p = new McuProjekt(); Hinzu(p, "led", "Grüne LED"); Hinzu(p, "taster", "Start-Taster"); Hinzu(p, "poti", "Helligkeit"); p.Code = Sketch(p); return Json(p);
    }
    public static JsonObject BeispielEsp()
    {
        var p = new McuProjekt { Board = "esp32", Baud = 115200, Wlan = true }; Hinzu(p, "led-dimmbar", "Nachtlicht"); Hinzu(p, "analog", "Lichtsensor"); Hinzu(p, "i2c", "Display").Adresse = "0x3C"; p.Code = Sketch(p); return Json(p);
    }
}
