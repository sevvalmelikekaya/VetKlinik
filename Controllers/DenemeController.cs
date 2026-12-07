using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// GEÇİCİ: Servisi denemek için. Randevu sayfaları yapılınca silinecek.
public class DenemeController : Controller
{
    private readonly RandevuService _randevuService;
    private readonly ApplicationDbContext _context;

    // Türkçe karakterler düzgün görünsün diye
    private static readonly JsonSerializerOptions JsonAyar = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true
    };

    public DenemeController(RandevuService randevuService, ApplicationDbContext context)
    {
        _randevuService = randevuService;
        _context = context;
    }

    // /Deneme/Liste -> hizmetlerin ve hekimlerin Id'lerini gösterir
    public async Task<IActionResult> Liste()
    {
        var hizmetler = await _context.Hizmetler
            .Select(h => new { h.Id, h.Ad, h.SureDakika }).ToListAsync();
        var veterinerler = await _context.Veterinerler
            .Select(v => new { v.Id, v.AdSoyad }).ToListAsync();

        return Json(new { hizmetler, veterinerler }, JsonAyar);
    }

    // /Deneme/UygunSaatler?hizmetId=1&tarih=2026-12-08
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
        var sonuc = saatler.Select(s => new
        {
            Hekim = s.VeterinerAdi,
            Saat = $"{s.Baslangic:HH:mm} - {s.Bitis:HH:mm}"
        });
        return Json(sonuc, JsonAyar);
    }

    // /Deneme/Kontrol?veterinerId=1&hizmetId=1&tarih=2026-12-08T16:45
    public async Task<IActionResult> Kontrol(int veterinerId, int hizmetId, DateTime tarih)
    {
        var hata = await _randevuService.UygunlukKontrolAsync(veterinerId, hizmetId, tarih);
        return Json(new { uygun = hata == null, neden = hata ?? "Randevu alınabilir." }, JsonAyar);
    }
}