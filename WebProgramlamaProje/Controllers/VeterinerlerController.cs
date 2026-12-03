using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerlerController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VeterinerlerController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private async Task HizmetleriYukle(VeterinerFormViewModel model)
    {
        model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        var model = new VeterinerFormViewModel();
        await HizmetleriYukle(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(VeterinerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await HizmetleriYukle(model);
            return View(model);
        }

        var kullanici = new Kullanici
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad,
            EmailConfirmed = true
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Description);
            await HizmetleriYukle(model);
            return View(model);
        }

        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Veteriner");

        var hizmetler = await _db.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .ToListAsync();

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            UzmanlikAlani = model.UzmanlikAlani,
            KlinikId = (await _db.Klinikler.FirstAsync()).Id,
            KullaniciId = kullanici.Id,
            Hizmetler = hizmetler
        };

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await HizmetleriYukle(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        // Düzenlemede e-posta ve şifre formda yok, bu alanların kuralını yok say
        ModelState.Remove(nameof(model.Eposta));
        ModelState.Remove(nameof(model.Sifre));

        if (!ModelState.IsValid)
        {
            await HizmetleriYukle(model);
            return View(model);
        }

        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.UzmanlikAlani = model.UzmanlikAlani;

        var hizmetler = await _db.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .ToListAsync();
        veteriner.Hizmetler.Clear();
        foreach (var h in hizmetler)
            veteriner.Hizmetler.Add(h);

        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinere ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = veteriner.KullaniciId;
        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        if (kullaniciId != null)
        {
            var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
            if (kullanici != null)
                await _kullaniciYoneticisi.DeleteAsync(kullanici);
        }

        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }
}