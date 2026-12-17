using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

public class MenuOgesi : ViewModelBase
{
    public string Baslik { get; }
    public string Anahtar { get; }

    // Menüde başlığın yanında gösterilen sayı (0 ise gizli).
    private int _sayi;
    public int Sayi
    {
        get => _sayi;
        set => SetProperty(ref _sayi, value);
    }

    public MenuOgesi(string baslik, string anahtar)
    {
        Baslik = baslik;
        Anahtar = anahtar;
    }
}

// Giriş yapan kullanıcının rolüne göre menü ve içerik alanını taşır.
public class KabukViewModel : ViewModelBase
{
    private readonly Action _cikis;

    public Kullanici Kullanici { get; }
    public ObservableCollection<MenuOgesi> Menu { get; }
    public string RolMetni => Kullanici.RolMetni;

    public string BasHarf =>
        string.IsNullOrWhiteSpace(Kullanici.AdSoyad)
            ? "?"
            : Kullanici.AdSoyad.Trim()[..1].ToUpperInvariant();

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
        set => SetProperty(ref _ekran, value);
    }

    public ICommand CikisCommand { get; }

    public KabukViewModel(Kullanici kullanici,
                          IEnumerable<MenuOgesi> menu, Action cikis)
    {
        Kullanici = kullanici;
        Menu = new ObservableCollection<MenuOgesi>(menu);
        _cikis = cikis;

        CikisCommand = new RelayCommand(Cikis);

        if (Menu.Count > 0)
            SeciliMenu = Menu[0];
    }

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
        if (anahtar == "Araclar") return new AracListeViewModel();
        if (anahtar == "Kiralamalarim") return new KiralamalarimViewModel();
        if (anahtar == "Talepler") return new TaleplerViewModel(SayilariGuncelle);
        if (anahtar == "TeslimIade") return new TeslimIadeViewModel();
        if (anahtar == "GunlukOzet") return new GunlukOzetViewModel();
        if (anahtar == "AracFilosu") return new AracFiloViewModel();
        if (anahtar == "Kullanicilar") return new KullanicilarViewModel();
        return new RaporlarViewModel();
    }

    private void Cikis()
    {
        Oturum.Aktif = null;
        _cikis();
    }
}
