using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using ModelContextProtocol.Server;
using WebProgramlamaProje.Services;

namespace WebProgramlamaProje.Mcp;

[McpServerToolType]
public class KlinikAraclari
{
    private static readonly string[] RandevuBicimleri =
    {
        "yyyy-MM-dd HH:mm", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss"
    };

    private readonly IKlinikSorguServisi _sorgu;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikAraclari(IKlinikSorguServisi sorgu, IRandevuServisi randevuServisi, IHttpContextAccessor httpContextAccessor)
    {
        _sorgu = sorgu;
        _randevuServisi = randevuServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? KullaniciId =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte sunulan hizmetleri numara, ad, süre (dakika) ve ücretle listeler. Diğer araçlardaki hizmetId değeri buradaki numaradır.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _sorgu.HizmetleriListeleAsync();
        if (hizmetler.Count == 0)
            return "Tanımlı hizmet yok.";

        var sb = new StringBuilder();
        foreach (var h in hizmetler)
            sb.AppendLine($"{h.Id}: {h.Ad} ({h.SureDakika} dk, {h.Ucret.ToString("N2", CultureInfo.InvariantCulture)} TL)");
        return sb.ToString();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet için verilen günde randevuya uygun veteriner hekimleri ve boş saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet numarası (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (örnek: 2026-12-14)")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih biçimi geçersiz. yyyy-MM-dd biçiminde yazın (örnek: 2026-12-14).";

        if (gun.Date < DateTime.Today)
            return "Geçmiş bir tarih için randevu alınamaz.";

        var sonuc = await _sorgu.UygunVeterinerleriGetirAsync(hizmetId, gun);
        if (sonuc == null)
            return $"{hizmetId} numaralı hizmet bulunamadı. Önce hizmetleri_listele aracını kullanın.";

        if (sonuc.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde bu hizmet için uygun veteriner veya boş saat yok.";

        var sb = new StringBuilder();
        sb.AppendLine($"{gun:dd.MM.yyyy} tarihindeki uygun saatler:");
        foreach (var v in sonuc)
            sb.AppendLine($"- Veteriner {v.VeterinerId}: {v.AdSoyad} ({v.UzmanlikAlani}): {string.Join(", ", v.UygunSaatler)}");
        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcıya ait bir evcil hayvanın geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (örnek: Pamuk)")] string hayvanAdi)
    {
        var kullaniciId = KullaniciId;
        if (kullaniciId == null)
            return "Kimlik doğrulanamadı.";

        var hayvanlar = await _sorgu.HayvanlariAdaGoreGetirAsync(kullaniciId, hayvanAdi);
        if (hayvanlar.Count == 0)
            return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";
        if (hayvanlar.Count > 1)
            return $"'{hayvanAdi}' adında birden fazla evcil hayvanınız var, işlem yapılamadı.";

        var takvim = await _sorgu.AsiTakvimiGetirAsync(hayvanlar[0].Id, kullaniciId, "Uye");
        if (takvim == null)
            return $"'{hayvanAdi}' için aşı bilgisi alınamadı.";

        if (takvim.Gecmis.Count == 0 && takvim.Yaklasan.Count == 0)
            return $"{takvim.HayvanAdi} için kayıtlı aşı yok.";

        var sb = new StringBuilder();
        sb.AppendLine($"{takvim.HayvanAdi} için aşı takvimi:");

        sb.AppendLine("Geçmiş aşılar:");
        if (takvim.Gecmis.Count == 0)
            sb.AppendLine("- Kayıt yok");
        foreach (var a in takvim.Gecmis)
            sb.AppendLine($"- {a.AsiAdi}: {a.YapilmaTarihi:dd.MM.yyyy}");

        sb.AppendLine("Yaklaşan aşılar:");
        if (takvim.Yaklasan.Count == 0)
            sb.AppendLine("- Yaklaşan aşı yok");
        foreach (var a in takvim.Yaklasan)
            sb.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi:dd.MM.yyyy}");

        return sb.ToString();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse veya çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (örnek: Pamuk)")] string hayvanAdi,
        [Description("Hizmet numarası (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Veteriner numarası (uygun_saatler aracından alınır)")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-dd HH:mm biçiminde (örnek: 2026-12-14 10:00)")] string baslangic)
    {
        var kullaniciId = KullaniciId;
        if (kullaniciId == null)
            return "Kimlik doğrulanamadı.";

        if (!DateTime.TryParseExact(baslangic.Trim(), RandevuBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return "Başlangıç zamanı geçersiz. yyyy-MM-dd HH:mm biçiminde yazın (örnek: 2026-12-14 10:00).";

        var hayvanlar = await _sorgu.HayvanlariAdaGoreGetirAsync(kullaniciId, hayvanAdi);
        if (hayvanlar.Count == 0)
            return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";
        if (hayvanlar.Count > 1)
            return $"'{hayvanAdi}' adında birden fazla evcil hayvanınız var, işlem yapılamadı.";

        var sonuc = await _randevuServisi.OlusturAsync(kullaniciId, hayvanlar[0].Id, hizmetId, veterinerId, zaman);
        if (!sonuc.Basarili)
            return $"Randevu oluşturulamadı: {sonuc.Hata}";

        var dto = await _sorgu.RandevuGetirAsync(sonuc.Randevu!.Id, kullaniciId, "Uye");
        if (dto == null)
            return "Randevu oluşturuldu ancak ayrıntıları alınamadı.";

        return $"Randevu talebiniz oluşturuldu (numara {dto.Id}, durum: Bekliyor, veteriner onayı bekleniyor). " +
               $"{dto.EvcilHayvan}, {dto.Hizmet}, {dto.Veteriner}, {dto.Baslangic:dd.MM.yyyy HH:mm}, " +
               $"{dto.SureDakika} dk, {dto.Ucret.ToString("N2", CultureInfo.InvariantCulture)} TL.";
    }
}