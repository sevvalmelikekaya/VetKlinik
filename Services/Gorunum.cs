using VetKlinik.Models;

namespace VetKlinik.Services;

// Sayfalarda kullanılan küçük gösterim yardımcıları
public static class Gorunum
{
    // Randevu durumunun Türkçe adı
    public static string DurumAdi(RandevuDurum durum) => durum switch
    {
        RandevuDurum.Bekliyor => "Bekliyor",
        RandevuDurum.Onaylandi => "Onaylandı",
        RandevuDurum.Reddedildi => "Reddedildi",
        RandevuDurum.Tamamlandi => "Tamamlandı",
        RandevuDurum.IptalEdildi => "İptal Edildi",
        _ => durum.ToString()
    };

    // Randevu durumunun Bootstrap rozet rengi
    public static string DurumRengi(RandevuDurum durum) => durum switch
    {
        RandevuDurum.Bekliyor => "bg-warning text-dark",
        RandevuDurum.Onaylandi => "bg-success",
        RandevuDurum.Reddedildi => "bg-danger",
        RandevuDurum.Tamamlandi => "bg-secondary",
        _ => "bg-light text-dark border"
    };

    // Doğum tarihinden "2 yaş" veya "8 aylık" gibi yaş metni
    public static string Yas(DateOnly dogum)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        int ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month;
        if (bugun.Day < dogum.Day) ay--;
        if (ay < 0) ay = 0;
        return ay >= 12 ? $"{ay / 12} yaş" : $"{ay} aylık";
    }
}
