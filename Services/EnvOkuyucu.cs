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
            string satir = hamSatir.TrimStart();
            if (satir.Length == 0 || satir.StartsWith('#'))
                continue;

            int esittir = satir.IndexOf('=');
            if (esittir <= 0)
                continue;

            string anahtar = satir.Substring(0, esittir).Trim();
            if (anahtar.Length == 0)
                continue;

            string hamDeger = satir.Substring(esittir + 1).TrimStart();
            string deger = DegerCoz(hamDeger);
            degerler[anahtar] = deger;
        }

        return degerler;
    }

    private static string DegerCoz(string hamDeger)
    {
        if (hamDeger.Length == 0)
            return "";

        // Tırnaklı değerlerde içerideki boşluklar ve '#' korunur.
        if (hamDeger[0] is '"' or '\'')
        {
            char tirnak = hamDeger[0];
            int bitis = hamDeger.IndexOf(tirnak, 1);
            if (bitis >= 1)
                return hamDeger.Substring(1, bitis - 1);
        }

        // Tırnaksız değerlerde boşluk sonrası başlayan satır içi '#' yorumları atılır.
        for (int i = 0; i < hamDeger.Length; i++)
        {
            if (hamDeger[i] == '#' && i > 0 && char.IsWhiteSpace(hamDeger[i - 1]))
                return hamDeger.Substring(0, i).TrimEnd();
        }

        return hamDeger.TrimEnd();
    }
}
