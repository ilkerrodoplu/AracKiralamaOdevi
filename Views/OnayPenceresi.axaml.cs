using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace AracKiralama.Views;

// Kritik işlemlerden önce kullanıcıdan onay alan modal pencere (Nielsen #5: Hata Önleme).
public partial class OnayPenceresi : Window
{
    public OnayPenceresi()
    {
        InitializeComponent();
    }

    public OnayPenceresi(string baslik, string mesaj, bool tehlikeli = true) : this()
    {
        Title = baslik;
        txtMesaj.Text = mesaj;

        if (!tehlikeli)
        {
            btnOnayla.Classes.Remove("tehlike");
            btnOnayla.Classes.Add("birincil");
            brdIkon.Background = new SolidColorBrush(Color.Parse("#DBEAFE"));
            txtIkon.Foreground = new SolidColorBrush(Color.Parse("#2563EB"));
            txtIkon.Text = "?";
        }
    }

    private void BtnOnayla_Click(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void BtnVazgec_Click(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }

    public static async Task<bool> SorAsync(string baslik, string mesaj, bool tehlikeli = true)
    {
        var lifetime = Application.Current?.ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime;
        var anaPencere = lifetime?.MainWindow;

        if (anaPencere is null)
            return false;

        var pencere = new OnayPenceresi(baslik, mesaj, tehlikeli);
        return await pencere.ShowDialog<bool>(anaPencere);
    }
}
