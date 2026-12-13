using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Ana sayfada gösterilen canlı bilgiler (veritabanından)
public class AnaSayfaViewModel
{
    public int VeterinerSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}
