namespace WebProgramlamaProje.Models;

public class Veteriner
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string UzmanlikAlani { get; set; } = "";

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Musaitlik> Musaitlikler { get; set; } = new();
}