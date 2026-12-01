using Microsoft.AspNetCore.Identity;

namespace WebProgramlamaProje.Models;

public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = "";
}