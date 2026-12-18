using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

/// <summary>
/// Kullanıcı profili ve MCP (yapay zekâ asistanı) bağlantı anahtarı yönetimi.
/// Anahtar sadece oluşturulduğu anda BİR KEZ gösterilir; veritabanında özeti (hash) saklanır.
/// </summary>
[Authorize]
public class ProfilController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    public ProfilController(UserManager<AppUser> userManager) => _userManager = userManager;

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        ViewBag.Roller = string.Join(", ", await _userManager.GetRolesAsync(user));
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarOlustur()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var anahtar = TokenYardimcisi.Uret();
        user.McpTokenHash = TokenYardimcisi.Hashle(anahtar);
        await _userManager.UpdateAsync(user);

        TempData["YeniAnahtar"] = anahtar; // sadece bir sonraki sayfada bir kez görünür
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        user.McpTokenHash = null;
        await _userManager.UpdateAsync(user);
        TempData["Basari"] = "MCP anahtarı iptal edildi. Eski anahtarla artık bağlanılamaz.";
        return RedirectToAction(nameof(Index));
    }
}
