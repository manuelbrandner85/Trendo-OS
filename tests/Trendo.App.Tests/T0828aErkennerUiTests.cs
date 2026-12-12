using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Trendo.App;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0828a: Katalog-Erkennung der Arbeitsfläche. Programme melden ihre Fläche selbst (<see cref="IWorkSurface"/>, <see cref="WorkSurface.KindProperty"/>),
/// der Erkenner prüft in der Stufe „Professionell“ und misst Texteditoren nach dem Anordnen. Eigener Datenordner je Test (Ui.Open), erfundene Namen.</summary>
public class T0828aErkenner_Ui
{
    /// <summary>Die 14 Programme, die vor T-0828a trotz echter Fläche als „keine Arbeitsfläche“ galten (Prüfung T-0827, Gruppe A).</summary>
    public static readonly string[] GruppeA =
    [
        "kuenstler-programm", "comic-programm", "stammbaum-programm", "zeitleisten-programm", "tagesplaner-programm", "pod-programm", "kurse-programm",
        "text", "film-programm", "spiele-programm", "aufgaben", "posteingang", "podcast-programm", "pdf-werkstatt-programm",
    ];

    /// <summary>Bekannte Ausnahmen (Gruppen B/C der Prüfung T-0827): Diese Programme sind heute Formular oder Liste und haben noch keine eigene
    /// Arbeitsfläche. Ausbau V2/V3 geplant – bis dahin bleiben sie ehrlich rot und werden hier NICHT als erkannt gefälscht.
    /// Die PDF-Werkstatt gehört nur mit ihrer Startseite (ohne Datei) dazu; mit Dateien zeigt sie die Seitenübersicht (Gruppe A).</summary>
    public static readonly HashSet<string> Ausnahmen = new(StringComparer.OrdinalIgnoreCase)
    {
        "bewerbung-programm",           // Ausbau V2/V3 geplant
        "karten-programm",              // Ausbau V2/V3 geplant
        "vertraege-programm",           // Ausbau V2/V3 geplant
        "mathe-helfer-programm",        // Ausbau V2/V3 geplant
        "nachhilfe-programm",           // Ausbau V2/V3 geplant
        "naturwissenschaft-programm",   // Ausbau V2/V3 geplant
        "quiz-programm",                // Ausbau V2/V3 geplant
        "bild-ki-programm",             // Ausbau V2/V3 geplant
        "ki-trainieren-programm",       // Ausbau V2/V3 geplant
        "modelle-vergleichen-programm", // Ausbau V2/V3 geplant
        "quellen-programm",             // Ausbau V2/V3 geplant (Recherche mit Quellen)
        "fotos-verwalten-programm",     // Ausbau V2/V3 geplant
        "desktop-symbole",              // Ausbau V2/V3 geplant
    };

