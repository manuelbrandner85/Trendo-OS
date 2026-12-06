using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Trendo.Core.Sys.Sichern;

/// <summary>T-0821c: Verschlüsselte Sicherungsdatei („.tsich“) nur mit der geprüften Bibliothek von .NET – AES-256-GCM (<see cref="AesGcm"/>) und
/// PBKDF2-SHA-256 (<see cref="Rfc2898DeriveBytes.Pbkdf2(byte[], byte[], int, HashAlgorithmName, int)"/>). Keine eigene Kryptografie.
/// Aufbau: Kopf (Kennung „TRSICH01“, Wiederholungen, Salz 16 Byte, Nonce-Anfang 8 Byte, Blockgröße) und danach Blöcke zu höchstens 1 MiB;
/// jeder Block hat eine eigene Nonce (Anfang + Blocknummer) und als Zusatzdaten Kopf, Blocknummer und „letzter Block“ – vertauschte, fehlende
/// oder abgeschnittene Blöcke fallen beim Lesen auf. Das Passwort wird nie gespeichert; ohne Passwort ist die Sicherung nicht lesbar.</summary>
public static class Tresor
{
    static readonly byte[] Kennung = "TRSICH01"u8.ToArray();
    public const int Wiederholungen = 600_000; // OWASP-Empfehlung für PBKDF2-HMAC-SHA256 (Stand 2023)
    public const int Block = 1 << 20;
    const int KopfLaenge = 8 + 4 + 16 + 8 + 4;
    public const string Endung = ".tsich";
    public const int MinPasswort = 10;

    /// <summary>Meldung, wenn das Passwort nicht passt oder die Datei verändert wurde (GCM kann beides nicht unterscheiden).</summary>
    public const string FalschOderVeraendert = "Das Passwort passt nicht, oder die Sicherungsdatei wurde verändert bzw. ist beschädigt. Es wurde nichts zurückgespielt.";

    public static string? PasswortProblem(string? pw) => (pw ?? "").Length < MinPasswort
        ? $"Das Passwort braucht mindestens {MinPasswort} Zeichen. Trendo speichert es nicht – ohne Passwort lässt sich die Sicherung nie wieder öffnen." : null;

