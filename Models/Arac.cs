using System;
using System.IO;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using AracKiralama.Data;
using AracKiralama.Services;

namespace AracKiralama.Models;

public class Arac : IDisposable
{
    public const int MaxGorselBoyutuPiksel = 8000;

    public int Id { get; set; }
    public string Plaka { get; set; } = "";
    public string Marka { get; set; } = "";
    public string Model { get; set; } = "";
    public int ModelYili { get; set; }
    public string Kategori { get; set; } = "";
    public string Yakit { get; set; } = "";
    public string Vites { get; set; } = "";
    public int Kilometre { get; set; }
    public string FotografYolu { get; set; } = "";
    public decimal GunlukUcret { get; set; }
    public AracDurumu Durum { get; set; }

    // Veritabanında saklanmaz; araç şu an aktif kirada mı bilgisini taşır.
    public bool KiradaMi { get; set; }

    public string MarkaModel => $"{Marka} {Model}";
    public string YakitVites => $"{Yakit} / {Vites}";
    public string YilPlakaMetni => $"{ModelYili} · {Plaka}";
    public string YilYakitVitesMetni => $"{ModelYili} · {Yakit} · {Vites}";
    public string UcretMetni => DogrulamaServisi.ParaMetni(GunlukUcret);
    public string KilometreMetni => $"{Kilometre:N0} km";

    public IBrush KategoriRenk => RenkPaleti.KategoriRengi(Kategori);
    public IBrush YakitRenk => RenkPaleti.YakitRengi(Yakit);
    public string YakitIkon => RenkPaleti.YakitIkonu(Yakit);
    public string YakitEtiket => $"{YakitIkon} {Yakit}";
    public IBrush DurumRenk => RenkPaleti.AracDurumRengi(Durum);
    public IBrush MusaitlikRenk => RenkPaleti.MusaitlikRengi(Durum, KiradaMi);

    public string DurumMetni
    {
        get
        {
            if (Durum == AracDurumu.Aktif) return "Aktif";
            if (Durum == AracDurumu.Bakimda) return "Bakımda";
            return "Pasif";
        }
    }

    public string MusaitlikMetni
    {
        get
        {
            if (Durum == AracDurumu.Bakimda) return "Bakımda";
            if (Durum == AracDurumu.Pasif) return "Pasif";
            if (KiradaMi) return "Şu an kirada";
            return "Müsait";
        }
    }

    private Bitmap? _fotograf;
    private bool _yuklendi;
    private Bitmap? _kucukFotograf;
    private bool _kucukYuklendi;

    // Fotoğraf dosyası yoksa veya açılamıyorsa null döner.
    public Bitmap? Fotograf
    {
        get
        {
            if (!_yuklendi)
            {
                _yuklendi = true;
                _fotograf = Yukle(FotografYolu);
            }
            return _fotograf;
        }
    }

    // Tablo satırları için bellek dostu, küçük boyutlu önizleme görseli.
    public Bitmap? KucukFotograf
    {
        get
        {
            if (!_kucukYuklendi)
            {
                _kucukYuklendi = true;
                _kucukFotograf = YukleKucuk(FotografYolu, 180);
            }
            return _kucukFotograf;
        }
    }

    public bool FotografVarMi => Fotograf is not null;
    public bool FotografYokMu => Fotograf is null;
    public bool KucukFotografVarMi => KucukFotograf is not null;
    public bool KucukFotografYokMu => KucukFotograf is null;

    public void Dispose()
    {
        _fotograf?.Dispose();
        _fotograf = null;
        _yuklendi = false;

        _kucukFotograf?.Dispose();
        _kucukFotograf = null;
        _kucukYuklendi = false;
    }

    public static bool UzantiGecerliMi(string? yol)
    {
        string uzanti = Path.GetExtension(yol ?? "").ToLowerInvariant();
        return uzanti is ".jpg" or ".jpeg" or ".png" or ".webp";
    }

