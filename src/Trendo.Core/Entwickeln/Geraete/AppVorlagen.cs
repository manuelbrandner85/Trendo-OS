using System.Reflection;

namespace Trendo.Core.Entwickeln.Geraete;

/// <summary>T-0825b: fertige kleine Apps zum Umbauen.</summary>
public static class AppVorlagen
{
    public static readonly (string Id, string Geraet, string Name, string Hinweis)[] Alle =
    [
        ("einkauf", "handy", "Einkaufsliste", "Eintragen, abhaken, Erledigtes löschen"), ("ausgaben", "handy", "Ausgaben", "Beträge mit Datum und Summe"), ("trinkgeld", "handy", "Trinkgeld-Rechner", "Betrag, Prozent und Personen"),
        ("notizen", "handy", "Notizen", "Zwei Seiten: Liste und Bearbeiten"), ("leer", "handy", "Leere App", "Eine Seite mit Überschrift"),
        ("medien", "tv", "Medienliste (Fernseher)", "Mediatheken mit der Fernbedienung öffnen"), ("rahmen", "tv", "Bilderrahmen (Fernseher)", "Eigene Fotos als Diashow"), ("tvtimer", "tv", "Küchen-Timer (Fernseher)", "Große Zeit, drei Knöpfe"), ("tvleer", "tv", "Leere Fernseh-App", "Eine Seite mit Überschrift"),
        ("uhrtimer", "uhr", "Timer (Uhr)", "Minuten einstellen, am Ende vibriert es"), ("uhrzaehler", "uhr", "Zähler (Uhr)", "Runden, Gläser, Bahnen"), ("uhrleer", "uhr", "Leere Uhr-App", "Eine Seite mit Überschrift"),
    ];

    static AppTeil T(string id, string art, string text, string ziel = "", int zahl = 0, bool neben = false, bool haupt = false) => new() { Id = id, Art = art, Text = text, Ziel = ziel, Zahl = zahl, Neben = neben, Haupt = haupt };
    static AppTat D(string was, string ziel = "", string text = "") => new() { Was = was, Ziel = ziel, Text = text };
    static AppWert Z(string id, string start = "0", bool merken = true) => new() { Id = id, Start = start, Merken = merken };
    static AppWert X(string id) => new() { Id = id, Art = "text", Start = "", Merken = false };
    static void R(AppPlan p, string wenn, string ziel, params AppTat[] dann) => p.Regeln.Add(new() { Id = p.Neu("r"), Wenn = wenn, Ziel = ziel, Dann = [.. dann] });
    static void F(AppPlan p, string wenn, string ziel, string wert, string op, string zu, params AppTat[] dann) => p.Regeln.Add(new() { Id = p.Neu("r"), Wenn = wenn, Ziel = ziel, FallsWert = wert, FallsOp = op, FallsZu = zu, Dann = [.. dann] });
    static AppSeite S(string id, string name, params AppTeil[] teile) => new() { Id = id, Name = name, Teile = [.. teile] };

