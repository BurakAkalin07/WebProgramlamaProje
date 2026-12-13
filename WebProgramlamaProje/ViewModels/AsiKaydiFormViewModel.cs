using System.ComponentModel.DataAnnotations;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.ViewModels;

public class AsiKaydiFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [Display(Name = "Aşı Adı")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "Yapılma tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Yapılma Tarihi")]
    public DateTime YapilmaTarihi { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Sonraki Doz Tarihi (varsa)")]
    public DateTime? SonrakiDozTarihi { get; set; }

    public List<EvcilHayvan> Hayvanlar { get; set; } = new();
}