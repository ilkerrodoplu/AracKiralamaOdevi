using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.Data;

public static class KullaniciDeposu
{
    private const string Secim = @"
        SELECT Id, AdSoyad, Eposta, Telefon, Rol, Aktif FROM Kullanicilar ";

    public static int Sayi()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT COUNT(*) FROM Kullanicilar;";
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    public static bool YoneticiVarMi()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText =
            "SELECT COUNT(*) FROM Kullanicilar WHERE Rol = 'Yonetici';";
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static bool EpostaVarMi(string eposta)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText =
            "SELECT COUNT(*) FROM Kullanicilar WHERE Eposta = $e;";
        komut.Parameters.AddWithValue("$e", eposta.Trim().ToLowerInvariant());
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static void Ekle(string adSoyad, string eposta, string telefon,
                            string sifre, Rol rol)
    {
        var (ozet, tuz) = SifreServisi.Olustur(sifre);

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            INSERT INTO Kullanicilar
                (AdSoyad, Eposta, ParolaOzeti, ParolaTuzu, Telefon, Rol)
            VALUES ($ad, $e, $o, $t, $tel, $rol);";
        komut.Parameters.AddWithValue("$ad", adSoyad.Trim());
        komut.Parameters.AddWithValue("$e", eposta.Trim().ToLowerInvariant());
        komut.Parameters.AddWithValue("$o", ozet);
        komut.Parameters.AddWithValue("$t", tuz);
        komut.Parameters.AddWithValue("$tel", telefon.Trim());
        komut.Parameters.AddWithValue("$rol", rol.ToString());
        komut.ExecuteNonQuery();
    }

    // E-posta veya parola yanlışsa ya da hesap pasifse null döner.
    public static Kullanici? Giris(string eposta, string sifre)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            SELECT Id, AdSoyad, Eposta, Telefon, Rol,
                   ParolaOzeti, ParolaTuzu, Aktif
            FROM Kullanicilar WHERE Eposta = $e;";
        komut.Parameters.AddWithValue("$e", eposta.Trim().ToLowerInvariant());

        using var okuyucu = komut.ExecuteReader();
        if (!okuyucu.Read()) return null;
        if (okuyucu.GetInt32(7) == 0) return null;
        if (!SifreServisi.Dogrula(sifre, okuyucu.GetString(5),
                                  okuyucu.GetString(6)))
            return null;

        return new Kullanici
        {
            Id = okuyucu.GetInt32(0),
            AdSoyad = okuyucu.GetString(1),
            Eposta = okuyucu.GetString(2),
            Telefon = okuyucu.GetString(3),
            Rol = Enum.Parse<Rol>(okuyucu.GetString(4)),
            Aktif = true
        };
    }

    public static List<Kullanici> Listele()
    {
        var liste = new List<Kullanici>();
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "ORDER BY Rol DESC, AdSoyad;";
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            liste.Add(Oku(okuyucu));
        return liste;
    }

    public static Kullanici? Getir(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = Secim + "WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        using var okuyucu = komut.ExecuteReader();
        return okuyucu.Read() ? Oku(okuyucu) : null;
    }

    public static void RolGuncelle(int id, Rol rol)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "UPDATE Kullanicilar SET Rol = $r WHERE Id = $id;";
        komut.Parameters.AddWithValue("$r", rol.ToString());
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    // Kayıtlar kiralama geçmişine bağlı olduğu için hesap silinmez, pasifleştirilir.
    public static void AktifGuncelle(int id, bool aktif)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "UPDATE Kullanicilar SET Aktif = $a WHERE Id = $id;";
        komut.Parameters.AddWithValue("$a", aktif ? 1 : 0);
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    private static Kullanici Oku(SqliteDataReader okuyucu)
    {
        return new Kullanici
        {
            Id = okuyucu.GetInt32(0),
            AdSoyad = okuyucu.GetString(1),
            Eposta = okuyucu.GetString(2),
            Telefon = okuyucu.GetString(3),
            Rol = Enum.Parse<Rol>(okuyucu.GetString(4)),
            Aktif = okuyucu.GetInt32(5) == 1
        };
    }
}
