using System;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.Services;

// Kiralama iş kuralları. Her metot hata varsa mesajı, başarılıysa null döndürür.
public static class KiralamaServisi
{
    public const string MusaitDegil =
        "Bu araç seçilen tarih aralığında müsait değildir.";

    private const string YetkiYok = "Bu işlem için yetkiniz yok.";
    private const string KayitYok = "Kiralama kaydı bulunamadı.";
    private const string KmHata = "Kilometre geçerli bir sayı olmalıdır.";
    private const string VeritabaniHata =
        "Veritabanı işlemi sırasında bir hata oluştu. Lütfen tekrar deneyin.";

    private static bool Yetkili(Rol rol) => Oturum.Aktif?.Rol == rol;

    private static string Gecis(KiralamaDurumu mevcut, KiralamaDurumu hedef) =>
        $"Geçersiz durum geçişi: {Kiralama.DurumAdi(mevcut)} → " +
        $"{Kiralama.DurumAdi(hedef)}.";

    // Süre, bitiş günü hariç gün farkıdır.
    public static int GunSayisiHesapla(DateTime baslangic, DateTime bitis) =>
        (bitis.Date - baslangic.Date).Days;

    public static decimal ToplamUcretHesapla(DateTime baslangic, DateTime bitis,
                                             decimal gunlukUcret) =>
        GunSayisiHesapla(baslangic, bitis) * gunlukUcret;

    public static string? TalepOlustur(Arac arac, DateTime? baslangic,
                                       DateTime? bitis)
    {
        if (!Yetkili(Rol.Musteri)) return YetkiYok;
        if (baslangic is null) return "Başlangıç tarihi seçilmelidir.";
        if (bitis is null) return "Bitiş tarihi seçilmelidir.";
        if (baslangic.Value.Date < DateTime.Today)
            return "Başlangıç tarihi geçmişte olamaz.";
        if (bitis.Value.Date <= baslangic.Value.Date)
            return "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";

        try
        {
            // Listedeki bilgi eskimiş olabilir; aracı veritabanından tekrar oku.
            var guncel = AracDeposu.Getir(arac.Id);
            if (guncel is null || guncel.Durum != AracDurumu.Aktif)
                return "Bakımda veya pasif araçlar kiralanamaz.";

            if (KiralamaDeposu.Cakisiyor(guncel.Id, baslangic.Value,
                                         bitis.Value, 0))
                return MusaitDegil;

            decimal toplam = ToplamUcretHesapla(baslangic.Value, bitis.Value,
                                                guncel.GunlukUcret);

            KiralamaDeposu.Ekle(new Kiralama
            {
                MusteriId = Oturum.Aktif!.Id,
                AracId = guncel.Id,
                BaslangicTarihi = baslangic.Value.Date,
                BitisTarihi = bitis.Value.Date,
                GunlukUcret = guncel.GunlukUcret,   // rezervasyon anındaki ücret
                ToplamUcret = toplam
            });
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Onayla(int id)
    {
        if (!Yetkili(Rol.Personel)) return YetkiYok;

        try
        {
            var k = KiralamaDeposu.Getir(id);
            if (k is null) return KayitYok;
            if (k.Durum != KiralamaDurumu.Beklemede)
                return Gecis(k.Durum, KiralamaDurumu.Onaylandi);

            if (k.BitisTarihi.Date < DateTime.Today)
                return "Kiralama süresi geçmiş; bu talep onaylanamaz.";

            var arac = AracDeposu.Getir(k.AracId);
            if (arac is null || arac.Durum != AracDurumu.Aktif)
                return "Bakımda veya pasif araçlar kiralanamaz.";

            // Onay anında müsaitlik yeniden kontrol edilir.
            if (KiralamaDeposu.Cakisiyor(k.AracId, k.BaslangicTarihi,
                                         k.BitisTarihi, k.Id))
                return MusaitDegil;

            KiralamaDeposu.DurumGuncelle(id, KiralamaDurumu.Onaylandi);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Reddet(int id)
    {
        if (!Yetkili(Rol.Personel)) return YetkiYok;

        try
        {
            var k = KiralamaDeposu.Getir(id);
            if (k is null) return KayitYok;
            if (k.Durum != KiralamaDurumu.Beklemede)
                return Gecis(k.Durum, KiralamaDurumu.Reddedildi);

            KiralamaDeposu.DurumGuncelle(id, KiralamaDurumu.Reddedildi);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? IptalEt(int id)
    {
        if (!Yetkili(Rol.Musteri)) return YetkiYok;

        try
        {
            var k = KiralamaDeposu.Getir(id);
            if (k is null || k.MusteriId != Oturum.Aktif!.Id) return KayitYok;
            if (k.Durum != KiralamaDurumu.Beklemede)
                return Gecis(k.Durum, KiralamaDurumu.IptalEdildi);

            KiralamaDeposu.DurumGuncelle(id, KiralamaDurumu.IptalEdildi);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Teslim(int id, string kmMetni, string hasar)
    {
        if (!Yetkili(Rol.Personel)) return YetkiYok;
        if (!int.TryParse(kmMetni, out int km) || km < 0) return KmHata;

        try
        {
            var k = KiralamaDeposu.Getir(id);
            if (k is null) return KayitYok;
            if (k.Durum != KiralamaDurumu.Onaylandi)
                return Gecis(k.Durum, KiralamaDurumu.Kiralandi);

            var arac = AracDeposu.Getir(k.AracId);
            if (arac is null || arac.Durum != AracDurumu.Aktif)
                return "Bakımda veya pasif araç teslim edilemez.";
            if (k.BitisTarihi.Date < DateTime.Today)
                return "Kiralama süresi geçmiş; araç teslim edilemez.";
            // Erken teslim, aradaki günlerde başka bir onaylı rezervasyonu bozabilir.
            if (k.BaslangicTarihi.Date > DateTime.Today)
                return $"Kiralama {k.BaslangicTarihi:dd.MM.yyyy} tarihinde başlıyor; " +
                       "araç başlangıç gününden önce teslim edilemez.";

            // Aynı araç hâlâ başka bir müşteride veya gecikmiş durumda olamaz.
            var teslimde = KiralamaDeposu.AracaGoreKiradaki(k.AracId);
            if (teslimde is not null)
                return teslimde.Gecikmis
                    ? "Bu araç gecikmiş ve henüz iade edilmedi; yeniden teslim edilemez."
                    : "Bu araç şu an başka bir müşteride; iade edilmeden teslim edilemez.";

            if (km < arac.Kilometre)
                return "Teslim kilometresi aracın kayıtlı kilometresinden düşük olamaz.";

            KiralamaDeposu.TeslimKaydet(id, Oturum.Aktif!.Id, km, hasar.Trim());
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Iade(int id, string kmMetni, string hasar)
    {
        if (!Yetkili(Rol.Personel)) return YetkiYok;
        if (!int.TryParse(kmMetni, out int km) || km < 0) return KmHata;

        try
        {
            var k = KiralamaDeposu.Getir(id);
            if (k is null) return KayitYok;
            if (k.Durum != KiralamaDurumu.Kiralandi)
                return Gecis(k.Durum, KiralamaDurumu.IadeEdildi);
            if (km < (k.TeslimKilometre ?? 0))
                return "İade kilometresi teslim kilometresinden düşük olamaz.";

            KiralamaDeposu.IadeKaydet(id, k.AracId, Oturum.Aktif!.Id, km,
                                      hasar.Trim());
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }
}
