using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Trendo.Core.Wissen;

/// <summary>T-0829d (QZ-15): Live-Spiel im selben Raum. Mitspielende treten mit einem sechsstelligen Code bei und antworten auf dem eigenen Gerät; am PC stehen Frage, Auflösung und Bestenliste.
/// Hier steckt nur der Ablauf, ohne Netz – Adresse und Verbindungen gehören zur Oberfläche. Alles bleibt im Arbeitsspeicher: Namen und Antworten werden nicht gespeichert.
/// Lösungen verlassen diese Klasse erst mit der Auflösung.</summary>
public sealed partial class QuizLive
{
    public enum Phase { Warten, Frage, Aufloesung, Ende }
    public const int MaxSpieler = 60, MaxName = 20;
    public sealed class Spieler(string name, string schluessel)
    {
        public string Name { get; } = name;
        internal string Schluessel { get; } = schluessel;
        public double Punkte { get; internal set; }
        internal QuizEingabe? Eingabe; internal double Sekunden, LetztePunkte, LetzterAnteil;
    }

    readonly object _lock = new(); readonly Func<DateTime> _jetzt; readonly List<Spieler> _spieler = [];
    readonly Dictionary<string, (int Falsch, DateTime Seit)> _versuche = [];
    DateTime _start;
    public Quiz Quiz { get; }
    public string Code { get; }
    public int Seed { get; }
    public IReadOnlyList<int> Reihenfolge { get; }
    public Phase Stand { get; private set; } = Phase.Warten;
    public int Position { get; private set; }

    public QuizLive(Quiz q, int? seed = null, Func<DateTime>? jetzt = null)
    {
        if (q.Fragen.Count == 0) throw new InvalidOperationException("Das Quiz hat noch keine Frage.");
        if (QuizKit.Pruefen(q).FirstOrDefault(x => x.Fehler) is { } e) throw new InvalidOperationException($"Vor dem Live-Spiel: {e.Feld} – {e.Text}");
        Quiz = q.Copy(); Seed = seed ?? RandomNumberGenerator.GetInt32(int.MaxValue); Reihenfolge = QuizKit.Reihenfolge(Quiz, Seed);
        Code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("000000"); _jetzt = jetzt ?? (() => DateTime.UtcNow);
    }

