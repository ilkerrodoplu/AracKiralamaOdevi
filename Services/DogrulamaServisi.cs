using System;
using System.Globalization;
using System.Linq;

namespace AracKiralama.Services;

// Her metot hata varsa mesajı, yoksa null döndürür.
public static class DogrulamaServisi
{
    public static readonly CultureInfo Tr = new("tr-TR");

    // Ondalık ayırıcı olarak hem virgül hem nokta kabul edilir, binlik ayırıcı kabul edilmez.
    public static bool Ondalik(string? metin, out decimal sonuc) =>
        decimal.TryParse((metin ?? "").Trim().Replace(',', '.'),
                         NumberStyles.AllowDecimalPoint,
                         CultureInfo.InvariantCulture, out sonuc);

    // Tam sayıları kuruşsuz, kesirli tutarları 2 ondalık basamakla gösterir.
    public static string ParaMetni(decimal tutar) =>
        tutar % 1 == 0
            ? $"{tutar.ToString("N0", Tr)} ₺"
            : $"{tutar.ToString("N2", Tr)} ₺";

    // Türkçe büyük/küçük harf duyarsız karşılaştırma için: İ, I, ı, i hepsi "i" olur.
    public static string AramaMetni(string? metin) =>
        (metin ?? "").ToLower(Tr).Replace('ı', 'i');

    // Plaka standartlaştırma: Türkçe ı/i/İ harflerini ASCII 'I' yapıp büyütür, fazla boşlukları teke indirir.
    public static string PlakaDuzenle(string? plaka)
    {
        if (string.IsNullOrWhiteSpace(plaka)) return "";
        string temiz = plaka.Trim()
            .Replace('ı', 'I')
            .Replace('i', 'I')
            .Replace('İ', 'I')
            .ToUpperInvariant();
        return string.Join(' ', temiz.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static string? AdSoyad(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return "Ad-soyad alanı boş bırakılamaz.";
        string t = deger.Trim();
        if (t.Length > 100)
            return "Ad-soyad en fazla 100 karakter olabilir.";
        if (t.Any(char.IsControl))
            return "Ad-soyad geçersiz karakter içeriyor.";
        return null;
    }

    public static string? Eposta(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return "E-posta alanı boş bırakılamaz.";

        string e = deger.Trim();
        if (e.Length > 150)
            return "E-posta en fazla 150 karakter olabilir.";
        if (e.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
            return "E-posta biçimi geçersiz.";

        int at = e.IndexOf('@');
        if (at <= 0 || at != e.LastIndexOf('@') || at >= e.Length - 1)
            return "E-posta biçimi geçersiz.";

        string yerel = e.Substring(0, at);
        string alanAdi = e.Substring(at + 1);

        if (yerel.Length > 64 || yerel.StartsWith('.') || yerel.EndsWith('.')
            || yerel.Contains(".."))
            return "E-posta biçimi geçersiz.";

        if (!alanAdi.Contains('.') || alanAdi.StartsWith('.') || alanAdi.EndsWith('.')
            || alanAdi.Contains(".."))
            return "E-posta biçimi geçersiz.";

        string[] etiketler = alanAdi.Split('.');
        if (etiketler.Length < 2 || etiketler[^1].Length < 2)
            return "E-posta biçimi geçersiz.";

        foreach (string etiket in etiketler)
        {
            if (etiket.Length == 0 || etiket.Length > 63
                || etiket.StartsWith('-') || etiket.EndsWith('-'))
                return "E-posta biçimi geçersiz.";
        }

        return null;
    }

    public static string? Telefon(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return "Telefon alanı boş bırakılamaz.";

        string t = deger.Trim();
        if (t.Length > 20)
            return "Geçerli bir telefon numarası giriniz.";

        int rakamSayisi = 0;
        int acikParantez = 0;
        int kapaliParantez = 0;
        char onceki = '\0';

        for (int i = 0; i < t.Length; i++)
        {
            char c = t[i];
            if (c is >= '0' and <= '9')
            {
                rakamSayisi++;
            }
            else if (c == '+')
            {
                if (i != 0) return "Geçerli bir telefon numarası giriniz.";
            }
            else if (c == '(')
            {
                acikParantez++;
                if (acikParantez > 1 || kapaliParantez > 0)
                    return "Geçerli bir telefon numarası giriniz.";
            }
            else if (c == ')')
            {
                kapaliParantez++;
                if (kapaliParantez > acikParantez || onceki == '(')
                    return "Geçerli bir telefon numarası giriniz.";
            }
            else if (c == ' ' || c == '-')
            {
                if (onceki == '-' && c == '-')
                    return "Geçerli bir telefon numarası giriniz.";
            }
            else
            {
                return "Geçerli bir telefon numarası giriniz.";
            }

            onceki = c;
        }

        if (acikParantez != kapaliParantez || rakamSayisi < 10 || rakamSayisi > 15)
            return "Geçerli bir telefon numarası giriniz.";

        return null;
    }

    public static string? Sifre(string? deger)
    {
        if (string.IsNullOrEmpty(deger))
            return "Parola alanı boş bırakılamaz.";

        if (deger.Length > 128)
            return "Parola en fazla 128 karakter olabilir.";

        if (deger.Any(char.IsControl))
            return "Parola geçersiz kontrol karakteri içeremez.";

        bool gecerli = deger.Length >= 8
            && deger.Any(char.IsUpper)
            && deger.Any(char.IsLower)
            && deger.Any(c => c is >= '0' and <= '9');

        return gecerli ? null :
            "Parola en az 8 karakter olmalı ve bir büyük harf, " +
            "bir küçük harf ile bir sayı içermelidir.";
    }
}
