using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AracKiralama.ViewModels;

namespace AracKiralama.Views;

public partial class AracFiloView : UserControl
{
    public AracFiloView()
    {
        InitializeComponent();
    }

    private async void FotografSec_Click(object? sender, RoutedEventArgs e)
    {
        var pencere = TopLevel.GetTopLevel(this);
        if (pencere is null || DataContext is not AracFiloViewModel vm)
            return;

        var dosyalar = await pencere.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Araç fotoğrafı seçin",
                AllowMultiple = false,
                FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
            });

        if (dosyalar.Count == 0)
            return;

        string? yol = dosyalar[0].TryGetLocalPath();
        if (yol is not null)
            vm.FotografAta(yol);
    }
}
