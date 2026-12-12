using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// MCP araçları: Yapay zekâ asistanı (Claude, VS Code vb.) bu metotları "araç" olarak çağırır.
// ÖNEMLİ: İş kuralları burada DEĞİL; MVC sayfaları ve REST API ile aynı servisler
// (RandevuService, HayvanService) kullanılır.
// Her araç, MCP anahtarının sahibi olan kullanıcı adına çalışır ve sadece onun verisini döndürür.
[McpServerToolType]
public class VetKlinikAraclari
{
    private const string YetkisizMesaj = "Yetkisiz erişim: geçerli bir MCP anahtarı gerekli.";

    private readonly RandevuService _randevuService;
    private readonly HayvanService _hayvanService;
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetKlinikAraclari(
        RandevuService randevuService,
        HayvanService hayvanService,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    // MCP anahtarının sahibi olan kullanıcının Id'si
    private string? KullaniciId =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    // ------------------------------------------------------------------
    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte verilen hizmetleri Id, süre ve ücretleriyle listeler. Diğer araçlar için hizmetId bulmakta kullanılır.")]
    public async Task<string> HizmetleriListele()
    {
        if (KullaniciId == null) return YetkisizMesaj;

        var hizmetler = await _context.Hizmetler
            .Include(h => h.Klinik)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        var sb = new StringBuilder("Hizmetler:\n");
        foreach (var h in hizmetler)
            sb.AppendLine($"- {h.Ad} (hizmetId: {h.Id}) - {h.SureDakika} dk, {h.Ucret:N2} TL, {h.Klinik?.Ad}");
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    [McpServerTool(Name = "hayvanlarim")]
    [Description("Kullanıcının kayıtlı evcil hayvanlarını listeler.")]
    public async Task<string> Hayvanlarim()
    {
        var kullaniciId = KullaniciId;
        if (kullaniciId == null) return YetkisizMesaj;

        var hayvanlar = await _hayvanService.HayvanlariListeleAsync(kullaniciId);
        if (hayvanlar.Count == 0) return "Kayıtlı evcil hayvanınız yok.";

        var sb = new StringBuilder("Evcil hayvanlarınız:\n");
        foreach (var h in hayvanlar)
            sb.AppendLine($"- {h.Ad} ({h.Tur}{(h.Irk != null ? ", " + h.Irk : "")}) - doğum: {h.DogumTarihi:dd.MM.yyyy}, {h.Kilo} kg");
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet için belirtilen günde boş olan veteriner hekimleri ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet Id'si (hizmetleri_listele aracından öğrenilebilir)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-15")] string tarih)
    {
        if (KullaniciId == null) return YetkisizMesaj;

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-15";

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return $"{hizmetId} numaralı bir hizmet bulunamadı. hizmetleri_listele aracıyla hizmetleri görebilirsiniz.";

        // Aynı servis: randevu sayfası ve REST API de bunu kullanıyor
        var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, gun);
        if (saatler.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde '{hizmet.Ad}' için boş saat yok.";

        var sb = new StringBuilder($"{gun:dd.MM.yyyy} - {hizmet.Ad} ({hizmet.SureDakika} dk) için boş saatler:\n");
        foreach (var hekim in saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdi }))
        {
            var liste = string.Join(", ", hekim.Select(s => s.Baslangic.ToString("HH:mm")));
            sb.AppendLine($"- {hekim.Key.VeterinerAdi} (veterinerId: {hekim.Key.VeterinerId}): {liste}");
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        var kullaniciId = KullaniciId;
        if (kullaniciId == null) return YetkisizMesaj;

        // Aynı servis: REST API (/api/hayvanlar/{id}/asilar) de bunu kullanıyor
        var takvim = await _hayvanService.AsiTakvimiAsync(kullaniciId, hayvanAdi: hayvanAdi);
        if (takvim == null)
            return $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.";

        var sb = new StringBuilder($"{takvim.HayvanAdi} için aşı takvimi\n\nYaklaşan aşılar:\n");
        if (takvim.Yaklasan.Count == 0) sb.AppendLine("- Yaklaşan aşı yok.");
        foreach (var a in takvim.Yaklasan)
            sb.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi?.ToString("dd.MM.yyyy")}");

        sb.AppendLine("\nGeçmiş aşılar:");
        if (takvim.Gecmis.Count == 0) sb.AppendLine("- Aşı kaydı yok.");
        foreach (var a in takvim.Gecmis)
        {
            var sonraki = a.SonrakiDozTarihi != null ? $" (sonraki doz: {a.SonrakiDozTarihi?.ToString("dd.MM.yyyy")})" : "";
            sb.AppendLine($"- {a.AsiAdi}: {a.YapilmaTarihi:dd.MM.yyyy}{sonraki}");
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    // VERİ YAZAN ARAÇ
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu talebi oluşturur. Saat uygun değilse veya çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmet Id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Veteriner Id'si (uygun_saatler aracından)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-15")] string tarih,
        [Description("Saat, HH:mm biçiminde. Örnek: 10:30")] string saat)
    {
        var kullaniciId = KullaniciId;
        if (kullaniciId == null) return YetkisizMesaj;

        var hayvan = await _hayvanService.HayvanBulAsync(kullaniciId, hayvanAdi);
        if (hayvan == null)
            return $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.";

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-15";

        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return "Saat HH:mm biçiminde olmalıdır. Örnek: 10:30";

        // Bütün kurallar (müsaitlik, çakışma, sahiplik) RandevuService'te
        var sonuc = await _randevuService.RandevuOlusturAsync(hayvan.Id, veterinerId, hizmetId, gun.ToDateTime(zaman), kullaniciId);
        if (!sonuc.Basarili)
            return $"Randevu oluşturulamadı: {sonuc.Hata}";

        var r = sonuc.Randevu!;
        return $"Randevu talebi oluşturuldu (randevu no: {r.Id}). {hayvan.Ad}, {r.Baslangic:dd.MM.yyyy HH:mm} - {r.Bitis:HH:mm}, " +
               $"ücret {r.Ucret:N2} TL. Durum: Bekliyor (klinik onayladığında kesinleşecek).";
    }
}
