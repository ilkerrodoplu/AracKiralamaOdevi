using System;
using System.IO;
using Avalonia.Media.Imaging;
using AracKiralama.Data;

namespace AracKiralama.Models;

public class Arac
{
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
    public string UcretMetni => $"{GunlukUcret:N0} ₺";
    public string KilometreMetni => $"{Kilometre:N0} km";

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

    public bool FotografVarMi => Fotograf is not null;
    public bool FotografYokMu => Fotograf is null;

    // Üst dizin (..) veya klasör dışı mutlak yollarla başka dosyaların okunmasını engeller.
    private static bool UygulamaKlasorundeMi(string yol)
    {
        string tam = Path.GetFullPath(yol);
        foreach (string kok in new[] { Veritabani.UygulamaKlasoru, AppContext.BaseDirectory })
        {
            string k = Path.GetFullPath(kok).TrimEnd(Path.DirectorySeparatorChar)
                       + Path.DirectorySeparatorChar;
            if (tam.StartsWith(k, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static Bitmap? Yukle(string? yol)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(yol))
                return null;

            string tamYol = Path.IsPathRooted(yol)
                ? yol
                : Path.Combine(Veritabani.UygulamaKlasoru, yol);

            if (!File.Exists(tamYol) && !Path.IsPathRooted(yol))
                tamYol = Path.Combine(AppContext.BaseDirectory, yol);

            if (File.Exists(tamYol) && UygulamaKlasorundeMi(tamYol))
                return new Bitmap(tamYol);
        }
        catch (Exception)
        {
            // Bozuk görsel dosyası uygulamayı durdurmamalı.
        }
        return null;
    }
}
