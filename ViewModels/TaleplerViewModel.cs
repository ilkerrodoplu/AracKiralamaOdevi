using System;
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

// Personel: talepleri durumlarına göre üç tabloda listeler; tıklanan talep
// ayrı bir detay sayfasında açılır ve orada onaylanır, reddedilir veya onayı iptal edilir.
public class TaleplerViewModel : ViewModelBase
{
    public ObservableCollection<Kiralama> Bekleyenler { get; } = new();
    public ObservableCollection<Kiralama> Aktifler { get; } = new();
    public ObservableCollection<Kiralama> Gecmis { get; } = new();

    public Kiralama? TiklananKiralama
    {
        get => null;
        set
        {
            if (value is not null)
                SeciliKiralama = value;
        }
    }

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
                _reddetCommand.NotifyCanExecuteChanged();
                _onayIptalEtCommand.NotifyCanExecuteChanged();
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

    private bool _onayEngelli;

    private void CakismaKontrolEt()
    {
        var k = SeciliKiralama;
        _onayEngelli = false;
        CakismaUyarisi = "";

        if (k is null) return;

        if (k.OnaySuresiGecmis)
        {
            CakismaUyarisi = "⚠ Bu onaylı kiralamanın süresi dolmuş ve araç teslim alınmamış; onayı iptal edebilirsiniz.";
            return;
        }

        if (k.Durum != KiralamaDurumu.Beklemede) return;

        if (k.MusteriId == Oturum.Aktif?.Id)
        {
            _onayEngelli = true;
            CakismaUyarisi = "⚠ Kendi kiralama talebinizi onaylayamaz veya reddedemezsiniz.";
            ((RelayCommand)OnaylaCommand).NotifyCanExecuteChanged();
            _reddetCommand.NotifyCanExecuteChanged();
            return;
        }

        if (k.BaslangicTarihi.Date < DateTime.Today)
        {
            _onayEngelli = true;
            CakismaUyarisi = "⚠ Bu talebin başlangıç tarihi geçmiş; onaylanamaz, reddedilebilir.";
            ((RelayCommand)OnaylaCommand).NotifyCanExecuteChanged();
            return;
        }

        bool gecikmis = false;
        bool cakisiyor = false;
        try
        {
            gecikmis = KiralamaDeposu.AracGecikmisMi(k.AracId);
            if (!gecikmis)
                cakisiyor = KiralamaDeposu.Cakisiyor(
                    k.AracId, k.BaslangicTarihi, k.BitisTarihi, k.Id);
        }
        catch (SqliteException)
        {
            // Onay sırasında servis yeniden kontrol eder.
        }

        if (gecikmis)
        {
            _onayEngelli = true;
            CakismaUyarisi = "⚠ Bu araç şu an gecikmiş ve iade edilmedi; iade edilene kadar onaylanamaz.";
        }
        else if (cakisiyor)
        {
            _onayEngelli = true;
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

    private readonly AsyncRelayCommand _reddetCommand;
    private readonly AsyncRelayCommand _onayIptalEtCommand;

    public ICommand YenileCommand { get; }
    public ICommand OnaylaCommand { get; }
    public ICommand ReddetCommand => _reddetCommand;
    public ICommand OnayIptalEtCommand => _onayIptalEtCommand;
    public ICommand GeriCommand { get; }

    private readonly Action? _yenilendi;

    public TaleplerViewModel(Action? yenilendi = null)
    {
        _yenilendi = yenilendi;
        YenileCommand = new RelayCommand(Yenile);
        OnaylaCommand = new RelayCommand(Onayla, Onaylanabilir);
        _reddetCommand = new AsyncRelayCommand(ReddetAsync, Reddedilebilir);
        _onayIptalEtCommand = new AsyncRelayCommand(OnayIptalEtAsync, OnayIptalEdilebilir);
        GeriCommand = new RelayCommand(Geri);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Hata = "";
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
        SeciliKiralama?.Durum == KiralamaDurumu.Beklemede
        && SeciliKiralama.MusteriId != Oturum.Aktif?.Id;

    private bool Onaylanabilir() => Bekliyor() && !_onayEngelli;

    private bool Reddedilebilir() => Bekliyor();

    private bool OnayIptalEdilebilir() =>
        SeciliKiralama?.Durum == KiralamaDurumu.Onaylandi
        && SeciliKiralama.MusteriId != Oturum.Aktif?.Id;

    private void Onayla()
    {
        var secili = SeciliKiralama;
        if (secili is null) return;
        Uygula(KiralamaServisi.Onayla(secili.Id), "Talep onaylandı.");
    }

    private async Task ReddetAsync()
    {
        var secili = SeciliKiralama;
        if (secili is null) return;

        try
        {
            bool onay = await OnayPenceresi.SorAsync(
                "Talebi Reddet",
                $"{secili.MusteriAdSoyad} müşterisinin {secili.AracAdi} talebini reddetmek istiyor musunuz?");
            if (!onay) return;

            Uygula(KiralamaServisi.Reddet(secili.Id), "Talep reddedildi.");
        }
        catch (Exception)
        {
            Hata = "Reddetme işlemi sırasında beklenmedik bir hata oluştu.";
        }
    }

    private async Task OnayIptalEtAsync()
    {
        var secili = SeciliKiralama;
        if (secili is null) return;

        try
        {
            bool onay = await OnayPenceresi.SorAsync(
                "Onaylı Kiralamayı İptal Et",
                $"{secili.MusteriAdSoyad} müşterisinin {secili.AracAdi} ({secili.TarihAraligi}) onaylı kaydını iptal etmek istiyor musunuz?");
            if (!onay) return;

            Uygula(KiralamaServisi.OnayIptalEt(secili.Id), "Onaylı kiralama iptal edildi.");
        }
        catch (Exception)
        {
            Hata = "İptal işlemi sırasında beklenmedik bir hata oluştu.";
        }
    }

    private void Geri()
    {
        if (SeciliKiralama is null) return;
        SeciliKiralama = null;
        Hata = "";
        Bilgi = "";
        Yenile();
    }

    private void Uygula(string? hata, string basariMesaji)
    {
        if (hata is not null)
        {
            Hata = hata;
            CakismaKontrolEt();
            return;
        }

        Geri();
        Bilgi = basariMesaji;
    }
}
