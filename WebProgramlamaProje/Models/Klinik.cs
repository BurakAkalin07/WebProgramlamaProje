namespace WebProgramlamaProje.Models;

public class Klinik
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string? Adres { get; set; }
    public string? Telefon { get; set; }
    public TimeSpan AcilisSaati { get; set; }
    public TimeSpan KapanisSaati { get; set; }

    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}