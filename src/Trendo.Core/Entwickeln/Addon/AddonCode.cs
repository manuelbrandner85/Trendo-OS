using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Addon;

/// <summary>T-0825a STUDIO-ADDON-01: macht aus dem Dokument die Dateien des Add-ons. Freie Texte stehen nur in maskierten Zeichenketten. Eigener Code liegt in eigenen Dateien, damit Zeilennummern stimmen.</summary>
public static class AddonCode
{
    static readonly JsonSerializerOptions J = new() { WriteIndented = true, NewLine = "\n" };
    static string S(double z) => z.ToString("0.#########", CultureInfo.InvariantCulture);
    static double Z(string t) => Addonbuch.Zahl(t, out var z) ? z : 0;
    static string Autor(AdBuch b) => b.Autor.Trim().Length == 0 ? "Unbekannt" : b.Autor.Trim();

    public static string Muster(string ziel) => ziel switch
    {
        "blender" => "import bpy\n\n\ndef ausfuehren(context, einstellung):\n    anzahl = len(context.selected_objects)\n    return f\"{anzahl} Objekte ausgewählt\"\n",
        "godot" => "@tool\nextends RefCounted\n\n\nfunc ausfuehren(editor: EditorPlugin, einstellung: Callable) -> String:\n\tvar knoten := EditorInterface.get_selection().get_selected_nodes()\n\treturn \"%d Knoten ausgewählt\" % knoten.size()\n",
        "vscode" => "module.exports = async (vscode, einstellung) => {\n  const editor = vscode.window.activeTextEditor;\n  return editor ? `${editor.document.lineCount} Zeilen` : \"Kein Text offen\";\n};\n",
        _ => "module.exports = async (app, editor, einstellung) => {\n  return `${editor.lineCount()} Zeilen`;\n};\n",
    };
    public static bool Einstieg(string ziel, string code) => ziel switch { "blender" => Regex.IsMatch(code, @"(?m)^def ausfuehren\s*\("), "godot" => Regex.IsMatch(code, @"(?m)^@tool\b") && Regex.IsMatch(code, @"(?m)^func ausfuehren\s*\("), _ => Regex.IsMatch(code, @"(?m)^\s*module\.exports\s*=") };

    /// <summary>Alle Dateien des Add-ons, Pfade ab dem Ordner des Add-ons.</summary>
    public static Dictionary<string, string> Dateien(AdBuch b)
    {
        if (Addonbuch.Struktur(b) is { } s) throw new InvalidDataException(s); if (Addonbuch.Pruefen(b).FirstOrDefault(x => x.Fehler) is { } f) throw new InvalidOperationException(f.Text);
        var d = b.Ziel switch { "blender" => Blender(b), "godot" => Godot(b), "vscode" => VsCode(b), _ => Obsidian(b) };
        if (b.Ziel != "obsidian") foreach (var x in b.Befehle.Where(x => x.Baustein == Addonbuch.Code)) d[$"eigen_{x.Id}{Addonbuch.Ziel(b).Endung}"] = EwText.Heil(x.Code).ReplaceLineEndings("\n").TrimEnd() + "\n";
        d["README.md"] = Readme(b); d["LICENSE.txt"] = Lizenz(b); return d;
    }
    static string Readme(AdBuch b)
    {
        var z = Addonbuch.Ziel(b); var s = new StringBuilder($"# {EwText.Markdown(b.Name)}\n\n{EwText.Markdown(b.Satz)}\n\nVersion {b.Version}, ab {z.Name} {b.Ab}{(b.Bis.Length > 0 ? $", nicht mehr ab {b.Bis}" : "")}. Von {EwText.Markdown(Autor(b))}.\n\n## Installieren\n\n{z.Einbau}\n\n## Befehle\n\n");
        foreach (var x in b.Befehle) s.Append($"- **{EwText.Markdown(x.Name)}**{(x.Taste.Length > 0 && b.Ziel != "obsidian" ? $" ({x.Taste})" : "")}{(Addonbuch.Baustein(b, x.Baustein) is { } v ? ": " + EwText.Markdown(v.Hilfe) : "")}\n"); if (b.Einstellungen.Count > 0) { s.Append("\n## Einstellungen\n\n"); foreach (var e in b.Einstellungen) s.Append($"- {EwText.Markdown(e.Name)}\n"); }
        return s.Append($"\nLizenz: {b.Lizenz}\n").ToString();
    }
    static string Lizenz(AdBuch b) => b.Lizenz == "MIT"
        ? $"MIT License\n\nCopyright (c) 2026 {EwText.Heil(Autor(b))}\n\nPermission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.\n"
        : $"Copyright (C) 2026 {EwText.Heil(Autor(b))}\n\nThis program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.\n\nThis program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.\n\nFull text: https://www.gnu.org/licenses/gpl-3.0.txt\n";

