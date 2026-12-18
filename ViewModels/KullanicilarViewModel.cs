using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;
using AracKiralama.Views;

namespace AracKiralama.ViewModels;

// Yönetici: kullanıcıları listeler, filtreler, personel ekler, rol atar ve hesapları pasifleştirir/aktifleştirir.
public class KullanicilarViewModel : ViewModelBase
{
    private const string Tumu = "Tümü";

    private List<Kullanici> _tumu = new();

    public ObservableCollection<Kullanici> Kullanicilar { get; } = new();

    public string[] RolFiltreleri { get; } =
        { Tumu, "Müşteri", "Personel", "Yönetici" };

    public RolSecenegi[] Roller { get; } =
    {
        new(Rol.Musteri, "Müşteri"),
        new(Rol.Personel, "Personel"),
        new(Rol.Yonetici, "Yönetici")
    };

    private string _arama = "";
    public string Arama
    {
        get => _arama;
        set
        {
            if (SetProperty(ref _arama, value ?? ""))
                Filtrele();
        }
    }

    private string _secilenRolFiltre = Tumu;
    public string SecilenRolFiltre
    {
        get => _secilenRolFiltre;
        set
        {
            if (SetProperty(ref _secilenRolFiltre, value ?? Tumu))
                Filtrele();
        }
    }

    public int ToplamSayisi => _tumu.Count;
    public int MusteriSayisi => _tumu.Count(k => k.Rol == Rol.Musteri);
    public int PersonelSayisi => _tumu.Count(k => k.Rol == Rol.Personel);
    public int YoneticiSayisi => _tumu.Count(k => k.Rol == Rol.Yonetici);

    public string SeciliKullaniciOzet => SeciliKullanici is null
        ? "Rol atamak veya durum değiştirmek için listeden bir kullanıcı seçin."
        : $"{SeciliKullanici.AdSoyad} · {SeciliKullanici.RolMetni} ({SeciliKullanici.DurumMetni})";

