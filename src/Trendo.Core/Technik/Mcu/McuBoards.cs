namespace Trendo.Core.Technik.Mcu;

[Flags]
public enum PinKann { Nichts = 0, Ein = 1, Aus = 2, Pwm = 4, Analog = 8, PullUp = 16, Sda = 32, Scl = 64, Mosi = 128, Miso = 256, Sck = 512 }

/// <summary>Ein Stift des Boards. <see cref="Code"/> ist der Name im Sketch; <see cref="Sperre"/> verbietet die Nutzung, <see cref="Warnung"/> rät ab.</summary>
public sealed record McuPin(string Id, string Code, PinKann Kann, string Warnung = "", string Sperre = "", bool Adc2 = false)
{
    public bool IstGpio => Kann != PinKann.Nichts || Sperre.Length > 0;
}

public sealed record McuBoard(string Id, string Name, string Chip, string Fqbn, string Paket, string PaketUrl, double Volt, double MaxMa, string MaxMaText, double SummeMa, string SummeText, bool Wlan,
    McuPin[] Links, McuPin[] Rechts, (string Was, string Wo)[] Quellen)
{
    /// <summary>Beim DevKitC V4 liegt die USB-Buchse neben dem 5-V-Stift, also am unteren Ende der Zeichnung des Herstellers.</summary>
    public bool UsbUnten => Id == "esp32";
    public IEnumerable<McuPin> Pins => Links.Concat(Rechts).Where(p => p.IstGpio);
    public McuPin? Pin(string? id) => Pins.FirstOrDefault(p => p.Id == id);
}

/// <summary>T-0823b: Boards mit Pinbelegung von oben gesehen, USB-Buchse oben (DevKitC: Antenne oben, USB unten). Eigene Daten nach den genannten Herstellerunterlagen (Abruf 07.12.2026), keine fremden Zeichnungen.</summary>
public static class McuBoards
{
    const PinKann D = PinKann.Ein | PinKann.Aus | PinKann.PullUp, DP = D | PinKann.Pwm, DA = D | PinKann.Analog, DPA = DP | PinKann.Analog, EA = PinKann.Ein | PinKann.Analog;
    const string Usb = "Seriell zum PC – belegt stört dieser Stift Hochladen und Monitor.", Led13 = "Hier hängt die eingebaute LED.";
    static McuPin X(string id) => new(id, "", PinKann.Nichts);
    static McuPin P(string id, string code, PinKann k, string warn = "") => new(id, code, k, warn);

    static McuPin[] Avr(params string[] ids) => [.. ids.Select(id => id switch
    {
        "D0" or "D1" => P(id, id[1..], D, Usb),
        "D3" or "D5" or "D6" or "D9" or "D10" => P(id, id[1..], DP),
        "D11" => P(id, "11", DP | PinKann.Mosi), "D12" => P(id, "12", D | PinKann.Miso), "D13" => P(id, "13", D | PinKann.Sck, Led13),
        "A4" => P(id, id, DA | PinKann.Sda), "A5" => P(id, id, DA | PinKann.Scl), "A6" or "A7" => P(id, id, PinKann.Analog),
        _ when id[0] == 'A' && id.Length == 2 => P(id, id, DA),
        _ when id[0] == 'D' => P(id, id[1..], D),
        _ => X(id),
    })];

    static McuPin Esp(int n)
    {
        var id = "GPIO" + n; var code = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (n is >= 6 and <= 11) return new(id, code, PinKann.Nichts, "", "Mit dem Flash-Speicher verbunden – nicht benutzen.");
        if (n >= 34) return new(id, code, EA);
        var k = DP | n switch { 21 => PinKann.Sda, 22 => PinKann.Scl, 23 => PinKann.Mosi, 19 => PinKann.Miso, 18 => PinKann.Sck, _ => 0 };
        var adc2 = n is 0 or 2 or 4 or >= 12 and <= 15 or >= 25 and <= 27; if (adc2 || n is 32 or 33) k |= PinKann.Analog;
        var w = n switch
        {
            0 => "Boot-Pin: beim Einschalten auf Low startet der Lademodus.", 2 => "Boot-Pin: muss zum Hochladen Low oder offen sein.", 5 => "Boot-Pin: beim Einschalten High (SDIO-Takt).",
            12 => "Boot-Pin: beim Einschalten auf High stellt den Flash auf 1,8 V – das Board startet dann meist nicht.", 15 => "Boot-Pin: beim Einschalten auf Low schaltet die Startmeldungen ab.",
            1 or 3 => Usb, 16 or 17 => "Bei Modulen mit PSRAM (WROVER) belegt.", _ => "",
        };
        return new(id, code, k, w, "", adc2);
    }

    static McuPin Pico(int n) { var id = "GP" + n; return P(id, n.ToString(System.Globalization.CultureInfo.InvariantCulture), (n >= 26 ? DPA : DP) | n switch { 4 => PinKann.Sda, 5 => PinKann.Scl, 19 => PinKann.Mosi, 16 => PinKann.Miso, 18 => PinKann.Sck, _ => 0 }); }