    public static bool IstTresor(string datei)
    {
        try
        {
            using var f = File.OpenRead(datei);
            Span<byte> k = stackalloc byte[8];
            return f.Read(k) == 8 && k.SequenceEqual(Kennung);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    static byte[] Schluessel(string pw, byte[] salz, int wdh) => Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(pw), salz, wdh, HashAlgorithmName.SHA256, 32);

    static byte[] Aad(byte[] kopf, uint nr, bool letzter)
    {
        var a = new byte[kopf.Length + 5]; kopf.CopyTo(a, 0);
        BinaryPrimitives.WriteUInt32BigEndian(a.AsSpan(kopf.Length), nr); a[^1] = letzter ? (byte)1 : (byte)0;
        return a;
    }

    static byte[] Nonce(byte[] anfang, uint nr) { var n = new byte[12]; anfang.CopyTo(n, 0); BinaryPrimitives.WriteUInt32BigEndian(n.AsSpan(8), nr); return n; }

    /// <summary>Verschlüsselt <paramref name="klar"/> nach <paramref name="ziel"/>. <paramref name="wiederholungen"/> nur für Tests kleiner.</summary>
    public static void Verschluesseln(Stream klar, Stream ziel, string passwort, int wiederholungen = Wiederholungen)
    {
        using var w = new Schreiber(ziel, passwort, wiederholungen, offenLassen: true);
        klar.CopyTo(w);
    }

    /// <summary>Schreibender Stream: alles, was hineingeschrieben wird, landet verschlüsselt im Ziel (z. B. eine ZIP-Datei, die direkt verschlüsselt entsteht –
    /// nie unverschlüsselt auf dem Sicherungslaufwerk). Erst <see cref="Stream.Dispose()"/> schreibt den letzten Block; ohne ihn ist die Datei ungültig.</summary>
    public sealed class Schreiber : Stream
    {
        readonly Stream _ziel; readonly bool _offen; readonly byte[] _kopf; readonly byte[] _anfang; readonly AesGcm _gcm;
        readonly byte[] _puf = new byte[Block]; int _n; uint _nr; bool _zu;

        public Schreiber(Stream ziel, string passwort, int wiederholungen = Wiederholungen, bool offenLassen = false)
        {
            if (PasswortProblem(passwort) is { } p) throw new ArgumentException(p);
            _ziel = ziel; _offen = offenLassen;
            var salz = RandomNumberGenerator.GetBytes(16); _anfang = RandomNumberGenerator.GetBytes(8);
            _kopf = new byte[KopfLaenge];
            Kennung.CopyTo(_kopf, 0); BinaryPrimitives.WriteInt32BigEndian(_kopf.AsSpan(8), wiederholungen); salz.CopyTo(_kopf, 12); _anfang.CopyTo(_kopf, 28); BinaryPrimitives.WriteInt32BigEndian(_kopf.AsSpan(36), Block);
            var key = Schluessel(passwort, salz, wiederholungen);
            try { _gcm = new AesGcm(key, 16); } finally { CryptographicOperations.ZeroMemory(key); }
            _ziel.Write(_kopf);
        }

        void Raus(bool letzter)
        {
            var geheim = new byte[_n]; var tag = new byte[16];
            _gcm.Encrypt(Nonce(_anfang, _nr), _puf.AsSpan(0, _n), geheim, tag, Aad(_kopf, _nr, letzter));
            Span<byte> len = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(len, _n);
            _ziel.Write(len); _ziel.Write(geheim); _ziel.Write(tag);
            if (!letzter) { if (_nr == uint.MaxValue) throw new IOException("Die Datei ist zu groß für eine verschlüsselte Sicherung."); _nr++; _n = 0; }
        }

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
        public override void Write(ReadOnlySpan<byte> data)
        {
            ObjectDisposedException.ThrowIf(_zu, this);
            while (data.Length > 0)
            {
                if (_n == Block) Raus(false); // voller Block geht erst raus, wenn noch etwas folgt – so ist der letzte Block immer richtig markiert
                var k = Math.Min(Block - _n, data.Length);
                data[..k].CopyTo(_puf.AsSpan(_n)); _n += k; data = data[k..];
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (!_zu && disposing)
            {
                _zu = true;
                try { Raus(true); _ziel.Flush(); }
                finally { _gcm.Dispose(); CryptographicOperations.ZeroMemory(_puf); if (!_offen) _ziel.Dispose(); }
            }
            base.Dispose(disposing);
        }

        public override bool CanRead => false; public override bool CanSeek => false; public override bool CanWrite => !_zu;
        public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }

    static int Fuellen(Stream s, byte[] puffer)
    {
        var n = 0;
        while (n < puffer.Length) { var r = s.Read(puffer, n, puffer.Length - n); if (r == 0) break; n += r; }
        return n;
    }

    /// <summary>Entschlüsselt nach <paramref name="ziel"/>. Wirft <see cref="CryptographicException"/> mit <see cref="FalschOderVeraendert"/>, wenn Passwort oder Datei nicht passen –
    /// auch bei vertauschten, fehlenden oder abgeschnittenen Blöcken. <paramref name="ziel"/> ist dann unvollständig und darf nicht verwendet werden.</summary>
    public static void Entschluesseln(Stream verschl, Stream ziel, string passwort)
    {
        var kopf = new byte[KopfLaenge];
        if (Fuellen(verschl, kopf) != KopfLaenge || !kopf.AsSpan(0, 8).SequenceEqual(Kennung)) throw new InvalidDataException("Das ist keine verschlüsselte Trendo-Sicherung.");
        var wdh = BinaryPrimitives.ReadInt32BigEndian(kopf.AsSpan(8)); var salz = kopf[12..28]; var anfang = kopf[28..36]; var blk = BinaryPrimitives.ReadInt32BigEndian(kopf.AsSpan(36));
        if (wdh is < 1000 or > 10_000_000 || blk != Block) throw new InvalidDataException("Die Kopfdaten der Sicherung sind ungültig.");
        var key = Schluessel(passwort, salz, wdh);
        try
        {
            using var gcm = new AesGcm(key, 16);
            uint nr = 0; var lenBuf = new byte[4];
            while (true)
            {
                if (Fuellen(verschl, lenBuf) != 4) throw new CryptographicException(FalschOderVeraendert); // abgeschnitten
                var n = BinaryPrimitives.ReadInt32BigEndian(lenBuf);
                if (n < 0 || n > Block) throw new CryptographicException(FalschOderVeraendert);
                var geheim = new byte[n]; var tag = new byte[16]; var klar = new byte[n];
                if (Fuellen(verschl, geheim) != n || Fuellen(verschl, tag) != 16) throw new CryptographicException(FalschOderVeraendert);
                // Der letzte Block ist der, nach dem nichts mehr kommt – erst den Rest prüfen, dann mit der passenden Kennzeichnung entschlüsseln
                var letzter = n < Block || verschl.Position == verschl.Length;
                try { gcm.Decrypt(Nonce(anfang, nr), geheim, tag, klar, Aad(kopf, nr, letzter)); }
                catch (AuthenticationTagMismatchException e) { throw new CryptographicException(FalschOderVeraendert, e); }
                ziel.Write(klar);
                if (letzter) { if (verschl.Position != verschl.Length) throw new CryptographicException(FalschOderVeraendert); return; }
                nr++;
            }
        }
        finally { CryptographicOperations.ZeroMemory(key); }
    }
}
