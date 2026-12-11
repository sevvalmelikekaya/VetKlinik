using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// REST API: Raporlar (sadece Admin)
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = SeedData.AdminRol)]
public class RaporlarController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public RaporlarController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET /api/raporlar/hizmetler
    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve ciro (ciro = tamamlanan randevuların ücreti).
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu(
        [FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return BadRequest(new { hata = "Bitiş tarihi başlangıç tarihinden önce olamaz." }); // 400

        // 1) Veritabanında filtrele (LINQ -> SQL)
        IQueryable<Randevu> sorgu = _context.Randevular
            .Include(r => r.Hizmet)
            .Where(r => r.Durum != RandevuDurum.IptalEdildi && r.Durum != RandevuDurum.Reddedildi);

        if (baslangic != null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis != null)
        {
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < bit);
        }

        var randevular = await sorgu.ToListAsync();

        // 2) Hizmete göre grupla, say ve topla (LINQ GroupBy)
        var rapor = randevular
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporDto(
                Hizmet: g.Key,
                RandevuSayisi: g.Count(),
                TamamlananSayisi: g.Count(r => r.Durum == RandevuDurum.Tamamlandi),
                Ciro: g.Where(r => r.Durum == RandevuDurum.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(x => x.Ciro)
            .ThenBy(x => x.Hizmet)
            .ToList();

        return Ok(rapor); // 200
    }
}
