using System.Globalization;
using System.Linq;

namespace AracKiralama.Services;

// Her metot hata varsa mesajı, yoksa null döndürür.
public static class DogrulamaServisi
{
    // Ondalık ayırıcı olarak hem virgül hem nokta kabul edilir, binlik ayırıcı kabul edilmez.
    // (tr-TR kültüründe "1200.50" binlik sanılıp 120050 olarak okunuyordu.)
    public static bool Ondalik(string? metin, out decimal sonuc) =>
        decimal.TryParse((metin ?? "").Trim().Replace(',', '.'),
                         NumberStyles.AllowDecimalPoint,
                         CultureInfo.InvariantCulture, out sonuc);

    // Türkçe büyük/küçük harf duyarsız karşılaştırma için: İ, I, ı, i hepsi "i" olur.
    public static string AramaMetni(string metin) =>
        metin.ToLower(new CultureInfo("tr-TR")).Replace('ı', 'i');

    public static string? AdSoyad(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return "Ad-soyad alanı boş bırakılamaz.";
        if (deger.Trim().Length > 100)
            return "Ad-soyad en fazla 100 karakter olabilir.";
        return null;
    }

    public static string? Eposta(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return "E-posta alanı boş bırakılamaz.";

        string e = deger.Trim();
        if (e.Length > 150)
            return "E-posta en fazla 150 karakter olabilir.";
        int at = e.IndexOf('@');
        int sonAt = e.LastIndexOf('@');
        int nokta = e.LastIndexOf('.');

        bool gecerli = !e.Any(char.IsWhiteSpace)
            && at > 0
            && at == sonAt
            && nokta > at + 1
            && nokta < e.Length - 1;

        return gecerli ? null : "E-posta biçimi geçersiz.";
    }

    public static string? Telefon(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return "Telefon alanı boş bırakılamaz.";

        string t = deger.Trim();
        if (t.Length > 20)
            return "Geçerli bir telefon numarası giriniz.";
        int rakamSayisi = 0;

        foreach (char c in t)
        {
            if (char.IsDigit(c))
            {
                rakamSayisi++;
            }
            else if (c != ' ' && c != '+' && c != '-' && c != '(' && c != ')')
            {
                return "Geçerli bir telefon numarası giriniz.";
            }
        }

        if (rakamSayisi < 10)
            return "Geçerli bir telefon numarası giriniz.";

        return null;
    }

    public static string? Sifre(string? deger)
    {
        if (string.IsNullOrEmpty(deger))
            return "Parola alanı boş bırakılamaz.";

        if (deger.Length > 128)
            return "Parola en fazla 128 karakter olabilir.";

        bool gecerli = deger.Length >= 8
            && deger.Any(char.IsUpper)
            && deger.Any(char.IsLower)
            && deger.Any(char.IsDigit);

        return gecerli ? null :
            "Parola en az 8 karakter olmalı ve bir büyük harf, " +
            "bir küçük harf ile bir sayı içermelidir.";
    }
}
