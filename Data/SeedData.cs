using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data;

// Uygulama her açıldığında rolleri ve admin hesabını kontrol eder, yoksa oluşturur.
public static class SeedData
{
    public const string AdminRol = "Admin";
    public const string VeterinerRol = "Veteriner";
    public const string UyeRol = "Uye";

    public static async Task BaslatAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // 1) Üç rolü oluştur
        foreach (var rol in new[] { AdminRol, VeterinerRol, UyeRol })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin hesabını oluştur
        const string adminEmail = "b241210087@sakarya.edu.tr";
        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(admin, "sau");
            if (!sonuc.Succeeded)
                throw new Exception(string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        // 3) Admin rolünü ver
        if (!await userManager.IsInRoleAsync(admin, AdminRol))
            await userManager.AddToRoleAsync(admin, AdminRol);
    }
}