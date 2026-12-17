using System;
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

// Personel: talepleri durumlarına göre üç tabloda listeler; tıklanan talep
// ayrı bir detay sayfasında açılır ve orada onaylanır veya reddedilir.
public class TaleplerViewModel : ViewModelBase
{
    public ObservableCollection<Kiralama> Bekleyenler { get; } = new();
    public ObservableCollection<Kiralama> Aktifler { get; } = new();
    public ObservableCollection<Kiralama> Gecmis { get; } = new();

    // Üç tablo da buraya bağlanır: satıra tıklamak detay sayfasını açar.
    // Liste yenilenirken tabloların gönderdiği null yok sayılır.
    public Kiralama? TiklananKiralama
    {
        get => null;
        set
        {
            if (value is not null)
                SeciliKiralama = value;
        }
    }

    // Seçili talep varsa detay sayfası görünür, yoksa tablolar.
    private Kiralama? _seciliKiralama;
    public Kiralama? SeciliKiralama
    {
        get => _seciliKiralama;
        set
        {
            if (SetProperty(ref _seciliKiralama, value))
            {
                OnPropertyChanged(nameof(DetayAcik));
                OnPropertyChanged(nameof(ListeAcik));
                ((RelayCommand)OnaylaCommand).NotifyCanExecuteChanged();
                ((RelayCommand)ReddetCommand).NotifyCanExecuteChanged();
                if (value is not null)
                {
                    Hata = "";
                    Bilgi = "";
                }
                CakismaKontrolEt();
            }
        }
    }

    private string _cakismaUyarisi = "";
    public string CakismaUyarisi
    {
        get => _cakismaUyarisi;
        set => SetProperty(ref _cakismaUyarisi, value);
    }

    private bool _onayliylaCakisiyor;

    // Detay açılınca: onaylı/kiradaki bir kayıtla çakışıyorsa onay kapatılır;
    // aynı araç için çakışan başka bekleyen talepler varsa personel uyarılır.
    private void CakismaKontrolEt()
    {
        var k = SeciliKiralama;
        _onayliylaCakisiyor = false;
        CakismaUyarisi = "";
        if (k is null || k.Durum != KiralamaDurumu.Beklemede) return;

        try
        {
            _onayliylaCakisiyor = KiralamaDeposu.Cakisiyor(
                k.AracId, k.BaslangicTarihi, k.BitisTarihi, k.Id);
        }
        catch (SqliteException)
        {
            // Onay sırasında servis yeniden kontrol eder.
        }

        if (_onayliylaCakisiyor)
        {
            CakismaUyarisi = "⚠ Bu talep, aynı araç için onaylanmış veya kirada olan bir " +
                             "kiralamayla çakışıyor; onaylanamaz, reddedilebilir.";
        }
        else
        {
            int digerleri = Bekleyenler.Count(b =>
                b.Id != k.Id && b.AracId == k.AracId
                && b.BaslangicTarihi < k.BitisTarihi && b.BitisTarihi > k.BaslangicTarihi);
            if (digerleri > 0)
                CakismaUyarisi = $"⚠ Bu araç için aynı tarihlerle çakışan {digerleri} bekleyen " +
                                 "talep daha var. Bu talebi onaylarsanız diğerleri onaylanamaz.";
        }

        ((RelayCommand)OnaylaCommand).NotifyCanExecuteChanged();
    }

    public bool DetayAcik => SeciliKiralama is not null;
    public bool ListeAcik => SeciliKiralama is null;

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
    public ICommand OnaylaCommand { get; }
    public ICommand ReddetCommand { get; }
    public ICommand GeriCommand { get; }

    // Liste her yenilendiğinde menüdeki bekleyen sayısını tazelemek için.
    private readonly Action? _yenilendi;

    public TaleplerViewModel(Action? yenilendi = null)
    {
        _yenilendi = yenilendi;
        YenileCommand = new RelayCommand(Yenile);
        OnaylaCommand = new RelayCommand(Onayla, Onaylanabilir);
        ReddetCommand = new RelayCommand(Reddet, Bekliyor);
        GeriCommand = new RelayCommand(Geri);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Bekleyenler.Clear();
            Aktifler.Clear();
            Gecmis.Clear();

            foreach (var k in KiralamaDeposu.TumunuListele())
            {
                if (k.Durum == KiralamaDurumu.Beklemede)
                    Bekleyenler.Add(k);
                else if (k.Durum is KiralamaDurumu.Onaylandi or KiralamaDurumu.Kiralandi)
                    Aktifler.Add(k);
                else
                    Gecmis.Add(k);
            }
            _yenilendi?.Invoke();
        }
        catch (SqliteException)
        {
            Hata = "Talepler yüklenirken veritabanı hatası oluştu.";
        }
    }

    private bool Bekliyor() =>
        SeciliKiralama?.Durum == KiralamaDurumu.Beklemede;

    private bool Onaylanabilir() => Bekliyor() && !_onayliylaCakisiyor;

    private void Onayla()
    {
        if (SeciliKiralama is null) return;
        Uygula(KiralamaServisi.Onayla(SeciliKiralama.Id), "Talep onaylandı.");
    }

    private async void Reddet()
    {
        if (SeciliKiralama is null) return;

        bool onay = await OnayPenceresi.SorAsync(
            "Talebi Reddet",
            $"{SeciliKiralama.MusteriAdSoyad} müşterisinin {SeciliKiralama.AracAdi} talebini reddetmek istiyor musunuz?");
        if (!onay) return;

        Uygula(KiralamaServisi.Reddet(SeciliKiralama.Id), "Talep reddedildi.");
    }

    private void Geri()
    {
        if (SeciliKiralama is null) return;   // liste sayfasında Esc: mesajlar silinmesin
        SeciliKiralama = null;
        Hata = "";
        Bilgi = "";
        Yenile();
    }

    // Başarılıysa listeye dönülür; hata varsa detay sayfasında gösterilir.
    private void Uygula(string? hata, string basariMesaji)
    {
        if (hata is not null)
        {
            Hata = hata;
            return;
        }

        Geri();
        Bilgi = basariMesaji;
    }
}
