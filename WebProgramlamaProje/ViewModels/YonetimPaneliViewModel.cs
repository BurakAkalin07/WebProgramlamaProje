using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.ViewModels;

public class YonetimPaneliViewModel
{
    public int ToplamRandevu { get; set; }
    public int BekleyenRandevu { get; set; }
    public int OnayliRandevu { get; set; }
    public int TamamlananRandevu { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public List<Randevu> BekleyenListe { get; set; } = new();
}