using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using AracKiralama.Models;

namespace AracKiralama.Data;

public static class KiralamaDeposu
{
    private const string TarihBicimi = "yyyy-MM-dd";

    public static string Metin(DateTime tarih) =>
        tarih.ToString(TarihBicimi, CultureInfo.InvariantCulture);

    public static string Bugun => Metin(DateTime.Today);

    private static DateTime Tarih(string metin) =>
        DateTime.TryParseExact(metin, TarihBicimi, CultureInfo.InvariantCulture,
                               DateTimeStyles.None, out var dt)
            ? dt
            : DateTime.Today;

    private const string Secim = @"
        SELECT k.Id, k.MusteriId, k.AracId, k.BaslangicTarihi, k.BitisTarihi,
               k.GunlukUcret, k.ToplamUcret, k.Durum, k.TalepTarihi,
               u.AdSoyad, u.Eposta, u.Telefon,
               a.Marka || ' ' || a.Model, a.Plaka, a.Kilometre,
               t.Kilometre, t.Tarih, t.HasarNotu,
               i.Kilometre, i.Tarih, i.HasarNotu
        FROM Kiralamalar k
        JOIN Kullanicilar u ON u.Id = k.MusteriId
        JOIN Araclar a ON a.Id = k.AracId
        LEFT JOIN TeslimIade t ON t.KiralamaId = k.Id AND t.Tur = 'Teslim'
        LEFT JOIN TeslimIade i ON i.KiralamaId = k.Id AND i.Tur = 'Iade' ";

