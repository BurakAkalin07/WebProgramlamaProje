using System.ComponentModel.DataAnnotations;

namespace WebProgramlamaProje.ViewModels;

public class EvcilHayvanFormViewModel
{
    public static readonly string[] Turler = { "Kedi", "Köpek", "Kuş", "Tavşan", "Diğer" };

    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [Display(Name = "Adı")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür seçiniz.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";
    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]

    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today;

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }
}