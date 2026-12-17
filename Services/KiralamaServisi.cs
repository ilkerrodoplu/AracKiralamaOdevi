using System;
using System.Globalization;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.Services;

// Kiralama iş kuralları. Her metot hata varsa mesajı, başarılıysa null döndürür.
public static class KiralamaServisi
{
    public const int MaxKiralamaGunu = 365;
    public const int MaxIleriGun = 730;
    public const int MaxBekleyenTalep = 5;
    public const int MaxKilometre = 5_000_000;
    public const int MaxHasarNotuUzunluk = 500;

    public const string MusaitDegil =
        "Bu araç seçilen tarih aralığında müsait değildir.";
    public const string GecikmisAracUyari =
        "Bu araç gecikmiş ve henüz iade edilmedi; iade edilene kadar yeni kiralama yapılamaz.";

    private const string YetkiYok = "Bu işlem için yetkiniz yok veya oturumunuz geçersiz.";
    private const string KayitYok = "Kiralama kaydı bulunamadı.";
    private const string KendiTalebiHata = "Kendi kiralama kaydınız üzerinde bu işlemi yapamazsınız.";
    private const string KmHata = "Kilometre 0 ile 5.000.000 arasında geçerli bir tam sayı olmalıdır.";
    private const string DurumDegistiHata =
        "Kayıt başka bir işlem tarafından güncellenmiş; listeyi yenileyip tekrar deneyin.";
    private const string VeritabaniHata =
        "Veritabanı işlemi sırasında bir hata oluştu. Lütfen tekrar deneyin.";

    private static string Gecis(KiralamaDurumu mevcut, KiralamaDurumu hedef) =>
        $"Geçersiz durum geçişi: {Kiralama.DurumAdi(mevcut)} → " +
        $"{Kiralama.DurumAdi(hedef)}.";

    // Süre, bitiş günü hariç gün farkıdır.
    public static int GunSayisiHesapla(DateTime baslangic, DateTime bitis) =>
        (bitis.Date - baslangic.Date).Days;

    public static decimal ToplamUcretHesapla(DateTime baslangic, DateTime bitis,
                                             decimal gunlukUcret) =>
        Math.Round(checked(GunSayisiHesapla(baslangic, bitis) * gunlukUcret), 2);

