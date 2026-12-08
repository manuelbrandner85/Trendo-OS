using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Addon;

public sealed record AdLauf(string Id, bool Ok, string Vorher, string Nachher, string Text) { public bool Geaendert => Vorher != Nachher; }
public sealed record AdProbe(string Wo, List<AdLauf> Befehle, string Fehler) { public bool Ok => Fehler.Length == 0 && Befehle.Count > 0 && Befehle.All(x => x.Ok); }

/// <summary>T-0825a STUDIO-ADDON-01: installiert das fertige Paket in einem eigenen, sichtbaren Fenster des Zielprogramms und führt jeden Befehl einmal aus.
/// Profil, Einstellungen und Zwischendateien liegen im übergebenen Ordner. Offene Fenster und Einstellungen der Person bleiben unberührt. Obsidian lässt sich so nicht starten: Dort läuft der Code in Node gegen einen Nachbau der Schnittstelle.</summary>
public static partial class AddonProbe
{
    static string? Node => Cli.Find("node");
    /// <summary>VS Code: Programm und cli.js. Die Datei code.cmd nutzt Trendo nicht, sie liefe über eine Shell.</summary>
    static (string Exe, string Cli)? VsCode()
    {
        if (!OperatingSystem.IsWindows()) return null; foreach (var o in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft VS Code"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft VS Code") })
        {
            var exe = Path.Combine(o, "Code.exe"); if (!File.Exists(exe)) continue; var cli = new[] { o }.Concat(Directory.GetDirectories(o).OrderByDescending(Directory.GetLastWriteTimeUtc)).Select(d => Path.Combine(d, "resources", "app", "out", "cli.js")).FirstOrDefault(File.Exists); if (cli is not null) return (exe, cli);
        }
        return null;
    }
    /// <summary>Was fehlt auf diesem PC, um das Add-on echt auszuprobieren?</summary>
    public static string? Fehlt(AdBuch b, string? blender, string? godot) => b.Ziel switch
    {
        "blender" => blender is null ? "Blender ist nicht installiert. Das Paket kannst du trotzdem speichern." : null, "godot" => godot is null ? "Godot wurde nicht gefunden. Das Paket kannst du trotzdem speichern." : null,
        "vscode" => VsCode() is null ? "VS Code ist nicht installiert. Das Paket kannst du trotzdem speichern." : null, _ => Node is null ? "Für die Probe fehlt Node.js. Das Paket kannst du trotzdem speichern." : null,
    };

    [GeneratedRegex(@"eigen_([a-z0-9_]+)\.(?:py|gd|js)""?(?:, line |:)(\d+)")] private static partial Regex Stelle();
    /// <summary>„eigen_x.py, line 7“ in einer Fehlermeldung: welcher Befehl, welche Zeile?</summary>
    public static (string Befehl, int Zeile)? Ort(string text) => Stelle().Matches(text).LastOrDefault() is { } m && int.TryParse(m.Groups[2].Value, out var z) ? (m.Groups[1].Value, z) : null;

    public static async Task<AdProbe> Starten(AdBuch b, string ordner, string? blender, string? godot, CancellationToken ct = default, Action<int>? gestartet = null)
    {
        if (Fehlt(b, blender, godot) is { } f) throw new InvalidOperationException(f); var paket = AddonCode.Paket(b); if (Directory.Exists(ordner) && Directory.EnumerateFileSystemEntries(ordner).Any()) throw new InvalidOperationException("Der Ordner für die Probe ist nicht leer."); string O(string n) => Directory.CreateDirectory(Path.Combine(ordner, n)).FullName;
        var tmp = O("tmp"); var profil = O("profil"); var arbeit = O("arbeit"); var aus = Path.Combine(ordner, "ergebnis.json"); var datei = Path.Combine(ordner, b.Kennung + (b.Ziel == "vscode" ? ".vsix" : ".zip")); await File.WriteAllBytesAsync(datei, paket, ct).ConfigureAwait(false);
        var umgebung = new Dictionary<string, string?> { ["TEMP"] = tmp, ["TMP"] = tmp, ["ELECTRON_RUN_AS_NODE"] = null, ["NODE_OPTIONS"] = null, ["PYTHONPATH"] = null, ["PYTHONHOME"] = null, ["PYTHONSTARTUP"] = null }; foreach (string k in Environment.GetEnvironmentVariables().Keys) if (k.StartsWith("VSCODE_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("BLENDER_", StringComparison.OrdinalIgnoreCase)) umgebung[k] = null;
        var auftrag = new JsonObject { ["paket"] = datei, ["aus"] = aus, ["kennung"] = b.Kennung, ["befehle"] = new JsonArray([.. b.Befehle.Select(x => (JsonNode)x.Id)]) }; var liste = Path.Combine(ordner, "auftrag.json"); await File.WriteAllTextAsync(liste, auftrag.ToJsonString(), ct).ConfigureAwait(false); var zeit = TimeSpan.FromMinutes(4); EwProzess.Ergebnis r; string wo;
        switch (b.Ziel)
        {
            case "blender":
                umgebung["BLENDER_USER_RESOURCES"] = profil; var py = Path.Combine(arbeit, "probe.py"); await File.WriteAllTextAsync(py, BlenderProbe, ct).ConfigureAwait(false); wo = "Blender";
                r = await EwProzess.Lauf(blender!, ["--factory-startup", "--offline-mode", "--window-geometry", "120", "120", "1000", "680", "--python", py, "--", liste], arbeit, zeit, ct, umgebung, fenster: true, gestartet: gestartet).ConfigureAwait(false); break;
            case "godot":
                umgebung["APPDATA"] = umgebung["LOCALAPPDATA"] = profil; System.IO.Compression.ZipFile.ExtractToDirectory(datei, arbeit); EwDateien.Ordner(arbeit, new Dictionary<string, string> { ["project.godot"] = $"config_version=5\n\n[application]\n\nconfig/name=\"Probe\"\n\n[editor_plugins]\n\nenabled=PackedStringArray(\"res://addons/{b.Kennung}/plugin.cfg\", \"res://addons/zz_probe/plugin.cfg\")\n\n[rendering]\n\nrenderer/rendering_method=\"gl_compatibility\"\n", ["probe.tscn"] = GodotSzene, ["addons/zz_probe/plugin.cfg"] = "[plugin]\n\nname=\"Probe\"\ndescription=\"\"\nauthor=\"Trendo\"\nversion=\"1.0\"\nscript=\"plugin.gd\"\n", ["addons/zz_probe/plugin.gd"] = GodotProbe }); wo = "Godot";
                r = await EwProzess.Lauf(godot!, ["--editor", "--path", arbeit, "--rendering-method", "gl_compatibility", "--windowed", "--resolution", "1100x700", "--", liste], arbeit, zeit, ct, umgebung, fenster: true, gestartet: gestartet).ConfigureAwait(false); break;
            case "vscode":
                var (exe, cli) = VsCode()!.Value; var erw = O("erweiterungen"); EwDateien.Ordner(arbeit, new Dictionary<string, string> { ["package.json"] = "{\"name\":\"probe\",\"publisher\":\"trendo\",\"version\":\"1.0.0\",\"engines\":{\"vscode\":\"^1.90.0\"}}", ["probe.js"] = CodeProbe }); wo = "VS Code"; string[] eigen = ["--user-data-dir", profil, "--extensions-dir", erw];
                // Ohne Netz, ohne Telemetrie, ohne Aktualisierung: Das Fenster ist nur für die Probe da
                EwDateien.Ordner(profil, new Dictionary<string, string> { ["User/settings.json"] = "{\"telemetry.telemetryLevel\":\"off\",\"update.mode\":\"none\",\"extensions.autoUpdate\":false,\"extensions.autoCheckUpdates\":false,\"workbench.enableExperiments\":false,\"workbench.startupEditor\":\"none\",\"files.hotExit\":\"off\",\"chat.disableAIFeatures\":true,\"git.enabled\":false}" });
                var ein = await EwProzess.Lauf(exe, [cli, .. eigen, "--install-extension", datei], arbeit, zeit, ct, new Dictionary<string, string?>(umgebung) { ["ELECTRON_RUN_AS_NODE"] = "1" }, gestartet: gestartet).ConfigureAwait(false); if (!ein.Ok) return new(wo, [], "VS Code hat das Paket abgelehnt: " + Kurz(ein.Alles));
                r = await EwProzess.Lauf(exe, [.. eigen, "--skip-welcome", "--skip-release-notes", "--disable-workspace-trust", "--disable-updates", "--disable-telemetry", "--disable-crash-reporter", "--extensionDevelopmentPath=" + arbeit, "--extensionTestsPath=" + Path.Combine(arbeit, "probe.js")], arbeit, zeit, ct, new Dictionary<string, string?>(umgebung) { ["TRENDO_PROBE"] = liste }, fenster: true, gestartet: gestartet).ConfigureAwait(false); break;
            default:
                System.IO.Compression.ZipFile.ExtractToDirectory(datei, arbeit); var js = Path.Combine(ordner, "probe.js"); await File.WriteAllTextAsync(js, ObsidianProbe, ct).ConfigureAwait(false); wo = "Node.js mit nachgebauter Obsidian-Schnittstelle"; r = await EwProzess.Lauf(Node!, [js, liste, Path.Combine(arbeit, b.Kennung, "main.js")], arbeit, TimeSpan.FromSeconds(40), ct, umgebung, gestartet: gestartet).ConfigureAwait(false); break;
        }
        if (r.ZeitUm) return new(wo, [], $"{wo} hat nicht rechtzeitig geantwortet. Die Probe wurde beendet."); if (!File.Exists(aus) || new FileInfo(aus).Length > 5_000_000) return new(wo, [], $"{wo} hat kein Ergebnis geliefert. " + Kurz(Wichtig(r.Alles)));
        try
        {
            var e = JsonNode.Parse(await File.ReadAllTextAsync(aus, ct).ConfigureAwait(false))!; string T(JsonNode? n, string k) => n?[k]?.ToString() ?? ""; var l = e["befehle"]!.AsArray().Select(x => new AdLauf(T(x, "id"), T(x, "ok") == "true", T(x, "vorher"), T(x, "nachher"), Kurz(T(x, "text")))).ToList(); var fehler = T(e, "fehler"); if (fehler.Length > 0 && b.Ziel == "godot") fehler += "\n" + Wichtig(r.Alles);
            return new((wo + " " + T(e, "version")).Trim(), l, fehler.Length == 0 && l.Count != b.Befehle.Count ? "Nicht jeder Befehl ist gelaufen." : Kurz(fehler));
        }
        catch (Exception x) when (x is JsonException or InvalidOperationException or NullReferenceException) { return new(wo, [], $"Das Ergebnis aus {wo} ist unlesbar."); }
    }
    static string Wichtig(string t) { var l = t.Split('\n').Where(z => Regex.IsMatch(z, "error|eigen_|Traceback", RegexOptions.IgnoreCase)).Take(12).ToList(); return l.Count > 0 ? string.Join("\n", l) : t; }
    static string Kurz(string t) => t.Trim() is { Length: > 2500 } l ? l[..2500] + " …" : t.Trim();

    const string BlenderProbe = """
        import json
        import sys
        import traceback

        import bpy

        with open(sys.argv[sys.argv.index("--") + 1], encoding="utf-8") as datei:
            auftrag = json.load(datei)
        ergebnis = {"version": bpy.app.version_string, "befehle": [], "fehler": ""}
        modul = "bl_ext.user_default." + auftrag["kennung"]


        def stand():
            bpy.context.view_layer.update()
            zeilen = []
            for o in sorted(bpy.data.objects, key=lambda o: o.name):
                x, y, z = (round(w, 3) + 0.0 for w in o.matrix_world.translation)
                zeilen.append(f"{o.name} ({x:g}, {y:g}, {z:g}) {len(o.data.vertices) if o.type == 'MESH' else 0} Punkte")
            return "\n".join(zeilen)


        def szene():
            for o in list(bpy.data.objects):
                bpy.data.objects.remove(o, do_unlink=True)
            for i, (name, hoehe) in enumerate((("Kiste A", 1.5), ("Kiste B", 3.25), ("Kiste C", 0.4))):
                bpy.ops.mesh.primitive_cube_add(size=1, location=(i * 2, 0, hoehe))
                bpy.context.object.name = name
            for o in bpy.data.objects:
                o.select_set(True)
            bpy.context.view_layer.objects.active = bpy.data.objects["Kiste A"]


        def schritte():
            fenster = bpy.context.window_manager.windows[0]
            bereich = next(a for a in fenster.screen.areas if a.type == "VIEW_3D")
            bereich.spaces.active.show_region_ui = True
            region = next(r for r in bereich.regions if r.type == "WINDOW")
            with bpy.context.temp_override(window=fenster, area=bereich, region=region):
                bpy.ops.extensions.package_install_files(filepath=auftrag["paket"], repo="user_default", enable_on_install=True)
            if modul not in bpy.context.preferences.addons:
                raise RuntimeError("Blender hat das Add-on nicht eingeschaltet.")
            yield
            for name in auftrag["befehle"]:
                eintrag = {"id": name, "ok": False, "text": ""}
                with bpy.context.temp_override(window=fenster, area=bereich, region=region):
                    szene()
                    eintrag["vorher"] = stand()
                    try:
                        antwort = getattr(getattr(bpy.ops, auftrag["kennung"]), "befehl_" + name)()
                        eintrag["ok"] = "FINISHED" in antwort
                    except Exception as fehler:
                        eintrag["text"] = str(fehler)
                    eintrag["nachher"] = stand()
                ergebnis["befehle"].append(eintrag)
                yield
            bpy.ops.preferences.addon_disable(module=modul)
            if hasattr(bpy.types, auftrag["kennung"].upper() + "_PT_leiste"):
                raise RuntimeError("Nach dem Abschalten ist die Seitenleiste noch da.")


        lauf = schritte()


        def weiter():
            try:
                next(lauf)
                return 0.6
            except StopIteration:
                pass
            except BaseException:
                ergebnis["fehler"] = traceback.format_exc()
            with open(auftrag["aus"], "w", encoding="utf-8") as datei:
                json.dump(ergebnis, datei)
            bpy.ops.wm.quit_blender()
            return None


        bpy.app.timers.register(weiter, first_interval=1.0)

        """;

    const string GodotSzene = "[gd_scene format=3]\n\n[node name=\"Probe\" type=\"Node2D\"]\n\n[node name=\"A\" type=\"Node2D\" parent=\".\"]\nposition = Vector2(13, 21)\n\n[node name=\"B\" type=\"Node2D\" parent=\".\"]\nposition = Vector2(105, 50)\n\n[node name=\"C\" type=\"Node2D\" parent=\".\"]\nposition = Vector2(70, 99)\n";
    const string GodotProbe = """
        @tool
        extends EditorPlugin


        func _enter_tree() -> void:
        	_los.call_deferred()


        func _stand() -> String:
        	var zeilen: Array[String] = []
        	for knoten in EditorInterface.get_edited_scene_root().get_children():
        		zeilen.append("%s (%s, %s)" % [knoten.name, knoten.position.x, knoten.position.y])
        	return "\n".join(zeilen)


        func _finde(knoten: Node, pfad: String) -> Node:
        	if knoten is EditorPlugin and knoten.get_script() and knoten.get_script().resource_path == pfad:
        		return knoten
        	for kind in knoten.get_children():
        		var treffer := _finde(kind, pfad)
        		if treffer:
        			return treffer
        	return null


        func _los() -> void:
        	var auftrag: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(OS.get_cmdline_user_args()[0]))
        	var ergebnis := {"version": Engine.get_version_info().string, "befehle": [], "fehler": ""}
        	while EditorInterface.get_resource_filesystem().is_scanning():
        		await get_tree().process_frame
        	await get_tree().create_timer(1.0).timeout
        	var addon := _finde(get_tree().root, "res://addons/%s/plugin.gd" % auftrag.kennung)
        	if addon == null or not addon.has_method("ausfuehren"):
        		ergebnis.fehler = "Godot hat das Add-on nicht eingeschaltet."
        	else:
        		for id in auftrag.befehle:
        			EditorInterface.open_scene_from_path("res://probe.tscn")
        			EditorInterface.reload_scene_from_path("res://probe.tscn")
        			await get_tree().create_timer(0.5).timeout
        			EditorInterface.get_selection().clear()
        			for knoten in EditorInterface.get_edited_scene_root().get_children():
        				EditorInterface.get_selection().add_node(knoten)
        			await get_tree().process_frame
        			var eintrag := {"id": id, "ok": false, "vorher": _stand(), "text": ""}
        			var text: Variant = addon.ausfuehren(id)
        			eintrag.ok = text is String and text != "" and text != "<null>"
        			eintrag.text = str(text) if eintrag.ok else "Der Befehl hat nichts zurückgegeben."
        			await get_tree().create_timer(0.4).timeout
        			eintrag.nachher = _stand()
        			ergebnis.befehle.append(eintrag)
        	var datei := FileAccess.open(auftrag.aus, FileAccess.WRITE)
        	datei.store_string(JSON.stringify(ergebnis))
        	datei.close()
        	get_tree().quit()

        """;

    const string CodeProbe = """
        const fs = require("node:fs");
        const vscode = require("vscode");

        exports.run = async () => {
          const auftrag = JSON.parse(fs.readFileSync(process.env.TRENDO_PROBE, "utf8"));
          const ergebnis = { version: vscode.version, befehle: [], fehler: "" };
          try {
            const da = vscode.extensions.all.find((e) => e.packageJSON.name === auftrag.kennung);
            if (!da) throw new Error("VS Code hat das Add-on nicht geladen.");
            await da.activate();
            for (const id of auftrag.befehle) {
              const doc = await vscode.workspace.openTextDocument({ language: "plaintext", content: "birne gelb\nApfel rot\nbirne gelb\nÄrmel blau" });
              const editor = await vscode.window.showTextDocument(doc);
              editor.selection = new vscode.Selection(0, 0, 3, 10);
              const vorher = doc.getText();
              const text = await vscode.commands.executeCommand(`${auftrag.kennung}.${id}`);
              await new Promise((weiter) => setTimeout(weiter, 500));
              ergebnis.befehle.push({ id, ok: !String(text).startsWith("Fehler: "), vorher, nachher: doc.getText().replace(/\r\n/g, "\n"), text: String(text ?? "") });
            }
          } catch (fehler) {
            ergebnis.fehler = String(fehler.stack || fehler);
          }
          fs.writeFileSync(auftrag.aus, JSON.stringify(ergebnis));
        };

        """;

    const string ObsidianProbe = """
        "use strict";
        const fs = require("node:fs");
        const Module = require("node:module");

        const auftrag = JSON.parse(fs.readFileSync(process.argv[2], "utf8"));
        const ergebnis = { version: process.version, befehle: [], fehler: "" };
        const meldungen = [];
        class Plugin {
          constructor(app) { this.app = app; this.befehle = []; this.symbole = 0; }
          addCommand(b) { this.befehle.push(b); }
          addRibbonIcon() { this.symbole += 1; }
          addSettingTab(t) { this.tab = t; }
          async loadData() { return null; }
          async saveData() {}
        }
        class PluginSettingTab { constructor(app) { this.app = app; this.containerEl = { empty() {} }; } }
        const feld = { setValue() { return feld; }, onChange() { return feld; }, addOptions() { return feld; } };
        class Setting { setName() { return this; } addToggle(f) { f(feld); return this; } addDropdown(f) { f(feld); return this; } addText(f) { f(feld); return this; } }
        class Notice { constructor(t) { meldungen.push(t); } }
        const laden = Module._load;
        Module._load = function (name, ...rest) { return name === "obsidian" ? { Plugin, PluginSettingTab, Setting, Notice } : laden.call(this, name, ...rest); };

        class Editor {
          constructor(text) { this.text = text; this.von = 0; this.bis = text.length; }
          stelle(p) { return this.text.split("\n").slice(0, p.line).reduce((n, z) => n + z.length + 1, 0) + p.ch; }
          getCursor(wo) { const vor = this.text.slice(0, wo === "from" ? this.von : this.bis).split("\n"); return { line: vor.length - 1, ch: vor.at(-1).length }; }
          setSelection(a, b) { const [x, y] = [this.stelle(a), this.stelle(b)]; this.von = x; this.bis = y; }
          getLine(n) { return this.text.split("\n")[n]; }
          lineCount() { return this.text.split("\n").length; }
          somethingSelected() { return this.von !== this.bis; }
          getSelection() { return this.text.slice(this.von, this.bis); }
          getValue() { return this.text; }
          replaceSelection(t) { this.text = this.text.slice(0, this.von) + t + this.text.slice(this.bis); this.bis = this.von = this.von + t.length; }
        }

        (async () => {
          try {
            const addon = new (require(process.argv[3]))({ workspace: {} });
            await addon.onload();
            if (addon.tab) addon.tab.display();
            for (const id of auftrag.befehle) {
              const b = addon.befehle.find((x) => x.id === id.replaceAll("_", "-"));
              const editor = new Editor("birne gelb\nApfel rot\nbirne gelb\nÄrmel blau");
              const vorher = editor.text;
              const text = await b.editorCallback(editor, { file: { basename: "Einkauf" } });
              ergebnis.befehle.push({ id, ok: !String(text).startsWith("Fehler: "), vorher, nachher: editor.text, text: String(text ?? "") });
            }
          } catch (fehler) {
            ergebnis.fehler = String(fehler.stack || fehler);
          }
          fs.writeFileSync(auftrag.aus, JSON.stringify(ergebnis));
          process.exit(0);
        })();

        """;
}
