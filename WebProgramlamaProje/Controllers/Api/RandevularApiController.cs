using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlamaProje.Dtos;
using WebProgramlamaProje.Services;

namespace WebProgramlamaProje.Controllers.Api;

[Route("api/randevular")]
[Authorize]
public class RandevularApiController : ApiTabanController
{
    private readonly IRandevuServisi _randevuServisi;
    private readonly IKlinikSorguServisi _sorgu;

    public RandevularApiController(IRandevuServisi randevuServisi, IKlinikSorguServisi sorgu)
    {
        _randevuServisi = randevuServisi;
        _sorgu = sorgu;
    }

    [HttpGet("{id:int}", Name = "RandevuGetir")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _sorgu.RandevuGetirAsync(id, KullaniciId, KullaniciRolu);
        if (randevu == null)
            return NotFound(new { hata = "Randevu bulunamadı." });

        return Ok(randevu);
    }

    [HttpPost]
    [Authorize(Roles = "Uye")]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturIstegi istek)
    {
        var sonuc = await _randevuServisi.OlusturAsync(
            KullaniciId, istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic!.Value);

        if (!sonuc.Basarili)
            return BadRequest(new { hata = sonuc.Hata });

        var dto = await _sorgu.RandevuGetirAsync(sonuc.Randevu!.Id, KullaniciId, "Uye");
        return CreatedAtRoute("RandevuGetir", new { id = dto!.Id }, dto);
    }
}