using System;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.Services;

// Yönetici işlemleri: araç filosu ve kullanıcı yönetimi kuralları.
public static class YonetimServisi
{
    public const int MaxKilometre = 5_000_000;
    public const decimal MaxGunlukUcret = 1_000_000m;

    public static readonly string[] Kategoriler =
        { "Ekonomik", "Konfor", "SUV", "Elektrikli", "Lüks" };
    public static readonly string[] Yakitlar =
        { "Benzin", "Dizel", "Hibrit", "Elektrik", "LPG" };
    public static readonly string[] Vitesler =
        { "Manuel", "Otomatik" };

    private const string YetkiYok = "Bu işlem için yetkiniz yok veya oturumunuz geçersiz.";
    private const string VeritabaniHata =
        "Veritabanı işlemi sırasında bir hata oluştu. Lütfen tekrar deneyin.";

    // ---- Araç filosu ----

    public static string? AracDogrula(Arac a, SqliteConnection? baglanti = null,
                                      SqliteTransaction? islem = null)
    {
        a.Plaka = DogrulamaServisi.PlakaDuzenle(a.Plaka);
        a.Marka = (a.Marka ?? "").Trim();
        a.Model = (a.Model ?? "").Trim();
        a.Kategori = (a.Kategori ?? "").Trim();
        a.Yakit = (a.Yakit ?? "").Trim();
        a.Vites = (a.Vites ?? "").Trim();
        a.FotografYolu = (a.FotografYolu ?? "").Trim();

        if (string.IsNullOrWhiteSpace(a.Plaka)) return "Plaka boş bırakılamaz.";
        if (a.Plaka.Length < 5 || a.Plaka.Length > 15
            || !a.Plaka.All(c => (c is >= 'A' and <= 'Z') || (c is >= '0' and <= '9') || c == ' '))
            return "Plaka 5-15 karakter arasında olmalı ve yalnızca harf, rakam ve boşluk içermelidir.";

        bool plakaVar = baglanti is not null
            ? AracDeposu.PlakaVarMi(baglanti, islem, a.Plaka, a.Id)
            : AracDeposu.PlakaVarMi(a.Plaka, a.Id);
        if (plakaVar) return "Bu plaka zaten kayıtlı.";

        if (string.IsNullOrWhiteSpace(a.Marka)) return "Marka boş bırakılamaz.";
        if (a.Marka.Length > 60 || a.Marka.Any(char.IsControl))
            return "Marka en fazla 60 karakter olabilir.";
        if (string.IsNullOrWhiteSpace(a.Model)) return "Model boş bırakılamaz.";
        if (a.Model.Length > 60 || a.Model.Any(char.IsControl))
            return "Model en fazla 60 karakter olabilir.";

        if (!Kategoriler.Contains(a.Kategori)) return "Geçerli bir kategori seçilmelidir.";
        if (!Yakitlar.Contains(a.Yakit)) return "Geçerli bir yakıt türü seçilmelidir.";
        if (!Vitesler.Contains(a.Vites)) return "Geçerli bir vites türü seçilmelidir.";

        if (a.ModelYili < 1990 || a.ModelYili > DateTime.Today.Year + 1)
            return "Model yılı geçerli olmalıdır.";
        if (a.Kilometre < 0 || a.Kilometre > MaxKilometre)
            return $"Kilometre 0 ile {MaxKilometre:N0} arasında olmalıdır.";
        if (a.GunlukUcret <= 0 || a.GunlukUcret > MaxGunlukUcret)
            return $"Günlük ücret 0 ile {MaxGunlukUcret:N0} ₺ arasında olmalıdır.";
        if (decimal.Round(a.GunlukUcret, 2) != a.GunlukUcret)
            return "Günlük ücret en fazla 2 ondalık basamak (kuruş) içerebilir.";

        if (a.FotografYolu.Length > 260
            || (a.FotografYolu.Length > 0 && !Arac.FotografYoluGecerliMi(a.FotografYolu)))
            return "Fotoğraf yolu geçersiz veya izin verilen klasör dışında.";

        return null;
    }

    public static string? AracEkle(Arac arac)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            string? hata = AracDogrula(arac, baglanti, islem);
            if (hata is not null) return hata;