    public static List<Kiralama> TumunuListele()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "ORDER BY k.Id DESC;";
        return ListeOku(komut);
    }

    public static List<Kiralama> MusteriyeGoreListele(int musteriId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "WHERE k.MusteriId = $m ORDER BY k.Id DESC;";
        komut.Parameters.AddWithValue("$m", musteriId);
        return ListeOku(komut);
    }

    public static List<Kiralama> TeslimIadeListele()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim +
            "WHERE k.Durum IN ('Onaylandi', 'Kiralandi') ORDER BY k.Id DESC;";
        return ListeOku(komut);
    }

    public static List<Kiralama> BugunTeslimEdilenler()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + @"
            WHERE k.Id IN (SELECT KiralamaId FROM TeslimIade
                           WHERE Tur = 'Teslim' AND Tarih = $t)
            ORDER BY k.Id DESC;";
        komut.Parameters.AddWithValue("$t", Bugun);
        return ListeOku(komut);
    }

    public static List<Kiralama> BugunIadeEdilenler()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + @"
            WHERE k.Id IN (SELECT KiralamaId FROM TeslimIade
                           WHERE Tur = 'Iade' AND Tarih = $t)
            ORDER BY k.Id DESC;";
        komut.Parameters.AddWithValue("$t", Bugun);
        return ListeOku(komut);
    }

    public static List<Kiralama> TeslimiBeklenenler()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        // Bitiş günü gelmiş veya geçmiş onaylı kayıtlar artık teslim edilemez (KiralamaServisi.Teslim).
        komut.CommandText = Secim + @"
            WHERE k.Durum = 'Onaylandi' AND k.BitisTarihi > $t
            ORDER BY k.BaslangicTarihi ASC, k.Id DESC;";
        komut.Parameters.AddWithValue("$t", Bugun);
        return ListeOku(komut);
    }

    public static int BekleyenSayisi()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT COUNT(*) FROM Kiralamalar WHERE Durum = 'Beklemede';";
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    public static List<Kiralama> GecikenleriListele()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + @"
            WHERE k.Durum = 'Kiralandi' AND k.BitisTarihi < $t
            ORDER BY k.BitisTarihi ASC;";
        komut.Parameters.AddWithValue("$t", Bugun);
        return ListeOku(komut);
    }

    public static bool AracGecikmisMi(int aracId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return AracGecikmisMi(baglanti, null, aracId);
    }

    public static bool AracGecikmisMi(SqliteConnection baglanti, SqliteTransaction? islem, int aracId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            SELECT COUNT(*) FROM Kiralamalar
            WHERE AracId = $a AND Durum = 'Kiralandi' AND BitisTarihi < $t;";
        komut.Parameters.AddWithValue("$a", aracId);
        komut.Parameters.AddWithValue("$t", Bugun);
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static bool AracinOnayliRezervasyonuVarMi(SqliteConnection baglanti,
                                                     SqliteTransaction? islem, int aracId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            SELECT COUNT(*) FROM Kiralamalar
            WHERE AracId = $a AND Durum = 'Onaylandi';";
        komut.Parameters.AddWithValue("$a", aracId);
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static bool MusteriAyniAracBekleyenVarMi(SqliteConnection baglanti,
        SqliteTransaction islem, int musteriId, int aracId, DateTime bas, DateTime bit)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            SELECT COUNT(*) FROM Kiralamalar
            WHERE MusteriId = $m
              AND AracId = $a
              AND Durum = 'Beklemede'
              AND BaslangicTarihi < $bit
              AND BitisTarihi > $bas;";
        komut.Parameters.AddWithValue("$m", musteriId);
        komut.Parameters.AddWithValue("$a", aracId);
        komut.Parameters.AddWithValue("$bas", Metin(bas));
        komut.Parameters.AddWithValue("$bit", Metin(bit));
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static int MusteriBekleyenSayisi(SqliteConnection baglanti,
        SqliteTransaction islem, int musteriId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText =
            "SELECT COUNT(*) FROM Kiralamalar WHERE MusteriId = $m AND Durum = 'Beklemede';";
        komut.Parameters.AddWithValue("$m", musteriId);
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    public static Kiralama? AracaGoreKiradaki(int aracId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return AracaGoreKiradaki(baglanti, null, aracId);
    }

    public static Kiralama? AracaGoreKiradaki(SqliteConnection baglanti,
                                              SqliteTransaction? islem, int aracId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = Secim +
            "WHERE k.AracId = $a AND k.Durum = 'Kiralandi' ORDER BY k.Id DESC;";
        komut.Parameters.AddWithValue("$a", aracId);
        var liste = ListeOku(komut);
        return liste.Count > 0 ? liste[0] : null;
    }

    public static HashSet<int> KiradaOlanAracIdleri()
    {
        var sonuc = new HashSet<int>();
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText =
            "SELECT DISTINCT AracId FROM Kiralamalar WHERE Durum = 'Kiralandi';";
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            sonuc.Add(okuyucu.GetInt32(0));
        return sonuc;
    }

    // Seçili aracın onaylı veya kirada olan güncel/gelecek tarih aralıklarını döndürür.
    // İade edilmemiş (gecikmiş) kiralama her zaman listelenir.
    public static List<(DateTime Bas, DateTime Bit, bool Gecikmis)> AracDoluAraliklar(int aracId)
    {
        var liste = new List<(DateTime, DateTime, bool)>();
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            SELECT BaslangicTarihi, BitisTarihi, Durum
            FROM Kiralamalar
            WHERE AracId = $a
              AND Durum IN ('Onaylandi', 'Kiralandi')
              AND (BitisTarihi >= $bugun OR Durum = 'Kiralandi')
            ORDER BY BaslangicTarihi ASC;";
        komut.Parameters.AddWithValue("$a", aracId);
        komut.Parameters.AddWithValue("$bugun", Bugun);

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            DateTime bas = Tarih(okuyucu.GetString(0));
            DateTime bit = Tarih(okuyucu.GetString(1));
            bool kirada = okuyucu.GetString(2) == "Kiralandi";
            bool gecikmis = kirada && bit < DateTime.Today;
            DateTime yarin = DateTime.Today.AddDays(1);
            DateTime gorunenBit = kirada && bit <= DateTime.Today ? yarin : bit;
            liste.Add((bas, gorunenBit, gecikmis));
        }
        return liste;
    }

    public static Kiralama? Getir(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return Getir(baglanti, null, id);
    }

    public static Kiralama? Getir(SqliteConnection baglanti, SqliteTransaction? islem, int id)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = Secim + "WHERE k.Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        var liste = ListeOku(komut);
        return liste.Count > 0 ? liste[0] : null;
    }

    // Onaylanmış veya kiralanmış kayıtlarla tarih aralığı çakışıyor mu?
    // Araç gecikmiş ve henüz iade edilmediyse dönüş tarihi bilinmediğinden tüm tarihler kapalıdır.
    // Bitiş günü bugün olan ve henüz iade alınmamış kirada araç, iade edilene kadar bugünü kapalı tutar.
    public static bool Cakisiyor(int aracId, DateTime baslangic,
                                 DateTime bitis, int haricId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return Cakisiyor(baglanti, null, aracId, baslangic, bitis, haricId);
    }

    public static bool Cakisiyor(SqliteConnection baglanti, SqliteTransaction? islem,
                                 int aracId, DateTime baslangic,
                                 DateTime bitis, int haricId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            SELECT COUNT(*) FROM Kiralamalar
            WHERE AracId = $a
              AND Id <> $h
              AND (
                  (Durum = 'Kiralandi' AND BitisTarihi < $bugun)
                  OR (
                      Durum IN ('Onaylandi', 'Kiralandi')
                      AND BaslangicTarihi < $bit
                      AND (CASE WHEN Durum = 'Kiralandi' AND BitisTarihi = $bugun
                                THEN $yarin ELSE BitisTarihi END) > $bas
                  )
              );";
        komut.Parameters.AddWithValue("$bugun", Bugun);
        komut.Parameters.AddWithValue("$yarin", Metin(DateTime.Today.AddDays(1)));
        komut.Parameters.AddWithValue("$a", aracId);
        komut.Parameters.AddWithValue("$h", haricId);
        komut.Parameters.AddWithValue("$bas", Metin(baslangic));
        komut.Parameters.AddWithValue("$bit", Metin(bitis));
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static void Ekle(SqliteConnection baglanti, SqliteTransaction islem, Kiralama k)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            INSERT INTO Kiralamalar
                (MusteriId, AracId, BaslangicTarihi, BitisTarihi,
                 GunlukUcret, ToplamUcret, Durum, TalepTarihi)
            VALUES ($m, $a, $bas, $bit, $gun, $top, 'Beklemede', $talep);";
        komut.Parameters.AddWithValue("$m", k.MusteriId);
        komut.Parameters.AddWithValue("$a", k.AracId);
        komut.Parameters.AddWithValue("$bas", Metin(k.BaslangicTarihi));
        komut.Parameters.AddWithValue("$bit", Metin(k.BitisTarihi));
        komut.Parameters.AddWithValue("$gun", (double)Math.Round(k.GunlukUcret, 2));
        komut.Parameters.AddWithValue("$top", (double)Math.Round(k.ToplamUcret, 2));
        komut.Parameters.AddWithValue("$talep", Bugun);
        komut.ExecuteNonQuery();
    }

    // Yalnızca beklenen önceki durum eşleşiyorsa günceller (yarış durumlarını engeller).
    public static bool DurumGuncelle(SqliteConnection baglanti, SqliteTransaction islem,
                                     int id, KiralamaDurumu beklenen, KiralamaDurumu yeni)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText =
            "UPDATE Kiralamalar SET Durum = $yeni WHERE Id = $id AND Durum = $eski;";
        komut.Parameters.AddWithValue("$yeni", yeni.ToString());
        komut.Parameters.AddWithValue("$id", id);
        komut.Parameters.AddWithValue("$eski", beklenen.ToString());
        return komut.ExecuteNonQuery() == 1;
    }

    // Teslim kaydı, durum değişikliği ve gerekiyorsa araç kilometresi aynı işlemde güncellenir.
    public static bool TeslimKaydet(SqliteConnection baglanti, SqliteTransaction islem,
                                    int kiralamaId, int aracId, int personelId,
                                    int km, string hasar)
    {
        using var durumKomut = baglanti.CreateCommand();
        durumKomut.Transaction = islem;
        durumKomut.CommandText =
            "UPDATE Kiralamalar SET Durum = 'Kiralandi' WHERE Id = $id AND Durum = 'Onaylandi';";
        durumKomut.Parameters.AddWithValue("$id", kiralamaId);
        if (durumKomut.ExecuteNonQuery() != 1)
            return false;

        TeslimIadeEkle(baglanti, islem, kiralamaId, "Teslim", personelId, km, hasar);

        using var kmKomut = baglanti.CreateCommand();
        kmKomut.Transaction = islem;
        kmKomut.CommandText =
            "UPDATE Araclar SET Kilometre = $km WHERE Id = $a AND Kilometre < $km;";
        kmKomut.Parameters.AddWithValue("$km", km);
        kmKomut.Parameters.AddWithValue("$a", aracId);
        kmKomut.ExecuteNonQuery();

        return true;
    }

    public static bool IadeKaydet(SqliteConnection baglanti, SqliteTransaction islem,
                                  int kiralamaId, int aracId, int personelId,
                                  int km, string hasar, decimal toplamUcret)
    {
        using var durumKomut = baglanti.CreateCommand();
        durumKomut.Transaction = islem;
        durumKomut.CommandText = @"
            UPDATE Kiralamalar
            SET Durum = 'IadeEdildi', ToplamUcret = $top
            WHERE Id = $id AND Durum = 'Kiralandi';";
        durumKomut.Parameters.AddWithValue("$top", (double)Math.Round(toplamUcret, 2));
        durumKomut.Parameters.AddWithValue("$id", kiralamaId);
        if (durumKomut.ExecuteNonQuery() != 1)
            return false;

        TeslimIadeEkle(baglanti, islem, kiralamaId, "Iade", personelId, km, hasar);

        using var kmKomut = baglanti.CreateCommand();
        kmKomut.Transaction = islem;
        kmKomut.CommandText =
            "UPDATE Araclar SET Kilometre = $km WHERE Id = $a;";
        kmKomut.Parameters.AddWithValue("$km", km);
        kmKomut.Parameters.AddWithValue("$a", aracId);
        kmKomut.ExecuteNonQuery();

        return true;
    }

    private static void TeslimIadeEkle(SqliteConnection baglanti,
        SqliteTransaction islem, int kiralamaId, string tur,
        int personelId, int km, string hasar)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            INSERT INTO TeslimIade
                (KiralamaId, Tur, Tarih, Kilometre, HasarNotu, PersonelId)
            VALUES ($k, $tur, $tarih, $km, $hasar, $p);";
        komut.Parameters.AddWithValue("$k", kiralamaId);
        komut.Parameters.AddWithValue("$tur", tur);
        komut.Parameters.AddWithValue("$tarih", Bugun);
        komut.Parameters.AddWithValue("$km", km);
        komut.Parameters.AddWithValue("$hasar", hasar);
        komut.Parameters.AddWithValue("$p", personelId);
        komut.ExecuteNonQuery();
    }

    private static List<Kiralama> ListeOku(SqliteCommand komut)
    {
        var liste = new List<Kiralama>();
        using var o = komut.ExecuteReader();
        while (o.Read())
        {
            string durumMetin = o.GetString(7);
            KiralamaDurumu durum = Enum.TryParse<KiralamaDurumu>(durumMetin, out var cozulmus)
                ? cozulmus
                : KiralamaDurumu.IptalEdildi;

            liste.Add(new Kiralama
            {
                Id = o.GetInt32(0),
                MusteriId = o.GetInt32(1),
                AracId = o.GetInt32(2),
                BaslangicTarihi = Tarih(o.GetString(3)),
                BitisTarihi = Tarih(o.GetString(4)),
                GunlukUcret = AracDeposu.ParaOku(o, 5),
                ToplamUcret = AracDeposu.ParaOku(o, 6),
                Durum = durum,
                TalepTarihi = Tarih(o.GetString(8)),
                MusteriAdSoyad = o.GetString(9),
                MusteriEposta = o.GetString(10),
                MusteriTelefon = o.GetString(11),
                AracAdi = o.GetString(12),
                Plaka = o.GetString(13),
                AracKilometre = o.GetInt32(14),
                TeslimKilometre = o.IsDBNull(15) ? null : o.GetInt32(15),
                TeslimTarihi = TarihMetni(o, 16),
                TeslimHasarNotu = o.IsDBNull(17) ? "" : o.GetString(17),
                IadeKilometre = o.IsDBNull(18) ? null : o.GetInt32(18),
                IadeTarihi = TarihMetni(o, 19),
                IadeHasarNotu = o.IsDBNull(20) ? "" : o.GetString(20)
            });
        }
        return liste;
    }

    private static string TarihMetni(SqliteDataReader o, int i) =>
        o.IsDBNull(i) ? "" : Tarih(o.GetString(i)).ToString("dd.MM.yyyy");
}
