using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.Services;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class RandevularController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly IRandevuServisi _randevuServisi;

    public RandevularController(UygulamaDbContext db,
                                UserManager<Kullanici> kullaniciYoneticisi,
                                IRandevuServisi randevuServisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
    }

    private async Task FormuYukle(RandevuAlViewModel model)
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        model.Hayvanlar = await _db.EvcilHayvanlar
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .ToListAsync();
        model.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<IActionResult> Index()
    {
        var sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        }

        var liste = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(liste);
    }

    [Authorize(Roles = "Uye")]
    [HttpGet]
    public async Task<IActionResult> Al()
    {
        var model = new RandevuAlViewModel();
        await FormuYukle(model);
        return View(model);
    }

    [Authorize(Roles = "Uye")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        DateTime baslangic = default;

        if (ModelState.IsValid)
        {
            var metin = $"{model.Tarih!.Value:yyyy-MM-dd} {model.Saat}";
            if (!DateTime.TryParseExact(metin, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out baslangic))
                ModelState.AddModelError(nameof(model.Saat), "Geçerli bir saat seçiniz.");
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuServisi.OlusturAsync(
                _kullaniciYoneticisi.GetUserId(User)!,
                model.EvcilHayvanId, model.HizmetId, model.VeterinerId, baslangic);

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu talebiniz alındı, onay bekleniyor.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", sonuc.Hata ?? "Randevu oluşturulamadı.");
        }

        await FormuYukle(model);
        return View(model);
    }

    
    [Authorize(Roles = "Uye")]
    [HttpGet]
    public async Task<IActionResult> VeterinerleriGetir(int hizmetId)
    {
        var liste = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad, v.UzmanlikAlani })
            .ToListAsync();

        return Json(liste);
    }

    
    [Authorize(Roles = "Uye")]
    [HttpGet]
    public async Task<IActionResult> SaatleriGetir(int veterinerId, int hizmetId, DateTime tarih)
    {
        var saatler = await _randevuServisi.UygunSaatleriGetirAsync(veterinerId, hizmetId, tarih);
        return Json(saatler.Select(s => s.ToString("HH:mm")));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sorgu = _db.Randevular.Include(r => r.EvcilHayvan).AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        }

        var randevu = await sorgu.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurum.Bekliyor && randevu.Durum != RandevuDurum.Onaylandi)
        {
            TempData["Hata"] = "Sadece bekleyen veya onaylanmış randevular iptal edilebilir.";
            return RedirectToAction(nameof(Index));
        }

        if (randevu.Baslangic <= DateTime.Now)
        {
            TempData["Hata"] = "Zamanı geçmiş randevu iptal edilemez.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurum.Iptal;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurum.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular onaylanabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (randevu.Baslangic <= DateTime.Now)
        {
            TempData["Hata"] = "Zamanı geçmiş randevu onaylanamaz.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurum.Onaylandi;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurum.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular reddedilebilir.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurum.Reddedildi;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }
}