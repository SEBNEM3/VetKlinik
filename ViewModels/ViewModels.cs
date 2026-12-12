using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// ViewModel: Bir sayfanın ihtiyaç duyduğu veriyi taşıyan sınıf. Entity'den farklı olarak
// sadece formda olan alanları içerir (overposting saldırısına karşı da güvenlidir).

public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    public string? ReturnUrl { get; set; }
}

public class KayitViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre (Tekrar)")]
    public string SifreTekrar { get; set; } = "";
}

public class VeterinerFormViewModel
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

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanlikIdleri { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi (hekim hesabı oluşturmak için)")]
    public string? GirisSifresi { get; set; }

    public bool HesabiVar { get; set; }

    // Ekranda checkbox listelerini çizmek için (formdan gelmez)
    [ValidateNever] public List<UzmanlikAlani> TumUzmanliklar { get; set; } = new();
    [ValidateNever] public List<Hizmet> TumHizmetler { get; set; } = new();
}

public class RandevuFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden bir saat seçiniz.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    [Display(Name = "Saat")]
    public string? Saat { get; set; }

    [StringLength(500)]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? SahipNotu { get; set; }

    [ValidateNever] public SelectList? Hayvanlar { get; set; }
    [ValidateNever] public SelectList? Hizmetler { get; set; }
}

public class AdminPanelViewModel
{
    public int UyeSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int BekleyenRandevu { get; set; }
    public int BugunkuRandevu { get; set; }
    public int YaklasanAsiSayisi { get; set; }
    public decimal BuAyCiro { get; set; }
    public List<Randevu> SonBekleyenler { get; set; } = new();
}

public class KullaniciSatiri
{
    public string Id { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string Email { get; set; } = "";
    public string Roller { get; set; } = "";
    public DateTime KayitTarihi { get; set; }
    public int HayvanSayisi { get; set; }
}

public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}
