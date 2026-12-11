using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin rapor sayfası. Sayfa verileri JavaScript ile REST API'den (/api/...) çeker.
[Area("Admin")]
[Authorize(Roles = SeedData.AdminRol)]
public class RaporController : Controller
{
    private readonly ApplicationDbContext _context;

    public RaporController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Hizmetler = new SelectList(await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad");
        return View();
    }
}
