using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

/// <summary>
/// Sisteme giriş yapan kullanıcı (Admin, Veteriner veya Üye).
/// ASP.NET Core Identity'nin IdentityUser sınıfından türetilir; Email, şifre hash'i vb. oradan gelir.
/// </summary>
public class AppUser : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    public DateTime KayitTarihi { get; set; } = DateTime.Now;

    /// <summary>
    /// MCP (yapay zekâ asistanı) bağlantısı için üretilen kişisel anahtarın SHA-256 özeti.
    /// Anahtarın kendisi veritabanında tutulmaz; sadece özeti tutulur (şifre mantığı).
    /// </summary>
    public string? McpTokenHash { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}

/// <summary>Sistemdeki roller. Sabit olarak tek yerde tutulur.</summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
