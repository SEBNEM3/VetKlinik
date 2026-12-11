using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Klinikte çalışan veteriner hekim.</summary>
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; } = "Vet. Hek.";

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [StringLength(1000)]
    [Display(Name = "Biyografi")]
    public string? Biyografi { get; set; }

    /// <summary>Hekimin sisteme giriş yaptığı kullanıcı hesabı (Veteriner rolünde).</summary>
    public string? KullaniciId { get; set; }
    public AppUser? Kullanici { get; set; }

    // Çoka-çok ilişkiler (EF Core ara tabloyu kendisi oluşturur)
    public ICollection<UzmanlikAlani> Uzmanliklar { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    // Bire-çok ilişkiler
    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public string TamAd => string.IsNullOrWhiteSpace(Unvan) ? AdSoyad : $"{Unvan} {AdSoyad}";
}
