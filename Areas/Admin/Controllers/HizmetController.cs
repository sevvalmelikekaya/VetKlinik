using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRol)]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetController(ApplicationDbContext context)
    {
        _context = context;
    }

    // READ: Listele (hangi kliniğe ait olduğuyla birlikte)
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .Include(h => h.Klinik)
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // CREATE: Boş form
    public async Task<IActionResult> Ekle()
    {
        await KlinikListesiHazirla();
        return View("Form", new Hizmet { SureDakika = 30 });
    }

    // CREATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Hizmet hizmet)
    {
        await KlinikKontrolEt(hizmet);
        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla(hizmet.KlinikId);
            return View("Form", hizmet);
        }

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: Dolu form
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        await KlinikListesiHazirla(hizmet.KlinikId);
        return View("Form", hizmet);
    }

    // UPDATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id) return BadRequest();

        await KlinikKontrolEt(hizmet);
        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla(hizmet.KlinikId);
            return View("Form", hizmet);
        }

        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: Onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _context.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    // DELETE: Sil
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        // Bu hizmetle alınmış randevu varsa silme (geçmiş kayıtlar ve ciro raporu bozulmasın)
        if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"{hizmet.Ad} hizmetine ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki açılır klinik listesi
    private async Task KlinikListesiHazirla(int? seciliId = null)
    {
        var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliId);
    }

    // Seçilen klinik gerçekten var mı? (sunucu tarafı kontrol)
    private async Task KlinikKontrolEt(Hizmet hizmet)
    {
        if (!await _context.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");
    }
}