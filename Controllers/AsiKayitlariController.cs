using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

/// <summary>
/// Aşı kaydı CRUD. Kullanıcı sadece erişebildiği hayvanların aşılarını yönetebilir
/// (üye: kendi hayvanı, veteriner: kendisine gelen hayvan, admin: hepsi).
/// </summary>
[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly AppDbContext _db;
    private readonly IErisimService _erisim;

    public AsiKayitlariController(AppDbContext db, IErisimService erisim)
    {
        _db = db;
        _erisim = erisim;
    }

    private async Task<bool> HayvanaErisimVarMiAsync(int hayvanId) =>
        await (await _erisim.HayvanlarAsync(User)).AnyAsync(h => h.Id == hayvanId);

    private async Task<AsiKaydi?> ErisilebilirKayitAsync(int id)
    {
        var hayvanlar = await _erisim.HayvanlarAsync(User);
        return await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => hayvanlar.Any(h => h.Id == a.EvcilHayvanId))
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    /// <summary>Aşı listesi. filtre: "yaklasan" (30 gün), "geciken" veya boş.</summary>
    public async Task<IActionResult> Index(string? filtre)
    {
        var hayvanlar = await _erisim.HayvanlarAsync(User);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var sorgu = _db.AsiKayitlari
            .Include(a => a.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Where(a => hayvanlar.Any(h => h.Id == a.EvcilHayvanId));

        if (filtre == "yaklasan")
        {
            var sinir = bugun.AddDays(30);
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= sinir);
        }
        else if (filtre == "geciken")
        {
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi < bugun);
        }

        ViewBag.Filtre = filtre;
        return View(await sorgu.OrderBy(a => a.SonrakiDozTarihi).ThenBy(a => a.EvcilHayvan!.Ad).ToListAsync());
    }

    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await (await _erisim.HayvanlarAsync(User)).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null) return NotFound();
        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi kayit)
    {
        if (!await HayvanaErisimVarMiAsync(kayit.EvcilHayvanId)) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = (await _db.EvcilHayvanlar.FindAsync(kayit.EvcilHayvanId))?.Ad;
            return View(kayit);
        }
        _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit == null) return NotFound();
        ViewBag.HayvanAdi = kayit.EvcilHayvan?.Ad;
        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi model)
    {
        if (id != model.Id) return BadRequest();
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit == null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.EvcilHayvanId = kayit.EvcilHayvanId;
            ViewBag.HayvanAdi = kayit.EvcilHayvan?.Ad;
            return View(model);
        }

        kayit.AsiAdi = model.AsiAdi;
        kayit.YapilmaTarihi = model.YapilmaTarihi;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
        kayit.Notlar = model.Notlar;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        return kayit == null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit == null) return NotFound();
        var hayvanId = kayit.EvcilHayvanId;
        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvanId });
    }
}
