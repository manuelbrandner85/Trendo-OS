using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Trendo.Core;

namespace Trendo.App;

/// <summary>CORE-05: 3D-Objekte aus Teilen bauen, ansehen und in Blender öffnen.</summary>
public partial class MainWindow
{
    public string Folder3D => WorkFolder("3D");
    public string? BlenderPath => ToolPath("blender") is { } p && File.Exists(p) ? p : (_opt.Isolated ? null : Cli.Find("blender"));
    public Func<string, Task<string>>? SceneAi { get; set; }
    public byte[]? CurrentPreview => _png3d;
    public Func<Task<string?>>? Pick3DFile { get; set; }

    private Scene3D _scene = new();
    private string? _selId;
    private string _view3d = "angle";
    /// <summary>T-0716: Rückgängig/Wiederholen (Strg+Z/Strg+Y, 100 Schritte, 150 Mio. Zeichen) als Deltas – unveränderte Teile werden zwischen den Schritten geteilt
    /// (vorher je Schritt die ganze Szene; Messung im Bericht T-0716). Wiederholen leert sich bei jeder neuen Änderung.</summary>
    private readonly Scene3D.History _undo3d = new();
    /// <summary>T-0691: ungespeicherte Änderungen; die automatische Sicherung (alle 20 s, beim Schließen) schreibt dann nach „wiederherstellen“.</summary>
    public bool Scene3DDirty { get; private set; }
    private List<Part3D>? _aiParts;
    private List<(Part3D Part, TextBox Sx, TextBox Sy, TextBox Sz, TextBox X, TextBox Y, TextBox Z)>? _aiFields;
    private string _importUnit = "auto";
    private byte[]? _png3d;
    private string _pngKey = "";
    private string? _previewError;
    private string? _last3dFile;
    private bool _ollamaChecked, _ollamaUp;

    private void InitW4Studio3D() => RegisterTab(KreativTabs, "3d", "3D", "CORE-05", Studio3DView, "blender", "3d", "modell", "stl", "gltf", "rendern");

    private Part3D? Selected => _selId is null ? null : _scene.Parts.FirstOrDefault(p => p.Id == _selId);

