using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRol)]   // Sadece Admin girebilir
public class PanelController : Controller
{
    private readonly ApplicationDbContext _context;

    public PanelController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.KlinikSayisi = await _context.Klinikler.CountAsync();
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
        ViewBag.BekleyenRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurum.Bekliyor);
        return View();
    }
}