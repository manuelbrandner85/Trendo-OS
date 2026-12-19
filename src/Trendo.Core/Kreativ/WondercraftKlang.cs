using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Media;

namespace Trendo.Core.Kreativ;

/// <summary>T-0834 (B, Wunsch 19.12.2026): Stimmqualität bei Wondercraft. Trendo kann die Stimmen dort nicht verändern – es hilft auf drei Wegen:
/// eine feste Regieanweisung im Einfügetext, eine Begriffsliste je Reihe (englische und schwierige Wörter mit Aussprachehinweis, von der Person änderbar)
/// und nach der Übernahme eine lokale Prüfung der MP3 (Whisper-Wortsicherheit gegen die Begriffsliste, Tonhöhe, Lautstärke und Pausen).
/// Alles ist eine automatische Prüfung, keine Garantie.</summary>
public static class WondercraftKlang
{
    /// <summary>Regieanweisung für Wondercraft – steht in jedem Einfügetext.</summary>
    public const string Regie = "Regie: Ein natürliches, lebendiges Gespräch wie zwischen zwei echten Menschen, keine Vorlese-Stimme. " +
        "Gefühle passend zum Inhalt – mal ernst, mal freudig, begeistert oder nachdenklich; an passenden Stellen ein kurzes Lachen oder Schmunzeln. " +
        "Tonhöhe und Tempo wechseln, kurze Pausen vor wichtigen Punkten, Betonung auf den Kernaussagen. Einwandfreies Hochdeutsch.";

    public const int MaxBegriffe = 40, MaxWort = 60, MaxHinweis = 120, MaxNotizen = 1000;
    public const string Ehrlich = "Automatische Prüfung, keine Garantie: Whisper hört nicht wie ein Mensch, und die Messung von Tonhöhe, Lautstärke und Pausen ist ein Anhaltspunkt.";

    /// <summary>Was Wondercraft auf seiner Seite öffentlich zum Feintuning schreibt (gelesen 19.12.2026), mit Quelle. Nur das – nichts dazu erfunden.</summary>
    public static readonly (string Schritt, string Quelle)[] Feintuning =
    [
        ("Kostenlos anmelden und die Folge im Wondercraft-Studio öffnen.", "https://www.wondercraft.ai/podcast"),
        ("Eine Zeile oder ein Wort markieren und Gefühl oder ein Lachen hinzufügen (Wondercraft: „Highlight a word, add emotion or a laugh“).", "https://www.wondercraft.ai/tools/ai-podcast-generator"),
        ("Für jede Stimme eine passende aus der Stimmen-Bibliothek wählen (Wondercraft: „Pick from a wide range of AI voices“).", "https://www.wondercraft.ai/tools/ai-podcast-generator"),
        ("Klingt ein Wort falsch: die Schreibweise aus der Begriffsliste in den Text übernehmen und neu erzeugen, danach in Trendo erneut prüfen.", ""),
    ];
    public const string FeintuningEhrlich = "Ob diese Werkzeuge im kostenlosen Plan enthalten sind, schreibt Wondercraft auf diesen Seiten nicht.";

    // ───────────── Begriffsliste ─────────────

    public sealed record Begriff(string Wort, string Hinweis, string Art);

