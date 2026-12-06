using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Business.Termine;

/// <summary>T-0820c: Buchungsseite als eine eigenständige HTML-Datei (ohne fremde Dateien, ohne Server, ohne Tracking). Sie zeigt die freien Zeiten zum Stand
/// der Erzeugung und erzeugt im Browser der Kundin eine Terminanfrage als ICS-Datei oder als E-Mail-Entwurf (mailto) – gesendet wird nur, was die Kundin selbst abschickt.
/// Kunden erreichen die Seite erst, wenn die Person sie selbst veröffentlicht (nach ihrem Ja, z. B. über das Webseiten-Studio).</summary>
public static class BuchungsSeite
{
    static string H(string s) => WebUtility.HtmlEncode(s ?? "");

    /// <summary>Daten für die Seite: je aktivem Typ die freien Zeiten der nächsten <paramref name="tage"/> Tage.</summary>
    public static JsonObject Daten(BuchungsDaten s, DateTime jetzt, int tage, IEnumerable<(DateTime Von, DateTime Bis, string Was)>? kalender = null)
    {
        var heute = DateOnly.FromDateTime(jetzt); var kal = kalender?.ToList();
        var typen = new JsonArray();
        foreach (var t in s.Typen.Where(t => t.Aktiv))
        {
            var slots = Terminbuchung.FreieZeiten(s, t.Id, heute, heute.AddDays(Math.Clamp(tage, 1, 90)), jetzt, kal);
            typen.Add(new JsonObject
            {
                ["id"] = t.Id, ["name"] = t.Name, ["dauer"] = t.Dauer, ["ort"] = t.Ort, ["beschreibung"] = t.Beschreibung,
                ["zeiten"] = new JsonArray([.. slots.Select(x => (JsonNode)Terminbuchung.Iso(x.Start))]),
            });
        }
        return new JsonObject
        {
            ["anbieter"] = s.Anbieter, ["email"] = s.Email, ["hinweis"] = s.Hinweis,
            ["stand"] = jetzt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture), ["typen"] = typen,
            ["zeitzone"] = Sys.Ics.BerlinId, // T-0820k (W6): alle Zeiten der Seite sind deutsche Zeit
        };
    }

    /// <summary>Die Seite als HTML-Text.</summary>
    public static string Html(BuchungsDaten s, DateTime jetzt, int tage = 21, IEnumerable<(DateTime Von, DateTime Bis, string Was)>? kalender = null)
    {
        var data = Daten(s, jetzt, tage, kalender).ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Default });
        var title = s.Anbieter.Trim().Length > 0 ? "Termin buchen – " + s.Anbieter.Trim() : "Termin buchen";
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html>\n<html lang=\"de\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        sb.Append("<meta name=\"robots\" content=\"noindex\">\n<title>").Append(H(title)).Append("</title>\n<style>\n").Append(Css).Append("</style>\n</head>\n<body>\n<main>\n");
        sb.Append("<h1 id=\"titel\">").Append(H(title)).Append("</h1>\n");
        sb.Append("<p class=\"stand\">Freie Zeiten, Stand ").Append(H(jetzt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture))).Append(" Uhr. Deine Anfrage ist erst gebucht, wenn sie bestätigt wird.</p>\n");
        sb.Append("<p class=\"stand\" id=\"zeitzone\">Alle Uhrzeiten in deutscher Zeit (MEZ/MESZ, Zeitzone Europe/Berlin).</p>\n"); // T-0820k (W6)
        sb.Append("<section aria-labelledby=\"h-typ\"><h2 id=\"h-typ\">1. Was möchtest du buchen?</h2><div id=\"typen\" class=\"liste\"></div></section>\n");
        sb.Append("<section aria-labelledby=\"h-tag\"><h2 id=\"h-tag\">2. Tag und Uhrzeit</h2><div id=\"tage\" class=\"tage\"></div><div id=\"zeiten\" class=\"zeiten\" aria-live=\"polite\"></div></section>\n");
        sb.Append("<section aria-labelledby=\"h-du\"><h2 id=\"h-du\">3. Deine Angaben</h2>\n<form id=\"form\" novalidate>\n");
        sb.Append("<label for=\"name\">Name</label><input id=\"name\" name=\"name\" autocomplete=\"name\" required>\n");
        sb.Append("<label for=\"email\">E-Mail</label><input id=\"email\" name=\"email\" type=\"email\" autocomplete=\"email\" required>\n");
        sb.Append("<label for=\"telefon\">Telefon (freiwillig)</label><input id=\"telefon\" name=\"telefon\" type=\"tel\" autocomplete=\"tel\">\n");
        sb.Append("<label for=\"notiz\">Nachricht (freiwillig)</label><textarea id=\"notiz\" name=\"notiz\" rows=\"3\"></textarea>\n");
        sb.Append("<p id=\"wahl\" class=\"wahl\" aria-live=\"polite\">Noch keine Zeit gewählt.</p>\n");
        sb.Append("<div class=\"knoepfe\"><button type=\"button\" id=\"ics\">Anfrage als Kalenderdatei speichern</button>");
        if (s.Email.Trim().Length > 0) sb.Append("<button type=\"button\" id=\"mail\" class=\"zweit\">Anfrage als E-Mail schreiben</button>");
        sb.Append("</div>\n<p id=\"meldung\" class=\"meldung\" role=\"status\"></p>\n</form></section>\n");
        sb.Append("<p class=\"hinweis\" id=\"hinweis\"></p>\n");
        sb.Append("<p class=\"klein\">Diese Seite speichert nichts und sendet nichts von selbst. Deine Angaben stehen nur in der Datei oder E-Mail, die du selbst abschickst.</p>\n");
        sb.Append("</main>\n<script id=\"daten\" type=\"application/json\">").Append(data.Replace("</", "<\\/")).Append("</script>\n<script>\n").Append(Js).Append("</script>\n</body>\n</html>\n");
        return sb.ToString();
    }

    /// <summary>Daten aus einer erzeugten Seite zurücklesen (Prüfung: steht in der Datei, was die Seite zeigt?).</summary>
    public static JsonObject DatenAus(string html)
    {
        const string start = "<script id=\"daten\" type=\"application/json\">";
        var i = html.IndexOf(start, StringComparison.Ordinal); if (i < 0) throw new InvalidDataException("Keine Buchungsdaten in der Seite.");
        i += start.Length; var e = html.IndexOf("</script>", i, StringComparison.Ordinal);
        return JsonNode.Parse(html[i..e].Replace("<\\/", "</"))!.AsObject();
    }

    const string Css = """
:root{color-scheme:light;--ink:#1d1d1f;--muted:#55565a;--line:#d9d6cf;--accent:#7a5a12;--accent-bg:#f6efdf;--bg:#fbfaf7}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
main{max-width:46rem;margin:0 auto;padding:2rem 1.25rem 4rem}h1{font-size:1.75rem;margin:0 0 .25rem}h2{font-size:1.1rem;margin:2rem 0 .75rem}
.stand,.klein,.hinweis{color:var(--muted);font-size:.9rem}.liste{display:grid;gap:.5rem}
.liste button,.tage button,.zeiten button{font:inherit;color:var(--ink);background:#fff;border:1px solid var(--line);border-radius:.5rem;padding:.6rem .8rem;text-align:left;cursor:pointer;min-height:44px}
.liste button small{display:block;color:var(--muted)}
.tage{display:flex;flex-wrap:wrap;gap:.4rem}.zeiten{display:flex;flex-wrap:wrap;gap:.4rem;margin-top:.75rem}
button[aria-pressed=true]{border-color:var(--accent);background:var(--accent-bg);outline:2px solid var(--accent);outline-offset:-2px}
button:focus-visible,input:focus-visible,textarea:focus-visible{outline:3px solid var(--accent);outline-offset:2px}
label{display:block;margin:.8rem 0 .25rem;font-weight:600}input,textarea{width:100%;font:inherit;padding:.55rem .7rem;border:1px solid #8d8a84;border-radius:.4rem;background:#fff;color:var(--ink)}
.knoepfe{display:flex;flex-wrap:wrap;gap:.6rem;margin-top:1rem}.knoepfe button{font:inherit;font-weight:600;border-radius:.5rem;padding:.7rem 1rem;min-height:44px;cursor:pointer;border:1px solid var(--accent);background:var(--accent);color:#fff}
.knoepfe button.zweit{background:#fff;color:var(--accent)}.wahl{font-weight:600}.meldung{min-height:1.5em}.leer{color:var(--muted)}
@media (max-width:30rem){main{padding:1.25rem 1rem 3rem}h1{font-size:1.45rem}}
""";

    const string Js = """
(function(){
var D=JSON.parse(document.getElementById('daten').textContent);var typ=null,tag=null,zeit=null;
var $=function(id){return document.getElementById(id)};
if(D.hinweis)$('hinweis').textContent=D.hinweis;
var wt=['So','Mo','Di','Mi','Do','Fr','Sa'];
function d2(n){return(n<10?'0':'')+n}
function datum(iso){var p=iso.split('T')[0].split('-');var d=new Date(+p[0],+p[1]-1,+p[2]);return wt[d.getDay()]+' '+p[2]+'.'+p[1]+'.'}
function knopf(text,klein,an,fn){var b=document.createElement('button');b.type='button';b.textContent=text;if(klein){var s=document.createElement('small');s.textContent=klein;b.appendChild(s)}b.setAttribute('aria-pressed',an?'true':'false');b.addEventListener('click',fn);return b}
function zeigeTypen(){var c=$('typen');c.innerHTML='';if(!D.typen.length){c.innerHTML='<p class="leer">Zurzeit sind keine Termine buchbar.</p>';return}
D.typen.forEach(function(t){c.appendChild(knopf(t.name,t.dauer+' Minuten'+(t.ort?' · '+t.ort:'')+(t.beschreibung?' – '+t.beschreibung:''),typ===t,function(){typ=t;tag=null;zeit=null;alles()}))})}
function zeigeTage(){var c=$('tage');c.innerHTML='';$('zeiten').innerHTML='';if(!typ){c.innerHTML='<p class="leer">Wähle zuerst oben, was du buchen möchtest.</p>';return}
var tage=[];typ.zeiten.forEach(function(z){var d=z.split('T')[0];if(tage.indexOf(d)<0)tage.push(d)});
if(!tage.length){c.innerHTML='<p class="leer">In den nächsten Wochen ist leider nichts frei.</p>';return}
tage.forEach(function(d){c.appendChild(knopf(datum(d),null,tag===d,function(){tag=d;zeit=null;alles()}))});
if(tag){var z=$('zeiten');typ.zeiten.filter(function(x){return x.indexOf(tag)===0}).forEach(function(x){z.appendChild(knopf(x.split('T')[1],null,zeit===x,function(){zeit=x;alles()}))})}}
function zeigeWahl(){$('wahl').textContent=zeit?('Gewählt: '+typ.name+', '+datum(zeit)+' um '+zeit.split('T')[1]+' Uhr'):'Noch keine Zeit gewählt.'}
function alles(){zeigeTypen();zeigeTage();zeigeWahl()}
function esc(s){return String(s).replace(/\\/g,'\\\\').replace(/;/g,'\\;').replace(/,/g,'\\,').replace(/\r?\n/g,'\\n').replace(/\r/g,'')}
function fold(l){var o='',n=0,max=75;for(var ch of l){var c=ch.codePointAt(0),b=c<128?1:c<2048?2:c<65536?3:4;if(n+b>max){o+='\r\n ';n=0;max=74}o+=ch;n+=b}return o}
var VTZ=['BEGIN:VTIMEZONE','TZID:Europe/Berlin','BEGIN:DAYLIGHT','TZOFFSETFROM:+0100','TZOFFSETTO:+0200','TZNAME:CEST','DTSTART:19700329T020000','RRULE:FREQ=YEARLY;BYMONTH=3;BYDAY=-1SU','END:DAYLIGHT',
'BEGIN:STANDARD','TZOFFSETFROM:+0200','TZOFFSETTO:+0100','TZNAME:CET','DTSTART:19701025T030000','RRULE:FREQ=YEARLY;BYMONTH=10;BYDAY=-1SU','END:STANDARD','END:VTIMEZONE'];
function ics(){var a=zeit.replace(/[-:]/g,'')+'00';var p=zeit.split(/[-T:]/);var s=new Date(Date.UTC(+p[0],+p[1]-1,+p[2],+p[3],+p[4])+typ.dauer*60000);
var e=s.getUTCFullYear()+d2(s.getUTCMonth()+1)+d2(s.getUTCDate())+'T'+d2(s.getUTCHours())+d2(s.getUTCMinutes())+'00';var now=new Date();
var st=now.getUTCFullYear()+d2(now.getUTCMonth()+1)+d2(now.getUTCDate())+'T'+d2(now.getUTCHours())+d2(now.getUTCMinutes())+d2(now.getUTCSeconds())+'Z';
var desc='Name: '+$('name').value.trim()+'\nE-Mail: '+$('email').value.trim()+'\nTelefon: '+$('telefon').value.trim()+'\nTyp: '+typ.id+($('notiz').value.trim()?'\nNotiz: '+$('notiz').value.trim():'');
return['BEGIN:VCALENDAR','VERSION:2.0','PRODID:-//Terminanfrage//DE','CALSCALE:GREGORIAN','METHOD:PUBLISH'].concat(VTZ,['BEGIN:VEVENT','UID:anfrage-'+Date.now()+'-'+Math.floor(Math.random()*1e6),'DTSTAMP:'+st,'DTSTART;TZID=Europe/Berlin:'+a,'DTEND;TZID=Europe/Berlin:'+e,
'SUMMARY:'+esc('Terminanfrage: '+typ.name+' – '+$('name').value.trim()),'DESCRIPTION:'+esc(desc),(typ.ort?'LOCATION:'+esc(typ.ort):null),'END:VEVENT','END:VCALENDAR']).filter(Boolean).map(fold).join('\r\n')+'\r\n'}
function pruefe(){var m=$('meldung');if(!zeit){m.textContent='Bitte zuerst Tag und Uhrzeit wählen.';return false}
if(!$('name').value.trim()){m.textContent='Bitte deinen Namen eintragen.';$('name').focus();return false}
if(!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test($('email').value.trim())){m.textContent='Bitte eine gültige E-Mail-Adresse eintragen.';$('email').focus();return false}m.textContent='';return true}
$('ics').addEventListener('click',function(){if(!pruefe())return;var b=new Blob([ics()],{type:'text/calendar'});var u=URL.createObjectURL(b);var l=document.createElement('a');l.href=u;l.download='terminanfrage.ics';document.body.appendChild(l);l.click();l.remove();
$('meldung').textContent='Die Datei „terminanfrage.ics“ ist gespeichert. Schick sie per E-Mail an '+(D.email||'uns')+' – erst dann kommt die Anfrage an.'});
if($('mail'))$('mail').addEventListener('click',function(){if(!pruefe())return;var t='Terminanfrage: '+typ.name+', '+datum(zeit)+' um '+zeit.split('T')[1]+' Uhr';
var body='Hallo,\n\nich möchte gern diesen Termin anfragen:\n'+typ.name+', '+datum(zeit)+' '+zeit.split('T')[0].split('-').reverse().join('.')+' um '+zeit.split('T')[1]+' Uhr\n\nName: '+$('name').value.trim()+'\nE-Mail: '+$('email').value.trim()+'\nTelefon: '+$('telefon').value.trim()+'\n'+($('notiz').value.trim()?'\n'+$('notiz').value.trim()+'\n':'');
location.href='mailto:'+encodeURIComponent(D.email)+'?subject='+encodeURIComponent(t)+'&body='+encodeURIComponent(body);$('meldung').textContent='Dein E-Mail-Programm öffnet einen Entwurf – erst mit „Senden“ geht die Anfrage raus.'});
alles();window.__terminDaten=D;
})();
""";
}
