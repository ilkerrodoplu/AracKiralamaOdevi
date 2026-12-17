using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using AracKiralama.ViewModels;

namespace AracKiralama.Views;

public partial class TaleplerView : UserControl
{
    private TaleplerViewModel? _vm;

    public TaleplerView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null) _vm.PropertyChanged -= VmDegisti;
        _vm = DataContext as TaleplerViewModel;
        if (_vm is not null) _vm.PropertyChanged += VmDegisti;
    }

    // Tablo gizlenince odak kaybolur ve Esc bu ekrana ulaşmaz; detay açılınca odağı Geri'ye ver.
    private void VmDegisti(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TaleplerViewModel.DetayAcik) && _vm?.DetayAcik == true)
            Dispatcher.UIThread.Post(() => btnGeri.Focus());
    }
}
