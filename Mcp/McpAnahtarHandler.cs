using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VetKlinik.Mcp;

// MCP ucu (/mcp) için kimlik doğrulama.
// Yapay zekâ istemcisi her istekte şu başlığı gönderir:  Authorization: Bearer vk_...
// Anahtar geçerliyse istek, anahtarın sahibi olan kullanıcı adına (rolleriyle birlikte) çalışır.
public class McpAnahtarHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtar";
    public const string PolitikaAdi = "McpPolitikasi";

    private readonly UserManager<IdentityUser> _userManager;
    private readonly IUserClaimsPrincipalFactory<IdentityUser> _principalFabrikasi;

    public McpAnahtarHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<IdentityUser> userManager,
        IUserClaimsPrincipalFactory<IdentityUser> principalFabrikasi)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
        _principalFabrikasi = principalFabrikasi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult(); // anahtar yok -> 401

        var anahtar = baslik["Bearer ".Length..].Trim();
        var kullanici = await McpAnahtarYardimcisi.KullaniciBulAsync(_userManager, anahtar);
        if (kullanici == null)
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

        // Kullanıcının Id, e-posta ve rollerini içeren kimlik
        var principal = await _principalFabrikasi.CreateAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }
}
