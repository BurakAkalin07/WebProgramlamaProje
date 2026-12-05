using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Uye,Admin,Veteriner")]
public class AsiKayitlariController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public AsiKayitlariController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    
    private IQueryable<AsiKaydi> Erisilebilirler()
    {
        var sorgu = _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .ThenInclude(e => e!.Sahip)
            .AsQueryable();

        if (User.IsInRole("Admin") || User.IsInRole("Veteriner"))
            return sorgu;

        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        return sorgu.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
    }

    private async Task HayvanlariYukle(AsiKaydiFormViewModel model)
    {
        model.Hayvanlar = await _db.EvcilHayvanlar
            .Include(e => e.Sahip)
            .OrderBy(e => e.Ad)
            .ToListAsync();
    }

    private void TarihleriDogrula(AsiKaydiFormViewModel model)
    {
        if (model.YapilmaTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.YapilmaTarihi), "Yapılma tarihi gelecekte olamaz.");

        if (model.SonrakiDozTarihi != null && model.SonrakiDozTarihi.Value.Date <= model.YapilmaTarihi.Date)
            ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi yapılma tarihinden sonra olmalıdır.");
    }

    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        var sorgu = Erisilebilirler();
        if (evcilHayvanId != null)
            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId);

        var liste = await sorgu.OrderByDescending(a => a.YapilmaTarihi).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Yaklasan()
    {
        var bugun = DateTime.Today;
        var son = bugun.AddDays(30);

        var liste = await Erisilebilirler()
            .Where(a => a.SonrakiDozTarihi != null
                     && a.SonrakiDozTarihi >= bugun
                     && a.SonrakiDozTarihi <= son)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToListAsync();

        return View(liste);
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpGet]
    public async Task<IActionResult> Olustur(int? evcilHayvanId)
    {
        var model = new AsiKaydiFormViewModel { EvcilHayvanId = evcilHayvanId ?? 0 };
        await HayvanlariYukle(model);
        return View(model);
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(AsiKaydiFormViewModel model)
    {
        TarihleriDogrula(model);

        if (model.EvcilHayvanId > 0 && !await _db.EvcilHayvanlar.AnyAsync(e => e.Id == model.EvcilHayvanId))
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Seçilen evcil hayvan bulunamadı.");

        if (!ModelState.IsValid)
        {
            await HayvanlariYukle(model);
            return View(model);
        }

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi,
            YapilmaTarihi = model.YapilmaTarihi,
            SonrakiDozTarihi = model.SonrakiDozTarihi
        });
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await Erisilebilirler().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null) return NotFound();

        var model = new AsiKaydiFormViewModel
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            AsiAdi = kayit.AsiAdi,
            YapilmaTarihi = kayit.YapilmaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        };
        await HayvanlariYukle(model);
        return View(model);
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        TarihleriDogrula(model);

        if (model.EvcilHayvanId > 0 && !await _db.EvcilHayvanlar.AnyAsync(e => e.Id == model.EvcilHayvanId))
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Seçilen evcil hayvan bulunamadı.");

        if (!ModelState.IsValid)
        {
            await HayvanlariYukle(model);
            return View(model);
        }

        var kayit = await Erisilebilirler().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null) return NotFound();

        kayit.EvcilHayvanId = model.EvcilHayvanId;
        kayit.AsiAdi = model.AsiAdi;
        kayit.YapilmaTarihi = model.YapilmaTarihi;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await Erisilebilirler().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null) return NotFound();
        return View(kayit);
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var kayit = await Erisilebilirler().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null) return NotFound();

        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}