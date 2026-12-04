using Trendo.Core;
using Trendo.Core.Office;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0813 Korrekturrunde 3 (M2): Die Speicherwege schreiben über eine Zwischendatei neben dem Ziel („name.1a2b3c4d.tmp“).
/// Scheitert das Ersetzen (Ziel schreibgeschützt), darf kein Rest neben der Datei der Person liegen bleiben – auch nicht nach mehreren Versuchen –,
/// und das Ziel bleibt byte-gleich und schreibgeschützt.</summary>
public class T0813Zwischendatei
{
    static readonly byte[] Alt = "ALTE DATEI DER PERSON"u8.ToArray();

    public static TheoryData<string, string> Wege() => new()
    {
        { "docx", "Text-Dokument (Word)" },
        { "odt", "Text-Dokument (OpenDocument)" },
        { "odp", "Präsentation (OpenDocument)" },
        { "brief-docx", "Brief (Word)" },
        { "brief-pdf", "Brief (PDF)" },
        { "ooxml-docx", "Ooxml.NewDocx" },
        { "ooxml-xlsx", "Ooxml.NewXlsx" },
    };

    static void Schreibe(string weg, string ziel)
    {
        switch (weg)
        {
            case "docx": DocxFormat.Write(new TextDoc { Title = "Test", Blocks = [new Para("Hallo")] }, ziel); break;
            case "odt": OdtFormat.Write(new TextDoc { Title = "Test", Blocks = [new Para("Hallo")] }, ziel); break;
            case "odp": { var d = new SlideDoc(); d.Slides.Add(new Slide()); SlideFiles.WriteOdp(d, ziel); break; }
            case "brief-docx": Letters.WriteDocx(new LetterDraft { SenderName = "Erika Muster", Subject = "Test", Body = "Hallo" }, ziel); break;
            case "brief-pdf": LetterPdf.Write(new LetterDraft { SenderName = "Erika Muster", Subject = "Test", Body = "Hallo" }, ziel); break;
            case "ooxml-docx": Ooxml.NewDocx(ziel, "Test", ["Hallo"]); break;
            case "ooxml-xlsx": Ooxml.NewXlsx(ziel, [["a", "1"]]); break;
            default: throw new ArgumentOutOfRangeException(nameof(weg));
        }
    }

    [Theory(DisplayName = "T-0813 K3 M2: Ziel schreibgeschützt – nach drei gescheiterten Versuchen liegt kein „….tmp“-Rest im Ordner, das Ziel ist byte-gleich und weiter schreibgeschützt")]
    [MemberData(nameof(Wege))]
    public void Failed_write_leaves_no_temp(string weg, string _)
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-test-t0813-k3-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var ziel = Path.Combine(dir, "Meine Datei." + weg.Split('-')[^1]);
        try
        {
            // Gegenprobe: ohne Schreibschutz schreibt der Weg wirklich (sonst prüfte der Test nichts)
            Schreibe(weg, ziel);
            Assert.True(new FileInfo(ziel).Length > 0, weg);
            Assert.Equal([ziel], Directory.GetFiles(dir));

            File.WriteAllBytes(ziel, Alt);
            File.SetAttributes(ziel, FileAttributes.ReadOnly);
            for (var i = 0; i < 3; i++)
                Assert.ThrowsAny<Exception>(() => Schreibe(weg, ziel));
            Assert.Equal([ziel], Directory.GetFiles(dir)); // kein Rest der Zwischendatei
            Assert.Equal(Alt, File.ReadAllBytes(ziel));
            Assert.True(File.GetAttributes(ziel).HasFlag(FileAttributes.ReadOnly));
        }
        finally
        {
            foreach (var f in Directory.GetFiles(dir)) File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(dir, true);
        }
    }

    [Fact(DisplayName = "T-0813 K3 M2: Zwischendatei räumt sich selbst auf – nach Fehler weg, nach erfolgreichem Verschieben nichts zu löschen")]
    public void Zwischen_cleans_up()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-test-t0813-k3-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        try
        {
            var ziel = Path.Combine(dir, "a.txt");
            Assert.Throws<InvalidOperationException>((Action)(() =>
            {
                using var z = AtomicFile.Zwischen(ziel);
                File.WriteAllText(z.Path, "halb");
                Assert.EndsWith(".tmp", z.Path);
                Assert.NotEqual(ziel + ".tmp", z.Path); // nie der feste Name „a.txt.tmp“ – der kann der Person gehören
                throw new InvalidOperationException("Abbruch");
            }));
            Assert.Empty(Directory.GetFiles(dir));
            using (var z = AtomicFile.Zwischen(ziel)) { File.WriteAllText(z.Path, "neu"); SafeFile.Move(z.Path, ziel); }
            Assert.Equal([ziel], Directory.GetFiles(dir));
            Assert.Equal("neu", File.ReadAllText(ziel));
        }
        finally { Directory.Delete(dir, true); }
    }
}
