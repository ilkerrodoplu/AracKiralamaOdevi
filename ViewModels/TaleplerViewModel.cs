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

// Personel: gelen talepleri listeler, filtreler, onaylar veya reddeder.
public class TaleplerViewModel : ViewModelBase
{
    private const string Tumu = "Tümü";

    private List<Kiralama> _tumu = new();

    public ObservableCollection<Kiralama> Kiralamalar { get; } = new();

    public string[] DurumFiltreleri { get; } =
    {
        Tumu, "Beklemede", "Onaylandı", "Kiralandı",
        "İade Edildi", "Reddedildi", "İptal Edildi"
    };

    private string _secilenDurum = Tumu;
    public string SecilenDurum
    {
        get => _secilenDurum;
        set
        {
            if (SetProperty(ref _secilenDurum, value ?? Tumu))
                Filtrele();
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
                ((RelayCommand)OnaylaCommand).NotifyCanExecuteChanged();
                ((RelayCommand)ReddetCommand).NotifyCanExecuteChanged();
            }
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

    public ICommand YenileCommand { get; }
    public ICommand OnaylaCommand { get; }
    public ICommand ReddetCommand { get; }

    public TaleplerViewModel()
    {
        YenileCommand = new RelayCommand(Yenile);
        OnaylaCommand = new RelayCommand(Onayla, Bekliyor);
        ReddetCommand = new RelayCommand(Reddet, Bekliyor);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            _tumu = KiralamaDeposu.TumunuListele();
            Filtrele();
        }
        catch (SqliteException)
        {
            Hata = "Talepler yüklenirken veritabanı hatası oluştu.";
        }
    }

    private void Filtrele()
    {
        Kiralamalar.Clear();

        var sonuc = _tumu.Where(k =>
            SecilenDurum == Tumu || Kiralama.DurumAdi(k.Durum) == SecilenDurum);

        foreach (var k in sonuc)
            Kiralamalar.Add(k);

        OnPropertyChanged(nameof(ListeBosMu));
    }

    private bool Bekliyor() =>
        SeciliKiralama?.Durum == KiralamaDurumu.Beklemede;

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

    private void Uygula(string? hata, string basariMesaji)
    {
        Hata = hata ?? "";
        Bilgi = hata is null ? basariMesaji : "";
        Yenile();
    }
}
