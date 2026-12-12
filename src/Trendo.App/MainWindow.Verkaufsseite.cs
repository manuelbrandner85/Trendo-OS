using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business.Gestalten;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using static Trendo.Core.Business.Gestalten.GestaltenKit;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820b (Etappe 0.9.138 „Business &amp; Geld“, Freigabe 06.12.2026): Studio „Verkaufsseiten“ (STUDIO-SALESPAGE-01) als Programm der Hülle.
/// Baukasten wie in Landingpage-Programmen (Vorbild Webflow/Unbounce, Clean-Room): Abschnitte Kopf, Vorteile, Preise, Stimmen, Fragen, Handlungsaufruf, Text;
/// Vorschau für Desktop und Handy, Farben aus dem Logo, Pflichtangaben (Impressum nach § 5 DDG, Datenschutz) mit Prüfung.
/// Ausgabe als eigenständiges HTML/CSS ohne Skripte (<see cref="Verkaufsseite"/>), genaue Prüfung mit axe-core (<see cref="AxeCheck"/>).
/// Veröffentlicht wird nur über „Webseite bauen“ – dort mit Freigabe („Ja“). Die KI legt Abschnitte an (Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt).</summary>
public partial class MainWindow
{
    public const string VsKey = "verkaufsseite-programm";
    public const string VsStudio = "STUDIO-SALESPAGE-01";
    public static readonly string[] VsModes = ["Bearbeiten", "Vorschau Desktop", "Vorschau Handy"];
    /// <summary>Reihenfolge, in der „Abschnitt hinzufügen“ die übliche Verkaufsseite aufbaut.</summary>
    static readonly string[] VsOrder = ["kopf", "vorteile", "preis", "stimmen", "faq", "aufruf"];

    readonly Dictionary<string, int> _vsMode = [];
    readonly Dictionary<string, string> _vsSel = [];
    string _vsAxe = "";
    public string VsAxeMessage => _vsAxe;

    private void InitVerkaufsseite() => RegisterProgram(FachTabs, VsSpec(), "verkaufsseite", "landingpage", "landing page", "angebotsseite", "produktseite", "salespage", "sales page", "verkaufen", "angebot", "preise", "kundenstimmen", "faq", "handlungsaufruf", "impressum");

    // ---------------- Zustand ----------------

    public int VsModeOf(ProgramDocument d) => _vsMode.GetValueOrDefault(d.Id);
    public void VsSetMode(ProgramDocument d, int mode) => _vsMode[d.Id] = Math.Clamp(mode, 0, VsModes.Length - 1);
    public string? VsSelected(ProgramDocument d)
    {
        var l = Verkaufsseite.Bloecke(d.Data);
        return _vsSel.TryGetValue(d.Id, out var id) && l.Any(b => b.Id == id) ? id : l.FirstOrDefault()?.Id;
    }
    public void VsSelect(ProgramDocument d, string id) { _vsSel[d.Id] = id; _vsMode[d.Id] = 0; }

    public Verkaufsseite.Block VsAdd(ProgramDocument d, string? typ = null)
    {
        var l = Verkaufsseite.Bloecke(d.Data);
        typ ??= VsOrder.FirstOrDefault(t => l.All(b => b.Typ != t)) ?? "text";
        var b = Verkaufsseite.NeuerBlock(typ);
        // nach dem gewählten Abschnitt einfügen, ein Handlungsaufruf bleibt sonst unten
        var at = VsSelected(d) is { } sel ? l.FindIndex(x => x.Id == sel) + 1 : l.Count;
        if (typ != "aufruf" && at >= l.Count && l.Count > 0 && l[^1].Typ == "aufruf") at = l.Count - 1;
        l.Insert(Math.Clamp(at, 0, l.Count), b);
        d.Edit(Verkaufsseite.ArtName(typ) + " hinzugefügt", x => Verkaufsseite.Speichern(x, l));
        VsSelect(d, b.Id);
        _progMsg[VsKey] = $"„{Verkaufsseite.ArtName(typ)}“ hinzugefügt – Texte in der Mitte überschreiben.";
        return b;
    }

