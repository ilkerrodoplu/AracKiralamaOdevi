-- Araç Kiralama Yönetim Sistemi - Veritabanı Tablo Şeması
-- Uygulama ilk açıldığında tablolar yoksa bu dosya çalıştırılarak oluşturulur.

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Kullanicilar (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AdSoyad TEXT NOT NULL,
    Eposta TEXT NOT NULL UNIQUE,
    ParolaOzeti TEXT NOT NULL,
    ParolaTuzu TEXT NOT NULL,
    Telefon TEXT NOT NULL,
    Rol TEXT NOT NULL CHECK (Rol IN ('Musteri', 'Personel', 'Yonetici')),
    Aktif INTEGER NOT NULL DEFAULT 1 CHECK (Aktif IN (0, 1))
);

CREATE TABLE IF NOT EXISTS Araclar (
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

CREATE TABLE IF NOT EXISTS Kiralamalar (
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

CREATE TABLE IF NOT EXISTS TeslimIade (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    KiralamaId INTEGER NOT NULL REFERENCES Kiralamalar(Id),
    Tur TEXT NOT NULL CHECK (Tur IN ('Teslim', 'Iade')),
    Tarih DATE NOT NULL CHECK (date(julianday(Tarih)) IS Tarih),
    Kilometre INTEGER NOT NULL CHECK (Kilometre >= 0),
    HasarNotu TEXT NOT NULL DEFAULT '',
    PersonelId INTEGER NOT NULL REFERENCES Kullanicilar(Id),
    UNIQUE (KiralamaId, Tur)
);

-- Aynı araç aynı anda yalnızca tek bir aktif "Kiralandi" kaydında olabilir.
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

-- Şema sürümü: 2 = DATE tarihleri, rol/durum/tür CHECK kısıtları.
--              3 = bitiş tarihi başlangıçtan kesin sonra (BitisTarihi > BaslangicTarihi).
--              4 = kiralama ücret CHECK kısıtları, tekil kirada-araç indeksi ve performans indeksleri.
PRAGMA user_version = 4;
