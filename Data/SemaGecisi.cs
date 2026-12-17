using System;
using Microsoft.Data.Sqlite;

namespace AracKiralama.Data;

// Eski veritabanlarını (v0/v1/v2/v3) güncel şemaya (v4) taşır; kayıtlar korunur.
public static class SemaGecisi
{
    private const int HedefSurum = 4;

    private const string IndeksSql = @"
CREATE UNIQUE INDEX IF NOT EXISTS UX_Kiralamalar_KiradaArac
    ON Kiralamalar(AracId) WHERE Durum = 'Kiralandi';
CREATE INDEX IF NOT EXISTS IX_Kiralamalar_AracDurum
    ON Kiralamalar(AracId, Durum, BaslangicTarihi, BitisTarihi);
CREATE INDEX IF NOT EXISTS IX_Kiralamalar_Musteri
    ON Kiralamalar(MusteriId);
CREATE INDEX IF NOT EXISTS IX_Kiralamalar_DurumBitis
    ON Kiralamalar(Durum, BitisTarihi);
CREATE INDEX IF NOT EXISTS IX_TeslimIade_TurTarih
    ON TeslimIade(Tur, Tarih);
PRAGMA user_version = 4;";

    private const string KiralamaYenileSql = @"
CREATE TABLE Kiralamalar_yeni (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MusteriId INTEGER NOT NULL REFERENCES Kullanicilar(Id),
    AracId INTEGER NOT NULL REFERENCES Araclar(Id),
    BaslangicTarihi DATE NOT NULL CHECK (date(julianday(BaslangicTarihi)) IS BaslangicTarihi),
    BitisTarihi DATE NOT NULL CHECK (date(julianday(BitisTarihi)) IS BitisTarihi),
    GunlukUcret REAL NOT NULL CHECK (GunlukUcret > 0),
    ToplamUcret REAL NOT NULL CHECK (ToplamUcret > 0),
    Durum TEXT NOT NULL DEFAULT 'Beklemede'
        CHECK (Durum IN ('Beklemede', 'Onaylandi', 'Kiralandi', 'IadeEdildi', 'Reddedildi', 'IptalEdildi')),
    TalepTarihi DATE NOT NULL CHECK (date(julianday(TalepTarihi)) IS TalepTarihi),
    CHECK (BitisTarihi > BaslangicTarihi)
);
-- Bitiş <= başlangıç olan eski kayıtların bitişi +1 gün yapılır ve ToplamUcret tutarlı biçimde düzeltilir.
INSERT INTO Kiralamalar_yeni (Id, MusteriId, AracId, BaslangicTarihi, BitisTarihi, GunlukUcret, ToplamUcret, Durum, TalepTarihi)
SELECT Id, MusteriId, AracId, BaslangicTarihi,
       CASE WHEN BitisTarihi > BaslangicTarihi THEN BitisTarihi ELSE date(BaslangicTarihi, '+1 day') END,
       CASE WHEN GunlukUcret > 0 THEN GunlukUcret ELSE 1 END,
       CASE
           WHEN BitisTarihi > BaslangicTarihi AND ToplamUcret > 0 THEN ToplamUcret
           WHEN GunlukUcret > 0 THEN GunlukUcret
           ELSE 1
       END,
       Durum, TalepTarihi
FROM Kiralamalar;
DROP TABLE Kiralamalar;
ALTER TABLE Kiralamalar_yeni RENAME TO Kiralamalar;";

    private const string TamGecisSql = @"CREATE TABLE Kullanicilar_yeni (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AdSoyad TEXT NOT NULL,
    Eposta TEXT NOT NULL UNIQUE,
    ParolaOzeti TEXT NOT NULL,
    ParolaTuzu TEXT NOT NULL,
    Telefon TEXT NOT NULL,
    Rol TEXT NOT NULL CHECK (Rol IN ('Musteri', 'Personel', 'Yonetici')),
    Aktif INTEGER NOT NULL DEFAULT 1 CHECK (Aktif IN (0, 1))
);
INSERT INTO Kullanicilar_yeni (Id, AdSoyad, Eposta, ParolaOzeti, ParolaTuzu, Telefon, Rol, Aktif)
SELECT Id, AdSoyad, Eposta, ParolaOzeti, ParolaTuzu, Telefon, Rol, Aktif FROM Kullanicilar;
DROP TABLE Kullanicilar;
ALTER TABLE Kullanicilar_yeni RENAME TO Kullanicilar;

