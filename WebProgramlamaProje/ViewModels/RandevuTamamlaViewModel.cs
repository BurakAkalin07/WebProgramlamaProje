using System.ComponentModel.DataAnnotations;

namespace WebProgramlamaProje.ViewModels;

public class RandevuTamamlaViewModel
{
    public int Id { get; set; }
    public string HayvanAdi { get; set; } = "";
    public string HizmetAdi { get; set; } = "";
    public DateTime Baslangic { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, ErrorMessage = "Not en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = "";
}