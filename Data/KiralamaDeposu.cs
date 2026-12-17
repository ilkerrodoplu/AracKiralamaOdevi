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
        DateTime.ParseExact(metin, TarihBicimi, CultureInfo.InvariantCulture);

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
        // Bitişi geçmiş onaylı kayıtlar artık teslim edilemez (KiralamaServisi.Teslim).
        komut.CommandText = Secim + @"
            WHERE k.Durum = 'Onaylandi' AND k.BitisTarihi >= $t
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

    public static Kiralama? AracaGoreKiradaki(int aracId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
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
    // İade edilmemiş (gecikmiş olsa bile) kiralama her zaman listelenir; bitişi,
    // Cakisiyor() ile aynı kuralla en erken yarın sayılır.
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
            DateTime yarin = DateTime.Today.AddDays(1);
            liste.Add((bas, kirada && bit < yarin ? yarin : bit,
                       kirada && bit < DateTime.Today));
        }
        return liste;
    }

    public static Kiralama? Getir(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "WHERE k.Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        var liste = ListeOku(komut);
        return liste.Count > 0 ? liste[0] : null;
    }

    // Onaylanmış veya kiralanmış kayıtlarla tarih aralığı çakışıyor mu?
    // İade edilmemiş araç, bitiş tarihi geçmiş olsa da en az bugün dolu sayılır.
    // ponytail: gecikmiş aracın dönüşü bilinmez; yarından sonrası için Teslim kontrolü korur.
    public static bool Cakisiyor(int aracId, DateTime baslangic,
                                 DateTime bitis, int haricId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            SELECT COUNT(*) FROM Kiralamalar
            WHERE AracId = $a
              AND Durum IN ('Onaylandi', 'Kiralandi')
              AND Id <> $h
              AND BaslangicTarihi < $bit
              AND (CASE WHEN Durum = 'Kiralandi'
                        THEN MAX(BitisTarihi, $yarin) ELSE BitisTarihi END) > $bas;";
        komut.Parameters.AddWithValue("$yarin", Metin(DateTime.Today.AddDays(1)));
        komut.Parameters.AddWithValue("$a", aracId);
        komut.Parameters.AddWithValue("$h", haricId);
        komut.Parameters.AddWithValue("$bas", Metin(baslangic));
        komut.Parameters.AddWithValue("$bit", Metin(bitis));
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static void Ekle(Kiralama k)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            INSERT INTO Kiralamalar
                (MusteriId, AracId, BaslangicTarihi, BitisTarihi,
                 GunlukUcret, ToplamUcret, Durum, TalepTarihi)
            VALUES ($m, $a, $bas, $bit, $gun, $top, 'Beklemede', $talep);";
        komut.Parameters.AddWithValue("$m", k.MusteriId);
        komut.Parameters.AddWithValue("$a", k.AracId);
        komut.Parameters.AddWithValue("$bas", Metin(k.BaslangicTarihi));
        komut.Parameters.AddWithValue("$bit", Metin(k.BitisTarihi));
        komut.Parameters.AddWithValue("$gun", (double)k.GunlukUcret);
        komut.Parameters.AddWithValue("$top", (double)k.ToplamUcret);
        komut.Parameters.AddWithValue("$talep", Bugun);
        komut.ExecuteNonQuery();
    }

    public static void DurumGuncelle(int id, KiralamaDurumu durum)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "UPDATE Kiralamalar SET Durum = $d WHERE Id = $id;";
        komut.Parameters.AddWithValue("$d", durum.ToString());
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    // Teslim kaydı ve durum değişikliği birlikte yapılır; biri başarısızsa geri alınır.
    public static void TeslimKaydet(int kiralamaId, int personelId,
                                    int km, string hasar)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = baglanti.BeginTransaction();

        TeslimIadeEkle(baglanti, islem, kiralamaId, "Teslim", personelId, km, hasar);

        using var durumKomut = baglanti.CreateCommand();
        durumKomut.Transaction = islem;
        durumKomut.CommandText =
            "UPDATE Kiralamalar SET Durum = 'Kiralandi' WHERE Id = $id;";
        durumKomut.Parameters.AddWithValue("$id", kiralamaId);
        durumKomut.ExecuteNonQuery();

        islem.Commit();
    }

    public static void IadeKaydet(int kiralamaId, int aracId, int personelId,
                                  int km, string hasar)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = baglanti.BeginTransaction();

        TeslimIadeEkle(baglanti, islem, kiralamaId, "Iade", personelId, km, hasar);

        using var durumKomut = baglanti.CreateCommand();
        durumKomut.Transaction = islem;
        durumKomut.CommandText =
            "UPDATE Kiralamalar SET Durum = 'IadeEdildi' WHERE Id = $id;";
        durumKomut.Parameters.AddWithValue("$id", kiralamaId);
        durumKomut.ExecuteNonQuery();

        using var kmKomut = baglanti.CreateCommand();
        kmKomut.Transaction = islem;
        kmKomut.CommandText =
            "UPDATE Araclar SET Kilometre = $km WHERE Id = $a;";
        kmKomut.Parameters.AddWithValue("$km", km);
        kmKomut.Parameters.AddWithValue("$a", aracId);
        kmKomut.ExecuteNonQuery();

        islem.Commit();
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
            liste.Add(new Kiralama
            {
                Id = o.GetInt32(0),
                MusteriId = o.GetInt32(1),
                AracId = o.GetInt32(2),
                BaslangicTarihi = Tarih(o.GetString(3)),
                BitisTarihi = Tarih(o.GetString(4)),
                GunlukUcret = (decimal)o.GetDouble(5),
                ToplamUcret = (decimal)o.GetDouble(6),
                Durum = Enum.Parse<KiralamaDurumu>(o.GetString(7)),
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
