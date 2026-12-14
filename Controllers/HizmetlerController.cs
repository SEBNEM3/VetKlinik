using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

/// <summary>Hizmet CRUD (sadece Admin).</summary>
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly AppDbContext _db;
    public HizmetlerController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var liste = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await _db.Hizmetler.Include(h => h.Veterinerler).FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    public IActionResult Create() => View(new Hizmet());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");
        if (!ModelState.IsValid) return View(hizmet);

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet model)
    {
        if (id != model.Id) return BadRequest();
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == model.Ad && h.Id != id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");
        if (!ModelState.IsValid) return View(model);

        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        hizmet.Ad = model.Ad;
        hizmet.Aciklama = model.Aciklama;
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.Aktif = model.Aktif;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Hizmet güncellendi. (Mevcut randevuların ücret/süresi değişmez.)";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez. Bunun yerine pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
