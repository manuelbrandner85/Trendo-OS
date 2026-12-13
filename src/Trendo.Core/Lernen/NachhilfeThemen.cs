namespace Trendo.Core.Lernen;

/// <summary>T-0829d (NH-11): weitere Themen des Lernpfads. Alle Aufgaben, Texte und Hinweise sind eigene. Aufgaben mit Zahlen werden gerechnet, nicht aufgezählt –
/// der Test T0829dNachhilfeTests rechnet jede davon aus dem Aufgabentext unabhängig nach.</summary>
public static partial class Nachhilfe
{
    static Item Wahl(string frage, string richtig, string weg, params string[] hinweise) => new(frage, [richtig], weg, hinweise, "wahl");
    static Item Wort(string frage, string richtig, string weg, params string[] hinweise) => new(frage, richtig.Split('|'), weg, hinweise);
    static T Aus<T>(Random r, params T[] a) => a[r.Next(a.Length)];
    /// <summary>Zahl mit echtem Minuszeichen für den Aufgabentext.</summary>
    static string Minus(int v) => v < 0 ? "−" + -v : v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    static IEnumerable<Thema> WeitereThemen() =>
    [
        // ───── Mathe ─────
        new("m-plusminus", "mathe", 1, 2, "Plus und minus bis 20", "Plus heißt: es kommt etwas dazu. Minus heißt: es wird etwas weggenommen. Die 10 ist dabei ein guter Zwischenhalt.",
            r =>
            {
                if (r.Next(2) == 0) { int a = r.Next(3, 11), b = r.Next(2, 10); return Num($"Rechne: {a} + {b} = ?", a + b, $"Von {a} aus {b} weiterzählen: {a} + {b} = {a + b}.", $"Starte bei {a} und zähle {b} Schritte weiter.", a < 10 && a + b > 10 ? $"Rechne erst bis 10: Dafür brauchst du {10 - a}. Wie viel bleibt dann noch dazuzuzählen?" : "Nimm deine Finger oder eine Zahlenreihe zu Hilfe."); }
                int s = r.Next(8, 21), m = r.Next(2, 8); return Num($"Rechne: {s} − {m} = ?", s - m, $"Von {s} aus {m} zurückzählen: {s} − {m} = {s - m}.", $"Starte bei {s} und geh {m} Schritte zurück.", $"Probe: Dein Ergebnis plus {m} muss wieder {s} ergeben.");
            }),
        new("m-abziehen", "mathe", 3, 4, "Zahlen schriftlich abziehen", "Zahlen stellengerecht untereinander schreiben und von rechts nach links abziehen. Reicht eine Stelle nicht, hilft die nächste aus.",
            r => { int a = r.Next(400, 1000), b = r.Next(110, 390); return Num($"Rechne schriftlich: {a} − {b} = ?", a - b, $"Einer, Zehner und Hunderter nacheinander abziehen: {a} − {b} = {a - b}. Probe: {a - b} + {b} = {a}.", "Fang bei den Einern an (ganz rechts).", $"Mach die Probe: Dein Ergebnis plus {b} muss {a} ergeben."); }),
        new("m-malnehmen", "mathe", 4, 5, "Schriftlich malnehmen", "Eine große Zahl zerlegst du in Hunderter, Zehner und Einer. Nimm jeden Teil einzeln mal und zähl am Ende zusammen.",
            r => { int a = r.Next(112, 490), b = r.Next(3, 10); int h = a / 100 * 100, z = a / 10 % 10 * 10, e = a % 10; return Num($"Rechne: {a} · {b} = ?", a * b, $"{h} · {b} = {h * b}, {z} · {b} = {z * b}, {e} · {b} = {e * b}. Zusammen {a * b}.", $"Zerlege {a} in {h} + {z} + {e}.", $"{h} · {b} = {h * b}. Jetzt noch die Zehner und Einer."); }),
        new("m-runden", "mathe", 4, 5, "Zahlen runden", "Schau auf die Stelle rechts neben der Rundungsstelle: Bei 0 bis 4 wird abgerundet, bei 5 bis 9 aufgerundet.",
            r =>
            {
                var (st, name) = Aus(r, (10, "Zehner"), (100, "Hunderter"), (1000, "Tausender")); int a = r.Next(1100, 9900); if (a % st == 0) a += 3; int e = (a + st / 2) / st * st, ziffer = a / (st / 10) % 10;
                return Num($"Runde {a} auf {name}.", e, $"Die Ziffer rechts daneben ist {ziffer}, also wird {(ziffer >= 5 ? "auf" : "ab")}gerundet: {e}.", $"Welche Ziffer steht rechts neben der {name}stelle?", $"Es ist die {ziffer}. Wird damit auf- oder abgerundet?");
            }),
        new("m-laengen", "mathe", 4, 6, "Längen umrechnen", "1 km = 1000 m, 1 m = 100 cm, 1 cm = 10 mm. In die kleinere Einheit wird malgenommen, in die größere geteilt.",
            r =>
            {
                var (gr, kl, f) = Aus(r, ("km", "m", 1000), ("m", "cm", 100), ("cm", "mm", 10)); double a = r.Next(2, 60) / (r.Next(2) == 0 ? 1.0 : 2.0);
                return r.Next(2) == 0 ? NumE(kl, $"Wie viele {kl} sind {Fmt(a)} {gr}?", a * f, $"1 {gr} = {f} {kl}, also {Fmt(a)} · {f} = {Fmt(a * f)} {kl}.", $"Wie viele {kl} hat 1 {gr}?", "Die Zahl wird größer, weil die Einheit kleiner wird.")
                                      : NumE(gr, $"Wie viele {gr} sind {Fmt(a * f)} {kl}?", a, $"{f} {kl} = 1 {gr}, also {Fmt(a * f)} : {f} = {Fmt(a)} {gr}.", $"Wie viele {kl} hat 1 {gr}?", "Die Zahl wird kleiner, weil die Einheit größer wird.");
            }),
        new("m-rechteck", "mathe", 4, 6, "Umfang und Fläche vom Rechteck", "Umfang: einmal außen herum, also alle vier Seiten zusammen. Fläche: Länge mal Breite.",
            r =>
            {
                int a = r.Next(3, 16), b = r.Next(2, 12); if (b > a) (a, b) = (b, a); // „lang“ ist immer die längere Seite
                return r.Next(2) == 0 ? NumE("cm", $"Ein Rechteck ist {a} cm lang und {b} cm breit. Wie groß ist der Umfang (in cm)?", 2 * (a + b), $"2 · {a} + 2 · {b} = {2 * a} + {2 * b} = {2 * (a + b)} cm.", "Geh in Gedanken einmal außen herum.", "Jede Seite kommt zweimal vor.")
                                      : NumE("cm²", $"Ein Rechteck ist {a} cm lang und {b} cm breit. Wie groß ist die Fläche (in cm²)?", a * b, $"Länge mal Breite: {a} · {b} = {a * b} cm².", "Wie viele Kästchen von 1 cm mal 1 cm passen hinein?", $"In eine Reihe passen {a} Kästchen. Wie viele Reihen gibt es?");
            }),
        new("m-komma", "mathe", 5, 6, "Mit Kommazahlen rechnen", "Schreib Kommazahlen so untereinander, dass Komma unter Komma steht. Dann rechnest du wie mit ganzen Zahlen.",
            r =>
            {
                int a = r.Next(21, 99), b = r.Next(11, 20); var plus = r.Next(2) == 0; var e = (plus ? a + b : a - b) / 10.0; var z = plus ? "+" : "−";
                return Num($"Rechne: {Fmt(a / 10.0)} {z} {Fmt(b / 10.0)} = ?", e, $"In Zehnteln: {a} {z} {b} = {(plus ? a + b : a - b)} Zehntel, also {Fmt(e)}.", "Komma unter Komma schreiben.", "Rechne erst die Stelle hinter dem Komma.");
            }),
        new("m-bruchplus", "mathe", 6, 7, "Brüche zusammenzählen", "Nur Brüche mit gleichem Nenner lassen sich direkt addieren. Sonst erst erweitern, bis beide Nenner gleich sind.",
            r =>
            {
                int n = r.Next(2, 7), k = r.Next(2, 4), m = n * k; int a = r.Next(1, n), b = r.Next(1, m); int z = a * k + b, g = Ggt(z, m);
                return new Item($"Rechne und kürze: {a}/{n} + {b}/{m} = ?", [$"{z / g}/{m / g}"], $"{a}/{n} = {a * k}/{m}. Dann {a * k}/{m} + {b}/{m} = {z}/{m}" + (g > 1 ? $", gekürzt {BruchText(z / g, m / g)}." : z > m ? $", als gemischte Zahl {z / m} {z % m}/{m}." : "."), [$"Bring zuerst beide Brüche auf den Nenner {m}.", $"{a}/{n} ist dasselbe wie {a * k}/{m}. Zähl jetzt die Zähler zusammen."], "bruch");
            }),
        new("m-negativ", "mathe", 6, 7, "Mit negativen Zahlen rechnen", "Stell dir einen Aufzug oder ein Thermometer vor: plus geht nach oben, minus nach unten, die Null liegt in der Mitte.",
            r => { int a = r.Next(-12, 9), b = r.Next(3, 15); var plus = r.Next(2) == 0; var e = plus ? a + b : a - b; return Num($"Rechne: {Minus(a)} {(plus ? "+" : "−")} {b} = ?", e, $"Von {Minus(a)} aus {b} Schritte nach {(plus ? "oben" : "unten")}: {Minus(e)}.", "Zeichne eine Zahlengerade mit der Null in der Mitte.", $"Starte bei {Minus(a)} und geh {b} Schritte nach {(plus ? "rechts" : "links")}."); }),
        new("m-dreisatz", "mathe", 6, 8, "Dreisatz", "Rechne zuerst aus, was 1 Stück kostet. Dann nimm das mal mit der gesuchten Anzahl.",
            r =>
            {
                int n = r.Next(2, 9), p = r.Next(2, 13), m = r.Next(3, 15); if (m == n) m++; var ware = Aus(r, "Hefte", "Stifte", "Bücher", "Karten", "Bälle");
                return NumE("Euro", $"{n} {ware} kosten {n * p} Euro. Wie viel Euro kosten {m} {ware}?", m * p, $"1 Stück kostet {n * p} : {n} = {p} Euro. {m} Stück kosten {m} · {p} = {m * p} Euro.", "Wie viel kostet ein einziges Stück?", $"Teile {n * p} durch {n}.");
            }),
        new("m-mittelwert", "mathe", 6, 8, "Durchschnitt berechnen", "Alle Werte zusammenzählen und durch die Anzahl der Werte teilen.",
            r =>
            {
                int a = r.Next(3, 20), b = r.Next(3, 20), c = r.Next(3, 20); var d = 4 * r.Next(1, 4) + (4 - (a + b + c) % 4) % 4; var s = a + b + c + d;
                return Num($"Berechne den Durchschnitt von {a}; {b}; {c}; {d}.", s / 4, $"{a} + {b} + {c} + {d} = {s}, geteilt durch 4 ergibt {s / 4}.", "Zähl zuerst alle Zahlen zusammen.", $"Die Summe ist {s}. Durch wie viele Werte musst du teilen?");
            }),
        new("m-winkel", "mathe", 6, 8, "Winkel im Dreieck", "In jedem Dreieck ergeben die drei Winkel zusammen 180 Grad.",
            r => { int a = r.Next(25, 85), b = r.Next(25, 85); return NumE("Grad", $"Ein Dreieck hat die Winkel {a} Grad und {b} Grad. Wie groß ist der dritte Winkel (in Grad)?", 180 - a - b, $"180 − {a} − {b} = {180 - a - b} Grad.", "Wie viel Grad haben alle drei Winkel zusammen?", $"{a} + {b} = {a + b}. Wie viel fehlt bis 180?"); }),
        new("m-potenzen", "mathe", 7, 9, "Potenzen", "Die Hochzahl sagt, wie oft die Grundzahl mit sich selbst malgenommen wird: 2³ = 2 · 2 · 2 = 8.",
            r =>
            {
                var (b, e) = Aus(r, (2, 3), (2, 4), (2, 5), (2, 6), (3, 2), (3, 3), (3, 4), (4, 3), (5, 2), (5, 3), (6, 2), (7, 2), (10, 3), (10, 4)); var v = 1; for (var i = 0; i < e; i++) v *= b;
                return Num($"Berechne: {b}{"⁰¹²³⁴⁵⁶"[e]} = ?", v, $"{string.Join(" · ", Enumerable.Repeat(b, e))} = {v}.", $"Schreib {b} insgesamt {e}-mal hin und setz Malpunkte dazwischen.", $"Fang klein an: {b} · {b} = {b * b}." + (e == 2 ? " Mehr ist es hier nicht." : " Und jetzt weiter."));
            }),
        new("m-zufall", "mathe", 7, 9, "Wahrscheinlichkeit", "Günstige Fälle geteilt durch alle möglichen Fälle. Das Ergebnis schreibst du als gekürzten Bruch.",
            r => { int a = r.Next(1, 8), b = r.Next(1, 8), n = a + b, g = Ggt(a, n); return new Item($"In einem Beutel sind {a} rote und {b} blaue Kugeln. Wie wahrscheinlich ziehst du eine rote? (gekürzter Bruch)", [$"{a / g}/{n / g}"], $"{a} von {n} Kugeln sind rot: {a}/{n}" + (g > 1 ? $" = {a / g}/{n / g}." : "."), ["Wie viele Kugeln sind es insgesamt?", $"Es sind {n} Kugeln. Wie viele davon sind rot?"], "bruch"); }),
        new("m-funktion", "mathe", 8, 9, "Lineare Funktionen", "Bei y = m · x + b setzt du für x eine Zahl ein. m ist die Steigung, b der Wert bei x = 0.",
            r =>
            {
                int m = Aus(r, -4, -3, -2, 2, 3, 4, 5), b = r.Next(1, 10), x = r.Next(-4, 7); var neg = r.Next(2) == 0; var y = m * x + (neg ? -b : b); var z = neg ? "−" : "+";
                return Num($"Gegeben ist y = {Minus(m)}x {z} {b}. Berechne y für x = {Minus(x)}.", y, $"y = {Minus(m)} · ({Minus(x)}) {z} {b} = {Minus(m * x)} {z} {b} = {Minus(y)}.", "Setz für x die Zahl ein.", $"{Minus(m)} · ({Minus(x)}) = {Minus(m * x)}. Was kommt noch dazu?");
            }),
        new("m-quadratisch", "mathe", 9, 10, "Quadratische Gleichungen", "Eine Gleichung mit x² hat oft zwei Lösungen. Mit der p-q-Formel oder durch Zerlegen in Klammern findest du beide.",
            r =>
            {
                int a = r.Next(2, 10), b = r.Next(1, 7), p = b - a, q = a * b; // (x − a)(x + b) = x² + (b − a)x − ab: genau eine positive Lösung, nämlich a
                var px = p == 0 ? "" : $" {(p < 0 ? "−" : "+")} {(Math.Abs(p) == 1 ? "" : Math.Abs(p))}x";
                return Num($"Wie lautet die positive Lösung von x²{px} − {q} = 0?", a, $"Zerlegt: (x − {a}) · (x + {b}) = 0. Die Lösungen sind x = {a} und x = −{b}, positiv ist {a}.", $"Suche zwei Zahlen, die malgenommen −{q} und zusammengezählt {Minus(p)} ergeben.", "Ein Produkt ist null, wenn eine der beiden Klammern null ist.");
            }),
        new("m-ableitung", "mathe", 11, 13, "Ableitungen", "Potenzregel: Aus a · xⁿ wird n · a · xⁿ⁻¹. Ein einzelner Summand ohne x fällt weg.",
            r =>
            {
                int a = r.Next(2, 6), n = r.Next(2, 4), b = r.Next(1, 10), x = r.Next(1, 4); var v = n * a; for (var i = 1; i < n; i++) v *= x; var ab = $"{n * a}x{(n == 3 ? "²" : "")}";
                return Num($"Gegeben ist f(x) = {a}x{"⁰¹²³"[n]} + {b}. Berechne f'({x}).", v, $"f'(x) = {ab}, eingesetzt: f'({x}) = {v}.", "Leite zuerst ab und setz danach ein.", $"f'(x) = {ab}.");
            }),

        // ───── Deutsch ─────
        new("d-artikel", "deutsch", 1, 2, "Der, die oder das?", "Jedes Nomen hat einen Begleiter: der, die oder das. Lerne ihn am besten gleich mit.", Items:
        [
            Wahl("___ Sonne scheint. (der, die oder das)", "die", "Es heißt „die Sonne“.", "Sprich den Satz laut mit allen drei Wörtern.", "Man sagt: eine Sonne."),
            Wahl("___ Hund bellt. (der, die oder das)", "der", "Es heißt „der Hund“.", "Welcher Satz klingt richtig?", "Man sagt: er bellt."),
            Wahl("___ Buch ist spannend. (der, die oder das)", "das", "Es heißt „das Buch“.", "Sprich alle drei Möglichkeiten laut.", "Man sagt: es ist spannend."),
            Wahl("___ Mond ist rund. (der, die oder das)", "der", "Es heißt „der Mond“.", "Welcher Satz klingt richtig?", "Man sagt: er ist rund."),
            Wahl("___ Blume duftet. (der, die oder das)", "die", "Es heißt „die Blume“.", "Man sagt: eine Blume.", "Welcher Satz klingt richtig?"),
            Wahl("___ Pferd frisst Heu. (der, die oder das)", "das", "Es heißt „das Pferd“.", "Man sagt: es frisst.", "Sprich alle drei Möglichkeiten laut."),
        ]),
        new("d-gross", "deutsch", 4, 6, "Groß oder klein?", "Nomen schreibt man groß, auch wenn sie aus einem Verb entstanden sind: das Lachen. Wochentage sind ebenfalls Nomen.", Items:
        [
            Wahl("Wir gehen heute ___. (schwimmen oder Schwimmen)", "schwimmen", "Hier ist es ein Verb: Wir gehen schwimmen.", "Steht ein Begleiter wie „das“ oder „beim“ davor?", "Ohne Begleiter bleibt das Verb klein."),
            Wahl("Beim ___ muss ich lachen. (spielen oder Spielen)", "Spielen", "„beim“ heißt „bei dem“. Mit Begleiter wird das Verb zum Nomen.", "In „beim“ steckt ein Begleiter.", "bei dem … – was folgt auf „dem“?"),
            Wahl("Das ist etwas ___. (neues oder Neues)", "Neues", "Nach „etwas“ wird das Adjektiv zum Nomen: etwas Neues.", "Achte auf das Wort „etwas“.", "Auch nach „nichts“ und „viel“ gilt diese Regel."),
            Wahl("Der ___ Ball rollt weg. (rote oder Rote)", "rote", "„rote“ beschreibt den Ball und bleibt ein Adjektiv.", "Folgt noch ein Nomen?", "Was beschreibt das Wort?"),
            Wahl("Am ___ haben wir Sport. (montag oder Montag)", "Montag", "Wochentage sind Nomen: der Montag.", "Passt „der“ davor?", "Wochentage sind Nomen."),
        ]),
        new("d-zeiten", "deutsch", 4, 6, "Vergangenheit: Präteritum", "Das Präteritum ist die Erzählform der Vergangenheit: ich gehe – ich ging. Starke Verben ändern ihren Selbstlaut.", Items:
        [
            Wort("Setz ins Präteritum: ich laufe – ich …", "lief|ich lief", "laufen – lief – gelaufen.", "Gestern … ich nach Hause.", "Aus „au“ wird „ie“."),
            Wort("Setz ins Präteritum: ich singe – ich …", "sang|ich sang", "singen – sang – gesungen.", "Gestern … ich ein Lied.", "Aus „i“ wird „a“."),
            Wort("Setz ins Präteritum: ich spiele – ich …", "spielte|ich spielte", "spielen ist ein schwaches Verb: Endung -te.", "Der Selbstlaut bleibt gleich.", "Häng „-te“ an den Wortstamm."),
            Wort("Setz ins Präteritum: ich schreibe – ich …", "schrieb|ich schrieb", "schreiben – schrieb – geschrieben.", "Gestern … ich einen Brief.", "Aus „ei“ wird „ie“."),
            Wort("Setz ins Präteritum: ich finde – ich …", "fand|ich fand", "finden – fand – gefunden.", "Gestern … ich einen Schlüssel.", "Aus „i“ wird „a“."),
            Wort("Setz ins Präteritum: ich bin – ich …", "war|ich war", "sein – war – gewesen.", "Gestern … ich krank.", "Drei Buchstaben."),
        ]),
        new("d-faelle", "deutsch", 4, 6, "Die vier Fälle", "Frag nach dem Nomen: Wer oder was? (Nominativ) Wessen? (Genitiv) Wem? (Dativ) Wen oder was? (Akkusativ)", Items:
        [
            Wahl("„Ich helfe dem Nachbarn.“ – In welchem Fall steht „dem Nachbarn“? (Nominativ, Genitiv, Dativ oder Akkusativ)", "Dativ", "Wem helfe ich? Dem Nachbarn – Dativ.", "Frag mit „wem“ oder „wen“.", "Wem helfe ich?"),
            Wahl("„Der Vogel singt.“ – In welchem Fall steht „der Vogel“? (Nominativ, Genitiv, Dativ oder Akkusativ)", "Nominativ", "Wer singt? Der Vogel – Nominativ.", "Wer tut etwas?", "Wer oder was singt?"),
            Wahl("„Sie sieht den Zug.“ – In welchem Fall steht „den Zug“? (Nominativ, Genitiv, Dativ oder Akkusativ)", "Akkusativ", "Wen oder was sieht sie? Den Zug – Akkusativ.", "Frag nach dem, was sie sieht.", "Wen oder was sieht sie?"),
            Wahl("„Das Fahrrad des Lehrers ist neu.“ – In welchem Fall steht „des Lehrers“? (Nominativ, Genitiv, Dativ oder Akkusativ)", "Genitiv", "Wessen Fahrrad? Des Lehrers – Genitiv.", "Wem gehört das Fahrrad? Wie fragst du danach mit einem Wort?", "Wessen Fahrrad ist es?"),
            Wahl("„Wir danken der Ärztin.“ – In welchem Fall steht „der Ärztin“? (Nominativ, Genitiv, Dativ oder Akkusativ)", "Dativ", "Wem danken wir? Der Ärztin – Dativ.", "Frag mit „wem“ oder „wen“.", "Wem danken wir?"),
        ]),
        new("d-scharfes-s", "deutsch", 5, 7, "ss oder ß", "Nach einem kurzen Selbstlaut steht ss (Fluss), nach einem langen oder nach au, ei, eu steht ß (Fuß, heiß).", Items:
        [
            Wahl("Was fehlt: Stra_e? (ss oder ß)", "ß", "Das a ist lang: Straße.", "Sprich das Wort langsam: Ist das „a“ kurz oder lang?", "Langes a – denk an die Regel."),
            Wahl("Was fehlt: Schlo_? (ss oder ß)", "ss", "Das o ist kurz: Schloss.", "Ist das „o“ kurz oder lang?", "Kurzes o – denk an die Regel."),
            Wahl("Was fehlt: hei_? (ss oder ß)", "ß", "Nach „ei“ steht ß: heiß.", "Welche Buchstaben stehen davor?", "Was gilt nach „ei“?"),
            Wahl("Was fehlt: Ku_? (ss oder ß)", "ss", "Das u ist kurz: Kuss.", "Sprich das Wort laut. Kurz oder lang?", "Kurzes u – denk an die Regel."),
            Wahl("Was fehlt: drau_en? (ss oder ß)", "ß", "Nach „au“ steht ß: draußen.", "Welche Buchstaben stehen davor?", "Was gilt nach „au“?"),
        ]),
        new("d-satzglieder", "deutsch", 5, 7, "Satzglieder bestimmen", "Das Subjekt sagt, wer etwas tut. Das Prädikat ist das Verb. Objekte ergänzen den Satz (Wem? Wen oder was?).", Items:
        [
            Wahl("„Die Katze fängt eine Maus.“ – Welches Satzglied ist „Die Katze“? (Subjekt, Prädikat oder Objekt)", "Subjekt", "Wer fängt eine Maus? Die Katze – Subjekt.", "Frag: Wer oder was tut etwas?", "Wer fängt?"),
            Wahl("„Die Katze fängt eine Maus.“ – Welches Satzglied ist „fängt“? (Subjekt, Prädikat oder Objekt)", "Prädikat", "„fängt“ ist das Verb im Satz – Prädikat.", "Was für eine Wortart ist „fängt“?", "Es sagt, was getan wird."),
            Wahl("„Die Katze fängt eine Maus.“ – Welches Satzglied ist „eine Maus“? (Subjekt, Prädikat oder Objekt)", "Objekt", "Wen oder was fängt die Katze? Eine Maus – Objekt.", "Frag: Wen oder was?", "Tut die Maus etwas oder passiert ihr etwas?"),
            Wahl("„Morgen schreibt Ali einen Brief.“ – Welches Satzglied ist „Ali“? (Subjekt, Prädikat oder Objekt)", "Subjekt", "Wer schreibt? Ali – Subjekt. Es steht nicht immer vorn.", "Frag: Wer schreibt?", "Es muss nicht am Satzanfang stehen."),
            Wahl("„Dem Kind schmeckt das Eis.“ – Welches Satzglied ist „Dem Kind“? (Subjekt, Prädikat oder Objekt)", "Objekt", "Wem schmeckt es? Dem Kind – Objekt (Dativ).", "Frag: Wem?", "Wer oder was schmeckt? Das ist ein anderes Satzglied."),
        ]),
        new("d-komma", "deutsch", 6, 8, "Komma: ja oder nein?", "Ein Komma trennt Haupt- und Nebensatz (weil, dass, wenn, obwohl …). Vor „und“ steht bei einer Aufzählung keins.", Items:
        [
            Wahl("Ich bleibe zu Hause_ weil es regnet. – Steht an der Lücke ein Komma? (ja oder nein)", "ja", "„weil“ leitet einen Nebensatz ein, davor steht ein Komma.", "Achte auf das Wort nach der Lücke.", "„weil“ leitet einen Nebensatz ein. Was steht davor?"),
            Wahl("Wir kaufen Brot_ und Milch. – Steht an der Lücke ein Komma? (ja oder nein)", "nein", "Vor „und“ steht in einer Aufzählung kein Komma.", "Ist das eine Aufzählung?", "Was gilt in Aufzählungen vor „und“?"),
            Wahl("Ich glaube_ dass er kommt. – Steht an der Lücke ein Komma? (ja oder nein)", "ja", "Vor dem Nebensatz mit „dass“ steht ein Komma.", "Wie viele Verben hat der Satz?", "„dass“ leitet einen Nebensatz ein."),
            Wahl("Der kleine_ Hund schläft. – Steht an der Lücke ein Komma? (ja oder nein)", "nein", "Zwischen Adjektiv und Nomen steht kein Komma.", "Gehören die Wörter zusammen?", "Gibt es einen Nebensatz?"),
            Wahl("Wenn du fertig bist_ rufst du mich an. – Steht an der Lücke ein Komma? (ja oder nein)", "ja", "Der Nebensatz mit „wenn“ steht vorn, danach folgt ein Komma.", "Wo endet der Teil mit „wenn“?", "Zwei Verben stoßen zusammen: bist, rufst."),
        ]),

        // ───── Englisch ─────
        new("e-tiere", "englisch", 3, 5, "Vokabeln: Tiere", "Tiernamen auf Englisch. Sprich sie laut und stell dir das Tier dabei vor.", Items:
        [
            Wort("Was heißt „Hund“ auf Englisch?", "dog|a dog|the dog", "Hund: dog.", "Drei Buchstaben.", "Es beginnt mit „d“."),
            Wort("Was heißt „Katze“ auf Englisch?", "cat|a cat|the cat", "Katze: cat.", "Drei Buchstaben.", "Es beginnt mit „c“."),
            Wort("Was heißt „Pferd“ auf Englisch?", "horse|a horse|the horse", "Pferd: horse.", "Fünf Buchstaben.", "Es beginnt mit „ho“."),
            Wort("Was heißt „Vogel“ auf Englisch?", "bird|a bird|the bird", "Vogel: bird.", "Vier Buchstaben.", "Es beginnt mit „b“."),
            Wort("Was heißt „Maus“ auf Englisch?", "mouse|a mouse|the mouse", "Maus: mouse.", "Es klingt fast wie im Deutschen.", "Fünf Buchstaben, am Ende ein „e“."),
            Wort("Was heißt „Fisch“ auf Englisch?", "fish|a fish|the fish", "Fisch: fish.", "Es klingt fast wie im Deutschen.", "Ohne „c“ geschrieben."),
        ]),
        new("e-present", "englisch", 5, 6, "Simple Present: he, she, it", "Bei he, she und it bekommt das Verb ein -s: I play – he plays. Nach Zischlauten und bei go und do ein -es.", Items:
        [
            Wahl("She ___ tennis every day. (play oder plays)", "plays", "Bei „she“ bekommt das Verb ein -s.", "Wer tut es? he, she oder it?", "He, she, it – das „s“ muss mit."),
            Wahl("They ___ in London. (live oder lives)", "live", "Bei „they“ bleibt das Verb ohne -s.", "Ist „they“ eine Person oder mehrere?", "Das -s gibt es nur bei he, she, it."),
            Wahl("My brother ___ to school by bus. (go oder goes)", "goes", "My brother = he, also „goes“.", "Ersetze „my brother“ durch ein kurzes Wort.", "my brother = he"),
            Wahl("I ___ milk for breakfast. (drink oder drinks)", "drink", "Bei „I“ bleibt das Verb ohne -s.", "Wer tut es?", "Das -s gibt es nur bei he, she, it."),
            Wahl("The dog ___ the ball. (like oder likes)", "likes", "The dog = it, also „likes“.", "Ersetze „the dog“ durch ein kurzes Wort.", "the dog = it"),
        ]),
        new("e-plural", "englisch", 5, 6, "Mehrzahl auf Englisch", "Meist hängt man -s an. Nach -s, -sh, -ch, -x kommt -es, aus Mitlaut + y wird -ies. Einige Wörter sind ganz eigen.", Items:
        [
            Wort("Wie heißt die Mehrzahl von „child“?", "children", "child – children.", "Es ist eine eigene Form ohne -s.", "Es endet auf „-ren“."),
            Wort("Wie heißt die Mehrzahl von „box“?", "boxes", "Nach „x“ kommt -es: boxes.", "Auf welchen Buchstaben endet das Wort?", "Nach „x“ reicht ein -s nicht."),
            Wort("Wie heißt die Mehrzahl von „baby“?", "babies", "Mitlaut + y wird zu -ies: babies.", "Das „y“ verändert sich.", "Aus „y“ wird „ie“."),
            Wort("Wie heißt die Mehrzahl von „foot“?", "feet", "foot – feet.", "Es ist eine eigene Form ohne -s.", "Aus „oo“ wird „ee“."),
            Wort("Wie heißt die Mehrzahl von „book“?", "books", "Ganz regelmäßig: books.", "Das ist der einfache Fall.", "Häng einen Buchstaben an."),
        ]),
        new("e-fragen", "englisch", 5, 7, "Fragewörter", "who = wer, what = was, where = wo, when = wann, why = warum, how = wie.", Items:
        [
            Wahl("___ do you live? In Berlin. (Who, Where oder When)", "Where", "Gefragt ist nach dem Ort: Where.", "Was sagt die Antwort: Person, Ort oder Zeit?", "Gesucht ist „wo“."),
            Wahl("___ is your teacher? Mr Brown. (Who, Where oder When)", "Who", "Gefragt ist nach einer Person: Who.", "Was sagt die Antwort: Person, Ort oder Zeit?", "Gesucht ist „wer“."),
            Wahl("___ does school start? At eight. (Who, Where oder When)", "When", "Gefragt ist nach der Zeit: When.", "Was sagt die Antwort: Person, Ort oder Zeit?", "Gesucht ist „wann“."),
            Wahl("___ is my bag? Under the table. (Who, Where oder When)", "Where", "Gefragt ist nach dem Ort: Where.", "„under the table“ heißt „unter dem Tisch“.", "Gesucht ist „wo“."),
        ]),
        new("e-vergleich", "englisch", 6, 8, "Vergleiche mit Adjektiven", "Kurze Adjektive: -er und -est (small, smaller, smallest). Lange: more und most. good und bad haben eigene Formen.", Items:
        [
            Wort("Ergänze: big – ___ – biggest", "bigger", "big – bigger – biggest, mit doppeltem g.", "Es endet auf „-er“.", "Der letzte Mitlaut wird verdoppelt."),
            Wort("Ergänze: good – ___ – best", "better", "good – better – best.", "Es ist eine eigene Form.", "Es beginnt wie „best“ mit „be“."),
            Wort("Ergänze: happy – ___ – happiest", "happier", "Aus y wird i: happier.", "Das „y“ verändert sich.", "Es endet auf „-ier“."),
            Wort("Ergänze: bad – ___ – worst", "worse", "bad – worse – worst.", "Es beginnt mit „w“.", "Es klingt ähnlich wie „worst“."),
            Wort("Ergänze: small – ___ – smallest", "smaller", "Kurzes Adjektiv: smaller.", "Es endet auf „-er“.", "Häng zwei Buchstaben an."),
        ]),

        // ───── Sachkunde und Erdkunde ─────
        new("s-jahr", "sachkunde", 2, 4, "Das Jahr", "Ein Jahr hat 12 Monate und vier Jahreszeiten. Ein normales Jahr hat 365 Tage.", Items:
        [
            Wort("Wie viele Monate hat ein Jahr?", "12|zwölf", "Von Januar bis Dezember sind es 12.", "Zähl: Januar, Februar, März …", "Es sind mehr als 10."),
            Wort("Welcher Monat kommt nach dem Juni?", "Juli|der Juli", "Mai, Juni, Juli.", "Sag die Monate der Reihe nach auf.", "Es ist ein Sommermonat."),
            Wort("Welche Jahreszeit kommt nach dem Winter?", "Frühling|der Frühling|Frühjahr|das Frühjahr", "Winter, dann Frühling.", "Dann wachsen die ersten Blumen.", "Es beginnt mit „F“."),
            Wort("Welcher Monat hat im normalen Jahr nur 28 Tage?", "Februar|der Februar", "Der Februar hat 28, im Schaltjahr 29 Tage.", "Es ist einer der ersten Monate im Jahr.", "Er kommt nach dem Januar."),
        ]),
        new("s-koerper", "sachkunde", 3, 5, "Unser Körper", "Jedes Organ hat eine Aufgabe: Das Herz pumpt Blut, die Lunge holt Luft, der Magen verdaut.", Items:
        [
            Wort("Welches Organ pumpt das Blut durch den Körper?", "Herz|das Herz", "Das Herz ist ein Muskel und pumpt das Blut.", "Du spürst es in der Brust klopfen.", "Es beginnt mit „H“."),
            Wort("Mit welchem Organ atmest du?", "Lunge|die Lunge|Lungen|die Lungen", "Die Lunge nimmt Sauerstoff aus der Luft auf.", "Es liegt in der Brust und füllt sich mit Luft.", "Es beginnt mit „L“."),
            Wort("Mit welchem Organ denkst du?", "Gehirn|das Gehirn|Hirn|das Hirn", "Das Gehirn liegt geschützt im Schädel.", "Es liegt im Kopf.", "Der Schädel schützt es."),
            Wort("Wie viele Sinne zählt man üblicherweise beim Menschen?", "5|fünf", "Sehen, hören, riechen, schmecken, tasten.", "Denk an Augen, Ohren, Nase …", "So viele wie Finger an einer Hand."),
        ]),
        new("g-himmelsrichtung", "erdkunde", 3, 5, "Himmelsrichtungen", "Bei uns geht die Sonne im Osten auf, steht mittags im Süden und geht im Westen unter. Auf Karten ist Norden meist oben.", Items:
        [
            Wort("In welcher Himmelsrichtung geht die Sonne auf?", "Osten|der Osten|Ost", "Die Sonne geht im Osten auf.", "Es ist die Seite, von der morgens das Licht kommt.", "Es beginnt mit „O“."),
            Wort("Welche Himmelsrichtung ist auf den meisten Karten oben?", "Norden|der Norden|Nord", "Oben ist Norden.", "Die Kompassnadel zeigt dorthin.", "Es beginnt mit „N“."),
            Wort("Welche Himmelsrichtung liegt gegenüber von Westen?", "Osten|der Osten|Ost", "Gegenüber von Westen liegt Osten.", "Stell dir einen Kompass vor.", "Dort geht die Sonne auf."),
            Wort("In welcher Himmelsrichtung steht bei uns mittags die Sonne?", "Süden|der Süden|Süd", "Mittags steht die Sonne bei uns im Süden.", "Fenster auf dieser Seite bekommen die meiste Sonne.", "Es liegt gegenüber von Norden."),
        ]),
        new("g-hauptstaedte", "erdkunde", 4, 8, "Hauptstädte in Europa", "Jedes Land hat eine Hauptstadt. Dort sitzt meist die Regierung.", Items:
        [
            Wort("Wie heißt die Hauptstadt von Frankreich?", "Paris", "Frankreich – Paris.", "Dort steht der Eiffelturm.", "Es beginnt mit „P“."),
            Wort("Wie heißt die Hauptstadt von Italien?", "Rom", "Italien – Rom.", "Dort steht das Kolosseum.", "Drei Buchstaben."),
            Wort("Wie heißt die Hauptstadt von Spanien?", "Madrid", "Spanien – Madrid.", "Sie liegt etwa in der Mitte des Landes.", "Es beginnt mit „M“."),
            Wort("Wie heißt die Hauptstadt von Österreich?", "Wien", "Österreich – Wien.", "Sie liegt an der Donau.", "Vier Buchstaben."),
            Wort("Wie heißt die Hauptstadt von Polen?", "Warschau", "Polen – Warschau.", "Sie liegt an der Weichsel.", "Es beginnt mit „W“."),
            Wort("Wie heißt die Hauptstadt von Dänemark?", "Kopenhagen", "Dänemark – Kopenhagen.", "Sie liegt am Meer.", "Es beginnt mit „K“."),
        ]),
        new("g-laender", "erdkunde", 4, 7, "Bundesländer und ihre Hauptstädte", "Deutschland hat 16 Bundesländer. Jedes hat eine Landeshauptstadt.", Items:
        [
            Wort("Wie viele Bundesländer hat Deutschland?", "16|sechzehn", "Es sind 16.", "Es sind mehr als 10 und weniger als 20.", "Vier mal vier."),
            Wort("Wie heißt die Landeshauptstadt von Bayern?", "München", "Bayern – München.", "Dort fließt die Isar.", "Es beginnt mit „M“."),
            Wort("Wie heißt die Landeshauptstadt von Sachsen?", "Dresden", "Sachsen – Dresden.", "Sie liegt an der Elbe.", "Es beginnt mit „D“."),
            Wort("Wie heißt die Landeshauptstadt von Hessen?", "Wiesbaden", "Hessen – Wiesbaden.", "Es ist nicht die größte Stadt des Landes.", "Es beginnt mit „W“."),
            Wort("Wie heißt die Landeshauptstadt von Baden-Württemberg?", "Stuttgart", "Baden-Württemberg – Stuttgart.", "Sie liegt am Neckar.", "Es beginnt mit „St“."),
            Wort("Wie heißt die Landeshauptstadt von Niedersachsen?", "Hannover", "Niedersachsen – Hannover.", "Sie liegt an der Leine.", "Es beginnt mit „H“."),
        ]),

        // ───── Physik und Chemie ─────
        new("p-tempo", "physik", 7, 9, "Geschwindigkeit", "Geschwindigkeit = Weg geteilt durch Zeit: v = s : t.",
            r =>
            {
                int v = r.Next(3, 25) * 5, t = r.Next(2, 7);
                return r.Next(2) == 0 ? NumE("km", $"Ein Auto fährt {t} Stunden lang mit {v} km/h. Wie weit kommt es (in km)?", v * t, $"s = v · t = {v} · {t} = {v * t} km.", "Wie weit kommt es in einer Stunde?", "Nimm den Weg einer Stunde mal mit der Zahl der Stunden.")
                                      : Num($"Ein Zug fährt {v * t} km in {t} Stunden. Wie schnell ist er (in km/h, nur die Zahl)?", v, $"v = s : t = {v * t} : {t} = {v} km/h.", "Wie viele Kilometer schafft er in einer Stunde?", "Teile den Weg durch die Zeit.");
            }),
        new("p-dichte", "physik", 7, 9, "Dichte", "Dichte = Masse geteilt durch Volumen. Je größer die Dichte, desto schwerer ist ein gleich großes Stück.",
            r => { int d = r.Next(2, 12), v = r.Next(2, 13); return Num($"Ein Körper wiegt {d * v} g und hat ein Volumen von {v} cm³. Wie groß ist die Dichte (in g/cm³, nur die Zahl)?", d, $"{d * v} : {v} = {d} g/cm³.", "Wie viel wiegt 1 cm³?", "Teile die Masse durch das Volumen."); }),
        new("p-ohm", "physik", 8, 10, "Ohmsches Gesetz", "Spannung = Widerstand mal Stromstärke: U = R · I. Umgestellt: I = U : R und R = U : I.",
            r =>
            {
                int R = r.Next(2, 21), i = r.Next(2, 7), u = R * i;
                return r.Next(3) switch
                {
                    0 => Num($"Widerstand {R} Ohm, Stromstärke {i} A. Wie groß ist die Spannung (in Volt, nur die Zahl)?", u, $"U = R · I = {R} · {i} = {u} Volt.", "Welche Formel verbindet U, R und I?", "U = R · I"),
                    1 => Num($"Spannung {u} V, Widerstand {R} Ohm. Wie groß ist die Stromstärke (in Ampere, nur die Zahl)?", i, $"I = U : R = {u} : {R} = {i} Ampere.", "Stell U = R · I nach I um.", "I = U : R"),
                    _ => Num($"Spannung {u} V, Stromstärke {i} A. Wie groß ist der Widerstand (in Ohm, nur die Zahl)?", R, $"R = U : I = {u} : {i} = {R} Ohm.", "Stell U = R · I nach R um.", "R = U : I"),
                };
            }),
        new("c-symbole", "chemie", 7, 10, "Elemente und ihre Zeichen", "Jedes Element hat ein Zeichen aus einem oder zwei Buchstaben. Viele kommen aus dem Lateinischen oder Griechischen.", Items:
        [
            Wort("Welches Element hat das Zeichen O?", "Sauerstoff|der Sauerstoff", "O kommt von Oxygenium: Sauerstoff.", "Du brauchst es zum Atmen.", "Es endet auf „-stoff“."),
            Wort("Welches Element hat das Zeichen H?", "Wasserstoff|der Wasserstoff", "H kommt von Hydrogenium: Wasserstoff.", "Es ist das leichteste Element.", "Es beginnt mit „W“."),
            Wort("Welches Element hat das Zeichen Fe?", "Eisen|das Eisen", "Fe kommt von Ferrum: Eisen.", "Es rostet.", "Ein Magnet zieht es an."),
            Wort("Welches Element hat das Zeichen Au?", "Gold|das Gold", "Au kommt von Aurum: Gold.", "Es ist ein Edelmetall.", "Es glänzt gelb."),
            Wort("Welches Element hat das Zeichen C?", "Kohlenstoff|der Kohlenstoff", "C kommt von Carboneum: Kohlenstoff.", "Diamant besteht daraus.", "Es endet auf „-stoff“."),
            Wort("Welches Element hat das Zeichen Na?", "Natrium|das Natrium", "Na steht für Natrium.", "Es steckt im Kochsalz.", "Das Zeichen sind die ersten beiden Buchstaben."),
        ]),
    ];
}
