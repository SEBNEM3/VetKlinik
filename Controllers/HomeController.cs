using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await _db.Klinikler.FirstOrDefaultAsync(),
            Hizmetler = await _db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).ToListAsync(),
            Veterinerler = await _db.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync()
        };
        return View(model);
    }

    /// <summary>404, 403 gibi durum kodları için kullanıcı dostu sayfa.</summary>
    public IActionResult Durum(int id)
    {
        ViewBag.Kod = id;
        return View();
    }

    public IActionResult Error() => View();
}
