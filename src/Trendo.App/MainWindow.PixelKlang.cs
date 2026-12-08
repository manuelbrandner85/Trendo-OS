using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.App;

/// <summary>T-0824i: Ansicht „Klänge“ in „Pixel-Spiele“. Jedes Spiel klingt sofort mit selbst gerechneten Klängen; andere kommen aus „Spiel-Sound &amp; Musik“ oder einem Klangpaket. Kern: <see cref="PixelTon"/>.</summary>
public partial class MainWindow
{
    WinAudio? _pgTon; PixelMischer? _pgMischer; string _pgTonStand = ""; bool _pgTonGesperrt;
    /// <summary>Tests: nimmt die Ereignisse entgegen, statt sie abzuspielen.</summary>
    public Action<string>? PgTonOverride { get; set; }

    /// <summary>Spielt, was der Ablauf gemeldet hat. Ohne Tonausgabe läuft das Spiel still weiter.</summary>
    void PgTonSpiele(PixelTon t, int bits)
    {
        if (t.Aus || bits == 0) return;
        if (PgTonOverride is { } o) { for (var i = 0; i < PixelTon.Ereignisse.Length; i++) if ((bits >> i & 1) != 0 && t.Zuordnung.GetValueOrDefault(PixelTon.Ereignisse[i].Id) != PixelTon.Stumm) o(PixelTon.Ereignisse[i].Id); return; }
        if (_opt.Isolated || _pgTonGesperrt) return;
        var stand = string.Join('|', t.Zuordnung.OrderBy(z => z.Key).Select(z => z.Key + "=" + z.Value));
        if (_pgMischer is null || _pgTonStand != stand)
        {
            var m = new PixelMischer(t); if (_pgTon is null) { _pgTon = new WinAudio(0.02); _pgTon.SetVolume(100); Closed += (_, _) => { _pgTon?.Dispose(); _pgTon = null; _pgTonGesperrt = true; }; }
            try { _pgTon.Load(m); } catch (AudioBlockedException e) { _pgTonGesperrt = true; _progMsg[PixelKey] = e.Message + " Das Spiel läuft ohne Ton weiter."; return; }
            (_pgMischer, _pgTonStand) = (m, stand);
        }
        _pgMischer.Spiele(bits);
    }
    void PgTonZu() { _pgTon?.Stop(); _pgMischer = null; }

    public void PgTonSchalten(ProgramDocument d)
    {
        var aus = false; PgAendern(d, "Ton geschaltet", s => aus = s.Ton.Aus = !s.Ton.Aus); PgS(d).Ton.Aus = aus;
        if (aus) PgTonZu(); _pgTonGesperrt = false; _progMsg[PixelKey] = aus ? "Der Ton ist aus, auch am Anfang in HTML und Godot." : "Der Ton ist an.";
    }
    public void PgTonZuordnen(ProgramDocument d, string ereignis, string klang) => PgAendern(d, "Klang zugeordnet", s => { if (klang == "") s.Ton.Zuordnung.Remove(ereignis); else s.Ton.Zuordnung[ereignis] = klang; });
    public void PgTonAufraeumen(ProgramDocument d)
    {
        if (PgSpiel(d).Ton is var t && t.Klaenge.All(k => t.Zuordnung.ContainsValue(k.Id))) { _progMsg[PixelKey] = "Es gibt keine unbenutzten Klänge."; return; }
        var n = 0; PgAendern(d, "Klänge entfernt", s => n = s.Ton.Aufraeumen()); _progMsg[PixelKey] = (n == 1 ? "1 Klang" : n + " Klänge") + " entfernt. Strg+Z holt alles zurück.";
    }
    void PgTonProbe(ProgramDocument d, int nr)
    {
        var t = PgSpiel(d).Ton; if (t.Zuordnung.GetValueOrDefault(PixelTon.Ereignisse[nr].Id) == PixelTon.Stumm) throw new InvalidOperationException("Dieses Ereignis hat keinen Ton.");
        if (_opt.Isolated && PgTonOverride is null) throw new InvalidOperationException("Testmodus: es wird kein Ton abgespielt."); t.Aus = false; _pgTonGesperrt = false; PgTonSpiele(t, 1 << nr);
        if (!_opt.Isolated) Avalonia.Threading.DispatcherTimer.RunOnce(() => { if (_pgMischer is { Stimmen: 0 } && PgS(d).Modus != 4) PgTonZu(); }, TimeSpan.FromSeconds(4)); // die Tonausgabe nicht offen lassen
    }

