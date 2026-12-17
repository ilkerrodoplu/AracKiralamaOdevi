using System;
using System.Collections.Generic;
using System.IO;

namespace AracKiralama.Services;

// Proje kökündeki .env dosyasından anahtar=değer çiftlerini okur.
public static class EnvOkuyucu
{
    public static Dictionary<string, string> Oku(string dosyaYolu)
    {
        var degerler = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!File.Exists(dosyaYolu))
            return degerler;

        foreach (string hamSatir in File.ReadAllLines(dosyaYolu))
        {
            string satir = hamSatir.Trim();
            if (satir.Length == 0 || satir.StartsWith('#'))
                continue;

            int esittir = satir.IndexOf('=');
            if (esittir <= 0)
                continue;

            string anahtar = satir.Substring(0, esittir).Trim();
            string deger = satir.Substring(esittir + 1).Trim();

            if (deger.Length >= 2 &&
                ((deger.StartsWith('"') && deger.EndsWith('"')) ||
                 (deger.StartsWith('\'') && deger.EndsWith('\''))))
            {
                deger = deger.Substring(1, deger.Length - 2);
            }

            if (anahtar.Length > 0)
                degerler[anahtar] = deger;
        }

        return degerler;
    }
}
