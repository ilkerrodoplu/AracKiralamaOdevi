using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

// Müşteri ekranı: araç arama, filtreleme, detay, müsaitlik ve kiralama talebi.
public class AracListeViewModel : ViewModelBase, IDisposable
{
    private const string Tumu = "Tümü";

    private List<Arac> _tumu = new();

    public ObservableCollection<Arac> Araclar { get; } = new();
    public ObservableCollection<string> Markalar { get; } = new();
    public ObservableCollection<string> Modeller { get; } = new();
    public ObservableCollection<string> Kategoriler { get; } = new();
    public ObservableCollection<string> Yakitlar { get; } = new();
    public ObservableCollection<string> Vitesler { get; } = new();

    public DateTime Bugun => DateTime.Today;
    public DateTime Yarin => DateTime.Today.AddDays(1);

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

    private string _secilenMarka = Tumu;
    public string SecilenMarka
    {
        get => _secilenMarka;
        set
        {
            if (Sec(ref _secilenMarka, value))
            {
                ModelleriGuncelle();
                Filtrele();
            }
        }
    }

    private string _secilenModel = Tumu;
    public string SecilenModel
    {
        get => _secilenModel;
        set
        {
            if (Sec(ref _secilenModel, value))
                Filtrele();
        }
    }

    private string _secilenKategori = Tumu;
    public string SecilenKategori
    {
        get => _secilenKategori;
        set
        {
            if (Sec(ref _secilenKategori, value))
                Filtrele();
        }
    }

    private string _secilenYakit = Tumu;
    public string SecilenYakit
    {
        get => _secilenYakit;
        set
        {
            if (Sec(ref _secilenYakit, value))
                Filtrele();
        }
    }

    private string _secilenVites = Tumu;
    public string SecilenVites
    {
        get => _secilenVites;
        set
        {
            if (Sec(ref _secilenVites, value))
                Filtrele();
        }
    }

    private string _maksUcret = "";
    public string MaksUcret
    {
        get => _maksUcret;
        set
        {
            if (SetProperty(ref _maksUcret, value ?? ""))
                Filtrele();
        }
    }

    private string _filtreHata = "";
    public string FiltreHata
    {
        get => _filtreHata;
        set => SetProperty(ref _filtreHata, value);
    }

    private string _sonucMetni = "";
    public string SonucMetni
    {
        get => _sonucMetni;
        set => SetProperty(ref _sonucMetni, value);
    }

    private Arac? _seciliArac;
    public Arac? SeciliArac
    {
        get => _seciliArac;
        set
        {
            if (SetProperty(ref _seciliArac, value))
            {
                OnPropertyChanged(nameof(AracSeciliMi));
                OnPropertyChanged(nameof(AracSeciliDegilMi));
                TalepHata = "";
                TalepBilgi = "";
                DoluTarihleriGuncelle();
                Hesapla();
            }
        }
    }

    public bool AracSeciliMi => SeciliArac is not null;
    public bool AracSeciliDegilMi => SeciliArac is null;

    private string _doluTarihMetni = "";
    public string DoluTarihMetni
    {
        get => _doluTarihMetni;
        set => SetProperty(ref _doluTarihMetni, value);
    }

    // Takvimlerde seçilemez yapılacak dolu aralıklar (bitiş günü iade günüdür).
    private List<(DateTime Bas, DateTime Bit)> _doluAraliklar = new();
    public List<(DateTime Bas, DateTime Bit)> DoluAraliklar
    {
        get => _doluAraliklar;
        private set => SetProperty(ref _doluAraliklar, value);
    }

    private DateTime? _baslangic;
    public DateTime? Baslangic
    {
        get => _baslangic;
        set
        {
            if (SetProperty(ref _baslangic, value))
                Hesapla();
        }
    }

    private DateTime? _bitis;
    public DateTime? Bitis
    {
        get => _bitis;
        set
        {
            if (SetProperty(ref _bitis, value))
                Hesapla();
        }
    }

    private string _hesapMetni = "";
    public string HesapMetni
    {
        get => _hesapMetni;
        set => SetProperty(ref _hesapMetni, value);
    }

    private string _hesapUyari = "";
    public string HesapUyari
    {
        get => _hesapUyari;
        set => SetProperty(ref _hesapUyari, value);
    }

    private string _talepHata = "";
    public string TalepHata
    {
        get => _talepHata;
        set => SetProperty(ref _talepHata, value);
    }

    private string _talepBilgi = "";
    public string TalepBilgi
    {
        get => _talepBilgi;
        set => SetProperty(ref _talepBilgi, value);
    }

    public int MusaitSayisi => _tumu.Count(a => a.Durum == AracDurumu.Aktif && !a.KiradaMi);
    public int KiradaSayisi => _tumu.Count(a => a.Durum == AracDurumu.Aktif && a.KiradaMi);
    public int BakimdaSayisi => _tumu.Count(a => a.Durum == AracDurumu.Bakimda);

