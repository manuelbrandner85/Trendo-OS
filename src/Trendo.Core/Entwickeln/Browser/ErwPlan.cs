using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Geraete;

namespace Trendo.Core.Entwickeln.Browser;

/// <summary>T-0825b: Plan einer Browser-Erweiterung (Manifest V3) für Chrome, Edge und Firefox.</summary>
public sealed class ErwPlan
{
    public string Kennung { get; set; } = "";
    public string Name { get; set; } = "Meine Erweiterung";
    public string Beschreibung { get; set; } = "";
    public string Version { get; set; } = "1.0";
    /// <summary>Kennung für Firefox, sieht aus wie eine E-Mail-Adresse.</summary>
    public string Gecko { get; set; } = "meine@erweiterung.beispiel";
    public string Farbe { get; set; } = "#1f5f8c";
    public string Symbol { get; set; } = "stern";
    /// <summary>klick: nur nach einem Klick auf das Symbol; liste: von selbst auf genannten Seiten; alle: von selbst überall.</summary>
    public string Wo { get; set; } = "klick";
    public List<string> Seiten { get; set; } = [];
    public List<ErwTeil> Teile { get; set; } = [];
    public bool Merken { get; set; }
    public bool Notiz { get; set; }
    public bool Popup { get; set; } = true;
    public bool Leiste { get; set; }
    public bool Kontext { get; set; }
    public bool Optionen { get; set; }
    /// <summary>Tastenkürzel wie Alt+Shift+E, leer = keins.</summary>
    public string Kuerzel { get; set; } = "";
    public string Js { get; set; } = "";
    public string Css { get; set; } = "";
    /// <summary>Testseite: eine Zeile je Absatz, „# “ Überschrift, „.klasse “ davor gibt eine Klasse, „&gt; “ ein Eingabefeld.</summary>
    public string Test { get; set; } = "";

    public const int MaxTeile = 30, MaxSeiten = 40, MaxCode = 40_000;
    public static readonly (string Id, string Name, string Hinweis)[] Arten =
    [
        ("ersetzen", "Text ersetzen", "Tauscht ein Wort auf der Seite aus"), ("hervorheben", "Wort hervorheben", "Färbt ein Wort gelb"), ("ausblenden", "Bereich ausblenden", "Versteckt Teile der Seite, zum Beispiel .hinweis"),
        ("lesbar", "Leichter lesen", "Mehr Zeilenabstand, keine Bewegung"),
    ];
    public static readonly (string Id, string Name)[] Orte = [("klick", "Nur nach einem Klick auf das Symbol"), ("liste", "Von selbst auf bestimmten Seiten"), ("alle", "Von selbst auf allen Seiten")];

    /// <summary>Läuft etwas auf der Webseite selbst?</summary>
    public bool Inhalt() => Teile.Count > 0 || Js.Trim() != "" || Css.Trim() != "";
    public JsonObject Json() => BizJson.To(this);
    public static ErwPlan Aus(JsonObject o)
    {
        var p = BizJson.FromStreng<ErwPlan>(o) ?? throw new BizDatenException("Die Daten der Erweiterung sind leer.");
        if (p.Seiten is null || p.Seiten.Any(s => s is null) || p.Teile is null || p.Teile.Any(t => t?.Suche is null || t.Ersatz is null || t.Id is null || t.Art is null) || p.Js is null || p.Css is null || p.Test is null || p.Name is null || p.Beschreibung is null || p.Kuerzel is null || p.Gecko is null) throw new BizDatenException("In den Daten der Erweiterung fehlen Teile.");
        return p;
    }
    public ErwTeil? TeilOf(string id) => Teile.FirstOrDefault(t => t.Id == id);
    public string NeueId() { var n = 1; while (TeilOf("b" + n) is not null) n++; return "b" + n; }

    static bool Zeile(string? s, int max) => s is not null && s.Length <= max && s.All(c => !char.IsControl(c) && (int)c is < 0x2028 or > 0x202e);
    static bool Code(string? s, int max) => s is not null && s.Length <= max && s.All(c => !char.IsControl(c) || c is '\n' or '\t');
    public static bool SeiteGut(string? s) => s is { Length: <= 120 } && Regex.IsMatch(s, @"^(\*\.)?([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z][a-z0-9-]{0,61}[a-z0-9]\z", RegexOptions.CultureInvariant);
    /// <summary>Macht aus einer eingetippten Adresse den Namen der Seite: „https://www.Beispiel.de/a“ wird „www.beispiel.de“.</summary>
    public static string SeiteAus(string s) { s = s.Trim().ToLowerInvariant(); var i = s.IndexOf("://", StringComparison.Ordinal); if (i >= 0) s = s[(i + 3)..]; return s.Split('/', '?', '#', ':')[0]; }
    /// <summary>Eine Auswahl darf nichts enthalten, womit sie aus ihrer CSS-Regel ausbrechen könnte, und nicht die ganze Seite treffen.</summary>
    public static bool AuswahlGut(string s) => s.Trim() != "" && s.Length <= 200 && !s.Any(c => "{}<;@\\/".Contains(c)) && s.Split(',').All(t => t.Trim().ToLowerInvariant() is not ("" or "*" or "html" or "body" or ":root"));

