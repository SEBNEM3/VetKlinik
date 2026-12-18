using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// REST API — Rapor (sadece Admin).
///   GET /api/raporlar/hizmet?baslangic=2026-12-01&bitis=2026-12-31
/// Hizmet türüne göre randevu sayısı ve ciro.
/// </summary>
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin, AuthenticationSchemes = AuthSemalari.CookieVeyaAnahtar)]
public class RaporlarApiController : ControllerBase
{
    private readonly IRaporService _raporService;
    public RaporlarApiController(IRaporService raporService) => _raporService = raporService;

    [HttpGet("hizmet")]
    [ProducesResponseType(typeof(List<HizmetRaporDto>), 200)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu([FromQuery] DateTime? baslangic, [FromQuery] DateTime? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis.Value < baslangic.Value)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));

        return Ok(await _raporService.HizmetRaporuAsync(baslangic, bitis));
    }
}
