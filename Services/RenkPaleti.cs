using Avalonia.Media;
using AracKiralama.Models;

namespace AracKiralama.Services;

// Uygulama genelinde rozet, durum, kategori ve rol renkleri (tek merkezden tutarlı palet).
public static class RenkPaleti
{
    public static readonly IBrush Mavi = new SolidColorBrush(Color.Parse("#2563EB"));
    public static readonly IBrush KoyuMavi = new SolidColorBrush(Color.Parse("#1D4ED8"));
    public static readonly IBrush Turkuaz = new SolidColorBrush(Color.Parse("#0891B2"));
    public static readonly IBrush DenizYesili = new SolidColorBrush(Color.Parse("#0D9488"));
    public static readonly IBrush Yesil = new SolidColorBrush(Color.Parse("#059669"));
    public static readonly IBrush Kehribar = new SolidColorBrush(Color.Parse("#D97706"));
    public static readonly IBrush Turuncu = new SolidColorBrush(Color.Parse("#EA580C"));
    public static readonly IBrush Kirmizi = new SolidColorBrush(Color.Parse("#DC2626"));
    public static readonly IBrush Gul = new SolidColorBrush(Color.Parse("#E11D48"));
    public static readonly IBrush Mor = new SolidColorBrush(Color.Parse("#7C3AED"));
    public static readonly IBrush Indigom = new SolidColorBrush(Color.Parse("#4F46E5"));
    public static readonly IBrush Gri = new SolidColorBrush(Color.Parse("#64748B"));
    public static readonly IBrush PasifAdim = new SolidColorBrush(Color.Parse("#94A3B8"));

    public static IBrush KategoriRengi(string? kategori) => kategori switch
    {
        "Ekonomik" => DenizYesili,
        "Konfor" => Mavi,
        "SUV" => Kehribar,
        "Elektrikli" => Yesil,
        "Lüks" => Mor,
        _ => Gri
    };

    public static IBrush YakitRengi(string? yakit) => yakit switch
    {
        "Elektrik" => Yesil,
        "Hibrit" => Turkuaz,
        "Benzin" => Turuncu,
        "Dizel" => Gri,
        "LPG" => Indigom,
        _ => Gri
    };

    public static string YakitIkonu(string? yakit) => yakit switch
    {
        "Elektrik" => "⚡",
        "Hibrit" => "♻",
        "LPG" => "◉",
        _ => "⛽"
    };

    public static IBrush AracDurumRengi(AracDurumu durum) => durum switch
    {
        AracDurumu.Aktif => Yesil,
        AracDurumu.Bakimda => Kehribar,
        _ => Gri
    };

    public static IBrush MusaitlikRengi(AracDurumu durum, bool kiradaMi)
    {
        if (durum == AracDurumu.Bakimda) return Kehribar;
        if (durum == AracDurumu.Pasif) return Gri;
        return kiradaMi ? Mavi : Yesil;
    }

    public static IBrush KiralamaDurumRengi(KiralamaDurumu durum, bool gecikmis, bool onaySuresiGecmis)
    {
        if (gecikmis) return Kirmizi;
        if (onaySuresiGecmis) return Turuncu;
        return durum switch
        {
            KiralamaDurumu.Beklemede => Kehribar,
            KiralamaDurumu.Onaylandi => Mavi,
            KiralamaDurumu.Kiralandi => Turkuaz,
            KiralamaDurumu.IadeEdildi => Yesil,
            KiralamaDurumu.Reddedildi => Gul,
            _ => Gri
        };
    }

    public static IBrush RolRengi(Rol rol) => rol switch
    {
        Rol.Yonetici => Mor,
        Rol.Personel => DenizYesili,
        _ => Mavi
    };
}
