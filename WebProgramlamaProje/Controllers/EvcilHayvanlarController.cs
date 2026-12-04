using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class EvcilHayvanlarController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public EvcilHayvanlarController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private IQueryable<EvcilHayvan> Erisilebilirler()
    {
        var sorgu = _db.EvcilHayvanlar.Include(e => e.Sahip).AsQueryable();
        if (User.IsInRole("Admin"))
            return sorgu;

        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        return sorgu.Where(e => e.SahipId == kullaniciId);
    }

    public async Task<IActionResult> Index()
    {
        var liste = await Erisilebilirler().OrderBy(e => e.Ad).ToListAsync();
        return View(liste);
    }

    [Authorize(Roles = "Uye")]
    [HttpGet]
    public IActionResult Olustur() => View(new EvcilHayvanFormViewModel());

    [Authorize(Roles = "Uye")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (!ModelState.IsValid)
            return View(model);

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            SahipId = _kullaniciYoneticisi.GetUserId(User)!
        };

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await Erisilebilirler().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (model.DogumTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (!ModelState.IsValid)
            return View(model);

        var hayvan = await Erisilebilirler().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await Erisilebilirler().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var hayvan = await Erisilebilirler().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = "Randevusu olan bir hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }
}