    /// <summary>Häufige englische Wörter im Deutschen (klein geschrieben).</summary>
    static readonly HashSet<string> Englisch = new(StringComparer.Ordinal)
    {
        "podcast","podcasts","meeting","meetings","feedback","update","updates","upgrade","download","downloads","upload","online","offline","team","teams","teamwork",
        "workshop","workshops","startup","start-up","marketing","social","media","streaming","stream","content","influencer","newsletter","homeoffice","home","office",
        "cloud","app","apps","browser","event","events","blog","blogger","coaching","coach","training","fitness","gaming","game","games","smartphone","laptop","software",
        "hardware","computer","website","email","e-mail","chat","chatbot","account","login","password","server","deadline","manager","management","leadership","mindset",
        "lifestyle","wellness","workout","burnout","recycling","upcycling","babysitter","job","jobs","business","skills","skill","know-how","timing","feature","features",
        "tool","tools","tutorial","tipps-and-tricks","hacks","hack","life","style","design","designer","layout","shop","shopping","store","sale","story","stories","storytelling",
        "show","talk","talkshow","host","guest","comedy","playlist","song","songs","sound","beat","live","smart","smarthome","garden","gardening","urban","outdoor","indoor",
        "camping","hiking","food","foodtruck","burger","sandwich","coffee","brunch","cocktail","drink","party","weekend","trend","trends","hype","fake","news","research",
        "science","data","machine","learning","deep","artificial","intelligence","prompt","prompts","chatgpt","open-source","framework","coding","developer","bug","bugs",
        "debugging","crowdfunding","investor","pitch","venture","cashflow","cash","banking","fintech","crypto","bitcoin","blockchain","token","trading","broker","rating",
        "ranking","performance","powerbank","wifi","bluetooth","display","touch","screen","touchscreen","keyboard","headset","headphones","speaker","streamer","youtube",
        "youtuber","instagram","tiktok","community","followers","follower","likes","like","post","posting","selfie","fan","fans","star","stars","highlight","highlights",
        "battle","challenge","feeling","happy","cool","easy","fair","lounge","service","support","ticket","check","checkliste","checklist","workflow","homepage","nerd",
    };

    /// <summary>Abkürzungen, die man als Wort spricht.</summary>
    static readonly HashSet<string> AlsWort = new(StringComparer.Ordinal) { "NASA", "NATO", "UNESCO", "UNICEF", "DAX", "ASCII", "LASER", "RADAR", "PIN", "TÜV", "FIFA", "UEFA", "ESA", "AIDS", "LED", "GIF", "JPEG", "WLAN" };
    /// <summary>Abkürzungen, die man englisch buchstabiert.</summary>
    static readonly HashSet<string> EnglischBuchstabiert = new(StringComparer.Ordinal) { "AI", "CEO", "UX", "UI", "VR", "AR", "FAQ", "DJ", "CD", "DVD", "USB", "HTML", "API", "IT" };
    static readonly HashSet<string> DeutschAufIng = new(StringComparer.Ordinal) { "gering", "hering", "messing", "schilling", "pfifferling", "frühling", "liebling", "lehrling", "säugling", "zwilling", "häftling", "flüchtling", "schmetterling", "fremdling", "feigling", "neuling", "jüngling", "sperling", "engerling", "rohling", "setzling", "sträfling", "prüfling", "findling", "sonderling", "nützling", "schädling", "wüstling", "mischling", "lüstling" };

    static readonly Regex Wortmuster = new(@"[\p{L}\p{N}][\p{L}\p{N}'’-]*", RegexOptions.Compiled);

