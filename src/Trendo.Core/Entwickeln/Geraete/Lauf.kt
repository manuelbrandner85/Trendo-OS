// Regeln der App, ohne Android. Dieselbe Logik läuft im Trendo-Studio und in der Web-App (lauf.js).
package PAKET

import java.math.BigInteger

class Wert(val id: String, val art: String, val start: String, val merken: Boolean)
class Liste(val id: String, val felder: List<String>, val merken: Boolean, val start: List<List<String>>)
class Bild(val name: String, val res: Int)
class Teil(val id: String, val art: String, val text: String, val ziel: String = "", val zahl: Int = 0, val neben: Boolean = false, val haupt: Boolean = false)
class Seite(val id: String, val name: String, val wach: Boolean, val teile: List<Teil>)
class Tat(val was: String, val ziel: String = "", val text: String = "")
class Falls(val wert: String, val op: String, val zu: String)
class Regel(val wenn: String, val ziel: String, val falls: Falls?, val dann: List<Tat>)
class Plan(val werte: List<Wert>, val listen: List<Liste>, val seiten: List<Seite>, val regeln: List<Regel>)
class Zeile(var f: List<String>, var h: Boolean = false)

class Lauf(private val p: Plan, private val uhr: (String) -> String) {
    private val weg = ArrayList<String>()
    private var zeile: Zeile? = null
    private var liste: MutableList<Zeile>? = null
    private var ab = 0
    private var arbeit = 0
    private var auf = false
    val werte = HashMap<String, String>()
    val listen = HashMap<String, MutableList<Zeile>>()
    var seite = p.seiten[0].id
        private set
    var timer = false
        private set

    /** Was die Oberfläche tun soll: „meldung:…“, „vibrieren“, „oeffnen:…“, „ende“. */
    val wirkung = ArrayList<String>()

    init {
        for (w in p.werte) werte[w.id] = w.start
        for (l in p.listen) listen[l.id] = l.start.mapTo(ArrayList()) { Zeile(it) }
    }

    /** Je Bedienung bleiben höchstens die letzten zehn Wirkungen, es öffnet sich höchstens eine Adresse, und die Rechenarbeit ist begrenzt. */
    private fun beginn() { ab = wirkung.size; arbeit = 0; auf = false }
    private fun wirke(w: String) { if (w.startsWith("oeffnen:")) { if (auf) return; auf = true }; if (wirkung.size - ab >= 10) wirkung.removeAt(if (wirkung[ab].startsWith("oeffnen:")) ab + 1 else ab); wirkung.add(w) }
    fun starten() { beginn(); ereignis("start", "", -1); ereignis("seite", seite, -1) }
    fun tippen(teil: String) { beginn(); ereignis("tippen", teil, -1) }
    fun zeileTippen(teil: String, nr: Int) { beginn(); ereignis("zeile", teil, nr) }
    fun eingabe(wert: String, text: String) { beginn(); if (setze(wert, text)) ereignis("aendert", wert, -1) }
    fun zurueck() { beginn(); if (heim()) ereignis("seite", seite, -1) }

    /** Holt vergangene Sekunden nach, höchstens einen Tag. */
    fun takt(sekunden: Long) {
        beginn()
        var i = 0L
        while (i < minOf(sekunden, 86_400L) && timer) { ereignis("takt", "", -1); i++ }
    }

    private fun wert(key: String): String? {
        arbeit++
        if (key == "heute" || key == "uhrzeit") return uhr(key)
        val vorn = key.substringBefore('.')
        val hinten = key.substringAfter('.', "")
        if (vorn == "zeile") return if (hinten.length == 1 && hinten[0] in '1'..'4') zeile?.f?.getOrNull(hinten[0] - '1') ?: "" else null
        werte[vorn]?.let { w ->
            return when (hinten) {
                "" -> w
                "zeit" -> zahl(w)?.let { zeit(it) } ?: w
                "geld" -> zahl(w)?.let { geld(it) } ?: w
                else -> null
            }
        }
        val l = listen[vorn] ?: return null
        arbeit += l.size
        if (hinten == "anzahl") return "" + l.size
        if (hinten == "offen") return "" + l.count { !it.h }
        if (hinten.length != 6 || !hinten.startsWith("summe") || hinten[5] !in '1'..'4') return null
        return geld(l.sumOf { z -> z.f.getOrNull(hinten[5] - '1')?.let { zahl(it) } ?: 0L })
    }

    /** Ersetzt {namen} in einem Durchgang. Unbekanntes bleibt stehen. */
    fun fuelle(text: String): String = platz.replace(text) { wert(it.groupValues[1]) ?: it.value }

