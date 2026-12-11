using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Klinikte verilen hizmet: muayene, aşı, kısırlaştırma, diş temizliği, tıraş/bakım vb.</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; } = 30;

    [Range(0.0, 100000.0, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool Aktif { get; set; } = true;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
