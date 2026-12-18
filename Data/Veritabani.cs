using System;
using System.IO;
using System.Threading;
using Microsoft.Data.Sqlite;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.Data;

public static class Veritabani
{
    private const string VarsayilanEnvIcerigi =
        "# İlk yönetici (admin) hesabı için gerekli bilgiler.\n" +
        "# Bu dosyayı \".env\" adıyla kopyalayıp kendi yönetici bilgilerinizi girin.\n" +
        "ADMIN_AD_SOYAD=Sistem Yöneticisi\n" +
        "ADMIN_EPOSTA=admin@arac.com\n" +
        "ADMIN_TELEFON=0500 000 00 01\n" +
        "ADMIN_SIFRE=DEGISTIRIN_Guclu-Bir-Parola-1\n";

    private static readonly object EnvKilidi = new();
    private static FileSystemWatcher? _envIzleyici;
    private static Timer? _envZamanlayici;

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

    public static string EnvOrnekYolu => Path.Combine(UygulamaKlasoru, ".env.example");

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

        EnvDosyasiniHazirla();
        EnvAdminSenkronizeEt();
        EnvIzleyiciyiBaslat();
    }

    // .env yoksa .env.example dosyasındaki (veya varsayılan) değerlerle otomatik oluşturur.
    public static void EnvDosyasiniHazirla()
    {
        lock (EnvKilidi)
        {
            if (File.Exists(EnvYolu))
                return;

            string? ornek = null;
            if (File.Exists(EnvOrnekYolu))
                ornek = EnvOrnekYolu;
            else
            {
                string derlemeOrnek = Path.Combine(AppContext.BaseDirectory, ".env.example");
                if (File.Exists(derlemeOrnek))
                    ornek = derlemeOrnek;
            }

            if (ornek is not null)
                File.Copy(ornek, EnvYolu, overwrite: false);
            else
                File.WriteAllText(EnvYolu, VarsayilanEnvIcerigi);
        }
    }

    // .env içindeki yönetici bilgilerini veritabanına ekler veya değişiklik varsa günceller.
    public static void EnvAdminSenkronizeEt()
    {
        lock (EnvKilidi)
        {
            if (!File.Exists(EnvYolu))
                EnvDosyasiniHazirla();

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
                    $".env dosyasındaki yönetici bilgileri geçersiz: {hata}");
            }

            string temizAd = adSoyad!.Trim();
            string temizEposta = eposta!.Trim().ToLowerInvariant();
            string temizTelefon = telefon!.Trim();
            string hamSifre = sifre!;

            using var baglanti = BaglantiAc();
            using var islem = YazmaIslemiBaslat(baglanti);

            var mevcut = KullaniciDeposu.YoneticiKaydiGetir(baglanti, islem, temizEposta);
            if (mevcut is null)
            {
                if (KullaniciDeposu.EpostaVarMi(baglanti, islem, temizEposta))
                {
                    throw new InvalidOperationException(
                        ".env dosyasındaki yönetici e-postası zaten başka bir hesap tarafından kullanılıyor.");
                }

                KullaniciDeposu.Ekle(baglanti, islem, temizAd, temizEposta, temizTelefon, hamSifre, Rol.Yonetici);
                islem.Commit();
                return;
            }

            if (KullaniciDeposu.EpostaBaskasindaVarMi(baglanti, islem, temizEposta, mevcut.Value.Id))
            {
                throw new InvalidOperationException(
                    ".env dosyasındaki yönetici e-postası zaten başka bir hesap tarafından kullanılıyor.");
            }

            bool sifreAyni = SifreServisi.Dogrula(
                hamSifre, mevcut.Value.ParolaOzeti, mevcut.Value.ParolaTuzu, out bool guncellemeGerekli);

            bool alanDegisti =
                mevcut.Value.AdSoyad != temizAd
                || mevcut.Value.Eposta != temizEposta
                || mevcut.Value.Telefon != temizTelefon
                || !mevcut.Value.Aktif;
            bool sifreDegisti = !sifreAyni || guncellemeGerekli;

            if (!alanDegisti && !sifreDegisti)
                return;

            string? yeniOzet = null;
            string? yeniTuz = null;
            if (sifreDegisti)
                (yeniOzet, yeniTuz) = SifreServisi.Olustur(hamSifre);

            KullaniciDeposu.YoneticiBilgileriniGuncelle(
                baglanti, islem, mevcut.Value.Id,
                temizAd, temizEposta, temizTelefon, yeniOzet, yeniTuz);
            islem.Commit();

            // Uygulama açıkken giriş yapmış yöneticiyse bellek bilgisini de güncelle.
            if (Oturum.Aktif is not null && Oturum.Aktif.Id == mevcut.Value.Id)
            {
                Oturum.Aktif.AdSoyad = temizAd;
                Oturum.Aktif.Eposta = temizEposta;
                Oturum.Aktif.Telefon = temizTelefon;
                Oturum.Aktif.Aktif = true;
            }
        }
    }

    // Uygulama çalışırken .env kaydedilirse değişikliği otomatik olarak veritabanına yansıtır.
    public static void EnvIzleyiciyiBaslat()
    {
        lock (EnvKilidi)
        {
            if (_envIzleyici is not null)
                return;

            try
            {
                string klasor = UygulamaKlasoru;
                if (!Directory.Exists(klasor))
                    return;

                _envZamanlayici = new Timer(EnvDegisikliginiUygula, null,
                    Timeout.Infinite, Timeout.Infinite);

                // Bazı düzenleyiciler geçici dosya üzerinden yeniden adlandırarak kaydettiği için
                // kök klasörü izleyip yalnızca ".env" adına ait olayları işleriz.
                _envIzleyici = new FileSystemWatcher(klasor)
                {
                    NotifyFilter = NotifyFilters.LastWrite
                                   | NotifyFilters.FileName
                                   | NotifyFilters.Size
                                   | NotifyFilters.CreationTime,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents = true
                };

                _envIzleyici.Changed += EnvDosyasiDegisti;
                _envIzleyici.Created += EnvDosyasiDegisti;
                _envIzleyici.Renamed += EnvDosyasiYenidenAdlandirildi;
            }
            catch (Exception)
            {
                // Dosya izleyicisi açılamazsa uygulama açılış senkronizasyonuyla çalışmaya devam eder.
                EnvIzleyiciyiDurdur();
            }
        }
    }

    public static void EnvIzleyiciyiDurdur()
    {
        lock (EnvKilidi)
        {
            if (_envIzleyici is not null)
            {
                _envIzleyici.EnableRaisingEvents = false;
                _envIzleyici.Changed -= EnvDosyasiDegisti;
                _envIzleyici.Created -= EnvDosyasiDegisti;
                _envIzleyici.Renamed -= EnvDosyasiYenidenAdlandirildi;
                _envIzleyici.Dispose();
                _envIzleyici = null;
            }

            _envZamanlayici?.Dispose();
            _envZamanlayici = null;
        }
    }

    private static void EnvDosyasiDegisti(object sender, FileSystemEventArgs e)
    {
        if (string.Equals(e.Name, ".env", StringComparison.OrdinalIgnoreCase))
            ZamanlayiciyiTetikle(400);
    }

    private static void EnvDosyasiYenidenAdlandirildi(object sender, RenamedEventArgs e)
    {
        if (string.Equals(e.Name, ".env", StringComparison.OrdinalIgnoreCase))
            ZamanlayiciyiTetikle(400);
    }

    private static void ZamanlayiciyiTetikle(int ms)
    {
        try
        {
            _envZamanlayici?.Change(ms, Timeout.Infinite);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static void EnvDegisikliginiUygula(object? durum)
    {
        if (!File.Exists(EnvYolu))
            return;

        for (int deneme = 0; deneme < 3; deneme++)
        {
            try
            {
                EnvAdminSenkronizeEt();
                return;
            }
            catch (IOException) when (deneme < 2)
            {
                // Düzenleyici dosyayı henüz kapatmadıysa kısa süre bekleyip tekrar dene.
                Thread.Sleep(250);
            }
            catch (Exception)
            {
                // Yarım yazılmış veya geçersiz .env düzenlemesi çalışan uygulamayı durdurmamalı.
                return;
            }
        }
    }
}
