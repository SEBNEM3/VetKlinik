using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>Giriş, kayıt (üye olma) ve çıkış işlemleri — ASP.NET Core Identity ile.</summary>
public class AccountController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new GirisViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(GirisViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Açık yönlendirme (open redirect) saldırısına karşı sadece yerel adrese dön
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null && await _userManager.IsInRoleAsync(user, Roller.Admin))
            return RedirectToAction("Index", "Admin");
        return RedirectToAction("Index", "Randevular");
    }

    [HttpGet]
    public IActionResult Register() => View(new KayitViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };
        var sonuc = await _userManager.CreateAsync(user, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Code == "DuplicateUserName" || hata.Code == "DuplicateEmail"
                    ? "Bu e-posta ile zaten bir hesap var."
                    : hata.Description);
            return View(model);
        }

        // Kayıt olan herkes "Üye" (hayvan sahibi) rolündedir
        await _userManager.AddToRoleAsync(user, Roller.Uye);
        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Basari"] = "Kaydınız oluşturuldu. Şimdi evcil hayvanınızı ekleyebilirsiniz.";
        return RedirectToAction("Create", "EvcilHayvanlar");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
