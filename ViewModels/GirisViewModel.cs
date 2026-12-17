using System;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

public class GirisViewModel : ViewModelBase
{
    private readonly Action<Kullanici> _basarili;
    private readonly Action _kayitaGit;

    private string _eposta = "";
    public string Eposta
    {
        get => _eposta;
        set => SetProperty(ref _eposta, value);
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

    public ICommand GirisYapCommand { get; }
    public ICommand KayitaGitCommand { get; }

    public GirisViewModel(Action<Kullanici> basarili, Action kayitaGit,
                          string? bilgi = null, string? hata = null)
    {
        _basarili = basarili;
        _kayitaGit = kayitaGit;
        Bilgi = bilgi ?? "";
        Hata = hata ?? "";

        GirisYapCommand = new RelayCommand(GirisYap);
        KayitaGitCommand = new RelayCommand(KayitaGit);
    }

    private void GirisYap()
    {
        Bilgi = "";

        string? mesaj = DogrulamaServisi.Eposta(Eposta);
        if (mesaj is null && string.IsNullOrEmpty(Sifre))
            mesaj = "Parola alanı boş bırakılamaz.";

        if (mesaj is not null)
        {
            Hata = mesaj;
            return;
        }

        try
        {
            var kullanici = KullaniciDeposu.Giris(Eposta, Sifre);
            if (kullanici is null)
            {
                Hata = "E-posta veya parola hatalı.";
                return;
            }

            Hata = "";
            Sifre = "";
            _basarili(kullanici);
        }
        catch (SqliteException)
        {
            Hata = "Veritabanına bağlanılamadı. Lütfen tekrar deneyin.";
        }
    }

    private void KayitaGit() => _kayitaGit();
}
