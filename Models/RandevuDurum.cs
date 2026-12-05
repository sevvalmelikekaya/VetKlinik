using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum RandevuDurum
{
    Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,
    [Display(Name = "İptal Edildi")] IptalEdildi = 4
}