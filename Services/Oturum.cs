using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.Services;

public static class Oturum
{
    public static Kullanici? Aktif { get; private set; }

    public static void Baslat(Kullanici kullanici) => Aktif = kullanici;

    public static void Kapat() => Aktif = null;

    // Bellekteki rolün yanı sıra veritabanındaki güncel aktiflik ve rol durumunu doğrular.
    public static bool YetkiliMi(Rol rol) =>
        Aktif is not null
        && Aktif.Rol == rol
        && KullaniciDeposu.AktifRolDogrula(Aktif.Id, rol);

    public static bool YetkiliMi(SqliteConnection baglanti, SqliteTransaction islem, Rol rol) =>
        Aktif is not null
        && Aktif.Rol == rol
        && KullaniciDeposu.AktifRolDogrula(baglanti, islem, Aktif.Id, rol);
}
