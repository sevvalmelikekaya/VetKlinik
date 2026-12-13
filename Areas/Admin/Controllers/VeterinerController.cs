using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRol)]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    // Formda günler Pazartesi'den başlasın
    private static readonly DayOfWeek[] HaftaGunleri =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public VeterinerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // READ: Listele
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        // Hekimlerin giriş e-postalarını tek sorguda al
        var kullaniciIdleri = veterinerler.Where(v => v.KullaniciId != null).Select(v => v.KullaniciId!).ToList();
        ViewBag.Emailler = await _context.Users
            .Where(u => kullaniciIdleri.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email);

        return View(veterinerler);
    }

    // CREATE: Boş form (hafta içi 09-17 işaretli gelir)
    public async Task<IActionResult> Ekle()
    {
        var model = new VeterinerFormViewModel
        {
            Gunler = HaftaGunleri.Select(g => new GunSaatiViewModel
            {
                Gun = g,
                Calisiyor = g != DayOfWeek.Saturday && g != DayOfWeek.Sunday
            }).ToList()
        };

        await ListeleriHazirla(model.KlinikId);
        return View("Form", model);
    }

    // CREATE: Kaydet (hesap + veteriner kaydı)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni veteriner için şifre zorunludur.");

        if (await _userManager.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");

        await FormuKontrolEt(model);

        if (!ModelState.IsValid)
        {
            await ListeleriHazirla(model.KlinikId);
            return View("Form", model);
        }

        // 1) Giriş hesabını oluştur ve Veteriner rolünü ver
        var kullanici = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await ListeleriHazirla(model.KlinikId);
            return View("Form", model);
        }
        await _userManager.AddToRoleAsync(kullanici, SeedData.VeterinerRol);

        // 2) Veteriner kaydı
        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            Telefon = model.Telefon,
            KlinikId = model.KlinikId,
            KullaniciId = kullanici.Id
        };
        await SecimleriUygula(veteriner, model);

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{veteriner.AdSoyad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: Dolu form
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var kullanici = veteriner.KullaniciId == null ? null : await _userManager.FindByIdAsync(veteriner.KullaniciId);

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            Telefon = veteriner.Telefon,
            KlinikId = veteriner.KlinikId,
            Email = kullanici?.Email ?? string.Empty,
            SeciliUzmanliklar = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetler = veteriner.Hizmetler.Select(h => h.Id).ToList(),
            Gunler = HaftaGunleri.Select(g =>
            {
                var m = veteriner.Musaitlikler.FirstOrDefault(x => x.Gun == g);
                return new GunSaatiViewModel
                {
                    Gun = g,
                    Calisiyor = m != null,
                    Baslangic = m?.Baslangic ?? new TimeOnly(9, 0),
                    Bitis = m?.Bitis ?? new TimeOnly(17, 0)
                };
            }).ToList()
        };

        await ListeleriHazirla(model.KlinikId);
        return View("Form", model);
    }

    // UPDATE: Kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        await FormuKontrolEt(model);

        // Giriş hesabı ve e-posta değişikliği kontrolü
        var hesap = veteriner.KullaniciId == null ? null : await _userManager.FindByIdAsync(veteriner.KullaniciId);
        bool epostaDegisti = hesap != null &&
            !string.Equals(hesap.Email, model.Email, StringComparison.OrdinalIgnoreCase);

        if (epostaDegisti)
        {
            var baskasi = await _userManager.FindByEmailAsync(model.Email);
            if (baskasi != null && baskasi.Id != hesap!.Id)
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı başka bir kullanıcı var.");
        }

        if (!ModelState.IsValid)
        {
            await ListeleriHazirla(model.KlinikId);
            return View("Form", model);
        }

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.Telefon = model.Telefon;
        veteriner.KlinikId = model.KlinikId;

        // Eski seçimleri ve çalışma saatlerini temizle, yenilerini uygula
        veteriner.Uzmanliklar.Clear();
        veteriner.Hizmetler.Clear();
        _context.Musaitlikler.RemoveRange(veteriner.Musaitlikler);
        await SecimleriUygula(veteriner, model);

        await _context.SaveChangesAsync();

        if (hesap != null)
        {
            // E-posta değiştiyse giriş adını da değiştir (hekim yeni e-postayla giriş yapar)
            if (epostaDegisti)
            {
                await _userManager.SetEmailAsync(hesap, model.Email);
                await _userManager.SetUserNameAsync(hesap, model.Email);
                hesap.EmailConfirmed = true;
                await _userManager.UpdateAsync(hesap);
            }

            // Şifre alanı doluysa şifreyi değiştir
            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(hesap);
                await _userManager.ResetPasswordAsync(hesap, token, model.Sifre);
            }
        }

        TempData["Mesaj"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: Onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _context.Veterinerler.Include(v => v.Klinik).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    // DELETE: Sil (veteriner + giriş hesabı)
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} adına randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = veteriner.KullaniciId;

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        // Giriş hesabını da sil
        if (kullaniciId != null)
        {
            var kullanici = await _userManager.FindByIdAsync(kullaniciId);
            if (kullanici != null) await _userManager.DeleteAsync(kullanici);
        }

        TempData["Mesaj"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Yardımcı metotlar ----------------

    // Formdaki seçimleri (uzmanlık, hizmet, çalışma saatleri) veterinere uygula
    private async Task SecimleriUygula(Veteriner veteriner, VeterinerFormViewModel model)
    {
        var uzmanliklar = await _context.Uzmanliklar.Where(u => model.SeciliUzmanliklar.Contains(u.Id)).ToListAsync();
        var hizmetler = await _context.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync();

        veteriner.Uzmanliklar.AddRange(uzmanliklar);
        veteriner.Hizmetler.AddRange(hizmetler);

        foreach (var g in model.Gunler.Where(g => g.Calisiyor))
        {
            veteriner.Musaitlikler.Add(new Musaitlik { Gun = g.Gun, Baslangic = g.Baslangic, Bitis = g.Bitis });
        }
    }

    // Sunucu tarafı ek kontroller
    private async Task FormuKontrolEt(VeterinerFormViewModel model)
    {
        if (!await _context.Klinikler.AnyAsync(k => k.Id == model.KlinikId))
            ModelState.AddModelError(nameof(model.KlinikId), "Geçerli bir klinik seçiniz.");

        foreach (var g in model.Gunler.Where(g => g.Calisiyor && g.Bitis <= g.Baslangic))
            ModelState.AddModelError(string.Empty, $"{g.GunAdi}: bitiş saati başlangıçtan sonra olmalıdır.");
    }

    // Formdaki klinik listesi, uzmanlık ve hizmet onay kutuları
    private async Task ListeleriHazirla(int seciliKlinikId)
    {
        ViewBag.Klinikler = new SelectList(await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", seciliKlinikId);
        ViewBag.Uzmanliklar = await _context.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();
    }
}
