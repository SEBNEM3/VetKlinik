using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// REST API — Veteriner hekimler.
///   GET /api/veterinerler                         -> tüm hekimler (uzmanlık / hizmet filtresi ile)
///   GET /api/veterinerler/{id}                    -> tek hekim (yoksa 404)
///   GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15 -> o gün, o hizmet için uygun hekim ve saatler
/// </summary>
[ApiController]
[Route("api/veterinerler")]
[AllowAnonymous] // herkese açık bilgiler
public class VeterinerlerApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;

    public VeterinerlerApiController(AppDbContext db, IRandevuService randevuService)
    {
        _db = db;
        _randevuService = randevuService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinerDto>), 200)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        // LINQ ile filtreleme: koşullar sadece parametre geldiyse sorguya eklenir
        var sorgu = _db.Veterinerler.AsQueryable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                Unvan = v.Unvan,
                Telefon = v.Telefon,
                Email = v.Email,
                Uzmanliklar = v.Uzmanliklar.Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler.Where(h => h.Aktif)
                    .Select(h => new HizmetOzetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                    .ToList()
            })
            .ToListAsync();

        return Ok(liste); // 200
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinerDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var v = await _db.Veterinerler
            .Where(x => x.Id == id)
            .Select(x => new VeterinerDto
            {
                Id = x.Id,
                AdSoyad = x.AdSoyad,
                Unvan = x.Unvan,
                Telefon = x.Telefon,
                Email = x.Email,
                Uzmanliklar = x.Uzmanliklar.Select(u => u.Ad).ToList(),
                Hizmetler = x.Hizmetler.Where(h => h.Aktif)
                    .Select(h => new HizmetOzetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (v == null) return NotFound(new HataDto($"{id} numaralı veteriner bulunamadı.")); // 404
        return Ok(v);
    }

    [HttpGet("uygun")]
    [ProducesResponseType(typeof(List<UygunSaatDto>), 200)]
    [ProducesResponseType(typeof(HataDto), 400)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunHekimler(
        [FromQuery] int hizmetId, [FromQuery] string? tarih, [FromQuery] int? veterinerId, [FromQuery] int? haricRandevuId)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var gun))
            return BadRequest(new HataDto("Tarih 'yyyy-AA-gg' biçiminde olmalıdır. Örn: 2026-12-15")); // 400
        if (gun < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new HataDto("Geçmiş bir tarih seçilemez."));

        var sonuc = await _randevuService.UygunSaatlerAsync(hizmetId, gun, veterinerId, haricRandevuId);
        if (sonuc == null) return NotFound(new HataDto("Hizmet bulunamadı.")); // 404

        // Sadece boş saati olan hekimleri döndür
        return Ok(sonuc.Where(s => s.Saatler.Count > 0).ToList());
    }
}