    public static AppPlan Neu(string id, string kennung)
    {
        var v = Alle.First(a => a.Id == id); var p = new AppPlan { Kennung = kennung, Geraet = v.Geraet, Name = v.Name.Split(" (")[0], Paket = "app.beispiel." + id };
        switch (id)
        {
            case "einkauf":
                p.Werte = [X("neu")]; p.Listen = [new() { Id = "einkauf", Felder = ["Was"], Start = [["Brot"], ["Milch"], ["Äpfel"]] }];
                p.Seiten = [S("s1", "Einkauf", T("t1", "titel", "Einkaufsliste"), T("t2", "text", "Noch offen: {einkauf.offen}"), T("t3", "eingabe", "Was fehlt?", "neu"), T("t4", "knopf", "Eintragen", haupt: true), T("t5", "liste", "Die Liste ist leer.", "einkauf"), T("t6", "knopf", "Erledigtes löschen"))];
                R(p, "tippen", "t4", D("liste_dazu", "einkauf", "{neu}"), D("setze", "neu")); R(p, "zeile", "t5", D("zeile_haken")); R(p, "tippen", "t6", D("liste_erledigte", "einkauf")); break;
            case "ausgaben":
                (p.Farbe, p.Symbol) = ("#8a4b1f", "liste"); p.Werte = [X("wofuer"), Z("betrag", "0", false)]; p.Listen = [new() { Id = "ausgaben", Felder = ["Wofür", "Euro", "Datum"] }];
                p.Seiten = [S("s1", "Ausgaben", T("t1", "titel", "Ausgaben"), T("t2", "gross", "{ausgaben.summe2} €"), T("t3", "eingabe", "Wofür?", "wofuer"), T("t4", "zahlfeld", "Betrag in Euro", "betrag"), T("t5", "knopf", "Eintragen", haupt: true), T("t6", "liste", "Noch keine Ausgaben.", "ausgaben")),
                    S("s2", "Eintrag", T("t7", "titel", "{zeile.1}"), T("t8", "gross", "{zeile.2} €"), T("t9", "text", "Eingetragen am {zeile.3}"), T("t10", "knopf", "Löschen"), T("t11", "knopf", "Zurück", neben: true, haupt: true))];
                R(p, "tippen", "t5", D("setze", "betrag", "{betrag}")); F(p, "tippen", "t5", "betrag", "groesser", "0", D("liste_dazu", "ausgaben", "{wofuer}|{betrag.geld}|{heute}"), D("setze", "wofuer"), D("setze", "betrag", "0")); F(p, "tippen", "t5", "betrag", "hoechstens", "0", D("meldung", "", "Trag einen Betrag ein, zum Beispiel 12,50."));
                R(p, "zeile", "t6", D("seite", "s2")); R(p, "tippen", "t10", D("zeile_weg"), D("zurueck")); R(p, "tippen", "t11", D("zurueck")); break;
            case "trinkgeld":
                (p.Farbe, p.Symbol) = ("#6b3f8f", "plus"); p.Werte = [Z("rechnung"), Z("prozent", "10"), Z("personen", "2"), Z("trinkgeld"), Z("gesamt"), Z("jeder")];
                p.Seiten = [S("s1", "Rechner", T("t1", "titel", "Trinkgeld-Rechner"), T("t2", "zahlfeld", "Rechnung in Euro", "rechnung"), T("t3", "text", "Trinkgeld: {prozent} %"), T("t4", "knopf", "Weniger"), T("t5", "knopf", "Mehr", neben: true), T("t6", "text", "Personen: {personen}"), T("t7", "knopf", "Eine weniger"), T("t8", "knopf", "Eine mehr", neben: true),
                    T("t9", "knopf", "Ausrechnen", haupt: true), T("t10", "gross", "{jeder.geld} €"), T("t11", "text", "zahlt jede Person. Zusammen {gesamt.geld} €, davon {trinkgeld.geld} € Trinkgeld."))];
                F(p, "tippen", "t4", "prozent", "groesser", "0", D("minus", "prozent", "5")); F(p, "tippen", "t5", "prozent", "kleiner", "50", D("plus", "prozent", "5")); F(p, "tippen", "t7", "personen", "groesser", "1", D("minus", "personen", "1")); F(p, "tippen", "t8", "personen", "kleiner", "20", D("plus", "personen", "1"));
                R(p, "tippen", "t9", D("setze", "trinkgeld", "{rechnung}"), D("mal", "trinkgeld", "{prozent}"), D("geteilt", "trinkgeld", "100"), D("setze", "gesamt", "{rechnung}"), D("plus", "gesamt", "{trinkgeld}"), D("setze", "jeder", "{gesamt}"), D("geteilt", "jeder", "{personen}")); break;
            case "notizen":
                (p.Farbe, p.Symbol) = ("#245b8f", "stern"); p.Werte = [X("titel"), X("inhalt"), X("neu")]; p.Listen = [new() { Id = "notizen", Felder = ["Titel", "Inhalt"], Start = [["Ideen", "Hier steht der Text der Notiz."]] }];
                p.Seiten = [S("s1", "Notizen", T("t1", "titel", "Notizen"), T("t2", "eingabe", "Titel der neuen Notiz", "neu"), T("t3", "knopf", "Anlegen", haupt: true), T("t4", "liste", "Noch keine Notizen.", "notizen")),
                    S("s2", "Bearbeiten", T("t5", "titel", "Notiz bearbeiten"), T("t6", "eingabe", "Titel", "titel"), T("t7", "eingabe", "Inhalt", "inhalt"), T("t8", "knopf", "Speichern", haupt: true), T("t9", "knopf", "Löschen", neben: true))];
                R(p, "tippen", "t3", D("liste_dazu", "notizen", "{neu}"), D("setze", "neu")); R(p, "zeile", "t4", D("setze", "titel", "{zeile.1}"), D("setze", "inhalt", "{zeile.2}"), D("seite", "s2")); R(p, "tippen", "t8", D("zeile_aendern", "", "{titel}|{inhalt}"), D("zurueck")); R(p, "tippen", "t9", D("zeile_weg"), D("zurueck")); break;
            case "medien":
                (p.Farbe, p.Symbol) = ("#2d6fa3", "abspielen"); p.Listen = [new() { Id = "medien", Felder = ["Titel", "Beschreibung", "Adresse"], Merken = false, Start = [["ARD Mediathek", "Filme, Serien und Nachrichten", "https://www.ardmediathek.de/"], ["ZDF", "Filme, Serien und Shows", "https://www.zdf.de/"], ["ARTE", "Kultur und Dokumentationen", "https://www.arte.tv/de/"]] }];
                p.Seiten = [S("s1", "Auswahl", T("t1", "titel", "Was möchtest du sehen?"), T("t2", "liste", "Noch keine Einträge.", "medien")), S("s2", "Eintrag", T("t3", "titel", "{zeile.1}"), T("t4", "text", "{zeile.2}"), T("t5", "knopf", "Öffnen", haupt: true), T("t6", "knopf", "Zurück", neben: true))];
                R(p, "zeile", "t2", D("seite", "s2")); R(p, "tippen", "t5", D("oeffnen", "", "{zeile.3}")); R(p, "tippen", "t6", D("zurueck")); break;
            case "rahmen":
                (p.Farbe, p.Symbol) = ("#8a6a1f", "bild"); p.Bilder = [.. Beispielbilder()]; p.Seiten = [S("s1", "Bilderrahmen", T("t1", "diashow", "", zahl: 8))]; p.Seiten[0].Wach = true; break;
            case "tvtimer": (p.Farbe, p.Symbol) = ("#b5522b", "uhr"); Timer(p, 600, 60, "Küchen-Timer"); break;
            case "uhrtimer": (p.Farbe, p.Symbol) = ("#d98a3d", "uhr"); Timer(p, 180, 60, ""); break;
            case "uhrzaehler":
                (p.Farbe, p.Symbol) = ("#4fb08f", "plus"); p.Werte = [Z("stand")]; p.Seiten = [S("s1", "Zähler", T("t1", "gross", "{stand}"), T("t2", "knopf", "Plus 1", haupt: true), T("t3", "knopf", "Minus 1"), T("t4", "knopf", "Auf null"))];
                R(p, "tippen", "t2", D("plus", "stand", "1"), D("vibrieren")); F(p, "tippen", "t3", "stand", "groesser", "0", D("minus", "stand", "1")); R(p, "tippen", "t4", D("setze", "stand", "0")); break;
            default: p.Name = "Meine App"; p.Seiten = [S("s1", "Start", T("t1", "titel", "Meine App"))]; break;
        }
        return p;
    }