    const string AvrSumme = "Summe aller Pins: 200 mA ist die absolute Grenze des ATmega328P";
    static readonly (string, string) AvrKern = ("PWM, I2C, SPI", "ArduinoCore-avr, variants/standard/pins_arduino.h"), AvrBlatt = ("200 mA Gesamtgrenze", "Datenblatt ATmega328P (Microchip/Atmel 7810)"), AvrServo = ("Servo schaltet PWM an D9 und D10 ab", "Arduino-Doku zur Bibliothek „Servo“"), AvrTon = ("tone() stört PWM an D3 und D11", "Arduino-Doku zu „tone()“");

    public static readonly McuBoard[] Alle =
    [
        new("uno", "Arduino Uno R3", "ATmega328P", "arduino:avr:uno", "arduino:avr", "", 5, 20, "20 mA je Pin (Arduino)", 200, AvrSumme, false,
            Avr("NC", "IOREF", "RESET", "3V3", "5V", "GND", "GND ", "VIN", "A0", "A1", "A2", "A3", "A4", "A5"),
            Avr("SCL", "SDA", "AREF", "GND  ", "D13", "D12", "D11", "D10", "D9", "D8", "D7", "D6", "D5", "D4", "D3", "D2", "D1", "D0"),
            [("Stifte, 20 mA je Pin, 50 mA am 3,3-V-Stift", "Arduino Pinout A000066 und Datenblatt A000066"), AvrKern, AvrBlatt, AvrServo, AvrTon]),
        new("nano", "Arduino Nano", "ATmega328P", "arduino:avr:nano", "arduino:avr", "", 5, 20, "20 mA je Pin (Arduino)", 200, AvrSumme, false,
            Avr("D13", "3V3", "AREF", "A0", "A1", "A2", "A3", "A4", "A5", "A6", "A7", "5V", "RESET", "GND", "VIN"),
            Avr("D12", "D11", "D10", "D9", "D8", "D7", "D6", "D5", "D4", "D3", "D2", "GND ", "RESET ", "D0", "D1"),
            [("Stifte, 20 mA je Pin, 50 mA am 3,3-V-Stift", "Arduino Pinout A000005 (30.06.2021)"), AvrKern, AvrBlatt, AvrServo, AvrTon]),
        new("esp32", "ESP32 DevKitC V4", "ESP32", "esp32:esp32:esp32", "esp32:esp32", "https://espressif.github.io/arduino-esp32/package_esp32_index.json", 3.3, 20, "etwa 20 mA je Pin bei Standard-Treiberstufe", 1200, "Summe aller Pins: 1200 mA ist die absolute Grenze des Chips", true,
            [X("3V3"), X("EN"), Esp(36), Esp(39), Esp(34), Esp(35), Esp(32), Esp(33), Esp(25), Esp(26), Esp(27), Esp(14), Esp(12), X("GND"), Esp(13), Esp(9), Esp(10), Esp(11), X("5V")],
            [X("GND "), Esp(23), Esp(22), Esp(1), Esp(3), Esp(21), X("GND  "), Esp(19), Esp(18), Esp(5), Esp(17), Esp(16), Esp(4), Esp(0), Esp(2), Esp(15), Esp(8), Esp(7), Esp(6)],
            [("Stiftleisten J2 und J3", "Espressif, ESP32-DevKitC V4 User Guide"), ("Boot-Pins, Ströme, Grenzwerte", "Espressif, ESP32 Series Datasheet v5.3"), ("I2C und SPI", "arduino-esp32, variants/esp32/pins_arduino.h")]),
        new("pico", "Raspberry Pi Pico", "RP2040", "arduino:mbed_rp2040:pico", "arduino:mbed_rp2040", "", 3.3, 12, "12 mA je Pin (höchste Treiberstufe)", 50, "Summe aller Pins: höchstens 50 mA", false,
            [Pico(0), Pico(1), X("GND"), Pico(2), Pico(3), Pico(4), Pico(5), X("GND "), Pico(6), Pico(7), Pico(8), Pico(9), X("GND  "), Pico(10), Pico(11), Pico(12), Pico(13), X("GND   "), Pico(14), Pico(15)],
            [X("VBUS"), X("VSYS"), X("GND    "), X("3V3_EN"), X("3V3"), X("VREF"), Pico(28), X("AGND"), Pico(27), Pico(26), X("RUN"), Pico(22), X("GND     "), Pico(21), Pico(20), Pico(19), Pico(18), X("GND      "), Pico(17), Pico(16)],
            [("Stifte", "Raspberry Pi Pico Datasheet"), ("12 mA und 50 mA", "RP2040 Datasheet"), ("I2C und SPI", "ArduinoCore-mbed, variants/RASPBERRY_PI_PICO/pins_arduino.h")]),
    ];

    public static McuBoard Von(string? id) => Alle.FirstOrDefault(b => b.Id == id) ?? throw new ArgumentException("Dieses Board kennt Trendo nicht. Möglich sind: " + string.Join(", ", Alle.Select(b => b.Name)) + ".");
}
