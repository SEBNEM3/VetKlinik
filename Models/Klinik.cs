using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Klinik bilgileri ve çalışma saatleri. (Ödevde tek klinik üzerinden çalışmak kabul ediliyor.)
/// </summary>
public class Klinik : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = "";

    [StringLength(250)]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Required]
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Required]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(19, 0);

    // Sunucu tarafı ek doğrulama: kapanış açılıştan sonra olmalı
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
            yield return new ValidationResult("Kapanış saati açılış saatinden sonra olmalıdır.", new[] { nameof(KapanisSaati) });
    }
}
