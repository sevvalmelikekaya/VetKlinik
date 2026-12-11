using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// REST API: Üyenin evcil hayvanları
[ApiController]
[Route("api/hayvanlar")]
[Authorize(Roles = SeedData.UyeRol)] // giriş yoksa 401, üye değilse 403
public class HayvanlarController : ControllerBase
{
    private readonly HayvanService _hayvanService;

    public HayvanlarController(HayvanService hayvanService)
    {
        _hayvanService = hayvanService;
    }

    // GET /api/hayvanlar/1/asilar
    // Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirir (sadece sahibi görebilir).
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var takvim = await _hayvanService.AsiTakvimiAsync(kullaniciId, hayvanId: id);

        if (takvim == null)
            return NotFound(new { hata = "Evcil hayvan bulunamadı." }); // 404 (başkasınınsa da)

        return Ok(takvim); // 200
    }
}
