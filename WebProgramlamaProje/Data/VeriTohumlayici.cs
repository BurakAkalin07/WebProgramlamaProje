using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Data;

public static class VeriTohumlayici
{
    public static async Task BaslatAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<UygulamaDbContext>();
        await db.Database.MigrateAsync();

        var rolYoneticisi = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = sp.GetRequiredService<UserManager<Kullanici>>();

        foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        await HesapOlusturAsync(kullaniciYoneticisi, "b241210095@sakarya.edu.tr", "sau", "Sistem Yoneticisi", "Admin");

        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            klinik = new Klinik
            {
                Ad = "Sakarya Veteriner Kliniği",
                Adres = "Adapazarı, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            };
            db.Klinikler.Add(klinik);
            await db.SaveChangesAsync();
        }

        var mevcutDemoUye = await kullaniciYoneticisi.FindByEmailAsync("uye@vetklinik.com");
        if (mevcutDemoUye != null && mevcutDemoUye.AdSoyad == "Demo Üye")
        {
            mevcutDemoUye.AdSoyad = "Üye";
            await kullaniciYoneticisi.UpdateAsync(mevcutDemoUye);
        }

        if (await db.Hizmetler.AnyAsync() || await db.Veterinerler.AnyAsync())
            return;

        var hizmetler = new List<Hizmet>
        {
            new() { Ad = "Genel Muayene", SureDakika = 30, Ucret = 400m, KlinikId = klinik.Id },
            new() { Ad = "Aşı", SureDakika = 15, Ucret = 250m, KlinikId = klinik.Id },
            new() { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3500m, KlinikId = klinik.Id },
            new() { Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1200m, KlinikId = klinik.Id },
            new() { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 600m, KlinikId = klinik.Id }
        };
        db.Hizmetler.AddRange(hizmetler);
        await db.SaveChangesAsync();

        var vetHesabi = await HesapOlusturAsync(kullaniciYoneticisi, "ayse.demir@vetklinik.com", "vet123", "Dr. Ayşe Demir", "Veteriner");
        var veteriner = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Demir",
            UzmanlikAlani = "Küçük Hayvan",
            KlinikId = klinik.Id,
            KullaniciId = vetHesabi?.Id,
            Hizmetler = hizmetler
        };

        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            veteriner.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = new TimeSpan(9, 0, 0), Bitis = new TimeSpan(12, 0, 0) });
            veteriner.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = new TimeSpan(14, 0, 0), Bitis = new TimeSpan(18, 0, 0) });
        }
        db.Veterinerler.Add(veteriner);

        var uye = await HesapOlusturAsync(kullaniciYoneticisi, "uye@vetklinik.com", "uye123", "Üye", "Uye");
        if (uye != null)
        {
            var hayvan = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateTime(2022, 3, 15),
                Kilo = 4.2m,
                SahipId = uye.Id
            };
            hayvan.Asilar.Add(new AsiKaydi
            {
                AsiAdi = "Kuduz",
                YapilmaTarihi = DateTime.Today.AddDays(-30),
                SonrakiDozTarihi = DateTime.Today.AddDays(20)
            });
            db.EvcilHayvanlar.Add(hayvan);
        }

        await db.SaveChangesAsync();
    }

    private static async Task<Kullanici?> HesapOlusturAsync(
        UserManager<Kullanici> yonetici, string eposta, string sifre, string adSoyad, string rol)
    {
        var mevcut = await yonetici.FindByEmailAsync(eposta);
        if (mevcut != null) return mevcut;

        var kullanici = new Kullanici
        {
            UserName = eposta,
            Email = eposta,
            AdSoyad = adSoyad,
            EmailConfirmed = true
        };

        var sonuc = await yonetici.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded) return null;

        await yonetici.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}