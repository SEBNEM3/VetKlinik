using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}

/// <summary>
/// Randevu. Hizmetin o anki süresi ve ücreti randevuya KOPYALANIR;
/// böylece hizmetin fiyatı sonradan değişse bile eski randevunun ücreti bozulmaz.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(300)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? GuncellemeTarihi { get; set; }
}

/// <summary>Durumların ekranda Türkçe adı ve Bootstrap rengi.</summary>
public static class RandevuDurumuUzantilari
{
    public static string Ad(this RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        _ => d.ToString()
    };

    public static string Renk(this RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "warning",
        RandevuDurumu.Onaylandi => "success",
        RandevuDurumu.Reddedildi => "danger",
        RandevuDurumu.Tamamlandi => "primary",
        _ => "secondary"
    };
}