    public ICommand FiltreleriTemizleCommand { get; }
    public ICommand TalepGonderCommand { get; }
    public ICommand YenileCommand { get; }
    public ICommand HizliSureSecCommand { get; }

    public AracListeViewModel()
    {
        FiltreleriTemizleCommand = new RelayCommand(FiltreleriTemizle);
        TalepGonderCommand = new RelayCommand(TalepGonder);
        YenileCommand = new RelayCommand(Yenile);
        HizliSureSecCommand = new RelayCommand<string>(HizliSureSec);

        Yenile();
    }

    private void HizliSureSec(string? gunMetni)
    {
        if (!int.TryParse(gunMetni, out int gun) || gun <= 0)
            return;

        DateTime bas = Baslangic is not null && Baslangic.Value.Date >= DateTime.Today
            ? Baslangic.Value.Date
            : DateTime.Today;

        Baslangic = bas;
        Bitis = bas.AddDays(gun);
    }

    private void Yenile()
    {
        try
        {
            OnPropertyChanged(nameof(Bugun));
            OnPropertyChanged(nameof(Yarin));

            int? oncekiId = SeciliArac?.Id;
            var yeniListe = AracDeposu.KiralanabilirleriListele();
            var kiradakiler = KiralamaDeposu.KiradaOlanAracIdleri();
            foreach (var arac in yeniListe)
                arac.KiradaMi = kiradakiler.Contains(arac.Id);

            SeciliArac = null;
            Araclar.Clear();
            EskiAraclariTemizle();
            _tumu = yeniListe;

            Doldur(Markalar, _tumu.Select(a => a.Marka));
            Doldur(Kategoriler, _tumu.Select(a => a.Kategori));
            Doldur(Yakitlar, _tumu.Select(a => a.Yakit));
            Doldur(Vitesler, _tumu.Select(a => a.Vites));
            ModelleriGuncelle();

            OnPropertyChanged(nameof(MusaitSayisi));
            OnPropertyChanged(nameof(KiradaSayisi));
            OnPropertyChanged(nameof(BakimdaSayisi));

            FiltreHata = "";
            Filtrele();

            if (oncekiId is not null)
                SeciliArac = Araclar.FirstOrDefault(a => a.Id == oncekiId.Value);
        }
        catch (SqliteException)
        {
            FiltreHata = "Araç listesi veritabanından yüklenemedi.";
        }
    }

    private void EskiAraclariTemizle()
    {
        foreach (var arac in _tumu)
            arac.Dispose();
        _tumu.Clear();
    }

    private void ModelleriGuncelle()
    {
        var kaynak = SecilenMarka == Tumu
            ? _tumu.Select(a => a.Model)
            : _tumu.Where(a => a.Marka == SecilenMarka).Select(a => a.Model);

        Doldur(Modeller, kaynak);

        if (!Modeller.Contains(SecilenModel))
            SecilenModel = Tumu;
    }

    private static void Doldur(ObservableCollection<string> hedef,
                               IEnumerable<string> degerler)
    {
        var yeni = new List<string> { Tumu };
        yeni.AddRange(degerler.Distinct().OrderBy(x => x));

        for (int i = hedef.Count - 1; i >= 0; i--)
            if (!yeni.Contains(hedef[i]))
                hedef.RemoveAt(i);

        for (int i = 0; i < yeni.Count; i++)
            if (i >= hedef.Count || hedef[i] != yeni[i])
                hedef.Insert(i, yeni[i]);
    }

    private bool Sec(ref string alan, string? deger,
                     [CallerMemberName] string? ad = null)
    {
        if (SetProperty(ref alan, deger ?? Tumu, ad)) return true;
        if (deger is null)
            Dispatcher.UIThread.Post(() => OnPropertyChanged(ad));
        return false;
    }

    private void Filtrele()
    {
        string[] kelimeler = DogrulamaServisi.AramaMetni(Arama)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool ucretFiltresiVar = false;
        decimal maks = 0;

        if (!string.IsNullOrWhiteSpace(MaksUcret))
        {
            if (DogrulamaServisi.Ondalik(MaksUcret, out maks) && maks > 0)
            {
                ucretFiltresiVar = true;
                FiltreHata = "";
            }
            else
            {
                FiltreHata = "Günlük ücret filtresi pozitif bir sayı olmalıdır.";
            }
        }
        else
        {
            FiltreHata = "";
        }

        var sonuc = _tumu.Where(x =>
            kelimeler.All(DogrulamaServisi.AramaMetni($"{x.Marka} {x.Model} {x.Plaka}").Contains)
            && (SecilenMarka == Tumu || x.Marka == SecilenMarka)
            && (SecilenModel == Tumu || x.Model == SecilenModel)
            && (SecilenKategori == Tumu || x.Kategori == SecilenKategori)
            && (SecilenYakit == Tumu || x.Yakit == SecilenYakit)
            && (SecilenVites == Tumu || x.Vites == SecilenVites)
            && (!ucretFiltresiVar || x.GunlukUcret <= maks));

        Araclar.Clear();
        foreach (var arac in sonuc)
            Araclar.Add(arac);

        SonucMetni = Araclar.Count == 0
            ? "Aramaya uygun araç bulunamadı."
            : $"{Araclar.Count} araç listeleniyor.";
    }