    static void Timer(AppPlan p, int start, int schritt, string titel)
    {
        p.Werte = [Z("dauer", $"{start}"), Z("rest", $"{start}"), new() { Id = "laeuft", Art = "janein", Start = "nein" }];
        p.Seiten = [S("s1", "Timer", T("t2", "gross", "{rest.zeit}"), T("t4", "knopf", "Start / Pause", haupt: true), T("t3", "knopf", p.Geraet == "uhr" ? "− 1" : "− 1 Min."), T("t5", "knopf", p.Geraet == "uhr" ? "+ 1" : "+ 1 Min.", neben: true), T("t6", "knopf", "Von vorn"))]; p.Seiten[0].Wach = p.Geraet == "tv"; if (titel != "") p.Seiten[0].Teile.Insert(0, T("t1", "titel", titel));
        F(p, "tippen", "t4", "laeuft", "gleich", "ja", D("setze", "laeuft", "nein"), D("timer_stop")); F(p, "tippen", "t4", "laeuft", "gleich", "nein", D("setze", "laeuft", "ja"), D("timer_start"));
        F(p, "tippen", "t3", "rest", "groesser", $"{schritt}", D("minus", "rest", $"{schritt}"), D("setze", "dauer", "{rest}")); F(p, "tippen", "t5", "rest", "kleiner", "35940", D("plus", "rest", $"{schritt}"), D("setze", "dauer", "{rest}")); R(p, "tippen", "t6", D("setze", "rest", "{dauer}"), D("setze", "laeuft", "nein"), D("timer_stop"));
        F(p, "takt", "", "rest", "groesser", "0", D("minus", "rest", "1")); F(p, "aendert", "rest", "rest", "hoechstens", "0", D("timer_stop"), D("setze", "laeuft", "nein"), D("vibrieren"), D("meldung", "", "Die Zeit ist um."));
    }

    static IEnumerable<AppBild> Beispielbilder()
    {
        var n = 0;
        foreach (var (datei, name) in new[] { ("bergsee", "Bergsee am Morgen"), ("kueste", "Küste am Abend"), ("wald", "Waldweg im Herbst") })
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Trendo.Core.Geraete.{datei}.jpg")!; var b = new byte[s.Length]; s.ReadExactly(b);
            yield return new() { Id = $"b{++n}", Name = name, Herkunft = "Beispielbild, für Trendo mit FLUX.2 klein erzeugt", Daten = Convert.ToBase64String(b) };
        }
    }
}
