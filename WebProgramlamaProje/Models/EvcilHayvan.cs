namespace WebProgramlamaProje.Models;

public class EvcilHayvan
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public string? Irk { get; set; }
    public DateTime DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public string? FotoYolu { get; set; }

    public string SahipId { get; set; } = "";
    public Kullanici? Sahip { get; set; }

    public List<AsiKaydi> Asilar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}