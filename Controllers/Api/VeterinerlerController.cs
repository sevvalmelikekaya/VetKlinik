using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: Veteriner hekimler
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuService _randevuService;

    public VeterinerlerController(ApplicationDbContext context, RandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    // GET /api/veterinerler
    // GET /api/veterinerler?uzmanlik=Cerrahi
    // GET /api/veterinerler?hizmetId=2
    // Tüm hekimleri listeler; isteğe bağlı olarak uzmanlığa veya verdiği hizmete göre LINQ ile filtreler.
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        IQueryable<Veteriner> sorgu = _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler);

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));

        if (hizmetId != null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return Ok(veterinerler.Select(VeterinerDto.Olustur).ToList()); // 200
    }

    // GET /api/veterinerler/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound(new { hata = "Veteriner bulunamadı." }); // 404

        return Ok(VeterinerDto.Olustur(veteriner)); // 200
    }

    // GET /api/veterinerler/uygun?hizmetId=2&tarih=2026-12-15
    // Belirli bir tarihte, seçilen hizmet için uygun hekim ve saatleri getirir.
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunHekimler([FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { hata = "Hizmet bulunamadı." }); // 404

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { hata = "Geçerli bir tarih giriniz (bugün veya sonrası)." }); // 400

        // İş kuralı serviste: MVC sayfası ve MCP aracı da aynı metodu kullanıyor
        var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);

        return Ok(saatler
            .Select(s => new UygunSaatDto(s.VeterinerId, s.VeterinerAdi, s.Baslangic, s.Bitis))
            .ToList()); // 200
    }
}
