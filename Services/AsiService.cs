using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IAsiService
{
    Task<AsiTakvimiDto?> AsiTakvimiAsync(int evcilHayvanId, ClaimsPrincipal user);
    Task<List<EvcilHayvan>> AdaGoreHayvanBulAsync(string ad, ClaimsPrincipal user);
}

/// <summary>Aşı takvimi: geçmiş aşılar, yaklaşan dozlar ve gecikmiş dozlar.</summary>
public class AsiService : IAsiService
{
    private readonly IErisimService _erisim;
    public AsiService(IErisimService erisim) => _erisim = erisim;

    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(int evcilHayvanId, ClaimsPrincipal user)
    {
        // Sadece kullanıcının erişebildiği hayvanlar içinde aranır
        var hayvan = await (await _erisim.HayvanlarAsync(user))
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
        if (hayvan == null) return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var kayitlar = hayvan.AsiKayitlari.ToList();

        AsiDto Cevir(AsiKaydi a) => new()
        {
            Id = a.Id,
            AsiAdi = a.AsiAdi,
            YapilmaTarihi = a.YapilmaTarihi,
            SonrakiDozTarihi = a.SonrakiDozTarihi,
            KalanGun = a.SonrakiDozTarihi.HasValue ? a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber : null,
            Notlar = a.Notlar
        };

        // Bir aşının daha yeni bir kaydı varsa eski kaydın "sonraki doz"u artık geçerli değildir
        bool GuncelKayitMi(AsiKaydi a) =>
            !kayitlar.Any(b => b.Id != a.Id && b.AsiAdi == a.AsiAdi && b.YapilmaTarihi > a.YapilmaTarihi);

        return new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            EvcilHayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            Gecmis = kayitlar.OrderByDescending(a => a.YapilmaTarihi).Select(Cevir).ToList(),
            Yaklasan = kayitlar
                .Where(a => a.SonrakiDozTarihi >= bugun && GuncelKayitMi(a))
                .OrderBy(a => a.SonrakiDozTarihi).Select(Cevir).ToList(),
            Geciken = kayitlar
                .Where(a => a.SonrakiDozTarihi < bugun && GuncelKayitMi(a))
                .OrderBy(a => a.SonrakiDozTarihi).Select(Cevir).ToList()
        };
    }

    /// <summary>"Pamuk" gibi isimle, kullanıcının erişebildiği hayvanlar arasında arar (büyük/küçük harf duyarsız).</summary>
    public async Task<List<EvcilHayvan>> AdaGoreHayvanBulAsync(string ad, ClaimsPrincipal user)
    {
        var hayvanlar = await (await _erisim.HayvanlarAsync(user)).Include(h => h.Sahip).ToListAsync();
        var aranan = (ad ?? "").Trim();
        return hayvanlar
            .Where(h => string.Equals(h.Ad, aranan, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }
}