    // Veritabanına kaydedilecek fotoğraf yolunun yalnızca izinli göreli klasörlerde olmasını zorlar.
    public static bool FotografYoluGecerliMi(string? yol)
    {
        if (string.IsNullOrWhiteSpace(yol))
            return true;

        if (Path.IsPathRooted(yol) || !UzantiGecerliMi(yol))
            return false;

        try
        {
            string tam = Path.GetFullPath(Path.Combine(Veritabani.UygulamaKlasoru, yol));
            return IzinliKlasordeMi(tam);
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Yalnızca kullanıcı tarafından yüklenen Assets/Fotograflar altındaki dosyaları tanır.
    public static bool YuklenmisFotografMi(string? yol)
    {
        if (string.IsNullOrWhiteSpace(yol) || Path.IsPathRooted(yol))
            return false;

        try
        {
            string yuklemeKok = Path.GetFullPath(Path.Combine(Veritabani.Klasor, "Fotograflar"))
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string tam = Path.GetFullPath(Path.Combine(Veritabani.UygulamaKlasoru, yol));
            return tam.StartsWith(yuklemeKok, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Yalnızca Assets/Araclar ve Assets/Fotograflar klasörlerine izin verir; sembolik bağlantıları da doğrular.
    private static bool IzinliKlasordeMi(string yol)
    {
        string tam = Path.GetFullPath(yol);
        if (!KlasorIciMi(tam))
            return false;

        if (File.Exists(tam))
        {
            FileSystemInfo? hedef = File.ResolveLinkTarget(tam, returnFinalTarget: true);
            if (hedef is not null && !KlasorIciMi(Path.GetFullPath(hedef.FullName)))
                return false;
        }

        return true;
    }

    private static bool KlasorIciMi(string tamYol)
    {
        string[] kokler = { Veritabani.UygulamaKlasoru, AppContext.BaseDirectory };
        string[] altKlasorler = { Path.Combine("Assets", "Araclar"), Path.Combine("Assets", "Fotograflar") };

        foreach (string kok in kokler)
        {
            foreach (string alt in altKlasorler)
            {
                string izinli = Path.GetFullPath(Path.Combine(kok, alt))
                    .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (tamYol.StartsWith(izinli, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    private static string? IzinliTamYolCoz(string? yol)
    {
        if (string.IsNullOrWhiteSpace(yol) || !UzantiGecerliMi(yol))
            return null;

        string tamYol = Path.IsPathRooted(yol)
            ? yol
            : Path.Combine(Veritabani.UygulamaKlasoru, yol);

        if (!File.Exists(tamYol) && !Path.IsPathRooted(yol))
            tamYol = Path.Combine(AppContext.BaseDirectory, yol);

        if (!File.Exists(tamYol) || !IzinliKlasordeMi(tamYol))
            return null;

        return tamYol;
    }

    public static Bitmap? YukleKucuk(string? yol, int genislik = 180)
    {
        try
        {
            string? tamYol = IzinliTamYolCoz(yol);
            if (tamYol is null)
                return null;

            using var akis = File.OpenRead(tamYol);
            return Bitmap.DecodeToWidth(akis, genislik);
        }
        catch (Exception)
        {
            // Bozuk görsel dosyası uygulamayı durdurmamalı.
        }
        return null;
    }

    public static Bitmap? Yukle(string? yol)
    {
        try
        {
            string? tamYol = IzinliTamYolCoz(yol);
            if (tamYol is null)
                return null;

            var gorsel = new Bitmap(tamYol);
            if (gorsel.PixelSize.Width <= 0 || gorsel.PixelSize.Height <= 0
                || gorsel.PixelSize.Width > MaxGorselBoyutuPiksel
                || gorsel.PixelSize.Height > MaxGorselBoyutuPiksel)
            {
                gorsel.Dispose();
                return null;
            }

            return gorsel;
        }
        catch (Exception)
        {
            // Bozuk görsel dosyası uygulamayı durdurmamalı.
        }
        return null;
    }
}
