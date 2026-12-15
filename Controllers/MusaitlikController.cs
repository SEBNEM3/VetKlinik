using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

/// <summary>
/// Hekim müsaitlik saatleri. Admin her hekimi, Veteriner sadece KENDİ saatlerini yönetebilir.
/// Hayvan sahipleri yalnızca bu aralıklara randevu alabilir.
/// </summary>
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class MusaitlikController : Controller
{
    private readonly AppDbContext _db;
    private readonly IErisimService _erisim;

    public MusaitlikController(AppDbContext db, IErisimService erisim)
    {
        _db = db;
        _erisim = erisim;
    }

    private async Task<bool> YetkiVarMiAsync(int veterinerId) =>
        User.IsInRole(Roller.Admin) || await _erisim.VeterinerIdAsync(User) == veterinerId;

    public async Task<IActionResult> Index(int? id)
    {
        // Veteriner parametresiz gelirse kendi sayfası açılır
        id ??= await _erisim.VeterinerIdAsync(User);
        if (id == null) return NotFound();
        if (!await YetkiVarMiAsync(id.Value)) return Forbid();

        var v = await _db.Veterinerler.Include(x => x.MusaitlikSaatleri).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        ViewBag.YeniKayit = new MusaitlikSaati { VeterinerId = v.Id };
        return View(v);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] MusaitlikSaati model)
    {
        if (!await YetkiVarMiAsync(model.VeterinerId)) return Forbid();

        if (ModelState.IsValid)
        {
            // Aynı gün içinde çakışan aralık olmasın
            var ayniGun = await _db.MusaitlikSaatleri
                .Where(m => m.VeterinerId == model.VeterinerId && m.Gun == model.Gun)
                .ToListAsync();
            if (ayniGun.Any(m => m.BaslangicSaati < model.BitisSaati && model.BaslangicSaati < m.BitisSaati))
                TempData["Hata"] = "Bu aralık, aynı gün için tanımlı başka bir aralıkla çakışıyor.";
            else
            {
                _db.MusaitlikSaatleri.Add(model);
                await _db.SaveChangesAsync();
                TempData["Basari"] = "Müsaitlik saati eklendi.";
            }
        }
        else
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(e => e.ErrorMessage));
        }
        return RedirectToAction(nameof(Index), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var m = await _db.MusaitlikSaatleri.FindAsync(id);
        if (m == null) return NotFound();
        if (!await YetkiVarMiAsync(m.VeterinerId)) return Forbid();

        _db.MusaitlikSaatleri.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik saati silindi.";
        return RedirectToAction(nameof(Index), new { id = m.VeterinerId });
    }
}
