-- Araç Kiralama Yönetim Sistemi - Örnek (Sahte) Veriler (İsteğe Bağlı)
-- Bu dosya uygulama açılışında otomatik ÇALIŞTIRILMAZ.
-- Deneme araçları, kullanıcıları ve kiralamaları Assets/arac.db veritabanına eklemek istediğinizde
-- DB Browser for SQLite veya sqlite3 ile manuel olarak çalıştırabilirsiniz.
-- Tüm sahte kullanıcıların parolası: Ornek123  (e-postalar @ornek.com ile biter)
-- Kiralama tarihleri çalıştırıldığı güne göre ayarlanır. Dosya birden çok kez çalıştırılabilir.
-- Teslim etmeden önce örnek verileri silmeyi unutmayın (bölüm sonundaki silme komutları).

INSERT OR IGNORE INTO Araclar
    (Plaka, Marka, Model, ModelYili, Kategori, Yakit, Vites, Kilometre, FotografYolu, GunlukUcret, Durum)
VALUES
    ('39 ABC 101', 'Renault', 'Clio', 2023, 'Ekonomik', 'Benzin', 'Manuel', 18000, 'Assets/Araclar/clio.jpg', 1200, 'Aktif'),
    ('39 ABC 102', 'Fiat', 'Egea', 2022, 'Ekonomik', 'Dizel', 'Manuel', 42000, 'Assets/Araclar/egea.jpg', 1300, 'Aktif'),
    ('39 ABC 103', 'Toyota', 'Corolla', 2024, 'Konfor', 'Hibrit', 'Otomatik', 9000, 'Assets/Araclar/corolla.jpg', 1900, 'Aktif'),
    ('39 ABC 104', 'Volkswagen', 'Passat', 2023, 'Konfor', 'Dizel', 'Otomatik', 27000, 'Assets/Araclar/passat.jpg', 2300, 'Aktif'),
    ('39 ABC 105', 'Dacia', 'Duster', 2023, 'SUV', 'Dizel', 'Manuel', 31000, 'Assets/Araclar/duster.jpg', 2000, 'Aktif'),
    ('39 ABC 106', 'Tesla', 'Model Y', 2024, 'Elektrikli', 'Elektrik', 'Otomatik', 5000, 'Assets/Araclar/modely.jpg', 3500, 'Aktif'),
    ('39 ABC 107', 'Hyundai', 'i20', 2023, 'Ekonomik', 'Benzin', 'Manuel', 22000, 'Assets/Araclar/i20.jpg', 1250, 'Aktif'),
    ('39 ABC 108', 'Peugeot', '3008', 2022, 'SUV', 'Dizel', 'Otomatik', 38000, 'Assets/Araclar/3008.jpg', 2400, 'Aktif'),
    ('39 ABC 109', 'Honda', 'Civic', 2023, 'Konfor', 'Benzin', 'Otomatik', 15000, 'Assets/Araclar/civic.jpg', 2100, 'Aktif'),
    ('39 ABC 110', 'Renault', 'Megane', 2021, 'Konfor', 'Dizel', 'Manuel', 61000, 'Assets/Araclar/megane.jpg', 1600, 'Bakimda'),
    ('39 ABC 111', 'BMW', '320i', 2024, 'Lüks', 'Benzin', 'Otomatik', 8500, 'Assets/Araclar/bmw320i.jpg', 4200, 'Aktif'),
    ('39 ABC 112', 'Mercedes-Benz', 'C 200', 2024, 'Lüks', 'Hibrit', 'Otomatik', 4200, 'Assets/Araclar/c200.jpg', 4800, 'Aktif');

-- Sahte kullanıcılar (1 personel, 6 müşteri). Parola: Ornek123
INSERT OR IGNORE INTO Kullanicilar
    (AdSoyad, Eposta, ParolaOzeti, ParolaTuzu, Telefon, Rol, Aktif)
VALUES
    ('Ahmet Yılmaz', 'ahmet.yilmaz@ornek.com', 'qMfuA8uAlIa4LqAEF3RaZ7KYT+6TmFoh/qhyC5Yc/i0=', 'AeDKbI4K4wr84RSWEh4jQw==', '0532 111 22 33', 'Personel', 1),
    ('Ayşe Demir', 'ayse.demir@ornek.com', 'cZtf+MBsDw/2qIAKkX/kFwtVXKgh6Q6AAPY4poELzoY=', 'RMYbzqzAzeTkk13048TsXQ==', '0533 222 33 44', 'Musteri', 1),
    ('Mehmet Kaya', 'mehmet.kaya@ornek.com', 'C4WqEHNao22VMwXjT5USglDQAZiKkwlanhmqQrOff8o=', 'tsVJ0aTj5Ge3RZZ5BXtiCA==', '0534 333 44 55', 'Musteri', 1),
    ('Zeynep Çelik', 'zeynep.celik@ornek.com', 'BJ2OWREgG2CCUR/97DczXIelIKWERkxllTvsXLtXXNw=', 'Y/nL9zbJNerLg+CBbAVw7w==', '0535 444 55 66', 'Musteri', 1),
    ('Can Öztürk', 'can.ozturk@ornek.com', 'X9KtvVenYEryC7oiPO8mMCh3X+cm6G7DW4GVNzVVgUE=', 'W8ZjVR6NBDyxLzkTtRXkQA==', '0536 555 66 77', 'Musteri', 1),
    ('Elif Arslan', 'elif.arslan@ornek.com', 'm8rDAy817BpAYZpKtsZ2OrQ/0UGaO5+b1PXzUG54NBI=', '9HnVlXp5rsHKZCFxe5nVGw==', '0537 666 77 88', 'Musteri', 1),
    ('Burak Şahin', 'burak.sahin@ornek.com', 'xYcaD+4qLHhk25pwx3d8CV4IjEbuqW5GXTMosT24icc=', 'v6efsHSOGIfLiZoWTTEoHA==', '0538 777 88 99', 'Musteri', 1);

