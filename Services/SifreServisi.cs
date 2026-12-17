using System.Security.Cryptography;

namespace AracKiralama.Services;

public static class SifreServisi
{
    private const int Tur = 100_000;

    public static (string Ozet, string Tuz) Olustur(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(16);
        byte[] ozet = Rfc2898DeriveBytes.Pbkdf2(
            sifre, tuz, Tur, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(ozet), Convert.ToBase64String(tuz));
    }

    public static bool Dogrula(string sifre, string ozet, string tuz)
    {
        byte[] hesap = Rfc2898DeriveBytes.Pbkdf2(
            sifre, Convert.FromBase64String(tuz), Tur,
            HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(
            hesap, Convert.FromBase64String(ozet));
    }
}