    // ---------------- Übernehmen ----------------

    /// <summary>Klänge aus dem Projekt, das in „Spiel-Sound &amp; Musik“ offen ist.</summary>
    public Task PgTonStudio(ProgramDocument d)
    {
        if (NurPersonSperre(PixelKey, "Klänge übernehmen")) return Task.CompletedTask;
        return PgTonHolen(d, () => { var b = SkBuch(ProgramActive(KlangKey) ?? throw new InvalidOperationException("Öffne zuerst ein Klangprojekt in „Spiel-Sound & Musik“.")); return () => PixelTon.AusBuch(b); });
    }
    public Task PgTonPaket(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(PixelKey, "Klangpaket einlesen")) return Task.CompletedTask;
        return PgTonHolen(d, () => { var b = GtBytesDatei(datei, [".zip"], PixelTon.MaxPaket); return () => PixelTon.AusPaket(b); });
    }
    async Task PgTonWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(PixelKey, "Klangpaket einlesen")) return;
        if (await PickMediaFile("pg-klang", "Klangpaket", ["*.zip"]) is { } f) await PgTonPaket(d, f);
    }
    /// <summary>Rechnet im Hintergrund um. Neue Klänge kommen dazu; belegt werden nur Ereignisse, die noch den eigenen Klang haben.</summary>
    Task PgTonHolen(ProgramDocument d, Func<Func<PixelTon.Vorrat>> quelle) => GtLetzterLauf = GtLauf(PixelKey, "Klänge werden übernommen …", async () =>
    {
        var lesen = quelle(); var v = await Task.Run(lesen); var belegt = new List<string>(); var vorher = 0; var neu = 0;
        PgAendern(d, "Klänge übernommen", s => { vorher = s.Ton.Klaenge.Count; belegt = s.Ton.Dazu(v); neu = s.Ton.Klaenge.Count - vorher; }); PgS(d).Modus = 5;
        _progMsg[PixelKey] = (neu == 0 ? "Diese Klänge sind schon da." : neu == 1 ? "1 Klang ist dazugekommen." : $"{neu} Klänge sind dazugekommen.") + (belegt.Count == 0 ? " Zugeordnet ist nichts Neues, wähle unten selbst." : $" Neu zugeordnet: {string.Join("; ", belegt)}.") + (v.Hinweise.Count > 0 ? " " + string.Join(" ", v.Hinweise) : "");
    });

    // ---------------- Ansicht ----------------

    Control PgKlangView(ProgramDocument d, PixelSpiel s)
    {
        var t = s.Ton; var sp = new StackPanel { Name = "pg-klaenge", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) };
        sp.Children.Add(H("Was man im Spiel hört", Schrift.Zwischentitel));
        sp.Children.Add(new WrapPanel { Children = { PgHaken("pg-ton-an", "Ton im Spiel", !t.Aus, an => { if (an == PgSpiel(d).Ton.Aus) PgTonSchalten(d); }), PgKnopf("pg-ton-holen", "Aus „Spiel-Sound & Musik“ übernehmen", () => _ = PgTonStudio(d)), PgKnopf("pg-ton-datei", "Klangpaket einlesen …", () => _ = PgTonWaehlen(d)) } });
        for (var i = 0; i < PixelTon.Ereignisse.Length; i++)
        {
            var e = PixelTon.Ereignisse[i]; var nr = i; var ton = PgKnopf("pg-ton-probe-" + e.Id, "Anhören", () => PgTonProbe(d, nr)); ton.Margin = new Thickness(Raster.A8, 0, 0, Raster.A8); ton.VerticalAlignment = VerticalAlignment.Bottom;
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { PgWahl("pg-ton-" + e.Id, e.Name, [("", "Eigener Klang von Trendo"), (PixelTon.Stumm, "Kein Ton"), .. t.Klaenge.Select(k => (k.Id, k.Name))], t.Zuordnung.GetValueOrDefault(e.Id, ""), w => PgTonZuordnen(d, e.Id, w), 320), ton } });
        }
        if (t.Klaenge.Count > 0)
        {
            sp.Children.Add(H("Übernommene Klänge", Schrift.Zwischentitel));
            foreach (var k in t.Klaenge) sp.Children.Add(P($"{k.Name}: {k.Lizenz}{(t.Zuordnung.ContainsValue(k.Id) ? "" : ", nicht benutzt")}", Muted));
        }
        return PgKarte(PgRollen(sp), 0);
    }
}
