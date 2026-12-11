using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlamaProje.Services;

namespace WebProgramlamaProje.Controllers;

[Authorize]
public class McpAnahtariController : Controller
{
    private readonly McpAnahtarServisi _anahtarServisi;

    public McpAnahtariController(McpAnahtarServisi anahtarServisi)
    {
        _anahtarServisi = anahtarServisi;
    }

    public IActionResult Index() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Olustur()
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        ViewBag.Anahtar = _anahtarServisi.Olustur(kullaniciId);
        ViewBag.Bitis = DateTime.Now.Add(McpAnahtarServisi.Omur);
        return View("Index");
    }
}