    private fun falls(f: Falls?): Boolean {
        if (f == null) return true
        val a = wert(f.wert) ?: ""
        if (f.op == "leer") return a == ""
        if (f.op == "nichtleer") return a != ""
        val b = fuelle(f.zu)
        val x = zahl(a)
        val y = zahl(b)
        if (x == null || y == null) return if (f.op == "gleich") a == b else f.op == "ungleich" && a != b
        return when (f.op) {
            "gleich" -> x == y
            "ungleich" -> x != y
            "groesser" -> x > y
            "kleiner" -> x < y
            "mindestens" -> x >= y
            else -> x <= y
        }
    }

    private fun setze(id: String, neu: String): Boolean { val t = kurz(neu); if (werte[id] == t) return false; werte[id] = t; return true }
    private fun halt(meldung: String): Boolean { wirke("meldung:$meldung"); return false }
    private fun heim(): Boolean { if (weg.isEmpty()) { wirke("ende"); return false }; seite = weg.removeAt(weg.size - 1); return true }
    private fun verloren() { val z = zeile; if (z != null && liste?.contains(z) != true) zeile = null }
    private fun spalten(anzahl: Int, text: String): List<String> { val t = text.split('|'); return List(anzahl) { i -> if (i < t.size) kurz(fuelle(t[i]).trim(' ')) else "" } }

    private fun ereignis(wenn: String, ziel: String, nr: Int) {
        if (wenn == "zeile") {
            val l = listen.getValue(p.seiten.flatMap { it.teile }.first { it.id == ziel }.ziel)
            if (nr !in l.indices) return
            liste = l
            zeile = l[nr]
        }
        val offen = ArrayDeque<Pair<String, String>>()
        offen.addLast(wenn to ziel)
        var schritte = 0
        while (offen.isNotEmpty()) {
            if (++schritte > 50) { kreis(wenn); return }
            val (w, z) = offen.removeFirst()
            for (r in p.regeln.filter { it.wenn == w && it.ziel == z && falls(it.falls) }) for (t in r.dann) {
                if (++arbeit > 2_000_000) { kreis(wenn); return }
                if (!tue(t, offen)) return
            }
        }
    }
    private fun kreis(wenn: String) { if (wenn == "takt") timer = false; halt("Die Regeln drehen sich im Kreis.") }

    private fun tue(t: Tat, offen: ArrayDeque<Pair<String, String>>): Boolean {
        when (t.was) {
            "setze" -> {
                var w = fuelle(t.text)
                when (p.werte.first { it.id == t.ziel }.art) {
                    "zahl" -> w = zahlText(zahl(w) ?: return halt(KEINE_ZAHL))
                    "janein" -> w = if (w == "ja") "ja" else "nein"
                }
                if (setze(t.ziel, w)) offen.addLast("aendert" to t.ziel)
            }
            "plus", "minus", "mal", "geteilt" -> {
                val a = BigInteger.valueOf(zahl(werte.getValue(t.ziel)) ?: return halt(KEINE_ZAHL))
                val b = BigInteger.valueOf(zahl(fuelle(t.text)) ?: return halt(KEINE_ZAHL))
                if (t.was == "geteilt" && b.signum() == 0) return halt("Durch null teilen geht nicht.")
                val hundert = BigInteger.valueOf(100)
                val n = when (t.was) { "plus" -> a + b; "minus" -> a - b; "mal" -> runde(a * b, hundert); else -> runde(a * hundert, b) }
                if (n.abs() > BigInteger.valueOf(99_999_999_999L)) return halt("Die Zahl ist zu groß.")
                if (setze(t.ziel, zahlText(n.toLong()))) offen.addLast("aendert" to t.ziel)
            }
            "umschalten" -> { setze(t.ziel, if (werte[t.ziel] == "ja") "nein" else "ja"); offen.addLast("aendert" to t.ziel) }
            "liste_dazu" -> {
                val l = listen.getValue(t.ziel)
                val f = spalten(p.listen.first { it.id == t.ziel }.felder.size, t.text)
                if (f[0] == "") return halt(LEER)
                if (l.size >= 500) return halt("Die Liste ist voll.")
                l.add(Zeile(f))
            }
            "liste_leeren" -> { listen.getValue(t.ziel).clear(); verloren() }
            "liste_erledigte" -> { listen.getValue(t.ziel).removeAll { it.h }; verloren() }
            "zeile_haken", "zeile_weg", "zeile_aendern" -> {
                val z = zeile ?: return halt("Bitte zuerst eine Zeile wählen.")
                when (t.was) {
                    "zeile_haken" -> z.h = !z.h
                    "zeile_weg" -> { liste?.remove(z); verloren() }
                    else -> { val f = spalten(z.f.size, t.text); if (f[0] == "") return halt(LEER); z.f = f }
                }
            }
            "seite" -> if (t.ziel != seite) { weg.add(seite); if (weg.size > 20) weg.removeAt(0); seite = t.ziel; offen.addLast("seite" to seite) }
            "zurueck" -> if (heim()) offen.addLast("seite" to seite)
            "meldung" -> wirke("meldung:" + kurz(fuelle(t.text)))
            "timer_start" -> timer = true
            "timer_stop" -> timer = false
            "vibrieren" -> wirke("vibrieren")
            else -> { val u = fuelle(t.text); if (!adresseGut(u)) return halt("Diese Adresse lässt sich nicht öffnen. Sie muss mit https:// anfangen."); wirke("oeffnen:$u") }
        }
        return true
    }

