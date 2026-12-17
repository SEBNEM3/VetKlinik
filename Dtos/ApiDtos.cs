using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya döndürdüğü sade veri sınıfları.
// Entity'leri doğrudan döndürmüyoruz çünkü: döngüsel ilişkiler (Veteriner->Randevu->Veteriner),
// gizli alanlar (şifre hash'i, McpTokenHash) ve gereksiz veri dışarı sızabilir.

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public string? Telefon { get; set; }
    public string Email { get; set; } = "";
    public List<string> Uzmanliklar { get; set; } = new();
    public List<HizmetOzetDto> Hizmetler { get; set; } = new();
}

public class HizmetOzetDto
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
}

public class UygunSaatDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdi { get; set; } = "";
    public List<string> Saatler { get; set; } = new();
}

public class AsiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = "";
    public DateOnly YapilmaTarihi { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    /// <summary>Sonraki doza kalan gün (negatifse gecikmiş).</summary>
    public int? KalanGun { get; set; }
    public string? Notlar { get; set; }
}

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = "";
    public string Tur { get; set; } = "";
    public List<AsiDto> Gecmis { get; set; } = new();
    public List<AsiDto> Yaklasan { get; set; } = new();
    public List<AsiDto> Geciken { get; set; } = new();
}

public class RandevuDto
{
    public int Id { get; set; }
    public string EvcilHayvan { get; set; } = "";
    public string Veteriner { get; set; } = "";
    public string Hizmet { get; set; } = "";
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = "";
    public string? RedNedeni { get; set; }
}

/// <summary>POST /api/randevular gövdesi. [ApiController] geçersizse otomatik 400 döner.</summary>
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "EvcilHayvanId zorunludur.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "HizmetId zorunludur.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "VeterinerId zorunludur.")]
    public int VeterinerId { get; set; }

    /// <summary>Örn: "2026-12-15T10:30:00"</summary>
    [Required]
    public DateTime Baslangic { get; set; }

    [StringLength(500)]
    public string? Not { get; set; }
}

public class HizmetRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = "";
    public int ToplamRandevu { get; set; }
    public int Bekleyen { get; set; }
    public int Onaylanan { get; set; }
    public int Tamamlanan { get; set; }
    public int IptalVeyaRed { get; set; }
    /// <summary>Tamamlanan randevulardan elde edilen ciro.</summary>
    public decimal Ciro { get; set; }
    /// <summary>Onaylanmış ama henüz gerçekleşmemiş randevuların beklenen cirosu.</summary>
    public decimal BeklenenCiro { get; set; }
}

public class HataDto
{
    public string Mesaj { get; set; } = "";
    public HataDto() { }
    public HataDto(string mesaj) { Mesaj = mesaj; }
}