    private Kullanici? _seciliKullanici;
    public Kullanici? SeciliKullanici
    {
        get => _seciliKullanici;
        set
        {
            if (SetProperty(ref _seciliKullanici, value))
            {
                if (value is not null)
                {
                    SecilenRol = Roller.FirstOrDefault(r => r.Deger == value.Rol)
                        ?? Roller[1];
                }

                _rolAtaCommand.NotifyCanExecuteChanged();
                _hesapPasiflestirCommand.NotifyCanExecuteChanged();
                ((RelayCommand)HesapAktiflestirCommand).NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(SeciliKullaniciOzet));
            }
        }
    }

    private RolSecenegi _secilenRol;
    public RolSecenegi SecilenRol
    {
        get => _secilenRol;
        set => SetProperty(ref _secilenRol, value ?? Roller[1]);
    }

    private string _adSoyad = "";
    public string AdSoyad
    {
        get => _adSoyad;
        set => SetProperty(ref _adSoyad, value ?? "");
    }

    private string _eposta = "";
    public string Eposta
    {
        get => _eposta;
        set => SetProperty(ref _eposta, value ?? "");
    }

    private string _telefon = "";
    public string Telefon
    {
        get => _telefon;
        set => SetProperty(ref _telefon, value ?? "");
    }

    private string _sifre = "";
    public string Sifre
    {
        get => _sifre;
        set => SetProperty(ref _sifre, value ?? "");
    }

    private string _hata = "";
    public string Hata
    {
        get => _hata;
        set => SetProperty(ref _hata, value);
    }

    private string _bilgi = "";
    public string Bilgi
    {
        get => _bilgi;
        set => SetProperty(ref _bilgi, value);
    }

    private readonly AsyncRelayCommand _rolAtaCommand;
    private readonly AsyncRelayCommand _hesapPasiflestirCommand;

    public ICommand YenileCommand { get; }
    public ICommand PersonelEkleCommand { get; }
    public ICommand RolAtaCommand => _rolAtaCommand;
    public ICommand HesapPasiflestirCommand => _hesapPasiflestirCommand;
    public ICommand HesapAktiflestirCommand { get; }

    public KullanicilarViewModel()
    {
        _secilenRol = Roller[1];

        YenileCommand = new RelayCommand(Yenile);
        PersonelEkleCommand = new RelayCommand(PersonelEkle);
        _rolAtaCommand = new AsyncRelayCommand(RolAtaAsync, RolAtanabilir);
        _hesapPasiflestirCommand = new AsyncRelayCommand(HesapPasiflestirAsync, Pasiflestirilebilir);
        HesapAktiflestirCommand = new RelayCommand(HesapAktiflestir, Aktiflestirilebilir);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Hata = "";
            int? seciliId = SeciliKullanici?.Id;
            _tumu = KullaniciDeposu.Listele();
            OnPropertyChanged(nameof(ToplamSayisi));
            OnPropertyChanged(nameof(MusteriSayisi));
            OnPropertyChanged(nameof(PersonelSayisi));
            OnPropertyChanged(nameof(YoneticiSayisi));
            Filtrele();
            if (seciliId is not null)
                SeciliKullanici = Kullanicilar.FirstOrDefault(k => k.Id == seciliId.Value);
        }
        catch (SqliteException)
        {
            Hata = "Kullanıcı listesi yüklenirken veritabanı hatası oluştu.";
        }
    }

    private void Filtrele()
    {
        string[] kelimeler = DogrulamaServisi.AramaMetni(Arama)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        Kullanicilar.Clear();
        var sonuc = _tumu.Where(k =>
            (SecilenRolFiltre == Tumu || k.RolMetni == SecilenRolFiltre)
            && kelimeler.All(DogrulamaServisi.AramaMetni($"{k.AdSoyad} {k.Eposta} {k.Telefon}").Contains));

        foreach (var k in sonuc)
            Kullanicilar.Add(k);
    }

    private void PersonelEkle()
    {
        Bilgi = "";
        string? hata = YonetimServisi.PersonelEkle(AdSoyad, Eposta, Telefon, Sifre);
        Hata = hata ?? "";
        if (hata is not null) return;

        AdSoyad = "";
        Eposta = "";
        Telefon = "";
        Sifre = "";
        Yenile();
        Bilgi = "Personel eklendi.";
    }

    private bool RolAtanabilir() =>
        SeciliKullanici is not null && SeciliKullanici.Id != Oturum.Aktif?.Id;

    private bool Pasiflestirilebilir() =>
        SeciliKullanici is not null
        && SeciliKullanici.Id != Oturum.Aktif?.Id
        && SeciliKullanici.Aktif;

    private bool Aktiflestirilebilir() =>
        SeciliKullanici is not null && !SeciliKullanici.Aktif;

    private async Task RolAtaAsync()
    {
        var secili = SeciliKullanici;
        var hedefRol = SecilenRol;
        if (secili is null) return;

        if (secili.Rol == hedefRol.Deger)
        {
            Bilgi = "";
            Hata = "Kullanıcı zaten bu rolde.";
            return;
        }

        try
        {
            string ekUyari = hedefRol.Deger == Rol.Yonetici
                ? " Bu rol tam sistem yönetimi yetkisi verir."
                : "";
            bool onay = await OnayPenceresi.SorAsync(
                "Rol Değişikliği",
                $"{secili.AdSoyad} ({secili.Eposta}) kullanıcısının rolünü \"{secili.RolMetni}\" → \"{hedefRol.Ad}\" olarak değiştirmek istiyor musunuz?{ekUyari}");
            if (!onay) return;

            string? hata = YonetimServisi.RolAta(secili.Id, hedefRol.Deger);
            Uygula(hata, "Rol atandı.");
        }
        catch (Exception)
        {
            Hata = "Rol atama sırasında beklenmedik bir hata oluştu.";
        }
    }

    private async Task HesapPasiflestirAsync()
    {
        var secili = SeciliKullanici;
        if (secili is null) return;

        try
        {
            bool onay = await OnayPenceresi.SorAsync(
                "Hesap Pasifleştirme",
                $"{secili.AdSoyad} ({secili.Eposta}) hesabını pasifleştirmek istiyor musunuz?");
            if (!onay) return;

            string? hata = YonetimServisi.HesapPasiflestir(secili.Id);
            Uygula(hata, "Hesap pasifleştirildi.");
        }
        catch (Exception)
        {
            Hata = "Pasifleştirme sırasında beklenmedik bir hata oluştu.";
        }
    }

    private void HesapAktiflestir()
    {
        var secili = SeciliKullanici;
        if (secili is null) return;
        string? hata = YonetimServisi.HesapAktiflestir(secili.Id);
        Uygula(hata, "Hesap tekrar aktifleştirildi.");
    }

    private void Uygula(string? hata, string basari)
    {
        if (hata is null)
            Yenile();
        Hata = hata ?? "";
        Bilgi = hata is null ? basari : "";
    }
}
