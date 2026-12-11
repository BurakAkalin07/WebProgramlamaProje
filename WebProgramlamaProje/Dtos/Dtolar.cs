using System.ComponentModel.DataAnnotations;

namespace WebProgramlamaProje.Dtos;

public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlani, List<string> Hizmetler);

public record UygunVeterinerDto(int VeterinerId, string AdSoyad, string UzmanlikAlani, List<string> UygunSaatler);

public record AsiDto(int Id, string AsiAdi, DateTime YapilmaTarihi, DateTime? SonrakiDozTarihi);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record HizmetRaporuDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record RandevuDto(int Id, string EvcilHayvan, string Hizmet, string Veteriner,
                         DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret, string Durum);

public class RandevuOlusturIstegi
{
    [Range(1, int.MaxValue, ErrorMessage = "EvcilHayvanId gereklidir.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "HizmetId gereklidir.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "VeterinerId gereklidir.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Baslangic gereklidir.")]
    public DateTime? Baslangic { get; set; }
}

public record HizmetDto(int Id, string Ad, int SureDakika, decimal Ucret);

public record HayvanOzetDto(int Id, string Ad);