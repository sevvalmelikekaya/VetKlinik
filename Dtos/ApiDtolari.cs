using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya verdiği veri.
// Entity'leri (veritabanı sınıflarını) doğrudan döndürmüyoruz; çünkü
//  - gereksiz/gizli alanlar (örn. SahipId) dışarı sızmasın,
//  - ilişkiler yüzünden sonsuz döngü (Veteriner -> Hizmet -> Veteriner...) oluşmasın,
//  - veritabanı değişse bile API'nin şekli sabit kalsın.

public record VeterinerDto(int Id, string AdSoyad, string? Klinik, List<string> Uzmanliklar, List<string> Hizmetler)
{
    public static VeterinerDto Olustur(Veteriner v) => new(
        v.Id,
        v.AdSoyad,
        v.Klinik?.Ad,
        v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
        v.Hizmetler.Select(h => h.Ad).OrderBy(a => a).ToList());
}

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

public record AsiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi)
{
    public static AsiDto Olustur(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi);
}

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record HizmetRaporDto(string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record RandevuDto(
    int Id, string EvcilHayvan, string Veteriner, string Hizmet,
    DateTime Baslangic, DateTime Bitis, decimal Ucret, string Durum, string? MuayeneNotu)
{
    public static RandevuDto Olustur(Randevu r) => new(
        r.Id,
        r.EvcilHayvan?.Ad ?? "",
        r.Veteriner?.AdSoyad ?? "",
        r.Hizmet?.Ad ?? "",
        r.Baslangic,
        r.Bitis,
        r.Ucret,
        Gorunum.DurumAdi(r.Durum),
        r.MuayeneNotu);
}

// POST /api/randevular isteğinin gövdesi
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "evcilHayvanId zorunludur.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "hizmetId zorunludur.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "veterinerId zorunludur.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "baslangic zorunludur.")]
    public DateTime? Baslangic { get; set; }
}
