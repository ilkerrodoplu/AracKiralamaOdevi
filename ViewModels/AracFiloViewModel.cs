using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;
using AracKiralama.Views;

namespace AracKiralama.ViewModels;

// Yönetici: araç ekleme, düzenleme, bakım/pasif durumu, silme ve fotoğraf.
public class AracFiloViewModel : ViewModelBase, IDisposable
{
    private const string Tumu = "Tümü";
    private List<Arac> _tumu = new();

    public ObservableCollection<Arac> Araclar { get; } = new();

    public string[] DurumFiltreleri { get; } = { Tumu, "Aktif", "Bakımda", "Pasif" };
    public string[] Kategoriler => YonetimServisi.Kategoriler;
    public string[] Yakitlar => YonetimServisi.Yakitlar;
    public string[] Vitesler => YonetimServisi.Vitesler;

    private string _arama = "";
    public string Arama
    {
        get => _arama;
        set
        {
            if (SetProperty(ref _arama, value ?? ""))
                Filtrele();
        }
    }

    private string _secilenDurumFiltre = Tumu;
    public string SecilenDurumFiltre
    {
        get => _secilenDurumFiltre;
        set
        {
            if (SetProperty(ref _secilenDurumFiltre, value ?? Tumu))
                Filtrele();
        }
    }

    public int ToplamSayisi => _tumu.Count;
    public int AktifSayisi => _tumu.Count(a => a.Durum == AracDurumu.Aktif);
    public int BakimdaSayisi => _tumu.Count(a => a.Durum == AracDurumu.Bakimda);
    public int PasifSayisi => _tumu.Count(a => a.Durum == AracDurumu.Pasif);

    public string FormModMetni => SeciliArac is null
        ? "Yeni Araç Ekleme Modu"
        : $"Düzenleniyor: {SeciliArac.Plaka}";

    public IBrush FormModRenk => SeciliArac is null
        ? RenkPaleti.Yesil
        : RenkPaleti.Kehribar;

    public DurumSecenegi[] Durumlar { get; } =
    {
        new(AracDurumu.Aktif, "Aktif"),
        new(AracDurumu.Bakimda, "Bakımda"),
        new(AracDurumu.Pasif, "Pasif")
    };

    // Henüz veritabanına kaydedilmemiş yüklenen fotoğraf (iptal/değişimde silinir).
    private string? _bekleyenYukleme;