    public static string? TalepOlustur(Arac arac, DateTime? baslangic,
                                       DateTime? bitis)
    {
        if (baslangic is null) return "Başlangıç tarihi seçilmelidir.";
        if (bitis is null) return "Bitiş tarihi seçilmelidir.";

        DateTime bugun = DateTime.Today;
        DateTime bas = baslangic.Value.Date;
        DateTime bit = bitis.Value.Date;

        if (bas < bugun)
            return "Başlangıç tarihi geçmişte olamaz.";
        if (bas > bugun.AddDays(MaxIleriGun))
            return $"En fazla {MaxIleriGun} gün sonrası için talep oluşturulabilir.";
        if (bit <= bas)
            return "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";

        int gun = GunSayisiHesapla(bas, bit);
        if (gun > MaxKiralamaGunu)
            return $"Tek seferde en fazla {MaxKiralamaGunu} günlük kiralama talebi oluşturulabilir.";

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Musteri))
                return YetkiYok;

            int musteriId = Oturum.Aktif!.Id;

            var guncel = AracDeposu.Getir(baglanti, islem, arac.Id);
            if (guncel is null || guncel.Durum != AracDurumu.Aktif)
                return "Bakımda veya pasif araçlar kiralanamaz.";

            if (KiralamaDeposu.AracGecikmisMi(baglanti, islem, guncel.Id))
                return GecikmisAracUyari;

            if (KiralamaDeposu.Cakisiyor(baglanti, islem, guncel.Id, bas, bit, 0))
                return MusaitDegil;

            if (KiralamaDeposu.MusteriAyniAracBekleyenVarMi(baglanti, islem, musteriId, guncel.Id, bas, bit))
                return "Bu araç ve tarih aralığı için zaten bekleyen bir talebiniz bulunuyor.";

            if (KiralamaDeposu.MusteriBekleyenSayisi(baglanti, islem, musteriId) >= MaxBekleyenTalep)
                return $"Aynı anda en fazla {MaxBekleyenTalep} adet bekleyen kiralama talebiniz olabilir.";

            decimal toplam = ToplamUcretHesapla(bas, bit, guncel.GunlukUcret);

            KiralamaDeposu.Ekle(baglanti, islem, new Kiralama
            {
                MusteriId = musteriId,
                AracId = guncel.Id,
                BaslangicTarihi = bas,
                BitisTarihi = bit,
                GunlukUcret = guncel.GunlukUcret,   // rezervasyon anındaki ücret
                ToplamUcret = toplam
            });

            islem.Commit();
            return null;
        }
        catch (OverflowException)
        {
            return "Toplam ücret hesaplanamadı. Tarih aralığını kontrol edin.";
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Onayla(int id)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Personel))
                return YetkiYok;

            var k = KiralamaDeposu.Getir(baglanti, islem, id);
            if (k is null) return KayitYok;
            if (k.MusteriId == Oturum.Aktif!.Id) return KendiTalebiHata;
            if (k.Durum != KiralamaDurumu.Beklemede)
                return Gecis(k.Durum, KiralamaDurumu.Onaylandi);

            if (k.BaslangicTarihi.Date < DateTime.Today)
                return "Kiralama başlangıç tarihi geçmiş; bu talep onaylanamaz.";

            var arac = AracDeposu.Getir(baglanti, islem, k.AracId);
            if (arac is null || arac.Durum != AracDurumu.Aktif)
                return "Bakımda veya pasif araçlar kiralanamaz.";

            if (KiralamaDeposu.AracGecikmisMi(baglanti, islem, k.AracId))
                return GecikmisAracUyari;

            if (KiralamaDeposu.Cakisiyor(baglanti, islem, k.AracId,
                                         k.BaslangicTarihi, k.BitisTarihi, k.Id))
                return MusaitDegil;

            if (!KiralamaDeposu.DurumGuncelle(baglanti, islem, id,
                                              KiralamaDurumu.Beklemede, KiralamaDurumu.Onaylandi))
                return DurumDegistiHata;

            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Reddet(int id)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Personel))
                return YetkiYok;

            var k = KiralamaDeposu.Getir(baglanti, islem, id);
            if (k is null) return KayitYok;
            if (k.MusteriId == Oturum.Aktif!.Id) return KendiTalebiHata;
            if (k.Durum != KiralamaDurumu.Beklemede)
                return Gecis(k.Durum, KiralamaDurumu.Reddedildi);

            if (!KiralamaDeposu.DurumGuncelle(baglanti, islem, id,
                                              KiralamaDurumu.Beklemede, KiralamaDurumu.Reddedildi))
                return DurumDegistiHata;

            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    // Personel: süresi geçmiş (teslim alınmamış) veya iptali istenen onaylı kiralamaları kapatır.
    public static string? OnayIptalEt(int id)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Personel))
                return YetkiYok;

            var k = KiralamaDeposu.Getir(baglanti, islem, id);
            if (k is null) return KayitYok;
            if (k.MusteriId == Oturum.Aktif!.Id) return KendiTalebiHata;
            if (k.Durum != KiralamaDurumu.Onaylandi)
                return Gecis(k.Durum, KiralamaDurumu.IptalEdildi);

            if (!KiralamaDeposu.DurumGuncelle(baglanti, islem, id,
                                              KiralamaDurumu.Onaylandi, KiralamaDurumu.IptalEdildi))
                return DurumDegistiHata;

            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    // Müşteri: bekleyen talepleri ve başlangıç günü henüz gelmemiş onaylı kiralamaları iptal edebilir.
    public static string? IptalEt(int id)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Musteri))
                return YetkiYok;

            var k = KiralamaDeposu.Getir(baglanti, islem, id);
            if (k is null || k.MusteriId != Oturum.Aktif!.Id) return KayitYok;

            bool iptalEdilebilir =
                k.Durum == KiralamaDurumu.Beklemede
                || (k.Durum == KiralamaDurumu.Onaylandi && k.BaslangicTarihi.Date > DateTime.Today);

            if (!iptalEdilebilir)
            {
                return k.Durum == KiralamaDurumu.Onaylandi
                    ? "Başlangıç günü gelen veya geçen onaylı kiralama müşteri tarafından iptal edilemez."
                    : Gecis(k.Durum, KiralamaDurumu.IptalEdildi);
            }

            if (!KiralamaDeposu.DurumGuncelle(baglanti, islem, id,
                                              k.Durum, KiralamaDurumu.IptalEdildi))
                return DurumDegistiHata;

            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Teslim(int id, string? kmMetni, string? hasar)
    {
        if (!int.TryParse((kmMetni ?? "").Trim(), NumberStyles.None,
                          CultureInfo.InvariantCulture, out int km) || km > MaxKilometre)
            return KmHata;

        string temizHasar = (hasar ?? "").Trim();
        if (temizHasar.Length > MaxHasarNotuUzunluk)
            return $"Hasar notu en fazla {MaxHasarNotuUzunluk} karakter olabilir.";

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Personel))
                return YetkiYok;

            var k = KiralamaDeposu.Getir(baglanti, islem, id);
            if (k is null) return KayitYok;
            if (k.MusteriId == Oturum.Aktif!.Id) return KendiTalebiHata;
            if (k.Durum != KiralamaDurumu.Onaylandi)
                return Gecis(k.Durum, KiralamaDurumu.Kiralandi);

            var arac = AracDeposu.Getir(baglanti, islem, k.AracId);
            if (arac is null || arac.Durum != AracDurumu.Aktif)
                return "Bakımda veya pasif araç teslim edilemez.";
            if (k.BitisTarihi.Date <= DateTime.Today)
                return "Kiralama süresi dolmuş veya bugün bitiyor; araç teslim edilemez.";
            // Erken teslim, aradaki günlerde başka bir onaylı rezervasyonu bozabilir.
            if (k.BaslangicTarihi.Date > DateTime.Today)
                return $"Kiralama {k.BaslangicTarihi:dd.MM.yyyy} tarihinde başlıyor; " +
                       "araç başlangıç gününden önce teslim edilemez.";

            // Aynı araç hâlâ başka bir müşteride veya gecikmiş durumda olamaz.
            var teslimde = KiralamaDeposu.AracaGoreKiradaki(baglanti, islem, k.AracId);
            if (teslimde is not null)
                return teslimde.Gecikmis
                    ? "Bu araç gecikmiş ve henüz iade edilmedi; yeniden teslim edilemez."
                    : "Bu araç şu an başka bir müşteride; iade edilmeden teslim edilemez.";

            if (km < arac.Kilometre)
                return "Teslim kilometresi aracın kayıtlı kilometresinden düşük olamaz.";

            if (!KiralamaDeposu.TeslimKaydet(baglanti, islem, id, k.AracId,
                                             Oturum.Aktif!.Id, km, temizHasar))
                return DurumDegistiHata;

            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? Iade(int id, string? kmMetni, string? hasar)
    {
        if (!int.TryParse((kmMetni ?? "").Trim(), NumberStyles.None,
                          CultureInfo.InvariantCulture, out int km) || km > MaxKilometre)
            return KmHata;

        string temizHasar = (hasar ?? "").Trim();
        if (temizHasar.Length > MaxHasarNotuUzunluk)
            return $"Hasar notu en fazla {MaxHasarNotuUzunluk} karakter olabilir.";

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Personel))
                return YetkiYok;

            var k = KiralamaDeposu.Getir(baglanti, islem, id);
            if (k is null) return KayitYok;
            if (k.MusteriId == Oturum.Aktif!.Id) return KendiTalebiHata;
            if (k.Durum != KiralamaDurumu.Kiralandi)
                return Gecis(k.Durum, KiralamaDurumu.IadeEdildi);

            int minKm = Math.Max(k.TeslimKilometre ?? 0, k.AracKilometre);
            if (km < minKm)
                return "İade kilometresi teslim kilometresinden düşük olamaz.";

            // Gecikmeli iadede geç kalınan günler günlük ücret üzerinden toplam ücrete eklenir.
            decimal yeniToplam = k.ToplamUcret;
            if (DateTime.Today > k.BitisTarihi.Date)
            {
                int gecikmeGunu = (DateTime.Today - k.BitisTarihi.Date).Days;
                yeniToplam = Math.Round(checked((k.GunSayisi + gecikmeGunu) * k.GunlukUcret), 2);
            }

            if (!KiralamaDeposu.IadeKaydet(baglanti, islem, id, k.AracId,
                                           Oturum.Aktif!.Id, km, temizHasar, yeniToplam))
                return DurumDegistiHata;

            islem.Commit();
            return null;
        }
        catch (OverflowException)
        {
            return "Gecikme ücreti hesaplanırken sınır aşıldı.";
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }
}