    public void VsSetField(ProgramDocument d, string id, string field, string value)
    {
        var l = Verkaufsseite.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id);
        if (i < 0) throw new InvalidOperationException("Diesen Abschnitt gibt es nicht mehr.");
        var v = (value ?? "").Replace("\r", "");
        if (v.Length > Verkaufsseite.MaxText) v = v[..Verkaufsseite.MaxText];
        var b = l[i];
        l[i] = field switch
        {
            "titel" => b with { Titel = v.Trim() }, "text" => b with { Text = v }, "eintraege" => b with { Eintraege = v },
            "knopf" => b with { Knopf = v.Trim() }, "link" => b with { Link = v.Trim() }, "bildtext" => b with { BildText = v.Trim() },
            _ => throw new ArgumentException("Unbekanntes Feld."),
        };
        if (l[i] == b) return;
        d.Edit(field switch { "titel" => "Überschrift", "eintraege" => "Einträge", "knopf" => "Knopf", "link" => "Link", _ => "Text" }, x => Verkaufsseite.Speichern(x, l));
        if (field == "link" && v.Trim().Length > 0 && SafeLink(v) is null) _progMsg[VsKey] = "Dieser Link geht nicht: erlaubt sind https://…, mailto:…, tel:… und #abschnitt.";
    }

    public void VsMove(ProgramDocument d, int from, int to)
    {
        var l = Verkaufsseite.Bloecke(d.Data);
        if (from < 0 || from >= l.Count || to < 0 || to >= l.Count || from == to) return;
        var b = l[from]; l.RemoveAt(from); l.Insert(to, b);
        d.Edit("Abschnitt verschoben", x => Verkaufsseite.Speichern(x, l)); _vsSel[d.Id] = b.Id;
    }

    public void VsDelete(ProgramDocument d, string id)
    {
        var l = Verkaufsseite.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id); if (i < 0) return;
        var name = Verkaufsseite.ArtName(l[i].Typ); l.RemoveAt(i);
        d.Edit(name + " gelöscht", x => Verkaufsseite.Speichern(x, l));
        if (l.Count > 0) _vsSel[d.Id] = l[Math.Min(i, l.Count - 1)].Id; else _vsSel.Remove(d.Id);
        _progMsg[VsKey] = $"„{name}“ gelöscht – Strg+Z holt ihn zurück.";
    }

    public void VsDuplicate(ProgramDocument d, string id)
    {
        var l = Verkaufsseite.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id); if (i < 0) return;
        var c = l[i] with { Id = NeueId("b") }; l.Insert(i + 1, c);
        d.Edit("Abschnitt kopiert", x => Verkaufsseite.Speichern(x, l)); _vsSel[d.Id] = c.Id;
    }

    public void VsSetImage(ProgramDocument d, string id, string file)
    {
        if (!KreativSafe.LocalFile(file, 4_000_000)) throw new InvalidOperationException("Wähle ein Bild (PNG oder JPEG, höchstens 4 MB) auf diesem Rechner.");
        if (Path.GetExtension(file).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg")) throw new InvalidDataException("Bilder gehen als PNG oder JPEG.");
        var bytes = File.ReadAllBytes(file);
        using (var bmp = SkiaSharp.SKBitmap.Decode(bytes)) if (bmp is null) throw new InvalidDataException("Das Bild ließ sich nicht lesen.");
        var l = Verkaufsseite.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id);
        if (i < 0) throw new InvalidOperationException("Diesen Abschnitt gibt es nicht mehr.");
        l[i] = l[i] with { Bild = VectorKit.ToDataUri(bytes, file) };
        d.Edit("Bild eingesetzt", x => Verkaufsseite.Speichern(x, l));
        _progMsg[VsKey] = l[i].BildText.Length == 0 ? "Bild eingesetzt – bitte beschreib es kurz für Menschen, die nicht sehen (Feld „Bildbeschreibung“)." : "Bild eingesetzt.";
    }

    public void VsRemoveImage(ProgramDocument d, string id)
    {
        var l = Verkaufsseite.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id); if (i < 0 || l[i].Bild.Length == 0) return;
        l[i] = l[i] with { Bild = "", BildText = "" };
        d.Edit("Bild entfernt", x => Verkaufsseite.Speichern(x, l));
    }

    public void VsSetPage(ProgramDocument d, string field, string value)
    {
        var v = (value ?? "").Trim();
        switch (field)
        {
            case "titel": case "beschreibung": if (Feld(d.Data, field) == v) return; d.Edit(field == "titel" ? "Seitentitel" : "Beschreibung", x => x[field] = v.Length > 300 ? v[..300] : v); break;
            case "schrift": if (v is not ("modern" or "klassisch")) throw new ArgumentException("Schrift ist „modern“ oder „klassisch“."); d.Edit("Schrift", x => x["schrift"] = v); break;
            case "anbieter" or "anschrift" or "email" or "telefon" or "datenschutz":
                if (Verkaufsseite.Pflicht(d.Data, field) == v) return; d.Edit("Pflichtangabe", x => Verkaufsseite.SetzePflicht(x, field, value ?? "")); break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    }

    public void VsSetColor(ProgramDocument d, string rolle, string farbe)
    {
        if (!IstFarbe(farbe.Trim())) throw new ArgumentException("Farbe bitte als #RRGGBB eintragen, z. B. #1E3A5F.");
        d.Edit("Farbe", x => Verkaufsseite.SetzeFarbe(x, rolle, farbe.Trim()));
    }

    /// <summary>Haupt- und Akzentfarbe aus dem Logo übernehmen (ein Rückgängig-Schritt). Hintergrund und Schrift bleiben – die Prüfung meldet zu wenig Kontrast.</summary>
    public void VsColorsFrom(ProgramDocument d, string haupt, string akzent, string quelle)
    {
        d.Edit("Farben aus dem Logo", x => { Verkaufsseite.SetzeFarbe(x, "haupt", haupt); Verkaufsseite.SetzeFarbe(x, "akzent", akzent); });
        var f = Verkaufsseite.FarbenVon(d.Data);
        _progMsg[VsKey] = $"Farben aus „{quelle}“: Hauptfarbe {f.Haupt}, Akzent {f.Akzent}." + (Kontrast(f.Haupt, f.Hintergrund) < 3 ? " ⚠ Die Hauptfarbe ist auf dem Hintergrund schwer lesbar – rechts eine dunklere wählen." : "") + " Strg+Z nimmt sie zurück.";
    }

    void VsPickLogoColors(ProgramDocument d)
    {
        if (GestaltenFarbenAusOffenemLogo() is { } open) { VsColorsFrom(d, open.Haupt, open.Akzent, open.Name); return; }
        _ = ProgramPickThen(VsKey, "vs-logo", "Logo wählen (SVG, PNG oder JPEG)", ["svg", "png", "jpg", "jpeg"], false, files => { var (h, a) = GestaltenFarbenAusDatei(files[0]); VsColorsFrom(d, h, a, Path.GetFileName(files[0])); });
    }

    // ---------------- Ausgabe, Prüfung, Übergabe ----------------

    static string VsFolderOf(string f) => Path.Combine(Path.GetDirectoryName(f)!, Path.GetFileNameWithoutExtension(f));
    static void VsNeedContent(ProgramDocument d) { if (Verkaufsseite.Bloecke(d.Data).Count == 0) throw new InvalidOperationException("Die Seite hat noch keinen Abschnitt – zuerst „Abschnitt hinzufügen“."); }

    /// <summary>Genaue Barrierefreiheitsprüfung mit axe-core in jsdom (Seiten-Skripte laufen nicht, nichts geht ins Netz) – auf einer Kopie im Temp-Ordner.</summary>
    public void VsAxe(ProgramDocument d) { VsNeedContent(d); _ = VsAxeAsync(d); }

    public async Task VsAxeAsync(ProgramDocument d)
    {
        var node = AxeRunOverride is not null ? "node" : Cli.Find("node");
        if (node is null) { _vsAxe = "Node.js fehlt – die genaue Prüfung braucht Node.js (unter Programme einrichten). Die eigene Prüfung rechts gilt weiter."; Show(VsKey); return; }
        if (!AxeReady) { _vsAxe = "Die genaue Prüfung (axe-core) ist noch nicht eingerichtet – in „Webseite bauen“ unter Qualität einmal „Genaue Barrierefreiheitsprüfung einrichten“ wählen."; Show(VsKey); return; }
        var dir = Path.Combine(Path.GetTempPath(), "trendo-verkaufsseite-axe-" + Guid.NewGuid().ToString("N")[..8]);
        _vsAxe = "axe-core prüft die Seite …"; Show(VsKey);
        try
        {
            Verkaufsseite.SchreibeOrdner(d.Data, dir);
            var (r, msg) = await Task.Run(() => AxeCheck.Run(node, AxeDir, dir, run: AxeRunOverride));
            _vsAxe = r is null ? "Prüfung ging nicht: " + msg
                : msg + (r.Findings.Count == 0 ? " Keine Probleme gefunden (Farbkontrast prüft die eigene Prüfung)." : "\n" + string.Join("\n", r.Findings.Take(10).Select(f => (f.Level == "Fehler" ? "Fehler: " : "Hinweis: ") + f.Text)));
            _core.Audit.Append(Principal.LocalOwner.Name, "verkaufsseite.axe", r is null ? "fehler" : $"{r.Findings.Count} Befunde");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { _vsAxe = "Prüfung ging nicht: " + FriendlyError.Say(e); }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        Show(VsKey);
    }

    /// <summary>Seite an „Webseite bauen“ geben: nur ohne Fehler (Impressum, Datenschutz, Links). Dort wird sie eine eigene Seite; veröffentlicht wird nur nach „Ja“ im Freigabe-Tor.</summary>
    public void VsToWeb(ProgramDocument d)
    {
        VsNeedContent(d);
        var fehler = Verkaufsseite.Pruefen(d.Data).Where(b => b.Stufe == "Fehler").ToList();
        if (fehler.Count > 0) throw new InvalidOperationException($"Noch nicht bereit zum Veröffentlichen – {fehler.Count} Fehler: {fehler[0].Text}");
        _ = VsToWebAsync(d);
    }

    public async Task<string?> VsToWebAsync(ProgramDocument d)
    {
        VsNeedContent(d);
        var fehler = Verkaufsseite.Pruefen(d.Data).Where(b => b.Stufe == "Fehler").ToList();
        if (fehler.Count > 0) { _progMsg[VsKey] = $"Noch nicht bereit zum Veröffentlichen – {fehler.Count} Fehler: {fehler[0].Text}"; Show(VsKey); return null; }
        var file = Path.Combine(WorkFolder(Programs[VsKey].Folder), DevStudio.SafeName(d.Title is { Length: > 0 } t && t != "Unbenannt" ? t : "Verkaufsseite") + " – für Webseite bauen.html");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            AtomicFile.WriteAllText(file, Verkaufsseite.Html(d.Data));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Speicherort voll, gesperrt oder Pfad zu lang: verständlich melden, nicht weiter zu „Webseite bauen“
            _progMsg[VsKey] = "Die Seite ließ sich nicht für „Webseite bauen“ speichern: " + FriendlyError.Say(e); Show(VsKey); return null;
        }
        _core.Audit.Append(Principal.LocalOwner.Name, "verkaufsseite.uebergabe", Path.GetFileName(file));
        _progMsg[VsKey] = "An „Webseite bauen“ übergeben. Veröffentlichen geht dort – erst nach deinem „Ja“.";
        Show("dev");
        try { await WebDesignImportHtml(file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            _progMsg[VsKey] = "Gespeichert als „" + Path.GetFileName(file) + "“, aber „Webseite bauen“ konnte sie nicht übernehmen: " + FriendlyError.Say(e); Show(VsKey); return null;
        }
        return file;
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Abschnitt anlegen“: Die KI schreibt einen Abschnitt (Art, Überschrift, Text, Einträge, Knopf). Pflichtangaben und Farben bleiben gesperrt.</summary>
    ProgramKiAction VsKiSection => new(new AssistAction("abschnitt.anlegen", "Abschnitt der Verkaufsseite anlegen (typ = kopf, vorteile, preis, stimmen, faq, aufruf oder text; eintraege = ein Eintrag je Zeile)",
        ["verkaufsseite", "landingpage", "abschnitt", "angebot", "vorteile", "preise", "fragen", "faq", "stimmen", "aufruf", "kopf", "text", "schreib", "mach", "anlegen"],
        [new AssistParam("typ", "Art des Abschnitts", Words: ["typ", "art"]), new AssistParam("titel", "Überschrift", Words: ["titel", "überschrift"]),
         new AssistParam("text", "Text", Max: 2000, Multiline: true, Required: false), new AssistParam("eintraege", "Einträge, einer je Zeile", Max: 3000, Multiline: true, Required: false),
         new AssistParam("knopf", "Text auf dem Knopf", Required: false), new AssistParam("link", "Ziel des Knopfs (https://…, mailto:…, #abschnitt)", Required: false)]),
        (d, a) =>
        {
            var typ = (a.GetValueOrDefault("typ") ?? "").Trim().ToLowerInvariant();
            if (Verkaufsseite.Arten.All(x => x.Id != typ)) throw new InvalidOperationException($"Die KI hat keine bekannte Abschnittsart geliefert („{typ}“). Nichts übernommen.");
            string A(string k, int max) { var v = (a.GetValueOrDefault(k) ?? "").Replace("\\n", "\n").Replace("\r", "").Trim(); return v.Length > max ? v[..max] : v; }
            var b = Verkaufsseite.NeuerBlock(typ) with { Titel = A("titel", 200), Text = A("text", 2000), Eintraege = A("eintraege", 3000), Knopf = A("knopf", 60), Link = A("link", 500) };
            if (b.Titel.Length == 0 && b.Text.Length == 0 && b.Eintraege.Length == 0) throw new InvalidOperationException("Die KI hat keinen Text geliefert. Nichts übernommen.");
            if (b.Knopf.Length > 0 && SafeLink(b.Link) is null) b = b with { Link = "#kontakt" }; // kein Ziel erfunden: Knopf führt zum Kontakt im Seitenfuß
            if (b.Knopf.Length == 0) b = b with { Link = "" };
            var l = Verkaufsseite.Bloecke(d.Data);
            var at = typ == "kopf" ? 0 : l.Count > 0 && l[^1].Typ == "aufruf" && typ != "aufruf" ? l.Count - 1 : l.Count;
            l.Insert(at, b);
            d.Edit("KI: " + Verkaufsseite.ArtName(typ), x => Verkaufsseite.Speichern(x, l));
            _vsSel[d.Id] = b.Id; _vsMode[d.Id] = 0;
            _progMsg[VsKey] = $"KI: Abschnitt „{Verkaufsseite.ArtName(typ)}“" + (b.Titel.Length > 0 ? $" – „{b.Titel}“." : ".") + " Pflichtangaben und Farben bleiben, wie du sie eingetragen hast.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Abschnitt auf die Seite – ein Rückgängig-Schritt nimmt ihn wieder heraus. Impressum, Datenschutz und Farben ändert die KI nicht." };

    // ---------------- Programm ----------------

    ProgramSpec VsSpec() => new(VsKey, VsStudio, "Verkaufsseiten")
    {
        Sentence = "Verkaufsseite aus Abschnitten bauen – Kopf, Vorteile, Preise, Kundenstimmen, Fragen und Handlungsaufruf – mit Vorschau für Desktop und Handy, Farben aus dem Logo und Pflichtangaben; Ausgabe als eigenständiges HTML/CSS.",
        Folder = "Verkaufsseiten",
        FillHeight = true,
        Templates =
        [
            new("leer", "Leere Verkaufsseite", "Mit dem Kopf beginnen, Abschnitt für Abschnitt", Verkaufsseite.Neu),
            new("beispiel", "Beispiel: Fahrradwerkstatt", "Alle Abschnitte, Impressum und Datenschutz ausgefüllt", Verkaufsseite.Beispiel),
        ],
        Ribbon =
        [
            ("Abschnitt", [
                new ProgramCmd("vs-add", "Abschnitt hinzufügen", d => VsAdd(d), Primary: true, Tip: "Nächsten üblichen Abschnitt anlegen: Kopf, Vorteile, Preise, Stimmen, Fragen, Aufruf") { NoKi = true },
                .. Verkaufsseite.Arten.Select(a => new ProgramCmd("vs-add-" + a.Id, a.Name, d => VsAdd(d, a.Id), Tip: a.Name + " einfügen", Level: 1) { NoKi = true }),
            ]),
            ("Ansicht", [
                new ProgramCmd("vs-edit", "Bearbeiten", d => VsSetMode(d, 0)) { NoKi = true },
                new ProgramCmd("vs-desktop", "Vorschau Desktop", d => VsSetMode(d, 1)) { NoKi = true },
                new ProgramCmd("vs-phone", "Vorschau Handy", d => VsSetMode(d, 2)) { NoKi = true },
                new ProgramCmd("vs-browser", "Im Browser ansehen", d => VsOpenInBrowser(d), Tip: "Die echte HTML-Seite im Standardbrowser öffnen", Level: 1) { NoKi = true },
            ]),
            ("Farben", [
                new ProgramCmd("vs-logo-colors", "Farben aus dem Logo", d => VsPickLogoColors(d), Tip: "Haupt- und Akzentfarbe aus „Logos & Marken“ (offen) oder aus einer Logo-Datei") { NoKi = true },
            ]),
            ("Prüfen und veröffentlichen", [
                new ProgramCmd("vs-axe", "Barrierefreiheit prüfen", d => VsAxe(d), Tip: "Genaue Prüfung mit axe-core (auf diesem PC, ohne Internet)", Level: 1) { NoKi = true },
                new ProgramCmd("vs-to-web", "An „Webseite bauen“ übergeben", d => VsToWeb(d), Tip: "Nur ohne Fehler in der Prüfung. Veröffentlicht wird dort – erst nach deinem „Ja“.") { NoKi = true },
            ]),
        ],
        GroupLevels = new() { ["Farben"] = 1 },
        Exports =
        [
            new("html", "Eine HTML-Datei (.html)", ".html", (d, f) => { VsNeedContent(d); AtomicFile.WriteAllText(f, Verkaufsseite.Html(d.Data)); return f; }),
            new("ordner", "Ordner für den Webspace (index.html, style.css)", ".html", (d, f) => { VsNeedContent(d); return Verkaufsseite.SchreibeOrdner(d.Data, VsFolderOf(f))[0]; })
                { Targets = (_, f) => [Path.Combine(VsFolderOf(f), "index.html"), Path.Combine(VsFolderOf(f), "style.css")] },
        ],
        SimpleExports = 2,
        KiActions = [VsKiSection],
        KiLocked = ["pflicht", "farben"],
        KiCheck = Verkaufsseite.KiCheck,
        KiHint = "Einen Abschnitt schreibst du mit „abschnitt.anlegen“: typ (kopf, vorteile, preis, stimmen, faq, aufruf oder text), titel, text (zwei bis drei Sätze), eintraege je nach Art – "
               + "vorteile: „Titel: Erklärung“ je Zeile; preis: „Name | Preis | Merkmal; Merkmal“ je Zeile; stimmen: „Zitat – Name“ je Zeile; faq: „Frage? | Antwort“ je Zeile – knopf (kurzer Text) und link (nur wenn im Auftrag genannt). "
               + "Keine erfundenen Kundenstimmen, Preise, Zahlen oder Auszeichnungen: Stehen sie nicht im Auftrag, schreib Platzhalter in eckigen Klammern wie „[Kundenstimme eintragen]“. Keine Heilversprechen, kein „garantiert“. "
               + "Impressum, Datenschutz und Farben ändert nur die Person. Je Auftrag genau diese eine Aktion und sonst nichts – kein „dokument.setzen“ davor oder danach, die Aktion setzt alles selbst.",
        FirstStep = new("Mit dem Kopf beginnen", "Der Kopf sagt in einem Satz, was du anbietest. Danach folgen Vorteile, Preise, Stimmen, Fragen und der Aufruf – oben „Abschnitt hinzufügen“.",
            d => VsAdd(d, "kopf"), d => Verkaufsseite.Bloecke(d.Data).Count == 0),
        Workspace = VsWorkspace,
        Properties = VsProperties,
        Status = d =>
        {
            var l = Verkaufsseite.Bloecke(d.Data); var p = Verkaufsseite.Pruefen(d.Data); var f = p.Count(b => b.Stufe == "Fehler");
            return $"{l.Count} Abschnitte · {VsModes[VsModeOf(d)]} · " + (f == 0 ? "bereit für „Webseite bauen“" : $"{f} Fehler vor dem Veröffentlichen") + $" · {Verkaufsseite.Html(d.Data).Length / 1024 + 1} KB";
        },
        Help = "Links stehen die Abschnitte der Seite – anklicken zum Bearbeiten, ziehen oder Rechtsklick zum Verschieben, Kopieren und Löschen. „Abschnitt hinzufügen“ legt den nächsten üblichen Abschnitt an. "
             + "Einträge schreibst du zeilenweise: Vorteile „Titel: Erklärung“, Preise „Name | Preis | Merkmal; Merkmal“, Stimmen „Zitat – Name“, Fragen „Frage? | Antwort“. Knöpfe brauchen ein Ziel: https://…, mailto:…, tel:… oder #kontakt. "
             + "Oben wechselst du zur Vorschau für Desktop und Handy; „Im Browser ansehen“ zeigt die echte Seite. Rechts stehen Farben (auch aus dem Logo) und die Pflichtangaben: Geschäftliche Seiten brauchen ein Impressum (§ 5 Digitale-Dienste-Gesetz) "
             + "und eine Datenschutzerklärung (DSGVO). Trendo prüft, ob sie da sind, nicht ob sie rechtlich vollständig sind – das ist keine Rechtsberatung. Die Seite kommt ohne Skripte, ohne Cookies und ohne fremde Schriften aus. "
             + "Ausgabe als eine HTML-Datei oder als Ordner mit index.html und style.css. Veröffentlichen: „An Webseite bauen übergeben“ – dort lädst du sie erst nach deinem „Ja“ hoch.",
    };

    void VsOpenInBrowser(ProgramDocument d)
    {
        VsNeedContent(d);
        var file = Path.Combine(Path.GetTempPath(), "trendo-verkaufsseite-vorschau-" + DevStudio.SafeName(d.Id) + ".html");
        AtomicFile.WriteAllText(file, Verkaufsseite.Html(d.Data));
        if (!_opt.Isolated) Launch(file);
    }

    // ---------------- Arbeitsfläche ----------------

    Control VsWorkspace(ProgramDocument d)
    {
        var mode = VsModeOf(d);
        var bar = GsModes(VsKey, "vs", VsModes, mode, m => VsSetMode(d, m));
        Control body = mode switch { 1 => VsPreview(d, 1040, "vs-preview-desktop"), 2 => VsPreview(d, 390, "vs-preview-phone"), _ => VsEditView(d) };
        var grid = new Grid { Name = "vs-work", [WorkSurface.KindProperty] = "Abschnitts-Baukasten mit Vorschau Desktop und Handy (wie Webflow)", RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(4, 0, 10, 4) };
        grid.Children.Add(bar); Grid.SetRow(body, 1); grid.Children.Add(body);
        return grid;
    }

    Control VsEditView(ProgramDocument d)
    {
        var l = Verkaufsseite.Bloecke(d.Data); var sel = VsSelected(d);
        var left = new StackPanel { Name = "vs-list", Spacing = 3 };
        left.Children.Add(H("Abschnitte", 13));
        if (l.Count == 0) left.Children.Add(P("Noch kein Abschnitt – oben „Abschnitt hinzufügen“.", Muted, 11.5));
        var rows = new StackPanel { Name = "vs-list-rows", Spacing = 2 };
        for (var i = 0; i < l.Count; i++)
        {
            var b = l[i]; var idx = i;
            var row = new Button
            {
                Name = "vs-item-" + i, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 5),
                Background = b.Id == sel ? Brush.Parse("#33D4A017") : Brushes.Transparent, BorderBrush = b.Id == sel ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
                Content = new StackPanel { Spacing = 1, Children = {
                    new TextBlock { Text = Verkaufsseite.ArtName(b.Typ), Foreground = Muted, FontSize = 10.5 },
                    new TextBlock { Text = b.Titel.Length > 0 ? b.Titel : "(ohne Überschrift)", Foreground = Text, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis } } },
            };
            AutomationProperties.SetName(row, $"{Verkaufsseite.ArtName(b.Typ)}: {b.Titel}");
            row.Click += (_, _) => { VsSelect(d, b.Id); Show(VsKey); };
            row.ContextMenu = BueroMenu(VsKey, "vs-item-menu-" + i, () => VsSelect(d, b.Id),
                ("vs-m-up", "Nach oben", () => VsMove(d, idx, idx - 1), idx > 0),
                ("vs-m-down", "Nach unten", () => VsMove(d, idx, idx + 1), idx < l.Count - 1),
                ("vs-m-dup", "Kopieren", () => VsDuplicate(d, b.Id), true),
                ("-", "", () => { }, true),
                ("vs-m-del", "Löschen", () => VsDelete(d, b.Id), true));
            BueroReorder(rows, row, rows.Children.Count, VsKey, (from, to) => VsMove(d, from, to));
            rows.Children.Add(row);
        }
        left.Children.Add(rows);
        var cur = l.FirstOrDefault(b => b.Id == sel);
        Control center = cur is null ? P("Leg links oben den ersten Abschnitt an.", Muted, 12) : VsBlockEditor(d, cur, l.FindIndex(b => b.Id == cur.Id), l.Count);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("230,*") };
        grid.Children.Add(new ScrollViewer { Content = left, Margin = new Thickness(0, 0, 12, 0) });
        var c = new ScrollViewer { Content = center }; Grid.SetColumn(c, 1); grid.Children.Add(c);
        return grid;
    }

    Control VsBlockEditor(ProgramDocument d, Verkaufsseite.Block b, int index, int count)
    {
        var sp = new StackPanel { Name = "vs-editor", Spacing = 6, MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
        var art = Verkaufsseite.Arten.First(a => a.Id == b.Typ);
        sp.Children.Add(H(art.Name, 14));
        var title = GsField(VsKey, "vs-titel", b.Titel, "Überschrift", v => VsSetField(d, b.Id, "titel", v)); title.FontSize = 17; title.FontWeight = FontWeight.SemiBold;
        sp.Children.Add(GsLabeled("Überschrift", title));
        if (b.Typ is not ("stimmen" or "faq"))
            sp.Children.Add(GsLabeled(b.Typ == "vorteile" || b.Typ == "preis" ? "Einleitung (optional)" : "Text", GsField(VsKey, "vs-text", b.Text, "Text – ein Absatz je Zeile", v => VsSetField(d, b.Id, "text", v), multi: true)));
        if (art.Eintraege.Length > 0)
            sp.Children.Add(GsLabeled("Einträge – " + art.Eintraege, GsField(VsKey, "vs-eintraege", b.Eintraege, art.Eintraege, v => VsSetField(d, b.Id, "eintraege", v), multi: true, minHeight: 120)));
        if (b.Typ is "kopf" or "preis" or "aufruf" or "text")
        {
            var row = new WrapPanel();
            row.Children.Add(new Border { Margin = new Thickness(0, 0, 12, 0), Child = GsLabeled("Knopf", GsField(VsKey, "vs-knopf", b.Knopf, "z. B. Jetzt anfragen", v => VsSetField(d, b.Id, "knopf", v), width: 220)) });
            row.Children.Add(GsLabeled("Ziel des Knopfs", GsField(VsKey, "vs-link", b.Link, "https://…, mailto:… oder #kontakt", v => VsSetField(d, b.Id, "link", v), width: 320)));
            sp.Children.Add(row);
        }
        if (b.Typ == "kopf")
        {
            var img = new WrapPanel();
            var pick = new Button { Name = "vs-bild", Content = b.Bild.Length > 0 ? "Bild ersetzen …" : "Bild einsetzen …", Padding = new Thickness(10, 4), Margin = new Thickness(0, 0, 8, 0) };
            pick.Click += (_, _) => _ = ProgramPickThen(VsKey, "vs-bild", "Bild wählen (PNG oder JPEG)", ["png", "jpg", "jpeg"], false, files => VsSetImage(d, b.Id, files[0]));
            img.Children.Add(pick);
            if (b.Bild.Length > 0)
            {
                var rm = new Button { Name = "vs-bild-weg", Content = "Bild entfernen", Padding = new Thickness(10, 4) };
                rm.Click += (_, _) => ProgramRun(VsKey, () => VsRemoveImage(d, b.Id));
                img.Children.Add(rm);
            }
            sp.Children.Add(img);
            if (b.Bild.Length > 0) sp.Children.Add(GsLabeled("Bildbeschreibung (für Screenreader, Pflicht)", GsField(VsKey, "vs-bildtext", b.BildText, "Was ist auf dem Bild zu sehen?", v => VsSetField(d, b.Id, "bildtext", v))));
        }
        var moves = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        Button Mv(string name, string label, bool on, Action act) { var x = new Button { Name = name, Content = label, Padding = new Thickness(10, 4), Margin = new Thickness(0, 0, 6, 0), IsEnabled = on }; x.Click += (_, _) => ProgramRun(VsKey, act); return x; }
        moves.Children.Add(Mv("vs-up", "Nach oben", index > 0, () => VsMove(d, index, index - 1)));
        moves.Children.Add(Mv("vs-down", "Nach unten", index < count - 1, () => VsMove(d, index, index + 1)));
        moves.Children.Add(Mv("vs-dup", "Kopieren", true, () => VsDuplicate(d, b.Id)));
        moves.Children.Add(Mv("vs-del", "Löschen", true, () => VsDelete(d, b.Id)));
        sp.Children.Add(moves);
        return sp;
    }

    /// <summary>Vorschau aus demselben Abschnittsmodell wie die HTML-Ausgabe – feste Breite (Desktop 1040, Handy 390 Pixel), Farben der Seite.</summary>
    Control VsPreview(ProgramDocument d, double width, string name)
    {
        var f = Verkaufsseite.FarbenVon(d.Data); var l = Verkaufsseite.Bloecke(d.Data);
        var phone = width < 600;
        var fg = GsBrush(f.Schrift); var haupt = GsBrush(f.Haupt);
        var font = Feld(d.Data, "schrift") == "klassisch" ? new FontFamily("Georgia") : FontFamily.Default;
        TextBlock T(string t, double size, IBrush c, bool bold = false) => new() { Text = t, FontSize = size, Foreground = c, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, FontFamily = font };
        Control Knopf(Verkaufsseite.Block b) => b.Knopf.Length > 0 ? new Border { Background = GsBrush(f.Akzent), CornerRadius = new CornerRadius(8), Padding = new Thickness(18, 10), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0), Child = T(b.Knopf, 15, GsBrush(SchriftAuf(f.Akzent)), true) } : new Panel();
        Panel Cards(IEnumerable<Control> items)
        {
            if (phone) { var s = new StackPanel { Spacing = 12 }; foreach (var i in items) s.Children.Add(i); return s; }
            var w = new WrapPanel(); foreach (var i in items) { i.Width = 300; i.Margin = new Thickness(0, 0, 16, 16); w.Children.Add(i); } return w;
        }
        Border Card(params Control[] c) { var s = new StackPanel { Spacing = 4 }; foreach (var x in c) s.Children.Add(x); return new Border { BorderBrush = GsBrush(VectorKit.Mix(f.Schrift, f.Hintergrund, 0.8)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(16), Child = s }; }
        var pad = phone ? 18 : 48;
        var page = new StackPanel { Name = name, Width = width, Background = GsBrush(f.Hintergrund) };
        AutomationProperties.SetName(page, phone ? "Vorschau Handy" : "Vorschau Desktop");
        if (l.All(b => b.Typ != "kopf")) page.Children.Add(new Border { Padding = new Thickness(pad, 32), Child = T(Feld(d.Data, "titel") is { Length: > 0 } t ? t : "Angebot", phone ? 26 : 36, fg, true) });
        foreach (var b in l)
        {
            var s = new StackPanel { Spacing = 6 };
            var kopf = b.Typ == "kopf"; var aufruf = b.Typ == "aufruf";
            var tc = kopf ? GsBrush(SchriftAuf(f.Haupt)) : fg;
            s.Children.Add(T(b.Titel.Length > 0 ? b.Titel : Verkaufsseite.ArtName(b.Typ), kopf ? (phone ? 28 : 40) : (phone ? 22 : 28), kopf ? tc : haupt, true));
            foreach (var z in Zeilen(b.Text)) s.Children.Add(T(z, kopf ? 18 : 16, tc));
            switch (b.Typ)
            {
                case "vorteile": s.Children.Add(Cards(Zeilen(b.Eintraege).Select(z => { var i = z.IndexOf(':'); return (Control)Card(T(i > 0 ? z[..i].Trim() : z, 17, fg, true), T(i > 0 ? z[(i + 1)..].Trim() : "", 15, fg)); }))); break;
                case "preis": s.Children.Add(Cards(Zeilen(b.Eintraege).Select(z => { var p = z.Split('|').Select(x => x.Trim()).ToArray(); var c = new List<Control> { T(p[0], 17, fg, true) }; if (p.Length > 1) c.Add(T(p[1], 26, haupt, true)); if (p.Length > 2) c.AddRange(p[2].Split(';').Where(x => x.Trim().Length > 0).Select(x => (Control)T("• " + x.Trim(), 14, fg))); return (Control)Card([.. c]); }))); break;
                case "stimmen": s.Children.Add(Cards(Zeilen(b.Eintraege).Select(z => { var i = z.LastIndexOfAny(['–', '—']); return (Control)Card(T("„" + (i > 0 ? z[..i].Trim() : z).Trim('"', '„', '“') + "“", 15, fg), T(i > 0 ? z[(i + 1)..].Trim() : "", 13, fg, true)); }))); break;
                case "faq": foreach (var z in Zeilen(b.Eintraege)) { var p = z.Split('|', 2); s.Children.Add(new Expander { Header = T(p[0].Trim(), 15, fg, true), Content = T(p.Length > 1 ? p[1].Trim() : "", 15, fg), HorizontalAlignment = HorizontalAlignment.Stretch }); } break;
            }
            if (kopf && b.Bild.StartsWith("data:image/", StringComparison.Ordinal) && VsImage(b.Bild) is { } bmp) s.Children.Add(new Image { Source = bmp, MaxHeight = phone ? 220 : 360, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) });
            s.Children.Add(Knopf(b));
            page.Children.Add(new Border { Name = name + "-" + b.Id, Padding = new Thickness(pad, kopf ? 56 : 36), Background = kopf ? haupt : aufruf ? GsBrush(VectorKit.Mix(f.Haupt, f.Hintergrund, 0.92)) : Brushes.Transparent, Child = s });
        }
        var fuss = new StackPanel { Spacing = 4 };
        fuss.Children.Add(T("Impressum", 16, haupt, true));
        fuss.Children.Add(T((Verkaufsseite.Pflicht(d.Data, "anbieter") is { Length: > 0 } an ? an : "[Anbieter fehlt]") + "\n" + Verkaufsseite.Pflicht(d.Data, "anschrift"), 13, fg));
        fuss.Children.Add(T("Datenschutz", 16, haupt, true));
        fuss.Children.Add(T(Verkaufsseite.Pflicht(d.Data, "datenschutz") is { Length: > 0 } ds ? ds : "[Datenschutzerklärung fehlt]", 12, fg));
        page.Children.Add(new Border { Padding = new Thickness(pad, 24), BorderBrush = GsBrush(VectorKit.Mix(f.Schrift, f.Hintergrund, 0.8)), BorderThickness = new Thickness(0, 1, 0, 0), Child = fuss });
        var frame = new Border { BorderBrush = Brush.Parse("#33FFFFFF"), BorderThickness = new Thickness(phone ? 8 : 1), CornerRadius = new CornerRadius(phone ? 24 : 6), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Center, Child = page };
        return new ScrollViewer { Content = frame, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    static Avalonia.Media.Imaging.Bitmap? VsImage(string dataUri)
    {
        try
        {
            var i = dataUri.IndexOf(','); if (i < 0) return null;
            using var ms = new MemoryStream(Convert.FromBase64String(dataUri[(i + 1)..]));
            return new Avalonia.Media.Imaging.Bitmap(ms);
        }
        catch (Exception e) when (e is FormatException or ArgumentException or InvalidOperationException) { return null; }
    }

    // ---------------- Eigenschaften ----------------

    Control VsProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "vs-props", Spacing = 6 };
        sp.Children.Add(H("Seite", 13));
        sp.Children.Add(GsLabeled("Seitentitel (Browser-Reiter, Suchmaschinen)", GsField(VsKey, "vs-seitentitel", Feld(d.Data, "titel"), "z. B. Fahrradwerkstatt – Reparatur in 24 Stunden", v => VsSetPage(d, "titel", v))));
        sp.Children.Add(GsLabeled("Kurzbeschreibung", GsField(VsKey, "vs-beschreibung", Feld(d.Data, "beschreibung"), "Ein Satz für Suchergebnisse", v => VsSetPage(d, "beschreibung", v))));
        var font = new ComboBox { Name = "vs-schrift", ItemsSource = new[] { "Schrift modern (ohne Serifen)", "Schrift klassisch (mit Serifen)" }, SelectedIndex = Feld(d.Data, "schrift") == "klassisch" ? 1 : 0 };
        AutomationProperties.SetName(font, "Schrift");
        font.SelectionChanged += (_, _) => ProgramRun(VsKey, () => VsSetPage(d, "schrift", font.SelectedIndex == 1 ? "klassisch" : "modern"));
        sp.Children.Add(font);

        sp.Children.Add(H("Farben", 13));
        var f = Verkaufsseite.FarbenVon(d.Data);
        foreach (var (rolle, label, wert) in new[] { ("haupt", "Hauptfarbe", f.Haupt), ("akzent", "Akzent (Knöpfe)", f.Akzent), ("hintergrund", "Hintergrund", f.Hintergrund), ("schrift", "Schrift", f.Schrift) })
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("22,*") };
            row.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(4), Background = GsBrush(wert), BorderBrush = Brush.Parse("#44FFFFFF"), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8) });
            var r = rolle; var fld = GsLabeled(label, GsField(VsKey, "vs-farbe-" + rolle, wert, "#RRGGBB", v => VsSetColor(d, r, v), width: 110)); Grid.SetColumn(fld, 1); row.Children.Add(fld);
            sp.Children.Add(row);
        }
        var logo = new Button { Name = "vs-farben-logo", Content = "Farben aus dem Logo …", Padding = new Thickness(10, 4) };
        logo.Click += (_, _) => ProgramRun(VsKey, () => VsPickLogoColors(d));
        sp.Children.Add(logo);
        sp.Children.Add(P($"Kontrast Schrift/Hintergrund {Kontrast(f.Schrift, f.Hintergrund):0.0}:1 · Knopf {Kontrast(SchriftAuf(f.Akzent), f.Akzent):0.0}:1 (mindestens 4,5:1).", Muted, 10.5));

        sp.Children.Add(H("Pflichtangaben", 13));
        sp.Children.Add(new TextBlock { Name = "vs-pflicht-hinweis", Foreground = K4Warn, FontSize = 11, TextWrapping = TextWrapping.Wrap,
            Text = "Geschäftliche Seiten brauchen ein Impressum (§ 5 Digitale-Dienste-Gesetz: Name, Anschrift, schnelle Kontaktmöglichkeit, je nach Fall Register und USt-IdNr.) und eine Datenschutzerklärung. Trendo prüft nur, ob sie da sind – keine Rechtsberatung." });
        sp.Children.Add(GsLabeled("Anbieter (Name, Rechtsform, vertreten durch)", GsField(VsKey, "vs-anbieter", Verkaufsseite.Pflicht(d.Data, "anbieter"), "z. B. Erika Muster, Einzelunternehmen", v => VsSetPage(d, "anbieter", v))));
        sp.Children.Add(GsLabeled("Anschrift", GsField(VsKey, "vs-anschrift", Verkaufsseite.Pflicht(d.Data, "anschrift"), "Straße und Hausnummer\nPLZ Ort", v => VsSetPage(d, "anschrift", v), multi: true, minHeight: 50)));
        sp.Children.Add(GsLabeled("E-Mail", GsField(VsKey, "vs-email", Verkaufsseite.Pflicht(d.Data, "email"), "name@example.org", v => VsSetPage(d, "email", v))));
        sp.Children.Add(GsLabeled("Telefon (optional)", GsField(VsKey, "vs-telefon", Verkaufsseite.Pflicht(d.Data, "telefon"), "", v => VsSetPage(d, "telefon", v))));
        sp.Children.Add(GsLabeled("Datenschutzerklärung", GsField(VsKey, "vs-datenschutz", Verkaufsseite.Pflicht(d.Data, "datenschutz"), "Wer verantwortlich ist, welche Daten anfallen, welche Rechte Besucher haben", v => VsSetPage(d, "datenschutz", v), multi: true, minHeight: 100)));

        sp.Children.Add(H("Prüfung", 13));
        sp.Children.Add(GsFindings("vs", Verkaufsseite.Pruefen(d.Data), "Alles in Ordnung – bereit für „Webseite bauen“."));
        var axe = new Button { Name = "vs-axe-run", Content = "Barrierefreiheit genau prüfen (axe-core)", Padding = new Thickness(10, 4) };
        axe.Click += (_, _) => ProgramRun(VsKey, () => VsAxe(d));
        sp.Children.Add(axe);
        if (_vsAxe.Length > 0) sp.Children.Add(new TextBlock { Name = "vs-axe-msg", Text = _vsAxe, Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap });
        var web = new Button { Name = "vs-web", Content = "An „Webseite bauen“ übergeben", Padding = new Thickness(10, 4), IsEnabled = Verkaufsseite.Bereit(d.Data) && Verkaufsseite.Bloecke(d.Data).Count > 0 };
        ToolTip.SetTip(web, "Veröffentlichen geht dort – erst nach deinem „Ja“.");
        web.Click += (_, _) => ProgramRun(VsKey, () => VsToWeb(d));
        sp.Children.Add(web);
        return sp;
    }
}
