using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Veterinerin kendi randevularını yönettiği panel.
// Onay/ret/tamamlama ve muayene notu kuralları RandevuService'te.
[Authorize(Roles = SeedData.VeterinerRol)]
public class VeterinerPanelController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuService _randevuService;

    public VeterinerPanelController(ApplicationDbContext context, RandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Randevularım (isteğe bağlı durum filtresiyle)
    public async Task<IActionResult> Index(RandevuDurum? durum)
    {
        var kullaniciId = KullaniciId;
        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);

        ViewBag.HekimAdi = veteriner?.AdSoyad;
        ViewBag.Durum = durum;

        if (veteriner == null)
            return View(new List<Randevu>()); // hesaba bağlı hekim kaydı yok

        IQueryable<Randevu> sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == veteriner.Id); // sadece kendi randevuları

        if (durum != null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        // Önce bekleyenler, sonra tarihe göre
        var randevular = await sorgu
            .OrderBy(r => r.Durum != RandevuDurum.Bekliyor)
            .ThenBy(r => r.Baslangic)
            .ToListAsync();

        return View(randevular);
    }

    // Onayla / Reddet / Tamamla
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurum yeniDurum)
    {
        var sonuc = await _randevuService.DurumDegistirAsync(id, yeniDurum, KullaniciId, adminMi: false);

        if (sonuc.Basarili)
            TempData["Mesaj"] = $"Randevu \"{Gorunum.DurumAdi(yeniDurum)}\" olarak güncellendi.";
        else
            TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index));
    }

    // Muayene notu formu
    public async Task<IActionResult> Not(int id)
    {
        var kullaniciId = KullaniciId;
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == kullaniciId);

        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Not(int id, string? muayeneNotu)
    {
        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu, KullaniciId, adminMi: false);

        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Not), new { id });
        }

        TempData["Mesaj"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}
