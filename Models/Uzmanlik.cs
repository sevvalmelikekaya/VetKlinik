using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık")]
    public string Ad { get; set; } = string.Empty;

    public List<Veteriner> Veterinerler { get; set; } = new();
}