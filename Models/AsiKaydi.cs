using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Evcil hayvanın aşı kaydı: aşı adı, yapıldığı tarih, bir sonraki doz tarihi.</summary>
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapilmaTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Aşının yapıldığı tarih gelecekte olamaz.", new[] { nameof(YapilmaTarihi) });
        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= YapilmaTarihi)
            yield return new ValidationResult("Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.", new[] { nameof(SonrakiDozTarihi) });
    }
}
