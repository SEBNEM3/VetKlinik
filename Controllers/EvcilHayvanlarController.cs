using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

/// <summary>
/// Evcil hayvan CRUD.
///  - Üye: kendi hayvanlarını ekler/görür/düzenler/siler
///  - Veteriner: kendisine randevu almış hayvanları görür (salt okunur)
///  - Admin: tümünü görür, düzenler, siler
/// Kayıtlar HER ZAMAN ErisimService sorgusu üzerinden bulunur => id değiştirerek başkasının hayvanı açılamaz (404).
/// </summary>
[Authorize]
public class EvcilHayvanlarController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksDosyaBoyutu = 2 * 1024 * 1024; // 2 MB

    private readonly AppDbContext _db;
    private readonly IErisimService _erisim;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanlarController(AppDbContext db, IErisimService erisim, IWebHostEnvironment env)
    {
        _db = db;
        _erisim = erisim;
        _env = env;
    }

    public async Task<IActionResult> Index(string? arama, string? tur)
    {
        var sorgu = (await _erisim.HayvanlarAsync(User)).Include(h => h.Sahip).AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
            sorgu = sorgu.Where(h => h.Ad.Contains(arama) || (h.Irk != null && h.Irk.Contains(arama)));
        if (!string.IsNullOrWhiteSpace(tur))
            sorgu = sorgu.Where(h => h.Tur == tur);

        ViewBag.Arama = arama;
        ViewBag.Tur = tur;
        return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await (await _erisim.HayvanlarAsync(User))
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [Authorize(Roles = Roller.Uye)]
    public IActionResult Create() => View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
    {
        FotografDogrula(fotograf);
        if (!ModelState.IsValid) return View(hayvan);

        // Sahip formdan DEĞİL, giriş yapan kullanıcıdan alınır
        hayvan.SahipId = _erisim.KullaniciId(User)!;
        hayvan.FotografYolu = await FotografKaydetAsync(fotograf);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    /// <summary>Düzenleme/silme yetkisi: sahibi veya Admin (veteriner sadece görüntüler).</summary>
    private async Task<EvcilHayvan?> DuzenlenebilirHayvanAsync(int id)
    {
        var uid = _erisim.KullaniciId(User);
        bool admin = User.IsInRole(Roller.Admin);
        return await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && (admin || h.SahipId == uid));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await DuzenlenebilirHayvanAsync(id);
        return hayvan == null ? NotFound() : View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo")] EvcilHayvan model, IFormFile? fotograf, bool fotografiKaldir = false)
    {
        if (id != model.Id) return BadRequest();
        var hayvan = await DuzenlenebilirHayvanAsync(id);
        if (hayvan == null) return NotFound();

        FotografDogrula(fotograf);
        if (!ModelState.IsValid)
        {
            model.FotografYolu = hayvan.FotografYolu;
            return View(model);
        }

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.Cinsiyet = model.Cinsiyet;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        if (fotograf != null && fotograf.Length > 0)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydetAsync(fotograf);
        }
        else if (fotografiKaldir)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = null;
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await DuzenlenebilirHayvanAsync(id);
        if (hayvan == null) return NotFound();
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await DuzenlenebilirHayvanAsync(id);
        if (hayvan == null) return NotFound();

        // Aktif randevusu varsa silinmez; geçmiş randevular (tamamlanan/iptal) hayvanla birlikte silinir
        var randevular = await _db.Randevular.Where(r => r.EvcilHayvanId == id).ToListAsync();
        if (randevular.Any(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
        {
            TempData["Hata"] = "Bekleyen veya onaylanmış randevusu olan hayvan silinemez. Önce randevuyu iptal edin.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.Randevular.RemoveRange(randevular);
        _db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları cascade ile silinir
        await _db.SaveChangesAsync();
        FotografSil(hayvan.FotografYolu);

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Fotoğraf yardımcıları ----------------
    private void FotografDogrula(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return;
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            ModelState.AddModelError("fotograf", "Sadece .jpg, .jpeg, .png veya .webp yüklenebilir.");
        if (dosya.Length > MaksDosyaBoyutu)
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
    }

    private async Task<string?> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return null;
        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        // Kullanıcının verdiği dosya adı kullanılmaz; rastgele ad verilir (güvenlik)
        var dosyaAdi = Guid.NewGuid().ToString("N") + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        await using var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create);
        await dosya.CopyToAsync(akis);
        return "/uploads/" + dosyaAdi;
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tamYol = Path.Combine(_env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol);
    }
}
