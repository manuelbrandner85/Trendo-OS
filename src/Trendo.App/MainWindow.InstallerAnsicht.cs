using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Trendo.Core.Entwickeln.Setup;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a: Ansichten von „Installer bauen“.</summary>
public partial class MainWindow
{
    Control IbF(string n, string label, string wert, Action<string> set, double w = 130) => GeldBeschriftet(label, GeldFeld(InstallerKey, n, wert, label, set, w));

    Control IbWorkspace(ProgramDocument d)
    {
        var b = IbBuchVon(d); var root = new StackPanel { Name = "ib-work", [WorkSurface.KindProperty] = "Programmordner, Dateien, Installation, Prüfung und Setup in fünf Schritten (wie Inno Setup, Advanced Installer, Velopack)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(InstallerKey, "ib", Setupbuch.Ansichten, b.Ansicht, a => IbZeige(d, a)));
        if (EwFremd(d, InstallerKey, "ib", "unter „Programm“") is { } fremd) root.Children.Add(fremd); if (DdFortschritt(InstallerKey, "ib") is { } fort) root.Children.Add(fort);
        try { root.Children.Add(b.Ansicht switch { "dateien" => IbDateienSicht(d, b), "installation" => IbInstallationSicht(d, b), "pruefung" => IbPruefungSicht(d, b), "bauen" => IbBauenSicht(d, b), _ => IbProgrammSicht(d, b) }); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException) { root.Children.Add(HausZeile(e.Message, K4Bad, "ib-fehler")); }
        BueroFileDrop(root, InstallerKey, f => Path.GetExtension(f).ToLowerInvariant() is ".exe" or ".ico" or ".png", "dein fertiges Programm (EXE) oder ein Symbol", (doc, files) => ProgramRun(InstallerKey, () => { var f = files[0]; if (Path.GetExtension(f).Equals(".exe", StringComparison.OrdinalIgnoreCase)) IbOrdner(doc, Path.GetDirectoryName(f)!); else IbSymbol(doc, f); })); return root;
    }

    Control IbProgrammSicht(ProgramDocument d, IbBuch b)
    {
        void T(string l, Action<IbBuch> f) => IbTun(d, l, f); void MitKennung(string l, Action<IbBuch> f) => T(l, x => { var alt = Setupbuch.KennungAus(x); f(x); if (x.Kennung.Length == 0 || x.Kennung == alt) x.Kennung = Setupbuch.KennungAus(x); });
        var inv = IbInventarVon(d, b); var o = BgS(H("Programmordner")); if (b.Ordner.Length == 0) o.Children.Add(P("Noch keiner gewählt. Es muss der Ordner mit der fertigen EXE sein, nicht der Quelltext.", null, Schrift.Text)); else { o.Children.Add(P(EwOhnePfad(b.Ordner), null, Schrift.Text)); if (IbOffen(d, b)) o.Children.Add(P(IbLiest)); else if (inv is null) o.Children.Add(HausZeile(IbBefunde(d, b, out _)[0].Text, K4Bad, "ib-ordnerproblem")); else o.Children.Add(P($"{inv.Dabei.Count()} Dateien, {IbGroesse(inv.Groesse)}{(inv.Exe is { } e ? $", {e.Bauart}, {(e.Fenster ? "mit Fenster" : "Kommandozeile")}" : "")}")); }
        o.Children.Add(BgR(GeldKnopf("ib-b-ordner", "Programmordner wählen", () => _ = IbWaehleOrdner(d)), GeldKnopf("ib-b-beispiel", "Beispielprogramm nehmen", () => ProgramRun(InstallerKey, () => _ = IbBeispiel(d)))));
        var exen = inv?.Dateien.Where(x => x.Rel.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).Take(50).Select(x => (x.Rel, x.Rel)).ToList() ?? []; var a = BgR(IbF("ib-name", "Name", b.Name, t => MitKennung("Name", x => x.Name = t.Trim()), 200), IbF("ib-version", "Version", b.Version, t => T("Version", x => x.Version = t.Trim()), 90), IbF("ib-herausgeber", "Herausgeber", b.Herausgeber, t => MitKennung("Herausgeber", x => x.Herausgeber = t.Trim()), 200));
        if (exen.Any(x => x.Item1 == b.Haupt)) a.Children.Add(SkWahl(InstallerKey, "ib-haupt", "Was startet?", exen, b.Haupt, t => T("Hauptprogramm", x => x.Haupt = t), 220)); a.Children.Add(IbF("ib-beschreibung", "Beschreibung in einem Satz", b.Beschreibung, t => T("Beschreibung", x => x.Beschreibung = t.Trim()), 340));
        var k = BgS(H("Angaben"), a, IbF("ib-kennung", "Kennung, bleibt in jeder Version gleich", b.Kennung, t => T("Kennung", x => x.Kennung = t.Trim()), 280)); var s = BgS(H("Symbol"));
        if (b.Symbol.Length == 0) s.Children.Add(P("Noch keins. Am besten ein quadratisches PNG mit 256 Punkten.", null, Schrift.Text));
        else try { using var m = new MemoryStream(Convert.FromBase64String(b.Symbol)); s.Children.Add(new Image { Source = new Avalonia.Media.Imaging.Bitmap(m), Width = 64, Height = 64, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Name = "ib-bild" }); } catch (Exception e) when (e is ArgumentException or InvalidOperationException or NotSupportedException) { s.Children.Add(P("Das Symbol ist gespeichert, lässt sich hier aber nicht zeigen.")); }
        s.Children.Add(BgR(GeldKnopf("ib-b-symbol", "Symbol wählen", () => _ = IbWaehleSymbol(d)))); return BgS(GeldKarte(o), SkSpalten("3*,12,*", GeldKarte(k), GeldKarte(s)));
    }

    Control IbDateienSicht(ProgramDocument d, IbBuch b)
    {
        if (IbInventarVon(d, b) is not { } inv) return GeldKarte(P(IbOffen(d, b) ? IbLiest : b.Ordner.Length > 0 && _ibInv.TryGetValue(d.Id, out var c) && c.Problem.Length > 0 ? EwOhnePfad(c.Problem, b.Ordner) : "Wähl zuerst unter „Programm“ den Programmordner.", null, Schrift.Text)); var bef = IbBefunde(d, b, out _).Where(x => x.Datei.Length > 0).GroupBy(x => x.Datei).ToDictionary(x => x.Key, x => x.First()); var l = inv.Dateien.OrderByDescending(x => bef.ContainsKey(x.Rel)).ThenByDescending(x => x.Dabei).ThenByDescending(x => x.Groesse).Take(1000).ToList(); var an = l.FirstOrDefault(x => x.Rel == b.AktivDatei);
        var r = BgS(H(an?.Rel ?? "Datei")); if (an is null) r.Children.Add(P("Wähl links eine Datei.", null, Schrift.Text)); else { r.Children.Add(P($"{IbGroesse(an.Groesse)}, {(an.Dabei ? "kommt ins Setup" : "bleibt draußen")}", null, Schrift.Text)); if (bef.TryGetValue(an.Rel, out var f)) r.Children.Add(HausZeile(f.Text, f.Fehler ? K4Bad : K4Warn, "ib-hinweis")); r.Children.Add(BgR(GeldKnopf("ib-b-weglassen", an.Dabei ? "Weglassen" : "Aufnehmen", () => ProgramRun(InstallerKey, () => IbWechsel(d))))); }
        r.Children.Add(IbF("ib-ohne", "Weglassen, mit Komma getrennt", string.Join(", ", b.Ohne), t => IbTun(d, "Weglassen", x => x.Ohne = [.. t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(y => y.Replace('\\', '/').TrimEnd('/')).Where(y => y.Length > 0).Distinct()]), 320)); r.Children.Add(P("*.pdb lässt alle Dateien mit dieser Endung weg, „logs“ den ganzen Ordner."));
        return SkSpalten("3*,12,2*", GeldKarte(BgS(H($"{inv.Dabei.Count()} Dateien, {IbGroesse(inv.Groesse)}"), SkListe(InstallerKey, "ib-dateien", "Dateien", [.. l.Select(x => (x.Rel, x.Rel, $"{IbGroesse(x.Groesse)}{(x.Dabei ? "" : ", weggelassen")}{(bef.TryGetValue(x.Rel, out var f) ? f.Fehler ? ", muss weg" : ", Hinweis" : "")}"))], an?.Rel ?? "", id => IbTun(d, "Datei gewählt", x => x.AktivDatei = id), 480))), GeldKarte(r));
    }

    Control IbInstallationSicht(ProgramDocument d, IbBuch b)
    {
        Control K(string n, string l, bool an, Action<IbBuch, bool> f) => SkHaken(n, l, an, x => ProgramRun(InstallerKey, () => IbTun(d, l, y => f(y, x)))); var velo = IbInventarVon(d, b)?.Velopack == true;
        var i = BgS(H("Auf dem PC des Nutzers"), K("ib-startmenue", "Eintrag im Startmenü", b.Startmenue, (x, an) => x.Startmenue = an), K("ib-desktop", "Symbol auf dem Desktop", b.Desktop, (x, an) => x.Desktop = an), K("ib-alle", "Inno Setup: für alle Benutzer, braucht Administrator", b.Alle, (x, an) => x.Alle = an), P("Das Setup installiert ohne Administrator nur für die angemeldete Person. Entfernen geht in den Windows-Einstellungen unter „Installierte Apps“."));
        var u = BgS(H("Updates"), P(velo ? "Dein Programm enthält Velopack. Lade die „Update-Dateien“ auf deine Webseite, dann aktualisiert es sich selbst." : "Erhöhe die Version und gib das neue Setup weiter. Es ersetzt die alte Fassung.", null, Schrift.Text), P("Dabei wird der ganze Programmordner ersetzt. Was dein Programm neben der EXE speichert, ist danach weg. Nimm dafür %AppData%."), EwText(d, "ib-neuerungen", "Neuerungen", b.Neuerungen, (x, t) => x["neuerungen"] = t, 140, 20_000, "- Was sich für Nutzer ändert"));
        return SkSpalten("*,12,*", BgS(GeldKarte(i), GeldKarte(u)), GeldKarte(BgS(H("Lizenz"), EwText(d, "ib-lizenz", "Lizenztext", b.Lizenz, (x, t) => x["lizenz"] = t, 300, 200_000, "Was dürfen andere mit deinem Programm tun?"), P("Inno Setup zeigt den Text beim Installieren. Das schnelle Setup zeigt ihn nicht an. Dort und im ZIP liegt er als LIZENZ.txt dabei."))));
    }

    Control IbPruefungSicht(ProgramDocument d, IbBuch b)
    {
        var l = IbBefunde(d, b, out var g); var f = l.Count(x => x.Fehler); var r = BgS(H("Prüfung"), HausZeile(f == 0 ? g ? "Alles Wichtige ist in Ordnung." : "Die Angaben stimmen. Die Dateien sind noch nicht durchsucht." : f == 1 ? "Eine Sache muss weg, bevor du baust." : $"{f} Dinge müssen weg, bevor du baust.", f > 0 ? K4Bad : g ? K4Good : K4Warn, "ib-ergebnis", true), BgR(GeldKnopf("ib-b-pruefen", g ? "Noch einmal prüfen" : "Alle Dateien prüfen", () => ProgramRun(InstallerKey, () => _ = IbPruefen(d)))));
        r.Children.Add(SkListe(InstallerKey, "ib-befunde", "Befunde", [.. l.Take(200).Select((x, i) => (SkT(i), x.Text, x.Fehler ? "muss weg" : "Hinweis"))], "", id => IbSpringe(d, l[int.Parse(id, CultureInfo.InvariantCulture)]), 460)); return GeldKarte(r);
    }

    Control IbBauenSicht(ProgramDocument d, IbBuch b)
    {
        var r = BgS(H("Setup")); if (SetupBau.Fehlt() is { } w) r.Children.Add(HausZeile(w, K4Warn, "ib-werkzeug"));
        if (IbGebaut(d, b) is { } f) { r.Children.Add(HausZeile("Fertig und geprüft", K4Good, "ib-fertig", true)); r.Children.Add(P(f.Kontrolle, null, Schrift.Text)); foreach (var (n, g, sha) in f.Summen) r.Children.Add(GeldBeschriftet($"{n}, {IbGroesse(g)}, SHA-256", EwLesen("ib-summe-" + f.Summen.FindIndex(x => x.Name == n), "Prüfsumme von " + n, sha, 30))); r.Children.Add(P("Das Setup ist nicht signiert. Windows zeigt beim ersten Start eine Warnung vor einem unbekannten Herausgeber.")); }
        else r.Children.Add(P("Trendo kopiert deine Dateien, baut daraus das Setup und vergleicht danach jede Datei. Installiert wird nichts.", null, Schrift.Text));
        r.Children.Add(BgR(GeldKnopf("ib-b-bauen", "Setup bauen", () => ProgramRun(InstallerKey, () => _ = IbBauen(d))))); return GeldKarte(r);
    }
}
