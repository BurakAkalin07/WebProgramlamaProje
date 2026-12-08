using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Veteriner")]
public class VeterinerPaneliController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VeterinerPaneliController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Sadece giriş yapan veterinerin kendi randevuları
    private IQueryable<Randevu> KendiRandevularim()
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        return _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Where(r => r.Veteriner!.KullaniciId == kullaniciId);
    }

    public async Task<IActionResult> Index()
    {
        var liste = await KendiRandevularim()
            .OrderBy(r => r.Durum == RandevuDurum.Bekliyor ? 0 : 1)
            .ThenBy(r => r.Baslangic)
            .ToListAsync();

        return View(liste);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var randevu = await KendiRandevularim().FirstOrDefaultAsync(r => r.Id == id);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await KendiRandevularim().FirstOrDefaultAsync(r => r.Id == id);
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

    private static string? TamamlanabilirMi(Randevu randevu)
    {
        if (randevu.Durum != RandevuDurum.Onaylandi)
            return "Sadece onaylanmış randevular tamamlanabilir.";

        if (randevu.Baslangic.Date > DateTime.Today)
            return "Randevu gününden önce tamamlanamaz.";

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await KendiRandevularim().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        var hata = TamamlanabilirMi(randevu);
        if (hata != null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        return View(new RandevuTamamlaViewModel
        {
            Id = randevu.Id,
            HayvanAdi = randevu.EvcilHayvan?.Ad ?? "",
            HizmetAdi = randevu.Hizmet?.Ad ?? "",
            Baslangic = randevu.Baslangic,
            MuayeneNotu = randevu.MuayeneNotu ?? ""
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, RandevuTamamlaViewModel model)
    {
        if (id != model.Id) return NotFound();

        var randevu = await KendiRandevularim().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        var hata = TamamlanabilirMi(randevu);
        if (hata != null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            model.HayvanAdi = randevu.EvcilHayvan?.Ad ?? "";
            model.HizmetAdi = randevu.Hizmet?.Ad ?? "";
            model.Baslangic = randevu.Baslangic;
            return View(model);
        }

        randevu.MuayeneNotu = model.MuayeneNotu.Trim();
        randevu.Durum = RandevuDurum.Tamamlandi;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu tamamlandı, muayene notu kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}