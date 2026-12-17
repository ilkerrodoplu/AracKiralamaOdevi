using System;
using System.ComponentModel;
using Avalonia.Controls;
using AracKiralama.ViewModels;

namespace AracKiralama.Views;

public partial class AracListeView : UserControl
{
    private AracListeViewModel? _vm;

    public AracListeView()
    {
        InitializeComponent();
    }

    // BlackoutDates bağlanabilir bir özellik olmadığı için dolu aralıklar burada aktarılır.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null) _vm.PropertyChanged -= VmDegisti;
        _vm = DataContext as AracListeViewModel;
        if (_vm is not null) _vm.PropertyChanged += VmDegisti;
        TakvimleriGuncelle();
    }

    // Takvim, şablonu açılana kadar BlackoutDates koleksiyonunu oluşturmayabilir;
    // bu yüzden her açılışta aralıklar yeniden uygulanır.
    private void Takvim_Acildi(object? sender, EventArgs e) => TakvimleriGuncelle();

    private void VmDegisti(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AracListeViewModel.DoluAraliklar))
            TakvimleriGuncelle();
    }

    // Aralık [Bas, Bit): başlangıç Bas..Bit-1 olamaz, bitiş Bas+1..Bit olamaz
    // (KiralamaDeposu.Cakisiyor ile aynı kural). Aralığı kapsayan seçimleri
    // ViewModel'deki müsaitlik kontrolü yakalar.
    private void TakvimleriGuncelle()
    {
        dpBaslangic.BlackoutDates?.Clear();
        dpBitis.BlackoutDates?.Clear();
        if (_vm is null) return;

        foreach (var (bas, bit) in _vm.DoluAraliklar)
        {
            Ekle(dpBaslangic, bas, bit.AddDays(-1));
            Ekle(dpBitis, bas.AddDays(1), bit);
        }
    }

    private static void Ekle(CalendarDatePicker takvim, DateTime bas, DateTime bit)
    {
        if (bit < bas) return;
        try
        {
            takvim.BlackoutDates?.Add(new CalendarDateRange(bas, bit));
        }
        catch (ArgumentOutOfRangeException)
        {
            // Seçili tarih bu aralıktaysa eklenemez; uyarıyı HesapUyari zaten gösterir.
        }
    }
}
