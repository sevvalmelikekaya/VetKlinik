using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Telefon { get; set; }

    // Veterinerin sisteme giriş yaptığı kullanıcı hesabının Id'si
    public string? KullaniciId { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public List<Uzmanlik> Uzmanliklar { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Musaitlik> Musaitlikler { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}