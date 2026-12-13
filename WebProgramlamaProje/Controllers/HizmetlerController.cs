using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetlerController : Controller
{
    private readonly UygulamaDbContext _db;

    public HizmetlerController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    [HttpGet]
    public IActionResult Olustur() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur([Bind("Ad,SureDakika,Ucret")] Hizmet hizmet)
    {
        hizmet.Ad = hizmet.Ad?.Trim() ?? "";
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad))
            ModelState.AddModelError(nameof(hizmet.Ad), "Bu adla bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(hizmet);

        hizmet.KlinikId = (await _db.Klinikler.FirstAsync()).Id;
        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,SureDakika,Ucret")] Hizmet form)
    {
        if (id != form.Id) return NotFound();

        form.Ad = form.Ad?.Trim() ?? "";
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == form.Ad && h.Id != id))
            ModelState.AddModelError(nameof(form.Ad), "Bu adla başka bir hizmet zaten var.");

        if (!ModelState.IsValid) return View(form);

        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        hizmet.Ad = form.Ad;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}