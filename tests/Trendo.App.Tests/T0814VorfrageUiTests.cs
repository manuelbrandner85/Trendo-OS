using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0814 Korrektur 1 (L2): Ein mit <c>PlatteVorfrage</c> (bzw. ungeschärft <c>PlatteScharf</c>) markierter Knopf zeigt im Wächter der Brücke keine
/// eigene Karte. Das ist nur richtig, solange sein Klick nichts auf der Platte ändert. Dieser Wächter geht datengetrieben über alle Seiten, sucht jeden so markierten
/// Knopf (nicht nur die bekannten), klickt ihn über die echte Brücke und vergleicht den ganzen Testordner vorher und nachher (SHA-256 je Datei).
/// Dazu kommt eine feste Liste erlaubter Vorfrage-Namen: ein neuer, unbekannter Name wird rot (Gegenstück im Kern: <c>T0813ZustimmungAbdeckung.Vorfrage_Knoepfe_nur_aus_der_festen_Liste</c>).
/// Aufbau nur in eigenen Testordnern: Speicherplatz-Scan, Fotos, umgeleiteter Papierkorb, TV-Quellen, Website mit Inhalten.</summary>
[Collection("Claude")]
public class T0814Vorfrage_Ui
{
    /// <summary>Erlaubte Vorfrage-Knöpfe (Muster wie in der Zustimmungsliste). Wert: wo der Klick geprüft wird.</summary>
    static readonly Dictionary<string, string> Erlaubt = new(StringComparer.Ordinal)
    {
        ["disk-trash"] = "hier",
        ["photo-trash"] = "hier",
        ["fv-trash"] = "T0828bFotos_Ui.Papierkorb_Zustimmung", // T-0828b: braucht eine Bibliothek mit gewähltem Foto
        ["reset-ask"] = "hier",
        ["alltag-trash-empty"] = "hier",
        ["tv-src-remove-*"] = "hier",
        ["web-seite-loeschen-*"] = "hier",
        ["web-cms-loeschen-*"] = "hier",
        ["web-sprache-weg-*"] = "hier",
        // braucht einen ganzen Portierlauf mit Trendo-Dateien in PS2Recomp als Aufbau; ohne ihn ist der Knopf gesperrt. Dass der Klick nur fragt und nichts entfernt:
        // ConsolePort_Ui (T-0757 Fix1: nach „fp-clean“ ist die eigene Datei noch da, erst „fp-clean-yes“ entfernt sie)
        ["fp-clean"] = "ConsolePort_Ui",
        // T-0815: brauchen gefundene Doppelte bzw. ein entferntes Programm in der Sicherung – Klick über die Brücke ohne Karte und ohne Änderung:
        // T0815Einzelaktionen_Ui.Fotoalbum_dups_yes und .Programmpflege_restore_and_purge
        ["photo-dups-trash"] = "T0815Einzelaktionen_Ui",
        ["trendo-prog-purge-*"] = "T0815Einzelaktionen_Ui",
    };

    static string Muster(string name) => Erlaubt.Keys.FirstOrDefault(k => k.EndsWith('*') ? name.StartsWith(k[..^1], StringComparison.Ordinal) : k == name) ?? name;

