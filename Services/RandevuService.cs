using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Randevu ile ilgili TÜM iş kuralları burada.
// MVC sayfaları, REST API ve MCP araçları hep bu sınıfı kullanacak.
public class RandevuService
{
    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    // ------------------------------------------------------------------
    // 1) UYGUNLUK KONTROLÜ
    // Uygunsa null döner, değilse nedenini (hata mesajını) döner.
    // ------------------------------------------------------------------
    public async Task<string?> UygunlukKontrolAsync(int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId = null)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return "Hizmet bulunamadı.";

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return "Veteriner bulunamadı.";

        // Hekim bu hizmeti veriyor mu?
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return $"{veteriner.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.";

        if (baslangic < DateTime.Now)
            return "Geçmiş bir saate randevu alınamaz.";

        // Bitiş = başlangıç + hizmet süresi
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return "Randevu gece yarısını geçemez.";

        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        // Kural 1: Klinik açık mı?
        if (veteriner.Klinik != null &&
            (basSaat < veteriner.Klinik.AcilisSaati || bitSaat > veteriner.Klinik.KapanisSaati))
            return $"Klinik {veteriner.Klinik.AcilisSaati:HH:mm} - {veteriner.Klinik.KapanisSaati:HH:mm} saatleri arasında açıktır.";

        // Kural 2: Hekim o gün, o saatler arasında çalışıyor mu? (hizmet süresi dahil)
        bool mesaide = veteriner.Musaitlikler.Any(m =>
            m.Gun == baslangic.DayOfWeek &&
            m.Baslangic <= basSaat &&
            m.Bitis >= bitSaat);
        if (!mesaide)
            return $"{veteriner.AdSoyad} bu gün ve saatte müsait değil.";

        // Kural 3: Başka bir randevuyla çakışıyor mu?
        // Çakışma: yeni randevu mevcut bitmeden başlıyor VE mevcut, yeni bitmeden başlıyor.
        // Sadece "Bekliyor" ve "Onaylandı" randevular saati doldurur.
        bool cakisma = await _context.Randevular.AnyAsync(r =>
            r.VeterinerId == veterinerId &&
            (haricRandevuId == null || r.Id != haricRandevuId) &&
            (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi) &&
            baslangic < r.Bitis &&
            r.Baslangic < bitis);
        if (cakisma)
            return $"{veteriner.AdSoyad} bu saatte başka bir randevuda. Lütfen başka bir saat seçin.";