    /// <summary>Werte eines Bausteins als Quelltext: feste Zahl, fester Text oder Zugriff auf eine Einstellung.</summary>
    static string Werte(AdBuch b, AdBefehl x, Func<string, string> text, Func<string, string>? ersetzen = null) => string.Join(", ", Addonbuch.Baustein(b, x.Baustein)!.Felder.Select(f =>
    {
        var w = x.Werte.GetValueOrDefault(f.Id) ?? f.Vorgabe; var holen = Addonbuch.Aus(b, w) is { } e ? $"einstellung({text(e.Id)})" : null; return f.Typ switch { "ganz" => holen is null ? S(Z(w)) : $"int({holen})", "zahl" => holen ?? S(Z(w)), "wahl" => holen ?? text(w), _ => ersetzen is null ? text(w) : ersetzen(text(w)) };
    }));

    // ---------------- Blender ----------------

    const string BlenderKern = """


        def einstellung(name):
            return getattr(bpy.context.preferences.addons[__package__].preferences, "wert_" + name)


        def ersetze(text):
            for name in EINSTELLUNGEN:
                text = text.replace("{" + name + "}", str(einstellung(name)))
            return text


        def auswahl(context):
            objekte = sorted(context.selected_objects, key=lambda o: o.name)
            if not objekte:
                raise ValueError("Wähl zuerst mindestens ein Objekt aus.")
            return objekte


        def boden(context):
            objekte = [o for o in auswahl(context) if o.type in {"MESH", "CURVE", "SURFACE", "FONT", "META"}]
            for o in objekte:
                context.view_layer.update()
                unten = min((o.matrix_world @ Vector(ecke)).z for ecke in o.bound_box)
                o.matrix_world = Matrix.Translation((0, 0, -unten)) @ o.matrix_world
            return f"{len(objekte)} Objekte auf den Boden gestellt"


        def treppe(context, stufen, hoehe, tiefe, breite):
            if not 1 <= stufen <= 1000 or min(hoehe, tiefe, breite) <= 0:
                raise ValueError("Stufen und Maße müssen größer als 0 sein, höchstens 1000 Stufen.")
            profil = [(0.0, 0.0)]
            for i in range(stufen):
                profil += [(i * tiefe, (i + 1) * hoehe), ((i + 1) * tiefe, (i + 1) * hoehe)]
            profil.append((stufen * tiefe, 0.0))
            n = len(profil)
            punkte = [(x, y, z) for x in (0.0, breite) for y, z in profil]
            flaechen = [tuple(range(n)), tuple(reversed(range(n, 2 * n)))]
            flaechen += [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
            netz = bpy.data.meshes.new("Treppe")
            netz.from_pydata(punkte, [], flaechen)
            netz.validate()
            netz.update()
            objekt = bpy.data.objects.new("Treppe", netz)
            objekt.location = context.scene.cursor.location
            context.collection.objects.link(objekt)
            for o in context.selected_objects:
                o.select_set(False)
            objekt.select_set(True)
            context.view_layer.objects.active = objekt
            return f"Treppe mit {stufen} Stufen gebaut"


        def reihe(context, anzahl, abstand):
            original = context.active_object
            if original is None:
                raise ValueError("Wähl zuerst ein Objekt aus.")
            if not 1 <= anzahl <= 1000:
                raise ValueError("Möglich sind 1 bis 1000 Kopien.")
            schritt = original.dimensions.x + abstand
            for i in range(1, anzahl + 1):
                kopie = original.copy()
                (original.users_collection or (context.collection,))[0].objects.link(kopie)
                kopie.matrix_world = Matrix.Translation((schritt * i, 0, 0)) @ original.matrix_world
            return f"{anzahl} Kopien angelegt"


        def umbenennen(context, name):
            objekte = auswahl(context)
            for i, o in enumerate(objekte, 1):
                o.name = f"{name}_{i:02d}"
            return f"{len(objekte)} Objekte umbenannt"



        """;

