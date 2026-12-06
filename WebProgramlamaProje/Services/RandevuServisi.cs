using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Services;

public record RandevuSonuc(bool Basarili, string? Hata, Randevu? Randevu);

public interface IRandevuServisi
{
    Task<List<DateTime>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime gun);
    Task<RandevuSonuc> OlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);
}

public class RandevuServisi : IRandevuServisi
{
    private const int AdimDakika = 30;
    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    // O veterinerin o gün çakışmaya sebep olabilecek (bekleyen veya onaylı) randevuları
    private async Task<List<Randevu>> AktifRandevularAsync(int veterinerId, DateTime gun)
    {
        var gunBasi = gun.Date;
        var gunSonu = gunBasi.AddDays(1);

        return await _db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                     && r.Baslangic >= gunBasi && r.Baslangic < gunSonu
                     && (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi))
            .ToListAsync();
    }

    public async Task<List<DateTime>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime gun)
    {
        var sonuc = new List<DateTime>();

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return sonuc;

        var hizmetiVeriyor = await _db.Veterinerler
            .AnyAsync(v => v.Id == veterinerId && v.Hizmetler.Any(h => h.Id == hizmetId));
        if (!hizmetiVeriyor) return sonuc;

        var haftaGunu = gun.DayOfWeek;
        var araliklar = await _db.Musaitlikler
            .Where(m => m.VeterinerId == veterinerId && m.Gun == haftaGunu)
            .ToListAsync();

        var randevular = await AktifRandevularAsync(veterinerId, gun);
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var simdi = DateTime.Now;

        foreach (var aralik in araliklar.OrderBy(a => a.Baslangic))
        {
            for (var t = aralik.Baslangic; t + sure <= aralik.Bitis; t += TimeSpan.FromMinutes(AdimDakika))
            {
                var bas = gun.Date + t;
                var bit = bas + sure;

                if (bas <= simdi) continue;
                if (randevular.Any(r => bas < r.Bitis && bit > r.Baslangic)) continue;

                sonuc.Add(bas);
            }
        }

        return sonuc;
    }

    public async Task<RandevuSonuc> OlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
        if (hayvan == null) return Hata("Evcil hayvan bulunamadı.");
   
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return Hata("Hizmet bulunamadı.");

        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return Hata("Veteriner bulunamadı.");
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return Hata("Seçilen veteriner bu hizmeti vermiyor.");

        if (baslangic <= DateTime.Now) return Hata("Randevu zamanı gelecekte olmalıdır.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date) return Hata("Randevu gün sınırını aşamaz.");

        var haftaGunu = baslangic.DayOfWeek;
        var araliklar = await _db.Musaitlikler
            .Where(m => m.VeterinerId == veterinerId && m.Gun == haftaGunu)
            .ToListAsync();

        var baslangicSaati = baslangic.TimeOfDay;
        var bitisSaati = bitis.TimeOfDay;
        if (!araliklar.Any(m => baslangicSaati >= m.Baslangic && bitisSaati <= m.Bitis))
            return Hata("Seçilen saat, veterinerin müsaitlik aralıklarına uymuyor.");

        var randevular = await AktifRandevularAsync(veterinerId, baslangic);
        if (randevular.Any(r => baslangic < r.Bitis && bitis > r.Baslangic))
            return Hata("Bu saatte veterinerin başka bir randevusu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = baslangic,
            Bitis = bitis,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurum.Bekliyor
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        return new RandevuSonuc(true, null, randevu);
    }

    private static RandevuSonuc Hata(string mesaj) => new(false, mesaj, null);
}