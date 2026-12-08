// Oberfläche der App. Baut die Seiten aus Plan.kt mit normalen Android-Ansichten, ohne weitere Bibliotheken.
package PAKET

import android.annotation.SuppressLint
import android.app.Activity
import android.content.ActivityNotFoundException // wenn:oeffnen
import android.content.Context
import android.content.Intent // wenn:oeffnen
import android.content.res.ColorStateList
import android.content.res.Configuration
import android.graphics.Paint
import android.graphics.Typeface
import android.graphics.drawable.Drawable
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.graphics.drawable.StateListDrawable
import android.net.Uri // wenn:oeffnen
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.os.VibrationEffect // wenn:vibrieren
import android.os.Vibrator // wenn:vibrieren
import android.text.Editable
import android.text.InputFilter
import android.text.InputType
import android.text.TextWatcher
import android.view.GestureDetector
import android.view.Gravity
import android.view.InputDevice
import android.view.KeyEvent
import android.view.MotionEvent
import android.view.View
import android.view.ViewConfiguration
import android.view.ViewGroup
import android.view.WindowInsets
import android.view.WindowManager
import android.widget.Button
import android.widget.EditText
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.ProgressBar
import android.widget.ScrollView
import android.widget.Switch
import android.widget.TextView
import android.widget.Toast
import android.window.OnBackInvokedDispatcher
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

@Suppress("DEPRECATION")
class MainActivity : Activity() {
    private val tv = GERAET == "tv"
    private val amArm = GERAET == "uhr"
    private lateinit var lauf: Lauf
    private lateinit var rollen: ScrollView
    private lateinit var wischen: GestureDetector
    private val takt = Handler(Looper.getMainLooper())
    private val auffrischen = ArrayList<() -> Unit>()
    private val wege = ArrayList<() -> List<List<View>>>()
    private var gezeigt = ""
    private var stand = 0L
    private var bild = 0
    private var bildSeit = 0L
    private var bildPause = false

