using System.IO.Compression;
using System.Text.Json.Nodes;
using Trendo.Core.Print3D;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0819 Punkt 2 und 6: vererbte Slicer-Profile auflösen, passende Vorlagen je Druckermodell und Qualität wählen, Slice-Ergebnis lesen, HMS-Klartext.</summary>
public class BambuSliceTests
{
    static string Fixture()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-t0819-profile-" + Guid.NewGuid().ToString("N"), "resources", "profiles", "BBL");
        void W(string kind, string file, string json) { Directory.CreateDirectory(Path.Combine(root, kind)); File.WriteAllText(Path.Combine(root, kind, file + ".json"), json); }
        W("machine", "fdm_common", """{"name":"fdm_common","instantiation":"false","printable_area":["0x0","256x0","256x256","0x256"],"printable_height":"250","nozzle_diameter":["0.4"],"gcode_flavor":"marlin"}""");
        W("machine", "tpl_end", """{"name":"Bambu Lab A1 0.4 nozzle template machine_end_gcode","instantiation":"false","machine_end_gcode":"M400"}""");
        W("machine", "a1", """{"type":"machine","name":"Bambu Lab A1 0.4 nozzle","inherits":"fdm_common","instantiation":"true","include":["Bambu Lab A1 0.4 nozzle template machine_end_gcode"],"gcode_flavor":"klipper","default_print_profile":"0.20mm Standard @BBL A1"}""");
        W("process", "base", """{"name":"fdm_process_base","instantiation":"false","layer_height":"0.2","wall_loops":"2","sparse_infill_density":"15%"}""");
        W("process", "std", """{"name":"0.20mm Standard @BBL A1","inherits":"fdm_process_base","instantiation":"true","compatible_printers":["Bambu Lab A1 0.4 nozzle"]}""");
        W("process", "fine", """{"name":"0.12mm Fine @BBL A1","inherits":"fdm_process_base","instantiation":"true","layer_height":"0.12","compatible_printers":["Bambu Lab A1 0.4 nozzle"]}""");
        W("process", "fast", """{"name":"0.28mm Extra Draft @BBL X1C","inherits":"fdm_process_base","instantiation":"true","layer_height":"0.28","compatible_printers":["Bambu Lab X1 Carbon 0.4 nozzle"]}""");
        W("filament", "plabase", """{"name":"Bambu PLA Basic @base","instantiation":"false","filament_type":["PLA"]}""");
        W("filament", "plaa1", """{"name":"Bambu PLA Basic @BBL A1","inherits":"Bambu PLA Basic @base","instantiation":"true","compatible_printers":["Bambu Lab A1 0.4 nozzle"]}""");
        return root;
    }

    [Fact(DisplayName = "T-0819 P2: Vererbte Bambu-Profile werden vollständig aufgelöst (Eltern, eingebundene Vorlagen, Kind überschreibt) und je Modell/Qualität gewählt")]
    public void Profile_aufloesen_und_waehlen()
    {
        var root = Fixture();
        try
        {
            var m = BambuProfiles.Resolve(root, "machine", "Bambu Lab A1 0.4 nozzle");
            Assert.Equal("klipper", m["gcode_flavor"]!.GetValue<string>());       // Kind überschreibt Eltern
            Assert.Equal("250", m["printable_height"]!.GetValue<string>());       // vom Elternteil geerbt
            Assert.Equal("M400", m["machine_end_gcode"]!.GetValue<string>());     // aus „include“
            Assert.Null(m["inherits"]); Assert.Null(m["include"]);
            var c = BambuProfiles.Pick(root, "A1", PrintQuality.Fein, "pla");
            Assert.Equal(("Bambu Lab A1 0.4 nozzle", "0.12mm Fine @BBL A1", "Bambu PLA Basic @BBL A1"), (c.Machine, c.Process, c.Filament));
            Assert.Equal("0.20mm Standard @BBL A1", BambuProfiles.Pick(root, "A1", PrintQuality.Schnell, "pla").Process); // „Extra Draft“ gibt es nur für X1C → Standard
            var e = Assert.Throws<InvalidOperationException>(() => BambuProfiles.Pick(root, "Z9", PrintQuality.Standard, "pla"));
            Assert.Contains("Z9", e.Message);
            var dir = Path.Combine(Path.GetDirectoryName(root)!, "aus gabe ä");
            var f = BambuProfiles.Write(root, c, dir, PrintQuality.Stabil, supports: true);
            var p = JsonNode.Parse(File.ReadAllText(f.Process))!;
            Assert.Equal(("1", "4", "40%"), (p["enable_support"]!.GetValue<string>(), p["wall_loops"]!.GetValue<string>(), p["sparse_infill_density"]!.GetValue<string>()));
            Assert.Equal(256, BambuProfiles.Plate(root, "A1")!.W);
        }
        finally { Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(root)!)!)!, true); }
    }

    [Fact(DisplayName = "T-0819 P2: --load-settings/--load-filaments mit echten Dateien, eigene Lage ohne --orient, „;“ im Pfad wird abgelehnt")]
    public void SliceArgs_mit_Profilen()
    {
        var a = BambuStudioCli.SliceArgs("m.stl", "m.gcode.3mf", "a.json", "b.json", "c.json", orient: false);
        Assert.Equal("a.json;b.json", a[a.IndexOf("--load-settings") + 1]);
        Assert.Equal("c.json", a[a.IndexOf("--load-filaments") + 1]);
        Assert.Equal("0", a[a.IndexOf("--orient") + 1]);
        Assert.Throws<ArgumentException>(() => BambuStudioCli.SliceArgs("m.stl", "m.gcode.3mf", "x;y.json", "b.json"));
    }

    [Fact(DisplayName = "T-0819 P7: Dauer, Gramm und Kosten aus slice_info.config der .gcode.3mf")]
    public void SliceInfo_lesen()
    {
        var f = Path.Combine(Path.GetTempPath(), "trendo-t0819-" + Guid.NewGuid().ToString("N") + ".gcode.3mf");
        try
        {
            using (var z = ZipFile.Open(f, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(z.CreateEntry("Metadata/plate_1.gcode").Open())) w.Write("G1 X1\n");
                using (var w = new StreamWriter(z.CreateEntry("Metadata/slice_info.config").Open()))
                    w.Write("""<config><plate><metadata key="prediction" value="3720"/><metadata key="weight" value="25.5"/><metadata key="outside" value="false"/><filament id="1" used_m="8.4" used_g="25.5"/></plate></config>""");
            }
            var i = SliceInfo.Read(f);
            Assert.True(i.HasGcode); Assert.Equal(3720, i.Seconds); Assert.Equal(25.5, i.Grams); Assert.Equal(8.4, i.Meters, 3);
            Assert.Equal(0.51, i.Euro(20)); Assert.Equal("1 h 02 min", i.DurationText);
        }
        finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0819 P6: HMS-Code und print_error in deutschem Klartext aus den Texten des installierten Slicers, geteilt in „Was ist los“ und „Was tun“")]
    public void Hms_Klartext()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0819-hms-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "hms_de_x.json"), """{"data":{"device_hms":{"de":[{"ecode":"0300020000010001","intro":"Die Düse ist verstopft. Düse reinigen und neu starten."}]},"device_error":{"de":[{"ecode":"0500807E","intro":"Kein Filament."}]}}}""");
            var t = BambuHmsText.Lookup(dir, new BambuHms(0x03000200, 0x00010001).Id)!;
            Assert.Equal(("Die Düse ist verstopft.", "Düse reinigen und neu starten."), BambuHmsText.Split(t));
            Assert.Equal("Kein Filament.", BambuHmsText.Lookup(dir, $"{0x0500807E:X8}"));
            Assert.Null(BambuHmsText.Lookup(dir, "FFFFFFFF")); Assert.Null(BambuHmsText.Lookup(null, "0500807E"));
        }
        finally { Directory.Delete(dir, true); }
    }
}