    static MainWindow Fenster()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1600; w.Height = 1100;
        return w;
    }

    [AvaloniaFact(DisplayName = "T-0828a Wächter: jedes Programm mit voller Höhe und echter Fläche wird erkannt, bekannte Ausnahmen bleiben unerkannt")]
    public void Waechter_volle_hoehe()
    {
        var w = Fenster();
        try
        {
            var fehlt = new List<string>(); var gefaelscht = new List<string>(); var geprueft = 0;
            foreach (var spec in MainWindow.Programs.Values.Where(p => p.FillHeight).OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var (ui, _) = w.ProgramCatalogInspect(spec.Key); geprueft++;
                if (Ausnahmen.Contains(spec.Key)) { if (ui.Count > 0) gefaelscht.Add($"{spec.Key}: {string.Join(" | ", ui)}"); }
                else if (ui.Count == 0) fehlt.Add(spec.Key);
            }
            Assert.True(geprueft >= 40, $"nur {geprueft} Programme mit voller Höhe gefunden");
            Assert.True(fehlt.Count == 0, "Volle Höhe, aber keine Arbeitsfläche erkannt (Fläche mit WorkSurface melden oder als Ausnahme mit Begründung eintragen): " + string.Join(", ", fehlt));
            Assert.True(gefaelscht.Count == 0, "Steht als Ausnahme, wird aber erkannt – Ausnahme aus der Liste nehmen: " + string.Join("; ", gefaelscht));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828a Gruppe A: alle 14 Programme melden ihre Arbeitsfläche selbst")]
    public void GruppeA_meldet_sich_selbst()
    {
        var w = Fenster();
        try
        {
            var fehlt = new List<string>();
            foreach (var key in GruppeA)
            {
                var (ui, _) = w.ProgramCatalogInspect(key);
                if (ui.Count == 0 || w.ProgramCatalogSelfReported.Count == 0) fehlt.Add($"{key}: [{string.Join(" | ", ui)}]");
            }
            Assert.True(fehlt.Count == 0, "ohne Selbstmeldung: " + string.Join("; ", fehlt));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828a Erkenner: Stufe bleibt, Beispieldaten werden aufgeräumt, Aufgabentafel und Posteingang erscheinen dabei")]
    public void Stufe_und_Beispieldaten()
    {
        var w = Fenster();
        try
        {
            w.ProgramSetLevel(UserLevel.Einfach);
            var (aufgaben, _) = w.ProgramCatalogInspect("aufgaben");
            Assert.Contains("Aufgabentafel", aufgaben);
            Assert.Empty(w.Cal.Todos()); // Beispiel-Aufgaben wieder entfernt
            var (post, _) = w.ProgramCatalogInspect("posteingang");
            Assert.Contains(post, k => k.StartsWith("Posteingang", StringComparison.Ordinal));
            Assert.Empty(w.Inbox);
            var (spiele, _) = w.ProgramCatalogInspect("spiele-programm"); // Bereiche zeigt nur „Professionell“/„Erweitert“
            Assert.Contains(spiele, k => k.StartsWith("Spieleprojekt", StringComparison.Ordinal));
            Assert.Equal(UserLevel.Einfach, w.ProgramLevel); // Stufe der Person zurückgestellt
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828a WorkSurface: Eigenschaft geht vor Klasse, Unmarkiertes meldet sich nicht, leere Art wird abgewiesen")]
    public void WorkSurface_vorrang()
    {
        var cad = new CadView();
        Assert.Equal("CAD-/3D-Zeichenfläche", WorkSurface.KindOf(cad));
        WorkSurface.SetKind(cad, "Druckplatte (3D) mit Schichten");
        Assert.Equal("Druckplatte (3D) mit Schichten", WorkSurface.KindOf(cad));
        Assert.Null(WorkSurface.KindOf(new Grid()));
        Assert.Null(WorkSurface.KindOf(new StackPanel { Name = "irgendwas-work" })); // ein Name allein ist keine Meldung
        var g = WorkSurface.Mark(new Grid(), "Testfläche");
        Assert.Equal("Testfläche", WorkSurface.GetKind(g));
        Assert.Throws<ArgumentException>(() => WorkSurface.Mark(new Grid(), " "));
    }

    [AvaloniaFact(DisplayName = "T-0828a Texteditor-Regel: tatsächliche Höhe nach dem Anordnen statt MinHeight")]
    public void Texteditor_nach_hoehe()
    {
        var hoch = new TextBox { AcceptsReturn = true, VerticalAlignment = VerticalAlignment.Stretch }; // ohne MinHeight, füllt 300 px
        var klein = new TextBox { AcceptsReturn = true, Height = 40, VerticalAlignment = VerticalAlignment.Top };
        var zeile = new TextBox { Height = 300 }; // einzeilig: nie ein Texteditor
        var win = new Window { Width = 900, Height = 300, Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), Children = { hoch, Pos(klein, 1), Pos(zeile, 2) } } };
        win.Show();
        try
        {
            win.UpdateLayout();
            Assert.True(hoch.Bounds.Height >= 100, "Höhe " + hoch.Bounds.Height);
            Assert.Equal("Texteditor", MainWindow.ProgramCatalogLegacyKind(hoch));
            Assert.Null(MainWindow.ProgramCatalogLegacyKind(klein));
            Assert.Null(MainWindow.ProgramCatalogLegacyKind(zeile));
        }
        finally { win.Close(); }
    }

    static Control Pos(Control c, int col) { Grid.SetColumn(c, col); return c; }
}
