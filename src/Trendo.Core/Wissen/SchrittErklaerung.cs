namespace Trendo.Core.Wissen;

/// <summary>T-0829c (MH-14): kurze Erklärung zu einem Schritt des Lösungswegs – warum darf man das, worauf muss man achten. Eigene Texte, nach der Regel im Schritttext gesucht.</summary>
public static class SchrittErklaerung
{
    // T-0829c2: Regeln, die beim Integrieren anders lauten als beim Ableiten. Entscheidend ist der Vorgang (das Integralzeichen im Schritt), nicht der Name der Regel.
    static readonly (string Wort, string Warum)[] Integral =
    [
        ("Potenzregel an der Stelle", "Nahe der kritischen Stelle wächst die Kurve stark. Bei einer Potenz bleibt die Fläche daneben genau dann endlich, wenn die Hochzahl größer als −1 ist."),
        ("Potenzregel", "Integrieren macht das Ableiten rückgängig: Die Hochzahl wird erst um 1 größer, dann teilt man durch die neue Hochzahl, also ∫ x² dx = x³/3. Nur für die Hochzahl −1 gilt das nicht, dort entsteht ln|x|."),
        ("ln|u|", "Bei 1/x würde die Potenzregel durch 0 teilen. Die Ableitung von ln|x| ist genau 1/x, deshalb ist ln|x| die Stammfunktion."),
        ("Exponentialfunktion", "Beim Ableiten von aˣ entsteht der Faktor ln(a). Beim Integrieren teilt man durch ihn, damit er sich wieder aufhebt."),
        ("e-Funktion", "eˣ bleibt beim Ableiten gleich, also auch beim Integrieren. Steht im Exponenten ein Vielfaches von x, teilt man durch diese Zahl."),
        ("Bekannte Stammfunktion", "Leitet man x·ln(x) − x mit der Produktregel ab, bleibt genau ln(x) übrig. So lässt sich die Formel nachprüfen."),
        ("Partielle Integration", "Das ist die Produktregel rückwärts: Ein Faktor wird abgeleitet (und dadurch einfacher), der andere integriert."),
        ("sin(u)", "Die Ableitung von −cos(x) ist sin(x). Das Minus gehört also zur Stammfunktion von sin(x)."),
        ("cos(u)", "Die Ableitung von sin(x) ist cos(x). Deshalb ist sin(x) eine Stammfunktion von cos(x)."),
        ("Konstante", "Unter einer waagerechten Linie der Höhe c liegt ein Rechteck. Seine Fläche ist c mal die Breite x."),
    ];
    // Gleichungen: „Kehrwert auf beiden Seiten“ ist kein Teilen durch einen Bruch
    static readonly (string Wort, string Warum)[] Seiten =
    [
        ("Kehrwert", "Sind zwei Zahlen gleich und nicht 0, dann sind auch ihre Kehrwerte gleich. So kommt die Unbekannte aus dem Nenner nach oben."),
    ];

