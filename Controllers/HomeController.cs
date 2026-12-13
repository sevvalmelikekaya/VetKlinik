using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Ana sayfa: sayılar, hizmetler ve hekimler veritabanından canlı gelir
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler.ToListAsync();

        var model = new AnaSayfaViewModel
        {
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            HizmetSayisi = hizmetler.Count,
            Klinik = await _context.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync(),
            // SQLite ondalık sayıya göre sıralamayı desteklemediği için sıralama bellekte yapılır
            Hizmetler = hizmetler.OrderBy(h => h.Ucret).ToList(),
            Veterinerler = await _context.Veterinerler
                .Include(v => v.Uzmanliklar)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync()
        };

        return View(model);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
