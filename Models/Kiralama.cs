using System;

namespace AracKiralama.Models;

public class Kiralama
{
    public int Id { get; set; }
    public int MusteriId { get; set; }
    public int AracId { get; set; }
    public DateTime BaslangicTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }
    public decimal GunlukUcret { get; set; }
    public decimal ToplamUcret { get; set; }
    public KiralamaDurumu Durum { get; set; }
    public DateTime TalepTarihi { get; set; }

    // Birleştirilmiş sorgudan gelen, veritabanında saklanmayan alanlar
    public string MusteriAdSoyad { get; set; } = "";
    public string MusteriEposta { get; set; } = "";
    public string MusteriTelefon { get; set; } = "";
    public string AracAdi { get; set; } = "";
    public string Plaka { get; set; } = "";
    public int AracKilometre { get; set; }
    public int? TeslimKilometre { get; set; }
    public string TeslimTarihi { get; set; } = "";
    public string TeslimHasarNotu { get; set; } = "";

    public int GunSayisi => (BitisTarihi.Date - BaslangicTarihi.Date).Days;

    // Planlanan iade tarihi geçmiş ve henüz iade edilmemiş kiralama
    public bool Gecikmis =>
        Durum == KiralamaDurumu.Kiralandi && BitisTarihi.Date < DateTime.Today;

    public string DurumMetni =>
        Gecikmis ? "Kiralandı (Gecikmiş)" : DurumAdi(Durum);

    public string TarihAraligi =>
        $"{BaslangicTarihi:dd.MM.yyyy} - {BitisTarihi:dd.MM.yyyy}";

    public string ToplamMetni => $"{ToplamUcret:N0} ₺";

    public string OzetMetni =>
        $"{Plaka} · {AracAdi} · {MusteriAdSoyad} · {TarihAraligi}";

    public static string DurumAdi(KiralamaDurumu durum)
    {
        if (durum == KiralamaDurumu.Beklemede) return "Beklemede";
        if (durum == KiralamaDurumu.Onaylandi) return "Onaylandı";
        if (durum == KiralamaDurumu.Kiralandi) return "Kiralandı";
        if (durum == KiralamaDurumu.IadeEdildi) return "İade Edildi";
        if (durum == KiralamaDurumu.Reddedildi) return "Reddedildi";
        return "İptal Edildi";
    }
}
