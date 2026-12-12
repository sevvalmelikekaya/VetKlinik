using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Mcp;

// MCP anahtarı üretme ve doğrulama.
// Anahtarın kendisi veritabanında SAKLANMAZ; sadece SHA-256 özeti (hash) kullanıcının
// "claim" kayıtlarında (AspNetUserClaims tablosu) tutulur. Böylece veritabanı ele geçse bile
// anahtarlar okunamaz. (Şifrelerin hash'lenmesiyle aynı mantık.)
public static class McpAnahtarYardimcisi
{
    public const string ClaimTuru = "mcp_anahtar";

    // Örnek: vk_3f9a1c... (48 karakterlik rastgele kod)
    public static string YeniAnahtarUret() =>
        "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    public static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    // Anahtar kime aitse o kullanıcıyı bulur, yoksa null
    public static async Task<IdentityUser?> KullaniciBulAsync(UserManager<IdentityUser> userManager, string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar)) return null;

        var kullanicilar = await userManager.GetUsersForClaimAsync(new Claim(ClaimTuru, Ozet(anahtar.Trim())));
        return kullanicilar.Count == 1 ? kullanicilar[0] : null;
    }
}
