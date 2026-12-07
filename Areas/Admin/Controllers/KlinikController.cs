using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRol)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // READ: Listele
    public async Task<IActionResult> Index()
    {
        var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
        return View(klinikler);
    }

    // CREATE: Boş form
    public IActionResult Ekle()
    {
        var klinik = new Klinik { AcilisSaati = new TimeOnly(9, 0), KapanisSaati = new TimeOnly(18, 0) };
        return View("Form", klinik);
    }

    // CREATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Klinik klinik)
    {
        SaatleriKontrolEt(klinik);
        if (!ModelState.IsValid) return View("Form", klinik);

        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{klinik.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: Dolu form
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View("Form", klinik);
    }

    // UPDATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Klinik klinik)
    {
        if (id != klinik.Id) return BadRequest();

        SaatleriKontrolEt(klinik);
        if (!ModelState.IsValid) return View("Form", klinik);

        _context.Klinikler.Update(klinik);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{klinik.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: Onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    // DELETE: Sil
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();

        // Kliniğe bağlı hekim veya hizmet varsa silme
        bool bagliKayitVar = await _context.Veterinerler.AnyAsync(v => v.KlinikId == id)
                          || await _context.Hizmetler.AnyAsync(h => h.KlinikId == id);
        if (bagliKayitVar)
        {
            TempData["Hata"] = $"{klinik.Ad} kliniğine bağlı hekim veya hizmet olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Klinikler.Remove(klinik);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{klinik.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Kapanış saati açılıştan sonra olmalı (sunucu tarafı ek doğrulama)
    private void SaatleriKontrolEt(Klinik klinik)
    {
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
    }
}