    /// <summary>Englische und schwierige Wörter in einem Text erkennen (Abkürzungen, englische Wörter, Fremdwörter). Vorschläge – die Person ändert sie.
    /// Namen erkennt Trendo nicht sicher (im Deutschen sind alle Hauptwörter groß); die trägt die Person selbst ein.</summary>
    public static List<Begriff> Erkennen(string? text)
    {
        var r = new List<Begriff>(); var gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Wortmuster.Matches(text ?? ""))
        {
            var ganz = m.Value.Trim('-', '\'', '’');
            var teile = ganz.Contains('-') && !Englisch.Contains(ganz.ToLowerInvariant()) ? ganz.Split('-', StringSplitOptions.RemoveEmptyEntries) : [ganz];
            foreach (var w in teile)
            {
                if (w.Length < 2 || gesehen.Contains(w) || w.All(char.IsDigit)) continue;
                if (Einordnen(w) is { } b) { r.Add(b); gesehen.Add(w); }
            }
        }
        return r;
    }

    static Begriff? Einordnen(string w)
    {
        var klein = w.ToLowerInvariant();
        if (w.Length <= 6 && w.Any(char.IsLetter) && w.Where(char.IsLetter).All(char.IsUpper) && w.Count(char.IsLetter) >= 2)
        {
            if (AlsWort.Contains(w)) return new(w, "als Wort sprechen", "Abkürzung");
            if (EnglischBuchstabiert.Contains(w)) return new(w, "englisch buchstabieren: " + string.Join("-", w.Where(char.IsLetter)), "Abkürzung");
            return new(w, "Buchstaben einzeln: " + string.Join("-", w.Where(char.IsLetter)), "Abkürzung");
        }
        if (Englisch.Contains(klein)) return new(w, "englisch aussprechen", "Englisch");
        if (klein.Length >= 6 && klein.EndsWith("ing", StringComparison.Ordinal) && !klein.EndsWith("ring", StringComparison.Ordinal) && !klein.EndsWith("ding", StringComparison.Ordinal) && !DeutschAufIng.Contains(klein))
            return new(w, "englisch aussprechen (prüfen)", "Englisch");
        if (Regex.IsMatch(klein, "c(?![hk])") && !klein.Contains("sch", StringComparison.Ordinal) || klein.Contains("ou", StringComparison.Ordinal) || Regex.IsMatch(klein, "[aeo]w$"))
            return new(w, "Fremdwort – Aussprache prüfen", "Fremdwort");
        return null;
    }

    static string Str(JsonNode? n) => n is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.String ? v.GetValue<string>() : "";

    public static string Notizen(JsonObject r) => Str(r["notizen"]);

    public static void NotizenSetzen(JsonObject r, string text)
    {
        text = (text ?? "").Trim();
        if (text.Length > MaxNotizen) throw new ArgumentException($"Die Notizen sind zu lang (höchstens {MaxNotizen} Zeichen).");
        r["notizen"] = text;
    }

    public static List<Begriff> Begriffe(JsonObject r) =>
        [.. (r["begriffe"] as JsonArray ?? []).OfType<JsonObject>().Select(o => new Begriff(Str(o["wort"]), Str(o["hinweis"]), Str(o["art"]))).Where(b => b.Wort.Length > 0)];

    static JsonArray BegriffListe(JsonObject r) { if (r["begriffe"] is JsonArray a) return a; var n = new JsonArray(); r["begriffe"] = n; return n; }

    /// <summary>Begriff eintragen oder seinen Hinweis ändern (die Person). Leeres Wort oder zu lang → Ablehnung mit Grund.</summary>
    public static void BegriffSetzen(JsonObject r, string wort, string hinweis, string art = "eigener Begriff")
    {
        wort = (wort ?? "").Trim(); hinweis = (hinweis ?? "").Trim();
        if (wort.Length == 0) throw new ArgumentException("Gib zuerst ein Wort ein.");
        if (wort.Length > MaxWort) throw new ArgumentException($"Das Wort ist zu lang (höchstens {MaxWort} Zeichen).");
        if (hinweis.Length > MaxHinweis) throw new ArgumentException($"Der Hinweis ist zu lang (höchstens {MaxHinweis} Zeichen).");
        var a = BegriffListe(r);
        var da = a.OfType<JsonObject>().FirstOrDefault(o => string.Equals(Str(o["wort"]), wort, StringComparison.OrdinalIgnoreCase));
        if (da is not null) { da["hinweis"] = hinweis; return; }
        if (a.Count >= MaxBegriffe) throw new InvalidOperationException($"Die Begriffsliste hat schon {MaxBegriffe} Einträge. Entferne zuerst einen.");
        a.Add(new JsonObject { ["wort"] = wort, ["hinweis"] = hinweis, ["art"] = art });
        // ein gelöschter Vorschlag, den die Person wieder einträgt, gilt wieder
        if (r["begriffe-weg"] is JsonArray weg) foreach (var x in weg.Where(x => string.Equals(Str(x), wort, StringComparison.OrdinalIgnoreCase)).ToList()) weg.Remove(x);
    }

    /// <summary>Begriff entfernen; ein entfernter Vorschlag kommt bei „Vorschlagen“ nicht wieder.</summary>
    public static void BegriffEntfernen(JsonObject r, string wort)
    {
        var a = BegriffListe(r);
        foreach (var o in a.OfType<JsonObject>().Where(o => string.Equals(Str(o["wort"]), wort, StringComparison.OrdinalIgnoreCase)).ToList()) a.Remove(o);
        var weg = r["begriffe-weg"] as JsonArray ?? new JsonArray();
        if (!weg.Any(x => string.Equals(Str(x), wort, StringComparison.OrdinalIgnoreCase))) weg.Add(wort);
        r["begriffe-weg"] = weg;
    }

    /// <summary>Begriffe aus Titel, Themen und Notizen vorschlagen. Vorhandene (auch von der Person geänderte) bleiben unverändert, entfernte kommen
    /// nicht wieder. Liefert die Zahl neuer Einträge.</summary>
    public static int Vorschlagen(JsonObject r)
    {
        var text = string.Join("\n", new[] { WondercraftReihe.Titel(r), Notizen(r) }.Concat(WondercraftReihe.Folgen(r).Select(f => f.Thema)));
        var weg = (r["begriffe-weg"] as JsonArray ?? []).Select(Str).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var da = Begriffe(r).Select(b => b.Wort).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var neu = 0; var a = BegriffListe(r);
        foreach (var b in Erkennen(text))
        {
            if (weg.Contains(b.Wort) || da.Contains(b.Wort) || a.Count >= MaxBegriffe) continue;
            a.Add(new JsonObject { ["wort"] = b.Wort, ["hinweis"] = b.Hinweis, ["art"] = b.Art }); da.Add(b.Wort); neu++;
        }
        return neu;
    }

    /// <summary>Aussprachezeile für den Einfügetext: Begriffe, die im Thema der Folge oder in den Notizen vorkommen (höchstens <paramref name="max"/>).</summary>
    public static string Aussprache(JsonObject r, string thema, int max = 8)
    {
        var quelle = thema + "\n" + Notizen(r);
        var l = Begriffe(r).Where(b => b.Hinweis.Length > 0 && Regex.IsMatch(quelle, @"(?<![\p{L}\p{N}])" + Regex.Escape(b.Wort) + @"(?![\p{L}\p{N}])", RegexOptions.IgnoreCase)).Take(max).ToList();
        return l.Count == 0 ? "" : "Aussprache: " + string.Join("; ", l.Select(b => $"„{b.Wort}“ {b.Hinweis}")) + ".";
    }

    // ───────────── Prüfung nach der Übernahme ─────────────

    public sealed record Wort(string Text, double Von, double Bis, double? Sicherheit);
    public sealed record Fund(double? Zeit, string Wort, string Was);
    public sealed record Klang(double TonhoeheHalbtoene, double LautstaerkeDb, double PausenProMinute, double Sekunden, double Sprechanteil, List<string> Hinweise);

    /// <summary>whisper.cpp-JSON lesen (<c>-oj</c> oder <c>-ojf</c> mit Wortsicherheit je Token; mit <c>-ml 1</c> ein Wort je Abschnitt).</summary>
    public static List<Wort> Woerter(string json)
    {
        var r = new List<Wort>();
        foreach (var s in JsonNode.Parse(json)?["transcription"]?.AsArray() ?? [])
        {
            var text = Str(s?["text"]).Trim();
            var von = (long?)s?["offsets"]?["from"]; var bis = (long?)s?["offsets"]?["to"];
            if (text.Length == 0 || von is null || bis is null || text.StartsWith('[')) continue;
            double? p = null;
            foreach (var t in s?["tokens"]?.AsArray() ?? [])
            {
                var tt = Str(t?["text"]);
                if (tt.StartsWith("[_", StringComparison.Ordinal) || tt.Trim().Length == 0 || t?["p"] is not JsonValue pv) continue;
                var w = pv.GetValue<double>(); p = p is null ? w : Math.Min(p.Value, w);
            }
            r.Add(new Wort(text, von.Value / 1000.0, bis.Value / 1000.0, p));
        }
        return r;
    }

    static string Prozent(double p) => Math.Round(p * 100).ToString("0", CultureInfo.InvariantCulture) + " %";

    static string Norm(string s) => new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>Abgleich mit der Begriffsliste: nicht gehörte oder unsicher erkannte Begriffe, dazu sonst unsicher erkannte Wörter (mit Zeitmarke).</summary>
    public static List<Fund> Abgleich(IReadOnlyList<Wort> woerter, IReadOnlyList<Begriff> begriffe, double unsicher = 0.5)
    {
        var funde = new List<Fund>(); var belegt = new HashSet<int>();
        var norm = woerter.Select(w => Norm(w.Text)).ToList();
        foreach (var b in begriffe)
        {
            var ziel = Norm(b.Wort); if (ziel.Length == 0) continue;
            var treffer = new List<(int A, int E)>();
            for (var i = 0; i < norm.Count; i++)
            {
                var s = ""; // auch über mehrere Wörter („Social Media“, „K I“)
                for (var j = i; j < norm.Count && s.Length < ziel.Length; j++) { s += norm[j]; if (s == ziel) { treffer.Add((i, j)); break; } }
            }
            if (treffer.Count == 0) { funde.Add(new Fund(null, b.Wort, "nicht erkannt – vielleicht anders ausgesprochen oder nicht vorgekommen")); continue; }
            foreach (var (a, e) in treffer)
            {
                for (var k = a; k <= e; k++) belegt.Add(k);
                var p = Enumerable.Range(a, e - a + 1).Select(k => woerter[k].Sicherheit).Where(x => x is not null).Select(x => x!.Value).DefaultIfEmpty(1).Min();
                if (p < unsicher) funde.Add(new Fund(woerter[a].Von, b.Wort, $"unsicher erkannt ({Prozent(p)}) – anhören, {b.Hinweis}"));
            }
        }
        foreach (var (w, i) in woerter.Select((w, i) => (w, i)).Where(x => !belegt.Contains(x.i) && x.w.Sicherheit is { } p && p < unsicher * 0.8 && Norm(x.w.Text).Length >= 3).OrderBy(x => x.w.Sicherheit).Take(15).OrderBy(x => x.w.Von))
            funde.Add(new Fund(w.Von, w.Text.Trim(), $"unsicher erkannt ({Prozent(w.Sicherheit!.Value)}) – anhören"));
        return [.. funde.OrderBy(f => f.Zeit ?? double.MaxValue)];
    }

    /// <summary>16-kHz-Mono für Whisper (lineare Umrechnung).</summary>
    public static AudioBuf Mono16k(AudioBuf a)
    {
        var mono = Mono(a); const int ziel = 16000;
        var n = (int)Math.Round(mono.Length * (double)ziel / a.Rate); var o = new float[n];
        for (var i = 0; i < n; i++)
        {
            var x = i * (double)a.Rate / ziel; var k = (int)x; var f = x - k;
            o[i] = k + 1 < mono.Length ? (float)(mono[k] * (1 - f) + mono[k + 1] * f) : k < mono.Length ? mono[k] : 0f;
        }
        return new AudioBuf(ziel, [o]);
    }

    static float[] Mono(AudioBuf a)
    {
        var m = new float[a.Length];
        for (var c = 0; c < a.Channels; c++) for (var i = 0; i < m.Length; i++) m[i] += a.Data[c][i] / a.Channels;
        return m;
    }

    /// <summary>Klang der Folge messen: Schwankung der Tonhöhe (Halbtöne, je 3-Sekunden-Abschnitt – zwei Stimmen zählen so nicht als Schwankung),
    /// Schwankung der Lautstärke (dB) und Sprechpausen je Minute. Daraus Hinweise wie „monoton“. Anhaltspunkt, keine Garantie.</summary>
    public static Klang Messen(AudioBuf a, IReadOnlyList<Wort>? woerter = null)
    {
        // auf etwa 8 kHz verkleinern (Mittelwert je Block) – reicht für Sprechtonhöhe 70–400 Hz
        var mono = Mono(a); var fak = Math.Max(1, a.Rate / 8000); var rate = a.Rate / (double)fak;
        var x = new float[mono.Length / fak];
        for (var i = 0; i < x.Length; i++) { float s = 0; for (var k = 0; k < fak; k++) s += mono[i * fak + k]; x[i] = s / fak; }
        int fenster = (int)(0.04 * rate), schritt = (int)(0.02 * rate);
        var n = x.Length < fenster ? 0 : (x.Length - fenster) / schritt + 1;
        var rms = new double[n];
        for (var f = 0; f < n; f++) { double s = 0; for (var i = 0; i < fenster; i++) { var v = x[f * schritt + i]; s += v * v; } rms[f] = Math.Sqrt(s / fenster); }
        var sekunden = a.Seconds;
        if (n == 0 || rms.Max() <= 1e-6) return new Klang(0, 0, 0, sekunden, 0, ["Die Datei ist stumm oder zu kurz für eine Messung."]);
        var laut = rms.OrderBy(v => v).ElementAt((int)(n * 0.95)); var schwelle = laut * Math.Pow(10, -30 / 20.0);
        var stimme = rms.Select(v => v > schwelle).ToArray();

        // Tonhöhe je Rahmen (normierte Autokorrelation)
        int minLag = (int)(rate / 400), maxLag = (int)(rate / 70);
        var f0 = new double[n];
        for (var f = 0; f < n; f++)
        {
            if (!stimme[f] || rms[f] < laut * 0.1) continue;
            var o = f * schritt; double best = 0; var bestLag = 0;
            double e0 = 0; for (var i = 0; i < fenster; i++) e0 += x[o + i] * x[o + i];
            for (var lag = minLag; lag <= maxLag && lag < fenster; lag++)
            {
                double s = 0, e1 = 0; for (var i = 0; i + lag < fenster; i++) { s += x[o + i] * x[o + i + lag]; e1 += x[o + i + lag] * x[o + i + lag]; }
                var c = s / Math.Sqrt(Math.Max(1e-12, e0 * e1)); if (c > best) { best = c; bestLag = lag; }
            }
            if (best > 0.5 && bestLag > 0) f0[f] = rate / bestLag;
        }
        // je 3-Sekunden-Abschnitt: Standardabweichung in Halbtönen bzw. dB, davon der Median
        var proAbschnitt = (int)(3.0 / 0.02); var tonSd = new List<double>(); var lautSd = new List<double>();
        for (var s = 0; s < n; s += proAbschnitt)
        {
            var t = Enumerable.Range(s, Math.Min(proAbschnitt, n - s)).Where(i => f0[i] > 0).Select(i => 12 * Math.Log2(f0[i])).ToList();
            if (t.Count >= 15) tonSd.Add(Sd(t));
            var l = Enumerable.Range(s, Math.Min(proAbschnitt, n - s)).Where(i => stimme[i]).Select(i => 20 * Math.Log10(rms[i] / laut)).ToList();
            if (l.Count >= 15) lautSd.Add(Sd(l));
        }
        var ton = Median(tonSd); var lautst = Median(lautSd);
        // Pausen: stille Strecken ab 0,3 s zwischen gesprochenen Teilen
        var erste = Array.IndexOf(stimme, true); var letzte = Array.LastIndexOf(stimme, true);
        var pausen = new List<(double Von, double Dauer)>(); var lauf = 0;
        for (var f = Math.Max(0, erste); f <= letzte; f++)
        {
            if (!stimme[f]) { lauf++; continue; }
            if (lauf * 0.02 >= 0.3) pausen.Add(((f - lauf) * 0.02, lauf * 0.02));
            lauf = 0;
        }
        var gesprochen = Math.Max(0.02, (letzte - erste + 1) * 0.02);
        var proMinute = pausen.Count / (gesprochen / 60.0);
        var anteil = stimme.Count(v => v) / (double)n;

        var h = new List<string>();
        if (tonSd.Count == 0) h.Add("Tonhöhe: zu wenig Stimme für eine Messung.");
        else if (ton < 1.2) h.Add($"Tonhöhe: wirkt monoton (Schwankung {ton.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} Halbtöne) – im Wondercraft-Studio Gefühl hinzufügen oder neu erzeugen.");
        else if (ton < 2.0) h.Add($"Tonhöhe: eher gleichförmig (Schwankung {ton.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} Halbtöne).");
        else h.Add($"Tonhöhe: lebendig (Schwankung {ton.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} Halbtöne).");
        if (lautSd.Count > 0) h.Add(lautst < 2.0 ? $"Lautstärke: sehr gleichförmig ({lautst.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} dB Schwankung) – wenig Betonung." : $"Lautstärke: mit Betonung ({lautst.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} dB Schwankung).");
        if (gesprochen >= 20) h.Add(proMinute < 4 ? $"Pausen: kaum Pausen ({proMinute.ToString("0", CultureInfo.GetCultureInfo("de-DE"))} je Minute) – wirkt gehetzt." : $"Pausen: {proMinute.ToString("0", CultureInfo.GetCultureInfo("de-DE"))} je Minute.");
        foreach (var p in pausen.Where(p => p.Dauer >= 2.5)) h.Add($"Lange Pause bei {Zeit(p.Von)} ({p.Dauer.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))} s).");
        if (woerter is { Count: > 20 })
        {
            var wpm = woerter.Count / (gesprochen / 60.0);
            if (wpm > 190) h.Add($"Tempo: sehr schnell ({wpm:0} Wörter je Minute).");
            else if (wpm < 100) h.Add($"Tempo: langsam ({wpm:0} Wörter je Minute).");
            else h.Add($"Tempo: {wpm:0} Wörter je Minute.");
        }
        return new Klang(ton, lautst, proMinute, sekunden, anteil, h);
    }

    static double Sd(List<double> v) { var m = v.Average(); return Math.Sqrt(v.Sum(x => (x - m) * (x - m)) / v.Count); }
    static double Median(List<double> v) { if (v.Count == 0) return 0; var s = v.Order().ToList(); return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2; }
    public static string Zeit(double s) => $"{(int)(s / 60)}:{(int)(s % 60):00}";

    /// <summary>Ergebnis an der Folge speichern (bleibt nach dem Neustart sichtbar).</summary>
    public static JsonObject Ergebnis(Klang? k, IReadOnlyList<Fund>? funde, string? ohneWhisper, DateTime jetzt)
    {
        var o = new JsonObject { ["zeit"] = jetzt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) };
        if (k is not null) o["klang"] = new JsonArray([.. k.Hinweise.Select(x => (JsonNode)x)]);
        if (funde is not null) o["funde"] = new JsonArray([.. funde.Select(f => (JsonNode)new JsonObject { ["zeit"] = f.Zeit is { } z ? Zeit(z) : "", ["wort"] = f.Wort, ["was"] = f.Was })]);
        if (ohneWhisper is not null) o["ohne-whisper"] = ohneWhisper;
        return o;
    }

    /// <summary>Gespeichertes Ergebnis als Zeilen für die Anzeige.</summary>
    public static List<string> Zeilen(JsonObject? e)
    {
        if (e is null) return [];
        var l = new List<string>();
        l.AddRange((e["klang"] as JsonArray ?? []).Select(Str));
        if (Str(e["ohne-whisper"]) is { Length: > 0 } ow) l.Add(ow);
        var f = (e["funde"] as JsonArray ?? []).OfType<JsonObject>().ToList();
        if (e["funde"] is JsonArray && f.Count == 0) l.Add("Aussprache: alle Begriffe erkannt, keine unsicheren Wörter.");
        l.AddRange(f.Select(o => (Str(o["zeit"]) is { Length: > 0 } z ? z + " · " : "") + $"„{Str(o["wort"])}“: {Str(o["was"])}"));
        return l;
    }
}
