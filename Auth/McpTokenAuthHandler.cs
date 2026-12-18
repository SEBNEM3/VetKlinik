using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Auth;

/// <summary>
/// MCP ucu ve REST API için "Bearer anahtar" kimlik doğrulaması.
/// Kullanıcı Profil sayfasından kişisel bir anahtar üretir; yapay zekâ istemcisi (Claude Desktop,
/// MCP Inspector, Postman) bu anahtarı "Authorization: Bearer ANAHTAR" başlığıyla gönderir.
/// Burada anahtarın SHA-256 özeti veritabanındakiyle karşılaştırılır ve kullanıcı bulunur.
/// </summary>
public class McpTokenAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpToken";

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public McpTokenAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AppDbContext db,
        UserManager<AppUser> userManager) : base(options, logger, encoder)
    {
        _db = db;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult(); // başlık yoksa bu şema devreye girmez

        var anahtar = baslik.Substring("Bearer ".Length).Trim();
        if (anahtar.Length == 0)
            return AuthenticateResult.Fail("Anahtar boş.");

        var ozet = TokenYardimcisi.Hashle(anahtar);
        var kullanici = await _db.Users.FirstOrDefaultAsync(u => u.McpTokenHash == ozet);
        if (kullanici == null)
            return AuthenticateResult.Fail("Geçersiz anahtar.");

        // Kullanıcının kimliğini ve rollerini içeren ClaimsPrincipal oluşturulur
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? ""),
            new("AdSoyad", kullanici.AdSoyad)
        };
        foreach (var rol in await _userManager.GetRolesAsync(kullanici))
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SemaAdi));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }
}

public static class TokenYardimcisi
{
    /// <summary>Rastgele, URL-güvenli 43 karakterlik anahtar üretir.</summary>
    public static string Uret() =>
        "vk_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    /// <summary>Anahtarın SHA-256 özetini (hex) döndürür. Veritabanında sadece bu saklanır.</summary>
    public static string Hashle(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}

/// <summary>Kimlik doğrulama şeması adları (attribute içinde sabit string gerektiği için).</summary>
public static class AuthSemalari
{
    // Cookie (tarayıcı) + Bearer anahtar (Postman / AI istemcisi) birlikte kabul edilir
    public const string CookieVeyaAnahtar = "Identity.Application," + McpTokenAuthHandler.SemaAdi;
}
