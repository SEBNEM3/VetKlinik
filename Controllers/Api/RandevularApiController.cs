using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// REST API — Randevular (giriş gerekli: tarayıcı çerezi VEYA "Authorization: Bearer anahtar").
///   GET  /api/randevular?durum=Bekliyor -> kullanıcının görebildiği randevular
///   GET  /api/randevular/{id}           -> tek randevu (başkasınınsa 404)
///   POST /api/randevular                -> yeni randevu (201 Created / 400 çakışma nedeni)
/// </summary>
[ApiController]
[Route("api/randevular")]
[Authorize(AuthenticationSchemes = AuthSemalari.CookieVeyaAnahtar)]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;
    private readonly IErisimService _erisim;

    public RandevularApiController(IRandevuService randevuService, IErisimService erisim)
    {
        _randevuService = randevuService;
        _erisim = erisim;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<RandevuDto>), 200)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] string? durum)
    {
        var sorgu = (await _erisim.RandevularAsync(User))
            .Include(r => r.EvcilHayvan).Include(r => r.Veteriner).Include(r => r.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrEmpty(durum))
        {
            if (!Enum.TryParse<RandevuDurumu>(durum, true, out var d))
                return BadRequest(new HataDto("Geçersiz durum. Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi olabilir."));
            sorgu = sorgu.Where(r => r.Durum == d);
        }

        var liste = await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
        return Ok(liste.Select(_randevuService.DtoyaCevir).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await (await _erisim.RandevularAsync(User))
            .Include(x => x.EvcilHayvan).Include(x => x.Veteriner).Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return NotFound(new HataDto("Randevu bulunamadı."));
        return Ok(_randevuService.DtoyaCevir(r));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye, AuthenticationSchemes = AuthSemalari.CookieVeyaAnahtar)]
    [ProducesResponseType(typeof(RandevuDto), 201)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        var sonuc = await _randevuService.OlusturAsync(new RandevuIstegi
        {
            EvcilHayvanId = dto.EvcilHayvanId,
            HizmetId = dto.HizmetId,
            VeterinerId = dto.VeterinerId,
            Baslangic = dto.Baslangic,
            SahipNotu = dto.Not
        }, _erisim.KullaniciId(User));

        if (!sonuc.Basarili) return BadRequest(new HataDto(sonuc.Hata!)); // 400 + nedeni

        var randevuDto = _randevuService.DtoyaCevir(sonuc.Veri!);
        return CreatedAtAction(nameof(Getir), new { id = randevuDto.Id }, randevuDto); // 201
    }
}
