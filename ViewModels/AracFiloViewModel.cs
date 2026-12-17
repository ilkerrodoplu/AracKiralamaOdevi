using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;
using AracKiralama.Views;

namespace AracKiralama.ViewModels;

// Yönetici: araç ekleme, düzenleme, bakım/pasif durumu, silme ve fotoğraf.
public class AracFiloViewModel : ViewModelBase
{
    public ObservableCollection<Arac> Araclar { get; } = new();

    public string[] Kategoriler { get; } =
        { "Ekonomik", "Konfor", "SUV", "Elektrikli", "Lüks" };
    public string[] Yakitlar { get; } =
        { "Benzin", "Dizel", "Hibrit", "Elektrik", "LPG" };
    public string[] Vitesler { get; } = { "Manuel", "Otomatik" };

    public DurumSecenegi[] Durumlar { get; } =
    {
        new(AracDurumu.Aktif, "Aktif"),
        new(AracDurumu.Bakimda, "Bakımda"),
        new(AracDurumu.Pasif, "Pasif")
    };

    private Arac? _seciliArac;
    public Arac? SeciliArac
    {
        get => _seciliArac;
        set
        {
            if (SetProperty(ref _seciliArac, value))
            {
                ((RelayCommand)GuncelleCommand).NotifyCanExecuteChanged();
                ((RelayCommand)SilCommand).NotifyCanExecuteChanged();

                if (value is not null)
                    SeciliKaydiFormaAktar(value);
            }
        }
    }

    private string _plaka = "";
    public string Plaka
    {
        get => _plaka;
        set => SetProperty(ref _plaka, value);
    }

    private string _marka = "";
    public string Marka
    {
        get => _marka;
        set => SetProperty(ref _marka, value);
    }

    private string _model = "";
    public string Model
    {
        get => _model;
        set => SetProperty(ref _model, value);
    }

    private string _modelYili = "";
    public string ModelYili
    {
        get => _modelYili;
        set => SetProperty(ref _modelYili, value);
    }

    private string _kategori = "Ekonomik";
    public string Kategori
    {
        get => _kategori;
        set => SetProperty(ref _kategori, value ?? "Ekonomik");
    }

    private string _yakit = "Benzin";
    public string Yakit
    {
        get => _yakit;
        set => SetProperty(ref _yakit, value ?? "Benzin");
    }

    private string _vites = "Manuel";
    public string Vites
    {
        get => _vites;
        set => SetProperty(ref _vites, value ?? "Manuel");
    }

    private string _kilometre = "";
    public string Kilometre
    {
        get => _kilometre;
        set => SetProperty(ref _kilometre, value);
    }

    private string _gunlukUcret = "";
    public string GunlukUcret
    {
        get => _gunlukUcret;
        set => SetProperty(ref _gunlukUcret, value);
    }

    private DurumSecenegi _secilenDurum;
    public DurumSecenegi SecilenDurum
    {
        get => _secilenDurum;
        set => SetProperty(ref _secilenDurum, value ?? Durumlar[0]);
    }

    private string _fotografYolu = "";
    public string FotografYolu
    {
        get => _fotografYolu;
        set
        {
            if (SetProperty(ref _fotografYolu, value))
            {
                Onizleme = Arac.Yukle(value);
                ((RelayCommand)FotografKaldirCommand).NotifyCanExecuteChanged();
            }
        }
    }

    private Bitmap? _onizleme;
    public Bitmap? Onizleme
    {
        get => _onizleme;
        set
        {
            if (SetProperty(ref _onizleme, value))
            {
                OnPropertyChanged(nameof(OnizlemeVarMi));
                OnPropertyChanged(nameof(OnizlemeYokMu));
            }
        }
    }

    public bool OnizlemeVarMi => Onizleme is not null;
    public bool OnizlemeYokMu => Onizleme is null;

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

    public bool ListeBosMu => Araclar.Count == 0;

    public ICommand YenileCommand { get; }
    public ICommand EkleCommand { get; }
    public ICommand GuncelleCommand { get; }
    public ICommand SilCommand { get; }
    public ICommand FormuTemizleCommand { get; }
    public ICommand FotografKaldirCommand { get; }

