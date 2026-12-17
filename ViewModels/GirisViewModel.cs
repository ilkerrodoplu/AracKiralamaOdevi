using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

public class GirisViewModel : ViewModelBase, IDisposable
{
    // Hatalı giriş denemelerinde artan bekleme süreleri (saniye).
    private static readonly int[] BeklemeSureleri = { 5, 10, 15, 30, 60, 120, 300 };

    private static readonly Dictionary<string, (int Sayi, DateTime KilitBitis)> Denemeler =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Action<Kullanici> _basarili;
    private readonly Action _kayitaGit;
    private readonly bool _baslatmaBasarisiz;
    private readonly RelayCommand _girisYapCommand;
    private DispatcherTimer? _sayac;

    private string _eposta = "";
    public string Eposta
    {
        get => _eposta;
        set
        {
            string yeni = value ?? "";
            string eskiAnahtar = Anahtar(_eposta);
            string yeniAnahtar = Anahtar(yeni);

            if (SetProperty(ref _eposta, yeni))
            {
                if (eskiAnahtar != yeniAnahtar)
                {
                    if (!_baslatmaBasarisiz)
                        Hata = "";
                    KilitDurumunuGuncelle();
                }
            }
        }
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

    private int _kalanSaniye;
    public int KalanSaniye
    {
        get => _kalanSaniye;
        private set
        {
            if (SetProperty(ref _kalanSaniye, value))
            {
                OnPropertyChanged(nameof(KilitliMi));
                OnPropertyChanged(nameof(SayacMetni));
                OnPropertyChanged(nameof(GirisButonMetni));
                _girisYapCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool KilitliMi => KalanSaniye > 0;

    public string SayacMetni => KilitliMi
        ? $"Tekrar denemek için kalan süre: {TimeSpan.FromSeconds(KalanSaniye):mm\\:ss}"
        : "";

    public string GirisButonMetni => KilitliMi
        ? $"Giriş Yap ({TimeSpan.FromSeconds(KalanSaniye):mm\\:ss})"
        : "Giriş Yap";

    public bool GirisEtkin => !_baslatmaBasarisiz;

    public ICommand GirisYapCommand => _girisYapCommand;
    public ICommand KayitaGitCommand { get; }

    public GirisViewModel(Action<Kullanici> basarili, Action kayitaGit,
                          string? bilgi = null, string? hata = null,
                          bool baslatmaBasarisiz = false)
    {
        _basarili = basarili;
        _kayitaGit = kayitaGit;
        _baslatmaBasarisiz = baslatmaBasarisiz;
        Bilgi = bilgi ?? "";
        Hata = hata ?? "";

        _girisYapCommand = new RelayCommand(GirisYap, GirisYapilabilir);
        KayitaGitCommand = new RelayCommand(KayitaGit, () => !_baslatmaBasarisiz);
    }

    private static string Anahtar(string? eposta) =>
        (eposta ?? "").Trim().ToLowerInvariant();

    private bool GirisYapilabilir() => !_baslatmaBasarisiz && !KilitliMi;

    private void KilitDurumunuGuncelle()
    {
        string anahtar = Anahtar(Eposta);
        if (anahtar.Length > 0
            && Denemeler.TryGetValue(anahtar, out var kayit)
            && kayit.KilitBitis > DateTime.UtcNow)
        {
            int kalan = Math.Max(1, (int)Math.Ceiling((kayit.KilitBitis - DateTime.UtcNow).TotalSeconds));
            KalanSaniye = kalan;
            SayaciBaslat();
            return;
        }

        KalanSaniye = 0;
        SayaciDurdur();
    }

    private void SayaciBaslat()
    {
        if (Application.Current is null)
            return;

        if (_sayac is null)
        {
            _sayac = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _sayac.Tick += Sayac_Tick;
        }

        if (!_sayac.IsEnabled)
            _sayac.Start();
    }

    private void SayaciDurdur()
    {
        if (_sayac is not null && _sayac.IsEnabled)
            _sayac.Stop();
    }

    private void Sayac_Tick(object? sender, EventArgs e)
    {
        KilitDurumunuGuncelle();
    }

    private void GirisYap()
    {
        if (!GirisYapilabilir()) return;

        Bilgi = "";

        string? mesaj = DogrulamaServisi.Eposta(Eposta);
        if (mesaj is null && string.IsNullOrEmpty(Sifre))
            mesaj = "Parola alanı boş bırakılamaz.";

        if (mesaj is not null)
        {
            Hata = mesaj;
            return;
        }

        string anahtar = Anahtar(Eposta);
        KilitDurumunuGuncelle();
        if (KilitliMi)
            return;

        try
        {
            var kullanici = KullaniciDeposu.Giris(Eposta, Sifre);
            if (kullanici is null)
            {
                int yeniSayi = (Denemeler.TryGetValue(anahtar, out var mevcut) ? mevcut.Sayi : 0) + 1;
                int indeks = Math.Min(yeniSayi - 1, BeklemeSureleri.Length - 1);
                int saniye = BeklemeSureleri[indeks];
                DateTime kilitBitis = DateTime.UtcNow.AddSeconds(saniye);

                Denemeler[anahtar] = (yeniSayi, kilitBitis);
                Hata = "E-posta veya parola hatalı.";
                KilitDurumunuGuncelle();
                return;
            }

            Denemeler.Remove(anahtar);
            SayaciDurdur();
            KalanSaniye = 0;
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

    public void Dispose()
    {
        if (_sayac is not null)
        {
            _sayac.Stop();
            _sayac.Tick -= Sayac_Tick;
            _sayac = null;
        }
    }
}
