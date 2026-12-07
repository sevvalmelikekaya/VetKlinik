using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama her açıldığında rolleri, admin hesabını ve örnek verileri kontrol eder, yoksa oluşturur.
public static class SeedData
{
    public const string AdminRol = "Admin";
    public const string VeterinerRol = "Veteriner";
    public const string UyeRol = "Uye";

    public static async Task BaslatAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var context = services.GetRequiredService<ApplicationDbContext>();

        // 1) Üç rolü oluştur
        foreach (var rol in new[] { AdminRol, VeterinerRol, UyeRol })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin hesabı (ödevin istediği format)
        await KullaniciOlusturAsync(userManager, "b241210087@sakarya.edu.tr", "sau", AdminRol);

        // 3) Örnek klinik, hizmet, veteriner ve hayvan verileri
        await OrnekVerileriEkleAsync(context, userManager);
    }

    // Kullanıcı yoksa oluşturur, rolü yoksa verir
    private static async Task<IdentityUser> KullaniciOlusturAsync(
        UserManager<IdentityUser> userManager, string email, string sifre, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);

        if (kullanici == null)
        {
            kullanici = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new Exception(string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
            await userManager.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }

    private static async Task OrnekVerileriEkleAsync(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        // Daha önce eklendiyse tekrar ekleme
        if (await context.Klinikler.AnyAsync()) return;

        // --- Klinik ---
        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        };

        // --- Hizmetler (süre dakika, ücret TL) ---
        var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, Klinik = klinik };
        var asi = new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 350, Klinik = klinik };
        var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4000, Klinik = klinik };
        var disTemizligi = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500, Klinik = klinik };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 600, Klinik = klinik };

        // --- Uzmanlıklar ---
        var kucukHayvan = new Uzmanlik { Ad = "Küçük Hayvan" };
        var egzotik = new Uzmanlik { Ad = "Egzotik Hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var dermatoloji = new Uzmanlik { Ad = "Dermatoloji" };

        // --- Veterinerler ve giriş hesapları ---
        var ayseHesap = await KullaniciOlusturAsync(userManager, "ayse@vetklinik.com", "123", VeterinerRol);
        var mehmetHesap = await KullaniciOlusturAsync(userManager, "mehmet@vetklinik.com", "123", VeterinerRol);

        var ayse = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Yılmaz",
            Klinik = klinik,
            KullaniciId = ayseHesap.Id,
            Uzmanliklar = { kucukHayvan, dermatoloji },
            Hizmetler = { muayene, asi, disTemizligi, tiras }
        };

        var mehmet = new Veteriner
        {
            AdSoyad = "Dr. Mehmet Demir",
            Klinik = klinik,
            KullaniciId = mehmetHesap.Id,
            Uzmanliklar = { cerrahi, egzotik },
            Hizmetler = { muayene, asi, kisirlastirma }
        };

        // Ayşe: hafta içi her gün 09:00 - 17:00
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            ayse.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });

        // Mehmet: Pazartesi, Çarşamba, Cuma 10:00 - 18:00 ve Cumartesi 10:00 - 14:00
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
            mehmet.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(18, 0) });
        mehmet.Musaitlikler.Add(new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(14, 0) });

        // Veterinerleri eklemek; bağlı oldukları klinik, hizmet, uzmanlık ve müsaitlikleri de ekler
        context.Veterinerler.AddRange(ayse, mehmet);

        // --- Deneme üyesi ve kedisi Pamuk ---
        var uyeHesap = await KullaniciOlusturAsync(userManager, "uye@vetklinik.com", "123", UyeRol);

        var pamuk = new EvcilHayvan
        {
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2023, 4, 10),
            Kilo = 4.2,
            SahipId = uyeHesap.Id
        };
        pamuk.AsiKayitlari.Add(new AsiKaydi
        {
            AsiAdi = "Karma Aşı",
            YapilmaTarihi = new DateOnly(2026, 6, 15),
            SonrakiDozTarihi = new DateOnly(2027, 6, 15)
        });
        pamuk.AsiKayitlari.Add(new AsiKaydi
        {
            AsiAdi = "Kuduz Aşısı",
            YapilmaTarihi = new DateOnly(2026, 1, 10),
            SonrakiDozTarihi = new DateOnly(2027, 1, 10)
        });
        context.EvcilHayvanlar.Add(pamuk);

        await context.SaveChangesAsync();
    }
}