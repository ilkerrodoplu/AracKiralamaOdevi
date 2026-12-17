using System;
using System.IO;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using AracKiralama.Data;

namespace AracKiralama.Views;

public partial class MainWindow : Window
{
    // Tema tercihi veritabanının yanında tutulur: Assets/ayarlar.json
    private static string AyarYolu => Path.Combine(Veritabani.Klasor, "ayarlar.json");

    private record Ayarlar(string Tema);

    public MainWindow()
    {
        InitializeComponent();
        TemaYukle();
        TemaMetniGuncelle();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is IDisposable temizlenebilir)
            temizlenebilir.Dispose();
        base.OnClosed(e);
    }

    // Kayıtlı tercih yoksa sistem teması kullanılır; düğme diğerine geçirir.
    private void BtnTema_Click(object? sender, RoutedEventArgs e)
    {
        var app = Application.Current!;
        bool koyu = app.ActualThemeVariant != ThemeVariant.Dark;
        app.RequestedThemeVariant = koyu ? ThemeVariant.Dark : ThemeVariant.Light;
        TemaMetniGuncelle();
        TemaKaydet(koyu ? "Koyu" : "Acik");
    }

    private void TemaMetniGuncelle()
    {
        btnTema.Content = Application.Current?.ActualThemeVariant == ThemeVariant.Dark
            ? "☀ Açık mod"
            : "☾ Koyu mod";
    }

    // Tema tercihi kritik değildir: dosya okunamaz veya yazılamazsa sessizce geçilir.
    private static void TemaYukle()
    {
        try
        {
            var ayarlar = JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(AyarYolu));
            if (ayarlar?.Tema == "Koyu")
                Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            else if (ayarlar?.Tema == "Acik")
                Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
        }
    }

    private static void TemaKaydet(string tema)
    {
        try
        {
            Directory.CreateDirectory(Veritabani.Klasor);
            File.WriteAllText(AyarYolu, JsonSerializer.Serialize(new Ayarlar(tema)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
