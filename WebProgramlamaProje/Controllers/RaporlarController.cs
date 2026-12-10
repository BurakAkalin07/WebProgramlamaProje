using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebProgramlamaProje.Controllers;

[Authorize(Roles = "Admin")]
public class RaporlarController : Controller
{
    public IActionResult Index() => View();
}