using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin: tüm randevuları görür, filtreler, onaylar/reddeder, siler.
[Area("Admin")]
[Authorize(Roles = SeedData.AdminRol)]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuService _randevuService;

    public RandevuController(ApplicationDbContext context, RandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    // READ: Listele + filtrele (durum, veteriner, gün)
    public async Task<IActionResult> Index(RandevuDurum? durum, int? veterinerId, DateOnly? tarih)
    {
        IQueryable<Randevu> sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        if (durum != null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        if (veterinerId != null)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);

        if (tarih != null)
        {
            var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
            var gunSonu = gunBasi.AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic >= gunBasi && r.Baslangic < gunSonu);
        }

        var randevular = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();

        ViewBag.Veterinerler = new SelectList(
            await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(), "Id", "AdSoyad", veterinerId);
        ViewBag.Durum = durum;
        ViewBag.Tarih = tarih;

        return View(randevular);
    }

    // UPDATE: Onayla / Reddet / Tamamla / İptal (admin her randevuyu değiştirebilir)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurum yeniDurum)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var sonuc = await _randevuService.DurumDegistirAsync(id, yeniDurum, kullaniciId, adminMi: true);

        if (sonuc.Basarili)
            TempData["Mesaj"] = $"Randevu \"{Gorunum.DurumAdi(yeniDurum)}\" olarak güncellendi.";
        else
            TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index));
    }

    // DELETE: Onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }
}
