using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlamaProje.Dtos;
using WebProgramlamaProje.Services;

namespace WebProgramlamaProje.Controllers.Api;

[Route("api/raporlar")]
[Authorize(Roles = "Admin")]
public class RaporlarApiController : ApiTabanController
{
    private readonly IKlinikSorguServisi _sorgu;

    public RaporlarApiController(IKlinikSorguServisi sorgu)
    {
        _sorgu = sorgu;
    }

    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> HizmetRaporu()
    {
        return Ok(await _sorgu.HizmetRaporuAsync());
    }
}