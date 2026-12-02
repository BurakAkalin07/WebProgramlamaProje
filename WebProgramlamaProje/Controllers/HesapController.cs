using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public HesapController(UserManager<Kullanici> kullaniciYoneticisi,
                           SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Uye");
            await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
            ModelState.AddModelError("", hata.Description);

        return View(model);
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError("", "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimEngellendi() => View();
}