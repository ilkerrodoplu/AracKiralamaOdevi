using System.Globalization;
using Avalonia.Media;
using AracKiralama.Services;

namespace AracKiralama.Models;

public class Kullanici
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public Rol Rol { get; set; }
    public bool Aktif { get; set; } = true;

    public string RolMetni
    {
        get
        {
            if (Rol == Rol.Musteri) return "Müşteri";
            if (Rol == Rol.Personel) return "Personel";
            return "Yönetici";
        }
    }

    public string DurumMetni => Aktif ? "Aktif" : "Pasif";

    public IBrush RolRenk => RenkPaleti.RolRengi(Rol);
    public IBrush DurumRenk => Aktif ? RenkPaleti.Yesil : RenkPaleti.Gri;

    public string BasHarf
    {
        get
        {
            string ad = (AdSoyad ?? "").Trim();
            if (ad.Length == 0) return "?";
            return StringInfo.GetNextTextElement(ad).ToUpper(DogrulamaServisi.Tr);
        }
    }
}