/// <summary>T-0819 Punkt 2: echter Lauf mit dem installierten Bambu Studio – keine Attrappe. Fehlt das Programm, schlägt der Test mit klarer Meldung fehl.</summary>
public class BambuSliceEchtTests
{
    /// <summary>Bambu Studio aus „Programme von GitHub“ (%LOCALAPPDATA%\TrendoWerkzeuge) oder aus TRENDO_BAMBU_STUDIO.</summary>
    public static string StudioExe()
    {
        var env = Environment.GetEnvironmentVariable("TRENDO_BAMBU_STUDIO");
        var exe = env is { Length: > 0 } ? env : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrendoWerkzeuge", "gh-bambulab-bambustudio", "bambu-studio.exe");
        Assert.True(File.Exists(exe), $"Bambu Studio fehlt ({exe}). Dieser Test braucht das echte Programm: in Trendo unter „Programme von GitHub“ bambulab/BambuStudio einrichten oder TRENDO_BAMBU_STUDIO auf bambu-studio.exe setzen.");
        return exe;
    }

    [Fact(DisplayName = "T-0819 P2: Echter Würfel mit Bambu Studio (A1, Standard, PLA) ergibt .gcode.3mf mit Metadata/plate_1.gcode, Dauer und Gramm – auch mit Umlaut und Leerzeichen im Pfad")]
    public async Task Wuerfel_echt_slicen()
    {
        var exe = StudioExe();
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0819-echt-" + Guid.NewGuid().ToString("N"), "Würfel Ordner");
        Directory.CreateDirectory(dir);
        try
        {
            var stl = Path.Combine(dir, "Würfel 20 mm.stl");
            var m = new Trendo.Core.Mesh(); Trendo.Core.Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Trendo.Core.Mesh3D.WriteStl(m, stl); // cm → mm
            var out3mf = Path.Combine(dir, "Würfel 20 mm.gcode.3mf");
            var r = await BambuSlice.RunAsync(exe, new(stl, out3mf, "A1", PrintQuality.Standard, "pla", Supports: false), Path.Combine(dir, "arbeit"), CancellationToken.None);
            Assert.True(r.Ok, r.Message);
            using (var z = ZipFile.OpenRead(out3mf)) Assert.True(z.GetEntry("Metadata/plate_1.gcode") is { Length: > 1000 });
            Assert.InRange(r.Info!.Grams, 1, 20); Assert.InRange(r.Info.Seconds, 60, 7200);
            Assert.Equal("Bambu Lab A1 0.4 nozzle", r.Profiles!.Machine);
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(dir)!, true); } catch (IOException) { } }
    }
}