    public QuizFrage Aktuell => Quiz.Fragen[Reihenfolge[Math.Min(Position, Reihenfolge.Count - 1)]];
    public List<int> AntwortFolge => QuizKit.AntwortReihenfolge(Quiz, Aktuell, Seed);
    /// <summary>Restzeit der offenen Frage in Sekunden; null = ohne Zeitlimit oder keine offene Frage.</summary>
    public double? Rest { get { lock (_lock) return Stand == Phase.Frage && Quiz.ZeitFuer(Aktuell) is var t and > 0 ? Math.Max(0, t - (_jetzt() - _start).TotalSeconds) : null; } }
    public int AnzahlSpieler { get { lock (_lock) return _spieler.Count; } }
    public int AnzahlAntworten { get { lock (_lock) return _spieler.Count(s => s.Eingabe is not null); } }
    public IReadOnlyList<string> Namen { get { lock (_lock) return [.. _spieler.Select(s => s.Name)]; } }
    /// <summary>Bestenliste: gleiche Punkte teilen sich den Platz.</summary>
    public IReadOnlyList<(int Platz, string Name, double Punkte)> Bestenliste()
    {
        lock (_lock) return [.. _spieler.OrderByDescending(s => s.Punkte).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).Select(s => (1 + _spieler.Count(o => o.Punkte > s.Punkte), s.Name, Math.Round(s.Punkte, 2)))];
    }
    /// <summary>Wie oft jede Antwort (in Anzeigereihenfolge) gewählt wurde – erst nach der Auflösung zeigen.</summary>
    public int[] Verteilung() { lock (_lock) return [.. AntwortFolge.Select(i => _spieler.Count(s => s.Eingabe?.Gewaehlt?.Contains(i) == true))]; }

    // ---------- Spielleitung ----------

    public void Starten() { lock (_lock) { if (Stand != Phase.Warten) return; if (_spieler.Count == 0) throw new InvalidOperationException("Es ist noch niemand beigetreten."); Position = 0; Oeffnen(); } }
    void Oeffnen() { Stand = Phase.Frage; _start = _jetzt(); foreach (var s in _spieler) { s.Eingabe = null; s.LetztePunkte = s.LetzterAnteil = 0; } }

    public void Aufloesen()
    {
        lock (_lock)
        {
            if (Stand != Phase.Frage) return;
            var f = Aktuell;
            foreach (var s in _spieler) { s.LetzterAnteil = s.Eingabe is { } e ? QuizKit.Anteil(f, e) : 0; s.LetztePunkte = s.Eingabe is { } e2 ? QuizKit.Punkte(Quiz, f, e2, s.Sekunden) : 0; s.Punkte += s.LetztePunkte; }
            Stand = Phase.Aufloesung;
        }
    }
    public void Weiter() { lock (_lock) { if (Stand != Phase.Aufloesung) return; if (Position + 1 < Reihenfolge.Count) { Position++; Oeffnen(); } else Stand = Phase.Ende; } }

    /// <summary>Zeit um oder alle haben geantwortet → auflösen. True, wenn sich der Stand geändert hat.</summary>
    public bool Pruefen()
    {
        lock (_lock)
        {
            if (Stand != Phase.Frage) return false;
            if (Rest is not <= 0 && !(_spieler.Count > 0 && _spieler.All(s => s.Eingabe is not null))) return false;
            Aufloesen(); return true;
        }
    }

    // ---------- Mitspielende ----------

    [GeneratedRegex(@"[\p{Cc}\p{Cf}\p{Co}\p{Cn}<>]")] private static partial Regex Unerlaubt();

    /// <summary>Beitreten mit Code und Namen; liefert den geheimen Schlüssel des Geräts. <paramref name="geraet"/> (Adresse) dient nur dazu, das Durchprobieren von Codes zu bremsen.</summary>
    public string Beitreten(string code, string name, string geraet = "")
    {
        lock (_lock)
        {
            var now = _jetzt(); var v = _versuche.GetValueOrDefault(geraet, (0, now)); if ((now - v.Item2).TotalMinutes >= 1) v = (0, now);
            if (v.Item1 >= 10) throw new InvalidOperationException("Zu viele falsche Codes. Warte bitte eine Minute.");
            if (!CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(CodeForm(code)), System.Text.Encoding.ASCII.GetBytes(Code))) { _versuche[geraet] = (v.Item1 + 1, v.Item2); throw new InvalidOperationException("Dieser Code stimmt nicht."); }
            if (Stand == Phase.Ende) throw new InvalidOperationException("Dieses Spiel ist schon vorbei.");
            var n = Regex.Replace(Unerlaubt().Replace(name ?? "", ""), @"\s+", " ").Trim(); if (n.Length > MaxName) n = n[..(char.IsHighSurrogate(n[MaxName - 1]) ? MaxName - 1 : MaxName)].Trim();
            if (n.Length == 0) throw new InvalidOperationException("Gib bitte einen Namen ein.");
            if (_spieler.Any(s => string.Equals(s.Name, n, StringComparison.CurrentCultureIgnoreCase))) throw new InvalidOperationException("Diesen Namen gibt es schon – nimm bitte einen anderen.");
            if (_spieler.Count >= MaxSpieler) throw new InvalidOperationException($"Das Spiel ist voll (höchstens {MaxSpieler}).");
            var p = new Spieler(n, Convert.ToHexString(RandomNumberGenerator.GetBytes(16))); _spieler.Add(p); return p.Schluessel;
        }
    }
    /// <summary>T-0829d2: „123 456“ und „123-456“ sind derselbe Code; zu kurze oder zu lange Eingaben passen nie.</summary>
    static string CodeForm(string? code) { var c = Regex.Replace(code ?? "", @"[\s\-]", ""); return c.Length == 6 && c.All(char.IsAsciiDigit) ? c : "------"; }

    /// <summary>T-0829d2: Text aus einer Anfrage; unlesbare Zeichen (halbe Emoji) ergeben null statt einer Systemmeldung.</summary>
    public static string? Textwert(JsonNode? n)
    {
        if (n?.GetValueKind() != JsonValueKind.String) return null;
        try { var s = n.GetValue<string>(); return s.EnumerateRunes().Any(r => r == System.Text.Rune.ReplacementChar) ? null : s; } catch (Exception e) when (e is InvalidOperationException or FormatException or JsonException) { return null; }
    }

    readonly Dictionary<string, (string Typ, byte[] Daten)> _bilder = [];
    /// <summary>T-0829d2: ein Bild der gerade gezeigten Frage für ein mitspielendes Gerät – <paramref name="nr"/> 0 = Bild zur Frage, sonst Platz der Antwort in der Anzeige.
    /// Andere Fragen gibt es nicht, auch nicht vorab; die Nummer ist nur der Anzeigeplatz und verrät nichts über die Lösung.</summary>
    public (string Typ, byte[] Daten) Bild(string schluessel, int pos, int nr)
    {
        lock (_lock)
        {
            _ = Wer(schluessel); var f = Aktuell; var folge = HatBildAntworten(f) ? AntwortFolge : [];
            if (Stand is not (Phase.Frage or Phase.Aufloesung) || pos != Position || nr < 0 || nr > folge.Count) throw new KeyNotFoundException("Dieses Bild gibt es gerade nicht.");
            var id = nr == 0 ? f.Bild : f.Antworten[folge[nr - 1]].Bild;
            if (Quiz.BildDaten(id) is not { } daten) throw new KeyNotFoundException("Dieses Bild gibt es gerade nicht.");
            if (!_bilder.TryGetValue(id!, out var b)) { try { b = (daten[5..daten.IndexOf(';')], QuizBild.Bytes(daten)); } catch (InvalidDataException) { throw new KeyNotFoundException("Dieses Bild ist beschädigt."); } _bilder[id!] = b; }
            return b;
        }
    }
    static bool HatBildAntworten(QuizFrage f) => QuizKit.HatAntwortwahl(f.Typ) || f.Typ == "reihenfolge";

    Spieler Wer(string schluessel) => _spieler.FirstOrDefault(s => s.Schluessel == schluessel) ?? throw new KeyNotFoundException("Dieses Gerät ist nicht im Spiel.");

    /// <summary>Antwort eines Geräts; Auswahl, Reihenfolge und Zuordnung kommen als Plätze der Anzeige. Nur eine Antwort je Frage, nur solange sie offen ist.</summary>
    public void Antworten(string schluessel, JsonObject a)
    {
        lock (_lock)
        {
            var s = Wer(schluessel); var sek = (_jetzt() - _start).TotalSeconds;
            if (Stand != Phase.Frage || (int?)Ganz(a["frage"]) != Position) throw new InvalidOperationException("Diese Frage ist nicht mehr offen.");
            if (Quiz.ZeitFuer(Aktuell) is var t and > 0 && sek > t) throw new InvalidOperationException("Die Zeit ist um.");
            if (s.Eingabe is not null) throw new InvalidOperationException("Du hast schon geantwortet.");
            var f = Aktuell; var folge = AntwortFolge;
            List<int> Plaetze(string key) => [.. (a[key] as JsonArray ?? []).Take(QuizKit.MaxAntworten).Select(x => Ganz(x) is { } i && i >= 0 && i < folge.Count ? folge[(int)i] : -1)];
            QuizEingabe e = f.Typ switch
            {
                "luecke" => new(Luecken: [.. (a["luecken"] as JsonArray ?? []).Take(40).Select(x => Kurz(Textwert(x) ?? ""))]),
                "zuordnen" => new(Zuordnung: Plaetze("paare")),
                "reihenfolge" => new(Reihe: Plaetze("folge")),
                "schieber" => new(Zahl: a["zahl"]?.GetValueKind() == JsonValueKind.Number ? Programs.ProgramDocument.ToNumber(a["zahl"]) : null),
                _ => new(Gewaehlt: [.. Plaetze("wahl").Where(i => i >= 0).Distinct()]),
            };
            s.Eingabe = e; s.Sekunden = sek;
        }
    }
    static string Kurz(string s) => s.Length > 200 ? s[..200] : s;
    static long? Ganz(JsonNode? n) => n?.GetValueKind() == JsonValueKind.Number && double.TryParse(n.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) && d is >= -1 and <= 1000 ? (long)d : null;

    /// <summary>Was das Gerät gerade anzeigen darf – ohne Lösung, solange die Frage offen ist.</summary>
    public JsonObject Zustand(string schluessel)
    {
        lock (_lock)
        {
            var s = Wer(schluessel); var f = Aktuell;
            var o = new JsonObject { ["titel"] = Quiz.Titel, ["stand"] = Stand.ToString().ToLowerInvariant(), ["name"] = s.Name, ["punkte"] = Math.Round(s.Punkte, 2), ["spieler"] = _spieler.Count };
            if (Stand is Phase.Frage or Phase.Aufloesung)
            {
                o["pos"] = Position; o["gesamt"] = Reihenfolge.Count; o["geantwortet"] = s.Eingabe is not null;
                if (Rest is { } r) o["rest"] = Math.Round(r, 1);
                if (Stand == Phase.Frage && s.Eingabe is null) o["frage"] = FrageJson(f);
            }
            if (Stand == Phase.Aufloesung)
            {
                o["umfrage"] = f.Typ == "umfrage"; o["anteil"] = Math.Round(s.LetzterAnteil, 3); o["plus"] = s.LetztePunkte;
                if (f.Typ != "umfrage") { o["loesung"] = QuizKit.Loesung(f, HatBildAntworten(f) ? AntwortFolge : null); o["erklaerung"] = f.Erklaerung; }
            }
            if (Stand is Phase.Aufloesung or Phase.Ende) { o["platz"] = 1 + _spieler.Count(x => x.Punkte > s.Punkte); if (Stand == Phase.Ende) o["liste"] = new JsonArray([.. Bestenliste().Take(10).Select(b => (JsonNode)new JsonObject { ["platz"] = b.Platz, ["name"] = b.Name, ["punkte"] = b.Punkte })]); }
            return o;
        }
    }

    JsonObject FrageJson(QuizFrage f)
    {
        var o = new JsonObject { ["typ"] = f.Typ, ["punkte"] = QuizKit.PunkteVon(f), ["bild"] = Quiz.BildDaten(f.Bild) is not null, ["bildText"] = f.BildText }; var folge = AntwortFolge;
        if (f.Typ == "luecke") o["teile"] = new JsonArray([.. QuizKit.LueckenText(f.Text, "\u0001").Split('\u0001').Select(t => (JsonNode)t)]);
        else o["text"] = f.Text;
        if (f.Typ == "zuordnen") { o["links"] = new JsonArray([.. f.Paare.Select(p => (JsonNode)p.Links)]); o["rechts"] = new JsonArray([.. folge.Select(i => (JsonNode)f.Paare[i].Rechts)]); }
        else if (f.Typ == "schieber" && f.Schieber is { } sr) o["schieber"] = new JsonObject { ["von"] = sr.Von, ["bis"] = sr.Bis, ["schritt"] = sr.Schritt, ["einheit"] = sr.Einheit };
        else if (f.Typ != "luecke") o["antworten"] = new JsonArray([.. folge.Select(i => (JsonNode)new JsonObject { ["text"] = QuizKit.AntwortName(f, i, folge), ["bild"] = Quiz.BildDaten(f.Antworten[i].Bild) is not null })]);
        return o;
    }

    // ---------- Seite für die Geräte ----------

    /// <summary>Seite der Mitspielenden: eine Datei, keine fremden Skripte; Namen und Fragen nur als Text eingefügt.</summary>
    public static string Seite(string titel) =>
        "<!DOCTYPE html>\n<html lang=\"de\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>" + WebUtility.HtmlEncode(titel) + "</title><style>" + QuizHtml.Css
        + ".lv-feld{display:block;width:100%;font-size:22px!important;padding:12px!important;margin:6px 0 14px}</style></head><body><main class=\"tq-wrap\" id=\"lv\" aria-live=\"polite\"></main><script>" + QuizHtml.PlayerJs + SeiteJs + "</script></body></html>";

    const string SeiteJs = """

(function(){
var root=document.getElementById('lv'),key=null,last='',busy=false,bilder={},bilderPos=-1;try{key=sessionStorage.getItem('lv');}catch(e){}
function send(p,o,cb){fetch(p,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(o)}).then(function(r){return r.json().then(function(j){cb(r.status,j);});}).catch(function(){cb(0,{fehler:'Keine Verbindung zum Spiel.'});});}
function bild(pos,nr,el){if(bilderPos!==pos){for(var k in bilder)if(bilder[k].url)URL.revokeObjectURL(bilder[k].url);bilder={};bilderPos=pos;}var b=bilder[nr];if(!b){b=bilder[nr]={els:[]};laden(pos,nr,b,0);}if(b.url)el.src=b.url;else b.els.push(el);}
function laden(pos,nr,b,mal){fetch('bild',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({schluessel:key,frage:pos,nr:nr})}).then(function(r){if(!r.ok)throw 0;return r.blob();}).then(function(x){b.url=URL.createObjectURL(x);b.els.forEach(function(e){e.src=b.url;});b.els=[];}).catch(function(){if(mal<2&&bilderPos===pos)setTimeout(function(){laden(pos,nr,b,mal+1);},700);});}
function card(){root.innerHTML='';var c=tqEl('div','tq-card');root.appendChild(c);return c;}
function join(msg){last='';var c=card();c.appendChild(tqEl('h1',null,'Mitspielen'));var l1=tqEl('label',null,'Code'),a=tqEl('input','lv-feld'),l2=tqEl('label',null,'Dein Name'),b=tqEl('input','lv-feld'),g=tqEl('button','tq-main','Beitreten'),m=tqEl('p','tq-muted',msg||'');a.type=b.type='text';a.id='lv-code';b.id='lv-name';a.inputMode='numeric';a.maxLength=12;b.maxLength=20;l1.htmlFor=a.id;l2.htmlFor=b.id;g.id='lv-join';
 g.onclick=function(){send('beitreten',{code:a.value,name:b.value},function(s,j){if(s===200){key=j.schluessel;try{sessionStorage.setItem('lv',key);}catch(e){}poll();}else m.textContent=j.fehler||'Das hat nicht geklappt.';});};[l1,a,l2,b,g,m].forEach(function(x){c.appendChild(x);});a.focus();}
function answer(pos,o){if(busy)return;busy=true;o.schluessel=key;o.frage=pos;send('antwort',o,function(s,j){busy=false;last='';if(s!==200&&j.fehler)root.firstChild.appendChild(tqEl('p','tq-muted',j.fehler));poll(true);});}
function show(z){
 var sig=z.stand+'|'+z.pos+'|'+z.geantwortet+(z.stand==='warten'?z.spieler:'');var t=document.getElementById('lv-rest');if(t&&z.rest!=null)t.textContent='Noch '+Math.ceil(z.rest)+' s';if(sig===last)return;last=sig;var c=card();c.appendChild(tqEl('div','tq-muted',z.name+' · '+tqPunkte(z.punkte)));
 if(z.stand==='warten'){c.appendChild(tqEl('h1',null,'Du bist dabei!'));c.appendChild(tqEl('p',null,'Gleich geht es los. Mitspielende: '+z.spieler));return;}
 if(z.stand==='ende'){c.appendChild(tqEl('h1',null,'Platz '+z.platz));var tb=tqEl('table');z.liste.forEach(function(r){var tr=tqEl('tr');[r.platz+'.',r.name,String(r.punkte).replace('.',',')].forEach(function(x){tr.appendChild(tqEl('td',null,x));});tb.appendChild(tr);});c.appendChild(tb);return;}
 if(z.stand==='aufloesung'){c.appendChild(tqEl('h1',null,z.umfrage?'Danke für deine Antwort':!z.geantwortet?'Diesmal keine Antwort':z.anteil>=1?'Richtig!':z.anteil>0?'Teilweise richtig':'Leider falsch'));if(z.plus)c.appendChild(tqEl('p',null,'+'+tqPunkte(z.plus)));if(z.loesung)c.appendChild(tqEl('p',null,'Lösung: '+z.loesung));if(z.erklaerung)c.appendChild(tqEl('p','tq-muted',z.erklaerung));c.appendChild(tqEl('p','tq-muted','Du bist auf Platz '+z.platz+'.'));return;}
 if(z.geantwortet){c.appendChild(tqEl('h1',null,'Antwort ist da'));c.appendChild(tqEl('p',null,'Schau nach vorn – gleich kommt die Auflösung.'));return;}
 var f=z.frage,p=z.pos;c.appendChild(tqEl('div','tq-muted','Frage '+(p+1)+' von '+z.gesamt));if(z.rest!=null){var rr=tqEl('div','tq-muted','Noch '+Math.ceil(z.rest)+' s');rr.id='lv-rest';c.appendChild(rr);}
 if(f.text)c.appendChild(tqEl('h2',null,f.text));if(f.bild){var im=tqEl('img','tq-bild');bild(p,0,im);im.alt=f.bildText||'Bild zur Frage';c.appendChild(im);}
 var go=tqEl('button','tq-main','Antwort senden');go.id='lv-send';
 if(f.antworten&&f.typ!=='reihenfolge'){var sel=[],multi=f.typ==='mehrfach',box=tqEl('div','tq-opts');f.antworten.forEach(function(a,i){var b=tqEl('button','tq-opt');b.style.background=tqFormen[i%tqFormen.length][0];b.appendChild(tqForm(i));if(a.bild){var ai=tqEl('img');bild(p,i+1,ai);ai.alt='';b.appendChild(ai);}b.appendChild(tqEl('span',null,a.text));b.dataset.i=i;b.onclick=function(){if(!multi){answer(p,{wahl:[i]});return;}var k=sel.indexOf(i);if(k>=0)sel.splice(k,1);else sel.push(i);b.classList.toggle('on');b.setAttribute('aria-pressed',b.classList.contains('on'));};box.appendChild(b);});c.appendChild(box);if(multi){go.onclick=function(){answer(p,{wahl:sel});};c.appendChild(go);}return;}
 if(f.typ==='luecke'){var q=tqEl('p'),gi=[];q.style.fontSize='20px';f.teile.forEach(function(s,i){q.appendChild(document.createTextNode(s));if(i<f.teile.length-1){var x=tqEl('input','tq-gap');x.type='text';x.setAttribute('aria-label','Lücke '+(i+1));gi.push(x);q.appendChild(x);}});c.appendChild(q);go.onclick=function(){answer(p,{luecken:gi.map(function(x){return x.value;})});};}
 else if(f.typ==='zuordnen'){var ss=[];f.links.forEach(function(l){var r=tqEl('div','tq-pair'),s=tqEl('select');r.appendChild(tqEl('span',null,l));s.setAttribute('aria-label',l);s.appendChild(tqEl('option',null,'– wählen –'));f.rechts.forEach(function(x){s.appendChild(tqEl('option',null,x));});ss.push(s);r.appendChild(s);c.appendChild(r);});go.onclick=function(){answer(p,{paare:ss.map(function(s){return s.selectedIndex-1;})});};}
 else if(f.typ==='schieber'){var v=tqEl('div','tq-big'),ra=tqEl('input'),s=f.schieber;ra.type='range';ra.min=s.von;ra.max=s.bis;ra.step=s.schritt;ra.value=s.von+Math.floor((s.bis-s.von)/2/s.schritt)*s.schritt;ra.setAttribute('aria-label',f.text);var u=function(){v.textContent=tqNum(parseFloat(ra.value),s.einheit);};ra.oninput=u;u();c.appendChild(v);c.appendChild(ra);c.appendChild(tqEl('div','tq-muted','von '+tqNum(s.von,s.einheit)+' bis '+tqNum(s.bis,s.einheit)));go.onclick=function(){answer(p,{zahl:parseFloat(ra.value)});};}
 else if(f.typ==='reihenfolge'){var o=tqRange(f.antworten.length),ol=tqEl('div');var dr=function(){ol.innerHTML='';o.forEach(function(x,i){var r=tqEl('div','tq-order');r.appendChild(tqEl('strong',null,(i+1)+'.'));if(f.antworten[x].bild){var oi=tqEl('img');bild(p,x+1,oi);oi.alt='';r.appendChild(oi);}r.appendChild(tqEl('span',null,f.antworten[x].text));[[-1,'↑','nach oben'],[1,'↓','nach unten']].forEach(function(m){var b=tqEl('button',null,m[1]);b.setAttribute('aria-label',f.antworten[x].text+' '+m[2]);b.disabled=i+m[0]<0||i+m[0]>=o.length;b.onclick=function(){var y=o[i];o[i]=o[i+m[0]];o[i+m[0]]=y;dr();};r.appendChild(b);});ol.appendChild(r);});};dr();c.appendChild(ol);go.onclick=function(){answer(p,{folge:o});};}
 c.appendChild(go);}
function poll(once){if(!key)return;send('zustand',{schluessel:key},function(s,j){if(s===200)show(j);else if(s===404){key=null;try{sessionStorage.removeItem('lv');}catch(e){}join('Bitte neu beitreten.');return;}else if(s===0&&last!=='weg'){last='weg';card().appendChild(tqEl('p',null,'Das Spiel ist beendet oder nicht erreichbar.'));}if(!once)setTimeout(poll,1000);});}
if(key)poll();else join();
})();
""";
}
