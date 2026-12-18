using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using AracKiralama.Data;
using AracKiralama.Models;
using AracKiralama.Services;

namespace AracKiralama.ViewModels;

public class MainWindowViewModel : ViewModelBase, IDisposable
{
    private ViewModelBase? _current;
    public ViewModelBase? Current
    {
        get => _current;
        set
        {
            if (ReferenceEquals(_current, value)) return;
            var eski = _current;
            SetProperty(ref _current, value);
            if (eski is IDisposable temizlenebilir)
                temizlenebilir.Dispose();
        }
    }

    public MainWindowViewModel()
    {
        string? baslangicHata = null;
        try
        {
            Veritabani.Baslat();
        }
        catch (FileNotFoundException ex)
        {
            baslangicHata = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            baslangicHata = ex.Message;
        }
        catch (SqliteException ex)
        {
            baslangicHata = $"Veritabanı başlatılamadı: {ex.Message}";
        }
        catch (Exception)
        {
            baslangicHata = "Uygulama başlatılırken beklenmedik bir hata oluştu.";
        }

        GirisGoster(null, baslangicHata, baslatmaBasarisiz: baslangicHata is not null);
    }

    private void GirisGoster(string? bilgi = null, string? hata = null,
                             bool baslatmaBasarisiz = false)
    {
        Current = new GirisViewModel(OturumAc, KayitGoster, bilgi, hata, baslatmaBasarisiz);
    }

    private void KayitGoster()
    {
        Current = new KayitViewModel(
            () => GirisGoster(),
            () => GirisGoster("Kayıt başarılı. Giriş yapabilirsiniz."));
    }

    private void OturumAc(Kullanici kullanici)
    {
        Oturum.Baslat(kullanici);

        var menu = new List<MenuOgesi>();

        if (kullanici.Rol == Rol.Musteri)
        {
            menu.Add(new MenuOgesi("Araçlar", "Araclar", "🚗"));
            menu.Add(new MenuOgesi("Kiralamalarım", "Kiralamalarim", "📋"));
        }
        else if (kullanici.Rol == Rol.Personel)
        {
            menu.Add(new MenuOgesi("Talepler", "Talepler", "📥"));
            menu.Add(new MenuOgesi("Teslim ve İade", "TeslimIade", "🔑"));
            menu.Add(new MenuOgesi("Günlük Özet", "GunlukOzet", "📊"));
        }
        else
        {
            menu.Add(new MenuOgesi("Araç Filosu", "AracFilosu", "🚘"));
            menu.Add(new MenuOgesi("Kullanıcılar", "Kullanicilar", "👥"));
            menu.Add(new MenuOgesi("Raporlar", "Raporlar", "📈"));
        }

        Current = new KabukViewModel(kullanici, menu, () => GirisGoster());
    }

    public void Dispose()
    {
        Veritabani.EnvIzleyiciyiDurdur();
        if (_current is IDisposable temizlenebilir)
        {
            temizlenebilir.Dispose();
            _current = null;
        }
    }
}
