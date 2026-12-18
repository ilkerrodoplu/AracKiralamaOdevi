using System;
using Avalonia.Media;
using AracKiralama.Services;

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
    public int? IadeKilometre { get; set; }
    public string IadeTarihi { get; set; } = "";
    public string IadeHasarNotu { get; set; } = "";

    public string TeslimIadeMetni
    {
        get
        {
            if (TeslimKilometre is null) return "Teslim/iade kaydı bulunmuyor.";
            string metin = $"Teslim: {TeslimTarihi} · {TeslimKilometre:N0} km · " +
                           NotMetni(TeslimHasarNotu);
            if (IadeKilometre is not null)
                metin += $"\nİade: {IadeTarihi} · {IadeKilometre:N0} km · " +
                         NotMetni(IadeHasarNotu);
            return metin;
        }
    }

    private static string NotMetni(string not) =>
        string.IsNullOrWhiteSpace(not) ? "Hasar kaydı yok" : $"Hasar notu: {not}";

    public int GunSayisi => (BitisTarihi.Date - BaslangicTarihi.Date).Days;

    // Planlanan iade tarihi geçmiş ve henüz iade edilmemiş kiralama
    public bool Gecikmis =>
        Durum == KiralamaDurumu.Kiralandi && BitisTarihi.Date < DateTime.Today;

    // Onaylanmış ancak süresi dolduğu için artık teslim edilemeyecek kayıt
    public bool OnaySuresiGecmis =>
        Durum == KiralamaDurumu.Onaylandi && BitisTarihi.Date <= DateTime.Today;

    public int GecikmeGunu =>
        Gecikmis ? (DateTime.Today - BitisTarihi.Date).Days : 0;

    public string DurumMetni
    {
        get
        {
            if (Gecikmis) return $"Kiralandı ({GecikmeGunu} gün gecikmiş)";
            if (OnaySuresiGecmis) return "Onaylandı (süresi geçmiş)";
            return DurumAdi(Durum);
        }
    }

    public string TarihAraligi =>
        $"{BaslangicTarihi:dd.MM.yyyy} - {BitisTarihi:dd.MM.yyyy}";

    public string GunMetni => $"{GunSayisi} gün";
    public string ToplamMetni => DogrulamaServisi.ParaMetni(ToplamUcret);

    public IBrush DurumRenk =>
        RenkPaleti.KiralamaDurumRengi(Durum, Gecikmis, OnaySuresiGecmis);

    // 4 aşamalı süreç takip çubuğu (Beklemede → Onaylandı → Kiralandı → İade Edildi)
    public bool NormalSurecMi =>
        Durum is not (KiralamaDurumu.Reddedildi or KiralamaDurumu.IptalEdildi);

    public bool KapaliSurecMi => !NormalSurecMi;

    public IBrush Adim1Renk =>
        Durum == KiralamaDurumu.Beklemede ? RenkPaleti.Kehribar : RenkPaleti.Yesil;

    public IBrush Adim2Renk => Durum switch
    {
        KiralamaDurumu.Onaylandi => OnaySuresiGecmis ? RenkPaleti.Turuncu : RenkPaleti.Mavi,
        KiralamaDurumu.Kiralandi or KiralamaDurumu.IadeEdildi => RenkPaleti.Yesil,
        _ => RenkPaleti.PasifAdim
    };

    public IBrush Adim3Renk => Durum switch
    {
        KiralamaDurumu.Kiralandi => Gecikmis ? RenkPaleti.Kirmizi : RenkPaleti.Turkuaz,
        KiralamaDurumu.IadeEdildi => RenkPaleti.Yesil,
        _ => RenkPaleti.PasifAdim
    };

    public IBrush Adim4Renk =>
        Durum == KiralamaDurumu.IadeEdildi ? RenkPaleti.Yesil : RenkPaleti.PasifAdim;

    public IBrush Bag12Renk =>
        Durum is KiralamaDurumu.Onaylandi or KiralamaDurumu.Kiralandi or KiralamaDurumu.IadeEdildi
            ? RenkPaleti.Yesil : RenkPaleti.PasifAdim;

    public IBrush Bag23Renk =>
        Durum is KiralamaDurumu.Kiralandi or KiralamaDurumu.IadeEdildi
            ? RenkPaleti.Yesil : RenkPaleti.PasifAdim;

    public IBrush Bag34Renk =>
        Durum == KiralamaDurumu.IadeEdildi ? RenkPaleti.Yesil : RenkPaleti.PasifAdim;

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
