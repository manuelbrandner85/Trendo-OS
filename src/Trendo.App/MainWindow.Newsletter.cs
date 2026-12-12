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

/// <summary>T-0820b (Etappe 0.9.138 „Business &amp; Geld“, Freigabe 06.12.2026): Studio „Newsletter gestalten“ (STUDIO-NEWSLETTER-01) als Programm der Hülle.
/// Block-Editor wie in E-Mail-Baukästen (Vorbild Beefree, technisch MJML; Clean-Room): Kopf, Text, Bild, Knopf, zwei Spalten, Trennlinie, Abstand.
/// Ausgabe als E-Mail-HTML mit Tabellen und Inline-Stilen in 600 Pixel Breite (<see cref="Newsletter"/>), Textfassung, .eml-Entwurf.
/// Vorschau hell, dunkel (Annäherung) und Handy. Pflicht: Absender, Impressum, Abmeldelink. Versand nur über „E-Mails &amp; Termine“ nach „Ja“ und an genau eine Adresse.</summary>
public partial class MainWindow
{
    public const string NlKey = "newsletter-programm";
    public const string NlStudio = "STUDIO-NEWSLETTER-01";
    public static readonly string[] NlModes = ["Bearbeiten", "Vorschau hell", "Vorschau dunkel", "Vorschau Handy", "Textfassung"];

    readonly Dictionary<string, int> _nlMode = [];
    readonly Dictionary<string, string> _nlSel = [];

    private void InitNewsletter() => RegisterProgram(FachTabs, NlSpec(), "newsletter", "rundbrief", "rundmail", "e-mail-vorlage", "mailing", "kundenbrief", "infobrief", "html-mail", "e-mail gestalten", "abmeldelink");

    // ---------------- Zustand ----------------

    public int NlModeOf(ProgramDocument d) => _nlMode.GetValueOrDefault(d.Id);
    public void NlSetMode(ProgramDocument d, int mode) => _nlMode[d.Id] = Math.Clamp(mode, 0, NlModes.Length - 1);
    public string? NlSelected(ProgramDocument d)
    {
        var l = Newsletter.Bloecke(d.Data);
        return _nlSel.TryGetValue(d.Id, out var id) && l.Any(b => b.Id == id) ? id : l.FirstOrDefault()?.Id;
    }
    public void NlSelect(ProgramDocument d, string id) { _nlSel[d.Id] = id; _nlMode[d.Id] = 0; }

    public Newsletter.Block NlAdd(ProgramDocument d, string typ)
    {
        var l = Newsletter.Bloecke(d.Data);
        var b = Newsletter.NeuerBlock(typ);
        var at = typ == "kopf" ? 0 : NlSelected(d) is { } sel ? l.FindIndex(x => x.Id == sel) + 1 : l.Count;
        l.Insert(Math.Clamp(at, 0, l.Count), b);
        d.Edit(Newsletter.ArtName(typ) + " hinzugefügt", x => Newsletter.Speichern(x, l));
        NlSelect(d, b.Id);
        return b;
    }

