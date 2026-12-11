using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

/// <summary>Hayvan sahibine (üyeye) ait evcil hayvan.</summary>
public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür seçiniz.")]
    [StringLength(30)]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [StringLength(10)]
    [Display(Name = "Cinsiyet")]
    public string? Cinsiyet { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500.0, ErrorMessage = "Kilo 0.01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    // Sahibi (Identity kullanıcısı). Sunucu tarafında giriş yapan kullanıcıdan atanır, formdan alınmaz!
    public string SahipId { get; set; } = "";
    public AppUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    [NotMapped]
    public string Yas
    {
        get
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            int ay = (bugun.Year - DogumTarihi.Year) * 12 + bugun.Month - DogumTarihi.Month;
            if (bugun.Day < DogumTarihi.Day) ay--;
            if (ay < 0) return "-";
            return ay < 12 ? $"{ay} aylık" : $"{ay / 12} yaş";
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Doğum tarihi gelecekte olamaz.", new[] { nameof(DogumTarihi) });
    }
}
