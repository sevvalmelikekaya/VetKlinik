using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: Randevular
[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuService _randevuService;

    public RandevularController(ApplicationDbContext context, RandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /api/randevular/5
    // Admin her randevuyu; üye kendi hayvanının, veteriner kendi randevusunu görebilir.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

        var kullaniciId = KullaniciId;
        bool yetkili = randevu != null &&
            (User.IsInRole(SeedData.AdminRol) ||
             randevu.EvcilHayvan?.SahipId == kullaniciId ||
             randevu.Veteriner?.KullaniciId == kullaniciId);

        // Yetkisi yoksa randevunun var olduğunu bile söylemiyoruz
        if (!yetkili)
            return NotFound(new { hata = "Randevu bulunamadı." }); // 404

        return Ok(RandevuDto.Olustur(randevu!)); // 200
    }

    // POST /api/randevular
    // Gövde: { "evcilHayvanId": 1, "hizmetId": 2, "veterinerId": 1, "baslangic": "2026-12-15T10:00" }
    // "Bekliyor" durumunda randevu oluşturur. Uygun değilse 400 ve nedenini döner.
    [HttpPost]
    [Authorize(Roles = SeedData.UyeRol)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        // [ApiController] eksik/hatalı alanlarda otomatik 400 döner
        var sonuc = await _randevuService.RandevuOlusturAsync(
            dto.EvcilHayvanId, dto.VeterinerId, dto.HizmetId, dto.Baslangic!.Value, KullaniciId);

        if (!sonuc.Basarili)
            return BadRequest(new { hata = sonuc.Hata }); // 400 + neden

        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstAsync(r => r.Id == sonuc.Randevu!.Id);

        // 201 Created + Location: /api/randevular/{id}
        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, RandevuDto.Olustur(randevu));
    }
}
