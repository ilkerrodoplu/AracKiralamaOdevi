using System.Collections.ObjectModel;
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
                ((RelayCommand)IptalEtCommand).NotifyCanExecuteChanged();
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

    public ICommand YenileCommand { get; }
    public ICommand IptalEtCommand { get; }
    public ICommand GeriCommand { get; }

    public KiralamalarimViewModel()
    {
        YenileCommand = new RelayCommand(Yenile);
        IptalEtCommand = new RelayCommand(IptalEt, IptalEdilebilir);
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
        DetayAcik = false;   // liste yenilenince seçim düşer; detay sayfası boş kalmasın
        try
        {
            Kiralamalar.Clear();
            int musteriId = Oturum.Aktif!.Id;
            var liste = KiralamaDeposu.MusteriyeGoreListele(musteriId);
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
        SeciliKiralama?.Durum == KiralamaDurumu.Beklemede;

    private async void IptalEt()
    {
        if (SeciliKiralama is null) return;

        bool onay = await OnayPenceresi.SorAsync(
            "Talep İptali",
            $"{SeciliKiralama.AracAdi} ({SeciliKiralama.TarihAraligi}) için oluşturduğunuz talebi iptal etmek istiyor musunuz?");
        if (!onay) return;

        string? hata = KiralamaServisi.IptalEt(SeciliKiralama.Id);
        Hata = hata ?? "";
        Bilgi = hata is null ? "Talep iptal edildi." : "";
        Yenile();
    }
}
