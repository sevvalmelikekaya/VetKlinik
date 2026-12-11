using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Evcil hayvanla ilgili ortak işler. REST API ve MCP aracı (asi_takvimi) bunu kullanır.
public class HayvanService
{
    private readonly ApplicationDbContext _context;

    public HayvanService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Kullanıcının hayvanının geçmiş ve yaklaşan aşıları.
    // Hayvan Id ile ya da adıyla ("Pamuk") aranabilir. Bulunamazsa ya da başkasınınsa null döner.
    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(string kullaniciId, int? hayvanId = null, string? hayvanAdi = null)
    {
        IQueryable<EvcilHayvan> sorgu = _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .Where(h => h.SahipId == kullaniciId); // sadece kendi hayvanları

        if (hayvanId != null)
        {
            sorgu = sorgu.Where(h => h.Id == hayvanId);
        }
        else if (!string.IsNullOrWhiteSpace(hayvanAdi))
        {
            var ad = hayvanAdi.Trim().ToLower();
            sorgu = sorgu.Where(h => h.Ad.ToLower() == ad);
        }
        else
        {
            return null;
        }

        var hayvan = await sorgu.FirstOrDefaultAsync();
        if (hayvan == null) return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapilmaTarihi)
            .Select(AsiDto.Olustur)
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(AsiDto.Olustur)
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }
}
