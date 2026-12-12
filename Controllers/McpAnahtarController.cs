using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Mcp;

namespace VetKlinik.Controllers;

// Üyenin kendi MCP anahtarını oluşturduğu / yenilediği / sildiği sayfa
[Authorize(Roles = SeedData.UyeRol)]
public class McpAnahtarController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;

    public McpAnahtarController(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        var claims = await _userManager.GetClaimsAsync(kullanici);
        ViewBag.AnahtarVar = claims.Any(c => c.Type == McpAnahtarYardimcisi.ClaimTuru);
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    // Yeni anahtar üret (varsa eskisi geçersiz olur)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        await EskiAnahtarlariSil(kullanici);

        var anahtar = McpAnahtarYardimcisi.YeniAnahtarUret();
        await _userManager.AddClaimAsync(kullanici, new Claim(McpAnahtarYardimcisi.ClaimTuru, McpAnahtarYardimcisi.Ozet(anahtar)));

        // Anahtarın kendisi sadece bir kez gösterilir, hiçbir yerde saklanmaz
        TempData["YeniAnahtar"] = anahtar;
        return RedirectToAction(nameof(Index));
    }

    // Anahtarı iptal et
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        await EskiAnahtarlariSil(kullanici);
        TempData["Mesaj"] = "MCP anahtarınız iptal edildi. Bu anahtarla artık bağlanılamaz.";
        return RedirectToAction(nameof(Index));
    }

    private async Task EskiAnahtarlariSil(IdentityUser kullanici)
    {
        var eskiler = (await _userManager.GetClaimsAsync(kullanici))
            .Where(c => c.Type == McpAnahtarYardimcisi.ClaimTuru)
            .ToList();

        if (eskiler.Count > 0)
            await _userManager.RemoveClaimsAsync(kullanici, eskiler);
    }
}
