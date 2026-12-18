using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;
using AracKiralama.Views;

namespace AracKiralama.ViewModels;

public class MenuOgesi : ViewModelBase
{
    public string Baslik { get; }
    public string Anahtar { get; }
    public string Ikon { get; }

    // Menüde başlığın yanında gösterilen sayı (0 ise gizli).
    private int _sayi;
    public int Sayi
    {
        get => _sayi;
        set => SetProperty(ref _sayi, value);
    }

    public MenuOgesi(string baslik, string anahtar, string ikon = "•")
    {
        Baslik = baslik;
        Anahtar = anahtar;
        Ikon = ikon;
    }
}

// Giriş yapan kullanıcının rolüne göre menü ve içerik alanını taşır.
public class KabukViewModel : ViewModelBase, IDisposable
{
    private readonly Action _cikis;

    public Kullanici Kullanici { get; }
    public ObservableCollection<MenuOgesi> Menu { get; }
    public string RolMetni => Kullanici.RolMetni;
    public IBrush RolRenk => Kullanici.RolRenk;

    public string BasHarf
    {
        get
        {
            string ad = (Kullanici.AdSoyad ?? "").Trim();
            if (ad.Length == 0) return "?";
            return StringInfo.GetNextTextElement(ad).ToUpper(DogrulamaServisi.Tr);
        }
    }

    private MenuOgesi? _seciliMenu;
    public MenuOgesi? SeciliMenu
    {
        get => _seciliMenu;
        set
        {
            if (SetProperty(ref _seciliMenu, value) && value is not null)
            {
                Ekran = EkranOlustur(value.Anahtar);
                SayilariGuncelle();
            }
        }
    }

    private ViewModelBase? _ekran;
    public ViewModelBase? Ekran
    {
        get => _ekran;
        set
        {
            if (ReferenceEquals(_ekran, value)) return;
            var eski = _ekran;
            SetProperty(ref _ekran, value);
            if (eski is IDisposable temizlenebilir)
                temizlenebilir.Dispose();
        }
    }

    public ICommand CikisCommand { get; }
    public ICommand YardimCommand { get; }

    public KabukViewModel(Kullanici kullanici,
                          IEnumerable<MenuOgesi> menu, Action cikis)
    {
        Kullanici = kullanici;
        Menu = new ObservableCollection<MenuOgesi>(menu);
        _cikis = cikis;

        CikisCommand = new RelayCommand(Cikis);
        YardimCommand = new AsyncRelayCommand(YardimAcAsync);

        if (Menu.Count > 0)
            SeciliMenu = Menu[0];
    }

    private Task YardimAcAsync() => YardimPenceresi.GosterAsync(Kullanici.Rol);

    // Personel menüsündeki "Talepler" yanında bekleyen talep sayısını tazeler.
    public void SayilariGuncelle()
    {
        foreach (var m in Menu)
        {
            if (m.Anahtar != "Talepler") continue;
            try
            {
                m.Sayi = KiralamaDeposu.BekleyenSayisi();
            }
            catch (SqliteException)
            {
                m.Sayi = 0;
            }
        }
    }

    private ViewModelBase EkranOlustur(string anahtar)
    {
        return (Kullanici.Rol, anahtar) switch
        {
            (Rol.Musteri, "Araclar") => new AracListeViewModel(),
            (Rol.Musteri, "Kiralamalarim") => new KiralamalarimViewModel(),
            (Rol.Personel, "Talepler") => new TaleplerViewModel(SayilariGuncelle),
            (Rol.Personel, "TeslimIade") => new TeslimIadeViewModel(),
            (Rol.Personel, "GunlukOzet") => new GunlukOzetViewModel(),
            (Rol.Yonetici, "AracFilosu") => new AracFiloViewModel(),
            (Rol.Yonetici, "Kullanicilar") => new KullanicilarViewModel(),
            (Rol.Yonetici, "Raporlar") => new RaporlarViewModel(),
            _ => throw new InvalidOperationException("Bu ekrana erişim yetkiniz yok.")
        };
    }

    private void Cikis()
    {
        Dispose();
        Oturum.Kapat();
        _cikis();
    }

    public void Dispose()
    {
        if (_ekran is IDisposable temizlenebilir)
        {
            temizlenebilir.Dispose();
            _ekran = null;
        }
    }
}
