using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>
/// YETKİ (Authorization) KURALLARI TEK YERDE:
/// "Bu kullanıcı hangi hayvanları / randevuları görebilir?" sorusunun cevabı.
///  - Admin      : hepsini
///  - Veteriner  : sadece kendisine gelen randevuları ve o randevulardaki hayvanları
///  - Üye        : sadece kendi hayvanlarını ve onların randevularını
/// Controller'lar kayıtları HER ZAMAN bu sorgular üzerinden arar. Böylece üye adres çubuğunda
/// id değiştirse bile başkasının kaydı sorguya hiç girmez => 404 alır.
/// </summary>
public interface IErisimService
{
    string? KullaniciId(ClaimsPrincipal user);
    Task<int?> VeterinerIdAsync(ClaimsPrincipal user);
    Task<IQueryable<EvcilHayvan>> HayvanlarAsync(ClaimsPrincipal user);
    Task<IQueryable<Randevu>> RandevularAsync(ClaimsPrincipal user);
}

public class ErisimService : IErisimService
{
    private readonly AppDbContext _db;
    public ErisimService(AppDbContext db) => _db = db;

    public string? KullaniciId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public async Task<int?> VeterinerIdAsync(ClaimsPrincipal user)
    {
        var uid = KullaniciId(user);
        if (uid == null) return null;
        return await _db.Veterinerler.Where(v => v.KullaniciId == uid).Select(v => (int?)v.Id).FirstOrDefaultAsync();
    }

    public async Task<IQueryable<EvcilHayvan>> HayvanlarAsync(ClaimsPrincipal user)
    {
        var uid = KullaniciId(user);
        if (uid == null) return _db.EvcilHayvanlar.Where(h => false);
        if (user.IsInRole(Roller.Admin)) return _db.EvcilHayvanlar;
        if (user.IsInRole(Roller.Veteriner))
        {
            var vid = await VeterinerIdAsync(user) ?? -1;
            return _db.EvcilHayvanlar.Where(h => h.Randevular.Any(r => r.VeterinerId == vid));
        }
        return _db.EvcilHayvanlar.Where(h => h.SahipId == uid);
    }

    public async Task<IQueryable<Randevu>> RandevularAsync(ClaimsPrincipal user)
    {
        var uid = KullaniciId(user);
        if (uid == null) return _db.Randevular.Where(r => false);
        if (user.IsInRole(Roller.Admin)) return _db.Randevular;
        if (user.IsInRole(Roller.Veteriner))
        {
            var vid = await VeterinerIdAsync(user) ?? -1;
            return _db.Randevular.Where(r => r.VeterinerId == vid);
        }
        return _db.Randevular.Where(r => r.EvcilHayvan!.SahipId == uid);
    }
}
