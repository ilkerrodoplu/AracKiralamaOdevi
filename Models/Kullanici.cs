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
}
