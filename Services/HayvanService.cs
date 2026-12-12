using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Evcil hayvanla ilgili ortak işler. REST API ve MCP araçları bunu kullanır.
public class HayvanService
{
    private readonly ApplicationDbContext _context;

    public HayvanService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Kullanıcının hayvanları (sadece kendi hayvanları)
    public async Task<List<EvcilHayvan>> HayvanlariListeleAsync(string kullaniciId)
    {
        return await _context.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    // Kullanıcının hayvanını adıyla bulur ("pamuk" = "Pamuk"). Türkçe harfler için
    // karşılaştırma bellekte, Türkçe kültürle yapılır (Ç, Ş, İ gibi harfler doğru eşleşsin).
    public async Task<EvcilHayvan?> HayvanBulAsync(string kullaniciId, string? hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi)) return null;

        var ad = hayvanAdi.Trim();
        var hayvanlar = await HayvanlariListeleAsync(kullaniciId);
        return hayvanlar.FirstOrDefault(h => string.Equals(h.Ad, ad, StringComparison.CurrentCultureIgnoreCase));
    }

    // Kullanıcının hayvanının geçmiş ve yaklaşan aşıları.
    // Hayvan Id ile ya da adıyla aranabilir. Bulunamazsa ya da başkasınınsa null döner.
    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(string kullaniciId, int? hayvanId = null, string? hayvanAdi = null)
    {
        EvcilHayvan? hayvan;

        if (hayvanId != null)
            hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);
        else if (!string.IsNullOrWhiteSpace(hayvanAdi))
            hayvan = await HayvanBulAsync(kullaniciId, hayvanAdi);
        else
            return null;

        if (hayvan == null) return null;

        var asilar = await _context.AsiKayitlari
            .Where(a => a.EvcilHayvanId == hayvan.Id)
            .ToListAsync();

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmis = asilar
            .OrderByDescending(a => a.YapilmaTarihi)
            .Select(AsiDto.Olustur)
            .ToList();

        var yaklasan = asilar
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(AsiDto.Olustur)
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }
}
