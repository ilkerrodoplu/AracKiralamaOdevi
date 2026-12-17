using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

// Personel: onaylanan kiralamaları teslim eder, kiradaki araçları iade alır.
public class TeslimIadeViewModel : ViewModelBase
{
    public ObservableCollection<Kiralama> Kiralamalar { get; } = new();

    private Kiralama? _seciliKiralama;
    public Kiralama? SeciliKiralama
    {
        get => _seciliKiralama;
        set
        {
            if (SetProperty(ref _seciliKiralama, value))
            {
                ((RelayCommand)TeslimEtCommand).NotifyCanExecuteChanged();
                ((RelayCommand)IadeAlCommand).NotifyCanExecuteChanged();

                Hasar = "";
                if (value is null)
                {
                    Kilometre = "";
                    TeslimBilgisi = "";
                }
                else
                {
                    Hata = "";
                    Bilgi = "";
                    Kilometre = (value.TeslimKilometre ?? value.AracKilometre).ToString();

                    if (value.Durum == KiralamaDurumu.Kiralandi && value.TeslimKilometre is not null)
                    {
                        string notMetni = string.IsNullOrWhiteSpace(value.TeslimHasarNotu)
                            ? "Hasar kaydı yok"
                            : value.TeslimHasarNotu;
                        TeslimBilgisi =
                            $"Teslim tarihi: {value.TeslimTarihi} · " +
                            $"Teslim km: {value.TeslimKilometre:N0} · " +
                            $"Teslim notu: {notMetni}";
                        if (value.Gecikmis)
                            TeslimBilgisi +=
                                $"\n⚠ Planlanan iade: {value.BitisTarihi:dd.MM.yyyy} · " +
                                $"{value.GecikmeGunu} gün gecikmiş";
                    }
                    else
                    {
                        TeslimBilgisi =
                            $"Aracın kayıtlı kilometresi: {value.AracKilometre:N0} km";
                    }
                }

                OnPropertyChanged(nameof(TeslimBilgisiVarMi));
            }
        }
    }

    private string _teslimBilgisi = "";
    public string TeslimBilgisi
    {
        get => _teslimBilgisi;
        set => SetProperty(ref _teslimBilgisi, value);
    }

    public bool TeslimBilgisiVarMi => !string.IsNullOrWhiteSpace(TeslimBilgisi);

    private string _kilometre = "";
    public string Kilometre
    {
        get => _kilometre;
        set => SetProperty(ref _kilometre, value);
    }

    private string _hasar = "";
    public string Hasar
    {
        get => _hasar;
        set => SetProperty(ref _hasar, value);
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
    public ICommand TeslimEtCommand { get; }
    public ICommand IadeAlCommand { get; }

    public TeslimIadeViewModel()
    {
        YenileCommand = new RelayCommand(Yenile);
        TeslimEtCommand = new RelayCommand(TeslimEt, TeslimEdilebilir);
        IadeAlCommand = new RelayCommand(IadeAl, IadeAlinabilir);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Kiralamalar.Clear();
            var liste = KiralamaDeposu.TeslimIadeListele();
            foreach (var k in liste)
                Kiralamalar.Add(k);
            OnPropertyChanged(nameof(ListeBosMu));
        }
        catch (SqliteException)
        {
            Hata = "Teslim/iade listesi yüklenirken veritabanı hatası oluştu.";
        }
    }

    private bool TeslimEdilebilir() =>
        SeciliKiralama?.Durum == KiralamaDurumu.Onaylandi;

    private bool IadeAlinabilir() =>
        SeciliKiralama?.Durum == KiralamaDurumu.Kiralandi;

    private void TeslimEt()
    {
        if (SeciliKiralama is null) return;
        Uygula(KiralamaServisi.Teslim(SeciliKiralama.Id, Kilometre, Hasar),
               "Araç teslim edildi.");
    }

    private void IadeAl()
    {
        if (SeciliKiralama is null) return;
        Uygula(KiralamaServisi.Iade(SeciliKiralama.Id, Kilometre, Hasar),
               "Araç iade alındı.");
    }

    private void Uygula(string? hata, string basariMesaji)
    {
        Hata = hata ?? "";
        Bilgi = hata is null ? basariMesaji : "";
        if (hata is null)
            Yenile();
    }
}
