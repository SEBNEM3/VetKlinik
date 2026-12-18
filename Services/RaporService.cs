using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRaporService
{
    Task<List<HizmetRaporDto>> HizmetRaporuAsync(DateTime? baslangic, DateTime? bitis);
}

public class RaporService : IRaporService
{
    private readonly AppDbContext _db;
    public RaporService(AppDbContext db) => _db = db;

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ).
    /// Tarih filtresi veritabanında (SQL WHERE) uygulanır; gruplama ve toplama bellekte yapılır,
    /// çünkü SQLite decimal türünde SUM işlemini SQL'e çeviremez.
    /// </summary>
    public async Task<List<HizmetRaporDto>> HizmetRaporuAsync(DateTime? baslangic, DateTime? bitis)
    {
        var sorgu = _db.Randevular.AsQueryable();
        if (baslangic.HasValue)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.Date);
        if (bitis.HasValue)
        {
            var son = bitis.Value.Date.AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani < son);
        }

        var veriler = await sorgu
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        return veriler
            .GroupBy(x => new { x.HizmetId, x.HizmetAdi })
            .Select(g => new HizmetRaporDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.HizmetAdi,
                ToplamRandevu = g.Count(),
                Bekleyen = g.Count(x => x.Durum == RandevuDurumu.Bekliyor),
                Onaylanan = g.Count(x => x.Durum == RandevuDurumu.Onaylandi),
                Tamamlanan = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                IptalVeyaRed = g.Count(x => x.Durum == RandevuDurumu.IptalEdildi || x.Durum == RandevuDurumu.Reddedildi),
                Ciro = g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret),
                BeklenenCiro = g.Where(x => x.Durum == RandevuDurumu.Onaylandi).Sum(x => x.Ucret)
            })
            .OrderByDescending(x => x.Ciro)
            .ThenByDescending(x => x.ToplamRandevu)
            .ToList();
    }
}
