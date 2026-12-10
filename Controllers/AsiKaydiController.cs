using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Üye, kendi hayvanlarının aşı kayıtlarını yönetir.
// Her işlemde aşının ait olduğu hayvanın sahibi kontrol edilir.
[Authorize(Roles = SeedData.UyeRol)]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _context;

    public AsiKaydiController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Bu kullanıcının hayvanı mı?
    private Task<EvcilHayvan?> HayvanimiBul(int hayvanId)
    {
        var id = KullaniciId;
        return _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == id);
    }

    // Bu kullanıcının hayvanına ait bir aşı kaydı mı?
    private Task<AsiKaydi?> AsimiBul(int asiId)
    {
        var id = KullaniciId;
        return _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvan!.SahipId == id);
    }

    // CREATE: /AsiKaydi/Ekle?evcilHayvanId=1
    public async Task<IActionResult> Ekle(int evcilHayvanId)
    {
        var hayvan = await HayvanimiBul(evcilHayvanId);
        if (hayvan == null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        var asi = new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
        };
        return View("Form", asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydi asi)
    {
        var hayvan = await HayvanimiBul(asi.EvcilHayvanId);
        if (hayvan == null) return NotFound();

        TarihleriKontrolEt(asi);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View("Form", asi);
        }

        asi.Id = 0; // yeni kayıt
        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{asi.AsiAdi} kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvan.Id });
    }

    // UPDATE
    public async Task<IActionResult> Duzenle(int id)
    {
        var asi = await AsimiBul(id);
        if (asi == null) return NotFound();

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View("Form", asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydi asi)
    {
        if (id != asi.Id) return BadRequest();

        var mevcut = await AsimiBul(id);
        if (mevcut == null) return NotFound();

        TarihleriKontrolEt(asi);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = mevcut.EvcilHayvan!.Ad;
            return View("Form", asi);
        }

        // Hangi hayvana ait olduğu değiştirilemez, sadece aşı bilgileri güncellenir
        mevcut.AsiAdi = asi.AsiAdi;
        mevcut.YapilmaTarihi = asi.YapilmaTarihi;
        mevcut.SonrakiDozTarihi = asi.SonrakiDozTarihi;
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{mevcut.AsiAdi} kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
    }

    // DELETE
    public async Task<IActionResult> Sil(int id)
    {
        var asi = await AsimiBul(id);
        if (asi == null) return NotFound();
        return View(asi);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var asi = await AsimiBul(id);
        if (asi == null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{asi.AsiAdi} kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
    }

    private void TarihleriKontrolEt(AsiKaydi asi)
    {
        if (asi.SonrakiDozTarihi != null && asi.SonrakiDozTarihi <= asi.YapilmaTarihi)
            ModelState.AddModelError(nameof(asi.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
    }
}
