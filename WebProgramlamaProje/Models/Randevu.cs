namespace WebProgramlamaProje.Models;

public enum RandevuDurum
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi,
    Iptal
}

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }

    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurum Durum { get; set; } = RandevuDurum.Bekliyor;
    public string? MuayeneNotu { get; set; }
}