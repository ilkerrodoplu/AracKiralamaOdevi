using System;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

public class KayitViewModel : ViewModelBase
{
    private readonly Action _geri;
    private readonly Action _kayitTamam;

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

    private string _sifreTekrar = "";
    public string SifreTekrar
    {
        get => _sifreTekrar;
        set => SetProperty(ref _sifreTekrar, value ?? "");
    }

    private string _hata = "";
    public string Hata
    {
        get => _hata;
        set => SetProperty(ref _hata, value);
    }

    public ICommand KayitOlCommand { get; }
    public ICommand GeriCommand { get; }

    public KayitViewModel(Action geri, Action kayitTamam)
    {
        _geri = geri;
        _kayitTamam = kayitTamam;

        KayitOlCommand = new RelayCommand(KayitOl);
        GeriCommand = new RelayCommand(Geri);
    }

    private void KayitOl()
    {
        string? mesaj =
            DogrulamaServisi.AdSoyad(AdSoyad)
            ?? DogrulamaServisi.Eposta(Eposta)
            ?? DogrulamaServisi.Telefon(Telefon)
            ?? DogrulamaServisi.Sifre(Sifre);

        if (mesaj is null && Sifre != SifreTekrar)
            mesaj = "Parolalar eşleşmiyor.";

        if (mesaj is not null)
        {
            Hata = mesaj;
            return;
        }

        try
        {
            using var baglanti = Veritabani.BaglantiAc();
            using var islem = Veritabani.YazmaIslemiBaslat(baglanti);

            if (KullaniciDeposu.EpostaVarMi(baglanti, islem, Eposta))
            {
                Hata = "Bu e-posta adresi zaten kayıtlı.";
                return;
            }

            // Kayıt ekranından yalnızca müşteri hesabı açılır.
            KullaniciDeposu.Ekle(baglanti, islem, AdSoyad, Eposta, Telefon, Sifre, Rol.Musteri);
            islem.Commit();

            Sifre = "";
            SifreTekrar = "";
            _kayitTamam();
        }
        catch (SqliteException)
        {
            Hata = "Kayıt oluşturulamadı. E-posta tekrarını kontrol edin.";
        }
    }

    private void Geri() => _geri();
}
