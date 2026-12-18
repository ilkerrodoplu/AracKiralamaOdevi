using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using AracKiralama.Models;

namespace AracKiralama.Views;

// Rol bazlı kullanım kılavuzu ve kısayollar penceresi (Nielsen #10: Yardım ve Dokümantasyon).
public partial class YardimPenceresi : Window
{
    public YardimPenceresi()
    {
        InitializeComponent();
    }

    public YardimPenceresi(Rol rol) : this()
    {
        if (rol == Rol.Musteri)
        {
            txtRolBaslik.Text = "Müşteri İşlemleri";
            txtRolIcerik.Text =
                "• Araçlar ekranında marka, model, kategori, yakıt, vites ve günlük ücrete göre anlık filtreleme yapabilirsiniz.\n" +
                "• Bir araca tıkladığınızda sağ panelde fotoğrafı, özellikleri ve dolu tarihleri görünür.\n" +
                "• Takvimde dolu tarihler otomatik kapatılır; hızlı süre düğmeleri (+1, +3, +7 gün) ile anında ücret hesaplayabilirsiniz.\n" +
                "• Kiralamalarım ekranında satıra çift tıklayarak 4 aşamalı süreç çubuğunu inceleyebilir, beklemedeki talepleri iptal edebilirsiniz.";
        }
        else if (rol == Rol.Personel)
        {
            txtRolBaslik.Text = "Araç Kiralama Personeli İşlemleri";
            txtRolIcerik.Text =
                "• Talepler ekranında bir satıra tıklayarak müşteri iletişim bilgilerini ve çakışma kontrollerini inceleyip onaylayabilir veya reddedebilirsiniz.\n" +
                "• Teslim ve İade ekranında başlangıç günü gelen onaylı araçları kilometre ve hasar notu ile teslim edebilir, kiradaki araçları iade alabilirsiniz.\n" +
                "• Planlanan iade tarihi geçen kiralamalar kırmızı gecikme etiketiyle işaretlenir ve iade alınana kadar yeniden kiralanamaz.\n" +
                "• Günlük Özet ekranından gün içi teslim, iade, teslim bekleyen ve geciken araçları tek bakışta izleyebilirsiniz.";
        }
        else
        {
            txtRolBaslik.Text = "Yönetici İşlemleri";
            txtRolIcerik.Text =
                "• Araç Filosu ekranında yeni araç ekleyebilir, görsel yükleyebilir, ücret/bakım/pasif durumlarını güncelleyebilirsiniz.\n" +
                "• Kiralama geçmişi olan araçlar veri bütünlüğü için silinmez; durumunu Pasif yaparak katalogdan gizleyebilirsiniz.\n" +
                "• Kullanıcılar ekranından yeni personel ekleyebilir, müşterileri ve personeli filtreleyebilir, rol atayabilir veya hesapları pasifleştirebilirsiniz.\n" +
                "• Raporlar ekranında günlük/haftalık/aylık gelir özetlerini, en çok kiralanan araç ve kategorileri ile geciken iadeleri takip edebilirsiniz.";
        }
    }

    private void BtnKapat_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    public static async Task GosterAsync(Rol rol)
    {
        var lifetime = Application.Current?.ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime;
        var anaPencere = lifetime?.MainWindow;

        if (anaPencere is null)
            return;

        var pencere = new YardimPenceresi(rol);
        await pencere.ShowDialog(anaPencere);
    }
}
