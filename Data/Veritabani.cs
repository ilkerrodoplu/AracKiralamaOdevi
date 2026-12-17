using System;
using System.IO;
using Microsoft.Data.Sqlite;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.Data;

public static class Veritabani
{
    // "dotnet run" sırasında proje kökünü, derlenmiş exe'de çalışma klasörünü kullanır.
    public static string UygulamaKlasoru
    {
        get
        {
            string guncel = Directory.GetCurrentDirectory();
            if (File.Exists(Path.Combine(guncel, "AracKiralama.csproj")))
                return guncel;

            return AppContext.BaseDirectory;
        }
    }

    public static string Klasor => Path.Combine(UygulamaKlasoru, "Assets");

    public static string DbYolu => Path.Combine(Klasor, "arac.db");

    public static string SemaSqlYolu => Path.Combine(Klasor, "veritabani.sql");

    public static string EnvYolu => Path.Combine(UygulamaKlasoru, ".env");

    // Klasör yolunda ";" gibi özel karakterler olsa bile bağlantı dizesi güvenli oluşturulur.
    public static string BaglantiDizesi =>
        new SqliteConnectionStringBuilder { DataSource = DbYolu }.ToString();

    public static SqliteConnection BaglantiAc()
    {
        var baglanti = new SqliteConnection(BaglantiDizesi);
        baglanti.Open();

        using var komut = baglanti.CreateCommand();
        komut.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
        komut.ExecuteNonQuery();
        return baglanti;
    }

    // Eşzamanlı yazma yarışlarını (TOCTOU) önlemek için IMMEDIATE işlem başlatır.
    public static SqliteTransaction YazmaIslemiBaslat(SqliteConnection baglanti) =>
        baglanti.BeginTransaction(deferred: false);

    public static void Baslat()
    {
        Directory.CreateDirectory(Klasor);

        SemaGecisi.Uygula();

        bool kurulumGerekli;
        using (var kontrol = BaglantiAc())
        using (var komut = kontrol.CreateCommand())
        {
            komut.CommandText = @"
                SELECT COUNT(*) FROM sqlite_master
                WHERE type = 'table'
                  AND name IN ('Kullanicilar', 'Araclar', 'Kiralamalar', 'TeslimIade');";
            kurulumGerekli = Convert.ToInt32(komut.ExecuteScalar()) < 4;
        }

        if (kurulumGerekli)
        {
            if (!File.Exists(SemaSqlYolu))
            {
                throw new FileNotFoundException(
                    "Veritabanı şema dosyası bulunamadı (Assets/veritabani.sql).",
                    SemaSqlYolu);
            }

            string semaSql = File.ReadAllText(SemaSqlYolu);
            using var baglanti = BaglantiAc();
            using var komut = baglanti.CreateCommand();
            komut.CommandText = semaSql;
            komut.ExecuteNonQuery();
        }

        IlkAdminiOlustur();
    }

    // Yalnızca sistemde henüz yönetici yoksa .env dosyasındaki bilgilerle ilk admini oluşturur.
    private static void IlkAdminiOlustur()
    {
        if (KullaniciDeposu.AktifYoneticiVarMi())
            return;

        if (KullaniciDeposu.YoneticiVarMi())
        {
            throw new InvalidOperationException(
                "Sistemde aktif bir yönetici hesabı bulunamadı. Veritabanını kontrol edin.");
        }

        if (!File.Exists(EnvYolu))
        {
            throw new InvalidOperationException(
                "İlk yönetici hesabı için .env dosyası bulunamadı. " +
                ".env.example dosyasını örnek alarak .env oluşturun.");
        }

        var ayarlar = EnvOkuyucu.Oku(EnvYolu);

        ayarlar.TryGetValue("ADMIN_AD_SOYAD", out string? adSoyad);
        ayarlar.TryGetValue("ADMIN_EPOSTA", out string? eposta);
        ayarlar.TryGetValue("ADMIN_TELEFON", out string? telefon);
        ayarlar.TryGetValue("ADMIN_SIFRE", out string? sifre);

        string? hata =
            DogrulamaServisi.AdSoyad(adSoyad)
            ?? DogrulamaServisi.Eposta(eposta)
            ?? DogrulamaServisi.Telefon(telefon)
            ?? DogrulamaServisi.Sifre(sifre);

        if (hata is not null)
        {
            throw new InvalidOperationException(
                $".env dosyasındaki ilk yönetici bilgileri geçersiz: {hata}");
        }

        if (KullaniciDeposu.EpostaVarMi(eposta!))
        {
            throw new InvalidOperationException(
                ".env dosyasındaki yönetici e-postası zaten başka bir hesap tarafından kullanılıyor.");
        }

        KullaniciDeposu.Ekle(adSoyad!, eposta!, telefon!, sifre!, Rol.Yonetici);
    }
}
