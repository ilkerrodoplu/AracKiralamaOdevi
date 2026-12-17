using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;
using AracKiralama.Views;

namespace AracKiralama.ViewModels;

// Yönetici: kullanıcıları listeler, filtreler, personel ekler/kaldırır, rol atar.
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

                ((RelayCommand)RolAtaCommand).NotifyCanExecuteChanged();
                ((RelayCommand)PersonelKaldirCommand).NotifyCanExecuteChanged();
                ((RelayCommand)PersonelAktiflestirCommand).NotifyCanExecuteChanged();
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
        set => SetProperty(ref _adSoyad, value);
    }

    private string _eposta = "";
    public string Eposta
    {
        get => _eposta;
        set => SetProperty(ref _eposta, value);
    }

    private string _telefon = "";
    public string Telefon
    {
        get => _telefon;
        set => SetProperty(ref _telefon, value);
    }

    private string _sifre = "";
    public string Sifre
    {
        get => _sifre;
        set => SetProperty(ref _sifre, value);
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

    public ICommand YenileCommand { get; }
    public ICommand PersonelEkleCommand { get; }
    public ICommand RolAtaCommand { get; }
    public ICommand PersonelKaldirCommand { get; }
    public ICommand PersonelAktiflestirCommand { get; }

    public KullanicilarViewModel()
    {
        _secilenRol = Roller[1];

        YenileCommand = new RelayCommand(Yenile);
        PersonelEkleCommand = new RelayCommand(PersonelEkle);
        RolAtaCommand = new RelayCommand(RolAta, RolAtanabilir);
        PersonelKaldirCommand = new RelayCommand(PersonelKaldir, PersonelKaldirilabilir);
        PersonelAktiflestirCommand = new RelayCommand(PersonelAktiflestir, Aktiflestirilebilir);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            _tumu = KullaniciDeposu.Listele();
            Filtrele();
        }
        catch (SqliteException)
        {
            Hata = "Kullanıcı listesi yüklenirken veritabanı hatası oluştu.";
        }
    }

    private void Filtrele()
    {
        Kullanicilar.Clear();
        var sonuc = _tumu.Where(k =>
            SecilenRolFiltre == Tumu || k.RolMetni == SecilenRolFiltre);

        foreach (var k in sonuc)
            Kullanicilar.Add(k);
    }

    private void PersonelEkle()
    {
        Bilgi = "";
        string? hata = YonetimServisi.PersonelEkle(AdSoyad, Eposta, Telefon, Sifre);
        Hata = hata ?? "";
        if (hata is not null) return;

        Bilgi = "Personel eklendi.";
        AdSoyad = "";
        Eposta = "";
        Telefon = "";
        Sifre = "";
        Yenile();
    }

    private bool RolAtanabilir() =>
        SeciliKullanici is not null && SeciliKullanici.Id != Oturum.Aktif?.Id;

    private bool PersonelKaldirilabilir() =>
        SeciliKullanici is not null
        && SeciliKullanici.Rol == Rol.Personel
        && SeciliKullanici.Aktif;

    private bool Aktiflestirilebilir() =>
        SeciliKullanici is not null
        && SeciliKullanici.Rol == Rol.Personel
        && !SeciliKullanici.Aktif;

    private void RolAta()
    {
        if (SeciliKullanici is null) return;
        string? hata = YonetimServisi.RolAta(SeciliKullanici.Id, SecilenRol.Deger);
        Uygula(hata, "Rol atandı.");
    }

    private async void PersonelKaldir()
    {
        if (SeciliKullanici is null) return;

        bool onay = await OnayPenceresi.SorAsync(
            "Personel Kaldırma",
            $"{SeciliKullanici.AdSoyad} ({SeciliKullanici.Eposta}) personel hesabını pasifleştirmek istiyor musunuz?");
        if (!onay) return;

        string? hata = YonetimServisi.PersonelKaldir(SeciliKullanici.Id);
        Uygula(hata, "Personel hesabı kaldırıldı (pasifleştirildi).");
    }

    private void PersonelAktiflestir()
    {
        if (SeciliKullanici is null) return;
        string? hata = YonetimServisi.PersonelAktiflestir(SeciliKullanici.Id);
        Uygula(hata, "Hesap tekrar aktifleştirildi.");
    }

    private void Uygula(string? hata, string basari)
    {
        Hata = hata ?? "";
        Bilgi = hata is null ? basari : "";
        if (hata is null)
            Yenile();
    }
}