    /// <summary>Der erste Fehler in Alltagswörtern, null = alles gut.</summary>
    public string? Problem()
    {
        if (!Zeile(Name, 45) || Name.Trim() == "") return "Der Name braucht 1 bis 45 Zeichen.";
        if (!Zeile(Beschreibung, 132)) return "Die Beschreibung darf höchstens 132 Zeichen lang sein.";
        if (!Regex.IsMatch(Version ?? "", @"^(0|[1-9][0-9]{0,3})(\.(0|[1-9][0-9]{0,3})){0,2}\z") || Version!.Split('.').All(t => t == "0")) return "Die Version braucht die Form 1.0 oder 1.2.3.";
        if (Gecko is not { Length: <= 80 } || !Regex.IsMatch(Gecko, @"^[a-z0-9._-]+@[a-z0-9._-]+\z")) return "Die Firefox-Kennung braucht die Form name@firma.de.";
        if (!Regex.IsMatch(Farbe ?? "", @"^#[0-9a-f]{6}\z")) return "Die Farbe braucht die Form #1f5f8c.";
        if (!AppSymbole.Alle.Any(s => s.Id == Symbol)) return "Das Symbol ist unbekannt.";
        if (!Orte.Any(o => o.Id == Wo)) return "Wo die Erweiterung läuft, ist unbekannt.";
        if (Seiten.Count > MaxSeiten) return $"Höchstens {MaxSeiten} Seiten.";
        if (Seiten.FirstOrDefault(s => !SeiteGut(s)) is { } f) return $"„{f}“ ist keine gültige Seite. Schreib zum Beispiel beispiel.de.";
        if (Kuerzel != "" && !Regex.IsMatch(Kuerzel, @"^(Alt|Ctrl)\+Shift\+[A-Z0-9]\z")) return "Das Tastenkürzel braucht die Form Alt+Shift+E oder Ctrl+Shift+E.";
        if (Teile.Count > MaxTeile) return $"Höchstens {MaxTeile} Bausteine.";
        if (!Code(Js, MaxCode) || !Code(Css, MaxCode)) return "Der eigene Code ist zu lang oder enthält Steuerzeichen.";
        if (!Code(Test, 4000)) return "Die Testseite ist zu lang.";
        var ids = new HashSet<string>();
        foreach (var t in Teile)
        {
            if (!AppPlan.IdGut(t.Id) || !ids.Add(t.Id)) return "Ein Baustein hat eine ungültige Kennung.";
            if (!Arten.Any(a => a.Id == t.Art)) return "Ein Baustein hat eine unbekannte Art.";
            if (!Zeile(t.Suche, 200) || !Zeile(t.Ersatz, 200)) return "Text in einem Baustein darf höchstens 200 Zeichen in einer Zeile haben.";
            if (t.Art is "ersetzen" or "hervorheben" && t.Suche.Trim() == "") return $"Beim Baustein „{Arten.First(a => a.Id == t.Art).Name}“ fehlt das gesuchte Wort.";
            if (t.Art == "ausblenden" && !AuswahlGut(t.Suche)) return $"„{t.Suche}“ geht nicht als Auswahl. Schreib zum Beispiel .hinweis für eine Klasse oder #banner für eine Kennung.";
        }
        return null;
    }
    /// <summary>Was noch fehlt, damit die Erweiterung etwas Sinnvolles tut.</summary>
    public List<string> Hinweise()
    {
        var r = new List<string>();
        if (!Inhalt() && !Merken && !Notiz) r.Add("Die Erweiterung macht noch nichts. Füg einen Baustein hinzu.");
        if (Inhalt() && Wo == "liste" && Seiten.Count == 0) r.Add("Es ist noch keine Seite eingetragen, auf der die Erweiterung laufen soll.");
        if (Inhalt() && Wo == "liste" && Seiten.FirstOrDefault(ErwPruefung.GanzeEndung) is { } weit) r.Add($"„{weit}“ trifft fast alle Seiten mit dieser Endung, auch Banken und E-Mail. Trag besser die einzelnen Seiten ein.");
        if ((Merken || Notiz) && !Popup && !Leiste) r.Add("Für gemerkte Seiten und Notizen fehlt ein Fenster. Schalte das kleine Fenster oder die Seitenleiste ein.");
        if (Beschreibung.Trim() == "") r.Add("Die Beschreibung für den Store fehlt.");
        if (Gecko.EndsWith(".beispiel", StringComparison.Ordinal)) r.Add("Die Firefox-Kennung ist noch das Beispiel. Ändere sie vor dem Veröffentlichen.");
        return r;
    }

