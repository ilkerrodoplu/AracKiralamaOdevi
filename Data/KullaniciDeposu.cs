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

    public static bool AktifYoneticiVarMi()
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText =
            "SELECT COUNT(*) FROM Kullanicilar WHERE Rol = 'Yonetici' AND Aktif = 1;";
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static int AktifYoneticiSayisi(SqliteConnection baglanti, SqliteTransaction islem)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText =
            "SELECT COUNT(*) FROM Kullanicilar WHERE Rol = 'Yonetici' AND Aktif = 1;";
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    public static bool AktifRolDogrula(int id, Rol rol)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return AktifRolDogrula(baglanti, null, id, rol);
    }

    public static bool AktifRolDogrula(SqliteConnection baglanti, SqliteTransaction? islem,
                                       int id, Rol rol)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            SELECT COUNT(*) FROM Kullanicilar
            WHERE Id = $id AND Rol = $rol AND Aktif = 1;";
        komut.Parameters.AddWithValue("$id", id);
        komut.Parameters.AddWithValue("$rol", rol.ToString());
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static bool EpostaVarMi(string? eposta)
    {
        using var baglanti = Veritabani.BaglantiAc();
        return EpostaVarMi(baglanti, null, eposta);
    }

    public static bool EpostaVarMi(SqliteConnection baglanti, SqliteTransaction? islem,
                                   string? eposta)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText =
            "SELECT COUNT(*) FROM Kullanicilar WHERE Eposta = $e;";
        komut.Parameters.AddWithValue("$e", (eposta ?? "").Trim().ToLowerInvariant());
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    public static bool EpostaBaskasindaVarMi(SqliteConnection baglanti, SqliteTransaction? islem,
                                             string? eposta, int haricId)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText =
            "SELECT COUNT(*) FROM Kullanicilar WHERE Eposta = $e AND Id <> $id;";
        komut.Parameters.AddWithValue("$e", (eposta ?? "").Trim().ToLowerInvariant());
        komut.Parameters.AddWithValue("$id", haricId);
        return Convert.ToInt32(komut.ExecuteScalar()) > 0;
    }

    // .env ile eşleşen yöneticiyi, yoksa sistemdeki ilk yönetici kaydını döndürür.
    public static (int Id, string AdSoyad, string Eposta, string Telefon,
                   string ParolaOzeti, string ParolaTuzu, bool Aktif)?
        YoneticiKaydiGetir(SqliteConnection baglanti, SqliteTransaction? islem, string? tercihEposta)
    {
        string temizEposta = (tercihEposta ?? "").Trim().ToLowerInvariant();
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            SELECT Id, AdSoyad, Eposta, Telefon, ParolaOzeti, ParolaTuzu, Aktif
            FROM Kullanicilar
            WHERE Rol = 'Yonetici'
            ORDER BY CASE WHEN Eposta = $e THEN 0 ELSE 1 END, Id ASC
            LIMIT 1;";
        komut.Parameters.AddWithValue("$e", temizEposta);

        using var okuyucu = komut.ExecuteReader();
        if (!okuyucu.Read())
            return null;

        return (
            okuyucu.GetInt32(0),
            okuyucu.GetString(1),
            okuyucu.GetString(2),
            okuyucu.GetString(3),
            okuyucu.GetString(4),
            okuyucu.GetString(5),
            okuyucu.GetInt32(6) == 1
        );
    }

    public static void YoneticiBilgileriniGuncelle(
        SqliteConnection baglanti, SqliteTransaction islem, int id,
        string adSoyad, string eposta, string telefon,
        string? yeniOzet, string? yeniTuz)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;

        if (yeniOzet is not null && yeniTuz is not null)
        {
            komut.CommandText = @"
                UPDATE Kullanicilar
                SET AdSoyad = $ad, Eposta = $e, Telefon = $tel,
                    ParolaOzeti = $o, ParolaTuzu = $t, Aktif = 1
                WHERE Id = $id;";
            komut.Parameters.AddWithValue("$o", yeniOzet);
            komut.Parameters.AddWithValue("$t", yeniTuz);
        }
        else
        {
            komut.CommandText = @"
                UPDATE Kullanicilar
                SET AdSoyad = $ad, Eposta = $e, Telefon = $tel, Aktif = 1
                WHERE Id = $id;";
        }

        komut.Parameters.AddWithValue("$ad", (adSoyad ?? "").Trim());
        komut.Parameters.AddWithValue("$e", (eposta ?? "").Trim().ToLowerInvariant());
        komut.Parameters.AddWithValue("$tel", (telefon ?? "").Trim());
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    public static void Ekle(string adSoyad, string eposta, string telefon,
                            string sifre, Rol rol)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = Veritabani.YazmaIslemiBaslat(baglanti);
        Ekle(baglanti, islem, adSoyad, eposta, telefon, sifre, rol);
        islem.Commit();
    }

    public static void Ekle(SqliteConnection baglanti, SqliteTransaction islem,
                            string adSoyad, string eposta, string telefon,
                            string sifre, Rol rol)
    {
        var (ozet, tuz) = SifreServisi.Olustur(sifre);

        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = @"
            INSERT INTO Kullanicilar
                (AdSoyad, Eposta, ParolaOzeti, ParolaTuzu, Telefon, Rol)
            VALUES ($ad, $e, $o, $t, $tel, $rol);";
        komut.Parameters.AddWithValue("$ad", (adSoyad ?? "").Trim());
        komut.Parameters.AddWithValue("$e", (eposta ?? "").Trim().ToLowerInvariant());
        komut.Parameters.AddWithValue("$o", ozet);
        komut.Parameters.AddWithValue("$t", tuz);
        komut.Parameters.AddWithValue("$tel", (telefon ?? "").Trim());
        komut.Parameters.AddWithValue("$rol", rol.ToString());
        komut.ExecuteNonQuery();
    }

    // E-posta veya parola yanlışsa ya da hesap pasifse null döner.
    // Hesap yoksa/pasifse zamanlama farkını gizlemek için sahte PBKDF2 doğrulaması yapılır.
    public static Kullanici? Giris(string? eposta, string? sifre)
    {
        string temizEposta = (eposta ?? "").Trim().ToLowerInvariant();
        string hamSifre = sifre ?? "";

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = @"
            SELECT Id, AdSoyad, Eposta, Telefon, Rol,
                   ParolaOzeti, ParolaTuzu, Aktif
            FROM Kullanicilar WHERE Eposta = $e;";
        komut.Parameters.AddWithValue("$e", temizEposta);

        using var okuyucu = komut.ExecuteReader();
        if (!okuyucu.Read() || okuyucu.GetInt32(7) == 0)
        {
            SifreServisi.SahteDogrula(hamSifre);
            return null;
        }

        int id = okuyucu.GetInt32(0);
        string adSoyad = okuyucu.GetString(1);
        string kayitEposta = okuyucu.GetString(2);
        string telefon = okuyucu.GetString(3);
        string rolMetin = okuyucu.GetString(4);
        string ozet = okuyucu.GetString(5);
        string tuz = okuyucu.GetString(6);

        if (!SifreServisi.Dogrula(hamSifre, ozet, tuz, out bool guncellemeGerekli))
            return null;

        if (!Enum.TryParse<Rol>(rolMetin, out Rol rol))
            return null;

        // Eski 100.000 turlu parola özeti başarılı girişte 600.000 turlu biçime yükseltilir.
        if (guncellemeGerekli)
        {
            okuyucu.Close();
            try
            {
                var (yeniOzet, yeniTuz) = SifreServisi.Olustur(hamSifre);
                using var guncelle = baglanti.CreateCommand();
                guncelle.CommandText = @"
                    UPDATE Kullanicilar
                    SET ParolaOzeti = $o, ParolaTuzu = $t
                    WHERE Id = $id;";
                guncelle.Parameters.AddWithValue("$o", yeniOzet);
                guncelle.Parameters.AddWithValue("$t", yeniTuz);
                guncelle.Parameters.AddWithValue("$id", id);
                guncelle.ExecuteNonQuery();
            }
            catch (SqliteException)
            {
                // Özet yükseltme başarısız olursa giriş engellenmez.
            }
        }

        return new Kullanici
        {
            Id = id,
            AdSoyad = adSoyad,
            Eposta = kayitEposta,
            Telefon = telefon,
            Rol = rol,
            Aktif = true
        };
    }

    public static List<Kullanici> Listele()
    {
        var liste = new List<Kullanici>();
        if (!Oturum.YetkiliMi(Rol.Yonetici))
            return liste;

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
        return Getir(baglanti, null, id);
    }

    public static Kullanici? Getir(SqliteConnection baglanti, SqliteTransaction? islem, int id)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = Secim + "WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        using var okuyucu = komut.ExecuteReader();
        return okuyucu.Read() ? Oku(okuyucu) : null;
    }

    public static void RolGuncelle(int id, Rol rol)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = Veritabani.YazmaIslemiBaslat(baglanti);
        RolGuncelle(baglanti, islem, id, rol);
        islem.Commit();
    }

    public static void RolGuncelle(SqliteConnection baglanti, SqliteTransaction islem,
                                   int id, Rol rol)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = "UPDATE Kullanicilar SET Rol = $r WHERE Id = $id;";
        komut.Parameters.AddWithValue("$r", rol.ToString());
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    // Kayıtlar kiralama geçmişine bağlı olduğu için hesap silinmez, pasifleştirilir.
    public static void AktifGuncelle(int id, bool aktif)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var islem = Veritabani.YazmaIslemiBaslat(baglanti);
        AktifGuncelle(baglanti, islem, id, aktif);
        islem.Commit();
    }

    public static void AktifGuncelle(SqliteConnection baglanti, SqliteTransaction islem,
                                     int id, bool aktif)
    {
        using var komut = baglanti.CreateCommand();
        komut.Transaction = islem;
        komut.CommandText = "UPDATE Kullanicilar SET Aktif = $a WHERE Id = $id;";
        komut.Parameters.AddWithValue("$a", aktif ? 1 : 0);
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    private static Kullanici Oku(SqliteDataReader okuyucu)
    {
        string rolMetin = okuyucu.GetString(4);
        Rol rol = Enum.TryParse<Rol>(rolMetin, out var cozulmus) ? cozulmus : Rol.Musteri;

        return new Kullanici
        {
            Id = okuyucu.GetInt32(0),
            AdSoyad = okuyucu.GetString(1),
            Eposta = okuyucu.GetString(2),
            Telefon = okuyucu.GetString(3),
            Rol = rol,
            Aktif = okuyucu.GetInt32(5) == 1
        };
    }
}
