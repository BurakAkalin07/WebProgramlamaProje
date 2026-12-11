using Microsoft.EntityFrameworkCore;
using WebProgramlamaProje.Data;
using WebProgramlamaProje.Dtos;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Services;

public interface IKlinikSorguServisi
{
    Task<List<VeterinerDto>> VeterinerleriListeleAsync();
    Task<List<UygunVeterinerDto>?> UygunVeterinerleriGetirAsync(int hizmetId, DateTime tarih);
    Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string kullaniciId, string rol);
    Task<List<HizmetRaporuDto>> HizmetRaporuAsync();
    Task<RandevuDto?> RandevuGetirAsync(int id, string kullaniciId, string rol);
    Task<List<HizmetDto>> HizmetleriListeleAsync();
    Task<List<HayvanOzetDto>> HayvanlariAdaGoreGetirAsync(string sahipId, string ad);
}

public class KlinikSorguServisi : IKlinikSorguServisi
{
    private readonly UygulamaDbContext _db;
    private readonly IRandevuServisi _randevuServisi;

    public KlinikSorguServisi(UygulamaDbContext db, IRandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    public async Task<List<VeterinerDto>> VeterinerleriListeleAsync()
    {
        return await _db.Veterinerler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.UzmanlikAlani,
                v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()))
            .ToListAsync();
    }

    public async Task<List<UygunVeterinerDto>?> UygunVeterinerleriGetirAsync(int hizmetId, DateTime tarih)
    {
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return null;

        var adaylar = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad, v.UzmanlikAlani })
            .ToListAsync();

        var sonuc = new List<UygunVeterinerDto>();
        foreach (var v in adaylar)
        {
            var saatler = await _randevuServisi.UygunSaatleriGetirAsync(v.Id, hizmetId, tarih);
            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto(
                    v.Id, v.AdSoyad, v.UzmanlikAlani,
                    saatler.Select(s => s.ToString("HH:mm")).ToList()));
            }
        }

        return sonuc;
    }

    public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string kullaniciId, string rol)
    {
        var hayvanSorgu = _db.EvcilHayvanlar.Where(e => e.Id == evcilHayvanId);
        if (rol == "Uye")
            hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == kullaniciId);

        var hayvan = await hayvanSorgu.Select(e => new { e.Id, e.Ad }).FirstOrDefaultAsync();
        if (hayvan == null) return null;

        var bugun = DateTime.Today;

        var gecmis = await _db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == evcilHayvanId && a.YapilmaTarihi <= bugun)
            .OrderByDescending(a => a.YapilmaTarihi)
            .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi))
            .ToListAsync();

        var yaklasan = await _db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == evcilHayvanId
                     && a.SonrakiDozTarihi != null
                     && a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi))
            .ToListAsync();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }

    public async Task<List<HizmetRaporuDto>> HizmetRaporuAsync()
    {
        var kayitlar = await _db.Randevular
            .Where(r => r.Durum != RandevuDurum.Iptal && r.Durum != RandevuDurum.Reddedildi)
            .Select(r => new { r.HizmetId, r.Durum, r.Ucret })
            .ToListAsync();

        var hizmetler = await _db.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad })
            .ToListAsync();

        return hizmetler.Select(h =>
        {
            var ilgili = kayitlar.Where(k => k.HizmetId == h.Id).ToList();
            var tamamlanan = ilgili.Where(k => k.Durum == RandevuDurum.Tamamlandi).ToList();
            return new HizmetRaporuDto(h.Id, h.Ad, ilgili.Count, tamamlanan.Count, tamamlanan.Sum(k => k.Ucret));
        }).ToList();
    }

    // Admin hepsini, veteriner kendi randevularını, üye kendi hayvanlarının randevularını görür
    public async Task<RandevuDto?> RandevuGetirAsync(int id, string kullaniciId, string rol)
    {
        var sorgu = _db.Randevular.Where(r => r.Id == id);

        if (rol == "Veteriner")
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        else if (rol == "Uye")
            sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);

        return await sorgu
            .Select(r => new RandevuDto(
                r.Id,
                r.EvcilHayvan!.Ad,
                r.Hizmet!.Ad,
                r.Veteriner!.AdSoyad,
                r.Baslangic,
                r.Bitis,
                r.SureDakika,
                r.Ucret,
                r.Durum.ToString()))
            .FirstOrDefaultAsync();
    }

    public async Task<List<HizmetDto>> HizmetleriListeleAsync()
    {
        return await _db.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToListAsync();
    }

    // Sadece verilen kullanıcının hayvanları arasında, büyük/küçük harf fark etmeksizin ada göre arar
    public async Task<List<HayvanOzetDto>> HayvanlariAdaGoreGetirAsync(string sahipId, string ad)
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(e => e.SahipId == sahipId)
            .Select(e => new HayvanOzetDto(e.Id, e.Ad))
            .ToListAsync();

        return hayvanlar
            .Where(h => string.Equals(h.Ad, ad.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}