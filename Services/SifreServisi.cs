using System;
using System.Globalization;
using System.Security.Cryptography;

namespace AracKiralama.Services;

public static class SifreServisi
{
    private const int VarsayilanTur = 600_000;
    private const int EskiTur = 100_000;
    private const int MaksTur = 2_000_000;
    private const string SurumOneki = "v2$";

    // Kayıtlı olmayan/pasif e-posta denemelerinde zamanlama farkını gizlemek için sabit tuz.
    private static readonly byte[] SahteTuz =
    {
        0x41, 0x72, 0x61, 0x63, 0x4B, 0x69, 0x72, 0x61,
        0x6C, 0x61, 0x6D, 0x61, 0x53, 0x61, 0x6C, 0x74
    };

    public static (string Ozet, string Tuz) Olustur(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(16);
        byte[] ozet = Rfc2898DeriveBytes.Pbkdf2(
            sifre, tuz, VarsayilanTur, HashAlgorithmName.SHA256, 32);
        string surumluOzet = $"{SurumOneki}{VarsayilanTur}${Convert.ToBase64String(ozet)}";
        return (surumluOzet, Convert.ToBase64String(tuz));
    }

    public static bool Dogrula(string sifre, string ozet, string tuz) =>
        Dogrula(sifre, ozet, tuz, out _);

    public static bool Dogrula(string sifre, string ozet, string tuz,
                               out bool guncellemeGerekli)
    {
        guncellemeGerekli = false;

        if (string.IsNullOrEmpty(sifre) || string.IsNullOrWhiteSpace(ozet)
            || string.IsNullOrWhiteSpace(tuz))
            return false;

        try
        {
            byte[] tuzBayt = Convert.FromBase64String(tuz);
            int tur = EskiTur;
            string hamOzet = ozet;

            if (ozet.StartsWith(SurumOneki, StringComparison.Ordinal))
            {
                string[] parcalar = ozet.Split('$');
                if (parcalar.Length != 3
                    || !int.TryParse(parcalar[1], NumberStyles.None,
                                     CultureInfo.InvariantCulture, out tur)
                    || tur < EskiTur || tur > MaksTur)
                    return false;

                hamOzet = parcalar[2];
                guncellemeGerekli = tur < VarsayilanTur;
            }
            else
            {
                // Eski 100.000 turlu özetler geriye dönük uyumlu doğrulanır ve girişte yükseltilir.
                guncellemeGerekli = true;
            }

            byte[] beklenen = Convert.FromBase64String(hamOzet);
            byte[] hesap = Rfc2898DeriveBytes.Pbkdf2(
                sifre, tuzBayt, tur, HashAlgorithmName.SHA256, beklenen.Length);
            return CryptographicOperations.FixedTimeEquals(hesap, beklenen);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // Kullanıcı bulunamadığında veya pasif olduğunda aynı PBKDF2 maliyetini uygular.
    public static void SahteDogrula(string sifre)
    {
        _ = Rfc2898DeriveBytes.Pbkdf2(
            sifre ?? "", SahteTuz, VarsayilanTur, HashAlgorithmName.SHA256, 32);
    }
}