            AracDeposu.Ekle(baglanti, islem, arac);
            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return "Araç eklenemedi. Plaka tekrarını ve alanları kontrol edin.";
        }
    }

    public static string? AracGuncelle(Arac arac)
    {
        string? eskiFoto = null;

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            var mevcut = AracDeposu.Getir(baglanti, islem, arac.Id);
            if (mevcut is null) return "Araç bulunamadı.";

            string? hata = AracDogrula(arac, baglanti, islem);
            if (hata is not null) return hata;

            if (arac.Kilometre < mevcut.Kilometre)
                return "Araç kilometresi mevcut kayıtlı kilometreden düşürülemez.";

            // Kirada olan veya geçerli onaylı rezervasyonu bulunan araç bakıma/pasife alınamaz.
            if (arac.Durum != AracDurumu.Aktif)
            {
                if (KiralamaDeposu.AracaGoreKiradaki(baglanti, islem, arac.Id) is not null)
                    return "Araç şu an kirada; iade alınmadan bakıma veya pasife alınamaz.";

                if (KiralamaDeposu.AracinOnayliRezervasyonuVarMi(baglanti, islem, arac.Id))
                    return "Bu aracın onaylanmış rezervasyonu bulunuyor; önce rezervasyon iptal edilmelidir.";
            }

            if (!string.Equals(mevcut.FotografYolu, arac.FotografYolu, StringComparison.OrdinalIgnoreCase))
                eskiFoto = mevcut.FotografYolu;

            AracDeposu.Guncelle(baglanti, islem, arac);
            islem.Commit();
        }
        catch (SqliteException)
        {
            return "Araç güncellenemedi. Plaka tekrarını ve alanları kontrol edin.";
        }

        if (!string.IsNullOrWhiteSpace(eskiFoto))
            KullanilmayanYuklemeDosyasiniSil(eskiFoto);

        return null;
    }

    public static string? AracSil(int id)
    {
        string? eskiFoto = null;

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            var mevcut = AracDeposu.Getir(baglanti, islem, id);
            if (mevcut is null) return "Araç bulunamadı.";

            if (AracDeposu.KiralamaVarMi(baglanti, islem, id))
                return "Kiralama geçmişi olan araç silinemez; bunun yerine pasifleştirin.";

            eskiFoto = mevcut.FotografYolu;
            AracDeposu.Sil(baglanti, islem, id);
            islem.Commit();
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }

        if (!string.IsNullOrWhiteSpace(eskiFoto))
            KullanilmayanYuklemeDosyasiniSil(eskiFoto);

        return null;
    }

    // Yalnızca Assets/Fotograflar altındaki ve başka araçta kullanılmayan yüklenmiş dosyaları siler.
    public static void KullanilmayanYuklemeDosyasiniSil(string? goreliYol)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(goreliYol)
                || !Arac.YuklenmisFotografMi(goreliYol))
                return;

            if (AracDeposu.FotografKullananVarMi(goreliYol))
                return;

            string tamYol = Path.GetFullPath(Path.Combine(Veritabani.UygulamaKlasoru, goreliYol));
            if (File.Exists(tamYol))
                File.Delete(tamYol);
        }
        catch (Exception)
        {
            // Dosya temizliği başarısız olursa ana işlem etkilenmemeli.
        }
    }

    // ---- Kullanıcılar ----

    public static string? PersonelEkle(string adSoyad, string eposta,
                                       string telefon, string sifre)
    {
        string? hata =
            DogrulamaServisi.AdSoyad(adSoyad)
            ?? DogrulamaServisi.Eposta(eposta)
            ?? DogrulamaServisi.Telefon(telefon)
            ?? DogrulamaServisi.Sifre(sifre);
        if (hata is not null) return hata;

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            if (KullaniciDeposu.EpostaVarMi(baglanti, islem, eposta))
                return "Bu e-posta adresi zaten kayıtlı.";

            KullaniciDeposu.Ekle(baglanti, islem, adSoyad, eposta, telefon, sifre, Rol.Personel);
            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return "Personel eklenemedi. E-posta tekrarını kontrol edin.";
        }
    }

    public static string? RolAta(int id, Rol rol)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            if (id == Oturum.Aktif!.Id)
                return "Kendi rolünüzü değiştiremezsiniz.";

            var k = KullaniciDeposu.Getir(baglanti, islem, id);
            if (k is null) return "Kullanıcı bulunamadı.";

            if (k.Rol == Rol.Yonetici && rol != Rol.Yonetici && k.Aktif
                && KullaniciDeposu.AktifYoneticiSayisi(baglanti, islem) <= 1)
                return "Sistemdeki son aktif yöneticinin rolü düşürülemez.";

            KullaniciDeposu.RolGuncelle(baglanti, islem, id, rol);
            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? HesapPasiflestir(int id)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            if (id == Oturum.Aktif!.Id)
                return "Kendi hesabınızı pasifleştiremezsiniz.";

            var k = KullaniciDeposu.Getir(baglanti, islem, id);
            if (k is null) return "Kullanıcı bulunamadı.";
            if (!k.Aktif)
                return "Bu hesap zaten pasif.";

            if (k.Rol == Rol.Yonetici
                && KullaniciDeposu.AktifYoneticiSayisi(baglanti, islem) <= 1)
                return "Sistemdeki son aktif yönetici hesabı pasifleştirilemez.";

            KullaniciDeposu.AktifGuncelle(baglanti, islem, id, false);
            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }

    public static string? HesapAktiflestir(int id)
    {
        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (!Oturum.YetkiliMi(baglanti, islem, Rol.Yonetici))
                return YetkiYok;

            var k = KullaniciDeposu.Getir(baglanti, islem, id);
            if (k is null) return "Kullanıcı bulunamadı.";
            if (k.Aktif)
                return "Bu hesap zaten aktif.";

            KullaniciDeposu.AktifGuncelle(baglanti, islem, id, true);
            islem.Commit();
            return null;
        }
        catch (SqliteException)
        {
            return VeritabaniHata;
        }
    }
}
