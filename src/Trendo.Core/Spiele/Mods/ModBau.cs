using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.Core.Spiele.Mods;

/// <summary>Kleine Änderungen direkt am Mod, ohne Arbeitskopie. Alles läuft über dieselbe Prüfung wie ein eingelesenes Paket.</summary>
public static class ModBau
{
    public static Mod Neu(ModWerk w)
    {
        if (w.Spiel.Daten is null) throw new InvalidOperationException("Wähl zuerst ein Spiel.");
        if (w.Mods.Count >= ModWerk.MaxMods) throw new InvalidOperationException($"Mehr als {ModWerk.MaxMods} Mods gehen nicht.");
        var n = w.Mods.Count + 1; while (w.Mods.Any(m => m.Name == $"Mod {n}")) n++;
        var neu = new Mod { Id = BizJson.NewId("mod"), Name = $"Mod {n}" }; w.Mods.Add(neu); return neu;
    }

    /// <summary>Der Eintrag im Mod; fehlt er, kommt der Inhalt aus dem Spiel als Kopie dazu.</summary>
    static ModEintrag Holen(ModWerk w, Mod m, string schluessel)
    {
        if (m.Eintraege.FirstOrDefault(e => e.Schluessel == schluessel) is { } da) return da;
        var e = ModWerk.Inhalte(w.Spiel.Art, w.Anwenden(m)).FirstOrDefault(x => x.Schluessel == schluessel) ?? throw new ArgumentException("Diesen Inhalt gibt es im Spiel nicht.");
        m.Eintraege.Add(e); return e;
    }
    public static void Wert(ModWerk w, Mod m, string id, int wert)
    { var e = Holen(w, m, "wert:" + id); e.Inhalt = BizJson.To(new ModWert { Wert = wert }); ModWerk.WertOf(w.Spiel.Art, e); }

    public static void Figur(ModWerk w, Mod m, string id, Action<PixelArt> tat)
    { var e = Holen(w, m, "art:" + id); var a = ModPaket.Lies<PixelArt>(e.Inhalt); tat(a); e.Inhalt = BizJson.To(a); e.Name = a.Name; w.Anwenden(m, true); }

    /// <summary>Setzt ein PNG an die Stelle eines Bildes. Bei Pixel-Spielen muss es in Einzelbilder derselben Größe teilbar sein.</summary>
    public static List<string> Bild(ModWerk w, Mod m, string ziel, byte[] png, string quelle, string lizenz, Func<byte[], Pixmap>? leser = null)
    {
        if (quelle.Trim() == "" || lizenz.Trim() == "") throw new ArgumentException("Trag ein, woher das Bild stammt und unter welcher Lizenz. Bei eigenen Bildern: „selbst gemacht“ und „eigene Rechte“.");
        var e = Holen(w, m, "bild:" + ziel); var hin = new List<string>(); (e.Quelle, e.Lizenz) = (ModWerk.Kurz(quelle, 200), ModWerk.Kurz(lizenz, 200));
        if (w.Spiel.Art == "spiele") { e.Inhalt = new JsonObject { ["png"] = Convert.ToBase64String(ModPaket.SauberesPng(png, leser)) }; return hin; }
        var alt = ModPaket.Lies<ModBild>(e.Inhalt).Bild; var leer = new PixelSpiel { Farben = [] }; (var neu, hin) = PixelImport.Bild(leer, PixelImport.Png(png, leser), alt.Name, alt.W, alt.H, "");
        neu.Id = ziel; neu.Fps = neu.Bilder.Count > 1 ? Math.Max(1, alt.Fps == 0 ? 8 : alt.Fps) : 0; e.Inhalt = BizJson.To(new ModBild { Farben = leer.Farben, Bild = neu }); return [.. hin.Where(h => !h.Contains("Palette", StringComparison.Ordinal) || h.Contains("voll", StringComparison.Ordinal))];
    }

    /// <summary>Beispiel zum Ausprobieren: das Hüpfspiel aus „Pixel-Spiele“ mit zwei Mods, die sich bei den Leben in die Quere kommen.</summary>
    public static ModWerk Beispiel()
    {
        var w = new ModWerk { Spiel = ModWerk.AusPixel(PixelVorlagen.Neu("huepfen", "beispiel-huepfen")) };
        var leicht = new Mod { Id = "beispiel-leicht", Name = "Leichter Einstieg", Text = "Mehr Leben und ein höherer Sprung.", Autor = "Trendo", Lizenz = "CC0" };
        var nacht = new Mod { Id = "beispiel-nacht", Name = "Nachtwanderung", Text = "Das erste Level spielt bei Nacht. Dafür gibt es nur zwei Leben.", Autor = "Trendo", Lizenz = "CC0" };
        w.Mods = [leicht, nacht]; Wert(w, leicht, "leben", 6); Wert(w, leicht, "sprung", 60); Wert(w, nacht, "leben", 2);
        var l = Holen(w, nacht, "level:" + PixelSpiel.Aus(w.Spiel.Daten).Level[0].Id); l.Inhalt["himmel"] = "#1b2440"; return w;
    }
}
