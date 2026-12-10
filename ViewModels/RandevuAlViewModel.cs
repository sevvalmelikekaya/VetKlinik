using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

// Randevu alma formu
public class RandevuAlViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Display(Name = "Tarih")]
    public DateOnly Tarih { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Display(Name = "Saat")]
    public TimeOnly Saat { get; set; }
}
