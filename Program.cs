using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;
using System.Globalization;



var builder = WebApplication.CreateBuilder(args);
// Türkçe tarih/saat biçimi kalsın ama ondalık ayırıcı nokta olsun (500.50).
// Formlardaki sayı kutuları nokta gönderdiği için bu gerekli.
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = " ";
kultur.NumberFormat.CurrencyGroupSeparator = " ";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    // Kayıt olan kullanıcı e-posta onayı beklemeden giriş yapabilsin
    options.SignIn.RequireConfirmedAccount = false;

    // Ödevdeki admin şifresi "sau" olduğu için şifre kurallarını gevşetiyoruz
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>()   // Rol sistemini aç
    .AddEntityFrameworkStores<ApplicationDbContext>();

    // Giriş gerektiren bir sayfaya girilince bizim giriş sayfamıza yönlendir
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
});
// Randevu kurallarını içeren servis (her istekte bir tane oluşturulur)
builder.Services.AddScoped<RandevuService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();
// Hazır gelen İngilizce Identity sayfalarını kapat (kendi Hesap sayfalarımızı kullanıyoruz)
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Identity"))
    {
        context.Response.StatusCode = 404;
        return;
    }
    await next();
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
// Area (bölüm) adresleri: /Admin/Klinik/Ekle gibi
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// Rolleri ve admin hesabını oluştur
using (var scope = app.Services.CreateScope())
{
    await SeedData.BaslatAsync(scope.ServiceProvider);
}
app.Run();
