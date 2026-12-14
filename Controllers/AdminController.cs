using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>Admin paneli: özet, klinik ayarları, rapor, kullanıcılar.</summary>
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public AdminController(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        var bugunTarih = DateOnly.FromDateTime(bugun);
        var otuzGunSonra = bugunTarih.AddDays(30);

        var uyeler = await _userManager.GetUsersInRoleAsync(Roller.Uye);

        // Bu ayın tamamlanan randevu ücretleri (decimal toplamı bellekte)
        var buAyUcretler = await _db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi && r.BaslangicZamani >= ayBasi && r.BaslangicZamani < yarin)
            .Select(r => r.Ucret)
            .ToListAsync();

        var model = new AdminPanelViewModel
        {
            UyeSayisi = uyeler.Count,
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(h => h.Aktif),
            BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BugunkuRandevu = await _db.Randevular.CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                                                                 && (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Bekliyor)),
            YaklasanAsiSayisi = await _db.AsiKayitlari.CountAsync(a => a.SonrakiDozTarihi >= bugunTarih && a.SonrakiDozTarihi <= otuzGunSonra),
            BuAyCiro = buAyUcretler.Sum(),
            SonBekleyenler = await _db.Randevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .Include(r => r.EvcilHayvan).Include(r => r.Veteriner).Include(r => r.Hizmet)
                .OrderBy(r => r.BaslangicZamani)
                .Take(10)
                .ToListAsync()
        };
        return View(model);
    }

    // ---- Klinik bilgileri ve çalışma saatleri ----
    [HttpGet]
    public async Task<IActionResult> KlinikAyarlari()
    {
        var klinik = await _db.Klinikler.FirstOrDefaultAsync() ?? new Klinik { Ad = "Veteriner Kliniği" };
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikAyarlari([Bind("Id,Ad,Adres,Telefon,Email,AcilisSaati,KapanisSaati")] Klinik model)
    {
        if (!ModelState.IsValid) return View(model);

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            model.Id = 0;
            _db.Klinikler.Add(model);
        }
        else
        {
            klinik.Ad = model.Ad;
            klinik.Adres = model.Adres;
            klinik.Telefon = model.Telefon;
            klinik.Email = model.Email;
            klinik.AcilisSaati = model.AcilisSaati;
            klinik.KapanisSaati = model.KapanisSaati;
        }
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri kaydedildi.";
        return RedirectToAction(nameof(KlinikAyarlari));
    }

    // ---- Rapor sayfası: veriyi tarayıcıdan REST API'ye (jQuery AJAX) istek atarak çeker ----
    public IActionResult Rapor() => View();

    // ---- Kullanıcı listesi ----
    public async Task<IActionResult> Kullanicilar()
    {
        var kullanicilar = await _db.Users
            .OrderBy(u => u.AdSoyad)
            .Select(u => new { u.Id, u.AdSoyad, u.Email, u.KayitTarihi, HayvanSayisi = u.EvcilHayvanlar.Count })
            .ToListAsync();

        // Kullanıcı-rol eşleşmeleri (AspNetUserRoles + AspNetRoles) LINQ join ile
        var rolEslesmeleri = await (from ur in _db.UserRoles
                                    join r in _db.Roles on ur.RoleId equals r.Id
                                    select new { ur.UserId, r.Name }).ToListAsync();

        var liste = kullanicilar.Select(u => new KullaniciSatiri
        {
            Id = u.Id,
            AdSoyad = u.AdSoyad,
            Email = u.Email ?? "",
            KayitTarihi = u.KayitTarihi,
            HayvanSayisi = u.HayvanSayisi,
            Roller = string.Join(", ", rolEslesmeleri.Where(x => x.UserId == u.Id).Select(x => x.Name))
        }).ToList();

        return View(liste);
    }
}
