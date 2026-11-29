using Trendo.Core;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0792 N10: Gesangsausschnitt fürs Musikvideo erst als Zwischendatei, halbe WAV-Dateien werden erkannt, nur eigene Zwischendateien zählen.</summary>
public class T0792GesangTmpTests
{
    [Fact(DisplayName = "T-0792 N10: FFmpeg schreibt den Gesangsausschnitt in gesang###.wav.tmp (Format WAV), sonst gleiche Argumente")]
    public void Temp_args()
    {
        var shot = new MusicScript.Shot(3, 1.5, 4, "Strophe", "Halbnah", "ruhig", "warm", "Sängerin", true, "", "Strand", "p", 7);
        var normal = MusicVideoRender.VocalClipArgs("gesang.wav", shot, @"D\gesang003.wav");
        var tmp = MusicVideoRender.VocalClipTempArgs("gesang.wav", shot, @"D\gesang003.wav");
        Assert.Equal(normal[..^1], tmp[..^3]);
        Assert.Equal(["-f", "wav", @"D\gesang003.wav.tmp"], tmp[^3..]);
        Assert.Equal(@"D\gesang003.wav.tmp", MusicVideoRender.VocalTemp(@"D\gesang003.wav"));
    }

    [Fact(DisplayName = "T-0792 N10: nur „gesang###.wav.tmp“ gilt als eigene Zwischendatei")]
    public void Own_temp()
    {
        Assert.True(MusicVideoRender.IsOwnVocalTemp("gesang000.wav.tmp"));
        Assert.True(MusicVideoRender.IsOwnVocalTemp("gesang123.wav.tmp"));
        foreach (var n in new[] { "gesang.wav.tmp", "gesang0001.wav.tmp", "fremd.wav.tmp", "gesang000.wav", "xgesang000.wav.tmp", "gesang000.wav.tmp.bak" })
            Assert.False(MusicVideoRender.IsOwnVocalTemp(n), n);
    }

    [Fact(DisplayName = "T-0792 N10: WAV vollständig nur, wenn die RIFF-Länge zur Datei passt (abgebrochene FFmpeg-Datei: Länge 0)")]
    public void Wav_complete()
    {
        var d = Path.Combine(Path.GetTempPath(), "trendo-t0792-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d);
        try
        {
            byte[] Wav(uint riff, int len) { var b = new byte[len]; "RIFF"u8.CopyTo(b); BitConverter.GetBytes(riff).CopyTo(b, 4); "WAVE"u8.CopyTo(b.AsSpan(8)); return b; }
            string F(string n, byte[] b) { var p = Path.Combine(d, n); File.WriteAllBytes(p, b); return p; }
            Assert.True(MusicVideoRender.WavComplete(F("ok.wav", Wav(92, 100))));
            Assert.False(MusicVideoRender.WavComplete(F("abgebrochen.wav", Wav(0, 100))));
            Assert.False(MusicVideoRender.WavComplete(F("kurz.wav", Wav(92, 60))));
            Assert.False(MusicVideoRender.WavComplete(F("winzig.wav", [1, 2, 3])));
            Assert.False(MusicVideoRender.WavComplete(F("x.wav", "x"u8.ToArray())));
            Assert.False(MusicVideoRender.WavComplete(Path.Combine(d, "fehlt.wav")));
        }
        finally { Directory.Delete(d, true); }
    }
}
