using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Services;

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

// ---------------- Veritabanı (SQLite) ----------------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---------------- Üyelik (Identity) ve roller ----------------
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

builder.Services.ConfigureApplicationCookie(options =>
{
    // Giriş gerektiren bir sayfaya girilince bizim giriş sayfamıza yönlendir
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // REST API isteklerinde sayfaya yönlendirmek yerine doğru HTTP kodunu dön:
    // giriş yapılmamışsa 401, yetki yoksa 403
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// ---------------- Servis katmanı (iş kuralları) ----------------
// MVC sayfaları, REST API ve MCP araçları bu servisleri ortak kullanır.
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<HayvanService>();

// ---------------- MCP (Model Context Protocol) sunucusu ----------------
// Yapay zekâ istemcileri "Authorization: Bearer <MCP anahtarı>" başlığıyla bağlanır.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarHandler>(McpAnahtarHandler.SemaAdi, options => { });

builder.Services.AddAuthorization(options =>
{
    // MCP ucu sadece geçerli MCP anahtarı olan üyelere açık
    options.AddPolicy(McpAnahtarHandler.PolitikaAdi, policy => policy
        .AddAuthenticationSchemes(McpAnahtarHandler.SemaAdi)
        .RequireAuthenticatedUser()
        .RequireRole(SeedData.UyeRol));
});

builder.Services.AddHttpContextAccessor(); // araçlar, isteği yapan kullanıcıyı bilsin diye
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<VetKlinikAraclari>();

// ---------------- MVC ----------------
builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama hata mesajları Türkçe olsun
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    m.SetMissingBindRequiredValueAccessor(_ => "Bu alan zorunludur.");
    m.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
    m.SetAttemptedValueIsInvalidAccessor((deger, _) => $"'{deger}' geçerli bir değer değil.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    m.SetUnknownValueIsInvalidAccessor(_ => "Geçerli bir değer giriniz.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Geçerli bir değer giriniz.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    m.SetValueMustBeANumberAccessor(_ => "Bu alan sayı olmalıdır.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan sayı olmalıdır.");
});

var app = builder.Build();

// ---------------- İstek hattı (pipeline) ----------------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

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

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

// Area (bölüm) adresleri: /Admin/Klinik/Ekle gibi
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

// Normal adresler: /EvcilHayvan/Detay/1 gibi. ([Route] ile işaretli API controller'ları da otomatik eklenir)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: /mcp (yetkilendirme zorunlu)
app.MapMcp("/mcp").RequireAuthorization(McpAnahtarHandler.PolitikaAdi);

// Veritabanını oluştur, sonra rolleri, admin hesabını ve örnek verileri ekle
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    await SeedData.BaslatAsync(scope.ServiceProvider);
}

app.Run();
