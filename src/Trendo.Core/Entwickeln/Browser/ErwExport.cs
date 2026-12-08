using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trendo.Core.Entwickeln.Geraete;

namespace Trendo.Core.Entwickeln.Browser;

/// <summary>T-0825b: macht aus einem <see cref="ErwPlan"/> eine fertige Erweiterung nach Manifest V3. Der Code ist lesbar, lädt nichts nach und bittet nur um nötige Rechte. Stand der Regeln: 08.12.2026 (developer.chrome.com, learn.microsoft.com, extensionworkshop.com).</summary>
public static class ErwExport
{
    public static readonly (string Id, string Name)[] Browser = [("chrome", "Chrome"), ("edge", "Edge"), ("firefox", "Firefox")];
    static string Vorlage(string name) { using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Trendo.Core.Browser." + name) ?? throw new InvalidOperationException($"Der Baustein {name} fehlt in Trendo."); using var r = new StreamReader(s, Encoding.UTF8); return r.ReadToEnd().ReplaceLineEndings("\n"); }
    static byte[] U(string s) => new UTF8Encoding(false).GetBytes(s.ReplaceLineEndings("\n"));
    static JsonArray A(IEnumerable<string> l) => new([.. l.Select(x => (JsonNode)x)]);

    /// <summary>Wird etwas auf der Seite ausgeführt, das erst ein Klick startet?</summary>
    static bool Klick(ErwPlan p) => p.Inhalt() && p.Wo == "klick";
    static bool Schalter(ErwPlan p) => p.Teile.Count > 0 || Klick(p);
    public static List<string> Rechte(ErwPlan p, string browser = "chrome")
    {
        var r = new List<string>(); if (Klick(p) || p.Merken || p.Notiz) r.Add("activeTab"); if (p.Teile.Count > 0 || p.Merken || p.Notiz || p.Popup || p.Leiste || p.Optionen) r.Add("storage"); if (Klick(p)) r.Add("scripting");
        if (p.Kontext && (Schalter(p) || p.Merken || p.Notiz)) r.Add("contextMenus"); if (p.Leiste && browser != "firefox") r.Add("sidePanel"); return r;
    }
    static List<string> Skripte(ErwPlan p) { var l = new List<string>(); if (p.Teile.Count > 0) l.AddRange(["plan.js", "inhalt.js"]); if (p.Js.Trim() != "") l.Add("eigener.js"); return l; }

    /// <summary>Was die mitgelieferten Skripte über die Erweiterung wissen müssen.</summary>
    static JsonObject Daten(ErwPlan p) => new()
    {
        ["wo"] = p.Wo, ["merken"] = p.Merken, ["notiz"] = p.Notiz, ["popup"] = p.Popup, ["leiste"] = p.Leiste, ["optionen"] = p.Optionen, ["kontext"] = Rechte(p).Contains("contextMenus"), ["kuerzel"] = p.Kuerzel != "", ["css"] = p.Css.Trim() != "", ["schalter"] = Schalter(p), ["inhalt"] = A(Skripte(p)),
        ["teile"] = new JsonArray([.. p.Teile.Select(t => new JsonObject { ["id"] = t.Id, ["art"] = t.Art, ["suche"] = t.Suche, ["ersatz"] = t.Ersatz, ["ganz"] = t.Ganz, ["gross"] = t.Gross, ["satz"] = t.Satz })]),
    };

    /// <param name="test">Testkopie: läuft zusätzlich von selbst auf der Testseite dieses PCs (127.0.0.1). Nie im Export.</param>
    public static JsonObject Manifest(ErwPlan p, string browser, bool test = false)
    {
        var ff = browser == "firefox"; JsonObject Bilder(params int[] g) { var o = new JsonObject(); foreach (var n in g) o[$"{n}"] = $"symbole/symbol-{n}.png"; return o; }
        var m = new JsonObject { ["manifest_version"] = 3, ["name"] = p.Name, ["version"] = p.Version }; if (p.Beschreibung.Trim() != "") m["description"] = p.Beschreibung; m["icons"] = Bilder(16, 32, 48, 128);
        if (ff) m["browser_specific_settings"] = new JsonObject { ["gecko"] = new JsonObject { ["id"] = p.Gecko, ["strict_min_version"] = "142.0", ["data_collection_permissions"] = new JsonObject { ["required"] = A(["none"]) } } }; else m["minimum_chrome_version"] = "120";
        var ak = new JsonObject { ["default_title"] = p.Name, ["default_icon"] = Bilder(16, 32) }; if (p.Popup) ak["default_popup"] = "popup.html"; m["action"] = ak;
        if (Rechte(p, browser) is { Count: > 0 } re) m["permissions"] = A(re);
        m["background"] = ff ? new JsonObject { ["scripts"] = A(["plan.js", "speicher.js", "hintergrund.js"]) } : new JsonObject { ["service_worker"] = "hintergrund.js" };
        if (p.Leiste) { if (ff) m["sidebar_action"] = new JsonObject { ["default_panel"] = "leiste.html", ["default_title"] = p.Name, ["default_icon"] = Bilder(16, 32), ["open_at_install"] = false }; else m["side_panel"] = new JsonObject { ["default_path"] = "leiste.html" }; }
        if (p.Optionen) m["options_ui"] = new JsonObject { ["page"] = "optionen.html", ["open_in_tab"] = true };
        if (p.Kuerzel != "" && (Schalter(p) || p.Popup || p.Leiste))
        {
            var k = new JsonObject { ["suggested_key"] = new JsonObject { ["default"] = p.Kuerzel } }; if (Schalter(p)) k["description"] = Klick(p) ? "Auf dieser Seite anwenden" : "Bausteine aus oder an"; m["commands"] = new JsonObject { [Schalter(p) ? "umschalten" : "_execute_action"] = k };
        }
        var wo = p.Wo == "alle" ? ["http://*/*", "https://*/*"] : p.Wo == "liste" ? p.Seiten.Select(s => $"*://{s}/*").Distinct().ToList() : new List<string>(); if (test && p.Wo != "alle") wo.Add("http://127.0.0.1/*");
        if (p.Inhalt() && wo.Count > 0) { var c = new JsonObject { ["matches"] = A(wo), ["run_at"] = "document_idle" }; if (Skripte(p) is { Count: > 0 } js) c["js"] = A(js); if (p.Css.Trim() != "") c["css"] = A(["eigener.css"]); m["content_scripts"] = new JsonArray(c); }
        return m;
    }

    public static SortedDictionary<string, byte[]> Dateien(ErwPlan p, string browser, bool test = false)
    {
        if (p.Problem() is { } x) throw new InvalidOperationException(x); if (ErwPruefung.Code(p).FirstOrDefault(f => f.Rot) is { } f) throw new InvalidOperationException($"{(f.Css ? "Eigenes CSS" : "Eigener Code")}, Zeile {f.Zeile}: {f.Text} Ändere die Stelle, vorher gibt Trendo die Erweiterung nicht weiter.");
        var bild = new AppPlan { Geraet = "handy", Farbe = p.Farbe, Symbol = p.Symbol }; var (h, d) = (AppFarben.Fuer(bild, false), AppFarben.Fuer(bild, true)); var name = AppExport.Xml(p.Name); string Seite(string art) => Vorlage("fenster.html").Replace("ART", art).Replace("NAME", name);
        var r = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["manifest.json"] = U(Manifest(p, browser, test).ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n"), ["plan.js"] = U("globalThis.PLAN = " + Daten(p).ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.Default }) + ";\n"),
            ["speicher.js"] = U(Vorlage("speicher.js")), ["hintergrund.js"] = U(Vorlage("hintergrund.js")),
        };
        foreach (var n in new[] { 16, 32, 48, 128 }) r[$"symbole/symbol-{n}.png"] = AppSymbole.Png(bild, n, n, n < 48 ? 0.8 : 0.66);
        if (p.Teile.Count > 0) r["inhalt.js"] = U(Vorlage("inhalt.js")); if (p.Js.Trim() != "") r["eigener.js"] = U("(() => {\n" + p.Js + "\n})();\n"); if (p.Css.Trim() != "") r["eigener.css"] = U(p.Css + "\n");
        if (p.Popup) r["popup.html"] = U(Seite("popup")); if (p.Leiste) r["leiste.html"] = U(Seite("leiste")); if (p.Popup || p.Leiste) r["fenster.js"] = U(Vorlage("fenster.js"));
        if (p.Optionen) { r["optionen.html"] = U(Vorlage("optionen.html").Replace("NAME", name)); r["optionen.js"] = U(Vorlage("optionen.js")); }
        if (p.Popup || p.Leiste || p.Optionen) r["fenster.css"] = U(Vorlage("fenster.css").Replace("HELL_AKZENT", h.Akzent).Replace("HELL_AUF", h.AufAkzent).Replace("DUNKEL_AKZENT", d.Akzent).Replace("DUNKEL_AUF", d.AufAkzent));
        return r;
    }

    public const string NeueFassung = "Neue Fassung: Entpack sie in denselben Ordner und ersetz die alten Dateien, dann im Browser neu laden. Aus einem anderen Ordner gilt sie im Browser als andere Erweiterung, und deine gespeicherten Notizen und gemerkten Seiten fehlen dort.";
    public static string Laden(string browser) => browser == "firefox" ? "about:debugging#/runtime/this-firefox öffnen, „Temporäres Add-on laden“ wählen und die Datei manifest.json aus dem Ordner nehmen. Nach einem Neustart von Firefox ist sie wieder weg." : $"{browser}://extensions öffnen, den Entwicklermodus einschalten, „Entpackte Erweiterung laden“ wählen und den Ordner nehmen.";
    public static string Checkliste(ErwPlan p)
    {
        var s = new StringBuilder($"# Store-Checkliste: {AppExport.Markdown(p.Name)} {p.Version}\n\nTrendo veröffentlicht nichts. Das Hochladen machst du selbst.\n\n## Vorher\n\n- [ ] In jedem Browser einmal ausprobiert. In Firefox prüft Trendo nicht selbst.\n- [ ] Die Version steigt bei jeder neuen Fassung.\n- [ ] Name und Symbol verletzen keine Marke.\n- [ ] Mindestens ein Bildschirmfoto mit 1280 × 800 Punkten\n");
        foreach (var h in p.Hinweise()) s.Append($"- [ ] {h}\n"); s.Append("\n## Rechte und Begründung für das Formular\n\n"); var re = ErwPruefung.Rechte(p); if (re.Count == 0) s.Append("- Die Erweiterung braucht keine Rechte.\n"); foreach (var r in re) s.Append($"- `{r.Id}` ({ErwPruefung.Ampel[r.Ampel]}): {r.Warum} {r.Darf}\n");
        s.Append("\n## Datenschutz\n\n" + (p.Js.Trim() != "" ? "- [ ] Die Erweiterung enthält eigenen Code. Prüf, ob er Daten verschickt, und gib das im Formular an. Für Firefox steht im Manifest „keine Daten“.\n" : "- Die Bausteine von Trendo schicken nichts ins Internet. Einstellungen, Notizen und gemerkte Seiten bleiben im Browser.\n") + "- [ ] Angaben zum Datenschutz im Formular ausgefüllt\n\n## Stores\n\n- Chrome Web Store: Entwicklerkonto mit einmaliger Gebühr, ZIP für Chrome\n- Microsoft Edge Add-ons: Konto im Partner Center, ZIP für Edge\n- Firefox Add-ons (AMO): Konto bei Mozilla, ZIP für Firefox. Mozilla unterschreibt die Datei.\n\n## Zum Ausprobieren laden\n\n");
        foreach (var b in Browser) s.Append($"- {b.Name}: {Laden(b.Id)}\n"); return s.ToString();
    }
}