        return null; // Her şey uygun
    }

    // ------------------------------------------------------------------
    // 2) UYGUN SAATLER
    // Seçilen günde, seçilen hizmet için boş olan hekim ve saatleri listeler.
    // (MCP'deki uygun_saatler aracı da bunu kullanacak)
    // ------------------------------------------------------------------
    public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var sonuc = new List<UygunSaat>();

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return sonuc;

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        // Bu hizmeti veren hekimler
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .ToListAsync();

        var hekimIdleri = veterinerler.Select(v => v.Id).ToList();

        // Bu hekimlerin o günkü dolu randevuları (tek sorguda çekiyoruz)
        var randevular = await _context.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId) &&
                        (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi) &&
                        r.Baslangic < gunSonu && r.Bitis > gunBasi)
            .ToListAsync();

        foreach (var vet in veterinerler)
        {
            foreach (var mesai in vet.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek))
            {
                // Hekimin mesaisi ile kliniğin açık olduğu saatlerin kesişimi
                var bas = mesai.Baslangic;
                var bit = mesai.Bitis;
                if (vet.Klinik != null)
                {
                    if (vet.Klinik.AcilisSaati > bas) bas = vet.Klinik.AcilisSaati;
                    if (vet.Klinik.KapanisSaati < bit) bit = vet.Klinik.KapanisSaati;
                }

                var slot = tarih.ToDateTime(bas);
                var mesaiSonu = tarih.ToDateTime(bit);

                // 15 dakikada bir dene: hizmet süresi sığıyor ve boşsa listeye ekle
                while (slot.AddMinutes(hizmet.SureDakika) <= mesaiSonu)
                {
                    var slotBitis = slot.AddMinutes(hizmet.SureDakika);

                    bool dolu = randevular.Any(r =>
                        r.VeterinerId == vet.Id &&
                        slot < r.Bitis &&
                        r.Baslangic < slotBitis);

                    if (!dolu && slot > DateTime.Now)
                        sonuc.Add(new UygunSaat(vet.Id, vet.AdSoyad, slot, slotBitis));

                    slot = slot.AddMinutes(15);
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    // ------------------------------------------------------------------
    // 3) RANDEVU OLUŞTURMA
    // Üye için "Bekliyor" durumunda randevu oluşturur. Sorun varsa nedenini döner.
    // ------------------------------------------------------------------
    public async Task<IslemSonucu> RandevuOlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, string kullaniciId)
    {
        // Hayvan gerçekten bu kullanıcıya mı ait? (başkasının hayvanına randevu alınamaz)
        var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
        if (hayvan == null || hayvan.SahipId != kullaniciId)
            return IslemSonucu.Hatali("Evcil hayvan bulunamadı.");

        var hata = await UygunlukKontrolAsync(veterinerId, hizmetId, baslangic);
        if (hata != null)
            return IslemSonucu.Hatali(hata);

        var hizmet = (await _context.Hizmetler.FindAsync(hizmetId))!;
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // Aynı hayvanın aynı saatte başka bir randevusu olmasın
        bool hayvanMesgul = await _context.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == evcilHayvanId &&
            (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi) &&
            baslangic < r.Bitis &&
            r.Baslangic < bitis);
        if (hayvanMesgul)
            return IslemSonucu.Hatali($"{hayvan.Ad} için bu saatte zaten bir randevu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Baslangic = baslangic,
            Bitis = bitis,
            SureDakika = hizmet.SureDakika,   // o anki süre ve ücret kopyalanır
            Ucret = hizmet.Ucret,
            Durum = RandevuDurum.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return IslemSonucu.Tamam(randevu);
    }

    // ------------------------------------------------------------------
    // 4) ONAY / RET / TAMAMLAMA
    // Admin her randevuyu, veteriner sadece kendi randevusunu değiştirebilir.
    // ------------------------------------------------------------------
    public async Task<IslemSonucu> DurumDegistirAsync(int randevuId, RandevuDurum yeniDurum, string kullaniciId, bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return IslemSonucu.Hatali("Randevu bulunamadı.");

        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return IslemSonucu.Hatali("Bu randevu üzerinde yetkiniz yok.");

        // Hangi durumdan hangi duruma geçilebilir?
        bool gecerli = (randevu.Durum, yeniDurum) switch
        {
            (RandevuDurum.Bekliyor, RandevuDurum.Onaylandi) => true,
            (RandevuDurum.Bekliyor, RandevuDurum.Reddedildi) => true,
            (RandevuDurum.Onaylandi, RandevuDurum.Tamamlandi) => true,
            (RandevuDurum.Bekliyor or RandevuDurum.Onaylandi, RandevuDurum.IptalEdildi) => true,
            _ => false
        };
        if (!gecerli)
            return IslemSonucu.Hatali($"'{Gorunum.DurumAdi(randevu.Durum)}' durumundaki randevu '{Gorunum.DurumAdi(yeniDurum)}' yapılamaz.");

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();

        return IslemSonucu.Tamam(randevu);
    }

    // ------------------------------------------------------------------
    // 5) ÜYENİN İPTALİ
    // Üye sadece kendi hayvanının, henüz gerçekleşmemiş randevusunu iptal edebilir.
    // ------------------------------------------------------------------
    public async Task<IslemSonucu> UyeIptalAsync(int randevuId, string kullaniciId)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null || randevu.EvcilHayvan?.SahipId != kullaniciId)
            return IslemSonucu.Hatali("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurum.Bekliyor && randevu.Durum != RandevuDurum.Onaylandi)
            return IslemSonucu.Hatali("Bu randevu iptal edilemez.");

        if (randevu.Baslangic <= DateTime.Now)
            return IslemSonucu.Hatali("Geçmiş randevular iptal edilemez.");

        randevu.Durum = RandevuDurum.IptalEdildi;
        await _context.SaveChangesAsync();

        return IslemSonucu.Tamam(randevu);
    }

    // ------------------------------------------------------------------
    // 6) MUAYENE NOTU
    // Tamamlanan randevuya hekimi (veya admin) muayene notu girer.
    // ------------------------------------------------------------------
    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string? not, string kullaniciId, bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return IslemSonucu.Hatali("Randevu bulunamadı.");

        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return IslemSonucu.Hatali("Bu randevu üzerinde yetkiniz yok.");

        if (randevu.Durum != RandevuDurum.Tamamlandi)
            return IslemSonucu.Hatali("Muayene notu sadece tamamlanan randevulara girilebilir.");

        if (string.IsNullOrWhiteSpace(not))
            return IslemSonucu.Hatali("Muayene notu boş olamaz.");

        if (not.Length > 2000)
            return IslemSonucu.Hatali("Muayene notu en fazla 2000 karakter olabilir.");

        randevu.MuayeneNotu = not.Trim();
        await _context.SaveChangesAsync();

        return IslemSonucu.Tamam(randevu);
    }
}
