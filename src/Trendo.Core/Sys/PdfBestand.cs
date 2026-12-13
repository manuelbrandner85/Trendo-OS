using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;

namespace Trendo.Core.Sys;

/// <summary>Wie ein Werkzeug in eine PDF eingreift. <paramref name="Neu"/>: die Datei wird aus Seiten neu zusammengestellt (sonst an Ort und Stelle bearbeitet).
/// <paramref name="Alle"/>: alle Seiten bleiben. <paramref name="Folge"/>: nur diese eine Datei, in ihrer Reihenfolge. <paramref name="Schwaerzen"/>: Seiten werden geschwärzt.
/// <paramref name="Metadaten"/>: die Angaben zur Datei werden geändert.</summary>
public sealed record PdfEingriff(bool Neu, bool Alle = true, bool Folge = true, bool Schwaerzen = false, bool Metadaten = false);

/// <summary>T-0829e2 (B3): Was in einer PDF außer den Seiten steckt – und was davon ein Eingriff nicht erhalten kann. Formularfelder, Lesezeichen, interne Verweise,
/// Ebenen und (solange alle Seiten bleiben) Anlagen übernimmt <see cref="PdfUebernahme"/>; der Rest wird vor und nach dem Ausführen genannt.</summary>
public sealed record PdfBestand(bool Lesezeichen = false, int Anlagen = 0, bool Unterschrift = false, bool Skripte = false, bool Xfa = false, bool Struktur = false, bool Archiv = false, bool Zaehlung = false, bool Formular = false)
{
    public static PdfBestand Lesen(string path, string? password = null) { using var d = PdfOeffner.Open(path, PdfDocumentOpenMode.Import, password); return Von(d); }

    internal static PdfBestand Von(PdfDocument d)
    {
        var k = d.Internals.Catalog.Elements; static PdfItem? W(PdfItem? i) => PdfUebernahme.Wert(i);
        var namen = W(k["/Names"]) as PdfDictionary; var form = W(k["/AcroForm"]) as PdfDictionary; var unterschrift = false;
        var skripte = namen?.Elements.ContainsKey("/JavaScript") == true || k.ContainsKey("/AA") || form?.Elements.ContainsKey("/CO") == true || W(k["/OpenAction"]) is PdfDictionary a && a.Elements.GetName("/S") == "/JavaScript";
        foreach (var o in d.Internals.GetAllObjects().OfType<PdfDictionary>())
        {
            if (o.Elements.ContainsKey("/ByteRange") && o.Elements.ContainsKey("/Contents")) unterschrift = true;
            if (!skripte && o.Elements.ContainsKey("/AA") && (o.Elements.ContainsKey("/FT") || o.Elements.GetName("/Subtype") == "/Widget")) skripte = true;
        }
        return new(W(k["/Outlines"]) is PdfDictionary l && W(l.Elements["/First"]) is PdfDictionary, PdfUebernahme.AnlagenVon(d).Count, unterschrift, skripte, form?.Elements.ContainsKey("/XFA") == true,
            k.ContainsKey("/StructTreeRoot"), k.ContainsKey("/OutputIntents"), k.ContainsKey("/PageLabels"), form is not null && W(form.Elements["/Fields"]) is PdfArray { Elements.Count: > 0 });
    }

    /// <summary>Was dieser Eingriff nicht erhält, in Worten. Leer: nichts geht verloren.</summary>
    public List<string> Verlust(PdfEingriff e)
    {
        var l = new List<string>();
        if (Unterschrift) l.Add("digitale Unterschrift (gilt nach jeder Änderung nicht mehr)");
        if (!e.Neu) { if (e.Metadaten && Archiv) l.Add("PDF/A-Kennzeichnung"); return l; }
        if (Anlagen > 0 && (!e.Alle || e.Schwaerzen)) l.Add(Anlagen == 1 ? "1 angehängte Datei" : $"{Anlagen} angehängte Dateien");
        if (Formular && e.Schwaerzen) l.Add("Formularfelder auf geschwärzten Seiten (liegt ein Balken auf einem Feld, entfällt dasselbe Feld auch auf anderen Seiten)");
        if (Lesezeichen && e.Schwaerzen) l.Add("Lesezeichen auf geschwärzte Seiten"); else if (Lesezeichen && !e.Alle) l.Add("Lesezeichen auf fehlende Seiten");
        if (Skripte) l.Add("Berechnungen und Skripte im Formular");
        if (Xfa) l.Add("XFA-Teil des Formulars");
        if (Struktur) l.Add("Vorlese-Struktur für Screenreader");
        if (Archiv) l.Add("PDF/A-Kennzeichnung");
        if (Zaehlung && !(e.Alle && e.Folge && !e.Schwaerzen)) l.Add("eigene Seitenzählung");
        return l;
    }
}
