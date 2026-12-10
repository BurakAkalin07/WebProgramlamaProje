using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace WebProgramlamaProje.Controllers.Api;

[ApiController]
public abstract class ApiTabanController : ControllerBase
{
    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    protected string KullaniciRolu =>
        User.IsInRole("Admin") ? "Admin" :
        User.IsInRole("Veteriner") ? "Veteriner" : "Uye";
}