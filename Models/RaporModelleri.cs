using AracKiralama.Services;

namespace AracKiralama.Models;

public class DonemSatiri
{
    public string Donem { get; set; } = "";
    public int Talep { get; set; }
    public int Tamamlanan { get; set; }
    public decimal Gelir { get; set; }

    public string GelirMetni => DogrulamaServisi.ParaMetni(Gelir);
}

public class RaporSatiri
{
    public string Ad { get; set; } = "";
    public int Sayi { get; set; }
    public int Maks { get; set; } = 1;
}

public class DurumSecenegi
{
    public AracDurumu Deger { get; set; }
    public string Ad { get; set; } = "";

    public DurumSecenegi(AracDurumu deger, string ad)
    {
        Deger = deger;
        Ad = ad;
    }

    public override string ToString() => Ad;
}

public class RolSecenegi
{
    public Rol Deger { get; set; }
    public string Ad { get; set; } = "";

    public RolSecenegi(Rol deger, string ad)
    {
        Deger = deger;
        Ad = ad;
    }

    public override string ToString() => Ad;
}