    // Reihenfolge: das Speziellere zuerst
    static readonly (string Wort, string Warum)[] Texte =
    [
        ("Umschreiben:", "Steht x unten und oben, hilft weder die Potenzregel noch die Regel für aˣ allein. Mit u^v = e^(v·ln u) wird daraus eine e-Funktion, die man ableiten kann."),
        ("Dreiecksform", "Zieht man ein Vielfaches einer Zeile von einer anderen ab, bleibt die Determinante gleich. Tauscht man zwei Zeilen, dreht sich nur ihr Vorzeichen."),
        ("Summenregel", "Summen dürfen Glied für Glied behandelt werden – beim Ableiten wie beim Integrieren."),
        ("Faktorregel", "Ein fester Faktor streckt die Kurve nur. Er bleibt stehen und wird am Ende wieder malgenommen."),
        ("e-Funktion", "eˣ ist gleich seiner eigenen Ableitung. Das gilt nur für eˣ und seine Vielfachen c·eˣ. Steht im Exponenten mehr als x, kommt die Kettenregel dazu."),
        ("Exponentialfunktion", "Beim Ableiten bleibt aˣ stehen und bekommt den Faktor ln(a). Nur bei der Basis e ist dieser Faktor 1."),
        ("Hinweis zur Schreibweise", "Diese Schreibweise kann zweierlei bedeuten. Hier steht, wie sie gelesen wurde – passt das nicht, setz Klammern oder ein Malzeichen."),
        ("gehört nicht zur Definitionsmenge", "Beim Malnehmen mit dem Nenner können Lösungen entstehen, für die der Nenner 0 wäre. Teilen durch 0 gibt es nicht, deshalb fallen sie weg."),
        ("Scheinlösung", "Quadrieren ist keine umkehrbare Umformung: Aus −2 und 2 wird beide Male 4. Darum muss man jede Lösung in die ursprüngliche Gleichung einsetzen."),
        ("Definitionsmenge", "Durch 0 kann man nicht teilen. Deshalb wird zuerst gesucht, für welche Werte ein Nenner 0 würde – diese Werte sind verboten."),
        ("Definitionsbereich", "Nicht jede Zahl darf eingesetzt werden: Nenner dürfen nicht 0 sein, unter einer geraden Wurzel darf nichts Negatives stehen und ein Logarithmus braucht eine Zahl größer als 0."),
        ("Nicht überall definiert", "An mindestens einer Stelle gibt es keinen Funktionswert. Man darf nicht einfach darüber hinwegrechnen."),
        ("binomische Formel", "Beim Ausmultiplizieren von (a + b)(a − b) heben sich +ab und −ab auf; übrig bleibt a² − b². Rückwärts gelesen zerlegt das jede Differenz zweier Quadrate."),
        ("Mitternachtsformel", "Die Formel entsteht durch quadratische Ergänzung. Der Ausdruck D unter der Wurzel entscheidet: positiv = zwei Lösungen, 0 = eine, negativ = keine reelle."),
        ("p-q-Formel", "Voraussetzung ist die Normalform x² + px + q = 0 (vor x² steht nichts). Achte auf die Vorzeichen: Es heißt −p/2, also dreht sich das Vorzeichen von p um."),
        ("Normalform", "Man darf beide Seiten durch dieselbe Zahl teilen, solange sie nicht 0 ist. So steht vor x² nur noch eine 1 und die p-q-Formel passt."),
        ("Unter der Wurzel steht 0", "√0 = 0: Plus und Minus ergeben dasselbe, deshalb gibt es nur eine Lösung. Die Parabel berührt die x-Achse."),
        ("Unter der Wurzel", "Ein Quadrat ist nie negativ. Darum gibt es aus einer negativen Zahl keine reelle Wurzel – die Parabel schneidet die x-Achse nicht."),
        ("Quadrat ist nie negativ", "Minus mal Minus und Plus mal Plus ergeben beide Plus. Keine reelle Zahl hat also ein negatives Quadrat."),
        ("Probieren der Teiler", "Hat eine Gleichung mit ganzen Zahlen eine ganzzahlige Lösung, dann teilt diese das Glied ohne x. Man muss also nur dessen Teiler probieren und kann danach den Faktor (x − Lösung) abspalten."),
        ("Ein Produkt ist 0", "Malnehmen ergibt nur dann 0, wenn mindestens ein Faktor 0 ist. Darum darf man jeden Faktor einzeln gleich 0 setzen."),
        ("Beide Seiten mit dem Hauptnenner", "Malnimmt man jeden Bruch mit dem Hauptnenner, kürzen sich alle Nenner weg. Wichtig: wirklich jedes Glied malnehmen."),
        ("Beide Seiten", "Eine Gleichung ist wie eine Waage: Was du links machst, musst du rechts auch machen – dann bleibt sie im Gleichgewicht."),
        ("Alles auf eine Seite", "Steht rechts 0, lässt sich die linke Seite in Faktoren zerlegen oder in die Lösungsformel einsetzen."),
        ("Additionsverfahren", "Zieht man ein Vielfaches einer Gleichung von einer anderen ab, ändert sich die Lösung nicht – aber eine Unbekannte verschwindet."),
        ("Jede Gleichung ordnen", "Stehen gleiche Unbekannte untereinander, kann man die Gleichungen bequem voneinander abziehen."),
        ("tauschen", "Die Reihenfolge der Gleichungen spielt keine Rolle. Getauscht wird, damit an der passenden Stelle keine 0 steht."),
        ("Widerspruch", "0 kann nie gleich einer anderen Zahl sein. Es gibt also keine Werte, die alle Gleichungen zugleich erfüllen."),
        ("Gleichartige Glieder", "Nur Gleiches lässt sich zusammenzählen: 3x und 2x ergeben 5x, aber x und x² bleiben getrennt."),
        ("gleiche Glieder", "Gleiche Glieder werden gezählt (3x + 2x = 5x), gleiche Basen addieren beim Malnehmen ihre Hochzahlen (x²·x³ = x⁵)."),
        ("Klammern auflösen", "Jedes Glied der einen Klammer wird mit jedem Glied der anderen malgenommen. Steht ein Minus vor der Klammer, drehen sich innen alle Vorzeichen um."),
        ("usmultiplizieren", "Jedes Glied der einen Klammer wird mit jedem Glied der anderen malgenommen, danach wird zusammengefasst."),
        ("Faktor ausklammern", "Steckt in jedem Glied derselbe Faktor, darf er vor die Klammer. Zur Kontrolle: wieder ausmultiplizieren."),
        ("Hauptnenner finden", "Brüche kann man nur zusammenzählen, wenn die Stücke gleich groß sind. Der Hauptnenner ist die kleinste Zahl, durch die beide Nenner teilbar sind."),
        ("Gleiche Nenner", "Die Stücke sind schon gleich groß – es wird nur noch gezählt, der Nenner bleibt."),
        ("Kehrwert", "Durch 1/2 teilen heißt fragen, wie oft ein Halbes hineinpasst – das ist dasselbe wie mal 2."),
        ("Brüche malnehmen", "3/4 von 2/5: erst in kleinere Stücke teilen (Nenner mal Nenner), dann entsprechend viele nehmen (Zähler mal Zähler)."),
        ("Kürzen", "Teilt man Zähler und Nenner durch dieselbe Zahl, bleibt der Wert gleich; der Bruch wird nur einfacher."),
        ("Quotientenregel", "Oben steht „Ableitung des Zählers mal Nenner minus Zähler mal Ableitung des Nenners“ – die Reihenfolge ist wichtig, weil dazwischen ein Minus steht."),
        ("Produktregel", "Ändern sich beide Faktoren, zählt die Änderung von beiden: erst den einen ableiten und den anderen lassen, dann umgekehrt, und zusammenzählen."),
        ("Kettenregel", "Eine Funktion steckt in einer anderen. Zuerst die äußere ableiten (innen unverändert lassen), danach mit der Ableitung der inneren malnehmen."),
        ("Potenzregel", "Die Hochzahl kommt als Faktor nach vorn und wird danach um 1 kleiner: (x³)' = 3x²."),
        ("Wurzelregel", "√x ist x hoch 1/2. Mit der Potenzregel kommt 1/2 nach vorn und die Hochzahl wird −1/2, also 1/(2√x)."),

        ("Partielle Integration", "Das ist die Produktregel rückwärts: Ein Faktor wird abgeleitet (und dadurch einfacher), der andere integriert."),
        ("Stammfunktion", "Integrieren ist die Umkehrung des Ableitens. Feste Zahlen verschwinden beim Ableiten, darum ist jede Konstante C möglich."),
        ("Hauptsatz", "Die Fläche zwischen zwei Grenzen ist der Unterschied der Stammfunktion: oben einsetzen minus unten einsetzen."),
        ("Teilstücke addieren", "Die Fläche wird an den kritischen Stellen geteilt, jedes Stück einzeln berechnet und am Ende zusammengezählt."),
        ("Determinante", "Die Determinante sagt, wie stark eine Matrix Flächen oder Räume vergrößert. Ist sie 0, wird alles flachgedrückt – dann gibt es keine Inverse."),
        ("Zeile mal Spalte", "Das Produkt beschreibt zwei Abbildungen hintereinander. Deshalb kommt es auf die Reihenfolge an: A·B ist meist nicht B·A."),
        ("Inverse", "Die Inverse macht die Wirkung der Matrix rückgängig: Matrix mal Inverse ergibt die Einheitsmatrix."),
        ("Skalarprodukt", "Es misst, wie sehr zwei Vektoren in dieselbe Richtung zeigen. 0 bedeutet: sie stehen senkrecht aufeinander."),
        ("Kreuzprodukt", "Das Ergebnis steht senkrecht auf beiden Vektoren; seine Länge ist die Fläche des aufgespannten Parallelogramms."),
        ("Länge (Betrag)", "Das ist der Satz des Pythagoras, auf mehr als zwei Richtungen erweitert."),
        ("Stufenform", "Jede Zeile, die am Ende nicht 0 ist, bringt eine neue Information. Ihre Anzahl ist der Rang."),
        ("Median", "Der Median lässt sich von Ausreißern kaum beeinflussen: Die Hälfte der Werte liegt darunter, die Hälfte darüber."),
        ("Mittelwert: Summe", "Der Mittelwert verteilt die Summe gleichmäßig auf alle. Einzelne sehr große Werte ziehen ihn nach oben."),
        ("quadrieren und zusammenzählen", "Ohne Quadrat würden sich Abweichungen nach oben und unten aufheben."),
        ("Stichprobe", "Eine Stichprobe unterschätzt die Streuung etwas. Das Teilen durch n − 1 gleicht das aus."),
        ("Grundgesamtheit", "Sind wirklich alle Werte bekannt, ist die Streuung genau das Mittel der quadrierten Abstände."),
        ("Vor jeden Stoff", "Eine Reaktion kann Atome nur umordnen. Gesucht sind die Anzahlen, bei denen links und rechts gleich viele Atome stehen."),
        ("Atombilanz", "Kein Atom verschwindet und keins entsteht neu. Das gibt für jedes Element eine Gleichung."),
        ("Anzahl mal Atommasse", "Ein Mol einer Verbindung enthält jedes Element so oft, wie es in der Formel steht."),
        ("Stoffmenge", "Ein Mol sind immer gleich viele Teilchen. Erst in Mol lassen sich Stoffe nach der Reaktionsgleichung vergleichen."),
        ("Begrenzender Stoff", "Der Stoff, der zuerst aufgebraucht ist, bestimmt die Ausbeute – wie die wenigsten Brötchenhälften beim Belegen."),
    ];

    /// <summary>Erklärung zum Schritt oder null, wenn es nichts Zusätzliches zu sagen gibt.</summary>
    public static string? Zu(string schrittText)
    {
        if (schrittText.Contains('∫')) foreach (var (wort, warum) in Integral) if (schrittText.Contains(wort, StringComparison.OrdinalIgnoreCase)) return warum;
        if (schrittText.Contains("beiden Seiten", StringComparison.OrdinalIgnoreCase)) foreach (var (wort, warum) in Seiten) if (schrittText.Contains(wort, StringComparison.OrdinalIgnoreCase)) return warum;
        foreach (var (wort, warum) in Texte) if (schrittText.Contains(wort, StringComparison.OrdinalIgnoreCase)) return warum;
        return null;
    }
}