    public AracFiloViewModel()
    {
        _secilenDurum = Durumlar[0];

        YenileCommand = new RelayCommand(Yenile);
        EkleCommand = new RelayCommand(Ekle);
        GuncelleCommand = new RelayCommand(Guncelle, AracSecili);
        SilCommand = new RelayCommand(Sil, AracSecili);
        FormuTemizleCommand = new RelayCommand(FormuTemizle);
        FotografKaldirCommand = new RelayCommand(FotografKaldir, FotografVarMi);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            int? seciliId = SeciliArac?.Id;
            Araclar.Clear();
            foreach (var a in AracDeposu.TumunuListele())
                Araclar.Add(a);
            OnPropertyChanged(nameof(ListeBosMu));

            // Seçim korunur; tablo ile form birbirinden kopmaz.
            if (seciliId is not null)
                SeciliArac = Araclar.FirstOrDefault(a => a.Id == seciliId.Value);
        }
        catch (SqliteException)
        {
            Hata = "Araç listesi yüklenirken veritabanı hatası oluştu.";
        }
    }

    private void SeciliKaydiFormaAktar(Arac value)
    {
        Plaka = value.Plaka;
        Marka = value.Marka;
        Model = value.Model;
        ModelYili = value.ModelYili.ToString();
        Kategori = value.Kategori;
        Yakit = value.Yakit;
        Vites = value.Vites;
        Kilometre = value.Kilometre.ToString();
        GunlukUcret = value.GunlukUcret.ToString("0.##");
        SecilenDurum = Durumlar.FirstOrDefault(d => d.Deger == value.Durum) ?? Durumlar[0];
        FotografYolu = value.FotografYolu;
        Hata = "";
        Bilgi = "";
    }

    // Seçilen görseli uygulama klasörüne kopyalar; özgün dosya silinse de fotoğraf kalır.
    public void FotografAta(string kaynakYol)
    {
        try
        {
            string uzanti = Path.GetExtension(kaynakYol).ToLowerInvariant();
            if (uzanti is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            {
                Hata = "Yalnızca JPG, PNG veya WEBP dosyaları seçilebilir.";
                return;
            }

            if (new FileInfo(kaynakYol).Length > 5 * 1024 * 1024)
            {
                Hata = "Fotoğraf en fazla 5 MB olabilir.";
                return;
            }

            string klasor = Path.Combine(Veritabani.Klasor, "Fotograflar");
            Directory.CreateDirectory(klasor);
            string dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;
            string hedef = Path.Combine(klasor, dosyaAdi);
            File.Copy(kaynakYol, hedef);

            using (var test = Arac.Yukle(hedef))
            {
                if (test is null)
                {
                    File.Delete(hedef);
                    Hata = "Seçilen dosya geçerli bir görsel değil.";
                    return;
                }
            }

            Hata = "";
            FotografYolu = $"Assets/Fotograflar/{dosyaAdi}";
        }
        catch (Exception)
        {
            Hata = "Fotoğraf yüklenemedi.";
        }
    }

    private bool FotografVarMi() => !string.IsNullOrWhiteSpace(FotografYolu);

    private void FotografKaldir()
    {
        FotografYolu = "";
    }

    private Arac? FormdanArac(int id)
    {
        if (string.IsNullOrWhiteSpace(Plaka))
        {
            Hata = "Plaka boş bırakılamaz.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(Marka))
        {
            Hata = "Marka boş bırakılamaz.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(Model))
        {
            Hata = "Model boş bırakılamaz.";
            return null;
        }
        if (!int.TryParse(ModelYili, out int yil))
        {
            Hata = "Model yılı geçerli bir sayı olmalıdır.";
            return null;
        }
        if (!int.TryParse(Kilometre, out int km))
        {
            Hata = "Kilometre geçerli bir sayı olmalıdır.";
            return null;
        }
        if (!DogrulamaServisi.Ondalik(GunlukUcret, out decimal ucret))
        {
            Hata = "Günlük ücret geçerli bir sayı olmalıdır.";
            return null;
        }

        return new Arac
        {
            Id = id,
            Plaka = Plaka.Trim().ToUpperInvariant(),
            Marka = Marka.Trim(),
            Model = Model.Trim(),
            ModelYili = yil,
            Kategori = Kategori,
            Yakit = Yakit,
            Vites = Vites,
            Kilometre = km,
            GunlukUcret = ucret,
            Durum = SecilenDurum.Deger,
            FotografYolu = FotografYolu
        };
    }

    private void Ekle()
    {
        Bilgi = "";
        var arac = FormdanArac(0);
        if (arac is null) return;

        string? hata = YonetimServisi.AracEkle(arac);
        Hata = hata ?? "";
        if (hata is not null) return;

        Yenile();
        FormuTemizle();
        Bilgi = "Araç eklendi.";
    }

    private bool AracSecili() => SeciliArac is not null;

    private void Guncelle()
    {
        if (SeciliArac is null) return;

        Bilgi = "";
        var arac = FormdanArac(SeciliArac.Id);
        if (arac is null) return;

        string? hata = YonetimServisi.AracGuncelle(arac);
        Hata = hata ?? "";
        if (hata is not null) return;

        Yenile();
        Bilgi = "Araç güncellendi.";
    }

    private async void Sil()
    {
        if (SeciliArac is null) return;

        bool onay = await OnayPenceresi.SorAsync(
            "Araç Silme",
            $"{SeciliArac.Plaka} ({SeciliArac.MarkaModel}) aracını silmek istiyor musunuz?");
        if (!onay) return;

        string? hata = YonetimServisi.AracSil(SeciliArac.Id);
        Hata = hata ?? "";
        Bilgi = "";
        if (hata is not null) return;

        Yenile();
        FormuTemizle();
        Bilgi = "Araç silindi.";
    }

    private void FormuTemizle()
    {
        SeciliArac = null;
        Plaka = "";
        Marka = "";
        Model = "";
        ModelYili = "";
        Kilometre = "";
        GunlukUcret = "";
        Kategori = "Ekonomik";
        Yakit = "Benzin";
        Vites = "Manuel";
        SecilenDurum = Durumlar[0];
        FotografYolu = "";
        Hata = "";
        Bilgi = "";
    }
}