    static Dictionary<string, string> Blender(AdBuch b)
    {
        Func<string, string> P = EwText.Python, T = EwText.Toml; var k = b.Kennung.ToUpperInvariant(); var eigen = b.Befehle.Where(x => x.Baustein == Addonbuch.Code).ToList(); static string W(bool x) => x ? "True" : "False";
        var m = $"schema_version = \"1.0.0\"\n\nid = {T(b.Kennung)}\nversion = {T(b.Version)}\nname = {T(b.Name)}\ntagline = {T(b.Satz.Trim())}\nmaintainer = {T(Autor(b))}\ntype = \"add-on\"\n{(b.Webseite.Length > 0 ? $"website = {T(b.Webseite)}\n" : "")}tags = [\"3D View\"]\nblender_version_min = {T(b.Ab)}\n{(b.Bis.Length > 0 ? $"blender_version_max = {T(b.Bis)}\n" : "")}license = [{T("SPDX:" + b.Lizenz)}]\n";
        var c = new StringBuilder("import bpy\nfrom bpy.props import BoolProperty, EnumProperty, FloatProperty, StringProperty\nfrom bpy.types import AddonPreferences, Operator, Panel\nfrom mathutils import Matrix, Vector\n"); if (eigen.Count > 0) c.Append("\nfrom . import " + string.Join(", ", eigen.Select(x => "eigen_" + x.Id)) + "\n"); c.Append(BlenderKern.ReplaceLineEndings("\n"));
        c.Append($"EINSTELLUNGEN = ({string.Concat(b.Einstellungen.Select(e => P(e.Id) + ", "))})\n\n\nclass {k}_einstellungen(AddonPreferences):\n    bl_idname = __package__\n\n");
        foreach (var e in b.Einstellungen) c.Append($"    wert_{e.Id}: " + e.Typ switch { "zahl" => $"FloatProperty(name={P(e.Name)}, default={S(Z(e.Wert))})", "schalter" => $"BoolProperty(name={P(e.Name)}, default={W(e.Wert == "ja")})", "wahl" => $"EnumProperty(name={P(e.Name)}, default={P(e.Wert)}, items=[{string.Join(", ", e.Wahl.Select(w => $"({P(w)}, {P(w)}, \"\")"))}])", _ => $"StringProperty(name={P(e.Name)}, default={P(e.Wert)})" } + "\n");
        c.Append("\n    def draw(self, context):\n        for name in EINSTELLUNGEN:\n            self.layout.prop(self, \"wert_\" + name)\n        if not EINSTELLUNGEN:\n            self.layout.label(text=\"Keine Einstellungen\")\n");
        foreach (var x in b.Befehle)
        {
            var ruf = x.Baustein == Addonbuch.Code ? $"eigen_{x.Id}.ausfuehren(context, einstellung)" : $"{x.Baustein}({string.Join(", ", new[] { "context", Werte(b, x, P, n => $"ersetze({n})") }.Where(t => t.Length > 0))})";
            c.Append($"\n\nclass {k}_OT_{x.Id}(Operator):\n    bl_idname = \"{b.Kennung}.befehl_{x.Id}\"\n    bl_label = {P(x.Name)}\n    bl_description = {P(Addonbuch.Baustein(b, x.Baustein)?.Hilfe.TrimEnd('.') ?? x.Name)}\n    bl_options = {{\"REGISTER\", \"UNDO\"}}\n\n    def execute(self, context):\n        try:\n            text = {ruf}\n        except (ValueError, RuntimeError) as fehler:\n            self.report({{\"ERROR\"}}, str(fehler))\n            return {{\"CANCELLED\"}}\n        self.report({{\"INFO\"}}, str(text or \"Fertig\"))\n        return {{\"FINISHED\"}}\n");
        }
        var kn = b.Befehle.Where(x => x.Knopf).ToList(); if (kn.Count > 0) c.Append($"\n\nclass {k}_PT_leiste(Panel):\n    bl_label = {P(b.Name)}\n    bl_space_type = \"VIEW_3D\"\n    bl_region_type = \"UI\"\n    bl_category = {P(b.Name)}\n\n    def draw(self, context):\n        spalte = self.layout.column(align=True)\n{string.Concat(kn.Select(x => $"        spalte.operator({k}_OT_{x.Id}.bl_idname)\n"))}");
        c.Append($"\n\nKLASSEN = (\n    {k}_einstellungen,\n{string.Concat(b.Befehle.Select(x => $"    {k}_OT_{x.Id},\n"))}{(kn.Count > 0 ? $"    {k}_PT_leiste,\n" : "")})\ntasten = []\n\n\ndef register():\n    for klasse in KLASSEN:\n        bpy.utils.register_class(klasse)\n    konfig = bpy.context.window_manager.keyconfigs.addon\n    if konfig is None:\n        return\n    karte = konfig.keymaps.new(name=\"3D View\", space_type=\"VIEW_3D\")\n");
        foreach (var x in b.Befehle.Where(x => x.Taste.Length > 0)) { var t = x.Taste.Split('+'); var z = t[^1]; if (z.Length == 1 && char.IsAsciiDigit(z[0])) z = new[] { "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE" }[z[0] - '0']; c.Append($"    tasten.append((karte, karte.keymap_items.new({k}_OT_{x.Id}.bl_idname, \"{z}\", \"PRESS\", ctrl={W(t.Contains("Strg"))}, alt={W(t.Contains("Alt"))}, shift={W(t.Contains("Umschalt"))})))\n"); }
        c.Append("\n\ndef unregister():\n    for karte, eintrag in tasten:\n        karte.keymap_items.remove(eintrag)\n    tasten.clear()\n    for klasse in reversed(KLASSEN):\n        bpy.utils.unregister_class(klasse)\n"); return new() { ["blender_manifest.toml"] = m, ["__init__.py"] = c.ToString() };
    }

    // ---------------- Godot ----------------

    const string GodotKern = """

        var dock: EditorDock
        var meldung: Label


        func _enter_tree() -> void:
        	for feld in VORGABEN:
        		if not ProjectSettings.has_setting(PFAD + feld):
        			ProjectSettings.set_setting(PFAD + feld, VORGABEN[feld])
        		ProjectSettings.set_initial_value(PFAD + feld, VORGABEN[feld])
        		ProjectSettings.set_as_basic(PFAD + feld, true)
        		if AUSWAHL.has(feld):
        			ProjectSettings.add_property_info({"name": PFAD + feld, "type": TYPE_STRING, "hint": PROPERTY_HINT_ENUM, "hint_string": AUSWAHL[feld]})
        	for id in BEFEHLE:
        		add_tool_menu_item(BEFEHLE[id], ausfuehren.bind(id))
        	if KNOEPFE.is_empty():
        		return
        	var spalte := VBoxContainer.new()
        	for id in KNOEPFE:
        		var knopf := Button.new()
        		knopf.text = BEFEHLE[id]
        		knopf.pressed.connect(ausfuehren.bind(id))
        		spalte.add_child(knopf)
        	meldung = Label.new()
        	meldung.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
        	spalte.add_child(meldung)
        	dock = EditorDock.new()
        	dock.title = TITEL
        	dock.default_slot = EditorDock.DOCK_SLOT_RIGHT_UL
        	dock.add_child(spalte)
        	add_dock(dock)


        func _exit_tree() -> void:
        	for id in BEFEHLE:
        		remove_tool_menu_item(BEFEHLE[id])
        	if dock:
        		remove_dock(dock)
        		dock.queue_free()
        		dock = null
        		meldung = null


        func _shortcut_input(event: InputEvent) -> void:
        	if event is InputEventKey and event.pressed and not event.echo and TASTEN.has(event.get_keycode_with_modifiers()):
        		get_viewport().set_input_as_handled()
        		ausfuehren(TASTEN[event.get_keycode_with_modifiers()])


        func einstellung(feld: String) -> Variant:
        	return ProjectSettings.get_setting(PFAD + feld, VORGABEN.get(feld))


        func ersetze(text: String) -> String:
        	for feld in VORGABEN:
        		text = text.replace("{" + feld + "}", str(einstellung(feld)))
        	return text


        func _auswahl() -> Array[Node]:
        	var alle: Array[Node] = []
        	for knoten in EditorInterface.get_selection().get_selected_nodes():
        		if knoten is Node2D or knoten is Node3D or knoten is Control:
        			alle.append(knoten)
        	return alle


        func _setze(titel: String, feld: String, werte: Dictionary) -> void:
        	var verlauf := get_undo_redo()
        	verlauf.create_action(titel)
        	for knoten in werte:
        		verlauf.add_do_property(knoten, feld, werte[knoten])
        		verlauf.add_undo_property(knoten, feld, knoten.get(feld))
        	verlauf.commit_action()


        func raster(schritt: float) -> String:
        	if schritt <= 0:
        		return "Die Rasterweite muss größer als 0 sein."
        	var werte := {}
        	for knoten in _auswahl():
        		if knoten is Node3D:
        			werte[knoten] = knoten.position.snapped(Vector3.ONE * schritt)
        		else:
        			werte[knoten] = knoten.position.snapped(Vector2.ONE * schritt)
        	if werte.is_empty():
        		return "Wähl zuerst Knoten in der Szene aus."
        	_setze("Am Raster ausrichten", "position", werte)
        	return "%d Knoten ausgerichtet" % werte.size()


        func reihe(abstand: float) -> String:
        	var knoten := _auswahl()
        	if knoten.size() < 2:
        		return "Wähl zuerst mindestens zwei Knoten aus."
        	var werte := {}
        	for i in knoten.size():
        		if (knoten[i] is Node3D) != (knoten[0] is Node3D):
        			return "Wähl entweder nur 2D- oder nur 3D-Knoten aus."
        		if knoten[0] is Node3D:
        			werte[knoten[i]] = knoten[0].position + Vector3.RIGHT * abstand * i
        		else:
        			werte[knoten[i]] = knoten[0].position + Vector2.RIGHT * abstand * i
        	_setze("In einer Reihe anordnen", "position", werte)
        	return "%d Knoten angeordnet" % werte.size()


        func umbenennen(neuer_name: String) -> String:
        	var werte := {}
        	for knoten in EditorInterface.get_selection().get_selected_nodes():
        		werte[knoten] = "%s_%02d" % [neuer_name.validate_node_name(), werte.size() + 1]
        	if werte.is_empty():
        		return "Wähl zuerst Knoten in der Szene aus."
        	_setze("Auswahl nummerieren", "name", werte)
        	return "%d Knoten umbenannt" % werte.size()


        func zaehlen() -> String:
        	var wurzel := EditorInterface.get_edited_scene_root()
        	if wurzel == null:
        		return "Öffne zuerst eine Szene."
        	var arten := {}
        	var offen: Array[Node] = [wurzel]
        	while not offen.is_empty():
        		var knoten: Node = offen.pop_back()
        		arten[knoten.get_class()] = arten.get(knoten.get_class(), 0) + 1
        		offen.append_array(knoten.get_children())
        	var teile: Array[String] = []
        	for art in arten:
        		teile.append("%d × %s" % [arten[art], art])
        	teile.sort()
        	return ", ".join(teile)


        func ausfuehren(id: String) -> String:
        	var text := ""
        	match id:

        """;

    static Dictionary<string, string> Godot(AdBuch b)
    {
        Func<string, string> G = EwText.Godot; static string Komma(double z) => S(z) is var t && t.Contains('.') ? t : t + ".0"; static string Taste(string t) { var l = t.Split('+'); return string.Join(" | ", l[..^1].Select(m => m switch { "Strg" => "KEY_MASK_CTRL", "Alt" => "KEY_MASK_ALT", _ => "KEY_MASK_SHIFT" }).Append("KEY_" + l[^1])); }
        var c = new StringBuilder($"@tool\nextends EditorPlugin\n\nconst TITEL := {G(b.Name)}\nconst PFAD := \"{b.Kennung}/\"\nconst VORGABEN := {{{string.Join(", ", b.Einstellungen.Select(e => $"{G(e.Id)}: {e.Typ switch { "zahl" => Komma(Z(e.Wert)), "schalter" => e.Wert == "ja" ? "true" : "false", _ => G(e.Wert) }}"))}}}\nconst AUSWAHL := {{{string.Join(", ", b.Einstellungen.Where(e => e.Typ == "wahl").Select(e => $"{G(e.Id)}: {G(string.Join(",", e.Wahl))}"))}}}\nconst BEFEHLE := {{{string.Join(", ", b.Befehle.Select(x => $"{G(x.Id)}: {G(x.Name)}"))}}}\nconst KNOEPFE := [{string.Join(", ", b.Befehle.Where(x => x.Knopf).Select(x => G(x.Id)))}]\nconst TASTEN := {{{string.Join(", ", b.Befehle.Where(x => x.Taste.Length > 0).Select(x => $"{Taste(x.Taste)}: {G(x.Id)}"))}}}\n");
        c.Append(GodotKern.ReplaceLineEndings("\n").TrimEnd('\n') + "\n");
        foreach (var x in b.Befehle) c.Append($"\t\t{G(x.Id)}:\n\t\t\ttext = " + (x.Baustein == Addonbuch.Code ? $"str(preload(\"eigen_{x.Id}.gd\").new().ausfuehren(self, einstellung))" : $"{x.Baustein}({Werte(b, x, G, n => $"ersetze({n})")})") + "\n");
        c.Append("\tif meldung:\n\t\tmeldung.text = text\n\tprint(text)\n\treturn text\n"); return new() { ["plugin.cfg"] = $"[plugin]\n\nname={G(b.Name)}\ndescription={G(b.Satz)}\nauthor={G(Autor(b))}\nversion={G(b.Version)}\nscript=\"plugin.gd\"\n", ["plugin.gd"] = c.ToString() };
    }

    // ---------------- VS Code und Obsidian ----------------

    /// <summary>Rechnet nur mit Text. VS Code und Obsidian nutzen dieselben Funktionen.</summary>
    const string Texte = """
        const zwei = (n) => String(n).padStart(2, "0");

        function ersetze(text, datei) {
          const jetzt = new Date();
          const werte = { datum: `${zwei(jetzt.getDate())}.${zwei(jetzt.getMonth() + 1)}.${jetzt.getFullYear()}`, uhrzeit: `${zwei(jetzt.getHours())}:${zwei(jetzt.getMinutes())}`, datei };
          return text.replace(/\{([a-z0-9_]+)\}/g, (ganz, name) => (name in VORGABEN ? String(einstellung(name)) : Object.hasOwn(werte, name) ? werte[name] : ganz));
        }

        const sortiere = (text) => {
          const ende = text.endsWith("\n") ? "\n" : "";
          const zeilen = (ende ? text.slice(0, -1) : text).split("\n");
          return [...new Set(zeilen)].sort((a, b) => a.localeCompare(b, "de")).join("\n") + ende;
        };

        const aufgaben = (text) => text.split("\n").map((z) => (z.trim() === "" || /^\s*- \[.\] /.test(z) ? z : z.replace(/^(\s*)(?:[-*] )?/, "$1- [ ] "))).join("\n");

        const schreibweise = (text, art) => (art === "GROSS" ? text.toLocaleUpperCase("de") : art === "klein" ? text.toLocaleLowerCase("de") : text.replace(/\p{L}+/gu, (w) => w[0].toLocaleUpperCase("de") + w.slice(1).toLocaleLowerCase("de")));

        const zaehle = (text) => `${(text.match(/[\p{L}\p{N}]+(?:['’-][\p{L}\p{N}]+)*/gu) || []).length} Wörter, ${[...text].length} Zeichen`;

        """;
    const string VsCodeKern = """

        function offen() {
          const editor = vscode.window.activeTextEditor;
          if (!editor) throw new Error("Öffne zuerst eine Textdatei.");
          return editor;
        }

        async function einfuegen(text) {
          const editor = offen();
          const neu = ersetze(text, path.basename(editor.document.fileName));
          await editor.edit((e) => editor.selections.forEach((s) => e.replace(s, neu)));
          return "Text eingefügt";
        }

        async function aendere(wie, zeilen) {
          const editor = offen();
          const s = editor.selection;
          if (s.isEmpty) throw new Error("Markiere zuerst Text.");
          const bereich = zeilen ? new vscode.Range(s.start.line, 0, s.end.line, editor.document.lineAt(s.end.line).text.length) : s;
          const neu = wie(editor.document.getText(bereich).replace(/\r\n/g, "\n"));
          await editor.edit((e) => e.replace(bereich, neu));
          return "Markierung geändert";
        }

        async function zaehlen() {
          const editor = offen();
          return zaehle(editor.document.getText(editor.selection.isEmpty ? undefined : editor.selection));
        }


        """;
    static string Vorgaben(AdBuch b) => $"const VORGABEN = Object.assign(Object.create(null), {{ {string.Join(", ", b.Einstellungen.Select(e => $"{EwText.Js(e.Id)}: {e.Typ switch { "zahl" => S(Z(e.Wert)), "schalter" => e.Wert == "ja" ? "true" : "false", _ => EwText.Js(e.Wert) }}"))} }});\n";
    static string JsRuf(AdBuch b, AdBefehl x) => x.Baustein switch { "einfuegen" => $"einfuegen({EwText.Js(x.Werte["text"])})", "sortieren" => "aendere(sortiere, true)", "aufgaben" => "aendere(aufgaben, true)", "schreibweise" => $"aendere((t) => schreibweise(t, {Werte(b, x, EwText.Js)}), false)", _ => "zaehlen()" };

    static Dictionary<string, string> VsCode(AdBuch b)
    {
        var eigen = Addonbuch.EigenerCode(b); static JsonArray A(IEnumerable<JsonNode> l) => new([.. l]); static string T(string t) => EwText.Heil(t);
        var c = new StringBuilder("\"use strict\";\n\nconst path = require(\"node:path\");\nconst vscode = require(\"vscode\");\n\n" + Vorgaben(b) + $"const einstellung = (name) => vscode.workspace.getConfiguration(\"{b.Kennung}\").get(name, VORGABEN[name]);\n\n" + Texte.ReplaceLineEndings("\n") + VsCodeKern.ReplaceLineEndings("\n"));
        c.Append($"const BEFEHLE = {{\n{string.Concat(b.Befehle.Select(x => $"  {EwText.Js(x.Id)}: () => {(x.Baustein == Addonbuch.Code ? $"require(\"./eigen_{x.Id}.js\")(vscode, einstellung)" : JsRuf(b, x))},\n"))}}};\n\nfunction activate(context) {{\n  for (const [id, los] of Object.entries(BEFEHLE)) {{\n    context.subscriptions.push(vscode.commands.registerCommand(\"{b.Kennung}.\" + id, async () => {{\n      try {{\n        const text = await los();\n        if (text) vscode.window.setStatusBarMessage(String(text), 6000);\n        return text;\n      }} catch (fehler) {{\n        vscode.window.showWarningMessage(String(fehler.message || fehler));\n        return \"Fehler: \" + (fehler.stack || fehler);\n      }}\n    }}));\n  }}\n}}\n\nmodule.exports = {{ activate, deactivate() {{}} }};\n");
        var trust = new JsonObject { ["supported"] = !eigen }; if (eigen) trust["description"] = "Enthält eigenen Code.";
        var p = new JsonObject { ["name"] = b.Kennung, ["displayName"] = T(b.Name), ["description"] = T(b.Satz), ["version"] = b.Version, ["publisher"] = Herausgeber(b), ["license"] = b.Lizenz, ["engines"] = new JsonObject { ["vscode"] = "^" + b.Ab }, ["categories"] = new JsonArray("Other"), ["main"] = "./extension.js", ["capabilities"] = new JsonObject { ["untrustedWorkspaces"] = trust, ["virtualWorkspaces"] = true } }; if (b.Webseite.Length > 0) p["homepage"] = b.Webseite;
        var con = new JsonObject { ["commands"] = A(b.Befehle.Select(x => new JsonObject { ["command"] = $"{b.Kennung}.{x.Id}", ["title"] = T(x.Name), ["category"] = T(b.Name) })) };
        if (b.Befehle.Any(x => x.Taste.Length > 0)) con["keybindings"] = A(b.Befehle.Where(x => x.Taste.Length > 0).Select(x => new JsonObject { ["command"] = $"{b.Kennung}.{x.Id}", ["key"] = x.Taste.ToLowerInvariant().Replace("strg", "ctrl").Replace("umschalt", "shift"), ["when"] = "editorTextFocus" }));
        if (b.Befehle.Any(x => x.Knopf)) con["menus"] = new JsonObject { ["editor/context"] = A(b.Befehle.Where(x => x.Knopf).Select(x => new JsonObject { ["command"] = $"{b.Kennung}.{x.Id}", ["group"] = "1_modification" })) };
        if (b.Einstellungen.Count > 0)
        {
            var e = new JsonObject(); foreach (var x in b.Einstellungen) { JsonNode w = x.Typ switch { "zahl" => Z(x.Wert), "schalter" => x.Wert == "ja", _ => T(x.Wert) }; var o = new JsonObject { ["type"] = x.Typ switch { "zahl" => "number", "schalter" => "boolean", _ => "string" }, ["default"] = w, ["description"] = T(x.Name) }; if (x.Typ == "wahl") o["enum"] = A(x.Wahl.Select(y => (JsonNode)T(y))); e[$"{b.Kennung}.{x.Id}"] = o; }
            con["configuration"] = new JsonObject { ["title"] = T(b.Name), ["properties"] = e };
        }
        p["contributes"] = con; return new() { ["package.json"] = p.ToJsonString(J) + "\n", ["extension.js"] = c.ToString() };
    }
    public static string Herausgeber(AdBuch b) => EwText.Kennung(Autor(b), '-', "autor");

    const string ObsidianKern = """

        function werkzeug(editor, datei) {
          const einfuegen = async (text) => {
            editor.replaceSelection(ersetze(text, datei));
            return "Text eingefügt";
          };
          const aendere = async (wie, zeilen) => {
            if (!editor.somethingSelected()) throw new Error("Markiere zuerst Text.");
            if (zeilen) {
              const von = editor.getCursor("from");
              const bis = editor.getCursor("to");
              editor.setSelection({ line: von.line, ch: 0 }, { line: bis.line, ch: editor.getLine(bis.line).length });
            }
            editor.replaceSelection(wie(editor.getSelection()));
            return "Markierung geändert";
          };
          const zaehlen = async () => zaehle(editor.somethingSelected() ? editor.getSelection() : editor.getValue());
          return { einfuegen, aendere, zaehlen };
        }

        class Einstellungen extends PluginSettingTab {
          constructor(app, plugin) {
            super(app, plugin);
            this.plugin = plugin;
          }
          display() {
            this.containerEl.empty();
            for (const f of FELDER) {
              const setze = async (wert) => {
                if (f.typ === "zahl" && !Number.isFinite(wert)) return;
                werte[f.id] = wert;
                await this.plugin.saveData(werte);
              };
              const zeile = new Setting(this.containerEl).setName(f.name);
              if (f.typ === "schalter") zeile.addToggle((t) => t.setValue(einstellung(f.id)).onChange(setze));
              else if (f.typ === "wahl") zeile.addDropdown((t) => t.addOptions(Object.fromEntries(f.wahl.map((w) => [w, w]))).setValue(einstellung(f.id)).onChange(setze));
              else zeile.addText((t) => t.setValue(String(einstellung(f.id))).onChange((w) => setze(f.typ === "zahl" ? Number(w.replace(",", ".")) : w)));
            }
          }
        }

        module.exports = class extends Plugin {
          async onload() {
            werte = Object.assign({}, await this.loadData());
            for (const b of BEFEHLE) {
              const start = async (editor, datei) => {
                try {
                  const text = await b.los(werkzeug(editor, datei), this.app, editor);
                  if (text) new Notice(String(text));
                  return text;
                } catch (fehler) {
                  new Notice(String(fehler.message || fehler));
                  return "Fehler: " + (fehler.stack || fehler);
                }
              };
              this.addCommand({ id: b.id, name: b.name, editorCallback: (editor, ansicht) => start(editor, ansicht.file ? ansicht.file.basename : "") });
              if (b.knopf) this.addRibbonIcon("wand", b.name, () => {
                const offen = this.app.workspace.activeEditor;
                if (offen && offen.editor) start(offen.editor, offen.file ? offen.file.basename : "");
                else new Notice("Öffne zuerst eine Notiz zum Bearbeiten.");
              });
            }
            if (FELDER.length > 0) this.addSettingTab(new Einstellungen(this.app, this));
          }
        };

        """;
    static Dictionary<string, string> Obsidian(AdBuch b)
    {
        Func<string, string> Q = EwText.Js; var c = new StringBuilder("\"use strict\";\n\nconst { Notice, Plugin, PluginSettingTab, Setting } = require(\"obsidian\");\n\n" + Vorgaben(b) + "let werte = {};\nconst einstellung = (name) => (Object.hasOwn(werte, name) ? werte[name] : VORGABEN[name]);\n\n" + Texte.ReplaceLineEndings("\n"));
        // Obsidian lädt nur main.js. Eigener Code steht deshalb hier, in einer eigenen Hülle
        foreach (var x in b.Befehle.Where(x => x.Baustein == Addonbuch.Code)) c.Append($"\nconst eigen_{x.Id} = (() => {{\nconst module = {{ exports: {{}} }};\n{EwText.Heil(x.Code).ReplaceLineEndings("\n").TrimEnd()}\nreturn module.exports;\n}})();\n");
        c.Append($"\nconst BEFEHLE = [\n{string.Concat(b.Befehle.Select(x => $"  {{ id: {Q(x.Id.Replace('_', '-'))}, name: {Q(x.Name)}, knopf: {(x.Knopf ? "true" : "false")}, los: ({{ einfuegen, aendere, zaehlen }}, app, editor) => {(x.Baustein == Addonbuch.Code ? $"eigen_{x.Id}(app, editor, einstellung)" : JsRuf(b, x))} }},\n"))}];\n\nconst FELDER = [\n{string.Concat(b.Einstellungen.Select(e => $"  {{ id: {Q(e.Id)}, name: {Q(e.Name)}, typ: {Q(e.Typ)}, wahl: [{string.Join(", ", e.Wahl.Select(Q))}] }},\n"))}];\n" + ObsidianKern.ReplaceLineEndings("\n"));
        var m = new JsonObject { ["id"] = b.Kennung, ["name"] = b.Name, ["version"] = b.Version, ["minAppVersion"] = b.Ab, ["description"] = EwText.Heil(b.Satz), ["author"] = EwText.Heil(Autor(b)), ["isDesktopOnly"] = false }; if (b.Webseite.Length > 0) m["authorUrl"] = b.Webseite;
        return new() { ["manifest.json"] = m.ToJsonString(J) + "\n", ["main.js"] = c.ToString(), ["versions.json"] = new JsonObject { [b.Version] = b.Ab }.ToJsonString(J) + "\n" };
    }

    // ---------------- Paket ----------------

    /// <summary>Fertig zum Installieren: Blender-ZIP, Godot-ZIP mit addons/, VSIX oder Ordner für Obsidian.</summary>
    public static byte[] Paket(AdBuch b)
    {
        var d = Dateien(b); if (b.Ziel == "blender") return EwDateien.Zip(d); if (b.Ziel == "godot") return EwDateien.Zip(d, "addons/" + b.Kennung); if (b.Ziel == "obsidian") return EwDateien.Zip(d, b.Kennung); Func<string, string> X = EwText.Xml;
        var v = new Dictionary<string, string>
        {
            ["[Content_Types].xml"] = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\".json\" ContentType=\"application/json\"/><Default Extension=\".js\" ContentType=\"application/javascript\"/><Default Extension=\".md\" ContentType=\"text/markdown\"/><Default Extension=\".txt\" ContentType=\"text/plain\"/><Default Extension=\".vsixmanifest\" ContentType=\"text/xml\"/></Types>\n",
            ["extension.vsixmanifest"] = $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<PackageManifest Version=\"2.0.0\" xmlns=\"http://schemas.microsoft.com/developer/vsx-schema/2011\">\n  <Metadata>\n    <Identity Language=\"en-US\" Id=\"{X(b.Kennung)}\" Version=\"{X(b.Version)}\" Publisher=\"{X(Herausgeber(b))}\"/>\n    <DisplayName>{X(b.Name)}</DisplayName>\n    <Description xml:space=\"preserve\">{X(b.Satz)}</Description>\n    <Categories>Other</Categories>\n    <Properties>\n      <Property Id=\"Microsoft.VisualStudio.Code.Engine\" Value=\"^{X(b.Ab)}\"/>\n    </Properties>\n    <License>extension/LICENSE.txt</License>\n  </Metadata>\n  <Installation>\n    <InstallationTarget Id=\"Microsoft.VisualStudio.Code\"/>\n  </Installation>\n  <Dependencies/>\n  <Assets>\n    <Asset Type=\"Microsoft.VisualStudio.Code.Manifest\" Path=\"extension/package.json\" Addressable=\"true\"/>\n    <Asset Type=\"Microsoft.VisualStudio.Services.Content.Details\" Path=\"extension/README.md\" Addressable=\"true\"/>\n  </Assets>\n</PackageManifest>\n",
        };
        foreach (var (n, t) in d) v["extension/" + n] = t; return EwDateien.Zip(v);
    }
}
