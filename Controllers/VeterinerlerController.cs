using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Veteriner hekim CRUD (sadece Admin). Müsaitlik saatleri MusaitlikController'da.
/// </summary>
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IErisimService _erisim;

    public VeterinerlerController(AppDbContext db, UserManager<AppUser> userManager, IErisimService erisim)
    {
        _db = db;
        _userManager = userManager;
        _erisim = erisim;
    }

    public async Task<IActionResult> Index(int? uzmanlikId)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsQueryable();
        if (uzmanlikId.HasValue)
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId));

        ViewBag.Uzmanliklar = await _db.UzmanlikAlanlari.OrderBy(u => u.Ad).ToListAsync();
        ViewBag.SeciliUzmanlik = uzmanlikId;
        return View(await sorgu.OrderBy(v => v.AdSoyad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var v = await _db.Veterinerler
            .Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).Include(x => x.MusaitlikSaatleri)
            .Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(v);
    }

    private async Task ListeleriDoldurAsync(VeterinerFormViewModel vm)
    {
        vm.TumUzmanliklar = await _db.UzmanlikAlanlari.OrderBy(u => u.Ad).ToListAsync();
        vm.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<IActionResult> Create()
    {
        var vm = new VeterinerFormViewModel();
        await ListeleriDoldurAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel vm)
    {
        if (!string.IsNullOrEmpty(vm.GirisSifresi) && await _userManager.FindByEmailAsync(vm.Email) != null)
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta ile zaten bir kullanıcı hesabı var.");
        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync(vm);
            return View(vm);
        }

        var vet = new Veteriner
        {
            AdSoyad = vm.AdSoyad,
            Unvan = vm.Unvan,
            Telefon = vm.Telefon,
            Email = vm.Email,
            Biyografi = vm.Biyografi,
            Uzmanliklar = await _db.UzmanlikAlanlari.Where(u => vm.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync(),
            Hizmetler = await _db.Hizmetler.Where(h => vm.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync()
        };

        // Şifre girildiyse hekime "Veteriner" rolünde giriş hesabı açılır
        if (!string.IsNullOrEmpty(vm.GirisSifresi))
        {
            var user = new AppUser { UserName = vm.Email, Email = vm.Email, AdSoyad = vm.AdSoyad, EmailConfirmed = true };
            var sonuc = await _userManager.CreateAsync(user, vm.GirisSifresi);
            if (!sonuc.Succeeded)
            {
                foreach (var e in sonuc.Errors) ModelState.AddModelError(string.Empty, e.Description);
                await ListeleriDoldurAsync(vm);
                return View(vm);
            }
            await _userManager.AddToRoleAsync(user, Roller.Veteriner);
            vet.KullaniciId = user.Id;
        }

        _db.Veterinerler.Add(vet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{vet.TamAd} eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
        return RedirectToAction("Index", "Musaitlik", new { id = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var v = await _db.Veterinerler.Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        var vm = new VeterinerFormViewModel
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            Unvan = v.Unvan,
            Telefon = v.Telefon,
            Email = v.Email,
            Biyografi = v.Biyografi,
            SeciliUzmanlikIdleri = v.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList(),
            HesabiVar = v.KullaniciId != null
        };
        await ListeleriDoldurAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        var v = await _db.Veterinerler.Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        vm.HesabiVar = v.KullaniciId != null;

        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync(vm);
            return View(vm);
        }

        v.AdSoyad = vm.AdSoyad;
        v.Unvan = vm.Unvan;
        v.Telefon = vm.Telefon;
        v.Email = vm.Email;
        v.Biyografi = vm.Biyografi;

        // Çoka-çok ilişkileri yeniden kur: EF Core ara tablodaki satırları kendisi ekler/siler
        v.Uzmanliklar.Clear();
        foreach (var u in await _db.UzmanlikAlanlari.Where(u => vm.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync())
            v.Uzmanliklar.Add(u);
        v.Hizmetler.Clear();
        foreach (var h in await _db.Hizmetler.Where(h => vm.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync())
            v.Hizmetler.Add(h);

        // Hesabı yoksa ve şifre girildiyse şimdi hesap aç
        if (v.KullaniciId == null && !string.IsNullOrEmpty(vm.GirisSifresi))
        {
            if (await _userManager.FindByEmailAsync(vm.Email) != null)
            {
                ModelState.AddModelError(nameof(vm.Email), "Bu e-posta ile zaten bir kullanıcı hesabı var.");
                await ListeleriDoldurAsync(vm);
                return View(vm);
            }
            var user = new AppUser { UserName = vm.Email, Email = vm.Email, AdSoyad = vm.AdSoyad, EmailConfirmed = true };
            var sonuc = await _userManager.CreateAsync(user, vm.GirisSifresi);
            if (sonuc.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, Roller.Veteriner);
                v.KullaniciId = user.Id;
            }
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var v = await _db.Veterinerler.Include(x => x.Uzmanliklar).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(v);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var v = await _db.Veterinerler.FindAsync(id);
        if (v == null) return NotFound();
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu hekime ait randevular bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = v.KullaniciId;
        _db.Veterinerler.Remove(v); // müsaitlik saatleri cascade ile silinir
        await _db.SaveChangesAsync();

        if (kullaniciId != null)
        {
            var user = await _userManager.FindByIdAsync(kullaniciId);
            if (user != null) await _userManager.DeleteAsync(user);
        }
        TempData["Basari"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }
}
