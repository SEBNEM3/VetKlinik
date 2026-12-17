using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Randevu sayfaları. Tüm kurallar (müsaitlik, çakışma, onay) IRandevuService içinde.
/// </summary>
[Authorize]
public class RandevularController : Controller
{
    private readonly AppDbContext _db;
    private readonly IErisimService _erisim;
    private readonly IRandevuService _randevuService;

    public RandevularController(AppDbContext db, IErisimService erisim, IRandevuService randevuService)
    {
        _db = db;
        _erisim = erisim;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Index(RandevuDurumu? durum, bool gecmis = false)
    {
        var sorgu = (await _erisim.RandevularAsync(User))
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);

        var simdi = DateTime.Today;
        sorgu = gecmis
            ? sorgu.Where(r => r.BaslangicZamani < simdi).OrderByDescending(r => r.BaslangicZamani)
            : sorgu.Where(r => r.BaslangicZamani >= simdi).OrderBy(r => r.BaslangicZamani);

        ViewBag.Durum = durum;
        ViewBag.Gecmis = gecmis;
        return View(await sorgu.ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var r = await (await _erisim.RandevularAsync(User))
            .Include(x => x.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(x => x.Veteriner)
            .Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return NotFound();

        ViewBag.Hekim = User.IsInRole(Roller.Veteriner) && r.VeterinerId == await _erisim.VeterinerIdAsync(User);
        ViewBag.Sahip = r.EvcilHayvan!.SahipId == _erisim.KullaniciId(User);
        return View(r);
    }

    // ---------------- OLUŞTUR ----------------
    private async Task ListeleriDoldurAsync(RandevuFormViewModel vm, string sahipId)
    {
        var hayvanlar = await _db.EvcilHayvanlar.Where(h => h.SahipId == sahipId).OrderBy(h => h.Ad).ToListAsync();
        var hizmetler = await _db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).ToListAsync();
        vm.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", vm.EvcilHayvanId);
        vm.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} ₺)" }),
            "Id", "Metin", vm.HizmetId);
    }

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(int? hayvanId, int? hizmetId)
    {
        var uid = _erisim.KullaniciId(User)!;
        if (!await _db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uid))
        {
            TempData["Hata"] = "Randevu almadan önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvanlar");
        }

        var vm = new RandevuFormViewModel
        {
            EvcilHayvanId = hayvanId ?? 0,
            HizmetId = hizmetId ?? 0,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await ListeleriDoldurAsync(vm, uid);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(RandevuFormViewModel vm)
    {
        var uid = _erisim.KullaniciId(User)!;
        if (ModelState.IsValid)
        {
            var sonuc = await _randevuService.OlusturAsync(IstegeCevir(vm), uid);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Hekim onayladığında durumu 'Onaylandı' olacaktır.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Veri!.Id });
            }
            // Uygun değilse kullanıcı NEDENİYLE birlikte uyarılır
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        await ListeleriDoldurAsync(vm, uid);
        return View(vm);
    }

    private static RandevuIstegi IstegeCevir(RandevuFormViewModel vm) => new()
    {
        EvcilHayvanId = vm.EvcilHayvanId,
        HizmetId = vm.HizmetId,
        VeterinerId = vm.VeterinerId,
        Baslangic = vm.Tarih!.Value.ToDateTime(TimeOnly.ParseExact(vm.Saat!, "HH:mm")),
        SahipNotu = vm.SahipNotu
    };

    // ---------------- DÜZENLE (sadece "Bekliyor") ----------------
    private async Task<Randevu?> DuzenlenebilirRandevuAsync(int id)
    {
        var uid = _erisim.KullaniciId(User);
        bool admin = User.IsInRole(Roller.Admin);
        return await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id && (admin || r.EvcilHayvan!.SahipId == uid));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var r = await DuzenlenebilirRandevuAsync(id);
        if (r == null) return NotFound();
        if (r.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece onay bekleyen randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new RandevuFormViewModel
        {
            Id = r.Id,
            EvcilHayvanId = r.EvcilHayvanId,
            HizmetId = r.HizmetId,
            VeterinerId = r.VeterinerId,
            Tarih = DateOnly.FromDateTime(r.BaslangicZamani),
            Saat = r.BaslangicZamani.ToString("HH:mm"),
            SahipNotu = r.SahipNotu
        };
        await ListeleriDoldurAsync(vm, r.EvcilHayvan!.SahipId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RandevuFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        var r = await DuzenlenebilirRandevuAsync(id);
        if (r == null) return NotFound();

        if (ModelState.IsValid)
        {
            // Admin düzenliyorsa sahip kontrolü servis içinde randevunun sahibine göre yapılır
            string? sahipId = User.IsInRole(Roller.Admin) ? null : _erisim.KullaniciId(User);
            var sonuc = await _randevuService.GuncelleAsync(id, IstegeCevir(vm), sahipId);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        await ListeleriDoldurAsync(vm, r.EvcilHayvan!.SahipId);
        return View(vm);
    }

    // ---------------- SİL ----------------
    // Admin her randevuyu silebilir; üye sadece aktif olmayan (bekleyen/iptal/red) randevusunu silebilir.
    private async Task<Randevu?> SilinebilirRandevuAsync(int id)
    {
        var r = await (await _erisim.RandevularAsync(User))
            .Include(x => x.EvcilHayvan).Include(x => x.Veteriner).Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return null;
        if (User.IsInRole(Roller.Admin)) return r;
        bool sahip = r.EvcilHayvan!.SahipId == _erisim.KullaniciId(User);
        bool silinebilir = r.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.IptalEdildi or RandevuDurumu.Reddedildi;
        return sahip && silinebilir ? r : null;
    }

    public async Task<IActionResult> Delete(int id)
    {
        var r = await SilinebilirRandevuAsync(id);
        return r == null ? NotFound() : View(r);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var r = await SilinebilirRandevuAsync(id);
        if (r == null) return NotFound();
        _db.Randevular.Remove(r);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- ONAY MEKANİZMASI ----------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi, null, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public Task<IActionResult> Reddet(int id, string? redNedeni) => DurumDegistir(id, RandevuDurumu.Reddedildi, redNedeni, "Randevu reddedildi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Iptal(int id) => DurumDegistir(id, RandevuDurumu.IptalEdildi, null, "Randevu iptal edildi.");

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum, string? aciklama, string basariMesaji)
    {
        var sonuc = await _randevuService.DurumDegistirAsync(id, durum, User, aciklama);
        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- MUAYENE NOTU (hekim) ----------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu, User);
        if (sonuc.Basarili) TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id });
    }
}
