namespace WebProgramlamaProje.Models;

public class Musaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DayOfWeek Gun { get; set; }
    public TimeSpan Baslangic { get; set; }
    public TimeSpan Bitis { get; set; }
}