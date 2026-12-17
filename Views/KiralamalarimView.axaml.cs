using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using AracKiralama.ViewModels;

namespace AracKiralama.Views;

public partial class KiralamalarimView : UserControl
{
    public KiralamalarimView()
    {
        InitializeComponent();
    }

    private void Tablo_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not KiralamalarimViewModel vm) return;
        vm.DetayAc();
        // Tablo gizlenince odak kaybolur ve Esc bu ekrana ulaşmaz; odağı Geri'ye ver.
        if (vm.DetayAcik)
            Dispatcher.UIThread.Post(() => btnGeri.Focus());
    }
}
