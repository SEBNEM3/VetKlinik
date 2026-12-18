using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// REST API — Evcil hayvanın aşı geçmişi ve yaklaşan aşıları.
///   GET /api/evcilhayvanlar/{id}/asi-takvimi
/// Başkasının hayvanı istenirse 404 döner (varlığı bile belli edilmez).
/// </summary>
[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize(AuthenticationSchemes = AuthSemalari.CookieVeyaAnahtar)]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly IAsiService _asiService;
    public EvcilHayvanlarApiController(IAsiService asiService) => _asiService = asiService;

    [HttpGet("{id:int}/asi-takvimi")]
    [ProducesResponseType(typeof(AsiTakvimiDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var takvim = await _asiService.AsiTakvimiAsync(id, User);
        if (takvim == null) return NotFound(new HataDto("Evcil hayvan bulunamadı."));
        return Ok(takvim);
    }
}
