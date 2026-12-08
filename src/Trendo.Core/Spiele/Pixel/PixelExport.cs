using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Spiele.Pixel;

/// <summary>Weitergabe eines Pixel-Spiels: eine HTML-Datei, ein Godot-Projekt, ein Bilderbogen. Alle lesen <see cref="PixelBau.Daten"/>.</summary>
public static class PixelExport
{
    public static string Quelltext(string name)
    {
        using var s = typeof(PixelExport).Assembly.GetManifestResourceStream("Trendo.Core.Spiele.Pixel." + name) ?? throw new InvalidOperationException($"{name} fehlt in Trendo.");
        using var r = new StreamReader(s, Encoding.UTF8); return r.ReadToEnd().Replace("\r\n", "\n");
    }

    /// <summary>Wem die Bilder gehören – steht in jedem Export.</summary>
    public static string Lizenzen(PixelSpiel s)
    {
        var sb = new StringBuilder($"{s.Name}\nGebaut mit Trendo OS, Programm „Pixel-Spiele“.\n\nSpielcode (Ablauf, Anzeige, Pixelschrift): von Trendo, darf mit dem Spiel weitergegeben werden.\n\nBilder:\n");
        foreach (var b in s.Bilder) sb.Append($"- {b.Name}: {(b.Herkunft == "" ? "im Studio gezeichnet oder aus einer Trendo-Vorlage" : b.Herkunft)}\n");
        return sb.Append(s.Ton.Lizenzen()).ToString();
    }

    /// <summary>Das ganze Spiel in einer Datei, läuft ohne Internet in jedem neueren Browser.</summary>
    public static string Html(PixelSpiel s)
    {
        var daten = PixelBau.Daten(s).Json().ToJsonString().Replace("<", "\\u003c"); var titel = WebUtility.HtmlEncode(s.Name);
        return $$"""
            <!doctype html>
            <html lang="de"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:">
            <title>{{titel}}</title>
            <style>
            *{box-sizing:border-box}html,body{margin:0;height:100%;background:#15110d;color:#f2e9d8;font:16px/1.5 system-ui,sans-serif}
            body{display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;padding:8px}
            #b{position:relative;width:min(100%,calc((100vh - 70px)*16/9));aspect-ratio:16/9}
            #spiel{width:100%;height:100%;display:block;image-rendering:pixelated;outline:none}
            #start{position:absolute;inset:0;margin:auto;width:max-content;height:max-content;padding:14px 34px;font:600 20px system-ui,sans-serif;background:#c9a24b;color:#15110d;border:0;border-radius:8px;cursor:pointer}
            #start:focus-visible{outline:3px solid #fff6e0;outline-offset:3px}[hidden]{display:none!important}
            p{margin:0;text-align:center;font-size:14px;color:#c9bfae}#touch{display:none;width:100%;justify-content:space-between;touch-action:none;user-select:none}
            #ton{font:14px system-ui,sans-serif;padding:4px 12px;border:1px solid #c9a24b;border-radius:6px;background:#241d16;color:#f2e9d8;cursor:pointer}#ton:focus-visible{outline:3px solid #fff6e0;outline-offset:2px}
            #touch div{display:flex;gap:8px}#touch button{width:56px;height:56px;font-size:20px;border:1px solid #c9a24b;border-radius:50%;background:#241d16;color:#f2e9d8;touch-action:none}
            @media (pointer:coarse){#touch{display:flex} }
            </style></head><body>
            <div id="b"><canvas id="spiel" width="320" height="180" tabindex="0" aria-label="{{titel}}"></canvas><button id="start">Spielen</button></div>
            <div id="touch"><div><button data-t="1" aria-label="Links">◀</button><button data-t="2" aria-label="Rechts">▶</button><button data-t="4" aria-label="Hoch">▲</button><button data-t="8" aria-label="Runter">▼</button></div><div><button data-t="32">B</button><button data-t="16">A</button></div></div>
            <p>Pfeiltasten oder WASD, Leertaste = A, X = B, Esc = Pause. Controller geht auch. <button id="ton">Ton aus</button> (M)</p>
            <script type="application/json" id="daten">{{daten}}</script>
            <script type="application/json" id="tondaten">{{s.Ton.Json().ToJsonString()}}</script>
            <!--
            {{Lizenzen(s).Replace("--", "–").Replace("<", "").Replace(">", "")}}-->
            <script>
            {{Quelltext("spiel.js")}}
            </script></body></html>
            """.ReplaceLineEndings("\n"); // gleiche Datei, egal wie der Quelltext ausgecheckt ist
    }