-- Sahte kiralamalar: tüm durumlardan tutarlı örnekler (çakışmasız, tek komut, yinelenmez)
WITH v(eposta, plaka, bas, bit, gunluk, toplam, durum, talep) AS (VALUES
    ('ayse.demir@ornek.com',   '39 ABC 101', -20, -15, 1200, 6000,  'IadeEdildi',  -22),
    ('mehmet.kaya@ornek.com',  '39 ABC 102', -12,  -9, 1300, 3900,  'IadeEdildi',  -14),
    ('zeynep.celik@ornek.com', '39 ABC 105', -30, -27, 2000, 6000,  'IadeEdildi',  -33),
    ('burak.sahin@ornek.com',  '39 ABC 111',  -5,  -1, 4200, 16800, 'IadeEdildi',   -7),
    ('zeynep.celik@ornek.com', '39 ABC 103',  -3,   2, 1900, 9500,  'Kiralandi',    -6),
    ('can.ozturk@ornek.com',   '39 ABC 104',  -6,  -2, 2300, 9200,  'Kiralandi',    -9),
    ('mehmet.kaya@ornek.com',  '39 ABC 107',   0,   3, 1250, 3750,  'Onaylandi',    -2),
    ('elif.arslan@ornek.com',  '39 ABC 105',   3,   7, 2000, 8000,  'Onaylandi',    -1),
    ('burak.sahin@ornek.com',  '39 ABC 106',   5,   8, 3500, 10500, 'Beklemede',     0),
    ('ayse.demir@ornek.com',   '39 ABC 102',   2,   4, 1300, 2600,  'Beklemede',     0),
    ('can.ozturk@ornek.com',   '39 ABC 109',   4,   7, 2100, 6300,  'Beklemede',     0),
    ('mehmet.kaya@ornek.com',  '39 ABC 101',   1,   3, 1200, 2400,  'Reddedildi',   -2),
    ('elif.arslan@ornek.com',  '39 ABC 104',  10,  14, 2300, 9200,  'IptalEdildi',  -1))
INSERT INTO Kiralamalar
    (MusteriId, AracId, BaslangicTarihi, BitisTarihi, GunlukUcret, ToplamUcret, Durum, TalepTarihi)
SELECT u.Id, a.Id,
       date('now', 'localtime', v.bas || ' days'), date('now', 'localtime', v.bit || ' days'),
       v.gunluk, v.toplam, v.durum, date('now', 'localtime', v.talep || ' days')
FROM v
JOIN Kullanicilar u ON u.Eposta = v.eposta
JOIN Araclar a ON a.Plaka = v.plaka
WHERE NOT EXISTS (
    SELECT 1 FROM Kiralamalar k JOIN Kullanicilar m ON m.Id = k.MusteriId
    WHERE m.Eposta LIKE '%@ornek.com');

-- Teslim edilmiş ve iade edilmiş kiralamalar için kilometre-tutarlı teslim/iade kayıtları
INSERT OR IGNORE INTO TeslimIade (KiralamaId, Tur, Tarih, Kilometre, HasarNotu, PersonelId)
SELECT k.Id, 'Teslim', k.BaslangicTarihi,
       CASE WHEN k.Durum = 'IadeEdildi' THEN a.Kilometre - 600 ELSE a.Kilometre END,
       '',
       (SELECT Id FROM Kullanicilar WHERE Eposta = 'ahmet.yilmaz@ornek.com')
FROM Kiralamalar k
JOIN Araclar a ON a.Id = k.AracId
JOIN Kullanicilar m ON m.Id = k.MusteriId
WHERE m.Eposta LIKE '%@ornek.com' AND k.Durum IN ('Kiralandi', 'IadeEdildi');

INSERT OR IGNORE INTO TeslimIade (KiralamaId, Tur, Tarih, Kilometre, HasarNotu, PersonelId)
SELECT k.Id, 'Iade', k.BitisTarihi, a.Kilometre, 'Hasar yok',
       (SELECT Id FROM Kullanicilar WHERE Eposta = 'ahmet.yilmaz@ornek.com')
FROM Kiralamalar k
JOIN Araclar a ON a.Id = k.AracId
JOIN Kullanicilar m ON m.Id = k.MusteriId
WHERE m.Eposta LIKE '%@ornek.com' AND k.Durum = 'IadeEdildi';

-- ÖRNEK VERİLERİ SİLMEK İÇİN (teslimden önce, sırayla çalıştırın):
-- DELETE FROM TeslimIade WHERE KiralamaId IN (SELECT k.Id FROM Kiralamalar k JOIN Kullanicilar u ON u.Id = k.MusteriId WHERE u.Eposta LIKE '%@ornek.com');
-- DELETE FROM Kiralamalar WHERE MusteriId IN (SELECT Id FROM Kullanicilar WHERE Eposta LIKE '%@ornek.com');
-- DELETE FROM Kullanicilar WHERE Eposta LIKE '%@ornek.com';
-- DELETE FROM Araclar WHERE Plaka BETWEEN '39 ABC 101' AND '39 ABC 112' AND Id NOT IN (SELECT AracId FROM Kiralamalar);
