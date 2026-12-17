using System;
using System.ComponentModel;
using Avalonia;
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
        AboneGuncelle(DataContext as AracListeViewModel);
        TakvimleriGuncelle();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AboneGuncelle(DataContext as AracListeViewModel);
        TakvimleriGuncelle();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        AboneGuncelle(null);
    }

    private void AboneGuncelle(AracListeViewModel? yeni)
    {
        if (ReferenceEquals(_vm, yeni)) return;
        if (_vm is not null) _vm.PropertyChanged -= VmDegisti;
        _vm = yeni;
        if (_vm is not null) _vm.PropertyChanged += VmDegisti;
    }

    // Takvim, şablonu açılana kadar BlackoutDates koleksiyonunu oluşturmayabilir;
    // bu yüzden her açılışta aralıklar yeniden uygulanır.
    private void Takvim_Acildi(object? sender, EventArgs e) => TakvimleriGuncelle();

    private void VmDegisti(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AracListeViewModel.DoluAraliklar))
            TakvimleriGuncelle();
    }

    // Aralık [Bas, Bit): başlangıç Bas..Bit-1 olamaz, bitiş Bas+1..Bit olamaz.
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

    // Seçili tarih aralığın içindeyse aralığı iki parçaya bölerek kalan tüm dolu günleri korur.
    private static void Ekle(CalendarDatePicker takvim, DateTime bas, DateTime bit)
    {
        if (bit < bas || takvim.BlackoutDates is null) return;

        DateTime? secili = takvim.SelectedDate?.Date;
        if (secili is not null && secili.Value >= bas.Date && secili.Value <= bit.Date)
        {
            AralikEkle(takvim, bas.Date, secili.Value.AddDays(-1));
            AralikEkle(takvim, secili.Value.AddDays(1), bit.Date);
            return;
        }

        AralikEkle(takvim, bas.Date, bit.Date);
    }

    private static void AralikEkle(CalendarDatePicker takvim, DateTime bas, DateTime bit)
    {
        if (bit < bas) return;
        try
        {
            takvim.BlackoutDates?.Add(new CalendarDateRange(bas, bit));
        }
        catch (ArgumentOutOfRangeException)
        {
        }
    }
}
