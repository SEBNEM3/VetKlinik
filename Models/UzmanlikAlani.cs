using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Veteriner hekim uzmanlık alanı: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.</summary>
public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = "";

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
