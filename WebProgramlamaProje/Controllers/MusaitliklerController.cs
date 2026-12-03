using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Admin")]
public class MusaitliklerController : Controller
{
    private readonly UygulamaDbContext _db;

    public MusaitliklerController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int veterinerId)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int veterinerId, DayOfWeek gun, TimeSpan baslangic, TimeSpan bitis)
    {
        var veteriner = await _db.Veterinerler.FindAsync(veterinerId);
        if (veteriner == null) return NotFound();

        var klinik = await _db.Klinikler.FirstAsync();
        string? hata = null;

        if (bitis <= baslangic)
        {
            hata = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
        }
        else if (baslangic < klinik.AcilisSaati || bitis > klinik.KapanisSaati)
        {
            hata = $"Saatler klinik çalışma saatleri içinde olmalıdır ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}).";
        }
        else
        {
            var ayniGun = await _db.Musaitlikler
                .Where(m => m.VeterinerId == veterinerId && m.Gun == gun)
                .ToListAsync();

            if (ayniGun.Any(m => baslangic < m.Bitis && bitis > m.Baslangic))
                hata = "Bu aralık, o gün için tanımlı başka bir aralıkla çakışıyor.";
        }

        if (hata != null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index), new { veterinerId });
        }

        _db.Musaitlikler.Add(new Musaitlik
        {
            VeterinerId = veterinerId,
            Gun = gun,
            Baslangic = baslangic,
            Bitis = bitis
        });
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _db.Musaitlikler.FindAsync(id);
        if (kayit == null) return NotFound();

        var veterinerId = kayit.VeterinerId;
        _db.Musaitlikler.Remove(kayit);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId });
    }
}