    private Arac? _seciliArac;
    public Arac? SeciliArac
    {
        get => _seciliArac;
        set
        {
            if (SetProperty(ref _seciliArac, value))
            {
                ((RelayCommand)GuncelleCommand).NotifyCanExecuteChanged();
                _silCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(FormModMetni));
                OnPropertyChanged(nameof(FormModRenk));

                if (value is not null)
                    SeciliKaydiFormaAktar(value);
            }
        }
    }

    private string _plaka = "";
    public string Plaka
    {
        get => _plaka;
        set => SetProperty(ref _plaka, value ?? "");
    }

    private string _marka = "";
    public string Marka
    {
        get => _marka;
        set => SetProperty(ref _marka, value ?? "");
    }

    private string _model = "";
    public string Model
    {
        get => _model;
        set => SetProperty(ref _model, value ?? "");
    }

    private string _modelYili = "";
    public string ModelYili
    {
        get => _modelYili;
        set => SetProperty(ref _modelYili, value ?? "");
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
        set => SetProperty(ref _kilometre, value ?? "");
    }

    private string _gunlukUcret = "";
    public string GunlukUcret
    {
        get => _gunlukUcret;
        set => SetProperty(ref _gunlukUcret, value ?? "");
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
            string yeni = value ?? "";
            if (SetProperty(ref _fotografYolu, yeni))
            {
                Onizleme = Arac.Yukle(yeni);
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
            if (ReferenceEquals(_onizleme, value)) return;
            var eski = _onizleme;
            SetProperty(ref _onizleme, value);
            OnPropertyChanged(nameof(OnizlemeVarMi));
            OnPropertyChanged(nameof(OnizlemeYokMu));
            eski?.Dispose();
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

    private readonly AsyncRelayCommand _silCommand;

    public ICommand YenileCommand { get; }
    public ICommand EkleCommand { get; }
    public ICommand GuncelleCommand { get; }
    public ICommand SilCommand => _silCommand;
    public ICommand FormuTemizleCommand { get; }
    public ICommand FotografKaldirCommand { get; }

    public AracFiloViewModel()
    {
        _secilenDurum = Durumlar[0];

        YenileCommand = new RelayCommand(Yenile);
        EkleCommand = new RelayCommand(Ekle);
        GuncelleCommand = new RelayCommand(Guncelle, AracSecili);
        _silCommand = new AsyncRelayCommand(SilAsync, AracSecili);
        FormuTemizleCommand = new RelayCommand(FormuTemizle);
        FotografKaldirCommand = new RelayCommand(FotografKaldir, FotografVarMi);

        Yenile();
    }

    private void Yenile()
    {
        try
        {
            Hata = "";
            int? seciliId = SeciliArac?.Id;
            var yeniListe = AracDeposu.TumunuListele();

            SeciliArac = null;
            EskiAraclariTemizle();
            _tumu = yeniListe;
            Filtrele();

            OnPropertyChanged(nameof(ToplamSayisi));
            OnPropertyChanged(nameof(AktifSayisi));
            OnPropertyChanged(nameof(BakimdaSayisi));
            OnPropertyChanged(nameof(PasifSayisi));

            if (seciliId is not null)
                SeciliArac = Araclar.FirstOrDefault(a => a.Id == seciliId.Value);
        }
        catch (SqliteException)
        {
            Hata = "Araç listesi yüklenirken veritabanı hatası oluştu.";
        }
    }

    private void Filtrele()
    {
        string[] kelimeler = DogrulamaServisi.AramaMetni(Arama)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var sonuc = _tumu.Where(a =>
            kelimeler.All(DogrulamaServisi.AramaMetni($"{a.Plaka} {a.Marka} {a.Model} {a.Kategori}").Contains)
            && (SecilenDurumFiltre == Tumu || a.DurumMetni == SecilenDurumFiltre));

        Araclar.Clear();
        foreach (var a in sonuc)
            Araclar.Add(a);
        OnPropertyChanged(nameof(ListeBosMu));
    }

    private void EskiAraclariTemizle()
    {
        Araclar.Clear();
        foreach (var a in _tumu)
            a.Dispose();
        _tumu.Clear();
    }

    private void BekleyenYuklemeyiTemizle()
    {
        if (_bekleyenYukleme is null) return;
        string yol = _bekleyenYukleme;
        _bekleyenYukleme = null;
        YonetimServisi.KullanilmayanYuklemeDosyasiniSil(yol);
    }

    private void SeciliKaydiFormaAktar(Arac value)
    {
        BekleyenYuklemeyiTemizle();
        Plaka = value.Plaka;
        Marka = value.Marka;
        Model = value.Model;
        ModelYili = value.ModelYili.ToString(CultureInfo.InvariantCulture);
        Kategori = Kategoriler.Contains(value.Kategori) ? value.Kategori : Kategoriler[0];
        Yakit = Yakitlar.Contains(value.Yakit) ? value.Yakit : Yakitlar[0];
        Vites = Vitesler.Contains(value.Vites) ? value.Vites : Vitesler[0];
        Kilometre = value.Kilometre.ToString(CultureInfo.InvariantCulture);
        GunlukUcret = value.GunlukUcret.ToString("0.##", DogrulamaServisi.Tr);
        SecilenDurum = Durumlar.FirstOrDefault(d => d.Deger == value.Durum) ?? Durumlar[0];
        FotografYolu = value.FotografYolu;
        Hata = "";
        Bilgi = "";
    }

    // Seçilen görseli uygulama klasörüne kopyalar; kaydedilmezse temizlenir.
    public void FotografAta(string kaynakYol)
    {
        string? hedef = null;
        try
        {
            if (!Arac.UzantiGecerliMi(kaynakYol))
            {
                Hata = "Yalnızca JPG, PNG veya WEBP dosyaları seçilebilir.";
                return;
            }

            if (new FileInfo(kaynakYol).Length > 5 * 1024 * 1024)
            {
                Hata = "Fotoğraf en fazla 5 MB olabilir.";
                return;
            }

            string uzanti = Path.GetExtension(kaynakYol).ToLowerInvariant();
            string klasor = Path.Combine(Veritabani.Klasor, "Fotograflar");
            Directory.CreateDirectory(klasor);
            string dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;
            hedef = Path.Combine(klasor, dosyaAdi);
            File.Copy(kaynakYol, hedef);

            using (var test = Arac.Yukle(hedef))
            {
                if (test is null)
                {
                    File.Delete(hedef);
                    Hata = "Seçilen dosya geçerli veya izin verilen boyutta (en fazla 8000×8000 px) bir görsel değil.";
                    return;
                }
            }

            BekleyenYuklemeyiTemizle();
            string goreli = $"Assets/Fotograflar/{dosyaAdi}";
            _bekleyenYukleme = goreli;
            Hata = "";
            FotografYolu = goreli;
        }
        catch (Exception)
        {
            if (hedef is not null && File.Exists(hedef))
            {
                try { File.Delete(hedef); } catch (Exception) { }
            }
            Hata = "Fotoğraf yüklenemedi.";
        }
    }

    private bool FotografVarMi() => !string.IsNullOrWhiteSpace(FotografYolu);

    private void FotografKaldir()
    {
        FotografYolu = "";
        BekleyenYuklemeyiTemizle();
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
        if (!int.TryParse(ModelYili.Trim(), NumberStyles.None,
                          CultureInfo.InvariantCulture, out int yil))
        {
            Hata = "Model yılı geçerli bir sayı olmalıdır.";
            return null;
        }
        if (!int.TryParse(Kilometre.Trim(), NumberStyles.None,
                          CultureInfo.InvariantCulture, out int km))
        {
            Hata = "Kilometre geçerli bir tam sayı olmalıdır.";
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
            Plaka = DogrulamaServisi.PlakaDuzenle(Plaka),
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

        _bekleyenYukleme = null;   // dosya artık veritabanına bağlı
        Yenile();
        FormuTemizle();
        Bilgi = "Araç eklendi.";
    }

    private bool AracSecili() => SeciliArac is not null;

    private void Guncelle()
    {
        var secili = SeciliArac;
        if (secili is null) return;

        Bilgi = "";
        var arac = FormdanArac(secili.Id);
        if (arac is null) return;

        string? hata = YonetimServisi.AracGuncelle(arac);
        Hata = hata ?? "";
        if (hata is not null) return;

        _bekleyenYukleme = null;
        Yenile();
        Bilgi = "Araç güncellendi.";
    }

    private async Task SilAsync()
    {
        var secili = SeciliArac;
        if (secili is null) return;

        try
        {
            bool onay = await OnayPenceresi.SorAsync(
                "Araç Silme",
                $"{secili.Plaka} ({secili.MarkaModel}) aracını silmek istiyor musunuz?");
            if (!onay) return;

            string? hata = YonetimServisi.AracSil(secili.Id);
            Hata = hata ?? "";
            Bilgi = "";
            if (hata is not null) return;

            Yenile();
            FormuTemizle();
            Bilgi = "Araç silindi.";
        }
        catch (Exception)
        {
            Hata = "Araç silinirken beklenmedik bir hata oluştu.";
        }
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
        Kategori = Kategoriler[0];
        Yakit = Yakitlar[0];
        Vites = Vitesler[0];
        SecilenDurum = Durumlar[0];
        FotografYolu = "";
        BekleyenYuklemeyiTemizle();
        Hata = "";
        Bilgi = "";
    }

    public void Dispose()
    {
        Onizleme = null;
        BekleyenYuklemeyiTemizle();
        SeciliArac = null;
        EskiAraclariTemizle();
    }
}
