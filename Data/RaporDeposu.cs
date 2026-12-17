using System;
using System.Collections.Generic;
using System.Linq;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.Data;

public static class RaporDeposu
{
    // baslangic null ise tüm zamanların istatistiğini döndürür.
    // Talep sayısı: reddedilmeyen ve iptal edilmeyen talepler.
    // Gelir: iade edilen (tamamlanan) kiralamaların toplam ücreti.
    public static DonemSatiri Donem(string ad, DateTime? baslangic)
    {
        if (!Oturum.YetkiliMi(Rol.Yonetici))
            return new DonemSatiri { Donem = ad };

        using var baglanti = Veritabani.BaglantiAc();

        using var talep = baglanti.CreateCommand();
        if (baslangic is null)
        {
            talep.CommandText = @"
                SELECT COUNT(*) FROM Kiralamalar
                WHERE Durum NOT IN ('Reddedildi', 'IptalEdildi');";
        }
        else
        {
            talep.CommandText = @"
                SELECT COUNT(*) FROM Kiralamalar
                WHERE TalepTarihi >= $s
                  AND Durum NOT IN ('Reddedildi', 'IptalEdildi');";
            talep.Parameters.AddWithValue("$s", KiralamaDeposu.Metin(baslangic.Value));
        }
        int talepSayisi = Convert.ToInt32(talep.ExecuteScalar());

        using var tamam = baglanti.CreateCommand();
        if (baslangic is null)
        {
            tamam.CommandText = @"
                SELECT COUNT(*), COALESCE(SUM(k.ToplamUcret), 0)
                FROM Kiralamalar k
                WHERE k.Durum = 'IadeEdildi';";
        }
        else
        {
            tamam.CommandText = @"
                SELECT COUNT(*), COALESCE(SUM(k.ToplamUcret), 0)
                FROM Kiralamalar k
                JOIN TeslimIade t ON t.KiralamaId = k.Id AND t.Tur = 'Iade'
                WHERE k.Durum = 'IadeEdildi' AND t.Tarih >= $s;";
            tamam.Parameters.AddWithValue("$s", KiralamaDeposu.Metin(baslangic.Value));
        }

        using var okuyucu = tamam.ExecuteReader();
        okuyucu.Read();

        return new DonemSatiri
        {
            Donem = ad,
            Talep = talepSayisi,
            Tamamlanan = okuyucu.GetInt32(0),
            Gelir = AracDeposu.ParaOku(okuyucu, 1)
        };
    }

    // En çok kiralanan araçlar (kategori = false) veya kategoriler (true).
    // Süresi geçmiş teslim alınmamış (zombi) onaylı kayıtlar sayılmaz.
    public static List<RaporSatiri> EnCokKiralanan(bool kategori)
    {
        var satirlar = new List<RaporSatiri>();
        if (!Oturum.YetkiliMi(Rol.Yonetici))
            return satirlar;

        string alan = kategori
            ? "a.Kategori"
            : "a.Marka || ' ' || a.Model || ' (' || a.Plaka || ')'";

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = $@"
            SELECT {alan}, COUNT(*) AS Sayi
            FROM Kiralamalar k
            JOIN Araclar a ON a.Id = k.AracId
            WHERE k.Durum IN ('Kiralandi', 'IadeEdildi')
               OR (k.Durum = 'Onaylandi' AND k.BitisTarihi > $bugun)
            GROUP BY {alan}
            ORDER BY Sayi DESC, 1
            LIMIT 5;";
        komut.Parameters.AddWithValue("$bugun", KiralamaDeposu.Bugun);

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            satirlar.Add(new RaporSatiri
            {
                Ad = okuyucu.GetString(0),
                Sayi = okuyucu.GetInt32(1)
            });
        }

        int maks = satirlar.Count == 0 ? 1 : satirlar.Max(x => x.Sayi);
        foreach (var satir in satirlar)
            satir.Maks = maks;

        return satirlar;
    }
}
