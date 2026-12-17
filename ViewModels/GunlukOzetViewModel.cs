using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;

namespace AracKiralama.ViewModels;

public class GunlukOzetViewModel : ViewModelBase
{
    public ObservableCollection<Kiralama> BugunTeslim { get; } = new();
    public ObservableCollection<Kiralama> BugunIade { get; } = new();
    public ObservableCollection<Kiralama> TeslimiBekleyen { get; } = new();
    public ObservableCollection<Kiralama> Geciken { get; } = new();

    private string _hata = "";
    public string Hata
    {
        get => _hata;
        set => SetProperty(ref _hata, value);
    }

    public string BugunTeslimBaslik => $"Bugün teslim edilenler ({BugunTeslim.Count})";
    public string BugunIadeBaslik => $"Bugün iade edilenler ({BugunIade.Count})";
    public string TeslimiBekleyenBaslik => $"Teslimi beklenen onaylı kiralamalar ({TeslimiBekleyen.Count})";
    public string GecikenBaslik => $"İadesi geciken araçlar ({Geciken.Count})";

    public bool BugunTeslimBosMu => BugunTeslim.Count == 0;
    public bool BugunIadeBosMu => BugunIade.Count == 0;
    public bool TeslimiBekleyenBosMu => TeslimiBekleyen.Count == 0;
    public bool GecikenBosMu => Geciken.Count == 0;

    public ICommand YenileCommand { get; }

    public GunlukOzetViewModel()
    {
        YenileCommand = new RelayCommand(Yenile);
        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Hata = "";
            Doldur(BugunTeslim, KiralamaDeposu.BugunTeslimEdilenler());
            Doldur(BugunIade, KiralamaDeposu.BugunIadeEdilenler());
            Doldur(TeslimiBekleyen, KiralamaDeposu.TeslimiBeklenenler());
            Doldur(Geciken, KiralamaDeposu.GecikenleriListele());

            OnPropertyChanged(nameof(BugunTeslimBaslik));
            OnPropertyChanged(nameof(BugunIadeBaslik));
            OnPropertyChanged(nameof(TeslimiBekleyenBaslik));
            OnPropertyChanged(nameof(GecikenBaslik));
            OnPropertyChanged(nameof(BugunTeslimBosMu));
            OnPropertyChanged(nameof(BugunIadeBosMu));
            OnPropertyChanged(nameof(TeslimiBekleyenBosMu));
            OnPropertyChanged(nameof(GecikenBosMu));
        }
        catch (SqliteException)
        {
            Hata = "Günlük özet yüklenirken veritabanı hatası oluştu.";
        }
    }

    private static void Doldur(ObservableCollection<Kiralama> hedef,
                               List<Kiralama> kaynak)
    {
        hedef.Clear();
        foreach (var k in kaynak)
            hedef.Add(k);
    }
}
