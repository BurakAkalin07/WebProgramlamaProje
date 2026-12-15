using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;
using WebProgramlamaProje.ViewModels;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Admin")]
public class YonetimController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public YonetimController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<IActionResult> Index()
    {
        var model = new YonetimPaneliViewModel
        {
            ToplamRandevu = await _db.Randevular.CountAsync(),
            BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurum.Bekliyor),
            OnayliRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurum.Onaylandi),
            TamamlananRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurum.Tamamlandi),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            EvcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            UyeSayisi = (await _kullaniciYoneticisi.GetUsersInRoleAsync("Uye")).Count,
            BekleyenListe = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.Durum == RandevuDurum.Bekliyor)
                .OrderBy(r => r.Baslangic)
                .Take(5)
                .ToListAsync()
        };

        return View(model);
    }
}