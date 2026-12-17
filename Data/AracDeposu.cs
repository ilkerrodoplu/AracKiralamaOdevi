using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using AracKiralama.Models;

namespace AracKiralama.Data;

public static class AracDeposu
{
    private const string Secim = @"
        SELECT Id, Plaka, Marka, Model, ModelYili, Kategori, Yakit,
               Vites, Kilometre, FotografYolu, GunlukUcret, Durum
        FROM Araclar ";

    public static int Sayi()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT COUNT(*) FROM Araclar;";
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    public static void Ekle(Arac arac)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = Veritabani.YazmaIslemiBaslat(baglanti);
        Ekle(baglanti, islem, arac);
        islem.Commit();
    }

    public static void Ekle(SqliteConnection baglanti, SqliteTransaction islem, Arac arac)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            INSERT INTO Araclar
                (Plaka, Marka, Model, ModelYili, Kategori, Yakit, Vites,
                 Kilometre, FotografYolu, GunlukUcret, Durum)
            VALUES ($pl, $ma, $mo, $yil, $kat, $yak, $vit,
                    $km, $foto, $ucret, $durum);";
        komut.Parameters.AddWithValue("$pl", arac.Plaka);
        komut.Parameters.AddWithValue("$ma", arac.Marka);
        komut.Parameters.AddWithValue("$mo", arac.Model);
        komut.Parameters.AddWithValue("$yil", arac.ModelYili);
        komut.Parameters.AddWithValue("$kat", arac.Kategori);
        komut.Parameters.AddWithValue("$yak", arac.Yakit);
        komut.Parameters.AddWithValue("$vit", arac.Vites);
        komut.Parameters.AddWithValue("$km", arac.Kilometre);
        komut.Parameters.AddWithValue("$foto", arac.FotografYolu);
        komut.Parameters.AddWithValue("$ucret", (double)Math.Round(arac.GunlukUcret, 2));
        komut.Parameters.AddWithValue("$durum", arac.Durum.ToString());
        komut.ExecuteNonQuery();
    }

    public static Arac? Getir(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return Getir(baglanti, null, id);
    }

    public static Arac? Getir(SqliteConnection baglanti, SqliteTransaction? islem, int id)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = Secim + "WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        using var okuyucu = komut.ExecuteReader();
        return okuyucu.Read() ? Oku(okuyucu) : null;
    }

    // Müşteriler için: pasif araçlar listelenmez.
    public static List<Arac> KiralanabilirleriListele()
    {
        var liste = new List<Arac>();
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "WHERE Durum <> 'Pasif' ORDER BY Marka, Model;";
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add(Oku(okuyucu));
        return liste;
    }

    // Yönetici için: pasif ve bakımdaki araçlar dahil tüm liste.
    public static List<Arac> TumunuListele()
    {
        var liste = new List<Arac>();
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "ORDER BY Marka, Model;";
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add(Oku(okuyucu));
        return liste;
    }

    public static bool PlakaVarMi(string plaka, int haricId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return PlakaVarMi(baglanti, null, plaka, haricId);
    }

    public static bool PlakaVarMi(SqliteConnection baglanti, SqliteTransaction? islem,
                                  string plaka, int haricId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText =
            "SELECT COUNT(*) FROM Araclar WHERE Plaka = $p AND Id <> $h;";
        komut.Parameters.AddWithValue("$p", plaka);
        komut.Parameters.AddWithValue("$h", haricId);
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static bool FotografKullananVarMi(string goreliYol)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText =
            "SELECT COUNT(*) FROM Araclar WHERE LOWER(FotografYolu) = LOWER($y);";
        komut.Parameters.AddWithValue("$y", goreliYol);
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static void Guncelle(Arac arac)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = Veritabani.YazmaIslemiBaslat(baglanti);
        Guncelle(baglanti, islem, arac);
        islem.Commit();
    }

    public static void Guncelle(SqliteConnection baglanti, SqliteTransaction islem, Arac arac)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            UPDATE Araclar SET
                Plaka = $pl, Marka = $ma, Model = $mo, ModelYili = $yil,
                Kategori = $kat, Yakit = $yak, Vites = $vit,
                Kilometre = $km, FotografYolu = $foto,
                GunlukUcret = $ucret, Durum = $durum
            WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", arac.Id);
        komut.Parameters.AddWithValue("$pl", arac.Plaka);
        komut.Parameters.AddWithValue("$ma", arac.Marka);
        komut.Parameters.AddWithValue("$mo", arac.Model);
        komut.Parameters.AddWithValue("$yil", arac.ModelYili);
        komut.Parameters.AddWithValue("$kat", arac.Kategori);
        komut.Parameters.AddWithValue("$yak", arac.Yakit);
        komut.Parameters.AddWithValue("$vit", arac.Vites);
        komut.Parameters.AddWithValue("$km", arac.Kilometre);
        komut.Parameters.AddWithValue("$foto", arac.FotografYolu);
        komut.Parameters.AddWithValue("$ucret", (double)Math.Round(arac.GunlukUcret, 2));
        komut.Parameters.AddWithValue("$durum", arac.Durum.ToString());
        komut.ExecuteNonQuery();
    }

    public static bool KiralamaVarMi(int aracId)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return KiralamaVarMi(baglanti, null, aracId);
    }

    public static bool KiralamaVarMi(SqliteConnection baglanti, SqliteTransaction? islem, int aracId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = "SELECT COUNT(*) FROM Kiralamalar WHERE AracId = $a;";
        komut.Parameters.AddWithValue("$a", aracId);
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static void Sil(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = Veritabani.YazmaIslemiBaslat(baglanti);
        Sil(baglanti, islem, id);
        islem.Commit();
    }

    public static void Sil(SqliteConnection baglanti, SqliteTransaction islem, int id)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = "DELETE FROM Araclar WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    internal static decimal ParaOku(SqliteDataReader okuyucu, int sutun)
    {
        double deger = okuyucu.GetDouble(sutun);
        if (!double.IsFinite(deger) || deger < 0 || deger > 999_999_999_999d)
            return 0m;
        return Math.Round((decimal)deger, 2);
    }

    private static Arac Oku(SqliteDataReader okuyucu)
    {
        string durumMetin = okuyucu.GetString(11);
        AracDurumu durum = Enum.TryParse<AracDurumu>(durumMetin, out var cozulmus)
            ? cozulmus
            : AracDurumu.Pasif;

        return new Arac
        {
            Id = okuyucu.GetInt32(0),
            Plaka = okuyucu.GetString(1),
            Marka = okuyucu.GetString(2),
            Model = okuyucu.GetString(3),
            ModelYili = okuyucu.GetInt32(4),
            Kategori = okuyucu.GetString(5),
            Yakit = okuyucu.GetString(6),
            Vites = okuyucu.GetString(7),
            Kilometre = okuyucu.GetInt32(8),
            FotografYolu = okuyucu.GetString(9),
            GunlukUcret = ParaOku(okuyucu, 10),
            Durum = durum
        };
    }
}