    private fun jetzt() = System.currentTimeMillis() / 1000
    private fun dp(n: Int) = Math.round(n * resources.displayMetrics.density)
    private fun farbe(id: Int) = getColor(id)

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        lauf = Lauf(PLAN) { SimpleDateFormat(if (it == "heute") "dd.MM.yyyy" else "HH:mm", Locale.GERMANY).format(Date()) }
        stand = lauf.laden(getPreferences(Context.MODE_PRIVATE).getString("stand", "") ?: "")
        if (stand < 0) stand = jetzt()
        wischen = GestureDetector(this, object : GestureDetector.SimpleOnGestureListener() {
            override fun onFling(von: MotionEvent?, bis: MotionEvent, x: Float, y: Float): Boolean {
                if (!amArm || von == null || bis.x - von.x < dp(60) || Math.abs(y) > x) return false
                zurueck()
                return true
            }
        })
        if (Build.VERSION.SDK_INT >= 33) onBackInvokedDispatcher.registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_DEFAULT) { zurueck() }
        lauf.starten()
        nachher()
    }

    override fun onResume() { super.onResume(); sekunde.run() }
    override fun onPause() { super.onPause(); takt.removeCallbacks(sekunde); sichern() }
    override fun onConfigurationChanged(neu: Configuration) { super.onConfigurationChanged(neu); gezeigt = ""; nachher() }
    private fun sichern() = getPreferences(Context.MODE_PRIVATE).edit().putString("stand", lauf.sichern(stand)).apply()
    private fun zurueck() { lauf.zurueck(); nachher() }

    // Nur für Android 8 bis 12. Ab Android 13 kommt „Zurück“ über onBackInvokedDispatcher (siehe onCreate), das erkennt Lint nicht.
    @SuppressLint("GestureBackNavigation")
    @Deprecated("Bis Android 12")
    override fun onBackPressed() = zurueck()

    private val sekunde = object : Runnable {
        override fun run() {
            val n = jetzt()
            if (lauf.timer && n > stand) { lauf.takt(n - stand); stand = n; nachher() }
            if (!lauf.timer) stand = n
            val dia = PLAN.seiten.first { it.id == lauf.seite }.teile.firstOrNull { it.art == "diashow" }
            if (dia != null && !bildPause && n - bildSeit >= dia.zahl) { bild = (bild + 1) % BILDER.size; bildSeit = n; auffrischen.forEach { it() } }
            takt.postDelayed(this, 1000 - System.currentTimeMillis() % 1000)
        }
    }

    /** Nach jeder Bedienung: Seite wechseln oder auffrischen, Wirkungen ausführen, merken. */
    private fun nachher() {
        if (gezeigt != lauf.seite) seiteBauen() else auffrischen.forEach { it() }
        val w = lauf.wirkung.toList()
        lauf.wirkung.clear()
        for (x in w) when {
            x.startsWith("meldung:") -> Toast.makeText(this, x.substring(8), Toast.LENGTH_LONG).show()
            x == "vibrieren" -> getSystemService(Vibrator::class.java)?.vibrate(VibrationEffect.createOneShot(300, VibrationEffect.DEFAULT_AMPLITUDE)) // wenn:vibrieren
            x.startsWith("oeffnen:") -> try { startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(x.substring(8)))) } catch (e: ActivityNotFoundException) { Toast.makeText(this, "Auf diesem Gerät fehlt eine App, die Internetseiten öffnet.", Toast.LENGTH_LONG).show() } // wenn:oeffnen
            x == "ende" -> finish()
        }
        sichern()
    }

    private fun seiteBauen() {
        gezeigt = lauf.seite
        auffrischen.clear()
        wege.clear()
        bildSeit = jetzt()
        val s = PLAN.seiten.first { it.id == gezeigt }
        title = s.name
        window.decorView.setBackgroundColor(farbe(R.color.grund))
        if (s.wach) window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON) else window.clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        val voll = s.teile.size == 1 && s.teile[0].art == "diashow"
        val spalte = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; if (amArm) gravity = Gravity.CENTER_HORIZONTAL }
        var reihe = ArrayList<Teil>()
        val reihen = ArrayList<List<Teil>>()
        fun allein(t: Teil) = t.art == "liste" || t.art == "bild" || t.art == "diashow" || t.art == "titel"
        for (t in s.teile) if (t.neben && reihe.isNotEmpty() && !allein(t) && !allein(reihe[0])) reihe.add(t) else { reihe = arrayListOf(t); reihen.add(reihe) }
        for (r in reihen) {
            val abstand = LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT).apply { if (!voll) bottomMargin = dp(if (amArm) 6 else 12) }
            if (r.size == 1) { spalte.addView(teilBauen(r[0], voll), abstand); continue }
            val zeile = LinearLayout(this).apply { gravity = Gravity.CENTER_VERTICAL }
            r.forEachIndexed { i, t -> zeile.addView(teilBauen(t, false), LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f).apply { if (i > 0) marginStart = dp(8) }) }
            spalte.addView(zeile, abstand)
            val ziele = (0 until zeile.childCount).map { zeile.getChildAt(it) }.flatMap { if (it is ViewGroup) (0 until it.childCount).map(it::getChildAt) else listOf(it) }.filter { it.isFocusable }
            if (ziele.isNotEmpty()) { repeat(r.count { it.art in WAEHLBAR }) { wege.removeAt(wege.size - 1) }; wege.add { listOf(ziele) } }
        }
        rollen = ScrollView(this).apply { isFillViewport = true; clipToPadding = false; isVerticalScrollBarEnabled = !tv; addView(spalte) }
        val breite = resources.configuration.screenWidthDp
        val (seitlich, oben) = when {
            voll -> 0 to 0
            tv -> 48 to 27
            amArm && resources.configuration.isScreenRound -> breite * 12 / 100 to breite * 20 / 100
            amArm -> 8 to 16
            else -> maxOf(16, (breite - 640) / 2) to 16
        }
        rollen.setOnApplyWindowInsetsListener { v, i ->
            if (Build.VERSION.SDK_INT >= 30 && !voll && !amArm) { val r = i.getInsets(WindowInsets.Type.systemBars() or WindowInsets.Type.displayCutout() or WindowInsets.Type.ime()); v.setPadding(dp(seitlich) + r.left, dp(oben) + r.top, dp(seitlich) + r.right, dp(oben) + r.bottom) }
            i
        }
        rollen.setPadding(dp(seitlich), dp(oben), dp(seitlich), dp(oben))
        setContentView(rollen)
        auffrischen.forEach { it() }
        if (tv) wege.flatMap { it() }.firstOrNull()?.firstOrNull()?.requestFocus()
    }

    private fun flaeche(grund: Int, rand: Int?): Drawable {
        fun form(strich: Int?, dick: Int) = GradientDrawable().apply { setColor(grund); cornerRadius = dp(if (amArm) 24 else 12).toFloat(); if (strich != null) setStroke(dp(dick), strich) }
        val zustand = StateListDrawable().apply { addState(intArrayOf(android.R.attr.state_focused), form(farbe(R.color.text), 4)); addState(intArrayOf(), form(rand, 1)) }
        return RippleDrawable(ColorStateList.valueOf(farbe(R.color.leise) and 0x55ffffff), zustand, null)
    }
    private fun schrift(t: TextView, sp: Int, ton: Int = R.color.text) = t.apply { textSize = (if (tv) sp * 3 / 2 else sp).toFloat(); setTextColor(farbe(ton)); if (amArm) gravity = Gravity.CENTER }
    private fun beschriftet(text: TextView, feld: View) = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; addView(text); addView(feld, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT)) }

    private fun teilBauen(t: Teil, voll: Boolean): View {
        fun text(v: TextView) { auffrischen.add { val x = lauf.fuelle(t.text); if (v.text.toString() != x) v.text = x } }
        when (t.art) {
            "titel" -> return schrift(TextView(this), if (amArm) 16 else 26).apply { typeface = Typeface.DEFAULT_BOLD; if (Build.VERSION.SDK_INT >= 28) isAccessibilityHeading = true; text(this) }
            "text" -> return schrift(TextView(this), if (amArm) 14 else 16, R.color.leise).apply { text(this) }
            "gross" -> return schrift(TextView(this), if (amArm) 40 else 48).apply { typeface = Typeface.create("sans-serif-medium", Typeface.NORMAL); fontFeatureSettings = "tnum"; text(this) }
            "knopf" -> return schrift(Button(this), if (amArm) 15 else 16, if (t.haupt) R.color.auf_akzent else R.color.text).apply {
                isAllCaps = false
                stateListAnimator = null
                minHeight = dp(if (tv) 56 else 48)
                minimumHeight = minHeight
                background = if (t.haupt) flaeche(farbe(R.color.akzent), null) else flaeche(farbe(R.color.flaeche), farbe(R.color.rand))
                setPadding(dp(12), dp(8), dp(12), dp(8))
                setOnClickListener { lauf.tippen(t.id); nachher() }
                text(this)
                wege.add { listOf(listOf(this)) }
            }
            "eingabe", "zahlfeld" -> {
                val feld = schrift(EditText(this), 16) as EditText
                feld.id = View.generateViewId()
                feld.background = flaeche(farbe(R.color.flaeche), farbe(R.color.rand))
                feld.setPadding(dp(12), dp(8), dp(12), dp(8))
                feld.minHeight = dp(48)
                feld.filters = arrayOf(InputFilter.LengthFilter(if (t.art == "zahlfeld") 13 else 500))
                feld.inputType = if (t.art == "zahlfeld") InputType.TYPE_CLASS_PHONE else InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_SENTENCES or InputType.TYPE_TEXT_FLAG_MULTI_LINE
                feld.addTextChangedListener(object : TextWatcher {
                    override fun beforeTextChanged(s: CharSequence?, a: Int, b: Int, c: Int) = Unit
                    override fun onTextChanged(s: CharSequence?, a: Int, b: Int, c: Int) = Unit
                    override fun afterTextChanged(s: Editable?) { if (lauf.werte[t.ziel] != s.toString()) { lauf.eingabe(t.ziel, s.toString()); nachher() } }
                })
                auffrischen.add { val w = lauf.werte.getValue(t.ziel); if (feld.text.toString() != w) { feld.setText(w); feld.setSelection(feld.text.length) } }
                wege.add { listOf(listOf(feld)) }
                return beschriftet(schrift(TextView(this), 14, R.color.leise).apply { labelFor = feld.id; text(this) }, feld)
            }
            "schalter" -> return (schrift(Switch(this), 16) as Switch).apply {
                minHeight = dp(48)
                background = flaeche(farbe(R.color.grund), null)
                setPadding(dp(8), 0, dp(8), 0)
                setOnCheckedChangeListener { _, an -> val w = if (an) "ja" else "nein"; if (lauf.werte[t.ziel] != w) { lauf.eingabe(t.ziel, w); nachher() } }
                auffrischen.add { isChecked = lauf.werte[t.ziel] == "ja" }
                text(this)
                wege.add { listOf(listOf(this)) }
            }
            "fortschritt" -> {
                val balken = ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal).apply { max = t.zahl; progressTintList = ColorStateList.valueOf(farbe(R.color.akzent)) }
                auffrischen.add { balken.progress = ((Lauf.zahl(lauf.werte.getValue(t.ziel)) ?: 0L) / 100).coerceIn(0L, t.zahl.toLong()).toInt() }
                return beschriftet(schrift(TextView(this), 14, R.color.leise).apply { text(this) }, balken)
            }
            "liste" -> return listeBauen(t)
            else -> return ImageView(this).apply {
                adjustViewBounds = !voll
                scaleType = ImageView.ScaleType.FIT_CENTER
                if (voll) minimumHeight = resources.displayMetrics.heightPixels
                if (t.art == "bild") { val b = BILDER.getValue(t.ziel); setImageResource(b.res); contentDescription = t.text; return@apply }
                isFocusable = true
                setOnClickListener { bildPause = !bildPause; bildSeit = jetzt(); Toast.makeText(context, if (bildPause) "Diashow angehalten" else "Diashow läuft", Toast.LENGTH_SHORT).show() }
                auffrischen.add { val b = BILDER.values.elementAt(bild % BILDER.size); if (tag != b.res) { tag = b.res; setImageResource(b.res); contentDescription = b.name } }
                wege.add { listOf(listOf(this)) }
            }
        }
    }

    private fun listeBauen(t: Teil): View {
        val kasten = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        val waehlbar = PLAN.regeln.any { it.wenn == "zeile" && it.ziel == t.id }
        var alt: String? = null
        auffrischen.add {
            val zeilen = lauf.listen.getValue(t.ziel)
            val neu = zeilen.joinToString("\n") { "" + it.h + it.f }
            if (neu == alt) return@add
            alt = neu
            val fokus = (0 until kasten.childCount).firstOrNull { kasten.getChildAt(it).isFocused } ?: -1
            kasten.removeAllViews()
            if (zeilen.isEmpty() && t.text != "") kasten.addView(schrift(TextView(this), 16, R.color.leise).apply { text = lauf.fuelle(t.text) })
            zeilen.forEachIndexed { i, z ->
                val eintrag = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; minimumHeight = dp(if (tv) 60 else 48); gravity = Gravity.CENTER_VERTICAL; background = flaeche(farbe(R.color.flaeche), farbe(R.color.rand)); setPadding(dp(16), dp(8), dp(16), dp(8)) }
                eintrag.addView(schrift(TextView(this), if (amArm) 15 else 16, if (z.h) R.color.leise else R.color.text).apply { text = if (z.h) "✓ " + z.f[0] else z.f[0]; if (z.h) paintFlags = paintFlags or Paint.STRIKE_THRU_TEXT_FLAG })
                val rest = z.f.drop(1).filter { it != "" && !it.startsWith("https://") }.joinToString(" · ")
                if (rest != "") eintrag.addView(schrift(TextView(this), 14, R.color.leise).apply { text = rest; maxLines = 2 })
                if (waehlbar || tv) eintrag.isFocusable = true
                if (waehlbar) eintrag.setOnClickListener { lauf.zeileTippen(t.id, i); nachher() }
                kasten.addView(eintrag, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT).apply { bottomMargin = dp(6) })
            }
            if (fokus >= 0 && zeilen.isNotEmpty()) kasten.getChildAt(minOf(fokus, zeilen.size - 1)).requestFocus()
        }
        wege.add { (0 until kasten.childCount).map { kasten.getChildAt(it) }.filter { it.isFocusable }.map { listOf(it) } }
        return kasten
    }

    /** Steuerkreuz am Fernseher: links und rechts in der Zeile, hoch und runter zur nächsten Zeile an dieselbe Stelle. */
    override fun dispatchKeyEvent(e: KeyEvent): Boolean {
        val richtung = e.keyCode in KeyEvent.KEYCODE_DPAD_UP..KeyEvent.KEYCODE_DPAD_RIGHT
        if (!tv || !richtung) return super.dispatchKeyEvent(e)
        if (e.action != KeyEvent.ACTION_DOWN) return true
        val r = wege.flatMap { it() }
        val z = r.indexOfFirst { currentFocus in it }
        if (z < 0) { r.firstOrNull()?.firstOrNull()?.requestFocus(); return true }
        val s = r[z].indexOf(currentFocus)
        val hoch = e.keyCode == KeyEvent.KEYCODE_DPAD_UP
        when (e.keyCode) {
            KeyEvent.KEYCODE_DPAD_LEFT -> r[z][maxOf(0, s - 1)].requestFocus()
            KeyEvent.KEYCODE_DPAD_RIGHT -> r[z][minOf(r[z].size - 1, s + 1)].requestFocus()
            else -> { val n = if (hoch) z - 1 else z + 1; if (n in r.indices) r[n][minOf(s, r[n].size - 1)].requestFocus() else rollen.smoothScrollBy(0, dp(if (hoch) -200 else 200)) }
        }
        return true
    }

    /** Krone der Uhr rollt die Seite. */
    override fun dispatchGenericMotionEvent(e: MotionEvent): Boolean {
        if (e.action != MotionEvent.ACTION_SCROLL || !e.isFromSource(InputDevice.SOURCE_ROTARY_ENCODER)) return super.dispatchGenericMotionEvent(e)
        rollen.scrollBy(0, Math.round(-e.getAxisValue(MotionEvent.AXIS_SCROLL) * ViewConfiguration.get(this).scaledVerticalScrollFactor))
        return true
    }
    override fun dispatchTouchEvent(e: MotionEvent): Boolean = wischen.onTouchEvent(e) || super.dispatchTouchEvent(e)

    private companion object { val WAEHLBAR = setOf("knopf", "eingabe", "zahlfeld", "schalter") }
}