    /// <summary>Für die KI: genau ein Baustein am Ende.</summary>
    public string TeilDazu(string art, string suche, string ersatz, bool ganz = true, bool gross = true)
    {
        var a = Arten.FirstOrDefault(x => string.Equals(x.Id, art.Trim(), StringComparison.OrdinalIgnoreCase) || string.Equals(x.Name, art.Trim(), StringComparison.OrdinalIgnoreCase)); if (a.Id is null) throw new ArgumentException($"Den Baustein „{art}“ gibt es nicht. Möglich sind: {string.Join(", ", Arten.Select(x => x.Id))}.");
        var t = new ErwTeil { Id = NeueId(), Art = a.Id, Suche = a.Id == "lesbar" ? "" : suche.Trim(), Ersatz = a.Id == "ersetzen" ? ersatz.Trim() : "", Ganz = ganz, Gross = gross }; Teile.Add(t); return t.Satz;
    }
    /// <summary>Nach einer Änderung der lokalen KI darf nur ein Baustein am Ende dazugekommen sein.</summary>
    public static bool NurEinTeil(ErwPlan a, ErwPlan b) { b = Aus(b.Json()); if (b.Teile.Count == a.Teile.Count + 1) b.Teile.RemoveAt(b.Teile.Count - 1); return a.Json().ToJsonString() == b.Json().ToJsonString(); }
}

public sealed class ErwTeil
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "ersetzen";
    public string Suche { get; set; } = "";
    public string Ersatz { get; set; } = "";
    /// <summary>Nur ganze Wörter.</summary>
    public bool Ganz { get; set; } = true;
    /// <summary>Groß- und Kleinschreibung beachten.</summary>
    public bool Gross { get; set; } = true;
    [System.Text.Json.Serialization.JsonIgnore] public string Satz => Art switch { "ersetzen" => Ersatz == "" ? $"„{Suche}“ entfernen" : $"„{Suche}“ durch „{Ersatz}“ ersetzen", "hervorheben" => $"„{Suche}“ hervorheben", "ausblenden" => $"{Suche} ausblenden", _ => "Leichter lesen" };
}

/// <summary>T-0825b: fertige kleine Erweiterungen zum Umbauen.</summary>
public static class ErwVorlagen
{
    public static readonly (string Id, string Name, string Hinweis)[] Alle =
    [
        ("woerter", "Wörter austauschen", "Ersetzt und markiert Wörter auf deinen Seiten"), ("ruhe", "Ruhige Seite", "Blendet Hinweise aus und macht Text leichter lesbar"),
        ("notizen", "Notiz zur Seite", "Notizen und Merkliste am Symbol und in der Seitenleiste"), ("code", "Eigener Code", "Ein kleines Skript mit JavaScript und CSS"), ("leer", "Leere Erweiterung", "Nur Name und Symbol"),
    ];
    const string Seite = "# Rezepte aus der Region\nUnser Newsletter kommt jeden Freitag. Im Newsletter stehen neue Rezepte.\n.hinweis Melde dich jetzt an und verpasse nichts!\nFür die Suppe brauchst du drei Möhren und eine Zwiebel.\n.werbung Anzeige: Töpfe im Angebot\n> Newsletter";
    const string Js = "// Zählt die Wörter der Seite und zeigt das Ergebnis oben an.\nconst woerter = document.body.innerText.split(/\\s+/).filter(Boolean).length;\nconst zeile = document.createElement('p');\nzeile.className = 'wortzahl';\nzeile.textContent = `${woerter} Wörter`;\ndocument.body.prepend(zeile);";
    const string Css = ".wortzahl {\n  padding: 8px 12px;\n  background: #141312;\n  color: #ffffff;\n}";
    static ErwTeil T(string id, string art, string suche = "", string ersatz = "") => new() { Id = id, Art = art, Suche = suche, Ersatz = ersatz };

    public static ErwPlan Neu(string id, string kennung)
    {
        var v = Alle.First(a => a.Id == id); var p = new ErwPlan { Kennung = kennung, Name = v.Name, Beschreibung = v.Hinweis + ".", Gecko = id + "@erweiterung.beispiel", Test = Seite };
        switch (id)
        {
            case "woerter": p.Symbol = "haken"; p.Wo = "liste"; p.Seiten = ["example.com"]; p.Teile = [T("b1", "ersetzen", "Newsletter", "Rundbrief"), T("b2", "hervorheben", "Suppe")]; p.Kuerzel = "Alt+Shift+W"; p.Optionen = true; break;
            case "ruhe": p.Symbol = "herz"; p.Farbe = "#1f6f5c"; p.Teile = [T("b1", "ausblenden", ".hinweis, .werbung"), T("b2", "lesbar")]; p.Kontext = true; break;
            case "notizen": p.Symbol = "liste"; p.Farbe = "#7a4b12"; p.Merken = p.Notiz = p.Leiste = p.Kontext = p.Optionen = true; break;
            case "code": p.Symbol = "plus"; p.Js = Js; p.Css = Css; break;
        }
        return p;
    }
}
