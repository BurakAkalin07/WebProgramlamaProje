using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlamaProje.Dtos;
using WebProgramlamaProje.Services;

namespace WebProgramlamaProje.Controllers.Api;

[Route("api/veterinerler")]
[Authorize]
public class VeterinerlerApiController : ApiTabanController
{
    private readonly IKlinikSorguServisi _sorgu;

    public VeterinerlerApiController(IKlinikSorguServisi sorgu)
    {
        _sorgu = sorgu;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele()
    {
        return Ok(await _sorgu.VeterinerleriListeleAsync());
    }

    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        if (tarih.Date < DateTime.Today)
            return BadRequest(new { hata = "Tarih bugünden önce olamaz." });

        var sonuc = await _sorgu.UygunVeterinerleriGetirAsync(hizmetId, tarih);
        if (sonuc == null)
            return NotFound(new { hata = "Hizmet bulunamadı." });

        return Ok(sonuc);
    }
}