    private Control Studio3DView()
    {
        if (!_ollamaChecked && SceneAi is null && _deps.OllamaUp is { } probe)
        {
            _ollamaChecked = true;
            _ = Task.Run(async () =>
            {
                var up = false;
                try { up = await probe(); } catch { up = false; }
                if (!up) return;
                _ui.Post(() => { _ollamaUp = true; if (CurrentView == "3d") Show("3d"); });
            });
        }
        var aiOn = SceneAi is not null || _ollamaUp;
        try { _png3d = PreviewBytes(); _previewError = null; }
        catch (Exception ex) { _png3d = null; _previewError = "Vorschau nicht möglich: " + Trendo.Core.FriendlyError.Say(ex); }

        var objName = new TextBox { Name = "3d-name", Text = _scene.Name, Width = 200 };
        var header = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                BlenderRow(),
                FileBlock(objName),
            },
        };
        // T-0708 (V-14): Speichern · Rückgängig · Wiederholen · Exportieren links oben, in jeder Bedienstufe sichtbar
        var exp3d = Act("3d-export", "Exportieren", () => { });
        var em3d = new ContextMenu();
        foreach (var (n, h, go) in new (string, string, Action)[] { ("3d-x-obj", "Als OBJ", () => ExportNative(objName, ".obj")), ("3d-x-stl", "Als STL", () => ExportNative(objName, ".stl")), ("3d-x-glb", "Als GLB", () => ExportNative(objName, ".glb")),
            ("3d-x-gltf", "Als glTF", () => ExportNative(objName, ".gltf")), ("3d-x-fbx", "Als FBX", () => ExportFbx(objName)), ("3d-x-blend", "Als Blender-Datei", () => _ = ExportWithBlender(objName, ".blend")) })
        { var mi = new MenuItem { Name = n, Header = h }; mi.Click += (_, _) => go(); em3d.Items.Add(mi); }
        exp3d.ContextMenu = em3d; exp3d.Click += (_, _) => em3d.Open(exp3d);
        // ohne zusätzliche Zeile (die 3D-Fläche darf nicht kleiner werden): in „Einfach“ teilt sich die Gruppe die Zeile mit der Eingabe (Simplify3D),
        // sonst steht sie am Anfang der Dateizeile (Datei öffnen, Als OBJ …)
        var docActions3d = DocActions(Act("3d-save", "Speichern", () => SaveScene(objName)), Act("3d-undo", "Rückgängig", UndoScene), Act("3d-redo", "Wiederholen", RedoScene), exp3d);
        if (IsSimple) header.Children.Insert(0, new Grid { Name = Head3DRow, ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { docActions3d } });
        else if (header.Children.OfType<Border>().FirstOrDefault(b => b.Name == "3d-drop") is { Child: StackPanel { Children: [WrapPanel fileRow, ..] } }) fileRow.Children.Insert(0, docActions3d);
        else header.Children.Insert(0, docActions3d);
        // Masterprompt 131: links Teile und Objekt, Mitte die 3D-Arbeitsfläche, rechts die Werte des gewählten Teils und Werkzeuge
        Control Side(string name, params Control[] cards)
        {
            var sp = new StackPanel { Spacing = 8 }; foreach (var c in cards) sp.Children.Add(c);
            return new ScrollViewer { Name = name, Content = sp, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }
        var left = Side("3d-left",
            Card(new StackPanel { Spacing = 8, Children = {
                H("Objekt", 14),
                new WrapPanel { Children = { Labeled("Name", objName), Act("3d-new", "Neues Objekt", () => NewScene(objName)) } }, // T-0708: Speichern/Rückgängig/Wiederholen stehen jetzt links oben (V-14)
                H("Szene", 14), SceneTree(objName) } }),
            PrintAndModelsCard(objName),
            Card(SavedBlock()),
            Card(EngineExportCard(objName)), // Paket 01 S2-17: in der Seitenleiste, damit die 3D-Fläche oben bleibt
            Card(F3dCard()), // Alle Studios, Runde 1: Vorschaubilder jeder 3D-Datei (f3d)
            Card(AssimpCard())); // Alle Studios, Runde 1: 3D-Dateien umwandeln (assimp, eigener Prozess)
        var stepPanel = StepPanel3D();
        var partCard = Card(new StackPanel { Spacing = 8, Children = { H(Selected is { } sp0 ? "Teil: " + sp0.Name : "Neues Teil", 14), PartForm(objName) } });
        var right = Side("3d-editor-scroll",
            Card(new StackPanel { Spacing = 4, Children = { H("Arbeitsschritte", 13), StepsBar3D() } }),
            MeshEditCard(), // T-0691: Netz bearbeiten (nur im Bearbeitungsmodus sichtbar)
            stepPanel is null ? partCard : Card(stepPanel),
            stepPanel is null ? new Border() : partCard,
            BuildPromptBar("CORE-05"),
            Card(AiBlock(aiOn, objName)),
            Card(KreaturBlock())); // 0.9.47: Drache und andere komplexe Figuren über Blender
        var center = Card(Viewport3D()); center.Name = "3d-stage"; center.VerticalAlignment = VerticalAlignment.Stretch; center.Margin = new Thickness(8, 0);
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("250,*,330"), MinHeight = 0, VerticalAlignment = VerticalAlignment.Stretch };
        split.Children.Add(left); Grid.SetColumn(center, 1); split.Children.Add(center);
        Grid.SetColumn(right, 2); split.Children.Add(right);
        Simplify3D(header, left, right, objName);
        return WithRecovery("3d", Scene3DDirty, MinFill(FitKreativPage("3D-Modelle erstellen", header, split), _viewport3d!)); // T-0691: nach Absturz „Wiederherstellen“; T-0727: nie weniger als 200 px Ansicht sichtbar
    }

    private Control BlenderRow()
    {
        if (BlenderPath is null)
            return new WrapPanel
            {
                Children =
                {
                    P("Blender ist nicht installiert. Bauen, Ansehen und der Export als OBJ, STL und GLB gehen trotzdem.", SchriftFarbe("#FACC15")),
                    Act("3d-setup-blender", "Blender einrichten", () => _ = SetupBlender()),
                    Act("3d-open-blender", "In Blender öffnen", () => _ = AskBlender()),
                    Act("3d-folder", "Ordner zeigen", ShowFolder),
                },
            };
        var row = new WrapPanel
        {
            Children =
            {
                P("Blender ist bereit."),
                Act("3d-open-blender", "In Blender öffnen", () => _ = AskBlender(), true),
                Act("3d-folder", "Ordner zeigen", ShowFolder),
            },
        };
        if (_blenderLink is not null) row.Children.Add(BlenderStatusField()); // T-0785: verbunden / verbindet neu / getrennt mit Grund
        return row;
    }

    private Control PartsList(TextBox objName)
    {
        if (_scene.Parts.Count == 0) return P("Noch keine Teile. Unten einen Würfel, eine Kugel oder eine andere Form hinzufügen.");
        var list = new StackPanel { Spacing = 4 };
        for (var i = 0; i < _scene.Parts.Count; i++)
        {
            var part = _scene.Parts[i]; var id = part.Id; var n = i;
            var mark = part.Id == _selId ? "• " : "";
            list.Children.Add(new WrapPanel
            {
                Children =
                {
                    Act($"3d-sel-{n}", mark + part.Line(), () => { Keep(objName); _selId = id; Show("3d"); }),
                    Act($"3d-del-{n}", "Entfernen", () => DeletePart(objName, id)),
                },
            });
        }
        return list;
    }

    private Control PartForm(TextBox objName)
    {
        var sel = Selected;
        var labels = Scene3D.PartShapes.Select(s => s.Label).ToList();
        if (sel?.Shape == "mesh") labels.Add("Datei");
        var shapeIndex = 0;
        if (sel is not null)
        {
            var found = Array.FindIndex(Scene3D.PartShapes, s => s.Id == sel.Shape);
            shapeIndex = found >= 0 ? found : labels.Count - 1;
        }
        var shape = new ComboBox { Name = "3d-shape", ItemsSource = labels, SelectedIndex = shapeIndex, Width = 130 };
        var partName = new TextBox { Name = "3d-part-name", Text = sel?.Name ?? "Teil", Width = 140 };
        var colors = Scene3D.Colors.Select(c => c.Name).ToList();
        var colorIndex = 0;
        if (sel is not null)
        {
            var cf = Array.FindIndex(Scene3D.Colors, c => string.Equals(c.Hex, sel.Color, StringComparison.OrdinalIgnoreCase));
            colorIndex = cf >= 0 ? cf : 0;
        }
        var color = new ComboBox { Name = "3d-color", ItemsSource = colors, SelectedIndex = colorIndex, Width = 120 };
        var sx = NumBox("3d-sx", sel?.Sx ?? 10); var sy = NumBox("3d-sy", sel?.Sy ?? 10); var sz = NumBox("3d-sz", sel?.Sz ?? 10);
        var px = NumBox("3d-px", sel?.X ?? 0); var py = NumBox("3d-py", sel?.Y ?? 0); var pz = NumBox("3d-pz", sel?.Z ?? 0);
        var rx = NumBox("3d-rx", sel?.Rx ?? 0); var ry = NumBox("3d-ry", sel?.Ry ?? 0); var rz = NumBox("3d-rz", sel?.Rz ?? 0);
        var text = new TextBox { Name = "3d-text", Text = sel?.Text ?? "Trendo", Width = 180, IsVisible = shapeIndex == 6 };
        shape.SelectionChanged += (_, _) => text.IsVisible = shape.SelectedIndex == 6;
        var bevel = NumBox("3d-bevel-amt", 0.3);
        var dia = NumBox("3d-hole-dia", 3);
        var axis = new ComboBox { Name = "3d-hole-axis", ItemsSource = new[] { "X", "Y", "Z" }, SelectedIndex = 2, Width = 70 };
        var mirror = new ComboBox { Name = "3d-mirror-axis", ItemsSource = new[] { "X", "Y", "Z" }, SelectedIndex = 0, Width = 70 };
        var shell = NumBox("3d-shell-amt", 0.4);
        var form = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                P("Torus: Breite ist der Außendurchmesser, Tiefe die Ringdicke."),
                new WrapPanel { Children = { Labeled("Form", shape), Labeled("Name", partName), Labeled("Farbe", color) } },
                new WrapPanel { Children = { Labeled("Breite", sx), Labeled("Tiefe", sy), Labeled("Höhe", sz) } },
                new WrapPanel { Children = { Labeled("Position X", px), Labeled("Y", py), Labeled("Z", pz) } },
                new WrapPanel { Children = { Labeled("Drehung X", rx), Labeled("Y", ry), Labeled("Z", rz) } },
                Labeled("Schrift", text),
                new WrapPanel { Children = { Act("3d-add", "Hinzufügen", () => AddPart(objName, shape, partName, color, text, sx, sy, sz, px, py, pz, rx, ry, rz), true), Act("3d-apply", "Übernehmen", () => ApplyPart(objName, shape, partName, color, text, sx, sy, sz, px, py, pz, rx, ry, rz)) } },
                H("Werkzeug", 14),
                new WrapPanel { Children = { Labeled("Abrunden cm", bevel), Act("3d-bevel", "Kanten abrunden", () => Bevel(objName, bevel)) } },
                new WrapPanel { Children = { Labeled("Loch Ø cm", dia), Labeled("Achse", axis), Act("3d-hole", "Loch bohren", () => Hole(objName, dia, axis)) } },
                new WrapPanel { Children = { Act("3d-smooth", "Glätten", () => Smooth(objName)), Labeled("Spiegel", mirror), Act("3d-mirror", "Spiegeln", () => Mirror(objName, mirror)), Labeled("Wand cm", shell), Act("3d-shell", "Aushöhlen", () => Shell(objName, shell)) } },
            },
        };
        if (IsSimple && !_simple3dMore) foreach (var i in new[] { 0, 3, 4, 7, 8, 9, 10 }) form.Children[i].IsVisible = false; // Felder bleiben erhalten, Standardwerte gelten
        return form;
    }

    private Control AiBlock(bool aiOn, TextBox objName)
    {
        var sentence = new TextBox { Name = "3d-ai-text", Width = 420, Text = "" };
        var button = Act("3d-ai", "Teile vorschlagen", () => _ = Propose(objName, sentence));
        button.IsEnabled = aiOn;
        var box = new StackPanel { Spacing = 6, Children = { H("In einem Satz beschreiben", 14), sentence, button } };
        if (!aiOn)
        {
            // V-09 (T-0700): was fehlt, steht direkt am Knopf – mit „Jetzt einrichten“ (Zusatzprogramme, dort nach Zustimmung)
            box.Children.Remove(button);
            box.Children.Add(new WrapPanel { Children = { button, BlockerChip("3d-ai-blocker", new ProgramBlocker("Lokale KI fehlt", "Jetzt einrichten", () => Show("components"))) } });
            box.Children.Add(new TextBlock { Name = "3d-ai-reason", Text = IsSimple ? "„Teile vorschlagen“ braucht die lokale KI." : "Die lokale KI (Ollama) ist nicht verbunden. Deshalb ist „Teile vorschlagen“ aus.", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        }
        if (_aiParts is { Count: > 0 })
        {
            box.Children.Add(P("Vorschlag, noch nicht gebaut. Die Zahlen kannst du vorher ändern:", Text));
            _aiFields = [];
            for (var i = 0; i < _aiParts.Count; i++)
            {
                var p = _aiParts[i];
                var sx = NumBox("3d-prop-sx-" + i, p.Sx);
                var sy = NumBox("3d-prop-sy-" + i, p.Sy);
                var sz = NumBox("3d-prop-sz-" + i, p.Sz);
                var x = NumBox("3d-prop-x-" + i, p.X);
                var y = NumBox("3d-prop-y-" + i, p.Y);
                var z = NumBox("3d-prop-z-" + i, p.Z);
                _aiFields.Add((p, sx, sy, sz, x, y, z));
                box.Children.Add(P(p.Line(), Text));
                box.Children.Add(new WrapPanel { Children = { Labeled("Breite", sx), Labeled("Tiefe", sy), Labeled("Höhe", sz), Labeled("X", x), Labeled("Y", y), Labeled("Z", z) } });
            }
            box.Children.Add(new WrapPanel { Children = { Act("3d-ai-use", "Übernehmen", () => UseAi(objName), true), Act("3d-ai-drop", "Verwerfen", () => { _aiParts = null; _aiFields = null; Say("Vorschlag verworfen.", "3d"); }) } });
        }
        else _aiFields = null;
        return box;
    }

    private Control FileBlock(TextBox objName)
    {
        var unit = new ComboBox { Name = "3d-unit", ItemsSource = new[] { "Automatisch", "Millimeter", "Zentimeter" }, SelectedIndex = _importUnit switch { "mm" => 1, "cm" => 2, _ => 0 }, Width = 150 };
        ToolTip.SetTip(unit, "Maße im Studio sind Zentimeter, Z zeigt nach oben. Automatisch: STL als Millimeter, OBJ und FBX als Zentimeter, GLB als Meter. Ist Blender da, wird FBX darüber geschrieben. Sonst schreibt Trendo eine FBX-Datei selbst. Eine Datei kannst du auch hierher ziehen.");
        unit.SelectionChanged += (_, _) => _importUnit = unit.SelectedIndex switch { 1 => "mm", 2 => "cm", _ => "auto" };
        var drop = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new WrapPanel
                {
                    Children =
                    {
                        Labeled("Maße in der Datei", unit),
                        Act("3d-open-file", "Datei öffnen …", () => _ = Browse(objName)),
                        Act("3d-export-obj", "Als OBJ", () => ExportNative(objName, ".obj")),
                        Act("3d-export-stl", "Als STL", () => ExportNative(objName, ".stl")),
                        Act("3d-export-glb", "Als GLB", () => ExportNative(objName, ".glb")),
                        Act("3d-export-gltf", "Als glTF", () => ExportNative(objName, ".gltf")),
                        Act("3d-export-fbx", "Als FBX", () => ExportFbx(objName)),
                        Act("3d-export-blend", "Als Blender-Datei", () => _ = ExportWithBlender(objName, ".blend")),
                    },
                },
            },
        };
        if (_last3dFile is { } last && File.Exists(last))
            drop.Children.Add(new TextBlock { Name = "3d-marked", Text = "Zuletzt gespeichert: " + Path.GetFileName(last), Foreground = Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var host = new Border { Name = "3d-drop", Child = drop, Background = Brushes.Transparent, MinHeight = 40 };
        DragDrop.SetAllowDrop(host, true);
        host.AddHandler(DragDrop.DragOverEvent, (_, e) => { e.DragEffects = DragDropEffects.Copy; e.Handled = true; });
        host.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            Keep(objName);
            var files = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).Where(p => !string.IsNullOrEmpty(p)).ToList() ?? [];
            if (files.Count == 0) { Say("Diese Angabe ist keine Datei.", "3d"); return; }
            foreach (var f in files) _ = ImportPath(f!);
            e.Handled = true;
        });
        return host;
    }

    private Control SavedBlock()
    {
        var box = new StackPanel { Spacing = 4, Children = { H("Gespeicherte Objekte", 14) } };
        var any = false;
        foreach (var p in _core.Projects.List())
        {
            var file = Path.Combine(_core.Projects.ProjectFilesRoot(p.Id), "3d", "szene.json");
            if (!File.Exists(file)) continue;
            any = true;
            var id = p.Id;
            box.Children.Add(new WrapPanel { Children = { P(p.Name, Text), Act("3d-proj-" + id, "Öffnen", () => Open3DProject(id)) } });
        }
        if (!any) box.Children.Add(P("Noch nichts gespeichert. „Speichern“ legt das Objekt im Projektregister ab."));
        return box;
    }

    private void AddPart(TextBox objName, ComboBox shape, TextBox partName, ComboBox color, TextBox text, TextBox sx, TextBox sy, TextBox sz, TextBox px, TextBox py, TextBox pz, TextBox rx, TextBox ry, TextBox rz)
    {
        Keep(objName);
        if (!TryRead(shape, partName, color, text, sx, sy, sz, px, py, pz, rx, ry, rz, out var draft, out var err)) { Say(err, "3d"); return; }
        if (draft.Shape == "mesh") { Say("Eine Datei fügst du über „Datei öffnen …“ hinzu.", "3d"); return; }
        Push();
        _scene.Parts.Add(draft);
        _selId = draft.Id;
        Say($"{draft.Name} ist dabei.", "3d");
    }

    private void ApplyPart(TextBox objName, ComboBox shape, TextBox partName, ComboBox color, TextBox text, TextBox sx, TextBox sy, TextBox sz, TextBox px, TextBox py, TextBox pz, TextBox rx, TextBox ry, TextBox rz)
    {
        Keep(objName);
        var p = Selected;
        if (p is null) { Say("Wähle zuerst ein Teil in der Liste.", "3d"); return; }
        if (!TryRead(shape, partName, color, text, sx, sy, sz, px, py, pz, rx, ry, rz, out var draft, out var err)) { Say(err, "3d"); return; }
        Push();
        p.Name = draft.Name; p.Sx = draft.Sx; p.Sy = draft.Sy; p.Sz = draft.Sz;
        p.X = draft.X; p.Y = draft.Y; p.Z = draft.Z; p.Rx = draft.Rx; p.Ry = draft.Ry; p.Rz = draft.Rz;
        p.Color = draft.Color; p.Text = draft.Text;
        if (draft.Shape != "mesh") { p.Shape = draft.Shape; p.Positions = null; p.Indices = null; }
        Say($"{p.Name} geändert.", "3d");
    }

    private bool TryRead(ComboBox shape, TextBox partName, ComboBox color, TextBox text, TextBox sx, TextBox sy, TextBox sz, TextBox px, TextBox py, TextBox pz, TextBox rx, TextBox ry, TextBox rz, out Part3D part, out string error)
    {
        part = new Part3D(); error = "";
        var w = Read(sx.Text); var d = Read(sy.Text); var h = Read(sz.Text);
        if (double.IsNaN(w) || double.IsNaN(d) || double.IsNaN(h) || w <= 0 || d <= 0 || h <= 0) { error = "Breite, Tiefe und Höhe müssen Zahlen größer als 0 sein."; return false; }
        var id = ShapeId(shape.SelectedIndex);
        part.Shape = id;
        part.Name = string.IsNullOrWhiteSpace(partName.Text) ? Scene3D.ShapeLabel(id) : partName.Text.Trim();
        part.Sx = w; part.Sy = d; part.Sz = h;
        part.X = Or0(px.Text); part.Y = Or0(py.Text); part.Z = Or0(pz.Text);
        part.Rx = Or0(rx.Text); part.Ry = Or0(ry.Text); part.Rz = Or0(rz.Text);
        part.Color = Scene3D.Colors[Math.Clamp(color.SelectedIndex, 0, Scene3D.Colors.Length - 1)].Hex;
        part.Text = text.Text ?? "";
        return true;
    }

    private static string ShapeId(int index) => index >= 0 && index < Scene3D.PartShapes.Length ? Scene3D.PartShapes[index].Id : "mesh";

    private void DeletePart(TextBox objName, string id)
    {
        Keep(objName);
        var p = _scene.Parts.FirstOrDefault(x => x.Id == id);
        if (p is null) { Say("Das Teil gibt es nicht mehr.", "3d"); return; }
        Push();
        _scene.Parts.Remove(p);
        if (_selId == id) _selId = _scene.Parts.LastOrDefault()?.Id;
        Say($"{p.Name} entfernt.", "3d");
    }

    private void Bevel(TextBox objName, TextBox amt) => Edit(objName, p =>
    {
        var n = Read(amt.Text);
        if (double.IsNaN(n) || n <= 0) return "Die Abrundung muss größer als 0 sein.";
        p.Ops.Add(new PartOp { Kind = "bevel", Amount = n });
        return $"Kanten von {p.Name} um {Part3D.Num(n)} cm gerundet.";
    });

    private void Hole(TextBox objName, TextBox dia, ComboBox axis) => Edit(objName, p =>
    {
        var n = Read(dia.Text);
        if (double.IsNaN(n) || n <= 0) return "Der Durchmesser muss größer als 0 sein.";
        var ax = axis.SelectedIndex switch { 0 => "x", 1 => "y", _ => "z" };
        p.Ops.Add(new PartOp { Kind = "hole", Diameter = n, Axis = ax });
        return $"Loch mit {Part3D.Num(n)} cm Durchmesser durch {p.Name}.";
    });

    private void Smooth(TextBox objName) => Edit(objName, p => { p.Ops.Add(new PartOp { Kind = "smooth", Amount = 1 }); return $"{p.Name} geglättet."; });

    private void Mirror(TextBox objName, ComboBox axis) => Edit(objName, p =>
    {
        var ax = axis.SelectedIndex switch { 1 => "y", 2 => "z", _ => "x" };
        p.Ops.Add(new PartOp { Kind = "mirror", Axis = ax });
        return $"{p.Name} über die {ax.ToUpperInvariant()}-Achse gespiegelt.";
    });

    private void Shell(TextBox objName, TextBox amt) => Edit(objName, p =>
    {
        var n = Read(amt.Text);
        if (double.IsNaN(n) || n <= 0) return "Die Wandstärke muss größer als 0 sein.";
        p.Ops.Add(new PartOp { Kind = "shell", Amount = n });
        return $"{p.Name} ausgehöhlt, Wand {Part3D.Num(n)} cm.";
    });

    private void Edit(TextBox objName, Func<Part3D, string> change)
    {
        Keep(objName);
        var p = Selected;
        if (p is null) { Say("Wähle zuerst ein Teil in der Liste.", "3d"); return; }
        Push();
        var msg = change(p);
        if (msg.StartsWith("Die ", StringComparison.Ordinal) || msg.StartsWith("Der ", StringComparison.Ordinal)) { UndoSceneSilent(); Say(msg, "3d"); return; }
        Say(msg, "3d");
    }

    private void UndoSceneSilent()
    {
        if (_undo3d.Drop() is { } s) _scene = s;
    }

    private void SaveScene(TextBox objName)
    {
        Keep(objName);
        if (_scene.Parts.Count == 0) { Say("Noch nichts zu speichern. Füge zuerst ein Teil hinzu.", "3d"); return; }
        var id = string.IsNullOrWhiteSpace(_scene.ProjectId) ? Scene3D.Slug(_scene.Name) : _scene.ProjectId!;
        try
        {
            if (_core.Projects.List().All(p => p.Id != id)) _core.Projects.Create(id, _scene.Name);
            _scene.ProjectId = id;
            // T-0691: absturzsicher (Zwischendatei, dann austauschen) – ein Abbruch beim Speichern hinterlässt nie eine halbe Szene
            _scene.SaveTo(Path.Combine(_core.Projects.ProjectFilesRoot(id), "3d", "szene.json"));
            _core.Audit.Append("user", "file.write", $"{id}:3d/szene.json");
            var mesh = Mesh3D.FromScene(_scene);
            if (mesh.Triangles > 0)
            {
                var tmp = Path.Combine(Path.GetTempPath(), "trendo-3d-obj-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                try
                {
                    var obj = Path.Combine(tmp, "modell.obj");
                    Mesh3D.WriteObj(mesh, obj);
                    _core.Projects.WriteFile(id, "3d/modell.obj", File.ReadAllText(obj));
                    var mtl = Path.ChangeExtension(obj, ".mtl");
                    if (File.Exists(mtl)) _core.Projects.WriteFile(id, "3d/modell.mtl", File.ReadAllText(mtl));
                }
                finally { try { Directory.Delete(tmp, true); } catch { } }
            }
        }
        catch (Exception ex) { Say("Speichern nicht möglich: " + Trendo.Core.FriendlyError.Say(ex), "3d"); return; }
        Scene3DDirty = false; OfficeSaved("3d");
        Say($"Gespeichert im Projekt „{_scene.Name}“. Du findest es unter Projekte.", "3d");
    }

    public void Open3DProject(string id)
    {
        try
        {
            _scene = Scene3D.FromJson(_core.Projects.ReadFile(id, "3d/szene.json"));
            _sceneEpoch++;
            _scene.ProjectId = id;
            _selId = _scene.Parts.FirstOrDefault()?.Id;
            _undo3d.Clear(); Scene3DDirty = false; MeshEditReset();
            _aiParts = null;
            _pngKey = "";
            Say($"Projekt „{_scene.Name}“ geöffnet.", "3d");
        }
        catch (Exception ex) { Say("Das Projekt lässt sich nicht öffnen: " + Trendo.Core.FriendlyError.Say(ex), "3d"); }
    }

    private void NewScene(TextBox objName)
    {
        Keep(objName);
        if (_scene.Parts.Count > 0) Push();
        _scene = new Scene3D();
        _sceneEpoch++;
        _selId = null; Scene3DDirty = false; MeshEditReset();
        _aiParts = null;
        _pngKey = "";
        Say("Neues Objekt. Gespeicherte Projekte bleiben erhalten.", "3d");
    }

    public void UndoScene()
    {
        if (_undo3d.Undo(_scene) is not { } s) { Say("Nichts zum Rückgängigmachen.", "3d"); return; }
        _scene = s;
        AfterSwap3D();
        Say("Rückgängig.", "3d");
    }

    /// <summary>T-0691: zuletzt Rückgängiggemachtes wiederholen.</summary>
    public void RedoScene()
    {
        if (_undo3d.Redo(_scene) is not { } s) { Say("Nichts zum Wiederholen.", "3d"); return; }
        _scene = s;
        AfterSwap3D();
        Say("Wiederholt.", "3d");
    }

    void AfterSwap3D()
    {
        if (_selId is null || _scene.Parts.All(p => p.Id != _selId)) _selId = _scene.Parts.LastOrDefault()?.Id;
        Scene3DDirty = true; _pngKey = ""; MeshEditAfterSwap();
    }

    private void SetView(string view, string msg) { _view3d = view; Say(msg, "3d"); }

    private async Task Propose(TextBox objName, TextBox sentence)
    {
        Keep(objName);
        var text = sentence.Text?.Trim() ?? "";
        if (text.Length < 3) { Say("Schreib einen Satz, zum Beispiel: ein Tisch, 120 mal 80 cm, mit vier Beinen.", "3d"); return; }
        Say("Die KI liest den Satz …", "3d");
        string raw;
        try { using var kiLabel = Trendo.Core.KiActivityHub.Label("3D-Szene planen"); raw = SceneAi is { } local ? await local(text) : await _ollama.ChatAsync(KiModelName, ScenePlan.Prompt(text)); }
        catch (Exception ex) { _aiParts = null; Say("Die lokale KI antwortet nicht: " + Trendo.Core.FriendlyError.Say(ex), "3d"); return; }
        if (!ScenePlan.TryRead(raw, out var parts, out var err)) { _aiParts = null; Say(err, "3d"); return; }
        _aiParts = parts;
        Say("So würde ich das bauen. Schau die Liste an, dann übernimm oder verwirf sie.", "3d");
    }

    private void UseAi(TextBox objName)
    {
        Keep(objName);
        if (_aiParts is not { Count: > 0 }) { Say("Es liegt kein Vorschlag da.", "3d"); return; }
        if (_aiFields is { Count: > 0 })
        {
            foreach (var e in _aiFields)
            {
                var sx = Read(e.Sx.Text); var sy = Read(e.Sy.Text); var sz = Read(e.Sz.Text);
                if (double.IsNaN(sx) || double.IsNaN(sy) || double.IsNaN(sz) || sx <= 0 || sy <= 0 || sz <= 0)
                { Say("Im Vorschlag müssen Breite, Tiefe und Höhe größer als 0 sein.", "3d"); return; }
                e.Part.Sx = sx; e.Part.Sy = sy; e.Part.Sz = sz;
                e.Part.X = Or0(e.X.Text); e.Part.Y = Or0(e.Y.Text); e.Part.Z = Or0(e.Z.Text);
            }
        }
        Push();
        _scene.Parts.AddRange(_aiParts);
        _selId = _aiParts[^1].Id;
        var n = _aiParts.Count;
        _aiParts = null;
        _aiFields = null;
        Say($"{n} Teile übernommen. Du kannst sie noch ändern.", "3d");
    }

    private async Task Browse(TextBox objName)
    {
        Keep(objName);
        string? path = null;
        if (Pick3DFile is { } pick) path = await pick();
        else
        {
            try
            {
                var files = await PickOpenFiles(new FilePickerOpenOptions
                {
                    Title = "3D-Datei öffnen",
                    AllowMultiple = true,
                    FileTypeFilter = [new FilePickerFileType("3D-Datei") { Patterns = ["*.obj", "*.stl", "*.glb", "*.gltf", "*.fbx", "*.blend"] }],
                });
                var picked = files.Select(f => f.TryGetLocalPath()).Where(p => !string.IsNullOrWhiteSpace(p)).Cast<string>().ToList();
                if (picked.Count == 0) { Say("Keine Datei gewählt.", "3d"); return; }
                foreach (var p in picked) _ = ImportPath(p);
                return;
            }
            catch (Exception ex) { Say("Die Dateiauswahl geht hier nicht: " + Trendo.Core.FriendlyError.Say(ex), "3d"); return; }
        }
        if (string.IsNullOrWhiteSpace(path)) { Say("Keine Datei gewählt.", "3d"); return; }
        _ = ImportPath(path);
    }

    public void Import3DFile(string path) => _ = ImportPath(path);
    /// <summary>T-0691: Import abwarten (Tests, Ziehen und Ablegen).</summary>
    public Task Import3DFileAsync(string path) => ImportPath(path);
    public int Undo3DCount => _undo3d.Count;
    public int Redo3DCount => _undo3d.RedoCount;
    /// <summary>T-0716: Zeichen, die das Rückgängig gerade wirklich belegt (für Tests und die Messung).</summary>
    public long Undo3DChars => _undo3d.Chars;
    public Scene3D Studio3DScene => _scene;

    /// <summary>Ab dieser Größe liest Trendo im Hintergrund, damit die Oberfläche bedienbar bleibt. Kleinere Dateien sind sofort da.</summary>
    const long ImportInBackgroundBytes = 32L * 1024 * 1024;

    private Task ImportPath(string path, string? displayName = null)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (!File.Exists(path)) { Say("Die Datei gibt es nicht.", "3d"); return Task.CompletedTask; }
        if (ext == ".blend" || (ext == ".fbx" && Mesh3D.IsBinaryFbx(path))) return ImportViaBlender(path);
        if (ext is not ".obj" and not ".stl" and not ".glb" and not ".gltf" and not ".fbx") { Say("Trendo öffnet OBJ, STL, GLB, glTF und FBX. Blend geht über Blender.", "3d"); return Task.CompletedTask; }
        // Eine Warteschlange: Mehrere Dateien kommen in der gewählten Reihenfolge an, auch wenn eine davon im Hintergrund gelesen wird.
        // Ist nichts in Arbeit, läuft ein kleiner Import wie bisher sofort durch.
        // Projekt und Einheit gelten so, wie sie beim Auswählen der Datei waren – auch wenn sie in der Schlange warten muss.
        return _importTail = ImportAfter(_importTail, path, ext, displayName, new FileInfo(path).Length >= ImportInBackgroundBytes, _importUnit, _sceneEpoch);
    }

    private Task _importTail = Task.CompletedTask;
    /// <summary>Zählt Projektwechsel und neue Szenen (nicht Rückgängig): Ein Import, der danach fertig wird, gehört nicht mehr hierher.</summary>
    private int _sceneEpoch;

    private async Task ImportAfter(Task previous, string path, string ext, string? displayName, bool large, string unit, int epoch)
    {
        try { await previous; } catch { } // Fehler des vorigen Imports sind schon gemeldet
        try
        {
            List<Part3D> parts;
            if (large)
            {
                Say("Große Datei wird im Hintergrund gelesen …", "3d");
                parts = await Task.Run(() => Mesh3D.ImportParts(path, unit));
            }
            else parts = Mesh3D.ImportParts(path, unit);
            if (epoch != _sceneEpoch) { Say($"„{Path.GetFileName(path)}“ wurde nicht eingefügt: Inzwischen ist ein anderes Projekt oder eine neue Szene offen.", "3d"); return; }
            AddImported(parts, ext, displayName);
        }
        catch (Exception ex) { Say(ex.Message, "3d"); }
    }

    private void AddImported(List<Part3D> parts, string ext, string? displayName)
    {
        if (displayName is { Length: > 0 } label)
        {
            if (label.Length > 40) label = label[..40];
            foreach (var part in parts)
                if (part.Name.StartsWith("trendo-3d-import-", StringComparison.Ordinal)) part.Name = label;
        }
        Push();
        foreach (var part in parts) _scene.Parts.Add(part);
        _selId = parts[^1].Id;
        var tris = parts.Sum(p => p.Indices is null ? 0 : p.Indices.Length / 3);
        var names = parts.Count == 1 ? parts[0].Name : parts.Count + " Teile";
        Say($"Eingelesen: {names}, {tris} Dreiecke. {UnitNote(ext)}", "3d");
    }

    private string UnitNote(string ext)
    {
        if (ext is ".glb" or ".gltf") return "GLB von Metern nach Zentimeter.";
        var mm = _importUnit == "mm" || (_importUnit != "cm" && ext == ".stl");
        return ext switch
        {
            ".stl" => mm ? "STL von Millimetern nach Zentimeter." : "STL als Zentimeter gelesen.",
            ".fbx" => mm ? "FBX als Millimeter gelesen." : "FBX als Zentimeter gelesen.",
            _ => mm ? "Maße als Millimeter gelesen." : "Maße als Zentimeter gelesen.",
        };
    }

    private async Task ImportViaBlender(string path)
    {
        var bl = BlenderPath;
        if (bl is null) { await AskBlender(); return; }
        var tmp = Path.Combine(Path.GetTempPath(), "trendo-3d-import-" + Guid.NewGuid().ToString("N") + ".obj");
        try
        {
            var (r, obj) = Studio3D.Convert(bl, path, ".obj", tmp);
            if (!r.Ok || !File.Exists(obj)) { Say("Blender konnte die Datei nicht lesen: " + Short(r.Err.Length > 0 ? r.Err : r.Out), "3d"); return; }
            await ImportPath(obj, Path.GetFileNameWithoutExtension(path)); // erst danach darf die Zwischendatei weg
        }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            try { var mtl = Path.ChangeExtension(tmp, ".mtl"); if (File.Exists(mtl)) File.Delete(mtl); } catch { }
        }
    }

    private void ExportFbx(TextBox objName)
    {
        if (BlenderPath is not null) { _ = ExportWithBlender(objName, ".fbx"); return; }
        Keep(objName);
        if (_scene.Parts.Count == 0) { Say("Noch kein Teil. Füge zuerst eines hinzu.", "3d"); Toast("Noch kein Teil zum Exportieren – füge zuerst eines hinzu."); return; }
        try
        {
            var mesh = Mesh3D.FromScene(_scene);
            if (mesh.Triangles == 0) { Say("Das Objekt hat keine Fläche.", "3d"); return; }
            var path = Mesh3D.Unique(Path.Combine(Folder3D, DevStudio.SafeName(_scene.Name) + ".fbx"));
            Mesh3D.WriteFbx(mesh, path);
            _last3dFile = path;
            Say($"Gespeichert: {Path.GetFileName(path)}. FBX in Zentimetern, ohne Blender.", "3d");
        }
        catch (Exception ex) { Say("Export nicht möglich: " + Trendo.Core.FriendlyError.Say(ex), "3d"); }
    }

    private void ExportNative(TextBox objName, string ext)
    {
        Keep(objName);
        if (_scene.Parts.Count == 0) { Say("Noch kein Teil. Füge zuerst eines hinzu.", "3d"); Toast("Noch kein Teil zum Exportieren – füge zuerst eines hinzu."); return; }
        try
        {
            var mesh = Mesh3D.FromScene(_scene);
            if (mesh.Triangles == 0) { Say("Das Objekt hat keine Fläche.", "3d"); return; }
            var path = Mesh3D.Unique(Path.Combine(Folder3D, DevStudio.SafeName(_scene.Name) + ext));
            if (ext == ".stl") Mesh3D.WriteStl(mesh, path);
            else if (ext == ".glb") Mesh3D.WriteGlb(mesh, path);
            else if (ext == ".gltf") Mesh3D.WriteGltf(mesh, path);
            else Mesh3D.WriteObj(mesh, path);
            _last3dFile = path;
            var hint = ext switch { ".stl" => "Maße in Millimetern.", ".glb" or ".gltf" => "Maße in Metern.", _ => "Maße in Zentimetern." };
            Say($"Gespeichert: {Path.GetFileName(path)}. {hint}", "3d");
        }
        catch (Exception ex) { Say("Export nicht möglich: " + Trendo.Core.FriendlyError.Say(ex), "3d"); }
    }

    private async Task ExportWithBlender(TextBox objName, string ext)
    {
        Keep(objName);
        if (_scene.Parts.Count == 0) { Say("Noch kein Teil. Füge zuerst eines hinzu.", "3d"); Toast("Noch kein Teil zum Exportieren – füge zuerst eines hinzu."); return; }
        var bl = await ReadyBlender();
        if (bl is null) return;
        var spec = _scene.WriteBlenderSpec(Path.Combine(Folder3D, "blender"));
        var blend = Mesh3D.Unique(Path.Combine(Folder3D, DevStudio.SafeName(_scene.Name) + ".blend"));
        string? fbx = ext == ".fbx" ? Mesh3D.Unique(Path.Combine(Folder3D, DevStudio.SafeName(_scene.Name) + ".fbx")) : null;
        var (r, _) = Studio3D.ExportBlend(bl, spec, blend, fbx);
        var wanted = fbx ?? blend;
        if (!r.Ok || !File.Exists(wanted)) { Say("Blender konnte die Datei nicht schreiben: " + Short(r.Err.Length > 0 ? r.Err : r.Out), "3d"); return; }
        _last3dFile = wanted;
        Say($"Gespeichert: {Path.GetFileName(wanted)}.", "3d");
    }

    private async Task SetupBlender()
    {
        if (BlenderPath is { } have && File.Exists(have)) { Say("Blender ist schon eingerichtet.", "3d"); return; }
        var check = await _deps.CheckAsync(DependencyCatalog.Get("blender"));
        if (check.Ok && check.Path is { } found && File.Exists(found)) { Say("Blender ist schon eingerichtet.", "3d"); return; }
        _depStudio = "CORE-05";
        _depStudioTitle = "3D-Modelle erstellen";
        _depChecks = [check];
        _depReturn = "3d";
        _depLog.Text = "Blender fehlt. Trendo fragt einmal, bevor etwas installiert wird.";
        Show("studio-deps");
    }

    private async Task AskBlender()
    {
        if (_scene.Parts.Count == 0) { Say("Noch kein Objekt. Füge zuerst ein Teil hinzu.", "3d"); return; }
        var bl = await ReadyBlender();
        if (bl is null) return;
        var spec = _scene.WriteBlenderSpec(Path.Combine(Folder3D, "blender"));
        var blend = Mesh3D.Unique(Path.Combine(Folder3D, DevStudio.SafeName(_scene.Name) + ".blend"));
        var (r, _) = Studio3D.ExportBlend(bl, spec, blend);
        if (!r.Ok || !File.Exists(blend)) { Say("Blender konnte das Objekt nicht öffnen: " + Short(r.Err.Length > 0 ? r.Err : r.Out), "3d"); return; }
        _last3dFile = blend;
        if (BlenderLinkGet() is not null) // T-0785: verbundenes Blender weiternutzen bzw. sichtbar mit MCP-Brücke starten – kein zweites Blender
        {
            Say($"Blender öffnet {Path.GetFileName(blend)} …", "3d");
            var why = await BlenderShowFile(blend);
            Say(why is null ? $"Blender öffnet {Path.GetFileName(blend)} – verbunden, Claude kann darin weiterarbeiten." : why, "3d");
            return;
        }
        LaunchAs(bl, blend);
        Say($"Blender öffnet {Path.GetFileName(blend)}.", "3d");
    }

    private async Task<string?> ReadyBlender()
    {
        if (BlenderPath is { } have && File.Exists(have)) return have;
        var check = await _deps.CheckAsync(DependencyCatalog.Get("blender"));
        if (check.Ok && check.Path is { } found && File.Exists(found)) return found;
        _depStudio = "CORE-05";
        _depStudioTitle = "3D-Modelle erstellen";
        _depChecks = [check];
        _depReturn = "3d";
        _depLog.Text = "Blender fehlt. Trendo fragt einmal, bevor etwas installiert wird.";
        Show("studio-deps");
        return null;
    }

    private void ShowFolder()
    {
        var target = _last3dFile is { } f && File.Exists(f) ? Path.GetDirectoryName(f)! : Folder3D;
        if (_last3dFile is { } file && File.Exists(file)) { var (exe, args) = DesktopPlatform.RevealCommand(file); LaunchAs(exe, args); }
        else Launch(target);
        Say(_last3dFile is { } name && File.Exists(name) ? $"Ordner geöffnet, Datei: {Path.GetFileName(name)}." : "Ordner geöffnet.", "3d");
    }

    private byte[]? PreviewBytes()
    {
        // T-0727: Schlüssel ohne das ganze Netz als Text (Netz nur als SHA-256 je Teil, wie PartKey) – vorher lief bei jedem Seitenaufbau die ganze Szene durch ToJson
        var key = _view3d + "|" + System.Text.Json.JsonSerializer.Serialize(_scene, PartKeyJson) + string.Concat(_scene.Parts.Select(PartKey));
        if (key == _pngKey) return _png3d;
        _pngKey = key;
        _png3d = Mesh3D.RenderPng(_scene, _view3d, 480, 360);
        return _png3d;
    }

    private void Push()
    {
        _undo3d.Push(_scene); // T-0691/T-0716: bis 100 Schritte, höchstens 150 Mio. Zeichen – jetzt als Deltas (unveränderte Teile geteilt)
        Scene3DDirty = true;
        _pngKey = "";
    }

    private void Keep(TextBox name)
    {
        if (!string.IsNullOrWhiteSpace(name.Text)) _scene.Name = name.Text.Trim();
    }

    private static double Read(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return double.NaN;
        return double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : double.NaN;
    }

    private static double Or0(string? s) { var v = Read(s); return double.IsNaN(v) ? 0 : v; }

    private static TextBox NumBox(string name, double value) => new() { Name = name, Text = value.ToString("0.##", CultureInfo.GetCultureInfo("de-DE")), Width = 72 };

    private static StackPanel Labeled(string label, Control box) => new() { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 0, 12, 4), Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, box } };

}
