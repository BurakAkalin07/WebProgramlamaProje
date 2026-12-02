using Microsoft.AspNetCore.Identity;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Data;

public static class VeriTohumlayici
{
    public static async Task BaslatAsync(IServiceProvider sp)
    {
        var rolYoneticisi = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = sp.GetRequiredService<UserManager<Kullanici>>();

        foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        const string adminEposta = "b241210095@sakarya.edu.tr";
        const string adminSifre = "sau";

        var admin = await kullaniciYoneticisi.FindByEmailAsync(adminEposta);
        if (admin == null)
        {
            admin = new Kullanici
            {
                UserName = adminEposta,
                Email = adminEposta,
                AdSoyad = "Sistem Yoneticisi",
                EmailConfirmed = true
            };

            var sonuc = await kullaniciYoneticisi.CreateAsync(admin, adminSifre);
            if (sonuc.Succeeded)
                await kullaniciYoneticisi.AddToRoleAsync(admin, "Admin");
        }
    }
}