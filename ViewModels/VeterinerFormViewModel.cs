using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VetKlinik.ViewModels;

// Veteriner ekleme/düzenleme formu: model + giriş hesabı + seçimler + çalışma saatleri
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Telefon { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    // Eklerken zorunlu, düzenlerken boş bırakılırsa şifre değişmez
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    // Onay kutularında işaretlenenlerin Id'leri
    public List<int> SeciliUzmanliklar { get; set; } = new();
    public List<int> SeciliHizmetler { get; set; } = new();

    // Haftanın 7 günü için çalışma saatleri
    public List<GunSaatiViewModel> Gunler { get; set; } = new();
}

public class GunSaatiViewModel
{
    public DayOfWeek Gun { get; set; }
    public bool Calisiyor { get; set; }
    public TimeOnly Baslangic { get; set; } = new(9, 0);
    public TimeOnly Bitis { get; set; } = new(17, 0);

    // "Pazartesi", "Salı"... (Türkçe gün adı)
    public string GunAdi => CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(Gun);
}
