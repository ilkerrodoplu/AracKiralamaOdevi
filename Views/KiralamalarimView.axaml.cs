using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
        if (!SatirUzerindeMi(e.Source as Visual)) return;

        vm.DetayAc();
        // Tablo gizlenince odak kaybolur ve Esc bu ekrana ulaşmaz; odağı Geri'ye ver.
        if (vm.DetayAcik)
            Dispatcher.UIThread.Post(() => btnGeri.Focus());
    }

    // Sütun başlığına veya tablonun boş alanına çift tıklanınca yanlışlıkla detay açılmasını önler.
    private static bool SatirUzerindeMi(Visual? kaynak)
    {
        bool satirBulundu = false;
        for (Visual? v = kaynak; v is not null; v = v.GetVisualParent())
        {
            string ad = v.GetType().Name;
            if (ad.Contains("Header", StringComparison.OrdinalIgnoreCase))
                return false;
            if (ad.Contains("Row", StringComparison.OrdinalIgnoreCase)
                || ad.Contains("Cell", StringComparison.OrdinalIgnoreCase))
                satirBulundu = true;
            if (v is TableView)
                break;
        }
        return satirBulundu;
    }
}