    static List<string> Pages(MainWindow w)
    {
        var pages = new List<string> { "start", "studios" };
        pages.AddRange(MainWindow.StudioPages.Values);
        pages.AddRange(w.PageModules.Keys);
        return pages.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.Ordinal).ToList();
    }

    static string Protokoll(string root) => Path.Combine(root, "audit", "audit.jsonl");

    /// <summary>Stand des ganzen Testordners ohne den Ordner der Brücke (dort legt die Brücke ihre eigenen Laufdateien ab) und ohne Trendos Protokoll –
    /// das prüft <see cref="NeueProtokollZeilen"/> getrennt: dort darf nur Claudes eigener Schritt stehen.</summary>
    static string Stand(string root, string bruecke)
    {
        var l = new List<string>();
        foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(f => !f.StartsWith(bruecke, StringComparison.OrdinalIgnoreCase) && !string.Equals(f, Protokoll(root), StringComparison.OrdinalIgnoreCase)))
            l.Add(Path.GetRelativePath(root, f) + "|" + PlatteE2E.Snap(f).Split('|').Last());
        foreach (var d in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).Where(d => !d.StartsWith(bruecke, StringComparison.OrdinalIgnoreCase)))
            l.Add(Path.GetRelativePath(root, d) + "/");
        l.Sort(StringComparer.Ordinal);
        return string.Join("\n", l);
    }

    static string[] ProtokollZeilen(string root) => File.Exists(Protokoll(root)) ? File.ReadAllLines(Protokoll(root)) : [];

    /// <summary>Zeilen, die seit <paramref name="vorher"/> ins Protokoll kamen und nicht Claudes eigener Schritt sind („claude.…“: Werkzeug, Brücke).</summary>
    /// Dazu zählt auch die einmalige Freigabe einer privaten Seite (approval/execution mit derselben Kennung wie „… claude.programm &lt;Seite&gt;“).
    static List<string> NeueProtokollZeilen(string root, int vorher)
    {
        var neu = ProtokollZeilen(root).Skip(vorher).ToList();
        static string? Kennung(string z) => System.Text.RegularExpressions.Regex.Match(z, "\"Detail\":\"([0-9A-F]{16})") is { Success: true } m ? m.Groups[1].Value : null;
        var claude = neu.Where(z => z.Contains("claude.programm", StringComparison.Ordinal)).Select(Kennung).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return neu.Where(z => !z.Contains("\"Action\":\"claude.", StringComparison.Ordinal) && !(Kennung(z) is { } k && claude.Contains(k))).ToList();
    }

    [AvaloniaFact(DisplayName = "T-0814 Korrektur 1 (L2) Wächter: jeder als Vorfrage markierte Knopf auf allen Seiten – über die Brücke geklickt – zeigt keine Plattenkarte und ändert nichts im Testordner; nur Namen aus der festen Liste")]
    public async Task Jeder_Vorfrage_Knopf_ohne_Plattenwirkung()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        var trashed = new List<string>(); w.TrashOverride = trashed.Add; // Speicherplatz/Fotoalbum: nie der echte Papierkorb
        try
        {
            // Aufbau, damit zustandsabhängige Vorfrage-Knöpfe überhaupt erscheinen – alles im Testordner
            var platte = Path.Combine(root, "platte"); Directory.CreateDirectory(Path.Combine(platte, "Alt"));
            File.WriteAllBytes(Path.Combine(platte, "Alt", "backup.zip"), new byte[30_000]);
            await w.DiskScanAsync(platte); w.DiskSelect(w.DiskAt!.Children.First(c => c.Name == "Alt")); Settle();
            var fotos = Path.Combine(root, "Fotos"); Directory.CreateDirectory(fotos);
            using (var bmp = new SkiaSharp.SKBitmap(32, 24)) { using (var cv = new SkiaSharp.SKCanvas(bmp)) cv.Clear(SkiaSharp.SKColors.SteelBlue); using var fs = File.Create(Path.Combine(fotos, "blau.png")); bmp.Encode(fs, SkiaSharp.SKEncodedImageFormat.Png, 90); }
            w.PhotoFoldersOverride = [fotos];
            w.Show("medien"); Settle();
            for (var i = 0; i < 200 && w.PhotosLoaded.Count == 0; i++) { Thread.Sleep(15); Settle(); }
            w.PhotoOpenForPreview(w.PhotosLoaded[0].Path);
            var bin = Path.Combine(root, "test-papierkorb"); Directory.CreateDirectory(Path.Combine(bin, "files")); Directory.CreateDirectory(Path.Combine(bin, "info"));
            File.WriteAllText(Path.Combine(bin, "files", "alt.txt"), "alte Notiz"); File.WriteAllText(Path.Combine(bin, "info", "alt.txt.trashinfo"), "[Trash Info]\nPath=/home/erika/alt.txt\nDeletionDate=2026-12-01T10:00:00\n");
            w.TrashBinsOverride = () => (null, bin);
            w.Show("alltag-dateien"); Settle(); w.Find<Button>("trash-show").Press(); Settle();
            var tv = w.Tv.AddSource("Testsender", "m3u", "https://example.invalid/liste.m3u");
            File.WriteAllText(Path.Combine(root, "tv", tv.Id + ".m3u"), "#EXTM3U\n#EXTINF:-1,Kanal Eins\nhttps://example.invalid/1\n");
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":{\"root\":{\"props\":{\"title\":\"Start\"}},\"content\":[],\"zones\":{}}}"); Settle();
            Assert.Null(WebDesignCms.CreateCollection(w.WebDesignDir, "rezepte", "Rezepte", "titel:text*"));
            w.WebDesignAddLanguage("en"); Settle(); // zweite Sprache: nur sie hat „Entfernen“
            Assert.Null(WebDesignCms.SetEntry(w.WebDesignDir, "rezepte", "kuchen", new Dictionary<string, string> { ["titel"] = "Apfelkuchen" }));

            var gesehen = new SortedSet<string>(StringComparer.Ordinal); var gesperrt = new SortedSet<string>(StringComparer.Ordinal); var fehler = new List<string>();
            var bruecke = Path.Combine(root, "bruecke");
            w.Show("dev"); Settle(); w.Find<TextBox>("web-seite-titel").Text = "Über uns"; w.Find<Button>("web-seite-anlegen").Press(); Settle(); // zweite Seite: nur sie hat „Löschen“
            var foto = w.PhotosLoaded[0].Path;
            // alle Studio- und Modulseiten; dazu Seiten, die nur unter einem eigenen Namen erreichbar sind (Fotoalbum „medien“ u. a.)
            var seiten = Pages(w).Concat(["medien", "ressourcen", "dev", "tv", "alltag-dateien", "prog-pflege"]).Distinct(StringComparer.Ordinal).ToList();
            foreach (var page in seiten)
            {
                Rundgang.FensterSchliessen(w); // T-0817: Fenster der vorigen Seiten zu, sonst quadratisch langsam
                w.PhotoOpenForPreview(foto); // die Vorschau schließt sich beim Seitenwechsel – für „medien“ offen halten
                w.Show(page); Settle();
                if (page == "tv" && w.TryFind<Button>("tv-tab-quellen") is { } tab) { tab.Press(); Settle(); }
                List<string> Vorfragen() => (w.ActivePageRoot ?? w).GetLogicalDescendants().OfType<Control>()
                    .Where(c => c.Name is { Length: > 0 } && MainWindow.PlattenZielVon(c) is { Vorfrage: true }).Select(c => c.Name!).Distinct().ToList();
                var namen = Vorfragen();
                if (namen.Count == 0) continue;
                TrendoMcp? m = null;
                foreach (var name in namen)
                {
                    w.PhotoOpenForPreview(foto); w.Show(page); Settle();
                    if (page == "tv" && w.TryFind<Button>("tv-tab-quellen") is { } tab2) { tab2.Press(); Settle(); }
                    var knopf = (w.ActivePageRoot ?? w).GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name);
                    if (knopf is null || !Vorfragen().Contains(name)) continue; // nach einem vorigen Klick nicht mehr als Vorfrage da (z. B. geschärft)
                    if (!knopf.IsEffectivelyEnabled) { gesperrt.Add($"{page}: {name}"); continue; }
                    m ??= await PlatteE2E.Bridge(w, page, bruecke);
                    var vorher = Stand(root, bruecke); var vorherWeg = trashed.Count; var vorherProt = ProtokollZeilen(root).Length;
                    var a = await PlatteE2E.Klick(w, m, name, ja: false);
                    gesehen.Add(Muster(name));
                    if (a.Failed) fehler.Add($"{page}: {name} – Klick über die Brücke schlug fehl: {a.Text}");
                    foreach (var k in a.Karten.Where(k => !k.Contains("mit privaten Inhalten", StringComparison.Ordinal))) fehler.Add($"{page}: {name} – Vorfrage zeigte eine Karte: {k}");
                    var nachher = Stand(root, bruecke);
                    if (nachher != vorher)
                    {
                        var a1 = vorher.Split('\n').ToHashSet(StringComparer.Ordinal); var b1 = nachher.Split('\n').ToHashSet(StringComparer.Ordinal);
                        fehler.Add($"{page}: {name} – Testordner nach dem Klick verändert: alt [{string.Join("; ", a1.Except(b1))}] neu [{string.Join("; ", b1.Except(a1))}]");
                    }
                    if (ProtokollZeilen(root).Length <= vorherProt) fehler.Add($"{page}: {name} – Claudes Schritt fehlt im Protokoll (Prüfung des Protokolls greift nicht)");
                    foreach (var z in NeueProtokollZeilen(root, vorherProt)) fehler.Add($"{page}: {name} – Protokoll meldet eine Wirkung: {z}");
                    if (trashed.Count != vorherWeg) fehler.Add($"{page}: {name} – etwas in den Papierkorb gelegt: {string.Join(", ", trashed.Skip(vorherWeg))}");
                }
            }
            foreach (var n in gesehen.Where(n => !Erlaubt.ContainsKey(n))) fehler.Add($"{n}: neuer Vorfrage-Knopf, nicht in der festen Liste");
            // Korrektur 2 (M1): Testliste = Produkt-Liste, die die Brücke zur Laufzeit prüft
            if (!Erlaubt.Keys.Order(StringComparer.Ordinal).SequenceEqual(ClaudeActions.VorfrageKnoepfe.Select(v => v.Muster).Order(StringComparer.Ordinal))) fehler.Add("Testliste und ClaudeActions.VorfrageKnoepfe weichen ab");
            foreach (var n in Erlaubt.Where(e => e.Value == "hier" && !gesehen.Contains(e.Key)).Select(e => e.Key)) fehler.Add($"{n}: steht in der festen Liste, wurde aber auf keiner Seite als Vorfrage gefunden und geklickt");
            Assert.True(fehler.Count == 0, string.Join("\n", fehler) + "\n(gesehen: " + string.Join(", ", gesehen) + "; gesperrt: " + string.Join(", ", gesperrt) + ")");
            Assert.Empty(trashed);
        }
        finally { PlatteE2E.End(); w.TrashBinsOverride = null; w.Close(); }
    }
}