    /// <summary>Dateien des Godot-4-Projekts (Pfad → Inhalt).</summary>
    public static SortedDictionary<string, byte[]> Godot(PixelSpiel s)
    {
        var name = new string([.. s.Name.Where(c => !char.IsControl(c))]).Replace("\\", "/").Replace("\"", "'");
        static byte[] U(string t) => Encoding.UTF8.GetBytes(t);
        return new(StringComparer.Ordinal)
        {
            ["project.godot"] = U($"; Von Trendo angelegt\nconfig_version=5\n\n[application]\n\nconfig/name=\"{name}\"\nrun/main_scene=\"res://spiel.tscn\"\nconfig/features=PackedStringArray(\"4.2\")\nboot_splash/bg_color=Color(0.08, 0.07, 0.05, 1)\n\n" +
                "[display]\n\nwindow/size/viewport_width=320\nwindow/size/viewport_height=180\nwindow/size/window_width_override=960\nwindow/size/window_height_override=540\nwindow/stretch/mode=\"viewport\"\nwindow/stretch/scale_mode=\"integer\"\n\n" +
                "[physics]\n\ncommon/physics_ticks_per_second=60\n\n[rendering]\n\ntextures/canvas_textures/default_texture_filter=0\nrenderer/rendering_method=\"gl_compatibility\"\nrenderer/rendering_method.mobile=\"gl_compatibility\"\n2d/snap/snap_2d_transforms_to_pixel=true\n"),
            ["spiel.tscn"] = U("[gd_scene load_steps=2 format=3]\n\n[ext_resource type=\"Script\" path=\"res://spiel.gd\" id=\"1\"]\n\n[node name=\"Spiel\" type=\"Node2D\"]\nscript = ExtResource(\"1\")\n"),
            ["spiel.gd"] = U(Quelltext("spiel.gd")),
            ["daten.json"] = U(PixelBau.Daten(s).Json().ToJsonString()),
            ["ton.json"] = U(s.Ton.Json().ToJsonString()),
            ["bilder/bilderbogen.png"] = Bogen(s).Png,
            ["bilder/bilderbogen.json"] = U(Bogen(s).Json),
            ["bilder/.gdignore"] = [],
            [".gitignore"] = U(".godot/\n"),
            ["LIZENZEN.txt"] = U(Lizenzen(s)),
            ["LIESMICH.txt"] = U($"{s.Name} – Godot-4-Projekt von Trendo.\nÖffnen: Godot starten, „Importieren“, project.godot wählen. Spielen mit F5.\nDie Spielregeln stehen in daten.json, der Ablauf in spiel.gd. Er ist derselbe wie im Studio.\nDie Klänge stecken in ton.json. Die Taste M schaltet den Ton aus und an. Wem sie gehören, steht in LIZENZEN.txt.\n"),
        };
    }

    /// <summary>ZIP mit festen Zeitstempeln: gleicher Inhalt ergibt dieselbe Datei.</summary>
    public static byte[] Zip(IEnumerable<KeyValuePair<string, byte[]>> dateien)
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
            foreach (var (k, v) in dateien)
            {
                var e = z.CreateEntry(k, CompressionLevel.Optimal); e.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
                using var o = e.Open(); o.Write(v);
            }
        return ms.ToArray();
    }

    public static (byte R, byte G, byte B) Rgb(string hex) { var c = Convert.ToInt32(hex[1..], 16); return ((byte)(c >> 16), (byte)(c >> 8), (byte)c); }

    /// <summary>Alle Einzelbilder auf einem PNG, dazu JSON mit Lage und Dauer (Aufbau wie bei üblichen Sprite-Programmen: frames, meta.frameTags).</summary>
    public static (byte[] Png, string Json) Bogen(PixelSpiel s, string bildname = "bilderbogen.png")
    {
        if (s.Problem() is { } p) throw new ArgumentException(p);
        const int breite = 256; var lage = new List<(PixelBild B, int F, int X, int Y)>(); int x = 0, y = 0, zeile = 0;
        foreach (var b in s.Bilder.OrderBy(b => b.H))
            for (var f = 0; f < b.Bilder.Count; f++)
            {
                if (x + b.W > breite) { x = 0; y += zeile; zeile = 0; }
                lage.Add((b, f, x, y)); x += b.W; zeile = Math.Max(zeile, b.H);
            }
        var bild = new Pixmap(breite, y + zeile); var rgb = s.Farben.Select(Rgb).ToArray();
        foreach (var (b, f, bx, by) in lage)
        {
            var t = b.Zusammen(f);
            for (var i = 0; i < t.Length; i++)
                if (t[i] != '.') { var c = rgb[PixelSpiel.Zeichen.IndexOf(t[i]) - 1]; var o = ((by + i / b.W) * breite + bx + i % b.W) * 4; (bild.Px[o], bild.Px[o + 1], bild.Px[o + 2], bild.Px[o + 3]) = (c.R, c.G, c.B, 255); }
        }
        var frames = new JsonArray(); var tags = new JsonArray();
        foreach (var g in lage.GroupBy(l => l.B))
        {
            tags.Add(new JsonObject { ["name"] = g.Key.Id, ["from"] = frames.Count, ["to"] = frames.Count + g.Count() - 1, ["direction"] = "forward" });
            foreach (var (b, f, bx, by) in g) frames.Add(new JsonObject { ["filename"] = $"{b.Id} {f}", ["frame"] = new JsonObject { ["x"] = bx, ["y"] = by, ["w"] = b.W, ["h"] = b.H }, ["duration"] = b.Fps > 0 ? 1000 / b.Fps : 1000 });
        }
        var j = new JsonObject { ["frames"] = frames, ["meta"] = new JsonObject { ["app"] = "Trendo OS Pixel-Spiele", ["image"] = bildname, ["format"] = "RGBA8888", ["size"] = new JsonObject { ["w"] = bild.W, ["h"] = bild.H }, ["scale"] = "1", ["frameTags"] = tags, ["lizenzen"] = Lizenzen(s) } };
        return (PngCodec.Encode(bild, false), j.ToJsonString(new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }
}
