using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üye (hayvan sahibi) kendi hayvanlarını yönetir.
// ÖNEMLİ: Her sorgu SahipId ile filtrelenir. Adres çubuğunda id değiştirilse bile
// başka üyenin hayvanı bulunamaz (404 döner).
[Authorize(Roles = SeedData.UyeRol)]
public class EvcilHayvanController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksimumBoyut = 2 * 1024 * 1024; // 2 MB

    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _ortam;

    public EvcilHayvanController(ApplicationDbContext context, IWebHostEnvironment ortam)
    {
        _context = context;
        _ortam = ortam;
    }

    // Giriş yapan kullanıcının Id'si
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Fotoğraflar wwwroot dışında saklanır; sadece sahibi görebilsin diye controller üzerinden verilir
    private string FotografKlasoru => Path.Combine(_ortam.ContentRootPath, "Yuklemeler", "hayvanlar");

    // Sadece bu kullanıcının hayvanları
    private IQueryable<EvcilHayvan> Hayvanlarim()
    {
        var id = KullaniciId;
        return _context.EvcilHayvanlar.Where(h => h.SahipId == id);
    }

    // READ: Hayvanlarım
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await Hayvanlarim()
            .Include(h => h.AsiKayitlari)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    // READ: Detay (aşılar ve randevu geçmişi)
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await Hayvanlarim()
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null) return NotFound(); // yoksa ya da başkasınınsa
        return View(hayvan);
    }

    // CREATE: Boş form
    public IActionResult Ekle()
    {
        var model = new EvcilHayvanFormViewModel
        {
            DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1))
        };
        return View("Form", model);
    }

    // CREATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        FormuKontrolEt(model);
        if (!ModelState.IsValid) return View("Form", model);

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            SahipId = KullaniciId // sahibi her zaman giriş yapan kullanıcı
        };

        if (model.Fotograf != null)
            hayvan.FotografYolu = await FotografKaydet(model.Fotograf);

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: Dolu form
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await Hayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotograf = hayvan.FotografYolu
        };
        return View("Form", model);
    }

    // UPDATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var hayvan = await Hayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        FormuKontrolEt(model);
        if (!ModelState.IsValid)
        {
            model.MevcutFotograf = hayvan.FotografYolu;
            return View("Form", model);
        }

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        if (model.Fotograf != null)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydet(model.Fotograf);
        }

        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    // DELETE: Onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await Hayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    // DELETE: Sil (aşı kayıtları da birlikte silinir)
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await Hayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = $"{hayvan.Ad} için randevu geçmişi olduğu için silinemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        FotografSil(hayvan.FotografYolu);
        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Fotoğrafı göster (sadece sahibi görebilir)
    public async Task<IActionResult> Fotograf(int id)
    {
        var hayvan = await Hayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan?.FotografYolu == null) return NotFound();

        var yol = Path.Combine(FotografKlasoru, Path.GetFileName(hayvan.FotografYolu));
        if (!System.IO.File.Exists(yol)) return NotFound();

        var icerikTuru = Path.GetExtension(yol) switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
        return PhysicalFile(yol, icerikTuru);
    }

    // ---------------- Yardımcı metotlar ----------------

    private void FormuKontrolEt(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (model.Fotograf != null)
        {
            var uzanti = Path.GetExtension(model.Fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError(nameof(model.Fotograf), "Sadece JPG, PNG veya WEBP yükleyebilirsiniz.");
            if (model.Fotograf.Length > MaksimumBoyut)
                ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
        }
    }

    private async Task<string> FotografKaydet(IFormFile dosya)
    {
        Directory.CreateDirectory(FotografKlasoru);
        // Dosya adını biz veriyoruz (kullanıcının verdiği ada güvenmiyoruz)
        var ad = $"{Guid.NewGuid()}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using var akis = System.IO.File.Create(Path.Combine(FotografKlasoru, ad));
        await dosya.CopyToAsync(akis);
        return ad;
    }

    private void FotografSil(string? ad)
    {
        if (string.IsNullOrEmpty(ad)) return;
        var yol = Path.Combine(FotografKlasoru, Path.GetFileName(ad));
        if (System.IO.File.Exists(yol)) System.IO.File.Delete(yol);
    }
}
