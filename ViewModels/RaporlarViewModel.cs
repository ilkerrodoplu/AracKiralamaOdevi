using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.ViewModels;

public class RaporlarViewModel : ViewModelBase
{
    public ObservableCollection<DonemSatiri> Donemler { get; } = new();
    public ObservableCollection<RaporSatiri> EnCokAraclar { get; } = new();
    public ObservableCollection<RaporSatiri> EnCokKategoriler { get; } = new();
    public ObservableCollection<Kiralama> GecikenIadeler { get; } = new();

    private string _hata = "";
    public string Hata
    {
        get => _hata;
        set => SetProperty(ref _hata, value);
    }

    public bool EnCokAracBosMu => EnCokAraclar.Count == 0;
    public bool EnCokKategoriBosMu => EnCokKategoriler.Count == 0;
    public bool GecikenBosMu => GecikenIadeler.Count == 0;

    public string BugunkuGelirMetni => Donemler.Count > 0 ? Donemler[0].GelirMetni : "0 ₺";
    public int BugunkuTalepSayisi => Donemler.Count > 0 ? Donemler[0].Talep : 0;
    public string AylikGelirMetni => Donemler.Count > 2 ? Donemler[2].GelirMetni : "0 ₺";
    public int AylikTamamlananSayisi => Donemler.Count > 2 ? Donemler[2].Tamamlanan : 0;
    public string ToplamGelirMetni => Donemler.Count > 3 ? Donemler[3].GelirMetni : "0 ₺";
    public int ToplamTamamlananSayisi => Donemler.Count > 3 ? Donemler[3].Tamamlanan : 0;
    public int GecikenSayisi => GecikenIadeler.Count;

    public ICommand YenileCommand { get; }

    public RaporlarViewModel()
    {
        YenileCommand = new RelayCommand(Yenile);
        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Hata = "";
            var bugun = DateTime.Today;

            Donemler.Clear();
            Donemler.Add(RaporDeposu.Donem("Günlük (Bugün)", bugun));
            Donemler.Add(RaporDeposu.Donem("Haftalık (Son 7 gün)", bugun.AddDays(-6)));
            Donemler.Add(RaporDeposu.Donem("Aylık (Son 30 gün)", bugun.AddDays(-29)));
            Donemler.Add(RaporDeposu.Donem("Tüm zamanlar", null));

            EnCokAraclar.Clear();
            foreach (var s in RaporDeposu.EnCokKiralanan(false))
                EnCokAraclar.Add(s);

            EnCokKategoriler.Clear();
            foreach (var s in RaporDeposu.EnCokKiralanan(true))
                EnCokKategoriler.Add(s);

            GecikenIadeler.Clear();
            foreach (var k in KiralamaDeposu.GecikenleriListele())
                GecikenIadeler.Add(k);

            OnPropertyChanged(nameof(EnCokAracBosMu));
            OnPropertyChanged(nameof(EnCokKategoriBosMu));
            OnPropertyChanged(nameof(GecikenBosMu));
            OnPropertyChanged(nameof(BugunkuGelirMetni));
            OnPropertyChanged(nameof(BugunkuTalepSayisi));
            OnPropertyChanged(nameof(AylikGelirMetni));
            OnPropertyChanged(nameof(AylikTamamlananSayisi));
            OnPropertyChanged(nameof(ToplamGelirMetni));
            OnPropertyChanged(nameof(ToplamTamamlananSayisi));
            OnPropertyChanged(nameof(GecikenSayisi));
        }
        catch (SqliteException)
        {
            Hata = "Rapor verileri yüklenirken veritabanı hatası oluştu.";
        }
    }
}
