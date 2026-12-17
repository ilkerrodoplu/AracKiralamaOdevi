using System;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.Services;

// Yönetici işlemleri: araç filosu ve kullanıcı yönetimi kuralları.
public static class YonetimServisi
{
    private const string YetkiYok = "Bu işlem için yetkiniz yok.";
    private const string VeritabaniHata =
        "Veritabanı işlemi sırasında bir hata oluştu. Lütfen tekrar deneyin.";

    private static bool Yonetici => Oturum.Aktif?.Rol == Rol.Yonetici;

    // ---- Araç filosu ----

    public static string? AracDogrula(Arac a)
    {
        a.Plaka = a.Plaka.Trim().ToUpperInvariant();
        a.Marka = a.Marka.Trim();
        a.Model = a.Model.Trim();

        if (string.IsNullOrWhiteSpace(a.Plaka)) return "Plaka boş bırakılamaz.";
        if (AracDeposu.PlakaVarMi(a.Plaka, a.Id)) return "Bu plaka zaten kayıtlı.";
        if (string.IsNullOrWhiteSpace(a.Marka)) return "Marka boş bırakılamaz.";
        if (string.IsNullOrWhiteSpace(a.Model)) return "Model boş bırakılamaz.";
        if (string.IsNullOrWhiteSpace(a.Kategori)) return "Kategori seçilmelidir.";
        if (string.IsNullOrWhiteSpace(a.Yakit)) return "Yakıt türü seçilmelidir.";
        if (string.IsNullOrWhiteSpace(a.Vites)) return "Vites türü seçilmelidir.";
        if (a.ModelYili < 1990 || a.ModelYili > DateTime.Today.Year + 1)
            return "Model yılı geçerli olmalıdır.";
        if (a.Kilometre < 0) return "Kilometre negatif olamaz.";
        if (a.GunlukUcret <= 0) return "Günlük ücret pozitif olmalıdır.";
        return null;
    }

    public static string? AracEkle(Arac arac)
    {
        if (!Yonetici) return YetkiYok;

        try
        {
            string? hata = AracDogrula(arac);
            if (hata is not null) return hata;

            AracDeposu.Ekle(arac);
            return null;
        }
        catch (SqliteException)
        {
            return "Araç eklenemedi. Plaka tekrarını ve alanları kontrol edin.";
        }
    }

    public static string? AracGuncelle(Arac arac)
    {
        if (!Yonetici) return YetkiYok;

        try
        {
            string? hata = AracDogrula(arac);
            if (hata is not null) return hata;

            // Kirada olan araç bakıma veya pasife alınamaz.
            if (arac.Durum != AracDurumu.Aktif)
            {
                if (KiralamaDeposu.AracaGoreKiradaki(arac.Id) is not null)
                    return "Araç şu an kirada; iade alınmadan bakıma veya pasife alınamaz.";
            }

            AracDeposu.Guncelle(arac);
            return null;
        }
        catch (SqliteException)
        {
            return "Araç güncellenemedi. Plaka tekrarını ve alanları kontrol edin.";
        }
    }

    public static string? AracSil(int id)
    {
        if (!Yonetici) return YetkiYok;

        try
        {
            if (AracDeposu.KiralamaVarMi(id))
                return "Kiralama geçmişi olan araç silinemez; bunun yerine pasifleştirin.";

            AracDeposu.Sil(id);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    // ---- Kullanıcılar ----

    public static string? PersonelEkle(string adSoyad, string eposta,
                                       string telefon, string sifre)
    {
        if (!Yonetici) return YetkiYok;

        string? hata =
            DogrulamaServisi.AdSoyad(adSoyad)
            ?? DogrulamaServisi.Eposta(eposta)
            ?? DogrulamaServisi.Telefon(telefon)
            ?? DogrulamaServisi.Sifre(sifre);
        if (hata is not null) return hata;

        try
        {
            if (KullaniciDeposu.EpostaVarMi(eposta))
                return "Bu e-posta adresi zaten kayıtlı.";

            KullaniciDeposu.Ekle(adSoyad, eposta, telefon, sifre, Rol.Personel);
            return null;
        }
        catch (SqliteException)
        {
            return "Personel eklenemedi. E-posta tekrarını kontrol edin.";
        }
    }

    public static string? RolAta(int id, Rol rol)
    {
        if (!Yonetici) return YetkiYok;
        if (id == Oturum.Aktif!.Id)
            return "Kendi rolünüzü değiştiremezsiniz.";

        try
        {
            if (KullaniciDeposu.Getir(id) is null)
                return "Kullanıcı bulunamadı.";

            KullaniciDeposu.RolGuncelle(id, rol);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? PersonelKaldir(int id)
    {
        if (!Yonetici) return YetkiYok;

        try
        {
            var k = KullaniciDeposu.Getir(id);
            if (k is null) return "Kullanıcı bulunamadı.";
            if (k.Rol != Rol.Personel)
                return "Yalnızca personel hesapları kaldırılabilir.";
            if (!k.Aktif)
                return "Bu personel hesabı zaten pasif.";

            KullaniciDeposu.AktifGuncelle(id, false);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? PersonelAktiflestir(int id)
    {
        if (!Yonetici) return YetkiYok;

        try
        {
            var k = KullaniciDeposu.Getir(id);
            if (k is null) return "Kullanıcı bulunamadı.";
            if (k.Rol != Rol.Personel)
                return "Yalnızca personel hesapları yeniden etkinleştirilebilir.";
            if (k.Aktif)
                return "Bu hesap zaten aktif.";

            KullaniciDeposu.AktifGuncelle(id, true);
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }
}
