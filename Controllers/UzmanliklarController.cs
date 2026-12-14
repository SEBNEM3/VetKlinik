using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

/// <summary>Uzmanlık alanı CRUD (sadece Admin).</summary>
[Authorize(Roles = Roller.Admin)]
public class UzmanliklarController : Controller
{
    private readonly AppDbContext _db;
    public UzmanliklarController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.UzmanlikAlanlari.Include(u => u.Veterinerler).OrderBy(u => u.Ad).ToListAsync());

    public IActionResult Create() => View(new UzmanlikAlani());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad")] UzmanlikAlani model)
    {
        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == model.Ad))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu uzmanlık alanı zaten var.");
        if (!ModelState.IsValid) return View(model);
        _db.UzmanlikAlanlari.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var u = await _db.UzmanlikAlanlari.FindAsync(id);
        return u == null ? NotFound() : View(u);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad")] UzmanlikAlani model)
    {
        if (id != model.Id) return BadRequest();
        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == model.Ad && u.Id != id))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu uzmanlık alanı zaten var.");
        if (!ModelState.IsValid) return View(model);

        var u = await _db.UzmanlikAlanlari.FindAsync(id);
        if (u == null) return NotFound();
        u.Ad = model.Ad;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var u = await _db.UzmanlikAlanlari.Include(x => x.Veterinerler).FirstOrDefaultAsync(x => x.Id == id);
        return u == null ? NotFound() : View(u);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var u = await _db.UzmanlikAlanlari.FindAsync(id);
        if (u == null) return NotFound();
        _db.UzmanlikAlanlari.Remove(u); // ara tablodaki eşleşmeler otomatik silinir
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
