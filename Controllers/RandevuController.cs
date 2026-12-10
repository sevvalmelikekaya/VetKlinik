using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üyenin randevu alma ve kendi randevularını görme sayfaları.
// Kurallar (müsaitlik, çakışma) burada değil, RandevuService'te.
[Authorize(Roles = SeedData.UyeRol)]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuService _randevuService;

    public RandevuController(ApplicationDbContext context, RandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Randevularım
    public async Task<IActionResult> Index()
    {
        var id = KullaniciId;
        var randevular = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan!.SahipId == id)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(randevular);
    }

    // Randevu alma formu
    public async Task<IActionResult> Al(int? evcilHayvanId)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            Saat = new TimeOnly(10, 0)
        };

        bool hayvanVar = await ListeleriHazirla(model);
        if (!hayvanVar)
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Ekle", "EvcilHayvan");
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var baslangic = model.Tarih.ToDateTime(model.Saat);

            // Bütün kontroller serviste: müsaitlik, çakışma, hayvanın sahibi...
            var sonuc = await _randevuService.RandevuOlusturAsync(
                model.EvcilHayvanId, model.VeterinerId, model.HizmetId, baslangic, KullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu talebiniz alındı. Klinik onayladığında durumu \"Onaylandı\" olarak görünecek.";
                return RedirectToAction(nameof(Index));
            }

            // Uygun değilse servis nedenini söylüyor: kullanıcıyı uyar
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await ListeleriHazirla(model);
        return View(model);
    }

    // Sayfadaki JavaScript'in çağırdığı adres: seçilen gün ve hizmet için boş saatler (JSON)
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
        return Json(saatler.Select(s => new
        {
            veterinerId = s.VeterinerId,
            veterinerAdi = s.VeterinerAdi,
            saat = s.Baslangic.ToString("HH:mm"),
            bitis = s.Bitis.ToString("HH:mm")
        }));
    }

    // Üyenin kendi randevusunu iptal etmesi
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.UyeIptalAsync(id, KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Randevu iptal edildi.";
        else
            TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index));
    }

    // Formdaki açılır listeler. Kullanıcının hiç hayvanı yoksa false döner.
    private async Task<bool> ListeleriHazirla(RandevuAlViewModel model)
    {
        var id = KullaniciId;

        var hayvanlar = await _context.EvcilHayvanlar
            .Where(h => h.SahipId == id)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", model.EvcilHayvanId);

        var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} ₺)" }),
            "Id", "Ad", model.HizmetId);

        var veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad", model.VeterinerId);

        return hayvanlar.Count > 0;
    }
}