    /** Alles, was gemerkt werden soll. „stand“ ist die Uhrzeit in Sekunden, damit ein laufender Timer nach dem Wiederöffnen stimmt. */
    fun sichern(stand: Long): String = buildString {
        for (w in p.werte) if (w.merken) append("w\t" + w.id + "\t" + mask(werte.getValue(w.id)) + "\n")
        for (l in p.listen) if (l.merken) {
            append("l\t" + l.id + "\n")
            for (z in listen.getValue(l.id)) append("z\t" + l.id + "\t" + (if (z.h) "1" else "0") + z.f.joinToString("") { "\t" + mask(it) } + "\n")
        }
        if (timer) append("t\t$stand\n")
    }

    /** Liest Gemerktes ein. Was nicht mehr passt, wird ausgelassen. Antwort: Stand des Timers oder -1. */
    fun laden(text: String): Long {
        var stand = -1L
        for (zeile in text.split('\n')) {
            val t = zeile.split('\t')
            if (t.size < 2) continue
            val l = p.listen.firstOrNull { it.id == t[1] && it.merken }
            if (t[0] == "w" && t.size == 3 && p.werte.any { it.id == t[1] && it.merken }) werte[t[1]] = kurz(frei(t[2]))
            else if (t[0] == "l" && l != null) listen.getValue(l.id).clear()
            else if (t[0] == "z" && l != null && t.size == 3 + l.felder.size && listen.getValue(l.id).size < 500) listen.getValue(l.id).add(Zeile(t.drop(3).map { kurz(frei(it)) }, t[2] == "1"))
            else if (t[0] == "t" && t[1].length in 1..12 && t[1].all { it in '0'..'9' }) { timer = true; stand = t[1].toLong() }
        }
        return stand
    }

    companion object {
        private const val KEINE_ZAHL = "Bitte eine Zahl eintragen, zum Beispiel 12,50."
        private const val LEER = "Bitte zuerst ausfüllen."
        private val platz = Regex("\\{([a-z][a-z0-9_]*(?:\\.[a-z0-9]+)?)\\}")
        private val zahlForm = Regex("(-?)([0-9]{1,9})(?:[.,]([0-9]{1,2}))?")
        private val adressForm = Regex("https://[A-Za-z0-9.-]+(:[0-9]{1,5})?([/?#].*)?")

        /** Zahl in Hundertsteln oder null. */
        fun zahl(t: String): Long? {
            val (minus, ganz, rest) = (zahlForm.matchEntire(t.trim(' ')) ?: return null).destructured
            val n = ganz.toLong() * 100 + rest.padEnd(2, '0').toLong()
            return if (minus == "-") -n else n
        }
        private fun zwei(n: Long) = n.toString().padStart(2, '0')
        private fun zahlText(n: Long): String { val a = Math.abs(n); val k = a % 100; return (if (n < 0) "-" else "") + a / 100 + (if (k == 0L) "" else if (k % 10 == 0L) "," + k / 10 else "," + zwei(k)) }
        private fun geld(n: Long): String { val a = Math.abs(n); return (if (n < 0) "-" else "") + a / 100 + "," + zwei(a % 100) }
        private fun zeit(n: Long): String { val s = maxOf(0L, n / 100); val h = s / 3600; return (if (h > 0) "$h:" + zwei(s / 60 % 60) else "" + s / 60) + ":" + zwei(s % 60) }
        private fun runde(a: BigInteger, b: BigInteger): BigInteger { val zwei = BigInteger.valueOf(2); val q = (zwei * a.abs() + b.abs()) / (zwei * b.abs()); return if (a.signum() * b.signum() < 0) q.negate() else q }
        private fun adresseGut(t: String) = t.length <= 500 && t.all { it in '!'..'~' && it !in "\"'<>\\^`{|}" } && adressForm.matches(t)
        private fun kurz(t: String): String { if (t.length <= 500) return t; val s = t.substring(0, 500); return if (s.last().isHighSurrogate()) s.dropLast(1) else s }
        private fun mask(s: String) = s.replace("\\", "\\\\").replace("\n", "\\n").replace("\r", "\\r").replace("\t", "\\t")
        private fun frei(s: String) = buildString { var i = 0; while (i < s.length) { val c = s[i++]; if (c != '\\' || i == s.length) append(c) else when (val d = s[i++]) { 'n' -> append('\n'); 'r' -> append('\r'); 't' -> append('\t'); else -> append(d) } } }
    }
}
