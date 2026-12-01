namespace WebProgramlamaProje.Models;

public class Hizmet
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public List<Veteriner> Veterinerler { get; set; } = new();
}