    public void NlSetField(ProgramDocument d, string id, string field, string value)
    {
        var l = Newsletter.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id);
        if (i < 0) throw new InvalidOperationException("Diesen Block gibt es nicht mehr.");
        var v = (value ?? "").Replace("\r", "");
        if (v.Length > Newsletter.MaxText) v = v[..Newsletter.MaxText];
        var b = l[i];
        l[i] = field switch
        {
            "titel" => b with { Titel = v.Trim() }, "text" => b with { Text = v }, "text2" => b with { Text2 = v },
            "knopf" => b with { Knopf = v.Trim() }, "link" => b with { Link = v.Trim() }, "alt" => b with { Alt = v.Trim() },
            _ => throw new ArgumentException("Unbekanntes Feld."),
        };
        if (l[i] == b) return;
        d.Edit(field switch { "titel" => "Überschrift", "knopf" => "Knopf", "link" => "Link", "alt" => "Bildbeschreibung", _ => "Text" }, x => Newsletter.Speichern(x, l));
        if (field == "link" && v.Trim().Length > 0 && SafeLink(v) is null) _progMsg[NlKey] = "Dieser Link geht nicht: erlaubt sind https://… und mailto:….";
    }

    public void NlMove(ProgramDocument d, int from, int to)
    {
        var l = Newsletter.Bloecke(d.Data);
        if (from < 0 || from >= l.Count || to < 0 || to >= l.Count || from == to) return;
        var b = l[from]; l.RemoveAt(from); l.Insert(to, b);
        d.Edit("Block verschoben", x => Newsletter.Speichern(x, l)); _nlSel[d.Id] = b.Id;
    }

    public void NlDelete(ProgramDocument d, string id)
    {
        var l = Newsletter.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id); if (i < 0) return;
        var name = Newsletter.ArtName(l[i].Typ); l.RemoveAt(i);
        d.Edit(name + " gelöscht", x => Newsletter.Speichern(x, l));
        if (l.Count > 0) _nlSel[d.Id] = l[Math.Min(i, l.Count - 1)].Id; else _nlSel.Remove(d.Id);
        _progMsg[NlKey] = $"„{name}“ gelöscht – Strg+Z holt ihn zurück.";
    }

    public void NlDuplicate(ProgramDocument d, string id)
    {
        var l = Newsletter.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id); if (i < 0) return;
        var c = l[i] with { Id = NeueId("n") }; l.Insert(i + 1, c);
        d.Edit("Block kopiert", x => Newsletter.Speichern(x, l)); _nlSel[d.Id] = c.Id;
    }

    /// <summary>Bild in einen Bild-Block: PNG oder JPEG, höchstens 1 MB (E-Mails bleiben klein), breiter als 600 Pixel ist kein Fehler – das HTML skaliert.</summary>
    public void NlSetImage(ProgramDocument d, string id, string file)
    {
        if (!KreativSafe.LocalFile(file, 1_000_000)) throw new InvalidOperationException("Wähle ein Bild (PNG oder JPEG, höchstens 1 MB – E-Mails sollen klein bleiben) auf diesem Rechner.");
        if (Path.GetExtension(file).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg")) throw new InvalidDataException("Bilder gehen als PNG oder JPEG.");
        var bytes = File.ReadAllBytes(file);
        using (var bmp = SkiaSharp.SKBitmap.Decode(bytes)) if (bmp is null) throw new InvalidDataException("Das Bild ließ sich nicht lesen.");
        var l = Newsletter.Bloecke(d.Data); var i = l.FindIndex(b => b.Id == id);
        if (i < 0 || l[i].Typ != "bild") throw new InvalidOperationException("Bilder gehören in einen Bild-Block.");
        l[i] = l[i] with { Bild = VectorKit.ToDataUri(bytes, file) };
        d.Edit("Bild eingesetzt", x => Newsletter.Speichern(x, l));
        _progMsg[NlKey] = l[i].Alt.Length == 0 ? "Bild eingesetzt – bitte kurz beschreiben (Alternativtext): Viele Postfächer zeigen Bilder erst nach einem Klick." : "Bild eingesetzt.";
    }

    public void NlSetPage(ProgramDocument d, string field, string value)
    {
        if (field is not ("betreff" or "vorschau" or "absenderName" or "absenderEmail" or "abmeldung" or "impressum")) throw new ArgumentException("Unbekanntes Feld.");
        var v = (value ?? "").Replace("\r", "").Trim();
        if (field != "impressum") v = Newsletter.Einzeilig(v); // T-0820k (W1): Betreff, Absender und Abmeldelink landen in Kopfzeilen der .eml – nur eine Zeile
        if (v.Length > 2000) v = v[..2000];
        if (Feld(d.Data, field) == v) return;
        d.Edit(field switch { "betreff" => "Betreff", "vorschau" => "Vorschauzeile", "abmeldung" => "Abmeldelink", "impressum" => "Impressum", _ => "Absender" }, x => x[field] = v);
    }

    public void NlSetColor(ProgramDocument d, string rolle, string farbe)
    {
        if (!IstFarbe(farbe.Trim())) throw new ArgumentException("Farbe bitte als #RRGGBB eintragen, z. B. #1E3A5F.");
        d.Edit("Farbe", x => Newsletter.SetzeFarbe(x, rolle, farbe.Trim()));
    }

    public void NlSetText(ProgramDocument d, bool eigen, string? text = null)
    {
        d.Edit(eigen ? "Textfassung bearbeitet" : "Textfassung aus den Blöcken", x =>
        {
            x["textEigen"] = eigen;
            if (eigen) x["textfassung"] = (text ?? (Feld(x, "textfassung").Trim().Length > 0 ? Feld(x, "textfassung") : Newsletter.ErzeugeText(x))).Replace("\r", "");
        });
    }

    /// <summary>Akzentfarbe (Knöpfe, Kopf) aus dem Logo – die Fläche bleibt hell, damit Text lesbar bleibt.</summary>
    public void NlColorsFrom(ProgramDocument d, string haupt, string quelle)
    {
        d.Edit("Farbe aus dem Logo", x => Newsletter.SetzeFarbe(x, "akzent", haupt));
        var f = Newsletter.FarbenVon(d.Data);
        _progMsg[NlKey] = $"Akzentfarbe aus „{quelle}“: {f.Akzent}." + (Kontrast(SchriftAuf(f.Akzent), f.Akzent) < 4.5 ? " ⚠ Auf dieser Farbe ist Schrift schwer lesbar – rechts eine dunklere wählen." : "") + " Strg+Z nimmt sie zurück.";
    }

    void NlPickLogoColors(ProgramDocument d)
    {
        if (GestaltenFarbenAusOffenemLogo() is { } open) { NlColorsFrom(d, open.Haupt, open.Name); return; }
        _ = ProgramPickThen(NlKey, "nl-logo", "Logo wählen (SVG, PNG oder JPEG)", ["svg", "png", "jpg", "jpeg"], false, files => NlColorsFrom(d, GestaltenFarbenAusDatei(files[0]).Haupt, Path.GetFileName(files[0])));
    }

    // ---------------- Ausgabe und Übergabe ----------------

    static void NlNeedContent(ProgramDocument d) { if (Newsletter.Bloecke(d.Data).Count == 0) throw new InvalidOperationException("Der Newsletter hat noch keinen Block – zuerst einen Block hinzufügen."); }
    static int NlSize(JsonObject data) => System.Text.Encoding.UTF8.GetByteCount(Newsletter.Html(data, b => "cid:" + Newsletter.ContentId(b)));

    /// <summary>Als Entwurf an „E-Mails &amp; Termine“: nur ohne Fehler (Absender, Impressum, Abmeldelink). Gesendet wird dort erst nach „Ja, jetzt senden“ – und nur an eine Adresse.</summary>
    public void NlToMail(ProgramDocument d)
    {
        NlNeedContent(d);
        var fehler = Newsletter.Pruefen(d.Data).Where(b => b.Stufe == "Fehler").ToList();
        if (fehler.Count > 0) throw new InvalidOperationException($"Noch nicht bereit – {fehler.Count} Fehler: {fehler[0].Text}");
        var bilder = Newsletter.Bloecke(d.Data).Count(b => b.Typ == "bild" && b.Bild.Length > 0);
        var html = Newsletter.Html(d.Data, _ => null); // eingebettete Bilder kann das Mailprogramm von Trendo noch nicht mitsenden
        MailComposeNewsletter(new MailDraft("", Feld(d.Data, "betreff").Trim(), Newsletter.Textfassung(d.Data)) { Html = html });
        _core.Audit.Append(Principal.LocalOwner.Name, "newsletter.entwurf", Feld(d.Data, "betreff"));
        _pimMsg = "Newsletter als Entwurf übernommen. Trag eine Adresse ein (zum Prüfen deine eigene) – gesendet wird erst nach „Ja, jetzt senden“, und nur an genau eine Adresse."
            + (bilder > 0 ? $" Ohne die {bilder} Bild(er): Mit Bildern nimm den Export „E-Mail-Entwurf (.eml)“ und öffne ihn in deinem Mailprogramm." : "");
        _progMsg[NlKey] = "Als Entwurf in „E-Mails & Termine“ – dort senden, erst nach deinem „Ja“.";
        UiThread.Post(() => Show("posteingang")); // nach dem Neuzeichnen des Programms (ProgramRun) zum Schreibfenster wechseln
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Newsletter-Text“: Betreff, Vorschauzeile, Überschrift, Text und optional ein Knopf. Absender, Impressum, Abmeldelink und Farben bleiben gesperrt.</summary>
    ProgramKiAction NlKiText => new(new AssistAction("newsletter.text", "Newsletter-Text schreiben (betreff, vorschau = Vorschauzeile, titel = Überschrift, text = Absätze durch Leerzeile getrennt)",
        ["newsletter", "rundbrief", "rundmail", "text", "betreff", "ausgabe", "neuigkeiten", "schreib", "mach", "entwurf", "kunden"],
        [new AssistParam("betreff", "Betreff (kurz)", Words: ["betreff"]), new AssistParam("vorschau", "Vorschauzeile", Required: false),
         new AssistParam("titel", "Überschrift", Words: ["titel", "überschrift"]), new AssistParam("text", "Text", Max: 4000, Multiline: true),
         new AssistParam("knopf", "Text auf dem Knopf", Required: false), new AssistParam("link", "Ziel des Knopfs (https://…)", Required: false)]),
        (d, a) =>
        {
            string A(string k, int max) { var v = (a.GetValueOrDefault(k) ?? "").Replace("\\n", "\n").Replace("\r", "").Trim(); return v.Length > max ? v[..max] : v; }
            var betreff = Newsletter.Einzeilig(A("betreff", 120)); var vorschau = Newsletter.Einzeilig(A("vorschau", 160)); var titel = A("titel", 200); var text = A("text", 4000); var knopf = A("knopf", 60); var link = A("link", 500); // T-0820k (W1): Betreff und Vorschau bleiben je eine Zeile
            if (text.Length == 0) throw new InvalidOperationException("Die KI hat keinen Text geliefert. Nichts übernommen.");
            var l = Newsletter.Bloecke(d.Data);
            var tb = Newsletter.NeuerBlock("text") with { Titel = titel, Text = text };
            var neu = new List<Newsletter.Block> { tb };
            if (knopf.Length > 0 && SafeLink(link) is { } ok && ok.StartsWith("https://", StringComparison.Ordinal)) neu.Add(Newsletter.NeuerBlock("knopf") with { Knopf = knopf, Link = ok });
            var at = NlSelected(d) is { } sel ? l.FindIndex(x => x.Id == sel) + 1 : l.Count;
            l.InsertRange(Math.Clamp(at, 0, l.Count), neu);
            d.Edit("KI: Newsletter-Text", x =>
            {
                Newsletter.Speichern(x, l);
                if (betreff.Length > 0) x["betreff"] = betreff;
                if (vorschau.Length > 0) x["vorschau"] = vorschau;
            });
            _nlSel[d.Id] = tb.Id; _nlMode[d.Id] = 0;
            _progMsg[NlKey] = "KI: Text" + (titel.Length > 0 ? $" „{titel}“" : "") + (neu.Count > 1 ? " mit Knopf" : "") + (betreff.Length > 0 ? $", Betreff „{betreff}“." : ".")
                + (knopf.Length > 0 && neu.Count == 1 ? " Den Knopf hat Trendo weggelassen: Es fehlte eine https-Adresse." : "") + " Absender, Impressum und Abmeldelink bleiben, wie du sie eingetragen hast.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Text in den Newsletter – ein Rückgängig-Schritt nimmt ihn wieder heraus. Absender, Impressum, Abmeldelink und Farben ändert die KI nicht." };

    // ---------------- Programm ----------------

    ProgramSpec NlSpec() => new(NlKey, NlStudio, "Newsletter gestalten")
    {
        Sentence = "Newsletter aus Blöcken gestalten – Kopf, Text, Bild, Knopf, Spalten – als E-Mail-HTML in 600 Pixel mit Textfassung, Vorschau hell, dunkel und am Handy; Pflicht-Abmeldelink und Absender geprüft.",
        Folder = "Newsletter",
        FillHeight = true,
        Templates =
        [
            new("leer", "Leerer Newsletter", "Absender, Abmeldelink und Impressum eintragen, dann Blöcke", Newsletter.Neu),
            new("beispiel", "Beispiel: Hofladen", "Kopf, Text, Spalten, Knopf und Pflichtangaben ausgefüllt", Newsletter.Beispiel),
        ],
        Ribbon =
        [
            ("Block", [
                new ProgramCmd("nl-add-text", "Text hinzufügen", d => NlAdd(d, "text"), Primary: true, Tip: "Überschrift und Absätze") { NoKi = true },
                .. Newsletter.Arten.Where(a => a.Id != "text").Select(a => new ProgramCmd("nl-add-" + a.Id, a.Name, d => NlAdd(d, a.Id), Tip: a.Name + " einfügen", Level: a.Id is "kopf" or "bild" or "knopf" ? 0 : 1) { NoKi = true }),
            ]),
            ("Ansicht", [
                .. NlModes.Select((m, i) => new ProgramCmd("nl-mode-cmd-" + i, m, d => NlSetMode(d, i), Level: i == 0 ? 0 : 1) { NoKi = true }),
            ]),
            ("Farben", [
                new ProgramCmd("nl-logo-colors", "Farbe aus dem Logo", d => NlPickLogoColors(d), Tip: "Akzentfarbe aus „Logos & Marken“ (offen) oder aus einer Logo-Datei") { NoKi = true },
            ]),
            ("Senden", [
                new ProgramCmd("nl-to-mail", "Als Entwurf an E-Mails & Termine", d => NlToMail(d), Tip: "Nur ohne Fehler. Gesendet wird dort erst nach deinem „Ja“ – und nur an eine Adresse.") { NoKi = true },
            ]),
        ],
        GroupLevels = new() { ["Ansicht"] = 0, ["Farben"] = 1 },
        Exports =
        [
            new("html", "E-Mail-HTML (.html, Bilder im Ordner daneben)", ".html", (d, f) => { NlNeedContent(d); return Newsletter.SchreibeHtml(d.Data, f)[0]; }) { Targets = (d, f) => Newsletter.Ziele(d.Data, f) },
            new("eml", "E-Mail-Entwurf (.eml, für Outlook und Thunderbird)", ".eml", (d, f) => { NlNeedContent(d); AtomicFile.WriteAllText(f, Newsletter.Eml(d.Data, DateTimeOffset.Now)); return f; }),
            new("txt", "Textfassung (.txt)", ".txt", (d, f) => { NlNeedContent(d); AtomicFile.WriteAllText(f, Newsletter.Textfassung(d.Data)); return f; }),
        ],
        SimpleExports = 3,
        KiActions = [NlKiText],
        KiLocked = ["absenderName", "absenderEmail", "abmeldung", "impressum", "farben"],
        KiCheck = Newsletter.KiCheck,
        KiHint = "Den Newsletter-Text schreibst du mit „newsletter.text“: betreff (höchstens 60 Zeichen), vorschau (ein Satz, der neben dem Betreff erscheint), titel (Überschrift), text (kurze Absätze, durch eine Leerzeile getrennt, persönliche Anrede), "
               + "knopf und link nur, wenn im Auftrag eine https-Adresse steht. Keine erfundenen Rabatte, Preise, Termine oder Zahlen; keine Dringlichkeit wie „nur heute“ ohne Angabe im Auftrag. "
               + "Absender, Impressum, Abmeldelink und Farben ändert nur die Person. Je Auftrag genau diese eine Aktion und sonst nichts – kein „dokument.setzen“ davor oder danach, die Aktion setzt alles selbst.",
        FirstStep = new("Mit dem Kopf beginnen", "Der Kopf trägt Titel und Ausgabe. Danach Text, Bild und Knopf – Absender, Abmeldelink und Impressum stehen rechts.",
            d => NlAdd(d, "kopf"), d => Newsletter.Bloecke(d.Data).Count == 0),
        Workspace = NlWorkspace,
        Properties = NlProperties,
        Status = d =>
        {
            var l = Newsletter.Bloecke(d.Data); var size = NlSize(d.Data); var p = Newsletter.Pruefen(d.Data, size); var f = p.Count(b => b.Stufe == "Fehler");
            return $"{l.Count} Blöcke · {NlModes[NlModeOf(d)]} · HTML {Math.Max(1, size / 1024)} KB" + (size > Newsletter.GmailGrenze ? " (über der Gmail-Grenze)" : "") + " · " + (f == 0 ? "bereit zum Senden" : $"{f} Fehler vor dem Senden");
        },
        Help = "Links stehen die Blöcke – anklicken zum Bearbeiten, ziehen oder Rechtsklick zum Verschieben, Kopieren und Löschen. Oben wechselst du zur Vorschau hell, dunkel und am Handy und zur Textfassung. "
             + "Das HTML ist für E-Mail gebaut: Tabellen statt Layout-CSS, Stile direkt an den Elementen, 600 Pixel breit, am Handy stehen Spalten untereinander. Den Dunkelmodus stellt jedes Postfach anders dar – die Vorschau ist eine Annäherung. "
             + "Pflicht sind Absender (Name und E-Mail), Impressum (§ 5 Digitale-Dienste-Gesetz) und ein Abmeldelink: Die Abmeldung muss so einfach sein wie die Anmeldung (Art. 7 Abs. 3 DSGVO), Werbung an Bestandskunden braucht den Hinweis auf Widerspruch (§ 7 Abs. 3 UWG). "
             + "Newsletter dürfen nur an Menschen gehen, die eingewilligt haben – Trendo verwaltet keine Empfängerlisten. Ausgabe als HTML (Bilder im Ordner daneben), als .eml-Entwurf mit eingebetteten Bildern und als Textfassung. "
             + "„Als Entwurf an E-Mails & Termine“ öffnet das Schreibfenster; gesendet wird dort erst nach „Ja, jetzt senden“ und nur an genau eine Adresse, etwa als Probe an dich selbst. Für viele Empfänger nimm einen Newsletter-Dienst.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control NlWorkspace(ProgramDocument d)
    {
        var mode = NlModeOf(d);
        var bar = GsModes(NlKey, "nl", NlModes, mode, m => NlSetMode(d, m));
        Control body = mode switch { 1 => NlPreview(d, false, false, "nl-preview-hell"), 2 => NlPreview(d, true, false, "nl-preview-dunkel"), 3 => NlPreview(d, false, true, "nl-preview-handy"), 4 => NlTextView(d), _ => NlEditView(d) };
        var grid = new Grid { Name = "nl-work", [WorkSurface.KindProperty] = "Block-Editor für E-Mails mit Vorschau hell, dunkel und Handy (wie Beefree)", RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(4, 0, 10, 4) };
        grid.Children.Add(bar); Grid.SetRow(body, 1); grid.Children.Add(body);
        return grid;
    }

    Control NlEditView(ProgramDocument d)
    {
        var l = Newsletter.Bloecke(d.Data); var sel = NlSelected(d);
        var left = new StackPanel { Name = "nl-list", Spacing = 3 };
        left.Children.Add(H("Blöcke", 13));
        if (l.Count == 0) left.Children.Add(P("Noch kein Block – oben „Text hinzufügen“ oder „Kopf mit Titel“.", Muted, 11.5));
        var rows = new StackPanel { Name = "nl-list-rows", Spacing = 2 };
        for (var i = 0; i < l.Count; i++)
        {
            var b = l[i]; var idx = i;
            var label = b.Typ switch { "bild" => b.Alt.Length > 0 ? b.Alt : b.Bild.Length > 0 ? "(Bild ohne Beschreibung)" : "(noch kein Bild)", "knopf" => b.Knopf, "spalten" => b.Text, "trenner" or "abstand" => "", _ => b.Titel.Length > 0 ? b.Titel : b.Text };
            var row = new Button
            {
                Name = "nl-item-" + i, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 5),
                Background = b.Id == sel ? Brush.Parse("#33D4A017") : Brushes.Transparent, BorderBrush = b.Id == sel ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
                Content = new StackPanel { Spacing = 1, Children = {
                    new TextBlock { Text = Newsletter.ArtName(b.Typ), Foreground = Muted, FontSize = 10.5 },
                    new TextBlock { Text = label.Replace('\n', ' '), Foreground = Text, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis } } },
            };
            AutomationProperties.SetName(row, $"{Newsletter.ArtName(b.Typ)}: {label}");
            row.Click += (_, _) => { NlSelect(d, b.Id); Show(NlKey); };
            row.ContextMenu = BueroMenu(NlKey, "nl-item-menu-" + i, () => NlSelect(d, b.Id),
                ("nl-m-up", "Nach oben", () => NlMove(d, idx, idx - 1), idx > 0),
                ("nl-m-down", "Nach unten", () => NlMove(d, idx, idx + 1), idx < l.Count - 1),
                ("nl-m-dup", "Kopieren", () => NlDuplicate(d, b.Id), true),
                ("-", "", () => { }, true),
                ("nl-m-del", "Löschen", () => NlDelete(d, b.Id), true));
            BueroReorder(rows, row, rows.Children.Count, NlKey, (from, to) => NlMove(d, from, to));
            rows.Children.Add(row);
        }
        left.Children.Add(rows);
        var cur = l.FirstOrDefault(b => b.Id == sel);
        Control center = cur is null ? P("Leg oben den ersten Block an.", Muted, 12) : NlBlockEditor(d, cur, l.FindIndex(b => b.Id == cur.Id), l.Count);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("230,*") };
        grid.Children.Add(new ScrollViewer { Content = left, Margin = new Thickness(0, 0, 12, 0) });
        var c = new ScrollViewer { Content = center }; Grid.SetColumn(c, 1); grid.Children.Add(c);
        return grid;
    }

    Control NlBlockEditor(ProgramDocument d, Newsletter.Block b, int index, int count)
    {
        var sp = new StackPanel { Name = "nl-editor", Spacing = 6, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(H(Newsletter.ArtName(b.Typ), 14));
        switch (b.Typ)
        {
            case "kopf":
                sp.Children.Add(GsLabeled("Titel", GsField(NlKey, "nl-titel", b.Titel, "z. B. Neuigkeiten aus dem Laden", v => NlSetField(d, b.Id, "titel", v))));
                sp.Children.Add(GsLabeled("Zeile darunter (z. B. Ausgabe)", GsField(NlKey, "nl-text", b.Text, "Ausgabe Dezember", v => NlSetField(d, b.Id, "text", v))));
                break;
            case "text":
                sp.Children.Add(GsLabeled("Überschrift (optional)", GsField(NlKey, "nl-titel", b.Titel, "Überschrift", v => NlSetField(d, b.Id, "titel", v))));
                sp.Children.Add(GsLabeled("Text – Absätze durch eine Leerzeile trennen", GsField(NlKey, "nl-text", b.Text, "Hallo …", v => NlSetField(d, b.Id, "text", v), multi: true, minHeight: 160)));
                sp.Children.Add(NlButtonFields(d, b));
                break;
            case "bild":
                var pick = new Button { Name = "nl-bild", Content = b.Bild.Length > 0 ? "Bild ersetzen …" : "Bild einsetzen …", Padding = new Thickness(10, 4), HorizontalAlignment = HorizontalAlignment.Left };
                pick.Click += (_, _) => _ = ProgramPickThen(NlKey, "nl-bild", "Bild wählen (PNG oder JPEG, höchstens 1 MB)", ["png", "jpg", "jpeg"], false, files => NlSetImage(d, b.Id, files[0]));
                sp.Children.Add(pick);
                if (b.Bild.StartsWith("data:image/", StringComparison.Ordinal) && VsImage(b.Bild) is { } bmp) sp.Children.Add(new Image { Source = bmp, MaxHeight = 220, HorizontalAlignment = HorizontalAlignment.Left });
                sp.Children.Add(GsLabeled("Alternativtext (Pflicht – steht da, solange Bilder blockiert sind)", GsField(NlKey, "nl-alt", b.Alt, "Was zeigt das Bild?", v => NlSetField(d, b.Id, "alt", v))));
                sp.Children.Add(GsLabeled("Link beim Klick aufs Bild (optional)", GsField(NlKey, "nl-link", b.Link, "https://…", v => NlSetField(d, b.Id, "link", v), width: 360)));
                break;
            case "knopf":
                sp.Children.Add(NlButtonFields(d, b));
                break;
            case "spalten":
                sp.Children.Add(GsLabeled("Linke Spalte", GsField(NlKey, "nl-text", b.Text, "Text links", v => NlSetField(d, b.Id, "text", v), multi: true)));
                sp.Children.Add(GsLabeled("Rechte Spalte", GsField(NlKey, "nl-text2", b.Text2, "Text rechts", v => NlSetField(d, b.Id, "text2", v), multi: true)));
                sp.Children.Add(P("Am Handy stehen die Spalten untereinander.", Muted, 11));
                break;
            default:
                sp.Children.Add(P(b.Typ == "trenner" ? "Eine feine Linie zwischen zwei Teilen." : "Etwas Luft zwischen zwei Blöcken.", Muted, 12));
                break;
        }
        var moves = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        Button Mv(string name, string label, bool on, Action act) { var x = new Button { Name = name, Content = label, Padding = new Thickness(10, 4), Margin = new Thickness(0, 0, 6, 0), IsEnabled = on }; x.Click += (_, _) => ProgramRun(NlKey, act); return x; }
        moves.Children.Add(Mv("nl-up", "Nach oben", index > 0, () => NlMove(d, index, index - 1)));
        moves.Children.Add(Mv("nl-down", "Nach unten", index < count - 1, () => NlMove(d, index, index + 1)));
        moves.Children.Add(Mv("nl-dup", "Kopieren", true, () => NlDuplicate(d, b.Id)));
        moves.Children.Add(Mv("nl-del", "Löschen", true, () => NlDelete(d, b.Id)));
        sp.Children.Add(moves);
        return sp;
    }

    Control NlButtonFields(ProgramDocument d, Newsletter.Block b)
    {
        var row = new WrapPanel();
        row.Children.Add(new Border { Margin = new Thickness(0, 0, 12, 0), Child = GsLabeled("Knopf", GsField(NlKey, "nl-knopf", b.Knopf, b.Typ == "knopf" ? "z. B. Zum Angebot" : "(optional)", v => NlSetField(d, b.Id, "knopf", v), width: 220)) });
        row.Children.Add(GsLabeled("Ziel des Knopfs", GsField(NlKey, "nl-link", b.Link, "https://…", v => NlSetField(d, b.Id, "link", v), width: 320)));
        return row;
    }

    Control NlTextView(ProgramDocument d)
    {
        var eigen = d.Data["textEigen"]?.GetValue<bool>() == true;
        var sp = new StackPanel { Name = "nl-textfassung", Spacing = 6, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(P("Die Textfassung lesen Postfächer ohne HTML und manche Vorlese-Programme. Sie geht immer mit – Absender, Impressum und Abmeldelink hängt Trendo selbst an.", Muted, 11.5));
        var own = new CheckBox { Name = "nl-text-eigen", Content = "Textfassung selbst bearbeiten (sonst aus den Blöcken)", IsChecked = eigen, FontSize = 12 };
        own.Click += (_, _) => ProgramRun(NlKey, () => NlSetText(d, own.IsChecked == true));
        sp.Children.Add(own);
        if (eigen) sp.Children.Add(GsField(NlKey, "nl-text-box", Feld(d.Data, "textfassung"), "Text", v => NlSetText(d, true, v), multi: true, minHeight: 260));
        sp.Children.Add(H("So geht sie raus", 12));
        sp.Children.Add(new SelectableTextBlock { Name = "nl-text-vorschau", Text = Newsletter.Textfassung(d.Data), Foreground = Text, FontFamily = new FontFamily("Consolas, Cascadia Mono, monospace"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        return new ScrollViewer { Content = sp };
    }

    /// <summary>Vorschau aus demselben Blockmodell wie das E-Mail-HTML: 600 Pixel (Handy 375, Spalten untereinander), Dunkelmodus als Annäherung.</summary>
    Control NlPreview(ProgramDocument d, bool dark, bool phone, string name)
    {
        var f = Newsletter.FarbenVon(d.Data); var l = Newsletter.Bloecke(d.Data);
        string C(string hex) => dark ? Dunkel(hex) : hex;
        var fg = GsBrush(C(f.Schrift)); var akzent = GsBrush(f.Akzent);
        TextBlock T(string t, double size, IBrush c, bool bold = false, HorizontalAlignment al = HorizontalAlignment.Left) => new() { Text = t, FontSize = size, Foreground = c, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = al, LineHeight = size * 1.5 };
        Control Knopf(Newsletter.Block b) => new Border { Background = akzent, CornerRadius = new CornerRadius(6), Padding = new Thickness(22, 12), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8), Child = T(b.Knopf, 15, GsBrush(SchriftAuf(f.Akzent)), true) };
        var width = phone ? 375.0 : Newsletter.Breite;
        var body = new StackPanel { Width = width, Background = GsBrush(C(f.Flaeche)) };
        if (Feld(d.Data, "vorschau") is { Length: > 0 } pre && !phone) body.Children.Add(new Border { Padding = new Thickness(24, 6), Child = T("Vorschauzeile im Postfach: " + pre, 11, GsBrush(C("#6B7280"))) });
        foreach (var b in l)
        {
            Control c = b.Typ switch
            {
                "kopf" => new Border { Background = akzent, Padding = new Thickness(24, 28), Child = new StackPanel { Spacing = 4, Children = { T(b.Titel, phone ? 22 : 26, GsBrush(SchriftAuf(f.Akzent)), true, HorizontalAlignment.Center), T(b.Text, 14, GsBrush(SchriftAuf(f.Akzent)), false, HorizontalAlignment.Center) } } },
                "text" => new Border { Padding = new Thickness(24, 14), Child = new StackPanel { Spacing = 8, Children = { T(b.Titel, 20, fg, true), T(b.Text.Replace("\r", ""), 15, fg) } } },
                "bild" => b.Bild.StartsWith("data:image/", StringComparison.Ordinal) && VsImage(b.Bild) is { } bmp ? new Image { Source = bmp, Width = width, Stretch = Stretch.Uniform } : new Border { Padding = new Thickness(24, 10), Child = T("[Bild: " + (b.Alt.Length > 0 ? b.Alt : "noch keins") + "]", 13, fg) },
                "knopf" => new Border { Padding = new Thickness(24, 6), Child = Knopf(b) },
                "spalten" => phone ? new StackPanel { Margin = new Thickness(24, 10), Spacing = 12, Children = { T(b.Text, 15, fg), T(b.Text2, 15, fg) } }
                                   : new Grid { Margin = new Thickness(24, 10), ColumnDefinitions = new ColumnDefinitions("*,24,*"), Children = { T(b.Text, 15, fg), Pos(T(b.Text2, 15, fg), 2) } },
                "trenner" => new Border { Height = 1, Margin = new Thickness(24, 14), Background = GsBrush(C(VectorKit.Mix(f.Schrift, f.Flaeche, 0.8))) },
                _ => new Border { Height = 24 },
            };
            if (b.Typ == "text" && b.Knopf.Length > 0) c = new StackPanel { Children = { c, Knopf(b) } };
            c.Name = name + "-" + b.Id;
            body.Children.Add(c);
        }
        var fuss = new StackPanel { Spacing = 3, Margin = new Thickness(24, 20) };
        var muted = GsBrush(C("#6B7280"));
        fuss.Children.Add(T($"Absender: {Feld(d.Data, "absenderName")} · {Feld(d.Data, "absenderEmail")}", 12, muted, false, HorizontalAlignment.Center));
        foreach (var z in Zeilen(Feld(d.Data, "impressum"))) fuss.Children.Add(T(z, 12, muted, false, HorizontalAlignment.Center));
        fuss.Children.Add(T(Newsletter.Abmeldelink(d.Data) is null ? "[Abmeldelink fehlt]" : "Newsletter abbestellen", 12, Newsletter.Abmeldelink(d.Data) is null ? K4Bad : GsBrush(C(f.Akzent)), true, HorizontalAlignment.Center));
        body.Children.Add(fuss);
        var outer = new Border { Name = name, Background = GsBrush(C(f.Hintergrund)), Padding = new Thickness(phone ? 0 : 24, 24), HorizontalAlignment = HorizontalAlignment.Center, Child = body };
        AutomationProperties.SetName(outer, NlModes[dark ? 2 : phone ? 3 : 1]);
        var frame = new Border { BorderBrush = Brush.Parse("#33FFFFFF"), BorderThickness = new Thickness(phone ? 8 : 1), CornerRadius = new CornerRadius(phone ? 24 : 6), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Center, Child = outer };
        var sp = new StackPanel { Spacing = 6 };
        if (dark) sp.Children.Add(P("Annäherung: Jedes Postfach stellt den Dunkelmodus anders um (manche gar nicht, manche kehren nur Teile um).", Muted, 11));
        sp.Children.Add(frame);
        return new ScrollViewer { Content = sp };
    }

    // ---------------- Eigenschaften ----------------

    Control NlProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "nl-props", Spacing = 6 };
        sp.Children.Add(H("Nachricht", 13));
        sp.Children.Add(GsLabeled("Betreff", GsField(NlKey, "nl-betreff", Feld(d.Data, "betreff"), "Kurz und konkret, höchstens 60 Zeichen", v => NlSetPage(d, "betreff", v))));
        sp.Children.Add(GsLabeled("Vorschauzeile", GsField(NlKey, "nl-vorschau", Feld(d.Data, "vorschau"), "Erscheint im Postfach neben dem Betreff", v => NlSetPage(d, "vorschau", v))));

        sp.Children.Add(H("Pflichtangaben", 13));
        sp.Children.Add(new TextBlock { Name = "nl-pflicht-hinweis", Foreground = K4Warn, FontSize = 11, TextWrapping = TextWrapping.Wrap,
            Text = "Absender, Impressum und Abmeldelink stehen in jedem Newsletter. Senden nur an Menschen, die eingewilligt haben – die Abmeldung muss so einfach sein wie die Anmeldung. Keine Rechtsberatung." });
        sp.Children.Add(GsLabeled("Absender – Name", GsField(NlKey, "nl-absender-name", Feld(d.Data, "absenderName"), "z. B. Hofladen Muster", v => NlSetPage(d, "absenderName", v))));
        sp.Children.Add(GsLabeled("Absender – E-Mail", GsField(NlKey, "nl-absender-email", Feld(d.Data, "absenderEmail"), "name@example.org", v => NlSetPage(d, "absenderEmail", v))));
        sp.Children.Add(GsLabeled("Abmeldelink", GsField(NlKey, "nl-abmeldung", Feld(d.Data, "abmeldung"), "https://… oder mailto:…?subject=Abmelden", v => NlSetPage(d, "abmeldung", v))));
        sp.Children.Add(GsLabeled("Impressum (Anbieter und Anschrift, je eine Zeile)", GsField(NlKey, "nl-impressum", Feld(d.Data, "impressum"), "Name\nStraße 1\n12345 Ort", v => NlSetPage(d, "impressum", v), multi: true, minHeight: 60)));

        sp.Children.Add(H("Farben", 13));
        var f = Newsletter.FarbenVon(d.Data);
        foreach (var (rolle, label, wert) in new[] { ("akzent", "Akzent (Kopf, Knöpfe)", f.Akzent), ("flaeche", "Fläche (600 px)", f.Flaeche), ("hintergrund", "Hintergrund außen", f.Hintergrund), ("schrift", "Schrift", f.Schrift) })
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("22,*") };
            row.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(4), Background = GsBrush(wert), BorderBrush = Brush.Parse("#44FFFFFF"), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8) });
            var r = rolle; var fld = GsLabeled(label, GsField(NlKey, "nl-farbe-" + rolle, wert, "#RRGGBB", v => NlSetColor(d, r, v), width: 110)); Grid.SetColumn(fld, 1); row.Children.Add(fld);
            sp.Children.Add(row);
        }
        var logo = new Button { Name = "nl-farben-logo", Content = "Farbe aus dem Logo …", Padding = new Thickness(10, 4) };
        logo.Click += (_, _) => ProgramRun(NlKey, () => NlPickLogoColors(d));
        sp.Children.Add(logo);

        sp.Children.Add(H("Prüfung", 13));
        var size = NlSize(d.Data);
        sp.Children.Add(GsFindings("nl", Newsletter.Pruefen(d.Data, size), "Alles in Ordnung – bereit zum Senden."));
        sp.Children.Add(P($"HTML {Math.Max(1, size / 1024)} KB (Gmail kürzt ab etwa 102 KB) · ohne Skripte und ohne fremde Schriften.", Muted, 10.5));
        var mail = new Button { Name = "nl-mail", Content = "Als Entwurf an E-Mails & Termine", Padding = new Thickness(10, 4), IsEnabled = Newsletter.Bereit(d.Data) && Newsletter.Bloecke(d.Data).Count > 0 };
        ToolTip.SetTip(mail, "Gesendet wird dort erst nach deinem „Ja“ – und nur an eine Adresse.");
        mail.Click += (_, _) => ProgramRun(NlKey, () => NlToMail(d));
        sp.Children.Add(mail);
        return sp;
    }
}
