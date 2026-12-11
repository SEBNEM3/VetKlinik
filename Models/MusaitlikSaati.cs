using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Bir hekimin haftanın belirli bir gününde çalıştığı saat aralığı.
/// Örn: Pazartesi 09:00 - 12:30. Bir gün için birden fazla aralık olabilir (öğle arası gibi).
/// Hayvan sahipleri yalnızca bu aralıklara randevu alabilir.
/// </summary>
public class MusaitlikSaati : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required]
    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; } = new(9, 0);

    [Required]
    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; } = new(17, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisSaati <= BaslangicSaati)
            yield return new ValidationResult("Bitiş saati başlangıçtan sonra olmalıdır.", new[] { nameof(BitisSaati) });
    }
}
