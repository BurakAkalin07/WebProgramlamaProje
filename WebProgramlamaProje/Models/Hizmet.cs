using System.ComponentModel.DataAnnotations;

namespace WebProgramlamaProje.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0.01, 100000, ErrorMessage = "Ücret 0,01 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public List<Veteriner> Veterinerler { get; set; } = new();
}