CREATE TABLE Araclar_yeni (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Plaka TEXT NOT NULL UNIQUE,
    Marka TEXT NOT NULL,
    Model TEXT NOT NULL,
    ModelYili INTEGER NOT NULL,
    Kategori TEXT NOT NULL,
    Yakit TEXT NOT NULL,
    Vites TEXT NOT NULL,
    Kilometre INTEGER NOT NULL CHECK (Kilometre >= 0),
    FotografYolu TEXT NOT NULL DEFAULT '',
    GunlukUcret REAL NOT NULL CHECK (GunlukUcret > 0),
    Durum TEXT NOT NULL DEFAULT 'Aktif' CHECK (Durum IN ('Aktif', 'Bakimda', 'Pasif'))
);
INSERT INTO Araclar_yeni (Id, Plaka, Marka, Model, ModelYili, Kategori, Yakit, Vites, Kilometre, FotografYolu, GunlukUcret, Durum)
SELECT Id, Plaka, Marka, Model, ModelYili, Kategori, Yakit, Vites, Kilometre, FotografYolu, GunlukUcret, Durum FROM Araclar;
DROP TABLE Araclar;
ALTER TABLE Araclar_yeni RENAME TO Araclar;
" + KiralamaYenileSql + @"

CREATE TABLE TeslimIade_yeni (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    KiralamaId INTEGER NOT NULL REFERENCES Kiralamalar(Id),
    Tur TEXT NOT NULL CHECK (Tur IN ('Teslim', 'Iade')),
    Tarih DATE NOT NULL CHECK (date(julianday(Tarih)) IS Tarih),
    Kilometre INTEGER NOT NULL CHECK (Kilometre >= 0),
    HasarNotu TEXT NOT NULL DEFAULT '',
    PersonelId INTEGER NOT NULL REFERENCES Kullanicilar(Id),
    UNIQUE (KiralamaId, Tur)
);
INSERT INTO TeslimIade_yeni (Id, KiralamaId, Tur, Tarih, Kilometre, HasarNotu, PersonelId)
SELECT Id, KiralamaId, Tur, Tarih, Kilometre, HasarNotu, PersonelId FROM TeslimIade;
DROP TABLE TeslimIade;
ALTER TABLE TeslimIade_yeni RENAME TO TeslimIade;
" + IndeksSql;

    private const string V3tenV4eSql = KiralamaYenileSql + IndeksSql;

    public static void Uygula()
    {
        // Tablo yeniden kurulurken yabancı anahtarlar kapalı bir bağlantı gerekir.
        using var baglanti = new SqliteConnection(Veritabani.BaglantiDizesi);
        baglanti.Open();

        using var zamanAsimi = baglanti.CreateCommand();
        zamanAsimi.CommandText = "PRAGMA busy_timeout = 5000;";
        zamanAsimi.ExecuteNonQuery();

        using var surum = baglanti.CreateCommand();
        surum.CommandText = "PRAGMA user_version;";
        long mevcut = (long)(surum.ExecuteScalar() ?? 0L);
        if (mevcut >= HedefSurum) return;

        using var varMi = baglanti.CreateCommand();
        varMi.CommandText =
            "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Kiralamalar';";
        // Yeni veritabanıysa şema dosyası zaten doğru tabloları kurar.
        if (Convert.ToInt32(varMi.ExecuteScalar()) == 0) return;

        using var kapat = baglanti.CreateCommand();
        kapat.CommandText = "PRAGMA foreign_keys = OFF;";
        kapat.ExecuteNonQuery();

        using var islem = baglanti.BeginTransaction();
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = mevcut >= 3 ? V3tenV4eSql : TamGecisSql;
        komut.ExecuteNonQuery();
        islem.Commit();
    }
}