    private void DoluTarihleriGuncelle()
    {
        DoluAraliklar = new();

        if (SeciliArac is null)
        {
            DoluTarihMetni = "";
            return;
        }

        if (SeciliArac.Durum != AracDurumu.Aktif)
        {
            DoluTarihMetni = "Bu araç bakımda olduğu için kiralanamaz.";
            return;
        }

        try
        {
            var dolu = KiralamaDeposu.AracDoluAraliklar(SeciliArac.Id);
            DoluAraliklar = dolu.Select(d => (d.Bas, d.Bit)).ToList();
            DoluTarihMetni = dolu.Count == 0
                ? "Aktif veya onaylı rezervasyon bulunmuyor."
                : "Dolu tarihler (takvimde seçilemez): " + string.Join(", ", dolu.Select(d =>
                    d.Gecikmis
                        ? $"{d.Bas:dd.MM.yyyy} - iade edilene kadar (gecikmiş)"
                        : $"{d.Bas:dd.MM.yyyy} - {d.Bit:dd.MM.yyyy}"));
        }
        catch (SqliteException)
        {
            DoluTarihMetni = "Müsaitlik bilgisi okunamadı.";
        }
    }

    private void Hesapla()
    {
        TalepHata = "";
        if (SeciliArac is null || Baslangic is null || Bitis is null)
        {
            HesapMetni = "";
            HesapUyari = "";
            return;
        }

        if (SeciliArac.Durum != AracDurumu.Aktif)
        {
            HesapMetni = "";
            HesapUyari = "Bakımda veya pasif araçlar kiralanamaz.";
            return;
        }

        DateTime bugun = DateTime.Today;
        DateTime bas = Baslangic.Value.Date;
        DateTime bit = Bitis.Value.Date;

        if (bas < bugun)
        {
            HesapMetni = "";
            HesapUyari = "Başlangıç tarihi geçmişte olamaz.";
            return;
        }

        if (bas > bugun.AddDays(KiralamaServisi.MaxIleriGun))
        {
            HesapMetni = "";
            HesapUyari = $"En fazla {KiralamaServisi.MaxIleriGun} gün sonrası için talep oluşturulabilir.";
            return;
        }

        if (bit <= bas)
        {
            HesapMetni = "";
            HesapUyari = "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";
            return;
        }

        int gun = KiralamaServisi.GunSayisiHesapla(bas, bit);
        if (gun > KiralamaServisi.MaxKiralamaGunu)
        {
            HesapMetni = "";
            HesapUyari = $"Tek seferde en fazla {KiralamaServisi.MaxKiralamaGunu} günlük kiralama talebi oluşturulabilir.";
            return;
        }

        try
        {
            if (KiralamaDeposu.AracGecikmisMi(SeciliArac.Id))
            {
                HesapMetni = "";
                HesapUyari = KiralamaServisi.GecikmisAracUyari;
                return;
            }

            if (KiralamaDeposu.Cakisiyor(SeciliArac.Id, bas, bit, 0))
            {
                HesapMetni = "";
                HesapUyari = KiralamaServisi.MusaitDegil;
                return;
            }

            decimal toplam = KiralamaServisi.ToplamUcretHesapla(
                bas, bit, SeciliArac.GunlukUcret);

            HesapUyari = "";
            HesapMetni = $"Süre: {gun} gün · Toplam: {DogrulamaServisi.ParaMetni(toplam)}";
        }
        catch (OverflowException)
        {
            HesapMetni = "";
            HesapUyari = "Toplam ücret hesaplanamadı. Tarih aralığını kontrol edin.";
        }
        catch (SqliteException)
        {
            HesapMetni = "";
            HesapUyari = "Müsaitlik kontrolü yapılamadı.";
        }
    }

    private void FiltreleriTemizle()
    {
        Arama = "";
        SecilenMarka = Tumu;
        SecilenModel = Tumu;
        SecilenKategori = Tumu;
        SecilenYakit = Tumu;
        SecilenVites = Tumu;
        MaksUcret = "";
    }

    private void TalepGonder()
    {
        TalepBilgi = "";

        if (SeciliArac is null)
        {
            TalepHata = "Önce listeden bir araç seçin.";
            return;
        }

        string? hata = KiralamaServisi.TalepOlustur(SeciliArac, Baslangic, Bitis);
        if (hata is not null)
        {
            TalepHata = hata == HesapUyari ? "" : hata;
            return;
        }

        TalepHata = "";
        TalepBilgi = "Talebiniz alındı (Beklemede). " +
                     "Kiralamalarım ekranından takip edebilirsiniz.";
        Baslangic = null;
        Bitis = null;
        DoluTarihleriGuncelle();
    }

    public void Dispose()
    {
        SeciliArac = null;
        Araclar.Clear();
        EskiAraclariTemizle();
    }
}
