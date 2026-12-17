using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;

namespace AracKiralama.Views;

// Kritik işlemlerden önce kullanıcıdan onay alan modal pencere (Hafta 6: ShowDialog).
public partial class OnayPenceresi : Window
{
    public OnayPenceresi()
    {
        InitializeComponent();
    }

    public OnayPenceresi(string baslik, string mesaj)
    {
        InitializeComponent();
        Title = baslik;
        txtMesaj.Text = mesaj;
    }

    private void BtnOnayla_Click(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void BtnVazgec_Click(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }

    public static async Task<bool> SorAsync(string baslik, string mesaj)
    {
        var lifetime = Application.Current?.ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime;
        var anaPencere = lifetime?.MainWindow;

        if (anaPencere is null)
            return false;

        var pencere = new OnayPenceresi(baslik, mesaj);
        return await pencere.ShowDialog<bool>(anaPencere);
    }
}
