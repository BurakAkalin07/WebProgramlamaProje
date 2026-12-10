using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlamaProje.Dtos;
using WebProgramlamaProje.Services;

namespace WebProgramlamaProje.Controllers.Api;

[Route("api/evcil-hayvanlar")]
[Authorize]
public class EvcilHayvanlarApiController : ApiTabanController
{
    private readonly IKlinikSorguServisi _sorgu;

    public EvcilHayvanlarApiController(IKlinikSorguServisi sorgu)
    {
        _sorgu = sorgu;
    }

    [HttpGet("{id:int}/asi-takvimi")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var sonuc = await _sorgu.AsiTakvimiGetirAsync(id, KullaniciId, KullaniciRolu);
        if (sonuc == null)
            return NotFound(new { hata = "Evcil hayvan bulunamadı." });

        return Ok(sonuc);
    }
}