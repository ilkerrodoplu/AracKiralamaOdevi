using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;
using AracKiralama.Views;

namespace AracKiralama.ViewModels;

// Müşterinin kendi taleplerini ve geçmişini gösterir.
public class KiralamalarimViewModel : ViewModelBase
{
    public ObservableCollection<Kiralama> Kiralamalar { get; } = new();

    private Kiralama? _seciliKiralama;
    public Kiralama? SeciliKiralama
    {
        get => _seciliKiralama;
        set
        {
            if (SetProperty(ref _seciliKiralama, value))
                _iptalEtCommand.NotifyCanExecuteChanged();
        }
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

    public bool ListeBosMu => Kiralamalar.Count == 0;

    // Satıra çift tıklanınca seçili kiralamanın detay sayfası açılır; Esc veya Geri kapatır.
    private bool _detayAcik;
    public bool DetayAcik
    {
        get => _detayAcik;
        private set
        {
            if (SetProperty(ref _detayAcik, value))
                OnPropertyChanged(nameof(ListeAcik));
        }
    }

    public bool ListeAcik => !DetayAcik;

    private readonly AsyncRelayCommand _iptalEtCommand;
    public ICommand YenileCommand { get; }
    public ICommand IptalEtCommand => _iptalEtCommand;
    public ICommand GeriCommand { get; }

    public KiralamalarimViewModel()
    {
        YenileCommand = new RelayCommand(Yenile);
        _iptalEtCommand = new AsyncRelayCommand(IptalEtAsync, IptalEdilebilir);
        GeriCommand = new RelayCommand(() => DetayAcik = false);

        Yenile();
    }

    public void DetayAc()
    {
        if (SeciliKiralama is not null)
            DetayAcik = true;
    }

    private void Yenile()
    {
        DetayAcik = false;
        try
        {
            Hata = "";
            Kiralamalar.Clear();
            if (Oturum.Aktif is null)
            {
                OnPropertyChanged(nameof(ListeBosMu));
                return;
            }

            var liste = KiralamaDeposu.MusteriyeGoreListele(Oturum.Aktif.Id);
            foreach (var k in liste)
                Kiralamalar.Add(k);
            OnPropertyChanged(nameof(ListeBosMu));
        }
        catch (SqliteException)
        {
            Hata = "Kiralamalar yüklenirken veritabanı hatası oluştu.";
        }
    }

    private bool IptalEdilebilir() =>
        SeciliKiralama is not null
        && (SeciliKiralama.Durum == KiralamaDurumu.Beklemede
            || (SeciliKiralama.Durum == KiralamaDurumu.Onaylandi
                && SeciliKiralama.BaslangicTarihi.Date > DateTime.Today));

    private async Task IptalEtAsync()
    {
        var secili = SeciliKiralama;
        if (secili is null) return;

        try
        {
            bool onay = await OnayPenceresi.SorAsync(
                "Kiralama İptali",
                $"{secili.AracAdi} ({secili.TarihAraligi}) için kaydınızı iptal etmek istiyor musunuz?");
            if (!onay) return;

            string? hata = KiralamaServisi.IptalEt(secili.Id);
            Yenile();
            Hata = hata ?? "";
            Bilgi = hata is null ? "Kiralama kaydı iptal edildi." : "";
        }
        catch (Exception)
        {
            Hata = "İptal işlemi sırasında beklenmedik bir hata oluştu.";
        }
    }
}
