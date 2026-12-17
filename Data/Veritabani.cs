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

    public static SqliteConnection BaglantiAc()
    {
        var baglanti = new SqliteConnection($"Data Source={DbYolu}");
        baglanti.Open();

        using var komut = baglanti.CreateCommand();
        komut.CommandText = "PRAGMA foreign_keys = ON;";
        komut.ExecuteNonQuery();
        return baglanti;
    }

    public static void Baslat()
    {
        Directory.CreateDirectory(Klasor);

        if (!File.Exists(SemaSqlYolu))
        {
            throw new FileNotFoundException(
                "Veritabanı şema dosyası bulunamadı (Assets/veritabani.sql).",
                SemaSqlYolu);
        }

        string semaSql = File.ReadAllText(SemaSqlYolu);

        SemaGecisi.Uygula();

        using (var baglanti = BaglantiAc())
        using (var komut = baglanti.CreateCommand())
        {
            komut.CommandText = semaSql;
            komut.ExecuteNonQuery();
        }

        IlkAdminiOlustur();
    }

    // Yalnızca sistemde henüz yönetici yoksa .env dosyasındaki bilgilerle ilk admini oluşturur.
    private static void IlkAdminiOlustur()
    {
        if (KullaniciDeposu.YoneticiVarMi())
            return;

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

        if (!KullaniciDeposu.EpostaVarMi(eposta!))
        {
            KullaniciDeposu.Ekle(adSoyad!, eposta!, telefon!, sifre!, Rol.Yonetici);
        }
    }
}
